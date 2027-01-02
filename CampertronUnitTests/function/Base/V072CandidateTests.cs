using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using static CampertronUnitTests.function.Base.DocumentationTests;

namespace CampertronUnitTests.function.Base
{
    // v0.7.2's candidate #288 and its curated notes (§IV, D215, D216), read as files of the repository: the fragment is the
    // draft's text with one point added, the maintainer's report stands as they gave it, and no later gate comes with either
    public class V072CandidateTests
    {
        private const string FragmentHash = "0f73357e5023eedcbda83fb2ab0c2d9ea1c8b6f99f8ecc1e6e7e0b487e6e171b";
        private const string Report = "The release candidate passed its automated checks, and the project maintainer reported that it looks good after their own testing and approved it.";
        private const string Words = "\"looks good approved\"";

        private static string Context(string Name) => Read("docs", "ai-context", Name).Replace("\r\n", "\n");
        private static byte[] Bytes() => File.ReadAllBytes(Path.Join(RepositoryRoot(), ".github", "release-notes", "v0.7.2.md"));
        private static string Notes() => Encoding.UTF8.GetString(Bytes());

        // §IV without its controls' table, which names the defects, and without the blocks it moved
        private static string Written()
        {
            string Whole = PublicationTests.RecordIV();
            int Controls = Whole.IndexOf("**The negative controls** [V]", StringComparison.Ordinal), Validation = Whole.IndexOf("**The validation** [V]", StringComparison.Ordinal), Moved = Whole.IndexOf("**The text moved out of the core**", StringComparison.Ordinal);
            Assert.That(new[] { Controls, Validation, Moved }, Is.Ordered.Ascending.And.All.GreaterThan(0));
            return Whole[..Controls] + Whole[Validation..Moved];
        }

        private static string Decision(string Id)
        {
            string Log = Context("history/decision-log-d181.md");
            Match Found = Regex.Match(Log, @"(?ms)^### " + Id + @"\n(.*?)(?=^### |\z)");
            Assert.That(Found.Success, Is.True, Id);
            return Found.Groups[1].Value;
        }

        [Test]
        public void TheFragment_IsTheDraftsText_WithTheMaintainersReportAlone()
        {
            string Draft = Context("v0.7.2-release-notes-draft.md").Split("<!-- fragment:start -->\n")[1].Split("<!-- fragment:end -->\n")[0];
            const string Heading = "## How this version was checked\n";
            Assert.That(Regex.Matches(Draft, Regex.Escape(Heading)), Has.Count.EqualTo(1));
            Assert.That(Notes(), Is.EqualTo(Draft.Replace(Heading, Heading + "- " + Report + "\n")));
            Assert.That(Notes(), Does.StartWith("## What's new in 0.7.2\n").And.EndWith("\n").And.Not.EndWith("\n\n").And.Not.Contain("\r"));
        }

        [Test]
        public void TheFragmentsBytes_AreTheOnesTheRecordsName()
        {
            Assert.That(Convert.ToHexString(SHA256.HashData(Bytes())).ToLowerInvariant(), Is.EqualTo(FragmentHash), "a change before the tag is its own pull request, with its record");
            foreach (string Place in new[] { Written(), Decision("D216"), Context("v0.7.2-readiness.md") })
            {
                Assert.That(Place, Does.Contain(Bytes().Length.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " bytes, SHA-256 `" + FragmentHash + "`").And.Contain(Report));
            }
        }

        [Test]
        public void TheNotes_SayTheReportOnce_AndNoScenarioOfIt()
        {
            Assert.That(Regex.Matches(Notes(), "maintainer|candidate"), Has.Count.EqualTo(2), "the one point's");
            Assert.That(Notes(), Does.Contain("**The automated tests used no real OpenClaw gateway and no real webhook receiver.**"));
            Assert.That(Notes(), Does.Not.Match(@"§|\bD\d{1,3}\b|\bTD-\d|\bER-\d|#\d{2,}|/home/|campertron-(gui|console)-"));
            Assert.That(Regex.Matches(Notes(), @"(?i)\b(tested|verified|confirmed) (with|against|on) (a )?real\b"), Is.Empty);
        }

        [Test]
        public void TheMaintainersReport_StandsAsTheyGaveIt_NotItemized()
        {
            foreach (string Place in new[] { Written(), Decision("D215"), Context("v0.7.2-readiness.md"), Context("current-state.md") })
            {
                Assert.That(Place, Does.Contain(Words).And.Contain("not itemized"));
            }
            foreach (string Place in new[] { Written(), Decision("D215") })
            {
                Assert.That(Place, Does.Contain("No record says that a real OpenClaw gateway, a real webhook receiver,").Or.Contain("no record says that a real OpenClaw gateway, a real webhook receiver,"));
            }
        }

        [Test]
        public void Candidate288_ItsRunAndChecks_AreRecorded()
        {
            string Text = Written();
            foreach (string Fact in new[] { "CI #687 (53314420640) at attempt 1", "Post-merge CI #688 (53317454691, attempt 1) was a success", "Release run #288 (53322484224)", "`0.0.0-dryrun.288+692da0c7da07d3070ac885c1855508dfa839e412`", "nothing rerun" })
            {
                Assert.That(Text, Does.Contain(Fact), Fact);
            }
            string[] Rows = Regex.Matches(Text, @"(?m)^\| (ZW\d\d) \|.*\| passed \|$").Select(M => M.Groups[1].Value).ToArray();
            Assert.That(Rows, Is.EqualTo(Enumerable.Range(1, 11).Select(N => "ZW" + N.ToString("00"))));
        }

        [Test]
        public void TheTwoDecisions_AreIndexed_AndAuthorizeNoLaterGate()
        {
            Assert.That(Context("decisions.md"), Does.Contain("[D215](history/decision-log-d181.md#d215) |").And.Contain("[D216](history/decision-log-d181.md#d216) |"));
            Assert.That(Decision("D215"), Does.Contain("A release step only: it publishes nothing.").And.Contain("**Not authorized and not done:** the pre-tag dry run (G7), a dispatch, a rerun, another candidate, the tag, a release, a publication,"));
            Assert.That(Decision("D216"), Does.Contain("A release step only: it publishes nothing.").And.Contain("ER-25's seventh recorded exception").And.Contain("the tag's push stays the separate approval to publish"));
            Assert.That(Context("v0.7.2-candidate-testing.md"), Does.Contain("G7 to G10 are not approved."));
        }

        [Test]
        public void RecordIV_HoldsNoPlaceholderOrPrivateValue_AndItsControlsAreIndexed()
        {
            string Whole = PublicationTests.RecordIV();
            Assert.That(Whole, Does.Not.Match(@"TODO|TBD|XXX|@[A-Z0-9]+@|\(to fill\)|pending|to come|/home/|[\w.]+@[\w-]+\.[a-z]{2,}|\b\d{1,3}(\.\d{1,3}){3}\b"));
            Assert.That(Regex.Matches(Whole, @"(?m)^\| ZR\d\d \|"), Has.Count.EqualTo(8));
            Assert.That(Context("history/README.md"), Does.Contain("the negative controls ZR01 to ZR08 | `validation/in_v0.7.2.md` |"));
        }
    }
}
