using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.RecDotOrg.api;
using CampertronLibrary.function.RecDotOrg.monitoring;
using CampertronLibrary.function.RecDotOrg.search;
using CampertronUnitTests.function.Base;
using CampertronUnitTests.function.RecDotOrg.search;

namespace CampertronUnitTests.function.RecDotOrg.monitoring
{
    // v0.5.0's PR 2 (V050-D1): a monitoring's check asks for a month within the manual search's bounds and ends with a
    // month not checked instead of asking for it without end. These are the regression tests of that rule; they replace
    // PR 1's characterization of the request loop as it was (the answer without campsites that never returned, the request
    // tried again every 30 seconds without limit, the status that was never read, the search waiting half a second at a
    // time for another search's month).
    //
    // Every answer is synthetic: the tests' download seam (a body, taken as an answer with status 200), a transport of the
    // test's own, or a check's own HttpClient against a listener on 127.0.0.1. Nothing is sent to recreation.gov, an SMTP
    // server or an ntfy server. The searches' clock is fixed (MonitoringOptions.SearchNow) and a wait before another
    // attempt takes no time (MonitoringOptions.CheckWait); no test waits 30 real seconds, and none can run without end:
    // every wait of a test has a limit.
    public class MonitoringRequestBoundTests : MonitoringTestBase
    {
        // 10 March 2027, 09:30: a search of "7 days out" has the nights of 10 to 17 March, all in one month; the night of
        // the 10th has begun, so a check finds the seven nights 11 to 17
        internal static readonly DateTime Clock = new DateTime(2027, 3, 10, 9, 30, 0);
        internal static readonly DateTime March = new DateTime(2027, 3, 1);
        // 28 March 2027, 09:30: the same search has nights in two months: 29 to 31 March and 1 to 4 April
        private static readonly DateTime MonthEnd = new DateTime(2027, 3, 28, 9, 30, 0);
        private static readonly DateTime April = new DateTime(2027, 4, 1);
        private static readonly TimeSpan RetryWait = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan Minute = TimeSpan.FromMinutes(1);
        // a stop must end a check well within this
        private static readonly TimeSpan Prompt = TimeSpan.FromSeconds(10);

        // a check's own waits, recorded with their tokens: the first Pass of them return at once, the next holds until the
        // monitoring is stopped or the test releases it (so a check that asked without end would wait there, for the test's
        // own limit, and never spin)
        private sealed class CheckWaits
        {
            internal readonly ConcurrentQueue<TimeSpan> Delays = new();
            internal readonly ConcurrentQueue<CancellationToken> Tokens = new();
            internal readonly ManualResetEventSlim Holding = new(false);
            internal readonly ManualResetEventSlim Release = new(false);
            // more than any check of these tests makes: were a bound missing, the next wait would hold instead of spinning
            internal int Pass = 12;
            private int Count;

            internal void Wait(TimeSpan Delay, CancellationToken Token)
            {
                Delays.Enqueue(Delay);
                Tokens.Enqueue(Token);
                if (Interlocked.Increment(ref Count) > Pass)
                {
                    Holding.Set();
                    WaitHandle.WaitAny(new[] { Token.WaitHandle, Release.WaitHandle });
                }
            }
        }

        private static string UrlOf(string Id) => AvailabilityApi.MonthUrl(Id, March);
        private static string UrlOf(string Id, DateTime Month) => AvailabilityApi.MonthUrl(Id, Month);

        private static List<string> Warnings(Recorder Run) => Run.Of(MonitoringEventKind.Warning).Select(E => E.Text!).ToList();

        private static string RetryWarning(int Attempt, string Reason, string Request = "FIXTURE CAMPGROUND, March 2027") =>
            "the request to recreation.gov for " + Request + " failed (attempt " + Attempt + ": " + Reason + "); retrying in 30 seconds.";

        private static string NotChecked(string Reason, string Facts) => Reason + ", so this month was not checked. (" + Facts + ")";

        // each check's searches, copied during its event (the run lets go of its lists after the check)
        private sealed record Seen(int Number, string? Name, List<ConsoleConfig.ConsoleConfigValue> Values, List<SearchMonthResult> Months);

        private static Action<MonitoringEvent> Keep(ConcurrentQueue<Seen> Into) => Event =>
        {
            if (Event.Kind == MonitoringEventKind.CheckReported)
            {
                foreach (MonitoringCheckedSearch Checked in Event.Checked!)
                {
                    Into.Enqueue(new Seen(Event.CheckNumber, Checked.Search.DisplayName, Checked.Values.ToList(), Checked.Months.ToList()));
                }
            }
        };

        private static List<ConsoleConfig.OutputKind> Kinds(Seen Search) => Search.Values.Select(V => V.Kind).Distinct().OrderBy(K => K).ToList();
        private static List<string> Notes(Seen Search) => Search.Values.Where(V => V.Kind == ConsoleConfig.OutputKind.Text && !string.IsNullOrWhiteSpace(V.ConfigValue)).Select(V => V.ConfigValue!).ToList();

        // A gate before the download seam, for a test that looks at what one check left before the next one asks: closed
        // by the test's event handler when a check is reported (its requests are over then), it holds the next check's
        // first request, before that request is recorded, until the test opens it again. Bounded: a held request gives up
        // after the tests' limit
        private static ManualResetEventSlim GateTheNextCheck()
        {
            var Gate = new ManualResetEventSlim(true);
            Func<string, string> Download = AvailabilityApi.ConsoleDownload;
            AvailabilityApi.ConsoleDownload = Url =>
            {
                if (!Gate.Wait(Long))
                {
                    throw new TimeoutException("the test did not let the next check ask");
                }
                return Download(Url);
            };
            return Gate;
        }

        // a marker of Camp.History, made as a delivered notification leaves it
        private string Marker(int Month, int Day, string Site)
        {
            string Folder = Path.Join(HistoryPath, "2027", Month.ToString(System.Globalization.CultureInfo.InvariantCulture), Day.ToString(System.Globalization.CultureInfo.InvariantCulture), Site);
            Directory.CreateDirectory(Folder);
            return Folder;
        }

        // every email of the test with its page and its text, in place of the base's record of the names alone
        private ConcurrentQueue<(string Name, string Html, string Text)> KeepEmails()
        {
            var Sent = new ConcurrentQueue<(string Name, string Html, string Text)>();
            CampsiteConfig.SendResultsEmail = (Settings, Message) =>
            {
                string Html = ResultsEmails.Html(Message);
                string Text = ResultsEmails.Text(Message);
                Message.Dispose();
                string Name = Regex.Match(Html, "<h2[^>]*>(.*?)</h2>").Groups[1].Value;
                Emails.Enqueue(Name);
                Sent.Enqueue((Name, Html, Text));
            };
            return Sent;
        }

        // ---- an answer without campsites (SA-01) ----

        // An answer that is JSON and holds no campsites (only "count", an empty object, an empty array) is no month. Before
        // PR 2 the request loop read the same text again without end, and a Stop waited without end too. Now the month is
        // asked for three times, 30 seconds apart, and then it is not checked: the check says so, shows no month for it,
        // re-arms and records nothing, reports, and the next check comes after the usual minute
        [TestCase("{\"count\":0}")]
        [TestCase("{}")]
        [TestCase("[]")]
        public void AnAnswerWithoutCampsites_IsAskedForThreeTimes_ThenTheMonthIsNotChecked_AndTheCheckReports(string Body)
        {
            WriteSearch("Trip.yaml", "Trip");
            string Notified = Marker(3, 12, Sites(Campground)[0]);
            Answer = Url => Body;
            var Waits = new CheckWaits();
            var Checks = new ConcurrentQueue<Seen>();
            Recorder Run = NewService(SearchNow: () => Clock, CheckWait: Waits.Wait, OnEvent: Keep(Checks));
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(1);

            Assert.That(Requested, Is.EqualTo(Enumerable.Repeat(UrlOf(Campground), SearchHostOptions.MaxAttempts)), "three requests for the month, and no more");
            Assert.That(Waits.Delays, Is.EqualTo(new[] { RetryWait, RetryWait }), "30 seconds before the second and the third");
            const string Reason = "recreation.gov's answer held no availability for the month";
            Assert.That(Warnings(Run), Is.EqualTo(new[]
            {
                RetryWarning(1, Reason),
                RetryWarning(2, Reason),
                "\"Trip\": " + NotChecked(Reason, "FIXTURE CAMPGROUND, March 2027, HTTP 200, 3 requests")
            }), "the last says the status the answers came with, as the console's Search does");
            MonitoringEvent Check = Run.Of(MonitoringEventKind.CheckReported).Single();
            Assert.That((Check.CheckNumber, Check.SearchCount, Check.NewOpenings, Check.Emails), Is.EqualTo((1, 1, 0, 1)));
            Seen Trip = Checks.Single();
            Assert.That(Trip.Months, Is.EqualTo(new[] { new SearchMonthResult(March, false, SearchIssueCode.UnexpectedResponse) }), "the month, not checked, and why");
            Assert.That(Kinds(Trip), Has.None.EqualTo(ConsoleConfig.OutputKind.MonthHeader).And.None.EqualTo(ConsoleConfig.OutputKind.NoEntries),
                "no month in the stream: it never reads as a month without availability");
            Assert.That(Notes(Trip), Is.EqualTo(new[] { "\t" + NotChecked(Reason, "FIXTURE CAMPGROUND, March 2027, HTTP 200, 3 requests") }), "the stream says the same as the warning");
            Assert.That(Directory.Exists(Notified), Is.True, "the marker stays: a month that was not checked re-arms nothing");
            Assert.That((Emails.Count, Published.Count, Markers().Count), Is.EqualTo((0, 0, 1)), "nothing sent, nothing recorded");
            Assert.That(Run.Delays, Is.EqualTo(new[] { Minute }), "the next check after the usual minute");
            MonitoringStatus Status = Run.Service.GetStatus();
            Assert.That((Status.State, Status.CheckNumber, Status.LastError), Is.EqualTo((MonitoringState.Waiting, 1, (MonitoringFailure?)null)), "the check finished; it is no failure");
            MonitoringStatus Stopped = Run.Service.Stop();
            Assert.That((Stopped.State, Stopped.LastError, LockIsHeld()), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null, false)));
            AssertNothingOnTheConsole();
        }

        // The same answer while the monitoring is stopped: the Stop that waited without end before PR 2 now ends the check
        // in its wait before the next attempt, and nothing of the check is reported, sent or recorded
        [TestCase("{\"count\":0}")]
        [TestCase("{}")]
        [TestCase("[]")]
        public void AStop_EndsACheckThatGotAnAnswerWithoutCampsites(string Body)
        {
            WriteSearch("Trip.yaml", "Trip");
            Answer = Url => Body;
            var Waits = new CheckWaits { Pass = 0 };
            Recorder Run = NewService(SearchNow: () => Clock, CheckWait: Waits.Wait);
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Assert.That(Waits.Holding.Wait(Long), Is.True, "the check waits before its second request");

            var Timer = System.Diagnostics.Stopwatch.StartNew();
            MonitoringStatus Stopped = Run.Service.Stop();

            Assert.That(Timer.Elapsed, Is.LessThan(Prompt), "the stop ended the check");
            Assert.That((Stopped.State, Stopped.LastError, Stopped.CheckNumber), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null, 0)));
            Assert.That(Requested, Has.Count.EqualTo(1), "no further request after the stop");
            Assert.That(Run.Of(MonitoringEventKind.CheckReported), Is.Empty);
            Assert.That((Emails.Count, Published.Count, Markers().Count, LockIsHeld()), Is.EqualTo((0, 0, 0, false)));
            AssertNothingOnTheConsole();
        }

        // ---- a request that keeps failing (SA-02): what counts as an attempt ----

        private static IEnumerable<TestCaseData> FailingAnswers()
        {
            yield return new TestCaseData(new Func<string>(() => throw new HttpRequestException("the test's recreation.gov is down")), nameof(SearchIssueCode.NetworkFailure),
                "recreation.gov could not be reached").SetArgDisplayNames("a transport failure");
            yield return new TestCaseData(new Func<string>(() => throw new IOException("the test's connection broke")), nameof(SearchIssueCode.NetworkFailure),
                "recreation.gov could not be reached").SetArgDisplayNames("a broken connection");
            yield return new TestCaseData(new Func<string>(() => throw new TimeoutException()), nameof(SearchIssueCode.Timeout),
                "recreation.gov did not answer in time").SetArgDisplayNames("a timeout of the transport");
            yield return new TestCaseData(new Func<string>(() => "<html><body><h1>503 Service Unavailable</h1></body></html>"), nameof(SearchIssueCode.MalformedResponse),
                "recreation.gov's answer could not be read").SetArgDisplayNames("a body that is no JSON");
            yield return new TestCaseData(new Func<string>(() => string.Empty), nameof(SearchIssueCode.MalformedResponse),
                "recreation.gov's answer could not be read").SetArgDisplayNames("an empty body");
            yield return new TestCaseData(new Func<string>(() => "{\"campsites\":{"), nameof(SearchIssueCode.MalformedResponse),
                "recreation.gov's answer could not be read").SetArgDisplayNames("JSON cut short");
            yield return new TestCaseData(new Func<string>(() => "null"), nameof(SearchIssueCode.UnexpectedResponse),
                "recreation.gov's answer held no availability for the month").SetArgDisplayNames("the JSON null");
            yield return new TestCaseData(new Func<string>(() => "\"Service Unavailable\""), nameof(SearchIssueCode.UnexpectedResponse),
                "recreation.gov's answer held no availability for the month").SetArgDisplayNames("a JSON text");
            yield return new TestCaseData(new Func<string>(() => "0"), nameof(SearchIssueCode.UnexpectedResponse),
                "recreation.gov's answer held no availability for the month").SetArgDisplayNames("a JSON number");
            yield return new TestCaseData(new Func<string>(() => "{\"error\":\"Too Many Requests\"}"), nameof(SearchIssueCode.UnexpectedResponse),
                "recreation.gov's answer held no availability for the month").SetArgDisplayNames("a JSON error object");
            yield return new TestCaseData(new Func<string>(() => "{\"message\":\"Internal Server Error\",\"count\":0}"), nameof(SearchIssueCode.UnexpectedResponse),
                "recreation.gov's answer held no availability for the month").SetArgDisplayNames("a JSON error object with a count");
        }

        // Each of them counts as an attempt and is worth another: three requests in all, 30 seconds apart, each further
        // attempt a warning, and then the month is not checked. Before PR 2 the request was tried again every 30 seconds
        // without limit and the check never reported (a JSON error object failed once and was then taken for a month
        // without openings). Every check asks anew: nothing of a failure is kept for the next one
        [TestCaseSource(nameof(FailingAnswers))]
        public void ARequestThatKeepsFailing_IsMadeThreeTimes_ThenItsMonthIsNotChecked_AndEveryCheckReports(Func<string> Failing, string CodeName, string Reason)
        {
            SearchIssueCode Code = Enum.Parse<SearchIssueCode>(CodeName);
            WriteSearch("Trip.yaml", "Trip");
            string Notified = Marker(3, 12, Sites(Campground)[0]);
            Answer = Url => Failing();
            var Waits = new CheckWaits();
            var Checks = new ConcurrentQueue<Seen>();
            Recorder Run = NewService(PassWaits: 1, SearchNow: () => Clock, CheckWait: Waits.Wait, OnEvent: Keep(Checks));
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(2);

            Assert.That(Requested, Is.EqualTo(Enumerable.Repeat(UrlOf(Campground), 6)), "three requests in each of the two checks");
            Assert.That(Waits.Delays, Is.EqualTo(Enumerable.Repeat(RetryWait, 4)), "30 seconds before each further attempt: the same wait, and an end to it");
            // an answer that came says its status (the download seam's is 200); a request without an answer has none
            bool Answered = Code != SearchIssueCode.NetworkFailure && Code != SearchIssueCode.Timeout;
            string Final = "\"Trip\": " + NotChecked(Reason, "FIXTURE CAMPGROUND, March 2027, " + (Answered ? "HTTP 200, " : string.Empty) + "3 requests");
            Assert.That(Warnings(Run), Is.EqualTo(new[] { RetryWarning(1, Reason), RetryWarning(2, Reason), Final, RetryWarning(1, Reason), RetryWarning(2, Reason), Final }),
                "fixed words: never the exception's or the answer's text");
            Assert.That(Run.Of(MonitoringEventKind.CheckReported).Select(E => (E.CheckNumber, E.SearchCount, E.NewOpenings)), Is.EqualTo(new[] { (1, 1, 0), (2, 1, 0) }));
            Assert.That(Checks.Select(C => C.Months.Single()), Has.All.EqualTo(new SearchMonthResult(March, false, Code)));
            Assert.That(Checks.SelectMany(Kinds), Has.None.EqualTo(ConsoleConfig.OutputKind.NoEntries).And.None.EqualTo(ConsoleConfig.OutputKind.MonthHeader));
            Assert.That(Directory.Exists(Notified), Is.True, "nothing re-armed");
            Assert.That((Emails.Count, Published.Count, Markers().Count), Is.EqualTo((0, 0, 1)));
            Assert.That(Run.Delays, Is.EqualTo(new[] { Minute, Minute }));
            MonitoringStatus Stopped = Run.Service.Stop();
            Assert.That((Stopped.State, Stopped.LastError, Stopped.CheckNumber), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null, 2)));
            AssertNothingOnTheConsole();
        }

        // A request that gets no answer is abandoned after the request timeout (30 seconds in production, a few
        // milliseconds here): the request's own token is canceled, it counts as an attempt, and three of them end the month
        [Test]
        public void ARequestThatGetsNoAnswer_IsAbandonedAtTheRequestTimeout_AndThreeOfThemEndTheMonth()
        {
            WriteSearch("Trip.yaml", "Trip");
            var Abandoned = new ConcurrentQueue<bool>();
            var Bounds = new SearchHostOptions
            {
                RequestTimeout = TimeSpan.FromMilliseconds(40),
                Transport = (Request, Token) =>
                {
                    Requested.Enqueue(Request.Url);
                    bool Canceled = Token.WaitHandle.WaitOne(Long);
                    Abandoned.Enqueue(Canceled);
                    Token.ThrowIfCancellationRequested();
                    return new SearchResponse(200, NoLiveNetwork.EmptyMonth);
                }
            };
            var Waits = new CheckWaits();
            var Checks = new ConcurrentQueue<Seen>();
            Recorder Run = NewService(SearchNow: () => Clock, CheckWait: Waits.Wait, Requests: Bounds, OnEvent: Keep(Checks));
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(1);

            Assert.That(Abandoned, Is.EqualTo(new[] { true, true, true }), "each request's token was canceled at the timeout");
            Assert.That(Requested, Has.Count.EqualTo(3));
            Assert.That(Warnings(Run).Last(), Is.EqualTo("\"Trip\": " + NotChecked("recreation.gov did not answer in time", "FIXTURE CAMPGROUND, March 2027, 3 requests")));
            Assert.That(Checks.Single().Months, Is.EqualTo(new[] { new SearchMonthResult(March, false, SearchIssueCode.Timeout) }));
            Assert.That(Run.Service.GetStatus().State, Is.EqualTo(MonitoringState.Waiting), "the monitoring goes on");
            Assert.That(Run.Service.Stop().State, Is.EqualTo(MonitoringState.Stopped));
            Assert.That(new SearchHostOptions().RequestTimeout, Is.EqualTo(TimeSpan.FromSeconds(30)), "production's timeout: the manual search's");
            Assert.That(new MonitoringOptions().Requests, Is.Null, "production gives a check no bounds of its own");
        }

        // An answer larger than Campertron reads is not read and not asked for again: one request, the month not checked
        [Test]
        public void AnAnswerThatIsTooLarge_IsNotAskedForAgain_AndItsMonthIsNotChecked()
        {
            WriteSearch("Trip.yaml", "Trip");
            var Bounds = new SearchHostOptions
            {
                MaxResponseBytes = 64,
                Transport = (Request, Token) =>
                {
                    Requested.Enqueue(Request.Url);
                    return new SearchResponse(200, Openings(Request.Url));
                }
            };
            var Waits = new CheckWaits();
            var Checks = new ConcurrentQueue<Seen>();
            Recorder Run = NewService(SearchNow: () => Clock, CheckWait: Waits.Wait, Requests: Bounds, OnEvent: Keep(Checks));
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(1);

            Assert.That((Requested.Count, Waits.Delays.Count), Is.EqualTo((1, 0)));
            Assert.That(Warnings(Run), Is.EqualTo(new[] { "\"Trip\": " + NotChecked("recreation.gov's answer was larger than Campertron reads", "FIXTURE CAMPGROUND, March 2027, HTTP 200, 1 request") }));
            Assert.That(Checks.Single().Months, Is.EqualTo(new[] { new SearchMonthResult(March, false, SearchIssueCode.ResponseTooLarge) }));
            Assert.That((Run.Of(MonitoringEventKind.CheckReported).Single().NewOpenings, Emails.Count, Markers().Count), Is.EqualTo((0, 0, 0)), "the openings in an answer that was not read are not found");
            Assert.That(new SearchHostOptions().MaxResponseBytes, Is.EqualTo(32 * 1024 * 1024), "production's limit: the manual search's");
            Run.Service.Stop();
        }

        // Heavy traffic is tried again after a second, within the same three requests
        [Test]
        public void HeavyTraffic_IsTriedAgainAfterASecond_WithinTheThreeRequests()
        {
            WriteSearch("Trip.yaml", "Trip");
            Answer = Url => "{\"campsites\":\"We are currently experiencing heavy traffic on our site\"}";
            var Waits = new CheckWaits();
            Recorder Run = NewService(SearchNow: () => Clock, CheckWait: Waits.Wait);
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(1);

            Assert.That(Requested, Has.Count.EqualTo(3));
            Assert.That(Waits.Delays, Is.EqualTo(new[] { TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1) }));
            const string Heavy = "Heavy traffic at recreation.gov (FIXTURE CAMPGROUND, March 2027); retrying in 1 second.";
            Assert.That(Warnings(Run), Is.EqualTo(new[] { Heavy, Heavy, "\"Trip\": " + NotChecked("recreation.gov reported heavy traffic", "FIXTURE CAMPGROUND, March 2027, HTTP 200, 3 requests") }));
            Assert.That(Run.Of(MonitoringEventKind.CheckReported).Single().NewOpenings, Is.EqualTo(0));
            Run.Service.Stop();
        }

        // A request that fails and then answers: the month is checked with the second request, and what it holds is found,
        // sent and recorded as always
        [Test]
        public void ARequestThatFailsOnce_IsMadeAgain_AndItsMonthIsChecked()
        {
            WriteSearch("Trip.yaml", "Trip");
            int Asked = 0;
            Answer = Url => Interlocked.Increment(ref Asked) == 1 ? throw new HttpRequestException("the test's recreation.gov is down") : Openings(Url);
            var Waits = new CheckWaits();
            var Checks = new ConcurrentQueue<Seen>();
            Recorder Run = NewService(SearchNow: () => Clock, CheckWait: Waits.Wait, OnEvent: Keep(Checks));
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(1);

            Assert.That(Requested, Has.Count.EqualTo(2));
            Assert.That(Waits.Delays, Is.EqualTo(new[] { RetryWait }));
            Assert.That(Warnings(Run), Is.EqualTo(new[] { RetryWarning(1, "recreation.gov could not be reached") }));
            Assert.That(Checks.Single().Months, Is.EqualTo(new[] { new SearchMonthResult(March, true, null) }));
            Assert.That((Run.Of(MonitoringEventKind.CheckReported).Single().NewOpenings, Emails.Count, Markers().Count), Is.EqualTo((7, 1, 7)));
            Run.Service.Stop();
        }

        // A month that answers without availability is a month: one request, no warning, "No entries", and the marker of a
        // night it shows unavailable is re-armed. This is what a month that was not checked must never be taken for
        [Test]
        public void AMonthWithoutAvailability_IsAskedForOnce_IsAMonthWithoutEntries_AndReArms()
        {
            WriteSearch("Trip.yaml", "Trip");
            string Notified = Marker(3, 12, Sites(Campground)[0]);
            var Waits = new CheckWaits();
            var Checks = new ConcurrentQueue<Seen>();
            Recorder Run = NewService(SearchNow: () => Clock, CheckWait: Waits.Wait, OnEvent: Keep(Checks));
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(1);

            Assert.That((Requested.Count, Waits.Delays.Count, Warnings(Run).Count), Is.EqualTo((1, 0, 0)), "a valid answer without availability is no reason to ask again");
            Seen Trip = Checks.Single();
            Assert.That(Trip.Months, Is.EqualTo(new[] { new SearchMonthResult(March, true, null) }));
            Assert.That(Trip.Values.Where(V => V.Kind == ConsoleConfig.OutputKind.NoEntries).Select(V => V.ConfigValue), Is.EqualTo(new[] { "\tNo entries found on 3/2027" }));
            Assert.That(Notes(Trip), Has.None.Contains("not checked"));
            Assert.That(Directory.Exists(Notified), Is.False, "the month was checked and shows the night unavailable: its marker is removed");
            Run.Service.Stop();
        }

        // an unexpected problem of a request itself is no month that was not checked: it ends the monitoring as failed, as
        // anything unexpected in a check does
        [Test]
        public void AnUnexpectedProblemOfARequest_EndsTheMonitoringAsFailed()
        {
            WriteSearch("Trip.yaml", "Trip");
            var Bounds = new SearchHostOptions
            {
                Transport = (Request, Token) =>
                {
                    Requested.Enqueue(Request.Url);
                    throw new InvalidOperationException("the test's transport is broken");
                }
            };
            Recorder Run = NewService(SearchNow: () => Clock, CheckWait: new CheckWaits().Wait, Requests: Bounds);
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);

            MonitoringStatus Status = Ended(Run.Service);

            Assert.That((Status.State, Status.LastError!.Blocked), Is.EqualTo((MonitoringState.Failed, false)));
            Assert.That(Status.LastError.Error, Is.InstanceOf<InvalidOperationException>().With.Message.EqualTo("the test's transport is broken"));
            Assert.That((Requested.Count, Run.Of(MonitoringEventKind.CheckReported).Count, Warnings(Run).Count, LockIsHeld()), Is.EqualTo((1, 0, 0, false)));
        }

        // ---- the HTTP status (SA-12): a check's own HttpClient against a listener on 127.0.0.1 ----

        // a listener on a loopback port that answers every request with one status, its headers and one body
        private sealed class StatusServer : IDisposable
        {
            private readonly TcpListener Listener = new TcpListener(IPAddress.Loopback, 0);
            private readonly Task Serving;
            private int Count;
            internal int Requests => Volatile.Read(ref Count);
            internal Uri Address => new Uri("http://127.0.0.1:" + ((IPEndPoint)Listener.LocalEndpoint).Port.ToString(System.Globalization.CultureInfo.InvariantCulture) + "/month");

            internal StatusServer(int Status, string Body, string? Header = null)
            {
                Listener.Start();
                byte[] Content = Encoding.UTF8.GetBytes(Body);
                byte[] Head = Encoding.ASCII.GetBytes("HTTP/1.1 " + Status.ToString(System.Globalization.CultureInfo.InvariantCulture) + " Status\r\nContent-Type: application/json\r\n" +
                    (Header == null ? string.Empty : Header + "\r\n") + "Content-Length: " + Content.Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\r\nConnection: close\r\n\r\n");
                Serving = Task.Run(() =>
                {
                    while (true)
                    {
                        TcpClient Client;
                        try
                        {
                            Client = Listener.AcceptTcpClient();
                        }
                        catch (Exception ex) when (ex is SocketException || ex is ObjectDisposedException || ex is InvalidOperationException)
                        {
                            return;
                        }
                        using (Client)
                        {
                            try
                            {
                                NetworkStream Stream = Client.GetStream();
                                Stream.ReadTimeout = 10000;
                                var Request = new StringBuilder();
                                byte[] Buffer = new byte[4096];
                                while (!Request.ToString().Contains("\r\n\r\n", StringComparison.Ordinal))
                                {
                                    int Read = Stream.Read(Buffer, 0, Buffer.Length);
                                    if (Read <= 0)
                                    {
                                        break;
                                    }
                                    Request.Append(Encoding.ASCII.GetString(Buffer, 0, Read));
                                }
                                Interlocked.Increment(ref Count);
                                Stream.Write(Head, 0, Head.Length);
                                Stream.Write(Content, 0, Content.Length);
                                Stream.Flush();
                            }
                            catch (IOException)
                            {
                                //the client went away
                            }
                        }
                    }
                });
            }

            public void Dispose()
            {
                Listener.Stop();
                Assert.That(Serving.Wait(TimeSpan.FromSeconds(30)), Is.True, "the listener's task ended");
            }
        }

        // The handlers of the checks' own HttpClients: each sends its requests to the test's listener instead of the
        // address asked for (the month's URL is recreation.gov's, which no test reaches), without a proxy, and counts how
        // many were made and disposed
        private sealed class Handlers
        {
            private readonly Uri Address;
            private int MadeCount;
            private int DisposedCount;
            internal int Made => Volatile.Read(ref MadeCount);
            internal int Disposed => Volatile.Read(ref DisposedCount);
            internal readonly ConcurrentQueue<string> Asked = new();

            internal Handlers(Uri Address)
            {
                this.Address = Address;
            }

            internal HttpMessageHandler New()
            {
                Interlocked.Increment(ref MadeCount);
                return new ToLoopback(this);
            }

            private sealed class ToLoopback : DelegatingHandler
            {
                private readonly Handlers Owner;
                private int Once;

                internal ToLoopback(Handlers Owner) : base(new SocketsHttpHandler { UseProxy = false })
                {
                    this.Owner = Owner;
                }

                protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage Request, CancellationToken Token)
                {
                    Owner.Asked.Enqueue(Request.RequestUri!.AbsoluteUri);
                    Request.RequestUri = Owner.Address;
                    return base.SendAsync(Request, Token);
                }

                protected override void Dispose(bool Disposing)
                {
                    if (Disposing && Interlocked.Exchange(ref Once, 1) == 0)
                    {
                        Interlocked.Increment(ref Owner.DisposedCount);
                    }
                    base.Dispose(Disposing);
                }
            }
        }

        // The status is read before the body: a month's body under an error status is not the month. Before PR 2 it was
        // searched, sent and recorded as a 200's. 500 and 503 are worth another attempt (three requests), 404 and 403 are
        // not (one); Retry-After changes neither the number of requests nor the 30 seconds
        [TestCase(500, 3)]
        [TestCase(503, 3)]
        [TestCase(408, 3)]
        [TestCase(404, 1)]
        [TestCase(403, 1)]
        [TestCase(301, 1)]
        public void AMonthsBodyUnderAnErrorStatus_IsNotTheMonth_AndItsOpeningsAreNeitherSentNorRecorded(int Status, int Requests)
        {
            WriteSearch("Trip.yaml", "Trip");
            using var Server = new StatusServer(Status, Openings(UrlOf(Campground)), "Retry-After: 120");
            var Clients = new Handlers(Server.Address);
            var Waits = new CheckWaits();
            var Checks = new ConcurrentQueue<Seen>();
            Recorder Run = NewService(SearchNow: () => Clock, CheckWait: Waits.Wait, HttpHandler: Clients.New, OnEvent: Keep(Checks));
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(1);

            Assert.That((Server.Requests, Clients.Asked.Count), Is.EqualTo((Requests, Requests)));
            Assert.That(Clients.Asked, Has.All.EqualTo(UrlOf(Campground)), "the month's own address is what the check asks for");
            Assert.That(Waits.Delays, Is.EqualTo(Enumerable.Repeat(RetryWait, Requests - 1)), "30 seconds, not the answer's Retry-After");
            string Code = Status.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Assert.That(Warnings(Run).Last(), Is.EqualTo("\"Trip\": " + NotChecked("recreation.gov answered with an error",
                "FIXTURE CAMPGROUND, March 2027, HTTP " + Code + ", " + (Requests == 1 ? "1 request" : "3 requests"))));
            if (Requests > 1)
            {
                Assert.That(Warnings(Run)[0], Is.EqualTo(RetryWarning(1, "recreation.gov answered with an error, HTTP " + Code)));
            }
            Assert.That(Warnings(Run), Has.Count.EqualTo(Requests));
            Assert.That(Checks.Single().Months, Is.EqualTo(new[] { new SearchMonthResult(March, false, SearchIssueCode.HttpStatus) }));
            Assert.That((Run.Of(MonitoringEventKind.CheckReported).Single().NewOpenings, Emails.Count, Published.Count, Markers().Count), Is.EqualTo((0, 0, 0, 0)),
                "the body's seven openings are not taken for openings");
            Assert.That(Run.Delays, Is.EqualTo(new[] { Minute }));
            Assert.That(Run.Service.Stop().State, Is.EqualTo(MonitoringState.Stopped));
            Assert.That((Clients.Made, Clients.Disposed), Is.EqualTo((1, 1)));
            AssertNothingOnTheConsole();
        }

        // the same listener with status 200: the month, through the check's own HttpClient
        [Test]
        public void AMonthUnderStatus200_IsTheMonth_ThroughTheChecksOwnHttpClient()
        {
            WriteSearch("Trip.yaml", "Trip");
            using var Server = new StatusServer(200, Openings(UrlOf(Campground)), "Retry-After: 120");
            var Clients = new Handlers(Server.Address);
            var Waits = new CheckWaits();
            Recorder Run = NewService(SearchNow: () => Clock, CheckWait: Waits.Wait, HttpHandler: Clients.New);
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(1);

            Assert.That((Server.Requests, Waits.Delays.Count, Warnings(Run).Count), Is.EqualTo((1, 0, 0)));
            Assert.That(Requested, Is.Empty, "the tests' download seam is not asked when a check has a client of its own");
            Assert.That((Run.Of(MonitoringEventKind.CheckReported).Single().NewOpenings, Emails.Count, Markers().Count), Is.EqualTo((7, 1, 7)));
            Run.Service.Stop();
        }

        private static IEnumerable<TestCaseData> RateLimitedAnswers()
        {
            foreach (string? RetryAfter in new[] { null, "120", "0", "-5", "soon", "99999999999999999999", "Wed, 21 Oct 2099 07:28:00 GMT" })
            {
                yield return new TestCaseData(true, RetryAfter).SetArgDisplayNames("a month for a body", RetryAfter ?? "no Retry-After");
                yield return new TestCaseData(false, RetryAfter).SetArgDisplayNames("an error for a body", RetryAfter ?? "no Retry-After");
            }
        }

        // HTTP 429 is a block, read from the status whatever the body holds (a whole month with openings included), as the
        // manual search reads it: one request, no further attempt and no wait, whatever Retry-After says (the manual search
        // does not read it either, so there is no wait a value of it could set, shorten or stretch). The monitoring's
        // answer to a blocked request follows, as for recreation.gov's block page: without a host's own, the monitoring
        // ends as failed and nothing of the check is reported, sent or recorded
        [TestCaseSource(nameof(RateLimitedAnswers))]
        public void Http429_IsABlock_ReadFromTheStatus_OneRequest_NoWait_WhateverRetryAfterSays(bool MonthForBody, string? RetryAfter)
        {
            WriteSearch("Trip.yaml", "Trip");
            using var Server = new StatusServer(429, MonthForBody ? Openings(UrlOf(Campground)) : "{\"error\":\"Too Many Requests\"}", RetryAfter == null ? null : "Retry-After: " + RetryAfter);
            var Clients = new Handlers(Server.Address);
            var Waits = new CheckWaits();
            Recorder Run = NewService(SearchNow: () => Clock, CheckWait: Waits.Wait, HttpHandler: Clients.New);
            Assert.That(Run.Service.Start(Settings(Ntfy: true)).Started, Is.True);

            //the monitoring's end, or (were the 429 no block) the wait after a check that went on
            Assert.That(SpinWait.SpinUntil(() => !Run.Service.GetStatus().IsRunning || Run.Delays.Count > 0, Long), Is.True, "the first check came to an end");
            MonitoringStatus Status = Run.Service.GetStatus();

            Assert.That((Status.State, Status.LastError?.Blocked), Is.EqualTo((MonitoringState.Failed, (bool?)true)));
            Assert.That(Status.LastError!.Error, Is.InstanceOf<MonitoringBlockedException>().With.Message.EqualTo(
                "recreation.gov blocked a request for exceeding its request limit (FIXTURE CAMPGROUND, March 2027)."));
            Assert.That(Server.Requests, Is.EqualTo(1), "one request: a block is not tried again");
            Assert.That((Waits.Delays.Count, Run.Delays.Count), Is.EqualTo((0, 0)), "no wait of any length, and no next check");
            Assert.That((Run.Of(MonitoringEventKind.CheckReported).Count, Warnings(Run).Count), Is.EqualTo((0, 0)));
            Assert.That((Emails.Count, Published.Count, Markers().Count, LockIsHeld()), Is.EqualTo((0, 0, 0, false)), "the body's openings are not taken for openings");
            Assert.That(BlockedSteps, Is.Empty, "the console's five-minute wait and exit are the console's only");
            Assert.That((Clients.Made, Clients.Disposed), Is.EqualTo((1, 1)));
            AssertNothingOnTheConsole();
        }

        // With a host's own answer to a block (the console's: its error, its wait and its exit) the answer is given once a
        // check, for the request that was blocked, however many searches needed that month. No further request is made in
        // that check: the searches' other month is not asked for, neither month is shown as one without availability, and
        // the host's answer alone speaks of them
        [TestCase(429, "{\"error\":\"Too Many Requests\"}")]
        [TestCase(200, "<html><body><h1>Request blocked.</h1></body></html>")]
        public void AfterABlock_TheHostsAnswerIsGivenOnce_AndNoFurtherRequestIsMadeInThatCheck(int Status, string Body)
        {
            WriteSearch("A.yaml", "Alpha");
            WriteSearch("B.yaml", "Bravo");
            var Bounds = new SearchHostOptions
            {
                Transport = (Request, Token) =>
                {
                    Requested.Enqueue(Request.Url);
                    return new SearchResponse(Status, Body);
                }
            };
            var Described = new ConcurrentQueue<string>();
            var Waits = new CheckWaits();
            var Checks = new ConcurrentQueue<Seen>();
            Recorder Run = NewService(PassWaits: 1, Blocked: Described.Enqueue, SearchNow: () => MonthEnd, CheckWait: Waits.Wait, Requests: Bounds, OnEvent: Keep(Checks));
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(2);

            Assert.That(Requested, Is.EqualTo(new[] { UrlOf(Campground, March), UrlOf(Campground, March) }), "one request in each check: April's is never made after the block");
            Assert.That(Described, Is.EqualTo(new[] { "FIXTURE CAMPGROUND, March 2027", "FIXTURE CAMPGROUND, March 2027" }),
                "the host's answer, once a check and not once a search, for the request that was blocked");
            Assert.That((Waits.Delays.Count, Warnings(Run).Count), Is.EqualTo((0, 0)), "a block's months are the block's: no wait, no warning of their own");
            SearchIssueCode Code = Status == 429 ? SearchIssueCode.RateLimited : SearchIssueCode.RequestBlocked;
            Assert.That(Checks.ToList(), Has.Count.EqualTo(4), "both searches of both checks");
            Assert.That(Checks.Select(C => C.Months), Has.All.EqualTo(new[] { new SearchMonthResult(March, false, Code), new SearchMonthResult(April, false, Code) }));
            Assert.That(Checks.SelectMany(Kinds), Has.None.EqualTo(ConsoleConfig.OutputKind.NoEntries).And.None.EqualTo(ConsoleConfig.OutputKind.MonthHeader));
            Assert.That((Emails.Count, Markers().Count), Is.EqualTo((0, 0)));
            Run.Service.Stop();
        }

        // ---- cancellation ----

        // a listener on a loopback port that takes a request and never answers it: it waits until the client lets go
        private sealed class SilentServer : IDisposable
        {
            private readonly TcpListener Listener = new TcpListener(IPAddress.Loopback, 0);
            private readonly Task Serving;
            internal readonly ManualResetEventSlim Asked = new(false);
            internal readonly ManualResetEventSlim LetGo = new(false);
            private volatile TcpClient? Accepted;
            internal Uri Address => new Uri("http://127.0.0.1:" + ((IPEndPoint)Listener.LocalEndpoint).Port.ToString(System.Globalization.CultureInfo.InvariantCulture) + "/month");

            internal SilentServer()
            {
                Listener.Start();
                Serving = Task.Run(() =>
                {
                    TcpClient Client;
                    try
                    {
                        Client = Listener.AcceptTcpClient();
                    }
                    catch (Exception ex) when (ex is SocketException || ex is ObjectDisposedException || ex is InvalidOperationException)
                    {
                        return;
                    }
                    Accepted = Client;
                    using (Client)
                    {
                        try
                        {
                            NetworkStream Stream = Client.GetStream();
                            Stream.ReadTimeout = 60000;
                            byte[] Buffer = new byte[4096];
                            var Request = new StringBuilder();
                            while (!Request.ToString().Contains("\r\n\r\n", StringComparison.Ordinal))
                            {
                                int Read = Stream.Read(Buffer, 0, Buffer.Length);
                                if (Read <= 0)
                                {
                                    return;
                                }
                                Request.Append(Encoding.ASCII.GetString(Buffer, 0, Read));
                            }
                            Asked.Set();
                            //no answer: the next read ends only when the client closes the connection (or after a minute)
                            while (Stream.Read(Buffer, 0, Buffer.Length) > 0)
                            {
                            }
                            LetGo.Set();
                        }
                        catch (Exception ex) when (ex is IOException || ex is ObjectDisposedException || ex is SocketException)
                        {
                            //the client reset the connection (or the test released it)
                            LetGo.Set();
                        }
                    }
                });
            }

            //the test's way out when a stop did not reach the request: no further connection, and the one held is closed,
            //so a request that nothing canceled ends instead of keeping the test
            internal void Release()
            {
                Listener.Stop();
                try
                {
                    Accepted?.Close();
                }
                catch (Exception ex) when (ex is IOException || ex is ObjectDisposedException || ex is SocketException)
                {
                }
            }

            public void Dispose()
            {
                Listener.Stop();
                Assert.That(Serving.Wait(TimeSpan.FromSeconds(70)), Is.True, "the listener's task ended");
            }
        }

        // A stop reaches a request that is in flight: the check's own HttpClient lets go of the connection (the listener
        // sees it closed), the stop returns at once instead of after the request timeout, and nothing of the check is
        // reported, sent or recorded. Before PR 2 a request could not be canceled (and had the client's 100 seconds)
        [Test]
        public void AStop_ReachesARequestInFlight_AndTheConnectionIsLetGo()
        {
            WriteSearch("Trip.yaml", "Trip");
            using var Server = new SilentServer();
            var Clients = new Handlers(Server.Address);
            var Waits = new CheckWaits();
            Recorder Run = NewService(SearchNow: () => Clock, CheckWait: Waits.Wait, HttpHandler: Clients.New);
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Assert.That(Server.Asked.Wait(Long), Is.True, "the request reached the listener, which does not answer it");

            //the stop on a task of its own, so a stop that did not reach the request fails this test instead of keeping it
            Task<MonitoringStatus> Stopping = Task.Run(() => Run.Service.Stop());
            bool Reached = Stopping.Wait(Prompt);
            bool LetGoByTheClient = Reached && Server.LetGo.Wait(Long);
            if (!Reached)
            {
                Server.Release();
                Stopping.Wait(Long);
            }

            Assert.That(Reached, Is.True, "the stop reached the request in flight: it did not wait for the 30-second timeout");
            MonitoringStatus Stopped = Stopping.Result;
            Assert.That((Stopped.State, Stopped.LastError, Stopped.CheckNumber), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null, 0)));
            Assert.That(LetGoByTheClient, Is.True, "the client closed the connection");
            Assert.That((Clients.Made, Clients.Disposed, Clients.Asked.Count), Is.EqualTo((1, 1, 1)), "the check's client was disposed, and nothing was asked again");
            Assert.That((Waits.Delays.Count, Warnings(Run).Count, Run.Of(MonitoringEventKind.CheckReported).Count), Is.EqualTo((0, 0, 0)), "a stop is no failed attempt");
            Assert.That((Emails.Count, Markers().Count, LockIsHeld()), Is.EqualTo((0, 0, false)));
            AssertNothingOnTheConsole();
        }

        // A stop ends the wait before another attempt at once, and no further request follows. The wait is given the
        // run's own token, the one a stop cancels
        [Test]
        public void AStop_EndsTheWaitBeforeAnotherAttempt_AndNoFurtherRequestFollows()
        {
            WriteSearch("A.yaml", "Alpha");
            WriteSearch("B.yaml", "Bravo");
            Answer = Url => throw new HttpRequestException("the test's recreation.gov is down");
            var Waits = new CheckWaits { Pass = 1 };
            Recorder Run = NewService(SearchNow: () => Clock, CheckWait: Waits.Wait);
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Assert.That(Waits.Holding.Wait(Long), Is.True, "the wait before the third request began");
            Assert.That(Waits.Tokens.All(Token => !Token.IsCancellationRequested), Is.True);

            var Timer = System.Diagnostics.Stopwatch.StartNew();
            MonitoringStatus Stopped = Run.Service.Stop();

            Assert.That(Timer.Elapsed, Is.LessThan(Prompt));
            Assert.That((Stopped.State, Stopped.LastError, Stopped.CheckNumber), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null, 0)), "the stop ends the wait and the search waiting for the same month");
            Assert.That(Waits.Tokens.All(Token => Token.IsCancellationRequested), Is.True, "the token of each wait is the run's, which the stop canceled");
            Assert.That(Requested, Has.Count.EqualTo(2), "no further attempt after the stop");
            Assert.That((Run.Of(MonitoringEventKind.CheckReported).Count, Emails.Count, Markers().Count, LockIsHeld()), Is.EqualTo((0, 0, 0, false)));
            Assert.That(Warnings(Run), Has.Count.EqualTo(2).And.All.EndsWith("); retrying in 30 seconds."), "no month is said to be not checked by a check that was stopped");
            AssertNothingOnTheConsole();
        }

        // Production gives a check no wait of its own: the wait before another attempt is the shared fetch's, on the run's
        // token, for the time asked
        [Test]
        public void WithoutAHostsWait_TheWaitBeforeAnotherAttempt_IsTheSharedFetchsOnTheRunsToken()
        {
            Assert.That(new MonitoringOptions().CheckWait, Is.Null, "production has no wait of its own");
            Assert.That((new SearchHostOptions().Wait, new SearchHostOptions().Retrying), Is.EqualTo(((Action<TimeSpan, CancellationToken>?)null, (Action<SearchRequest, MonthOutcome, TimeSpan>?)null)));
            WriteSearch("Trip.yaml", "Trip");
            var Times = new ConcurrentQueue<DateTime>();
            var Bounds = new SearchHostOptions
            {
                RetryDelay = TimeSpan.FromMilliseconds(150),
                Transport = (Request, Token) =>
                {
                    Times.Enqueue(DateTime.UtcNow);
                    throw new HttpRequestException("the test's recreation.gov is down");
                }
            };
            Recorder Run = NewService(SearchNow: () => Clock, Requests: Bounds);
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(1);

            List<DateTime> At = Times.ToList();
            Assert.That(At, Has.Count.EqualTo(3));
            Assert.That(((At[1] - At[0]).TotalMilliseconds, (At[2] - At[1]).TotalMilliseconds), Is.EqualTo((150.0, 150.0)).Using<(double, double)>((A, B) =>
                A.Item1 >= 120 && A.Item2 >= 120 ? 0 : 1), "each wait lasted the time asked");
            Assert.That(Warnings(Run)[0], Does.EndWith("; retrying in 0 seconds."), "the warning says the wait the bounds give");
            Run.Service.Stop();
        }

        // ---- a check that is checked in part ----

        // One month fails beside a month of the same search that answers: the check reports the month it checked (its
        // openings are sent and recorded, its unavailable night re-armed), says that the other was not checked (a warning, a
        // note in the stream and in the email, never "No entries"), and neither re-arms nor records anything of it. The
        // next check checks it: its openings are new then, so they were never taken as notified
        [Test]
        public void OneMonthThatFails_BesideAMonthThatAnswers_TheCheckReportsWhatItChecked_AndSaysWhatItDidNot()
        {
            WriteSearch("Trip.yaml", "Trip");
            string MarchUrl = UrlOf(Campground, March), AprilUrl = UrlOf(Campground, April);
            string MarchUnavailable = Marker(3, 30, Sites(Campground)[1]);
            string AprilUnavailable = Marker(4, 2, Sites(Campground)[1]);
            int Healed = 0;
            ManualResetEventSlim SecondCheck = GateTheNextCheck();
            Answer = Url => Url == MarchUrl || Volatile.Read(ref Healed) == 1 ? Openings(Url) : throw new HttpRequestException("the test's recreation.gov is down");
            ConcurrentQueue<(string Name, string Html, string Text)> Sent = KeepEmails();
            var Waits = new CheckWaits();
            var Checks = new ConcurrentQueue<Seen>();
            Recorder Run = NewService(PassWaits: 1, SearchNow: () => MonthEnd, CheckWait: Waits.Wait, OnEvent: Event =>
            {
                Keep(Checks)(Event);
                if (Event.Kind == MonitoringEventKind.CheckReported)
                {
                    //the first check's requests are over; the second check's wait for the test
                    SecondCheck.Reset();
                }
            });
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(1);

            const string Reason = "recreation.gov could not be reached";
            string Note = NotChecked(Reason, "FIXTURE CAMPGROUND, April 2027, 3 requests");
            Assert.That(Requested.Count(Url => Url == MarchUrl), Is.EqualTo(1));
            Assert.That(Requested.Count(Url => Url == AprilUrl), Is.EqualTo(3));
            Assert.That(Warnings(Run), Is.EqualTo(new[]
            {
                RetryWarning(1, Reason, "FIXTURE CAMPGROUND, April 2027"), RetryWarning(2, Reason, "FIXTURE CAMPGROUND, April 2027"), "\"Trip\": " + Note
            }));
            MonitoringEvent First = Run.Of(MonitoringEventKind.CheckReported).Single();
            Assert.That((First.CheckNumber, First.SearchCount, First.NewOpenings, First.Emails), Is.EqualTo((1, 1, 3, 1)), "the nights of 29 to 31 March");
            Seen Trip = Checks.Single();
            Assert.That(Trip.Months, Is.EqualTo(new[] { new SearchMonthResult(March, true, null), new SearchMonthResult(April, false, SearchIssueCode.NetworkFailure) }));
            Assert.That(Trip.Values.Where(V => V.Kind == ConsoleConfig.OutputKind.MonthHeader).Select(V => V.Metadata!.Date), Is.EqualTo(new DateTime?[] { March }), "March is a month of the stream; April is not");
            Assert.That(Kinds(Trip), Has.None.EqualTo(ConsoleConfig.OutputKind.NoEntries), "and April is not a month without entries");
            Assert.That(Notes(Trip), Is.EqualTo(new[] { "\t" + Note }));
            (string Name, string Html, string Text) Email = Sent.Single();
            Assert.That(Email.Name, Is.EqualTo("Trip"));
            Assert.That(Email.Html, Does.Contain(System.Net.WebUtility.HtmlEncode(Note)).And.Not.Contain("No entries").And.Not.Contain("April 2027</h"), "the email says April was not checked, as a note");
            Assert.That(Email.Text, Does.Contain(Note));
            Assert.That(Markers().Where(M => M.Contains("/2027/3/")).ToList(), Has.Count.EqualTo(3), "March's three openings are recorded, and its re-armed marker is gone");
            Assert.That(Directory.Exists(MarchUnavailable), Is.False, "the checked month re-arms the night it shows unavailable");
            Assert.That(Directory.Exists(AprilUnavailable), Is.True, "the month that was not checked re-arms nothing");
            Assert.That(Markers().Where(M => M.Contains("/2027/4/")).ToList(), Is.EqualTo(new[] { "Camp.History/2027/4/2/" + Sites(Campground)[1] }), "and none of its nights is recorded as notified");

            //the second check finds April answering
            Volatile.Write(ref Healed, 1);
            SecondCheck.Set();
            Run.AwaitWaits(1);

            Assert.That(Requested.Count(Url => Url == AprilUrl), Is.EqualTo(4), "the next check asks for April again, once");
            MonitoringEvent Second = Run.Of(MonitoringEventKind.CheckReported).Last();
            Assert.That((Second.CheckNumber, Second.NewOpenings), Is.EqualTo((2, 4)), "April's four nights are new: nothing had taken them for notified");
            Assert.That(Checks.Last().Months, Is.EqualTo(new[] { new SearchMonthResult(March, true, null), new SearchMonthResult(April, true, null) }));
            Assert.That(Emails, Is.EqualTo(new[] { "Trip", "Trip" }));
            Assert.That(Directory.Exists(AprilUnavailable), Is.False, "checked now, April re-arms its unavailable night");
            Assert.That(Markers(), Has.Count.EqualTo(7));
            Assert.That(Warnings(Run), Has.Count.EqualTo(3), "nothing more was warned of");
            MonitoringStatus Stopped = Run.Service.Stop();
            Assert.That((Stopped.State, Stopped.LastError), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null)));
            AssertNothingOnTheConsole();
        }

        // One search's month fails beside a healthy search: the healthy search's openings are reported, sent through every
        // provider and recorded with the first check, after the three requests of the other. Before PR 2 they waited for as
        // long as the other month kept failing. Every search of a check with news still gets its email; the failed search's
        // says that its month was not checked and shows no month without availability
        [Test]
        public void OneSearchWhoseMonthFails_DoesNotKeepAHealthySearchFromBeingReportedSentAndRecorded()
        {
            WriteSearch("A.yaml", "Alpha");
            WriteSearch("B.yaml", "Bravo", Id: OtherCampground);
            Answer = Url => Url == UrlOf(Campground) ? Openings(Url) : throw new HttpRequestException("the test's recreation.gov is down");
            ConcurrentQueue<(string Name, string Html, string Text)> Sent = KeepEmails();
            var Waits = new CheckWaits();
            var Checks = new ConcurrentQueue<Seen>();
            Recorder Run = NewService(SearchNow: () => Clock, CheckWait: Waits.Wait, OnEvent: Keep(Checks));
            Assert.That(Run.Service.Start(Settings(Ntfy: true)).Started, Is.True);
            Run.AwaitWaits(1);

            Assert.That(Requested.Count(Url => Url == UrlOf(Campground)), Is.EqualTo(1), "Alpha's month once");
            Assert.That(Requested.Count(Url => Url == UrlOf(OtherCampground)), Is.EqualTo(3), "Bravo's three times, and no more");
            string Note = NotChecked("recreation.gov could not be reached", "OTHER CAMPGROUND, March 2027, 3 requests");
            Assert.That(Warnings(Run), Has.Count.EqualTo(3).And.Contain("\"Bravo\": " + Note));
            MonitoringEvent Check = Run.Of(MonitoringEventKind.CheckReported).Single();
            Assert.That((Check.CheckNumber, Check.SearchCount, Check.NewOpenings, Check.Emails, Check.NtfyMessages), Is.EqualTo((1, 2, 7, 2, 1)), "the first check, with Alpha's seven openings");
            Assert.That(Emails, Is.EqualTo(new[] { "Alpha", "Bravo" }), "one email for each search of a check with news, as always");
            Assert.That(Published, Is.EqualTo(new[] { "Alpha" }), "ntfy for the search with openings");
            Assert.That(Markers(), Has.Count.EqualTo(7).And.All.Contains("/" + Campground), "Alpha's openings are recorded; nothing of Bravo's campground is");
            Assert.That(Checks.Single(C => C.Name == "Alpha").Months, Is.EqualTo(new[] { new SearchMonthResult(March, true, null) }));
            Seen Bravo = Checks.Single(C => C.Name == "Bravo");
            Assert.That(Bravo.Months, Is.EqualTo(new[] { new SearchMonthResult(March, false, SearchIssueCode.NetworkFailure) }));
            Assert.That(Kinds(Bravo), Has.None.EqualTo(ConsoleConfig.OutputKind.NoEntries).And.None.EqualTo(ConsoleConfig.OutputKind.MonthHeader));
            string BravoEmail = Sent.Single(E => E.Name == "Bravo").Html;
            Assert.That(BravoEmail, Does.Contain(System.Net.WebUtility.HtmlEncode(Note)).And.Not.Contain("No entries"));
            Assert.That(Sent.Single(E => E.Name == "Alpha").Html, Does.Not.Contain("not checked"));
            Assert.That(Run.Of(MonitoringEventKind.DeliveriesFinished), Has.Count.EqualTo(1));
            Assert.That(Run.Service.GetStatus().State, Is.EqualTo(MonitoringState.Waiting));
            MonitoringStatus Stopped = Run.Service.Stop();
            Assert.That((Stopped.State, Stopped.LastError), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null)));
            AssertNothingOnTheConsole();
        }

        // A month that is not checked check after check: the healthy search's openings are notified once (the first check)
        // and never again, each check asks for the failing month three times anew, and nothing of one check's failure is
        // kept for the next
        [Test]
        public void AMonthThatIsNotCheckedCheckAfterCheck_NeitherRepeatsNorHoldsBackTheOtherSearchsNotifications()
        {
            WriteSearch("A.yaml", "Alpha");
            WriteSearch("B.yaml", "Bravo", Id: OtherCampground);
            Answer = Url => Url == UrlOf(Campground) ? Openings(Url) : throw new HttpRequestException("the test's recreation.gov is down");
            var Waits = new CheckWaits();
            Recorder Run = NewService(PassWaits: 2, SearchNow: () => Clock, CheckWait: Waits.Wait);
            Assert.That(Run.Service.Start(Settings(Ntfy: true)).Started, Is.True);
            Run.AwaitWaits(3);

            Assert.That(Run.Of(MonitoringEventKind.CheckReported).Select(E => (E.CheckNumber, E.SearchCount, E.NewOpenings)), Is.EqualTo(new[] { (1, 2, 7), (2, 2, 0), (3, 2, 0) }));
            Assert.That(Requested.Count(Url => Url == UrlOf(Campground)), Is.EqualTo(3), "Alpha's month once a check");
            Assert.That(Requested.Count(Url => Url == UrlOf(OtherCampground)), Is.EqualTo(9), "Bravo's three times a check");
            Assert.That(Waits.Delays, Is.EqualTo(Enumerable.Repeat(RetryWait, 6)));
            Assert.That(Emails, Is.EqualTo(new[] { "Alpha", "Bravo" }), "the first check's emails only");
            Assert.That(Published, Is.EqualTo(new[] { "Alpha" }));
            Assert.That(Markers(), Has.Count.EqualTo(7));
            Assert.That(Warnings(Run).Count(W => W.StartsWith("\"Bravo\": ", StringComparison.Ordinal)), Is.EqualTo(3), "each check says that the month was not checked");
            Assert.That(Run.Delays, Is.EqualTo(new[] { Minute, Minute, Minute }), "a minute between two checks, as always");
            MonitoringStatus Stopped = Run.Service.Stop();
            Assert.That((Stopped.State, Stopped.LastError, Stopped.CheckNumber), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null, 3)));
            AssertNothingOnTheConsole();
        }

        // The send-failure behavior is the same for a check with a month that was not checked: the failed send is the
        // monitoring's end as failed, nothing is recorded, nothing starts it again
        [Test]
        public void AFailedSend_OfACheckWithAMonthThatWasNotChecked_EndsTheMonitoringAsFailed_AndRecordsNothing()
        {
            WriteSearch("A.yaml", "Alpha");
            WriteSearch("B.yaml", "Bravo", Id: OtherCampground);
            Answer = Url => Url == UrlOf(Campground) ? Openings(Url) : throw new HttpRequestException("the test's recreation.gov is down");
            Send = Name => throw new System.Net.Mail.SmtpException("the test refused the email");
            Recorder Run = NewService(SearchNow: () => Clock, CheckWait: new CheckWaits().Wait);
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);

            MonitoringStatus Status = Ended(Run.Service);

            Assert.That((Status.State, Status.LastError!.Blocked), Is.EqualTo((MonitoringState.Failed, false)));
            Assert.That(Status.LastError.Error, Is.InstanceOf<System.Net.Mail.SmtpException>());
            Assert.That(Status.LastError.Lines[0], Is.EqualTo("the email could not be sent: the test refused the email"));
            Assert.That(Run.Of(MonitoringEventKind.CheckReported).Select(E => (E.CheckNumber, E.NewOpenings)), Is.EqualTo(new[] { (1, 7) }), "the check was reported before its send");
            Assert.That(Emails, Is.EqualTo(new[] { "Alpha" }), "one attempt");
            Assert.That(Markers(), Is.Empty, "a failed delivery's openings are not recorded");
            Assert.That(Run.Kinds, Does.Not.Contain(MonitoringEventKind.DeliveriesFinished));
            Assert.That((Run.Delays.Count, LockIsHeld()), Is.EqualTo((0, false)), "no wait and no lock: the monitoring ended");
            AssertNothingOnTheConsole();
        }

        // A month that answered before and is not checked now keeps its markers: the check has no answer to judge them by,
        // so it re-arms nothing, and its nights are not notified again when the month answers again with them still
        // available. Only an answer that shows a night unavailable re-arms it. Nothing of one check's answer is kept for
        // the next: each check asks anew
        [Test]
        public void AMonthThatAnsweredBefore_AndIsNotCheckedNow_KeepsItsMarkers_AndItsNightsAreNotNotifiedAgain()
        {
            WriteSearch("Trip.yaml", "Trip");
            int Phase = 1;
            ManualResetEventSlim NextCheck = GateTheNextCheck();
            Answer = Url => Volatile.Read(ref Phase) switch
            {
                2 => throw new HttpRequestException("the test's recreation.gov is down"),
                4 => Month(Url, (Site, Day) => false),
                _ => Openings(Url)
            };
            var Waits = new CheckWaits();
            Recorder Run = NewService(PassWaits: 3, SearchNow: () => Clock, CheckWait: Waits.Wait, OnEvent: Event =>
            {
                if (Event.Kind == MonitoringEventKind.CheckReported)
                {
                    NextCheck.Reset();
                }
            });
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            void Next(int Then)
            {
                Run.AwaitWaits(1);
                Volatile.Write(ref Phase, Then);
            }

            Next(2);
            Assert.That((Run.Of(MonitoringEventKind.CheckReported).Last().NewOpenings, Emails.Count, Markers().Count), Is.EqualTo((7, 1, 7)), "the first check: seven openings, sent and recorded");
            List<string> Recorded = Markers();
            NextCheck.Set();

            Next(3);
            Assert.That(Requested, Has.Count.EqualTo(4), "the second check asked three times; it did not use the first check's answer");
            Assert.That(Run.Of(MonitoringEventKind.CheckReported).Last().NewOpenings, Is.EqualTo(0));
            Assert.That(Markers(), Is.EqualTo(Recorded), "not checked: every marker stays");
            NextCheck.Set();

            Next(4);
            Assert.That((Requested.Count, Run.Of(MonitoringEventKind.CheckReported).Last().NewOpenings, Emails.Count), Is.EqualTo((5, 0, 1)),
                "the third check finds the same seven nights and notifies none again");
            Assert.That(Markers(), Is.EqualTo(Recorded));
            NextCheck.Set();

            Run.AwaitWaits(1);
            Assert.That((Requested.Count, Run.Of(MonitoringEventKind.CheckReported).Last().NewOpenings, Emails.Count), Is.EqualTo((6, 0, 1)));
            Assert.That(Markers(), Is.Empty, "the fourth check's answer shows the nights unavailable: they are re-armed, by an answer and by nothing else");
            Assert.That(Run.Service.Stop().State, Is.EqualTo(MonitoringState.Stopped));
            AssertNothingOnTheConsole();
        }

        // ---- searches that share a campground's month ----

        // Two searches of one campground and month: one request serves both, and a request that fails is made three times
        // for both together, not three times for each. Each search ends with the same outcome and says so; the search that
        // waits is released when the fetch ends (before PR 2 it waited half a second at a time, without end)
        [Test]
        public void SearchesOfTheSameMonth_ShareItsRequests_AndItsOutcome_WhetherItAnswersOrFails()
        {
            WriteSearch("A.yaml", "Alpha");
            WriteSearch("B.yaml", "Bravo");
            int Healed = 0;
            ManualResetEventSlim SecondCheck = GateTheNextCheck();
            Answer = Url => Volatile.Read(ref Healed) == 1 ? Openings(Url) : throw new HttpRequestException("the test's recreation.gov is down");
            var Waits = new CheckWaits();
            var Checks = new ConcurrentQueue<Seen>();
            Recorder Run = NewService(PassWaits: 1, SearchNow: () => Clock, CheckWait: Waits.Wait, OnEvent: Event =>
            {
                Keep(Checks)(Event);
                if (Event.Kind == MonitoringEventKind.CheckReported)
                {
                    //the first check's requests are over; the second check's wait for the test
                    SecondCheck.Reset();
                }
            });
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(1);

            Assert.That(Requested, Is.EqualTo(Enumerable.Repeat(UrlOf(Campground), 3)), "three requests for the month both searches need: not three for each");
            Assert.That(Waits.Delays, Is.EqualTo(new[] { RetryWait, RetryWait }), "only the fetch waits: the other search waits for its end, not half a second at a time");
            string Note = NotChecked("recreation.gov could not be reached", "FIXTURE CAMPGROUND, March 2027, 3 requests");
            Assert.That(Warnings(Run).Where(W => W.Contains("retrying")).ToList(), Has.Count.EqualTo(2), "each further attempt is warned of once, not once a search");
            Assert.That(Warnings(Run).Where(W => !W.Contains("retrying")).OrderBy(W => W, StringComparer.Ordinal), Is.EqualTo(new[] { "\"Alpha\": " + Note, "\"Bravo\": " + Note }),
                "each search says that its month was not checked");
            Assert.That(Checks.Select(C => C.Months.Single()).ToList(), Has.Count.EqualTo(2).And.All.EqualTo(new SearchMonthResult(March, false, SearchIssueCode.NetworkFailure)));
            Assert.That(Run.Of(MonitoringEventKind.CheckReported).Single().NewOpenings, Is.EqualTo(0));

            Volatile.Write(ref Healed, 1);
            SecondCheck.Set();
            Run.AwaitWaits(1);

            Assert.That(Requested, Has.Count.EqualTo(4), "the next check asks once for both");
            MonitoringEvent Second = Run.Of(MonitoringEventKind.CheckReported).Last();
            Assert.That((Second.CheckNumber, Second.SearchCount, Second.NewOpenings), Is.EqualTo((2, 2, 14)), "the month's seven openings, found by each search");
            Assert.That(Emails, Is.EqualTo(new[] { "Alpha", "Bravo" }));
            Run.Service.Stop();
            AssertNothingOnTheConsole();
        }

        // ---- a check's own HttpClient ----

        // One HttpClient serves a check and is disposed when its searches have ended, before the check reports: a new one
        // for each check (before PR 2 a new one for each request), none left when the monitoring stops
        [Test]
        public void EachCheckHasItsOwnHttpClient_ForAllItsRequests_DisposedBeforeTheCheckReports()
        {
            WriteSearch("A.yaml", "Alpha");
            WriteSearch("B.yaml", "Bravo", Id: OtherCampground);
            using var Server = new StatusServer(200, NoLiveNetwork.EmptyMonth);
            var Clients = new Handlers(Server.Address);
            var AtTheReport = new ConcurrentQueue<(int Made, int Disposed, int Asked)>();
            Recorder Run = NewService(PassWaits: 2, SearchNow: () => MonthEnd, HttpHandler: Clients.New, OnEvent: Event =>
            {
                if (Event.Kind == MonitoringEventKind.CheckReported)
                {
                    AtTheReport.Enqueue((Clients.Made, Clients.Disposed, Clients.Asked.Count));
                }
            });
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(3);

            Assert.That(AtTheReport, Is.EqualTo(new[] { (1, 1, 4), (2, 2, 8), (3, 3, 12) }), "one client for the four requests of each check (two searches, two months), disposed before the report");
            Assert.That(Server.Requests, Is.EqualTo(12));
            Run.Service.Stop();
            Assert.That((Clients.Made, Clients.Disposed), Is.EqualTo((3, 3)), "none is left");
            Assert.That(new MonitoringOptions().HttpHandler, Is.Null, "production gives no handler: the client's own");
        }

        // answered in memory (the tests' download seam, or a transport of the host's), a check makes no client at all
        [Test]
        public void ACheckThatIsAnsweredInMemory_MakesNoHttpClient()
        {
            WriteSearch("Trip.yaml", "Trip");
            int Made = 0;
            var Bounds = new SearchHostOptions { Transport = (Request, Token) => new SearchResponse(200, Openings(Request.Url)) };
            Recorder Run = NewService(SearchNow: () => Clock, Requests: Bounds, HttpHandler: () =>
            {
                Interlocked.Increment(ref Made);
                return new SocketsHttpHandler();
            });
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(1);

            Assert.That((Volatile.Read(ref Made), Requested.Count, Run.Of(MonitoringEventKind.CheckReported).Single().NewOpenings), Is.EqualTo((0, 0, 7)), "the host's transport answered: no client, and not the download seam");
            Run.Service.Stop();
            Assert.That(AvailabilityApi.InMemoryDownload(), Is.Not.Null, "the suite's download seam is in place: a check without a transport or a handler is answered by it");
        }

        // ---- the request loop without bounds is out of a monitoring's reach ----

        // A monitoring's search never falls back to the console's old request loop: outside a check there is nothing to ask
        // through, and that is an error, not a request
        [Test]
        public void AMonitoringsSearchOutsideACheck_IsAnError_NeverARequestWithoutBounds()
        {
            WriteSearch("Trip.yaml", "Trip");
            using var Stop = new CancellationTokenSource();
            var Monitor = new MonitoringRun(Stop.Token, Text => { }, Text => { }, Text => { });
            Assert.That(Monitor.Requests, Is.Null);
            CampertronConfig Trip = Yaml.LoadSettingsText<CampertronConfig>(File.ReadAllText(Path.Join(ConfigPath, "Trip.yaml")))!;
            Trip.RegenerateSearchData(Clock);
            RunningData RunData = SearchTestBase.EmptyRun();
            RunData.Now = () => Clock;
            RunData.Monitoring = Monitor;

            Assert.That(() => AvailabilityApi.GetAvailabilitiesByCampground(Trip, ref RunData, Settings()),
                Throws.InvalidOperationException.With.Message.EqualTo("a monitoring's search asked for a month outside a check."));
            Assert.That((Requested.Count, RunData.Urls.Count, RunData.SiteData.Count), Is.EqualTo((0, 0, 0)), "the download was not asked");
        }

        // ---- the last check's words in the three hosts (the shared controller's line) ----

        private static MonitoringControlCheck LastCheck(int NewOpenings, int NotChecked, params SearchIssueCode[] Reasons) =>
            new MonitoringControlCheck(1, 3, new DateTime(2026, 11, 23, 14, 5, 0), 2, NewOpenings, NewOpenings > 0 ? 1 : 0, 0, NewOpenings > 0 ? 1 : 0, 0, true, Array.Empty<ResultSearchViewModel>())
            {
                MonthsNotChecked = NotChecked,
                NotCheckedReasons = Reasons
            };

        // The line every host shows of the last check says what it could not check, after the rest and in the results' own
        // words for a month that was not checked; a check that checked everything reads as before
        [Test]
        public void TheLastChecksLine_SaysHowManyMonthsWereNotChecked_AndWhy()
        {
            const string Head = "Check 3 at 2026-11-23 14:05: 2 searches, ";
            Assert.That(MonitoringWording.CheckSummary(LastCheck(0, 0), false), Is.EqualTo(Head + "nothing new to notify."), "unchanged when every month was checked");
            Assert.That(MonitoringWording.NotCheckedText(LastCheck(0, 0)), Is.Null);
            Assert.That(MonitoringWording.CheckSummary(LastCheck(0, 1, SearchIssueCode.NetworkFailure), false),
                Is.EqualTo(Head + "nothing new to notify. 1 month was not checked (recreation.gov could not be reached)."));
            Assert.That(MonitoringWording.CheckSummary(LastCheck(4, 3, SearchIssueCode.Timeout, SearchIssueCode.MalformedResponse, SearchIssueCode.UnexpectedResponse, SearchIssueCode.HttpStatus), false),
                Is.EqualTo(Head + "4 new openings; 1 of 1 email sent. 3 months were not checked (recreation.gov did not answer in time; the answer could not be read; recreation.gov answered with an error)."),
                "each reason once, in the results' words");
            Assert.That(MonitoringWording.CheckSummary(LastCheck(0, 2, SearchIssueCode.RateLimited), true), Does.EndWith(" 2 months were not checked (recreation.gov asked for fewer requests)."));
        }
    }
}
