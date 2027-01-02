using CampertronLibrary.function.Base;

// The host-neutral monitoring service's options, events, status and results (v0.3.0, decisions D83 and D90;
// business-rules.md §29). MonitoringService runs the unattended monitoring's checks (outputTo: Email or Ntfy): its start
// checks, the monitoring lock, the search files read once, then a check every minute until it is stopped. A failed send and
// a block by recreation.gov don't end it (D212). The console's monitoring reaches it through MonitoringConsole, which
// writes its events through ConsoleUi exactly as the loop wrote them before the service and keeps the console's exit
// codes. Nothing here writes to a console, waits for a key or ends the process, and nothing here is static state: a
// service's check number, status and lock belong to that service.

// what a monitoring service is doing
internal enum MonitoringState
{
    // never started, or its last start was refused (MonitoringStatus.LastStart says why)
    NotStarted,
    // Start is checking the settings, the secrets, the search files and the lock
    Starting,
    // a check is searching; a stop ends it at its next checkpoint, and nothing of it is sent or recorded
    Checking,
    // a check is sending its notifications and recording them; a stop waits until it has finished both
    Sending,
    // between two checks
    Waiting,
    // stopped on request; the lock is released
    Stopped,
    // a check failed (MonitoringStatus.LastError); the lock is released and nothing starts the monitoring again by itself
    Failed
}

// why a start did not start the monitoring
internal enum MonitoringStartProblem
{
    None,
    // this service is already monitoring
    AlreadyRunning,
    // outputTo is not Email, Ntfy or Notifications: there is no monitoring to start
    NotMonitoring,
    // the start threw (MonitoringStartResult.Error): a provider's settings file refused, a search file refused, or anything
    // else. The console rethrows it, so the failure is reported as it always was
    StartFailed,
    // the SMTP password's configured source can't be used (D66)
    SmtpPassword,
    // ntfy's token source can't be used (D67)
    NtfyToken,
    // no search to check (D64): no search file, none Enabled (autoRun), or none with a campgroundID
    NoSearchToCheck,
    // another monitoring holds the settings folder's monitoring lock (D83)
    LockHeld,
    // the monitoring lock's file can't be created or opened in the settings folder
    LockUnavailable,
    // outputTo: Notifications, and no provider is turned on (v0.7.1's PR 3)
    NoProvider,
    // a source of one of Pushover's credentials can't be used, or there is none (v0.7.1's PR 3)
    PushoverCredential,
    // OpenClaw's hook token's source can't be used, or there is none (v0.7.2's PR 3)
    OpenClawToken,
    // the webhook token's configured source can't be used (v0.7.2's PR 5); none at all is no problem
    WebhookToken
}

// how a start ended. Lines are the words for the user, the first one the problem (the console writes it after
// "Error: "); they hold no value of a settings file, no password, token or topic, and no path, except that the words of
// a start that threw (StartFailed) are ConsoleUi.DescribeFailure's, which name the settings file the failure belongs to
internal sealed class MonitoringStartResult
{
    internal MonitoringStartResult(MonitoringStartProblem Problem, IReadOnlyList<string> Lines, Exception? Error)
    {
        this.Problem = Problem;
        this.Lines = Lines;
        this.Error = Error;
    }
    internal bool Started => Problem == MonitoringStartProblem.None;
    internal MonitoringStartProblem Problem { get; }
    internal IReadOnlyList<string> Lines { get; }
    // the exception of a start that threw (StartFailed), else null
    internal Exception? Error { get; }
}

// what the service reports while it starts and checks, in the order it happens and on the thread it happens on (the
// caller's during Start, the service's own afterwards)
internal enum MonitoringEventKind
{
    // the settings passed their checks: the monitoring is about to resolve its secrets and read the search files
    Starting,
    // a status line (Text): a campground's details are being prepared
    Status,
    // a warning (Text): a search's dates, a request that is tried again, a month that was not checked (v0.5.0's PR 2), a
    // Camp.History marker that could not be removed
    Warning,
    // the search files were read and their campgrounds prepared (Searches): what every check of this run checks
    SearchesLoaded,
    // a check searched (CheckNumber, SearchCount) and found NewOpenings to notify (0: nothing new); Planned (Emails and
    // NtfyMessages of it) is what it sends now
    CheckReported,
    // one search's email was sent (SearchName, Openings)
    EmailSent,
    // one search's ntfy notification was published (SearchName, Openings)
    NtfySent,
    // every notification of the check was sent and recorded; the next check follows after the wait
    DeliveriesFinished,
    // one search's Pushover notification was sent (SearchName, Openings)
    PushoverSent,
    // recreation.gov blocked a check (v0.7.2's PR 2, D212): the check is abandoned, nothing of it is sent or recorded, and the
    // next one starts at NextTry. At every block; Text is its warning, or null when it was said less than an hour ago
    Blocked,
    // what failed works again (Text): a provider, a search's message, or recreation.gov after a block
    WorksAgain,
    // OpenClaw accepted one search's notification (SearchName, Openings)
    OpenClawSent,
    // the webhook answered one search's notification with success (SearchName, Openings)
    WebhookSent
}

// What a Warning event is about (v0.6.0's PR 2, PS-03), so a host that keeps a view of the monitoring can tell a lasting
// note of the start from a notice of the moment without reading the words. The console's adapter never reads it: it writes
// every warning's Text as it always did
internal enum MonitoringWarningKind
{
    // not said (an event made without it)
    Unspecified,
    // a search's dates hold a word that is no date, said once when the start reads the search files
    SearchDates,
    // a request of a check is tried again after its wait (each further attempt of a month, within the bounds)
    Retrying,
    // a month a check could not check, for the search that needed it (the check's report carries the months too)
    MonthNotChecked,
    // campsites of a check's answers that the campground data does not have (the check's report carries the sentence too)
    CampsitesNotMatched,
    // Camp.History markers a check should have removed are still there (said before that check's report)
    HistoryNotRemoved,
    // a notification could not be sent (v0.7.2's PR 2, D212): when it begins to fail, when the kind changes, then at most once an
    // hour. The monitoring goes on
    NotificationFailed
}

internal sealed class MonitoringEvent
{
    internal MonitoringEvent(MonitoringEventKind Kind)
    {
        this.Kind = Kind;
    }
    internal MonitoringEventKind Kind { get; }
    internal string? Text { get; init; }
    // Warning: what the warning is about
    internal MonitoringWarningKind Warning { get; init; }
    internal IReadOnlyList<CampertronConfig>? Searches { get; init; }
    internal int CheckNumber { get; init; }
    internal int SearchCount { get; init; }
    internal int NewOpenings { get; init; }
    // CheckReported: how many notifications each provider has for the check, email's and ntfy's by name
    internal NotificationCounts Planned { get; init; } = NotificationCounts.None;
    internal int Emails
    {
        get => Planned[NotificationProvider.Email];
        init => Planned = Planned.With(NotificationProvider.Email, value);
    }
    internal int NtfyMessages
    {
        get => Planned[NotificationProvider.Ntfy];
        init => Planned = Planned.With(NotificationProvider.Ntfy, value);
    }
    // CheckReported (v0.7.2's PR 2): openings that wait because no provider can be tried yet, and when one is (NextTry). Then
    // NewOpenings is 0, for they were found before, and nothing is sent
    internal int WaitingOpenings { get; init; }
    // CheckReported with WaitingOpenings; Blocked: when the next check starts
    internal DateTime? NextTry { get; init; }
    internal string? SearchName { get; init; }
    internal int Openings { get; init; }
    // CheckReported: each search the check searched with what it found (its output stream), in the order the start loaded
    // the searches (v0.3.0's PR 8, D98: the web UI's monitoring page shows the last check). The lists are the check's own: the
    // run lets go of them after the check, so a host copies what it keeps during the event and changes nothing. Null for a check
    // reported alone (MonitoringConsole.ReportCheck); the console's adapter never reads it
    internal IReadOnlyList<MonitoringCheckedSearch>? Checked { get; init; }
    // CheckReported: the sentence about the campsites this check's answers named that the campground data does not have
    // (v0.5.0's PR 5, V050-D8; UnmatchedCampsiteWording.Text: a count and campground names, fixed words), or null when
    // every campsite was matched. A host shows it with the check; the service also says it as a Warning when a run first
    // sees it or it changes. It changes nothing of what the check found, sends or records
    internal string? CampsitesNotMatched { get; init; }
}

// one search of a check and what it found: its output stream as the console, the email and ntfy compose it from
internal sealed record MonitoringCheckedSearch(CampertronConfig Search, IReadOnlyList<ConsoleConfig.ConsoleConfigValue> Values)
{
    // the months the check needed for this search (their first days, in order), each checked or not checked and why
    // (v0.5.0's PR 2, V050-D1: a check ends with a month not checked instead of asking for it without end). A month that
    // was not checked is never a month without availability: it added no month to Values, only its note
    internal IReadOnlyList<SearchMonthResult> Months { get; init; } = Array.Empty<SearchMonthResult>();
}

// what can't be sent now (v0.7.2's PR 2, D212): the provider, and the search when only that search's message is refused; since
// when, when it is tried again at the earliest (null: with the next notification) and the provider's fixed words
internal sealed record MonitoringSendProblem(NotificationProvider Provider, string? Search, DateTime Since, DateTime? NextTry, IReadOnlyList<string> Lines);

// a check that failed and ended the monitoring: never for a failed send or a block (D212). Lines are ConsoleUi.DescribeFailure's words for it (every password the
// run knows, ntfy's token and its topic removed); Error is the exception itself, which the console rethrows
internal sealed class MonitoringFailure
{
    internal MonitoringFailure(DateTime At, Exception Error, IReadOnlyList<string> Lines)
    {
        this.At = At;
        this.Error = Error;
        this.Lines = Lines;
    }
    internal DateTime At { get; }
    internal Exception Error { get; }
    internal IReadOnlyList<string> Lines { get; }
}

// a snapshot of a service, safe to keep: nothing in it changes afterwards
internal sealed class MonitoringStatus
{
    internal MonitoringState State { get; init; }
    // a stop was asked for and the run has not ended yet
    internal bool StopRequested { get; init; }
    // when the current or last run started (the service's clock), null before the first
    internal DateTime? StartedAt { get; init; }
    // how many searches the current or last run checks at every check
    internal int Searches { get; init; }
    // the number of the last check the current or last run reported; 0 before its first. Every start counts from 1
    internal int CheckNumber { get; init; }
    // when that check finished: its notifications sent and recorded, or nothing new found
    internal DateTime? LastCheckAt { get; init; }
    // when the next check starts, while the service waits for it
    internal DateTime? NextCheckAt { get; init; }
    // what can't be sent now, and how many openings the last check left without a delivery: what a run that ended left is kept
    // until the next start
    internal IReadOnlyList<MonitoringSendProblem> SendProblems { get; init; } = Array.Empty<MonitoringSendProblem>();
    internal int Undelivered { get; init; }
    // recreation.gov blocked the last check: since when, until a check is answered again
    internal DateTime? BlockedSince { get; init; }
    // why the last run ended, if a check failed
    internal MonitoringFailure? LastError { get; init; }
    // the search files in the settings folder are not the ones the current or last run read when it started (a file
    // added, removed, or its size or time of writing changed). Read from the files' metadata, never their contents
    internal bool SearchFilesChangedSinceStart { get; init; }
    // the last start's result, null before the first
    internal MonitoringStartResult? LastStart { get; init; }
    internal bool IsRunning => State == MonitoringState.Starting || State == MonitoringState.Checking || State == MonitoringState.Sending || State == MonitoringState.Waiting;
}

// what a host gives a monitoring service. Every member has a default that writes and ends nothing
internal sealed class MonitoringOptions
{
    // receives the service's events (the console's adapter writes its lines from them); null: nothing is reported
    internal Action<MonitoringEvent>? Report { get; init; }
    // the service's clock: the status's times and the time a results email carries
    internal Func<DateTime> Now { get; init; } = () => DateTime.Now;
    // the clock the searches read (v0.5.0's PR 1, D171): for a search's dates when the start loads it and before every
    // later check, and by a check's searches (RunningData.Now). The local system clock, read at each of those places as
    // before; apart from Now above, whose times a status and an email only show. Tests give another
    internal Func<DateTime> SearchNow { get; init; } = () => DateTime.Now;
    // a check's own waits: 30 seconds before another attempt of a failed request, a second in heavy traffic (since
    // v0.5.0's PR 2 the shared bounded fetch's, SearchHostOptions.Wait; a search no longer waits half a second at a time for
    // a month another search fetches: it is released when that fetch ends). It returns after the delay, or sooner once the
    // token is canceled (a stop). Null (the default): the wait on the token for the delay. Tests replace it so that such a
    // wait takes no time
    internal Action<TimeSpan, CancellationToken>? CheckWait { get; init; }
    // the bounds of a check's requests (v0.5.0's PR 2, V050-D1): null (the default) the manual search's own
    // (SearchHostOptions' defaults: at most three requests for a month, a 30-second timeout, 30 seconds before another
    // attempt, a second after heavy traffic, at most 32 MB an answer). Tests shorten the timeout or give a transport of
    // their own; its Wait and Retrying are the service's (CheckWait above and the check's warning)
    internal CampertronLibrary.function.RecDotOrg.search.SearchHostOptions? Requests { get; init; }
    // the handler of a check's own HttpClient, made for each check and disposed with it (the client is the check's:
    // HttpSearchTransport). Null (the default): HttpClient's own. Tests count them and answer in memory or on loopback
    internal Func<HttpMessageHandler>? HttpHandler { get; init; }
    // the wait between two checks: it returns after the delay, or sooner once the token is canceled (a stop). The default
    // waits on the token for the delay. Tests replace it to end or to hold the loop
    internal Action<TimeSpan, CancellationToken>? Wait { get; init; }
}
