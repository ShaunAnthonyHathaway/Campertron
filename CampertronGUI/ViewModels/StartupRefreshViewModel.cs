using CampertronLibrary.function.Forms;
using ReactiveUI.Reactive;
using System;
using System.Threading;

namespace Campertron.ViewModels
{
    // The automatic refresh of the campground data at the desktop GUI's start (v0.6.0's PR 2, PS-02; decision D-A of D180;
    // business-rules-gui.md §25): General.yaml's autoRefresh is honored at the desktop GUI's start as before, and since this
    // pull request the window shows it, lets the user cancel it, and goes on when it does not finish.
    //  - Whether a refresh is due is Load.GetConfig's decision, unchanged (the database existed, autoRefresh is on, the
    //    interval has passed). It then calls Run here, on the startup's worker thread, instead of the console's adapter:
    //    the library's refresh service on the same folders (the shared layer's StartRefresh), with nothing written
    //    to a console and no key waited for.
    //  - While it runs, the startup's card says so in the shared words (RefreshWording: the stage, the counts where their
    //    total is known), a polite live region. Cancel works as the manual refresh's does: until the cache step, the first
    //    change a stop could not undo; from there the refresh finishes and Cancel is unavailable. The window's close cancels
    //    one that can still stop (Program.Main waits for the startup either way).
    //  - However it ends, the startup goes on: with the refreshed data after a success, else with the campground data that
    //    was installed (only a successful installation changes it). A refresh that did not finish, was canceled or ended
    //    with a warning leaves a notice above the tabs, in fixed words (the refresh's own result, never a path or an
    //    exception's message), until it is dismissed. Nothing is retried: at most one automatic refresh in a process, so
    //    Try again after another failure of the startup never downloads again.
    // Every member but Run is used on the UI thread; Run posts to it.
    public sealed class StartupRefreshViewModel : ViewModelBase
    {
        internal static readonly TimeSpan ProgressInterval = TimeSpan.FromMilliseconds(100);

        // the startup card's words while it runs
        public const string RunningHeading = "Refreshing the campground data automatically…";
        public const string Explanation = "The automatic refresh of the campground data is on and the data is due for a refresh, so Campertron downloads Recreation.gov's export "
            + "(about 570 MB) and builds a new campground database before it opens. This can take several minutes. You can cancel until the new data is being installed; "
            + "Campertron then opens with the campground data it has.";
        public const string CancelName = "Cancel the automatic refresh";
        public const string CancelHelp = "Stop the automatic refresh; the campground data stays as it is and Campertron opens with it. Unavailable once the new data is being installed";
        // the notice after it, above the tabs
        public const string DismissLabel = "Dismiss";
        public const string DismissHelp = "Hide this message about the automatic refresh of the campground data";
        internal const string NotFinished = "The automatic refresh of the campground data at this start did not finish. ";
        internal const string WentOn = " Campertron opened with the campground data it already had. To refresh it yourself, use Settings > System > Campground data.";
        internal const string CanceledText = "The automatic refresh of the campground data at this start was canceled. The campground data was not changed: Campertron opened "
            + "with the campground data it already had.";
        internal const string EndedWith = "The automatic refresh of the campground data at this start: ";

        private readonly RefreshSeams _Seams;
        private Operation? _Current;
        // the refresh that runs, from the moment its worker made it (read by Detach, which may come before Began)
        private Operation? _Pending;
        private int _Ran;
        // written on the UI thread, read by the worker
        private volatile bool _Detached;
        private RidbRefreshStage? _ShownStage;

        internal StartupRefreshViewModel(RefreshSeams Seams)
        {
            _Seams = Seams;
            CancelCommand = new RelayCommand(Cancel, () => CanCancel);
            DismissCommand = new RelayCommand(Dismiss, () => HasNotice);
        }

        // ---- the startup's worker thread ----

        // The start's automatic refresh, called by Load.GetConfig on the startup's worker thread when one is due. Post queues a
        // job for the UI thread that began the startup and never blocks. Returns when the refresh has ended, however it ended;
        // it never throws. At most once in a process: a later attempt of the startup (Try again) runs none
        internal void Run(CampertronInternalConfig Config, Action<Action> Post)
        {
            if (Interlocked.Exchange(ref _Ran, 1) != 0)
            {
                return;
            }
            var Op = new Operation();
            Op.Gate = new ProgressGate<RidbRefreshProgress>(P => P.Sequence, P => ApplyProgress(Op, P), Post, _Seams.Delay, _Seams.Time, ProgressInterval);
            Volatile.Write(ref _Pending, Op);
            if (_Detached)
            {
                // the window closed before the refresh began: it stops at its first checkpoint
                Op.Cancel();
            }
            Post(() => Began(Op));
            RidbRefreshResult Result = StartRefresh.Run(Config, Op.Gate, Op.Token, _Seams.Run);
            Volatile.Write(ref _Pending, null);
            Op.Dispose();
            Post(() => Ended(Op, Result));
        }

        // how often an automatic refresh ran in this process (tests): 0 or 1
        internal int Runs => Volatile.Read(ref _Ran);
        // the result of the one that ran (tests)
        internal RidbRefreshResult? LastResult { get; private set; }

        // ---- the UI thread ----

        private void Began(Operation Op)
        {
            if (_Detached)
            {
                return;
            }
            _Current = Op;
            _ShownStage = null;
            IsCancellable = true;
            IsCanceling = Op.CancelRequested;
            CountText = null;
            StatusText = RefreshWording.Refreshing(RefreshWording.StageName(RidbRefreshStage.AcquiringLock));
            IsRunning = true;
            RefreshCommands();
        }

        // a progress snapshot (at most ten a second): each stage is said once, the counts as they come
        private void ApplyProgress(Operation Op, RidbRefreshProgress Snapshot)
        {
            if (_Detached || !ReferenceEquals(Op, _Current))
            {
                return;
            }
            bool StageChanged = _ShownStage != Snapshot.Stage;
            _ShownStage = Snapshot.Stage;
            IsCancellable = Snapshot.CanCancel;
            CountText = RefreshWording.Count(Snapshot);
            if (StageChanged)
            {
                string Stage = RefreshWording.StageName(Snapshot.Stage);
                if (!Snapshot.CanCancel)
                {
                    StatusText = RefreshWording.Finishing(Stage, Op.CancelRequested);
                }
                else if (!Op.CancelRequested)
                {
                    StatusText = RefreshWording.Refreshing(Stage);
                }
            }
            RefreshCommands();
        }

        private void Ended(Operation Op, RidbRefreshResult Result)
        {
            Op.Gate?.Close();
            LastResult = Result;
            if (ReferenceEquals(Op, _Current))
            {
                _Current = null;
            }
            IsRunning = false;
            IsCancellable = false;
            IsCanceling = false;
            CountText = null;
            StatusText = null;
            if (!_Detached && Notice(Result) is (string Severity, string Text))
            {
                NoticeSeverity = Severity;
                NoticeText = Text;
            }
            RefreshCommands();
        }

        // What the window says after an automatic refresh that did not simply succeed, or null after one that did: the
        // refresh's own result in the shared words, that it was the start's automatic one, and, when nothing was installed,
        // that Campertron opened with the campground data it had. Fixed words; an unexpected problem by its type's name only
        internal static (string Severity, string Text)? Notice(RidbRefreshResult Result)
        {
            if (Result.Outcome == RidbRefreshOutcome.Refreshed)
            {
                return null;
            }
            if (Result.Outcome == RidbRefreshOutcome.Canceled)
            {
                return (MessageSeverity.Info, CanceledText);
            }
            string Said = RefreshWording.Describe(Result).Text;
            return Result.Installed ? (MessageSeverity.Warning, EndedWith + Said) : (MessageSeverity.Warning, NotFinished + Said + WentOn);
        }

        // ---- cancel ----

        public RelayCommand CancelCommand { get; }

        public bool CanCancel => RefreshRules.CanCancel(_Current != null && !_Detached, _Current?.CancelRequested == true, IsCancellable);
        public string CancelLabel => RefreshWording.CancelLabel(IsCanceling);

        // Cancel: the refresh stops at its next checkpoint and removes what it downloaded; the startup then goes on. Safe to
        // repeat; nothing once the new data is being installed
        public void Cancel()
        {
            Operation? Op = _Current;
            if (Op == null || Op.CancelRequested || !IsCancellable || _Detached)
            {
                return;
            }
            Op.Cancel();
            IsCanceling = true;
            StatusText = RefreshWording.CancelingText;
            RefreshCommands();
        }

        // The window closed: no later callback changes anything, and a refresh that can still stop is canceled (the token is
        // not read from the cache step on, so one that is installing finishes). Program.Main waits for the startup either way
        internal void Detach()
        {
            _Detached = true;
            Operation? Op = Volatile.Read(ref _Pending) ?? _Current;
            Op?.Cancel();
            Op?.Gate?.Close();
            RefreshCommands();
        }

        // ---- what the startup's card binds ----

        private bool _IsRunning;
        public bool IsRunning
        {
            get => _IsRunning;
            private set
            {
                this.RaiseAndSetIfChanged(ref _IsRunning, value);
                this.RaisePropertyChanged(nameof(ShowsCount));
            }
        }

        private bool _IsCancellable;
        public bool IsCancellable
        {
            get => _IsCancellable;
            private set => this.RaiseAndSetIfChanged(ref _IsCancellable, value);
        }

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

        private string? _StatusText;
        // the stage in the refresh's own words, a polite live region: each stage once, then nothing until the next
        public string? StatusText
        {
            get => _StatusText;
            private set => this.RaiseAndSetIfChanged(ref _StatusText, value);
        }

        private string? _CountText;
        // the bytes, entries or files where their number is known (not a live region)
        public string? CountText
        {
            get => _CountText;
            private set
            {
                this.RaiseAndSetIfChanged(ref _CountText, value);
                this.RaisePropertyChanged(nameof(ShowsCount));
            }
        }
        public bool ShowsCount => IsRunning && !string.IsNullOrEmpty(CountText);

        // ---- the notice above the tabs ----

        public RelayCommand DismissCommand { get; }

        private string? _NoticeText;
        public string? NoticeText
        {
            get => _NoticeText;
            private set
            {
                this.RaiseAndSetIfChanged(ref _NoticeText, value);
                this.RaisePropertyChanged(nameof(HasNotice));
            }
        }
        public bool HasNotice => NoticeText != null;

        private string _NoticeSeverity = MessageSeverity.Warning;
        public string NoticeSeverity
        {
            get => _NoticeSeverity;
            private set => this.RaiseAndSetIfChanged(ref _NoticeSeverity, value);
        }

        public void Dismiss()
        {
            NoticeText = null;
            RefreshCommands();
        }

        private void RefreshCommands()
        {
            CancelCommand.Refresh();
            DismissCommand.Refresh();
            this.RaisePropertyChanged(nameof(CanCancel));
        }

        // One automatic refresh: its cancellation and its progress gate. The token is handed to the service before anything
        // can cancel or dispose it; Cancel and Dispose are serialized, so a late Cancel is harmless
        private sealed class Operation
        {
            private readonly object _Lock = new object();
            private readonly CancellationTokenSource _Cts = new CancellationTokenSource();
            private bool _Disposed;

            internal Operation()
            {
                Token = _Cts.Token;
            }

            internal CancellationToken Token { get; }
            internal ProgressGate<RidbRefreshProgress>? Gate { get; set; }
            internal bool CancelRequested { get; private set; }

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
