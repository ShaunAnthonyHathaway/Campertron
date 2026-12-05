using CampertronLibrary.function.Base;
using CampertronLibrary.function.RecDotOrg.api;
using CampertronLibrary.function.RecDotOrg.monitoring;
using CampertronLibrary.function.RecDotOrg.search;
using CampertronUnitTests.function.RecDotOrg.search;

namespace CampertronUnitTests.function.RecDotOrg.monitoring
{
    // v0.5.0's PR 1 (D171) wrote down what a monitoring's check did with two search inputs the audit named: a campgroundID
    // that is null, empty or blank (SA-03, TD-59) and a consecutiveDays below 1 (SA-06). PR 2 (V050-D2) corrected the
    // first: its tests here are now regression tests of the corrected rule (the three are skipped alike, as the manual
    // search skips them). The tests of consecutiveDays below 1 still pin the current behavior until PR 3 and do not say
    // that it is wanted. Each runs whole checks of the service with a usable search beside the one in question, a fixed
    // clock for the searches and synthetic answers.
    public class MonitoringSearchInputCharacterizationTests : MonitoringTestBase
    {
        private static readonly DateTime Clock = MonitoringRequestBoundTests.Clock;
        private static readonly DateTime March = MonitoringRequestBoundTests.March;

        private static string UrlOf(string Id) => AvailabilityApi.MonthUrl(Id, March);

        // a search of the seven days from the clock's, two people, every weekday; a line that is null is left out
        private void Search(string FileName, string Name, string? CampgroundLine, string? ConsecutiveLine = "consecutiveDays: 1")
        {
            File.WriteAllText(Path.Join(ConfigPath, FileName), "displayName: " + Name + "\nautoRun: true\n" + (CampgroundLine == null ? string.Empty : CampgroundLine + "\n") +
                "totalHumans: 2\nsearchBy: DaysOut\nsearchValue: 7\n" +
                "showMonday: true\nshowTuesday: true\nshowWednesday: true\nshowThursday: true\nshowFriday: true\nshowSaturday: true\nshowSunday: true\n" +
                (ConsecutiveLine == null ? string.Empty : ConsecutiveLine + "\n"));
        }

        private static List<ConsoleConfig.OutputKind> Kinds(MonitoringCheckedSearch Checked) => Checked.Values.Select(V => V.Kind).Distinct().OrderBy(K => K).ToList();

        // ---- a campgroundID that is missing, empty or blank (SA-03, TD-59): corrected by v0.5.0's PR 2 (V050-D2) ----

        // A search without a campgroundID is skipped by every check, whichever way the file has none: no key, the key
        // without a value, an empty text or blanks. No request is made for it (any request but the usable search's month
        // would end the monitoring here), nothing is read or built in the cache for it (no cache file is given beforehand:
        // before PR 2 the start prepared one named by nothing, from the database), its stream is empty, and the usable
        // search beside it is reported, sent and recorded. Its email is the skipped search's, as before for a search
        // without the key: every search of a check with news gets one, and one without a header is "Search 1"
        [TestCase("campgroundID:")]
        [TestCase(null)]
        [TestCase("campgroundID: ''")]
        [TestCase("campgroundID: '   '")]
        public void ASearchWithoutACampgroundId_MissingEmptyOrBlank_IsSkippedByEveryCheck_AndTheOtherSearchIsReported(string? CampgroundLine)
        {
            Search("Blank.yaml", "Blank", CampgroundLine);
            Search("Trip.yaml", "Trip", "campgroundID: '" + Campground + "'");
            Answer = Url => Url == UrlOf(Campground) ? Openings(Url) : throw new InvalidOperationException("a request for no campground: " + Url);
            List<string> CacheBefore = CacheFiles();
            var Seen = new List<(string? Name, int Values, int Months)>();
            Recorder Run = NewService(PassWaits: 1, SearchNow: () => Clock, OnEvent: Event =>
            {
                if (Event.Kind == MonitoringEventKind.CheckReported && Event.CheckNumber == 1)
                {
                    Seen.AddRange(Event.Checked!.Select(C => (C.Search.DisplayName, C.Values.Count, C.Months.Count)));
                }
            });
            Assert.That(Run.Service.Start(Settings()).Started, Is.True, "one search to check is enough for the start");
            //two checks, or (were a request made for no campground) the monitoring's end
            Assert.That(SpinWait.SpinUntil(() => Run.Delays.Count >= 2 || !Run.Service.GetStatus().IsRunning, Long), Is.True, "two checks, or an end");
            Assert.That(Run.Service.GetStatus().LastError?.Lines, Is.Null, "the monitoring goes on: no request was made for a campground without an ID");

            Assert.That(Requested, Is.EqualTo(new[] { UrlOf(Campground), UrlOf(Campground) }), "only the usable search's month, once a check");
            Assert.That(Seen.Single(S => S.Name == "Blank"), Is.EqualTo(("Blank", 0, 0)), "searched as nothing: not even a header, and no month asked for");
            Assert.That(Seen.Single(S => S.Name == "Trip").Values, Is.GreaterThan(0));
            Assert.That(CacheFiles(), Is.EqualTo(CacheBefore), "nothing was built in the cache for a campground without an ID");
            Assert.That(CacheFiles(), Has.All.Matches<string>(Name => Name.StartsWith(Campground, StringComparison.Ordinal) || Name.StartsWith(OtherCampground, StringComparison.Ordinal)),
                "and no file is named by an empty or blank ID");
            Assert.That(Run.Of(MonitoringEventKind.CheckReported).Select(E => (E.CheckNumber, E.SearchCount, E.NewOpenings)), Is.EqualTo(new[] { (1, 2, 7), (2, 2, 0) }));
            Assert.That(Emails, Is.EqualTo(new[] { "Search 1", "Trip" }),
                "an email for each search of the check with news: the skipped one's has no header of its search, so its page calls it \"Search 1\", and no opening");
            Assert.That(Run.Of(MonitoringEventKind.EmailSent).Select(E => (E.SearchName, E.Openings)), Is.EqualTo(new[] { ("Search 1", 0), ("Trip", 7) }),
                "the event names it as its email does");
            Assert.That(Markers(), Has.Count.EqualTo(7));
            Assert.That(Run.Of(MonitoringEventKind.Warning), Is.Empty);
            MonitoringStatus Stopped = Run.Service.Stop();
            Assert.That((Stopped.State, Stopped.LastError), Is.EqualTo((MonitoringState.Stopped, (MonitoringFailure?)null)));
            AssertNothingOnTheConsole();
        }

        // the cache's own files (a results email's page, which the email step writes beside them, is none of them)
        private List<string> CacheFiles() => Directory.GetFiles(CachePath, "*.json").Select(P => Path.GetFileName(P)!).OrderBy(N => N, StringComparer.Ordinal).ToList();

        // The engine's own rule, without a service: the search of a run that has neither a host nor a monitoring (the
        // tests' reference path) skips the three alike too, and asks the download for nothing
        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("\t")]
        public void TheSearchItself_SkipsACampgroundIdThatIsMissingEmptyOrBlank_WithoutARequest(string? Id)
        {
            int Asked = 0;
            AvailabilityApi.ConsoleDownload = Url =>
            {
                Interlocked.Increment(ref Asked);
                return NoLiveNetwork.EmptyMonth;
            };
            Search("Blank.yaml", "Blank", "campgroundID: '" + Campground + "'");
            CampertronConfig Blank = Yaml.LoadSettingsText<CampertronConfig>(File.ReadAllText(Path.Join(ConfigPath, "Blank.yaml")))!;
            Blank.CampgroundID = Id;
            Blank.RegenerateSearchData(Clock);
            RunningData RunData = SearchTestBase.EmptyRun();
            RunData.Now = () => Clock;

            List<ConsoleConfig.ConsoleConfigValue> Stream = AvailabilityApi.GetAvailabilitiesByCampground(Blank, ref RunData, Settings());

            Assert.That(Stream, Is.Empty);
            Assert.That((Volatile.Read(ref Asked), RunData.Urls.Count, RunData.SiteData.Count), Is.EqualTo((0, 0, 0)), "no request, and no month claimed");
            Assert.That(CacheFiles(), Has.All.Matches<string>(Name => Name.StartsWith(Campground, StringComparison.Ordinal) || Name.StartsWith(OtherCampground, StringComparison.Ordinal)));
        }

        // The manual search's rule, which the monitoring now follows: a search without a campgroundID, with an empty one or
        // with a blank one is skipped (planned as Skipped, no request)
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
