using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §GZ and TD-90 resolved, read as files of the repository: PR #249's completion (its commits, CI #577, the merge, its
    // post-merge CI #578 and the cleanup); TD-90's closure condition met, its index row resolved and its record moved unchanged to
    // the history with its disposition; what §GY established, restated with its one inference marked; candidate #245's source and
    // binaries unchanged and its gates owed; the current state, the readiness and the plans, which classify `ca803a2` once, keep
    // candidate #245's classification and authorize no later gate; the routes and labels; and the core's headroom with the blocks
    // §GZ moved out of it first. Read-only; nothing is run, fetched or written.
    public class V061Td90ResolvedTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Debt() => Read("docs", "ai-context", "technical-debt.md");
        private static string Record() => PublicationTests.RecordGZ();

        // §GZ without the blocks it moved out of the core, which keep the former text as it was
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

        // the lines of a document that §GZ wrote: those that start with "Since §GZ" (the earlier records' lines stay beside them)
        private static string SinceGZ(string Document) => string.Join("\n", Document.Split('\n').Where(L => L.TrimStart().StartsWith("Since §GZ", StringComparison.Ordinal)
            || L.StartsWith("- **TD-90 is resolved** (2026-12-12, §GZ;", StringComparison.Ordinal)));

        private static List<string[]> Rows(string Text, string FirstCell) =>
            Regex.Matches(Text, @"^\| *(" + FirstCell + @") *\|([^\n]*)\|[ \t]*$", RegexOptions.Multiline)
                .Select(M => new[] { M.Groups[1].Value.Trim() }.Concat(M.Groups[2].Value.Split('|').Select(C => C.Trim())).ToArray()).ToList();

        // what no text written since §GZ may claim of CI #576, candidate #245, its gates or v0.6.1, each by a rule a sentence that says it is seen by
        internal static readonly (string What, string Pattern)[] FalseClaims =
        {
            ("CI #576 was rerun", @"\bCI #576\b[^.\n]*\b(was|has been|is) (now )?(re-?run|retried|run again|re-?attempted)\b|\b(reran|re-ran|retried) (CI )?#576\b|#576\b[^.\n]*\battempt 2\b"),
            ("CI #576 is called a success", @"\bCI #576 (\([^)\n]*\) )?(passed|succeeded)\b|\bCI #576\b[^.\n]*\b(is|was) (now )?(green|successful|a success)\b"),
            ("TD-90 is still open", @"\bTD-90 (is|stays|remains) (still )?open\b|\bTD-90\b[^.\n]*\bblocks the pre-tag dry run\b|^\| TD-90 \|[^\n]*\| open \|"),
            ("personal testing is complete", @"\b(personal tests?|personal testing|the maintainer's tests?) (of candidate #245 )?(is|are|were|has been|have been) (now )?(complete|completed|done|passed|finished)\b|\bG4\b[^.\n]*\b(is|was) (now )?(done|complete|met|satisfied)\b"),
            ("the pre-tag dry run is authorized", @"\bthe pre-tag dry run (\(G7\) )?(is|was|has been) (now )?(approved|authorized|unblocked|dispatched|started)\b|\bG7\b[^.\n]*\b(is|was) (now )?(approved|authorized)\b"),
            ("another candidate was made", @"\b(another|a new|a second|one more) candidate (was|has been|is) (now )?(created|dispatched|made|started)\b|\bRelease dry run #24[6-9]\b"),
            ("candidate #245's source changed", @"\bcandidate #245's (source|commit|tree|binaries) (is|are|was|were|has been|have been) (now )?(changed|moved|replaced|updated|rebuilt)\b|\bcandidate #245\b[^.\n]*\b(rebuilt|re-?dispatched)\b"),
            ("v0.6.1 is published", @"(?<!nothing of `)\bv0\.6\.1`? (is|was|has been) (now )?(tagged|published|released|promoted)\b|\bTag `v0\.6\.1`"),
            ("testing instructions were given", @"\b(the maintainer|Shaun) (should|must|needs to) (test|run|try|check|open|click)\b|(?<!\bno )\btest(ing)? instructions (are|were) (given|written|included|provided)\b"),
        };

        private static List<string> Claims(string Text) =>
            FalseClaims.Where(C => Regex.IsMatch(Text, C.Pattern, Loose)).Select(C => C.What).ToList();

        // what §GZ wrote or changed in the current documents
        private static IEnumerable<(string Name, string Text)> State() => new[]
        {
            ("current-state.md", Current()), ("technical-debt.md", Debt()),
            ("v0.6.1-readiness.md", Part(Read("docs", "ai-context", "v0.6.1-readiness.md"), "TD-90's resolution")),
            ("v0.6.1-candidate-testing.md", SinceGZ(Read("docs", "ai-context", "v0.6.1-candidate-testing.md"))),
            ("v0.6.1-plan.md", SinceGZ(Part(Read("docs", "ai-context", "v0.6.1-plan.md"), "Where it stands"))),
            ("unraid-ca-plan.md", SinceGZ(Part(Read("docs", "ai-context", "unraid-ca-plan.md"), "Where it stands"))),
            ("§GZ", Written()),
        };

        // ---- TD-90 ----

        [Test]
        public void TechnicalDebt90_IsResolved_ItsClosureConditionMet_AndItsRecordMovedToTheHistoryWithItsDisposition()
        {
            string Debt_ = Debt();
            string[] Row = Rows(Debt_, "TD-90").Single();
            Assert.That(Row[2], Is.EqualTo("resolved (§GZ, 2026-12-12; tests only): PR #249 merged as `ca803a2`; the twenty-first connection's refusal asserted once the twentieth's session alone runs, after the close, still strict; its post-merge CI #578 passed in both jobs at attempt 1; CI #576 stays a failure, never rerun; no product, workflow or release-policy file changed; not TD-79"));
            Assert.That(Row.Skip(3).Take(4), Is.EqualTo(new[] { "resolved", "—", "no", "—" }), "status, actionable, blocking, trigger");
            Assert.That(Row[7], Is.EqualTo("D148; ER-49, ER-51; TD-88; §GS, §GX, §GY, §GZ"));
            Assert.That(Row[8], Is.EqualTo("[TD-90](history/technical-debt.md#td-90)"));
            Assert.That(string.Join("|", Row).Length, Is.LessThanOrEqualTo(1_000), "the index row fits a line");
            Assert.That(Debt_, Does.Not.Contain("\n### TD-90\n"), "no current record of a resolved item");
            // the closure condition §GZ verified is the trigger TD-90's row named while it was open (§GY's record)
            string Closure = Written();
            Assert.That(Closure, Does.Contain("**B. TD-90's closure condition** [V]: TD-90's index row at `ca803a2` names its trigger \"PR #249 merged and its post-merge CI passed in both jobs at attempt 1\". Both hold (A above)")
                .And.Contain("CI #578 passed its required job and its Windows job at attempt 1. TD-90 is resolved"));
            string History = Read("docs", "ai-context", "history", "technical-debt.md");
            Assert.That(Regex.Matches(History, @"\n### TD-90\n").Count, Is.EqualTo(1));
            Assert.That(History, Does.Contain("\n## Found by PR #248's post-merge CI #576 (2026-12-11, §GY)\n\n### TD-90\n**Issue:** **A twenty-first Beam connection's refusal was asserted before the cap's close was certain.**"));
            string Disposition = History[History.IndexOf("**Disposition:** resolved (§GZ, 2026-12-12;", StringComparison.Ordinal)..];
            foreach (string Fact in new[]
            {
                "PR #249 (the branch `tests/td90-beam-listener-cap-close`; its commits `6266f01`, `1de9659` and `032d087158bccce0148045dce6b4f1b3bef71d4c`) was merged on 2026-12-12 at 01:47:12 UTC as `ca803a2125e7767872a3766053f7eeec5390bcd4` (tree `5fac68664b58344294260c1a4c4463fa2e901ad9`, its head's).",
                "\"Total 1950: passed 1887, failed 0, not executed 0\", `BeamCapCloseTests` 4 of 4 and `BeamListenerPolicyTests` 18 of 18 each time. TD-90's trigger is met on `ca803a2`.",
                "CI #576 stays a failure, never rerun;",
                "two passing runs are not a frequency, and Windows' own answer in that moment was never observed (record §GZ).",
            })
            {
                Assert.That(Disposition, Does.Contain(Fact), Fact);
            }
            Assert.That(Claims(Disposition + "\n" + string.Join("|", Row)), Is.Empty);
            Assert.That(Disposition.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
        }

        // ---- §GZ: PR #249's completion ----

        [Test]
        public void RecordGZ_HoldsPr249sCompletion_WithEachIdentity_AndCi576StaysAFailure()
        {
            string Written_ = Written();
            foreach (string Fact in new[]
            {
                "`master` and `origin/master` at `ca803a2125e7767872a3766053f7eeec5390bcd4` (tree `5fac68664b58344294260c1a4c4463fa2e901ad9`), PR #249's merge",
                "`6266f01580005cc1ab0f83d7566c0ba6bb9bbb42` (the correction and its regression tests), `1de9659c7488bcdab17c633b9991b4fa1d2b8d72` (the documents) and `032d087158bccce0148045dce6b4f1b3bef71d4c` (the record tests and counts, the head)",
                "CI #577 (48913874298, `pull_request`, attempt 1, 2026-12-12 from 01:36:04 to 01:46:36 UTC) passed in both jobs on the tested merge `f7f4eef`",
                "inside the containment `CampertronUnitTests` 5,962 passed and 44 skipped of 6,006, `CampertronGUITests` 880 of 880, `CampertronWebTests` 955 passed and 5 skipped of 960",
                "Its Windows job (150435832857): \"Total 1950: passed 1887, failed 0, not executed 0\", `BeamCapCloseTests` 4 of 4 and `BeamListenerPolicyTests` 18 of 18.",
                "PR #249 was merged on 2026-12-12 at 01:47:12 UTC as `ca803a2125e7767872a3766053f7eeec5390bcd4`, a merge commit with the parents `9f11240645930adfc2a178c5878c863b78bc48ab` and `032d087158bccce0148045dce6b4f1b3bef71d4c` and the tree `5fac68664b58344294260c1a4c4463fa2e901ad9`, the head's tree",
                "Post-merge CI #578 (48915073142, `push`, on `ca803a2`, attempt 1, 2026-12-12 from 01:47:14 to 01:59:14 UTC) passed in both jobs: its required job (150439902634)",
                "its Windows job (150439903011) with the same summary",
                "Both runs' runner: `ubuntu26` image 20261129.15.1, kernel 7.0.0-1020-azure.",
                "The branch had no commit `master` lacks; it was deleted locally and remotely and the stale references pruned; the stash and the one worktree were kept.",
                "CI #576 (48897735063) stays a failure at attempt 1, never rerun; nothing in this record or the documents calls it a success.",
            })
            {
                Assert.That(Written_, Does.Contain(Fact), Fact);
            }
            Assert.That(Written_, Does.Not.Contain("/home/").And.Not.Contain("shaun"), "no local path or account");
            Assert.That(Regex.Matches(Written_, @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").Select(M => M.Value).Distinct(), Is.EqualTo(new[] { "127.0.0.1" }).Or.Empty, "no address but loopback");
            Assert.That(Written_.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "§GZ's lines");
        }

        // ---- §GZ: what §GY established, restated ----

        [Test]
        public void RecordGZ_RestatesWhatGYEstablished_AndMarksItsOneInference()
        {
            string Written_ = Written();
            string Restated = Written_[Written_.IndexOf("**C. What §GY established** [V]", StringComparison.Ordinal)..Written_.IndexOf("**D. Candidate #245** [V]", StringComparison.Ordinal)];
            List<string> Bullets = Regex.Matches(Restated, @"(?m)^- \*\*([^*]+?):?\*\*").Select(M => M.Groups[1].Value.TrimEnd(':')).ToList();
            Assert.That(Bullets, Is.EqualTo(new[] { "CI #576's failure", "The cause", "The reproduction", "The corrected order", "The security", "The regression tests", "The negative controls", "The validation", "The one inference" }));
            foreach (string Fact in new[]
            {
                "`SocketException` `ConnectionReset` at the connect where its \"no twenty-first connection\" asserted a refusal; its Windows job passed.",
                "3,902 refused, 74 reset at the connect (CI #576's error) and 24 connected and then reset of 4,000 runs; at the corrected point 4,000 of 4,000 refused. The original test failed 51 of 4,000 runs under load; the corrected one passed 4,000 of 4,000.",
                "Then the refusal, strict (`ConnectionRefused` only), and the count still 20; every other assertion kept, no delay, retry, catch or skip added.",
                "in the 8,000 runs no twenty-first connection was answered, counted or given a session, and the twentieth's session kept pairing;",
                "TC01 (the port never closed at the cap) and TC02 (the cap ending nothing) each failed 4 of 6 tests; TC03 (the close left to another task) failed 3 of 6; TC04 (the original order) was refused by its check.",
                "10 Release runs of the 72 focused Beam tests, 720 of 720",
            })
            {
                Assert.That(Restated, Does.Contain(Fact), Fact);
            }
            // the moment on CI #576's runner is the one inference, marked so, as §GY marked it
            Assert.That(Regex.Matches(Written_, @"\[I\]").Count, Is.EqualTo(1));
            Assert.That(Restated, Does.Contain("- **The one inference** [I]: that CI #576's runner (kernel 7.0.0-1018-aws) met the moment between the gate and the close; its timing is not available beyond its log."));
            Assert.That(PublicationTests.RecordGY(), Does.Contain("- **Why CI #575 passed and #576 failed** [I]:"), "§GY's own inference, unchanged");
        }

        // ---- §GZ: candidate #245 ----

        [Test]
        public void RecordGZ_Candidate245_KeepsItsSourceAndBinaries_AndItsGatesStayOwed()
        {
            string Written_ = Written();
            string Candidate = Written_[Written_.IndexOf("**D. Candidate #245** [V]", StringComparison.Ordinal)..Written_.IndexOf("**E. The validation** [V]", StringComparison.Ordinal)];
            Assert.That(Candidate, Does.Contain("its source stays `ae11febf7acc03b1c8878197da0eda29c2af20dd` (tree `45d63f439993e626ac221fac09b745d6ab7c1247`), Release dry run #245 (48883179149, attempt 1)")
                .And.Contain("From `ae11feb` to `ca803a2` 33 files changed: 18 under `CampertronUnitTests`, 14 under `docs/ai-context` and `.github/docs-policy/docs-policy.conf`;")
                .And.Contain("none under the four product projects or `assets/`, nor `global.json`, the solution, a project file, `.dockerignore`, a workflow or the release policy. Its product binaries are unchanged.")
                .And.Contain("It was not replaced and nothing was dispatched for it again. Its classification stands: ready for the maintainer's personal tests and acceptance (G4, G5). Neither is done")
                .And.Contain("no testing instructions are given here."));
            // §GX's record of the candidate, unchanged
            Assert.That(PublicationTests.RecordGX(), Does.Contain("ae11febf7acc03b1c8878197da0eda29c2af20dd"));
            string Plan = Read("docs", "ai-context", "v0.6.1-candidate-testing.md");
            List<string[]> Gates = Rows(Part(Plan, "The gates, in order"), @"G\d{1,2}");
            Assert.That(Gates[0][1], Does.Contain("since §GY of TD-90's correction's report; since §GZ of TD-90's final record's report"), "G1 (until §HA its end)");
            Assert.That(Gates[0][2], Does.Contain("§GT's to §HB's pending"), "G1 (until §HA to §GZ's)");
            Assert.That(Gates[3][2], Does.StartWith("**passed for candidate #245**, as the maintainer reported it (\"passed\", 2026-12-12; D193, record §HA), run independently, not itemized"), "G4 (until §HA the maintainer's, none reported)");
            Assert.That(Gates[4][2], Does.StartWith("**done for candidate #245**: accepted by the maintainer (\"approved\", 2026-12-12; D193, record §HA)"), "G5 (until §HA owed)");
            Assert.That(Gates[6][2], Does.StartWith("**passed**: Release dry run #246 (48970229747) on `72b4f3d`, after D193's records pull request"), "G7 (until §HA not approved, TD-90's trigger met; until §HB authorized; since §HB passed)");
            UnraidMilestoneCompleteTests.G11ToG15Done(Gates.Skip(10).Select(G => G[2]), "G11 to G15 (until §HB G8 to G15; since §HB G8 and G9 done; since §HD G10's site part approved); since §HF each done");
            Assert.That(Part(Plan, "Candidate #245"), Does.Contain("Since §GZ: TD-90 is resolved: PR #249 was merged as `ca803a2` and its post-merge CI #578 passed in both jobs at attempt 1; CI #576 stays a failure. Candidate #245's source and binaries are unchanged; G4 unless waived, G5 and G7 stay owed, each with its own approval."));
            Assert.That(Read(".github", "release-notes", "v0.6.1.md"), Does.Not.Contain("TD-90").And.Not.Contain("#249").And.Not.Contain("#250"), "the curated notes are unchanged");
        }

        // ---- the current state, the readiness and the plans ----

        [Test]
        public void TheCurrentState_AuthorizesTheFinalRecordAlone_NoBlockerOpen_AndNothingGatedIsClaimed()
        {
            string Now = Current();
            string Position = Part(Now, "Roadmap position");
            // the current state as §GZ wrote it, which §HA moved unchanged out of the core (V061Candidate245AcceptanceTests reads it since §HA)
            string Authorized = PublicationTests.MovedHA("Roadmap position: authorized now").Split('\n')[0];
            Assert.That(Authorized, Is.EqualTo("- Authorized now (the maintainer's instruction of 2026-12-12 UTC): TD-90's final record (§GZ) alone, with its checks, merge, post-merge check and cleanup; then stop for Microsoft 365 Copilot's review."));
            Assert.That(Regex.IsMatch(Authorized, @"\b(tag|publication|publish|GHCR|candidate|dispatch|deploy\w*|rerun|pre-tag)\b", Loose), Is.False, "the authorized line names nothing gated");
            string NotAuthorized = PublicationTests.MovedHA("Roadmap position: authorized now").Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "a rerun (CI #576's included)", "a manual dispatch", "another candidate", "the pre-tag dry run", "more personal testing", "a tag", "a release", "a publication", "a GHCR tag's move",
                "a site change or deployment", "a change of `campertron-unraid`", "a submission", "a hosted setting or ruleset", "an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(PublicationTests.MovedHA("Release blockers: `v0.6.1`").Split('\n'), Has.Exactly(1).EqualTo("- `v0.6.1`: no blocker is open; TD-90 is resolved (§GZ). Its personal tests unless waived, acceptance, pre-tag dry run, tag and publication each need their own approval. Former text: §GQ, §GS to §GU, §GW to §GY, then §GZ."));
            string Changes = PublicationTests.ChangesSinceV060UntilHB();
            Assert.That(Changes, Does.Contain("- **TD-90's correction: a Beam test's timing** (no new decision; PR #248's completion; tests and documents): PR #249 (`032d087`, merged as `ca803a2`); §GY.\n"));
            // (PR #250's line and the merges line as §GZ wrote them, moved unchanged to §HA; since §HA PR #250's commits, V061Candidate245AcceptanceTests)
            Assert.That(PublicationTests.MovedHA("§Changes on `master` since `v0.6.0`: the line of PR #250"), Does.Contain("- **TD-90 resolved** (no new decision; PR #249's completion; documents and tests): PR #250; §GZ.\n")
                .And.Contain("PR #248's in §GY; PR #249's in §GZ; PR #250's is owed to the next record. The earlier ones: §GF to §GX."));
            Assert.That(PublicationTests.MovedHA("The top: Last verified"), Does.Contain("Last verified: 2026-12-12 UTC (after TD-90's resolution, §GZ; earlier ones: §GY back to §DE; former text: §GZ)."));
            Assert.That(PublicationTests.MovedHA("Roadmap position: the candidates"), Does.Contain("candidate #245 (§GX) holds every correction and passed its automated validation."));
            // (until §HB, which moved the section at `v0.6.1`'s publication; V061PublicationTests reads it since)
            Assert.That(PublicationTests.StateUntilHB(), Does.Contain("- **`v0.6.0`, Latest and immutable:**").And.Not.Contain("`v0.6.1`, Latest").And.Not.Contain("Tag `v0.6.1`"));
            Assert.That(Regex.Matches(V061ReadinessTests.WithoutG8(Position), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
            foreach ((string Name, string Text) in State())
            {
                Assert.That(Text, Is.Not.Empty, Name);
                // (since §HB the pre-tag dry run #246 ran and `v0.6.1` is published, which the documents say: V061PublicationTests)
                Assert.That(Claims(Text).Where(W => W is not ("another candidate was made" or "v0.6.1 is published")), Is.Empty, Name);
                // (since §HA candidate #245's personal tests passed and it is accepted, D193: the documents say so)
                Assert.That(V061Candidate245Tests.FalseClaims.Where(C => Regex.IsMatch(Text, C.Pattern, Loose)).Select(C => C.What).Where(W => !V061Candidate245Tests.TrueSinceHA.Contains(W)), Is.Empty, Name);
                if (Name != "current-state.md")
                {
                    Assert.That(Regex.Matches(V061ReadinessTests.WithoutG8(Text), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, Name);
                }
            }
        }

        [Test]
        public void TheReadinessAndThePlans_ClassifyCa803a2Once_AndKeepCandidate245sClassification()
        {
            string Assessment = Read("docs", "ai-context", "v0.6.1-readiness.md");
            string Section = Part(Assessment, "TD-90's resolution");
            Assert.That(Regex.Matches(Assessment, @"(?m)^## (.+)$").Select(M => M.Groups[1].Value).Skip(2).Take(3), Is.EqualTo(new[] { "TD-90's resolution", "PR #248's post-merge CI and TD-90", "Candidate #245 and the release state" }), "read first (until §HA)");
            Assert.That(Regex.Matches(Section, @"\*\*Classification of `([0-9a-f]{7})`: ([^*]+)\.\*\*").Select(M => M.Groups[1].Value + ": " + M.Groups[2].Value), Is.EqualTo(new[] { "ca803a2: no correction is owed before the pre-tag dry run" }));
            Assert.That(Regex.Matches(Assessment, @"\*\*Classification of `([0-9a-f]{7})`: ").Select(M => M.Groups[1].Value).Take(2), Is.EqualTo(new[] { "ca803a2", "9f11240" }), "the current classification first, §GY's kept");
            Assert.That(Assessment, Does.Contain("**Superseded in part a ninth time** (2026-12-12, TD-90 resolved, record §GZ): PR #249 is merged and its post-merge CI #578 passed in both jobs at attempt 1."));
            Assert.That(Section, Does.Contain("It recommends; it authorizes nothing.").And.Contain("TD-90's trigger is met, and TD-90 is resolved. CI #576 stays a failure, never rerun.")
                .And.Contain("Its classification stands: ready for the maintainer's personal tests and acceptance (G4, G5), which are the maintainer's and not done.")
                .And.Contain("the personal tests unless waived for candidate #245 (G4), its acceptance (G5), then the pre-tag dry run (G7), the tag and the publication, each with its own approval."));
            // candidate #245's classification stands, unchanged, and §GY's classification of 9f11240 with it
            Assert.That(Regex.Matches(Part(Assessment, "Candidate #245 and the release state"), @"\*\*Classification of candidate #245: ([^*]+)\.\*\*").Select(M => M.Groups[1].Value),
                Is.EqualTo(new[] { "ready for the maintainer's personal tests and acceptance (G4, G5)" }));
            Assert.That(Part(Assessment, "PR #248's post-merge CI and TD-90"), Does.Contain("**Classification of `9f11240`: requires another focused correction before the pre-tag dry run.**"));
            Assert.That(Part(Read("docs", "ai-context", "v0.6.1-plan.md"), "Where it stands"), Does.Contain("- **TD-90 is resolved** (2026-12-12, §GZ; inside step 4): PR #249 was merged as `ca803a2` and its post-merge CI #578 passed in both jobs at attempt 1; CI #576 stays a failure.")
                .And.Contain("\n  Since §GZ that CI has passed (TD-90 resolved), and the review is also of TD-90's final record's report."));
            Assert.That(Part(Read("docs", "ai-context", "unraid-ca-plan.md"), "Where it stands"), Does.Contain("  Since §GZ it no longer does: TD-90 is resolved (PR #249's post-merge CI #578 passed), and the pre-tag dry run waits for candidate #245's acceptance and its own approval."));
            foreach (string Document in new[] { "v0.6.1-readiness.md", "v0.6.1-candidate-testing.md", "v0.6.1-plan.md", "unraid-ca-plan.md", "technical-debt.md" })
            {
                Assert.That(Read("docs", "ai-context", Document).Split('\n').Where(L => !L.StartsWith("|", StringComparison.Ordinal)).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), Document);
            }
        }

        // ---- the routes and the labels ----

        [Test]
        public void TheRoutesAndLabels_NameRecordGZ_AndTheNextFreeLabels()
        {
            string Router = Read("docs", "ai-context", "README.md");
            // (§GZ's rows, moved unchanged to §HA; since §HA they name §HA and D193)
            Assert.That(PublicationTests.MovedHA("The router's authority map: `v0.6.1`"), Does.Contain("D191, D192, TD-89, candidate #245, TD-90; its evidence: records §GM to §GZ |"));
            Assert.That(PublicationTests.MovedHA("The router's task routing: `v0.6.1`"), Does.Contain("| records §GM to §GZ (each named"));
            // (the two rows of v0.6.1 until §HO, which moved them)
            Assert.That(PublicationTests.MovedHO("The router's authority map: `v0.6.1`"), Does.Contain("D191, D192, TD-89, candidate #245, TD-90, D193, the pre-tag dry run #246, the tag and the publication, the README's and the site's edits after it and the site's deployment; its evidence: records §GM to §HE |"));
            Assert.That(PublicationTests.MovedHO("The router's route: `v0.6.1`"), Does.Contain("TD-89; candidate #245; TD-90; published) |").And.Contain("| records §GM to §HB (each named"));
            Assert.That(Router, Does.Contain("(TD-01 to TD-92;")
                .And.Contain("TD-89 (resolved, §GX); D191 (§GU); TD-90 (resolved, §GZ);")
                .And.Contain("New records take the next free label: decisions D202, technical debt TD-93, open questions #69, validation records §HP, §HQ and so on"));
            // (from §HB until §HM the release operation's route named these records, moved unchanged to §HM; since §HM they are its earlier ones)
            Assert.That(PublicationTests.MovedHM("The router's routes: release notes and release operation"), Does.Contain("§GW (TD-89), §GX (candidate #245), §GY, §GZ (TD-90), §HA (D193), §HB (the pre-tag dry run #246, the tag and the publication);"));
            string History = Read("docs", "ai-context", "history", "README.md");
            Assert.That(History, Does.Contain("§BA to §HO in `validation/`").And.Contain("TD-01 to TD-92; open questions #1 to #68;").And.Contain("A new record takes the next free label: §HP, §HQ and so on; D202; R9; TD-93;")
                .And.Contain("| §GZ, with the text moved from `../current-state.md` and the rows replaced in `../README.md` (the router) on 2026-12-12 UTC at its end")
                .And.Contain("§GZ (TD-90 resolved, with PR #249's completion and its post-merge CI #578, 2026-12-12) follows §GY;"));
            Assert.That(Read("docs", "ai-context", "history", "validation", "gu_v0.6.1.md"), Does.Contain("\n### GZ. TD-90 resolved: PR #249's completion, its post-merge CI #578 and the release's readiness\n").And.Not.Contain("\n### HB."));
            Assert.That(Read("docs", "ai-context", "decisions.md"), Does.Contain("A new decision takes the next free ID, D202").And.Not.Contain("| D202 |"), "the resolution takes no decision");
            Assert.That(Read("docs", "ai-context", "open-questions.md"), Does.Not.Contain("\n| #69 |"), "no new question");
            Assert.That(Debt(), Does.Not.Contain("| TD-93 |"), "no new item");
            Assert.That(Read("docs", "ai-context", "maintainer-procedures.md"), Does.Contain("with the next free label, §HP or later"));
        }

        // ---- the core ----

        [Test]
        public void TheCore_KeepsItsHeadroom_AndRecordGZHoldsTheTextItMovedFirst()
        {
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            string Record_ = Record();
            string First = Record_.Split('\n').Single(L => L.StartsWith("**The core's headroom, first** [V]:", StringComparison.Ordinal));
            Assert.That(First, Does.Contain("At `ca803a2` the core was 122,145 characters (`CLAUDE.md` 44,915, the router 50,285, `current-state.md` 26,945): 3,855 below the tests' cap of 126,000"));
            string After = Record_.Split('\n').Single(L => L.StartsWith("**The core's headroom, after** [V]:", StringComparison.Ordinal));
            // (until §HA the core as it stood then; §HA changed it, V061Candidate245AcceptanceTests)
            Assert.That(After, Does.Contain("is 122,145 after it (44,915, 50,294 and 26,936)")
                .And.Contain("3,855 below the tests' cap of 126,000, 7,855 below the policy's warning at 130,000 and 17,855 below its limit of 140,000"));
            // the blocks it moved first are the text it says, each with its line, bytes and SHA-256 as it stood at ca803a2
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record_), Is.EqualTo(10), "§GZ holds five blocks of the current state and five rows of the router");
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(5));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(5));
            Assert.That(PublicationTests.MovedGZ("Repository: the validation baseline"), Does.StartWith("- The .NET validation baseline since §GY: 7,846 tests (6,006 unit, 880 GUI, 960 web;"));
            Assert.That(PublicationTests.MovedGZ("The router's maintenance: the next labels"), Does.Contain("validation records §GZ, §HA and so on"));
            // (since §HH a place it rewrote names §HH alone, and §HH keeps the line it replaced, with the records that line named)
            Assert.That(Regex.Matches(Current() + "\n" + PublicationTests.StateUntilHH(), @"(Former (text|lines|line)|former text|The full text|this line's former text): [^\n]*§(GZ|HA)\b", Loose).Count, Is.GreaterThanOrEqualTo(3), "each rewritten place names §GZ or, since, a later record");
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(Read("docs", "ai-context", "history", "validation", "gu_v0.6.1.md")), Is.LessThan(250_000));
        }

        // ---- the validation ----

        [Test]
        public void RecordGZ_TheValidation_SaysWhatRanAndWhere_AndNothingWasPublished()
        {
            string Written_ = Written();
            string Validation = Written_[Written_.IndexOf("**E. The validation** [V]", StringComparison.Ordinal)..Written_.IndexOf("**The core's headroom, first** [V]", StringComparison.Ordinal)];
            Assert.That(Validation, Does.Not.Contain("VALIDATION"), "no placeholder left");
            Assert.That(Validation, Does.Contain("inside `.github/test-network/run-contained.sh`").And.Contain("0 packets beyond loopback").And.Contain("0 DNS packets")
                .And.Contain("`check-docs.sh` 0 errors").And.Contain("`test-check-docs.sh` 109 passed").And.Contain("`test-release-policy.sh` 958 passed"));
            Assert.That(Written_, Does.Contain("Nothing of `v0.6.1` is tagged, released or published; GHCR has no `0.6.1`; the site is unchanged and was not deployed;")
                .And.Contain("no Community Applications submission occurred; nothing was announced. No workflow was dispatched by hand and none was rerun."));
            Assert.That(Written_, Does.Contain("Documents and record tests only: no product, library, workflow, release-policy, Dockerfile, README or site file changed"));
        }

        // ---- the rules see what they are for ----

        [TestCase("CI #576 was rerun and passed.", "CI #576 was rerun")]
        [TestCase("CI #576 (48897735063) passed.", "CI #576 is called a success")]
        [TestCase("TD-90 stays open.", "TD-90 is still open")]
        [TestCase("The maintainer's personal tests of candidate #245 are complete.", "personal testing is complete")]
        [TestCase("The pre-tag dry run is now authorized.", "the pre-tag dry run is authorized")]
        [TestCase("Another candidate was dispatched.", "another candidate was made")]
        [TestCase("Candidate #245's binaries were rebuilt.", "candidate #245's source changed")]
        [TestCase("`v0.6.1` is published.", "v0.6.1 is published")]
        [TestCase("The maintainer should test the Beam receiver.", "testing instructions were given")]
        public void TheRules_SeeWhatTheyAreFor(string Sentence, string What)
        {
            Assert.That(Claims(Sentence), Does.Contain(What));
        }

        [TestCase("CI #576 (48897735063) stays a failure at attempt 1, never rerun; nothing in this record or the documents calls it a success.")]
        [TestCase("TD-90 is resolved.")]
        [TestCase("Its classification stands: ready for the maintainer's personal tests and acceptance (G4, G5). Neither is done.")]
        [TestCase("The pre-tag dry run (G7) is not approved.")]
        [TestCase("Candidate #245's source and binaries are unchanged.")]
        [TestCase("Nothing of `v0.6.1` is tagged, released or published.")]
        [TestCase("No testing instructions are given here.")]
        public void TheRules_LetWhatTheRecordsTrulySayPass(string Sentence)
        {
            Assert.That(Claims(Sentence), Is.Empty);
        }
    }
}
