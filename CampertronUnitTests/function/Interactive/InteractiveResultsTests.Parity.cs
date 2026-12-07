using System.Globalization;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Interactive;
using CampertronLibrary.function.Interactive.Results;
using CampertronLibrary.function.RecDotOrg.search;
using CampertronParity;

namespace CampertronUnitTests.function.Interactive
{
    // v0.6.0's PR 1 (Parity Sync): the manual search every modern interface is given the same way (ParityRun), through the
    // interactive console's Results. What the shared layer says of the run, the console shows: the summary, the month that
    // was not checked and why, the warning about a campsite the campground data does not have (v0.5.0's PR 5; until now no
    // test of this console showed it), each opening with its night and campsite, and each stay with whether one campsite is
    // open every night. The console lists the openings one by one and says a stay with its opening's details; the desktop
    // GUI's and the web UI's own tests hold their lists to the same layer.
    public partial class InteractiveResultsTests
    {
        private const string BackToTheResults = "Back to the results";

        [Test]
        public void TheSharedScenario_IsShownAsTheSharedLayerSaysIt_TheMonthNotCheckedTheCampsiteOnlyCountedAndEveryStay()
        {
            ParityRun.WriteCampground(Cache);
            File.WriteAllText(Path.Join(Folder, ParityRun.SearchFile), ParityRun.SearchText());
            Answer = ParityRun.Send;
            InteractiveResults.Seams = new InteractiveResultsSeams
            {
                Prepared = Folder_ => true,
                Campgrounds = Folder_ => new List<CampgroundPickerEntry> { new CampgroundPickerEntry(new CampgroundChoice(ParityRun.CampgroundId, ParityRun.CampgroundName, "SOMEWHERE", "CA"), ParityRun.ParkName) },
                Time = Clock,
                Options = new SearchHostOptions { Transport = Send, RetryDelay = TimeSpan.Zero, HeavyTrafficDelay = TimeSpan.Zero },
                PollInterval = TimeSpan.FromMilliseconds(1),
                CountInterval = TimeSpan.Zero,
                WhenAskedToStop = Act => new Undo(() => { })
            };
            Dictionary<string, string> Before = Fingerprint(Folder);
            //the run, then each of the four openings' details in turn
            var Terminal = new MenuTerminal(Script(Start,
                Enumerable.Range(1, 4).SelectMany(Number => new object[] { L(Number.ToString(CultureInfo.InvariantCulture)), P(BackToTheResults) }).ToArray(),
                FromResultToExit));

            Assert.That(Run(Terminal), Is.EqualTo(0), Terminal.AllText);

            int MadeByTheConsole = Requests.Count;
            Assert.That(Requests.Count(R => R.Month == ParityRun.MonthB), Is.EqualTo(SearchHostOptions.MaxAttempts), "the month after the answered one: three requests, then not checked");
            Assert.That(Requests.Count(R => R.Month == ParityRun.MonthA), Is.EqualTo(1));
            ResultsOutcome Layer = ParityRun.Anchor(Folder, Cache);
            Assert.That(Requests, Has.Count.EqualTo(MadeByTheConsole), "the shared layer's own run asks through the scenario's transport, not this console's");
            foreach (string Fact in ParityRun.Facts(Layer))
            {
                Assert.That(Terminal.AllText, Does.Contain(Fact), "what the shared layer says, this console shows");
            }
            //the month that was not checked is never a month without availability, and the warning comes once, as a warning
            Assert.That(Terminal.AllText, Does.Not.Contain("no matching availability"));
            Assert.That(Terminal.Texts.Count(T => T == Layer.IssueLines.Single()), Is.EqualTo(1), "the campsite that was not matched: one warning for the run");
            Assert.That(Terminal.AllText, Does.Not.Contain(ParityRun.Stranger), "counted, never named");
            Assert.That(Fingerprint(Folder), Is.EqualTo(Before), "nothing written to the settings folder: no history, no settings file");
            AssertNothingSentOrLeaked(Terminal);
        }
    }
}
