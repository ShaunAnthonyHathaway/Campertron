using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §HS and G10's README part, read as files of the repository: PR #268's completion, with which master is green again; the
    // README, which names the published 0.7.0 as its current release and in its Docker command, calls nothing unreleased or in
    // preparation and keeps what PR F wrote of the web interface; what §HS left owed, the site (G10's site part), which §HT made
    // (V070WebsiteTests); the gates, the plan, the readiness and the release procedure; the labels, the core and the text §HS moved out of it. Read-only; nothing is
    // run, fetched or written.
    public class V070ReadmeTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        private const string Repository = "https://github.com/ShaunAnthonyHathaway/Campertron";

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Context(string Name) => Read("docs", "ai-context", Name);
        private static string Current() => Context("current-state.md");
        private static string Readme() => Read("README.md").Replace("\r\n", "\n");
        private static string Record() => PublicationTests.RecordHS();

        // §HS without the blocks it moved out of the core, which keep the former text as it was
        private static string Written() => Record()[..Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)];

        // a paragraph of §HS from its bold lead to the next bold lead at a line's start
        private static string Paragraph(string Lead)
        {
            int Start = Written().IndexOf("\n" + Lead, StringComparison.Ordinal);
            Assert.That(Start, Is.GreaterThan(0), Lead);
            string From = Written()[(Start + 1)..];
            Match Next = Regex.Match(From, @"\n\*\*[^\n]*\*\*");
            return Next.Success ? From[..Next.Index] : From;
        }

        private static string Part(string Document, string Heading)
        {
            Match Found = Regex.Match(Document + "\n## ", "\n## " + Regex.Escape(Heading) + "\n(.*?)(?=\n## )", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "the section \"" + Heading + "\" exists");
            return Found.Groups[1].Value;
        }

        // (from §IB until §IK the README said under its current release that it described the main branch, being prepared as 0.7.1, as
        // v0.7.0's did from §HL to §HS; §IK's publication-time edits removed the line, and the constant that held it)

        // what a user document must not say of the published version: that it is in preparation, unreleased or another branch's
        private const string InPreparation = @"\b(is |being |still )?(being )?prepared as\b|\bin preparation\b|\bdescribes the main branch\b|\bcomes with (that|the next|a later) (release|version)\b" +
            @"|\b(not yet|isn't yet|hasn't been) (released|published)\b|\bunreleased\b|\bupcoming (release|version)\b|\bnext release\b|\buntil `?v?0\.7\.0`? is (released|published)\b|\bwill (come|arrive|be released|be published)\b";

        [TestCase("This README describes the main branch, which is being prepared as 0.7.0: the desktop app's web interface comes with that release.", true)]
        [TestCase("The desktop app's web interface is not yet released.", true)]
        [TestCase("It comes with the next release.", true)]
        [TestCase("Version 0.7.0 is in preparation.", true)]
        [TestCase("This feature will be released soon.", true)]
        [TestCase("**Current release:** Campertron 0.7.0, the latest release.", false)]
        [TestCase("Your default browser opens the web UI.", false)]
        [TestCase("Open the latest release and download the archive for your computer.", false)]
        public void TheRule_SeesAVersionCalledInPreparation(string Sentence, bool Expected) => Assert.That(Regex.IsMatch(Sentence, InPreparation, Loose), Is.EqualTo(Expected));

        // ---- the README ----

        [Test]
        public void TheReadme_NamesV070_OnlyAsThePublishedRelease_AndCallsNothingUnreleased()
        {
            // (0.7.0 in these two places from §HS until §IK, whose edits name the published 0.7.1, V071ReadmeTests; from §IB until §IK the main branch's line between them)
            Assert.That(Regex.Matches(Readme(), @"[^\n]*0\.7[^\n]*").Select(M => M.Value.Trim()), Is.EqualTo(new[]
            {
                "> **Current release:** [Campertron 0.7.1](" + Repository + "/releases/tag/v0.7.1), the [latest release](" + Repository + "/releases/latest).",
                "ghcr.io/shaunanthonyhathaway/campertronconsole:0.7.1 --web",
            }));
            Assert.That(Regex.Matches(Readme(), @"(?m)^>.*$").Count, Is.EqualTo(1), "the note is one line; from §IB until §IK the main branch's too");
            Assert.That(Readme(), Does.Contain("  --publish 8790:8790 \\\n  ghcr.io/shaunanthonyhathaway/campertronconsole:0.7.1 --web\n```"), "the command publishes the web UI's port only, as before");
            string Root = DocumentationTests.RepositoryRoot();
            foreach (string Document in Directory.EnumerateFiles(Path.Combine(Root, "docs"), "*.md").Concat(Directory.EnumerateFiles(Path.Combine(Root, "examples"), "*.md", SearchOption.AllDirectories)).Append(Path.Combine(Root, "README.md")))
            {
                Assert.That(Regex.Matches(File.ReadAllText(Document), InPreparation, Loose).Select(M => M.Value), Is.Empty, Path.GetRelativePath(Root, Document));
            }
        }

        [Test]
        public void TheReadme_KeepsWhatPrFWrote_OfTheWebInterface_TheConsoles_TheContainerAndUnraid()
        {
            string Web = Part(Readme(), "The web UI");
            Assert.That(Web, Does.Contain("**From the desktop app:** under **Settings** > **System** > **Web interface**, select **Start**, and your default browser opens the web UI.")
                .And.Contain("It listens on this computer only, unless you deliberately choose **Local network** and one address of this computer for that start.")
                .And.Contain("the one-time **setup code**").And.Contain("choose a password of 10 to 128 characters").And.Contain("./CampertronConsole --web\n"));
            Assert.That(Part(Readme(), "Choose an interface"), Does.Contain("<strong>Interactive console</strong>").And.Contain("<strong>Unattended Monitoring</strong>").And.Contain("<strong>Classic console</strong>").And.Contain("<strong>Docker</strong>"));
            Assert.That(Part(Readme(), "Run it with Docker"), Does.Contain("[Beam in a container](docs/docker.md#beam-in-a-container) and Unraid."));
            Assert.That(Read("docs", "docker.md"), Does.Contain("([its listing](https://ca.unraid.net/apps/campertron-0z9097h0yswtsh))"), "the guide the README leads to has the listing");
        }

        // ---- the record ----

        [Test]
        public void RecordHS_FollowsHR_NamesItsApproval_AndRecordsTheEditsExactly()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "hq_v0.7.0.md");
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).Take(3), Is.EqualTo(new[] { "HQ", "HR", "HS" }));
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(Record(), Does.Not.Match("@[A-Z0-9]+@").And.Not.Contain("/home/").And.Not.Match(@"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").And.Not.Match(@"[\w.+-]+@[\w-]+\.[a-z]{2,}"), "no placeholder, home folder, address or e-mail address");
            Assert.That(Paragraph("**The approval** [V]"), Does.Contain("\"Shaun authorizes this focused README closeout by choosing to execute this prompt.\"").And.Contain("\"Do not begin the website update.\""));
            string[] Controls = Regex.Matches(Record(), @"(?m)^\| (RZ\d{2}) \| [^|\n]+ \| [^|\n]+ \|$").Select(M => M.Groups[1].Value).ToArray();
            Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Length).Select(I => $"RZ{I:00}")).And.Length.GreaterThanOrEqualTo(8));
            Assert.That(Context("history/README.md"), Does.Contain("\n| §HS, with the text moved from `../current-state.md` and `../README.md` (the router) on ").And.Contain($"the negative controls RZ01 to RZ{Controls.Length:00} | `validation/hq_v0.7.0.md` |"));
            Assert.That(Paragraph("**C. The edits** [V]"), Does.Contain("(`README.md` alone: 2 lines added and 3 removed; 21,229 bytes,").And.Contain("the version's link the immutable `…/releases/tag/v0.7.0`"));
            Assert.That(Paragraph("**B. The README's audit** [V]"), Does.Contain("What was stale, three places and no other:"));
            Assert.That(Paragraph("**The starting state** [V]"), Does.Contain("release 483757107, Latest, immutable").And.Contain("on `d3a5d872d368756e251253c6e960bdc53133fffb`").And.Contain("`sha256:83a52c568ad840819a3ac30d4a1f6e89dd0d30b3a32af76481f7fa8299274949`"));
        }

        [Test]
        public void PR268sCompletion_IsRecorded_WithMasterGreenAgain_AndCI616StillAFailure()
        {
            Assert.That(Paragraph("**A. PR #268's completion** [V]"), Does.Contain("the head `150c367374dc6c0f0073f904daba87401057608a`").And.Contain("CI #617 (49666133734, `pull_request`, attempt 1,")
                .And.Contain("as `8eff86b3264e4c06447f01b87f270e005a54fc8e` (parents `02491f8` and `150c367`), a merge commit whose tree is the head's exactly (`33af6aa4627196df39964cd90a9bc1457f47424c`)")
                .And.Contain("CI #618 (49668606637, `push`, on `8eff86b`, attempt 1,").And.Contain("`CampertronGUITests` 956 of 956").And.Contain("CI #616 stays a failure at its attempt 1; nothing was dispatched or rerun.")
                .And.Contain("the branch held no commit `master` lacked and was deleted locally and remotely"));
            Assert.That(PublicationTests.RecordHR(), Does.Contain("To the next record (§HS): this pull request's checks, merge, post-merge CI and cleanup."), "what §HR owed");
            Assert.That(Context("technical-debt.md").Split('\n').Single(L => L.StartsWith("| TD-93 |", StringComparison.Ordinal)), Does.Contain("its CI #617 and post-merge CI #618 passed in both jobs at attempt 1 (§HS);"));
        }

        // ---- the current documents ----

        [Test]
        public void TheCurrentState_AuthorizesTheReadmesEditsAlone_AndKeepsTheSitesUpdateItsOwnApproval()
        {
            // (as the current state said it from §HS until §HT, which moved each line it rewrote; V070WebsiteTests reads it since)
            string Now = Current();
            string Position = PublicationTests.MovedHT("Roadmap position: authorized now, not authorized and what is next");
            Assert.That("\n" + PublicationTests.MovedHT("The top: Last verified") + PublicationTests.MovedHT("Repository: `master`"), Does.Match(@"\nLast verified: 2026-12-1[56] UTC \(after the README's edits for the published `v0\.7\.0`, §HS;").And.Contain("and the README's publication-time edits (§HS): documents and tests only."));
            Assert.That(PublicationTests.ChangesSinceV070UntilIJ(), Does.Contain("- **The README names the published `v0.7.0` (G10's README part; no product code):** PR #269; §HS.\n"));
            Assert.That(PublicationTests.MovedHT("§Changes on `master` since `v0.7.0`: the merges, README and site"), Does.Contain("PR #268's merge and its post-merge CI #618, with which `master` is green again, are recorded in §HS; PR #269's merge is owed to the next record.")
                .And.Contain("`site/` still names `v0.6.1`, one release behind since §HQ: its update for `v0.7.0` is owed (G10's site part;"));
            Assert.That(Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's approval, by the instruction of 2026-12-15 UTC, after Microsoft 365 Copilot's review of TD-93's correction): the README's publication-time edits for `v0.7.0` and their records alone (G10's README part, §HS), their pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            Assert.That(Position, Does.Contain("  Not authorized and not begun: the site's update or a deployment (G10's site part), a rerun,").And.Contain("- Next: Microsoft 365 Copilot's review of this report; then the site's update (G10's site part), with its own approval (a site merge publishes it)"));
            Assert.That(PublicationTests.MovedHT("Roadmap position: `v0.7.0`'s gates"), Does.Contain("Of G10 the README's publication-time edits are made (§HS); the site's update is owed."));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            Assert.That(V070PublicationTests.Claims(Now).Concat(V070PublicationTests.Claims(Written())), Is.Empty, "nothing says that the site's update is deployed, or a later version begun");
            Match Baseline = Regex.Match(PublicationTests.MovedHT("Repository: the validation baseline"), @"- The \.NET validation baseline since §HS: ([\d,]+) tests \(([\d,]+) unit, ([\d,]+) GUI, ([\d,]+) web;");
            Assert.That(Baseline.Success, Is.True);
            Assert.That(Context("test-coverage.md"), Does.Contain("counted the same way: " + Baseline.Groups[2].Value + ", " + Baseline.Groups[3].Value + " and " + Baseline.Groups[4].Value + " cases in 242, 52 and 69 classes; 8 new test methods (15 cases)"), "test-coverage's account of §HS");
        }

        [Test]
        public void G10sReadmePart_IsDone_InTheGates_ThePlan_TheReadinessAndTheReleaseProcedure_AndTheSiteWasOwed()
        {
            Assert.That(Context("v0.7.0-candidate-testing.md"), Does.Contain("| **the README's part done**: PR #269, approved by the maintainer's instruction of 2026-12-15 (record §HS); ")
                .And.Contain("Since §HS G10's README part is done, and its site part by PR #270 (§HT), each with its own approval;"));
            Assert.That(Context("v0.7.0-plan.md"), Does.Contain("- **The README** (§HS, PR #269): its publication-time edits (G10's README part):").And.Contain("\n- **The site** (§HT, PR #270): its update (G10's site part)"), "until §HT the plan's Not begun");
            Assert.That(Part(Context("v0.7.0-readiness.md"), "The publication"), Does.Contain("the README's publication-time edits are made (G10's README part, PR #269).\n"));
            // (the parenthesis closed after §HS until §IK, which added v0.7.1's README edits after it)
            Assert.That(Context("release-process.md"), Does.Contain("for `v0.7.0` likewise, the README alone, by PR #269, §HS; for `v0.7.1` likewise").And.Contain("For `v0.7.0` it is PR #270's, after the README's edits, with its own approval (G10, §HT):"));
            // the files agreed: §HS did not change the site (§HT did), and the guides' example is a published version
            Assert.That(WebsiteTests.PageOfV061(), Does.Contain("Current release: <a href=\"" + Repository + "/releases/tag/v0.6.1\">").And.Not.Contain("0.7.0"));
            Assert.That(Read("docs", "docker.md"), Does.Contain("replace `<version>` with a published version, such as `0.6.1`."));
            Assert.That(Paragraph("**Owed** [V]"), Does.Contain("G10's site part, campertron.com's update for `v0.7.0`").And.Contain("the two example versions of D.").And.Contain("To the next record (§HT): this pull request's checks, merge, post-merge CI and cleanup.").And.Contain("TD-79, TD-91, TD-92 and open question #68 stay open."));
        }

        [Test]
        public void TheLabelsAndTheRoutes_NameRecordHS_AndTheCoreKeepsItsHeadroom()
        {
            Assert.That(Context("README.md"), Does.Contain("decisions D211, technical debt TD-101, open questions #69, validation records §IL, §IM and so on"));
            Assert.That(Context("history/README.md"), Does.Contain("§BA to §IK in `validation/`").And.Contain("A new record takes the next free label: §IL, §IM and so on; D211; R9; TD-101; #69; ER-56; business rule §56."));
            Assert.That(Context("task-routing.md"), Does.Contain("§HL (`v0.7.0`'s guides, `ss22`), §HS (its README edits), §IB"), "the route ended at §HS until §IK");
            Assert.That(Context("maintainer-procedures.md"), Does.Contain("with the next free label, §IL or later"));
            int Core = Read("CLAUDE.md").Length + Context("README.md").Length + Current().Length;
            Assert.That(Core, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Match Sizes = Regex.Match(Written(), @"has ([\d,]+) characters, ([\d,]+) before: ([\d,]+) below the tests' cap of 126,000 and ([\d,]+) below the policy's limit of 140,000\.");
            Assert.That(Sizes.Success, Is.True);
            int[] Numbers = Sizes.Groups.Cast<Group>().Skip(1).Select(G => int.Parse(G.Value.Replace(",", ""))).ToArray();
            Assert.That(new[] { Numbers[0] + Numbers[2], Numbers[0] + Numbers[3] }, Is.EqualTo(new[] { 126_000, 140_000 }), "the record's numbers agree");
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(7), "§HS holds six blocks of the current state and one of the router");
            Assert.That(PublicationTests.MovedHS("The router's maintenance: the next labels"), Does.Contain("validation records §HS, §HT and so on (in `history/validation/hq_v0.7.0.md`,"));
        }
    }
}
