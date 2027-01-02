using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;
using static CampertronUnitTests.function.Base.DocumentationTests;

namespace CampertronUnitTests.function.Base
{
    // v0.7.2's readiness (§IU), read as files of the repository: the release notes' draft and what it may not claim, the
    // findings with their classes, the candidate plan that authorizes nothing, and the release's own texts and Windows list
    public class V072ReadinessTests
    {
        private static string Context(string Name) => Read("docs", "ai-context", Name).Replace("\r\n", "\n");
        private static string Draft() => Context("v0.7.2-release-notes-draft.md");
        private static string Assessment() => Context("v0.7.2-readiness.md");
        private static string Plan() => Context("v0.7.2-candidate-testing.md");

        private static string Fragment()
        {
            string[] Parts = Draft().Split("<!-- fragment:start -->\n");
            Assert.That(Parts, Has.Length.EqualTo(2));
            return Parts[1].Split("<!-- fragment:end -->\n")[0];
        }

        private static string Part(string Text, string Heading)
        {
            Match Found = Regex.Match(Text, @"(?ms)^## " + Regex.Escape(Heading) + @"\n(.*?)(?=^## |\z)");
            Assert.That(Found.Success, Is.True, Heading);
            return Found.Groups[1].Value;
        }

        private static List<string[]> Rows(string Text, string Prefix) => Regex.Matches(Text, @"(?m)^\| (" + Prefix + @"\d+) \|.*$")
            .Select(M => M.Value.Trim('|', ' ').Split(" | ").Select(C => C.Trim()).ToArray()).ToList();

        [Test]
        public void TheDraft_HasItsSections_AndBeginsWithTheChangedBehavior()
        {
            Assert.That(Draft(), Does.Contain("Authority: current, a **draft**.").And.Contain("not published and not approved for publication"));
            string Notes = Fragment();
            Assert.That(Regex.Matches(Notes, @"(?m)^## .*$").Select(M => M.Value), Is.EqualTo(new[] { "## What's new in 0.7.2", "## Upgrading from 0.7.1", "## How this version was checked", "## Known limitations", "## Questions and problems" }));
            Assert.That(Regex.Matches(Notes, @"(?m)^### .*$").Select(M => M.Value), Is.EqualTo(new[]
            {
                "### The Monitoring goes on when a notification can't be sent", "### OpenClaw", "### A webhook", "### For both", "### Export, Import and Beam", "### Corrections", "### Documentation"
            }));
            Assert.That(Notes, Does.StartWith("## What's new in 0.7.2\n").And.EndWith("\n").And.Not.EndWith("\n\n").And.Not.Contain("\r"));
            Assert.That(Notes, Does.Contain("**This changes what you are used to, for every provider.**"));
        }

        [Test]
        public void TheDraft_SaysTheProgramsOwnNumbersAndNames()
        {
            Assert.That(new[] { 1, 2, 3, 4, 9 }.Select(N => (int)NotificationDelivery.WaitAfter(N).TotalMinutes), Is.EqualTo(new[] { 1, 2, 5, 15, 15 }));
            string Notes = Fragment();
            Assert.That(Notes, Does.Contain("after 1, 2 and 5 minutes, then every 15 minutes").And.Contain("now waits 15 minutes and checks again")
                .And.Contain("`" + OpenClawPublisher.TokenNames.Variable + "`").And.Contain("(package format 3)").And.Contain("Any answer from 200 to 299 counts as delivered."));
            foreach (Match Link in Regex.Matches(Notes, @"blob/master/(docs/[\w.-]+\.md)#([\w-]+)"))
            {
                string Guide = Read(Link.Groups[1].Value.Split('/'));
                IEnumerable<string> Anchors = Regex.Matches(Guide, @"(?m)^#+ (.+?)\r?$").Select(M => Regex.Replace(M.Groups[1].Value.ToLowerInvariant(), @"[^\w\- ]", string.Empty).Replace(' ', '-'));
                Assert.That(Anchors, Does.Contain(Link.Groups[2].Value), Link.Value);
            }
        }

        // what no record supports may not be claimed, and no internal name belongs into the notes
        [Test]
        public void TheDraft_ClaimsNoPersonsTest_NoRealService_AndNamesNothingInternal()
        {
            string Notes = Fragment();
            Assert.That(Notes, Does.Contain("**The automated tests used no real OpenClaw gateway and no real webhook receiver.**").And.Contain("only as local stand-ins").And.Contain("on one computer only"));
            Assert.That(Notes, Does.Not.Match(@"§|\bD\d{1,3}\b|\bTD-\d|\bER-\d|#\d{2,}|/home/|maintainer|candidate|campertron-(gui|console)-"));
            Assert.That(Regex.Matches(Notes, @"(?i)\b(tested|verified|confirmed) (with|against|on) (a )?real\b"), Is.Empty);
        }

        [Test]
        public void EveryFinding_HasItsClass_AndOnlyMinorOnesAreOpen()
        {
            List<string[]> Findings = Rows(Part(Assessment(), "The review"), "ZF");
            Assert.That(Findings.Select(F => F[0]), Is.EqualTo(Enumerable.Range(1, 15).Select(N => "ZF" + N.ToString("00"))));
            foreach (string[] Finding in Findings)
            {
                Assert.That(Finding[2], Is.EqualTo("B").Or.EqualTo("C"), Finding[0]);
                Assert.That(Finding[3], Finding[2] == "B" ? Does.StartWith("corrected (§IU)") : Does.StartWith("corrected (§IU)").Or.StartWith("open, TD-102"), Finding[0]);
            }
            Assert.That(Context("technical-debt.md"), Does.Contain("| TD-102 |").And.Contain("### TD-102"));
        }

        [Test]
        public void TheAssessment_AndThePlan_AuthorizeNothing_AndTheLaterGatesAreOwed()
        {
            Assert.That(Assessment(), Does.Contain("It authorizes nothing.").And.Contain("`v0.7.2` is not released and not tagged."));
            Assert.That(Plan(), Does.Contain("It authorizes nothing. Candidate #288 was made by it and accepted (D215, §IV)"));
            Assert.That(Rows(Plan(), "G").Select(G => G[0]), Is.EqualTo(Enumerable.Range(1, 10).Select(N => "G" + N)));
            // since §IV the gates up to the acceptance are done and the notes written; what publishes is owed
            Assert.That(Rows(Plan(), "G").Take(5).Select(R => R[^1]), Is.All.StartsWith("done: ").And.All.EndsWith("(§IV)"));
            Assert.That(Rows(Plan(), "G")[5][^1], Is.EqualTo("written: D216 (§IV); its merge is the maintainer's"));
            Assert.That(Rows(Plan(), "G").Skip(6).Select(R => R[^1]), Is.EqualTo(new[] { "owed", "owed", "owed", "owed" }));
            Assert.That(Rows(Plan(), "ZW").Select(R => R[^1]).ToArray(), Has.Length.EqualTo(11).And.All.EqualTo("passed (#288, §IV)"));
            foreach (string[] Merged in Rows(Assessment(), "#"))
            {
                Assert.That(Context("current-state.md"), Does.Contain("PR " + Merged[0]), Merged[0]);
            }
        }

        [Test]
        public void TheReleasesOwnTexts_AndTheWindowsJob_NameBothProviders()
        {
            Assert.That(Read(".github", "release-policy", "release-policy.sh"), Does.Contain("notifications by email, ntfy, Pushover, OpenClaw or a webhook, the interactive console and the web UI"));
            Assert.That(Read("CampertronConsole", "Dockerfile"), Does.Contain("by email, ntfy, Pushover, OpenClaw or a webhook"));
            string Job = Read(".github", "workflows", "ci.yml");
            foreach (string Class in new[] { "Base.OpenClawPublishTests", "Base.OpenClawSettingsTests", "Base.WebhookPublishTests", "Base.WebhookSettingsTests", "Forms.OpenClawFormTests", "Forms.WebhookFormTests", "Interactive.InteractiveOpenClawTests",
                "Interactive.InteractiveWebhookTests", "RecDotOrg.monitoring.MonitoringBlockTests", "RecDotOrg.monitoring.NotificationRetryTests", "RecDotOrg.monitoring.OpenClawMonitoringTests", "RecDotOrg.monitoring.WebhookMonitoringTests" })
            {
                Assert.That(Job, Does.Contain("'FullyQualifiedName~CampertronUnitTests.function." + Class + "'"), Class);
                // the job has no isolated data folder on Windows, so a class that reads the installed settings may not run there (CI #686)
                string[] Parts = ("CampertronUnitTests.function." + Class).Split('.');
                Assert.That(Read(Parts[..^1].Append(Parts[^1] + ".cs").ToArray()), Does.Not.Contain("Load.GetConfig("), Class);
            }
            Assert.That(Job, Does.Not.Contain("NotificationDeliveryTests'"), "it reads the installed settings (§IU)");
        }
    }
}
