using System.Globalization;
using System.Text;
using CampertronLibrary.function.RecDotOrg.monitoring;
using CampertronLibrary.function.RecDotOrg.search;

namespace CampertronUnitTests.function.RecDotOrg.search
{
    // v0.5.0's PR 1 (D171): the clock a run's searches read, as a seam (SearchHostOptions.Now for a manual run, RunningData.Now
    // inside it), and what the searches do with it at a day's, a month's and a year's end and on a leap day. The seam
    // changes no read: production reads the local system clock at the same places as before. With a fixed clock a run no
    // longer depends on the day the tests run; with a clock that moves while a month is fetched, the tests show what a run
    // that crosses midnight does today, because it reads the clock again for every month and every night (the audit's
    // SA-07). The tests pin that behavior; "tonight" (TD-07, the plan's V050-D4, deferred) and the time zone stay as they are.
    public class SearchClockTests : SearchTestBase
    {
        private static string Site => SearchFixture.SiteIds(SearchFixture.Watchman, 1).Single();

        private static DateTime Month(int Year, int Number) => new DateTime(Year, Number, 1);

        // every night of the month open at the one campsite
        private void Open(params DateTime[] Months)
        {
            foreach (DateTime Each in Months)
            {
                Gov.Json(Url(SearchFixture.Watchman, Each), MonthJson(Each, new[] { Site }, (Id, Day) => true));
            }
        }

        private SearchRunPlan PlanAt(DateTime Now, params string[] Files) => CampsiteSearch.Plan(new SearchRunRequest(ConfigPath, SearchFixture.CachePath, Files), Now);

        private SearchHostOptions At(Func<DateTime> Now) => new SearchHostOptions { Transport = Gov.Send, RetryDelay = TimeSpan.Zero, HeavyTrafficDelay = TimeSpan.Zero, Now = Now };

        // one search from First to Last, planned and run with the clock at Now: the nights it reports and the months it asked for
        private (List<DateTime> Nights, List<string> Asked, SearchResult Result) Search(DateTime Now, DateTime First, DateTime Last)
        {
            Gov.Requests.Clear();
            WriteSearch("Trip.yaml", SearchFixture.Watchman, First, Last);
            SearchRunResult Run = RunOf(PlanAt(Now, "Trip.yaml"), At(() => Now));
            return (Run.Searches.Single().Openings.Select(O => O.Night).ToList(), Gov.Requests.Select(R => R.Url).ToList(), Run.Searches.Single());
        }

        private static List<DateTime> Days(DateTime First, int Count) => Enumerable.Range(0, Count).Select(I => First.AddDays(I)).ToList();

        // ---- the seam's defaults ----

        [Test]
        public void EveryDefault_IsTheLocalSystemClock()
        {
            foreach (Func<DateTime> Default in new[] { new SearchHostOptions().Now, new RunningData().Now, new MonitoringOptions().SearchNow })
            {
                DateTime Before = DateTime.Now;
                DateTime Read = Default();
                DateTime After = DateTime.Now;
                Assert.That(Read.Kind, Is.EqualTo(DateTimeKind.Local), "local time, not UTC");
                Assert.That(Read, Is.InRange(Before, After), "the system clock, read when asked");
            }
            DateTime First = new MonitoringOptions().SearchNow();
            Thread.Sleep(20);
            Assert.That(new MonitoringOptions().SearchNow(), Is.GreaterThan(First), "nothing keeps a time: every read is the clock's");
        }

        // ---- a day's end ----

        // A night counts while its midnight is not behind the clock (the comparison of a date with the clock, TD-07): one
        // second before midnight the coming night is found, at midnight exactly it still is, and from the next instant it
        // is "tonight" and never found
        [Test]
        public void ANightIsFound_UntilTheClockPassesItsMidnight()
        {
            Open(Month(2027, 6));
            DateTime First = new DateTime(2027, 6, 14);
            DateTime Last = new DateTime(2027, 6, 16);

            Assert.That(Search(new DateTime(2027, 6, 14, 23, 59, 59), First, Last).Nights, Is.EqualTo(new[] { new DateTime(2027, 6, 15), new DateTime(2027, 6, 16) }), "the 14th has begun");
            Assert.That(Search(new DateTime(2027, 6, 15, 0, 0, 0), First, Last).Nights, Is.EqualTo(new[] { new DateTime(2027, 6, 15), new DateTime(2027, 6, 16) }), "at midnight exactly the 15th still counts");
            Assert.That(Search(new DateTime(2027, 6, 15, 0, 0, 0).AddTicks(1), First, Last).Nights, Is.EqualTo(new[] { new DateTime(2027, 6, 16) }), "one tick later it is tonight");
            Assert.That(Search(new DateTime(2027, 6, 15, 23, 59, 59), First, Last).Nights, Is.EqualTo(new[] { new DateTime(2027, 6, 16) }));
        }

        // ---- a month's end ----

        [Test]
        public void AtAMonthsEnd_TheMonthsAskedForFollowTheClock()
        {
            Open(Month(2027, 1), Month(2027, 2));
            DateTime First = new DateTime(2027, 1, 30);
            DateTime Last = new DateTime(2027, 2, 2);

            var Before = Search(new DateTime(2027, 1, 31, 23, 59, 59), First, Last);
            Assert.That(Before.Asked, Is.EqualTo(new[] { Url(SearchFixture.Watchman, Month(2027, 1)), Url(SearchFixture.Watchman, Month(2027, 2)) }), "January still holds a date of the search");
            Assert.That(Before.Nights, Is.EqualTo(new[] { new DateTime(2027, 2, 1), new DateTime(2027, 2, 2) }), "of which none is ahead any more");

            var After = Search(new DateTime(2027, 2, 1, 0, 0, 1), First, Last);
            Assert.That(After.Asked, Is.EqualTo(new[] { Url(SearchFixture.Watchman, Month(2027, 2)) }), "January is behind the clock: not asked for");
            Assert.That(After.Nights, Is.EqualTo(new[] { new DateTime(2027, 2, 2) }));
        }

        // the months are counted from the clock's day: from the 31st, "one month on" is the last day of a shorter month
        [Test]
        public void FromTheLastDayOfALongMonth_EveryFollowingMonthIsAskedForOnce()
        {
            Open(Month(2027, 1), Month(2027, 2), Month(2027, 3), Month(2027, 4));
            var Found = Search(new DateTime(2027, 1, 31, 12, 0, 0), new DateTime(2027, 1, 31), new DateTime(2027, 4, 1));

            Assert.That(Found.Asked, Is.EqualTo(new[] { 1, 2, 3, 4 }.Select(M => Url(SearchFixture.Watchman, Month(2027, M)))), "January to April, none twice and none left out");
            Assert.That(Found.Nights, Is.EqualTo(Days(new DateTime(2027, 2, 1), 60)), "1 February to 1 April");
            Assert.That(Found.Result.Months.Select(M => (M.Month, M.Checked)), Is.EqualTo(new[] { 1, 2, 3, 4 }.Select(M => (Month(2027, M), true))));
        }

        // ---- a year's end ----

        [Test]
        public void AtAYearsEnd_TheSearchGoesOnIntoTheNextYear()
        {
            Open(Month(2027, 12), Month(2028, 1));
            DateTime First = new DateTime(2027, 12, 31);
            DateTime Last = new DateTime(2028, 1, 2);

            var Before = Search(new DateTime(2027, 12, 31, 23, 59, 59), First, Last);
            Assert.That(Before.Asked, Is.EqualTo(new[] { Url(SearchFixture.Watchman, Month(2027, 12)), Url(SearchFixture.Watchman, Month(2028, 1)) }));
            Assert.That(Before.Nights, Is.EqualTo(new[] { new DateTime(2028, 1, 1), new DateTime(2028, 1, 2) }));

            var After = Search(new DateTime(2028, 1, 1, 0, 0, 1), First, Last);
            Assert.That(After.Asked, Is.EqualTo(new[] { Url(SearchFixture.Watchman, Month(2028, 1)) }));
            Assert.That(After.Nights, Is.EqualTo(new[] { new DateTime(2028, 1, 2) }));
        }

        // ---- a leap day ----

        [Test]
        public void ALeapDay_IsANightOfItsMonth_AndAClockOnItCountsItsMonthsFromThe29th()
        {
            Open(Month(2028, 2), Month(2028, 3), Month(2029, 2));
            var Around = Search(new DateTime(2028, 2, 27, 18, 0, 0), new DateTime(2028, 2, 27), new DateTime(2028, 3, 1));
            Assert.That(Around.Nights, Is.EqualTo(new[] { new DateTime(2028, 2, 28), new DateTime(2028, 2, 29), new DateTime(2028, 3, 1) }), "29 February 2028 is found");

            var OnIt = Search(new DateTime(2028, 2, 29, 9, 0, 0), new DateTime(2028, 2, 29), new DateTime(2028, 3, 2));
            Assert.That(OnIt.Asked, Is.EqualTo(new[] { Url(SearchFixture.Watchman, Month(2028, 2)), Url(SearchFixture.Watchman, Month(2028, 3)) }));
            Assert.That(OnIt.Nights, Is.EqualTo(new[] { new DateTime(2028, 3, 1), new DateTime(2028, 3, 2) }), "the leap day itself has begun");

            var AYearOn = Search(new DateTime(2028, 2, 29, 9, 0, 0), new DateTime(2029, 2, 27), new DateTime(2029, 2, 28));
            Assert.That(AYearOn.Asked, Is.EqualTo(new[] { Url(SearchFixture.Watchman, Month(2029, 2)) }), "twelve months from a leap day: February of a year without one");
            Assert.That(AYearOn.Nights, Is.EqualTo(new[] { new DateTime(2029, 2, 27), new DateTime(2029, 2, 28) }));
        }

        // ---- a fixed clock decides the run, whatever the system clock says ----

        [Test]
        public void WithAFixedClock_ARunDoesNotDependOnTheDayItRuns()
        {
            Open(Month(2031, 8));
            var Far = Search(new DateTime(2031, 8, 9, 7, 0, 0), new DateTime(2031, 8, 8), new DateTime(2031, 8, 12));
            Assert.That(Far.Nights, Is.EqualTo(Days(new DateTime(2031, 8, 10), 3)), "years from the system clock, in both directions: only the run's clock counts");
            Assert.That(Far.Result.State, Is.EqualTo(SearchState.Complete));

            Open(Month(2019, 3));
            var Past = Search(new DateTime(2019, 3, 3, 7, 0, 0), new DateTime(2019, 3, 1), new DateTime(2019, 3, 5));
            Assert.That(Past.Nights, Is.EqualTo(new[] { new DateTime(2019, 3, 4), new DateTime(2019, 3, 5) }));
        }

        // ---- a run that crosses midnight ----

        // The run reads the clock again for every night it judges. When midnight passes while the month is fetched, the
        // night that was the coming night at the run's start is "tonight" by the time it is judged, and is not found; the
        // same run with the clock standing at its start finds it
        [Test]
        public void ARunThatCrossesMidnight_JudgesEachNightByTheClockAtThatMoment()
        {
            DateTime Start = new DateTime(2027, 6, 14, 23, 59, 58);
            DateTime AfterMidnight = new DateTime(2027, 6, 15, 0, 0, 5);
            DateTime First = new DateTime(2027, 6, 14);
            DateTime Last = new DateTime(2027, 6, 16);
            Open(Month(2027, 6));
            Assert.That(Search(Start, First, Last).Nights, Is.EqualTo(new[] { new DateTime(2027, 6, 15), new DateTime(2027, 6, 16) }), "the clock standing at the run's start");

            DateTime Moving = Start;
            string June = MonthJson(Month(2027, 6), new[] { Site }, (Id, Day) => true);
            Gov.Answer(Url(SearchFixture.Watchman, Month(2027, 6)), (Request, Token) =>
            {
                //the request takes until after midnight
                Moving = AfterMidnight;
                return new SearchResponse(200, June);
            });
            WriteSearch("Trip.yaml", SearchFixture.Watchman, First, Last);
            SearchRunResult Crossing = RunOf(PlanAt(Start, "Trip.yaml"), At(() => Moving));

            Assert.That(Crossing.Searches.Single().Openings.Select(O => O.Night), Is.EqualTo(new[] { new DateTime(2027, 6, 16) }), "the 15th became tonight while the month was fetched");
            Assert.That((Crossing.Status, Crossing.Searches.Single().State), Is.EqualTo((SearchRunStatus.Completed, SearchState.Complete)), "and nothing says so");
        }

        // The run also reads the clock again for every month it asks for, counting "this month, the next, the one after"
        // from that moment. When a month's end passes while the first month is fetched, the count moves on by one: the month
        // that was next is never asked for. A manual run planned its months at its start, so it reports that month as not
        // checked (never as a month without openings) and ends as completed with problems
        [Test]
        public void AManualRunThatCrossesAMonthsEnd_SkipsTheNextMonth_AndReportsItAsNotChecked()
        {
            DateTime Start = new DateTime(2027, 1, 31, 23, 59, 58);
            DateTime AfterMidnight = new DateTime(2027, 2, 1, 0, 0, 5);
            DateTime First = new DateTime(2027, 1, 31);
            DateTime Last = new DateTime(2027, 3, 2);
            Open(Month(2027, 1), Month(2027, 2), Month(2027, 3));
            var Standing = Search(Start, First, Last);
            Assert.That(Standing.Asked, Is.EqualTo(new[] { 1, 2, 3 }.Select(M => Url(SearchFixture.Watchman, Month(2027, M)))), "the clock standing at the run's start: three months");
            Assert.That(Standing.Nights, Is.EqualTo(Days(new DateTime(2027, 2, 1), 30)), "1 February to 2 March");

            Gov.Requests.Clear();
            DateTime Moving = Start;
            string January = MonthJson(Month(2027, 1), new[] { Site }, (Id, Day) => true);
            Gov.Answer(Url(SearchFixture.Watchman, Month(2027, 1)), (Request, Token) =>
            {
                Moving = AfterMidnight;
                return new SearchResponse(200, January);
            });
            SearchRunResult Crossing = RunOf(PlanAt(Start, "Trip.yaml"), At(() => Moving));

            SearchResult Trip = Crossing.Searches.Single();
            Assert.That(Gov.Requests.Select(R => R.Url), Is.EqualTo(new[] { Url(SearchFixture.Watchman, Month(2027, 1)), Url(SearchFixture.Watchman, Month(2027, 3)) }), "February is never asked for");
            Assert.That(Trip.Months.Select(M => (M.Month, M.Checked)), Is.EqualTo(new[] { (Month(2027, 1), true), (Month(2027, 2), false), (Month(2027, 3), true) }));
            Assert.That(Trip.Openings.Select(O => O.Night), Is.EqualTo(new[] { new DateTime(2027, 3, 1), new DateTime(2027, 3, 2) }), "none of February's twenty-eight nights");
            Assert.That((Crossing.Status, Trip.State), Is.EqualTo((SearchRunStatus.CompletedWithProblems, SearchState.Incomplete)), "said: the search is incomplete");
            Assert.That((Trip.RequestsPlanned, Trip.RequestsCompleted), Is.EqualTo((3, 2)));
        }
    }
}
