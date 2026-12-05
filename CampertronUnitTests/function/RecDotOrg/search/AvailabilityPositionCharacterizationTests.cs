using System.Globalization;
using System.Text;
using CampertronLibrary.function.RecDotOrg.api;
using CampertronLibrary.function.RecDotOrg.data;
using CampertronLibrary.function.RecDotOrg.search;

namespace CampertronUnitTests.function.RecDotOrg.search
{
    // v0.5.0's PR 1 (D171): how the nights of a month's answer are read today, written down while the question stays open
    // (open question #13; the audit's SA-04; the v0.5.0 plan's decision point V050-D3 is deferred). The date each status is written
    // under is never read: the statuses are taken in the order they are written, as the last days of the month
    // (Data.DynamicDeserialize, CampsitesDataEntry.CalculateAvailableDates). These tests pin that reading for four shapes of
    // an answer. The shapes are synthetic: nothing here says that recreation.gov sends any of them, and nothing here says
    // which reading is right.
    public class AvailabilityPositionCharacterizationTests : SearchTestBase
    {
        // June 2027: thirty days
        private static readonly DateTime June = new DateTime(2027, 6, 1);
        private static readonly DateTime Clock = new DateTime(2027, 5, 20, 9, 0, 0);

        private static DateTime Day(int Number) => new DateTime(2027, 6, Number);

        // one campsite's month, each status under the date given, in the order given
        private static string MonthOf(string CampsiteId, IEnumerable<(string Key, bool Available)> Statuses)
        {
            var Json = new StringBuilder("{\"campsites\":{\"").Append(CampsiteId).Append("\":{\"availabilities\":{");
            int Count = 0;
            foreach ((string Key, bool Available) in Statuses)
            {
                Json.Append(Count++ > 0 ? "," : string.Empty).Append('"').Append(Key).Append("\":\"").Append(Available ? "Available" : "Reserved").Append('"');
            }
            Json.Append("},\"campsite_id\":\"").Append(CampsiteId).Append("\",\"campsite_type\":\"STANDARD NONELECTRIC\",\"loop\":\"A\",\"max_num_people\":8,\"min_num_people\":1,\"site\":\"")
                .Append(CampsiteId).Append("\"}},\"count\":1}");
            return Json.ToString();
        }

        private static string Key(DateTime Date) => Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "T00:00:00Z";

        private static IEnumerable<(string Key, bool Available)> Days(IEnumerable<int> Numbers, params int[] Open) => Numbers.Select(N => (Key(Day(N)), Open.Contains(N)));

        // the nights the search reads from an answer: parsed and placed as a search does
        private static List<DateTime> NightsRead(string Json)
        {
            bool Heavy = false;
            bool Received = false;
            AvailabilityEntries Month = Data.DynamicDeserialize(Json, ref Heavy, ref Received);
            Assert.That((Heavy, Received, Month.campsites!.Count), Is.EqualTo((false, true, 1)));
            return AvailabilityApi.AvailableDatesBySite(Month, June, DateTime.DaysInMonth(June.Year, June.Month)).Single().AvailableDates;
        }

        [Test]
        public void StatusesUnderTheLastDaysOfTheMonth_AreReadAsThoseDays()
        {
            Assert.That(NightsRead(MonthOf("1", Days(Enumerable.Range(21, 10), 23, 24))), Is.EqualTo(new[] { Day(23), Day(24) }), "the one shape whose dates the reading keeps");
        }

        [Test]
        public void StatusesUnderTheFirstDaysOfTheMonth_AreReadAsItsLastDays()
        {
            Assert.That(NightsRead(MonthOf("1", Days(Enumerable.Range(1, 10), 3, 4))), Is.EqualTo(new[] { Day(23), Day(24) }),
                "ten statuses are the last ten days: written under 3 and 4 June, read as 23 and 24 June");
        }

        [Test]
        public void StatusesWithAGapInTheirDates_AreReadAsOneRunOfLastDays()
        {
            IEnumerable<int> Written = Enumerable.Range(1, 10).Concat(Enumerable.Range(21, 10));
            Assert.That(NightsRead(MonthOf("1", Days(Written, 2, 25))), Is.EqualTo(new[] { Day(12), Day(25) }),
                "twenty statuses are the last twenty days: the one before the gap moves by the gap's ten days, the one after it stays");
        }

        [Test]
        public void StatusesWrittenOutOfOrder_AreReadInTheOrderWritten()
        {
            Assert.That(NightsRead(MonthOf("1", Days(Enumerable.Range(1, 30).Reverse(), 5))), Is.EqualTo(new[] { Day(26) }),
                "a whole month written backwards: 5 June is the 26th status, read as 26 June");
            IEnumerable<int> Swapped = new[] { 2, 1 }.Concat(Enumerable.Range(3, 28));
            Assert.That(NightsRead(MonthOf("1", Days(Swapped, 1))), Is.EqualTo(new[] { Day(2) }), "two days exchanged: each is read as the other");
        }

        [Test]
        public void TheDateAStatusIsWrittenUnder_IsNeverRead()
        {
            var Dated = Days(Enumerable.Range(1, 30), 7, 19).ToList();
            var OtherMonth = Enumerable.Range(1, 30).Select(N => (Key(new DateTime(1999, 12, 1).AddDays(N)), N == 7 || N == 19)).ToList();
            var NoDates = Enumerable.Range(1, 30).Select(N => ("status-" + N.ToString(CultureInfo.InvariantCulture), N == 7 || N == 19)).ToList();
            Assert.That(NightsRead(MonthOf("1", Dated)), Is.EqualTo(new[] { Day(7), Day(19) }));
            Assert.That(NightsRead(MonthOf("1", OtherMonth)), Is.EqualTo(new[] { Day(7), Day(19) }), "dates of another month and year");
            Assert.That(NightsRead(MonthOf("1", NoDates)), Is.EqualTo(new[] { Day(7), Day(19) }), "texts that are no dates");
        }

        // the same reading through a whole manual search: the opening a search reports is the night as read, not as written
        [Test]
        public void ASearch_ReportsTheNightAsRead_NotAsWritten()
        {
            string Site = SearchFixture.SiteIds(SearchFixture.Watchman, 1).Single();
            WriteSearch("Trip.yaml", SearchFixture.Watchman, Day(1), Day(30));
            Gov.Json(Url(SearchFixture.Watchman, June), MonthOf(Site, Days(Enumerable.Range(1, 10), 3, 4)));
            SearchRunPlan Plan = CampsiteSearch.Plan(new SearchRunRequest(ConfigPath, SearchFixture.CachePath, new[] { "Trip.yaml" }), Clock);

            SearchRunResult Result = RunOf(Plan, new SearchHostOptions { Transport = Gov.Send, RetryDelay = TimeSpan.Zero, HeavyTrafficDelay = TimeSpan.Zero, Now = () => Clock });

            SearchResult Trip = Result.Searches.Single();
            Assert.That((Result.Status, Trip.State), Is.EqualTo((SearchRunStatus.Completed, SearchState.Complete)), "nothing marks the month as doubtful");
            Assert.That(Trip.Openings.Select(O => (O.CampsiteId, O.Night)), Is.EqualTo(new[] { (Site, Day(23)), (Site, Day(24)) }), "written under 3 and 4 June");
        }
    }
}
