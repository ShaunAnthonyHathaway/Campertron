using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §IH, read as files of the repository: PR #283's completion, v0.7.1's candidate #274 on the YamlDotNet fix's merge, its
    // automated validation, the maintainer's tests as they reported them and its acceptance (D209), with the candidate's identity kept
    // apart from the records' later commits. Read-only; nothing is run or fetched.
    public class V071Candidate274Tests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Context(string Name) => Read("docs", "ai-context", Name);
        private static string Current() => Context("current-state.md");
        private static string CandidatePlan() => Context("v0.7.1-candidate-testing.md");
        private static string Assessment() => Context("v0.7.1-readiness.md");
        private static string Plan() => Context("v0.7.1-plan.md");
        private static string Draft() => Context("v0.7.1-release-notes-draft.md");
        private static string Record() => PublicationTests.RecordIH();

        // §IH without the text it moved, and without its controls' table, which names the defects
        private static string Written()
        {
            string Text = Record()[..Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)];
            int Controls = Text.IndexOf("\n**The negative controls** [V]", StringComparison.Ordinal);
            int Validation = Text.IndexOf("\n**The validation** [V]", StringComparison.Ordinal);
            Assert.That(Controls, Is.GreaterThan(0).And.LessThan(Validation), "the controls before the validation");
            return Text[..Controls] + Text[Validation..];
        }

        private static string Paragraph(string Lead)
        {
            string Text = Written();
            int From = Text.IndexOf("\n" + Lead, StringComparison.Ordinal);
            Assert.That(From, Is.GreaterThan(0), Lead);
            int To = Text.IndexOf("\n\n", From, StringComparison.Ordinal);
            return To < 0 ? Text[From..] : Text[From..To];
        }

        private static string Part(string Document, string Heading, string Level = "## ")
        {
            Match Found = Regex.Match(Document + "\n" + Level, "\n" + Regex.Escape(Level + Heading) + "\n(.*?)(?=\n" + Regex.Escape(Level) + ")", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "the section \"" + Heading + "\" exists");
            return Found.Groups[1].Value;
        }

        private static IEnumerable<string> Numbered(string Prefix, int Count) =>
            Enumerable.Range(1, Count).Select(N => Prefix + N.ToString("00", System.Globalization.CultureInfo.InvariantCulture));

        private static string Row(string Text, string FirstCell)
        {
            Match Found = Regex.Match(Text, @"(?m)^\| " + Regex.Escape(FirstCell) + @" \|[^\n]*$");
            Assert.That(Found.Success, Is.True, FirstCell);
            return Found.Value;
        }

        // ---- the record ----

        [Test]
        public void RecordIH_StartsItsFile_NamesItsApprovalsAndControls_AndHasNoPlaceholderOrPrivateValue()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "ih_v0.7.1.md");
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).First(), Is.EqualTo("IH"), "§IH starts the file");
            Assert.That(File_, Does.StartWith("# Validation records from §IH: `v0.7.1`'s candidate #274\n")
                .And.Contain("because `ia_v0.7.1.md`, the file of the records from §IA, passed its size recommendation with §IG (257,190 bytes of about 250 KB"));
            Assert.That(Regex.Matches(Read("docs", "ai-context", "history", "validation", "ia_v0.7.1.md"), @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).Last(), Is.EqualTo("IG"), "§IA to §IG stay where they are");
            Assert.That(Record()[..Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)].Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(Record(), Does.Not.Match("@[A-Z0-9]+@").And.Not.Contain("/home/").And.Not.Match(@"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").And.Not.Match(@"[\w.+-]+@[\w-]+\.[a-z]{2,}"), "no placeholder, home folder, address or e-mail address");
            string Approvals = Paragraph("**The approvals** [V]");
            foreach (string Quoted in new[] { "This single manual dispatch is authorized by Shaun executing this prompt.", "Do not manually rerun or dispatch again.",
                "If a runner is unavailable or any required check fails, preserve evidence, diagnose and stop. No automatic reruns, no policy exceptions.",
                "Keep PR #283 completion owed to §IH for the appropriate later records PR; do not advance master just to record it.",
                "Shaun reports that his personal candidate testing passed.", "G4 is complete.", "Shaun authorizes G5 candidate acceptance by executing this prompt.",
                "Do not begin G6, G7, tagging or publication.", "Do not invent individual manual test results.",
                "Do not silently replace the accepted candidate with a build from the new documentation commit.", "Candidate acceptance is not publication approval." })
            {
                Assert.That(Approvals, Does.Contain("\"" + Quoted + "\""), Quoted);
            }
            Assert.That(Approvals, Does.Contain("03:26:47 UTC").And.Contain("10:15:44 UTC"));
            string[] Controls = Regex.Matches(Record(), @"(?m)^\| (XJ\d{2}) \| [^|\n]+ \| [1-9]\d* failed[^|\n]* \|$").Select(M => M.Groups[1].Value).ToArray();
            Assert.That(Controls, Is.EqualTo(Numbered("XJ", Controls.Length)).And.Length.GreaterThanOrEqualTo(10), "each control seen");
            Assert.That(Context("history/README.md"), Does.Contain($"XJ01 to XJ{Controls.Length:00}").And.Contain("\n| §IH, with the text moved from `../current-state.md` and `../README.md` (the router) on "));
            Assert.That(PublicationTests.RecordIG(), Does.Contain("to the next record (§IH)"), "what §IG owed");
            Assert.That(Paragraph("**Owed** [V]"), Does.Contain("to the next record (§II)").And.Contain("the curated notes' fragment (G6), the pre-tag dry run (G7), the tag (G8)"));
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(13), "§IH moved thirteen blocks, each with its bytes and SHA-256");
        }

        [Test]
        public void PR283sCompletion_ItsChecksDryRunMergeAlertAndCleanup_AreRecorded()
        {
            Assert.That(Paragraph("**PR #283's checks and merge** [V]"), Does.Contain("CI #652 (50956017718, `pull_request`, attempt 1, 02:39:51 to 02:50:00 UTC) passed in both jobs")
                .And.Contain("\"Total 2326: passed 2261, failed 0, not executed 0\"").And.Contain("\"Other test classes the job intends: 37; run: 37; classes with results: 80\"")
                .And.Contain("6,869 unit tests passed and 44 skipped of 6,913, 978 GUI tests passed of 978, 1,075 web tests passed and 6 skipped of 1,081")
                .And.Contain("\"No vulnerable packages found in 7 scanned project(s).\"")
                .And.Contain("merged on 2026-12-22 at 02:59:14 UTC as `d6354f134021af86dd352548d3769b1a77d9b7ce` (parents `57011ca` and `4c2dcca`)")
                .And.Contain("tree is the head's exactly (`e2f3adb222213c6efa8ad9be336054d0ed6af283`)")
                .And.Contain("Post-merge CI #653 (50958925496, `push`, on `d6354f1`, attempt 1, 02:59:16 to 03:11:07 UTC) passed in both jobs"));
            Assert.That(Paragraph("**PR #283's Release dry run #273** [V]"), Does.Contain("(50956017709, `pull_request` on `4c2dcca`, attempt 1, 02:39:51 to 02:57:16 UTC")
                .And.Contain("a success, 28 jobs a success").And.Contain("Nothing was rerun."));
            Assert.That(Paragraph("**Dependabot and the cleanup** [V]"), Does.Contain("Dependabot's alert 3").And.Contain("is `fixed`, at 02:59:22 UTC")
                .And.Contain("`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`"));
            Assert.That(Paragraph("**§IG's owed evidence, completed** [V]"), Does.Contain("Nothing in §IG needed a correction; it stays as written, D207 and D208 with it."));
        }

        [Test]
        public void Candidate274_ItsOneDispatchRunAndChecks_PassedInTheRecordAndThePlan()
        {
            string Dispatch = Paragraph("**G2: the starting state and the one dispatch** [V]");
            Assert.That(Dispatch, Does.Contain("At 2026-12-22 03:27:56 UTC one dispatch, `gh workflow run release.yml --ref master`")
                .And.Contain("Release dry run #274 (50963315114), `workflow_dispatch` on `master`, its head `d6354f134021af86dd352548d3769b1a77d9b7ce`, attempt 1")
                .And.Contain("Nothing was rerun and nothing else was dispatched.").And.Contain("The candidate's version is `0.0.0-dryrun.274`")
                .And.Contain("None of #271's or #272's files was used for it."));
            foreach (string Check in Numbered("YW", 11))
            {
                Assert.That(Row(Written(), Check), Does.StartWith("| " + Check + " | passed"), Check + " in the record");
                Assert.That(Row(CandidatePlan(), Check), Does.Contain("passed for candidate #274 (record §IH)").And.Contain("before it for candidate #272, superseded (record §IG)"), Check + " in the plan");
            }
            Assert.That(Row(Written(), "YW03"), Does.Contain("28 jobs a success and the two publication jobs skipped, attempt 1, no rerun"));
            Assert.That(Row(Written(), "YW04"), Does.Contain("`feb5c919b69b5ff5eea3981d703d9adfddc2357034a94cff0aaa0d57e282834d`"));
            Assert.That(Row(Written(), "YW07"), Does.Contain("`sha256:a63cd199de4a32f976abc8a7d7c2d6bd94a98447c0da7a01caa28b4c54a5419a`").And.Contain("its description label names Pushover and Notifications"));
        }

        [Test]
        public void Candidate274_HoldsYamlDotNet1812_AndNone1630_WithItsControlOnCandidate272()
        {
            string Yaml = Paragraph("**YamlDotNet in the candidate** [V]");
            Assert.That(Yaml, Does.Contain("each of the 16 archives holds one `YamlDotNet.dll`, byte for byte NuGet's 18.1.2 build for `net10.0` (SHA-256 `e8540564580cf8cf319dcfe6273a871e27a1a829067180a2495b9688d5863c18`)")
                .And.Contain("names `YamlDotNet/18.1.2` alone; no file names 16.3.0").And.Contain("Both images' layers hold the same DLL")
                .And.Contain("the same check on candidate #272's 16 archives failed each one").And.Contain("was rebuilt by Microsoft on 2026-12-21"));
            Assert.That(Part(Assessment(), "Candidate #274 and its acceptance"), Does.Contain("each of its 16 archives and both images hold YamlDotNet 18.1.2 and none 16.3.0"));
        }

        [Test]
        public void TheMaintainersBuildsAndTests_AsTheyReportedThem_NotItemized_NotWaived()
        {
            string Builds = Paragraph("**The maintainer's builds** [V]");
            Assert.That(Builds, Does.Contain("`verify.sh` the integrity check, which passed (\"verify: OK\") after the run and again before this branch's commits")
                .And.Contain("The container image was not prepared for the maintainer"));
            Assert.That(Written(), Does.Contain("| `campertron-gui-0.0.0-dryrun.274-win-x64.zip` | 95,643,408 | `85bfddbfda838a0b9b6edd0554b425202888b8e0ef16fdcbb88e558508e287c5` |")
                .And.Contain("| `campertron-console-0.0.0-dryrun.274-linux-x64.tar.gz` | 79,708,431 | `aa2334d2333981a5cc7f70fc951761baba35ff764c1be8e4607a60dddabf55b1` |")
                .And.Contain("No testing instructions, checklist or scenario were given with them"));
            string Tests = Paragraph("**G4: the maintainer's personal tests** [V]");
            Assert.That(Tests, Does.Contain("G4 is recorded as passed, as the maintainer reported it; it was not waived (D179).").And.Contain("no defect was reported")
                .And.Contain("The report names no individual test, platform, computer, browser, account or network, and this record adds none: no testing scenario is claimed."));
            Assert.That(V071ReadinessTests.Claims(Tests).Where(C => C != "an internal name"), Is.Empty, "no scenario claimed");
            Assert.That(Paragraph("**G5: the acceptance** [V]"), Does.Contain("candidate #274 was accepted for the release's progression")
                .And.Contain("Candidate #271 stays a failure, not rerun and no candidate; candidate #272 stays as D207 accepted it and D208 superseded it."));
        }

        // ---- D209 and the candidate's identity ----

        [Test]
        public void D209_IsIndexedAndRecorded_AndD207AndD208StayAsWritten()
        {
            string Index = Context("decisions.md");
            Assert.That(Index, Does.Contain("the current index of the decisions D1 to D216 and").And.Contain("A new decision takes the next free ID, D217"));
            Assert.That(Row(Index, "D209"), Does.Contain("`v0.7.1`'s candidate #274 accepted after the maintainer's personal tests").And.Contain("\"CAMPERTRON v0.7.1 G5: ACCEPT CANDIDATE #274 AND COMPLETE RECORDS\"")
                .And.Contain("not itemized; no defect reported").And.Contain("#271 stays a failure and #272 superseded (D207, D208); its source stays `d6354f1`")
                .And.Contain("| 2026-12-22 | current (after D207, D208) | — |").And.Contain("[D209](history/decision-log-d181.md#d209)"));
            Assert.That(Row(Index, "D207"), Does.Contain("current; candidate #272 superseded by D208 before G6 | D208 |"));
            Assert.That(Row(Index, "D208"), Does.Contain("current (supersedes candidate #272 of D207) | — |"));
            string Log = Context("history/decision-log-d181.md");
            // (D209 was the log's last record until D210, §II: V071CuratedNotesTests)
            Assert.That(Regex.Matches(Log, @"(?m)^### D(\d+)$").Select(M => M.Groups[1].Value).TakeLast(10), Is.EqualTo(new[] { "207", "208", "209", "210", "211", "212", "213", "214", "215", "216" }));
            string D209 = Log[Log.IndexOf("\n### D209\n", StringComparison.Ordinal)..];
            Assert.That(D209, Does.Contain("recorded by `validation/ih_v0.7.1.md` §IH").And.Contain("\"Shaun reports that his personal candidate testing passed.\"")
                .And.Contain("\"Shaun authorizes G5 candidate acceptance by executing this prompt.\": candidate #274 is accepted for the release's progression.")
                .And.Contain("(5) **The candidate's identity:** its source is `d6354f1`").And.Contain("so it does not authorize G6, the curated notes' fragment."));
            Assert.That(Regex.Matches(D209, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
        }

        [Test]
        public void TheCandidatesIdentity_IsRun274sBuildOfD6354f1_AndNoLaterCommitReplacesIt()
        {
            string Identity = Paragraph("**The candidate's identity** [V]");
            Assert.That(Identity, Does.Contain("the accepted candidate is Release dry run #274's build of `d6354f1` (tree `e2f3adb2…`)")
                .And.Contain("they make no new candidate, and no build of their commit replaces #274.")
                .And.Contain("after the pre-tag dry run (G7) on that commit"));
            Assert.That(Part(CandidatePlan(), "Candidate #274"), Does.Contain("**Its identity:** the accepted candidate is run #274's build of `d6354f1`.")
                .And.Contain("neither makes a new candidate or replaces this one."));
            Assert.That(Part(Assessment(), "Candidate #274 and its acceptance"), Does.Contain("it makes no new candidate, and no build of its commit replaces #274."));
            Assert.That(Context("history/decision-log-d181.md"), Does.Contain("A later commit of records, tests or notes (this decision's pull request, then G6's) is not built into a new candidate and does not replace it;"));
        }

        [Test]
        public void Candidates271And272_StayAsTheirRecordsHaveThem()
        {
            Assert.That(PublicationTests.RecordIG(), Does.Contain("It was not rerun and is no candidate: YW03 needs every required job a success at attempt 1."));
            string Earlier = Part(CandidatePlan(), "Candidate #272");
            Assert.That(Earlier, Does.Contain("a new candidate was owed, candidate #274 since §IH (§Candidate #274).**")
                .And.Contain("#272's builds hold 16.3.0, so it is superseded before G6"));
            Assert.That(Part(Assessment(), "Candidate #272, its acceptance and the YamlDotNet fix"), Does.Contain("**Classification of candidate #272: accepted, then superseded by the YamlDotNet fix (D208) before G6;"));
            Assert.That(Regex.IsMatch(Written(), @"#271[^.\n]{0,40}\b(passed|succeeded|accepted)\b", Loose), Is.False, "#271 is never called a success");
        }

        // ---- where v0.7.1 stands ----

        [Test]
        public void TheCandidatePlanReadinessAndPlan_SayCandidate274IsAccepted_AndG6IsNext()
        {
            // (the sentence ended here until §IJ; since §IJ it goes on: `v0.7.1` is published)
            Assert.That(CandidatePlan(), Does.Contain("Since §IH candidate #274, on the fix's merge, passed its automated validation and the maintainer's tests and is accepted (D209, §Candidate #274); since §II its curated notes are merged (G6, D210);"));
            Assert.That(Row(CandidatePlan(), "G2"), Does.Contain("**done** for candidate #274: Release dry run #274 on `d6354f1`, D208's merge"));
            Assert.That(Row(CandidatePlan(), "G4"), Does.Contain("**passed** for candidate #274, as the maintainer reported it (2026-12-22; D209, record §IH), run independently, not itemized, no defect reported; not waived."));
            Assert.That(Row(CandidatePlan(), "G5"), Does.Contain("**done** for candidate #274 (2026-12-22; D209, record §IH)."));
            // (until §II G6 was "**next**, after candidate #274's acceptance; not approved, not begun" and G7 "not approved"; since §II G6 is done
            // and G7 next: V071CuratedNotesTests)
            Assert.That(Row(CandidatePlan(), "G6"), Does.Contain("| **done**: `.github/release-notes/v0.7.1.md` merged by G6's records pull request"));
            // (from §II until §IJ G7 was "**next**; not approved, not begun" and G8 "not approved"; since §IJ G7 passed and G8 is done: V071PublicationTests)
            Assert.That(Row(CandidatePlan(), "G7"), Does.Contain("| **passed**: Release dry run #275 (51079832912) on `5594ee5`"));
            Assert.That(Row(CandidatePlan(), "G8"), Does.Contain("| **done**: the tag object `2b769f43…` on `5594ee5`"));
            string Readiness = Part(Assessment(), "Candidate #274 and its acceptance");
            Assert.That(Readiness, Does.Contain("**Classification of candidate #274: accepted (G5, D209); G6, the curated notes' fragment, is next, with its own approval.**")
                .And.Contain("- **Not authorized:** G6 and every later gate, each with its own approval; a rerun; another dispatch or candidate."));
            Assert.That(V071ReadinessTests.Claims(Readiness).Where(C => C != "an internal name"), Is.Empty, "the readiness claims no scenario");
            // (the next step was candidate #274's records, then G6, until §II; from §II until §IJ the notes' records, then G7; from §IJ until §IK the
            // publication's records, then the README's edits (G10); since §IK the README's records, then the site's update; from §IL until §IM the site's update, then its deployment's record; since §IM the closeout, then the review)
            Assert.That(Plan(), Does.Contain("- **The new candidate** (§IH, D209):").And.Contain("- **The next step:** none of this plan's: `v0.7.1` is closed (§IM). What the maintainer approved after it is D211's and D212's, in `v0.7.2-plan.md`."));
        }

        [Test]
        public void TheNotesDraft_KeepsItsFragment_AndNoFragmentOfTheVersionExists()
        {
            Assert.That(Draft(), Does.Contain("its candidate #274 is accepted (record §IH, D209), and the fragment for `v0.7.1`"));
            Match Fragment = Regex.Match(Draft(), "<!-- fragment:start -->\n(.*?)<!-- fragment:end -->", RegexOptions.Singleline);
            Assert.That(Fragment.Success, Is.True);
            byte[] Bytes = System.Text.Encoding.UTF8.GetBytes(Fragment.Groups[1].Value);
            Assert.That(Bytes.Length, Is.EqualTo(8_615), "the fragment's bytes, as §IG left them");
            Assert.That(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(Bytes)), Is.EqualTo("ab7f1c3b7c652411738816ce8b4642f8f50a953864e438985fd7c656d752c18a"));
            // G6 writes the fragment: until §II none existed; since §II D210's alone
            V071CuratedNotesTests.OnlyItsFragment();
        }

        [Test]
        public void TheCurrentState_AuthorizesTheAcceptancesRecordsAlone_AndNoLaterGate()
        {
            string State = Current();
            // (the lines §II replaced, as they stood from §IH until it: PublicationTests.MovedII; since §II: V071CuratedNotesTests)
            Assert.That(PublicationTests.MovedII("Roadmap position: authorized now, not authorized and what is next"), Does.Contain("- Authorized now (the maintainer's instruction of 2026-12-22 UTC for G5, after Microsoft 365 Copilot's review of candidate #274,")
                .And.Contain("  Not authorized and not begun: the curated notes' fragment (G6), the pre-tag dry run (G7), the tag, a release, a publication,")
                .And.Contain("- Next: the maintainer's review of this pull request's report; then, each with the maintainer's own approval, the curated notes' fragment (G6,"));
            Assert.That(PublicationTests.MovedII("Roadmap position: `v0.7.1`, its gates"), Does.Contain("  **Its gates G1 to G5 are done** (§IG, §IH)").And.Contain("then candidate #274 on `d6354f1`, the fix's merge (§IH):"));
            Assert.That(State, Does.Contain("then candidate #274 on `d6354f1`, the fix's merge (§IH):")
                .And.Contain("its candidate #274 (§IH), on the fix's merge, passed them, as the maintainer reported it, and was accepted (D209), not waived."));
            Assert.That(PublicationTests.MovedII("Repository: the validation baseline"), Does.Match(@"- The \.NET validation baseline since §IH: 8,985 tests \(6,926 unit, 978 GUI, 1,081 web;[^\n]*1,045 release-policy cases and 118 documentation-policy tests"));
            Assert.That(PublicationTests.MovedII("§Changes on `master` since `v0.7.0`: the merges"), Does.Contain("PR #283's merge and its post-merge CI #653, which passed, are recorded in §IH; PR #284's merge is owed to the next record."));
            Assert.That(PublicationTests.MovedIH("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's approval of 2026-12-22 UTC, \"yes, open the YamlDotNet upgrade PR\""));
            Assert.That(Regex.Matches(State, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
        }

        [Test]
        public void ThePublishedState_IsUnchanged_AndNothingOfV071IsPublished()
        {
            Assert.That(Paragraph("**After the run** [V]"), Does.Contain("the same 20 tags, none `v0.7.1`; 18 releases, no draft, each immutable")
                .And.Contain("SHA-256 `667ff33d0f3cdc7aded9b8e56dd687b34fa6d6d6d49859a3573321d8594d8a99`")
                .And.Contain("`latest`, `0.7` and `0.7.0` at `sha256:83a52c568ad840819a3ac30d4a1f6e89dd0d30b3a32af76481f7fa8299274949`"));
            Assert.That(Paragraph("**Where `v0.7.1` stands** [V]"), Does.Contain("Nothing of `v0.7.1` is tagged, released or published")
                .And.Contain("No workflow was dispatched by hand for this record, and nothing was rerun."));
            // (v0.7.0 was Latest until §IJ, which moved the section; since §IJ v0.7.1 is: V071PublicationTests)
            Assert.That(PublicationTests.MovedIJ("Latest release: `v0.7.0`"), Does.Contain("- **`v0.7.0`, Latest and immutable:**"));
        }

        [Test]
        public void TheRoutesAndLabels_NameRecordIH_ItsFile_AndTheNextFreeLabels()
        {
            string Router = Context("README.md");
            // (the next labels and the version's row as §IH left them: PublicationTests.MovedII; since §II: V071CuratedNotesTests)
            Assert.That(Router, Does.Contain("validation records §IW, §IX and so on (in `history/validation/in_v0.7.2.md`, started when `ih_v0.7.1.md` neared its size recommendation;")
                .And.Contain("decisions D217,").And.Contain("the index of D1 to D216 and")
                .And.Contain("since §IH candidate #274 on the fix's merge, accepted (D209); since §II its curated notes (D210); since §IJ its pre-tag dry run, tag and publication; its evidence: records §HU, §HV, §HX to §IJ |"));
            Assert.That(PublicationTests.MovedII("The authority map: `v0.7.1`"), Does.Contain("since §IH candidate #274 on the fix's merge, accepted (D209); its evidence: records §HU, §HV, §HX to §IH |"));
            Assert.That(PublicationTests.MovedII("The router's maintenance: the next labels"), Does.Contain("decisions D210,").And.Contain("validation records §II, §IJ and so on"));
            string Routing = Context("task-routing.md");
            // (until §IJ the inspection row ended "and §IH (candidate #274, accepted, D209);"; since §IJ it names the tag run's artifacts too)
            Assert.That(Routing, Does.Contain("`v0.7.1`'s §IG (candidate #272, and #271, which a missing runner failed), §IH (candidate #274, accepted, D209) and §IJ (the tag run's artifacts against the pre-tag dry run #275);")
                .And.Contain("§IH (PR #283's completion; candidate #274, its validation, the maintainer's tests and its acceptance, D209), §II (the curated notes, D210);"));
            string History = Context("history/README.md");
            Assert.That(History, Does.Contain("A new record takes the next free label: §IW, §IX and so on; D217;").And.Contain("§BA to §IV in `validation/`").And.Contain("| D1 to D216, R1 to R8 |")
                .And.Contain("| §IA to §IG | `validation/ia_v0.7.1.md` (§Validation record index) |").And.Contain("| §IH to §IM | `validation/ih_v0.7.1.md` (§Validation record index) |")
                .And.Contain("starts a new file, `validation/ih_v0.7.1.md`, named for the version it serves, for `ia_v0.7.1.md` (257,190 bytes) is over its size recommendation; §IA to §IG stay there. One new label, D209;"));
            Assert.That(Context("maintainer-procedures.md"), Does.Contain("with the next free label, §IW or later"));
            // (§II was free until G6's records; since them §II follows §IH: V071CuratedNotesTests)
            Assert.That(Regex.Matches(Read("docs", "ai-context", "history", "validation", "ih_v0.7.1.md"), @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).First(), Is.EqualTo("IH"), "§IH starts its file");
            Assert.That(PublicationTests.MovedIH("The router's maintenance: the next labels"), Does.Contain("decisions D209,").And.Contain("validation records §IH, §II and so on"));
        }
    }
}
