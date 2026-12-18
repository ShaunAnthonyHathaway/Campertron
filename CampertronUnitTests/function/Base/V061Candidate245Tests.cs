using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §GX, read as files of the repository: PR #247's completion (CI #573, the merge, its post-merge CI #574 at attempt 1)
    // and TD-89 resolved; candidate #245's one dispatch, its run, its 18 artifacts and their sums; its automated validation, each
    // check saying what ran and where, none a person's test; the builds prepared without testing instructions; the current state,
    // the readiness and the plans, which classify the candidate once and authorize no tag or publication; the routes and labels;
    // and the core's headroom with the blocks §GX moved out of it first. Since record §GY (TD-90) what this class read as current
    // until §GY it reads where §GY moved it (`PublicationTests.MovedGY`). Read-only; nothing is run, fetched or written.
    public class V061Candidate245Tests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Record() => PublicationTests.RecordGX();

        // §GX without the blocks it moved out of the core, which keep the former text as it was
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

        // what no current document or §GX may claim of candidate #245, each by a rule a sentence that says it is seen by
        internal static readonly (string What, string Pattern)[] FalseClaims =
        {
            ("Release dry run #245 was rerun", @"(?:\bRelease dry run )?#245 (was|has been|is) (now )?(re-?run|retried|run again|re-?attempted)\b|\b(reran|re-ran|retried) (Release dry run )?#245\b|#245\b[^.\n]*\battempt 2\b"),
            ("another candidate was dispatched", @"\b(a second|another|one more) (candidate|dispatch|manual dispatch) (was|has been) (made|dispatched|created|started)\b|\bdispatched (twice|again)\b"),
            ("a person tested candidate #245", @"\bcandidate #245\b[^.\n]*\b(personal tests?|the maintainer's tests?) (passed|failed|(is|are|were) (complete|done|insufficient|passed|failed))\b|\bPT0\d\b[^.\n]*\b(for|of|on) candidate #245\b[^.\n]*\b(passed|failed)\b"),
            ("candidate #245 is accepted", @"\bcandidate #245 (is|was|has been) (now )?accepted\b|\baccepted candidate #245\b"),
            ("TD-89 still blocks", @"\bTD-89 (is|stays|remains) (still )?open\b|\bTD-89\b[^.\n]*\bblocks (a new candidate's|the) dispatch\b|^\| TD-89 \|[^\n]*\| open \|"),
            ("#245 proves the runner", @"#245\b[^.\n]*\bprov(es|ed) (that )?(#244|the runner|its environment)\b|\b(#244's|the runner's) (failure|race|environment) (is|was) (now )?(proven )?(resolved|fixed|explained)\b"),
            ("testing instructions were given", @"\b(the maintainer|Shaun) (should|must|needs to) (test|run|try|check|open|click)\b|(?<!\bno )\btest(ing)? instructions (are|were) (given|written|included|provided)\b"),
        };

        // what D193 made true (§HA): the maintainer reported candidate #245's personal tests passed and accepted it; the documents
        // written since say so, and the rules stay strict for what §GX wrote
        internal static readonly string[] TrueSinceHA = { "a person tested candidate #245", "candidate #245 is accepted" };

        private static List<string> Claims(string Text) =>
            FalseClaims.Where(C => Regex.IsMatch(Text, C.Pattern, Loose)).Select(C => C.What).ToList();

        private static IEnumerable<(string Name, string Text)> State() => new[]
        {
            ("current-state.md", Current()), ("technical-debt.md", Read("docs", "ai-context", "technical-debt.md")), ("v0.6.1-plan.md", Read("docs", "ai-context", "v0.6.1-plan.md")),
            ("v0.6.1-readiness.md", Part(Read("docs", "ai-context", "v0.6.1-readiness.md"), "Candidate #245 and the release state")),
            ("v0.6.1-candidate-testing.md", Read("docs", "ai-context", "v0.6.1-candidate-testing.md")), ("unraid-ca-plan.md", Part(Read("docs", "ai-context", "unraid-ca-plan.md"), "Where it stands")),
            ("§GX", Written()),
        };

        // ---- PR #247's completion and TD-89 ----

        [Test]
        public void RecordGX_HoldsPr247sCompletion_AndTd89ResolvedByItsPostMergeCi_And244NeverRerun()
        {
            string Record_ = Written();
            foreach (string Identity in new[] { "42a3616b9fa98ac80cf52c792e4c5f3e806e4781", "789f199ad7856c5e7a4c574669425a758846ea4b", "ae11febf7acc03b1c8878197da0eda29c2af20dd",
                "45d63f439993e626ac221fac09b745d6ab7c1247", "CI #573 (48861889347,", "150254734470", "150254734105", "Post-merge CI #574 (48864218782,", "150263003490", "150263002380" })
            {
                Assert.That(Record_, Does.Contain(Identity), Identity);
            }
            Assert.That(Record_, Does.Contain("PR #247 was merged on 2026-12-11 at 20:00:31 UTC as `ae11febf7acc03b1c8878197da0eda29c2af20dd`, a merge commit with the parents `789f199ad7856c5e7a4c574669425a758846ea4b` and `42a3616b9fa98ac80cf52c792e4c5f3e806e4781` and the tree `45d63f439993e626ac221fac09b745d6ab7c1247`, the head's tree"));
            Assert.That(Record_, Does.Contain("**B. TD-89 resolved** [V]: its trigger is met: PR #247 merged and its post-merge CI #574 passed in both jobs at attempt 1, so CB02 is met on `ae11feb`.")
                .And.Contain("`CampertronWebTests` 951 passed and 9 skipped of 960, none failed").And.Contain("Release dry run #244 stays a failure, never rerun. One passing verify job is not a frequency"));
            // the index row resolved, the record history with its disposition, §GW's text unchanged
            string Row = Read("docs", "ai-context", "technical-debt.md").Split('\n').Single(L => L.StartsWith("| TD-89 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("| resolved (§GX, 2026-12-11; tests only): PR #247 merged as `ae11feb`;").And.Contain("its post-merge CI #574 passed in both jobs at attempt 1")
                .And.Contain("#244 stays a failure, never rerun").And.EndWith("| [TD-89](history/technical-debt.md#td-89) |"));
            string History = Read("docs", "ai-context", "history", "technical-debt.md");
            Match Moved = Regex.Match(History, @"\n### TD-89\n(.*?)(?=\n## |\n### |$)", RegexOptions.Singleline);
            Assert.That(Moved.Success, Is.True, "TD-89's record is history");
            Assert.That(Moved.Groups[1].Value, Does.Contain("Disposition: open, blocking a new candidate's dispatch until PR #247 is merged and its post-merge CI passes in both jobs at attempt 1.")
                .And.Contain("**Disposition:** resolved (§GX, 2026-12-11; the record above moved unchanged from `../technical-debt.md`, where it was current until then)."));
            Assert.That(Record_, Does.Not.Contain("rerun #244").And.Not.Contain("#244 was rerun"));
        }

        // ---- candidate #245 ----

        [Test]
        public void RecordGX_HoldsCandidate245sIdentity_ItsOneDispatch_ItsJobs_AndEveryArtifactsSum()
        {
            string Record_ = Written();
            Assert.That(Record_, Does.Contain("one manual dispatch, `gh workflow run release.yml --ref master`, at 2026-12-11 21:50:17 UTC made Release dry run #245, run 48883179149, `workflow_dispatch`, attempt 1, on `master` at `ae11febf7acc03b1c8878197da0eda29c2af20dd` (tree `45d63f439993e626ac221fac09b745d6ab7c1247`)")
                .And.Contain("Its programs say `0.0.0-dryrun.245+ae11febf7acc03b1c8878197da0eda29c2af20dd`.")
                .And.Contain("Its 30 jobs: 28 succeeded and the two publication jobs, \"Publish image to GHCR\" and \"Create GitHub release\", were skipped.")
                .And.Contain("\"Release verify\" (150329873801,").And.Contain("Nothing was rerun."));
            // the 16 archives, each named for the run's version, with its size and its SHA-256, all distinct
            List<string[]> Archives = Regex.Matches(Record_, @"^\| `(campertron-(console|gui)-0\.0\.0-dryrun\.245-([a-z0-9-]+)\.(tar\.gz|zip))` \| ([\d,]+) \| `([0-9a-f]{64})` \|$", RegexOptions.Multiline)
                .Select(M => new[] { M.Groups[2].Value, M.Groups[3].Value, M.Groups[4].Value, M.Groups[6].Value }).ToList();
            Assert.That(Archives, Has.Count.EqualTo(16));
            string[] Targets = { "linux-arm", "linux-arm64", "linux-x64", "osx-arm64", "osx-x64", "win-arm64", "win-x64", "win-x86" };
            foreach (string Program in new[] { "console", "gui" })
            {
                Assert.That(Archives.Where(A => A[0] == Program).Select(A => A[1]).OrderBy(T => T, StringComparer.Ordinal), Is.EqualTo(Targets), Program);
            }
            Assert.That(Archives.All(A => A[2] == (A[1].StartsWith("win-", StringComparison.Ordinal) ? "zip" : "tar.gz")), Is.True, "Windows zips, the others tarballs");
            Assert.That(Archives.Select(A => A[3]).Distinct().Count(), Is.EqualTo(16), "sixteen sums");
            Assert.That(Record_, Does.Contain("`SHA256SUMS.txt`: 16 lines, 1,846 bytes, SHA-256 `5a3b618c12d26ef0beac3b490bf09c3248c573beaf72e114137cbab4a94f1ab9`")
                .And.Contain("the OCI archive, 288,282,112 bytes, SHA-256 `cee9948b30b90aab8cb7d98cf48e720d89a895e064daadc7ae7102908f7f7772`")
                .And.Contain("its index `sha256:f72330d62a4bcd31c3adc9fb592b26c8c96bfa797fa1a223888e5f648821c927`")
                .And.Contain("linux/amd64 `sha256:ed346cc072cf5f6eca32e15a6e3cdf07e5a99a83d506859ec06de49e24649bf5`").And.Contain("linux/arm64 `sha256:b26df6bb5fc23b069fde1749200e0bb1ba27dd6246f8fb481e9f84952c2f56f8`"));
            // the corrections it holds, each an ancestor of its commit
            foreach (string Correction in new[] { "(PR #238, `8de768f`)", "(PR #239, `5d9f96a`)", "(D189, PR #241, `1ab5632`)", "(D191, PR #245, `62abeec`)", "(D192, PR #246, `789f199`)", "(PR #247, `ae11feb`)" })
            {
                Assert.That(Record_, Does.Contain(Correction), Correction);
            }
            Assert.That(Record_, Does.Contain("8,055 bytes with the SHA-256 `a0407d549ae5e75be4041527091a4e671e29b99d8db1b902e67bcbb46d4bef4f`, §GV's"), "the curated fragment unchanged");
        }

        [Test]
        public void RecordGX_TheAutomatedValidation_EachCheckSaysWhatRan_AndNoneIsAPersonsTest()
        {
            string Record_ = Written();
            foreach (string Check in new[] { "- **CB01, CB02:**", "- **CB03:**", "- **CB04:**", "- **CB05:**", "- **CB06:**", "- **CB07:**", "- **CB08:**", "- **CB09:**", "- **CB10, CB11** (after the run):", "- **CB12** (" })
            {
                Assert.That(Record_, Does.Contain(Check), Check);
            }
            Assert.That(Record_, Does.Contain("win-x86 as compatibility execution on 64-bit Windows, linux-arm emulated (QEMU 8.2.2, pinned), each named so"), "never more than ran (ER-28)");
            Assert.That(Record_, Does.Contain("every version text in the 16 archives is `0.0.0-dryrun.245+ae11feb` only"));
            Assert.That(Record_, Does.Contain("13,934 bytes, SHA-256 `f924961cd31d716e5c082fa614b7e86be909957a65e32c1ba85a2a36bee5361b`, without `dryrun`"), "the notes as a tag run would compose them");
            Assert.That(Record_, Does.Contain("Every container's sender showed This computer and did not let it be taken (the reason's words were not read)."), "what was not read is said");
            Assert.That(Record_, Does.Contain("The same check on candidate #242's console showed its defect (one more copy of the choices for each try), so it detects it."), "D191's check is a detector");
            Assert.That(Record_, Does.Contain("**G. The harness's own slips** [V], none a product's:"), "the harness's slips said, not hidden");
            // the limits: what ran where, no person's test, the personal tests the maintainer's own
            Assert.That(Record_, Does.Contain("no person has used candidate #245").And.Contain("never between two computers and never on the Unraid server")
                .And.Contain("The maintainer's personal tests (G4) are the maintainer's, independent of this record; none is reported here, and none is called passed, failed or owed by it."));
            Assert.That(Record_, Does.Contain("**Classification of candidate #245: ready for the maintainer's personal tests and acceptance (G4, G5).**"));
            Assert.That(Record_, Does.Contain("One workflow was dispatched by hand, Release dry run #245, once; none was rerun."));
            // nothing a session must not keep: no pairing or setup code, no address but loopback's
            Assert.That(Regex.IsMatch(Record(), "[A-Z2-9]{4}-[A-Z2-9]{4}-[A-Z2-9]{4}"), Is.False, "no code");
            Assert.That(Regex.Matches(Record_, @"(?<![\d.])(\d{1,3}\.){3}\d{1,3}(?![\d.])").Select(M => M.Value).Distinct(), Is.SubsetOf(new[] { "127.0.0.1" }), "no address but loopback's");
            Assert.That(Record_, Does.Not.Contain("/home/shaun"), "the prepared folder by its home-relative path only");
            Assert.That(Claims(Record_), Is.Empty);
            Assert.That(V061CandidateAcceptanceTests.Claims(Record_), Is.Empty);
        }

        [Test]
        public void RecordGX_TheBuildsPrepared_KeepTheArchives_AndCarryNoTestingInstructions()
        {
            string Record_ = Written();
            Assert.That(Record_, Does.Contain("**H. The builds prepared** [V] (the instruction's step 6; no test was run in them): the folder `~/campertron-v061-candidate-245` on the Linux computer:")
                .And.Contain("`downloads/` holds the run's original files, read-only").And.Contain("`linux-x64/` and `win-x64/` the four programs extracted from them")
                .And.Contain("each extracted folder against its archive byte for byte").And.Contain("No testing instructions were written or given."));
            string Plan = Part(Read("docs", "ai-context", "v0.6.1-candidate-testing.md"), "Candidate #245");
            Assert.That(Plan, Does.Contain("no testing instructions are given with them").And.Contain("The maintainer's personal tests (G4) are the maintainer's, run independently; this plan reports none for candidate #245"));
            Assert.That(Regex.IsMatch(Plan + Record_, @"\|\s*PT0\d\s*\|[^\n]*#245", Loose), Is.False, "no personal-test row of candidate #245");
        }

        // ---- the current state, the readiness and the plans ----

        [Test]
        public void TheCurrentStateUntilGY_SaidCandidate245_NoBlockerOpen_AndAuthorizedNoLaterGate()
        {
            string Now = Current();
            string Position = Part(Now, "Roadmap position");
            // the current state as §GX wrote it, which §GY moved unchanged out of the core (V061BeamTimingTests reads it since §GY)
            string Authorized = PublicationTests.MovedGY("Roadmap position: authorized now");
            Assert.That(Authorized, Is.EqualTo("- Authorized now (the maintainer's instruction of 2026-12-11 UTC): candidate #245's one dispatch, validation, Windows x64 and Linux x64 builds and records (§GX), with the pull request's checks, merge and cleanup; then stop for Microsoft 365 Copilot's review."));
            Assert.That(Regex.IsMatch(Authorized, @"\b(tag|publication|publish|GHCR|rerun|deploy\w*|pre-tag)\b", Loose), Is.False, "the authorized line names no later gate");
            string NotAuthorized = PublicationTests.MovedGY("Roadmap position: not authorized");
            Assert.That(NotAuthorized, Does.StartWith("  Not authorized and not begun: a manual dispatch beyond #245's, another candidate, the pre-tag dry run, a rerun, more personal testing, a tag, a release, a publication, a GHCR tag's move, a site change or deployment,")
                .And.EndWith("Former lines: §GM to §GV, then §GX."));
            // (the candidates' line and the next step as §GX wrote them, moved unchanged to §HA; since §HA candidate #245 is accepted)
            Assert.That(PublicationTests.MovedHA("Roadmap position: the candidates"), Does.Contain("candidate #245 (§GX) holds every correction and passed its automated validation."));
            Assert.That(PublicationTests.MovedHA("Roadmap position: authorized now"), Does.Contain("then candidate #245's later gates, each with its own approval (`v0.6.1-candidate-testing.md` §Candidate #245, §The gates, in order)."));
            Assert.That(PublicationTests.MovedGY("Release blockers: `v0.6.1`"), Does.Contain("- `v0.6.1`: no blocker is open (§GX): D191's console defect is corrected by PR #245 (§GU), TD-89 by PR #247 and its CI #574, and candidate #245 holds both.")
                .And.Contain("Its personal tests unless waived, acceptance, pre-tag dry run, tag and publication each need their own approval."));
            Assert.That(PublicationTests.MovedGY("Open risks: the tests and the network"), Does.Contain("TD-89 (§GX): resolved; Release dry run #245's verify job ran its correction once."));
            Assert.That(PublicationTests.ChangesSinceV060UntilHB(), Does.Contain("PR #247 (`42a3616`, merged as `ae11feb`); §GW."));
            Assert.That(PublicationTests.MovedGY("§Changes on `master` since `v0.6.0`: the line of PR #248 and the merges line"), Does.StartWith("- **`v0.6.1`'s candidate #245 and TD-89's resolution** (no new decision; PR #247's completion; documents and tests): PR #248; §GX.")
                .And.Contain("PR #246's in §GW; PR #247's in §GX; PR #248's is owed to the next record."));
            Assert.That(PublicationTests.MovedGY("The top: Last verified"), Does.StartWith("Last verified: 2026-12-11 UTC (after candidate #245, §GX;"));
            // since §GY PR #248's line names its commits (V061BeamTimingTests)
            Assert.That(PublicationTests.ChangesSinceV060UntilHB(), Does.Contain("PR #248 (`73cac7d`, merged as `9f11240`); §GX."));
            // (until §HB, which moved the section at `v0.6.1`'s publication; V061PublicationTests reads it since)
            Assert.That(PublicationTests.StateUntilHB(), Does.Contain("- **`v0.6.0`, Latest and immutable:**").And.Not.Contain("`v0.6.1`, Latest").And.Not.Contain("Tag `v0.6.1`"));
            Assert.That(Regex.Matches(V061ReadinessTests.WithoutG8(Position), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
            // (since §HA candidate #245's personal tests passed and it is accepted, D193: the documents say so)
            foreach ((string Name, string Text) in State())
            {
                Assert.That(Claims(Text).Where(W => Name == "§GX" || !TrueSinceHA.Contains(W)), Is.Empty, Name);
            }
            Assert.That(Claims(Authorized + "\n" + NotAuthorized), Is.Empty, "the moved lines");
            // the lines as the current state said them until §GX, moved unchanged to it
            Assert.That(PublicationTests.MovedGX("Roadmap position: authorized now"), Does.StartWith("- Authorized now (the maintainer's instruction of 2026-12-11 UTC): TD-89's tests-only correction alone"));
            Assert.That(PublicationTests.MovedGX("Release blockers: `v0.6.1`"), Does.Contain("TD-89 (§GW) blocks a new candidate's dispatch until PR #247's post-merge CI passes in both jobs at attempt 1."));
        }

        [Test]
        public void TheReadinessAndThePlans_ClassifyCandidate245Once_AndKeepEveryLaterGateItsOwn()
        {
            string Assessment = Read("docs", "ai-context", "v0.6.1-readiness.md");
            string Section = Part(Assessment, "Candidate #245 and the release state");
            Assert.That(Regex.Matches(Section, @"\*\*Classification of candidate #245: ([^*]+)\.\*\*").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "ready for the maintainer's personal tests and acceptance (G4, G5)" }));
            Assert.That(Assessment.IndexOf("## Candidate #245 and the release state", StringComparison.Ordinal), Is.LessThan(Assessment.IndexOf("## Release dry run #244 and TD-89", StringComparison.Ordinal)), "read first");
            Assert.That(Assessment, Does.Contain("**Superseded in part a seventh time** (2026-12-11, TD-89 resolved, record §GX)"));
            Assert.That(Section, Does.Contain("None is authorized by this assessment.").And.Contain("- **What is not shown:** no person has used candidate #245"));
            string Plan = Read("docs", "ai-context", "v0.6.1-candidate-testing.md");
            List<string[]> Gates = Rows(Part(Plan, "The gates, in order"), @"G\d{1,2}");
            Assert.That(Gates[1][2], Does.StartWith("**done for candidate #245**: Release dry run #245 on `ae11feb`"), "G2");
            Assert.That(Gates[2][2], Does.StartWith("**passed for candidate #245** (record §GX)"), "G3");
            Assert.That(Gates[3][2], Does.StartWith("**passed for candidate #245**, as the maintainer reported it (\"passed\", 2026-12-12; D193, record §HA), run independently, not itemized"), "G4 (until §HA the maintainer's, none reported)");
            Assert.That(Gates[4][2], Does.StartWith("**done for candidate #245**: accepted by the maintainer (\"approved\", 2026-12-12; D193, record §HA)"), "G5 (until §HA owed)");
            Assert.That(Gates[6][2], Does.StartWith("**passed**: Release dry run #246 (48970229747) on `72b4f3d`, after D193's records pull request"), "G7 (until §HA not approved, after the acceptance; until §HB authorized; since §HB passed)");
            UnraidMilestoneCompleteTests.G11ToG15Done(Gates.Skip(10).Select(G => G[2]), "G11 to G15 (until §HB G8 to G15; since §HB G8 and G9 done; since §HD G10's site part approved); since §HF each done");
            List<string[]> Checks = Rows(Part(Plan, "Automated candidate validation"), @"CB\d{2}");
            Assert.That(Checks.Select(C => C[0]), Is.EqualTo(Enumerable.Range(1, 12).Select(N => "CB" + N.ToString("00", System.Globalization.CultureInfo.InvariantCulture))));
            Assert.That(Checks.Select(C => C[2]), Is.All.StartWith("**passed** for candidate #245"));
            Assert.That(Part(Read("docs", "ai-context", "v0.6.1-plan.md"), "Where it stands"), Does.Contain("- **Candidate #245 is created and its automated validation passed** (2026-12-11, §GX; inside step 4)"));
            Assert.That(Part(Read("docs", "ai-context", "unraid-ca-plan.md"), "Where it stands"), Does.Contain("Since §GX the new candidate exists, #245, its automated validation passed; its personal tests and acceptance come next."));
            Assert.That(Read(".github", "release-notes", "v0.6.1.md"), Does.Not.Contain("#245").And.Not.Contain("TD-89"), "the curated notes are unchanged");
            foreach (string Text in new[] { Section, Part(Plan, "Candidate #245") })
            {
                Assert.That(Regex.Matches(V061ReadinessTests.WithoutG8(Text), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
            }
        }

        // ---- the routes and the labels ----

        [Test]
        public void TheRoutesAndLabels_NameRecordGX_AndTheNextFreeLabels()
        {
            string Router = DocumentationTests.Router();
            // (the rows §GY replaced as §GX wrote them, moved unchanged to §GY; the current ones: V061BeamTimingTests)
            Assert.That(PublicationTests.MovedGY("The router's authority map: `v0.6.1`"), Does.Contain("D191, D192, TD-89, candidate #245; its evidence: records §GM to §GX |"));
            Assert.That(PublicationTests.MovedGY("The router's task routing: Release operation"), Does.Contain("§GV (D192), §GW (TD-89), §GX (candidate #245);"));
            Assert.That(PublicationTests.MovedGY("The router's task routing: `v0.6.1`"), Does.Contain("TD-89; candidate #245) |").And.Contain("| records §GM to §GX (each named"));
            Assert.That(PublicationTests.MovedGY("The router's maintenance: the next labels"), Does.Contain("New records take the next free label: decisions D193, technical debt TD-90, open questions #68, validation records §GY, §GZ and so on"));
            Assert.That(Router, Does.Contain("§FR (TD-83), §GW, §GX (TD-89);").And.Contain("| records §HQ (the tag run's artifacts against the pre-tag dry run #254), §HN (candidate #253), §HB (the published archives against the pre-tag dry run #246), §GX (candidate #245), §GT (candidate #242), §GE")
                .And.Contain("TD-88 (resolved, §GT); TD-89 (resolved, §GX);")
                .And.Contain("New records take the next free label: decisions D207, technical debt TD-100, open questions #69, validation records §IF, §IG and so on"));
            string History = Read("docs", "ai-context", "history", "README.md");
            Assert.That(History, Does.Contain("§BA to §IE in `validation/`").And.Contain("A new record takes the next free label: §IF, §IG and so on; D207; R9; TD-100;")
                .And.Contain("| §GX, with the text moved from `../current-state.md` and the rows replaced in `../README.md` (the router) on 2026-12-11 UTC at its end")
                .And.Contain("§GX (`v0.6.1`'s candidate #245, with PR #247's completion and TD-89 resolved, 2026-12-11) follows §GW"));
            // (until §GY no record after §GX; since §GY its record follows, V061BeamTimingTests)
            Assert.That(Read("docs", "ai-context", "history", "validation", "gu_v0.6.1.md"), Does.Contain("\n### GY. TD-90's correction").And.Not.Contain("\n### HB."));
            Assert.That(Read("docs", "ai-context", "decisions.md"), Does.Contain("A new decision takes the next free ID, D207").And.Not.Contain("| D207 |"), "the candidate takes no decision");
            Assert.That(Read("docs", "ai-context", "maintainer-procedures.md"), Does.Contain("with the next free label, §IF or later"));
        }

        // ---- the core ----

        [Test]
        public void TheCore_KeepsItsHeadroom_AndRecordGXHoldsTheTextItMovedFirst()
        {
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            string Record_ = Record();
            string First = Record_.Split('\n').Single(L => L.StartsWith("**The core's headroom, first** [V]:", StringComparison.Ordinal));
            Assert.That(First, Does.Contain("At `ae11feb` the core was 122,131 characters (`CLAUDE.md` 44,915, the router 50,103, `current-state.md` 27,113): 3,869 below the tests' cap of 126,000"));
            string After = Record_.Split('\n').Single(L => L.StartsWith("**The core's headroom, after** [V]:", StringComparison.Ordinal));
            // (until §GY the core as it stood then; §GY changed it, V061BeamTimingTests)
            Assert.That(After, Does.Contain("is 122,123 after it (44,915, 50,204 and 27,004)")
                .And.Contain("3,877 below the tests' cap of 126,000, 7,877 below the policy's warning at 130,000 and 17,877 below its limit of 140,000"));
            // the blocks it moved first are the text it says, each with its line, bytes and SHA-256 as it stood at ae11feb
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record_), Is.EqualTo(15), "§GX holds eight blocks of the current state and seven rows of the router");
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(8));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(7));
            Assert.That(PublicationTests.MovedGX("Open risks: the Unraid milestone and container Beam"), Does.Contain("Untested: the corrected template; SQLite and the lock on the FUSE appdata path; Unraid 7.4.1's image updates and saved templates; the feed's fields; the 2FA acknowledgement."));
            Assert.That(PublicationTests.MovedGX("Repository: the validation baseline"), Does.StartWith("- The .NET validation baseline since §GW: 7,796 tests (5,956 unit, 880 GUI, 960 web;"));
            Assert.That(PublicationTests.MovedGX("The router's maintenance: the next labels"), Does.Contain("validation records §GX, §GY and so on"));
            Assert.That(Regex.Matches(Current(), @"(Former (text|lines|line)|former text|The full text|this line's former text): [^\n]*§(G[X-Z]|H[A-Z])\b", Loose).Count, Is.GreaterThanOrEqualTo(6), "each rewritten place names §GX or, since, a later record (since §HB six: the list of the changes since v0.6.0 moved)");
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(Read("docs", "ai-context", "history", "validation", "gu_v0.6.1.md")), Is.LessThan(250_000));
            foreach (string Document in new[] { "v0.6.1-readiness.md", "v0.6.1-candidate-testing.md", "v0.6.1-plan.md", "unraid-ca-plan.md" })
            {
                Assert.That(Read("docs", "ai-context", Document).Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), Document);
            }
            Assert.That(Record_.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "§GX's lines");
        }

        // ---- the rules see what they are for ----

        [TestCase("Release dry run #245 was rerun at attempt 2.", "Release dry run #245 was rerun")]
        [TestCase("Another candidate was dispatched after #245.", "another candidate was dispatched")]
        [TestCase("For candidate #245 the personal tests passed.", "a person tested candidate #245")]
        [TestCase("PT01 for candidate #245 failed.", "a person tested candidate #245")]
        [TestCase("Candidate #245 is accepted.", "candidate #245 is accepted")]
        [TestCase("TD-89 still blocks the dispatch: TD-89 stays open.", "TD-89 still blocks")]
        [TestCase("Release dry run #245 proves that the runner is fixed.", "#245 proves the runner")]
        [TestCase("The maintainer should test the Beam send on Windows.", "testing instructions were given")]
        public void TheRules_SeeWhatTheyAreFor(string Sentence, string What)
        {
            Assert.That(Claims(Sentence), Does.Contain(What));
        }

        [TestCase("One workflow was dispatched by hand, Release dry run #245, once; none was rerun.")]
        [TestCase("The maintainer's personal tests (G4) are the maintainer's, independent of this record; none is reported here, and none is called passed, failed or owed by it.")]
        [TestCase("No testing instructions were written or given.")]
        [TestCase("Release dry run #244 stays a failure, never rerun. One passing verify job is not a frequency.")]
        [TestCase("Its Windows x64 and Linux x64 builds are prepared; no testing instructions are given with them.")]
        public void TheRules_LetWhatTheRecordsTrulySayPass(string Sentence)
        {
            Assert.That(Claims(Sentence), Is.Empty);
        }
    }
}
