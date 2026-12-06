using System.Collections.Concurrent;
using System.Reflection;
using CampertronLibrary.function.RecDotOrg.api;
using CampertronLibrary.function.RecDotOrg.data;
using CampertronLibrary.function.RecDotOrg.monitoring;
using CampertronUnitTests.function.RecDotOrg.search;

namespace CampertronUnitTests.function.RecDotOrg.monitoring
{
    // v0.5.0's PR 4 (SA-10): a monitoring's checks and the campsite details they read from the search cache. Each check
    // reads a campsite's files at most once, whichever of its searches needs them, and only what its searches need; the
    // next check reads for itself (nothing is kept from one check to the next: no cache across checks was approved), and
    // between two checks the monitoring holds none of them. The campground is SearchScale's largest: 360 campsites,
    // each open every night, in the monitoring's own temporary folders; the requests are the base's in-memory answers.
    public class MonitoringCampsiteDetailTests : MonitoringTestBase
    {
        private static readonly ScaleCampground Three = SearchScale.Three;
        private static readonly DateTime Night = new DateTime(2027, 7, 15);
        private static readonly string July = AvailabilityApi.MonthUrl(Three.Id, SearchScale.July);

        [SetUp]
        public void WriteTheCampground()
        {
            SearchScale.WriteCache(CachePath, Three);
            Answer = Url =>
            {
                Assert.That(AvailabilityApi.TryMonthOfUrl(Url, out DateTime Month), Is.True, Url);
                return SearchScale.Month(Three, Month, SearchScale.FullyOpen);
            };
        }

        private void Write(string FileName, string Text) => File.WriteAllText(Path.Join(ConfigPath, FileName), Text);

        // the service's current run, read as the service keeps it (the tests look; nothing in the product asks)
        private static object? RunOf(MonitoringService Service) =>
            typeof(MonitoringService).GetField("_Run", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(Service);
        private static T Of<T>(object Run, string Field) => (T)Run.GetType().GetField(Field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!.GetValue(Run)!;
        private static RunningData DataOf(MonitoringService Service) => Of<RunningData>(RunOf(Service)!, "Data");

        private static bool IsDetail(string Path) => Path.EndsWith("-Equipment.json", StringComparison.Ordinal) || Path.EndsWith("-Attributes.json", StringComparison.Ordinal);

        [Test]
        public void EveryCheck_ReadsACampsitesFilesAtMostOnce_ForItself_AndTheMonitoringHoldsNoneOfThemBetweenTwoChecks()
        {
            //three searches of one campground, night and month: one with an equipment list (every candidate's equipment is
            //read at every check, also once the openings were notified), one of one campsite, one nobody fits
            Write("Tents.yaml", SearchScale.SearchText("Tents", Three, SearchScale.OneDate(Night), Extra: "includeEquipment:\n- Tent\n"));
            Write("One.yaml", SearchScale.SearchText("One", Three, SearchScale.OneDate(Night), Extra: "includeSites:\n- " + SearchScale.SiteName(200) + "\n"));
            Write("Crowd.yaml", SearchScale.SearchText("Crowd", Three, SearchScale.OneDate(Night), Humans: 40));
            int Tents = Enumerable.Range(0, Three.Sites).Count(SearchScale.PermitsTent);
            var Read = new ConcurrentQueue<(int Check, string Path)>();
            var Sets = new ConcurrentDictionary<int, WeakReference>();
            var HeldWhileReading = new ConcurrentDictionary<int, int>();
            var AtACheckStart = new ConcurrentQueue<(int Check, int Details, int Months, int Urls, int Items, int Hits)>();
            var AfterACheck = new ConcurrentQueue<(int Check, int Details)>();
            Recorder Run = null!;
            Func<string, string> Month = Answer;
            Answer = Url =>
            {
                //a check's one request comes before anything of the check is read
                RunningData Data = DataOf(Run.Service);
                AtACheckStart.Enqueue((Requested.Count, Data.CampsiteDetails.Count, Data.SiteData.Count, Data.Urls.Count, Data.AllConsoleConfigItems.Count, Data.FilteredAvailableData.Count));
                return Month(Url);
            };
            using var Reads = new CacheReads(CachePath, Path =>
            {
                int Check = Requested.Count;
                Read.Enqueue((Check, Path));
                if (!IsDetail(Path))
                {
                    return;
                }
                CampsiteDetailSet Set = DataOf(Run.Service).CampsiteDetails;
                Sets.TryAdd(Check, new WeakReference(Set));
                HeldWhileReading.AddOrUpdate(Check, Set.Count, (Key, Most) => Math.Max(Most, Set.Count));
            });
            Run = NewService(PassWaits: 3, SearchNow: () => SearchScale.Clock, OnEvent: Event =>
            {
                if (Event.Kind == MonitoringEventKind.CheckReported)
                {
                    AfterACheck.Enqueue((Event.CheckNumber, DataOf(Run.Service).CampsiteDetails.Count));
                }
            });

            MonitoringStartResult Start = Run.Service.Start(Settings());
            Assert.That(Start.Started, Is.True, Start.Problem + ": " + string.Join(" | ", Start.Lines) + " " + Start.Error);
            Run.AwaitWaits(4);
            int HeldInTheWait = DataOf(Run.Service).CampsiteDetails.Count;
            MonitoringStatus Stopped = Run.Service.Stop();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            List<(int Check, string Path)> Details = Read.Where(R => IsDetail(R.Path)).ToList();
            Assert.Multiple(() =>
            {
                Assert.That((Stopped.State, Stopped.LastError, Stopped.CheckNumber), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null, 4)));
                Assert.That(Requested, Is.EqualTo(Enumerable.Repeat(July, 4)), "one request for the month the three searches share, at each check, as before");
                Assert.That(Emails.OrderBy(Name => Name, StringComparer.Ordinal).ToList(), Is.EqualTo(new[] { "Crowd", "One", "Tents" }),
                    "the first check's emails, one for each search as before, and no later check's (its openings were notified)");
                Assert.That(Markers(), Has.Count.EqualTo(Tents), "each sent opening was recorded");
                for (int Check = 1; Check <= 4; Check++)
                {
                    var Mine = Details.Where(R => R.Check == Check).Select(R => R.Path).ToList();
                    Assert.That(Mine.Count(P => P.EndsWith("-Equipment.json", StringComparison.Ordinal)), Is.EqualTo(Three.Sites), "check " + Check + ": each campsite's equipment once, for the search with an equipment list");
                    Assert.That(Mine.Count(P => P.EndsWith("-Attributes.json", StringComparison.Ordinal)), Is.EqualTo(Check == 1 ? Tents : 0),
                        "check " + Check + ": the attributes of the campsites whose opening the check shows, and of no other");
                    Assert.That(Mine.Distinct(StringComparer.Ordinal).Count(), Is.EqualTo(Mine.Count), "check " + Check + ": no campsite's file twice");
                    Assert.That(HeldWhileReading[Check], Is.EqualTo(Three.Sites), "check " + Check + " held what it read while it searched");
                }
                Assert.That(Read.Count(R => !IsDetail(R.Path)), Is.EqualTo(1 + 4 * 3 * 2), "the campground's name at the start, and its own two files once for each search of each check, as before");
                Assert.That(AtACheckStart.Select(S => S.Check), Is.EqualTo(new[] { 1, 2, 3, 4 }));
                Assert.That(AtACheckStart.Select(S => (S.Details, S.Months, S.Urls, S.Items, S.Hits)).Distinct().ToList(), Is.EqualTo(new[] { (0, 0, 1, 0, 0) }),
                    "every check starts with nothing of an earlier one (no campsite detail, month, search output or opening; the one URL is the request's own): nothing grows with the checks");
                Assert.That(AfterACheck, Is.EqualTo(new[] { (1, 0), (2, 0), (3, 0), (4, 0) }), "a check's details are let go when its searches have ended, before it is reported");
                Assert.That(HeldInTheWait, Is.Zero, "nothing is held while the monitoring waits for its next check");
                Assert.That(Sets.Keys.OrderBy(Key => Key), Is.EqualTo(new[] { 1, 2, 3, 4 }), "each check had a set of its own");
                Assert.That(Sets.Values.Count(Set => Set.IsAlive), Is.Zero, "no check's set outlives the check");
                Assert.That(LockIsHeld(), Is.False);
            });
            AssertNothingOnTheConsole();
        }

        // a stop that comes while a check reads campsite files: the check is abandoned as before (nothing of it is
        // reported, sent or recorded), and what it read is let go with it
        [Test]
        public void AStopWhileACheckReads_LeavesNothingOfTheCheck()
        {
            Write("Night.yaml", SearchScale.SearchText("Night", Three, SearchScale.OneDate(Night)));
            Recorder Run = null!;
            Task<MonitoringStatus>? Stopping = null;
            int Seen = 0;
            Action<string>? Before = Cache.FileRead;
            MonitoringStatus Stopped;
            using (var Reads = new CacheReads(CachePath, Path =>
            {
                if (IsDetail(Path) && Interlocked.Increment(ref Seen) == 10)
                {
                    //the stop is asked for from another thread, as a host asks, and has arrived before the check reads on
                    CancellationTokenSource Cancel = Of<CancellationTokenSource>(RunOf(Run.Service)!, "Cancel");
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
                Stopped = Stopping.Result;
            }

            Assert.Multiple(() =>
            {
                Assert.That((Stopped.State, Stopped.LastError, Stopped.CheckNumber), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null, 0)));
                Assert.That(Run.Of(MonitoringEventKind.CheckReported), Is.Empty);
                Assert.That((Emails.Count, Published.Count, Markers().Count, LockIsHeld()), Is.EqualTo((0, 0, 0, false)));
                Assert.That(Requested, Is.EqualTo(new[] { July }));
                object? Last = RunOf(Run.Service);
                Assert.That(Last == null ? 0 : Of<RunningData>(Last, "Data").CampsiteDetails.Count, Is.Zero, "the abandoned check's details are let go");
                Assert.That(Cache.FileRead, Is.SameAs(Before), "the test's observer is gone");
            });
            AssertNothingOnTheConsole();
        }

        // a check begins with a set of its own whatever the monitoring's data held before it: what was read into the
        // monitoring's set outside a check (here, by the test, after the first check was reported) is not used by the
        // next check, which reads the campsite's file itself
        [Test]
        public void WhatWasReadOutsideACheck_IsNotUsedByTheNextCheck()
        {
            Write("Tents.yaml", SearchScale.SearchText("Tents", Three, SearchScale.OneDate(Night), Extra: "includeEquipment:\n- Tent\n"));
            string Planted = Path.Join(CachePath, SearchScale.SiteId(Three, 0) + "-Equipment.json");
            var Read = new ConcurrentQueue<(int Check, string Path)>();
            var AtACheckStart = new ConcurrentQueue<(int Check, int Details)>();
            int Planting = 0;
            int HeldAfterPlanting = -1;
            Recorder Run = null!;
            Func<string, string> Month = Answer;
            Answer = Url =>
            {
                AtACheckStart.Enqueue((Requested.Count, DataOf(Run.Service).CampsiteDetails.Count));
                return Month(Url);
            };
            using var Reads = new CacheReads(CachePath, Path =>
            {
                if (Volatile.Read(ref Planting) == 0)
                {
                    Read.Enqueue((Requested.Count, Path));
                }
            });
            Run = NewService(PassWaits: 1, SearchNow: () => SearchScale.Clock, OnEvent: Event =>
            {
                if (Event.Kind == MonitoringEventKind.CheckReported && Event.CheckNumber == 1)
                {
                    //the first check's searches have ended and its set is gone: something reads into the monitoring's set now
                    Volatile.Write(ref Planting, 1);
                    CampsiteDetailSet Set = DataOf(Run.Service).CampsiteDetails;
                    Set.Equipment(SearchScale.SiteId(Three, 0), CachePath);
                    HeldAfterPlanting = Set.Count;
                    Volatile.Write(ref Planting, 0);
                }
            });

            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(2);
            MonitoringStatus Stopped = Run.Service.Stop();

            Assert.Multiple(() =>
            {
                Assert.That((Stopped.State, Stopped.LastError, Stopped.CheckNumber), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null, 2)));
                Assert.That(HeldAfterPlanting, Is.EqualTo(1), "the test read one campsite's equipment into the monitoring's set between the checks");
                Assert.That(AtACheckStart, Is.EqualTo(new[] { (1, 0), (2, 0) }), "the second check began with a set of its own, without it");
                Assert.That(Read.Count(R => R.Check == 2 && R.Path == Planted), Is.EqualTo(1), "and read that campsite's equipment itself");
                Assert.That(Read.Count(R => R.Check == 2 && R.Path.EndsWith("-Equipment.json", StringComparison.Ordinal)), Is.EqualTo(Three.Sites));
                Assert.That(LockIsHeld(), Is.False);
            });
            AssertNothingOnTheConsole();
        }
    }
}
