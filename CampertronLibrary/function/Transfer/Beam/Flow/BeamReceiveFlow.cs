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
        // where it listens: its own addresses' texts (127.0.0.1 and ::1 for "This computer only", else the one chosen)
        internal IReadOnlyList<string> Addresses { get; init; } = Array.Empty<string>();
        internal int Port { get; init; }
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
        private bool Taken;

        private BeamReceiveFlow(BeamListener Listener, BeamHandoff Handoff, TimeProvider Time)
        {
            this.Listener = Listener;
            this.Handoff = Handoff;
            this.Time = Time;
        }

        // A receiver for one transfer, started now: "This computer only" (both loopback addresses where the computer has them) or
        // "Local network" on the one address the person chose, on the person's port. The flow when it listens, else no flow and
        // the refusal's fixed sentence (the port in use, an address that is not this computer's now, another send or receive of
        // this application, no encryption). Changed: told after every change, from any thread; the adapter posts it to its own.
        internal static (BeamReceiveFlow? Flow, string? Refusal) Start(BeamApplication App, bool LocalNetwork, BeamReceiveAddress? Address, int Port, Action? Changed = null)
        {
            ArgumentNullException.ThrowIfNull(App);
            var Handoff = new BeamHandoff();
            var Settings = new BeamReceiverSettings
            {
                Scope = LocalNetwork ? BeamScope.LocalNetwork : BeamScope.ThisComputer,
                Address = LocalNetwork ? Address?.Address : null,
                Port = Port
            };
            var Options = new BeamListenerOptions
            {
                Time = App.Time,
                // the transfer core's package limit, which is the protocol's: the same number, checked by the session and the reader
                PackageLimit = (uint)TransferFormat.MaxPackageBytes,
                Changed = Changed,
                LocalAddresses = App.LocalAddressesForListener()
            };
            (BeamListener? Listener, BeamProblem Problem) = App.Own.StartReceiver(Settings, Handoff.Judge, Options);
            if (Problem != BeamProblem.None)
            {
                Listener?.Dispose();
                return (null, BeamWording.ReceiverWords(BeamOutcome.Failed, Problem));
            }
            return (new BeamReceiveFlow(Listener!, Handoff, App.Time), null);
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
            return new BeamReceiveView
            {
                State = State,
                LocalNetwork = S.Scope == BeamScope.LocalNetwork,
                Addresses = S.Endpoints.Select(E => E.Address.ToString()).ToList(),
                Port = S.Port,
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
