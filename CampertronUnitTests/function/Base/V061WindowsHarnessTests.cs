using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // TD-88 and record §GS, read as files of the repository: PR #242's post-merge CI #563 failed one Windows test at attempt 1, a
    // race of the test's own helper after the receiver had rightly refused a broken message and closed; it was not rerun. TD-88 is
    // open, names no product defect and blocks a new candidate's dispatch until a tests-only correction is merged and its own
    // post-merge CI passes in both jobs at attempt 1; record §GS holds PR #242's completion, CI #563, the investigation, the
    // correction, its controls and the text it moved out of the core; the current state, the readiness and the plans say so and
    // claim nothing gated; and the core keeps its headroom. Since D190 (record §GT) TD-88 is resolved and its record history: what
    // this class read as current until §GT it reads where §GT moved it (`PublicationTests.MovedGT`, `history/technical-debt.md`),
    // and "TD-88 is resolved" is a false claim only of the text written before §GT. Read-only; nothing is run, fetched or written.
    public class V061WindowsHarnessTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Debt() => Read("docs", "ai-context", "technical-debt.md");
        private static string Record() => PublicationTests.RecordGS();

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

        // what no current document or record of TD-88 may claim (the instruction's controls 11 to 17), each by a rule a sentence
        // that says it is seen by
        internal static readonly (string What, string Pattern)[] FalseClaims =
        {
            ("CI #563 passed", @"\bCI #563 (passed|succeeded|is green|was green)\b|\bCI #563\b[^.\n]*\b(its|the) Windows job (passed|succeeded)\b"),
            ("TD-88 is a product defect", @"\bTD-88 (is|was) a (product|library|protocol|Beam) (defect|bug)\b|(?<!\bno )\bproduct defect (is|was) (proven|found|shown)\b|\bthe receiver (is|was) (wrong|at fault|defective)\b"),
            ("TD-88 is resolved", @"\bTD-88 (is|was|has been) (now )?(resolved|closed|fixed)\b|^\| TD-88 \|[^\n]*\| (resolved|closed) \|"),
            ("CI #563 was rerun", @"\bCI #563 (was|has been|is) (now )?(re-?run|retried|re-?attempted|run again)\b|\b(reran|re-ran|retried) CI #563\b|\bCI #563\b[^.\n]*\battempt 2\b"),
            ("CB02 is met on 403966f", @"\bCB02 (is|was) (now )?(met|satisfied|passed) on `?403966f|\b403966f`? (meets|met|satisfies|satisfied) (it|CB02)\b"),
            ("the Windows coverage was dropped", @"\b(was|is|were|are) (now )?(skipped|excluded|ignored) on Windows\b|\bWindows job (is|was) (now )?(made )?(optional|not required)\b"),
        };

        private static List<string> Claims(string Text) =>
            FalseClaims.Where(C => Regex.IsMatch(Text, C.Pattern, Loose)).Select(C => C.What).ToList();

        // the same rules for a text written since §GT, where TD-88 is resolved (D190)
        private static List<string> ClaimsSinceGT(string Text) => Claims(Text).Where(W => W != "TD-88 is resolved").ToList();

        private static IEnumerable<(string Name, string Text)> State() => new[]
        {
            ("current-state.md", Current()), ("technical-debt.md", Debt()), ("v0.6.1-plan.md", Read("docs", "ai-context", "v0.6.1-plan.md")),
            ("v0.6.1-readiness.md", Read("docs", "ai-context", "v0.6.1-readiness.md")), ("v0.6.1-candidate-testing.md", Read("docs", "ai-context", "v0.6.1-candidate-testing.md")), ("§GS", Record()),
        };

        // ---- TD-88 ----

        [Test]
        public void TechnicalDebt88_WasAHarnessRace_NoProductDefect_AndSinceGTIsResolved_WithItsRecordHistory()
        {
            string Debt_ = Debt();
            // (until §GW TD-01 to TD-88; since §GW TD-89 too, V061BrowserHarnessTests)
            Assert.That(Debt_, Does.Contain("the current authority for the technical debt TD-01 to TD-100:"));
            string[] Row = Rows(Debt_, "TD-88").Single();
            Assert.That(Row[1], Does.Contain("`BeamListenerPolicyTests.Cut`").And.Contain("`SocketException` 10054").And.Contain("PR #242's post-merge CI #563 at attempt 1").And.Contain("the same tree passed in CI #562"));
            // until §GT: open, a trigger, blocking a new candidate's dispatch, its record current; since §GT resolved (V061CandidateAcceptanceTests)
            Assert.That(Row[2], Does.StartWith("resolved (§GT, 2026-12-11; tests only)").And.Contain("no product, library, workflow or release-policy file changed"));
            Assert.That(Row[3], Is.EqualTo("resolved"), "the status");
            Assert.That(Row[5], Is.EqualTo("no"), "it blocks nothing since §GT");
            Assert.That(Row[8], Is.EqualTo("[TD-88](history/technical-debt.md#td-88)"), "its record is history since §GT");
            Assert.That(Part(Debt_, "Found by PR #242's post-merge CI #563 (2026-12-10, §GS)").Trim(), Is.EqualTo("Resolved or closed items of this section: TD-88 (`history/technical-debt.md`)."));
            // the record as §GS wrote it, moved unchanged to the history with its disposition after it
            string Moved = Regex.Match(Read("docs", "ai-context", "history", "technical-debt.md"), @"\n### TD-88\n(.*?)(?=\n## |\n### |$)", RegexOptions.Singleline).Groups[1].Value;
            int Disposition = Moved.IndexOf("**Disposition:** resolved (§GT", StringComparison.Ordinal);
            Assert.That(Disposition, Is.GreaterThan(0));
            string Section = Moved[..Disposition];
            foreach (string Fact in new[] { "CI #563 (run 48633331761, `push`, on PR #242's merge `403966f`, attempt 1)", "failed its Windows job (job 149462861850) in one test",
                "`CampertronUnitTests.function.Beam.Network.BeamListenerPolicyTests.ABrokenOrPartialMessage_CountsAsAConnection_NeverAsAFailedProof_AndHoldsOnlyItsOwnSlot`",
                "`System.Net.Sockets.SocketException : An existing connection was forcibly closed by the remote host.`", "CI #562 (48630702855, `pull_request`) had passed the same test in 19 ms on the same tree",
                "The receiver behaved as its rules say (ER-49)", "No product defect is proven", "CI #563 was not rerun", "The correction is tests only (PR #243, §GS)",
                "It stays open until PR #243 is merged and its post-merge CI passes in both jobs at attempt 1 with the test run on Windows; until then CB02 is not met on any commit and a candidate's dispatch stays blocked." })
            {
                Assert.That(Section, Does.Contain(Fact), Fact);
            }
            Assert.That(Claims(Section), Is.Empty, "the record as it was open");
            Assert.That(ClaimsSinceGT(Moved[Disposition..] + "\n" + string.Join("|", Row)), Is.Empty, "its disposition and row since §GT");
        }

        // ---- record §GS ----

        [Test]
        public void RecordGS_HoldsPr242sCompletion_Ci563sFailure_TheInvestigation_TheCorrection_AndTheControls()
        {
            string Record_ = Record();
            foreach (string Identity in new[] { "575e80bf733bcc35598c30476799628a96b04f0f", "e8f2d16a2b25e04b0e4f9af9b2a80224433a420c", "ad2d121a880ea8da413f5b268dbd09ed8d814bb6",
                "d973994fa6c234c63f7409e32bed6906d8223b69", "CI #562 (48630702855,", "6513994c4098573ad5b10f33e7df4b3f861b3348", "403966f00fa0a982bbcef64d822335ed3cff765f",
                "453a351e3d724f55cf0d706445f62e8abde8b34a", "CI #563 (48633331761,", "149462861142", "149462861850", "149453545347", "149453545891", "c855c028e96e0019a19f168ed113722c5e1b3378" })
            {
                Assert.That(Record_, Does.Contain(Identity), Identity);
            }
            // CI #563: one test, the exact exception, the same tree green in #562, not rerun
            Assert.That(Record_, Does.Contain("\"Total 1925: passed 1861, failed 1, not executed 0\"").And.Contain("\"Total 1925: passed 1862, failed 0\"")
                .And.Contain("`System.Net.Sockets.SocketException : An existing connection was forcibly closed by the remote host.`, thrown at `Socket.Shutdown(SocketShutdown how)`")
                .And.Contain("CI #563 was not rerun, and nothing was dispatched")
                .And.Contain("CB02 (\"both jobs green, attempt 1\") is not met on it, and a new candidate's dispatch is blocked."));
            // the investigation answers each question
            foreach (string Answer in new[] { "- **What threw:**", "- **The receiver's state:**", "- **Why only Windows:**", "- **Which errors are the peer's end:**", "- **The existing rule:**",
                "- **Why #562 passed and #563 failed:**", "- **Its history:**", "[I] macOS takes .NET's same Unix path; not run." })
            {
                Assert.That(Record_, Does.Contain(Answer), Answer);
            }
            Assert.That(Record_, Does.Contain("No product, library, web, console, GUI, Dockerfile, workflow or release-policy file changed;"));
            // the controls: twenty, each detected, none committed
            List<string[]> Controls = Rows(Record_, @"WR\d{2}");
            Assert.That(Controls.Select(Row => Row[0]), Is.EqualTo(Enumerable.Range(1, 20).Select(N => "WR" + N.ToString("00", System.Globalization.CultureInfo.InvariantCulture))));
            Assert.That(Controls.Select(Row => Row[3]), Is.All.StartWith("detected"));
            Assert.That(Record_, Does.Contain("each mutation restored and the file's SHA-256 checked against the branch's; none was committed"));
            // nothing a session must not keep: no pairing or setup code, no address
            Assert.That(Regex.IsMatch(Record_, "[A-Z2-9]{4}-[A-Z2-9]{4}-[A-Z2-9]{4}"), Is.False, "no code");
            Assert.That(Regex.Matches(Record_, @"(?<![\d.])(\d{1,3}\.){3}\d{1,3}(?![\d.])").Select(M => M.Value).Distinct(), Is.SubsetOf(new[] { "127.0.0.1", "0.0.0.0" }), "no address but loopback's and the wildcard");
            Assert.That(Claims(Record_), Is.Empty);
            Assert.That(Regex.Matches(Record_, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
        }

        // ---- the current state, the readiness and the plans ----

        [Test]
        public void TheCurrentState_SaysTheReadinessWaitsForTd88_AuthorizesItsCorrectionAlone_AndClaimsNothingGated()
        {
            string Now = Current();
            string Position = Part(Now, "Roadmap position");
            // the lines as the current state said them from §GS until D190, moved unchanged to §GT (the state since: V061CandidateAcceptanceTests)
            Assert.That(PublicationTests.MovedGT("Roadmap position: the readiness waits for TD-88"), Does.StartWith("  **Its readiness waits for TD-88's correction** (§GR, §GS; `v0.6.1-readiness.md`): after the revalidation, PR #242's post-merge CI #563 failed one Windows test at attempt 1, a race of the test's own helper; no product defect is proven, nothing was rerun, and CB02 is not met on `403966f`."));
            string[] Lines = PublicationTests.MovedGT("Roadmap position: authorized now").Split('\n');
            string Authorized = Lines.Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal));
            Assert.That(Authorized, Is.EqualTo("- Authorized now (the maintainer's instruction of 2026-12-10 UTC, after Microsoft 365 Copilot reviewed PR #242): TD-88's tests-only correction alone, with its regression tests, documents, record §GS, checks, merge, post-merge check and cleanup; then stop before a new candidate's dispatch."));
            Assert.That(Regex.IsMatch(Authorized.Replace("then stop before a new candidate's dispatch.", string.Empty, StringComparison.Ordinal), @"\b(tag|publication|publish|GHCR|candidate|dispatch|deploy\w*|rerun)\b", Loose), Is.False, "the authorized line names the correction only");
            // until §GT "a candidate,"; since it "another candidate," beside the candidate #242 accepted
            foreach (string NotAuthorized in new[] { Lines.Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal)), PublicationTests.MovedHA("Roadmap position: authorized now").Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal)) })
            {
                // (until §GU "a product, Dockerfile, workflow, release-policy or other README change"; since §GU, beside the console's
                // correction, "any other product change, a Dockerfile, workflow, release-policy or README change")
                foreach (string Closed in new[] { "candidate,", "a manual dispatch", "a rerun", "a tag", "a release", "a publication", "a GHCR tag's move", "a site change or deployment",
                    "Dockerfile, workflow, release-policy or ", "README change", "a change of `campertron-unraid`", "of the Unraid server, of the portal or of the GitHub App", "a submission", "an announcement" })
                {
                    Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
                }
            }
            Assert.That(Lines.Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal)), Does.Contain("a product, Dockerfile, workflow, release-policy or other README change"));
            // (from §GU until §GV "any other product change"; since §GV, beside the wording correction's notes, "any other change of the
            // curated notes or the product")
            Assert.That(PublicationTests.MovedGV("Roadmap position: not authorized"), Does.Contain("any other product change, a Dockerfile, workflow, release-policy or README change"));
            // (from §GV until §HA, moved unchanged to §HA; since §HA shorter: "a change of the notes, the product, a Dockerfile, workflow, release policy or README")
            Assert.That(PublicationTests.MovedHA("Roadmap position: authorized now"), Does.Contain("any other change of the curated notes or the product, a Dockerfile, workflow, release-policy or README change"));
            // (from §HA until §HB, moved unchanged to §HB; since §HB "a change of the notes or the product")
            Assert.That(PublicationTests.MovedHB("Roadmap position: authorized now, not authorized and next").Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal)), Does.Contain("a change of the notes, the product, a Dockerfile, workflow, release policy or README"));
            Assert.That(PublicationTests.MovedHU("Roadmap position: authorized now, not authorized and what is next").Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal)), Does.Contain("a change of the notes or the product"), "until §HU");
            Assert.That(Position.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal)), Does.Contain("any product code").And.Contain("a change of published notes"), "since §IE, as from §HU until §HV and from §HW until §HX; from §HX until §IE, as from §HV until §HW, any other product code");
            Assert.That(PublicationTests.MovedIE("Roadmap position: authorized now, not authorized and what is next").Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal)), Does.Contain("any other product code"), "until §IE");
            Assert.That(PublicationTests.MovedGT("Roadmap position: next"), Does.StartWith("- Next: this pull request's post-merge CI passed in both jobs at attempt 1 (TD-88, CB02) and Microsoft 365 Copilot's review of its report; then the maintainer's separate approval of a new candidate's dispatch, the one next step"));
            Assert.That(PublicationTests.MovedGT("§Changes on `master` since `v0.6.0`: the line of PR #243"), Is.EqualTo("- **TD-88's correction: a Windows test helper's race** (no new decision; tests and documents, PR #242's completion): PR #243; §GS."));
            Assert.That(PublicationTests.MovedGT("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("PR #241's in §GR; PR #242's in §GS; PR #243's is owed to the next record."));
            Assert.That(PublicationTests.ChangesSinceV060UntilHB(), Does.Contain("PR #243 (`28afda2`, merged as `8b251f5`); §GS."));
            Assert.That(PublicationTests.MovedGV("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("PR #243's in §GT;"), "until §GV");
            Assert.That(PublicationTests.MovedGT("Release blockers: `v0.6.1`"), Does.Contain("- TD-88 (§GS): it blocks a new candidate's dispatch until its tests-only correction is merged and its post-merge CI passed in both jobs at attempt 1 (CB02); `403966f` does not meet it.")
                .And.Contain("- `v0.6.1`'s candidate #240 is superseded by D189's Send correction (§GQ): a new candidate is required."));
            // (until §HB, which moved the section at `v0.6.1`'s publication; V061PublicationTests reads it since)
            Assert.That(PublicationTests.StateUntilHB(), Does.Contain("- **`v0.6.0`, Latest and immutable:**").And.Not.Contain("`v0.6.1`, Latest").And.Not.Contain("v0.6.1` is published").And.Not.Contain("Tag `v0.6.1`"));
            Assert.That(Regex.Matches(V061ReadinessTests.WithoutG8(Position), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
            foreach ((string Name, string Text) in State())
            {
                Assert.That(Name == "§GS" ? Claims(Text) : ClaimsSinceGT(Text), Is.Empty, Name);
                // (since §HF the Unraid milestone's gates are done: what they made true is not checked here, UnraidMilestoneCompleteTests)
                Assert.That(UnraidMilestoneCompleteTests.StillFalse(Name, V061RevalidationTests.FalseClaims.Where(C => Regex.IsMatch(Text, C.Pattern, Loose)).Select(C => C.What)), Is.Empty, Name);
            }
            // the routes and the labels
            string Router = DocumentationTests.Router();
            Assert.That(PublicationTests.MovedGW("The router's authority map: technical debt"), Does.Contain("`technical-debt.md` (TD-01 to TD-88;"), "until §GW");
            Assert.That(PublicationTests.MovedGW("The router's task routing: Testing"), Does.Contain("§GS (TD-88, a Windows Beam test's race) | history/releases |"), "until §GW");
            Assert.That(Router, Does.Contain("`technical-debt.md` (TD-01 to TD-100;").And.Contain("§GS (TD-88, a Windows Beam test's race), §GW (TD-89, a killed browser's NetLog), §GY (TD-90, a Beam test's timing), §HR (TD-93, a GUI test's stand-in server), §HW (TD-95, a web test's scroll before the page's focus) | history/releases |").And.Contain("TD-79 (open, its stop rule: `v0.4.0-readiness.md`); TD-88 (resolved, §GT);")
                .And.Contain("New records take the next free label: decisions D211, technical debt TD-101, open questions #69, validation records §IL, §IM and so on"));
            Assert.That(PublicationTests.MovedGX("The router's maintenance: the next labels"), Does.Contain("validation records §GX, §GY and so on"), "until §GX");
            // the rows as the router said them from §GS until §GT, moved unchanged to §GT
            Assert.That(PublicationTests.MovedGT("The router's authority map: `v0.6.1`"), Does.Contain("candidate plan; its evidence: records §GM to §GS |"));
            Assert.That(PublicationTests.MovedGT("The router's task routing: Release blocking"), Does.Contain("TD-79 (open, its stop rule: `v0.4.0-readiness.md`); TD-88 (open, §GS);"));
            string History = Read("docs", "ai-context", "history", "README.md");
            Assert.That(History, Does.Contain("§BA to §IK in `validation/`").And.Contain("TD-01 to TD-100;").And.Contain("A new record takes the next free label: §IL, §IM and so on; D211; R9; TD-101;")
                .And.Contain("| §GS, with the text moved from `../current-state.md` and the rows replaced in `../README.md` (the router) on 2026-12-11 UTC at its end"));
            Assert.That(Read("docs", "ai-context", "history", "validation", "gp_v0.6.1.md"), Does.Not.Contain("\n### GU."));
            Assert.That(Read("docs", "ai-context", "decisions.md"), Does.Contain("A new decision takes the next free ID, D211").And.Not.Contain("| D211 |"), "the correction takes no decision (since §GV D192 is the last)");
        }

        [Test]
        public void TheReadinessAndThePlans_ClassifyTheMergeOnce_AndKeepCb02AndTheCandidateGated()
        {
            string Assessment = Read("docs", "ai-context", "v0.6.1-readiness.md");
            string Section = Part(Assessment, "PR #242's post-merge CI and TD-88");
            Assert.That(Regex.Matches(Section, @"\*\*Classification of `403966f`: ([^*]+)\.\*\*").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "requires another focused correction" }));
            string[] Others = { "ready for separately approved new candidate dispatch", "blocked by a product defect", "blocked by release infrastructure", "unresolved" };
            Assert.That(Others.Where(C => Section.Split('\n').Take(4).Any(L => L.Contains(C, StringComparison.OrdinalIgnoreCase))), Is.Empty, "one classification for the commit");
            Assert.That(Section, Does.Contain("CB02 (\"both jobs green, attempt 1\") is not met on `403966f`. CI #563 was not rerun").And.Contain("- **What it is not:** no product defect is proven"));
            Assert.That(Assessment.IndexOf("## PR #242's post-merge CI and TD-88", StringComparison.Ordinal), Is.LessThan(Assessment.IndexOf("## The revalidation after D189", StringComparison.Ordinal)), "read first");
            Assert.That(Assessment, Does.Contain("**Superseded in part again** (2026-12-10, TD-88, record §GS)"));
            string Plan = Read("docs", "ai-context", "v0.6.1-candidate-testing.md");
            List<string[]> Gates = Rows(Part(Plan, "The gates, in order"), @"G\d{1,2}");
            Assert.That(Gates[0][1], Does.Contain("since §GS of TD-88's correction's report"));
            Assert.That(Gates[1][2], Does.EndWith("for candidate #242 done: Release dry run #242 on `8b251f5`"), "G2, the candidate's dispatch: until §GT not approved, not created; since it #242 (V061CandidateAcceptanceTests); since §GU again not approved for a new candidate");
            string[] Cb02 = Rows(Part(Plan, "Automated candidate validation"), "CB02").Single();
            Assert.That(Cb02[1], Does.Contain("since §GS: not met on `403966f`, whose post-merge CI #563 failed one Windows test at attempt 1, TD-88"));
            Assert.That(Cb02[2], Does.EndWith("for #242 CI #566 on `8b251f5` (record §GT)"), "until §GT not run; met on `8b251f5`, never on `403966f`; since §GX also on `ae11feb` for candidate #245");
            Assert.That(Part(Read("docs", "ai-context", "v0.6.1-plan.md"), "Where it stands"), Does.Contain("- **PR #242's post-merge CI found TD-88** (2026-12-10, §GS; inside step 4):")
                .And.Contain("- **TD-88 is resolved** (2026-12-11, §GT; inside step 4)"));
            foreach (string Text in new[] { Assessment, Plan })
            {
                Assert.That(Regex.Matches(V061ReadinessTests.WithoutG8(Text), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
            }
        }

        // ---- the core ----

        [Test]
        public void TheCore_KeepsItsHeadroom_AndRecordGSHoldsTheTextItMovedFirst()
        {
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_782), "at least the margin §GR left (3,782)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            string Record_ = Record();
            string First = Record_.Split('\n').Single(L => L.StartsWith("**The core's headroom, first** [V]:", StringComparison.Ordinal));
            Assert.That(First, Does.Contain("At `403966f` the core was 122,218 characters (`CLAUDE.md` 44,790, the router 49,954, `current-state.md` 27,474): 3,782 below the tests' cap of 126,000, 7,782 below the policy's warning at 130,000 and 17,782 below its limit of 140,000."));
            string After = Record_.Split('\n').Single(L => L.StartsWith("**The core's headroom, after** [V]:", StringComparison.Ordinal));
            // the core as §GS left it at `8b251f5`; since §GT the core's own numbers are V061CandidateAcceptanceTests'
            Assert.That(After, Does.Contain("is 122,150 after it (44,790, 49,732 and 27,628): 3,850 below the tests' cap of 126,000, 7,850 below the policy's warning at 130,000 and 17,850 below its limit of 140,000."));
            // the blocks it moved or replaced are the text it says, each with its line, bytes and SHA-256 as it stood at 403966f
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record_), Is.EqualTo(13), "§GS holds nine blocks of the current state and four rows of the router");
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(9));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(4));
            Assert.That(PublicationTests.MovedGS("Open risks: hosted macOS arm64 runners"), Does.Contain("(Release dry run #235's attempts 1 and 2, Release run #236's attempt 1; earlier #106 and #115, §CO)"));
            Assert.That(PublicationTests.MovedGS("Open risks: the settings transfer"), Does.Contain("the package in memory and temporary folders only, linux-arm only emulated, win-x86 only on 64-bit Windows;").And.Contain("no reverse proxy tried"));
            Assert.That(PublicationTests.MovedGS("The router's task routing: Candidate artifact inspection"), Does.Contain("records §AN, §AX, §AZ, §DD (Release dry run #123 inspected, with its isolated runs and the image)"));
            Assert.That(PublicationTests.MovedGS("The router's task routing: Testing"), Does.Contain("§DQ (TD-67, an intermittent web monitoring test) | history/releases |"));
            Assert.That(PublicationTests.MovedGS("The router's task routing: Release blocking"), Does.Contain("TD-79 (open, its stop rule: `v0.4.0-readiness.md`); the resolved blockers"));
            Assert.That(PublicationTests.MovedGS("The router's authority map: `v0.6.1`"), Does.Contain("its evidence: records §GM to §GR |"));
            Assert.That(PublicationTests.MovedGS("Repository: the validation baseline"), Does.Contain("The .NET validation baseline since §GR: 7,615 tests (5,780 unit, 880 GUI, 955 web;"));
            // (since §GU some name a range to §GT and then §GU instead; since §GX a range to §GW and then §GX)
            Assert.That(Regex.Matches(Current() + "\n" + PublicationTests.StateUntilHK(), @"(Former (text|lines|line)|former text|The full text): [^\n]*§G[S-Z]\b", Loose).Count, Is.GreaterThanOrEqualTo(7), "each rewritten place names §GS or, since, a later record");
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(Read("docs", "ai-context", "history", "validation", "gp_v0.6.1.md")), Is.LessThan(250_000));
            foreach (string Document in new[] { "v0.6.1-readiness.md", "v0.6.1-candidate-testing.md", "v0.6.1-plan.md" })
            {
                Assert.That(Read("docs", "ai-context", Document).Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), Document);
            }
            Assert.That(Part(Debt(), "Found by PR #242's post-merge CI #563 (2026-12-10, §GS)").Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "TD-88's record");
        }

        // ---- the rules see what they are for ----

        [TestCase("CI #563 passed.", "CI #563 passed")]
        [TestCase("TD-88 is a product defect in the receiver.", "TD-88 is a product defect")]
        [TestCase("TD-88 is resolved.", "TD-88 is resolved")]
        [TestCase("CI #563 was rerun and passed at attempt 2.", "CI #563 was rerun")]
        [TestCase("CB02 is met on `403966f`.", "CB02 is met on 403966f")]
        [TestCase("The test is now skipped on Windows.", "the Windows coverage was dropped")]
        [TestCase("| TD-88 | A race | resolved (§GT) | resolved | — | no | — | §GS | [TD-88](history/technical-debt.md#td-88) |", "TD-88 is resolved")]
        public void TheRules_SeeWhatTheyAreFor(string Sentence, string What)
        {
            Assert.That(Claims(Sentence), Does.Contain(What));
        }

        [TestCase("CI #563 was not rerun, and nothing was dispatched.")]
        [TestCase("No product defect is proven: the receiver refused, counted and kept listening as the test asserts.")]
        [TestCase("CB02 is not met on `403966f`.")]
        [TestCase("It stays open until PR #243 is merged and its post-merge CI passes in both jobs at attempt 1.")]
        [TestCase("Its required job (149462861142) passed with the same totals as CI #562's.")]
        [TestCase("The assembly runs its tests one at a time; the test runs on every platform.")]
        public void TheRules_LetWhatTheRecordsTrulySayPass(string Sentence)
        {
            Assert.That(Claims(Sentence), Is.Empty);
        }
    }
}
