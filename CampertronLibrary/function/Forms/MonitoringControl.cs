using System.Globalization;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.RecDotOrg.monitoring;
using CampertronLibrary.function.RecDotOrg.search;
using static ConsoleConfig;

namespace CampertronLibrary.function.Forms
{
    internal enum MonitoringControlAction
    {
        Start,
        Stop,
        Restart
    }

    // what the host's controller is doing with its monitoring, besides the service's own state
    internal enum MonitoringControlBusy
    {
        None,
        Starting,
        Stopping,
        Restarting,
        // the run has ended and its end is being recorded (a moment)
        Ending,
        // the campground data's refresh stops the monitoring for its time (v0.3.0's PR 9, D83 point 6)
        Pausing
    }

    internal enum MonitoringControlPhase
    {
        Idle,
        Busy,
        Running
    }

    // what an action did
    internal enum MonitoringControlOutcome
    {
        Accepted,
        // the action was for another moment of the monitoring (another start, a stop, an end): nothing was done
        Stale,
        Busy,
        AlreadyRunning,
        NotRunning,
        CoolingDown,
        ShuttingDown,
        // the campground data is being refreshed: the monitoring is paused, and starts again by itself afterwards when it ran
        PausedForRefresh
    }

    // A start the host asked for: started, or why not in the start's words (Lines; the problem first). Output: the
    // notifications ("Email", "Email and ntfy", "Ntfy") of a start that started. WithHost: the host's own start of the
    // monitoring (MonitoringController.StartWithHost; the web UI's when web mode starts)
    internal sealed record MonitoringControlStart(long Generation, bool Started, MonitoringStartProblem Problem, IReadOnlyList<string> Lines, DateTime At,
        bool WithHost, int Searches, string? Output, bool AfterRefresh = false)
    {
        // where Lines has the controller's host's own sentence (v0.7.0's PR B), or null: then every host says them alike
        internal MonitoringHostLine? HostLine { get; init; }
        // the lines as a host says them: its own sentence in its own words (a web UI that shows a monitoring it borrowed,
        // BorrowedMonitoring); for the controller's own host they are Lines
        internal IReadOnlyList<string> LinesFor(MonitoringHostWords Host) => MonitoringWording.ForHost(Lines, HostLine, Host);
    }

    // How a run ended: stopped, or failed with the fixed words of MonitoringWording.Failure (never a server's text, an
    // exception's message, a secret, an address or a path)
    internal sealed record MonitoringControlEnd(long Generation, bool Failed, IReadOnlyList<string> Lines, DateTime At);

    // The last check of the running or last monitoring, as a host shows it: each search's new openings (the monitoring's
    // output stream leaves out what Camp.History holds, but a stay of several nights whole when any night of it is new, D104
    // and TD-61, so these are what the check notifies; the shared result model, its
    // rows built once here and only read afterwards) and what it sent. Immutable: a new check, or a notification of this one
    // sent, makes a new one.
    internal sealed record MonitoringControlCheck(long Generation, int Number, DateTime At, int SearchCount, int NewOpenings, int Emails, int NtfyMessages,
        int EmailsSent, int NtfySent, bool Delivered, IReadOnlyList<ResultSearchViewModel> Searches)
    {
        // how many notifications each provider has for the check, and how many of them it has sent (v0.7.1's PR 2); email's
        // and ntfy's by name
        internal NotificationCounts Planned { get; init; } = NotificationCounts.Of(Emails, NtfyMessages);
        internal NotificationCounts Sent { get; init; } = NotificationCounts.Of(EmailsSent, NtfySent);
        public int Emails => Planned[NotificationProvider.Email];
        public int NtfyMessages => Planned[NotificationProvider.Ntfy];
        public int EmailsSent => Sent[NotificationProvider.Email];
        public int NtfySent => Sent[NotificationProvider.Ntfy];
        // openings that wait because no provider can be tried yet, and when one is (v0.7.2's PR 2, D212); then NewOpenings is 0
        internal int WaitingOpenings { get; init; }
        internal DateTime? NextTry { get; init; }
        // the months the check could not check (v0.5.0's PR 2, V050-D1): how many, a campground's month once whichever of
        // its searches needed it, and why, each reason once in the order met. Never months without availability
        internal int MonthsNotChecked { get; init; }
        internal IReadOnlyList<SearchIssueCode> NotCheckedReasons { get; init; } = Array.Empty<SearchIssueCode>();
        // the check's sentence about campsites of its answers that the campground data does not have (v0.5.0's PR 5,
        // V050-D8; MonitoringEvent.CampsitesNotMatched), or null: their availability is not shown, sent or recorded
        internal string? CampsitesNotMatched { get; init; }
        // the check's warning that Camp.History markers it should have removed are still there (v0.6.0's PR 2, PS-03; the
        // service's own sentence, NotificationHistory.NotRemovedText: fixed words and a number), or null. It lasts as long as
        // its check is the last one: the next check says it again while it is still so
        internal string? HistoryNotRemoved { get; init; }
    }

    // A request of the check that is searching now is being tried again (v0.6.0's PR 2, PS-03): the latest notice in the
    // service's own words (the campground's name, the month, the attempt, the reason in fixed words and the wait; never an
    // answer's text), when it was said, and how many further attempts this check has made so far. One notice, never a list:
    // a later attempt replaces it, and the check's report, the run's end or another start ends it
    internal sealed record MonitoringControlRetry(long Generation, int Count, string Latest, DateTime At);

    // One moment of the monitoring as a host shows it: nothing in it changes afterwards, and nothing in it is a lock
    internal sealed class MonitoringControlView
    {
        internal long Generation { get; init; }
        internal MonitoringControlBusy Busy { get; init; }
        internal MonitoringStatus Status { get; init; } = null!;
        internal MonitoringControlStart? LastStart { get; init; }
        internal MonitoringControlEnd? LastEnd { get; init; }
        internal MonitoringControlCheck? LastCheck { get; init; }
        internal string? Cooldown { get; init; }
        internal bool ShuttingDown { get; init; }
        // the campground data is being refreshed (v0.3.0's PR 9, D83 point 6): no action until it has ended, and Resumes
        // says whether the monitoring then starts again by itself (it ran when the refresh began)
        internal bool Paused { get; init; }
        internal bool Resumes { get; init; }
        // What this start said about its searches' dates when it read the search files (v0.6.0's PR 2, PS-03: a word that is
        // no date and is ignored), in the service's own words, each shortened to MonitoringWording.MaxNoteLength and at most
        // MonitoringWording.MaxStartNotes of them (StartNotesLeftOut: how many more there were). They last as long as this
        // start is the one shown: the next start reads the files again and says what it finds then
        internal IReadOnlyList<string> StartNotes { get; init; } = Array.Empty<string>();
        internal int StartNotesLeftOut { get; init; }
        // a request of the check that is searching now is being tried again, or null (only while that check searches)
        internal MonitoringControlRetry? Retrying { get; init; }

        internal MonitoringControlPhase Phase => Busy != MonitoringControlBusy.None ? MonitoringControlPhase.Busy
            : Status.IsRunning ? MonitoringControlPhase.Running : MonitoringControlPhase.Idle;
        // what a host sends back with an action: the start it showed and its phase. An action applies only to that
        internal string Token => Generation.ToString(CultureInfo.InvariantCulture) + "-" + Phase.ToString().ToLowerInvariant();
        internal bool StopAsked => Status.StopRequested || Busy == MonitoringControlBusy.Stopping || Busy == MonitoringControlBusy.Restarting;
        internal bool CanStart => !ShuttingDown && !Paused && Phase == MonitoringControlPhase.Idle && Cooldown == null;
        internal bool CanStop => !ShuttingDown && !Paused && Phase == MonitoringControlPhase.Running && !Status.StopRequested;
        internal bool CanRestart => CanStop && Cooldown == null;
        // The monitoring the user started is on, or about to be (v0.4.0's phase 4, D115): it runs and no stop was asked for,
        // it is starting or restarting, or a refresh of the campground data paused it and starts it again afterwards. What
        // a host's own end would stop: the desktop GUI asks before its window closes then. Not while it is stopping, has
        // ended or the host already stops
        internal bool IsActive => !ShuttingDown && (Busy == MonitoringControlBusy.Starting || Busy == MonitoringControlBusy.Restarting
            || (Busy == MonitoringControlBusy.None && Status.IsRunning && !Status.StopRequested) || (Paused && Resumes));
        // the start and the end of this generation (an older one's are not this monitoring's)
        internal MonitoringControlStart? ThisStart => LastStart != null && LastStart.Generation == Generation ? LastStart : null;
        internal MonitoringControlEnd? ThisEnd => LastEnd != null && LastEnd.Generation == Generation ? LastEnd : null;
        // what a host shows of this monitoring (v0.3.0's PR 8, the web UI's page; v0.4.0's phase 4 moved the three here for
        // the desktop GUI too): its facts once it started (when, its notifications, its searches, its checks), why the last
        // start did not start it, and why it stopped when a check failed
        internal bool ShowsFacts => Status.StartedAt != null && (Phase == MonitoringControlPhase.Running || Busy != MonitoringControlBusy.None || ThisEnd != null);
        internal bool ShowsStartRefused => !Status.IsRunning && Busy == MonitoringControlBusy.None && ThisStart != null && !ThisStart.Started && ThisEnd == null;
        internal bool ShowsFailure => !Status.IsRunning && Busy == MonitoringControlBusy.None && ThisEnd != null && ThisEnd.Failed;
    }

    // What a host gives its monitoring controller: where the settings and the cache are, how the campground data is
    // prepared, the wait after a block it shares with its searches, its lines and its own words; the clock and the
    // wait between two checks only tests change
    internal sealed class MonitoringControllerOptions
    {
        // the settings folder; the cache folder (null when not known: a start then says so)
        internal required string SettingsFolder { get; init; }
        internal string? CachePath { get; init; }
        // prepares the campground data as every start of Campertron does, never with the automatic refresh; an
        // IOException, UnauthorizedAccessException or InvalidDataException refuses the start in fixed words
        internal required Action PrepareCampgroundData { get; init; }
        // the hold after a block the host shares with its searches (BlockHold): its line with the time left, or null; and
        // its start, for the monitoring's own wait (MonitoringService.BlockWait), when recreation.gov blocked a check: on the
        // monitoring's thread, at every block
        internal required Func<string?> CooldownText { get; init; }
        internal required Action HoldAfterBlock { get; init; }
        // the host's line of a start and an end (MonitoringWording's StartedLine, NotStartedLine, FailedLine, PausedLine and
        // StoppedLine), and since v0.7.2's PR 2 of a notification that can't be sent, a block and the end of either, in the
        // service's words; on the controller's and the monitoring's threads; null: none
        internal Action<string>? Line { get; init; }
        // what only this host says (where its user fixes a file, what restarts it, its own start and stop)
        internal required MonitoringHostWords Words { get; init; }
        internal Func<DateTime> Now { get; init; } = () => DateTime.Now;
        // null: the service's own one-minute wait
        internal Action<TimeSpan, CancellationToken>? Wait { get; init; }
    }

    // A host's control of its unattended monitoring (v0.3.0's PR 8, D83 and D98; business-rules-settings §35; v0.4.0's
    // phase 2 moved it here from the web UI's WebMonitoring, unchanged): the library's MonitoringService (D90), the one the
    // console's email and ntfy mode run, owned by the host (the web UI: one per web UI, never a browser session's; since
    // v0.4.0's phase 4 the desktop GUI: one per process, never a tab's, D115). One object per host; no static state.
    //  - It starts with the host when the host asks (StartWithHost; the web UI when web mode starts, D83 point 2) when
    //    General.yaml's outputTo is Email or Ntfy and the start's checks pass, and on the host's Start; Stop and Restart from
    //    the host. Each start reads the settings as the console's start does, without creating a file (General.yaml,
    //    Email.yaml and Ntfy.yaml by the bounded loader, the campground data prepared as every start does, never
    //    refreshed), then the service's start runs its own checks in its order (the secrets from their sources, the search
    //    files with D64's gate, the monitoring lock, the campsite details).
    //  - An action applies only to the moment of the monitoring the host showed (its Token: the start it showed and whether
    //    that was idle, busy or running), so a view that is out of date starts or stops nothing. One action at a time;
    //    each runs on a thread of its own, so the host never waits for a start or a stop, and a slow view never holds
    //    anything the monitoring needs: a view is immutable (View) and is shown without a lock.
    //  - The check's results a host shows are one immutable snapshot of the last check (MonitoringControlCheck), replaced by
    //    the next: no history, nothing on disk. Camp.History, the notifications and what follows a failed send are the
    //    service's (D212: it goes on, what was not delivered is not recorded and is tried again); a view says what fails.
    //  - A check that recreation.gov blocked doesn't end the monitoring either: it waits (MonitoringService.BlockWait), and as
    //    long Start, Restart and the host's searches are held (HoldAfterBlock).
    //  - When the host stops (Shutdown), the monitoring is stopped (the host's token) and waited for at most StopWait.
    //  - A refresh of the campground data pauses it (v0.3.0's PR 9, D83 point 6, D99; PauseForRefresh): an action under way
    //    ends first, a running monitoring is stopped as Stop stops it (a check that searches sends nothing, one that sends
    //    finishes and records), no action is taken while the refresh runs, and when the refresh has ended, whatever its end,
    //    the monitoring starts again by itself if the pause stopped it (ResumeAfterRefresh): a new start, which reads the
    //    settings and the search files and prepares the campsite details from the campground data as it is then. The
    //    refresh clears the cache folder whose campsite details each check reads, so no check runs meanwhile.
    internal sealed class MonitoringController
    {
        internal static readonly TimeSpan StopWait = TimeSpan.FromSeconds(10);

        private readonly MonitoringControllerOptions _Options;
        private readonly MonitoringService _Service;
        private readonly Func<DateTime> _Now;
        private readonly object _Lock = new object();
        private readonly CancellationTokenSource _Shutdown = new CancellationTokenSource();
        private long _Generation;
        private MonitoringControlBusy _Busy;
        private bool _ShuttingDown;
        private Task? _Work;
        private Task? _Watcher;
        private MonitoringControlStart? _LastStart;
        private MonitoringControlEnd? _LastEnd;
        // written by the monitoring's own thread only (its events), read by any caller
        private MonitoringControlCheck? _LastCheck;
        private long _RunGeneration;
        // the campground data's refresh holds the monitoring (PauseForRefresh until ResumeAfterRefresh), and whether the pause
        // stopped a running monitoring, which then starts again. Since v0.7.0's PR B one controller can be paused by two
        // refreshes of one process (its host's and a web UI's that borrows it, BorrowedMonitoring): the pauses are counted, the
        // last one's end ends the pause, and the monitoring starts again when any of them stopped it
        private bool _Paused;
        private bool _Resumes;
        private int _Pauses;
        private bool _ResumeAsked;
        // what the service's warnings leave for a host (v0.6.0's PR 2, PS-03), written on the service's threads (a start's
        // own, a check's searches in parallel) under their own lock, never the controller's: the current start's notes about
        // its searches' dates, the check's notice of a request tried again, and the marker warning the next report takes
        private readonly object _Said = new object();
        private long _NotesGeneration;
        private List<string> _StartNotes = new List<string>();
        private int _StartNotesLeftOut;
        private MonitoringControlRetry? _Retry;
        private string? _HistoryNotRemoved;
        // what the run being started said before its start's line, kept until then; null: said at once
        private List<string>? _SaidEarly;

        internal MonitoringController(MonitoringControllerOptions Options)
        {
            _Options = Options;
            _Now = Options.Now;
            _Service = new MonitoringService(new MonitoringOptions
            {
                Report = OnEvent,
                Now = _Now,
                Wait = Options.Wait
            });
        }

        // ---- what a host shows ----

        internal MonitoringControlView View()
        {
            lock (_Lock)
            {
                return ViewLocked();
            }
        }

        private MonitoringControlView ViewLocked()
        {
            MonitoringStatus Status = _Service.GetStatus();
            MonitoringControlBusy Busy = _Busy != MonitoringControlBusy.None ? _Busy
                : _Watcher != null && !_Watcher.IsCompleted && !Status.IsRunning ? MonitoringControlBusy.Ending
                : MonitoringControlBusy.None;
            MonitoringControlCheck? Check = Volatile.Read(ref _LastCheck);
            IReadOnlyList<string> Notes = Array.Empty<string>();
            int LeftOut = 0;
            MonitoringControlRetry? Retry;
            lock (_Said)
            {
                if (_NotesGeneration == _Generation && _StartNotes.Count > 0)
                {
                    Notes = _StartNotes.ToArray();
                    LeftOut = _StartNotesLeftOut;
                }
                Retry = _Retry;
            }
            return new MonitoringControlView
            {
                Generation = _Generation,
                Busy = Busy,
                Status = Status,
                LastStart = _LastStart,
                LastEnd = _LastEnd,
                LastCheck = Check != null && Check.Generation == _Generation ? Check : null,
                Cooldown = _Options.CooldownText(),
                ShuttingDown = _ShuttingDown,
                Paused = _Paused,
                Resumes = _Resumes,
                StartNotes = Notes,
                StartNotesLeftOut = LeftOut,
                //only while the check it belongs to searches: its report, a stop or the run's end ends it
                Retrying = Retry != null && Retry.Generation == _Generation && Status.State == MonitoringState.Checking && !Status.StopRequested ? Retry : null
            };
        }

        // ---- the start with the host, the host's actions, the stop with the host ----

        // D83 point 2: when the host starts (the web UI: web mode). A start whose outputTo is no monitoring changes nothing
        // and writes no line (the host's view says why it is not running)
        internal void StartWithHost()
        {
            lock (_Lock)
            {
                if (_ShuttingDown || _Paused || _Busy != MonitoringControlBusy.None)
                {
                    return;
                }
                Launch(MonitoringControlBusy.Starting, Generation => DoStart(Generation, true), true);
            }
        }

        // The host's Start, Stop or Restart, for the moment of the monitoring it showed (Token). Never waits for the action:
        // the view that follows shows how it goes
        internal MonitoringControlOutcome Act(MonitoringControlAction Action, string? Token)
        {
            lock (_Lock)
            {
                if (_ShuttingDown)
                {
                    return MonitoringControlOutcome.ShuttingDown;
                }
                MonitoringControlView Now = ViewLocked();
                if (!string.Equals(Token, Now.Token, StringComparison.Ordinal))
                {
                    return MonitoringControlOutcome.Stale;
                }
                if (Now.Phase == MonitoringControlPhase.Busy)
                {
                    return MonitoringControlOutcome.Busy;
                }
                if (Now.Paused)
                {
                    return MonitoringControlOutcome.PausedForRefresh;
                }
                switch (Action)
                {
                    case MonitoringControlAction.Start:
                        if (Now.Phase == MonitoringControlPhase.Running)
                        {
                            return MonitoringControlOutcome.AlreadyRunning;
                        }
                        if (Now.Cooldown != null)
                        {
                            return MonitoringControlOutcome.CoolingDown;
                        }
                        Launch(MonitoringControlBusy.Starting, Generation => DoStart(Generation, false), true);
                        return MonitoringControlOutcome.Accepted;
                    case MonitoringControlAction.Stop:
                        if (Now.Phase != MonitoringControlPhase.Running || Now.Status.StopRequested)
                        {
                            return MonitoringControlOutcome.NotRunning;
                        }
                        Launch(MonitoringControlBusy.Stopping, Generation => DoStop(), false);
                        return MonitoringControlOutcome.Accepted;
                    default:
                        if (Now.Phase != MonitoringControlPhase.Running || Now.Status.StopRequested)
                        {
                            return MonitoringControlOutcome.NotRunning;
                        }
                        if (Now.Cooldown != null)
                        {
                            return MonitoringControlOutcome.CoolingDown;
                        }
                        Launch(MonitoringControlBusy.Restarting, Generation =>
                        {
                            DoStop();
                            DoStart(Generation, false);
                        }, true);
                        return MonitoringControlOutcome.Accepted;
                }
            }
        }

        // The campground data's refresh begins (v0.3.0's PR 9, D83 point 6), on the refresh's own thread: from now on no
        // action is taken; an action under way ends first (a start that prepares the campsite details, a stop that waits for
        // a check that sends); then a running monitoring is stopped as Stop stops it and its end recorded. True when the
        // pause stopped a running monitoring, which ResumeAfterRefresh then starts again. Waits as long as a stop waits (a
        // check that sends finishes its notifications first); never while the host stops
        internal bool PauseForRefresh()
        {
            bool Resume = false;
            lock (_Lock)
            {
                //the first pause begins it; a pause another refresh holds already goes on with what it decided
                if (_Pauses++ == 0)
                {
                    _Resumes = false;
                    _ResumeAsked = false;
                }
            }
            while (true)
            {
                Task? Pending;
                lock (_Lock)
                {
                    _Paused = true;
                    if (Resume)
                    {
                        _Resumes = true;
                    }
                    if (_ShuttingDown)
                    {
                        return false;
                    }
                    if (_Busy != MonitoringControlBusy.None)
                    {
                        //an action under way ends first; then the monitoring is looked at again
                        Pending = _Work;
                    }
                    else if (_Service.GetStatus().IsRunning)
                    {
                        Resume = true;
                        _Resumes = true;
                        Launch(MonitoringControlBusy.Pausing, Generation => DoStop(), false);
                        Pending = _Work;
                    }
                    else if (_Watcher != null && !_Watcher.IsCompleted)
                    {
                        //a run that ended records its end first
                        Pending = _Watcher;
                    }
                    else
                    {
                        return Resume;
                    }
                }
                try
                {
                    Pending?.Wait();
                }
                catch (AggregateException)
                {
                    //an action's end is its own; the monitoring is looked at again
                }
            }
        }

        // The campground data's refresh has ended, whatever its end: actions are taken again, and a monitoring the pause
        // stopped starts again by itself (a new start: the settings, the search files and the campsite details read as they
        // are now), unless the host stops. The desktop GUI's refresh that installed new data restarts the process (D62): the
        // new process calls this once with the old one's Resume, from the restart's one-time handoff (v0.4.0's phase 4)
        internal void ResumeAfterRefresh(bool Resume)
        {
            lock (_Lock)
            {
                //another refresh still holds the pause: the monitoring starts again when the last one has ended, if any of them
                //stopped it (v0.7.0's PR B). Without a pause (D62's handoff) it is decided now, as before
                _ResumeAsked |= Resume;
                if (_Pauses > 0 && --_Pauses > 0)
                {
                    return;
                }
                Resume = _ResumeAsked;
                _ResumeAsked = false;
                _Paused = false;
                _Resumes = false;
                if (Resume && !_ShuttingDown && _Busy == MonitoringControlBusy.None && !_Service.GetStatus().IsRunning)
                {
                    Launch(MonitoringControlBusy.Starting, Generation => DoStart(Generation, false, AfterRefresh: true), true);
                }
            }
        }

        // The host stops: no action is taken any more, the monitoring is stopped as the host's token stops it (a check that
        // is searching ends at its next checkpoint; one that is sending finishes first) and waited for at most StopWait
        internal void Shutdown()
        {
            Task? Work;
            lock (_Lock)
            {
                _ShuttingDown = true;
                Work = _Work;
            }
            _Shutdown.Cancel();
            var Clock = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                Work?.Wait(StopWait);
            }
            catch (AggregateException)
            {
                //an action's end is its own; nothing more to do while the host stops
            }
            TimeSpan Left = StopWait - Clock.Elapsed;
            _Service.WaitForEnd(Left > TimeSpan.Zero ? Left : TimeSpan.Zero);
            //the end's line before the host's own last line
            Task? Watcher;
            lock (_Lock)
            {
                Watcher = _Watcher;
            }
            Left = StopWait - Clock.Elapsed;
            Watcher?.Wait(Left > TimeSpan.Zero ? Left : TimeSpan.Zero);
        }

        // an action on a thread of its own (a long-running one: a start prepares the campsite details, a stop waits for a
        // check that sends), one at a time. Under the lock
        private void Launch(MonitoringControlBusy Kind, Action<long> Work, bool NewStart)
        {
            long Generation = NewStart ? ++_Generation : _Generation;
            _Busy = Kind;
            _Work = Task.Factory.StartNew(() =>
            {
                try
                {
                    Work(Generation);
                }
                finally
                {
                    lock (_Lock)
                    {
                        _Busy = MonitoringControlBusy.None;
                    }
                }
            }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }

        private void DoStop()
        {
            _Service.Stop();
            //the end is recorded (and its line written) before a restart starts again
            Task? Watcher;
            lock (_Lock)
            {
                Watcher = _Watcher;
            }
            Watcher?.Wait();
        }

        private void DoStart(long Generation, bool WithHost, bool AfterRefresh = false)
        {
            Volatile.Write(ref _RunGeneration, Generation);
            Volatile.Write(ref _LastCheck, null);
            //this start says its own (v0.6.0's PR 2): nothing an earlier start or its checks said is kept
            lock (_Said)
            {
                _NotesGeneration = Generation;
                _StartNotes = new List<string>();
                _StartNotesLeftOut = 0;
                _Retry = null;
                _HistoryNotRemoved = null;
                _SaidEarly = new List<string>();
            }
            CampertronInternalConfig? Config = new CampertronInternalConfig { ConfigPath = _Options.SettingsFolder, CachePath = _Options.CachePath };
            //the settings of a run that started: its watcher's, which drops their secrets when the run has ended
            CampertronInternalConfig? Running = null;
            MonitoringControlStart Result;
            try
            {
                LoadSettings(Config, out IReadOnlyList<string>? Refused, out MonitoringHostLine? RefusedLine);
                if (Refused != null)
                {
                    Result = new MonitoringControlStart(Generation, false, MonitoringStartProblem.StartFailed, Refused, _Now(), WithHost, 0, null, AfterRefresh)
                    {
                        HostLine = RefusedLine
                    };
                }
                else
                {
                    MonitoringStartResult Started = _Service.Start(Config, _Shutdown.Token);
                    if (Started.Started)
                    {
                        Result = new MonitoringControlStart(Generation, true, MonitoringStartProblem.None, Array.Empty<string>(), _Now(), WithHost,
                            _Service.GetStatus().Searches, Notifications.OutputText(Config), AfterRefresh);
                        Running = Config;
                        Config = null;
                    }
                    else
                    {
                        MonitoringHostLine? Line = null;
                        IReadOnlyList<string> Lines = Started.Error != null || Started.Problem == MonitoringStartProblem.StartFailed
                            ? MonitoringWording.StartFailed(Started.Error, MonitoringWording.Mode(Config), _Options.Words, out Line)
                            : Started.Lines;
                        Result = new MonitoringControlStart(Generation, false, Started.Problem, Lines, _Now(), WithHost, 0, null, AfterRefresh) { HostLine = Line };
                    }
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                IReadOnlyList<string> Lines = MonitoringWording.StartFailed(ex, MonitoringWording.Mode(Config), _Options.Words, out MonitoringHostLine? Line);
                Result = new MonitoringControlStart(Generation, false, MonitoringStartProblem.StartFailed, Lines, _Now(), WithHost, 0, null, AfterRefresh) { HostLine = Line };
            }
            finally
            {
                if (Config != null)
                {
                    DropSecrets(Config);
                }
            }
            //TD-81: a run's start is recorded and said before its watcher begins, so its end, which can come at once (a first
            //check that fails), is recorded and said after it, never before; the watcher begins even when the host's line fails
            try
            {
                lock (_Lock)
                {
                    _LastStart = Result;
                }
                if (Result.Started)
                {
                    _Options.Line?.Invoke(MonitoringWording.StartedLine(Result.Output, Result.Searches));
                }
                else if (Result.Problem != MonitoringStartProblem.NotMonitoring)
                {
                    _Options.Line?.Invoke(MonitoringWording.NotStartedLine(Result.Lines[0]));
                }
            }
            finally
            {
                SayEarly();
                if (Running != null)
                {
                    Watch(Generation, Running);
                }
            }
        }

        // The settings as the console's start reads them (Load.GetConfig), without creating a file: General.yaml (none: no
        // monitoring is turned on, which the service's start says), then for a monitoring Email.yaml (required for outputTo:
        // Email) and Ntfy.yaml, for Notifications also Pushover.yaml, OpenClaw.yaml and Webhook.yaml, when they exist, by the bounded loader; then the
        // campground data as every start prepares it, without the automatic refresh. Refused: the start's words when it can't
        // go on; a file that can't be read throws (StartFailed's words)
        private void LoadSettings(CampertronInternalConfig Config, out IReadOnlyList<string>? Refused, out MonitoringHostLine? RefusedLine)
        {
            Refused = null;
            RefusedLine = null;
            string Folder = _Options.SettingsFolder;
            Config.GeneralConfig = Yaml.GeneralConfigGetExisting(Folder);
            if (!Notifications.IsMonitoring(Config.GeneralConfig?.OutputTo))
            {
                return;
            }
            string Mode = Notifications.ModeName(Config);
            Config.EmailConfig = Yaml.EmailConfigGetExisting(Folder);
            if (Config.EmailConfig == null && Notifications.EmailRequired(Config))
            {
                Refused = MonitoringWording.EmailMissing(Mode, _Options.Words);
                RefusedLine = MonitoringWording.EmailMissingLine;
                return;
            }
            Config.NtfyConfig = Yaml.NtfyConfigGetConfig(Folder);
            if (Config.GeneralConfig!.OutputTo == OutputType.Notifications)
            {
                Config.PushoverConfig = Yaml.PushoverConfigGetConfig(Folder);
                Config.OpenClawConfig = Yaml.OpenClawConfigGetConfig(Folder);
                Config.WebhookConfig = Yaml.WebhookConfigGetConfig(Folder);
            }
            if (_Options.CachePath == null || !Path.IsPathFullyQualified(_Options.CachePath))
            {
                Refused = MonitoringWording.NoCacheFolder(Mode, _Options.Words);
                RefusedLine = MonitoringWording.NoCacheFolderLine;
                return;
            }
            try
            {
                _Options.PrepareCampgroundData();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidDataException)
            {
                Refused = MonitoringWording.NoCampgroundData(Mode, _Options.Words);
                RefusedLine = MonitoringWording.NoCampgroundDataLine;
            }
        }

        // Tests only, never set by a host (TD-81): called on the thread that starts a run, with its generation, as the run's
        // watcher begins (once the run's start is recorded and said); what it returns the watcher calls when the run has
        // ended, before it records the end. Null: nothing
        internal Func<long, Action?>? Watching { get; set; }

        // the run's end, recorded once: its words, the host's line; then the run's secrets are
        // dropped (nothing uses its settings any more)
        private void Watch(long Generation, CampertronInternalConfig Config)
        {
            Action? AtTheEnd = Watching?.Invoke(Generation);
            lock (_Lock)
            {
                _Watcher = Task.Factory.StartNew(() =>
                {
                    MonitoringStatus Ended = _Service.WaitForEnd();
                    AtTheEnd?.Invoke();
                    MonitoringControlEnd End;
                    if (Ended.LastError is MonitoringFailure Failure)
                    {
                        End = new MonitoringControlEnd(Generation, true, MonitoringWording.Failure(Failure.Error), Failure.At);
                    }
                    else
                    {
                        End = new MonitoringControlEnd(Generation, false, Array.Empty<string>(), _Now());
                    }
                    DropSecrets(Config);
                    bool Paused;
                    lock (_Lock)
                    {
                        _LastEnd = End;
                        Paused = _Paused;
                    }
                    _Options.Line?.Invoke(End.Failed ? MonitoringWording.FailedLine(End.Lines[0])
                        : Paused ? MonitoringWording.PausedLine : MonitoringWording.StoppedLine);
                }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            }
        }

        // the SMTP password and ntfy's token a start resolved, and the plain-text password, once nothing sends with them
        private static void DropSecrets(CampertronInternalConfig Config)
        {
            foreach (NotificationSender Sender in Notifications.Senders)
            {
                Sender.DropSecrets(Config);
            }
        }

        // ---- the service's events (on its threads) ----

        // The last check as a host shows it. Never fails the monitoring: a check goes on whatever this does
        private void OnEvent(MonitoringEvent Event)
        {
            if (Event.Kind == MonitoringEventKind.Warning)
            {
                OnWarning(Event);
            }
            if (Event.Kind == MonitoringEventKind.Blocked)
            {
                OnBlocked();
            }
            if (Event.Kind is MonitoringEventKind.Blocked or MonitoringEventKind.WorksAgain
                || (Event.Kind == MonitoringEventKind.Warning && Event.Warning == MonitoringWarningKind.NotificationFailed))
            {
                Said(Event.Text);
            }
            try
            {
                switch (Event.Kind)
                {
                    case MonitoringEventKind.CheckReported:
                        //the check has searched: nothing of it is tried again any more, and the marker warning said just before
                        //its report belongs to it
                        string? NotRemoved;
                        lock (_Said)
                        {
                            _Retry = null;
                            NotRemoved = _HistoryNotRemoved;
                            _HistoryNotRemoved = null;
                        }
                        Volatile.Write(ref _LastCheck, Snapshot(Event) with { HistoryNotRemoved = NotRemoved });
                        break;
                    case MonitoringEventKind.Warning:
                    case MonitoringEventKind.Blocked:
                    case MonitoringEventKind.WorksAgain:
                        break;
                    case MonitoringEventKind.DeliveriesFinished:
                        Update(Check => Check with { Delivered = true });
                        break;
                    default:
                        //a provider's sent notification (EmailSent, NtfySent, PushoverSent, OpenClawSent, WebhookSent)
                        if (Notifications.AnnouncedBy(Event.Kind) is NotificationSender Sender)
                        {
                            Update(Check => Check with { Sent = Check.Sent.With(Sender.Provider, Check.Sent[Sender.Provider] + 1) });
                        }
                        break;
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                //the host has no view of this check; the monitoring goes on
                Volatile.Write(ref _LastCheck, null);
            }
        }

        // recreation.gov blocked a check: the host's searches, Start and Restart wait as long as the monitoring does, and the
        // abandoned check tries no request again
        private void OnBlocked()
        {
            lock (_Said)
            {
                _Retry = null;
            }
            try
            {
                _Options.HoldAfterBlock();
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                //the host's hold is its own; the monitoring waits whatever it does
            }
        }

        // the host's line of what the service says while it goes on. A line that can't be written never fails the monitoring
        private void Said(string? Text)
        {
            if (string.IsNullOrEmpty(Text))
            {
                return;
            }
            lock (_Said)
            {
                if (_SaidEarly != null)
                {
                    _SaidEarly.Add(Text);
                    return;
                }
            }
            SayLine(Text);
        }

        // What a run said before its start's line was (its first check can be blocked, or its send fail, at once), in its order
        // after that line, as TD-81 does for its end; neither thread waits for the other
        private void SayEarly()
        {
            while (true)
            {
                List<string> Early;
                lock (_Said)
                {
                    if (_SaidEarly == null || _SaidEarly.Count == 0)
                    {
                        _SaidEarly = null;
                        return;
                    }
                    Early = _SaidEarly;
                    _SaidEarly = new List<string>();
                }
                Early.ForEach(SayLine);
            }
        }

        private void SayLine(string Text)
        {
            try
            {
                _Options.Line?.Invoke(Text);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                //the view still says it
            }
        }

        // A warning of the service, kept for a host as far as its meaning lasts (v0.6.0's PR 2, PS-03): a start's note about a
        // search's dates with its start; a request that is tried again as the one notice of the check that searches; the
        // marker warning for the report that follows it. A month that was not checked and the campsites not matched travel
        // with the check's report already (Snapshot). Bounded: a note's length, the notes' number, one notice. Nothing is
        // written, nothing of a check, a send or Camp.History changes, and a problem here never reaches the monitoring
        private void OnWarning(MonitoringEvent Event)
        {
            try
            {
                string Text = MonitoringWording.Bounded(Event.Text);
                if (Text.Length == 0)
                {
                    return;
                }
                long Generation = Volatile.Read(ref _RunGeneration);
                lock (_Said)
                {
                    switch (Event.Warning)
                    {
                        case MonitoringWarningKind.SearchDates:
                            if (_NotesGeneration != Generation)
                            {
                                break;
                            }
                            if (_StartNotes.Count < MonitoringWording.MaxStartNotes)
                            {
                                _StartNotes.Add(Text);
                            }
                            else
                            {
                                _StartNotesLeftOut++;
                            }
                            break;
                        case MonitoringWarningKind.Retrying:
                            _Retry = new MonitoringControlRetry(Generation, (_Retry != null && _Retry.Generation == Generation ? _Retry.Count : 0) + 1, Text, _Now());
                            break;
                        case MonitoringWarningKind.HistoryNotRemoved:
                            _HistoryNotRemoved = Text;
                            break;
                    }
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                //the host is not told; the monitoring goes on
            }
        }

        private void Update(Func<MonitoringControlCheck, MonitoringControlCheck> Change)
        {
            if (Volatile.Read(ref _LastCheck) is MonitoringControlCheck Check)
            {
                Volatile.Write(ref _LastCheck, Change(Check));
            }
        }

        // a copy of what the check found, made during its event (the run lets go of its lists after the check): each
        // search's new openings from its output stream's typed metadata (GS1's OpeningsOf and SitesOf, never its text), as
        // the shared result model with its rows built now, so a view only reads them
        internal MonitoringControlCheck Snapshot(MonitoringEvent Event)
        {
            var Searches = new List<ResultSearchViewModel>();
            //the months the check could not check: a campground's month once, the reasons in the order met
            var NotChecked = new HashSet<(string? Campground, DateTime Month)>();
            var Reasons = new List<SearchIssueCode>();
            //by name, the order the check's notifications go out in (MonitoringService.ReportCheck)
            foreach (MonitoringCheckedSearch Checked in (Event.Checked ?? Array.Empty<MonitoringCheckedSearch>()).OrderBy(C => C.Search.DisplayName))
            {
                IReadOnlyList<SearchOpening> Openings = CampsiteSearch.OpeningsOf(Checked.Values, CancellationToken.None, out OutputMetadata? Header);
                CampertronConfig Search = Checked.Search;
                string Name = string.IsNullOrWhiteSpace(Search.DisplayName) ? MonitoringWording.UnnamedSearch(Searches.Count + 1) : Search.DisplayName.Trim();
                //a search whose months were all checked is the result it always was (no month listed); one with a month
                //that was not checked is the shared result model's incomplete search, or its failed one when none was
                List<SearchMonthResult> Missed = Checked.Months.Where(M => !M.Checked).ToList();
                foreach (SearchMonthResult Month in Missed)
                {
                    NotChecked.Add((Search.CampgroundID, Month.Month));
                    if (Month.Reason is SearchIssueCode Reason && !Reasons.Contains(Reason))
                    {
                        Reasons.Add(Reason);
                    }
                }
                SearchState State = Missed.Count == 0 ? SearchState.Complete : Missed.Count == Checked.Months.Count ? SearchState.Failed : SearchState.Incomplete;
                var Result = new SearchResult(Name, Search.DisplayName, Search.AutoRun, Search.CampgroundID, Header?.CampgroundName, Header?.ParkName,
                    Search.EffectiveConsecutiveDays, State, 0, 0, Missed.Count == 0 ? Array.Empty<SearchMonthResult>() : Checked.Months, Openings, CampsiteSearch.SitesOf(Openings),
                    Array.Empty<SearchIssue>(), Array.Empty<ConfigDiagnostic>())
                { StayAtOneCampsite = Search.StayAtOneCampsite };
                var View = new ResultSearchViewModel(Result, false);
                //built once, here, on the monitoring's thread: a view only reads them afterwards
                _ = View.Rows;
                Searches.Add(View);
            }
            return new MonitoringControlCheck(Volatile.Read(ref _RunGeneration), Event.CheckNumber, _Now(), Event.SearchCount, Event.NewOpenings, Event.Emails,
                Event.NtfyMessages, 0, 0, Event.NewOpenings <= 0, Searches.AsReadOnly())
            { Planned = Event.Planned, WaitingOpenings = Event.WaitingOpenings, NextTry = Event.NextTry, MonthsNotChecked = NotChecked.Count, NotCheckedReasons = Reasons.AsReadOnly(), CampsitesNotMatched = Event.CampsitesNotMatched };
        }
    }
}
