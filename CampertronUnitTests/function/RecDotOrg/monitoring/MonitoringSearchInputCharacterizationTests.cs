using CampertronLibrary.function.RecDotOrg.api;
using CampertronLibrary.function.RecDotOrg.monitoring;
using CampertronLibrary.function.RecDotOrg.search;
using CampertronUnitTests.function.RecDotOrg.search;

namespace CampertronUnitTests.function.RecDotOrg.monitoring
{
    // v0.5.0's PR 1 (D171): what a monitoring's check does today with two search inputs the audit named, written down
    // before PR 2 and PR 3 change them: a campgroundID that is null, empty or blank (SA-03, TD-59) and a consecutiveDays
    // below 1 (SA-06). The tests pin the current behavior; they do not say that it is wanted. Each runs whole checks of the
    // service with a usable search beside the one in question, a fixed clock for the searches and synthetic answers.
    public class MonitoringSearchInputCharacterizationTests : MonitoringTestBase
    {
        private static readonly DateTime Clock = MonitoringRequestCharacterizationTests.Clock;
        private static readonly DateTime March = MonitoringRequestCharacterizationTests.March;
        private static readonly TimeSpan RetryWait = TimeSpan.FromSeconds(30);

        private static string UrlOf(string Id) => AvailabilityApi.MonthUrl(Id, March);

        // a search of the seven days from the clock's, two people, every weekday; a line that is null is left out
        private void Search(string FileName, string Name, string? CampgroundLine, string? ConsecutiveLine = "consecutiveDays: 1")
        {
            File.WriteAllText(Path.Join(ConfigPath, FileName), "displayName: " + Name + "\nautoRun: true\n" + (CampgroundLine == null ? string.Empty : CampgroundLine + "\n") +
                "totalHumans: 2\nsearchBy: DaysOut\nsearchValue: 7\n" +
                "showMonday: true\nshowTuesday: true\nshowWednesday: true\nshowThursday: true\nshowFriday: true\nshowSaturday: true\nshowSunday: true\n" +
                (ConsecutiveLine == null ? string.Empty : ConsecutiveLine + "\n"));
        }

        // every retry's wait returns at once, recorded
        private sealed class Retries
        {
            internal readonly System.Collections.Concurrent.ConcurrentQueue<TimeSpan> Delays = new();
            internal readonly ManualResetEventSlim Holding = new(false);
            internal int Pass = int.MaxValue;
            private int Count;
            internal void Wait(TimeSpan Delay, CancellationToken Token)
            {
                Delays.Enqueue(Delay);
                if (Delay >= RetryWait && Interlocked.Increment(ref Count) > Pass)
                {
                    Holding.Set();
                    Token.WaitHandle.WaitOne();
                }
            }
        }

        private static List<ConsoleConfig.OutputKind> Kinds(MonitoringCheckedSearch Checked) => Checked.Values.Select(V => V.Kind).Distinct().OrderBy(K => K).ToList();

        // ---- a campgroundID that is null, empty or blank (SA-03, TD-59) ----

        // No campgroundID at all (the key without a value, or no key): the check skips the search (no request, an empty
        // stream) and reports the usable search beside it
        [TestCase("campgroundID:")]
        [TestCase(null)]
        public void ASearchWithoutACampgroundId_IsSkippedByTheCheck_AndTheOtherSearchIsReported(string? CampgroundLine)
        {
            CacheCampground(string.Empty, string.Empty);
            Search("Blank.yaml", "Blank", CampgroundLine);
            Search("Trip.yaml", "Trip", "campgroundID: '" + Campground + "'");
            Answer = Openings;
            var Seen = new List<(string? Name, string? Id, int Values)>();
            Recorder Run = NewService(PassWaits: 1, SearchNow: () => Clock, OnEvent: Event =>
            {
                if (Event.Kind == MonitoringEventKind.CheckReported && Event.CheckNumber == 1)
                {
                    Seen.AddRange(Event.Checked!.Select(C => (C.Search.DisplayName, C.Search.CampgroundID, C.Values.Count)));
                }
            });
            Assert.That(Run.Service.Start(Settings()).Started, Is.True, "one search to check is enough for the start");
            Run.AwaitWaits(2);

            Assert.That(Requested, Is.EqualTo(new[] { UrlOf(Campground), UrlOf(Campground) }), "only the usable search's month, once a check");
            Assert.That(Seen.Single(S => S.Name == "Blank"), Is.EqualTo(("Blank", (string?)null, 0)), "searched as nothing: not even a header");
            Assert.That(Seen.Single(S => S.Name == "Trip").Values, Is.GreaterThan(0));
            Assert.That(Run.Of(MonitoringEventKind.CheckReported).Select(E => (E.CheckNumber, E.SearchCount, E.NewOpenings)), Is.EqualTo(new[] { (1, 2, 7), (2, 2, 0) }));
            Assert.That(Emails, Is.EqualTo(new[] { "Search 1", "Trip" }),
                "an email for each search of the check with news: the skipped one's has no header of its search, so its page calls it \"Search 1\", and no opening");
            Assert.That(Run.Of(MonitoringEventKind.EmailSent).Select(E => (E.SearchName, E.Openings)), Is.EqualTo(new[] { ("Search 1", 0), ("Trip", 7) }),
                "the event names it as its email does");
            Assert.That(Markers(), Has.Count.EqualTo(7));
            Assert.That(Run.Of(MonitoringEventKind.Warning), Is.Empty);
            Assert.That(Run.Service.Stop().State, Is.EqualTo(MonitoringState.Stopped));
            AssertNothingOnTheConsole();
        }

        // An empty or blank campgroundID is not skipped: every check asks recreation.gov for a month of the campground
        // with that ID, the ID written into the address as it is. (The cache files such an ID has after a start are there,
        // as EmailStartTests has them, so no database is opened.)
        [TestCase("campgroundID: ''", "")]
        [TestCase("campgroundID: '   '", "   ")]
        public void ASearchWithAnEmptyOrBlankCampgroundId_IsAskedForAtEveryCheck_WithTheIdAsItIs(string CampgroundLine, string Id)
        {
            CacheCampground(Id, string.Empty);
            Search("Blank.yaml", "Blank", CampgroundLine);
            Search("Trip.yaml", "Trip", "campgroundID: '" + Campground + "'");
            string BlankUrl = "https://www.recreation.gov/api/camps/availability/campground/" + Id + "/month?start_date=2027-03-01T00%3A00%3A00.000Z";
            Assert.That(UrlOf(Id), Is.EqualTo(BlankUrl));
            Answer = Url => Url == BlankUrl ? NoLiveNetwork.EmptyMonth : Openings(Url);
            var Seen = new List<(string? Name, string? Id, List<ConsoleConfig.OutputKind> Kinds)>();
            Recorder Run = NewService(PassWaits: 1, SearchNow: () => Clock, OnEvent: Event =>
            {
                if (Event.Kind == MonitoringEventKind.CheckReported && Event.CheckNumber == 1)
                {
                    Seen.AddRange(Event.Checked!.Select(C => (C.Search.DisplayName, C.Search.CampgroundID, Kinds(C))));
                }
            });
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Run.AwaitWaits(2);

            Assert.That(Requested.Count(Url => Url == BlankUrl), Is.EqualTo(2), "the month of the campground without an ID, once a check");
            Assert.That(Requested.Count(Url => Url == UrlOf(Campground)), Is.EqualTo(2));
            Assert.That(Requested, Has.Count.EqualTo(4));
            var Blank = Seen.Single(S => S.Name == "Blank");
            Assert.That(Blank.Id, Is.EqualTo(Id), "the ID as the file has it");
            Assert.That(Blank.Kinds, Does.Contain(ConsoleConfig.OutputKind.MonthHeader).And.Contain(ConsoleConfig.OutputKind.NoEntries), "searched as any campground: its month, without openings");
            Assert.That(Run.Of(MonitoringEventKind.CheckReported).Select(E => (E.CheckNumber, E.SearchCount, E.NewOpenings)), Is.EqualTo(new[] { (1, 2, 7), (2, 2, 0) }));
            Assert.That(Run.Service.Stop().State, Is.EqualTo(MonitoringState.Stopped));
            AssertNothingOnTheConsole();
        }

        // When that request fails (as a request for no campground may), it is tried again every 30 seconds without limit,
        // and the usable search beside it is never reported: the check waits for the search without a campground
        [TestCase("campgroundID: ''", "")]
        [TestCase("campgroundID: '   '", "   ")]
        public void WhenTheRequestForAnEmptyOrBlankCampgroundIdKeepsFailing_TheUsableSearchIsNeverReported(string CampgroundLine, string Id)
        {
            CacheCampground(Id, string.Empty);
            Search("Blank.yaml", "Blank", CampgroundLine);
            Search("Trip.yaml", "Trip", "campgroundID: '" + Campground + "'");
            string BlankUrl = UrlOf(Id);
            Answer = Url => Url == BlankUrl ? "<html><body>404 Not Found</body></html>" : Openings(Url);
            var Waits = new Retries { Pass = 5 };
            Recorder Run = NewService(SearchNow: () => Clock, CheckWait: Waits.Wait);
            Assert.That(Run.Service.Start(Settings()).Started, Is.True);
            Assert.That(Waits.Holding.Wait(Long), Is.True, "the sixth wait before another attempt began");
            Assert.That(SpinWait.SpinUntil(() => Requested.Contains(UrlOf(Campground)), Long), Is.True, "the usable search's month was answered");

            Assert.That(Requested.Count(Url => Url == BlankUrl), Is.EqualTo(6));
            Assert.That(Requested.Count(Url => Url == UrlOf(Campground)), Is.EqualTo(1));
            List<string> Warned = Run.Of(MonitoringEventKind.Warning).Select(E => E.Text!).ToList();
            Assert.That(Warned, Has.Count.EqualTo(6).And.All.StartsWith("the request to recreation.gov for campground " + Id + ", March 2027 failed (attempt ").And.All.EndsWith("); retrying in 30 seconds."));
            Assert.That(Run.Of(MonitoringEventKind.CheckReported), Is.Empty, "the usable search's seven openings are not reported");
            Assert.That((Emails.Count, Published.Count, Markers().Count), Is.EqualTo((0, 0, 0)));
            MonitoringStatus Stopped = Run.Service.Stop();
            Assert.That((Stopped.State, Stopped.LastError, Stopped.CheckNumber), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null, 0)));
            AssertNothingOnTheConsole();
        }

        // The manual search differs: a search without a campgroundID, with an empty one or with a blank one is skipped
        // (planned as Skipped, no request), whatever the monitoring does with it
        [TestCase("campgroundID:", "")]
        [TestCase(null, "")]
        [TestCase("campgroundID: ''", "")]
        [TestCase("campgroundID: '   '", "   ")]
        public void TheManualSearch_SkipsEverySearchWithoutACampground_NullEmptyOrBlank(string? CampgroundLine, string Id)
        {
            CacheCampground(Id, string.Empty);
            Search("Blank.yaml", "Blank", CampgroundLine);
            Search("Trip.yaml", "Trip", "campgroundID: '" + Campground + "'");
            var Gov = new FakeGov();
            Gov.Json(UrlOf(Campground), Openings(UrlOf(Campground)));
            Gov.Json(UrlOf(Id), NoLiveNetwork.EmptyMonth);

            SearchRunPlan Plan = CampsiteSearch.Plan(new SearchRunRequest(ConfigPath, CachePath, new[] { "Blank.yaml", "Trip.yaml" }), Clock);
            Assert.That(Plan.Entries.Select(E => (E.FileName, E.State)), Is.EqualTo(new[] { ("Blank.yaml", SearchPlanState.Skipped), ("Trip.yaml", SearchPlanState.Ready) }));
            Task<SearchRunResult> Running = Task.Run(() => CampsiteSearch.Run(Plan, null, CancellationToken.None,
                new SearchHostOptions { Transport = Gov.Send, RetryDelay = TimeSpan.Zero, HeavyTrafficDelay = TimeSpan.Zero, Now = () => Clock }));
            Assert.That(Running.Wait(Long), Is.True, "the run returned");

            Assert.That(Gov.Requests.Select(R => R.Url), Is.EqualTo(new[] { UrlOf(Campground) }), "no request for the search without a campground");
            Assert.That(Running.Result.Searches.Select(S => (S.FileName, S.State, S.Openings.Count)), Is.EqualTo(new[] { ("Blank.yaml", SearchState.Skipped, 0), ("Trip.yaml", SearchState.Complete, 7) }));
            AssertNothingOnTheConsole();
        }

        // ---- consecutiveDays below 1 (SA-06) ----

        // A search file without consecutiveDays reads as 0; 0 and a negative number load (the validation only warns). Such
        // a search finds its openings and shows none of them: its stream holds no month, no opening and no "No entries".
        // The check still counts them as new, so every search of the check gets its email, this one's without an opening;
        // ntfy is told nothing of it; and once the check's notifications went out the openings are recorded in
        // Camp.History as notified. The next check finds nothing new: nobody was told of those openings.
        [TestCase(null, 0)]
        [TestCase("consecutiveDays: 0", 0)]
        [TestCase("consecutiveDays: -2", -2)]
        public void ASearchWithConsecutiveDaysBelowOne_ShowsNoneOfItsOpenings_GetsAnEmailWithoutOne_AndTheyAreRecordedAsNotified(string? ConsecutiveLine, int Read)
        {
            Search("Low.yaml", "Low", "campgroundID: '" + Campground + "'", ConsecutiveLine);
            Search("Trip.yaml", "Trip", "campgroundID: '" + OtherCampground + "'");
            Answer = Openings;
            var Seen = new List<(string? Name, int Consecutive, List<ConsoleConfig.OutputKind> Kinds, int Openings)>();
            Recorder Run = NewService(PassWaits: 1, SearchNow: () => Clock, OnEvent: Event =>
            {
                if (Event.Kind == MonitoringEventKind.CheckReported && Event.CheckNumber == 1)
                {
                    Seen.AddRange(Event.Checked!.Select(C => (C.Search.DisplayName, C.Search.ConsecutiveDays, Kinds(C), CampsiteSearch.OpeningsOf(C.Values, CancellationToken.None, out _).Count)));
                }
            });
            Assert.That(Run.Service.Start(Settings(Ntfy: true)).Started, Is.True);
            Run.AwaitWaits(2);

            var Low = Seen.Single(S => S.Name == "Low");
            Assert.That(Low.Consecutive, Is.EqualTo(Read));
            Assert.That(Low.Kinds, Is.EqualTo(new[] { ConsoleConfig.OutputKind.Text, ConsoleConfig.OutputKind.Detail, ConsoleConfig.OutputKind.SearchHeader }),
                "the search's header and nothing of a month or an opening: no MonthHeader, NoEntries, Availability or stay");
            Assert.That(Low.Openings, Is.Zero);
            Assert.That(Seen.Single(S => S.Name == "Trip").Openings, Is.EqualTo(7), "the search beside it is as always");

            List<MonitoringEvent> Checks = Run.Of(MonitoringEventKind.CheckReported);
            Assert.That((Checks[0].SearchCount, Checks[0].NewOpenings, Checks[0].Emails, Checks[0].NtfyMessages), Is.EqualTo((2, 14, 2, 1)),
                "fourteen new openings: seven of each search, the hidden seven counted");
            Assert.That(Run.Of(MonitoringEventKind.EmailSent).Select(E => (E.SearchName, E.Openings)), Is.EqualTo(new[] { ("Low", 0), ("Trip", 7) }), "Low's email shows no opening");
            Assert.That(Run.Of(MonitoringEventKind.NtfySent).Select(E => (E.SearchName, E.Openings)), Is.EqualTo(new[] { ("Trip", 7) }), "ntfy is told of Trip only");
            Assert.That((Emails.ToArray(), Published.ToArray()), Is.EqualTo((new[] { "Low", "Trip" }, new[] { "Trip" })));
            Assert.That(Markers().Count(M => M.EndsWith("/" + Sites(Campground)[0], StringComparison.Ordinal)), Is.EqualTo(7), "Low's seven openings are recorded as notified");
            Assert.That(Markers(), Has.Count.EqualTo(14));
            Assert.That((Checks[1].CheckNumber, Checks[1].NewOpenings), Is.EqualTo((2, 0)), "and the next check has nothing new");
            Assert.That(Emails, Has.Count.EqualTo(2), "nothing more is sent");
            Assert.That(Run.Service.Stop().State, Is.EqualTo(MonitoringState.Stopped));
            AssertNothingOnTheConsole();
        }

        // When only that search has openings, the check still has news: each search gets an email, none of them with an
        // opening, ntfy gets nothing, and the openings are recorded as notified
        [TestCase(null)]
        [TestCase("consecutiveDays: 0")]
        [TestCase("consecutiveDays: -2")]
        public void WhenOnlyASearchWithConsecutiveDaysBelowOneHasOpenings_EveryEmailOfTheCheckIsWithoutOne(string? ConsecutiveLine)
        {
            Search("Low.yaml", "Low", "campgroundID: '" + Campground + "'", ConsecutiveLine);
            Search("Trip.yaml", "Trip", "campgroundID: '" + OtherCampground + "'");
            Answer = Url => Url == UrlOf(Campground) ? Openings(Url) : Month(Url, (Site, Day) => false);
            Recorder Run = NewService(PassWaits: 1, SearchNow: () => Clock);
            Assert.That(Run.Service.Start(Settings(Ntfy: true)).Started, Is.True);
            Run.AwaitWaits(2);

            List<MonitoringEvent> Checks = Run.Of(MonitoringEventKind.CheckReported);
            Assert.That((Checks[0].NewOpenings, Checks[0].Emails, Checks[0].NtfyMessages), Is.EqualTo((7, 2, 0)));
            Assert.That(Run.Of(MonitoringEventKind.EmailSent).Select(E => (E.SearchName, E.Openings)), Is.EqualTo(new[] { ("Low", 0), ("Trip", 0) }), "two emails, neither with an opening");
            Assert.That(Published, Is.Empty);
            Assert.That(Markers(), Has.Count.EqualTo(7).And.All.EndsWith("/" + Sites(Campground)[0]));
            Assert.That(Run.Kinds.Count(K => K == MonitoringEventKind.DeliveriesFinished), Is.EqualTo(1));
            Assert.That(Checks[1].NewOpenings, Is.Zero);
            Assert.That(Emails, Has.Count.EqualTo(2));
            Assert.That(Run.Service.Stop().State, Is.EqualTo(MonitoringState.Stopped));
            AssertNothingOnTheConsole();
        }
    }
}
