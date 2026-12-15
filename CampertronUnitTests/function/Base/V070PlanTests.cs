using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §HG and v0.7.0's plan, read as files of the repository: PR #256's checks, merge and cleanup; the published state
    // unchanged; D195, the seven approved decisions M1 to M7 for the desktop-managed web interface, indexed and recorded, with
    // the records it amends (the Full UI rule's exception, D62, D76, D81, D144, Beam's one activity for each application host);
    // the plan that locks the scope to six pull requests, each with its own approval; the two stale installer references
    // corrected; the current state, the roadmap, the routes and labels; and the core's headroom with the blocks §HG moved out of
    // it first. Records only: nothing of v0.7.0 is implemented. Read-only; nothing is run, fetched or written.
    public class V070PlanTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Record() => PublicationTests.RecordHG();
        private static string Plan() => Read("docs", "ai-context", "v0.7.0-plan.md");

        // §HG without the blocks it moved out of the core, which keep the former text as it was
        private static string Written()
        {
            string Record_ = Record();
            int Moved = Record_.IndexOf("**The text moved from the core**", StringComparison.Ordinal);
            Assert.That(Moved, Is.GreaterThan(0));
            return Record_[..Moved];
        }

        // a paragraph of §HG from its bold lead to the next bold lead at a line's start
        private static string Paragraph(string Lead)
        {
            string Written_ = Written();
            int Start = Written_.IndexOf("\n" + Lead, StringComparison.Ordinal);
            Assert.That(Start, Is.GreaterThan(0), Lead);
            Match Next = Regex.Match(Written_[(Start + 1)..], @"\n\*\*[^\n]*\*\*");
            return Next.Success ? Written_[(Start + 1)..(Start + 1 + Next.Index)] : Written_[(Start + 1)..];
        }

        private static string Part(string Document, string Heading)
        {
            Match Found_ = Regex.Match(Document + "\n## ", "\n## " + Regex.Escape(Heading) + "\n(.*?)(?=\n## )", RegexOptions.Singleline);
            Assert.That(Found_.Success, Is.True, "the section \"" + Heading + "\" exists");
            return Found_.Groups[1].Value;
        }

        // what no current document may claim: a later pull request of v0.7.0 begun, merged or implemented, the desktop hosting the
        // web UI on the network, or a step of the release taken (from §HG until §HH any of PR B to PR F; since §HH, PR B done, any of PR C
        // to PR F; since §HI, PR C done and the desktop hosting the web UI on this computer only, any of PR D to PR F; since §HJ, PR D
        // done and the desktop hosting it at one chosen address of the local network too, any of PR E and PR F: the claim that the
        // desktop GUI hosts the web UI on the network, until §HJ a later pull request's, is no longer one; since §HK, PR E done, PR F;
        // since §HL, PR F done and the plan's six pull requests with it, only a step of the release: its candidate, tag or publication;
        // since §HQ v0.7.0 is published, so the rule holds for the records and sections written before it, and the current documents are
        // read by V070PublicationTests.Claims, which knows what stays false)
        internal const string Begun = @"(?<!\b(not|no|nothing|never|until|before|once)\b[^.\n]{0,60})(`v0\.7\.0`'s (candidate|tag|publication)\b)[^.\n]{0,30}\b(is|was|has been) (now )?(begun|started|merged|implemented|done|complete|published|dispatched)\b"
            + @"|(?<!\b(not|no|nothing|never|until|before|once)\b[^.\n]{0,60})`v0\.7\.0` (is|was|has been) (now )?(implemented|released|published|tagged)\b";

        internal static List<string> Claims(string Text) => Regex.Matches(Text, Begun, Loose).Select(M => M.Value).ToList();

        // ---- the rule the tests use ----

        [TestCase("`v0.7.0`'s candidate is begun.")]
        [TestCase("`v0.7.0`'s publication has been done.")]
        [TestCase("`v0.7.0`'s candidate was dispatched.")]
        [TestCase("`v0.7.0`'s tag was started.")]
        [TestCase("`v0.7.0` is released.")]
        public void TheBegunClaims_AreSeen(string Sentence)
        {
            Assert.That(Claims(Sentence), Is.Not.Empty);
        }

        [TestCase("Not begun: `v0.7.0`'s candidate.")]
        [TestCase("Nothing of `v0.7.0`'s candidate is begun; no tag exists.")]
        [TestCase("`v0.7.0`'s candidate starts only with its own approval.")]
        [TestCase("Until `v0.7.0`'s publication is done the site does not show the web interface card.")]
        public void TheirDenials_AreNoClaims(string Sentence)
        {
            Assert.That(Claims(Sentence), Is.Empty);
        }

        // ---- the record ----

        [Test]
        public void RecordHG_FollowsHF_InItsFile_WithItsLabel_AndHasNoPlaceholderOrPrivateValue()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "hb_v0.6.1.md");
            // (since §HH, §HH follows it: V070HostedWebTests)
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).Take(6), Is.EqualTo(new[] { "HB", "HC", "HD", "HE", "HF", "HG" }), "§HG follows §HF in its file");
            Assert.That(File_, Does.Contain("\n### HG. PR #256's completion, and `v0.7.0`'s decisions and plan (D195; PR A): the audit accepted, seven decisions approved, the scope locked\n"));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File_), Is.LessThan(250_000), "the file stays under its size recommendation");
            Assert.That(File_.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_004), "no line over 1,000 characters but a quoted core line's");
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "§HG's own lines");
            string Record_ = Record();
            Assert.That(Record_, Does.Not.Contain("@@").And.Not.Contain("PENDING").And.Not.Contain("INTERIM"), "every placeholder filled");
            Assert.That(Regex.Matches(Record_, @"(?m)^\| (VA\d{2}) \| [^|\n]+ \| [^|\n]+ \|$").Select(M => M.Groups[1].Value), Is.EqualTo(Enumerable.Range(1, 13).Select(I => $"VA{I:00}")));
            Assert.That(Regex.Matches(Record_, @"(?m)^\| VA\d{2} \| [^|\n]+ \| (\d+ failed|`check-docs\.sh`)").Count, Is.EqualTo(13), "each seen");
            Assert.That(Read("docs", "ai-context", "history", "README.md"), Does.Contain("the negative controls VA01 to VA13;").And.Contain("| §HG, with the text moved from `../current-state.md`, `../../../CLAUDE.md` and `../README.md` (the router)"));
            // no private value: no address but loopback, no e-mail address, no home folder, no code
            Assert.That(Regex.Matches(Record_, @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").Select(M => M.Value).Where(V => V != "127.0.0.1"), Is.Empty);
            Assert.That(Regex.IsMatch(Record_, @"[\w.+-]+@[\w-]+\.[a-z]{2,}"), Is.False, "no e-mail address");
            Assert.That(Record_, Does.Not.Contain("/home/"));
            Assert.That(Regex.IsMatch(Record_, @"\b[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}\b"), Is.False, "no setup or pairing code");
            Assert.That(Paragraph("**The evidence**"), Does.Contain("`~/campertron-v070-pr-a-evidence/`").And.Contain("No password, cookie, token or setup code is kept."));
            // nothing it claims beyond what happened
            Assert.That(Claims(Written()), Is.Empty);
            Assert.That(V061PublicationTests.Claims(Written()), Does.Not.Contain("an announcement happened").And.Not.Contain("a person tested the published release"));
            Assert.That(Paragraph("**The approval** [V]"), Does.Contain("\"Shaun has approved all seven material decisions (M1-M7), the review refinements, and the proposed six-PR sequence.\"")
                .And.Contain("\"Do not begin PR B or implement application functionality.\"")
                .And.Contain("Not authorized by it, and not done: PR B or any later pull request, a manual dispatch or rerun, a candidate, a tag, a publication, a GHCR change, a site deployment, a hosted setting,"));
        }

        [Test]
        public void PR256sChecksMergeAndCleanup_AreRecorded_WithItsTreeTheHeadsAndNoReleaseOrPagesRun()
        {
            string Merge = Paragraph("**PR #256's checks and merge** [V]");
            Assert.That(Merge, Does.Contain("`4e1538e8ebb1a1acec3fc6bc5a301675f29fd4da` and `6f68675b80b6e59050f2d755a8d285eb7e84067c` the tests, `0b70570fc5f9a9593db841f827137824dc17e83b` and `c34034abc24ae4943d112d089fa96934b3fbe79d` the records, its head")
                .And.Contain("CI #591 (49059128955, `pull_request`, on `0b70570`) was cancelled at 03:06:52 UTC by `ci.yml`'s cancel-in-progress")
                .And.Contain("CI #592 (49059831956, `pull_request`, attempt 1, 03:06:47 to 03:18:54 UTC)").And.Contain("the tested merge `dec69e1e0b8a99c14f6da16c3daac44b5700898e` (parents `13c30c3` and `c34034a`, tree `bdca84ef7f1aff45f3421c998de6804de7a0d8bd`)")
                .And.Contain("`CampertronUnitTests` 6,078 passed and 44 skipped of 6,122, `CampertronGUITests` 880 of 880, `CampertronWebTests` 955 passed and 5 skipped of 960")
                .And.Contain("\"Total 1950: passed 1887, failed 0, not executed 0\"")
                .And.Contain("merged on 2026-12-13 at 03:19:18 UTC as `261e51c22f5a8aa77251bb9912f5a0c93fa69c9c` (parents `13c30c3` and `c34034a`), a merge commit whose tree is the tested merge's and the head's exactly (`bdca84ef7f1aff45f3421c998de6804de7a0d8bd`)")
                .And.Contain("Post-merge CI #593 (49060909576, `push`, on `261e51c`, attempt 1,")
                .And.Contain("No Release dry run (its path filter) and no Pages run").And.Contain("Nothing was dispatched or rerun."));
            Assert.That(Paragraph("**The cleanup** [V]"), Does.Contain("`unraid-ca/closeout-records`").And.Contain("was deleted locally and remotely and the references pruned").And.Contain("the one stash of 2026-11-28 kept"));
            Assert.That(Paragraph("**The starting state** [V]"), Does.Contain("`master` and `origin/master` at `261e51c22f5a8aa77251bb9912f5a0c93fa69c9c` (tree `bdca84ef7f1aff45f3421c998de6804de7a0d8bd`)").And.Contain("No newer work."));
            Assert.That(Paragraph("**The published state** [V]"), Does.Contain("`6376b3cb0b1806cefb890b53c3c372dbaefa92be`, on `72b4f3d6842d369ffdcd3ca5c4ce86cb5c614c1e`")
                .And.Contain("SHA-256 `f924961cd31d716e5c082fa614b7e86be909957a65e32c1ba85a2a36bee5361b`")
                .And.Contain("`sha256:61f32d4afc3219bc905baef44dc281a03917ba872637655d2c87f8544274fff8`").And.Contain("Unchanged."));
            // §HF said this merge was owed to the next record; §HG is that record
            Assert.That(PublicationTests.MovedHG("§Changes on `master` since `v0.6.1`: the merges"), Is.EqualTo("PR #255's merge is recorded in §HF; PR #256's is owed to the next record. The earlier ones: §GF to §HE."));
        }

        [Test]
        public void TheAuditAndItsProbe_AreRecordedAsTheyRan_AndNothingWasRunInsideTheGui()
        {
            Assert.That(Paragraph("**The audit** [V]"), Does.Contain("read-only, on `261e51c`, in 30 sections").And.Contain("recommended the first built on the third, and named seven decisions for the maintainer"));
            Assert.That(Paragraph("**The contained probe** [V]"), Does.Contain("exported with `git archive` into a scratch folder outside the repository")
                .And.Contain("263 files and 393; 145 MB and 172 MB unpacked; 75 MB and 87 MB as `tar.gz` (about 12 MB more); `Microsoft.AspNetCore.App` 11.0.0 added")
                .And.Contain("The hosted pages were not run inside the GUI.").And.Contain("The scratch outputs were deleted"));
            Assert.That(Paragraph("**Limitations:**"), Does.Contain("the hosted web UI was never run inside the GUI").And.Contain("The maintainer has no Mac"));
        }

        // ---- D195 and the records it amends ----

        [Test]
        public void D195_IsIndexedAndRecorded_WithItsSevenDecisions_AndWhatItAmends()
        {
            string Index = Read("docs", "ai-context", "decisions.md");
            // (since §HH D196 follows it, and its status names PR B's implementation: V070HostedWebTests)
            Assert.That(Index, Does.Contain("the current index of the decisions D1 to D201 and").And.Contain("A new decision takes the next free ID, D202").And.Not.Contain("| D202 |"));
            string Row = Index.Split('\n').Single(L => L.StartsWith("| D195 |", StringComparison.Ordinal));
            // (from §HH until §HI its PR B alone was implemented; since §HI its PR C too, by D197)
            Assert.That(Row, Does.Contain("[D195](history/decision-log-d181.md#d195)").And.Contain("current (approved; PR B to PR E implemented by D196 to D199, PR F not begun; amends D62, D76, D81, D83)").And.Contain("`v0.7.0-plan.md`"));
            Assert.That(Row.Length, Is.LessThanOrEqualTo(1_000));
            Assert.That(Index.Split('\n').Single(L => L.StartsWith("| D62 |", StringComparison.Ordinal)), Does.Contain("D195 (skipped while the desktop hosts the web UI, M5; `v0.7.0`)"));
            Assert.That(Index.Split('\n').Single(L => L.StartsWith("| D76 |", StringComparison.Ordinal)), Does.Contain("D195 (M2's exception)"));
            Assert.That(Index.Split('\n').Single(L => L.StartsWith("| D81 |", StringComparison.Ordinal)), Does.Contain("D195"));
            Assert.That(Index.Split('\n').Single(L => L.StartsWith("| D144 |", StringComparison.Ordinal)), Does.Contain("current (its requirements kept; its design decided and its scope locked by D195)").And.Contain("`v0.7.0-plan.md`"));
            string Log = Read("docs", "ai-context", "history", "decision-log-d181.md");
            Match Record_ = Regex.Match(Log, @"\n### D195\b[^\n]*\n(.*?)(?=\n### D|\z)", RegexOptions.Singleline);
            Assert.That(Record_.Success, Is.True, "D195's record follows D194's in the log after D180");
            Assert.That(Log.IndexOf("\n### D194", StringComparison.Ordinal), Is.LessThan(Log.IndexOf("\n### D195", StringComparison.Ordinal)));
            string D195 = Record_.Groups[1].Value;
            foreach (string M in new[] { "M1", "M2", "M3", "M4", "M5", "M6", "M7" })
            {
                Assert.That(D195, Does.Contain(M), M);
            }
            Assert.That(D195, Does.Contain("**Evidence:**").And.Contain("**Stated rationale:**").And.Contain("§HG"));
            // the decisions it amends are not rewritten: D144's, D62's and D81's records stay where they were
            Assert.That(Read("docs", "ai-context", "history", "decision-log-d132.md"), Does.Contain("\n### D144"));
        }

        [Test]
        public void TheFullUiRule_NamesTheDesktopsOwnWebHost_AsADesktopOnlyException()
        {
            string Rule = Read("CLAUDE.md").Split('\n').Single(L => L.StartsWith("- Full UI rule:", StringComparison.Ordinal));
            Assert.That(Rule, Does.Contain("Desktop-only: the theme's storage").And.Contain("window placement, opening folders, managing the web UI it hosts (D195, `v0.7.0`)."));
            Assert.That(Rule, Does.Contain("Web-only: the sign-in and the password;"), "the web-only exceptions are unchanged");
            Assert.That(PublicationTests.MovedHG("Product rules: the Full UI rule"), Does.Contain("window placement, opening folders. Web-only:"), "until §HG");
        }

        [Test]
        public void BeamsDesignRule_IsOneActivityForEachApplicationHost_AndBeamIsUnchanged()
        {
            string Beam = Read("docs", "ai-context", "v0.4.0-beam.md");
            Assert.That(Beam, Does.Contain("Since D195 (M6, `v0.7.0`): one for each application host, not for each operating-system process.")
                .And.Contain("kept apart by their address and port and by the transfer lock, as two processes' are; Beam itself is unchanged.")
                .And.Contain("Since D195 (M6): for each application host, as §Roles says."));
        }

        [Test]
        public void TheTwoStaleInstallerReferences_NameV080_AndNoCurrentLinePutsTheInstallersInV070()
        {
            Assert.That(Read("docs", "ai-context", "business-rules-gui.md"), Does.Contain("(D93's service is `v0.8.0`'s, `v0.7.0`'s until D169)").And.Not.Contain("D93's service is `v0.7.0`'s)"));
            Assert.That(Read("docs", "ai-context", "engineering-rules.md"), Does.Contain("an `.icns` belongs with an `.app` bundle (`v0.8.0`'s installers, D93; `v0.7.0`'s until D169).").And.Not.Contain("an `.icns` belongs with an `.app` bundle (`v0.7.0`)"));
            Assert.That(Paragraph("**The two stale version references, corrected** [V]"), Does.Contain("No other current line places D93's work in `v0.7.0`."));
        }

        // ---- the plan ----

        [Test]
        public void ThePlan_IsV070sCurrentAuthority_WithItsSections_AndAPlanNotAnImplementation()
        {
            string Plan_ = Plan();
            Assert.That(Plan_, Does.StartWith("# `v0.7.0`: the desktop-managed web interface, its decisions and its plan (D195)\n\nAuthority: current."));
            Assert.That(Plan_, Does.Contain("A plan and a scope lock, not an implementation: PR A, which wrote it, changes no product, test host, project, workflow, Dockerfile, guide, README or site file."));
            Assert.That(Regex.Matches(Plan_, @"(?m)^## (.+)$").Select(M => M.Groups[1].Value), Is.EqualTo(new[]
            {
                "Where it stands", "What D144 asks, and where each is met", "The approved decisions (D195)", "The architecture (M1)", "Security and the sign-in (M4, M7)",
                "The lifecycle (M5)", "Shared resources (M3, M5, M6)", "Network listening (M4; PR D)", "One host, and a port in use", "The browser", "Compatibility",
                "Cross-platform validation", "The pull requests, in order", "The release's scope", "Risks", "Deferred and rejected",
            }));
            // (from §HG until §HH PR B to PR F were not begun and nothing was implemented; from §HH until §HI PR B was done and PR C to
            // PR F not begun; since §HI PR C is done too, on this computer only)
            Assert.That(Part(Plan_, "Where it stands"), Does.Contain("- **Not begun:** the README's publication-time edits and the site's update after them (G10)."), "(since §HK PR E is done: V070NativeWebTests; since §HL PR F: V070GuidesTests; since §HM the readiness: V070ReadinessTests; since §HN the candidate: V070Candidate253Tests; since §HO the notes: V070CuratedNotesTests; since §HQ the publication: V070PublicationTests)");
            Assert.That(Plan_.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(V070PublicationTests.Claims(Plan_), Is.Empty);
            // D144's requirements, each met somewhere
            Assert.That(Regex.Matches(Part(Plan_, "What D144 asks, and where each is met"), @"(?m)^\| \d{1,2} \|").Count, Is.EqualTo(12));
            string Router = DocumentationTests.Router();
            // (from §HG until §HH its evidence was §HG alone, the row moved unchanged to §HH)
            Assert.That(PublicationTests.MovedHH("The router's authority map: `v0.7.0`"), Is.EqualTo("| `v0.7.0`, the desktop-managed web interface (D195): the decisions M1 to M7, the architecture, the invariants, the pull requests A to F, the scope, the risks; its evidence: record §HG | `v0.7.0-plan.md` |"));
            // (from §HH until §HI its evidence was §HG and §HH, the row moved unchanged to §HI)
            Assert.That(PublicationTests.MovedHI("The router's authority map: `v0.7.0`"), Does.EndWith("its evidence: records §HG, §HH (PR B, D196) | `v0.7.0-plan.md` |"));
            // (from §HJ until §HK its evidence was §HG to §HJ, each named, the row moved unchanged to §HK)
            Assert.That(PublicationTests.MovedHK("The router's authority map: `v0.7.0`"), Is.EqualTo("| `v0.7.0`, the desktop-managed web interface (D195): the decisions M1 to M7, the architecture, the invariants, the pull requests A to F, the scope, the risks; its evidence: records §HG, §HH (PR B, D196), §HI (PR C, D197), §HJ (PR D, D198) | `v0.7.0-plan.md` |"));
            Assert.That(Router, Does.Contain("| `v0.7.0`, the desktop-managed web interface (D195; published): the decisions M1 to M7, the architecture, the invariants, the pull requests A to F, the scope, the risks; its readiness, the notes' draft and the candidate plan (§HM); candidate #253, accepted (D200, §HN); its curated notes (D201, §HO); its pre-tag dry run, its tag and its publication (§HQ); its evidence: records §HG to §HQ (PR B to PR F: D196 to D199) | `v0.7.0-plan.md`;")
                .And.Contain("| `v0.7.0`: the desktop-managed web interface (D195; its pull requests A to F; its readiness; candidate #253; its curated notes; published) | `v0.7.0-plan.md` (complete);"));
            // (from §HL until §HM its evidence was §HG to §HL and it named the plan alone; the rows moved unchanged to §HM)
            Assert.That(PublicationTests.MovedHM("The router's authority map: `v0.7.0`"), Does.Contain("its evidence: records §HG to §HL (PR B to PR F: D196 to D199) | `v0.7.0-plan.md` |"));
            Assert.That(PublicationTests.MovedHM("The router's route: `v0.7.0`"), Does.Contain("| `v0.7.0`: the desktop-managed web interface (D195; its pull requests A to F) | `v0.7.0-plan.md` (complete);"));
        }

        [Test]
        public void ThePlan_KeepsEachApprovedDecision_AsTheMaintainerApprovedIt()
        {
            string Decisions = Part(Plan(), "The approved decisions (D195)");
            Assert.That(Regex.Matches(Decisions, @"(?m)^- \*\*(M\d), [^*]+:\*\*").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "M1", "M2", "M3", "M4", "M5", "M6", "M7" }));
            // M1: in-process, never a child process; the standalone web UI kept
            Assert.That(Decisions, Does.Contain("It never starts `CampertronConsole --web` as a child process.").And.Contain("The standalone web UI, the container and Unraid keep their behavior."));
            // M2: one card in Settings > System, no new tab
            Assert.That(Decisions, Does.Contain("Its controls are one dedicated Web interface card in Settings > System; no new top-level tab (ER-09 unchanged)."));
            // M3: the monitoring borrowed, never started, stopped or disposed of by the host
            Assert.That(Decisions, Does.Contain("Starting or stopping the hosted web UI never starts, stops or disposes of the monitoring.").And.Contain("Focused regression tests are required."));
            // M4: loopback by default, never networkListening, one chosen address, nothing saved, no firewall change
            Assert.That(Decisions, Does.Contain("this computer only (loopback) by default; `Web.yaml`'s `networkListening` never decides the desktop's start.")
                .And.Contain("one chosen address of this computer, never a wildcard. Port 8790 by default, editable for each start. No hosting preference is saved.")
                .And.Contain("with the network chosen and password protection off, the existing security confirmation is asked at each start. No firewall rule is changed."));
            // M5: the close asks only a user; the restart skipped while the host runs, never delayed
            Assert.That(Decisions, Does.Contain("The operating system's shutdown and a programmatic close never ask.")
                .And.Contain("While the host runs, the automatic restart after a successful refresh of the campground data is skipped: the monitoring resumes, and the user is told to restart Campertron to use the new data. Stopping the host later never starts a delayed restart. With no host running, the restart is unchanged."));
            // M6: Beam not redesigned
            Assert.That(Decisions, Does.Contain("The transfer lock and Beam's security are unchanged; Beam is not redesigned."));
            // M7: the setup code on the screen only, no automatic sign-in
            Assert.That(Decisions, Does.Contain("The hosted setup code never reaches standard output or standard error. No automatic sign-in and no token in a browser's address."));
        }

        [Test]
        public void ThePlan_LocksTheScope_ToSixPullRequests_EachWithItsOwnApproval()
        {
            string Plan_ = Plan();
            string Prs = Part(Plan_, "The pull requests, in order");
            Assert.That(Prs, Does.StartWith("\nEach needs its own approval and stops for Microsoft 365 Copilot's review after it; none is combined with another."));
            Assert.That(Regex.Matches(Prs, @"(?m)^- \*\*([A-F]): ").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "A", "B", "C", "D", "E", "F" }));
            Assert.That(Prs, Does.Contain("- **A: the decisions and records** (this plan; §HG). Records and their tests only.")
                .And.Contain("A new engineering rule for the desktop-managed web host comes with it, and it amends ER-38, `architecture.md` and business-rules-settings §31. No GUI change.")
                .And.Contain("- **D: the local network, deliberate.**").And.Contain("The site only after the publication, with its own approval (D87)."));
            string Scope = Part(Plan_, "The release's scope");
            foreach (string Out in new[] { "an installer or a change of the distribution", "update management", "backup and restore", "operational diagnostics", "a new notification provider", "calendar work",
                "the interactive console's expansion", "an embedded browser", "an automatic sign-in", "a saved hosting preference", "HTTPS", "a Docker, Unraid or Community Applications change", "a redesign of the web UI" })
            {
                Assert.That(Scope, Does.Contain(Out), Out);
            }
            Assert.That(Scope, Does.Contain("substantially smaller than `v0.4.0`").And.Contain("A pull request whose implementation proves much larger records the concern and stops before it goes on."));
            Assert.That(Part(Plan_, "Deferred and rejected"), Does.Contain("- **Rejected:** a child process; an embedded browser;"));
        }

        // ---- the current state and the roadmap ----

        [Test]
        public void TheCurrentState_SaysV070IsPlannedAndLocked_NothingImplemented_AndAuthorizesPrAAlone()
        {
            string Now = Current();
            // (the top, the merges line and the roadmap's v0.7.0 lines as §HG wrote them moved unchanged to §HH; since §HH
            // V070HostedWebTests reads their successors, and the lines §HG added that §HH kept are read here)
            Assert.That(PublicationTests.MovedHH("The top: Last verified"), Does.Contain("Last verified: 2026-12-13 UTC (after `v0.7.0`'s decisions and plan, §HG; earlier ones: §HF back to §DE; former text: §HF, then §HG)."));
            Assert.That(PublicationTests.ChangesSinceV061UntilHQ(), Does.Contain("- **`v0.7.0`'s decisions and plan: D195, its scope locked (PR A of six):** PR #257; §HG."));
            Assert.That(PublicationTests.MovedHH("§Changes on `master` since `v0.6.1`: the merges"), Is.EqualTo("PR #256's merge is recorded in §HG; PR #257's is owed to the next record. The earlier ones: §GF to §HF."));
            string Position = PublicationTests.MovedHH("Roadmap position: `v0.7.0`, authorized now, not authorized and what is next");
            Assert.That(Position, Does.Contain("- **`v0.7.0`, the desktop-managed web interface, is planned and its scope locked** (2026-12-13, D195, §HG; `v0.7.0-plan.md`): the web UI hosted in the desktop GUI's own process, on this computer only by default; six pull requests, A to F, each with its own approval; PR A, these records, changes no product file. Nothing of it is implemented."));
            // (until §HQ, which moved it when `v0.7.0` was published; V070PublicationTests reads its successor)
            Assert.That(PublicationTests.MovedHQ("Roadmap position: `v0.7.0`, its readiness, candidate and notes"), Does.Contain("- **`v0.7.0`, the desktop-managed web interface, is planned and its scope locked** (2026-12-13, D195, §HG; `v0.7.0-plan.md`): the web UI hosted in the desktop GUI's own process, on this computer only by default; six pull requests, A to F, each with its own approval."));
            Assert.That(Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's instruction of 2026-12-13 UTC, after Microsoft 365 Copilot's review of the read-only audit: `v0.7.0`'s PR A): its records (D195, §HG, `v0.7.0-plan.md`), their pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = Position.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "a rerun", "another dispatch", "publication recovery", "another candidate or version", "a change of the notes or the product", "a change of `campertron-unraid`, its template or the listing",
                "a resubmission", "a hosted setting or ruleset", "`v0.7.0`'s PR B or later work and an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(Position, Does.Contain("- Next: Microsoft 365 Copilot's review of this report, then `v0.7.0`'s PR B, the hosted web infrastructure, with its own approval. `v0.7.0`, the desktop-managed web interface (D144, D169, D195), is the next release; each of its pull requests starts only with its own approval, and nothing later is pulled forward."));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap granted no gated step");
            Assert.That(Regex.Matches(Part(Now, "Roadmap position"), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            Assert.That(Part(Now, "Roadmap boundaries"), Does.Contain("  `v0.7.0` Desktop-managed Web interface (D144's plan, placed by D169; its scope locked by D195, §HG; `v0.7.0-plan.md`): an optional desktop GUI action that starts and manages the local web UI, on this computer only by default, the explicit `--web` start kept. **PUBLISHED** on 2026-12-15 (§HQ). Former text: §HG, then §HQ."));
            Assert.That(V070PublicationTests.Claims(Now), Is.Empty);
            Assert.That(Read("docs", "ai-context", "roadmap-plans.md"), Does.Contain("Since D195 (2026-12-13, §HG) its investigation is done and its scope locked:").And.Contain("Nothing of it is implemented yet."));
            Assert.That(V070PublicationTests.Claims(Read("docs", "ai-context", "roadmap-plans.md")), Is.Empty);
            // the release state was v0.6.1's, unchanged, until §HQ
            Assert.That(PublicationTests.MovedHQ("Latest release: `v0.6.1`"), Does.Contain("- **`v0.6.1`, Latest and immutable:**"));
        }

        // ---- the routes, the labels and the core ----

        [Test]
        public void TheRoutesAndLabels_NameRecordHG_D195_AndTheNextFreeLabels()
        {
            // (the router's rows as §HG wrote them moved unchanged to §HH; since §HH they name §HH, D196 and ER-54: V070HostedWebTests)
            Assert.That(PublicationTests.MovedHH("The router's authority map: decisions"), Does.Contain("`decisions.md` (the index of D1 to D195 and R1 to R8;"));
            Assert.That(PublicationTests.MovedHH("The router's route: `v0.7.0`"), Does.Contain("| record §HG; decisions D62, D76, D81, D83, D115, D144, D195; ER-06, ER-36, ER-38, ER-49, ER-52; `v0.4.0-beam.md` §Roles | history/releases |"));
            Assert.That(PublicationTests.MovedHH("The router's maintenance: the next labels"), Does.Contain("New records take the next free label: decisions D196, technical debt TD-91, open questions #68, validation records §HH, §HI and so on (in `history/validation/hb_v0.6.1.md`,")
                .And.Contain("engineering rules ER-54 (add its line"));
            string History = Read("docs", "ai-context", "history", "README.md");
            Assert.That(History, Does.Contain("§BA to §HR in `validation/`").And.Contain("decisions D1 to D201 and recommendations R1 to R8").And.Contain("A new record takes the next free label: §HS, §HT and so on; D202; R9; TD-94;")
                .And.Contain("| D1 to D201, R1 to R8 |")
                .And.Contain("§HG (PR #256's completion, and `v0.7.0`'s decisions and plan, D195, 2026-12-13) follows §HF; the file stays under its size recommendation."));
            Assert.That(Read("docs", "ai-context", "maintainer-procedures.md"), Does.Contain("with the next free label, §HS or later"));
            Assert.That(Read("docs", "ai-context", "open-questions.md"), Does.Not.Contain("\n| #69 |"), "no new question");
            Assert.That(Read("docs", "ai-context", "technical-debt.md"), Does.Not.Contain("| TD-94 |"), "no new item");
            // (until §HH no new engineering rule; since §HH ER-54 is PR B's, the hosted web UI's, and the only one after ER-53)
            Assert.That(Read("docs", "ai-context", "engineering-rules.md"), Does.Contain("\n### ER-54 The hosted web UI\n").And.Not.Contain("ER-55"), "ER-54 is PR B's");
        }

        [Test]
        public void TheCore_KeepsItsHeadroom_AndRecordHGHoldsTheTextItMovedFirst()
        {
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            // (as the core was after §HG's pull request; since §HH V070HostedWebTests reads it as it is)
            Assert.That(Paragraph("**The core's headroom** [V]"), Does.Contain("At `261e51c` the core was 120,800 characters (`CLAUDE.md` 44,915, the router 50,849, `current-state.md` 25,036): 5,200 below the tests' cap of 126,000")
                .And.Contain("is 122,047 after it (44,962, 51,452 and 25,633)")
                .And.Contain("3,953 below the tests' cap of 126,000, 7,953 below the policy's warning at 130,000 and 17,953 below its limit of 140,000"));
            string Record_ = Record();
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record_), Is.EqualTo(10), "§HG holds seven blocks of the current state, one of CLAUDE.md and two rows of the router");
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(7));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./\.\./CLAUDE\.md`\*\* \(").Count, Is.EqualTo(1));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(2));
            Assert.That(PublicationTests.MovedHG("The top: Last verified"), Does.StartWith("Last verified: 2026-12-13 UTC (after the Unraid Community Applications milestone's completion, §HF;"));
            Assert.That(PublicationTests.MovedHG("Repository: the validation baseline"), Does.StartWith("- The .NET validation baseline since §HF: 7,962 tests (6,122 unit,"));
            Assert.That(PublicationTests.MovedHG("The router's maintenance: the next labels"), Does.Contain("decisions D195, technical debt TD-91, open questions #68, validation records §HG, §HH and so on"));
            Assert.That(PublicationTests.MovedHG("The router's authority map: decisions"), Does.Contain("the index of D1 to D194 and R1 to R8;"));
            // each rewritten place of the current state names §HG
            // (since §HH a place it rewrote names §HH alone, and §HH keeps the line it replaced, with the records that line named)
            Assert.That(Regex.Matches(Current() + "\n" + PublicationTests.StateUntilHH(), @"(Former (text|lines|line)|former text|The full text): [^\n]*§HG\b", Loose).Count, Is.GreaterThanOrEqualTo(6));
        }
    }
}
