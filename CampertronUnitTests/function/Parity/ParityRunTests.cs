using CampertronLibrary.function.Forms;
using CampertronLibrary.function.RecDotOrg.search;
using CampertronParity;

namespace CampertronUnitTests.function.Parity
{
    // v0.6.0's PR 1 (Parity Sync): the cross-interface run's facts, checked against the shared layer once. ParityRun's
    // answers through the search service and the Results layer must mean what ParityRun writes out: which campsite is open
    // on which night, which stay needs a change of campsite, which month was not checked after the bounded requests, and
    // that one campsite of the answers is only counted. The interactive console, the desktop GUI and the web UI then each
    // show every sentence of this same layer (ParityRun.Sentences; their own tests), so the three say the same.
    public class ParityRunTests
    {
        private string Root = string.Empty;
        private string Config => Path.Join(Root, "config");
        private string Cache => Path.Join(Root, "cache");

        [SetUp]
        public void Folders()
        {
            Root = Path.Join(Path.GetTempPath(), "CampertronParityRun-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Config);
            ParityRun.WriteCampground(Cache);
            File.WriteAllText(Path.Join(Config, ParityRun.SearchFile), ParityRun.SearchText());
        }

        [TearDown]
        public void Remove()
        {
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, true);
            }
        }

        [Test]
        public void TheSharedLayer_SaysTheScenariosFacts_TheOpenNightsTheStaysTheMonthNotCheckedAndTheCampsiteOnlyCounted()
        {
            ResultsOutcome Outcome = ParityRun.Anchor(Config, Cache);

            Assert.That(Outcome.Result.Status, Is.EqualTo(SearchRunStatus.CompletedWithProblems), "a month was not checked");
            Assert.That(Outcome.Result.RequestsPlanned, Is.EqualTo(2), "the answered month and the month after it");
            ResultSearchViewModel Search = Outcome.Searches.Single();
            SearchResult Result = Outcome.Result.Searches.Single();

            //the open nights, each at its campsite, and nothing else
            Assert.That(Result.Openings.Select(O => (O.CampsiteId, O.Night)).OrderBy(O => O.Night).ThenBy(O => O.CampsiteId),
                Is.EqualTo(ParityRun.Open.Select(O => (O.Site, ParityRun.NightA(O.Day))).OrderBy(O => O.Item2).ThenBy(O => O.Site)));
            Assert.That(Outcome.Openings, Is.EqualTo(4));

            //two stays of two nights across campsites: one needs a change of campsite, one has a campsite open every night
            Assert.That(Search.AcrossCampsites, Is.True);
            List<ResultAcrossStayRow> Stays = Search.Rows.OfType<ResultAcrossStayRow>().ToList();
            Assert.That(Stays.Select(S => (S.Nights, S.OneCampsiteOpen)), Is.EqualTo(new[] { (2, false), (2, true) }));
            Assert.That(Stays[0].EveryNightText, Does.Contain("changing campsites"));
            Assert.That(Stays[1].EveryNightText, Does.Contain("Cedar"));
            Assert.That(Search.Rows.OfType<ResultOpeningRow>().Select(O => O.CampsiteId), Is.EqualTo(new[] { ParityRun.Alder, ParityRun.Birch, ParityRun.Cedar, ParityRun.Cedar }));

            //the month after the answered one: asked for as often as the bounds allow, then said as not checked, never as empty
            SearchMonthResult[] Months = Result.Months.OrderBy(M => M.Month).ToArray();
            Assert.That(Months.Select(M => (M.Month, M.Checked)), Is.EqualTo(new[] { (ParityRun.MonthA, true), (ParityRun.MonthB, false) }));
            Assert.That(Months[1].Reason, Is.EqualTo(SearchIssueCode.HttpStatus));
            Assert.That(Search.Kind, Is.EqualTo(ResultKind.Incomplete));
            Assert.That(Search.MonthsText, Does.Contain("Not checked: " + ResultText.Month(ParityRun.MonthB)).And.Contain("Months checked: " + ResultText.Month(ParityRun.MonthA)));
            Assert.That(Search.IssueLines.Single(), Does.Contain("this month was not checked").And.Contain("3 requests"));
            Assert.That(Outcome.Summary, Does.Contain("some searches or months were not checked"));

            //the campsite the campground data does not have: counted for its campground, one warning, never shown
            Assert.That(Outcome.Result.UnmatchedCampsites.Select(U => (U.CampgroundId, U.Campsites)), Is.EqualTo(new[] { (ParityRun.CampgroundId, 1) }));
            Assert.That(Outcome.IssueLines.Single(), Does.StartWith("Warning: 1 campsite in recreation.gov's answers for " + ParityRun.CampgroundName));
            List<string> Sentences = ParityRun.Sentences(Outcome);
            Assert.That(string.Join("\n", Sentences), Does.Not.Contain(ParityRun.Stranger), "its ID is in no sentence");
            Assert.That(Sentences, Does.Contain(Outcome.Summary).And.Contain(Outcome.IssueLines.Single()).And.Contain(Search.MonthsText).And.Contain(Search.IssueLines.Single())
                .And.Contain(Stays[0].EveryNightText).And.Contain(Stays[1].EveryNightText).And.Contain("Site Alder").And.Contain("Site Birch").And.Contain("Site Cedar"));
        }

        // the facts without a layout: every sentence but the rows that only group, and every opening's own night
        [Test]
        public void TheFacts_AreTheSentencesWithoutTheGroupingRows_WithEveryOpeningsNight()
        {
            ResultsOutcome Outcome = ParityRun.Anchor(Config, Cache);
            List<string> Sentences = ParityRun.Sentences(Outcome), Facts = ParityRun.Facts(Outcome);

            List<string> Grouping = Outcome.Searches.Single().Rows.OfType<ResultDateRow>().Select(Row => Row.Text).ToList();
            Assert.That(Grouping, Has.Count.EqualTo(4));
            Assert.That(Sentences.Except(Facts), Is.EquivalentTo(Grouping), "only the grouping rows are left out");
            Assert.That(Facts.Except(Sentences), Is.EquivalentTo(ParityRun.Open.Select(O => ResultText.Night(ParityRun.NightA(O.Day)))), "each open night is said by itself");
        }

        // the scenario writes nothing but what it was given: no history, no lock, no settings file, nothing in the settings folder
        [Test]
        public void TheScenariosRun_LeavesTheSettingsFolderAsItWas()
        {
            ParityRun.Anchor(Config, Cache);
            Assert.That(Directory.GetFileSystemEntries(Config).Select(Path.GetFileName), Is.EqualTo(new[] { ParityRun.SearchFile }));
        }
    }
}
