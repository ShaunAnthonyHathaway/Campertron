using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §GY and TD-90, read as files of the repository: PR #248's completion (CI #575, the merge) and its post-merge CI #576,
    // which failed one Beam listener test and was not rerun; the investigation, its probes with their numbers and the one
    // inference marked; the tests-only correction, its regression tests and the controls TC01 to TC04; TD-90 open, blocking the
    // pre-tag dry run alone; the current state, the readiness and the plans, which classify `9f11240` once, keep candidate #245's
    // classification and authorize no later gate; the routes and labels; and the core's headroom with the blocks §GY moved out
    // of it first. Since record §GZ TD-90 is resolved and its record history: what this class read as current until §GZ it reads
    // where §GZ moved it (`PublicationTests.MovedGZ`, `history/technical-debt.md`), and "TD-90 is resolved" is a false claim only
    // of the text written before §GZ. Read-only; nothing is run, fetched or written.
    public class V061BeamTimingTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Debt() => Read("docs", "ai-context", "technical-debt.md");
        private static string Record() => PublicationTests.RecordGY();

        // §GY without the blocks it moved out of the core, which keep the former text as it was
        private static string Written()
        {
            string Record_ = Record();
            int Moved = Record_.IndexOf("**The text moved from the core**", StringComparison.Ordinal);
            Assert.That(Moved, Is.GreaterThan(0));
            return Record_[..Moved];
        }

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

        // what no current document or §GY may claim of TD-90, CI #576 or candidate #245, each by a rule a sentence that says it is seen by
        internal static readonly (string What, string Pattern)[] FalseClaims =
        {
            ("CI #576 was rerun", @"\bCI #576\b[^.\n]*\b(was|has been|is) (now )?(re-?run|retried|run again|re-?attempted)\b|\b(reran|re-ran|retried) (CI )?#576\b|#576\b[^.\n]*\battempt 2\b"),
            ("CI #576 is called a success", @"\bCI #576 (\([^)\n]*\) )?(passed|succeeded)\b|\bCI #576\b[^.\n]*\b(is|was) (now )?(green|successful|a success)\b"),
            ("a product defect is claimed", @"\b(a|the) (genuine |real )?(product|production|listener|lifecycle) (defect|bug) (is|was|has been) (proven|shown|found|established|corrected|fixed)\b|\bBeamListener\.cs (was|is|has been) (changed|corrected|fixed)\b"),
            ("TD-90 is resolved", @"\bTD-90 (is|was|has been) (now )?(resolved|closed)\b|^\| TD-90 \|[^\n]*\| resolved \|"),
            ("the runs prove every runner", @"\b(proves?|shows?|guarantees?) (that )?(every|all|any) (GitHub |hosted )?runners?\b|\b(every|all) runners? (is|are) (now )?(proven |shown )?(fixed|safe|resolved)\b"),
            ("the pre-tag dry run is unblocked", @"\bthe pre-tag dry run (is|was) (now )?(unblocked|approved|authorized)\b|\bTD-90\b[^.\n]*\bblocks nothing\b"),
            ("candidate #245 is replaced", @"\bcandidate #245\b[^.\n]*\b(is|was|has been) (now )?(superseded|replaced|invalid(ated)?|rejected|withdrawn)\b"),
            ("testing instructions were given", @"\b(the maintainer|Shaun) (should|must|needs to) (test|run|try|check|open|click)\b|(?<!\bno )\btest(ing)? instructions (are|were) (given|written|included|provided)\b"),
        };

        private static List<string> Claims(string Text) =>
            FalseClaims.Where(C => Regex.IsMatch(Text, C.Pattern, Loose)).Select(C => C.What).ToList();

        // the same rules for a text written since §GZ, where TD-90 is resolved
        private static List<string> ClaimsSinceGZ(string Text) => Claims(Text).Where(W => W != "TD-90 is resolved").ToList();

        private static IEnumerable<(string Name, string Text)> State() => new[]
        {
            ("current-state.md", Current()), ("technical-debt.md", Debt()), ("v0.6.1-plan.md", Read("docs", "ai-context", "v0.6.1-plan.md")),
            ("v0.6.1-readiness.md", Part(Read("docs", "ai-context", "v0.6.1-readiness.md"), "PR #248's post-merge CI and TD-90")),
            ("v0.6.1-candidate-testing.md", Read("docs", "ai-context", "v0.6.1-candidate-testing.md")), ("unraid-ca-plan.md", Part(Read("docs", "ai-context", "unraid-ca-plan.md"), "Where it stands")),
            ("§GY", Written()),
        };

        // ---- TD-90 ----

        [Test]
        public void TechnicalDebt90_WasATestsTimingGap_NoProductDefect_AndSinceGZIsResolved_WithItsRecordHistory()
        {
            string Debt_ = Debt();
            Assert.That(Debt_, Does.Contain("the current authority for the technical debt TD-01 to TD-100:").And.Contain("a new item takes TD-101"));
            string[] Row = Rows(Debt_, "TD-90").Single();
            Assert.That(Row[1], Does.Contain("`BeamListenerPolicyTests.TwentyConnections_OfAnyKind_EndTheStart_TheTwentiethMayStillPair_AndNoTwentyFirstIsServed`")
                .And.Contain("PR #248's post-merge CI #576 failed with `ConnectionReset` at that connect").And.Contain("the test passed in CI #574, #575 and Release dry run #245"));
            // until §GZ: open, a trigger, blocking the pre-tag dry run alone, its record current; since §GZ resolved (V061Td90ResolvedTests)
            Assert.That(Row[2], Does.StartWith("resolved (§GZ, 2026-12-12; tests only): PR #249 merged as `ca803a2`;")
                .And.Contain("its post-merge CI #578 passed in both jobs at attempt 1").And.Contain("CI #576 stays a failure, never rerun").And.Contain("no product, workflow or release-policy file changed; not TD-79"));
            Assert.That(string.Join("|", Row).Length, Is.LessThanOrEqualTo(1_000), "the index row fits a line");
            Assert.That(Row[3], Is.EqualTo("resolved"), "the status");
            Assert.That(Row[5], Is.EqualTo("no"), "it blocks nothing since §GZ");
            Assert.That(Row[8], Is.EqualTo("[TD-90](history/technical-debt.md#td-90)"), "its record is history since §GZ");
            Assert.That(Part(Debt_, "Found by PR #248's post-merge CI #576 (2026-12-11, §GY)").Trim(), Is.EqualTo("Resolved or closed items of this section: TD-90 (`history/technical-debt.md`)."));
            // the record as §GY wrote it, moved unchanged to the history with its disposition after it
            string Moved = Regex.Match(Read("docs", "ai-context", "history", "technical-debt.md"), @"\n### TD-90\n(.*?)(?=\n## |\n### |$)", RegexOptions.Singleline).Groups[1].Value;
            int Disposition = Moved.IndexOf("**Disposition:** resolved (§GZ", StringComparison.Ordinal);
            Assert.That(Disposition, Is.GreaterThan(0));
            string Section = Moved[..Disposition];
            Assert.That(Section, Does.Contain("No product defect").And.Contain("TC01 to TC04").And.Contain("Candidate #245's product binaries are unchanged by it; its personal tests and acceptance are not blocked by it.")
                .And.Contain("Disposition: open, blocking the pre-tag dry run until PR #249 is merged and its post-merge CI passes in both jobs at attempt 1."));
            Assert.That(Claims(Section), Is.Empty, "the record as it was open");
            Assert.That(Moved[Disposition..], Does.Contain("Its CI #577 (48913874298, on the pull request's merge, attempt 1) and its post-merge CI #578 (48915073142, `push`, on `ca803a2`, attempt 1) passed in both jobs")
                .And.Contain("CI #576 stays a failure, never rerun"));
            Assert.That(ClaimsSinceGZ(Moved[Disposition..] + "\n" + string.Join("|", Row)), Is.Empty, "its disposition and row since §GZ");
            Assert.That(Moved.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "TD-90's record");
        }

        // ---- §GY: PR #248's completion and CI #576 ----

        [Test]
        public void RecordGY_HoldsPr248sCompletion_AndCi576sFailure_WithEachIdentity_NeverRerun()
        {
            string Written_ = Written();
            foreach (string Fact in new[]
            {
                "`master` and `origin/master` at `9f11240645930adfc2a178c5878c863b78bc48ab` (tree `645e328946ee32ef756359eee891491ed143a9cf`)",
                "`0d73c27cd66b8499c14180111d76193103234611` (the documents) and `73cac7d007351c377fe518b5c726e6bf8553fd55` (the record tests and counts, the head)",
                "CI #575 (48895846148, `pull_request`, attempt 1, 2026-12-11 from 23:12:31 to 23:24:15 UTC) passed in both jobs on the tested merge `5f6983d`",
                "PR #248 was merged on 2026-12-11 at 23:25:37 UTC as `9f11240645930adfc2a178c5878c863b78bc48ab`, a merge commit with the parents `ae11febf7acc03b1c8878197da0eda29c2af20dd` and `73cac7d007351c377fe518b5c726e6bf8553fd55`",
                "Post-merge CI #576 (48897735063, `push`, on `9f11240`, attempt 1, 2026-12-11 from 23:25:40 to 23:34:32 UTC) failed: its Windows job (150380520091) passed; its required job (150380520406) failed one unit test (B below). It was not rerun.",
                "`CampertronUnitTests` \"Failed: 1, Passed: 5932, Skipped: 44, Total: 5977\"",
                "`System.Net.Sockets.SocketException : Connection reset by peer`, thrown by `Socket.ConnectAsync` in `BeamNet.Refuses` (`BeamNetTestSupport.cs` line 111)",
                "The containment's record of the test step: exit code 1, 0 packets beyond loopback, 0 DNS packets, 0 processes and 0 sockets left listening.",
                "CI #576 was not rerun.",
            })
            {
                Assert.That(Written_, Does.Contain(Fact), Fact);
            }
            Assert.That(Written_, Does.Not.Contain("/home/").And.Not.Contain("shaun"), "no local path or account");
            Assert.That(Regex.Matches(Written_, @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").Select(M => M.Value).Distinct(), Is.EqualTo(new[] { "127.0.0.1" }).Or.Empty, "no address but loopback");
        }

        // ---- §GY: the investigation, the correction, its tests and its controls ----

        [Test]
        public void RecordGY_TheInvestigation_ReproducedTheMoment_AndMarksItsOneInference()
        {
            string Written_ = Written();
            string Investigation = Written_[Written_.IndexOf("**C. The investigation** [V]", StringComparison.Ordinal)..Written_.IndexOf("**D. The correction**", StringComparison.Ordinal)];
            foreach (string Fact in new[]
            {
                "A connect racing a listening socket's close, 3,000 times: 208 refused, 409 reset at the connect, 2,314 reset after it, 69 connected with no answer and no reset",
                "with a send first, 3,000 more: 160 refused, 320 reset at the connect, 2,520 reset after it, none unanswered",
                "at the test's original point, 4,000 runs: 3,902 refused, 74 reset at the connect (CI #576's error), 24 connected and then reset (where `Refuses` returns false); once only the twentieth's session runs, 4,000 of 4,000 refused.",
                "In the 8,000 runs no twenty-first connection was answered (a Hello sent, no byte back), none was counted, and the twentieth's session kept pairing.",
                "the original body (as `9f11240` has it) failed 51 of 4,000 runs: 38 with the reset at the connect, 1 with \"no twenty-first connection\" (connected) and 12 reported by NUnit only as \"Multiple failures\"; the corrected test passed 4,000 of 4,000, and the new behavior test 2,000 of 2,000.",
                "Not TD-88's cause (a raw client's shutdown) and not TD-79.",
            })
            {
                Assert.That(Investigation, Does.Contain(Fact), Fact);
            }
            // the moment on CI #576's runner is the one inference, marked so; everything else is verified here
            List<string> Bullets = Regex.Matches(Investigation, @"(?m)^- \*\*([^*]+)\*\* \[([VI])\]").Select(M => M.Groups[1].Value + " " + M.Groups[2].Value).ToList();
            Assert.That(Bullets.Where(B => B.EndsWith(" I", StringComparison.Ordinal)), Is.EqualTo(new[] { "Why CI #575 passed and #576 failed I" }));
            Assert.That(Investigation, Does.Contain("Not proven for that runner: its timing is not available beyond its log."));
            Assert.That(Written_, Does.Contain("so that it met this moment is inferred from the error, the place and the mechanism reproduced here, not observed there."));
        }

        [Test]
        public void RecordGY_TheCorrection_IsTestsOnly_ItsRegressionTests_AndControlsTC01ToTC04Detected()
        {
            string Written_ = Written();
            Assert.That(Written_, Does.Contain("**D. The correction** (tests only; the commit `6266f01`):")
                .And.Contain("Every other assertion is kept; no wait, retry, catch or skip was added.")
                .And.Contain("No product, library, workflow, release-policy, Dockerfile, README or site file changed; candidate #245's binaries are unchanged."));
            foreach (string Test in new[] { "OnceTheTwentiethsSessionAloneRuns_TheListeningSocketIsClosed_AndATwentyFirstConnectionIsRefused", "TheAcceptLoopEndsOnlyAfterThePortsClose_InTheListenersOwnOrder",
                "TheCorrectedTest_WaitsForTheClose_BeforeItsRefusal_AndKeepsEveryAssertion", "TheOriginalOrder_IsRefused_ByTheCheck" })
            {
                Assert.That(Written_, Does.Contain("`" + Test + "`"), Test);
                Assert.That(Read("CampertronUnitTests", "function", "Beam", "Network", "BeamCapCloseTests.cs"), Does.Contain("public " + (Test.StartsWith("Once", StringComparison.Ordinal) ? "async Task " : "void ") + Test + "()"), Test);
            }
            List<string[]> Controls = Rows(Written_, @"TC\d{2}");
            Assert.That(Controls.Select(C => C[0]), Is.EqualTo(new[] { "TC01", "TC02", "TC03", "TC04" }));
            Assert.That(Controls.Select(C => C[2]), Is.All.StartWith("detected: "));
            Assert.That(Controls[0][2], Does.Contain("4 of 6 failed").And.Contain("\"no twenty-first connection\" (connected)"));
            Assert.That(Controls[1][2], Does.Contain("4 of 6 failed").And.Contain("(listens True)"));
            Assert.That(Controls[2][2], Does.Contain("3 of 6 failed"));
            Assert.That(Controls[3][2], Does.Contain("`TheOriginalOrder_IsRefused_ByTheCheck` refuses its text").And.Contain("51 of 4,000 runs"));
            Assert.That(Written_, Does.Contain("never of the repository").And.Contain("the copy's `BeamListener.cs` then restored and compared with `master`'s"));
            Assert.That(Written_, Does.Contain("They show only that the correction holds here; of CI #576's runner they show nothing, which only a CI run on the corrected `master` can show."));
        }

        // ---- the current state, the readiness and the plans ----

        [Test]
        public void TheCurrentStateUntilGZ_AuthorizedTd90sCorrectionAlone_Td90BlockedThePreTagDryRun_AndNothingGatedIsClaimed()
        {
            string Now = Current();
            string Position = Part(Now, "Roadmap position");
            // the current state as §GY wrote it, which §GZ moved unchanged out of the core (V061Td90ResolvedTests reads it since §GZ)
            string Authorized = PublicationTests.MovedGZ("Roadmap position: authorized now");
            Assert.That(Authorized, Is.EqualTo("- Authorized now (the maintainer's instruction of 2026-12-11 UTC): TD-90's tests-only correction alone (its tests, TD-90, record §GY), with its checks, merge, post-merge check and cleanup; then stop for Microsoft 365 Copilot's review."));
            Assert.That(Regex.IsMatch(Authorized, @"\b(tag|publication|publish|GHCR|candidate|dispatch|deploy\w*|rerun|pre-tag)\b", Loose), Is.False, "the authorized line named nothing gated");
            // (§GZ left the line of what is not authorized as §GY wrote it; §HA moved it unchanged)
            string NotAuthorized = PublicationTests.MovedHA("Roadmap position: authorized now").Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            Assert.That(NotAuthorized, Does.StartWith("  Not authorized and not begun: a rerun (CI #576's included), a manual dispatch, another candidate, the pre-tag dry run, more personal testing, a tag, a release, a publication, a GHCR tag's move, a site change or deployment,")
                .And.EndWith("Former lines: §GM to §GV, §GX, then §GY."));
            foreach (string Closed in new[] { "a Dockerfile, workflow, release-policy or README change", "a change of `campertron-unraid`", "a submission", "a hosted setting or ruleset", "an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(PublicationTests.MovedHA("Roadmap position: authorized now"), Does.Contain("- Next: this pull request's post-merge CI and Microsoft 365 Copilot's review of its report;")
                .And.Contain("then candidate #245's later gates, each with its own approval (`v0.6.1-candidate-testing.md` §Candidate #245, §The gates, in order)."));
            Assert.That(PublicationTests.MovedGZ("Release blockers: `v0.6.1`"), Does.StartWith("- `v0.6.1`: TD-90 (§GY) blocks the pre-tag dry run until PR #249's post-merge CI passes in both jobs at attempt 1; tests only, candidate #245's binaries unchanged.")
                .And.Contain("Its personal tests unless waived, acceptance, pre-tag dry run, tag and publication each need their own approval."));
            Assert.That(Part(Now, "Open risks"), Does.Contain("TD-89 resolved (§GX)."));
            Assert.That(PublicationTests.MovedGZ("§Changes on `master` since `v0.6.0`: the line of PR #249 and the merges line"), Does.StartWith("- **TD-90's correction: a Beam test's timing** (no new decision; PR #248's completion; tests and documents): PR #249; §GY.")
                .And.Contain("PR #247's in §GX; PR #248's in §GY; PR #249's is owed to the next record."));
            Assert.That(PublicationTests.MovedGZ("The top: Last verified"), Does.StartWith("Last verified: 2026-12-12 UTC (after TD-90's correction, §GY;"));
            // since §GZ PR #248's line keeps its commits and PR #249's names its own (V061Td90ResolvedTests)
            Assert.That(PublicationTests.ChangesSinceV060UntilHB(), Does.Contain("PR #248 (`73cac7d`, merged as `9f11240`); §GX.").And.Contain("PR #249 (`032d087`, merged as `ca803a2`); §GY."));
            // (until §HB, which moved the section at `v0.6.1`'s publication; V061PublicationTests reads it since)
            Assert.That(PublicationTests.StateUntilHB(), Does.Contain("- **`v0.6.0`, Latest and immutable:**").And.Not.Contain("`v0.6.1`, Latest").And.Not.Contain("Tag `v0.6.1`"));
            Assert.That(Regex.Matches(V061ReadinessTests.WithoutG8(Position), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
            foreach ((string Name, string Text) in State())
            {
                Assert.That(Name == "§GY" ? Claims(Text) : ClaimsSinceGZ(Text), Is.Empty, Name);
                // (since §HA candidate #245's personal tests passed and it is accepted, D193: the documents say so)
                Assert.That(V061Candidate245Tests.FalseClaims.Where(C => Regex.IsMatch(Text, C.Pattern, Loose)).Select(C => C.What).Where(W => !V061Candidate245Tests.TrueSinceHA.Contains(W)), Is.Empty, Name);
            }
            Assert.That(Claims(Authorized), Is.Empty, "the moved line");
            // the lines as the current state said them until §GY, moved unchanged to it
            Assert.That(PublicationTests.MovedGY("Roadmap position: authorized now"), Does.StartWith("- Authorized now (the maintainer's instruction of 2026-12-11 UTC): candidate #245's one dispatch"));
            Assert.That(PublicationTests.MovedGY("Release blockers: `v0.6.1`"), Does.StartWith("- `v0.6.1`: no blocker is open (§GX):"));
        }

        [Test]
        public void TheReadinessAndThePlans_ClassifyTheMergeOnce_AndKeepCandidate245sClassification()
        {
            string Assessment = Read("docs", "ai-context", "v0.6.1-readiness.md");
            string Section = Part(Assessment, "PR #248's post-merge CI and TD-90");
            Assert.That(Regex.Matches(Section, @"\*\*Classification of `9f11240`: ([^*]+)\.\*\*").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "requires another focused correction before the pre-tag dry run" }));
            Assert.That(Assessment.IndexOf("## PR #248's post-merge CI and TD-90", StringComparison.Ordinal), Is.LessThan(Assessment.IndexOf("## Candidate #245 and the release state", StringComparison.Ordinal)), "read first");
            Assert.That(Assessment, Does.Contain("**Superseded in part an eighth time** (2026-12-12, TD-90, record §GY)"));
            Assert.That(Section, Does.Contain("CI #576 was not rerun").And.Contain("TD-90 does not block them").And.Contain("Not every gate is satisfied by a tests-only correction"));
            // candidate #245's classification stands, unchanged
            Assert.That(Regex.Matches(Part(Assessment, "Candidate #245 and the release state"), @"\*\*Classification of candidate #245: ([^*]+)\.\*\*").Select(M => M.Groups[1].Value),
                Is.EqualTo(new[] { "ready for the maintainer's personal tests and acceptance (G4, G5)" }));
            string Plan = Read("docs", "ai-context", "v0.6.1-candidate-testing.md");
            List<string[]> Gates = Rows(Part(Plan, "The gates, in order"), @"G\d{1,2}");
            Assert.That(Gates[0][1], Does.Contain("since §GY of TD-90's correction's report"));
            Assert.That(Gates[0][2], Does.Contain("§GT's to §HB's pending"), "G1 (until §GZ to §GY's, until §HA to §GZ's)");
            Assert.That(Gates[1][2], Does.StartWith("**done for candidate #245**"), "G2 unchanged");
            Assert.That(Gates[4][2], Does.StartWith("**done for candidate #245**"), "G5 (until §HA owed)");
            // (until §GZ G7 waited for TD-90's trigger too; since §GZ that trigger is met: V061Td90ResolvedTests; since §HA it is authorized)
            Assert.That(Gates[6][2], Does.StartWith("**passed**: Release dry run #246 (48970229747) on `72b4f3d`"), "G7 (until §HB authorized; since §HB passed)");
            UnraidMilestoneCompleteTests.G11ToG15Done(Gates.Skip(10).Select(G => G[2]), "G11 to G15 (until §HB G8 to G15; since §HB G8 and G9 done; since §HD G10's site part approved); since §HF each done");
            Assert.That(Part(Plan, "Candidate #245"), Does.Contain("Since §GY: PR #248's post-merge CI #576 failed one Beam listener test (TD-90), a test's timing, not the candidate's code; candidate #245's binaries are unchanged and its verify job passed that test."));
            Assert.That(Part(Read("docs", "ai-context", "v0.6.1-plan.md"), "Where it stands"), Does.Contain("- **PR #248's post-merge CI found TD-90, a test's timing gap** (2026-12-11, §GY; inside step 4)")
                .And.Contain("Since §GY (TD-90) the review is also of TD-90's correction's report, and the pre-tag dry run (G7) also waits for PR #249's post-merge CI in both jobs at attempt 1."));
            Assert.That(Part(Read("docs", "ai-context", "unraid-ca-plan.md"), "Where it stands"), Does.Contain("Since §GY a Beam test's timing gap (TD-90, tests only) holds the pre-tag dry run until its correction's post-merge CI passes."));
            Assert.That(Read(".github", "release-notes", "v0.6.1.md"), Does.Not.Contain("TD-90").And.Not.Contain("#249"), "the curated notes are unchanged");
            foreach (string Text in new[] { Section, Part(Plan, "Candidate #245") })
            {
                Assert.That(Regex.Matches(V061ReadinessTests.WithoutG8(Text), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
            }
        }

        // ---- the routes and the labels ----

        [Test]
        public void TheRoutesAndLabels_NameRecordGY_AndTheNextFreeLabels()
        {
            string Router = DocumentationTests.Router();
            // (the rows as §GY wrote them, moved unchanged to §GZ; the current ones: V061Td90ResolvedTests)
            Assert.That(PublicationTests.MovedGZ("The router's authority map: `v0.6.1`"), Does.Contain("D191, D192, TD-89, candidate #245, TD-90; its evidence: records §GM to §GY |"));
            Assert.That(PublicationTests.MovedGZ("The router's task routing: Release operation"), Does.Contain("§GW (TD-89), §GX (candidate #245), §GY (TD-90);"));
            Assert.That(PublicationTests.MovedGZ("The router's task routing: Release blocking"), Does.Contain("TD-89 (resolved, §GX); D191 (§GU); TD-90 (open, §GY);"));
            Assert.That(PublicationTests.MovedGZ("The router's task routing: `v0.6.1`"), Does.Contain("TD-89; candidate #245; TD-90) |").And.Contain("| records §GM to §GY (each named"));
            Assert.That(PublicationTests.MovedGZ("The router's maintenance: the next labels"), Does.Contain("validation records §GZ, §HA and so on"));
            Assert.That(Router, Does.Contain("(TD-01 to TD-100;").And.Contain("§GW (TD-89, a killed browser's NetLog), §GY (TD-90, a Beam test's timing), §HR (TD-93, a GUI test's stand-in server), §HW (TD-95, a web test's scroll before the page's focus) |")
                .And.Contain("New records take the next free label: decisions D207, technical debt TD-101, open questions #69, validation records §IG, §IH and so on"));
            string History = Read("docs", "ai-context", "history", "README.md");
            Assert.That(History, Does.Contain("§BA to §IF in `validation/`").And.Contain("TD-01 to TD-100; open questions #1 to #68;").And.Contain("A new record takes the next free label: §IG, §IH and so on; D207; R9; TD-101;")
                .And.Contain("| §GY, with the text moved from `../current-state.md` and the rows replaced in `../README.md` (the router) on 2026-12-12 UTC at its end")
                .And.Contain("and §GY (TD-90's correction, with PR #248's completion and its post-merge CI #576, 2026-12-12) follows §GX"));
            // (until §GZ no record after §GY; since §GZ its record follows, V061Td90ResolvedTests)
            Assert.That(Read("docs", "ai-context", "history", "validation", "gu_v0.6.1.md"), Does.Contain("\n### GZ. TD-90 resolved").And.Not.Contain("\n### HB."));
            Assert.That(Read("docs", "ai-context", "decisions.md"), Does.Contain("A new decision takes the next free ID, D207").And.Not.Contain("| D207 |"), "the correction takes no decision");
            Assert.That(Read("docs", "ai-context", "maintainer-procedures.md"), Does.Contain("with the next free label, §IG or later"));
        }

        // ---- the core ----

        [Test]
        public void TheCore_KeepsItsHeadroom_AndRecordGYHoldsTheTextItMovedFirst()
        {
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            string Record_ = Record();
            string First = Record_.Split('\n').Single(L => L.StartsWith("**The core's headroom, first** [V]:", StringComparison.Ordinal));
            Assert.That(First, Does.Contain("At `9f11240` the core was 122,123 characters (`CLAUDE.md` 44,915, the router 50,204, `current-state.md` 27,004): 3,877 below the tests' cap of 126,000"));
            string After = Record_.Split('\n').Single(L => L.StartsWith("**The core's headroom, after** [V]:", StringComparison.Ordinal));
            // (until §GZ the core as it stood then; §GZ changed it, V061Td90ResolvedTests)
            Assert.That(After, Does.Contain("is 122,145 after it (44,915, 50,285 and 26,945)")
                .And.Contain("3,855 below the tests' cap of 126,000, 7,855 below the policy's warning at 130,000 and 17,855 below its limit of 140,000"));
            // the blocks it moved first are the text it says, each with its line, bytes and SHA-256 as it stood at 9f11240
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record_), Is.EqualTo(16), "§GY holds nine blocks of the current state and seven rows of the router");
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(9));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(7));
            Assert.That(PublicationTests.MovedGY("Repository: the validation baseline"), Does.StartWith("- The .NET validation baseline since §GX: 7,817 tests (5,977 unit, 880 GUI, 960 web;"));
            Assert.That(PublicationTests.MovedGY("Open risks: the tests and the network"), Does.Contain("TD-89 (§GX): resolved; Release dry run #245's verify job ran its correction once."));
            Assert.That(PublicationTests.MovedGY("Roadmap boundaries: `v0.6.1`"), Does.Contain("its candidate #242 accepted with its notes (D190, §GT) and superseded for the release by D191's console correction (§GU)"));
            Assert.That(PublicationTests.MovedGY("The router's maintenance: the next labels"), Does.Contain("validation records §GY, §GZ and so on"));
            // (since §HH a place it rewrote names §HH alone, and §HH keeps the line it replaced, with the records that line named)
            Assert.That(Regex.Matches(Current() + "\n" + PublicationTests.StateUntilHH(), @"(Former (text|lines|line)|former text|The full text|this line's former text): [^\n]*§(G[Y-Z]|HA)\b", Loose).Count, Is.GreaterThanOrEqualTo(7), "each rewritten place names §GY or, since, a later record");
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(Read("docs", "ai-context", "history", "validation", "gu_v0.6.1.md")), Is.LessThan(250_000));
            foreach (string Document in new[] { "v0.6.1-readiness.md", "v0.6.1-candidate-testing.md", "v0.6.1-plan.md", "unraid-ca-plan.md", "technical-debt.md" })
            {
                Assert.That(Read("docs", "ai-context", Document).Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), Document);
            }
            Assert.That(Record_.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "§GY's lines");
        }

        // ---- the rules see what they are for ----

        [TestCase("CI #576 was rerun and passed.", "CI #576 was rerun")]
        [TestCase("Post-merge CI #576 passed at attempt 2.", "CI #576 was rerun")]
        [TestCase("CI #576 (48897735063) passed.", "CI #576 is called a success")]
        [TestCase("A genuine listener defect was established and corrected.", "a product defect is claimed")]
        [TestCase("BeamListener.cs was changed to close the port first.", "a product defect is claimed")]
        [TestCase("TD-90 is resolved.", "TD-90 is resolved")]
        [TestCase("The 4,000 runs prove that every runner is fixed.", "the runs prove every runner")]
        [TestCase("The pre-tag dry run is now unblocked.", "the pre-tag dry run is unblocked")]
        [TestCase("Candidate #245 is now superseded by the correction.", "candidate #245 is replaced")]
        [TestCase("The maintainer should test the Beam receiver again.", "testing instructions were given")]
        public void TheRules_SeeWhatTheyAreFor(string Sentence, string What)
        {
            Assert.That(Claims(Sentence), Does.Contain(What));
        }

        [TestCase("Post-merge CI #576 (48897735063, `push`, on `9f11240`, attempt 1) failed: its Windows job (150380520091) passed.")]
        [TestCase("CI #576 was not rerun.")]
        [TestCase("No product defect is shown.")]
        [TestCase("TD-90 stays open until its trigger.")]
        [TestCase("They show only that the correction holds here; of CI #576's runner they show nothing.")]
        [TestCase("Candidate #245's binaries are unchanged, and its classification stands.")]
        [TestCase("No testing instructions were written or given.")]
        public void TheRules_LetWhatTheRecordsTrulySayPass(string Sentence)
        {
            Assert.That(Claims(Sentence), Is.Empty);
        }
    }
}
