using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronLibrary.function.Transfer.Flow;

namespace CampertronWeb
{
    // what a Beam activity of the web UI is
    internal enum WebBeamKind
    {
        Receive,
        Send
    }

    // How a session's Beam activity ended, for its owner's page, once (WebBeam.TakeEnd): the step its page goes to and the words, and
    // for a receiver that ended as a delivery the package that arrived (in memory only, the flow's BeamReceivedPackage with its own
    // 15 minutes without use), which the page hands to the import's steps. Nothing of a code, a key or a peer.
    internal sealed class WebBeamEnd
    {
        internal WebBeamEnd(WebBeamKind Kind, string Key, WebTransferResult Result, BeamReceivedPackage? Received)
        {
            this.Kind = Kind;
            this.Key = Key;
            this.Result = Result;
            this.Received = Received;
        }

        internal WebBeamKind Kind { get; }
        internal string Key { get; }
        internal WebTransferResult Result { get; }
        internal BeamReceivedPackage? Received { get; }
    }

    // What the owner's page shows of its Beam activity now: the flow's view (never the code), and the code itself while it is live,
    // for the receiver's own page only (WebBeam.Shown gives it to the owner, never to another session). Its flow can show its end
    // (Ended) a moment before the end is recorded: until then the activity is still on, and its page still follows it (TD-97)
    internal sealed class WebBeamShown
    {
        internal WebBeamKind Kind { get; init; }
        internal string Key { get; init; } = string.Empty;
        internal BeamReceiveView? Receive { get; init; }
        internal BeamSendView? Send { get; init; }
        internal bool StopAsked { get; init; }
        internal bool Ended => Receive?.Ended ?? Send?.Ended ?? true;
    }

    // Beam in the web UI (v0.4.0's phase 23, D154; business-rules-settings §51; v0.4.0-beam.md §Interface workflows): the web UI's one
    // BeamApplication and its one activity, a receiver or a send of the shared flow (Beam/Flow), owned by the browser session that
    // started it (its workspace's key: the session's identifier, or the one owner without password protection). Every rule is the
    // flow's and the transfer core's; this class only owns and coordinates:
    //  - It belongs to the web UI, not to a request: a page's POST starts, stops or cancels it, a GET only looks, and a browser that
    //    goes away, a tab that closes or a request that is cut changes nothing of it. Nothing starts by itself: the BeamApplication
    //    is made at the first person's start, never at the web UI's own start, and no request but its owner's POST starts anything.
    //  - One activity for the web UI, as for every application, and one busy state with Export and Import: its start takes the web
    //    UI's one transfer step (WebTransfer, kind Beam) and holds it until the activity ended, so no export or import step of any
    //    session runs beside it and it never starts beside one.
    //  - Only the owner's session sees its state, its code (while live) and its end; another session sees only that Beam is on.
    //  - Its end is recorded once (the flow's end words; a delivery's package taken from the flow at once, so the flow's 15 minutes
    //    begin), the step is given back, and the owner's page takes the end once (TakeEnd) into its own steps: a delivery into the
    //    import's, exactly as an uploaded package that was read. An end its owner never takes is gone with the owner's session.
    //  - The owner's session's end (a sign-out, the idle time, a password change) stops its activity and discards what arrived
    //    (EndFor); web mode's stop stops every activity first (Shutdown) and only then waits for an apply, as it always did.
    // The Beam listener is a socket of this process on its own port, beside Kestrel: no address of the web host reaches it, so the
    // sign-in protects every address as before and a reverse proxy in front of the web UI forwards nothing of Beam. Where it listens
    // is the person's choice from this computer's own addresses (WebHostSettings.BeamAddressList or the system's list), never a
    // request's header, Host, Origin or forwarded address.
    // Since v0.6.1 (D188; ER-49, ER-50) the web UI in Campertron's container (WebHostSettings.ContainerMode: Load.InContainer's
    // word, handed to the one BeamApplication) has one receive only, the flow's container receive: its listener is the container's,
    // on the fixed container port, and what a person is shown, copies and types at the sender is the advertised address and host
    // port of that one receive, judged by the flow's rules (HostCandidate, CheckAdvertisedHost, StartContainerReceiver). A request
    // still chooses nothing of the bind: the owner's own validated request only proposes the address field's first text.
    internal sealed class WebBeam
    {
        private sealed class Activity
        {
            internal Activity(string Owner, string Key, WebBeamKind Kind, WebTransfer.Step Step)
            {
                this.Owner = Owner;
                this.Key = Key;
                this.Kind = Kind;
                this.Step = Step;
            }

            internal string Owner { get; }
            internal string Key { get; }
            internal WebBeamKind Kind { get; }
            internal WebTransfer.Step Step { get; }
            internal BeamReceiveFlow? Receive { get; set; }
            internal BeamSendFlow? Send { get; set; }
            internal bool StopAsked { get; set; }
            internal bool Finished { get; set; }
            // its session ended, or web mode stops: its end is recorded for nobody, and what arrived is discarded
            internal bool Abandoned { get; set; }
            internal Task Completion => Held ?? (Task?)Receive?.Completion ?? Send!.Completion;
            // a test's later completion in the flow's place (WebHostSettings.BeamCompletion); null in web mode
            internal Task? Held { get; set; }
        }

        private readonly object _Lock = new object();
        private readonly WebHostSettings _Settings;
        private readonly WebTransfer _Transfer;
        private readonly string _Instance = WebLive.NewInstance();
        private BeamApplication? _App;
        private Activity? _Current;
        // each owner's end that its page has not taken yet (at most one an owner: an owner starts nothing new before its page took it)
        private readonly Dictionary<string, WebBeamEnd> _Ended = new(StringComparer.Ordinal);
        private bool _ShuttingDown;

        internal WebBeam(WebHostSettings Settings, WebTransfer Transfer)
        {
            _Settings = Settings;
            _Transfer = Transfer;
        }

        // whether the BeamApplication was ever made (the web UI's own start makes none)
        internal bool Made
        {
            get
            {
                lock (_Lock)
                {
                    return _App != null;
                }
            }
        }

        // a receiver or a send is on in this web UI (any session's)
        internal bool Busy
        {
            get
            {
                lock (_Lock)
                {
                    FinishIfEndedLocked();
                    return _Current != null;
                }
            }
        }

        // another session's receiver or send is on (its owner's page shows it; this session sees only that it is on)
        internal bool OnElsewhere(string Owner)
        {
            lock (_Lock)
            {
                FinishIfEndedLocked();
                return _Current != null && !string.Equals(_Current.Owner, Owner, StringComparison.Ordinal);
            }
        }

        private BeamApplication AppLocked() => _App ??= new BeamApplication(_Settings.BeamTime,
            _Settings.BeamAddressList is Func<IReadOnlyList<(System.Net.IPAddress Address, string InterfaceName)>> Listed
                ? () => Listed().Select(A => new BeamReceiveAddress(A.Address, A.InterfaceName)).ToList()
                : null,
            InContainer: _Settings.ContainerMode,
            Subnets: _Settings.BeamSubnetList is Func<IReadOnlyList<(System.Net.IPAddress Address, int PrefixLength)>?> Attached
                ? () => Attached()?.Select(S => new BeamAttachedSubnet(S.Address, S.PrefixLength)).ToList()
                : null);

        // whether this web UI's Beam is a container's (D188): the web host's one word, the same for every session and service
        internal bool InContainer => _Settings.ContainerMode;

        // a container's receive (D188): what became of an address proposed for the address field (the flow's rule; the address
        // only when it is offered), and how an address a person typed stands. Nothing is resolved, looked for or kept
        internal BeamHostCandidate HostCandidate(string? Proposed)
        {
            lock (_Lock)
            {
                return _ShuttingDown ? new BeamHostCandidate(BeamHostCandidateState.None, string.Empty) : BeamContainerRules.Candidate(AppLocked(), Proposed);
            }
        }

        // Send's destination (D189): the shared rules judge where the receiving Campertron is and what was typed for it (the web
        // host's container word, the one this web UI's Beam is given, decides whether "This computer" can be offered: not in
        // Campertron's container). Nothing of Beam is made for it, nothing is resolved or probed, and this computer's own
        // addresses are never read for it
        internal (BeamSendDestination? Destination, BeamDestinationProblems Problems) CheckDestination(BeamDestinationKind? Kind, string? Address, string? Port) =>
            BeamSendDestination.Check(InContainer, Kind, Address, Port);

        // whether a destination's kind can be chosen in this web UI, and why not (null: it can)
        internal string? DestinationUnavailable(BeamDestinationKind Kind) => BeamSendDestinations.Unavailable(InContainer, Kind);

        internal BeamAdvertisedHost CheckAdvertisedHost(string? Typed)
        {
            lock (_Lock)
            {
                return _ShuttingDown
                    ? new BeamAdvertisedHost(BeamAdvertisedHostState.Invalid, string.Empty, WebTransferWording.ShuttingDown)
                    : BeamContainerRules.CheckHost(AppLocked(), Typed);
            }
        }

        // this computer's own usable "Local network" addresses now (the system's list, or the test's), read on the person's action
        internal IReadOnlyList<BeamReceiveAddress> LocalNetworkAddresses()
        {
            lock (_Lock)
            {
                return _ShuttingDown ? Array.Empty<BeamReceiveAddress>() : AppLocked().LocalNetworkAddresses();
            }
        }

        // ---- the starts (each a person's POST of the owner's page) ----

        // A receiver for one transfer, owned by Owner: its key, or a refusal in fixed words (web mode stopping, another activity or a
        // transfer step of the web UI, or the flow's own refusal: the port in use, an address that is not this computer's now)
        internal (string? Key, string? Refusal) StartReceiver(string Owner, bool LocalNetwork, BeamReceiveAddress? Address, int Port)
        {
            ArgumentNullException.ThrowIfNull(Owner);
            lock (_Lock)
            {
                Activity? Started = Begin(Owner, WebBeamKind.Receive);
                if (Started == null)
                {
                    return (null, Refusal_(Owner));
                }
                (BeamReceiveFlow? Flow, string? Refusal) = BeamReceiveFlow.Start(AppLocked(), LocalNetwork, Address, Port);
                if (Flow == null)
                {
                    _Current = null;
                    _Transfer.End(Started.Step);
                    return (null, Refusal);
                }
                Started.Receive = Flow;
                Watch(Started);
                return (Started.Key, null);
            }
        }

        // A container's receiver for one transfer (D188), owned by Owner: it listens inside the container on the fixed container
        // port and shows only Host and HostPort, the advertised endpoint the person gave, which the flow judges again. Its key, or
        // a refusal in fixed words, as StartReceiver's
        internal (string? Key, string? Refusal) StartContainerReceiver(string Owner, string Host, int HostPort)
        {
            ArgumentNullException.ThrowIfNull(Owner);
            lock (_Lock)
            {
                Activity? Started = Begin(Owner, WebBeamKind.Receive);
                if (Started == null)
                {
                    return (null, Refusal_(Owner));
                }
                (BeamReceiveFlow? Flow, string? Refusal) = BeamReceiveFlow.StartInContainer(AppLocked(), Host, HostPort);
                if (Flow == null)
                {
                    _Current = null;
                    _Transfer.End(Started.Step);
                    return (null, Refusal);
                }
                Started.Receive = Flow;
                Watch(Started);
                return (Started.Key, null);
            }
        }

        // A send of the saved folder's settings of Selection to the destination the person gave (D189: where the receiving
        // Campertron is, with the address and port the shared rules accepted), with the code the person typed (a .NET string, which
        // can't be cleared: dropped after this call, as a passphrase is), owned by Owner: its key, or a refusal
        internal (string? Key, string? Refusal) StartSend(string Owner, TransferExportSelection Selection, BeamSendDestination Destination, ReadOnlySpan<char> Code)
        {
            ArgumentNullException.ThrowIfNull(Owner);
            ArgumentNullException.ThrowIfNull(Selection);
            ArgumentNullException.ThrowIfNull(Destination);
            lock (_Lock)
            {
                Activity? Started = Begin(Owner, WebBeamKind.Send);
                if (Started == null)
                {
                    return (null, Refusal_(Owner));
                }
                (BeamSendFlow? Flow, string? Refusal) = BeamSendFlow.Start(AppLocked(), _Settings.SettingsFolder, Selection, Destination, Code);
                if (Flow == null)
                {
                    _Current = null;
                    _Transfer.End(Started.Step);
                    return (null, Refusal);
                }
                Started.Send = Flow;
                Watch(Started);
                return (Started.Key, null);
            }
        }

        // the activity, or null when nothing begins now (Refusal_ says why)
        private Activity? Begin(string Owner, WebBeamKind Kind)
        {
            FinishIfEndedLocked();
            if (_ShuttingDown || _Current != null)
            {
                return null;
            }
            if (_Transfer.TryBegin(WebTransferStepKind.Beam) is not WebTransfer.Step Step)
            {
                return null;
            }
            //an end of the owner's that its page never took is replaced: the owner started something new
            if (_Ended.Remove(Owner, out WebBeamEnd? Old))
            {
                Old.Received?.Discard();
            }
            _Current = new Activity(Owner, _Instance + "-" + WebLive.NewInstance(), Kind, Step);
            return _Current;
        }

        // why a start is refused now, in fixed words
        private string Refusal_(string Owner) =>
            _ShuttingDown || _Transfer.IsShuttingDown ? WebTransferWording.ShuttingDown
            : _Current != null && !string.Equals(_Current.Owner, Owner, StringComparison.Ordinal) ? WebTransferWording.BeamElsewhere
            : _Current != null ? WebTransferWording.BeamOwnOn
            : WebTransferWording.Busy;

        // the activity's end, recorded as soon as its flow published it, on a thread of the pool (never inline on the thread that ended
        // the flow, which may hold the flow's own lock while this takes the web UI's); idempotent with the pages' own look
        private void Watch(Activity Started)
        {
            _Settings.Diagnostics?.Invoke(WebDiagnosticPoint.BeamActivityStarted, (int)Started.Kind);
            Started.Held = _Settings.BeamCompletion?.Invoke(Started.Completion);
            Started.Completion.ContinueWith(_ =>
            {
                lock (_Lock)
                {
                    Finish(Started);
                }
            }, CancellationToken.None, TaskContinuationOptions.RunContinuationsAsynchronously, TaskScheduler.Default);
        }

        private void FinishIfEndedLocked()
        {
            if (_Current != null && _Current.Completion.IsCompleted)
            {
                Finish(_Current);
            }
            //what arrived for an owner whose page has not taken it is dropped once it was not used for 15 minutes (its end stays)
            foreach (WebBeamEnd End in _Ended.Values)
            {
                End.Received?.ExpireIfUnused();
            }
        }

        // under the lock: the flow's end in words; a delivery's package taken now; the flow disposed; the step given back
        private void Finish(Activity Ended)
        {
            if (Ended.Finished)
            {
                return;
            }
            Ended.Finished = true;
            WebTransferResult Result;
            BeamReceivedPackage? Received = null;
            try
            {
                if (Ended.Receive is BeamReceiveFlow Flow)
                {
                    BeamReceiveView View = Flow.View();
                    Received = View.State == BeamReceiveState.Arrived ? Flow.TakePackage() : null;
                    IReadOnlyList<string> Words = View.EndWords.Count > 0 ? View.EndWords : new[] { View.Words };
                    bool Calm = View.State is BeamReceiveState.Stopped or BeamReceiveState.Expired || (View.State == BeamReceiveState.Arrived && Received != null);
                    Result = new WebTransferResult(null, Words[0], Calm ? MessageSeverity.Info : MessageSeverity.Error, Array.Empty<string>(), Words.Skip(1).ToList(), false);
                    Flow.Dispose();
                    _Settings.Diagnostics?.Invoke(WebDiagnosticPoint.BeamFlowDisposed, (int)Ended.Kind);
                }
                else
                {
                    BeamSendFlow Send = Ended.Send!;
                    BeamSendOutcome Outcome = Send.Completion.IsCompletedSuccessfully
                        ? Send.Completion.Result
                        : new BeamSendOutcome(BeamSendStep.Failed, new[] { BeamFlowWording.SendStep(BeamSendStep.Failed) });
                    var After = Outcome.Words.Skip(1).ToList();
                    if (Outcome.Delivered)
                    {
                        After.Add(BeamFlowWording.DeliveryOnly);
                    }
                    Result = new WebTransferResult(null, Outcome.Words[0], Outcome.Delivered ? MessageSeverity.Info : MessageSeverity.Error, Array.Empty<string>(), After, false);
                    Send.Dispose();
                    _Settings.Diagnostics?.Invoke(WebDiagnosticPoint.BeamFlowDisposed, (int)Ended.Kind);
                }
            }
            finally
            {
                if (ReferenceEquals(_Current, Ended))
                {
                    _Current = null;
                }
                _Transfer.End(Ended.Step);
                _Settings.Diagnostics?.Invoke(WebDiagnosticPoint.BeamActivityEnded, (int)Ended.Kind);
            }
            if (Ended.Abandoned)
            {
                Received?.Discard();
                return;
            }
            if (_Ended.Remove(Ended.Owner, out WebBeamEnd? Old))
            {
                Old.Received?.Discard();
            }
            _Ended[Ended.Owner] = new WebBeamEnd(Ended.Kind, Ended.Key, Result, Received);
        }

        // ---- the owner's page ----

        // what the owner's page shows of its activity with this key now (and the code while it is live, cleared from the flow's copy
        // as soon as it is a text of the page); null when it is not the owner's or no longer on
        internal (WebBeamShown? Shown, string? Code) Shown(string Owner, string? Key, bool WithCode = true)
        {
            lock (_Lock)
            {
                FinishIfEndedLocked();
                Activity? A = _Current;
                if (A == null || Key == null || !string.Equals(A.Owner, Owner, StringComparison.Ordinal) || !string.Equals(A.Key, Key, StringComparison.Ordinal))
                {
                    return (null, null);
                }
                string? Code = null;
                BeamReceiveView? Receive = A.Receive?.View();
                if (WithCode && A.Receive != null && Receive != null && Receive.CodeLive)
                {
                    char[]? Copy = A.Receive.CopyCode();
                    if (Copy != null)
                    {
                        Code = new string(Copy);
                        Array.Clear(Copy);
                    }
                }
                return (new WebBeamShown { Kind = A.Kind, Key = A.Key, Receive = Receive, Send = A.Send?.View(), StopAsked = A.StopAsked }, Code);
            }
        }

        // In one look, so nothing can end between two (TD-97): what the page shows of the owner's activity with this key while it is
        // on (Shown's, with the code when asked for), else its end (once; null when there is none to take: never this owner's, already
        // taken, or gone with the session or web mode). A page is written from this look alone: what ends after it was on for that
        // page, whose script then finds the end
        internal (WebBeamShown? On, string? Code, WebBeamEnd? End) Settle(string Owner, string? Key, bool WithCode)
        {
            lock (_Lock)
            {
                (WebBeamShown? On, string? Code) = Shown(Owner, Key, WithCode);
                return On != null ? (On, Code, null) : (null, null, TakeEnd(Owner, Key));
            }
        }

        // the owner's activity's end with this key, once; null while it goes on, when it is not the owner's or was taken
        internal WebBeamEnd? TakeEnd(string Owner, string? Key)
        {
            lock (_Lock)
            {
                FinishIfEndedLocked();
                if (Key == null || !_Ended.TryGetValue(Owner, out WebBeamEnd? End) || !string.Equals(End.Key, Key, StringComparison.Ordinal))
                {
                    return null;
                }
                _Ended.Remove(Owner);
                return End;
            }
        }

        // Stop the receiver, or Cancel the send: the owner's activity with this key only; its port closes now. Waits a bounded time
        // for its end, so the page that follows shows it (a stop never waits for anything of another session)
        internal async Task<bool> Stop(string Owner, string? Key)
        {
            Task Completion;
            lock (_Lock)
            {
                FinishIfEndedLocked();
                Activity? A = _Current;
                if (A == null || Key == null || !string.Equals(A.Owner, Owner, StringComparison.Ordinal) || !string.Equals(A.Key, Key, StringComparison.Ordinal))
                {
                    return false;
                }
                A.StopAsked = true;
                A.Receive?.Stop();
                A.Send?.Cancel();
                Completion = A.Completion;
            }
            await Task.WhenAny(Completion, Task.Delay(_Settings.BeamStopWait)).ConfigureAwait(false);
            lock (_Lock)
            {
                FinishIfEndedLocked();
            }
            return true;
        }

        // ---- the live page's answer (D109: a GET that only looks) ----

        internal WebLiveAnswer Observe(string Owner, string? Key, long Seq)
        {
            WebBeamShown? Shown = this.Shown(Owner, Key, WithCode: false).Shown;
            if (Shown == null)
            {
                lock (_Lock)
                {
                    return Key != null && _Ended.TryGetValue(Owner, out WebBeamEnd? End) && string.Equals(End.Key, Key, StringComparison.Ordinal)
                        ? WebLiveAnswer.Ended(Key, Seq, EndedRank)
                        : WebLiveAnswer.Replaced(Seq);
                }
            }
            return new WebLiveAnswer(WebLiveAnswer.FormatVersion, LiveState(Shown), Shown.Key, Seq, LiveRank(Shown), LiveView(Shown), LiveFields(Shown));
        }

        internal const int EndedRank = 100;

        // a receiver's states come round again (a failed pairing goes back to listening): rank 0, as the monitoring's; a send's only
        // go forward
        internal static int LiveRank(WebBeamShown Shown) => Shown.Kind == WebBeamKind.Receive ? 0 : 1 + (int)Shown.Send!.Step;

        internal static string LiveState(WebBeamShown Shown)
        {
            if (Shown.Kind == WebBeamKind.Send)
            {
                return Shown.StopAsked && !Shown.Ended ? "stopping" : Shown.Send!.Step.ToString().ToLowerInvariant();
            }
            BeamReceiveView R = Shown.Receive!;
            if (R.State == BeamReceiveState.Listening && LastMinute(R))
            {
                return "lastminute";
            }
            return Shown.StopAsked && !R.Ended ? "stopping" : R.State.ToString().ToLowerInvariant();
        }

        internal static bool LastMinute(BeamReceiveView R) => R.State is BeamReceiveState.Listening or BeamReceiveState.Pairing && R.TimeLeft <= TimeSpan.FromMinutes(1);

        // the page's parts change with the state, whether the code is live, the attempts that failed, another version's attempts
        // (PT3's F-03) and the last minute
        internal static string LiveView(WebBeamShown Shown) => Shown.Kind == WebBeamKind.Send
            ? WebLive.Signature("beam-send", Shown.Key, LiveState(Shown))
            : WebLive.Signature("beam-receive", Shown.Key, LiveState(Shown), Shown.Receive!.CodeLive, Shown.Receive.FailedAttempts, Shown.Receive.OtherVersionAttempts, LastMinute(Shown.Receive));

        // what the page already shows in words and changes in place: the receiver's time left (never the code)
        internal static Dictionary<string, string> LiveFields(WebBeamShown Shown)
        {
            var Fields = new Dictionary<string, string>(StringComparer.Ordinal);
            if (Shown.Kind == WebBeamKind.Receive && Shown.Receive!.State is BeamReceiveState.Listening or BeamReceiveState.Pairing)
            {
                Fields["beam-time-left"] = BeamFlowWording.TimeLeft(Shown.Receive.TimeLeft);
            }
            return Fields;
        }

        // ---- the ends of a session and of web mode ----

        // a session ended (a sign-out, the idle time, a password change; null: every session): its receiver or send stops (its port
        // closes before this returns) and what arrived for it is discarded. An apply that runs is not Beam's and goes on (D139)
        internal void EndFor(string? Owner)
        {
            Activity? Stopping = null;
            lock (_Lock)
            {
                FinishIfEndedLocked();
                if (_Current != null && (Owner == null || string.Equals(_Current.Owner, Owner, StringComparison.Ordinal)))
                {
                    Stopping = _Current;
                    Stopping.StopAsked = true;
                    Stopping.Abandoned = true;
                }
                foreach (string Gone in _Ended.Keys.Where(Key => Owner == null || string.Equals(Key, Owner, StringComparison.Ordinal)).ToList())
                {
                    _Ended[Gone].Received?.Discard();
                    _Ended.Remove(Gone);
                }
            }
            if (Stopping != null)
            {
                //Dispose closes the listener's port (or the send's connection) before it returns
                Stopping.Receive?.Dispose();
                Stopping.Send?.Dispose();
                _Settings.Diagnostics?.Invoke(WebDiagnosticPoint.BeamFlowDisposed, (int)Stopping.Kind);
                lock (_Lock)
                {
                    FinishIfEndedLocked();
                }
            }
        }

        // web mode stops: no activity begins any more; the one that runs stops now (its port closes before this returns) and its end
        // is waited for a bounded time, so the transfer step it held is given back before web mode waits for an apply
        internal void Shutdown()
        {
            _Settings.Diagnostics?.Invoke(WebDiagnosticPoint.BeamShutdownBegan, -1);
            Activity? Running;
            BeamApplication? App;
            lock (_Lock)
            {
                _ShuttingDown = true;
                Running = _Current;
                if (Running != null)
                {
                    Running.Abandoned = true;
                }
                App = _App;
            }
            Running?.Receive?.Dispose();
            Running?.Send?.Dispose();
            if (Running != null)
            {
                _Settings.Diagnostics?.Invoke(WebDiagnosticPoint.BeamFlowDisposed, (int)Running.Kind);
            }
            App?.Dispose();
            if (Running != null)
            {
                Running.Completion.Wait(TimeSpan.FromSeconds(10));
            }
            lock (_Lock)
            {
                FinishIfEndedLocked();
                if (_Current is Activity Left)
                {
                    //an end that was never published within the bound: the step is given back all the same, nothing of it kept
                    Left.Finished = true;
                    _Current = null;
                    _Transfer.End(Left.Step);
                }
                foreach (WebBeamEnd End in _Ended.Values)
                {
                    End.Received?.Discard();
                }
                _Ended.Clear();
            }
            _Settings.Diagnostics?.Invoke(WebDiagnosticPoint.BeamShutdownEnded, -1);
        }

        // the activity's state now, for a test's evidence (D155): never waits for the lock; a held lock is itself the answer
        internal WebBeamProbe Probe()
        {
            if (!Monitor.TryEnter(_Lock))
            {
                return new WebBeamProbe(false, false, null, false, false, null, 0, false);
            }
            try
            {
                Activity? Now = _Current;
                return new WebBeamProbe(true, _App != null, Now?.Kind, Now?.Finished ?? false, Now?.Abandoned ?? false,
                    Now == null || (Now.Receive == null && Now.Send == null) ? null : Now.Completion.Status, _Ended.Count, _ShuttingDown);
            }
            finally
            {
                Monitor.Exit(_Lock);
            }
        }

        public override string ToString() => "WebBeam";
    }
}
