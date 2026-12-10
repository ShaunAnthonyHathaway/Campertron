using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronLibrary.function.Transfer.Flow;

namespace CampertronWeb
{
    // what an export or import step of the web UI is (the one that runs now)
    internal enum WebTransferStepKind
    {
        Export,
        Read,
        Unlock,
        Preview,
        Apply,
        // a Beam receiver or send of a session (v0.4.0's phase 23, D154): held by WebBeam from its start until it ended, so a local
        // export or import step and a Beam activity are one busy state of the transfer (v0.4.0-beam.md §Roles)
        Beam
    }

    // One export or import step at a time in this web UI (v0.4.0's phase 19, D139; v0.4.0-settings-transfer.md §Web adapter,
    // §Monitoring, refresh, search and editor coordination: "the web UI allows one at a time for all sessions"): a package made
    // for a download, an upload's read, a passphrase's check, a preview and an apply each take it, and a second one, of any session,
    // is refused in fixed words instead of queued, so no two key derivations or applies run at once and none can be started again
    // and again. It belongs to this web UI, not to a session; it holds nothing of a step but its kind and its end.
    //  - An apply also holds the refresh of the campground data off for its time (WebRefresh.TryBeginImport), and is refused when a
    //    refresh runs: the two never begin together.
    //  - When web mode stops, no step begins any more, and web mode waits for the step that runs (an apply ends applied or rolled
    //    back; nothing cancels it once it holds the transfer lock), as it waits for a refresh's installation.
    // Every rule of the export, the package, the preview and the apply is the transfer core's; nothing here reads or writes a file.
    internal sealed class WebTransfer
    {
        internal sealed class Step
        {
            internal Step(WebTransferStepKind Kind) => this.Kind = Kind;
            internal WebTransferStepKind Kind { get; }
            internal ManualResetEventSlim Done { get; } = new ManualResetEventSlim(false);
        }

        private readonly object _Lock = new object();
        private readonly WebRefresh _Refresh;
        private readonly Action<WebDiagnosticPoint, int>? _Diagnostics;
        private Step? _Current;
        private bool _ShuttingDown;

        internal WebTransfer(WebRefresh Refresh, Action<WebDiagnosticPoint, int>? Diagnostics = null)
        {
            _Refresh = Refresh;
            _Diagnostics = Diagnostics;
        }

        // a step may begin (none runs in this web UI and web mode is not stopping); null: refused, nothing begun
        internal Step? TryBegin(WebTransferStepKind Kind)
        {
            Step? Taken;
            lock (_Lock)
            {
                if (_ShuttingDown || _Current != null)
                {
                    return null;
                }
                _Current = new Step(Kind);
                Taken = _Current;
            }
            _Diagnostics?.Invoke(WebDiagnosticPoint.StepTaken, (int)Kind);
            return Taken;
        }

        internal void End(Step Ended)
        {
            lock (_Lock)
            {
                if (ReferenceEquals(_Current, Ended))
                {
                    _Current = null;
                }
            }
            Ended.Done.Set();
            _Diagnostics?.Invoke(WebDiagnosticPoint.StepReleased, (int)Ended.Kind);
        }

        // what holds the step now, for a test's evidence (D155): never waits for the lock; a held lock is itself the answer
        internal WebTransferProbe Probe()
        {
            if (!Monitor.TryEnter(_Lock))
            {
                return new WebTransferProbe(false, null, false);
            }
            try
            {
                return new WebTransferProbe(true, _Current?.Kind, _ShuttingDown);
            }
            finally
            {
                Monitor.Exit(_Lock);
            }
        }

        // a Beam receiver or send is on in this web UI (a step is refused in Beam's words then, D154)
        internal bool IsBeaming
        {
            get
            {
                lock (_Lock)
                {
                    return _Current?.Kind == WebTransferStepKind.Beam;
                }
            }
        }

        // an import is being applied in this web UI (the system page says why no refresh starts)
        internal bool IsApplying
        {
            get
            {
                lock (_Lock)
                {
                    return _Current?.Kind == WebTransferStepKind.Apply;
                }
            }
        }

        internal bool IsShuttingDown
        {
            get
            {
                lock (_Lock)
                {
                    return _ShuttingDown;
                }
            }
        }

        // The apply of a preview, within its step: the host's facts as they are now (this session's unsaved changes, a refresh that
        // runs, the monitoring while it starts) go to the core, which refuses before its lock and with nothing written; the refresh
        // is held off for its time. Cancel: the request's and web mode's stop, which the core looks at only before its lock (the
        // write boundary); from there the apply ends applied or rolled back, whatever happens to the request
        internal TransferApplyResult Apply(TransferPreview Preview, Func<bool> HasUnsavedChanges, Func<bool> IsMonitoringStarting, CancellationToken Cancel)
        {
            _Diagnostics?.Invoke(WebDiagnosticPoint.ApplyBegan, -1);
            bool Held = _Refresh.TryBeginImport();
            try
            {
                var Host = new TransferApplyHost(HasUnsavedChanges, () => !Held, IsMonitoringStarting);
                return TransferApply.Apply(Preview, Preview.Revision, Host, Cancel);
            }
            finally
            {
                if (Held)
                {
                    _Refresh.EndImport();
                }
                _Diagnostics?.Invoke(WebDiagnosticPoint.ApplyEnded, -1);
            }
        }

        // web mode stops: no step begins any more
        internal void BeginShutdown()
        {
            lock (_Lock)
            {
                _ShuttingDown = true;
            }
        }

        // web mode stops: no step begins any more, and the one that runs is waited for to its end (an apply is never abandoned). A
        // Beam activity's step is ended by WebBeam.Shutdown, which runs first (its receiver or send is stopped, never waited for)
        internal void Shutdown()
        {
            Step? Running;
            lock (_Lock)
            {
                _ShuttingDown = true;
                Running = _Current;
            }
            _Diagnostics?.Invoke(WebDiagnosticPoint.TransferShutdownBegan, Running == null ? -1 : (int)Running.Kind);
            Running?.Done.Wait();
            _Diagnostics?.Invoke(WebDiagnosticPoint.TransferShutdownEnded, -1);
        }
    }

    // where a session's export or import is (the transfer page shows its step; WebTransferSession.Stage)
    internal enum WebTransferStage
    {
        Start,
        ExportChoices,
        ExportReview,
        ExportDone,
        ImportUpload,
        ImportPassphrase,
        ImportChoices,
        ImportPreview,
        ImportResult,
        // Beam (v0.4.0's phase 23, D154): a send's choices (the export's), where the receiving Campertron is (since D189: This
        // computer or Another computer), what that choice needs (the port, and for Another computer the address the receiving
        // Campertron shows), the review with the code and the confirmation, the send going on and its result; a receiver's choices,
        // the receiver listening and its end when nothing arrived. What arrives goes on at ImportChoices, as an uploaded package's
        BeamSendChoices,
        BeamSendDestination,
        BeamSendTarget,
        BeamSendReview,
        BeamSending,
        BeamSendResult,
        BeamReceiveSetup,
        BeamListening,
        BeamReceiveResult
    }

    // what a page shows once at a field of a Beam step: its problem, in the shared rules' fixed words (never the text typed)
    internal sealed class WebBeamFieldErrors
    {
        // where the receiving Campertron is (D189): none chosen, or a choice this web UI can't offer
        internal string? Destination { get; init; }
        internal string? Address { get; init; }
        internal string? Port { get; init; }
        internal string? Code { get; init; }
        internal string? ReceivePort { get; init; }
        internal string? ReceiveAddress { get; init; }
        internal bool Any => Destination != null || Address != null || Port != null || Code != null || ReceivePort != null || ReceiveAddress != null;
    }

    // an apply's or a refusal's result as the page shows it once the step has ended
    internal sealed class WebTransferResult
    {
        internal WebTransferResult(string? Heading, string Message, string Severity, IReadOnlyList<string> Warnings, IReadOnlyList<string> After, bool CanPreviewAgain)
        {
            this.Heading = Heading;
            this.Message = Message;
            this.Severity = Severity;
            this.Warnings = Warnings;
            this.After = After;
            this.CanPreviewAgain = CanPreviewAgain;
        }
        // the Manual recovery needed heading, or null
        internal string? Heading { get; }
        internal string Message { get; }
        internal string Severity { get; }
        internal IReadOnlyList<string> Warnings { get; }
        internal IReadOnlyList<string> After { get; }
        // a refused apply wrote nothing: a new preview of the same choices may be built
        internal bool CanPreviewAgain { get; }
    }

    // A session's export or import (v0.4.0's phase 19, D139): its step and what the step needs, in this web UI's memory only, as a
    // session's settings forms are (WebSettingsWorkspaces): the export's choices (the core's TransferExportChoices, from the saved
    // folder's offer, which reads no secret); an uploaded package's bytes as the core's reader opened them (an encrypted one until
    // its passphrase, a read one with its selection) and its preview, which the core applies at most once. Never a passphrase: each
    // passphrase arrives in the POST that uses it and is dropped after it. Bounded: one export or import per session, a package of at
    // most the core's limit, discarded at HeldFor after it was last used, at the session's end (a sign-out, a password change, the
    // idle time), at the end of the workflow and at a restart (nothing of it is written to disk).
    //  - Each step has a new random token ("state") that the page sends back with its action: an action of a page that is out of
    //    date (another tab, the back button, a step that ended) does nothing.
    //  - Its fields are used under the workspace's lock by the page; End may come from any thread (the session ends): its own lock.
    // It holds no rule of the transfer: the page hands its choices to the core and shows what the core says.
    internal sealed class WebTransferSession
    {
        // how long an uploaded package and its preview are kept after the session last used them
        internal static readonly TimeSpan HeldFor = TimeSpan.FromMinutes(15);

        private readonly object _Lock = new object();
        private WebTransferStage _Stage = WebTransferStage.Start;
        private string _State = WebLive.NewInstance();
        private TransferExportChoices? _Choices;
        private string? _ExportResult;
        private TransferLockedPackage? _Locked;
        private TransferPackage? _Package;
        private TransferImportSelection? _Selection;
        private TransferPreview? _Preview;
        private WebTransferResult? _Result;
        private DateTime _HeldUntil;
        // what the page shows once after this session's action: the element with the focus and a message with its severity
        private (string? Focus, string? Message, string? Severity) _After;
        // Beam (D154): a send's receiver as typed (an address and a port only, never the code: it comes in the one POST that sends,
        // and is never kept); a receiver's choices (this computer's own addresses, read when Receive settings by Beam… was chosen;
        // the scope, the address and the port last chosen); the activity's key (WebBeam's); a Beam step's end in words; the
        // fields' problems, shown once; whether the code is spelled out (Spell the pairing code); and what arrived, as the flow
        // holds it (BeamReceivedPackage: its own 15 minutes without use), for the import steps that follow
        private string _BeamAddress = string.Empty;
        private string _BeamPort = string.Empty;
        // where the receiving Campertron is, as chosen (D189; none until chosen, never saved)
        private CampertronLibrary.function.Transfer.Beam.Flow.BeamDestinationKind? _Destination;
        private IReadOnlyList<CampertronLibrary.function.Transfer.Beam.Flow.BeamReceiveAddress> _LocalAddresses = Array.Empty<CampertronLibrary.function.Transfer.Beam.Flow.BeamReceiveAddress>();
        private bool _ReceiveOnLocalNetwork;
        private string _ReceiveAddress = string.Empty;
        private string _ReceivePort = string.Empty;
        // a container's receive (D188): the address the rules accept only with a warning, as they wrote it, and the warning's
        // fixed sentence, which the page shows with its check box until another address is sent; only a start that names the
        // same address with the check box goes on
        private string? _WarnedAddress;
        private string? _WarnedWords;
        private string? _BeamKey;
        private WebTransferResult? _BeamWords;
        private WebBeamFieldErrors? _BeamErrors;
        private bool _Spelled;
        private CampertronLibrary.function.Transfer.Beam.Flow.BeamReceivedPackage? _Received;

        internal WebTransferStage Stage { get { lock (_Lock) { return _Stage; } } }
        // nothing waits for the user: the start, or an export's or import's result (a new export or import may begin)
        internal bool AtRest => Stage is WebTransferStage.Start or WebTransferStage.ExportDone or WebTransferStage.ImportResult
            or WebTransferStage.BeamSendResult or WebTransferStage.BeamReceiveResult;
        internal string State { get { lock (_Lock) { return _State; } } }
        internal TransferExportChoices? Choices { get { lock (_Lock) { return _Choices; } } }
        internal string? ExportResult { get { lock (_Lock) { return _ExportResult; } } }
        internal TransferLockedPackage? Locked { get { lock (_Lock) { return _Locked; } } }
        internal TransferPackage? Package { get { lock (_Lock) { return _Package; } } }
        internal TransferImportSelection? Selection { get { lock (_Lock) { return _Selection; } } }
        internal TransferPreview? Preview { get { lock (_Lock) { return _Preview; } } }
        internal WebTransferResult? Result { get { lock (_Lock) { return _Result; } } }
        internal string BeamAddress { get { lock (_Lock) { return _BeamAddress; } } }
        internal string BeamPort { get { lock (_Lock) { return _BeamPort; } } }
        internal CampertronLibrary.function.Transfer.Beam.Flow.BeamDestinationKind? Destination { get { lock (_Lock) { return _Destination; } } }
        internal IReadOnlyList<CampertronLibrary.function.Transfer.Beam.Flow.BeamReceiveAddress> LocalAddresses { get { lock (_Lock) { return _LocalAddresses; } } }
        internal bool ReceiveOnLocalNetwork { get { lock (_Lock) { return _ReceiveOnLocalNetwork; } } }
        internal string ReceiveAddress { get { lock (_Lock) { return _ReceiveAddress; } } }
        internal string ReceivePort { get { lock (_Lock) { return _ReceivePort; } } }
        internal string? WarnedAddress { get { lock (_Lock) { return _WarnedAddress; } } }
        internal string? WarnedWords { get { lock (_Lock) { return _WarnedWords; } } }
        internal string? BeamKey { get { lock (_Lock) { return _BeamKey; } } }
        internal WebTransferResult? BeamWords { get { lock (_Lock) { return _BeamWords; } } }
        internal bool Spelled { get { lock (_Lock) { return _Spelled; } } }
        // the package being imported came by Beam (the preview says so; Use before each preview and apply)
        internal CampertronLibrary.function.Transfer.Beam.Flow.BeamReceivedPackage? Received { get { lock (_Lock) { return _Received; } } }
        internal bool CameByBeam => Received != null;

        // whether the page that sent an action showed this step
        internal bool IsCurrent(string? Sent)
        {
            lock (_Lock)
            {
                return Sent != null && string.Equals(Sent, _State, StringComparison.Ordinal);
            }
        }

        // whether what Expire discarded last came by Beam (its own words, D154)
        internal bool ExpiredCameByBeam { get; private set; }

        // an uploaded package or a preview is held past HeldFor (or what arrived by Beam past its own 15 minutes without use):
        // discarded (the start again); true when it was
        internal bool Expire(DateTime Now)
        {
            lock (_Lock)
            {
                bool BeamGone = _Received != null && _Received.ExpireIfUnused();
                if ((_Locked == null && _Package == null && _Preview == null) || (Now < _HeldUntil && !BeamGone))
                {
                    return false;
                }
                ExpiredCameByBeam = _Received != null;
                ClearLocked();
                _Stage = WebTransferStage.Start;
                _State = WebLive.NewInstance();
                return true;
            }
        }

        internal void Acted(string? Focus, string? Message = null, string? Severity = null)
        {
            lock (_Lock)
            {
                _After = (Focus, Message, Severity);
            }
        }

        internal (string? Focus, string? Message, string? Severity) TakeAfter()
        {
            lock (_Lock)
            {
                (string?, string?, string?) Was = _After;
                _After = (null, null, null);
                return Was;
            }
        }

        // ---- the steps ----

        internal void BeginExport(TransferExportChoices Choices)
        {
            lock (_Lock)
            {
                ClearLocked();
                _Choices = Choices;
                Move(WebTransferStage.ExportChoices);
            }
        }

        internal void ToExportStage(WebTransferStage Stage)
        {
            lock (_Lock)
            {
                Move(Stage);
            }
        }

        // a package was made and handed to the browser: only its result is kept
        internal void Exported(string Message)
        {
            lock (_Lock)
            {
                _Choices = null;
                _ExportResult = Message;
                Move(WebTransferStage.ExportDone);
            }
        }

        internal void BeginImport()
        {
            lock (_Lock)
            {
                ClearLocked();
                Move(WebTransferStage.ImportUpload);
            }
        }

        internal void NeedsPassphrase(TransferLockedPackage Locked, DateTime Now)
        {
            lock (_Lock)
            {
                ClearLocked();
                _Locked = Locked;
                _HeldUntil = Now + HeldFor;
                Move(WebTransferStage.ImportPassphrase);
            }
        }

        // a package read (a plain one, or an encrypted one unlocked): the core's selection, every entry and secret at first
        internal void Read(TransferPackage Package, DateTime Now)
        {
            lock (_Lock)
            {
                ClearLocked();
                _Package = Package;
                _Selection = new TransferImportSelection(Package);
                _HeldUntil = Now + HeldFor;
                Move(WebTransferStage.ImportChoices);
            }
        }

        internal void Previewed(TransferPreview Preview, DateTime Now)
        {
            lock (_Lock)
            {
                _Preview = Preview;
                _Result = null;
                _HeldUntil = Now + HeldFor;
                Move(WebTransferStage.ImportPreview);
            }
        }

        // back to the import's choices (Change what is imported): the preview is no longer offered
        internal void BackToImportChoices(DateTime Now)
        {
            lock (_Lock)
            {
                _Preview = null;
                _Result = null;
                _HeldUntil = Now + HeldFor;
                Move(WebTransferStage.ImportChoices);
            }
        }

        // the preview the apply takes: given once (a second apply of the session finds none), never offered again
        internal TransferPreview? TakePreview()
        {
            lock (_Lock)
            {
                TransferPreview? Taken = _Preview;
                _Preview = null;
                return Taken;
            }
        }

        // an apply's end: its result; after a refusal the package and its choices stay (Show the preview again), else nothing
        internal void Applied(WebTransferResult Result, DateTime Now)
        {
            lock (_Lock)
            {
                _Preview = null;
                _Result = Result;
                if (!Result.CanPreviewAgain)
                {
                    _Package = null;
                    _Selection = null;
                    _Received?.Discard();
                    _Received = null;
                }
                else
                {
                    _HeldUntil = Now + HeldFor;
                }
                Move(WebTransferStage.ImportResult);
            }
        }

        // Cancel, Done, a session's end: nothing of the workflow is kept
        internal void End()
        {
            lock (_Lock)
            {
                ClearLocked();
                _Choices = null;
                _ExportResult = null;
                _After = (null, null, null);
                ClearBeam();
                Move(WebTransferStage.Start);
            }
        }

        private void ClearLocked()
        {
            _Locked = null;
            _Package = null;
            _Selection = null;
            _Preview = null;
            _Result = null;
            _Received?.Discard();
            _Received = null;
        }

        private void ClearBeam()
        {
            _BeamAddress = string.Empty;
            _BeamPort = string.Empty;
            _Destination = null;
            _LocalAddresses = Array.Empty<CampertronLibrary.function.Transfer.Beam.Flow.BeamReceiveAddress>();
            _ReceiveOnLocalNetwork = false;
            _ReceiveAddress = string.Empty;
            _ReceivePort = string.Empty;
            _WarnedAddress = null;
            _WarnedWords = null;
            _BeamKey = null;
            _BeamWords = null;
            _BeamErrors = null;
            _Spelled = false;
        }

        // ---- Beam (v0.4.0's phase 23, D154) ----

        // Send settings by Beam…: the export's choices, from the saved folder's offer
        internal void BeginBeamSend(TransferExportChoices Choices, string Port)
        {
            lock (_Lock)
            {
                ClearLocked();
                ClearBeam();
                _Choices = Choices;
                _BeamPort = Port;
                Move(WebTransferStage.BeamSendChoices);
            }
        }

        // a Beam step of a send or a receiver, with the receiver's address and port as typed when the step takes them
        internal void ToBeamStage(WebTransferStage Stage)
        {
            lock (_Lock)
            {
                Move(Stage);
            }
        }

        // where the receiving Campertron is, as chosen (D189; kept for the next pages and for Back, never saved)
        internal void Chosen(CampertronLibrary.function.Transfer.Beam.Flow.BeamDestinationKind? Kind)
        {
            lock (_Lock)
            {
                _Destination = Kind;
            }
        }

        // the receiving Campertron's address and port as typed (kept for the next page's fields; never the code)
        internal void Typed(string Address, string Port)
        {
            lock (_Lock)
            {
                _BeamAddress = Address;
                _BeamPort = Port;
            }
        }

        // the fields' problems, shown once by the next page (a later step's page shows none)
        internal void FieldErrors(WebBeamFieldErrors? Errors)
        {
            lock (_Lock)
            {
                _BeamErrors = Errors;
            }
        }

        internal WebBeamFieldErrors? TakeFieldErrors()
        {
            lock (_Lock)
            {
                WebBeamFieldErrors? Was = _BeamErrors;
                _BeamErrors = null;
                return Was;
            }
        }

        // a send began (WebBeam's key): the code went to the send and was not kept here
        internal void Sending(string Key)
        {
            lock (_Lock)
            {
                _BeamKey = Key;
                Move(WebTransferStage.BeamSending);
            }
        }

        // Receive settings by Beam…: this computer's own addresses read now (for the Local network choice), the port to start with
        internal void BeginBeamReceive(IReadOnlyList<CampertronLibrary.function.Transfer.Beam.Flow.BeamReceiveAddress> Addresses, string Port)
        {
            lock (_Lock)
            {
                ClearLocked();
                ClearBeam();
                _Choices = null;
                _ExportResult = null;
                _LocalAddresses = Addresses;
                _ReceivePort = Port;
                Move(WebTransferStage.BeamReceiveSetup);
            }
        }

        // Receive settings by Beam… in Campertron's container (D188): no address of the container is read or kept; the address
        // field starts with the proposed address the rules offered (empty without one), the host port with the default one
        internal void BeginContainerReceive(string Host, string Port)
        {
            lock (_Lock)
            {
                ClearLocked();
                ClearBeam();
                _Choices = null;
                _ExportResult = null;
                _ReceiveAddress = Host;
                _ReceivePort = Port;
                Move(WebTransferStage.BeamReceiveSetup);
            }
        }

        // a container's receive: the address whose warning the page shows from now on, with the warning's sentence (null: none)
        internal void Warned(string? Address, string? Words = null)
        {
            lock (_Lock)
            {
                _WarnedAddress = Address;
                _WarnedWords = Address == null ? null : Words;
            }
        }

        // the receiver's choices as the page sent them (kept for the page when the start is refused)
        internal void ReceiveChosen(bool LocalNetwork, string Address, string Port)
        {
            lock (_Lock)
            {
                _ReceiveOnLocalNetwork = LocalNetwork;
                _ReceiveAddress = Address;
                _ReceivePort = Port;
            }
        }

        // a receiver began listening (WebBeam's key)
        internal void Listening(string Key)
        {
            lock (_Lock)
            {
                _BeamKey = Key;
                _Spelled = false;
                _WarnedAddress = null;
                _WarnedWords = null;
                Move(WebTransferStage.BeamListening);
            }
        }

        // Spell the pairing code: the page shows it once more, character by character, while it is live
        internal void Spell()
        {
            lock (_Lock)
            {
                _Spelled = true;
                Move(_Stage);
            }
        }

        // a send's or a receiver's end that brought nothing to import: its words; the code, the key and the choices are gone
        internal void BeamEnded(WebTransferStage Stage, WebTransferResult Result)
        {
            lock (_Lock)
            {
                _Choices = null;
                _BeamKey = null;
                _Spelled = false;
                _BeamWords = Result;
                Move(Stage);
            }
        }

        // settings arrived by Beam: the import's steps, exactly as for an uploaded package that was read, with the flow's own
        // 15 minutes without use as well as the session's
        internal void Arrived(CampertronLibrary.function.Transfer.Beam.Flow.BeamReceivedPackage Received, TransferPackage Package, WebTransferResult Arrival, DateTime Now)
        {
            lock (_Lock)
            {
                ClearLocked();
                _BeamKey = null;
                _Spelled = false;
                _BeamWords = Arrival;
                _Received = Received;
                _Package = Package;
                _Selection = new TransferImportSelection(Package);
                _HeldUntil = Now + HeldFor;
                Move(WebTransferStage.ImportChoices);
            }
        }

        // a new step: a new token, so a page of the step before does nothing
        private void Move(WebTransferStage To)
        {
            _Stage = To;
            _State = WebLive.NewInstance();
        }

        public override string ToString() => "WebTransferSession " + Stage;
    }
}
