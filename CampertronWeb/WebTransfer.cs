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
        Apply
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
        private Step? _Current;
        private bool _ShuttingDown;

        internal WebTransfer(WebRefresh Refresh)
        {
            _Refresh = Refresh;
        }

        // a step may begin (none runs in this web UI and web mode is not stopping); null: refused, nothing begun
        internal Step? TryBegin(WebTransferStepKind Kind)
        {
            lock (_Lock)
            {
                if (_ShuttingDown || _Current != null)
                {
                    return null;
                }
                _Current = new Step(Kind);
                return _Current;
            }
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

        // web mode stops: no step begins any more, and the one that runs is waited for to its end (an apply is never abandoned)
        internal void Shutdown()
        {
            Step? Running;
            lock (_Lock)
            {
                _ShuttingDown = true;
                Running = _Current;
            }
            Running?.Done.Wait();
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
        ImportResult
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

        internal WebTransferStage Stage { get { lock (_Lock) { return _Stage; } } }
        // nothing waits for the user: the start, or an export's or import's result (a new export or import may begin)
        internal bool AtRest => Stage is WebTransferStage.Start or WebTransferStage.ExportDone or WebTransferStage.ImportResult;
        internal string State { get { lock (_Lock) { return _State; } } }
        internal TransferExportChoices? Choices { get { lock (_Lock) { return _Choices; } } }
        internal string? ExportResult { get { lock (_Lock) { return _ExportResult; } } }
        internal TransferLockedPackage? Locked { get { lock (_Lock) { return _Locked; } } }
        internal TransferPackage? Package { get { lock (_Lock) { return _Package; } } }
        internal TransferImportSelection? Selection { get { lock (_Lock) { return _Selection; } } }
        internal TransferPreview? Preview { get { lock (_Lock) { return _Preview; } } }
        internal WebTransferResult? Result { get { lock (_Lock) { return _Result; } } }

        // whether the page that sent an action showed this step
        internal bool IsCurrent(string? Sent)
        {
            lock (_Lock)
            {
                return Sent != null && string.Equals(Sent, _State, StringComparison.Ordinal);
            }
        }

        // an uploaded package or a preview is held past HeldFor: discarded (the start again); true when it was
        internal bool Expire(DateTime Now)
        {
            lock (_Lock)
            {
                if ((_Locked == null && _Package == null && _Preview == null) || Now < _HeldUntil)
                {
                    return false;
                }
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
