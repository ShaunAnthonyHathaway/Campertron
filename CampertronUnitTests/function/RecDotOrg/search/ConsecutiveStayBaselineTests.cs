using System.Globalization;
using CampertronLibrary.function.RecDotOrg.search;

namespace CampertronUnitTests.function.RecDotOrg.search
{
    // TD-65's characterization of consecutive nights (consecutiveDays above 1), written and run on master 20d2863 before
    // its correction: what the shared search (CampsiteSearch, the GUI's, the web UI's and the consoles' Results) and the
    // console's and the monitoring's path (GetAvailabilitiesByCampground without a host) find for synthetic months of
    // Watchman's campsites. recreation.gov is never reached: every month comes from FakeGov or RunData.SiteData.
    //
    // Before TD-65 every search of consecutive nights kept only runs of nights at one campsite: a stay whose nights were
    // open only at different campsites was never found (B02, B10). Each case names its expectation by the campsite index
    // and the day of month A or B ("0 A10" is campsite 0, the tenth of month A).
    //
    // Since TD-65's correction (D160) the cases are this abstract class's: ConsecutiveStayAtOneCampsiteTests runs every case
    // with stayAtOneCampsite: true, and each expectation of the characterization holds unchanged (the setting keeps the former
    // search exactly); ConsecutiveStayTests runs the same cases without the key, the default, where the cases marked virtual
    // find what they find across campsites.
    public abstract class ConsecutiveStayBaselineTests : SearchTestBase
    {
        protected List<string> Sites = new();

        [SetUp]
        public void Pick()
        {
            Sites = SearchFixture.SiteIds(SearchFixture.Watchman, 4);
        }

        // the search file of a case: StartEndDate from First to Last, every weekday unless Weekdays says otherwise, with the
        // subclass's lines (Extra) at its end
        protected abstract string Extra { get; }

        protected string File(int Nights, DateTime First, DateTime Last, string Weekdays = "MTWTFSS") =>
            WriteSearch("Stay.yaml", SearchFixture.Watchman, First, Last, Consecutive: Nights, Extra: Extra, Weekdays: Weekdays);

        // the months, each campsite open on the nights listed ("0 A10"); a month in Fail answers HTTP 500
        protected Dictionary<string, string> Answer(IEnumerable<string> Open, DateTime[] Months, IEnumerable<DateTime>? Fail = null, IEnumerable<string>? Repeat = null)
        {
            HashSet<(string, DateTime)> Nights = Open.Select(Parse).ToHashSet();
            var Bodies = new Dictionary<string, string>();
            foreach (DateTime Month in Months)
            {
                string MonthUrl = Url(SearchFixture.Watchman, Month);
                if (Fail != null && Fail.Contains(Month))
                {
                    Gov.Answer(MonthUrl, (Request, Token) => new SearchResponse(500, "{\"error\":\"down\"}"));
                    continue;
                }
                string Body = MonthJson(Month, Sites, (Id, Day) => Nights.Contains((Id, Month.AddDays(Day - 1))), Repeat: Repeat);
                Gov.Json(MonthUrl, Body);
                Bodies[MonthUrl] = Body;
            }
            return Bodies;
        }

        protected (string, DateTime) Parse(string Night)
        {
            string[] Parts = Night.Split(' ');
            DateTime Month = Parts[1][0] == 'A' ? MonthA : MonthB;
            return (Sites[int.Parse(Parts[0], CultureInfo.InvariantCulture)], Month.AddDays(int.Parse(Parts[1].Substring(1), CultureInfo.InvariantCulture) - 1));
        }

        // a night as a case writes it, from an opening
        protected string Name(string CampsiteId, DateTime Night) =>
            Sites.IndexOf(CampsiteId).ToString(CultureInfo.InvariantCulture) + " " + (Night.Month == MonthA.Month && Night.Year == MonthA.Year ? "A" : "B") + Night.Day.ToString(CultureInfo.InvariantCulture);

        private protected List<string> Names(IEnumerable<SearchOpening> Openings) =>
            Openings.Select(O => Name(O.CampsiteId, O.Night)).ToList();

        private protected SearchResult Run(string FileName) => RunOf(PlanOf(FileName)).Searches.Single();

        // the console's and the monitoring's path: its ConsecutiveDate values as cases write them, sorted
        protected List<string> ConsolePath(string FileName, Dictionary<string, string> Months, OutputType Output = OutputType.HtmlFile) =>
            ConsoleStream(FileName, Output, Months)
                .Where(V => V.Kind == ConsoleConfig.OutputKind.ConsecutiveDate)
                .Select(V => Name(V.Metadata!.CampsiteID!, V.Metadata.Date!.Value.Date))
                .OrderBy(N => N, StringComparer.Ordinal).ToList();

        protected static List<string> Sorted(params string[] Names) => Names.OrderBy(N => N, StringComparer.Ordinal).ToList();

        [Test]
        public void B01_OneCampsiteEveryNight_IsFound()
        {
            string F = File(3, MonthA, MonthA.AddMonths(1).AddDays(-1));
            var Months = Answer(new[] { "0 A10", "0 A11", "0 A12" }, new[] { MonthA });

            SearchResult Result = Run(F);

            Assert.That(Names(Result.Openings), Is.EqualTo(new[] { "0 A10", "0 A11", "0 A12" }));
            Assert.That(Result.Sites.Single().Stays, Is.EqualTo(new[] { new SearchStay(MonthA.AddDays(9), 3) }));
            Assert.That(Result.Sites.Single().Stays.Single().CheckoutDate, Is.EqualTo(MonthA.AddDays(12)), "checkout is the morning after the last night");
            Assert.That(ConsolePath(F, Months), Is.EqualTo(Sorted("0 A10", "0 A11", "0 A12")));
        }

        // the defect: every night has an open campsite, but no one campsite has all three
        [Test]
        public virtual void B02_DifferentCampsitesCoverEveryNight()
        {
            string F = File(3, MonthA, MonthA.AddMonths(1).AddDays(-1));
            var Months = Answer(new[] { "0 A10", "1 A11", "2 A12" }, new[] { MonthA });

            SearchResult Result = Run(F);

            Assert.That(Result.Openings, Is.Empty, "before TD-65: never found");
            Assert.That(Result.State, Is.EqualTo(SearchState.Complete));
            Assert.That(ConsolePath(F, Months), Is.Empty);
        }

        [Test]
        public void B03_DifferentCampsitesCoverOnlyPartOfTheStay_IsNotFound()
        {
            string F = File(3, MonthA, MonthA.AddMonths(1).AddDays(-1));
            var Months = Answer(new[] { "0 A10", "1 A11", "3 A13" }, new[] { MonthA });

            SearchResult Result = Run(F);

            Assert.That(Result.Openings, Is.Empty, "the 12th has no campsite: no three nights in a row");
            Assert.That(ConsolePath(F, Months), Is.Empty);
        }

        [Test]
        public void B04_StaysAtTheStartInTheMiddleAndAtTheEndOfTheRange_AreFound()
        {
            string F = File(2, MonthA.AddDays(4), MonthA.AddDays(19));
            var Months = Answer(new[] { "0 A5", "0 A6", "1 A12", "1 A13", "2 A19", "2 A20", "3 A4", "3 A21" }, new[] { MonthA });

            SearchResult Result = Run(F);

            Assert.That(Names(Result.Openings), Is.EqualTo(new[] { "0 A5", "0 A6", "1 A12", "1 A13", "2 A19", "2 A20" }),
                "the first night of the range and the last are nights of a stay; the nights outside it are not");
            Assert.That(ConsolePath(F, Months), Is.EqualTo(Sorted("0 A5", "0 A6", "1 A12", "1 A13", "2 A19", "2 A20")));
        }

        [Test]
        public void B05_ARangeShorterThanTheStay_FindsNothing()
        {
            string F = File(3, MonthA.AddDays(9), MonthA.AddDays(10));
            var Months = Answer(new[] { "0 A10", "0 A11", "0 A12" }, new[] { MonthA });

            SearchResult Result = Run(F);

            Assert.That(Result.Openings, Is.Empty, "the 12th is outside the range: two nights only");
            Assert.That(ConsolePath(F, Months), Is.Empty);
        }

        [Test]
        public void B06_TheRangeExactlyAsLongAsTheStay_FindsIt()
        {
            string F = File(3, MonthA.AddDays(9), MonthA.AddDays(11));
            var Months = Answer(new[] { "0 A9", "0 A10", "0 A11", "0 A12", "0 A13" }, new[] { MonthA });

            SearchResult Result = Run(F);

            Assert.That(Names(Result.Openings), Is.EqualTo(new[] { "0 A10", "0 A11", "0 A12" }), "the last date of the range is the stay's last night");
            Assert.That(Result.Sites.Single().Stays.Single().CheckoutDate, Is.EqualTo(MonthA.AddDays(12)));
            Assert.That(ConsolePath(F, Months), Is.EqualTo(Sorted("0 A10", "0 A11", "0 A12")));
        }

        [Test]
        public void B07_TwoSeparateStays_AreBothFound()
        {
            string F = File(2, MonthA, MonthA.AddMonths(1).AddDays(-1));
            var Months = Answer(new[] { "0 A3", "0 A4", "0 A20", "0 A21", "1 A8" }, new[] { MonthA });

            SearchResult Result = Run(F);

            Assert.That(Names(Result.Openings), Is.EqualTo(new[] { "0 A3", "0 A4", "0 A20", "0 A21" }));
            Assert.That(Result.Sites.Single().Stays, Is.EqualTo(new[] { new SearchStay(MonthA.AddDays(2), 2), new SearchStay(MonthA.AddDays(19), 2) }));
            Assert.That(ConsolePath(F, Months), Is.EqualTo(Sorted("0 A3", "0 A4", "0 A20", "0 A21")));
        }

        // a run longer than the stay holds several overlapping stays: it is kept whole, every night of it
        [Test]
        public void B08_ALongerRun_IsKeptWhole()
        {
            string F = File(2, MonthA, MonthA.AddMonths(1).AddDays(-1));
            var Months = Answer(new[] { "0 A10", "0 A11", "0 A12", "0 A13", "0 A14" }, new[] { MonthA });

            SearchResult Result = Run(F);

            Assert.That(Names(Result.Openings), Is.EqualTo(new[] { "0 A10", "0 A11", "0 A12", "0 A13", "0 A14" }));
            Assert.That(Result.Sites.Single().Stays, Is.EqualTo(new[] { new SearchStay(MonthA.AddDays(9), 5) }));
            Assert.That(ConsolePath(F, Months), Is.EqualTo(Sorted("0 A10", "0 A11", "0 A12", "0 A13", "0 A14")));
        }

        [Test]
        public void B09_AStayAcrossTheMonthBoundary_AtOneCampsite_IsFound()
        {
            int LastA = DateTime.DaysInMonth(MonthA.Year, MonthA.Month);
            string F = File(3, MonthA, MonthB.AddMonths(1).AddDays(-1));
            var Months = Answer(new[] { "0 A" + (LastA - 1), "0 A" + LastA, "0 B1" }, new[] { MonthA, MonthB });

            SearchResult Result = Run(F);

            Assert.That(Names(Result.Openings), Is.EqualTo(new[] { "0 A" + (LastA - 1), "0 A" + LastA, "0 B1" }));
            Assert.That(Result.Sites.Single().Stays, Is.EqualTo(new[] { new SearchStay(MonthA.AddDays(LastA - 2), 3) }));
            Assert.That(ConsolePath(F, Months), Is.EqualTo(Sorted("0 A" + (LastA - 1), "0 A" + LastA, "0 B1")));
        }

        // the defect across the month boundary
        [Test]
        public virtual void B10_DifferentCampsitesAcrossTheMonthBoundary()
        {
            int LastA = DateTime.DaysInMonth(MonthA.Year, MonthA.Month);
            string F = File(3, MonthA, MonthB.AddMonths(1).AddDays(-1));
            var Months = Answer(new[] { "0 A" + LastA, "1 B1", "2 B2" }, new[] { MonthA, MonthB });

            SearchResult Result = Run(F);

            Assert.That(Result.Openings, Is.Empty, "before TD-65: never found");
            Assert.That(ConsolePath(F, Months), Is.Empty);
        }

        // one campsite open every night and others open on single nights of the stay
        [Test]
        public virtual void B11_ACommonCampsiteAndNightlyAlternatives()
        {
            string F = File(3, MonthA, MonthA.AddMonths(1).AddDays(-1));
            var Months = Answer(new[] { "0 A10", "0 A11", "0 A12", "1 A10", "2 A11", "3 A12", "3 A13" }, new[] { MonthA });

            SearchResult Result = Run(F);

            Assert.That(Names(Result.Openings), Is.EqualTo(new[] { "0 A10", "0 A11", "0 A12" }), "before TD-65: the common campsite only");
            Assert.That(ConsolePath(F, Months), Is.EqualTo(Sorted("0 A10", "0 A11", "0 A12")));
        }

        // a campsite listed twice in a month (the same campsite_id under another key)
        [Test]
        public virtual void B12_ACampsiteListedTwice()
        {
            string F = File(2, MonthA, MonthA.AddMonths(1).AddDays(-1));
            var Months = Answer(new[] { "0 A10", "0 A11" }, new[] { MonthA }, Repeat: new[] { Sites[0] });

            SearchResult Result = Run(F);

            Assert.That(Names(Result.Openings), Is.EqualTo(new[] { "0 A10", "0 A11" }), "one opening per campsite and night");
            Assert.That(ConsolePath(F, Months), Is.EqualTo(Sorted("0 A10", "0 A10", "0 A11", "0 A11")), "before TD-65: the console's path repeats them");
        }

        // a month that could not be checked is never a month without availability
        [Test]
        public virtual void B13_AMonthNotChecked_LeavesTheStaysOfTheOtherMonth()
        {
            int LastA = DateTime.DaysInMonth(MonthA.Year, MonthA.Month);
            string F = File(2, MonthA, MonthB.AddMonths(1).AddDays(-1));
            Answer(new[] { "0 A" + (LastA - 1), "0 A" + LastA, "1 A" + LastA }, new[] { MonthA, MonthB }, Fail: new[] { MonthB });

            SearchResult Result = Run(F);

            Assert.That(Result.State, Is.EqualTo(SearchState.Incomplete));
            Assert.That(Result.Months.Single(M => M.Month == MonthB).Checked, Is.False);
            Assert.That(Names(Result.Openings), Is.EqualTo(new[] { "0 A" + (LastA - 1), "0 A" + LastA }));
        }

        [Test]
        public void B14_AWeekdayLeftOut_BreaksTheStay()
        {
            DateTime Middle = MonthA.AddDays(10);
            string Weekdays = new string(new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday }
                .Select(D => D == Middle.DayOfWeek ? '-' : 'x').ToArray());
            string F = File(2, MonthA, MonthA.AddMonths(1).AddDays(-1), Weekdays);
            var Months = Answer(new[] { "0 A10", "0 A11", "0 A12" }, new[] { MonthA });

            SearchResult Result = Run(F);

            Assert.That(Result.Openings, Is.Empty, "the 11th's weekday is not searched: no two nights in a row");
            Assert.That(ConsolePath(F, Months), Is.Empty);
        }

        // consecutiveDays 1: single nights, every campsite
        [Test]
        public void B15_SingleNights_AreUnchanged()
        {
            string F = File(1, MonthA, MonthA.AddMonths(1).AddDays(-1));
            Answer(new[] { "0 A10", "1 A11" }, new[] { MonthA });

            SearchResult Result = Run(F);

            Assert.That(Names(Result.Openings), Is.EqualTo(new[] { "0 A10", "1 A11" }));
        }

        // the monitoring's path (outputTo Email, the notification history read) finds what the manual search finds
        [Test]
        public void B16_TheMonitoringsPath_FindsTheSameStays()
        {
            string F = File(2, MonthA, MonthA.AddMonths(1).AddDays(-1));
            var Months = Answer(new[] { "0 A10", "0 A11", "1 A20", "2 A21" }, new[] { MonthA });

            SearchResult Result = Run(F);

            Assert.That(ConsolePath(F, Months, OutputType.Email), Is.EqualTo(Names(Result.Openings).OrderBy(N => N, StringComparer.Ordinal).ToList()));
        }
    }

    // the characterization's cases with stayAtOneCampsite: true (on master 20d2863 every file stayed at one campsite, without
    // the key): each expectation holds unchanged
    public sealed class ConsecutiveStayAtOneCampsiteTests : ConsecutiveStayBaselineTests
    {
        protected override string Extra => "stayAtOneCampsite: true\n";
    }
}
