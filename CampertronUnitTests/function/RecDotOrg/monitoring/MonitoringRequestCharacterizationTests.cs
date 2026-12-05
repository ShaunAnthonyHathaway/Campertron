using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using CampertronLibrary.function.RecDotOrg.api;
using CampertronLibrary.function.RecDotOrg.monitoring;
using CampertronLibrary.function.RecDotOrg.search;
using CampertronUnitTests.function.RecDotOrg.search;

namespace CampertronUnitTests.function.RecDotOrg.monitoring
{
    // v0.5.0's PR 1 (D171): what a monitoring's check does today with an answer it cannot use, written down before PR 2
    // changes it. These tests pin the current behavior of the monitoring's own request loop (AvailabilityApi.GetWebApiData)
    // and of a check around it; they do not say that the behavior is wanted. The audit's findings they record: SA-01 (an
    // answer without campsites never returns), SA-02 (a request that keeps failing is tried again every 30 seconds without
    // limit, and the whole check, with every other search's notifications, waits for it) and SA-12 (the status of an answer
    // is never read). Every answer is synthetic: the download seam, or the production download against a listener on
    // 127.0.0.1. The searches' clock is fixed (MonitoringOptions.SearchNow) and a retry's 30 seconds take no time
    // (MonitoringOptions.CheckWait); nothing here waits for a real retry.
    public class MonitoringRequestCharacterizationTests : MonitoringTestBase
    {
        // 10 March 2027, 09:30: a search of "7 days out" has the nights of 10 to 17 March, all in one month; the night of
        // the 10th has begun, so a check finds the seven nights 11 to 17
        internal static readonly DateTime Clock = new DateTime(2027, 3, 10, 9, 30, 0);
        internal static readonly DateTime March = new DateTime(2027, 3, 1);
        // how long a test watches something that must not happen
        private static readonly TimeSpan Observe = TimeSpan.FromMilliseconds(300);
        private static readonly TimeSpan RetryWait = TimeSpan.FromSeconds(30);

        // a check's own waits, recorded: a retry's wait returns at once for the first Pass of them and then holds until the
        // monitoring is stopped or the test releases it; the half second for another search's month is a few milliseconds
        private sealed class CheckWaits
        {
            internal readonly ConcurrentQueue<TimeSpan> Delays = new();
            internal readonly ManualResetEventSlim Holding = new(false);
            internal readonly ManualResetEventSlim Release = new(false);
            internal int Pass;
            private int Retries;

            internal void Wait(TimeSpan Delay, CancellationToken Token)
            {
                Delays.Enqueue(Delay);
                if (Delay < RetryWait)
                {
                    Token.WaitHandle.WaitOne(TimeSpan.FromMilliseconds(5));
                    return;
                }
                if (Interlocked.Increment(ref Retries) > Pass)
                {
                    Holding.Set();
                    WaitHandle.WaitAny(new[] { Token.WaitHandle, Release.WaitHandle });
                }
            }
            internal List<TimeSpan> RetryDelays => Delays.Where(D => D >= RetryWait).ToList();
        }

        private Recorder Monitoring(CheckWaits Waits, int PassWaits = 0) => NewService(PassWaits: PassWaits, SearchNow: () => Clock, CheckWait: Waits.Wait);

        private static string UrlOf(string Id) => AvailabilityApi.MonthUrl(Id, March);

        private List<string> Warnings(Recorder Run) => Run.Of(MonitoringEventKind.Warning).Select(E => E.Text!).ToList();

        // ---- SA-01: an answer without campsites ----

        // The flags the request loop is given by reference: the caller's own. Production's caller (AvailabilityApi.GetData)
        // keeps them in locals nothing else can reach, so there the loop below never ends; here the test owns them, and
        // setting ReceivedData is the only way the call can end
        private sealed class LoopFlags
        {
            internal bool HeavyTraffic;
            internal bool ReceivedData;
        }

        // An answer that is JSON and holds no property but "count" (or none at all: an empty object or an empty
        // array) sets neither flag, so the loop "while (ReceivedData == false)" reads the same text again and again: one
        // download, no warning, no wait, and no check of a stop. The call is made directly (the production loop, with a monitoring's run attached), because a
        // service's check that entered the loop could never be ended by the test: its Stop waits for the check.
        [TestCase("{\"count\":0}")]
        [TestCase("{}")]
        [TestCase("[]")]
        public void AnAnswerWithoutCampsites_NeverReturns_AsksOnce_WaitsForNothing_AndAStopDoesNotEndIt(string Body)
        {
            string Url = UrlOf(Campground);
            int Downloads = 0;
            AvailabilityApi.ConsoleDownload = Asked =>
            {
                Interlocked.Increment(ref Downloads);
                return Body;
            };
            using var Stop = new CancellationTokenSource();
            var Warned = new ConcurrentQueue<string>();
            var Waited = new ConcurrentQueue<TimeSpan>();
            var Blocked = new ConcurrentQueue<string>();
            var Flags = new LoopFlags();
            RunningData RunData = SearchTestBase.EmptyRun();
            RunData.Monitoring = new MonitoringRun(Stop.Token, Text => { }, Warned.Enqueue, Blocked.Enqueue, (Delay, Token) => Waited.Enqueue(Delay));
            using var Returned = new ManualResetEventSlim(false);
            Exception? Thrown = null;
            var Caller = new Thread(() =>
            {
                try
                {
                    AvailabilityEntries Source = new AvailabilityEntries();
                    AvailabilityApi.GetWebApiData(Url, ref Source, ref RunData, ref Flags.HeavyTraffic, ref Flags.ReceivedData);
                }
                catch (Exception ex)
                {
                    Thrown = ex;
                }
                finally
                {
                    Returned.Set();
                }
            })
            { IsBackground = true, Name = "SA-01 characterization" };
            Caller.Start();
            bool Ended;
            try
            {
                Assert.That(SpinWait.SpinUntil(() => RunData.SiteData.ContainsKey(Url), Long), Is.True, "the answer was read once and kept as the month");
                Assert.That(RunData.SiteData[Url].campsites, Is.Null, "a month without campsites");
                Assert.That(Returned.Wait(Observe), Is.False, "the call does not return");
                int Waiting = 0;
                for (int Sample = 0; Sample < 20; Sample++)
                {
                    Waiting += (Caller.ThreadState & ThreadState.WaitSleepJoin) != 0 ? 1 : 0;
                    Thread.Sleep(2);
                }
                Assert.That(Waiting, Is.LessThan(10), "the thread runs: it is in no wait");
                Assert.That((Volatile.Read(ref Downloads), Warned.Count, Waited.Count, Blocked.Count), Is.EqualTo((1, 0, 0, 0)),
                    "one request; no warning, no wait and no block: neither the retry nor the heavy-traffic path");
                Assert.That((Volatile.Read(ref Flags.HeavyTraffic), Volatile.Read(ref Flags.ReceivedData)), Is.EqualTo((false, false)));

                Stop.Cancel();
                Assert.That(Returned.Wait(Observe), Is.False, "a stop does not end it: the loop has no checkpoint");
                Assert.That(Volatile.Read(ref Downloads), Is.EqualTo(1));
            }
            finally
            {
                //the test's way out, which production does not have
                Volatile.Write(ref Flags.ReceivedData, true);
                Ended = Returned.Wait(Long) && Caller.Join(Long);
            }
            Assert.That(Ended, Is.True, "released by the caller's flag, the call returned and its thread ended");
            Assert.That(Thrown, Is.Null, "and it returned as a completed request, even after the stop");
            Assert.That(Volatile.Read(ref Downloads), Is.EqualTo(1));
            AssertNothingOnTheConsole();
        }

        // ---- SA-02: a request that keeps failing ----

        private static IEnumerable<TestCaseData> FailingAnswers()
        {
            yield return new TestCaseData(new Func<string>(() => throw new HttpRequestException("the test's recreation.gov is down")), "the test's recreation.gov is down")
                .SetArgDisplayNames("a transport failure");
            yield return new TestCaseData(new Func<string>(() => "<html><body><h1>503 Service Unavailable</h1></body></html>"), null).SetArgDisplayNames("a body that is no JSON");
            yield return new TestCaseData(new Func<string>(() => string.Empty), null).SetArgDisplayNames("an empty body");
            yield return new TestCaseData(new Func<string>(() => "null"), null).SetArgDisplayNames("the JSON null");
            yield return new TestCaseData(new Func<string>(() => "\"Service Unavailable\""), null).SetArgDisplayNames("a JSON text");
            yield return new TestCaseData(new Func<string>(() => "0"), null).SetArgDisplayNames("a JSON number");
        }

        // Tried again every 30 seconds, the same wait every time, with no limit (the manual search stops after
        // SearchHostOptions.MaxAttempts); the check never reports, and a stop ends the wait and the monitoring as Stopped
        [TestCaseSource(nameof(FailingAnswers))]
        public void ARequestThatKeepsFailing_IsTriedAgainEvery30Seconds_WithoutLimit_AndTheCheckNeverReports(Func<string> Failing, string? Reason)
        {
            WriteSearch("Trip.yaml", "Trip");
            Answer = Url => Failing();
            var Waits = new CheckWaits { Pass = 7 };
            Recorder Run = Monitoring(Waits);
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Assert.That(Waits.Holding.Wait(Long), Is.True, "the eighth wait before another attempt began");

            Assert.That(Requested, Has.Count.EqualTo(8).And.All.EqualTo(UrlOf(Campground)), "eight requests for the one month, and counting");
            Assert.That(Requested.Count, Is.GreaterThan(SearchHostOptions.MaxAttempts), "more than a manual search ever makes for a month");
            Assert.That(Waits.RetryDelays, Has.Count.EqualTo(8).And.All.EqualTo(RetryWait), "the same 30 seconds every time: no growing wait, no limit");
            List<string> Warned = Warnings(Run);
            Assert.That(Warned, Has.Count.EqualTo(8));
            for (int Attempt = 1; Attempt <= 8; Attempt++)
            {
                Assert.That(Warned[Attempt - 1], Does.StartWith("the request to recreation.gov for FIXTURE CAMPGROUND, March 2027 failed (attempt " + Attempt + ": ")
                    .And.EndWith("); retrying in 30 seconds."));
                if (Reason != null)
                {
                    Assert.That(Warned[Attempt - 1], Does.Contain("(attempt " + Attempt + ": " + Reason + ")"));
                }
            }
            MonitoringStatus Status = Run.Service.GetStatus();
            Assert.That((Status.State, Status.CheckNumber, Status.LastCheckAt, Status.LastError), Is.EqualTo((MonitoringState.Checking, 0, (DateTime?)null, (MonitoringFailure?)null)),
                "still the first check: it has not failed and has not finished");
            Assert.That(Run.Of(MonitoringEventKind.CheckReported), Is.Empty);
            Assert.That(Run.Delays, Is.Empty, "no wait for a next check either");

            MonitoringStatus Stopped = Run.Service.Stop();
            Assert.That((Stopped.State, Stopped.LastError, Stopped.CheckNumber), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null, 0)), "the stop ends the wait; it is no failure");
            Assert.That(Requested, Has.Count.EqualTo(8), "no further attempt");
            Assert.That((Emails.Count, Published.Count, Markers().Count, LockIsHeld()), Is.EqualTo((0, 0, 0, false)));
            AssertNothingOnTheConsole();
        }

        // A JSON object that is no month (the usual shape of an error's body): its first property that is not "count" is
        // taken for the campsites, so the answer counts as received before reading it fails. The first attempt therefore
        // fails with the warning and its 30 seconds; the second attempt asks again and reads nothing, because the answer
        // already counts as received: the request ends as completed with no month at all. The search reports the month as
        // one without openings, nothing says that it was not checked, and the re-arm of Camp.History judges no marker by it
        [TestCase("{\"error\":\"Too Many Requests\"}")]
        [TestCase("{\"message\":\"Internal Server Error\",\"count\":0}")]
        public void AJsonErrorObject_FailsOnce_ThenCountsAsAMonthWithoutOpenings_AndNoMarkerIsRearmed(string Body)
        {
            WriteSearch("Trip.yaml", "Trip");
            string Notified = Path.Join(HistoryPath, "2027", "3", "12", Sites(Campground)[0]);
            Directory.CreateDirectory(Notified);
            Answer = Url => Body;
            var Waits = new CheckWaits { Pass = 100 };
            IReadOnlyList<ConsoleConfig.ConsoleConfigValue>? Stream = null;
            Recorder Run = NewService(SearchNow: () => Clock, CheckWait: Waits.Wait, OnEvent: Event =>
            {
                if (Event.Kind == MonitoringEventKind.CheckReported)
                {
                    Stream = Event.Checked!.Single().Values.ToList();
                }
            });
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(1);

            Assert.That(Requested, Is.EqualTo(new[] { UrlOf(Campground), UrlOf(Campground) }), "asked twice: the second answer is not read");
            Assert.That(Warnings(Run), Has.Count.EqualTo(1), "one warning, for the first attempt");
            Assert.That(Warnings(Run)[0], Does.StartWith("the request to recreation.gov for FIXTURE CAMPGROUND, March 2027 failed (attempt 1: ").And.EndWith("); retrying in 30 seconds."));
            Assert.That(Waits.Delays, Is.EqualTo(new[] { RetryWait }));
            MonitoringEvent Check = Run.Of(MonitoringEventKind.CheckReported).Single();
            Assert.That((Check.CheckNumber, Check.SearchCount, Check.NewOpenings), Is.EqualTo((1, 1, 0)));
            Assert.That(Stream!.Where(V => V.Kind == ConsoleConfig.OutputKind.NoEntries).Select(V => V.ConfigValue), Is.EqualTo(new[] { "\tNo entries found on 3/2027" }),
                "the month reads as one without openings");
            Assert.That(Directory.Exists(Notified), Is.True, "the marker stays: the check kept no month to judge it by");
            Assert.That(Run.Delays, Is.EqualTo(new[] { TimeSpan.FromMinutes(1) }), "the next check comes after the usual minute");
            MonitoringStatus Stopped = Run.Service.Stop();
            Assert.That((Stopped.State, Stopped.LastError), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null)));
            AssertNothingOnTheConsole();
        }

        // The same answer with two searches of the campground and month: the search that asked ends as above and keeps no
        // month for the run, so the search that waits for that month waits half a second at a time without end. After the
        // one warning nothing more is said or asked, and the check never reports; a stop ends it
        [Test]
        public void AJsonErrorObject_LeavesASearchThatWaitsForTheSameMonthWaitingWithoutEnd_AndNothingMoreIsSaidOrAsked()
        {
            WriteSearch("A.yaml", "Alpha");
            WriteSearch("B.yaml", "Bravo");
            Answer = Url => "{\"error\":\"Too Many Requests\"}";
            var Waits = new CheckWaits { Pass = 100 };
            Recorder Run = Monitoring(Waits);
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Assert.That(SpinWait.SpinUntil(() => Requested.Count == 2 && Waits.Delays.Count(D => D == TimeSpan.FromMilliseconds(500)) >= 40, Long), Is.True,
                "the search that asked has finished; the other goes on waiting");

            int Polls = Waits.Delays.Count(D => D == TimeSpan.FromMilliseconds(500));
            Assert.That(SpinWait.SpinUntil(() => Waits.Delays.Count(D => D == TimeSpan.FromMilliseconds(500)) >= Polls + 20, Long), Is.True, "and on");
            Assert.That(Requested, Has.Count.EqualTo(2), "no further request");
            Assert.That(Warnings(Run), Has.Count.EqualTo(1), "no further warning");
            Assert.That(Waits.RetryDelays, Is.EqualTo(new[] { RetryWait }));
            MonitoringStatus Status = Run.Service.GetStatus();
            Assert.That((Status.State, Status.CheckNumber, Status.LastError), Is.EqualTo((MonitoringState.Checking, 0, (MonitoringFailure?)null)));
            Assert.That(Run.Of(MonitoringEventKind.CheckReported), Is.Empty);

            MonitoringStatus Stopped = Run.Service.Stop();
            Assert.That((Stopped.State, Stopped.LastError), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null)), "a stop ends the wait");
            Assert.That(LockIsHeld(), Is.False);
            AssertNothingOnTheConsole();
        }

        // ---- SA-12: the status of an answer is never read (the production download, against 127.0.0.1) ----

        // a listener on a loopback port that answers every request with one status, its headers and one body
        private sealed class StatusServer : IDisposable
        {
            private readonly TcpListener Listener = new TcpListener(IPAddress.Loopback, 0);
            private readonly Task Serving;
            private int Count;
            internal int Requests => Volatile.Read(ref Count);
            internal string Address => "http://127.0.0.1:" + ((IPEndPoint)Listener.LocalEndpoint).Port.ToString(System.Globalization.CultureInfo.InvariantCulture) + "/month";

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

        // A month's body is read as the month whatever the status: 429, 500 and 404 are searched, sent and recorded as a
        // 200 is, and a Retry-After header changes nothing
        [TestCase(200)]
        [TestCase(429)]
        [TestCase(500)]
        [TestCase(404)]
        public void TheStatusOfAnAnswerIsNeverRead_AMonthsBodyIsTheMonth(int Status)
        {
            WriteSearch("Trip.yaml", "Trip");
            using var Server = new StatusServer(Status, Openings(UrlOf(Campground)), "Retry-After: 120");
            Answer = Url => GuardedDownload(Server.Address);
            var Waits = new CheckWaits();
            Recorder Run = Monitoring(Waits);
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(1);

            Assert.That((Server.Requests, Requested.Count), Is.EqualTo((1, 1)), "one request reached the listener");
            MonitoringEvent Check = Run.Of(MonitoringEventKind.CheckReported).Single();
            Assert.That(Check.NewOpenings, Is.EqualTo(7), "the nights of 11 to 17 March at the first campsite");
            Assert.That(Emails, Is.EqualTo(new[] { "Trip" }));
            Assert.That(Markers(), Has.Count.EqualTo(7));
            Assert.That((Warnings(Run).Count, Waits.Delays.Count), Is.EqualTo((0, 0)), "no warning and no wait, whatever the status and its Retry-After");
            Assert.That(Run.Delays, Is.EqualTo(new[] { TimeSpan.FromMinutes(1) }), "the next check after the usual minute");
            Assert.That(Run.Service.Stop().State, Is.EqualTo(MonitoringState.Stopped));
            AssertNothingOnTheConsole();
        }

        // HTTP 429 with a JSON error for a body: not a block (only a body that says "REQUEST BLOCKED" is one) and nothing
        // that slows the monitoring down beyond the one retry: every check asks twice, 30 seconds apart, takes the month
        // for one without openings, and the next check asks again a minute later, whatever Retry-After says
        [Test]
        public void Http429WithAJsonErrorBody_IsNoBlock_EveryCheckAsksTwice_AndTheNextCheckComesAMinuteLater()
        {
            WriteSearch("Trip.yaml", "Trip");
            using var Server = new StatusServer(429, "{\"error\":\"Too Many Requests\"}", "Retry-After: 120");
            Answer = Url => GuardedDownload(Server.Address);
            var Waits = new CheckWaits { Pass = 100 };
            Recorder Run = Monitoring(Waits, PassWaits: 2);
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(3);

            Assert.That(Server.Requests, Is.EqualTo(6), "each of the three checks asked twice");
            Assert.That(Run.Of(MonitoringEventKind.CheckReported).Select(E => (E.CheckNumber, E.NewOpenings)), Is.EqualTo(new[] { (1, 0), (2, 0), (3, 0) }));
            Assert.That(Run.Delays, Has.Count.EqualTo(3).And.All.EqualTo(TimeSpan.FromMinutes(1)), "a minute apart, as always");
            Assert.That(Waits.Delays, Has.Count.EqualTo(3).And.All.EqualTo(RetryWait), "30 seconds before each check's second request, not the answer's Retry-After");
            Assert.That((Warnings(Run).Count, BlockedSteps.Count), Is.EqualTo((3, 0)));
            MonitoringStatus Stopped = Run.Service.Stop();
            Assert.That((Stopped.State, Stopped.LastError), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null)));
            AssertNothingOnTheConsole();
        }

        // an error status with a body that is no JSON is the failing request above: tried again every 30 seconds
        [TestCase(429)]
        [TestCase(503)]
        public void AnErrorStatusWithABodyThatIsNoJson_IsTriedAgainEvery30Seconds(int Status)
        {
            WriteSearch("Trip.yaml", "Trip");
            using var Server = new StatusServer(Status, "<html><body>" + Status.ToString(System.Globalization.CultureInfo.InvariantCulture) + "</body></html>", "Retry-After: 120");
            Answer = Url => GuardedDownload(Server.Address);
            var Waits = new CheckWaits { Pass = 3 };
            Recorder Run = Monitoring(Waits);
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Assert.That(Waits.Holding.Wait(Long), Is.True);

            Assert.That(Server.Requests, Is.EqualTo(4));
            Assert.That(Waits.RetryDelays, Has.Count.EqualTo(4).And.All.EqualTo(RetryWait), "30 seconds, not the answer's Retry-After");
            Assert.That(Warnings(Run), Has.Count.EqualTo(4).And.All.EndsWith("); retrying in 30 seconds."));
            Assert.That(Run.Of(MonitoringEventKind.CheckReported), Is.Empty);
            Assert.That(Run.Service.Stop().State, Is.EqualTo(MonitoringState.Stopped));
            Assert.That(Server.Requests, Is.EqualTo(4));
            AssertNothingOnTheConsole();
        }

        // ---- one failing month beside a healthy search ----

        // A check reports only when every search of it has finished: while one month keeps failing, the other search's
        // openings (found at once) are neither reported nor sent nor recorded. Once the month answers, the one check reports both
        [Test]
        public void WhileOneMonthKeepsFailing_AHealthySearchsOpeningsAreNotReportedSentOrRecorded()
        {
            WriteSearch("A.yaml", "Alpha");
            WriteSearch("B.yaml", "Bravo", Id: OtherCampground);
            int Healed = 0;
            Answer = Url => Url == UrlOf(Campground) ? Openings(Url)
                : Volatile.Read(ref Healed) == 1 ? Month(Url, (Site, Day) => false)
                : throw new HttpRequestException("the test's recreation.gov is down");
            var Waits = new CheckWaits { Pass = 3 };
            Recorder Run = Monitoring(Waits);
            Assert.That(Run.Service.Start(Settings(Ntfy: true)).Started, Is.True);
            Assert.That(Waits.Holding.Wait(Long), Is.True, "Bravo's month failed four times");
            Assert.That(SpinWait.SpinUntil(() => Requested.Contains(UrlOf(Campground)), Long), Is.True, "Alpha's month was asked for and answered");

            Assert.That(Requested.Count(Url => Url == UrlOf(Campground)), Is.EqualTo(1), "Alpha's month once");
            Assert.That(Requested.Count(Url => Url == UrlOf(OtherCampground)), Is.EqualTo(4), "Bravo's four times so far");
            Assert.That(Warnings(Run), Has.Count.EqualTo(4).And.All.StartsWith("the request to recreation.gov for OTHER CAMPGROUND, March 2027 failed (attempt "));
            MonitoringStatus Status = Run.Service.GetStatus();
            Assert.That((Status.State, Status.CheckNumber), Is.EqualTo((MonitoringState.Checking, 0)));
            Assert.That(Run.Of(MonitoringEventKind.CheckReported), Is.Empty, "no part of the check is reported");
            Assert.That((Emails.Count, Published.Count, Markers().Count), Is.EqualTo((0, 0, 0)), "Alpha's openings wait: nothing sent, nothing recorded");
            Assert.That(Returned(Observe, Run), Is.False, "and they go on waiting");

            Volatile.Write(ref Healed, 1);
            Waits.Release.Set();
            Run.AwaitWaits(1);

            Assert.That(Requested.Count(Url => Url == UrlOf(OtherCampground)), Is.EqualTo(5));
            MonitoringEvent Check = Run.Of(MonitoringEventKind.CheckReported).Single();
            Assert.That((Check.CheckNumber, Check.SearchCount, Check.NewOpenings), Is.EqualTo((1, 2, 7)), "the first check, complete only now");
            Assert.That(Emails, Is.EqualTo(new[] { "Alpha", "Bravo" }), "one email for each search of a check with news");
            Assert.That(Published, Is.EqualTo(new[] { "Alpha" }));
            Assert.That(Markers(), Has.Count.EqualTo(7));
            Assert.That(Run.Service.Stop().State, Is.EqualTo(MonitoringState.Stopped));
            AssertNothingOnTheConsole();
        }

        // true when the check reported within the time given
        private static bool Returned(TimeSpan Within, Recorder Run) => SpinWait.SpinUntil(() => Run.Of(MonitoringEventKind.CheckReported).Count > 0, Within);

        // Two searches of one campground and month: one asks for the month, the other waits for it half a second at a time,
        // for as long as the request keeps failing; neither is reported
        [Test]
        public void ASearchThatWaitsForAnotherSearchsMonth_WaitsHalfASecondAtATime_WhileThatMonthKeepsFailing()
        {
            WriteSearch("A.yaml", "Alpha");
            WriteSearch("B.yaml", "Bravo");
            Answer = Url => throw new HttpRequestException("the test's recreation.gov is down");
            var Waits = new CheckWaits { Pass = 2 };
            Recorder Run = Monitoring(Waits);
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Assert.That(Waits.Holding.Wait(Long), Is.True);
            Assert.That(SpinWait.SpinUntil(() => Waits.Delays.Count(D => D == TimeSpan.FromMilliseconds(500)) >= 3, Long), Is.True, "the other search waits again and again");

            Assert.That(Requested, Has.Count.EqualTo(3).And.All.EqualTo(UrlOf(Campground)), "only one of the two asks");
            Assert.That(Waits.Delays.Distinct().OrderBy(D => D), Is.EqualTo(new[] { TimeSpan.FromMilliseconds(500), RetryWait }));
            Assert.That(Run.Of(MonitoringEventKind.CheckReported), Is.Empty);
            MonitoringStatus Stopped = Run.Service.Stop();
            Assert.That((Stopped.State, Stopped.LastError), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null)), "the stop ends both waits");
            Assert.That(LockIsHeld(), Is.False);
            AssertNothingOnTheConsole();
        }

        // ---- the seams' defaults ----

        // Production gives no CheckWait: the pause is the wait on the token for the time asked, as before the seam. A host's
        // wait is given the same time and the token, and a stop throws from both
        [Test]
        public void ThePause_WaitsOnTheTokenByDefault_AndAHostsWaitGetsTheSameTimeAndToken()
        {
            Assert.That(new MonitoringOptions().CheckWait, Is.Null, "production has no wait of its own");
            using var Stop = new CancellationTokenSource();
            var Default = new MonitoringRun(Stop.Token, Text => { }, Text => { }, Text => { });
            var Clock = System.Diagnostics.Stopwatch.StartNew();
            Default.Pause(150);
            Assert.That(Clock.ElapsedMilliseconds, Is.GreaterThanOrEqualTo(120), "the default waits the time asked");

            var Asked = new List<(TimeSpan, CancellationToken)>();
            var Hosted = new MonitoringRun(Stop.Token, Text => { }, Text => { }, Text => { }, (Delay, Token) => Asked.Add((Delay, Token)));
            Hosted.Pause(30000);
            Hosted.Pause(500);
            Assert.That(Asked, Is.EqualTo(new[] { (TimeSpan.FromSeconds(30), Stop.Token), (TimeSpan.FromMilliseconds(500), Stop.Token) }));

            Stop.Cancel();
            Assert.That(() => Default.Pause(30000), Throws.InstanceOf<OperationCanceledException>().With.Property(nameof(OperationCanceledException.CancellationToken)).EqualTo(Stop.Token));
            Assert.That(() => Hosted.Pause(30000), Throws.InstanceOf<OperationCanceledException>().With.Property(nameof(OperationCanceledException.CancellationToken)).EqualTo(Stop.Token));
            Assert.That(Asked, Has.Count.EqualTo(3), "the host's wait is still asked first, as the token's is");
        }
    }
}
