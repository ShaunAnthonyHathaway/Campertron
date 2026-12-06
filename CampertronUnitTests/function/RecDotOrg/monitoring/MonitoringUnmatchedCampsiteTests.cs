using System.Collections.Concurrent;
using System.Reflection;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.RecDotOrg.api;
using CampertronLibrary.function.RecDotOrg.data;
using CampertronLibrary.function.RecDotOrg.monitoring;
using CampertronUnitTests.function.RecDotOrg.search;

namespace CampertronUnitTests.function.RecDotOrg.monitoring
{
    // v0.5.0's PR 5 (SA-09, V050-D8): a monitoring's checks and the campsites their answers name that the campground
    // data does not have. Each check counts them for itself, each campsite once; every check's report carries the one
    // sentence while they last, and the service says it as a warning when a run's check first has it and again only when
    // it differs, never at every check. Nothing of them is found, sent or recorded, nothing more is asked for them, and
    // nothing of the count is kept from one check to the next. The campground is SearchScale's of 200 campsites, in the
    // monitoring's own temporary folders; the requests are the base's in-memory answers.
    public class MonitoringUnmatchedCampsiteTests : MonitoringTestBase
    {
        private static readonly ScaleCampground Two = SearchScale.Two;
        private static readonly DateTime Night = new DateTime(2027, 7, 15);
        private static readonly string July = AvailabilityApi.MonthUrl(Two.Id, SearchScale.July);
        private static readonly string[] Strangers = { "7999001", "7999002", "7999003" };

        [SetUp]
        public void WriteTheCampground() => SearchScale.WriteCache(CachePath, Two);

        private void Write(string FileName, string Text) => File.WriteAllText(Path.Join(ConfigPath, FileName), Text);

        private static string Sentence(int Campsites) => Campsites + " campsites in recreation.gov's answers for " + Two.Name +
            " could not be matched to Campertron's campground data, so their availability is not shown. Refreshing the campground data may add them.";

        private static string Month(string Url, int With)
        {
            Assert.That(AvailabilityApi.TryMonthOfUrl(Url, out DateTime Month), Is.True, Url);
            return SearchScale.Month(Two, Month, SearchScale.FullyOpen, null, Strangers.Take(With));
        }

        // the service's current run, read as the service keeps it (the tests look; nothing in the product asks)
        private static RunningData DataOf(MonitoringService Service)
        {
            object Run = typeof(MonitoringService).GetField("_Run", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Service)!;
            return (RunningData)Run.GetType().GetField("Data", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!.GetValue(Run)!;
        }

        // five checks: two campsites the campground data does not have, the same two, three, none, two again
        [Test]
        public void EveryCheckCountsForItself_SaysItWithItsReport_AndWarnsOnlyWhenItDiffers()
        {
            Write("Tents.yaml", SearchScale.SearchText("Tents", Two, SearchScale.OneDate(Night), Extra: "includeEquipment:\n- Tent\n"));
            Write("One.yaml", SearchScale.SearchText("One", Two, SearchScale.OneDate(Night), Extra: "includeSites:\n- " + SearchScale.SiteName(99) + "\n"));
            int[] StrangersOfCheck = { 2, 2, 3, 0, 2 };
            var AtACheckStart = new ConcurrentQueue<(int Check, int Months, int Campgrounds)>();
            var AfterACheck = new ConcurrentQueue<(int Check, int Months)>();
            var Sets = new ConcurrentDictionary<int, WeakReference>();
            Recorder Run = null!;
            Answer = Url =>
            {
                //a check's one request comes before anything of the check is judged
                int Check = Requested.Count;
                UnmatchedCampsiteSet Set = DataOf(Run.Service).UnmatchedCampsites;
                Sets.TryAdd(Check, new WeakReference(Set));
                AtACheckStart.Enqueue((Check, Set.Months, Set.Counts().Count));
                return Month(Url, StrangersOfCheck[Check - 1]);
            };
            Run = NewService(PassWaits: 4, SearchNow: () => SearchScale.Clock, OnEvent: Event =>
            {
                if (Event.Kind == MonitoringEventKind.CheckReported)
                {
                    AfterACheck.Enqueue((Event.CheckNumber, DataOf(Run.Service).UnmatchedCampsites.Months));
                }
            });

            MonitoringStartResult Start = Run.Service.Start(Settings());
            Assert.That(Start.Started, Is.True, Start.Problem + ": " + string.Join(" | ", Start.Lines) + " " + Start.Error);
            Run.AwaitWaits(5);
            int HeldInTheWait = DataOf(Run.Service).UnmatchedCampsites.Months;
            MonitoringStatus Stopped = Run.Service.Stop();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            List<MonitoringEvent> Reports = Run.Of(MonitoringEventKind.CheckReported);
            int Tents = Enumerable.Range(0, Two.Sites).Count(SearchScale.PermitsTent);
            Assert.Multiple(() =>
            {
                Assert.That((Stopped.State, Stopped.LastError, Stopped.CheckNumber), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null, 5)));
                Assert.That(Requested, Is.EqualTo(Enumerable.Repeat(July, 5)), "one request for the month at each check, as without them: nothing more is asked");
                Assert.That(Reports.Select(Report => Report.CampsitesNotMatched), Is.EqualTo(new[] { Sentence(2), Sentence(2), Sentence(3), null, Sentence(2) }),
                    "each check's report says what that check counted: campsites, not their nights, and not once for each search");
                Assert.That(Run.Of(MonitoringEventKind.Warning).Select(Warning => Warning.Text), Is.EqualTo(new[] { Sentence(2), Sentence(3), Sentence(2) }),
                    "a warning when the run first has it, when it differs and when it is back; not at the second check, which said the same");
                //what was found, sent and recorded is the campground's own campsites'
                Assert.That(Reports.Select(Report => Report.NewOpenings > 0), Is.EqualTo(new[] { true, false, false, false, false }), "the first check's openings, and no later one's");
                Assert.That(Emails.OrderBy(Name => Name, StringComparer.Ordinal).ToList(), Is.EqualTo(new[] { "One", "Tents" }));
                Assert.That(Markers(), Has.Count.EqualTo(Tents + (SearchScale.PermitsTent(99) ? 0 : 1)), "each sent opening was recorded, and nothing else");
                Assert.That(Markers().Where(Marker => Strangers.Any(Marker.Contains)), Is.Empty, "no marker of a campsite that was not matched");
                //nothing of the count is kept between two checks
                Assert.That(AtACheckStart, Is.EqualTo(Enumerable.Range(1, 5).Select(Check => (Check, 0, 0))), "every check begins with an empty count");
                Assert.That(AfterACheck, Is.EqualTo(Enumerable.Range(1, 5).Select(Check => (Check, 0))), "a check's count is let go when its searches have ended, before it is reported");
                Assert.That(HeldInTheWait, Is.Zero, "nothing is held while the monitoring waits for its next check");
                Assert.That(Sets.Keys.OrderBy(Key => Key), Is.EqualTo(new[] { 1, 2, 3, 4, 5 }), "each check had a count of its own");
                Assert.That(Sets.Values.Count(Set => Set.IsAlive), Is.Zero, "no check's count outlives the check");
                Assert.That(LockIsHeld(), Is.False);
            });
            AssertNothingOnTheConsole();
        }

        // the monitoring without them, beside the monitoring with them: the same requests, emails and markers
        [Test]
        public void WhatACheckSendsAndRecords_IsWhatItSentAndRecordedWithoutThem()
        {
            Write("Tents.yaml", SearchScale.SearchText("Tents", Two, SearchScale.OneDate(Night), Extra: "includeEquipment:\n- Tent\n"));

            (List<string> Emails, List<string> Markers, int Requests, List<string?> Said, List<int> New) Monitor(int With)
            {
                foreach (string Old in Directory.Exists(HistoryPath) ? new[] { HistoryPath } : Array.Empty<string>())
                {
                    Directory.Delete(Old, true);
                }
                while (Emails.TryDequeue(out _)) { }
                while (Requested.TryDequeue(out _)) { }
                Answer = Url => Month(Url, With);
                Recorder Run = NewService(PassWaits: 1, SearchNow: () => SearchScale.Clock);
                Assert.That(Run.Service.Start(Settings()).Started, Is.True);
                Run.AwaitWaits(2);
                Assert.That(Run.Service.Stop().State, Is.EqualTo(MonitoringState.Stopped));
                return (Emails.ToList(), Markers(), Requested.Count, Run.Of(MonitoringEventKind.CheckReported).Select(Report => Report.CampsitesNotMatched).ToList(),
                    Run.Of(MonitoringEventKind.CheckReported).Select(Report => Report.NewOpenings).ToList());
            }

            var Without = Monitor(0);
            var With = Monitor(3);

            Assert.Multiple(() =>
            {
                Assert.That(Without.Said, Is.EqualTo(new string?[] { null, null }));
                Assert.That(With.Said, Is.EqualTo(new[] { Sentence(3), Sentence(3) }));
                Assert.That(With.Emails, Is.EqualTo(Without.Emails));
                Assert.That(With.Markers, Is.EqualTo(Without.Markers), "Camp.History is the same, marker for marker");
                Assert.That(With.Markers, Is.Not.Empty);
                Assert.That(With.New, Is.EqualTo(Without.New));
                Assert.That((With.Requests, Without.Requests), Is.EqualTo((2, 2)));
            });
            AssertNothingOnTheConsole();
        }

        // a stop while a check works: nothing of the check is reported, so nothing is said of what it had counted
        [Test]
        public void AStopWhileACheckWorks_SaysNothingOfItsCount()
        {
            Write("Night.yaml", SearchScale.SearchText("Night", Two, SearchScale.OneDate(Night)));
            Answer = Url => Month(Url, 3);
            Recorder Run = null!;
            Task<MonitoringStatus>? Stopping = null;
            int Seen = 0;
            using (var Reads = new CacheReads(CachePath, Path =>
            {
                if (Path.EndsWith("-Equipment.json", StringComparison.Ordinal) && Interlocked.Increment(ref Seen) == 10)
                {
                    object Current = typeof(MonitoringService).GetField("_Run", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Run.Service)!;
                    var Cancel = (CancellationTokenSource)Current.GetType().GetField("Cancel", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!.GetValue(Current)!;
                    Stopping = Task.Run(() => Run.Service.Stop());
                    Assert.That(SpinWait.SpinUntil(() => Cancel.IsCancellationRequested, Long), Is.True, "the stop arrived");
                }
            }))
            {
                Run = NewService(SearchNow: () => SearchScale.Clock);
                Assert.That(Run.Service.Start(Settings()).Started, Is.True);
                Assert.That(Ended(Run.Service).State, Is.EqualTo(MonitoringState.Stopped));
                Assert.That(Stopping, Is.Not.Null);
                Assert.That(Stopping!.Wait(Long), Is.True, "the stop returned");
            }

            Assert.Multiple(() =>
            {
                Assert.That(Run.Of(MonitoringEventKind.CheckReported), Is.Empty);
                Assert.That(Run.Of(MonitoringEventKind.Warning), Is.Empty, "the abandoned check's count is said by nobody");
                Assert.That((Emails.Count, Markers().Count, LockIsHeld()), Is.EqualTo((0, 0, false)));
            });
            AssertNothingOnTheConsole();
        }

        // the console's monitoring writes the service's warning as any warning of it, once; the check's own line is as before
        [Test]
        public void TheConsolesAdapter_WritesTheWarningOnce_AndTheChecksLineAsBefore()
        {
            CampertronInternalConfig Config = Settings();
            MonitoringConsole.Write(Config, new MonitoringEvent(MonitoringEventKind.Warning) { Text = Sentence(2) });
            MonitoringConsole.Write(Config, new MonitoringEvent(MonitoringEventKind.CheckReported) { CheckNumber = 1, SearchCount = 1, NewOpenings = 0, Emails = 1, CampsitesNotMatched = Sentence(2) });
            string WithIt = Out.ToString();
            string Errors = Err.ToString().Replace(Environment.NewLine, "\n");
            Out.GetStringBuilder().Clear();
            Err.GetStringBuilder().Clear();
            MonitoringConsole.Write(Config, new MonitoringEvent(MonitoringEventKind.CheckReported) { CheckNumber = 1, SearchCount = 1, NewOpenings = 0, Emails = 1 });
            string WithoutIt = Out.ToString();
            Out.GetStringBuilder().Clear();

            Assert.That(Errors, Is.EqualTo("Warning: " + Sentence(2) + "\n"));
            Assert.That(System.Text.RegularExpressions.Regex.Replace(WithIt, @"\d", "0"), Is.EqualTo(System.Text.RegularExpressions.Regex.Replace(WithoutIt, @"\d", "0")),
                "the check's line of the console is the one it was (its time aside)");
            Assert.That(WithoutIt, Is.Not.Empty);
        }

        // ---- the last check's line in the three hosts (the shared controller's) ----

        private static MonitoringControlCheck LastCheck(int NotChecked, string? NotMatched) =>
            new MonitoringControlCheck(1, 3, new DateTime(2026, 11, 23, 14, 5, 0), 2, 0, 0, 0, 0, 0, true, Array.Empty<ResultSearchViewModel>())
            {
                MonthsNotChecked = NotChecked,
                NotCheckedReasons = NotChecked > 0 ? new[] { SearchIssueCode.NetworkFailure } : Array.Empty<SearchIssueCode>(),
                CampsitesNotMatched = NotMatched
            };

        [Test]
        public void TheLastChecksLine_SaysTheSentenceLast_AndIsUnchangedWithoutIt()
        {
            const string Head = "Check 3 at 2026-11-23 14:05: 2 searches, ";
            Assert.That(MonitoringWording.CheckSummary(LastCheck(0, null), false), Is.EqualTo(Head + "nothing new to notify."), "unchanged when every campsite was matched");
            Assert.That(MonitoringWording.CheckSummary(LastCheck(0, string.Empty), true), Is.EqualTo(Head + "nothing new to notify."));
            Assert.That(MonitoringWording.CheckSummary(LastCheck(0, Sentence(2)), false), Is.EqualTo(Head + "nothing new to notify. " + Sentence(2)));
            Assert.That(MonitoringWording.CheckSummary(LastCheck(1, Sentence(2)), false),
                Is.EqualTo(Head + "nothing new to notify. 1 month was not checked (recreation.gov could not be reached). " + Sentence(2)), "after the months that were not checked");
        }
    }
}
