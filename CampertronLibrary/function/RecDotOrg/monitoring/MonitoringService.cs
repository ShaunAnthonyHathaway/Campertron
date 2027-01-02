using CampertronLibrary.function.Base;
using CampertronLibrary.function.RecDotOrg.api;
using CampertronLibrary.function.RecDotOrg.data;
using CampertronLibrary.function.RecDotOrg.search;
using static ConsoleConfig;

namespace CampertronLibrary.function.RecDotOrg.monitoring
{
    // What a check's searches use of the monitoring that runs them (RunningData.Monitoring; null for the console's Search
    // and for an interactive search, which has its own SearchHost): where a warning and a status line go, what a blocked
    // request does, the token that ends the searching and, since v0.5.0's PR 2 (V050-D1), the check's requests. Nothing
    // here is read once a check sends its notifications.
    //
    // The requests of a check (Requests) are the shared bounded fetch, the manual search's own (SearchHost: at most three
    // requests for a month, a 30-second timeout, a bounded answer, the HTTP status read, the block page and HTTP 429 a
    // block and no request after one), made for each check and let go with it. A month that could not be checked ends
    // here instead of being asked for without end: its search goes on to its next month, every search waiting for the
    // same month is released with the same outcome, and the check reports what it checked.
    internal sealed class MonitoringRun
    {
        internal MonitoringRun(CancellationToken Token, Action<string> Status, Action<string> Warning, Action<string> Blocked, Action<string>? Retry = null)
        {
            this.Token = Token;
            this.Status = Status;
            this.Warning = Warning;
            this.Blocked = Blocked;
            this.Retry = Retry ?? Warning;
        }
        internal CancellationToken Token { get; }
        internal Action<string> Status { get; }
        // a month that was not checked, for the search that needed it
        internal Action<string> Warning { get; }
        // the warning before another attempt of a request (v0.6.0's PR 2: said apart, so a host can tell it from a lasting
        // warning; the same words as before, and Warning itself when none is given)
        internal Action<string> Retry { get; }
        // given the request's description (AvailabilityApi.DescribeRequest)
        internal Action<string> Blocked { get; }
        internal void ThrowIfStopped() => Token.ThrowIfCancellationRequested();

        // the current check's requests: set by the service before the check's searches and taken away after them
        private SearchHost? _Requests;
        private int _BlockAnswered;
        internal SearchHost? Requests
        {
            get => Volatile.Read(ref _Requests);
            set
            {
                Interlocked.Exchange(ref _BlockAnswered, 0);
                Volatile.Write(ref _Requests, value);
            }
        }

        // The month of Url for Search in the current check: fetched within the bounds if this search is the first of the
        // check to need it, otherwise waited for until whoever fetches it is done. Null when it was not checked; Note is
        // then what the search's stream and the check's warning say of it (CampsiteSearch's fixed words, never an answer's
        // text), or null when the block's own answer or the check's failure says it. Throws OperationCanceledException
        // once the monitoring is stopped, and what Blocked throws
        internal AvailabilityEntries? GetMonth(string Url, CampertronConfig Search, DateTime Month, RunningData RunData, out string? Note)
        {
            Note = null;
            //never the request loop without bounds: a search of a monitoring outside a check is a defect
            SearchHost Check = Requests ?? throw new InvalidOperationException("a monitoring's search asked for a month outside a check.");
            AvailabilityEntries? Data = Check.GetMonth(Url, Search, Month, RunData);
            if (Data != null)
            {
                return Data;
            }
            MonthMark? Mark = Check.MarkOf(Search, Month);
            SearchIssueCode Reason = Mark?.Reason ?? SearchIssueCode.InternalError;
            if (Reason == SearchIssueCode.RequestBlocked || Reason == SearchIssueCode.RateLimited)
            {
                //recreation.gov's block page, or HTTP 429: kept once in a check, by the search whose request was answered so;
                //the service then abandons the check and waits (RunChecks). No further request is made in this check
                //(the shared fetch's rule); a month it left out is the block's, not a warning of its own
                if (Mark!.Attempts > 0 && Interlocked.Exchange(ref _BlockAnswered, 1) == 0)
                {
                    Blocked(AvailabilityApi.DescribeRequest(Url));
                }
                return null;
            }
            if (Reason == SearchIssueCode.InternalError)
            {
                //an unexpected problem of the fetch itself: the check ends with it after its searches (the service)
                return null;
            }
            Note = AvailabilityApi.MonthNotCheckedText(Search.CampgroundID, Month, Reason, Mark!.StatusCode, Mark.Attempts);
            Warning("\"" + Search.DisplayName + "\": " + Note);
            return null;
        }

        // the warning before another attempt of a request, as the monitoring always wrote it; the reason is the shared
        // search's fixed words for it (never an exception's or an answer's text), with the HTTP status when there was one
        internal void Retrying(SearchRequest Request, MonthOutcome Outcome, TimeSpan Delay)
        {
            string In = ConsoleUi.Count((int)Math.Round(Delay.TotalSeconds), "second", "seconds");
            string Described = AvailabilityApi.DescribeRequest(Request.Url);
            if (Outcome.Code == SearchIssueCode.HeavyTraffic)
            {
                Retry("Heavy traffic at recreation.gov (" + Described + "); retrying in " + In + ".");
                return;
            }
            string Reason = CampsiteSearch.MonthReason(Outcome.Code ?? SearchIssueCode.InternalError) +
                (Outcome.StatusCode is int Status && Outcome.Code == SearchIssueCode.HttpStatus ? ", HTTP " + Status.ToString(System.Globalization.CultureInfo.InvariantCulture) : string.Empty);
            Retry("the request to recreation.gov for " + Described + " failed (attempt " + Request.Attempt + ": " + Reason + "); retrying in " + In + ".");
        }
    }

    // The unattended monitoring as a service (v0.3.0, decisions D83 and D90; business-rules.md §29), in the pattern of the
    // search service (D45) and the refresh service (D61): the loop that Load.RunConsoleSearch ran for outputTo: Email and
    // Ntfy, with an explicit start, stop, restart and status, and without static state.
    //  - Start checks what the console's start checked, in its order: Email.yaml and Ntfy.yaml (they throw; the result
    //    carries the exception), then the SMTP password and ntfy's token from their configured sources, once (D66, D67),
    //    then the search files, read once and never created (D64, D65), then the monitoring lock (MonitoringLock), then
    //    each campground's cache. A start that is refused has searched, sent, written and created nothing: the lock file
    //    is created only by a start that passed every check before it. Then the checks run on a thread of the service's own.
    //  - A check: the searches (in parallel, as before), then its report: nothing new, or its notifications through
    //    every enabled provider and Camp.History's markers (Notifications.Deliver, ER-03), then the one-minute wait.
    //    Since v0.5.0's PR 2 (V050-D1) its requests are bounded as the manual search's are (MonitoringRun): a month that
    //    could not be checked is a warning and a note in its search's stream, never a month without availability; it
    //    re-arms nothing and records nothing, and the check reports what it checked. One HttpClient serves a check and
    //    is disposed with it.
    //  - Stop asks the run to end and waits until it has: the wait between two checks ends at once; a check that is
    //    searching ends at its next checkpoint and nothing of it is sent or recorded (its openings come again); a check
    //    that is sending finishes every notification and its records first. Stopping saves nothing.
    //  - A failed send never ends the run (v0.7.2's PR 2, D212; until then D76's rule did): what was not delivered is not
    //    recorded, and a later check tries again (NotificationDelivery). Nor does a block by recreation.gov: the check is
    //    abandoned, nothing of it is sent or recorded, and the next one starts BlockWait later, also for a run started
    //    meanwhile by the same service.
    //  - A Camp.History that can't be written ends the run as Failed, for going on would send the same again at every check; so
    //    does anything unexpected. The lock is released, and nothing starts the monitoring again by itself.
    //  - Restart is Stop and Start: the search files are read again, and the check number starts from 1.
    // The service never writes to a console, never waits for a key and never ends the process. Its events go to
    // Options.Report. One service runs one monitoring at a time; the monitoring lock keeps another service or process from
    // monitoring the same settings folder.
    // A host calls Start and Restart from its own threads, never from one of the service's events (an event of a check
    // comes on the run's thread, which a Stop on another thread may be waiting for); Stop may be called from an event.
    internal sealed class MonitoringService
    {
        // checks are one minute apart, as they always were (ER-02)
        internal static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(1);
        // after recreation.gov blocked a check, until the next one (D212)
        internal static readonly TimeSpan BlockWait = TimeSpan.FromMinutes(15);

        private readonly MonitoringOptions _Options;
        // Start, Stop and Restart, one at a time
        private readonly object _Control = new object();
        // the status's fields and the current run
        private readonly object _Sync = new object();
        private Run? _Run;
        private MonitoringState _State = MonitoringState.NotStarted;
        private MonitoringStartResult? _LastStart;
        private MonitoringFailure? _LastError;
        private DateTime? _StartedAt;
        private DateTime? _LastCheckAt;
        private DateTime? _NextCheckAt;
        private int _CheckNumber;
        private int _Searches;
        // recreation.gov blocks since, until when no check starts, and when that was last said. The service's, not a run's: a
        // Restart or a refresh's pause doesn't shorten the wait
        private DateTime? _BlockedSince;
        private DateTime _BlockedUntil;
        private DateTime _BlockSaidAt;

        internal MonitoringService(MonitoringOptions? Options = null)
        {
            _Options = Options ?? new MonitoringOptions();
        }

        // one start's own state
        private sealed class Run
        {
            internal CampertronInternalConfig Config = null!;
            internal RunningData Data = null!;
            internal CancellationTokenSource Cancel = null!;
            internal FileStream? Lock;
            internal Thread? Thread;
            internal readonly ManualResetEventSlim Ended = new ManualResetEventSlim(false);
            internal List<string> SearchFiles = new List<string>();
            // the request of this check that recreation.gov blocked, described, or null
            internal string? Blocked;
            internal NotificationDelivery Delivery = null!;
            internal bool StopRequested;
            // the sentence about campsites the campground data does not have, as the run's last check said it (null: it
            // had none): a later check says it as a warning again only when it differs (v0.5.0's PR 5, V050-D8)
            internal string? CampsitesNotMatched;
        }

        // ---- control ----

        // Starts the monitoring with the settings the host loaded, or says why not. Returns when the first check is about
        // to run (or the start was refused); HostToken, when the host has one, stops the run as Stop does, without waiting
        internal MonitoringStartResult Start(CampertronInternalConfig Config, CancellationToken HostToken = default)
        {
            lock (_Control)
            {
                if (GetStatus().IsRunning)
                {
                    return new MonitoringStartResult(MonitoringStartProblem.AlreadyRunning, new[] { "the monitoring is already running." }, null);
                }
                lock (_Sync)
                {
                    _Run = null;
                    _State = MonitoringState.Starting;
                    _LastStart = null;
                    _LastError = null;
                    _StartedAt = null;
                    _LastCheckAt = null;
                    _NextCheckAt = null;
                    _CheckNumber = 0;
                    _Searches = 0;
                }
                MonitoringStartResult Result;
                Run? Started = null;
                try
                {
                    Result = StartRun(Config, HostToken, out Started);
                }
                catch (Exception ex)
                {
                    Result = new MonitoringStartResult(MonitoringStartProblem.StartFailed, ConsoleUi.DescribeFailure(ex, Config), ex);
                }
                lock (_Sync)
                {
                    _LastStart = Result;
                    if (!Result.Started)
                    {
                        _State = MonitoringState.NotStarted;
                    }
                }
                //the checks begin only now, so the first event of a check never comes before Start's result is kept
                Started?.Thread!.Start();
                return Result;
            }
        }

        // Asks the run to end and waits until it has (see the class comment for what a check does then). Returns the
        // status at once when nothing runs. Called from one of the service's own events, it only asks: the run ends when
        // that event returns
        internal MonitoringStatus Stop()
        {
            Run? Current = RequestStop();
            if (Current != null && Current.Thread != Thread.CurrentThread)
            {
                lock (_Control)
                {
                    Current.Ended.Wait();
                }
            }
            return GetStatus();
        }

        // Stop, then Start with the settings given: the search files are read again and the check number starts from 1
        internal MonitoringStartResult Restart(CampertronInternalConfig Config, CancellationToken HostToken = default)
        {
            lock (_Control)
            {
                Stop();
                return Start(Config, HostToken);
            }
        }

        // Waits until the current run has ended (stopped or failed) and returns the status; at once when nothing runs.
        // The console's adapter waits here for as long as its process runs
        internal MonitoringStatus WaitForEnd()
        {
            Run? Current;
            lock (_Sync)
            {
                Current = _Run;
            }
            Current?.Ended.Wait();
            return GetStatus();
        }

        // the same with a limit: null when the run has not ended in time
        internal MonitoringStatus? WaitForEnd(TimeSpan Timeout)
        {
            Run? Current;
            lock (_Sync)
            {
                Current = _Run;
            }
            if (Current != null && !Current.Ended.Wait(Timeout))
            {
                return null;
            }
            return GetStatus();
        }

        private Run? RequestStop()
        {
            Run? Current;
            lock (_Sync)
            {
                Current = _Run;
                if (Current == null || Current.Ended.IsSet)
                {
                    return null;
                }
                Current.StopRequested = true;
            }
            try
            {
                Current.Cancel.Cancel();
            }
            catch (ObjectDisposedException)
            {
                //the run ended meanwhile
            }
            return Current;
        }

        internal MonitoringStatus GetStatus()
        {
            Run? Current;
            MonitoringStatus Snapshot;
            lock (_Sync)
            {
                Current = _Run;
                Snapshot = new MonitoringStatus
                {
                    State = _State,
                    StopRequested = Current != null && Current.StopRequested && !Current.Ended.IsSet,
                    StartedAt = _StartedAt,
                    Searches = _Searches,
                    CheckNumber = _CheckNumber,
                    LastCheckAt = _LastCheckAt,
                    NextCheckAt = _State == MonitoringState.Waiting ? _NextCheckAt : null,
                    SendProblems = Current?.Delivery.Problems ?? Array.Empty<MonitoringSendProblem>(),
                    Undelivered = Current?.Delivery.Undelivered ?? 0,
                    BlockedSince = _BlockedSince,
                    LastError = _LastError,
                    LastStart = _LastStart,
                    SearchFilesChangedSinceStart = false
                };
            }
            if (Current == null || !SearchFilesChanged(Current))
            {
                return Snapshot;
            }
            return new MonitoringStatus
            {
                State = Snapshot.State,
                StopRequested = Snapshot.StopRequested,
                StartedAt = Snapshot.StartedAt,
                Searches = Snapshot.Searches,
                CheckNumber = Snapshot.CheckNumber,
                LastCheckAt = Snapshot.LastCheckAt,
                NextCheckAt = Snapshot.NextCheckAt,
                SendProblems = Snapshot.SendProblems,
                Undelivered = Snapshot.Undelivered,
                BlockedSince = Snapshot.BlockedSince,
                LastError = Snapshot.LastError,
                LastStart = Snapshot.LastStart,
                SearchFilesChangedSinceStart = true
            };
        }

        // ---- the start ----

        private MonitoringStartResult StartRun(CampertronInternalConfig Config, CancellationToken HostToken, out Run? Started)
        {
            Started = null;
            if (!Notifications.IsMonitoring(Config.GeneralConfig?.OutputTo))
            {
                return new MonitoringStartResult(MonitoringStartProblem.NotMonitoring,
                    new[] { "the monitoring is not turned on: Output in General.yaml is not Email, Ntfy or Notifications." }, null);
            }
            //outputTo: Notifications uses what is turned on, so nothing turned on is nobody to notify (v0.7.1's PR 3): refused
            //before anything is searched, as every start that could not send. Email and Ntfy each need their own provider
            if (!Notifications.Senders.Any(S => S.Used(Config)))
            {
                return new MonitoringStartResult(MonitoringStartProblem.NoProvider, Notifications.NoProviderProblem(Config.ConfigPath), null);
            }
            //Email.yaml must hold what sending needs before anything is searched (TD-51, D41): the sample's empty server
            //and addresses used to fail only at the first send, after a whole search. Ntfy.yaml likewise when ntfy is
            //enabled or outputTo: Ntfy needs it (D67); a provider that can't be used is never ignored. Both throw
            foreach (NotificationSender Sender in Notifications.Senders.Where(S => S.Used(Config)))
            {
                Sender.CheckSettings(Config);
            }
            Report(new MonitoringEvent(MonitoringEventKind.Starting));
            //the SMTP password, from its configured source, once, here, for every send of these settings (D66): the file
            //smtpPasswordFile names, else CAMPERTRON_EMAIL_PASSWORD, else smtpPassword. A source that is configured but
            //can't be used stops the start, as D64's gate does: never a sign-in with another password. Then ntfy's access
            //token likewise (D67): tokenFile, else CAMPERTRON_NTFY_TOKEN, else none; never a publish without the token when
            //its source can't be used; then Pushover's two credentials (v0.7.1's PR 3)
            //OpenClaw's hook token and the webhook's token (v0.7.2's)
            foreach (NotificationSender Sender in Notifications.Senders.Where(S => S.Enabled(Config)))
            {
                if (Sender.SecretProblem(Config) is List<string> SecretProblem)
                {
                    return new MonitoringStartResult(Sender.SecretRefused, SecretProblem, null);
                }
            }
            //the search files are read once, here, for every check of this run (a change needs a restart). The checks
            //start only with a search to check (D64): with none, the monitoring would check nothing every minute for as
            //long as it ran, which looks healthy to a supervisor. Without a search file nothing is created: no example
            //search is checked in the operator's name (D65)
            string ConfigPath = Config.ConfigPath!;
            List<string> SearchFiles = SearchFilesSnapshot(ConfigPath);
            List<CampertronConfig> Searches = Load.LoadMonitoringSearches(ConfigPath, Text => Warning(Text, MonitoringWarningKind.SearchDates), null, out int SearchFileCount,
                out Load.EmailStartProblem? Problem, null, _Options.SearchNow);
            if (Problem != null)
            {
                return new MonitoringStartResult(MonitoringStartProblem.NoSearchToCheck,
                    Load.EmailStartProblemText(Problem.Value, SearchFileCount, Searches.Count, Notifications.ModeName(Config)), null);
            }
            //one monitoring at a time for a settings folder (D83): taken last of the checks, so a start that is refused for
            //any other reason has not even created the lock's file
            FileStream? Lock = MonitoringLock.TryAcquire(ConfigPath, out MonitoringLockProblem? LockProblem);
            if (Lock == null)
            {
                MonitoringLockProblem Why = LockProblem ?? MonitoringLockProblem.Unavailable;
                return new MonitoringStartResult(Why == MonitoringLockProblem.Held ? MonitoringStartProblem.LockHeld : MonitoringStartProblem.LockUnavailable,
                    MonitoringLock.Describe(Why, Notifications.ModeName(Config)), null);
            }
            Run New = new Run
            {
                Config = Config, Lock = Lock, SearchFiles = SearchFiles,
                Delivery = new NotificationDelivery(_Options.Now, Text => Warning(Text, MonitoringWarningKind.NotificationFailed), WorksAgain)
            };
            try
            {
                New.Cancel = CancellationTokenSource.CreateLinkedTokenSource(HostToken);
                New.Data = Load.PrepareRun(Config, Searches, Status);
                //the campgrounds' names, for a request's description in a warning (the console's list of the searches looks
                //them up too): a host that lists nothing says the same words
                foreach (string CampgroundId in New.Data.UniqueCampgroundIds)
                {
                    Cache.GetCampInfo(CampgroundId, Config.CachePath);
                }
                New.Data.Now = _Options.SearchNow;
                New.Data.Monitoring = new MonitoringRun(New.Cancel.Token, Status, Text => Warning(Text, MonitoringWarningKind.MonthNotChecked),
                    Description => New.Blocked = Description, Text => Warning(Text, MonitoringWarningKind.Retrying));
                Report(new MonitoringEvent(MonitoringEventKind.SearchesLoaded) { Searches = Searches.AsReadOnly() });
                New.Thread = new Thread(() => RunChecks(New)) { IsBackground = true, Name = "Campertron monitoring" };
            }
            catch
            {
                New.Cancel?.Dispose();
                Lock.Dispose();
                throw;
            }
            lock (_Sync)
            {
                _Run = New;
                _StartedAt = _Options.Now();
                _Searches = Searches.Count;
                _State = MonitoringState.Checking;
            }
            Started = New;
            return new MonitoringStartResult(MonitoringStartProblem.None, Array.Empty<string>(), null);
        }

        // the search files as a start finds them: each file's name, size and time of writing (metadata only), in a fixed
        // order. The status compares it with the folder later (SearchFilesChangedSinceStart)
        internal static List<string> SearchFilesSnapshot(string ConfigPath)
        {
            var Snapshot = new List<string>();
            foreach (string FilePath in ConfigFiles.SearchFiles(ConfigPath))
            {
                var Info = new FileInfo(FilePath);
                Snapshot.Add(Info.Name + "|" + Info.Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" +
                    Info.LastWriteTimeUtc.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            Snapshot.Sort(StringComparer.Ordinal);
            return Snapshot;
        }

        private static bool SearchFilesChanged(Run Current)
        {
            try
            {
                return !SearchFilesSnapshot(Current.Config.ConfigPath!).SequenceEqual(Current.SearchFiles, StringComparer.Ordinal);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                //a folder that can't be listed now is not the folder the start read
                return true;
            }
        }

        // ---- the checks ----

        private void RunChecks(Run Current)
        {
            Exception? Failure = null;
            try
            {
                CancellationToken Token = Current.Cancel.Token;
                RunningData RunData = Current.Data;
                CampertronInternalConfig Config = Current.Config;
                bool FirstCheck = true;
                //a block an earlier run of this service met is not over yet: this one waits for the rest of it first
                if (BlockLeft() is TimeSpan Left)
                {
                    SetWaiting(_Options.Now() + Left);
                    Wait(Left, Token);
                }
                while (true)
                {
                    Token.ThrowIfCancellationRequested();
                    //never a check of nothing: the start refused that, so an empty plan here is a defect, ended visibly
                    Load.RequireSearchesToCheck(RunData.CampertronConfigFiles);
                    if (!FirstCheck)
                    {
                        Load.RegenerateSearchDates(RunData.CampertronConfigFiles, _Options.SearchNow());
                    }
                    FirstCheck = false;
                    SetState(MonitoringState.Checking);
                    //each search with what it found, for the check's event (its host's view of the check): by the search
                    var Found = new System.Collections.Concurrent.ConcurrentDictionary<CampertronConfig, ConsoleConfigItem>(ReferenceEqualityComparer.Instance);
                    //the check's requests (v0.5.0's PR 2, V050-D1): the shared bounded fetch for this check alone, and
                    //the check's own HttpClient unless the requests are answered in memory; both let go when its
                    //searches have ended, however they ended
                    MonitoringRun Monitor = RunData.Monitoring!;
                    SearchHost Requests;
                    HttpSearchTransport? Owned = null;
                    IReadOnlyList<UnmatchedCampground> NotMatched;
                    try
                    {
                        //the campsite details this check reads from the search cache are the check's own (v0.5.0's
                        //PR 4, SA-10): a new set for each check, let go with the check, so nothing is kept between
                        //two checks and a check never reads what an earlier one read
                        RunData.CampsiteDetails = new CampsiteDetailSet();
                        //and so is its count of the campsites its answers name that the campground data does not have
                        //(v0.5.0's PR 5, V050-D8)
                        RunData.UnmatchedCampsites = new UnmatchedCampsiteSet();
                        Requests = CheckRequests(Monitor, Token, out Owned);
                        Monitor.Requests = Requests;
                        Parallel.ForEach(RunData.CampertronConfigFiles, ThisCampertronConfig =>
                        {
                            ConsoleConfigItem NewConfigItem = new ConsoleConfigItem();
                            NewConfigItem.Name = ThisCampertronConfig.DisplayName;
                            NewConfigItem.Source = ThisCampertronConfig;
                            NewConfigItem.Values = AvailabilityApi.GetAvailabilitiesByCampground(ThisCampertronConfig, ref RunData, Config);
                            RunData.AllConsoleConfigItems.Add(NewConfigItem);
                            Found[ThisCampertronConfig] = NewConfigItem;
                        });
                        NotMatched = RunData.UnmatchedCampsites.Counts();
                    }
                    finally
                    {
                        Monitor.Requests = null;
                        Owned?.Dispose();
                        RunData.CampsiteDetails = new CampsiteDetailSet();
                        RunData.UnmatchedCampsites = new UnmatchedCampsiteSet();
                    }
                    //a stop that came while the check searched: nothing of it is sent or recorded
                    Token.ThrowIfCancellationRequested();
                    //an unexpected problem of a request itself ends the monitoring as failed, as anything unexpected does
                    if (Requests.Defects.Count > 0)
                    {
                        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(Requests.Defects[0]);
                    }
                    //a block: the check is abandoned, as a stop abandons one, and the next one starts after the wait (D212)
                    if (Current.Blocked is string Described)
                    {
                        Current.Blocked = null;
                        Forget(RunData);
                        SetWaiting(Blocked(Described));
                        Wait(BlockWait, Token);
                        continue;
                    }
                    //a check whose every month went unanswered (no network) says nothing about a block
                    List<MonthMark> Asked = RunData.CampertronConfigFiles.SelectMany(S => Requests.MonthsOf(S).Values).ToList();
                    if (Asked.Count == 0 || Asked.Any(M => M.Checked))
                    {
                        BlockEnded();
                    }
                    int Number;
                    lock (_Sync)
                    {
                        Number = ++_CheckNumber;
                    }
                    //from here to the end of the report nothing reads the token: a check that sends finishes every
                    //notification and its records (D83)
                    var Checked = new List<MonitoringCheckedSearch>();
                    foreach (CampertronConfig Search in RunData.CampertronConfigFiles)
                    {
                        if (Found.TryGetValue(Search, out ConsoleConfigItem? Item))
                        {
                            Checked.Add(new MonitoringCheckedSearch(Search, (IReadOnlyList<ConsoleConfigValue>?)Item.Values ?? Array.Empty<ConsoleConfigValue>())
                            {
                                Months = Requests.MonthsOf(Search).OrderBy(M => M.Key).Select(M => new SearchMonthResult(M.Key, M.Value.Checked, M.Value.Reason)).ToList().AsReadOnly()
                            });
                        }
                    }
                    //campsites of this check's answers that the campground data does not have (v0.5.0's PR 5, V050-D8):
                    //one sentence with their count. Every check's report carries it while it lasts; as a warning it is
                    //said when a run's check first has it and again only when it differs, never at every check
                    string? NotMatchedText = UnmatchedCampsiteWording.Text(NotMatched);
                    if (NotMatchedText != null && !string.Equals(NotMatchedText, Current.CampsitesNotMatched, StringComparison.Ordinal))
                    {
                        Warning(NotMatchedText, MonitoringWarningKind.CampsitesNotMatched);
                    }
                    Current.CampsitesNotMatched = NotMatchedText;
                    ReportCheck(Config, RunData, Number, _Options.Report, _Options.Now, Current.Delivery, () => SetState(MonitoringState.Sending), Checked.AsReadOnly(), NotMatchedText);
                    Forget(RunData);
                    DateTime Finished = _Options.Now();
                    lock (_Sync)
                    {
                        _LastCheckAt = Finished;
                    }
                    SetWaiting(Finished + CheckInterval);
                    if (Token.IsCancellationRequested)
                    {
                        break;
                    }
                    //the wait between two checks; the check's line has already said when the next one is
                    Wait(CheckInterval, Token);
                }
            }
            catch (Exception ex)
            {
                Failure = ex;
            }
            finally
            {
                End(Current, Failure);
            }
        }

        // what a check found, cleared for the next one
        private static void Forget(RunningData RunData)
        {
            RunData.Urls.Clear();
            RunData.AllConsoleConfigItems.Clear();
            RunData.SiteData.Clear();
            RunData.FilteredAvailableData.Clear();
        }

        // ---- a block by recreation.gov (D212) ----

        // records and reports it, and gives when the next check starts: at once, then at most once an hour in words
        private DateTime Blocked(string Request)
        {
            DateTime Now = _Options.Now();
            bool Say;
            lock (_Sync)
            {
                Say = _BlockedSince == null || Now - _BlockSaidAt >= NotificationDelivery.RemindAfter || Now < _BlockSaidAt;
                _BlockedSince ??= Now;
                _BlockedUntil = Now + BlockWait;
                if (Say)
                {
                    _BlockSaidAt = Now;
                }
            }
            Report(new MonitoringEvent(MonitoringEventKind.Blocked) { Text = Say ? BlockedText(Request, _BlockedSince.Value, Now) : null, NextTry = Now + BlockWait });
            return Now + BlockWait;
        }

        private static string BlockedText(string Request, DateTime Since, DateTime Now) =>
            "recreation.gov limited Campertron's requests (too many requests; " + Request + "), so this check sent nothing." +
            (Since == Now ? string.Empty : " It has limited them since " + NotificationDelivery.When(Since) + ".") +
            " The monitoring goes on; the next check is in " + ConsoleUi.Count((int)BlockWait.TotalMinutes, "minute", "minutes") + ".";

        // a check was answered: a block is over, said once
        private void BlockEnded()
        {
            DateTime? Since;
            lock (_Sync)
            {
                Since = _BlockedSince;
                _BlockedSince = null;
            }
            if (Since is DateTime At)
            {
                WorksAgain("recreation.gov answers again (it had limited Campertron's requests since " + NotificationDelivery.When(At) + ").");
            }
        }

        // how long a block still holds the next check, or null. Never longer than its wait, whatever was done to the clock
        private TimeSpan? BlockLeft()
        {
            lock (_Sync)
            {
                if (_BlockedSince == null)
                {
                    return null;
                }
                TimeSpan Left = _BlockedUntil - _Options.Now();
                return Left <= TimeSpan.Zero ? null : Left < BlockWait ? Left : BlockWait;
            }
        }

        // One check's requests: the shared bounded fetch with the manual search's bounds (MonitoringOptions.Requests'
        // when a host gives them), the check's waits the host's (CheckWait) and each further attempt a warning. The
        // transport is the one given, else the check's own HttpClient (Owned, which the caller disposes); the tests'
        // in-memory download (AvailabilityApi.ConsoleDownload replaced) answers instead of it, as an answer with status 200
        private SearchHost CheckRequests(MonitoringRun Monitor, CancellationToken Token, out HttpSearchTransport? Owned)
        {
            Owned = null;
            SearchHostOptions Given = _Options.Requests ?? new SearchHostOptions();
            SearchTransport? Transport = Given.Transport;
            if (Transport == null && _Options.HttpHandler == null && AvailabilityApi.InMemoryDownload() is Func<string, string> Download)
            {
                Transport = (Request, RequestToken) => new SearchResponse(200, Download(Request.Url));
            }
            if (Transport == null)
            {
                Owned = new HttpSearchTransport(Given.MaxResponseBytes, _Options.HttpHandler?.Invoke());
                Transport = Owned.Send;
            }
            var Bounds = new SearchHostOptions
            {
                RequestTimeout = Given.RequestTimeout,
                RetryDelay = Given.RetryDelay,
                HeavyTrafficDelay = Given.HeavyTrafficDelay,
                MaxResponseBytes = Given.MaxResponseBytes,
                Wait = _Options.CheckWait,
                Retrying = Monitor.Retrying
            };
            return new SearchHost(Bounds, Transport, Token, null, Array.Empty<(string, SearchState)>());
        }

        private void Wait(TimeSpan Delay, CancellationToken Token)
        {
            if (_Options.Wait != null)
            {
                _Options.Wait(Delay, Token);
            }
            else
            {
                Token.WaitHandle.WaitOne(Delay);
            }
        }

        // The report of one check, after its searches: the re-arm, the gate (an opening without a Camp.History marker), the
        // check's event and, when there is news, its notifications. First the markers of the nights this check saw
        // unavailable are removed (D104: only from the months it fetched and read, so never from a month that was not
        // checked, whose answer RunData.SiteData never holds; a failure only warns), so that they are
        // notified again if they become available again; a later failure of the check undoes nothing of it. Camp.History
        // gets no marker before the notifications: each search's openings are recorded once a provider delivered them
        // (NotificationDelivery.Deliver), and the run's other hits after the last one, but only when no search is left with an
        // opening nobody delivered (TD-14, D67, D212): otherwise openings nobody was told of would be marked. A failed send
        // is no exception here; the run's Delivery says it and keeps what follows from it. When openings wait and no provider
        // can be tried yet, the check says so and sends nothing. Sending is called once, before the first notification.
        // Reached only by a check whose searches all completed
        internal static void ReportCheck(CampertronInternalConfig Config, RunningData RunData, int Number, Action<MonitoringEvent>? Report, Func<DateTime> Now,
            NotificationDelivery Delivery, Action? Sending = null, IReadOnlyList<MonitoringCheckedSearch>? Checked = null, string? CampsitesNotMatched = null)
        {
            //a night this check saw unavailable can be notified again (its months only: RunData.SiteData holds a month once
            //its answer was read)
            NotificationHistory.RearmResult Rearmed = NotificationHistory.Rearm(Config, RunData.SiteData);
            if (Rearmed.NotRemoved > 0)
            {
                Report?.Invoke(new MonitoringEvent(MonitoringEventKind.Warning) { Text = NotificationHistory.NotRemovedText(Rearmed.NotRemoved), Warning = MonitoringWarningKind.HistoryNotRemoved });
            }
            //determine if there are new entries
            bool NewEntries = Load.HasUnreportedEntries(new List<AvailableData>(RunData.FilteredAvailableData), Config);
            bool Sends = NewEntries && RunData.FilteredAvailableData.Count() > 0;
            List<ConsoleConfigItem> Ordered = RunData.AllConsoleConfigItems.OrderBy(p => p.Name).ToList();
            var History = new NotificationHistoryAccess
            {
                Undelivered = Search => Load.OpeningsOf(Search.Values).Count(O => !Load.HasNotificationMarker(Config, O.Date, O.CampsiteID)),
                Record = Search => Load.RecordNotificationHistory(Load.OpeningsOf(Search.Values), Config)
            };
            NotificationPlan? Plan = Sends ? Delivery.Plan(Config, Ordered, History) : null;
            bool Waits = Plan?.Waits == true;
            Report?.Invoke(new MonitoringEvent(MonitoringEventKind.CheckReported)
            {
                CheckNumber = Number,
                SearchCount = RunData.AllConsoleConfigItems.Count,
                NewOpenings = Sends && !Waits ? RunData.FilteredAvailableData.Count() : 0,
                WaitingOpenings = Waits ? Delivery.Undelivered : 0,
                NextTry = Plan?.NextTry,
                Planned = Plan?.Planned ?? Notifications.Planned(Config, RunData.AllConsoleConfigItems),
                Checked = Checked,
                CampsitesNotMatched = CampsitesNotMatched
            });
            if (Plan == null)
            {
                Delivery.NothingToSend();
                return;
            }
            if (Waits)
            {
                return;
            }
            Sending?.Invoke();
            Delivery.Deliver(Config, Plan, History, new DeliveryOutput(Now,
                (Sender, Name, Openings) => Report?.Invoke(new MonitoringEvent(Sender.SentEvent) { SearchName = Name, Openings = Openings })));
            //every opening was delivered: the run's other hits (those no notification shows) are recorded now, so the history
            //of the check is complete. A search with consecutiveDays below 1 has none since v0.5.0's PR 3 (V050-D6): it is a
            //search of single nights, whose openings its own notification shows
            if (Delivery.Undelivered == 0)
            {
                Load.RecordNotificationHistory(Load.HitsOf(RunData.FilteredAvailableData), Config);
            }
            Report?.Invoke(new MonitoringEvent(MonitoringEventKind.DeliveriesFinished));
        }

        private void End(Run Current, Exception? Failure)
        {
            //the lock goes first: once the status says the run has ended, another monitoring can start
            try
            {
                Current.Lock?.Dispose();
            }
            catch (IOException)
            {
                //closing an empty file that was never written
            }
            Current.Lock = null;
            DateTime At = _Options.Now();
            lock (_Sync)
            {
                Exception? Error = Failure != null && !(Current.Cancel.IsCancellationRequested && IsCancellation(Failure)) ? Failure : null;
                if (Error != null)
                {
                    _LastError = new MonitoringFailure(At, Error, ConsoleUi.DescribeFailure(Error, Current.Config));
                    _State = MonitoringState.Failed;
                }
                else
                {
                    _State = MonitoringState.Stopped;
                }
                _NextCheckAt = null;
            }
            Current.Cancel.Dispose();
            Current.Ended.Set();
        }

        // true when a failure is only the stop itself: the searches' own cancellation, alone or gathered by Parallel.ForEach
        private static bool IsCancellation(Exception Failure)
        {
            if (Failure is AggregateException Many)
            {
                return Many.Flatten().InnerExceptions.All(Inner => Inner is OperationCanceledException);
            }
            return Failure is OperationCanceledException;
        }

        private void SetWaiting(DateTime NextCheckAt)
        {
            lock (_Sync)
            {
                _NextCheckAt = NextCheckAt;
                _State = MonitoringState.Waiting;
            }
        }

        private void SetState(MonitoringState State)
        {
            lock (_Sync)
            {
                _State = State;
            }
        }

        private void Report(MonitoringEvent Event) => _Options.Report?.Invoke(Event);
        private void WorksAgain(string Text) => Report(new MonitoringEvent(MonitoringEventKind.WorksAgain) { Text = Text });
        private void Status(string Text) => Report(new MonitoringEvent(MonitoringEventKind.Status) { Text = Text });
        private void Warning(string Text, MonitoringWarningKind About) => Report(new MonitoringEvent(MonitoringEventKind.Warning) { Text = Text, Warning = About });
    }
}
