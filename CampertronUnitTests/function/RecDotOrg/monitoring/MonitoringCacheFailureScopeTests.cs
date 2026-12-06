using System.Collections.Concurrent;
using CampertronLibrary.function.RecDotOrg.api;
using CampertronLibrary.function.RecDotOrg.monitoring;
using CampertronUnitTests.function.RecDotOrg.search;

namespace CampertronUnitTests.function.RecDotOrg.monitoring
{
    // D174's rule in a monitoring's check (v0.5.0's PR 5 records and tests it; PR 4 made it): a campsite's file of the
    // search cache that is missing or cannot be read matters only to a search that needs that campsite. A check whose
    // searches do not need it completes, check after check, and sends and records as with the file whole. A check with
    // a search that needs it meets something unexpected, and the monitoring ends as failed, as it does for anything
    // unexpected (unchanged: that is the monitoring's own rule, and no search of that check is sent or recorded).
    // Nothing is repaired, rebuilt, skipped over or tried again.
    //
    // SearchScale's campground of six campsites in the monitoring's own temporary cache; the fourth campsite's file is
    // the broken one. The requests are the base's in-memory answers.
    public class MonitoringCacheFailureScopeTests : MonitoringTestBase
    {
        private static readonly ScaleCampground Small = SearchScale.Small;
        private static readonly DateTime Night = new DateTime(2027, 7, 15);
        private static readonly string July = AvailabilityApi.MonthUrl(Small.Id, SearchScale.July);
        private const int Broken = 3;

        [SetUp]
        public void WriteTheCampground()
        {
            SearchScale.WriteCache(CachePath, Small);
            Answer = Url =>
            {
                Assert.That(AvailabilityApi.TryMonthOfUrl(Url, out DateTime Month), Is.True, Url);
                return SearchScale.Month(Small, Month, SearchScale.FullyOpen);
            };
        }

        private void Write(string Name, string? Extra = null, int Humans = 2) =>
            File.WriteAllText(Path.Join(ConfigPath, Name + ".yaml"), SearchScale.SearchText(Name, Small, SearchScale.OneDate(Night), Extra: Extra ?? string.Empty, Humans: Humans));

        // the searches that do not need the fourth campsite: another campsite alone, every campsite but it, nobody fits
        private void WriteTheSearchesThatDoNotNeedIt()
        {
            Write("Other", "includeSites:\n- " + SearchScale.SiteName(1) + "\n");
            Write("Without", "excludeSites:\n- " + SearchScale.SiteName(Broken) + "\n");
            Write("Crowd", Humans: 40);
        }

        private string FileOf(string Kind) => Path.Join(CachePath, SearchScale.SiteId(Small, Broken) + "-" + Kind + ".json");

        private void Break(string Kind, string? Content)
        {
            if (Content == null)
            {
                File.Delete(FileOf(Kind));
            }
            else
            {
                File.WriteAllText(FileOf(Kind), Content);
            }
        }

        // the campground's files in the cache, each with its content hash (the results email's page, which a check with
        // news writes into the same folder, is not one of them)
        private List<string> CacheFiles() => SearchTestBase.Fingerprint(CachePath).Where(Line => !Line.Contains(".html ", StringComparison.Ordinal)).ToList();

        public static IEnumerable<TestCaseData> BrokenFiles() =>
            from Kind in new[] { "Attributes", "Equipment" }
            from Content in new string?[] { null, "{ this is not a list" }
            select new TestCaseData(Kind, Content).SetArgDisplayNames(Kind, Content == null ? "missing" : "unreadable");

        private (List<string> Emails, List<string> Markers, List<int> New) TwoChecks(Action<string>? OnRead = null)
        {
            if (Directory.Exists(HistoryPath))
            {
                Directory.Delete(HistoryPath, true);
            }
            while (Emails.TryDequeue(out _)) { }
            while (Requested.TryDequeue(out _)) { }
            using var Reads = new CacheReads(CachePath, OnRead);
            Recorder Run = NewService(PassWaits: 1, SearchNow: () => SearchScale.Clock);
            MonitoringStartResult Start = Run.Service.Start(Settings());
            Assert.That(Start.Started, Is.True, Start.Problem + ": " + string.Join(" | ", Start.Lines) + " " + Start.Error);
            Run.AwaitWaits(2);
            MonitoringStatus Stopped = Run.Service.Stop();
            Assert.That((Stopped.State, Stopped.LastError, Stopped.CheckNumber), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null, 2)), "the monitoring checked twice and was stopped; it did not fail");
            Assert.That(Requested, Is.EqualTo(new[] { July, July }), "one request for the month at each check");
            return (Emails.OrderBy(Name => Name, StringComparer.Ordinal).ToList(), Markers(), Run.Of(MonitoringEventKind.CheckReported).Select(Report => Report.NewOpenings).ToList());
        }

        // no search of the check needs the campsite: the checks complete, and send and record what they do with the file whole
        [TestCaseSource(nameof(BrokenFiles))]
        public void AChecksSearchesThatDoNotNeedTheBrokenCampsite_Complete_CheckAfterCheck_AsWithTheFileWhole(string Kind, string? Content)
        {
            WriteTheSearchesThatDoNotNeedIt();
            var Whole = TwoChecks();

            Break(Kind, Content);
            List<string> Before = CacheFiles();
            var AskedFor = new ConcurrentQueue<string>();
            var WithItBroken = TwoChecks(Path_ => AskedFor.Enqueue(Path_));

            Assert.Multiple(() =>
            {
                Assert.That(WithItBroken.Emails, Is.EqualTo(Whole.Emails));
                Assert.That(Whole.Emails, Does.Contain("Other").And.Contain("Without"));
                Assert.That(WithItBroken.Markers, Is.EqualTo(Whole.Markers), "Camp.History is the same, marker for marker");
                Assert.That(Whole.Markers, Has.Count.EqualTo(5), "the five campsites the searches ask for, each recorded once");
                Assert.That(WithItBroken.New, Is.EqualTo(Whole.New));
                Assert.That(WithItBroken.New[0], Is.GreaterThan(0));
                Assert.That(WithItBroken.New[1], Is.Zero, "the second check has nothing new: the first one's openings were recorded");
                Assert.That(AskedFor.Where(Path_ => Path_.Contains(SearchScale.SiteId(Small, Broken), StringComparison.Ordinal)), Is.Empty, "neither file of the campsite was asked for by any check");
                Assert.That(CacheFiles(), Is.EqualTo(Before), "nothing is repaired, rebuilt or removed");
                Assert.That(LockIsHeld(), Is.False);
            });
            AssertNothingOnTheConsole();
        }

        // one search of the check needs the campsite: the check meets something unexpected and the monitoring ends as
        // failed, as before D174 and as for anything unexpected. Nothing of that check is sent or recorded, also not of
        // its searches that do not need the campsite; nothing is asked again and nothing restarts by itself
        [TestCaseSource(nameof(BrokenFiles))]
        public void ACheckWithASearchThatNeedsTheBrokenCampsite_EndsTheMonitoringAsFailed_AndSendsAndRecordsNothing(string Kind, string? Content)
        {
            WriteTheSearchesThatDoNotNeedIt();
            Write("Named", "includeSites:\n- " + SearchScale.SiteName(Broken) + "\n");
            Break(Kind, Content);
            List<string> Before = CacheFiles();
            Recorder Run = NewService(SearchNow: () => SearchScale.Clock);
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);

            MonitoringStatus Status = Ended(Run.Service);

            Assert.Multiple(() =>
            {
                Assert.That((Status.State, Status.IsRunning, Status.CheckNumber), Is.EqualTo((MonitoringState.Failed, false, 0)), "the check was never reported");
                Assert.That(Status.LastError, Is.Not.Null);
                Assert.That(Status.LastError!.Blocked, Is.False);
                Exception Cause = Status.LastError.Error;
                while ((Cause is AggregateException) && Cause.InnerException != null)
                {
                    Cause = Cause.InnerException;
                }
                Assert.That(Cause, Is.InstanceOf<FileNotFoundException>().Or.InstanceOf<System.Text.Json.JsonException>(), "the reader's own exception, as before");
                Assert.That(Requested, Is.EqualTo(new[] { July }), "the month was asked for once; nothing is asked again");
                Assert.That(Emails, Is.Empty, "nothing of the check is sent");
                Assert.That(Markers(), Is.Empty, "and nothing is recorded");
                Assert.That(Run.Kinds, Does.Not.Contain(MonitoringEventKind.CheckReported).And.Not.Contain(MonitoringEventKind.DeliveriesFinished));
                Assert.That(Run.Delays, Is.Empty, "no wait: the monitoring ended");
                Assert.That(CacheFiles(), Is.EqualTo(Before), "nothing is repaired, rebuilt or removed");
                Assert.That(LockIsHeld(), Is.False, "the lock is released");
            });
            Thread.Sleep(200);
            Assert.That(Run.Service.GetStatus().State, Is.EqualTo(MonitoringState.Failed), "nothing starts it again by itself");
            Assert.That(Requested, Has.Count.EqualTo(1));
            AssertNothingOnTheConsole();
        }

        // "needs" is a candidate night: a campsite that is not open, and a night a monitoring has already notified, ask
        // for no file. So a monitoring with the file broken runs until a check has a candidate at that campsite: here the
        // campsite is reserved at the first check and open at the second. The first check's deliveries and records
        // stand; a new start without the search that needs the campsite monitors again, with the file still broken
        [Test]
        public void ACampsiteThatOpensWithItsFileBroken_EndsTheMonitoringAtTheCheckThatFirstNeedsIt_AndAStartWithoutThatSearchMonitorsAgain()
        {
            WriteTheSearchesThatDoNotNeedIt();
            Write("Named", "includeSites:\n- " + SearchScale.SiteName(Broken) + "\n");
            Break("Equipment", null);
            Answer = Url =>
            {
                Assert.That(AvailabilityApi.TryMonthOfUrl(Url, out DateTime Month), Is.True, Url);
                bool First = Requested.Count == 1;
                return SearchScale.Month(Small, Month, (Index, Night) => !First || Index != Broken);
            };
            Recorder Run = NewService(PassWaits: 1, SearchNow: () => SearchScale.Clock);
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);

            MonitoringStatus Status = Ended(Run.Service);
            List<string> AfterTheFirst = Markers();
            List<string> Sent = Emails.ToList();

            Assert.Multiple(() =>
            {
                Assert.That((Status.State, Status.CheckNumber), Is.EqualTo((MonitoringState.Failed, 1)), "the first check was reported; the second, with the campsite open, ended the monitoring");
                Assert.That(Requested, Is.EqualTo(new[] { July, July }));
                Assert.That(AfterTheFirst, Has.Count.EqualTo(5), "the first check's five campsites stay recorded");
                Assert.That(AfterTheFirst.Where(Marker => Marker.Contains(SearchScale.SiteId(Small, Broken), StringComparison.Ordinal)), Is.Empty, "nothing of the campsite whose file is broken");
                Assert.That(Sent, Does.Contain("Other").And.Contain("Without"), "the first check's emails were sent");
                Assert.That(Run.Of(MonitoringEventKind.CheckReported), Has.Count.EqualTo(1));
            });

            File.Delete(Path.Join(ConfigPath, "Named.yaml"));
            Answer = Url =>
            {
                Assert.That(AvailabilityApi.TryMonthOfUrl(Url, out DateTime Month), Is.True, Url);
                return SearchScale.Month(Small, Month, SearchScale.FullyOpen);
            };
            Recorder Again = NewService(PassWaits: 0, SearchNow: () => SearchScale.Clock);
            Assert.That(Again.Service.Start(Settings()).Started, Is.True);
            Again.AwaitWaits(1);
            MonitoringStatus Stopped = Again.Service.Stop();

            Assert.Multiple(() =>
            {
                Assert.That((Stopped.State, Stopped.LastError, Stopped.CheckNumber), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null, 1)), "the searches that do not need the campsite are checked");
                Assert.That(Emails.Count, Is.EqualTo(Sent.Count), "nothing new: what they ask for was recorded by the first check");
                Assert.That(Markers(), Is.EqualTo(AfterTheFirst));
                Assert.That(File.Exists(FileOf("Equipment")), Is.False, "the file is still missing: nothing repaired it");
                Assert.That(LockIsHeld(), Is.False);
            });
            AssertNothingOnTheConsole();
        }
    }
}
