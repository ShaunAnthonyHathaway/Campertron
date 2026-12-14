using Avalonia.Threading;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.RecDotOrg.api;
using ReactiveUI.Reactive;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Campertron.ViewModels
{
    // What Settings > System > Campground data uses to refresh, wait and keep time. Production: the library's
    // RidbRefreshService, the dispatcher of the UI thread that started the refresh and the system's monotonic clock. Tests
    // replace them to control every step.
    internal sealed class RefreshSeams
    {
        internal Func<RidbRefreshRequest, IProgress<RidbRefreshProgress>?, CancellationToken, RidbRefreshResult> Run { get; init; } =
            (Request, Progress, Token) => RidbRefreshService.Run(Request, Progress, Token);
        internal TimeProvider Time { get; init; } = TimeProvider.System;
        // queues a job for the UI thread and never blocks; null: the dispatcher of the UI thread that started the refresh
        // (captured there: the worker never asks for Dispatcher.UIThread)
        internal Action<Action>? Post { get; init; }
        // a one-shot timer on the UI thread (the progress gate)
        internal Func<TimeSpan, Action, IDisposable> Delay { get; init; } = (Due, Job) => DispatcherTimer.RunOnce(Job, Due, DispatcherPriority.Background);
        // a repeating timer on the UI thread (the elapsed time)
        internal Func<TimeSpan, Action, IDisposable> Ticker { get; init; } = (Interval, Job) => DispatcherTimer.Run(() => { Job(); return true; }, Interval, DispatcherPriority.Background);
        // the last refresh in words, from General.yaml, read-only
        internal Func<string, string> LastRefreshed { get; init; } = CampgroundDataViewModel.ReadLastRefreshed;
        // The automatic restart after a successful refresh (D62), on a worker thread: the handoff, the new process and its
        // acknowledgment (AutomaticRestart). Tests replace it: no test starts a process.
        internal Func<RestartHandoff, Func<bool>, RestartAttempt> Restart { get; init; } =
            (Handoff, StillWanted) => AutomaticRestart.Run(Handoff, new RestartLaunchOptions(), StillWanted);
        // Ends this process once the new one has taken over; null: the application's desktop lifetime, and without one (the
        // designer, the headless tests) there is no automatic restart.
        internal Action? Exit { get; init; }
        // the clock of the handoff's creation time
        internal Func<DateTime> UtcNow { get; init; } = () => DateTime.UtcNow;
    }

    // What the automatic restart learns from the window (D62): MainWindow sets Capture (its normal bounds, maximized or not,
    // the tabs shown); MainWindowViewModel sets HasUnsavedChanges (an edit in Settings > Campertron or the Searches tab,
    // which a restart would lose, so there is none then).
    internal sealed class RestartHooks
    {
        internal Func<RestartCapture?>? Capture { get; set; }
        internal Func<bool> HasUnsavedChanges { get; init; } = () => false;
        // Since v0.6.0's PR 2 (PS-05): the restart waits while this is true. MainWindowViewModel sets it: Beam is on as the
        // window's close question understands it (a receiver, a send, settings that arrived and were not imported or
        // discarded), an export's write or an import's apply runs, or the window is asking about its close or closing
        internal Func<bool> HoldsRestart { get; init; } = () => false;
        // Since v0.7.0's PR C (D195 M5, D197): the web interface the application hosts is on (starting, running or stopping). The restart
        // is then skipped, never waited for: the monitoring the refresh paused starts again, and the card says to restart Campertron;
        // stopping the web interface later starts no restart
        internal Func<bool> WebInterfaceOn { get; init; } = () => false;
    }

    internal readonly record struct RestartCapture(RestartWindow? Window, RestartTopTab Tab, RestartSettingsTab SettingsTab);

    // What a refresh of the campground data does to the application's monitoring (v0.4.0's phase 4; D83 point 6, the
    // monitoring controller's rule, as in the web UI): whether it is on, its pause before the service starts (on the
    // refresh's worker thread: an action under way ends first, a running monitoring is stopped as Stop stops it; true when
    // the pause stopped a running one) and its start again afterwards, whatever the refresh's end. After a refresh that
    // restarts Campertron (D62) the new process starts it again instead (the handoff's Monitoring); this process does only
    // when the restart does not happen. Without a monitoring (a card of its own, in tests) nothing is paused.
    internal sealed class RefreshMonitoringHooks
    {
        internal Func<bool> IsActive { get; init; } = () => false;
        internal Func<bool> Pause { get; init; } = () => false;
        internal Action<bool> Resume { get; init; } = _ => { };
    }

    // Settings > System > Campground data (V011-1, decision D61; business-rules-gui.md §25): when the campground data was
    // last refreshed, and the console's "Refresh Ridb Data" as an action. Refresh campground data… shows a confirmation in
    // the card (network use, about 570 MB, several minutes, the automatic restart afterwards); nothing starts before Start
    // refresh.
    // The refresh runs on a worker thread through the library's RidbRefreshService, one at a time, owned by an operation
    // with its own ID and cancellation; every callback checks that its operation is still the current one. Progress reaches
    // the UI thread through a ProgressGate (at most ten updates a second): the stage, the bytes, files or entries where
    // their number is known, and the elapsed time; the status line, a polite live region, announces each stage and the
    // result. Cancel works until the cache step; from there the refresh finishes safely and Cancel is unavailable. The
    // Results tab's search and the refresh exclude each other (DataOperationGate), each disabled with its reason while the
    // other runs. Closing the window cancels a refresh that can still stop, and Program.Main waits for it either way
    // (App.WaitForPendingRefresh). Messages are fixed text: no path, exception message or stack trace is shown.
    // After a successful refresh Campertron restarts itself (decision D62, business-rules-gui.md §26): nothing is reloaded in
    // this process; a new one, given a one-time handoff of the window's place and size, opens at Settings > System with a
    // one-time status. If it can't (no process started or acknowledged, unsaved changes in another tab), this window stays
    // and says to restart Campertron manually; there is no second attempt.
    // Since the shared form layer (D79's PR 3) this class is the desktop GUI's run of a refresh: its worker thread, the
    // dispatcher, the timer, the automatic restart and what the view binds. The rules of asking, starting and canceling
    // (RefreshRules) and the words of the stages, the counts and the result (RefreshWording) are the library's, for the web
    // UI too; the words about the restart are this GUI's.
    public sealed class CampgroundDataViewModel : ViewModelBase
    {
        internal static readonly TimeSpan ProgressInterval = TimeSpan.FromMilliseconds(100);
        internal static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(1);

        public const string Explanation = RefreshWording.Explanation;
        // the library's confirmation, and what the desktop GUI does after a successful refresh (D62) and, since v0.4.0's phase
        // 4, with the monitoring
        public const string ConfirmationText = RefreshWording.ConfirmationBasics + " After a successful refresh Campertron restarts "
            + "automatically to load the new data and reopens at Settings > System, in the same place on the screen when the system allows it. If it can't "
            + "restart, the new data stays installed and you can restart Campertron yourself; it doesn't restart while its web interface is on. " + MonitoringPauseText;
        internal const string MonitoringPauseText = "The monitoring, if it runs, pauses while the refresh runs: it starts again by itself when Campertron has "
            + "restarted, or when the refresh has finished if Campertron doesn't restart.";
        internal const string SearchRunningReason = RefreshWording.SearchRunningReason;
        internal const string NoFoldersReason = RefreshWording.NoFoldersReason;
        internal const string FinishingText = RefreshWording.FinishingText;
        // the automatic restart (D62)
        internal const string RestartingText = "The campground data was refreshed. Restarting Campertron…";
        internal const string RestartFailedText = "The campground data was refreshed, but Campertron could not restart automatically. Restart Campertron manually to use the new data.";
        internal const string UnsavedChangesText = "The campground data was refreshed. Campertron didn't restart automatically because Settings or Searches have unsaved "
            + "changes: save or revert them, then restart Campertron to use the new data.";
        // since v0.6.0's PR 2 (PS-05): the restart waits for Beam; nothing of Beam is stopped, imported or discarded for it
        internal const string RestartWaitingText = "The campground data was refreshed. Campertron restarts by itself to use the new data, but it is waiting because Beam "
            + "needs your attention: a receiver is on, a send runs, or settings that arrived wait for you to look at them. Finish or stop Beam, and import or discard "
            + "what arrived (Settings > System > Export and Import); Campertron then restarts. Until then no search runs, and the monitoring, if the refresh paused "
            + "it, stays paused.";
        // since v0.7.0's PR C (D195 M5): no restart while the web interface is on, and a refresh of the web interface's own
        internal const string WebInterfaceOnText = "The campground data was refreshed. Campertron didn't restart automatically because its web interface is on: "
            + "close Campertron and open it again to use the new data in this window and in the web interface.";
        internal const string RefreshedByWebText = "The campground data was refreshed from the web interface. Close Campertron and open it again to use the new data "
            + "in this window and in the web interface.";
        internal const string TimestampNote = " Campertron also couldn't record the date in General.yaml, so it may refresh again when it starts.";
        internal const string RestartedText = "The campground data was refreshed and Campertron restarted successfully.";
        internal const string RestartedWithoutTimestampText = "The campground data was refreshed and Campertron restarted successfully, but it couldn't record the date "
            + "in General.yaml, so it may refresh again when it starts.";
        // after the restart, when the old process's refresh had paused a running monitoring (v0.4.0's phase 4)
        internal const string MonitoringResumedText = " The monitoring, which the refresh paused, is starting again: the Monitoring tab shows how it goes.";

        private readonly DataOperationGate _Gate;
        private readonly RefreshSeams _Seams;
        private readonly RestartHooks _Hooks;
        private readonly RefreshMonitoringHooks _Monitoring;
        private readonly Action? _Refreshed;
        private long _NextId;
        private Operation? _Current;
        private Task<RidbRefreshResult?> _PendingRefresh = Task.FromResult<RidbRefreshResult?>(null);
        private Task<RestartAttempt?> _PendingRestart = Task.FromResult<RestartAttempt?>(null);
        private RidbRefreshResult? _ShownResult;
        // read by the restart's worker (StillWanted), written on the UI thread
        private volatile bool _Detached;
        private IDisposable? _Ticker;
        private object? _TickerOwner;
        private RidbRefreshStage? _ShownStage;

        public CampgroundDataViewModel(string ConfigPath, string? CachePath, DataOperationGate Gate, Action? Refreshed)
            : this(ConfigPath, CachePath, Gate, Refreshed, new RefreshSeams())
        {
        }

        // Hooks: what the automatic restart learns from the window; Arrival: this process is the one an automatic restart
        // started (D62), and its one-time status says so. Monitoring: the application's monitoring, which a refresh pauses
        // (v0.4.0's phase 4); ArrivalResumes: the old process's refresh had paused a running one, which this process starts
        // again (its one-time status says so too).
        internal CampgroundDataViewModel(string ConfigPath, string? CachePath, DataOperationGate Gate, Action? Refreshed, RefreshSeams Seams,
            RestartHooks? Hooks = null, RestartOutcome? Arrival = null, RefreshMonitoringHooks? Monitoring = null, bool ArrivalResumes = false)
        {
            this.ConfigPath = ConfigPath;
            this.CachePath = CachePath;
            _Gate = Gate;
            _Refreshed = Refreshed;
            _Seams = Seams;
            _Hooks = Hooks ?? new RestartHooks();
            _Monitoring = Monitoring ?? new RefreshMonitoringHooks();
            _LastRefreshedText = Seams.LastRefreshed(ConfigPath);
            if (Arrival is RestartOutcome Arrived)
            {
                _StatusText = (Arrived == RestartOutcome.Refreshed ? RestartedText : RestartedWithoutTimestampText) + (ArrivalResumes ? MonitoringResumedText : string.Empty);
                _ResultKind = Arrived == RestartOutcome.Refreshed ? RefreshResultKind.Success : RefreshResultKind.Warning;
            }
            RefreshCommand = new RelayCommand(RequestRefresh, () => CanRequest);
            StartCommand = new RelayCommand(Start, () => IsConfirming && CanBegin);
            BackCommand = new RelayCommand(Back, () => IsConfirming);
            CancelCommand = new RelayCommand(Cancel, () => CanCancel);
            Gate.Changed += GateChanged;
        }

        // the folders Load.GetConfig prepared (never shown here)
        public string ConfigPath { get; }
        public string? CachePath { get; }
        public bool PathsAvailable => Path.IsPathFullyQualified(ConfigPath) && CachePath != null && Path.IsPathFullyQualified(CachePath);

        // ---- the last refresh ----

        private string _LastRefreshedText;
        // General.yaml's lastRidbDataRefresh in words, as the current configuration shows it ("unknown" when it can't be read)
        public string LastRefreshedText
        {
            get => _LastRefreshedText;
            private set => this.RaiseAndSetIfChanged(ref _LastRefreshedText, value);
        }

        // how often the last refresh was read (tests)
        internal int Reads { get; private set; } = 1;

        // Settings > System is shown, or the window is activated while it is shown: General.yaml is read again (another
        // program, the console or Settings > Campertron may have changed it)
        public void Show()
        {
            if (_Detached)
            {
                return;
            }
            ReadLastRefreshed();
            RefreshCommands();
        }

        private void ReadLastRefreshed()
        {
            Reads++;
            LastRefreshedText = _Seams.LastRefreshed(ConfigPath);
        }

        // the library's words, which the web UI's system page shows too (D99)
        internal static string ReadLastRefreshed(string ConfigPath) => CurrentConfiguration.LastRefreshed(ConfigPath, DateTime.UtcNow, CultureInfo.CurrentCulture);

        // ---- asking ----

        public RelayCommand RefreshCommand { get; }
        public RelayCommand StartCommand { get; }
        public RelayCommand BackCommand { get; }
        public RelayCommand CancelCommand { get; }

        private bool _IsConfirming;
        // the confirmation is shown in the card
        public bool IsConfirming
        {
            get => _IsConfirming;
            private set
            {
                this.RaiseAndSetIfChanged(ref _IsConfirming, value);
                this.RaisePropertyChanged(nameof(ShowsRefreshButton));
            }
        }

        public bool CanRequest => RefreshRules.CanRequest(_Detached, _Current != null, FollowsUp, IsConfirming, PathsAvailable, _Gate.Current == DataOperation.None && !IsImportApplying());
        private bool CanBegin => RefreshRules.CanBegin(_Detached, _Current != null, FollowsUp, PathsAvailable, _Gate.Current == DataOperation.None && !IsImportApplying());
        // a successful refresh is followed by its restart: under way, or waiting for Beam (PS-05)
        private bool FollowsUp => IsRestarting || IsRestartWaiting;

        // v0.4.0's phase 18 (D138; v0.4.0-settings-transfer.md §Monitoring, refresh, search and editor coordination): a refresh is
        // not started while Export and Import applies an import in this window (MainWindowViewModel sets it), and the card says
        // why; the apply in turn is refused while a refresh runs
        internal Func<bool> IsImportApplying { get; set; } = () => false;
        internal void ImportApplyingChanged() => RefreshCommands();
        public bool ShowsRefreshButton => !IsConfirming && !IsRunning && !FollowsUp;

        private bool _IsRestartWaiting;
        // Since v0.6.0's PR 2 (PS-05): the refresh succeeded and the restart waits because Beam needs the user's attention
        // (RestartHooks.HoldsRestart). Not IsRestarting: an import of what arrived may still be applied, and the window's
        // close asks its questions as always. No Refresh and no search meanwhile (the gate stays held)
        public bool IsRestartWaiting
        {
            get => _IsRestartWaiting;
            private set
            {
                this.RaiseAndSetIfChanged(ref _IsRestartWaiting, value);
                this.RaisePropertyChanged(nameof(ShowsRefreshButton));
            }
        }

        private bool _IsRestarting;
        // the refresh succeeded and Campertron is restarting (D62): no Refresh, no Cancel, the gate still held
        public bool IsRestarting
        {
            get => _IsRestarting;
            private set
            {
                this.RaiseAndSetIfChanged(ref _IsRestarting, value);
                this.RaisePropertyChanged(nameof(ShowsRefreshButton));
            }
        }

        // why Refresh campground data… (or Start refresh, in the confirmation) can't be used now, or null
        public string? UnavailableReason => RefreshRules.UnavailableReason(_Current != null, FollowsUp, PathsAvailable, _Gate.Current == DataOperation.Search)
            ?? (_Current == null && !FollowsUp && IsImportApplying() ? DesktopTransferWording.RefreshWhileImporting : null);
        public bool HasUnavailableReason => UnavailableReason != null;

        // Refresh campground data…: the confirmation, nothing else
        public void RequestRefresh()
        {
            if (!CanRequest)
            {
                return;
            }
            IsConfirming = true;
            RefreshCommands();
        }

        // Back (or Escape) in the confirmation: nothing starts
        public void Back()
        {
            if (!IsConfirming)
            {
                return;
            }
            IsConfirming = false;
            RefreshCommands();
        }

        // ---- running ----

        private bool _IsRunning;
        public bool IsRunning
        {
            get => _IsRunning;
            private set
            {
                this.RaiseAndSetIfChanged(ref _IsRunning, value);
                this.RaisePropertyChanged(nameof(ShowsRefreshButton));
                this.RaisePropertyChanged(nameof(ShowsProgressDetails));
            }
        }

        private bool _IsCancellable;
        // the refresh can still stop (until the cache step)
        public bool IsCancellable
        {
            get => _IsCancellable;
            private set
            {
                this.RaiseAndSetIfChanged(ref _IsCancellable, value);
                this.RaisePropertyChanged(nameof(IsFinishing));
            }
        }
        // past the cache step: the refresh installs, checks and records to its end
        public bool IsFinishing => RefreshRules.IsFinishing(IsRunning, IsCancellable);

        private bool _IsCanceling;
        public bool IsCanceling
        {
            get => _IsCanceling;
            private set
            {
                this.RaiseAndSetIfChanged(ref _IsCanceling, value);
                this.RaisePropertyChanged(nameof(CancelLabel));
            }
        }
        public bool CanCancel => RefreshRules.CanCancel(_Current != null, _Current?.CancelRequested == true, IsCancellable);
        public string CancelLabel => RefreshWording.CancelLabel(IsCanceling);

        // the task of the latest refresh; Program.Main waits for it after the window closed (it never faults)
        internal Task<RidbRefreshResult?> PendingRefresh => _PendingRefresh;
        // the current refresh's ID, or 0 (tests)
        internal long CurrentRefreshId => _Current?.Id ?? 0;
        internal bool IsDetached => _Detached;

        // Start refresh, in the confirmation
        public void Start()
        {
            if (!IsConfirming || !CanBegin)
            {
                return;
            }
            if (!_Gate.TryEnter(DataOperation.Refresh))
            {
                RefreshCommands();
                return;
            }
            IsConfirming = false;
            Action<Action> Post = _Seams.Post ?? UiPost();
            var Op = new Operation(++_NextId, _Seams.Time.GetTimestamp());
            Op.Gate = new ProgressGate<RidbRefreshProgress>(P => P.Sequence, P => ApplyProgress(Op, P), Post, _Seams.Delay, _Seams.Time, ProgressInterval);
            _Current = Op;
            _ShownStage = null;
            ResultKind = RefreshResultKind.None;
            NeedsManualRestart = false;
            IsRunning = true;
            IsCancellable = true;
            IsCanceling = false;
            StageText = StageName(RidbRefreshStage.AcquiringLock);
            CountText = null;
            ElapsedText = ResultText.Elapsed(TimeSpan.Zero);
            SetBar(true, 0, 1);
            // v0.4.0's phase 4: a monitoring that is on pauses first (a check that is sending finishes first), which the
            // status says until the refresh's first stage
            RefreshMonitoringHooks Monitoring = _Monitoring;
            StatusText = Monitoring.IsActive() ? RefreshWording.PausingMonitoring : RefreshWording.Refreshing(StageText);
            StartTicker();
            RefreshCommands();

            var Request = new RidbRefreshRequest(ConfigPath, CachePath!);
            RefreshSeams Seams = _Seams;
            CancellationToken Token = Op.Token;
            ProgressGate<RidbRefreshProgress> Gate = Op.Gate;
            // a background thread of its own (never a foreground thread: Program.Main keeps the process alive for it): the
            // monitoring's pause (the monitoring reads the cache folder the refresh clears, D83 point 6), then the service,
            // unless the refresh was canceled meanwhile
            Task<RidbRefreshResult?> Work = Task.Factory.StartNew<RidbRefreshResult?>(() =>
            {
                Op.ResumesMonitoring = PauseMonitoring(Monitoring);
                return Token.IsCancellationRequested ? Canceled(Seams, Op) : Execute(Seams, Request, Gate, Token);
            }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            _PendingRefresh = Work;
            Work.ContinueWith(Done =>
            {
                RidbRefreshResult Result = Done.Result ?? Unexpected(null);
                Op.Dispose();
                Post(() => Complete(Op, Result));
            }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
        }

        // the dispatcher of this (the UI) thread, for the worker's posts
        private static Action<Action> UiPost()
        {
            Dispatcher Ui = Dispatcher.UIThread;
            return Job => Ui.Post(Job, DispatcherPriority.Background);
        }

        // the worker: the service never throws for an outcome; anything else becomes Unexpected, by type only
        private static RidbRefreshResult Execute(RefreshSeams Seams, RidbRefreshRequest Request, IProgress<RidbRefreshProgress> Progress, CancellationToken Token)
        {
            try
            {
                return Seams.Run(Request, Progress, Token);
            }
            catch (Exception ex)
            {
                return Unexpected(ex);
            }
        }

        private static RidbRefreshResult Unexpected(Exception? ex) =>
            new RidbRefreshResult(RidbRefreshOutcome.Unexpected, RidbRefreshStage.AcquiringLock, false, null, TimeSpan.Zero, RidbRefreshResult.NoProblems, null, ex, false);

        // canceled while the monitoring paused: the service never started, nothing changed
        private static RidbRefreshResult Canceled(RefreshSeams Seams, Operation Op) =>
            new RidbRefreshResult(RidbRefreshOutcome.Canceled, RidbRefreshStage.AcquiringLock, false, null, Seams.Time.GetElapsedTime(Op.Started), RidbRefreshResult.NoProblems,
                null, null, true);

        // the monitoring's pause, on the refresh's worker thread; it never fails the refresh (a monitoring that can't be
        // paused is not running)
        private static bool PauseMonitoring(RefreshMonitoringHooks Monitoring)
        {
            try
            {
                return Monitoring.Pause();
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return false;
            }
        }

        // the monitoring the refresh paused starts again in this process (once for a refresh), whatever the refresh's end:
        // unless an automatic restart hands that on to the new process
        private void ResumeMonitoring(Operation Op)
        {
            if (Op.MonitoringResumed)
            {
                return;
            }
            Op.MonitoringResumed = true;
            try
            {
                _Monitoring.Resume(Op.ResumesMonitoring);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                //the controller's start is its own: its view says how it went
            }
        }

        // Cancel: the refresh stops at its next checkpoint and removes what it downloaded; safe to repeat
        public void Cancel()
        {
            Operation? Op = _Current;
            if (Op == null || Op.CancelRequested || !IsCancellable)
            {
                return;
            }
            Op.Cancel();
            IsCanceling = true;
            StatusText = RefreshWording.CancelingText;
            RefreshCommands();
        }

        // The window closed: no later callback changes anything. A refresh that can still stop is canceled (the token is not
        // read from the cache step on, so one that is installing finishes). The UI thread never waits for it; Program.Main
        // waits for it after the window has closed.
        public void Detach()
        {
            _Detached = true;
            _Gate.Changed -= GateChanged;
            Operation? Op = _Current;
            Op?.Cancel();
            Op?.Gate?.Close();
            // a restart that waited for Beam never happens now: an ordinary close
            _Waiting = null;
            StopTicker();
        }

        private bool IsCurrent(Operation Op) => !_Detached && ReferenceEquals(Op, _Current);

        // a progress snapshot, on the UI thread (at most ten a second)
        private void ApplyProgress(Operation Op, RidbRefreshProgress Snapshot)
        {
            if (!IsCurrent(Op))
            {
                return;
            }
            bool StageChanged = _ShownStage != Snapshot.Stage;
            _ShownStage = Snapshot.Stage;
            IsCancellable = Snapshot.CanCancel;
            StageText = StageName(Snapshot.Stage);
            CountText = Count(Snapshot);
            // a bar where the total is known, indeterminate where nothing is counted, else as it is (RefreshWording.Bar)
            if (RefreshWording.Bar(Snapshot) is (bool Indeterminate, double Value, double Maximum))
            {
                SetBar(Indeterminate, Value, Maximum);
            }
            if (StageChanged)
            {
                // a polite announcement for each stage (never for each byte); after a cancel only the finishing stages
                if (!Snapshot.CanCancel)
                {
                    StatusText = RefreshWording.Finishing(StageText, Op.CancelRequested);
                }
                else if (!Op.CancelRequested)
                {
                    StatusText = RefreshWording.Refreshing(StageText);
                }
            }
            ElapsedText = ResultText.Elapsed(_Seams.Time.GetElapsedTime(Op.Started));
            RefreshCommands();
        }

        // the refresh ended, on the UI thread: its result replaces the progress at once
        private void Complete(Operation Op, RidbRefreshResult Result)
        {
            // a successful refresh restarts Campertron (D62): the gate stays held until the restart has failed or this
            // process ends, so no search starts meanwhile
            bool Restarts = IsCurrent(Op) && Result.Installed
                && (Result.Outcome == RidbRefreshOutcome.Refreshed || Result.Outcome == RidbRefreshOutcome.RefreshedWithoutTimestamp);
            if (!Restarts && (ReferenceEquals(Op, _Current) || _Current == null))
            {
                _Gate.Leave(DataOperation.Refresh);
            }
            // v0.4.0's phase 4: the monitoring the refresh paused starts again now, unless the restart hands it on (D62)
            if (!Restarts)
            {
                ResumeMonitoring(Op);
            }
            if (!IsCurrent(Op))
            {
                return;
            }
            Op.Gate?.Close();
            _Current = null;
            StopTicker();
            ElapsedText = ResultText.Elapsed(_Seams.Time.GetElapsedTime(Op.Started));
            IsRunning = false;
            IsCancellable = false;
            IsCanceling = false;
            CountText = null;
            SetBar(false, 1, 1);
            (RefreshResultKind Kind, string Text) = Describe(Result);
            LastResult = Result;
            _ShownResult = Result;
            ResultKind = Kind;
            if (!Restarts)
            {
                StatusText = RefreshWording.Finished(Text, ElapsedText);
            }
            if (Result.Installed)
            {
                // the date in this card and in the current configuration, and the General editor (a clean one reloads, one
                // with unsaved changes shows the change as a conflict); the tabs keep the data they show until the restart
                ReadLastRefreshed();
                _Refreshed?.Invoke();
            }
            if (Restarts)
            {
                BeginRestart(Result, Op);
            }
            RefreshCommands();
        }

        // the last result (tests)
        internal RidbRefreshResult? LastResult { get; private set; }

        // ---- the automatic restart (D62) ----

        // the last restart attempt and why it ended (tests and diagnostics)
        internal RestartAttempt? LastRestart { get; private set; }
        // the latest restart's worker (tests); it never faults
        internal Task<RestartAttempt?> PendingRestart => _PendingRestart;

        // On the UI thread, right after a successful refresh: capture the window, then hand off and start the new process on
        // a worker thread. Not when another tab has unsaved changes (a restart would lose them) and not without a desktop
        // lifetime to end this process with.
        // Since v0.4.0's phase 4 the handoff also says whether the refresh paused a running monitoring, which the new process
        // starts again; when the restart does not happen this process starts it again (EndRestart).
        // Since v0.6.0's PR 2 (PS-05) it waits while Beam needs the user's attention (RestartHooks.HoldsRestart): the card says
        // why, nothing of Beam is stopped, applied, discarded or written, and each second it looks again (WaitingTick); once
        // nothing holds it, the restart goes on from here, with every check above made again.
        private void BeginRestart(RidbRefreshResult Result, Operation Op)
        {
            RestartOutcome Outcome = Result.Outcome == RidbRefreshOutcome.Refreshed ? RestartOutcome.Refreshed : RestartOutcome.RefreshedWithoutTimestamp;
            string Note = Outcome == RestartOutcome.Refreshed ? string.Empty : TimestampNote;
            if (_Hooks.HasUnsavedChanges())
            {
                EndWaiting();
                EndRestart(Op, new RestartAttempt(RestartAttemptStatus.Unavailable, "UnsavedChanges"), UnsavedChangesText + Note + " Elapsed " + ElapsedText + ".", RefreshResultKind.Warning);
                return;
            }
            // v0.7.0's PR C (D195 M5): the web interface is on, so no restart, now or later (also when the restart waited for Beam)
            if (_Hooks.WebInterfaceOn())
            {
                EndWaiting();
                EndRestart(Op, new RestartAttempt(RestartAttemptStatus.Unavailable, "WebInterfaceOn"), WebInterfaceOnText + Note + " Elapsed " + ElapsedText + ".", RefreshResultKind.Warning);
                return;
            }
            Action? Exit = _Seams.Exit ?? ApplicationExit();
            if (Exit == null)
            {
                EndWaiting();
                EndRestart(Op, new RestartAttempt(RestartAttemptStatus.Unavailable, "NoDesktopLifetime"), RestartFailedText + Note + " Elapsed " + ElapsedText + ".", RefreshResultKind.Warning);
                return;
            }
            if (_Hooks.HoldsRestart())
            {
                if (_Waiting == null)
                {
                    _Waiting = (Result, Op);
                    IsRestartWaiting = true;
                    ResultKind = RefreshResultKind.Warning;
                    StatusText = RestartWaitingText + Note;
                    StartTicker();
                }
                return;
            }
            EndWaiting();
            RestartCapture? Capture = _Hooks.Capture?.Invoke();
            var Handoff = new RestartHandoff(_Seams.UtcNow(), Outcome, Capture?.Window, Capture?.Tab ?? RestartTopTab.Settings, Capture?.SettingsTab ?? RestartSettingsTab.System,
                Op.ResumesMonitoring);
            IsRestarting = true;
            StatusText = (Result.CancelRequested ? RefreshWording.FinishedAfterCancel : string.Empty) + RestartingText;
            Action<Action> Post = _Seams.Post ?? UiPost();
            RefreshSeams Seams = _Seams;
            Task<RestartAttempt?> Work = Task.Factory.StartNew<RestartAttempt?>(() =>
            {
                try
                {
                    return Seams.Restart(Handoff, () => !_Detached);
                }
                catch (Exception ex)
                {
                    return new RestartAttempt(RestartAttemptStatus.LaunchFailed, ex.GetType().Name);
                }
            }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            _PendingRestart = Work;
            Work.ContinueWith(Done => Post(() => RestartEnded(Op, Done.Result ?? new RestartAttempt(RestartAttemptStatus.LaunchFailed), Exit, Note)),
                CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
        }

        // the restart's end, on the UI thread: acknowledged, this process ends; otherwise it stays, says so and frees the gate
        private void RestartEnded(Operation Op, RestartAttempt Attempt, Action Exit, string Note)
        {
            LastRestart = Attempt;
            if (_Detached)
            {
                // the window closed meanwhile: an ordinary close (the new process, if one started, carries on alone)
                return;
            }
            if (Attempt.Succeeded)
            {
                Exit();
                return;
            }
            EndRestart(Op, Attempt, RestartFailedText + Note + " Elapsed " + ElapsedText + ".", RefreshResultKind.Warning);
        }

        // ---- the restart that waits for Beam (v0.6.0's PR 2, PS-05) ----

        private (RidbRefreshResult Result, Operation Op)? _Waiting;

        // each second while the restart waits (and from the tests): once nothing holds it, the restart goes on
        internal void WaitingTick()
        {
            if (_Detached || _Waiting is not (RidbRefreshResult Result, Operation Op))
            {
                return;
            }
            if (_Hooks.HoldsRestart())
            {
                return;
            }
            BeginRestart(Result, Op);
            RefreshCommands();
        }

        private void EndWaiting()
        {
            if (_Waiting is (RidbRefreshResult Result, Operation _))
            {
                _Waiting = null;
                IsRestartWaiting = false;
                // the refresh's own kind again (the wait showed a warning); what follows says its own
                ResultKind = Describe(Result).Kind;
                StopTicker();
            }
        }

        // no restart: this window stays, and the monitoring the refresh paused starts again in this process (v0.4.0's phase 4)
        private void EndRestart(Operation Op, RestartAttempt Attempt, string Text, RefreshResultKind Kind)
        {
            LastRestart = Attempt;
            ResumeMonitoring(Op);
            System.Diagnostics.Trace.TraceWarning("Campertron: no automatic restart after the refresh (" + Attempt.Status + (Attempt.Detail == null ? string.Empty : ", " + Attempt.Detail) + ").");
            IsRestarting = false;
            NeedsManualRestart = true;
            _Gate.Leave(DataOperation.Refresh);
            ResultKind = Kind;
            StatusText = Text;
            RefreshCommands();
        }

        // the running application's way to end (its classic desktop lifetime), or null
        private static Action? ApplicationExit()
        {
            if (Avalonia.Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime Desktop)
            {
                return () => Desktop.Shutdown(0);
            }
            return null;
        }

        // v0.7.0's PR C (D195 M5, D197): a refresh the web interface started has installed new data (on the UI thread). Nothing reloads
        // here either: the date is read again (this card, the current configuration, the General editor) and, unless this card is running
        // or following up a refresh of its own, its status says to restart Campertron. Nothing restarts by itself
        internal void RefreshedByWebInterface()
        {
            if (_Detached)
            {
                return;
            }
            ReadLastRefreshed();
            _Refreshed?.Invoke();
            if (_Current == null && !FollowsUp)
            {
                ResultKind = RefreshResultKind.Warning;
                NeedsManualRestart = true;
                StatusText = RefreshedByWebText;
            }
            RefreshCommands();
        }

        // whether this result was shown in the window (Program.Main reports one that ended after the window closed)
        internal bool WasShown(RidbRefreshResult Result) => ReferenceEquals(Result, _ShownResult);

        // ---- the words ----

        // the library's words (RefreshWording), under the names this class always had
        internal static string StageName(RidbRefreshStage Stage) => RefreshWording.StageName(Stage);

        internal static string? Count(RidbRefreshProgress Snapshot) => RefreshWording.Count(Snapshot);

        // the result in words, by its kind; a success restarts Campertron (D62), and the card then shows the restart's words
        // instead
        internal static (RefreshResultKind Kind, string Text) Describe(RidbRefreshResult Result) => RefreshWording.Describe(Result);

        // ---- progress and status ----

        private string? _StatusText;
        // the card's status line, a polite live region: each stage, then the result
        public string? StatusText
        {
            get => _StatusText;
            private set
            {
                this.RaiseAndSetIfChanged(ref _StatusText, value);
                this.RaisePropertyChanged(nameof(HasStatus));
            }
        }
        public bool HasStatus => StatusText != null;

        private RefreshResultKind _ResultKind;
        public RefreshResultKind ResultKind
        {
            get => _ResultKind;
            private set
            {
                this.RaiseAndSetIfChanged(ref _ResultKind, value);
                this.RaisePropertyChanged(nameof(ResultIsError));
                this.RaisePropertyChanged(nameof(ResultSeverity));
            }
        }
        // the status line shows a failure (its words say so too)
        public bool ResultIsError => ResultKind == RefreshResultKind.Failure;
        // the status line's severity, by the rule the web UI's system page has for a refresh's result: a failure is an error; a
        // warning is a warning (the data was refreshed but the restart did not happen, or waits for Beam, PS-05); anything else
        // is information. Since v0.6.0's PR 4 (PS-16): until then the card showed a warning as information
        public string ResultSeverity => ResultKind == RefreshResultKind.Failure ? MessageSeverity.Error
            : ResultKind == RefreshResultKind.Warning ? MessageSeverity.Warning : MessageSeverity.Info;

        private bool _NeedsManualRestart;
        // the data was refreshed but Campertron didn't restart automatically: the user restarts it to use the new data (D62)
        public bool NeedsManualRestart
        {
            get => _NeedsManualRestart;
            private set => this.RaiseAndSetIfChanged(ref _NeedsManualRestart, value);
        }

        private string? _StageText;
        public string? StageText
        {
            get => _StageText;
            private set
            {
                this.RaiseAndSetIfChanged(ref _StageText, value);
                RaiseDetails();
            }
        }
        private string? _CountText;
        public string? CountText
        {
            get => _CountText;
            private set
            {
                this.RaiseAndSetIfChanged(ref _CountText, value);
                RaiseDetails();
            }
        }
        private string? _ElapsedText;
        public string? ElapsedText
        {
            get => _ElapsedText;
            private set
            {
                this.RaiseAndSetIfChanged(ref _ElapsedText, value);
                RaiseDetails();
            }
        }
        // the counts and the elapsed time, in one line (not a live region: the status line announces the stages)
        public string ProgressDetails => RefreshWording.ProgressDetails(CountText, ElapsedText);
        public bool ShowsProgressDetails => IsRunning && ProgressDetails.Length > 0;

        private void RaiseDetails()
        {
            this.RaisePropertyChanged(nameof(ProgressDetails));
            this.RaisePropertyChanged(nameof(ShowsProgressDetails));
        }

        private bool _ProgressIsIndeterminate = true;
        public bool ProgressIsIndeterminate
        {
            get => _ProgressIsIndeterminate;
            private set => this.RaiseAndSetIfChanged(ref _ProgressIsIndeterminate, value);
        }
        private double _ProgressValue;
        public double ProgressValue
        {
            get => _ProgressValue;
            private set => this.RaiseAndSetIfChanged(ref _ProgressValue, value);
        }
        private double _ProgressMaximum = 1;
        public double ProgressMaximum
        {
            get => _ProgressMaximum;
            private set => this.RaiseAndSetIfChanged(ref _ProgressMaximum, value);
        }

        private void SetBar(bool Indeterminate, double Value, double Maximum)
        {
            ProgressIsIndeterminate = Indeterminate;
            ProgressMaximum = Math.Max(1, Maximum);
            ProgressValue = Math.Min(Value, ProgressMaximum);
        }

        // ---- the elapsed time ----

        private void StartTicker()
        {
            if (_Ticker == null && !_Detached)
            {
                object Owner = new object();
                _TickerOwner = Owner;
                _Ticker = _Seams.Ticker(TickInterval, () =>
                {
                    if (ReferenceEquals(Owner, _TickerOwner))
                    {
                        Tick();
                    }
                });
            }
        }

        private void StopTicker()
        {
            _TickerOwner = null;
            _Ticker?.Dispose();
            _Ticker = null;
        }

        // every second while a refresh runs
        internal void Tick()
        {
            if (!_Detached && _Current == null && _Waiting != null)
            {
                // since v0.6.0's PR 2 (PS-05): the restart waits for Beam, and looks again
                WaitingTick();
                return;
            }
            if (_Detached || _Current == null)
            {
                StopTicker();
                return;
            }
            ElapsedText = ResultText.Elapsed(_Seams.Time.GetElapsedTime(_Current.Started));
        }

        private void GateChanged()
        {
            RefreshCommands();
        }

        private void RefreshCommands()
        {
            RefreshCommand.Refresh();
            StartCommand.Refresh();
            BackCommand.Refresh();
            CancelCommand.Refresh();
            this.RaisePropertyChanged(nameof(CanRequest));
            this.RaisePropertyChanged(nameof(CanCancel));
            this.RaisePropertyChanged(nameof(UnavailableReason));
            this.RaisePropertyChanged(nameof(HasUnavailableReason));
            this.RaisePropertyChanged(nameof(IsFinishing));
        }

        // One refresh: its ID, cancellation, progress gate and start time. The token is handed to the worker before anything
        // can cancel or dispose it; Cancel and Dispose are serialized, so a late Cancel is harmless.
        private sealed class Operation
        {
            private readonly object _Lock = new object();
            private readonly CancellationTokenSource _Cts = new CancellationTokenSource();
            private bool _Disposed;

            internal Operation(long Id, long Started)
            {
                this.Id = Id;
                this.Started = Started;
                Token = _Cts.Token;
            }

            internal long Id { get; }
            internal long Started { get; }
            internal CancellationToken Token { get; }
            internal ProgressGate<RidbRefreshProgress>? Gate { get; set; }
            internal bool CancelRequested { get; private set; }
            // the refresh's pause stopped a running monitoring (written by the worker before the refresh ends, read on the UI
            // thread after it), and whether it was started again since
            internal bool ResumesMonitoring { get => Volatile.Read(ref _ResumesMonitoring); set => Volatile.Write(ref _ResumesMonitoring, value); }
            private bool _ResumesMonitoring;
            internal bool MonitoringResumed { get; set; }

            internal void Cancel()
            {
                lock (_Lock)
                {
                    CancelRequested = true;
                    if (_Disposed)
                    {
                        return;
                    }
                    try
                    {
                        _Cts.Cancel();
                    }
                    catch (AggregateException)
                    {
                        // a registration threw; the token is canceled anyway
                    }
                }
            }

            // after the refresh has ended (its worker no longer uses the token)
            internal void Dispose()
            {
                lock (_Lock)
                {
                    if (!_Disposed)
                    {
                        _Disposed = true;
                        _Cts.Dispose();
                    }
                }
            }
        }
    }
}
