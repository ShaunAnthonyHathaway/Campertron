using System.Globalization;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.RecDotOrg.api;
using CampertronLibrary.function.RecDotOrg.search;
using CampertronUnitTests.function.Base;

namespace CampertronUnitTests.function.RecDotOrg.search
{
    // TD-65 (D160): consecutive nights by default, a search file without stayAtOneCampsite (every file written before it).
    // A consecutive stay is a longest run of at least consecutiveDays nights in a row whose every night has at least one of
    // the search's campsites open; it may require changing campsites between nights. The characterization's cases run here
    // again (the class it derives from runs them with stayAtOneCampsite: true, unchanged); those marked virtual there find
    // what they find across campsites. recreation.gov is never reached: every month comes from FakeGov or RunData.SiteData.
    public class ConsecutiveStayTests : ConsecutiveStayBaselineTests
    {
        protected override string Extra => string.Empty;

        private static DateTime Day(DateTime Month, int Day) => Month.AddDays(Day - 1);

        // the openings in the order the typed results keep: by night, each night's campsites by campsite ID
        private static void AssertStayOrder(IReadOnlyList<SearchOpening> Openings) =>
            Assert.That(Openings.Select(O => (O.Night, O.CampsiteId)), Is.EqualTo(Openings
                .OrderBy(O => O.Night).ThenBy(O => O.CampsiteId.Length).ThenBy(O => O.CampsiteId, StringComparer.Ordinal).Select(O => (O.Night, O.CampsiteId))));

        // ---- the characterization's cases, by default ----

        [Test]
        public override void B02_DifferentCampsitesCoverEveryNight()
        {
            string F = File(3, MonthA, MonthA.AddMonths(1).AddDays(-1));
            var Months = Answer(new[] { "0 A10", "1 A11", "2 A12" }, new[] { MonthA });

            SearchResult Result = Run(F);

            Assert.That(Result.StayAtOneCampsite, Is.False, "a file without the key");
            Assert.That(Names(Result.Openings), Is.EqualTo(new[] { "0 A10", "1 A11", "2 A12" }), "TD-65: every night has a campsite, so the stay is found");
            SearchAcrossStay Stay = Result.AcrossStays.Single();
            Assert.That((Stay.FirstNight, Stay.Nights, Stay.CheckoutDate), Is.EqualTo((Day(MonthA, 10), 3, Day(MonthA, 13))));
            Assert.That(Stay.EveryNight, Is.Empty, "no one campsite is open every night");
            Assert.That(Result.State, Is.EqualTo(SearchState.Complete));
            Assert.That(ConsolePath(F, Months), Is.EqualTo(Sorted("0 A10", "1 A11", "2 A12")), "the console's and the monitoring's path finds it too");
        }

        [Test]
        public override void B10_DifferentCampsitesAcrossTheMonthBoundary()
        {
            int LastA = DateTime.DaysInMonth(MonthA.Year, MonthA.Month);
            string F = File(3, MonthA, MonthB.AddMonths(1).AddDays(-1));
            var Months = Answer(new[] { "0 A" + LastA, "1 B1", "2 B2" }, new[] { MonthA, MonthB });

            SearchResult Result = Run(F);

            Assert.That(Names(Result.Openings), Is.EqualTo(new[] { "0 A" + LastA, "1 B1", "2 B2" }));
            SearchAcrossStay Stay = Result.AcrossStays.Single();
            Assert.That((Stay.FirstNight, Stay.Nights, Stay.CheckoutDate), Is.EqualTo((Day(MonthA, LastA), 3, Day(MonthB, 3))), "one stay over the month boundary");
            Assert.That(ConsolePath(F, Months), Is.EqualTo(Sorted("0 A" + LastA, "1 B1", "2 B2")));
        }

        // the run is as long as its nights with a campsite: the 13th makes it four nights, which no one campsite covers
        [Test]
        public override void B11_ACommonCampsiteAndNightlyAlternatives()
        {
            string F = File(3, MonthA, MonthA.AddMonths(1).AddDays(-1));
            var Months = Answer(new[] { "0 A10", "0 A11", "0 A12", "1 A10", "2 A11", "3 A12", "3 A13" }, new[] { MonthA });

            SearchResult Result = Run(F);

            Assert.That(Names(Result.Openings), Is.EquivalentTo(new[] { "0 A10", "1 A10", "0 A11", "2 A11", "0 A12", "3 A12", "3 A13" }), "every campsite of every night of the stay");
            AssertStayOrder(Result.Openings);
            SearchAcrossStay Stay = Result.AcrossStays.Single();
            Assert.That((Stay.FirstNight, Stay.Nights), Is.EqualTo((Day(MonthA, 10), 4)));
            Assert.That(Stay.EveryNight, Is.Empty);
            Assert.That(ConsolePath(F, Months), Is.EqualTo(Sorted("0 A10", "1 A10", "0 A11", "2 A11", "0 A12", "3 A12", "3 A13")));
        }

        // one opening per campsite and night, also on the console's path (the one-campsite path keeps its former repeats)
        [Test]
        public override void B12_ACampsiteListedTwice()
        {
            string F = File(2, MonthA, MonthA.AddMonths(1).AddDays(-1));
            var Months = Answer(new[] { "0 A10", "0 A11" }, new[] { MonthA }, Repeat: new[] { Sites[0] });

            SearchResult Result = Run(F);

            Assert.That(Names(Result.Openings), Is.EqualTo(new[] { "0 A10", "0 A11" }));
            Assert.That(Result.AcrossStays.Single().EveryNight.Single().CampsiteId, Is.EqualTo(Sites[0]));
            Assert.That(ConsolePath(F, Months), Is.EqualTo(Sorted("0 A10", "0 A11")), "never twice");
            Assert.That(ConsolePath(F, Months, OutputType.Email), Is.EqualTo(Sorted("0 A10", "0 A11")));
        }

        // a month that could not be checked is never a month without availability, and its nights are never a stay's
        [Test]
        public override void B13_AMonthNotChecked_LeavesTheStaysOfTheOtherMonth()
        {
            int LastA = DateTime.DaysInMonth(MonthA.Year, MonthA.Month);
            string F = File(2, MonthA, MonthB.AddMonths(1).AddDays(-1));
            Answer(new[] { "0 A" + (LastA - 1), "0 A" + LastA, "1 A" + LastA }, new[] { MonthA, MonthB }, Fail: new[] { MonthB });

            SearchResult Result = Run(F);

            Assert.That(Result.State, Is.EqualTo(SearchState.Incomplete));
            Assert.That(Result.Months.Single(M => M.Month == MonthB).Checked, Is.False);
            Assert.That(Names(Result.Openings), Is.EquivalentTo(new[] { "0 A" + (LastA - 1), "0 A" + LastA, "1 A" + LastA }));
            Assert.That(Result.AcrossStays.Single().Nights, Is.EqualTo(2), "the month not checked adds no night");
            var Shown = new ResultSearchViewModel(Result, false);
            Assert.That(Shown.MonthsText, Does.EndWith(" " + StayWording.NightsNotChecked), "the nights not checked are said");
            Assert.That(Shown.Kind, Is.EqualTo(ResultKind.Incomplete));
        }

        // ---- where in the stay the campsite changes ----

        [TestCase("1 A10", "0 A11", "0 A12", "0 A13", TestName = "C01_AChangeAfterTheFirstNight_IsFound")]
        [TestCase("0 A10", "0 A11", "1 A12", "1 A13", TestName = "C01_AChangeInTheMiddle_IsFound")]
        [TestCase("0 A10", "0 A11", "0 A12", "2 A13", TestName = "C01_AChangeBeforeTheLastNight_IsFound")]
        [TestCase("0 A10", "1 A11", "2 A12", "3 A13", TestName = "C01_AChangeEveryNight_IsFound")]
        public void C01_WhereverTheCampsiteChanges_TheStayIsFound(string N1, string N2, string N3, string N4)
        {
            string F = File(4, MonthA, MonthA.AddMonths(1).AddDays(-1));
            var Months = Answer(new[] { N1, N2, N3, N4 }, new[] { MonthA });

            SearchResult Result = Run(F);

            Assert.That(Names(Result.Openings), Is.EqualTo(new[] { N1, N2, N3, N4 }));
            Assert.That(Result.AcrossStays.Single().Nights, Is.EqualTo(4));
            Assert.That(Result.AcrossStays.Single().EveryNight, Is.Empty);
            Assert.That(ConsolePath(F, Months), Is.EqualTo(Sorted(N1, N2, N3, N4)));
        }

        // every window of two nights qualifies: they are one longest stay, never a stay per window
        [Test]
        public void C02_OverlappingWindows_AreOneStay()
        {
            string F = File(2, MonthA, MonthA.AddMonths(1).AddDays(-1));
            Answer(new[] { "0 A10", "1 A11", "0 A12", "1 A13", "0 A14" }, new[] { MonthA });

            SearchResult Result = Run(F);

            Assert.That(Result.AcrossStays.Select(S => (S.FirstNight, S.Nights)), Is.EqualTo(new[] { (Day(MonthA, 10), 5) }));
            Assert.That(Result.AcrossStays.Single().Openings.Count, Is.EqualTo(5));
        }

        // a night without a campsite ends a stay; a run shorter than consecutiveDays is none
        [Test]
        public void C03_ANightWithoutACampsite_SplitsTheStays()
        {
            string F = File(2, MonthA, MonthA.AddMonths(1).AddDays(-1));
            var Months = Answer(new[] { "0 A10", "1 A11", "2 A13", "3 A14", "0 A20" }, new[] { MonthA });

            SearchResult Result = Run(F);

            Assert.That(Result.AcrossStays.Select(S => (S.FirstNight, S.Nights)), Is.EqualTo(new[] { (Day(MonthA, 10), 2), (Day(MonthA, 13), 2) }));
            Assert.That(Names(Result.Openings), Is.EqualTo(new[] { "0 A10", "1 A11", "2 A13", "3 A14" }), "the 20th alone is no stay");
            Assert.That(ConsolePath(F, Months), Is.EqualTo(Sorted("0 A10", "1 A11", "2 A13", "3 A14")));
            Assert.That(ConsolePath(F, Months, OutputType.Email), Is.EqualTo(Sorted("0 A10", "1 A11", "2 A13", "3 A14")));
        }

        [Test]
        public void C04_NoQualifyingConsecutiveStay_IsSaidSo()
        {
            string F = File(3, MonthA, MonthA.AddMonths(1).AddDays(-1));
            var Months = Answer(new[] { "0 A10", "1 A11", "1 A20" }, new[] { MonthA });

            SearchResult Result = Run(F);

            Assert.That(Result.Openings, Is.Empty);
            Assert.That(Result.AcrossStays, Is.Empty);
            var Shown = new ResultSearchViewModel(Result, false);
            Assert.That(Shown.Kind, Is.EqualTo(ResultKind.NoAvailability));
            Assert.That(Shown.EmptyText, Is.EqualTo(StayWording.NoStay));
            Assert.That(Shown.Rows, Is.Empty);
            Assert.That(ConsolePath(F, Months), Is.Empty);
        }

        // one campsite open every night of the stay: said, by its name, beside the other campsites of each night
        [Test]
        public void C05_ACampsiteOpenEveryNight_IsNamed()
        {
            string F = File(3, MonthA, MonthA.AddMonths(1).AddDays(-1));
            Answer(new[] { "0 A10", "0 A11", "0 A12", "1 A10", "2 A11" }, new[] { MonthA });

            SearchResult Result = Run(F);

            SearchAcrossStay Stay = Result.AcrossStays.Single();
            Assert.That(Stay.Nights, Is.EqualTo(3));
            Assert.That(Stay.EveryNight.Select(O => O.CampsiteId), Is.EqualTo(new[] { Sites[0] }));
            var Row = (ResultAcrossStayRow)new ResultSearchViewModel(Result, false).Rows[0];
            Assert.That(Row.OneCampsiteOpen, Is.True);
            Assert.That(Row.EveryNightText, Is.EqualTo("Open every night of this stay: " + ResultText.Campsite(Stay.EveryNight[0].CampsiteName, Sites[0]) + "."));
        }

        // the filters choose each night's campsites before any stay is made
        [Test]
        public void C06_AFilterThatLeavesANightWithoutACampsite_BreaksTheStay()
        {
            string F = File(3, MonthA, MonthA.AddMonths(1).AddDays(-1));
            Answer(new[] { "0 A10", "1 A11", "2 A12" }, new[] { MonthA });
            string Middle = Run(F).Openings.Single(O => O.CampsiteId == Sites[1]).CampsiteName!;

            WriteSearch("Stay.yaml", SearchFixture.Watchman, MonthA, MonthA.AddMonths(1).AddDays(-1), Consecutive: 3, Extra: "filterMatching: Exact\nexcludeSites:\n- '" + Middle + "'\n");
            Assert.That(Run("Stay.yaml").Openings, Is.Empty, "the 11th's only campsite is left out");

            Gov = new FakeGov();
            Answer(new[] { "0 A10", "1 A11", "3 A11", "2 A12" }, new[] { MonthA });
            SearchResult Other = Run("Stay.yaml");
            Assert.That(Names(Other.Openings), Is.EqualTo(new[] { "0 A10", "3 A11", "2 A12" }), "another campsite on the 11th keeps the stay, without the one left out");
        }

        // ---- the monitoring's history (Camp.History) ----

        private void Mark(params string[] Nights)
        {
            foreach (string Night in Nights)
            {
                (string Id, DateTime Date) = Parse(Night);
                Directory.CreateDirectory(Path.Join(ConfigPath, "Camp.History", Date.Year.ToString(CultureInfo.InvariantCulture),
                    Date.Month.ToString(CultureInfo.InvariantCulture), Date.Day.ToString(CultureInfo.InvariantCulture), Id));
            }
        }

        // a stay is dropped only when every opening of it has a marker; one new opening shows it whole (TD-61's rule)
        [Test]
        public void C07_TheMonitoring_ShowsAStayWhole_UntilEveryOpeningOfItWasNotified()
        {
            string F = File(3, MonthA, MonthA.AddMonths(1).AddDays(-1));
            var Months = Answer(new[] { "0 A10", "1 A11", "2 A12", "3 A12" }, new[] { MonthA });

            Mark("0 A10", "1 A11", "2 A12");
            Assert.That(ConsolePath(F, Months, OutputType.Email), Is.EqualTo(Sorted("0 A10", "1 A11", "2 A12", "3 A12")), "a new campsite on one night shows the stay whole");

            Mark("3 A12");
            Assert.That(ConsolePath(F, Months, OutputType.Email), Is.Empty, "every opening notified: nothing new");
            Assert.That(ConsolePath(F, Months, OutputType.Ntfy), Is.Empty);
            Assert.That(ConsolePath(F, Months, OutputType.HtmlFile), Is.EqualTo(Sorted("0 A10", "1 A11", "2 A12", "3 A12")), "a manual search never reads the history");
            Assert.That(Run(F).Openings.Count, Is.EqualTo(4), "nor the shared search");
        }

        [Test]
        public void C08_TheMonitoring_DropsOnlyTheStayAlreadyNotified()
        {
            string F = File(2, MonthA, MonthA.AddMonths(1).AddDays(-1));
            var Months = Answer(new[] { "0 A3", "1 A4", "2 A20", "3 A21" }, new[] { MonthA });
            Mark("0 A3", "1 A4");

            Assert.That(ConsolePath(F, Months, OutputType.Email), Is.EqualTo(Sorted("2 A20", "3 A21")));
        }

        // ---- what each place shows ----

        private ConsoleConfig.ConsoleConfigItem Item(string F, Dictionary<string, string> Months, OutputType Output) =>
            new ConsoleConfig.ConsoleConfigItem { Name = "Stay", Values = ConsoleStream(F, Output, Months) };

        [Test]
        public void C09_ThePageTheEmailNtfyAndTheConsole_ShowTheStayAndThatItMayRequireChangingCampsites()
        {
            string F = File(3, MonthA, MonthA.AddMonths(1).AddDays(-1));
            var Months = Answer(new[] { "0 A10", "1 A11", "2 A12" }, new[] { MonthA });
            CultureInfo Culture = CultureInfo.CurrentCulture;
            string Arrive = ResultsHtml.DateText(Day(MonthA, 10), Culture), Leave = ResultsHtml.DateText(Day(MonthA, 13), Culture);

            // the words themselves, not only the shared wording's: a stay across campsites is never said to be at one campsite
            const string Note = "Each stay shown has at least 3 consecutive nights with a campsite open every night. May require changing campsites between nights.";
            const string OneCampsiteNote = "consecutive available dates at one campsite";
            string Page = ResultsHtml.Render(new[] { Item(F, Months, OutputType.HtmlFile) }, Culture);
            Assert.That(Page, Does.Contain(System.Net.WebUtility.HtmlEncode(StayWording.ResultsNote(3, false, Culture))));
            Assert.That(Page, Does.Contain(System.Net.WebUtility.HtmlEncode(Note)).And.Not.Contain(OneCampsiteNote));
            Assert.That(Page, Does.Contain(">" + Arrive + "</time>, leave <time"), "the stay's dates");
            Assert.That(Page, Does.Contain("3 nights"));
            Assert.That(Page, Does.Contain(System.Net.WebUtility.HtmlEncode(StayWording.NoneEveryNight)));
            foreach (string Id in Sites.Take(3))
            {
                Assert.That(Page, Does.Contain(ResultsHtml.BookingUrlPrefix + Id), "each night's campsite with its booking link");
            }

            ConsoleConfig.ConsoleConfigItem Mail = Item(F, Months, OutputType.Email);
            ResultsEmail.Content Email = ResultsEmail.Compose(Mail, ResultsHtml.Render(new[] { Mail }, Culture), Culture, MonthA);
            Assert.That(Email.FullResultsInBody, Is.True);
            Assert.That(Email.Html, Does.Contain(System.Net.WebUtility.HtmlEncode(StayWording.NoneEveryNight)));
            Assert.That(Email.Text, Does.Contain("Arrive " + Arrive + ", leave " + Leave + " · 3 nights"));
            Assert.That(Email.Text, Does.Contain(StayWording.ResultsNote(3, false, Culture)));
            Assert.That(Email.Text, Does.Contain(Note).And.Not.Contain(OneCampsiteNote));
            Assert.That(Email.Html, Does.Contain(System.Net.WebUtility.HtmlEncode(Note)).And.Not.Contain(OneCampsiteNote));
            foreach (string Id in Sites.Take(3))
            {
                Assert.That(Email.Text, Does.Contain(ResultsHtml.BookingUrlPrefix + Id));
            }

            NtfyMessage Ntfy = NtfyMessages.Build(Item(F, Months, OutputType.Ntfy))!;
            Assert.That(Ntfy.Body, Does.Contain(StayWording.NightsRule(3, false, CultureInfo.InvariantCulture)));
            Assert.That(Ntfy.Body, Does.Contain("at least 3 consecutive nights; may require changing campsites between nights").And.Not.Contain("one campsite for every night"));
            Assert.That(Ntfy.Openings, Is.EqualTo(3));

            string Console_ = ConsoleResultsTests.Text(ConsoleResults.Render(new[] { Item(F, Months, OutputType.Console) }, Culture, int.MaxValue, true));
            Assert.That(Console_, Does.Contain("Consecutive stay: Arrive " + ConsoleResults.DateText(Day(MonthA, 10), Culture) + ", leave " + ConsoleResults.DateText(Day(MonthA, 13), Culture) + " · 3 nights"));
            Assert.That(Console_, Does.Contain(string.Join(" | ", StayWording.NightsFacts(3, false, Culture))));
            Assert.That(Console_, Does.Contain("may require changing campsites between nights").And.Not.Contain("one campsite for every night"));
            Assert.That(Console_, Does.Contain(StayWording.NoneEveryNight));
        }

        // the Results tab's, the results page's and the console's rows: the stay, then each night with its campsites
        [Test]
        public void C10_TheTypedRows_AreByStay_EachNightWithItsCampsites_AndAPageRepeatsTheStay()
        {
            string F = File(2, MonthA, MonthA.AddMonths(1).AddDays(-1));
            Answer(new[] { "0 A10", "1 A10", "1 A11", "2 A20", "3 A21" }, new[] { MonthA });

            var Shown = new ResultSearchViewModel(Run(F), false);

            Assert.That(Shown.AcrossCampsites, Is.True);
            Assert.That(Shown.Stays, Is.EqualTo(2));
            Assert.That(Shown.CountsText, Is.EqualTo("2 consecutive stays of at least 2 nights (5 openings at 4 campsites). " + StayWording.MayChange));
            Assert.That(Shown.Rows.Select(R => R.GetType().Name), Is.EqualTo(new[]
            {
                "ResultAcrossStayRow", "ResultDateRow", "ResultOpeningRow", "ResultOpeningRow", "ResultDateRow", "ResultOpeningRow",
                "ResultAcrossStayRow", "ResultDateRow", "ResultOpeningRow", "ResultDateRow", "ResultOpeningRow"
            }));
            var First = (ResultAcrossStayRow)Shown.Rows[0];
            Assert.That(First.Text, Is.EqualTo("Arrive " + ResultText.Night(Day(MonthA, 10)) + ", leave " + ResultText.Night(Day(MonthA, 12)) + " · 2 nights"));
            Assert.That(First.OneCampsiteOpen, Is.True, "campsite 1 is open both nights");
            Assert.That(First.EveryNightText, Does.StartWith("Open every night of this stay: "));
            Assert.That(((ResultAcrossStayRow)Shown.Rows[6]).OneCampsiteOpen, Is.False);
            Assert.That(((ResultAcrossStayRow)Shown.Rows[6]).EveryNightText, Is.EqualTo(StayWording.NoneEveryNight));
            Assert.That(First.HasCampsite, Is.False, "a stay's heading is no campsite");
            Assert.That(First.AccessibleName, Is.EqualTo("Consecutive stay: " + First.Text + ". " + First.EveryNightText));
            var Opening = (ResultOpeningRow)Shown.Rows[2];
            Assert.That(Opening.Stay, Is.SameAs(First));
            Assert.That(Opening.AccessibleName, Does.StartWith("In the stay arriving " + ResultText.Night(Day(MonthA, 10)) + " (2 nights), " + ResultText.Night(Day(MonthA, 10)) + ": "));
            Assert.That(Opening.BookingUrl, Is.EqualTo(CampsiteSearch.BookingUrl(Opening.CampsiteId!)), "each opening's own booking link");

            ResultsListing Whole = ResultsListing.Of(Shown, 1);
            Assert.That(Whole.Total, Is.EqualTo(5), "a page counts openings");
            Assert.That(Whole.Groups.Select(G => (G.StartsStay, G.Stay != null)), Is.EqualTo(new[] { (true, true), (false, true), (true, true), (false, true) }));
            ResultsListing Second = ResultsListing.Of(Shown, 2, Size: 2);
            Assert.That(Second.Groups[0].StartsStay, Is.True, "a page that starts inside a stay shows the stay again");
            Assert.That(Second.Groups[0].Stay, Is.SameAs(First));
        }

        // ---- bounds ----

        // every campsite open every night: the stay keeps one opening per campsite and night, nothing combined
        [Test]
        public void C11_EveryCampsiteEveryNight_KeepsOneOpeningPerCampsiteAndNight()
        {
            List<string> All = SearchFixture.SiteIds(SearchFixture.Watchman);
            int Days = DateTime.DaysInMonth(MonthA.Year, MonthA.Month);
            string F = File(2, MonthA, MonthA.AddMonths(1).AddDays(-1));
            string Body = MonthJson(MonthA, All, (Id, D) => true);
            Gov.Json(Url(SearchFixture.Watchman, MonthA), Body);

            SearchResult Result = Run(F);

            Assert.That(Result.Openings.Count, Is.EqualTo(All.Count * Days), "never more than the campsites times the nights");
            Assert.That(Result.AcrossStays.Single().Nights, Is.EqualTo(Days));
            Assert.That(Result.AcrossStays.Single().EveryNight.Count, Is.EqualTo(All.Count));
            Assert.That(ConsoleStream(F, OutputType.HtmlFile, new Dictionary<string, string> { [Url(SearchFixture.Watchman, MonthA)] = Body })
                .Count(V => V.Kind == ConsoleConfig.OutputKind.ConsecutiveDate), Is.EqualTo(All.Count * Days));
        }

        // the order of a stay's openings in the console's and the monitoring's output (the page, the email and ntfy render
        // it): night by night, each night's campsites by campsite ID (shorter first, then ordinal), the typed results' own
        // order, whatever order the month's answer lists them in, the same on every run
        [Test]
        public void C15_AStaysOpenings_AreNightByNight_EachNightByCampsiteId_InTheConsoleAndTheTypedResults()
        {
            List<string> All = SearchFixture.SiteIds(SearchFixture.Watchman);
            string F = File(2, MonthA.AddDays(9), MonthA.AddDays(11));
            var Answered = new List<string>(All);
            Answered.Reverse();
            string Body = MonthJson(MonthA, Answered, (Id, D) => D >= 10 && D <= 12);
            Gov.Json(Url(SearchFixture.Watchman, MonthA), Body);
            List<string> ById = All.OrderBy(Id => Id.Length).ThenBy(Id => Id, StringComparer.Ordinal).ToList();
            // each opening by its campsite ID and night (Name knows the first four campsites only)
            static string Key(string Id, DateTime Night) => Id + " " + Night.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            List<string> Expected = Enumerable.Range(10, 3).SelectMany(Day => ById.Select(Id => Key(Id, MonthA.AddDays(Day - 1)))).ToList();

            SearchResult Result = Run(F);
            List<string> Console() => ConsoleStream(F, OutputType.HtmlFile, new Dictionary<string, string> { [Url(SearchFixture.Watchman, MonthA)] = Body })
                .Where(V => V.Kind == ConsoleConfig.OutputKind.ConsecutiveDate)
                .Select(V => Key(V.Metadata!.CampsiteID!, V.Metadata.Date!.Value.Date)).ToList();

            Assert.That(ById.Count, Is.GreaterThan(2), "several campsites each night");
            Assert.That(Result.AcrossStays.Single().Openings.Select(O => Key(O.CampsiteId, O.Night.Date)), Is.EqualTo(Expected), "the typed stay");
            Assert.That(Console(), Is.EqualTo(Expected), "the console's and the monitoring's output");
            Assert.That(Console(), Is.EqualTo(Expected), "the same on a second run");
        }

        // the openings, counting each read of one: a stay's work stays proportional to the openings, never to the stays times
        // the openings (no itinerary is ever combined)
        private sealed class Counted : IReadOnlyList<SearchOpening>
        {
            private readonly List<SearchOpening> Items;
            internal int Reads;
            internal Counted(List<SearchOpening> Items) => this.Items = Items;
            public SearchOpening this[int Index] { get { Reads++; return Items[Index]; } }
            public int Count => Items.Count;
            public IEnumerator<SearchOpening> GetEnumerator()
            {
                foreach (SearchOpening Item in Items)
                {
                    Reads++;
                    yield return Item;
                }
            }
            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        }

        [TestCase(2, TestName = "C14_ManyShortStays_ReadEachOpeningAFixedNumberOfTimes")]
        [TestCase(400, TestName = "C14_OneLongStay_ReadsEachOpeningAFixedNumberOfTimes")]
        public void C14_TheStays_ReadEachOpeningAFixedNumberOfTimes(int Run)
        {
            // 60 campsites on 360 nights: runs of Run nights, a night without a campsite after each
            DateTime First = new DateTime(2027, 1, 1);
            var Nights = Enumerable.Range(0, 360).Where(n => n % (Run + 1) != Run).Select(n => First.AddDays(n)).ToList();
            var All = Nights.SelectMany(N => Enumerable.Range(0, 60).Select(s => At((100000 + s).ToString(CultureInfo.InvariantCulture), N))).ToList();
            var Openings = new Counted(All);

            IReadOnlyList<SearchAcrossStay> Stays = SearchStays.Across(Openings);

            Assert.That(Stays.Count, Is.EqualTo(Run == 2 ? 120 : 1));
            Assert.That(Stays.Sum(S => S.Openings.Count), Is.EqualTo(All.Count), "every opening once, in its stay");
            Assert.That(Stays.All(S => S.EveryNight.Count == 60), Is.True);
            Assert.That(Openings.Reads, Is.LessThanOrEqualTo(3 * All.Count), "each opening read a fixed number of times");
        }

        // ---- the date math, pure: a month's, a year's end and a leap day ----

        private static SearchOpening At(string Id, DateTime Night) =>
            new SearchOpening(Id, "S" + Id, null, null, Array.Empty<string>(), Night, null, null, null, null, CampsiteSearch.BookingUrl(Id));

        [TestCase(2027, 12, 30, 3, TestName = "C12_TheYearsEnd_IsOneStay")]
        [TestCase(2028, 2, 27, 4, TestName = "C12_ALeapDay_IsOneStay")]
        [TestCase(2027, 2, 27, 3, TestName = "C12_TheEndOfFebruary_IsOneStay")]
        [TestCase(2027, 4, 29, 4, TestName = "C12_AThirtyDayMonthsEnd_IsOneStay")]
        public void C12_TheDateMath_ContinuesOverEveryBoundary(int Year, int Month, int Day_, int Nights)
        {
            DateTime First = new DateTime(Year, Month, Day_);
            var Openings = Enumerable.Range(0, Nights).Select(i => At((101 + i % 2).ToString(CultureInfo.InvariantCulture), First.AddDays(i))).ToList();

            Assert.That(Openings.Select(O => O.Night).ToList().GetConsecutiveDays(Nights).Single(), Is.EqualTo(Openings.Select(O => O.Night)));
            SearchAcrossStay Stay = SearchStays.Across(Openings).Single();
            Assert.That((Stay.FirstNight, Stay.Nights, Stay.CheckoutDate), Is.EqualTo((First, Nights, First.AddDays(Nights))));
            Assert.That(Stay.EveryNight, Is.Empty);
            Assert.That(SearchStays.Runs(Openings.Select(O => O.Night).Reverse()), Is.EqualTo(new[] { new SearchStay(First, Nights) }), "in any order");
        }

        [Test]
        public void C13_TheStaysOfOpenings_SplitAtAMissingNight_AndNameTheCampsitesOfEveryNight()
        {
            DateTime D = new DateTime(2027, 12, 31);
            var Openings = new[] { At("7", D), At("12", D), At("7", D.AddDays(1)), At("7", D.AddDays(3)), At("8", D.AddDays(4)) };

            IReadOnlyList<SearchAcrossStay> Stays = SearchStays.Across(Openings);

            Assert.That(Stays.Select(S => (S.FirstNight, S.Nights)), Is.EqualTo(new[] { (D, 2), (D.AddDays(3), 2) }));
            Assert.That(Stays[0].EveryNight.Select(O => O.CampsiteId), Is.EqualTo(new[] { "7" }));
            Assert.That(Stays[0].Openings.Count, Is.EqualTo(3));
            Assert.That(Stays[1].EveryNight, Is.Empty);
        }
    }
}
