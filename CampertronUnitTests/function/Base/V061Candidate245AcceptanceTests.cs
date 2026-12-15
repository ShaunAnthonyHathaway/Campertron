using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §HA and D193, read as files of the repository: PR #250's completion (its commits, CI #579, the merge, its post-merge
    // CI #580 and the cleanup); candidate #245 verified again (its run, artifacts, sums, toolchain, the changes after it and the
    // notes' body); the maintainer's three decisions recorded as reported, in their order, nothing added to them: the personal tests
    // passed (G4), the acceptance (G5), the pre-tag dry run authorized (G7) on the release's commit, no tag; the current state, the
    // readiness and the plans, which classify candidate #245 as accepted and keep the tag and every later gate their own; the routes
    // and labels; and the core's headroom with the blocks §HA moved out of it first. Read-only; nothing is run, fetched or written.
    public class V061Candidate245AcceptanceTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Record() => PublicationTests.RecordHA();

        // §HA without the blocks it moved out of the core, which keep the former text as it was
        private static string Written()
        {
            string Record_ = Record();
            int Moved = Record_.IndexOf("**The text moved from the core**", StringComparison.Ordinal);
            Assert.That(Moved, Is.GreaterThan(0));
            return Record_[..Moved];
        }

        // a part of §HA from its opening words to the next part's
        private static string Between(string From, string To)
        {
            string Written_ = Written();
            int Start = Written_.IndexOf(From, StringComparison.Ordinal);
            int End = Written_.IndexOf(To, StringComparison.Ordinal);
            Assert.That(Start, Is.GreaterThanOrEqualTo(0), From);
            Assert.That(End, Is.GreaterThan(Start), To);
            return Written_[Start..End];
        }

        // D193's complete record in the decision log
        private static string Decision()
        {
            string Log = Read("docs", "ai-context", "history", "decision-log-d181.md");
            int Start = Log.IndexOf("\n### D193\n", StringComparison.Ordinal);
            Assert.That(Start, Is.GreaterThan(0), "D193's record exists");
            int End = Log.IndexOf("\n### ", Start + 1, StringComparison.Ordinal);
            return End < 0 ? Log[Start..] : Log[Start..End];
        }

        // the text of a second-level section of a document, without its heading
        private static string Part(string Document, string Heading)
        {
            Match Found = Regex.Match(Document + "\n## ", "\n## " + Regex.Escape(Heading) + "\n(.*?)(?=\n## )", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "the section \"" + Heading + "\" exists");
            return Found.Groups[1].Value;
        }

        // the lines of a document that §HA wrote: those that start with "Since §HA" (the earlier records' lines stay beside them)
        private static string SinceHA(string Document) => string.Join("\n", Document.Split('\n').Where(L => L.TrimStart().StartsWith("Since §HA", StringComparison.Ordinal)
            || L.StartsWith("- **Candidate #245 is accepted** (2026-12-12, D193, §HA;", StringComparison.Ordinal)));

        private static List<string[]> Rows(string Text, string FirstCell) =>
            Regex.Matches(Text, @"^\| *(" + FirstCell + @") *\|([^\n]*)\|[ \t]*$", RegexOptions.Multiline)
                .Select(M => new[] { M.Groups[1].Value.Trim() }.Concat(M.Groups[2].Value.Split('|').Select(C => C.Trim())).ToArray()).ToList();

        // what no text written since §HA may claim of the maintainer's decisions, the pre-tag dry run or v0.6.1, each by a rule a sentence that says it is seen by
        internal static readonly (string What, string Pattern)[] FalseClaims =
        {
            ("the tag was created", @"\b(the )?tag (`v0\.6\.1` )?(is|was|has been) (now )?(created|pushed|made)\b|\bTag `v0\.6\.1`|(?<!nothing of `)\bv0\.6\.1`? (is|was|has been) (now )?tagged\b"),
            ("v0.6.1 is published", @"(?<!nothing of `)\bv0\.6\.1`? (is|was|has been) (now )?(published|released|promoted)\b|\bGHCR('s)? `?0\.6\.1`? (is|was|has been) (now )?(pushed|published|created)\b"),
            ("a second dispatch or a rerun", @"\b(a second|another) (dispatch|pre-tag dry run) (is|was|has been) (now )?(made|dispatched|started|run|authorized)\b|\bdispatched (it )?again\b|(?<!\bnone )(?<!\bnever )\b(was|has been|were) (re-?run|retried)\b"),
            ("another candidate was made", @"\b(another|a new|a second|one more) candidate (was|has been|is) (now )?(created|dispatched|made|started|needed|required)\b|\bcandidate #245 (is|was|has been) (now )?(replaced|superseded|rejected)\b"),
            ("the pre-tag dry run ran before it ran", @"\bthe pre-tag dry run (\(G7\) )?(passed|succeeded|failed|ran|completed|was run|has run)\b|\bG7 (passed|succeeded|failed|is done|was done|completed)\b|\bRelease (dry )?run #24[6-9]\b"),
            ("individual personal tests were invented", @"\b(PT0[1-6]) (passed|was run|ran|was reported) for candidate #245\b|\bcandidate #245's (personal )?tests? (included|covered|were run on)\b|\bthe maintainer (tested|ran|checked|tried|used) [^.\n]{0,40}\bon (Windows|macOS|Linux|Unraid|a second computer)\b"),
            ("the personal testing is called insufficient", @"\b(personal tests?|personal testing|the maintainer's (tests?|testing))\b[^.\n]*\b(insufficient|inadequate|not enough|too limited|not sufficient)\b"),
            ("the notes changed", @"\bthe (curated )?(notes|fragment) (was|were|is|are|has been|have been) (now )?(changed|edited|corrected|rewritten|updated)\b"),
            ("testing instructions were given", @"\b(the maintainer|Shaun) (should|must|needs to) (test|run|try|check|open|click)\b|(?<!\bno )\btest(ing)? instructions (are|were) (given|written|included|provided)\b"),
        };

        private static List<string> Claims(string Text) =>
            FalseClaims.Where(C => Regex.IsMatch(Text, C.Pattern, Loose)).Select(C => C.What).ToList();

        // what §HA wrote or changed in the current documents and the decision log
        private static IEnumerable<(string Name, string Text)> State() => new[]
        {
            ("current-state.md", Current()),
            ("v0.6.1-readiness.md", Part(Read("docs", "ai-context", "v0.6.1-readiness.md"), "Candidate #245's acceptance and the pre-tag dry run")),
            ("v0.6.1-candidate-testing.md", SinceHA(Read("docs", "ai-context", "v0.6.1-candidate-testing.md"))),
            ("v0.6.1-plan.md", SinceHA(Part(Read("docs", "ai-context", "v0.6.1-plan.md"), "Where it stands"))),
            ("unraid-ca-plan.md", SinceHA(Part(Read("docs", "ai-context", "unraid-ca-plan.md"), "Where it stands"))),
            ("D193", Decision()),
            ("§HA", Written()),
        };

        // ---- §HA: PR #250's completion ----

        [Test]
        public void RecordHA_HoldsPr250sCompletion_WithEachIdentity()
        {
            string Completion = Between("**A. PR #250's completion** [V]", "**B. Candidate #245, verified again** [V]");
            foreach (string Fact in new[]
            {
                "two commits on `ca803a2125e7767872a3766053f7eeec5390bcd4`: `0b3681b49c7225e5fc3dd9e64f5c2ba0d107c1e4` (the documents and the policy's markers) and `4c550a31b630b18396096d00951621245a6bf23d` (the record tests and counts, the head).",
                "CI #579 (48959868051, `pull_request`, attempt 1, 2026-12-12 from 09:50:27 to 10:01:04 UTC) passed in both jobs on the tested merge `d995b19` (`4c550a3` into `ca803a2`).",
                "Its required job (150586338299): `check-docs.sh` 0 errors and 50 warnings; inside the containment `CampertronUnitTests` 5,987 passed and 44 skipped of 6,031, `CampertronGUITests` 880 of 880, `CampertronWebTests` 955 passed and 5 skipped of 960;",
                "Its Windows job (150586338533): \"Total 1950: passed 1887, failed 0, not executed 0\", `BeamCapCloseTests` 4 of 4 and `BeamListenerPolicyTests` 18 of 18.",
                "PR #250 was merged on 2026-12-12 at 10:01:34 UTC as `5c8fab12eb2ddc163d84667bb338a4d51066c931`, a merge commit with the parents `ca803a2125e7767872a3766053f7eeec5390bcd4` and `4c550a31b630b18396096d00951621245a6bf23d` and the tree `77a4ddff99e7dd0a95e0dab9d0610e3dc91ba154`, the head's tree;",
                "Post-merge CI #580 (48960866751, `push`, on `5c8fab1`, attempt 1, 2026-12-12 from 10:01:37 to 10:10:55 UTC) passed in both jobs: its required job (150589509042)",
                "its Windows job (150589508698) with the same summary",
                "0 packets beyond loopback, 0 DNS packets, no process or listening socket left",
                "`ubuntu-26.04` image 20261129.15.1; kernel 7.0.0-1020-azure for CI #579 and 7.0.0-1018-aws for CI #580.",
                "The branch had no commit `master` lacks; it was deleted locally and remotely and the stale references pruned; the stash and the one worktree were kept. TD-89 and TD-90 are resolved",
            })
            {
                Assert.That(Completion, Does.Contain(Fact), Fact);
            }
            // the rows the record names hold what it says of them
            Assert.That(Rows(Read("docs", "ai-context", "technical-debt.md"), "TD-(?:89|90)").Select(R => R[3]), Is.EqualTo(new[] { "resolved", "resolved" }), "TD-89 and TD-90");
            Assert.That(Written(), Does.Contain("`master` and `origin/master` at `5c8fab12eb2ddc163d84667bb338a4d51066c931` (tree `77a4ddff99e7dd0a95e0dab9d0610e3dc91ba154`), PR #250's merge;"));
            Assert.That(Written(), Does.Not.Contain("/home/").And.Not.Contain("shaun"), "no local path or account");
            Assert.That(Regex.Matches(Written(), @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").Select(M => M.Value).Distinct(), Is.EqualTo(new[] { "127.0.0.1" }).Or.Empty, "no address but loopback");
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "§HA's lines");
        }

        // ---- §HA: candidate #245 ----

        [Test]
        public void RecordHA_Candidate245_IsVerifiedAgain_ItsSourceAndBinariesUnchanged()
        {
            string Candidate = Between("**B. Candidate #245, verified again** [V]", "**C. G4: the maintainer's personal tests** [V]");
            foreach (string Fact in new[]
            {
                "Release dry run #245 (run 48883179149, `workflow_dispatch`, attempt 1) on `master` at `ae11febf7acc03b1c8878197da0eda29c2af20dd` (tree `45d63f439993e626ac221fac09b745d6ab7c1247`)",
                "28 jobs succeeded and the two publication jobs (\"Publish image to GHCR\", 150343114970; \"Create GitHub release\", 150343115448) were skipped with no step run.",
                "the 16 archives and `release-metadata` until 2026-12-18 at about 22:07 UTC, the OCI archive `container-image` until 2026-12-12 at 22:08 UTC.",
                "16 lines of its `SHA256SUMS.txt` (SHA-256 `5a3b618c12d26ef0beac3b490bf09c3248c573beaf72e114137cbab4a94f1ab9`) and §GX's table;",
                "the .NET SDK 11.0.101 and the runtime 11.0.1",
                "From `ae11feb` to `5c8fab1` 34 files changed: 19 under `CampertronUnitTests`, 14 under `docs/ai-context` and `.github/docs-policy/docs-policy.conf`;",
                "nor `global.json`, the solution, a project file, `.dockerignore`, the Dockerfile, a workflow, the release policy or `.github/release-notes/`. Its product binaries are unchanged.",
                "8,055 bytes, SHA-256 `a0407d549ae5e75be4041527091a4e671e29b99d8db1b902e67bcbb46d4bef4f`;",
                "gives 13,934 bytes with the SHA-256 `f924961cd31d716e5c082fa614b7e86be909957a65e32c1ba85a2a36bee5361b`, §GX's CB07.",
            })
            {
                Assert.That(Candidate, Does.Contain(Fact), Fact);
            }
            // the fragment is the one the record names, byte for byte
            byte[] Fragment = System.Text.Encoding.UTF8.GetBytes(Read(".github", "release-notes", "v0.6.1.md"));
            Assert.That(Fragment.Length, Is.EqualTo(8_055));
            Assert.That(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(Fragment)), Is.EqualTo("a0407d549ae5e75be4041527091a4e671e29b99d8db1b902e67bcbb46d4bef4f"));
            Assert.That(PublicationTests.RecordGX(), Does.Contain("ae11febf7acc03b1c8878197da0eda29c2af20dd").And.Contain("5a3b618c12d26ef0beac3b490bf09c3248c573beaf72e114137cbab4a94f1ab9"), "§GX's candidate, unchanged");
        }

        // ---- §HA and D193: the maintainer's three decisions ----

        [Test]
        public void TheMaintainersThreeDecisions_AreRecordedAsReported_InTheirOrder_AndNothingIsAdded()
        {
            string Instruction = Between("**The instruction** [V]", "**The starting state** [V]");
            Assert.That(Instruction, Does.Contain("\"CAMPERTRON v0.6.1 G7 PRE-TAG DRY RUN AND RELEASE READINESS VALIDATION\"")
                .And.Contain("It reports three of the maintainer's decisions, separate and in this order: \"passed\", the maintainer's report that candidate #245 passed their independent personal testing (G4); \"approved\", the answer to the explicit request to accept the candidate (G5); \"approved\", the answer to the explicit request to authorize the pre-tag dry run (G7)."));
            string G4 = Between("**C. G4: the maintainer's personal tests** [V]", "**D. G5: the acceptance** [V]");
            Assert.That(G4, Does.Contain("G4 is recorded as passed, as the maintainer reported it. The report names no individual test, platform or computer, and this record adds none;")
                .And.Contain("nothing here says which checks the maintainer ran for candidate #245. No waiver was used"));
            string G5 = Between("**D. G5: the acceptance** [V]", "**E. G7: authorized, and the commit it runs on** [V]");
            Assert.That(G5, Does.Contain("the candidate is accepted for the release's progression (D193). It is not replaced. Candidate #242 stays accepted (D190) and superseded for the release (D191)."));
            string D193 = Decision();
            Assert.That(Regex.Matches(D193, @"\n\((\d)\) \*\*([^*]+)\*\*").Select(M => M.Groups[1].Value + " " + M.Groups[2].Value.TrimEnd(':')), Is.EqualTo(new[]
            {
                "1 The personal tests (G4), in the maintainer's word", "2 The acceptance (G5)", "3 The pre-tag dry run (G7)", "4 Unchanged", "5 Not authorized and not done",
            }));
            Assert.That(D193, Does.Contain("\"passed\", the maintainer's report that candidate #245 passed their independent personal testing. The report names no individual test, platform or computer, and none is recorded for it; it is taken as given.")
                .And.Contain("It authorizes no tag: the tag (G8) and the publication each need their own approval.")
                .And.Contain("A release step only: it publishes nothing."));
            Assert.That(Read("docs", "ai-context", "decisions.md").Split('\n').Single(L => L.StartsWith("| D193 |", StringComparison.Ordinal)),
                Does.Contain("(\"passed\", not itemized); it is accepted (\"approved\", G5); one pre-tag dry run on the records pull request's merge, the release's commit, is authorized (\"approved\", G7);")
                    .And.Contain("no tag, release or publication authorized; §HA | 2026-12-12 | current |").And.EndWith("[D193](history/decision-log-d181.md#d193) |"));
            // nothing names an individual personal test of candidate #245: the plan's personal tests keep candidate #242's states
            foreach ((string Name, string Text) in State())
            {
                Assert.That(Regex.IsMatch(Text, @"\bPT0[1-6]\b[^.\n]*\b(passed|run|reported)\b[^.\n]*\bcandidate #245\b", Loose), Is.False, Name);
            }
        }

        [Test]
        public void RecordHA_G7_RunsOnTheReleasesCommit_OnceByHand_AndAuthorizesNoTag()
        {
            string G7 = Between("**E. G7: authorized, and the commit it runs on** [V]", "**F. The validation** [V]");
            foreach (string Fact in new[]
            {
                "one manual dispatch of `release.yml`, `gh workflow run release.yml --ref master` (its `workflow_dispatch` takes no inputs), and its verification.",
                "So it runs on `master` after this pull request, not on `ae11feb`, as #209 (`v0.4.0`), #224 (`v0.5.0`) and #235 (`v0.6.0`) ran on their records pull requests' merges and not on their candidates' commits.",
                "its comparison with candidate #245 is part of its verification.",
                "G7 authorizes no tag: the tag (G8) and the publication each need their own approval.",
            })
            {
                Assert.That(G7, Does.Contain(Fact), Fact);
            }
            // the procedure the record cites says so: the dry run on master, then the tag on the notes' merge or later
            string Process = Read("docs", "ai-context", "release-process.md");
            Assert.That(Process, Does.Contain("gh workflow run release.yml --ref master"));
            Assert.That(Read(".github", "workflows", "release.yml"), Does.Contain("workflow_dispatch:"));
            Assert.That(Rows(Part(Read("docs", "ai-context", "v0.6.1-candidate-testing.md"), "The gates, in order"), "G7").Single()[1], Is.EqualTo("The pre-tag dry run on the release's commit"));
        }

        // ---- the current state ----

        [Test]
        public void TheCurrentState_AuthorizesTheRecordsAndOnePreTagDryRun_AndKeepsEveryLaterGateClosed()
        {
            string Now = Current();
            string Position = Part(Now, "Roadmap position");
            // (the lines as §HA wrote them, until §HB, which moved them when `v0.6.1` was published; since §HB the G8 instruction's)
            Position = PublicationTests.MovedHB("Roadmap position: authorized now, not authorized and next");
            string Authorized = Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal));
            Assert.That(Authorized, Is.EqualTo("- Authorized now (the maintainer's instruction of 2026-12-12 UTC): D193's records (§HA) and their merge, then one pre-tag dry run (G7) on it and its checks; then stop for Microsoft 365 Copilot's review."));
            Assert.That(Regex.IsMatch(Authorized.Replace("one pre-tag dry run (G7)", string.Empty, StringComparison.Ordinal), @"\b(tag|publication|publish\w*|GHCR|deploy\w*|rerun|candidate|dispatch\w*)\b", Loose), Is.False, "the authorized line names the records and the one dry run only");
            string NotAuthorized = Position.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "a second dispatch", "a rerun (CI #576's included)", "another candidate", "a tag", "a release", "a publication", "a GHCR tag's move", "a site change or deployment",
                "a change of the notes, the product, a Dockerfile, workflow, release policy or README", "a change of `campertron-unraid`", "the Unraid server, the portal or the GitHub App", "Validate or Scan",
                "a submission", "a forum post", "a hosted setting or ruleset", "discovery", "a saved receiver", "name resolution", "`v0.7.0` or later work", "an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(NotAuthorized, Does.EndWith("Former lines: §GM to §GV, §GX, §GY, then §HA."));
            Assert.That(Position, Does.Contain("- Next: the pre-tag dry run (G7) on this pull request's merge and Microsoft 365 Copilot's review; then the tag (G8) and the later gates, each with its own approval (`v0.6.1-candidate-testing.md` §The gates, in order)."));
            Assert.That(PublicationTests.MovedHB("Roadmap position: the Unraid milestone, `v0.6.1` and its candidate"), Does.Contain("  **Candidate #245 is accepted** (D193, §HA): validated (§GX), its personal tests reported passed. Candidate #242 is superseded (D191). None of it is published:"));
            Assert.That(PublicationTests.MovedHB("Release blockers").Split('\n'), Has.Exactly(1).EqualTo("- `v0.6.1`: no blocker is open; candidate #245 is accepted (D193, §HA). The tag and the publication each need their own approval. Former text: §GQ, §GS to §GU, §GW to §GZ, then §HA."));
            string Changes = PublicationTests.ChangesSinceV060UntilHB();
            Assert.That(Changes, Does.Contain("- **TD-90 resolved** (no new decision; PR #249's completion; documents and tests): PR #250 (`4c550a3`, merged as `5c8fab1`); §GZ.\n- **Candidate #245 accepted and the pre-tag dry run authorized** (D193; PR #250's completion; documents and tests): PR #251; §HA.\n")
                .And.Contain("PR #249's in §GZ; PR #250's in §HA; PR #251's is owed to the next record. The earlier ones: §GF to §GY. What each pull request above changed and left unchanged, as this list said it until §HA: §GP to §HA."));
            Assert.That(PublicationTests.MovedHB("The top: Last verified"), Does.Contain("Last verified: 2026-12-12 UTC (after D193, §HA; earlier ones: §GZ back to §DE; former text: §HA)."));
            // (from §HA until §HM, moved unchanged to §HM; since §HM the line says what §HF reports)
            Assert.That(PublicationTests.MovedHM("Open risks: the Unraid milestone and container Beam"), Does.Contain("by hand the Send step in a container's web UI and, reported without detail, a receive on Unraid (§GT) and candidate #245's tests (§HA); a wrong advertised address never verified."));
            Assert.That(Part(Now, "Open risks"), Does.Contain("on Unraid only what §HF reports, from one Unraid 7.4.1 server and the maintainer's own tests;"));
            // (until §HB, which moved the section at `v0.6.1`'s publication; V061PublicationTests reads it since)
            Assert.That(PublicationTests.StateUntilHB(), Does.Contain("- **`v0.6.0`, Latest and immutable:**").And.Not.Contain("`v0.6.1`, Latest").And.Not.Contain("Tag `v0.6.1`"));
            Assert.That(Regex.Matches(V061ReadinessTests.WithoutG8(Position), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
            foreach ((string Name, string Text) in State())
            {
                Assert.That(Text, Is.Not.Empty, Name);
                // (since §HB the pre-tag dry run #246 passed, the tag was pushed and `v0.6.1` is published: V061PublicationTests)
                Assert.That(Claims(Text).Where(W => W is not ("the tag was created" or "v0.6.1 is published" or "the pre-tag dry run ran before it ran")), Is.Empty, Name);
            }
            // the lines §HA replaced, as §GZ wrote them, moved unchanged to §HA
            Assert.That(PublicationTests.MovedHA("Roadmap position: authorized now"), Does.StartWith("- Authorized now (the maintainer's instruction of 2026-12-12 UTC): TD-90's final record (§GZ) alone,"));
            Assert.That(PublicationTests.MovedHA("Release blockers: `v0.6.1`"), Does.StartWith("- `v0.6.1`: no blocker is open; TD-90 is resolved (§GZ)."));
        }

        // ---- the readiness and the plans ----

        [Test]
        public void TheReadinessAndThePlans_ClassifyCandidate245AsAccepted_AndKeepTheTagAndEveryLaterGateTheirOwn()
        {
            string Assessment = Read("docs", "ai-context", "v0.6.1-readiness.md");
            string Section = Part(Assessment, "Candidate #245's acceptance and the pre-tag dry run");
            Assert.That(Regex.Matches(Assessment, @"(?m)^## (.+)$").Select(M => M.Groups[1].Value).Skip(1).Take(2), Is.EqualTo(new[] { "Candidate #245's acceptance and the pre-tag dry run", "TD-90's resolution" }), "read first");
            Assert.That(Regex.Matches(Section, @"\*\*Classification of candidate #245: ([^*]+)\.\*\*").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "accepted; ready for the pre-tag dry run on the release's commit" }));
            Assert.That(Assessment, Does.Contain("**Superseded in part a tenth time** (2026-12-12, D193, record §HA): the maintainer reported candidate #245's personal tests passed and accepted it, and authorized the pre-tag dry run."));
            Assert.That(Section, Does.Contain("It recommends; it authorizes nothing: the authorizations are the maintainer's (D193).")
                .And.Contain("- **Personal testing passed:** as the maintainer reported it, run independently; the report names no individual test, platform or computer, and none is recorded for it.")
                .And.Contain("- **The pre-tag dry run authorized, not yet run:** one manual dispatch of `release.yml` on the release's commit, `master` after this pull request,")
                .And.Contain("- **Not authorized:** the tag (G8), the publication and every later gate, each with its own approval; a second dispatch or a rerun; another candidate."));
            // the earlier classifications are kept as they were written
            Assert.That(Part(Assessment, "Candidate #245 and the release state"), Does.Contain("**Classification of candidate #245: ready for the maintainer's personal tests and acceptance (G4, G5).**"));
            Assert.That(Part(Assessment, "TD-90's resolution"), Does.Contain("**Classification of `ca803a2`: no correction is owed before the pre-tag dry run.**"));
            string Plan = Read("docs", "ai-context", "v0.6.1-candidate-testing.md");
            List<string[]> Gates = Rows(Part(Plan, "The gates, in order"), @"G\d{1,2}");
            Assert.That(Gates[0][1], Does.EndWith("since §HA of the acceptance's and the pre-tag dry run's report; since §HB of the publication's report"), "G1 (since §HB also the publication's)");
            Assert.That(Gates[0][2], Does.Contain("§GT's to §HB's pending"), "G1");
            Assert.That(Gates[3][2], Does.StartWith("**passed for candidate #245**, as the maintainer reported it (\"passed\", 2026-12-12; D193, record §HA), run independently, not itemized;"), "G4");
            Assert.That(Gates[4][2], Does.StartWith("**done for candidate #245**: accepted by the maintainer (\"approved\", 2026-12-12; D193, record §HA);"), "G5");
            // (until §HB: "**authorized** (\"approved\", 2026-12-12; D193, record §HA): one manual dispatch on `master` after D193's records pull
            // request, its outcome owed to the record after it; TD-90's trigger is met (record §GZ)"; since §HB passed)
            Assert.That(Gates[6][2], Is.EqualTo("**passed**: Release dry run #246 (48970229747) on `72b4f3d`, after D193's records pull request, a success at its attempt 1, one manual dispatch (authorized by D193, record §HA; its outcome record §HB)"), "G7");
            Assert.That(Gates[7][2], Does.StartWith("**done**: approved by the maintainer's instruction of 2026-12-12;"), "G8, the tag (until §HB not approved; since §HB done)");
            UnraidMilestoneCompleteTests.G11ToG15Done(Gates.Skip(10).Select(G => G[2]), "G11 to G15 (until §HB G8 to G15; since §HB G8 and G9 done; since §HD G10's site part approved); since §HF each done");
            Assert.That(Part(Plan, "Candidate #245"), Does.Contain("Since §HA (D193): the maintainer reported that candidate #245 passed their independent personal testing (\"passed\"; no individual test, platform or computer recorded) and accepted it (\"approved\"), and authorized the pre-tag dry run (\"approved\"): one manual dispatch on the release's commit, `master` after D193's records pull request, not on `ae11feb`. The candidate is not replaced; the tag (G8) and the publication each need their own approval."));
            Assert.That(Part(Read("docs", "ai-context", "v0.6.1-plan.md"), "Where it stands"), Does.Contain("- **Candidate #245 is accepted** (2026-12-12, D193, §HA; inside step 4):")
                .And.Contain("\n  Since §HA (D193) the next step is the pre-tag dry run (G7) on `master` after PR #251, then Microsoft 365 Copilot's review of its report; the tag (G8) needs its own approval."));
            Assert.That(Part(Read("docs", "ai-context", "unraid-ca-plan.md"), "Where it stands"), Does.Contain("  Since §HA (D193) candidate #245 is accepted and the pre-tag dry run authorized; the tag and the publication need their own approvals, and no gate of this milestone changed."));
            Assert.That(Read(".github", "release-notes", "v0.6.1.md"), Does.Not.Contain("D193").And.Not.Contain("#251"), "the curated notes are unchanged");
            foreach (string Document in new[] { "v0.6.1-readiness.md", "v0.6.1-candidate-testing.md", "v0.6.1-plan.md", "unraid-ca-plan.md", "decisions.md" })
            {
                Assert.That(Read("docs", "ai-context", Document).Split('\n').Where(L => !L.StartsWith("|", StringComparison.Ordinal)).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), Document);
            }
        }

        // ---- the routes and the labels ----

        [Test]
        public void TheRoutesAndLabels_NameRecordHA_D193_AndTheNextFreeLabels()
        {
            string Router = Read("docs", "ai-context", "README.md");
            Assert.That(Router, Does.Contain("`decisions.md` (the index of D1 to D201 and R1 to R8;")
                .And.Contain("New records take the next free label: decisions D202, technical debt TD-93, open questions #69, validation records §HP, §HQ and so on"));
            // (v0.6.1's two rows until §HO, which moved them)
            Assert.That(PublicationTests.MovedHO("The router's authority map: `v0.6.1`"), Does.Contain("candidate #245, TD-90, D193, the pre-tag dry run #246, the tag and the publication, the README's and the site's edits after it and the site's deployment; its evidence: records §GM to §HE |"));
            Assert.That(PublicationTests.MovedHO("The router's route: `v0.6.1`"), Does.Contain("| records §GM to §HB (each named in `v0.6.1-plan.md` §Where it stands); decisions D148, D150, D151, D154, D184, D187 to D193;"));
            // (from §HB until §HM the release operation's route named these records, moved unchanged to §HM; since §HM they are its earlier ones)
            Assert.That(PublicationTests.MovedHM("The router's routes: release notes and release operation"), Does.Contain("§GY, §GZ (TD-90), §HA (D193), §HB (the pre-tag dry run #246, the tag and the publication);"));
            Assert.That(PublicationTests.MovedHA("The router's maintenance: the next labels"), Does.Contain("New records take the next free label: decisions D193,").And.Contain("validation records §HA, §HB and so on"));
            Assert.That(PublicationTests.MovedHA("The router's authority map: decisions"), Does.Contain("(the index of D1 to D192 and R1 to R8;"));
            string History = Read("docs", "ai-context", "history", "README.md");
            Assert.That(History, Does.Contain("§BA to §HO in `validation/`").And.Contain("A new record takes the next free label: §HP, §HQ and so on; D202; R9; TD-93;").And.Contain("| D1 to D201, R1 to R8 |")
                .And.Contain("decisions D1 to D201 and recommendations R1 to R8")
                .And.Contain("| §HA, with the text moved from `../current-state.md` and the rows replaced in `../README.md` (the router) on 2026-12-12 UTC at its end")
                .And.Contain("§HA (candidate #245 accepted and the pre-tag dry run authorized, D193, with PR #250's completion, 2026-12-12) follows §GZ; the file stays under its size recommendation."));
            Assert.That(Read("docs", "ai-context", "history", "validation", "gu_v0.6.1.md"), Does.Contain("\n### HA. `v0.6.1`'s candidate #245 accepted (D193): the maintainer's personal tests, the acceptance and the pre-tag dry run authorized, with PR #250's completion\n").And.Not.Contain("\n### HB."));
            Assert.That(Read("docs", "ai-context", "decisions.md"), Does.Contain("A new decision takes the next free ID, D202").And.Contain("| D193 |").And.Not.Contain("| D202 |"));
            Assert.That(Read("docs", "ai-context", "open-questions.md"), Does.Not.Contain("\n| #69 |"), "no new question");
            Assert.That(Read("docs", "ai-context", "technical-debt.md"), Does.Not.Contain("| TD-93 |"), "no new item");
            Assert.That(Read("docs", "ai-context", "maintainer-procedures.md"), Does.Contain("with the next free label, §HP or later"));
        }

        // ---- the core ----

        [Test]
        public void TheCore_KeepsItsHeadroom_AndRecordHAHoldsTheTextItMovedFirst()
        {
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            string Record_ = Record();
            string First = Record_.Split('\n').Single(L => L.StartsWith("**The core's headroom, first** [V]:", StringComparison.Ordinal));
            Assert.That(First, Does.Contain("At `5c8fab1` the core was 122,145 characters (`CLAUDE.md` 44,915, the router 50,294, `current-state.md` 26,936): 3,855 below the tests' cap of 126,000"));
            string After = Record_.Split('\n').Single(L => L.StartsWith("**The core's headroom, after** [V]:", StringComparison.Ordinal));
            // (as the core was after §HA's pull request; since §HB the core is the publication records', which V061PublicationTests reads)
            Assert.That(After, Does.Contain("is 122,126 after it (44,915, 50,312 and 26,899)")
                .And.Contain("3,874 below the tests' cap of 126,000, 7,874 below the policy's warning at 130,000 and 17,874 below its limit of 140,000"));
            // the blocks it moved first are the text it says, each with its line, bytes and SHA-256 as it stood at 5c8fab1
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record_), Is.EqualTo(12), "§HA holds seven blocks of the current state and five rows of the router");
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(7));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(5));
            Assert.That(PublicationTests.MovedHA("Repository: the validation baseline"), Does.StartWith("- The .NET validation baseline since §GZ: 7,871 tests (6,031 unit, 880 GUI, 960 web;"));
            // (since §HH a place it rewrote names §HH alone, and §HH keeps the line it replaced, with the records that line named)
            Assert.That(Regex.Matches(Current() + "\n" + PublicationTests.StateUntilHH(), @"(Former (text|lines|line)|former text|The full text|this line's former text): [^\n]*§HA\b", Loose).Count, Is.GreaterThanOrEqualTo(5), "each rewritten place names §HA");
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(Read("docs", "ai-context", "history", "validation", "gu_v0.6.1.md")), Is.LessThan(250_000));
        }

        // ---- the validation ----

        [Test]
        public void RecordHA_TheValidation_SaysWhatRanAndWhere_AndNothingWasPublished()
        {
            string Validation = Between("**F. The validation** [V]", "**The core's headroom, first** [V]");
            Assert.That(Validation, Does.Not.Contain("VALIDATION"), "no placeholder left");
            Assert.That(Validation, Does.Contain("inside `.github/test-network/run-contained.sh`").And.Contain("0 packets beyond loopback").And.Contain("0 DNS packets")
                .And.Contain("`check-docs.sh` 0 errors").And.Contain("`test-check-docs.sh` 109 passed").And.Contain("`test-release-policy.sh` 958 passed"));
            string Written_ = Written();
            Assert.That(Written_, Does.Contain("Nothing of `v0.6.1` is tagged, released or published; GHCR has no `0.6.1`; the site is unchanged and was not deployed;")
                .And.Contain("no Community Applications submission occurred; nothing was announced. No workflow was dispatched by hand for this record and none was rerun."));
            Assert.That(Written_, Does.Contain("Documents and record tests only: no product, library, workflow, release-policy, Dockerfile, README, site or release-notes file changed"));
            Assert.That(Written_, Does.Contain("The pre-tag dry run had not run when this was written; its runners, toolchain and outcome are not known here."));
        }

        // ---- the rules see what they are for ----

        [TestCase("The tag `v0.6.1` was created.", "the tag was created")]
        [TestCase("`v0.6.1` is now published.", "v0.6.1 is published")]
        [TestCase("A second dispatch was made.", "a second dispatch or a rerun")]
        [TestCase("The pre-tag dry run was rerun.", "a second dispatch or a rerun")]
        [TestCase("A new candidate is needed.", "another candidate was made")]
        [TestCase("The pre-tag dry run passed.", "the pre-tag dry run ran before it ran")]
        [TestCase("PT03 passed for candidate #245.", "individual personal tests were invented")]
        [TestCase("The maintainer tested the receive on Unraid.", "individual personal tests were invented")]
        [TestCase("The maintainer's personal testing was insufficient.", "the personal testing is called insufficient")]
        [TestCase("The curated notes were updated.", "the notes changed")]
        [TestCase("The maintainer should test the Beam receiver.", "testing instructions were given")]
        public void TheRules_SeeWhatTheyAreFor(string Sentence, string What)
        {
            Assert.That(Claims(Sentence), Does.Contain(What));
        }

        [TestCase("No workflow was dispatched by hand for this record and none was rerun.")]
        [TestCase("The pre-tag dry run had not run when this was written; its runners, toolchain and outcome are not known here.")]
        [TestCase("Nothing of `v0.6.1` is tagged, released or published.")]
        [TestCase("G4 is recorded as passed, as the maintainer reported it.")]
        [TestCase("The fragment is unchanged here; a change would need its own approval (ER-25).")]
        [TestCase("Candidate #245 is accepted (D193). It is not replaced.")]
        [TestCase("G7 authorizes no tag: the tag (G8) and the publication each need their own approval.")]
        public void TheRules_LetWhatTheRecordsTrulySayPass(string Sentence)
        {
            Assert.That(Claims(Sentence), Is.Empty);
        }
    }
}
