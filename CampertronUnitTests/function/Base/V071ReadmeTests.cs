using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §IK and G10's README part for v0.7.1, read as files of the repository: PR #286's completion and §IJ's owed evidence; the
    // README, which names the published 0.7.1 as its current release and in its Docker command, calls nothing unreleased or in
    // preparation, says of Pushover's real service only what the automated tests did (the published notes' words, D210) and keeps the
    // providers, their settings, the interfaces and the container; no person's test of the real service or on macOS claimed; the unrelated
    // local work named by its branch and commits alone; what §IK left owed, the site (G10's site part) and three sentences of the guides;
    // the gates, the plan, the readiness and the release procedure; the labels, the core and the text §IK moved out of it. Read-only;
    // nothing is run, fetched or written.
    public class V071ReadmeTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        private const string Repository = "https://github.com/ShaunAnthonyHathaway/Campertron";

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Context(string Name) => Read("docs", "ai-context", Name);
        private static string Current() => Context("current-state.md");
        private static string Readme() => Read("README.md").Replace("\r\n", "\n");
        private static string Record() => PublicationTests.RecordIK();

        // §IK without the blocks it moved out of the core, which keep the former text as it was
        private static string Written() => Record()[..Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)];

        // a paragraph of §IK from its bold lead to the next bold lead at a line's start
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

        private static List<string[]> Rows(string Text, string FirstCell) =>
            Regex.Matches(Text, @"^\| *(" + FirstCell + @") *\|([^\n]*)\|[ \t]*$", RegexOptions.Multiline)
                .Select(M => new[] { M.Groups[1].Value.Trim() }.Concat(M.Groups[2].Value.Split('|').Select(C => C.Trim())).ToArray()).ToList();

        // what a user document must not say of the published version: that it is in preparation, unreleased or another branch's
        private const string InPreparation = @"\b(is |being |still )?(being )?prepared as\b|\bin preparation\b|\bdescribes the main branch\b|\bcomes? with (that|the next|a later) (release|version)\b" +
            @"|\b(not yet|isn't yet|hasn't been) (released|published)\b|\bunreleased\b|\bupcoming (release|version)\b|\bnext release\b|\buntil `?v?0\.7\.1`? is (released|published)\b|\bwill (come|arrive|be released|be published)\b";

        [TestCase("This README describes the main branch, which is being prepared as 0.7.1: Pushover, and choosing several notification providers at once, come with that release.", true)]
        [TestCase("Pushover is not yet released.", true)]
        [TestCase("Several providers at once come with the next release.", true)]
        [TestCase("Version 0.7.1 is in preparation.", true)]
        [TestCase("Until 0.7.1 is released, use email or ntfy.", true)]
        [TestCase("**Current release:** Campertron 0.7.1, the latest release.", false)]
        [TestCase("Some notification settings can be read only by Campertron 0.7.1 or newer.", false)]
        [TestCase("The automated tests didn't use the real Pushover service.", false)]
        public void TheRule_SeesAVersionCalledInPreparation(string Sentence, bool Expected) => Assert.That(Regex.IsMatch(Sentence, InPreparation, Loose), Is.EqualTo(Expected));

        // ---- the README ----

        [Test]
        public void TheReadme_NamesV071_OnlyAsThePublishedRelease_AndCallsNothingUnreleased()
        {
            Assert.That(Regex.Matches(Readme(), @"[^\n]*0\.7[^\n]*").Select(M => M.Value.Trim()), Is.EqualTo(new[]
            {
                "> **Current release:** [Campertron 0.7.1](" + Repository + "/releases/tag/v0.7.1), the [latest release](" + Repository + "/releases/latest).",
                "ghcr.io/shaunanthonyhathaway/campertronconsole:0.7.1 --web",
            }));
            Assert.That(Regex.Matches(Readme(), @"(?m)^>.*$").Count, Is.EqualTo(1), "the note is one line again, as from §HS to §IB");
            Assert.That(Readme(), Does.Contain("  --publish 8790:8790 \\\n  ghcr.io/shaunanthonyhathaway/campertronconsole:0.7.1 --web\n```"), "the command publishes the web UI's port only, as before");
            string Root = DocumentationTests.RepositoryRoot();
            foreach (string Document in Directory.EnumerateFiles(Path.Combine(Root, "docs"), "*.md").Concat(Directory.EnumerateFiles(Path.Combine(Root, "examples"), "*.md", SearchOption.AllDirectories)).Append(Path.Combine(Root, "README.md")))
            {
                Assert.That(Regex.Matches(File.ReadAllText(Document), InPreparation, Loose).Select(M => M.Value), Is.Empty, Path.GetRelativePath(Root, Document));
            }
            // the README's bytes are those §IK gives after its edits
            byte[] Bytes = File.ReadAllBytes(DocumentationTests.Repo("README.md"));
            string After = Bytes.Length.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " bytes, `" + Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(Bytes)) + "`, after)";
            Assert.That(Paragraph("**C. The edits** [V]"), Does.Contain(After), "the README as §IK records it");
        }

        [Test]
        public void TheReadme_SaysWhatTheAutomatedTestsDid_InThePublishedNotesWords_AndClaimsNoPersonsTest()
        {
            Assert.That(Readme(), Does.Contain("\n- Email, ntfy and Pushover are the only notifications. The automated tests didn't use the real Pushover service.\n"));
            Assert.That(Read(".github", "release-notes", "v0.7.1.md"), Does.Contain("- **The automated tests didn't use the real Pushover service.** Send a test notification before you rely on it."), "the published notes' words (D210)");
            Assert.That(Readme(), Does.Not.Contain("stand-in only").And.Not.Contain("not yet with the real service").And.Not.Contain("not yet tried"), "nothing says that nobody tried the real service, which no record shows either way");
            Assert.That(V071PublicationTests.Claims(Readme()), Is.Empty, "no real Pushover delivery, no person's test on macOS or of the published files");
            // the limits the README kept, as written before
            Assert.That(Readme(), Does.Contain("It was not tested on macOS.").And.Contain("not with macOS or across a router or VPN.").And.Contain("The programs aren't code-signed, the macOS programs aren't notarized, and there are no installers."));
        }

        [Test]
        public void TheReadme_KeepsTheProviders_TheirSettings_TheInterfaces_AndTheContainer()
        {
            string Readme_ = Readme();
            foreach (string Kept in new[]
            {
                "tells you by email or with a push notification ([ntfy](https://ntfy.sh) or Pushover).",
                "- **Monitoring:** checks your enabled searches every minute and sends new openings by email, ntfy or Pushover, or with several of them.",
                "It needs <code>outputTo: Email</code>, <code>Ntfy</code> or <code>Notifications</code>.",
                "2. Choose email or ntfy, enter its settings and send a test. (Pushover is set up under **Settings**; in the interactive console, under **Notifications**.)",
                "It needs `outputTo: Email`, `Ntfy` or `Notifications` in `General.yaml`; the Guided setup saves one of the first two for you.",
                "Pushover needs an application token and your user key, each from a file (recommended), an environment variable or `Pushover.yaml`, and `outputTo: Notifications`, which sends with every provider you turned on (`enabled: true`) and no other.",
                "Secrets (the SMTP password, the ntfy access token and topic, Pushover's application token and user key) are left out unless you choose each one",
                "Settings for Pushover or for several providers need a Campertron that has them at the receiver: an older one refuses them and changes nothing.",
                "[Beam in a container](docs/docker.md#beam-in-a-container) and Unraid.",
                "no notification provider turned on",
                "Don't post your `Email.yaml`, `Ntfy.yaml`, `Pushover.yaml` or their `.bak` backups",
            })
            {
                Assert.That(Readme_, Does.Contain(Kept), Kept);
            }
            Assert.That(Part(Readme_, "Choose an interface"), Does.Contain("<strong>Desktop app</strong>").And.Contain("<strong>Web UI</strong>").And.Contain("<strong>Interactive console</strong>").And.Contain("<strong>Unattended Monitoring</strong>").And.Contain("<strong>Classic console</strong>").And.Contain("<strong>Docker</strong>"));
            Assert.That(Part(Readme_, "Export, Import and Beam"), Does.Contain("- **Export** writes").And.Contain("- **Import** reads").And.Contain("- **Beam** sends"));
            // what the README keeps is what the published notes say
            string Notes = Read(".github", "release-notes", "v0.7.1.md");
            Assert.That(Notes, Does.Contain("The guided setup still sets up email or ntfy.").And.Contain("**Output** > **Notifications** (`outputTo: Notifications` in `General.yaml`) sends through every provider you turned on, and no other.")
                .And.Contain("**Campertron 0.7.0 and older can't read these settings.**").And.Contain("Pushover's application token and user key are left out unless you choose each one"));
            Assert.That(Read("docs", "docker.md"), Does.Contain("([its listing](https://ca.unraid.net/apps/campertron-0z9097h0yswtsh))"), "the guide the README leads to has the listing");
        }

        // ---- the record ----

        [Test]
        public void RecordIK_FollowsIJ_NamesItsApproval_AndRecordsTheEditsExactly()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "ih_v0.7.1.md");
            // (§IK was the file's last record until §IL, which follows it: V071WebsiteTests)
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "IH", "II", "IJ", "IK", "IL", "IM" }), "§IK follows §IJ in its file");
            Assert.That(File_, Does.Contain("\n### IK. PR #286's completion, and the README's publication-time edits for `v0.7.1` (G10's README part)\n"));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File_), Is.LessThan(250_000));
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "§IK's own lines");
            Assert.That(Record(), Does.Not.Match("@[A-Z0-9]+@").And.Not.Contain("/home/"), "every placeholder filled, no home folder");
            Assert.That(Regex.Matches(Record(), @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").Select(M => M.Value), Is.Empty, "no address");
            Assert.That(Regex.IsMatch(Record(), @"[\w.+-]+@[\w-]+\.[a-z]{2,}"), Is.False, "no e-mail address");
            Assert.That(Paragraph("**The approval** [V]"), Does.Contain("\"Shaun authorizes G10 Phase 1 by executing this prompt.\"").And.Contain("\"Do not begin the website update.\"").And.Contain("\"This phase is README maintenance.\""));
            Assert.That(Written(), Does.Contain("[V] marks what was read or run; [I] an inference."));
            string[] Controls = Regex.Matches(Record(), @"(?m)^\| (XM\d{2}) \| [^|\n]+ \| [^|\n]+ \|$").Select(M => M.Groups[1].Value).ToArray();
            Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Length).Select(I => $"XM{I:00}")).And.Length.GreaterThanOrEqualTo(12));
            Assert.That(Context("history/README.md"), Does.Contain("\n| §IK, with the text moved from `../current-state.md` and `../README.md` (the router) on 2026-12-22 UTC").And.Contain($"the negative controls XM01 to XM{Controls.Length:00} | `validation/ih_v0.7.1.md` |"));
            Assert.That(Paragraph("**B. The README's audit** [V]"), Does.Contain("What was stale, four places and no other:")
                .And.Contain("\"Pushover was tested with a local stand-in only, not yet with the real service.\" (PR 6's, §IB)").And.Contain("the published notes say \"The automated tests didn't use the real Pushover service.\""));
            Assert.That(Paragraph("**C. The edits** [V]"), Does.Contain("(`README.md` alone: 3 lines added and 4 removed; 21,981 bytes, SHA-256 `08e9b56d5573a401a10021126f1bfb7d9a5b2930982fc2555feb64dc18bf85b2`, before;")
                .And.Contain("the version's link the immutable `…/releases/tag/v0.7.1`").And.Contain("no warning was added."));
            Assert.That(Paragraph("**The starting state** [V]"), Does.Contain("`d7fe2ceb5a6562ce21e752d23d13adf0f663d247` (tree `e7cfdac84bba6bfca88aeb61e5f1e92302ff926f`)").And.Contain("release 493301079, Latest, immutable")
                .And.Contain("(`43d6c40cd1f2cdd997b4ed22fce58a1a3c54680b0d4e05fc0f447fc349bec250`)").And.Contain("`sha256:655eeebe8aec045cd7ed530b0af84b09f6638ac136a7b37d3ac396f28dde4039`")
                .And.Contain("(`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`)").And.Contain("The label §IK and the controls' prefix XM were free; this pull request is #287."));
        }

        [Test]
        public void PR286sCompletion_IsRecorded_AsSectionIJOwedIt()
        {
            Assert.That(Paragraph("**A. PR #286's completion** [V]"), Does.Contain("base `5594ee50c947be39f85857ff7a4b5b2a925d2581`, opened on 2026-12-22 at 20:46:54 UTC; 68 files, 1,045 lines added and 315 removed")
                .And.Contain("`96d97386a5a436860218bd88204703b61c792550` (the documents) and the head `1633e5de8c750ee884fdd0824f3a9815a42d40c2` (the tests)")
                .And.Contain("CI #658 (51165819443, `pull_request`, attempt 1, 20:46:59 to 20:59:30 UTC)").And.Contain("\"Total 2326: passed 2261, failed 0, not executed 0\", its ACL tests 6 of 6")
                .And.Contain("`CampertronUnitTests` 6,942 passed and 44 skipped of 6,986, `CampertronGUITests` 978 of 978, `CampertronWebTests` 1,075 passed and 6 skipped of 1,081")
                .And.Contain("as `d7fe2ceb5a6562ce21e752d23d13adf0f663d247` (parents `5594ee5` and `1633e5d`), a merge commit whose tree is the head's exactly (`e7cfdac84bba6bfca88aeb61e5f1e92302ff926f`)")
                .And.Contain("CI #659 (51168646453, `push`, on `d7fe2ce`, attempt 1, 21:00:42 to 21:14:35 UTC) passed in both jobs").And.Contain("Nothing was dispatched or rerun.")
                .And.Contain("the branch held no commit `master` lacked (its head a parent of the merge) and was deleted locally and on GitHub").And.Contain("the evidence and the stash were kept"));
            Assert.That(PublicationTests.RecordIJ(), Does.Contain("- This pull request's checks, merge and cleanup, to the next record (§IK)."), "what §IJ owed");
            Assert.That(Paragraph("**§IJ's owed evidence, completed** [V]"), Does.Contain("Nothing in §IJ needed a correction; it stays as written."));
        }

        [Test]
        public void TheUnrelatedLocalWork_IsNamedByItsBranchAndCommitsAlone_AndWasPreserved()
        {
            string Local = Paragraph("**The unrelated local work** [V]");
            Assert.That(Local, Does.Contain("the local `master` and the branch `aido/document-campertron-s-gui-architecture-f-01a299a2` both at `18f2ebfa6e943d8ff02f7ba7b9015510c3c2714a`")
                .And.Contain("no branch on GitHub holds `47ff4215…` or `18f2ebfa`").And.Contain("Nothing was reset, rebased, merged, deleted or pushed; this record's branch was made from GitHub's `master` in a worktree of its own."));
            Assert.That(Local, Does.Not.Contain("\""), "no commit subject or other text of that work is quoted");
            Assert.That(Written(), Does.Contain("The branch was made from GitHub's `master` (`d7fe2ce`) in a worktree of its own, not from the local `master` (below)."));
        }

        // ---- the current documents ----

        [Test]
        public void TheCurrentState_AuthorizesTheReadmesEditsAlone_AndKeepsTheSitesUpdateItsOwnApproval()
        {
            // (as the current state said it from §IK until §IL, which moved each line it rewrote; V071WebsiteTests reads it since)
            string Now = Current();
            string Position = PublicationTests.MovedIL("Roadmap position: `v0.7.1`, its last gates") + "\n" + PublicationTests.MovedIL("Roadmap position: authorized now, not authorized and what is next");
            Assert.That(PublicationTests.MovedIL("The top: Last verified") + PublicationTests.MovedIL("Repository: `master`"), Does.Contain("Last verified: 2026-12-22 UTC (after the README's edits for the published `v0.7.1`, §IK; earlier ones: §IJ back to §DE; former text: §IK).")
                .And.Contain("plus its publication's records (§IJ) and the README's publication-time edits (§IK): documents and their tests only."));
            string Changes = Part(Now, "Changes on `master` since `v0.7.1`");
            Assert.That(Changes, Does.Contain("- **`v0.7.1`'s publication records:** PR #286; §IJ.\n- **The README names the published `v0.7.1` (G10's README part; no product code):** PR #287; §IK.\n"));
            Assert.That(PublicationTests.MovedIL("§Changes on `master` since `v0.7.1`: the merges, README and site"), Does.Contain("PR #286's merge and its post-merge CI #659, which passed, are recorded in §IK; PR #287's merge is owed to the next record.")
                .And.Contain("README and site (D87): the README names the published `v0.7.1` (§IK), and `site/` names `v0.7.0` in its four places (§HT), one release behind since §IJ: its update for `v0.7.1`, with the web UI's recaptured `ss21`, is owed (G10's site part), with its own approval."));
            Assert.That(Position, Does.Contain("Of G10 the README's publication-time edits are made (§IK); the site's update is owed."));
            Assert.That(Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's instruction of 2026-12-22 UTC for G10's first phase, after Microsoft 365 Copilot's review of §IJ's report): the README's publication-time edits for `v0.7.1` and their records alone (G10's README part, §IK), with PR #286's completion, the current state and the record tests, their pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = Position.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "the site's update or a deployment (G10's site part)", "a change of the guides or the examples", "a rerun", "another dispatch", "publication recovery", "a replaced asset", "a moved or recreated tag",
                "a change of published notes", "any product code", "any workflow or release-policy change", "a manual Pages run", "a DNS, Cloudflare or Pages setting", "a change of the container, of `campertron-unraid`, its template or the listing", "a hosted setting or ruleset", "an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(Position, Does.Contain("- Next: the maintainer's review of this pull request's report; then, with the maintainer's own approval, the site's update (G10's site part, with the web UI's recaptured `ss21`;")
                .And.Contain("and since §IK the README's limitation says it in the notes' words.").And.Contain("three sentences of the guides that say more of the real Pushover service and of two computers than the records show (§IK)"));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            // (since §IM G10 is done and the live site names 0.7.1, both true: ClaimsSinceIM)
            foreach (string Name in new[] { "current-state.md", "README.md", "task-routing.md", "v0.7.1-plan.md", "v0.7.1-readiness.md", "v0.7.1-candidate-testing.md", "release-process.md" })
            {
                Assert.That(V071PublicationTests.ClaimsSinceIM(Context(Name)), Is.Empty, Name);
            }
            Assert.That(V071PublicationTests.Claims(Written()[..Written().IndexOf("**The negative controls** [V]", StringComparison.Ordinal)]), Is.Empty, "§IK before its controls, which quote the defects they put in");
            Match Baseline = Regex.Match(PublicationTests.MovedIL("Repository: the validation baseline"), @"- The \.NET validation baseline since §IK: ([\d,]+) tests \(([\d,]+) unit, ([\d,]+) GUI, ([\d,]+) web;");
            Assert.That(Baseline.Success, Is.True);
            Assert.That(Context("test-coverage.md"), Does.Contain("The README's publication-time edits for `v0.7.1` (§IK, with PR #286's completion; the branch `v0.7.1/g10-readme`) counted the same way: " + Baseline.Groups[2].Value + ", " + Baseline.Groups[3].Value + " and " + Baseline.Groups[4].Value + " cases"));
        }

        [Test]
        public void G10sReadmePart_IsDone_InTheGates_ThePlan_TheReadinessAndTheReleaseProcedure_AndTheSiteIsOwed()
        {
            List<string[]> Gates = Rows(Part(Context("v0.7.1-candidate-testing.md"), "The gates, in order"), @"G\d+");
            Assert.That(Gates.Select(G => G[0]), Is.EqualTo(Enumerable.Range(1, 10).Select(I => $"G{I}")));
            // (from §IK until §IL the site's part was next, not approved and not begun; since §IL it is PR #288: V071WebsiteTests)
            Assert.That(Gates[9][2], Does.StartWith("**the README's part done**: PR #287, approved by the maintainer's instruction of 2026-12-22 (record §IK); the site's part"));
            Assert.That(Context("v0.7.1-candidate-testing.md"), Does.Contain("Since §IK G10's README part is done, by PR #287 with its own approval;"));
            string Stands = Part(Context("v0.7.1-plan.md"), "Where it stands");
            // (from §IK until §IL "Not begun: the site's update", the next step Copilot's review of §IK, then the site's update; the
            // readiness's site not authorized; the release procedure's site update owed, with its own approval; since §IL: V071WebsiteTests)
            Assert.That(Stands, Does.Contain("- **The README** (§IK, PR #287): its publication-time edits (G10's README part):").And.Contain("- **The site** (§IL, PR #288): its update (G10's site part), with its own approval:"));
            Assert.That(Part(Context("v0.7.1-readiness.md"), "The publication"), Does.Contain("- **Since §IK** the README's publication-time edits are made (G10's README part, PR #287).\n- **Since §IL** the site's update is PR #288 (G10's site part), with its own approval;"));
            Assert.That(Context("release-process.md"), Does.Contain("for `v0.7.1` likewise, the README alone, by PR #287, §IK)").And.Contain("For `v0.7.1` it is PR #288's, after the README's edits, with its own approval (G10, §IL):"));
            // the files agree: §IK did not change the site (it named v0.7.0 until G10's site part, §IL: WebsiteTests rebuilds that page),
            // the guides keep their example and the three sentences it found
            Assert.That(WebsiteTests.PageOfV070(), Does.Contain("/releases/tag/v0.7.0").And.Not.Contain("0.7.1"), "the site named v0.7.0 until G10's site part");
            Assert.That(Read("docs", "docker.md"), Does.Contain("replace `<version>` with a published version, such as `0.6.1`."));
            Assert.That(Read("docs", "platforms.md"), Does.Contain("No message has been sent through the real Pushover service yet."), "D's first sentence, owed");
            Assert.That(Read("docs", "troubleshooting.md"), Does.Contain("No test has used a real Pushover account yet: send a test notification before you rely on it.").And.Contain("and they were not yet sent between two computers in a test."), "D's other two, owed");
            Assert.That(Paragraph("**Owed** [V]"), Does.Contain("- G10's site part, campertron.com (`site/`):").And.Contain("- The guides' two example versions and their three sentences of D.")
                .And.Contain("This pull request's checks, merge, post-merge CI and cleanup, to the next record (§IL).").And.Contain("TD-79, TD-91, TD-92 and TD-98 stay open."));
        }

        // ---- the labels and the core ----

        [Test]
        public void TheLabelsAndTheRoutes_NameRecordIK_AndTheCoreKeepsItsHeadroom()
        {
            Assert.That(Context("README.md"), Does.Contain("decisions D211, technical debt TD-101, open questions #69, validation records §IN, §IO and so on (in `history/validation/ih_v0.7.1.md`,"));
            Assert.That(Context("history/README.md"), Does.Contain("§BA to §IM in `validation/`").And.Contain("A new record takes the next free label: §IN, §IO and so on; D211; R9; TD-101; #69; ER-56; business rule §56."));
            Assert.That(Context("task-routing.md"), Does.Contain("§HS (its README edits), §IB (`v0.7.1`'s guides), §IK (its README edits) | RP |"));
            Assert.That(Context("task-routing.md").Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(Context("maintainer-procedures.md"), Does.Contain("with the next free label, §IN or later"));
            Assert.That(Read("CLAUDE.md"), Does.Not.Contain("§IK"), "the instructions gain nothing from this record");
            string[] Core = { Read("CLAUDE.md"), Context("README.md"), Current() };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            string Invariant(int N) => N.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            // (§IK's numbers agree with each other; until §IL the core was what they say, since §IL §IL's numbers start from them)
            Match Sizes = Regex.Match(Paragraph("**The core** [V]"), @"95,976 characters before, ([\d,]+) after \(CLAUDE\.md, the router and the current state\), ([\d,]+) below the 140,000 limit and ([\d,]+) below the tests' cap of 126,000");
            Assert.That(Sizes.Success, Is.True);
            int[] Numbers = Sizes.Groups.Cast<Group>().Skip(1).Select(G => int.Parse(G.Value.Replace(",", ""))).ToArray();
            Assert.That(new[] { Numbers[0], Numbers[0] + Numbers[1], Numbers[0] + Numbers[2] }, Is.EqualTo(new[] { 96_298, 140_000, 126_000 }), "the record's numbers agree");
            Assert.That(PublicationTests.RecordIL(), Does.Contain("**The core** [V]: " + Invariant(Numbers[0]) + " characters before,"), "§IL starts from them");
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(7), "§IK holds six blocks of the current state and one of the router");
            string Moved = Record()[Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)..];
            Assert.That(Regex.Matches(Moved, @"(?m)^- \*\*[^\n]*; `\.\./\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(6));
            Assert.That(Regex.Matches(Moved, @"(?m)^- \*\*[^\n]*; `\.\./\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(1));
            Assert.That(PublicationTests.MovedIK("The router's maintenance: the next labels"), Does.Contain("validation records §IK, §IL and so on (in `history/validation/ih_v0.7.1.md`,"));
            Assert.That(PublicationTests.MovedIK("Roadmap position: `v0.7.1`, its last gates"), Does.EndWith("G10, the README's publication-time edits and then the site's update, is owed. Former text: §HV, §HY to §IJ."));
        }
    }
}
