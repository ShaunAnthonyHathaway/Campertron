using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §HN and v0.7.0's candidate #253, read as files of the repository: PR #263's checks, merge and cleanup; the one dispatch
    // the maintainer approved (G2) and its run; the automated validation CW01 to CW12 and the maintainer's builds, given without an
    // instruction (G3); the maintainer's personal tests (G4) as they reported them, not itemized and not waived; the acceptance (G5,
    // D200), which authorizes no later gate; the next gate, G6, with its prerequisites; the candidate plan, the readiness, the plan
    // and the current state; the published state, unchanged; the routes, labels and the core, with the blocks §HN moved out of it
    // first. Since §HO (D201) the notes' fragment is written: V070CuratedNotesTests reads the current state, the routes and the core
    // since, and what §HO moved is read here as it stood. Read-only; nothing is run, fetched or written.
    public class V070Candidate253Tests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline;

        private const string Commit = "8f87d802f054a93a5ec486a535e74a6f942ff887";
        private const string Tree = "0bb000e9197164ab57a1afdee0d718e22ce20ae5";
        private const string Sums = "6e9833c7621d0ec403b5e7698ea002182b01d4bbc201f8753333d04c9fa6bbb0";
        private const string Fragment_ = "626c536ed5ba41692bce18cc371345a3d54ab05b46b971db07a8d0e12dd8fc73";

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string CandidatePlan() => Read("docs", "ai-context", "v0.7.0-candidate-testing.md");
        private static string Assessment() => Read("docs", "ai-context", "v0.7.0-readiness.md");
        private static string Plan() => Read("docs", "ai-context", "v0.7.0-plan.md");
        private static string Draft() => Read("docs", "ai-context", "v0.7.0-release-notes-draft.md");
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Record() => PublicationTests.RecordHN();
        private static string File_() => Read("docs", "ai-context", "history", "validation", "hi_v0.7.0.md");

        // §HN without the blocks it moved out of the core, which keep the former text as it was
        private static string Written()
        {
            string Record_ = Record();
            int Moved = Record_.IndexOf("**The text moved from the core**", StringComparison.Ordinal);
            Assert.That(Moved, Is.GreaterThan(0));
            return Record_[..Moved];
        }

        // a paragraph of §HN from its bold lead to the next bold lead at a line's start
        private static string Paragraph(string Lead)
        {
            string Written_ = Written();
            int Start = Written_.IndexOf("\n" + Lead, StringComparison.Ordinal);
            Assert.That(Start, Is.GreaterThan(0), Lead);
            Match Next = Regex.Match(Written_[(Start + 1)..], @"\n\*\*[^\n]*\*\*");
            return Next.Success ? Written_[(Start + 1)..(Start + 1 + Next.Index)] : Written_[(Start + 1)..];
        }

        private static string Part(string Document, string Heading, string Level = "## ")
        {
            Match Found_ = Regex.Match(Document + "\n" + Level, "\n" + Regex.Escape(Level + Heading) + "\n(.*?)(?=\n" + Regex.Escape(Level) + ")", RegexOptions.Singleline);
            Assert.That(Found_.Success, Is.True, "the section \"" + Heading + "\" exists");
            return Found_.Groups[1].Value;
        }

        // the cells of the rows of a table whose first cell matches a pattern
        private static List<string[]> Rows(string Text, string FirstCell) =>
            Regex.Matches(Text, @"^\| *(" + FirstCell + @") *\|([^\n]*)\|[ \t]*$", RegexOptions.Multiline)
                .Select(M => new[] { M.Groups[1].Value.Trim() }.Concat(M.Groups[2].Value.Split('|').Select(C => C.Trim())).ToArray()).ToList();

        // the draft's proposed fragment: the text between its two marker lines
        private static string Fragment()
        {
            Match Found_ = Regex.Match(Draft(), "<!-- fragment:start -->\n(.*?)<!-- fragment:end -->", RegexOptions.Singleline);
            Assert.That(Found_.Success, Is.True, "the draft has its two marker lines");
            return Found_.Groups[1].Value;
        }

        private static string Sha256(string Text) => Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Text)));

        // what no record or document may say of the maintainer's tests: that they were waived or skipped, or that a person tried a
        // platform, a browser, a firewall or another device the report doesn't name
        internal const string PersonalClaims =
            @"\b(personal tests?|the maintainer's tests?) (is|are|were) (waived|skipped|not (needed|required))\b" +
            @"|\b(the maintainer|Shaun|a person) (tested|ran|tried|used|checked)\b[^.\n]{0,60}\b(on|with|in) (Windows|macOS|Linux|a (real )?browser|Chrome|Firefox|Edge|Safari|a phone|a firewall|another (device|computer))\b";

        // ---- the rule the tests use ----

        [TestCase("The maintainer's tests were waived for candidate #253.")]
        [TestCase("The maintainer tested the web interface on Windows and on a phone.")]
        [TestCase("Shaun ran the candidate with a real browser.")]
        public void ThePersonalClaims_AreSeen(string Sentence)
        {
            Assert.That(Regex.IsMatch(Sentence, PersonalClaims, Loose), Is.True);
        }

        [TestCase("The report names no individual test, platform, computer, browser or network.")]
        [TestCase("The maintainer tested candidate #253 independently and reported no defect.")]
        public void TheirAbsence_IsNoClaim(string Sentence)
        {
            Assert.That(Regex.IsMatch(Sentence, PersonalClaims, Loose), Is.False);
        }

        // ---- the record ----

        [Test]
        public void RecordHN_FollowsHM_InItsFile_WithItsLabel_AndHasNoPlaceholderOrPrivateValue()
        {
            string File = File_();
            Assert.That(Regex.Matches(File, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "HI", "HJ", "HK", "HL", "HM", "HN", "HO", "HP" }).Or.EqualTo(new[] { "HI", "HJ", "HK", "HL", "HM", "HN" }), "§HN follows §HM in its file");
            Assert.That(File, Does.Contain("\n### HN. PR #263's completion, and `v0.7.0`'s candidate #253: its creation, its automated validation, the maintainer's tests and its acceptance (D200)\n"));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File), Is.LessThan(250_000));
            Assert.That(File.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_004), "no line over 1,000 characters but a quoted core line's");
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "§HN's own lines");
            string Record_ = Record();
            Assert.That(Record_, Does.Not.Contain("TBM-").And.Not.Contain("PENDING").And.Not.Contain("INTERIM"), "every placeholder filled");
            List<string> Controls = Regex.Matches(Record_, @"(?m)^\| (WN\d{2}) \| [^|\n]+ \| [^|\n]+ \|$").Select(M => M.Groups[1].Value).ToList();
            Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Count).Select(I => $"WN{I:00}")).And.Count.GreaterThanOrEqualTo(10));
            Assert.That(Regex.Matches(Record_, @"(?m)^\| WN\d{2} \| [^|\n]+ \| [1-9]\d* failed: `").Count, Is.EqualTo(Controls.Count), "each seen");
            Assert.That(Paragraph("**The negative controls** [V]"), Does.Contain($"(WN01 to WN{Controls.Count:00};"));
            Assert.That(Read("docs", "ai-context", "history", "README.md"), Does.Contain($"the negative controls WN01 to WN{Controls.Count:00};")
                .And.Contain("| §HN, with the text moved from `../current-state.md` and `../README.md` (the router) on 2026-12-15 UTC"));
            // no private value: no address but loopback's own, no e-mail address, no home folder, no code
            Assert.That(Regex.Matches(File, @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").Select(M => M.Value).Where(V => V != "127.0.0.1"), Is.Empty);
            Assert.That(Regex.IsMatch(File, @"[\w.+-]+@[\w-]+\.[a-z]{2,}"), Is.False, "no e-mail address");
            Assert.That(File, Does.Not.Contain("/home/"));
            Assert.That(Regex.IsMatch(File, @"\b[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}\b"), Is.False, "no setup or pairing code");
            Assert.That(Paragraph("**The evidence**"), Does.Contain("`~/campertron-v070-candidate-253-evidence/`").And.Contain("`~/campertron-v070-candidate-253/`")
                .And.Contain("`~/campertron-v070-acceptance-evidence/`"));
            // nothing it claims beyond what happened: no tag, release, publication or announcement, no person's test of a platform
            Assert.That(V070PlanTests.Claims(Written()), Is.Empty);
            Assert.That(V061PublicationTests.Claims(Written()), Does.Not.Contain("an announcement happened").And.Not.Contain("a person tested the published release")
                .And.Not.Contain("something was rerun or recovered").And.Not.Contain("a submission happened"));
            Assert.That(Regex.Matches(Written(), PersonalClaims, Loose).Select(M => M.Value), Is.Empty);
            string Approvals = Paragraph("**The approvals** [V]");
            Assert.That(Approvals, Does.Contain("\"Shaun has explicitly approved G2.\"").And.Contain("\"This authorization permits exactly ONE manual Release workflow dispatch.\"")
                .And.Contain("\"Do not proceed beyond G2.\"").And.Contain("\"His result: PASSED.\"")
                .And.Contain("\"Shaun explicitly approves candidate #253 and authorizes proceeding to the next release step.\"")
                .And.Contain("\"Microsoft 365 Copilot has reviewed the G2 evidence.\"").And.Contain("\"Shaun explicitly reported that it works great\"")
                .And.Contain("\"Do not execute G6 without its separate approval.\" \"Stop after G5.\"")
                .And.Contain("Not authorized by them, and not done: a second dispatch, a rerun, another candidate, the curated notes' fragment (G6), the pre-tag dry run (G7), the tag, a release, a publication,"));
        }

        [Test]
        public void PR263sChecks_MergeAndCleanup_AreRecorded()
        {
            string Checks = Paragraph("**PR #263's checks and merge** [V]");
            Assert.That(Checks, Does.Contain("PR #263 (branch `v0.7.0/readiness`, base `b5e88e632da8f2be7de199e294d179b91cfefcfa`, opened on 2026-12-14 at 21:48:51 UTC;")
                .And.Contain("`803df9581a22d6aa0b5227c6973eb4eecafcb77e` (the documents), `50351c799bd3ba2e6e6479a12681345d806df8b0` (the tests) and `3d9f6e230bb2d97846ff3a9ef1d78e2d7c1e4da6` (the records, the head)")
                .And.Contain("CI #607 (49401325492, `pull_request`, attempt 1, 21:48:55 to 21:58:29 UTC) ran on the tested merge `b2c66bba16e0721094dea93e7f3a712ee1b003eb`")
                .And.Contain("\"Total 1986: passed 1923, failed 0, not executed 0\"")
                .And.Contain("`CampertronUnitTests` 6,209 passed and 44 skipped of 6,253, `CampertronGUITests` 946 of 946, `CampertronWebTests` 1,005 passed and 6 skipped of 1,011")
                .And.Contain("`check-docs.sh` 0 errors and 130 warnings, 93 allowed by a registered exception, its tests 108 passed")
                .And.Contain("each of the seven projects \"has no vulnerable packages\"")
                .And.Contain("It was merged on 2026-12-14 at 21:59:42 UTC as `" + Commit + "` (parents `b5e88e6` and `3d9f6e2`)")
                .And.Contain("the tested merge's and the head's exactly (`" + Tree + "`)")
                .And.Contain("Post-merge CI #608 (49403399176, `push`, attempt 1, 21:59:45 to 22:09:03 UTC) passed in both jobs"));
            Assert.That(Paragraph("**The cleanup** [V]"), Does.Contain("the branch `v0.7.0/readiness`, which held no commit `master` lacked")
                .And.Contain("the one stash of 2026-11-28 was kept"));
            // §HM said its merge was owed to the next record: this one
            Assert.That(PublicationTests.MovedHN("§Changes on `master` since `v0.6.1`: the merges"), Is.EqualTo("PR #262's merge is recorded in §HM; PR #263's is owed to the next record. The earlier ones: §GF to §HL."));
        }

        // ---- G2 and G3 ----

        [Test]
        public void TheCandidate_IsTheOneApprovedDispatch_OnPR263sMerge_With28JobsAndTheTwoPublicationJobsSkipped()
        {
            string Dispatch = Paragraph("**G2: the starting state and the one dispatch** [V]");
            Assert.That(Dispatch, Does.Contain("`master` and `origin/master` at `8f87d80`, the working tree clean")
                .And.Contain("`git ls-remote --tags origin v0.7.0` empty and no `v0.7` tag at all; `gh release view v0.7.0`: release not found")
                .And.Contain("At 2026-12-14 22:15:30 UTC one dispatch: `gh workflow run release.yml --ref master` (the workflow takes no inputs).")
                .And.Contain("Release dry run #253 (49406494244), `workflow_dispatch` on `master`, its head `" + Commit + "`, attempt 1, created at 22:15:31 and completed at 22:35:29 UTC, conclusion success")
                .And.Contain("28 jobs a success, \"Publish image to GHCR\" (152083298371) and \"Create GitHub release\" (152083299233) skipped. Nothing was rerun and nothing else was dispatched.")
                .And.Contain("its programs say `0.0.0-dryrun.253+" + Commit + "`")
                .And.Contain("the OCI archive `container-image` (288,316,416 bytes) until 2026-12-15 at 22:33 UTC"));
            Assert.That(Regex.Matches(Written(), @"\bone dispatch\b").Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(Regex.IsMatch(Written(), @"(?<!\b(no|none|nothing|not|never)\b[^.\n]{0,30})(\b(second|another) dispatch (was|has been) (made|done|run)\b|\b(was|were) rerun\b)", Loose), Is.False, "one dispatch, nothing rerun");
            // the workflow takes no inputs, as the dispatch says
            Assert.That(Read(".github", "workflows", "release.yml"), Does.Contain("workflow_dispatch: {}"));
            // the release policy's version of a dry run is the candidate's
            Assert.That(Read("docs", "ai-context", "release-process.md"), Does.Contain("0.0.0-dryrun."));
        }

        [Test]
        public void TheAutomatedValidation_CW01ToCW12_EachPassed_InTheRecordAndInTheCandidatePlan()
        {
            List<string[]> Recorded = Rows(Written(), @"CW\d\d");
            Assert.That(Recorded.Select(R => R[0]), Is.EqualTo(Enumerable.Range(1, 12).Select(I => $"CW{I:00}")));
            Assert.That(Recorded.Select(R => R[1]), Has.All.StartWith("passed: "));
            string Row(string Id) => Recorded.Single(R => R[0] == Id)[1];
            Assert.That(Row("CW01"), Does.Contain("the tested merge `b2c66bb`"));
            Assert.That(Row("CW04"), Does.Contain("`sha256sum --check --strict SHA256SUMS.txt` passed for the 16 archives before any was opened").And.Contain(Sums));
            Assert.That(Row("CW05"), Does.Contain("`CampertronWeb.dll`, `Microsoft.AspNetCore.dll`").And.Contain("`Microsoft.AspNetCore.App` 11.0.1")
                .And.Contain("no SkiaSharp or HarfBuzz PDB in the Windows desktop archives"));
            foreach (string Native in new[] { "linux-x64", "linux-arm64", "win-x64", "win-arm64", "osx-x64", "osx-arm64" })
            {
                Assert.That(Row("CW06"), Does.Contain(Native), Native);
            }
            Assert.That(Row("CW06"), Does.Contain("as compatibility execution on win-x86").And.Contain("`web-secrets=none`").And.Contain("no setup code's shape anywhere in the run's log"));
            Assert.That(Row("CW07"), Does.Contain("(linux-arm emulated, win-x86 compatibility execution)").And.Not.Contain("linux-arm natively"));
            Assert.That(Row("CW08"), Does.Contain("`9c0ec31f7ca6e680d3daaa823afb1b8b0054d6aacfe3a470f32b61e6a5de4690`")
                .And.Contain("`sha256:0f4489d5781cb257aa698a1834385dd8b821ccefd00eebdc7fecc7652ab742ba`").And.Contain("`8790/tcp` and `8791/tcp` exposed and no other port"));
            Assert.That(Row("CW10"), Does.Contain("the verify job's 1,034 release-policy cases passed and 0 failed").And.Contain("none for `0.7.0` (G6's)"));
            Assert.That(Row("CW11"), Does.Contain("no `v0.7` tag").And.Contain("`v0.6.1` Latest and unchanged"));
            // the candidate plan says the same of each check
            List<string[]> Planned = Rows(CandidatePlan(), @"CW\d\d");
            Assert.That(Planned.Select(R => R[0]), Is.EqualTo(Enumerable.Range(1, 12).Select(I => $"CW{I:00}")));
            Assert.That(Planned.Select(R => R[^1]), Has.All.EqualTo("passed for candidate #253 (record §HN)"));
            Assert.That(Part(CandidatePlan(), "Candidate #253"), Does.Contain("`SHA256SUMS.txt`, SHA-256 `" + Sums + "`").And.Contain("passed CW01 to CW12"));
            // the release's own version for the record's check: the runtime the readiness named
            Assert.That(Paragraph("**PR #263's checks and merge** [V]"), Does.Contain("the .NET SDK 11.0.101 and the runtime 11.0.1"));
        }

        [Test]
        public void TheMaintainersBuilds_AreTheFourArchives_WithTheirSums_AndCameWithNoInstruction()
        {
            string Builds = Paragraph("**The maintainer's builds** [V]");
            var Archives = new (string Name, string Bytes, string Hash)[]
            {
                ("campertron-gui-0.0.0-dryrun.253-win-x64.zip", "95,587,482", "76334684943ee42bbd453cab7cb40a68ce78af386e15048c57ddea35c808d7ba"),
                ("campertron-console-0.0.0-dryrun.253-win-x64.zip", "82,444,989", "5c57b72b08b8feef543f8e8247836976222ebf7d86568a8c8d7dc04cc2b5f044"),
                ("campertron-gui-0.0.0-dryrun.253-linux-x64.tar.gz", "90,791,549", "d4074121dc5dc0f1b0d50172f9fc13b2773c9b5797ce759c5d721c2abe75024a"),
                ("campertron-console-0.0.0-dryrun.253-linux-x64.tar.gz", "79,660,127", "722fa5aa2b803d28579e2ac66a9948d4d6192fe1c2d9503667191c6bebc4ab18"),
            };
            List<string[]> Table = Rows(Builds, @"`campertron-[^`]+`");
            Assert.That(Table.Select(R => (R[0].Trim('`'), R[1], R[2].Trim('`'))), Is.EqualTo(Archives.Select(A => (A.Name, A.Bytes, A.Hash))));
            Assert.That(Builds, Does.Contain("`~/campertron-v070-candidate-253/`: `downloads/` the run's original files, read-only")
                .And.Contain("`verify.sh` the integrity check, which passed (\"verify: OK\")")
                .And.Contain("No testing instructions, checklist or scenario were given with them")
                .And.Contain("Claude Code never ran the maintainer's builds, and nothing in them is the maintainer's data."));
            // no checklist, button sequence or scenario in the candidate plan's account of the candidate or of the tests
            foreach (string Section in new[] { Part(CandidatePlan(), "Candidate #253"), Part(CandidatePlan(), "The maintainer's tests") })
            {
                Assert.That(Regex.IsMatch(Section, @"^\s*(\d+\.|- \[[ x]\])\s", RegexOptions.Multiline), Is.False, "no numbered steps or check boxes");
                Assert.That(Regex.IsMatch(Section, @"\b(click|press|open the|then select|step \d)\b", Loose), Is.False, "no button sequence");
            }
            Assert.That(Part(CandidatePlan(), "Candidate #253"), Does.Contain("in `~/campertron-v070-candidate-253` (§The maintainer's builds); no testing instructions were given with them."));
            // Claude Code's own runs are named so, never the maintainer's tests
            Assert.That(Paragraph("**Claude Code's local runs** [V]"), Does.StartWith("**Claude Code's local runs** [V] (not a person's test;")
                .And.Contain("inside `.github/test-network/run-contained.sh`").And.Contain("0 packets beyond loopback, 0 DNS packets, nothing left running or listening"));
        }

        // ---- G4 and G5 ----

        [Test]
        public void ThePersonalTests_AreRecordedAsTheMaintainerReportedThem_NotItemized_AndNotWaived()
        {
            string Tests = Paragraph("**G4: the maintainer's personal tests** [V]");
            Assert.That(Tests, Does.Contain("the G5 instruction reports the maintainer's result, \"PASSED\": the maintainer tested candidate #253 independently, \"explicitly reported that it works great\", and reported no defect.")
                .And.Contain("G4 is recorded as passed, as the maintainer reported it; it was not waived (D179).")
                .And.Contain("The report names no individual test, platform, computer, browser or network, and this record adds none: no testing scenario is claimed.")
                .And.Contain("Claude Code gave the maintainer no checklist, test instruction or scenario and asked for no repetition of the automated tests."));
            // nowhere a waiver or a platform the report doesn't name
            string Log = Read("docs", "ai-context", "history", "decision-log-d181.md");
            string D200 = Log[Log.IndexOf("\n### D200\n", StringComparison.Ordinal)..Log.IndexOf("\n### D201\n", StringComparison.Ordinal)];
            foreach ((string Name, string Text) in new[] { ("§HN", Written()), ("D200", D200), ("the candidate plan", CandidatePlan()), ("the readiness", Part(Assessment(), "Candidate #253 and its acceptance")),
                ("the plan", Part(Plan(), "Where it stands")), ("the current state", Part(Current(), "Roadmap position") + Part(Current(), "Release blockers")) })
            {
                Assert.That(Regex.Matches(Text, PersonalClaims, Loose).Select(M => M.Value), Is.Empty, Name);
            }
            Assert.That(Rows(CandidatePlan(), "G4")[0][2], Does.StartWith("**passed for candidate #253**, as the maintainer reported it (\"PASSED\", 2026-12-14; D200, record §HN), run independently, not itemized; not waived"));
            Assert.That(Part(Assessment(), "Candidate #253 and its acceptance"), Does.Contain("- **Personal testing passed:** as the maintainer reported it (\"PASSED\"; that it works great; no defect reported), run independently.")
                .And.Contain("what only a person adds (§Residual risks) is not recorded either way."));
            // the open risks that name what was seen on Linux only are unchanged by an unitemized report
            Assert.That(Part(Current(), "Open risks"), Does.Contain("- **Seen on Linux only** (the full text: §FL; former text: §HK):").And.Contain("on Windows a person used only Beam, in all three interfaces."));
        }

        [Test]
        public void TheAcceptance_IsD200_IndexedAndRecorded_AndAuthorizesNoLaterGate()
        {
            string Index = Read("docs", "ai-context", "decisions.md");
            Assert.That(Index, Does.Contain("This file is the current index of the decisions D1 to D216 and the recommendations R1 to R8:")
                .And.Contain("A new decision takes the next free ID, D217 ("));
            string Row = Index.Split('\n').Single(L => L.StartsWith("| D200 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("`v0.7.0`'s candidate #253 accepted after the maintainer's personal tests").And.Contain("(\"PASSED\", \"works great\", no defect; not itemized)")
                .And.Contain("the notes' fragment (G6) and every later gate keep their own approval; nothing published; §HN | 2026-12-14 | current | — |")
                .And.EndWith("| [D200](history/decision-log-d181.md#d200) |"));
            Assert.That(Index.IndexOf("| D200 |", StringComparison.Ordinal), Is.GreaterThan(Index.IndexOf("| D199 |", StringComparison.Ordinal)));
            string Log = Read("docs", "ai-context", "history", "decision-log-d181.md");
            Assert.That(Regex.Matches(Log, @"(?m)^### (D\d+)$").Select(M => M.Groups[1].Value).TakeLast(17), Is.EqualTo(new[] { "D200", "D201", "D202", "D203", "D204", "D205", "D206", "D207", "D208", "D209", "D210", "D211", "D212", "D213", "D214", "D215", "D216" }), "D200 was the log's last record until D201 (§HO), D201 until D202 (§HU), D202 until D203 (§HY), D203 until D204 (§HZ), D204 until D205 (§IA), D205 until D206 (§IB), D206 until D207 and D208 (§IG), D208 until D209 (§IH) and D209 until D210 (§II) and D210 until D211 and D212 (§IN) and D212 until D213 (§IQ)");
            string D200 = Log[Log.IndexOf("\n### D200\n", StringComparison.Ordinal)..Log.IndexOf("\n### D201\n", StringComparison.Ordinal)];
            Assert.That(D200, Does.Contain("recorded by `validation/hi_v0.7.0.md` §HN").And.Contain("A release step only: it publishes nothing.")
                .And.Contain("(1) **The candidate:** Release dry run #253 (run 49406494244, `workflow_dispatch`, attempt 1) on `master` at `" + Commit + "` (tree `" + Tree + "`)")
                .And.Contain("(2) **The personal tests (G4), as the maintainer reported them:** \"PASSED\"")
                .And.Contain("the same instruction says \"Do not execute G6 without its separate approval\", so it does not authorize G6.")
                .And.Contain("(5) **Not authorized and not done:** the curated notes' fragment (G6), the pre-tag dry run (G7), a second dispatch, a rerun, another candidate, the tag, a release, a publication,")
                .And.Contain("(5,816 bytes, SHA-256 `" + Fragment_ + "`, §HM)"));
            Assert.That(Regex.Matches(D200, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.EqualTo(new[] { "candidate is accepted" }), "D200 grants the acceptance and no later gate");
            Assert.That(Paragraph("**G5: the acceptance** [V] (D200)"), Does.Contain("candidate #253 is accepted for the release's progression. It is not replaced.")
                .And.Contain("TD-91, TD-92 and open question #68 stay open, none blocking."));
        }

        // ---- the next gate ----

        [Test]
        public void TheNextGate_WasG6_TheCuratedFragmentByItsOwnPullRequest_WithItsPrerequisites_AndNotAuthorizedByG5()
        {
            List<string[]> Gates = Rows(CandidatePlan(), @"G\d+");
            Assert.That(Gates.Select(G => G[0]), Is.EqualTo(Enumerable.Range(1, 10).Select(I => $"G{I}")));
            string State(string Gate) => Gates.Single(G => G[0] == Gate)[2];
            Assert.That(State("G2"), Does.StartWith("**done**: Release dry run #253 on `8f87d80`"));
            Assert.That(State("G3"), Does.StartWith("**passed for candidate #253**: CW01 to CW12"));
            Assert.That(State("G5"), Does.StartWith("**done for candidate #253**: accepted by the maintainer (2026-12-14; D200, record §HN)"));
            // (from §HN until §HO G6 was next, not approved, not begun; since §HO it is done and G7 next: V070CuratedNotesTests)
            Assert.That(State("G6"), Does.StartWith("**done**").And.Contain("(D201, record §HO)"));
            Assert.That(Gates.Single(G => G[0] == "G6")[1], Does.Contain("by its own pull request (ER-25)"));
            Assert.That(Read("docs", "ai-context", "release-process.md"), Does.Contain("2. **Curated notes PR, the last content PR before tagging:**"));
            // the draft's fragment is the one §HM composed (until §HO there was no fragment for 0.7.0: V070CuratedNotesTests)
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(Fragment()), Is.EqualTo(5_816));
            Assert.That(Sha256(Fragment()), Is.EqualTo(Fragment_));
            string Next = Paragraph("**The next gate** [V]");
            Assert.That(Next, Does.Contain("G6, the curated notes fragment of `v0.7.0` in `.github/release-notes/`, from `../../v0.7.0-release-notes-draft.md`, by its own pull request (ER-25;")
                .And.Contain("It is not authorized: \"Do not execute G6 without its separate approval.\"")
                .And.Contain("this pull request merged with its post-merge CI a success (G5 recorded); Microsoft 365 Copilot's review; the maintainer's approval of G6.")
                .And.Contain("The draft's fragment is unchanged since §HM (5,816 bytes, SHA-256 `" + Fragment_ + "`)")
                .And.Contain("whether it names the maintainer's tests of candidate #253, and how, is decided with G6."));
            // the draft keeps its rule and claims no person's test yet
            Assert.That(Draft(), Does.Contain("a sentence about what a person tested is written only after the maintainer reported it, in the words they choose to give")
                .And.Contain("`v0.7.0` is not released, its candidate #253 is accepted (record §HN), and the fragment"));
            Assert.That(V070ReadinessTests.NotesClaims(Fragment()), Is.Empty);
        }

        // ---- the current documents ----

        [Test]
        public void TheCandidatePlan_TheReadinessAndThePlan_SayTheCandidateIsAccepted_AndClaimNoLaterStep()
        {
            string Candidate = Part(CandidatePlan(), "Candidate #253");
            Assert.That(Candidate, Does.Contain("**Since §HN candidate #253 is `v0.7.0`'s candidate, its automated validation passed (G3) and it is accepted (G5, D200).**")
                .And.Contain("one manual dispatch made Release dry run #253 (run 49406494244, attempt 1) on `master` at `" + Commit + "` (tree `" + Tree + "`), PR #263's merge")
                .And.Contain("nothing was rerun and nothing else was dispatched")
                .And.Contain("The curated notes' fragment (G6) and every later gate each need their own approval."));
            Assert.That(CandidatePlan(), Does.Contain("at its writing no candidate of `v0.7.0` existed and no item of it was run; since §HN candidate #253 exists and is accepted (§Candidate #253);"));
            // the readiness's new section first, the earlier ones kept as written
            Assert.That(Regex.Matches(Assessment(), @"(?m)^## (.+)$").Select(M => M.Groups[1].Value).Take(4), Is.EqualTo(new[] { "The publication", "The curated notes (G6)", "Candidate #253 and its acceptance", "Outcome" }), "since §HO the notes' section before it, since §HQ the publication's first");
            Assert.That(Part(Assessment(), "Candidate #253 and its acceptance"), Does.Contain("**Classification of candidate #253: accepted; the curated notes' fragment (G6) is next, with its own approval.**")
                .And.Contain("- **Not authorized:** G6 and every later gate, each with its own approval; a second dispatch or a rerun; another candidate."));
            Assert.That(Part(Assessment(), "Outcome"), Does.Contain("**Classification: ready for a separately approved candidate (G2).**"), "the earlier sections stay as written");
            string Stands = Part(Plan(), "Where it stands");
            Assert.That(Stands, Does.Contain("- **The candidate** (§HN, D200): Release dry run #253 on `8f87d80`, PR #263's merge, by one approved dispatch:")
                // (until §HO the notes' fragment too, the next step: V070CuratedNotesTests; until §HQ the pre-tag dry run, the tag and the publication: V070PublicationTests)
                .And.Contain("- **The site** (§HT, PR #270): its update (G10's site part), with its own approval:"));
            Assert.That(Plan(), Does.Contain("their personal tests of it unless waived for it (for candidate #253 passed, and it is accepted: §HN, D200); the curated notes;"));
            foreach ((string Name, string Text) in new[] { ("the plan", Plan()), ("the candidate plan", CandidatePlan()), ("the readiness", Assessment()), ("the draft", Draft()) })
            {
                Assert.That(V070PublicationTests.Claims(Text), Is.Empty, Name);
            }
            foreach ((string Name, string Text) in new[] { ("the plan's state", Stands), ("the candidate", Candidate), ("the readiness's section", Part(Assessment(), "Candidate #253 and its acceptance")) })
            {
                Assert.That(Regex.Matches(Text, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, Name);
            }
            foreach (string Name in new[] { "v0.7.0-plan.md", "v0.7.0-readiness.md", "v0.7.0-candidate-testing.md", "v0.7.0-release-notes-draft.md" })
            {
                string Text = Read("docs", "ai-context", Name);
                Assert.That(System.Text.Encoding.UTF8.GetByteCount(Text), Is.LessThan(60_000), Name);
                Assert.That(Text.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), Name);
            }
        }

        [Test]
        public void TheCurrentState_AuthorizedTheRecordsAlone_AndNamedG6Next_UntilHO()
        {
            // (as the current state said it from §HN until §HO, which moved each place it rewrote; V070CuratedNotesTests reads it since)
            string Now = Current();
            Assert.That(PublicationTests.MovedHO("The top: Last verified"), Does.StartWith("Last verified: 2026-12-15 UTC (after `v0.7.0`'s candidate #253's acceptance, §HN; earlier ones: §HM back to §DE; former text: §HN)."));
            string Changes = PublicationTests.ChangesSinceV061UntilHQ();
            Assert.That(Changes, Does.Contain("- **`v0.7.0`'s readiness: the assessment, the notes' draft and the candidate plan:** PR #263; §HM.\n- **`v0.7.0`'s candidate #253 and its acceptance: D200:** PR #264; §HN.\n"));
            Assert.That(PublicationTests.MovedHO("§Changes on `master` since `v0.6.1`: the merges"), Is.EqualTo("PR #263's merge is recorded in §HN; PR #264's is owed to the next record. The earlier ones: §GF to §HM."));
            Assert.That(PublicationTests.MovedHO("Roadmap position: `v0.7.0`'s readiness and candidate #253"), Does.Contain("**Candidate #253** (Release dry run #253 on `8f87d80`, §HN) passed its automated validation and the maintainer's personal tests and is accepted (D200, G5). Former text: §HN."));
            Assert.That(PublicationTests.MovedHQ("Roadmap position: `v0.7.0`, its readiness, candidate and notes"), Does.Contain("**Candidate #253** (Release dry run #253 on `8f87d80`, §HN) passed its automated validation and the maintainer's personal tests and is accepted (D200, G5)."));
            string Position = PublicationTests.MovedHO("Roadmap position: authorized now, not authorized and what is next");
            Assert.That(Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's instruction of 2026-12-14 UTC, after Microsoft 365 Copilot's review of candidate #253's evidence: G5): the acceptance's records (D200, §HN), their pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = Position.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "the curated notes' fragment (G6)", "the pre-tag dry run (G7)", "the tag (G8)", "a rerun", "another dispatch", "publication recovery",
                "another candidate or version", "a change of the notes or the product", "a site change", "a change of `campertron-unraid`, its template or the listing", "a hosted setting or ruleset", "`v0.7.1`'s audit and an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(Position, Does.Contain("- Next: Microsoft 365 Copilot's review of this report, then the curated notes' fragment (G6, its own pull request: `v0.7.0-candidate-testing.md`), with its own approval;"));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            Assert.That(V070PublicationTests.Claims(Now), Is.Empty);
            // (the section's line and the latest release as they stood until §HQ, which moved both when `v0.7.0` was published)
            Assert.That(PublicationTests.MovedHQ("Release blockers: none open"), Does.Contain("- No release blocker is open: `v0.6.1` is published (§HB); `v0.7.0`'s candidate #253 (§HN) passed the maintainer's personal tests and was accepted (D200), not waived;")
                .And.Contain("this section's former text: §GG, §GJ, §HB, then §HN."));
            Assert.That(PublicationTests.MovedHQ("Latest release: `v0.6.1`"), Does.Contain("- **`v0.6.1`, Latest and immutable:**"));
            // the baseline it named then (since §HO the notes': V070CuratedNotesTests)
            Assert.That(PublicationTests.MovedHO("Repository: the validation baseline"), Does.StartWith("- The .NET validation baseline since §HN: 8,227 tests (6,270 unit, 946 GUI, 1,011 web;").And.Contain("1,034 release-policy cases"));
            // the places §HN rewrote, as they stood until it
            Assert.That(PublicationTests.StateUntilHN(), Does.Contain("Last verified: 2026-12-14 UTC (after `v0.7.0`'s readiness, §HM;")
                .And.Contain("- Authorized now (the maintainer's instruction of 2026-12-14 UTC, after Microsoft 365 Copilot's review of PR F: `v0.7.0`'s release readiness)")
                .And.Contain("Its candidate #245 (§GX) passed the maintainer's personal tests and was accepted (D193, §HA)"));
        }

        [Test]
        public void ThePublishedState_IsRecordedUnchanged_AndNothingOfV070IsPublished()
        {
            string After = Paragraph("**After the run** [V]");
            Assert.That(After, Does.Contain("36 tags, none `v0.7`; `gh release view v0.7.0`: release not found; 17 releases, no draft;")
                .And.Contain("`v0.6.1` Latest (release 479468453, immutable, 17 assets, its body 13,934 bytes, SHA-256 `f924961cd31d716e5c082fa614b7e86be909957a65e32c1ba85a2a36bee5361b`)")
                .And.Contain("its tag object `6376b3cb0b1806cefb890b53c3c372dbaefa92be` on `72b4f3d6842d369ffdcd3ca5c4ce86cb5c614c1e`")
                .And.Contain("`latest`, `0.6` and `0.6.1` at `sha256:61f32d4afc3219bc905baef44dc281a03917ba872637655d2c87f8544274fff8`")
                .And.Contain("`campertron-unraid`'s `main` at `8544b86`. Unchanged."));
            // what the current state said of the latest release, until §HQ moved it, is what the record found
            Assert.That(PublicationTests.MovedHQ("Latest release: `v0.6.1`"), Does.Contain("body 13,934 bytes, SHA-256 `f924961cd31d716e5c082fa614b7e86be909957a65e32c1ba85a2a36bee5361b`")
                .And.Contain("`0.6.1`, `0.6` and `latest` at `sha256:61f32d4afc3219bc905baef44dc281a03917ba872637655d2c87f8544274fff8`"));
            Assert.That(Paragraph("**Where `v0.7.0` stands** [V]"), Does.Contain("Nothing of `v0.7.0` is tagged, released or published: no tag, release or draft, no GHCR `0.7` or `0.7.0`, no curated fragment;")
                .And.Contain("No workflow was dispatched by hand for this record, and nothing was rerun."));
            // (until §HO no fragment of 0.7.0 either; since §HO one, unpublished: V070CuratedNotesTests)
            // and the README still named the main branch as being prepared, until the publication's edits (G10, §HS); since §IK it names the published 0.7.1 (V071ReadmeTests)
            Assert.That(Read("README.md"), Does.Contain("0.7.1"));
        }

        // ---- the routes, the labels and the core ----

        [Test]
        public void TheRoutesLabelsAndCore_NameRecordHN_D200_TheNextFreeLabels_AndKeepTheHeadroom()
        {
            string Router = DocumentationTests.Router();
            Assert.That(Router, Does.Contain("`decisions.md` (the index of D1 to D216 and R1 to R8;")
                .And.Contain("the candidate plan (§HM); candidate #253, accepted (D200, §HN); its curated notes (D201, §HO); its pre-tag dry run, its tag and its publication (§HQ); its evidence: records §HG to §HQ (PR B to PR F: D196 to D199) |")
                // (from §HQ until §IJ the release operation's route named "records §HM, §HN (candidate #253, D200), §HO (the notes, D201), §HQ (dry run
                // #254, the tag, the publication);"; since §IJ they are its earlier ones)
                .And.Contain("the earlier ones (`v0.7.0-`, `v0.6.1-`, `v0.6.0-` and `v0.4.0-candidate-testing.md` and their `-readiness.md`; records §HM to §HQ, §GT to §HB)")
                .And.Contain("| records §HQ (the tag run's artifacts against the pre-tag dry run #254), §HN (candidate #253), §HB (the published archives against the pre-tag dry run #246), §GX (candidate #245),")
                .And.Contain("(D195; its pull requests A to F; its readiness; candidate #253; its curated notes; published) |")
                .And.Contain("| records §HG to §HQ; decisions D62, D76, D81, D83, D115, D144, D195 to D201;")
                .And.Contain("New records take the next free label: decisions D217, technical debt TD-103, open questions #69, validation records §IW, §IX and so on (in `history/validation/in_v0.7.2.md`, started when `ih_v0.7.1.md` neared"));
            string History = Read("docs", "ai-context", "history", "README.md");
            Assert.That(History, Does.Contain("§BA to §IV in `validation/`").And.Contain("decisions D1 to D216 and recommendations R1 to R8")
                .And.Contain("A new record takes the next free label: §IW, §IX and so on; D217; R9; TD-103; #69; ER-58; business rule §60.")
                .And.Contain("| D1 to D216, R1 to R8 |")
                .And.Contain("§HN (PR #263's completion, and `v0.7.0`'s candidate #253: its creation, its automated validation, the maintainer's tests and its acceptance, D200, 2026-12-15) follows §HM in `validation/hi_v0.7.0.md`"));
            Assert.That(Read("docs", "ai-context", "maintainer-procedures.md"), Does.Contain("with the next free label, §IW or later"));
            Assert.That(Read("docs", "ai-context", "technical-debt.md"), Does.Not.Contain("\n| TD-103 |"), "no new debt");
            Assert.That(Read("docs", "ai-context", "open-questions.md"), Does.Not.Contain("\n| #69 |"), "no new question");
            Assert.That(Read("CLAUDE.md"), Does.Not.Contain("§HN").And.Not.Contain("D200"), "the acceptance adds nothing to CLAUDE.md");
            // the core
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            Assert.That(Paragraph("**The core's headroom** [V]"), Does.Contain("At `8f87d80` the core was 121,927 characters (`CLAUDE.md` 45,687, the router 51,778, `current-state.md` 24,462): 4,073 below the tests' cap of 126,000")
                // (the core as §HN left it; since §HO the core is §HO's: V070CuratedNotesTests)
                .And.Contain("is 122,113 after it (45,687, 51,883 and 24,543)")
                .And.Contain("3,887 below the tests' cap of 126,000, 7,887 below the policy's warning at 130,000 and 17,887 below its limit of 140,000"));
            Assert.That(Regex.Matches(Current() + "\n" + PublicationTests.StateUntilHO(), @"(Former (text|lines|line)|former text|The full text): [^\n]*§HN\b", Loose).Count, Is.GreaterThanOrEqualTo(6), "the six rewritten places of the current state that had a former text name §HN");
            // the blocks §HN moved, each unchanged and named in its place
            string Moved = Record()[Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)..];
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(11), "§HN holds six blocks of the current state and five rows or lines of the router");
            Assert.That(Regex.Matches(Moved, @"(?m)^- \*\*[^\n]*; `\.\./\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(6));
            Assert.That(Regex.Matches(Moved, @"(?m)^- \*\*[^\n]*; `\.\./\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(5));
            Assert.That(PublicationTests.MovedHN("The router's maintenance: the next labels"), Does.Contain("decisions D200, technical debt TD-93, open questions #69, validation records §HN, §HO and so on"));
            Assert.That(PublicationTests.MovedHN("The router's authority map: decisions"), Does.Contain("`decisions.md` (the index of D1 to D199 and R1 to R8;"));
        }
    }
}
