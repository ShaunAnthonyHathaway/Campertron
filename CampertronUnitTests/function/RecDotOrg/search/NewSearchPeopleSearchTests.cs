using System.Globalization;
using System.Text.Json.Nodes;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.RecDotOrg.search;

namespace CampertronUnitTests.function.RecDotOrg.search
{
    // TD-84 (D177) at run time: the manual search (CampsiteSearch: the desktop GUI's Results tab, the web UI's results page,
    // the interactive console's Results and the no-argument Search) searches a new search for one person, so a new search
    // given only its campground and dates finds a campsite that allows one person. Beside it, what a file's own totalHumans
    // finds is written down as the capacity filter decides it (AvailabilityApi: at least the campsite's min_num_people and
    // at most its max_num_people; no number matches nothing), unchanged by D177, and running a search never rewrites its file.
    // Synthetic answers only (FakeGov); the campground data is the fixture's.
    public class NewSearchPeopleSearchTests : SearchTestBase
    {
        private string In(string Name) => Path.Join(ConfigPath, Name);

        // a month as recreation.gov writes it, each campsite with its own capacity, each open on its own days
        private static string Capacities(DateTime Month, IReadOnlyList<(string Id, int Min, int Max, int Day)> Sites)
        {
            JsonNode Root = JsonNode.Parse(MonthJson(Month, Sites.Select(S => S.Id), (Id, Day) => Sites.Any(S => S.Id == Id && S.Day == Day)))!;
            foreach ((string Id, int Min, int Max, _) in Sites)
            {
                Root["campsites"]![Id]!["min_num_people"] = Min;
                Root["campsites"]![Id]!["max_num_people"] = Max;
            }
            return Root.ToJsonString();
        }

        private static string Date(DateTime Day) => Day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        // New search's file, then the campground and the dates as a form saves them (People never touched)
        private void NewSearchWithCampgroundAndDates(string Name, string Campground)
        {
            Assert.That(SearchFiles.Create(ConfigPath, Name, out _).Succeeded, Is.True);
            var Session = new ConfigEditSession<CampertronConfig>(ConfigPath, Name + ".yaml", () => DateTime.Now, null);
            Session.Set("campgroundID", Campground);
            Session.Set("searchBy", SearchTypes.StartEndDate);
            Session.SetItems("searchValueDates", new[] { new ConfigListItem(null, Date(MonthA)), new ConfigListItem(null, Date(MonthA.AddDays(9))) });
            ConfigEditResult Saved = Session.Save();
            Assert.That(Saved.Succeeded, Is.True, Saved.Message);
        }

        // NP11: the exact defect (TD-84): a new search given only its campground and dates finds the campsites that allow
        // one person, and only those; D161's blank search (no number of people) given the same finds nothing, as such a file
        // still does
        [Test]
        public void ANewSearch_GivenOnlyItsCampgroundAndDates_FindsTheCampsitesThatAllowOnePerson()
        {
            List<string> Sites = SearchFixture.SiteIds(SearchFixture.Mather, 3);
            Gov.Json(Url(SearchFixture.Mather, MonthA), Capacities(MonthA, new[] { (Sites[0], 1, 1, 5), (Sites[1], 2, 6, 5), (Sites[2], 1, 4, 6) }));
            NewSearchWithCampgroundAndDates("Trip", SearchFixture.Mather);
            string Trip = File.ReadAllText(In("Trip.yaml"));
            Assert.That(Trip, Does.Contain("\ntotalHumans: 1\n"));
            //D161's blank search, as an older Campertron wrote it, given the same
            File.WriteAllText(In("Before.yaml"), Trip.Replace("\ntotalHumans: 1\n", "\ntotalHumans:\n"));

            SearchRunResult Result = RunOf(PlanOf("Trip.yaml", "Before.yaml"));

            Assert.That(Result.Status, Is.EqualTo(SearchRunStatus.Completed));
            SearchResult Found = Result.Searches.Single(S => S.FileName == "Trip.yaml");
            Assert.That(Found.State, Is.EqualTo(SearchState.Complete));
            Assert.That(Found.Openings.Select(O => (O.CampsiteId, O.Night)), Is.EquivalentTo(new[] { (Sites[0], MonthA.AddDays(4)), (Sites[2], MonthA.AddDays(5)) }),
                "the one-person campsite and the one for one to four; never the one for two to six");
            SearchResult Before = Result.Searches.Single(S => S.FileName == "Before.yaml");
            Assert.That(Before.State, Is.EqualTo(SearchState.Complete));
            Assert.That(Before.Openings, Is.Empty, "no number of people matches no campsite (unchanged by D177)");
            Assert.That(File.ReadAllText(In("Trip.yaml")), Is.EqualTo(Trip), "a run writes nothing");
        }

        // NP12: a file's own totalHumans, as the capacity filter reads it (unchanged by D177): missing, empty and below the
        // campsites' minimum match nothing; 0 matches only a campsite whose minimum is 0; a number matches each campsite whose
        // range holds it. Campsites: A for 0 to 4, B for 1 to 4, C for 2 to 6, each open on the 5th. The file is never rewritten
        [TestCase(null, "")]
        [TestCase("totalHumans:", "")]
        [TestCase("totalHumans: -1", "")]
        [TestCase("totalHumans: 0", "A")]
        [TestCase("totalHumans: 1", "AB")]
        [TestCase("totalHumans: 2", "ABC")]
        [TestCase("totalHumans: 5", "C")]
        public void AFilesOwnPeople_FindWhatTheCapacityFilterAlwaysFound(string? PeopleLine, string Expected)
        {
            List<string> Ids = SearchFixture.SiteIds(SearchFixture.Watchman, 3);
            var Named = new Dictionary<char, string> { ['A'] = Ids[0], ['B'] = Ids[1], ['C'] = Ids[2] };
            Gov.Json(Url(SearchFixture.Watchman, MonthA), Capacities(MonthA, new[] { (Ids[0], 0, 4, 5), (Ids[1], 1, 4, 5), (Ids[2], 2, 6, 5) }));
            string Text = "displayName: People\nautoRun: false\ncampgroundID: '" + SearchFixture.Watchman + "'\n" + (PeopleLine == null ? string.Empty : PeopleLine + "\n") +
                "searchBy: StartEndDate\nsearchValue: 0\nsearchValueDates:\n- " + Date(MonthA) + "\n- " + Date(MonthA.AddDays(9)) + "\nshowMonday: true\nshowTuesday: true\nshowWednesday: true\nshowThursday: true\nshowFriday: true\nshowSaturday: true\nshowSunday: true\nconsecutiveDays: 1\n";
            File.WriteAllText(In("People.yaml"), Text);

            SearchResult Search = RunOf(PlanOf("People.yaml")).Searches.Single();

            Assert.That(Search.State, Is.EqualTo(SearchState.Complete));
            Assert.That(Search.Openings.Select(O => O.CampsiteId), Is.EquivalentTo(Expected.Select(C => Named[C])));
            Assert.That(Search.Openings.Select(O => O.Night).Distinct(), Is.EqualTo(Expected.Length == 0 ? Array.Empty<DateTime>() : new[] { MonthA.AddDays(4) }));
            Assert.That(File.ReadAllText(In("People.yaml")), Is.EqualTo(Text), "never rewritten");
            Assert.That(File.Exists(In("People.yaml.bak")), Is.False);
        }
    }
}
