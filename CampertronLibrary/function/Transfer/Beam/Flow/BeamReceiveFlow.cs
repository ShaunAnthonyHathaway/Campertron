using CampertronLibrary.function.Transfer.Beam.Network;

namespace CampertronLibrary.function.Transfer.Beam.Flow
{
    // A receiver's states as an adapter shows them (v0.4.0-beam.md §Receiver lifecycle, up to the delivery; from there the adapter's
    // import goes on: the preview, the local confirmation and the apply, the transfer core's)
    internal enum BeamReceiveState
    {
        Starting,
        Listening,
        Pairing,
        Receiving,
        Checking,
        Stopping,
        // the ends
        Arrived,
        Refused,
        Failed,
        Stopped,
        Expired
    }

    // What an adapter may show of a receiver now: never the code (BeamReceiveFlow.CopyCode gives it, while it is live), a key, a
    // package, or anything of a peer.
    internal sealed class BeamReceiveView
    {
        internal BeamReceiveState State { get; init; }
        internal bool LocalNetwork { get; init; }
        // whether it is a container's receiver (D188): then Addresses and Port are its advertised endpoint
        internal bool Container { get; init; }
        // what a person types at the sender, and so what is displayed and copied. For the two native scopes the receiver's own
        // addresses' texts (127.0.0.1 and ::1 for "This computer only", else the one chosen). For a container's receiver the
        // advertised host alone: never where its listener is bound, and never an address of the container
        internal IReadOnlyList<string> Addresses { get; init; } = Array.Empty<string>();
        // the port a person types at the sender: the receiver's own, or a container receiver's advertised host port
        internal int Port { get; init; }
        // a container receiver's advertised host as the rules judged it: Accepted, or the state whose fixed warning an adapter
        // shows with it (BeamFlowWording.AdvertisedHostWarning); Accepted for every native receiver
        internal BeamAdvertisedHostState AdvertisedHost { get; init; } = BeamAdvertisedHostState.Accepted;
        internal TimeSpan TimeLeft { get; init; }
        internal bool CodeLive { get; init; }
        internal int FailedAttempts { get; init; }
        internal int AttemptsLeft { get; init; }
        // the attempts of a sender with another version of Campertron, refused (PT3's F-03): each is said once, in
        // BeamFlowWording.OtherVersionTried; they count toward the 20 connections, never toward the failed attempts
        internal int OtherVersionAttempts { get; init; }
        // the state's own sentence
        internal string Words { get; init; } = string.Empty;
        // the end's sentences (the result's, then the reader's for a refused package); empty until it ended
        internal IReadOnlyList<string> EndWords { get; init; } = Array.Empty<string>();
        // moves on at every change of the listener
        internal long Version { get; init; }
        internal bool Ended => State >= BeamReceiveState.Arrived;
        public override string ToString() => State.ToString();
    }

    // One receiver start for an adapter (v0.4.0's phase 22, D150): the application's one activity starts the network layer's
    // listener with the person's choices (never saved) and BeamHandoff's judge; the adapter shows its view and, on the person's
    // deliberate action only, its code; Stop ends it; once it ended as a delivery, TakePackage hands the package that was read to
    // the adapter's import, once, as a BeamReceivedPackage, and the listener's bytes are cleared. Every other end, Stop and
    // Dispose discard what it held. It applies nothing and writes nothing.
    internal sealed class BeamReceiveFlow : IDisposable
    {
        private readonly BeamListener Listener;
        private readonly BeamHandoff Handoff;
        private readonly TimeProvider Time;
        // a container's receiver only: what is shown, copied and typed at the sender instead of the bound endpoints
        private readonly BeamAdvertisedEndpoint? Advertised;
        private bool Taken;

        private BeamReceiveFlow(BeamListener Listener, BeamHandoff Handoff, TimeProvider Time, BeamAdvertisedEndpoint? Advertised)
        {
            this.Listener = Listener;
            this.Handoff = Handoff;
            this.Time = Time;
            this.Advertised = Advertised;
        }

        // A receiver for one transfer, started now: "This computer only" (both loopback addresses where the computer has them) or
        // "Local network" on the one address the person chose, on the person's port. The flow when it listens, else no flow and
        // the refusal's fixed sentence (the port in use, an address that is not this computer's now, another send or receive of
        // this application, no encryption). Changed: told after every change, from any thread; the adapter posts it to its own.
        // Since D188 an application that runs in a container has neither of these scopes: refused in fixed words, nothing bound.
        internal static (BeamReceiveFlow? Flow, string? Refusal) Start(BeamApplication App, bool LocalNetwork, BeamReceiveAddress? Address, int Port, Action? Changed = null)
        {
            ArgumentNullException.ThrowIfNull(App);
            if (App.InContainer)
            {
                return (null, BeamFlowWording.ContainerScopeOnly);
            }
            var Settings = new BeamReceiverSettings
            {
                Scope = LocalNetwork ? BeamScope.LocalNetwork : BeamScope.ThisComputer,
                Address = LocalNetwork ? Address?.Address : null,
                Port = Port
            };
            return Begin(App, Settings, null, Changed);
        }

        // A container's receiver for one transfer, started now (D188, ER-49, ER-50): only for an application that runs in
        // Campertron's container. It listens inside the container on every interface of the container, on the fixed container
        // port, and shows, copies and tells the sender only the advertised endpoint: the address and the host port given here,
        // each judged here by the shared rules whatever the adapter judged before (BeamContainerRules.Endpoint). The advertised
        // endpoint chooses nothing of the bind, is a value of this one receive and is saved nowhere. The flow when it listens,
        // else no flow and the refusal's fixed sentence.
        internal static (BeamReceiveFlow? Flow, string? Refusal) StartInContainer(BeamApplication App, string? Host, int HostPort, Action? Changed = null)
        {
            ArgumentNullException.ThrowIfNull(App);
            (BeamAdvertisedEndpoint? Endpoint, string? Refusal) = BeamContainerRules.Endpoint(App, Host, HostPort);
            if (Endpoint == null)
            {
                return (null, Refusal);
            }
            return Begin(App, new BeamReceiverSettings { Scope = BeamScope.Container, Port = BeamNetwork.ContainerPort }, Endpoint, Changed);
        }

        private static (BeamReceiveFlow? Flow, string? Refusal) Begin(BeamApplication App, BeamReceiverSettings Settings, BeamAdvertisedEndpoint? Advertised, Action? Changed)
        {
            var Handoff = new BeamHandoff();
            var Options = new BeamListenerOptions
            {
                Time = App.Time,
                // the transfer core's package limit, which is the protocol's: the same number, checked by the session and the reader
                PackageLimit = (uint)TransferFormat.MaxPackageBytes,
                Changed = Changed,
                LocalAddresses = App.LocalAddressesForListener(),
                InContainer = App.InContainer
            };
            (BeamListener? Listener, BeamProblem Problem) = App.Own.StartReceiver(Settings, Handoff.Judge, Options);
            if (Problem != BeamProblem.None)
            {
                Listener?.Dispose();
                return (null, Advertised == null ? BeamWording.ReceiverWords(BeamOutcome.Failed, Problem) : BeamFlowWording.ContainerRefusal(Problem));
            }
            return (new BeamReceiveFlow(Listener!, Handoff, App.Time, Advertised), null);
        }

        // completes when the receiver's end was published (every socket, connection and timer of it ended)
        internal Task Completion => Listener.Completion;

        internal BeamReceiveView View()
        {
            BeamListenerStatus S = Listener.Status();
            BeamReceiveState State = Map(S);
            var EndWords = new List<string>();
            if (State >= BeamReceiveState.Arrived && S.Result != null)
            {
                EndWords.Add(S.Result.Message);
                if (State == BeamReceiveState.Refused && Handoff.RefusalWords is string Reader)
                {
                    EndWords.Add(Reader);
                }
            }
            (IReadOnlyList<string> Addresses, int Port) = Shown(S, Advertised);
            return new BeamReceiveView
            {
                State = State,
                LocalNetwork = S.Scope == BeamScope.LocalNetwork,
                Container = S.Scope == BeamScope.Container,
                Addresses = Addresses,
                Port = Port,
                AdvertisedHost = S.Scope == BeamScope.Container && Advertised != null ? Advertised.HostState : BeamAdvertisedHostState.Accepted,
                TimeLeft = S.TimeLeft(Time.GetUtcNow()),
                CodeLive = S.CodeLive,
                FailedAttempts = S.FailedProofs,
                AttemptsLeft = S.FailedProofsLeft,
                OtherVersionAttempts = S.OtherVersionAttempts,
                Words = BeamFlowWording.ReceiveState(State),
                EndWords = EndWords,
                Version = S.Version
            };
        }

        // the code as it is shown (XXXX-XXXX-XXXX) while it is live, for the person's own screen or a deliberate Copy; null after
        // the pairing or the end. The caller clears it (Array.Clear) as soon as it is shown or copied
        internal char[]? CopyCode() => Listener.CopyShownCode();

        // the person's Stop, or an end of the application: the port closes now; Completion completes when the end is published
        internal void Stop() => _ = Listener.StopAsync();

        // the package that arrived, once, after the receiver ended as a delivery; null otherwise. The listener's bytes are cleared
        // here; the package that was read is the import's from now on, in memory only
        internal BeamReceivedPackage? TakePackage()
        {
            if (Taken)
            {
                return null;
            }
            BeamReceived? Raw = Listener.TakeDelivered();
            if (Raw == null)
            {
                return null;
            }
            Taken = true;
            Raw.Dispose();
            TransferPackage? Package = Handoff.Take();
            return Package == null ? null : new BeamReceivedPackage(Package, Time);
        }

        public void Dispose()
        {
            Listener.Dispose();
            Handoff.Discard();
        }

        // What a view shows of where a receiver is reached (ER-50): for the two native scopes the listener's own endpoints; for a
        // container's receiver the advertised endpoint and nothing else, whatever the listener bound (without one, nothing:
        // a bound endpoint of a container is never a fallback)
        internal static (IReadOnlyList<string> Addresses, int Port) Shown(BeamListenerStatus S, BeamAdvertisedEndpoint? Advertised)
        {
            if (S.Scope == BeamScope.Container)
            {
                return Advertised == null ? (Array.Empty<string>(), 0) : (new[] { Advertised.Host }, Advertised.Port);
            }
            return (S.Endpoints.Select(E => E.Address.ToString()).ToList(), S.Port);
        }

        private static BeamReceiveState Map(BeamListenerStatus S) => S.State switch
        {
            BeamListenerState.Off or BeamListenerState.Starting => BeamReceiveState.Starting,
            BeamListenerState.Listening => BeamReceiveState.Listening,
            BeamListenerState.Pairing => BeamReceiveState.Pairing,
            BeamListenerState.Receiving => BeamReceiveState.Receiving,
            BeamListenerState.Validating => BeamReceiveState.Checking,
            BeamListenerState.Stopping => BeamReceiveState.Stopping,
            _ => S.Result?.Outcome switch
            {
                BeamOutcome.Completed => BeamReceiveState.Arrived,
                BeamOutcome.Refused => BeamReceiveState.Refused,
                BeamOutcome.Cancelled => BeamReceiveState.Stopped,
                BeamOutcome.Expired => BeamReceiveState.Expired,
                _ => BeamReceiveState.Failed
            }
        };
    }
}
