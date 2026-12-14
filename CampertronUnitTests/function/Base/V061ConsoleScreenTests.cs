using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // D191 and record §GU, read as files of the repository: the maintainer's finding on candidate #242 (the interactive console
    // wrote a screen again below its own message), its reproduction, cause and audit; the shared correction and the tests that
    // hold it; PR #244's completion (CI #567, the merge and its post-merge CI #568); the negative controls OS01 to OS23; candidate
    // #242 kept accepted and superseded for the release, a new candidate needed; the readiness, the plans and the current state,
    // which authorize the correction alone and no candidate, tag or publication; the routes and labels; and the core's headroom
    // with the text §GU moved out of it first. Read-only; nothing is run, fetched or written.
    public class V061ConsoleScreenTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Record() => PublicationTests.RecordGU();
        private static string Readiness() => Read("docs", "ai-context", "v0.6.1-readiness.md");
        private static string CandidatePlan() => Read("docs", "ai-context", "v0.6.1-candidate-testing.md");
        private static string Plan() => Read("docs", "ai-context", "v0.6.1-plan.md");

        // the record's own words, without the text it quotes from the core
        private static string Stated() => string.Join("\n", Record().Split('\n').Where(L => !L.StartsWith("  >", StringComparison.Ordinal)));

        // the text of a second-level section of a document, without its heading
        private static string Part(string Document, string Heading)
        {
            Match Found = Regex.Match(Document + "\n## ", "\n## " + Regex.Escape(Heading) + "\n(.*?)(?=\n## )", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "the section \"" + Heading + "\" exists");
            return Found.Groups[1].Value;
        }

        private static List<string[]> Rows(string Text, string FirstCell) =>
            Regex.Matches(Text, @"^\| *(" + FirstCell + @") *\|([^\n]*)\|[ \t]*$", RegexOptions.Multiline)
                .Select(M => new[] { M.Groups[1].Value.Trim() }.Concat(M.Groups[2].Value.Split('|').Select(C => C.Trim())).ToArray()).ToList();

        // a bold-led paragraph of §GU, by its label
        private static string Paragraph(string Label)
        {
            Match Found = Regex.Match(Record(), @"(?m)^\*\*" + Regex.Escape(Label) + @"\*\*.*?(?=\n\*\*[A-Z][^\n]*\*\* |\n\n|\z)", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, Label);
            return Found.Value;
        }

        // what no current document or §GU's own words may claim after D191, each by a rule a test case shows it sees
        internal static readonly (string What, string Pattern)[] FalseClaims =
        {
            ("candidate #242 is releasable", @"\bcandidate #242 (is|stays|remains|was) (still |now )?(release-ready|releasable|ready (for|to be) (release|released|published|tagged|the pre-tag dry run))\b|\bcandidate #242 (can|may|will) (now |still )?be (released|published|tagged)\b|\*\*Classification of `d04cddc`: ready\b"),
            ("a tag, a publication or a dispatch is authorized", @"\b(the )?(tag|tagging|publication|release|pre-tag dry run|dispatch|new candidate)( of `?v?0\.6\.1`?)? (is|are|was|has been) (now )?(authorized|approved)\b|\bauthorized (to|for) (tag|publish|release|dispatch)\w*\b|\bAuthorized now[^\n]*\b(the tag|a tag|the publication|a publication|a new candidate's dispatch|the pre-tag dry run)\b(?![^\n]*Not authorized)"),
            ("a new candidate exists", @"(?<!\bno )\bnew candidate (was|has been|is) (now )?(dispatched|created|started|made|running|accepted)\b|\b(dispatched|started|created) (a|the) new candidate\b|\bcandidate #24[3-9]\b"),
            ("the curated notes were changed", @"\b(the )?(curated )?(fragment|notes|release notes)( `[^`]*`)? (was|were|has been|have been|is|are) (now )?(changed|updated|edited|rewritten|amended)\b"),
            ("a Windows or macOS terminal ran it", @"\b(ran|run|tested|checked|passed) (on|in) (a |the )?(Windows|macOS)('s)? (terminal|console|Terminal)\b|\b(Windows|macOS) (terminals?|consoles?) (was|were) (run|tested|used)\b"),
        };

        internal static List<string> Claims(string Text) =>
            FalseClaims.Where(C => Regex.IsMatch(Text, C.Pattern, Loose)).Select(C => C.What).ToList();

        // the same rules for a text written since §GX, where candidate #245 exists (V061Candidate245Tests reads what it may say)
        internal static List<string> ClaimsSinceGX(string Text) => Claims(Text).Where(W => W != "a new candidate exists").ToList();

        private static IEnumerable<(string Name, string Text)> State() => new[]
        {
            ("current-state.md", Current()), ("v0.6.1-plan.md", Part(Plan(), "Where it stands")),
            ("v0.6.1-readiness.md", Part(Readiness(), "The console's one current screen and the release state")),
            ("v0.6.1-candidate-testing.md", Part(CandidatePlan(), "After candidate #242") + "\n" + Part(CandidatePlan(), "The gates, in order")),
            ("unraid-ca-plan.md", Part(Read("docs", "ai-context", "unraid-ca-plan.md"), "Where it stands")), ("§GU", Stated()),
        };

        // ---- D191 ----

        [Test]
        public void D191_IsRecordedIndexedAndRouted_AmendsD130AndD158_AndSupersedesCandidate242ForTheReleaseOnly()
        {
            string Index = Read("docs", "ai-context", "decisions.md");
            string Row = Index.Split('\n').Single(L => L.StartsWith("| D191 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("| D191 | The interactive console shows one current screen").And.Contain("candidate #242 stays accepted but is superseded for the release, a new candidate needed")
                .And.Contain("| 2026-12-11 | current (amends D130 and D158; supersedes candidate #242 for the release, D190) | — |").And.Contain("[D191](history/decision-log-d181.md#d191)"));
            Assert.That(Row.Length, Is.LessThanOrEqualTo(1_000));
            string Cell(string Id, int FromEnd) => Index.Split('\n').Single(L => L.StartsWith("| " + Id + " |", StringComparison.Ordinal)).Split(" | ")[^FromEnd];
            Assert.That(Cell("D130", 3), Does.EndWith("; D191 (every round after an answer drawn again)"), "D130 is changed by D191");
            Assert.That(Cell("D158", 3), Does.EndWith("; D191"), "D158 is changed by D191");
            Assert.That(Cell("D190", 4) + " | " + Cell("D190", 3), Is.EqualTo("current (the acceptance kept) | D191 (superseded for the release)"), "D190's acceptance kept");
            string Log = Read("docs", "ai-context", "history", "decision-log-d181.md");
            string D191 = Regex.Match(Log, @"\n### D191\n(.*)$", RegexOptions.Singleline).Groups[1].Value;
            Assert.That(D191, Does.Contain("(1) **The finding**").And.Contain("(2) **The cause, shared:**").And.Contain("D158's correction was correct but incomplete.")
                .And.Contain("(3) **The rule now (ER-45 amended):**").And.Contain("(4) **What it changes and keeps:**").And.Contain("no package or terminal UI is added.")
                .And.Contain("(5) **The release:** the defect blocks `v0.6.1`. Candidate #242 stays accepted as recorded (D190, its personal-test evidence kept), but it holds the defect and is superseded for the release")
                .And.Contain("is left as D190 approved it and names no console correction").And.Contain("(6) **Not authorized and not done:**")
                .And.Contain("**Evidence:** the screenshot's sequence reproduced at `d04cddc` on a deterministic terminal").And.Contain("**Stated rationale:**"));
            Assert.That(Regex.Match(Log, @"\n### D190\n(.*?)(?=\n### D191\n)", RegexOptions.Singleline).Groups[1].Value, Does.Not.Contain("D191"), "D190's record is as it was written");
            // the rule, its index line, the business rules, the architecture and the console's guide
            string Rules = Read("docs", "ai-context", "engineering-rules.md");
            Assert.That(Rules, Does.Contain("**Since D191 (the maintainer's finding on candidate #242; D130 and D158 amended) one current screen:**")
                .And.Contain("A round of the same screen goes on below (since D191 only where the terminal can't draw it again, below);")
                .And.Contain("never a cursor position, a scroll region, a saved cursor, another screen or a package.").And.Contain("with the controls OS01 to OS23 of history/validation/gu_v0.6.1.md §GU."));
            string Er45 = Read("CLAUDE.md").Split('\n').Single(L => L.StartsWith("- ER-45 ", StringComparison.Ordinal));
            Assert.That(Er45, Does.Contain("(D130: one clear, logo; D191: redrawn in place)").And.Contain("D136 Export and Import: the transfer core only, no write before a y."));
            Assert.That(Er45.Length, Is.LessThanOrEqualTo(1_000));
            Assert.That(Read("docs", "ai-context", "business-rules.md"), Does.Contain("**Since D191 (the maintainer's finding on candidate #242; D130 and D158 amended) the console shows one current screen:**"));
            Assert.That(Read("docs", "ai-context", "architecture.md"), Does.Contain("Since D191 (D130 and D158 amended) `InteractivePrompts` keeps the frame of what it wrote since the last clear"));
            Assert.That(Read("docs", "console.md"), Does.Contain("Where the terminal also reports its size, a screen you stay on is drawn again in place after each answer, with what the answer did (a result or an error) just above its question, instead of one more copy below; a message too long for that waits for Enter first."));
        }

        // ---- record §GU ----

        [Test]
        public void RecordGU_StartsItsOwnFile_WithTheStartingStateAndPr244sCompletionInFull()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "gu_v0.6.1.md");
            Assert.That(File_, Does.StartWith("# Validation records from §GU: `v0.6.1`'s console correction and release\n\n> **Historical record — not current authority.**")
                .And.Contain("\n### GU. The interactive console's one current screen (D191): the maintainer's finding on candidate #242, the audit and the shared correction, with PR #244's completion\n"));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File_), Is.LessThan(250_000));
            // every line at most 1,000 characters but the one quoted unchanged from CLAUDE.md (the documentation policy allows it)
            Assert.That(File_.Split('\n').Where(L => L.Length > 1_000), Has.All.StartWith("  > - ER-45 The interactive console (D121):"));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(Read("docs", "ai-context", "history", "validation", "gp_v0.6.1.md")), Is.LessThan(250_000), "§GP to §GT's file stays below its size");
            string Start = Paragraph("The starting state");
            foreach (string Fact in new[] { "`d04cddc56944fceafae3c22b15ccb4140a6c1884` (tree `f04591b71d443d0cfc2b1989c453f7c0e2085dae`)", "release 474459389, immutable, 17 assets",
                "`ae86ecf48123bed66cd71b4d1f485e67fd7845cedb331bc152d363e54e4728cb`", "`sha256:5d5dcad211729a990763395a4be3d97fdff3de055fdc3cdf02de4da255e94b58`",
                "`sha256:bd97611a3d33dd7b152e58b2ddbb128c8980ddb4352b482c5743a5965b8efeab`", "no `0.6.1`", "`campertron-unraid`'s `main` at `20b2584`" })
            {
                Assert.That(Start, Does.Contain(Fact), Fact);
            }
            string A = Paragraph("A. PR #244's completion");
            foreach (string Identity in new[] { "`v0.6.1/candidate-242-records-and-notes`", "`8b251f586d2d4825551d40274b2a8af5b54c5899`", "`7362a13`", "`03f12f2`", "`4b4ca48`",
                "`7b6fba67969f2e0469a23a8875211647b36819ff`", "CI #567 (48779442599, `pull_request`, on `7b6fba6`, attempt 1, 2026-12-11 from 12:07:42 to 12:18:09 UTC)", "149963702230", "149963701665",
                "No Release dry run ran for it", "merged on 2026-12-11 at 12:18:49 UTC as `d04cddc56944fceafae3c22b15ccb4140a6c1884`", "tree `f04591b71d443d0cfc2b1989c453f7c0e2085dae`, the tested head's tree",
                "CI #568 (48781179188, `push`, on `d04cddc`, attempt 1, 2026-12-11 from 12:18:52 to 12:29:32 UTC)", "149969717168", "149969716766", "Nothing was rerun." })
            {
                Assert.That(A, Does.Contain(Identity), Identity);
            }
            // the reproduction: what was run before the correction, and what was not
            string B = Paragraph("B. The finding and its reproduction");
            Assert.That(B, Does.Contain("\"The cache folder does not exist yet, so nothing can be searched here. CampertronConsole --classic, or the desktop app, creates it.\"")
                .And.Contain("Reproduced at `d04cddc` on the real terminal class").And.Contain("four copies of the Results choices below each other and the message three times")
                .And.Contain("The built console on a pseudo-terminal was run only after the correction (H), not at `d04cddc`."));
            string C = Paragraph("C. The root cause");
            for (int Question = 1; Question <= 12; Question++)
            {
                Assert.That(Regex.IsMatch(C, @"(?m)^(\d+\. [^\n]*; )?" + Question + @"\. "), Is.True, "the instruction's question " + Question);
            }
            Assert.That(C, Does.Contain("11. D158's correction was correct but incomplete"));
        }

        [Test]
        public void RecordGU_HoldsTheAudit_TheSharedCorrection_TheTerminals_TheTests_AndTheEvidencesLimits()
        {
            string Record_ = Stated();
            Assert.That(Record_, Does.Contain("- **Every round of a screen after an answer went on below the last copy:**").And.Contain("- **Every question asked again wrote its reason and the whole question again below:**")
                .And.Contain("- **Loops that asked again without a round:**").And.Contain("- **Correct before, and kept:**").And.Contain("- **Not a defect, kept:**"));
            Assert.That(Paragraph("E. The shared correction"), Does.Contain("bounded at `MaxFrame` (5,000 entries)").And.Contain("never a secret's text")
                .And.Contain("No word was added or changed").And.Contain("no package, no cursor position, scroll region or saved cursor").And.Contain("18 files, 1,381 insertions, 141 deletions"));
            foreach (string Terminal in new[] { "- **A terminal that can draw again**", "- **Short** (30 by 8)", "- **Without color** (`NO_COLOR`)", "- **No size reported**",
                "- **Dumb, no TERM, redirected output**: not one control sequence", "- **The arrows and the numbers**", "- **Linux x64**", "- **Windows and macOS: not run.**",
                "- **What a terminal keeps** (an inference, not run here)", "- **A transient, kept:**" })
            {
                Assert.That(Record_, Does.Contain(Terminal), Terminal);
            }
            Assert.That(Record_, Does.Contain("never ESC [ 3 J, so the scrollback is never erased"));
            string H = Paragraph("H. The tests");
            Assert.That(H, Does.Contain("`InteractiveOneScreenTests` (11 tests, 18 cases)").And.Contain("`ConsoleRedrawProcessTests.D191_ResultsStartSearchWithTheCacheFolderMissing` (2 cases, Linux)")
                .And.Contain("10 of `InteractiveOneScreenTests`' other 15 cases failed").And.Contain("The pseudo-terminal test was not run at `d04cddc`."));
            Assert.That(Paragraph("I. Candidate #242"), Does.Contain("so it holds the defect. It stays accepted as recorded (D190, §GT)").And.Contain("it is superseded for the release, and a new candidate is needed")
                .And.Contain("The curated fragment (`.github/release-notes/v0.6.1.md`) is unchanged and names no console correction"));
            Assert.That(Paragraph("J. The evidence's limits"), Does.Contain("everything above ran on one Linux x64 computer").And.Contain("No Windows console, Windows Terminal, macOS Terminal or screen reader was run, and no person has used the corrected console yet"));
            Assert.That(Paragraph("Where `v0.6.1` stands"), Does.Contain("Nothing of `v0.6.1` is tagged, released or published; GHCR has no `0.6.1`;").And.Contain("No workflow was dispatched by hand and none was rerun."));
            Assert.That(Record_, Does.Contain("what happened to this pull request afterwards is owed to the next record (§GV)").And.Contain("to the next record (§GV); Microsoft 365 Copilot's review;"));
            Assert.That(Claims(Record_), Is.Empty, "§GU claims nothing the rules refuse");
            // the tests the record names exist under those names, the four of D158's renamed
            string Interactive = DocumentationTests.Repo("CampertronUnitTests", "function", "Interactive");
            string OneScreen = File.ReadAllText(Path.Combine(Interactive, "InteractiveOneScreenTests.cs"));
            Assert.That(Regex.Matches(OneScreen, @"\bpublic void D191_\w+\(").Count, Is.EqualTo(11));
            Assert.That(Regex.Matches(OneScreen, @"\[TestCase\(").Count + Regex.Matches(OneScreen, @"\[Test\]").Count, Is.EqualTo(18));
            Assert.That(File.Exists(Path.Combine(Interactive, "VirtualTerminal.cs")) && File.Exists(Path.Combine(Interactive, "ScreenSession.cs")), Is.True);
            string Redraws = File.ReadAllText(Path.Combine(Interactive, "InteractiveSearchesTests.Redraw.cs")) + File.ReadAllText(Path.Combine(Interactive, "InteractiveTransferTests.Redraw.cs"));
            foreach (string Name in new[] { "EachRoundOfTheDays_IsDrawnWhole_OnceEach_AndDoneDrawsTheFormAgain", "AFiltersValuesAndList_AreDrawnWholePerRound_WithTheFormsMessage_AndEachDoneDrawsTheScreenAbove",
                "TheCampground_IsDrawnWholePerRound_WithTheFormsMessage_AndAFindThatMatchedNothingStaysOnIt", "AnInvalidNumber_DrawsTheScreenAgain_WithWhyItIsAskedAgain_AndOneCopyOfTheChoices" })
            {
                Assert.That(Redraws, Does.Contain("public void D191_" + Name + "()").And.Not.Contain("D158_" + Name), Name);
            }
            Assert.That(Read("CampertronWebTests", "ConsoleRedrawProcessTests.cs"), Does.Contain("public void D191_ResultsStartSearchWithTheCacheFolderMissing(string Term)"));
        }

        [Test]
        public void TheNegativeControls_AreTheInstructionsTwentyThree_EachDetectedAndRestored()
        {
            List<string[]> Controls = Rows(Record(), @"OS\d{2}");
            Assert.That(Controls.Select(C => C[0]), Is.EqualTo(Enumerable.Range(1, 23).Select(N => "OS" + N.ToString("00", System.Globalization.CultureInfo.InvariantCulture))));
            Assert.That(Controls.Select(C => C[3]), Has.All.Match(@"^detected: \d+ of \d+ failed, among them `[^`]+`; restored$"));
            Assert.That(Controls.Select(C => C[2]), Has.All.Not.Empty);
            Assert.That(Stated(), Does.Contain("All twenty-three were detected.").And.Contain("none committed"));
        }

        // ---- the readiness, the plans and the current state ----

        [Test]
        public void TheReadinessAndThePlans_ClassifyD04cddcOnce_AndSupersedeCandidate242ForTheRelease()
        {
            string Assessment = Readiness();
            string Section = Part(Assessment, "The console's one current screen and the release state");
            // (until §GW d04cddc was classified first; since §GW 789f199, TD-89, is: V061BrowserHarnessTests; since §GY 9f11240, TD-90,
            // is: V061BeamTimingTests; since §GZ ca803a2, TD-90 resolved, is: V061Td90ResolvedTests)
            Assert.That(Regex.Matches(Assessment, @"\*\*Classification of `([0-9a-f]{7})`: ([^*]+)\.\*\*").Select(M => M.Groups[1].Value).Take(4), Is.EqualTo(new[] { "ca803a2", "9f11240", "789f199", "d04cddc" }), "the current classification is read first");
            Assert.That(Regex.Matches(Section, @"\*\*Classification of `([0-9a-f]{7})`: ([^*]+)\.\*\*").Select(M => M.Groups[1].Value + ": " + M.Groups[2].Value),
                Is.EqualTo(new[] { "d04cddc: not releasable, because candidate #242 and its commit hold the console's defect" }));
            Assert.That(Assessment, Does.Contain("**Superseded in part a fourth time** (2026-12-11, D191, record §GU)"));
            Assert.That(Section, Does.Contain("It recommends; it authorizes nothing.").And.Contain("No candidate of it exists.").And.Contain("None is authorized by this assessment or by D191.")
                .And.Contain("**Candidate #242** stays accepted as recorded (D190, record §GT), with its automated validation and the maintainer's personal-test evidence kept; it holds the defect, so it is superseded for the release."));
            // candidate #242's section and classification stay as D190 wrote them
            Assert.That(Part(Assessment, "Candidate #242 and the release state"), Does.Contain("**Classification of `8b251f5`: ready for the separately approved pre-tag dry run.**"));
            string After = Part(CandidatePlan(), "After candidate #242");
            Assert.That(After, Does.Contain("**Since D191 (record §GU) candidate #242 is superseded for the release.**").And.Contain("The gates G2 to G7 below start again for it, each with its own approval;"));
            List<string[]> Gates = Rows(Part(CandidatePlan(), "The gates, in order"), @"G\d{1,2}");
            Assert.That(Gates.Select(G => G[0]), Is.EqualTo(Enumerable.Range(1, 15).Select(N => "G" + N)));
            // (until §GV "§GT's and §GU's pending"; since §GV the wording correction's report too: V061WordingTests)
            // (until §GX G2 to G5 started again for a new candidate, "again, not approved" and "again, owed"; since §GX candidate #245's,
            // V061Candidate245Tests)
            // (since §GY to §GY's)
            Assert.That(Gates[0][2], Does.Contain("§GT's to §HB's pending"), "G1 (until §GZ to §GY's, until §HA to §GZ's)");
            Assert.That(Gates[1][2], Does.StartWith("**done for candidate #245**").And.EndWith("for candidate #242 done: Release dry run #242 on `8b251f5`"), "G2, a new candidate's dispatch");
            Assert.That(Gates[2][2], Does.StartWith("**passed for candidate #245**"), "G3");
            Assert.That(Gates[3][2], Does.StartWith("**passed for candidate #245**"), "G4 (until §HA the maintainer's)");
            Assert.That(Gates[4][2], Does.StartWith("**done for candidate #245**").And.Contain("superseded for the release (D191, record §GU)"), "G5");
            Assert.That(Gates[6][2], Does.StartWith("**passed**: Release dry run #246 (48970229747) on `72b4f3d`"), "G7, the pre-tag dry run: until §GX after a new candidate's acceptance; since §GY also TD-90's trigger; since §HA authorized (D193); since §HB passed");
            UnraidMilestoneCompleteTests.G11ToG15Done(Gates.Skip(10).Select(G => G[2]), "G11 to G15 (until §HB G8 to G15; since §HB G8 and G9 done; since §HD G10's site part approved); since §HF each done");
            string Stands = Part(Plan(), "Where it stands");
            Assert.That(Stands, Does.Contain("- **The interactive console's one current screen is corrected, and candidate #242 is superseded for the release** (2026-12-11, D191, §GU; inside step 4)")
                // (as §GU wrote the next step it held until §GV; since §GV the review of the wording correction first)
                .And.Contain("Until §GV it was the review of the console correction's report (§GU) and a dispatch after PR #245;"));
            Assert.That(Part(Read("docs", "ai-context", "unraid-ca-plan.md"), "Where it stands"), Does.Contain("and since §GU superseded for the release by the interactive console's defect (D191), a new candidate needed; nothing of it published."));
            // the fragment as D190 approved it until §GV; since D192, by the maintainer's instruction, it names the console's one current
            // screen (V061WordingTests), and still no decision
            Assert.That(Read(".github", "release-notes", "v0.6.1.md"), Does.Not.Contain("D191").And.Contain("- **The interactive console keeps one current screen.**"), "since §GV the fragment names it");
            foreach ((string Name, string Text) in State().Where(T => T.Name != "§GU"))
            {
                Assert.That(Regex.Matches(V061ReadinessTests.WithoutG8(Text), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, Name);
                Assert.That(ClaimsSinceGX(V061ReadinessTests.WithoutG8(Text)), Is.Empty, Name);
            }
        }

        [Test]
        public void TheCurrentState_SaysTheCorrection_AuthorizesItAlone_AndNextANewCandidate()
        {
            string Now = Current();
            // the lines as the current state said them from §GU until D192, moved unchanged to §GV (the state since: V061WordingTests)
            Assert.That(PublicationTests.MovedGV("The top: Last verified"), Does.Contain("Last verified: 2026-12-11 UTC (after D191's console correction, §GU; earlier ones: §GT back to §DE; former text: §GU)."));
            Assert.That(PublicationTests.MovedGV("Repository: `master`"), Does.Contain("D189's Send destination (§GQ), its curated notes (§GT) and D191's console correction (§GU)."));
            string Position = Part(Now, "Roadmap position");
            // (until §GX "a new candidate is needed", moved unchanged there; since §GX candidate #245, V061Candidate245Tests)
            Assert.That(PublicationTests.MovedGX("Roadmap position: candidate #242"), Does.Contain("  **Candidate #242 is accepted with its personal tests' limits (D190, §GT) and superseded for the release** (D191, §GU; `v0.6.1-readiness.md`): it holds the console's defect, corrected on `master` by PR #245; a new candidate is needed."));
            // (from §GX until §HA, moved unchanged to §HA; since §HA candidate #245 is accepted, D193)
            Assert.That(PublicationTests.MovedHA("Roadmap position: the candidates"), Does.Contain("  **Candidate #242 is accepted with its personal tests' limits (D190, §GT) and superseded for the release** (D191, §GU; `v0.6.1-readiness.md`); candidate #245 (§GX) holds every correction and passed its automated validation."));
            // (from §HA until §HB, moved unchanged to §HB; since §HB "Candidate #245 was accepted", beside the publication)
            Assert.That(PublicationTests.MovedHB("Roadmap position: the Unraid milestone, `v0.6.1` and its candidate"), Does.Contain("  **Candidate #245 is accepted** (D193, §HA): validated (§GX), its personal tests reported passed. Candidate #242 is superseded (D191)."));
            // (from §HB until §HM, moved unchanged to §HM; since §HM the publication's line names it)
            Assert.That(PublicationTests.MovedHM("Roadmap position: `v0.6.1` published, its candidate and publication"), Does.Contain("  **Candidate #245 was accepted** (D193, §HA)"));
            Assert.That(Position, Does.Contain("by candidate #245 (D193, §HA)"));
            string[] Lines = PublicationTests.MovedGV("Roadmap position: authorized now").Split('\n').Concat(PublicationTests.MovedGV("Roadmap position: not authorized").Split('\n')).ToArray();
            string Authorized = Lines.Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal));
            Assert.That(Authorized, Is.EqualTo("- Authorized now (the maintainer's instruction of 2026-12-11 UTC, D191): this correction's pull request alone (the interactive console's one current screen, its tests, record §GU, the status corrections), with its checks, merge, post-merge check and cleanup; then stop for Microsoft 365 Copilot's review."));
            Assert.That(Regex.IsMatch(Authorized, @"\b(tag|publication|publish\w*|GHCR|dispatch\w*|deploy\w*|rerun|candidate)\b", Loose), Is.False, "the authorized line names the correction only");
            string NotAuthorized = Lines.Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "a manual dispatch", "another candidate", "the pre-tag dry run", "a rerun", "more personal testing", "a tag", "a release", "a publication", "a GHCR tag's move",
                "a site change or deployment", "the README's publication-time edits", "a change of the curated notes", "any other product change", "a Dockerfile, workflow, release-policy or README change",
                "a change of `campertron-unraid`", "of the Unraid server, of the portal or of the GitHub App", "Validate or Scan", "a submission", "a forum post", "`v0.7.0` or later work", "an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            // (until §GX a new candidate and its gates, moved unchanged to §GX; since §GX candidate #245's later gates)
            Assert.That(PublicationTests.MovedGX("Roadmap position: authorized now"), Does.Contain("- Next: this pull request's post-merge CI and Microsoft 365 Copilot's review of its report; then a new candidate and its gates, each with its own approval (`v0.6.1-candidate-testing.md` §After candidate #242, §The gates, in order)."));
            // (from §GX until §HA candidate #245's later gates, moved unchanged to §HA; since §HA the pre-tag dry run, D193)
            Assert.That(PublicationTests.MovedHA("Roadmap position: authorized now"), Does.Contain("- Next: this pull request's post-merge CI and Microsoft 365 Copilot's review of its report; then candidate #245's later gates, each with its own approval (`v0.6.1-candidate-testing.md` §Candidate #245, §The gates, in order)."));
            // (from §HA until §HB, moved unchanged to §HB)
            Assert.That(PublicationTests.MovedHB("Roadmap position: authorized now, not authorized and next"), Does.Contain("- Next: the pre-tag dry run (G7) on this pull request's merge and Microsoft 365 Copilot's review; then the tag (G8) and the later gates, each with its own approval (`v0.6.1-candidate-testing.md` §The gates, in order)."));
            // (as the blocker said it from §GU until §GW, which keeps it; since §GW TD-89 also blocks a new candidate's dispatch)
            Assert.That(PublicationTests.MovedGW("Release blockers: `v0.6.1`"), Does.StartWith("- `v0.6.1`: D191's console defect blocked it and is corrected on `master` by PR #245 (§GU); candidate #242, accepted (D190), holds it and is superseded for the release, so a new candidate is needed. Its dispatch, pre-tag dry run, tag and publication each need their own approval."));
            Assert.That(PublicationTests.MovedGX("Release blockers: `v0.6.1`"), Does.Contain("- `v0.6.1`: D191's console defect blocked it and is corrected on `master` by PR #245 (§GU); candidate #242, accepted (D190), holds it and is superseded for the release, so a new candidate is needed.")
                .And.Contain("Its dispatch, pre-tag dry run, tag and publication each need their own approval."));
            string Changes = PublicationTests.ChangesSinceV060UntilHB();
            Assert.That(Changes, Does.Contain("PR #244 (`7b6fba6`, merged as `d04cddc`); §GT.")
                .And.Contain("- **`v0.6.1`'s interactive console: one current screen** (D191; candidate #242 superseded for the release, PR #244's completion; the library, tests and documents): PR #245 (`9feec80`, merged as `62abeec`); §GU."));
            Assert.That(PublicationTests.MovedGV("§Changes on `master` since `v0.6.0`: the line of PR #245"), Is.EqualTo("- **`v0.6.1`'s interactive console: one current screen** (D191; candidate #242 superseded for the release, PR #244's completion; the library, tests and documents): PR #245; §GU."));
            Assert.That(PublicationTests.MovedGV("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("PR #243's in §GT; PR #244's in §GU; PR #245's is owed to the next record."));
            Assert.That(PublicationTests.MovedGV("Open risks: seen on Linux only"), Does.Contain("D166's start, D167's order and D191's one current screen;"));
            // (until §HB, which moved the section at `v0.6.1`'s publication; V061PublicationTests reads it since)
            Assert.That(PublicationTests.StateUntilHB(), Does.Contain("- **`v0.6.0`, Latest and immutable:**").And.Not.Contain("`v0.6.1`, Latest").And.Not.Contain("v0.6.1` is published").And.Not.Contain("Tag `v0.6.1`"));
            Assert.That(Regex.Matches(V061ReadinessTests.WithoutG8(Position), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
            Assert.That(Regex.Matches(string.Join("\n", Lines), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "as §GU wrote it");
            Assert.That(ClaimsSinceGX(V061ReadinessTests.WithoutG8(Now)), Is.Empty, "since §GX candidate #245 exists");
            Assert.That(Claims(string.Join("\n", Lines)), Is.Empty, "as §GU wrote it");
        }

        // ---- the routes, the labels and the core ----

        [Test]
        public void TheRoutesAndLabels_NameRecordGU_D191_AndTheNextFreeLabels()
        {
            string Router = Read("docs", "ai-context", "README.md");
            Assert.That(Router, Does.Contain("records §Y, §AL, §DO (the interactive console, D121), §GU (its one current screen, D191) | business-rules-gui |")
                .And.Contain("TD-88 (resolved, §GT); TD-89 (resolved, §GX); D191 (§GU);"), "until §GX TD-89 open, §GW");
            // the rows as §GU wrote them, moved unchanged to §GV; since §GV the ranges end there and the labels follow it (V061WordingTests)
            Assert.That(PublicationTests.MovedGV("The router's authority map: `v0.6.1`"), Does.Contain("candidate #242's acceptance and its curated notes (D190), D191; its evidence: records §GM to §GU |"));
            Assert.That(PublicationTests.MovedGV("The router's task routing: Release operation"), Does.Contain("records §GT (D190), §GU (D191);"));
            Assert.That(PublicationTests.MovedGV("The router's task routing: `v0.6.1`"), Does.Contain("candidate #242; D191) |").And.Contain("records §GM to §GU (each named in `v0.6.1-plan.md` §Where it stands); decisions D148, D150, D151, D154, D184, D187 to D191;"));
            Assert.That(PublicationTests.MovedGV("The router's authority map: decisions"), Does.Contain("`decisions.md` (the index of D1 to D191 and R1 to R8;"));
            Assert.That(PublicationTests.MovedGV("The router's maintenance: the next labels"), Does.Contain("New records take the next free label: decisions D192, technical debt TD-89, open questions #68, validation records §GV, §GW and so on (in `history/validation/gu_v0.6.1.md`, started when `gp_v0.6.1.md` neared its size recommendation;"));
            string History = Read("docs", "ai-context", "history", "README.md");
            Assert.That(History, Does.Contain("| §GU to §HA | `validation/gu_v0.6.1.md`")
                .And.Contain("| §GU, with the text moved from `../current-state.md` and `../README.md` (the router) and the `CLAUDE.md` line it replaced"));
            // (until §GV the file ended with §GU; since §GV it follows §GU in the same file)
            string File_ = Read("docs", "ai-context", "history", "validation", "gu_v0.6.1.md");
            Assert.That(File_.IndexOf("\n### GV.", StringComparison.Ordinal), Is.GreaterThan(File_.IndexOf("\n### GU.", StringComparison.Ordinal)));
            string Index = Read("docs", "ai-context", "decisions.md");
            Assert.That(Index, Does.Contain("| D191 |"), "since §GV D192 is the last (V061WordingTests)");
        }

        [Test]
        public void TheCore_KeepsItsHeadroom_AndRecordGUHoldsTheTextItMovedFirst()
        {
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            string Number(int N) => N.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            string Record_ = Record();
            string First = Record_.Split('\n').Single(L => L.StartsWith("**The core's headroom, first** [V]:", StringComparison.Ordinal));
            Assert.That(First, Does.Contain("At `d04cddc` the core was 122,131 characters (`CLAUDE.md` 44,812, the router 49,894, `current-state.md` 27,425): 3,869 below the tests' cap of 126,000, 7,869 below the policy's warning at 130,000 and 17,869 below its limit of 140,000."));
            string After = Record_.Split('\n').Single(L => L.StartsWith("**The core's headroom, after** [V]:", StringComparison.Ordinal));
            // the core as §GU left it at `62abeec`; since §GV the core's own numbers are V061WordingTests'
            Assert.That(After, Does.Contain("is 122,084 after it (44,812, 49,967 and 27,305): 3,916 below the tests' cap of 126,000, 7,916 below the policy's warning at 130,000 and 17,916 below its limit of 140,000"));
            Assert.That(Number(Total), Is.Not.Empty);
            // the blocks it moved first are the text it says, each with its line, bytes and SHA-256 as it stood at d04cddc
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record_), Is.EqualTo(18), "§GU holds twelve blocks of the current state, five rows of the router and one line of CLAUDE.md");
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(12));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(5));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./\.\./CLAUDE\.md`\*\* \(").Count, Is.EqualTo(1));
            Assert.That(PublicationTests.MovedGU("The invariant index: ER-45"), Does.StartWith("- ER-45 The interactive console (D121):").And.Contain("(D130: one clear, logo; D158: a toggle redraws)").And.Not.Contain("D191"));
            Assert.That(PublicationTests.MovedGU("Repository: the validation baseline"), Does.StartWith("- The .NET validation baseline since §GT: 7,691 tests (5,856 unit, 880 GUI, 955 web;"));
            // (since §HH a place it rewrote names §HH alone, and §HH keeps the line it replaced, with the records that line named)
            Assert.That(Regex.Matches(Current() + "\n" + PublicationTests.StateUntilHH() + "\n" + PublicationTests.StateUntilHK(), @"(Former (text|lines|line)|former text|The full text|the full list): [^\n]*§G[U-Z]\b", Loose).Count, Is.GreaterThanOrEqualTo(10), "each rewritten place names §GU or, since, a later record");
            foreach (string Document in new[] { "v0.6.1-readiness.md", "v0.6.1-candidate-testing.md", "v0.6.1-plan.md", "unraid-ca-plan.md" })
            {
                Assert.That(Read("docs", "ai-context", Document).Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), Document);
            }
        }

        // ---- the rules see what they are for ----

        [TestCase("Candidate #242 is release-ready.", "candidate #242 is releasable")]
        [TestCase("Candidate #242 stays ready for the pre-tag dry run.", "candidate #242 is releasable")]
        [TestCase("Candidate #242 can now be released.", "candidate #242 is releasable")]
        [TestCase("**Classification of `d04cddc`: ready for the separately approved pre-tag dry run.**", "candidate #242 is releasable")]
        [TestCase("The tag is authorized.", "a tag, a publication or a dispatch is authorized")]
        [TestCase("The publication of `v0.6.1` is approved.", "a tag, a publication or a dispatch is authorized")]
        [TestCase("- Authorized now (D191): this correction and the tag `v0.6.1`, then stop.", "a tag, a publication or a dispatch is authorized")]
        [TestCase("A new candidate was dispatched from `master`.", "a new candidate exists")]
        [TestCase("Candidate #243 passed its validation.", "a new candidate exists")]
        [TestCase("The curated notes were updated to name the console.", "the curated notes were changed")]
        [TestCase("The correction passed on a Windows terminal.", "a Windows or macOS terminal ran it")]
        [TestCase("macOS terminals were tested by hand.", "a Windows or macOS terminal ran it")]
        public void TheRules_SeeWhatTheyAreFor(string Sentence, string What)
        {
            Assert.That(Claims(Sentence), Does.Contain(What));
        }

        [TestCase("Candidate #242 stays accepted as recorded (D190, record §GT); it holds the defect, so it is superseded for the release.")]
        [TestCase("**Classification of `d04cddc`: not releasable, because candidate #242 and its commit hold the console's defect.**")]
        [TestCase("None is authorized by this assessment or by D191.")]
        [TestCase("A new candidate is needed: a Release dry run on `master`'s commit after PR #245.")]
        [TestCase("The curated fragment (`.github/release-notes/v0.6.1.md`) is unchanged and names no console correction.")]
        [TestCase("No Windows console, Windows Terminal, macOS Terminal or screen reader was run.")]
        [TestCase("All of it on Linux x64; Windows and macOS terminals were not run.")]
        [TestCase("  Not authorized and not begun: a manual dispatch, another candidate, the pre-tag dry run, a rerun, a tag, a release, a publication.")]
        public void TheRules_LetWhatTheRecordsTrulySayPass(string Sentence)
        {
            Assert.That(Claims(Sentence), Is.Empty);
        }
    }
}
