using CampertronLibrary.function.Base;
using CampertronLibrary.function.RecDotOrg.search;

namespace CampertronUnitTests.function.RecDotOrg.search
{
    // TD-85 (D178) at run time: the manual search (CampsiteSearch: the desktop GUI's Results tab, the web UI's results
    // page, the interactive console's Results and the no-argument Search) searches a new search's untouched window, DaysOut
    // 1: today and tomorrow, of which tomorrow's night is found (an opening's night is local midnight, and a night counts
    // only from the moment it begins: today's has always begun, business-rules §3, unchanged). The same search as candidate
    // #219 wrote it (DaysOut 0, today only) still finds nothing, as any file's 0 does: that is the defect the maintainer saw.
    // With a fixed clock (v0.5.0's PR 1 seam, read where it always is), also at a month's end, where tomorrow is the next
    // month and both months are asked for. Synthetic answers only (FakeGov); the campground data is the fixture's.
    public class NewSearchDaysOutSearchTests : SearchTestBase
    {
        private static string Site => SearchFixture.SiteIds(SearchFixture.Watchman, 1).Single();

        private string In(string Name) => Path.Join(ConfigPath, Name);

        private SearchRunPlan PlanAt(DateTime Now, params string[] Files) => CampsiteSearch.Plan(new SearchRunRequest(ConfigPath, SearchFixture.CachePath, Files), Now);

        private SearchHostOptions At(DateTime Now) => new SearchHostOptions { Transport = Gov.Send, RetryDelay = TimeSpan.Zero, HeavyTrafficDelay = TimeSpan.Zero, Now = () => Now };

        private static DateTime MonthOf(DateTime Day) => new DateTime(Day.Year, Day.Month, 1);

        // New search's file, then the campground as a form saves it (its window, People and nights never touched)
        private void NewSearchWithItsCampgroundOnly(string Name, DateTime Now)
        {
            Assert.That(SearchFiles.Create(ConfigPath, Name, out _).Succeeded, Is.True);
            var Session = new ConfigEditSession<CampertronConfig>(ConfigPath, Name + ".yaml", () => Now, null);
            Session.Set("campgroundID", SearchFixture.Watchman);
            ConfigEditResult Saved = Session.Save();
            Assert.That(Saved.Succeeded, Is.True, Saved.Message);
        }

        // ND11: the exact defect (TD-85): a new search given only its campground finds tomorrow's night, every night of the
        // months asked for being open; the search as candidate #219 wrote it (searchValue 0) finds nothing; a run asks for
        // today's and tomorrow's months only and writes nothing
        [TestCase(2027, 6, 10, TestName = "ANewSearch_GivenOnlyItsCampground_FindsTomorrowsNight(mid-month)")]
        [TestCase(2027, 6, 30, TestName = "ANewSearch_GivenOnlyItsCampground_FindsTomorrowsNight(month's end)")]
        [TestCase(2027, 12, 31, TestName = "ANewSearch_GivenOnlyItsCampground_FindsTomorrowsNight(year's end)")]
        public void ANewSearch_GivenOnlyItsCampground_FindsTomorrowsNight(int Year, int Month, int Day)
        {
            DateTime Now = new DateTime(Year, Month, Day, 10, 0, 0);
            DateTime Today = Now.Date;
            DateTime Tomorrow = Today.AddDays(1);
            foreach (DateTime Each in new[] { MonthOf(Today), MonthOf(Tomorrow) }.Distinct())
            {
                Gov.Json(Url(SearchFixture.Watchman, Each), MonthJson(Each, new[] { Site }, (Id, D) => true));
            }
            NewSearchWithItsCampgroundOnly("Trip", Now);
            string Trip = File.ReadAllText(In("Trip.yaml")).Replace("\r\n", "\n");
            Assert.That(Trip, Does.Contain("\ntotalHumans: 1\nsearchBy: DaysOut\nsearchValue: 1\n").And.Contain("\nconsecutiveDays: 1\n"));
            //the same search as candidate #219's New search wrote it (D161 to D177: DaysOut 0)
            File.WriteAllText(In("Before.yaml"), Trip.Replace("\nsearchValue: 1\n", "\nsearchValue: 0\n"));

            SearchRunResult Result = RunOf(PlanAt(Now, "Trip.yaml", "Before.yaml"), At(Now));

            Assert.That(Result.Status, Is.EqualTo(SearchRunStatus.Completed));
            SearchResult Found = Result.Searches.Single(S => S.FileName == "Trip.yaml");
            Assert.That(Found.State, Is.EqualTo(SearchState.Complete));
            Assert.That(Found.Openings.Select(O => (O.CampsiteId, O.Night)), Is.EqualTo(new[] { (Site, Tomorrow) }), "tomorrow's night; today's is never matched (unchanged)");
            SearchResult Before = Result.Searches.Single(S => S.FileName == "Before.yaml");
            Assert.That(Before.State, Is.EqualTo(SearchState.Complete));
            Assert.That(Before.Openings, Is.Empty, "a window of 0 looks at today only, which is never matched (unchanged by D178)");
            Assert.That(Gov.Requests.Select(R => R.Url).Distinct().OrderBy(U => U, StringComparer.Ordinal),
                Is.EqualTo(new[] { MonthOf(Today), MonthOf(Tomorrow) }.Distinct().Select(M => Url(SearchFixture.Watchman, M)).OrderBy(U => U, StringComparer.Ordinal)),
                "today's and tomorrow's months only");
            Assert.That(File.ReadAllText(In("Trip.yaml")).Replace("\r\n", "\n"), Is.EqualTo(Trip), "a run writes nothing");
        }

        // ND12: a file's own DaysOut window is searched as written (unchanged by D178): 0 and a missing value find nothing,
        // 1 finds tomorrow, 3 finds the three nights after today
        [TestCase("searchValue: 0\n", 0)]
        [TestCase("", 0)]
        [TestCase("searchValue: 1\n", 1)]
        [TestCase("searchValue: 3\n", 3)]
        public void AFilesOwnDaysOutWindow_FindsWhatItAlwaysFound(string ValueLine, int Nights)
        {
            DateTime Now = new DateTime(2027, 6, 10, 10, 0, 0);
            Gov.Json(Url(SearchFixture.Watchman, MonthOf(Now)), MonthJson(MonthOf(Now), new[] { Site }, (Id, D) => true));
            string Text = "displayName: Window\nautoRun: false\ncampgroundID: '" + SearchFixture.Watchman + "'\ntotalHumans: 2\nsearchBy: DaysOut\n" + ValueLine +
                "showMonday: true\nshowTuesday: true\nshowWednesday: true\nshowThursday: true\nshowFriday: true\nshowSaturday: true\nshowSunday: true\nconsecutiveDays: 1\n";
            File.WriteAllText(In("Window.yaml"), Text);

            SearchResult Search = RunOf(PlanAt(Now, "Window.yaml"), At(Now)).Searches.Single();

            Assert.That(Search.State, Is.EqualTo(SearchState.Complete));
            Assert.That(Search.Openings.Select(O => O.Night), Is.EqualTo(Enumerable.Range(1, Nights).Select(I => Now.Date.AddDays(I))));
            Assert.That(File.ReadAllText(In("Window.yaml")), Is.EqualTo(Text), "never rewritten");
            Assert.That(File.Exists(In("Window.yaml.bak")), Is.False);
        }
    }
}
