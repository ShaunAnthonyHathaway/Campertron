using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §IG, read as files of the repository: PR #282's completion, v0.7.1's final readiness review, its candidates #271 and
    // #272, the maintainer's tests and #272's acceptance (D207), and YamlDotNet 18.1.2 for CVE-2026-142212, which supersedes it
    // (D208). The library's version and the regression test are checked in the project and the source; the advisory's documents
    // themselves are YamlRecursionAdvisoryTests'. Read-only; nothing is run or fetched.
    public class V071Candidate272Tests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Context(string Name) => Read("docs", "ai-context", Name);
        private static string Current() => Context("current-state.md");
        private static string CandidatePlan() => Context("v0.7.1-candidate-testing.md");
        private static string Assessment() => Context("v0.7.1-readiness.md");
        private static string Plan() => Context("v0.7.1-plan.md");
        private static string Draft() => Context("v0.7.1-release-notes-draft.md");
        private static string Record() => PublicationTests.RecordIG();

        // §IG without the text it moved, and without its controls' table, which names the defects
        private static string Written() => Record()[..Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)];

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
        public void RecordIG_FollowsIF_NamesItsApprovalsAndControls_AndHasNoPlaceholderOrPrivateValue()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "ia_v0.7.1.md");
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "IA", "IB", "IC", "ID", "IE", "IF", "IG" }));
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(Record(), Does.Not.Match("@[A-Z0-9]+@").And.Not.Contain("/home/").And.Not.Match(@"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").And.Not.Match(@"[\w.+-]+@[\w-]+\.[a-z]{2,}"), "no placeholder, home folder, address or e-mail address");
            string Approvals = Paragraph("**The approvals** [V]");
            foreach (string Quoted in new[] { "Shaun authorizes this final read-only review by executing this prompt.", "Do not create a release candidate.", "Do not silently classify #270 as passed.",
                "Shaun explicitly authorizes G2 by executing this prompt.", "It does not authorize a second dispatch, a workflow rerun, tagging or publication.", "Stop before any manual rerun.",
                "Shaun chooses option B by executing this prompt: authorize ONE new release candidate workflow dispatch.", "Do not rerun #271.", "Do not weaken YW03.",
                "passed testing, move it long please", "I just received an email about this project, YamlDotNet CVE-2026-142212", "yes, open the YamlDotNet upgrade PR" })
            {
                Assert.That(Approvals, Does.Contain("\"" + Quoted + "\""), Quoted);
            }
            Assert.That(Approvals, Does.Contain("01:12:51 UTC").And.Contain("01:21:49 UTC").And.Contain("01:24:16 UTC")
                .And.Contain("The email itself was not read and no link in it was followed: the advisory was read from GitHub's advisory database."));
            string[] Controls = Regex.Matches(Record(), @"(?m)^\| (XI\d{2}) \| [^|\n]+ \| [1-9]\d* failed[^|\n]* \|$").Select(M => M.Groups[1].Value).ToArray();
            Assert.That(Controls, Is.EqualTo(Numbered("XI", Controls.Length)).And.Length.GreaterThanOrEqualTo(10), "each control seen");
            Assert.That(Context("history/README.md"), Does.Contain($"XI01 to XI{Controls.Length:00}").And.Contain("\n| §IG, with the text moved from `../current-state.md` and `../README.md` (the router) on "));
            Assert.That(PublicationTests.RecordIF(), Does.Contain("to the next record (§IG)"), "what §IF owed");
            Assert.That(Paragraph("**Owed** [V]"), Does.Contain("to the next record (§IH)").And.Contain("a new candidate (G2) with its validation, the maintainer's tests unless waived for it and its acceptance (G3 to G5)"));
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(13), "§IG moved thirteen blocks, each with its bytes and SHA-256");
        }

        [Test]
        public void PR282sCompletion_ItsChecksDryRunMergeAndCleanup_AreRecorded()
        {
            Assert.That(Paragraph("**PR #282's checks and merge** [V]"), Does.Contain("CI #650 (50332873038, `pull_request`, attempt 1, 16:00:12 to 16:12:35 UTC) passed in both jobs")
                .And.Contain("\"Total 2326: passed 2261, failed 0, not executed 0\"").And.Contain("\"Other test classes the job intends: 37; run: 37; classes with results: 80\"")
                .And.Contain("6,842 unit tests passed and 44 skipped of 6,886, 978 GUI tests passed of 978, 1,075 web tests passed and 6 skipped of 1,081")
                .And.Contain("\"No vulnerable packages found in 7 scanned project(s).\"")
                .And.Contain("merged on 2026-12-18 at 16:35:29 UTC as `57011ca604e092292e5cfd71ced8942dee54a04b` (parents `0d125d2` and `31abe43`)")
                .And.Contain("Post-merge CI #651 (50339707576, `push`, on `57011ca`, attempt 1, 16:35:32 to 16:47:27 UTC) passed in both jobs"));
            Assert.That(Paragraph("**PR #282's Release dry run #270** [V]"), Does.Contain("\"Smoke test osx-arm64 (native)\" (155277398463, label `macos-26`) cancelled with no step run and no runner (`runner_id` 0)")
                .And.Contain("it is incomplete, not passed. It was not rerun."));
            Assert.That(Paragraph("**The cleanup** [V]"), Does.Contain("`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`"));
        }

        [Test]
        public void TheFinalReview_AndCandidate271_WithoutItsRunner_NotRerunAndNoCandidate()
        {
            Assert.That(Paragraph("**G1: the final release-readiness review** [V]"), Does.Contain("`v0.7.1` ready for a separately approved candidate (G2), no finding of class A"));
            string First = Paragraph("**G2, the first dispatch: candidate #271** [V]");
            Assert.That(First, Does.Contain("At 2026-12-18 17:37:05 UTC one dispatch, `gh workflow run release.yml --ref master`")
                .And.Contain("Release dry run #271 (50351343936)").And.Contain("\"Smoke test osx-arm64 (native)\" (155341141431, label `macos-26`) cancelled with no step and no runner")
                .And.Contain("It was not rerun and is no candidate: YW03 needs every required job a success at attempt 1."));
            Assert.That(Regex.IsMatch(First, @"#271[^.\n]{0,40}\b(passed|succeeded|accepted)\b", Loose), Is.False, "#271 is never called a success");
        }

        [Test]
        public void Candidate272_ItsRunAndChecks_PassedInTheRecordAndThePlan()
        {
            Assert.That(Paragraph("**G2, the replacement: candidate #272** [V]"), Does.Contain("At 2026-12-18 18:28:17 UTC one dispatch, the same command.")
                .And.Contain("Release dry run #272 (50360770670), `workflow_dispatch` on `master`, its head `57011ca604e092292e5cfd71ced8942dee54a04b`, attempt 1")
                .And.Contain("The candidate's version is `0.0.0-dryrun.272`").And.Contain("None of #271's files was used for it."));
            foreach (string Check in Numbered("YW", 11))
            {
                Assert.That(Row(Written(), Check), Does.StartWith("| " + Check + " | passed"), Check + " in the record");
                // (until §IH "passed for candidate #272, superseded (record §IG); not run for the new candidate"; since §IH candidate #274's first)
                Assert.That(Row(CandidatePlan(), Check), Does.Contain("before it for candidate #272, superseded (record §IG)"), Check + " in the plan");
            }
            Assert.That(Row(Written(), "YW03"), Does.Contain("28 jobs a success and the two publication jobs skipped, attempt 1, no rerun"));
        }

        [Test]
        public void TheMaintainersBuildsAndTests_AsTheyReportedThem_NotItemized_NotWaived()
        {
            string Builds = Paragraph("**The maintainer's builds** [V]");
            Assert.That(Builds, Does.Contain("`verify.sh` the integrity check, which passed (\"verify: OK\")"));
            Assert.That(Written(), Does.Contain("| `campertron-gui-0.0.0-dryrun.272-win-x64.zip` | 95,636,585 | `8a2e363a00c34cdf5cdaa49b521da03c0470d834931a2160e26919d628ba5a71` |")
                .And.Contain("No testing instructions, checklist or scenario were given with them"));
            string Tests = Paragraph("**G4: the maintainer's personal tests** [V]");
            Assert.That(Tests, Does.Contain("G4 is recorded as passed, as the maintainer reported it; it was not waived (D179).")
                .And.Contain("The report names no individual test, platform, computer, browser, account or network, and this record adds none: no testing scenario is claimed."));
            Assert.That(V071ReadinessTests.Claims(Tests).Where(C => C != "an internal name"), Is.Empty, "no scenario claimed");
            Assert.That(Paragraph("**G5: the acceptance** [V]"), Does.Contain("candidate #272 was accepted for the release's progression")
                .And.Contain("and the fix superseded the candidate (D208)."));
        }

        // ---- D207, D208 and the fix ----

        [Test]
        public void D207AndD208_AreIndexedAndRecorded_AndD208SupersedesTheCandidate()
        {
            string Index = Context("decisions.md");
            Assert.That(Index, Does.Contain("the current index of the decisions D1 to D216 and"), "D209, §IH's, follows them");
            Assert.That(Row(Index, "D207"), Does.Contain("current; candidate #272 superseded by D208 before G6 | D208 |").And.Contain("[D207](history/decision-log-d181.md#d207)"));
            Assert.That(Row(Index, "D208"), Does.Contain("YamlDotNet 18.1.2 for CVE-2026-142212").And.Contain("\"yes, open the YamlDotNet upgrade PR\"")
                .And.Contain("candidate #272, which holds 16.3.0, is superseded before G6, and a new candidate needs its own approval").And.Contain("[D208](history/decision-log-d181.md#d208)"));
            string Log = Context("history/decision-log-d181.md");
            Assert.That(Regex.Matches(Log, @"(?m)^### D(\d+)$").Select(M => M.Groups[1].Value).TakeLast(10), Is.EqualTo(new[] { "207", "208", "209", "210", "211", "212", "213", "214", "215", "216" }), "D208 was the log's last record until D209 (§IH), D209 until D210 (§II) and D210 until D211 and D212 (§IN) and D212 until D213 (§IQ)");
            string D208 = Log[Log.IndexOf("\n### D208\n", StringComparison.Ordinal)..Log.IndexOf("\n### D209\n", StringComparison.Ordinal)];
            Assert.That(D208, Does.Contain("the maintainer's approval of 2026-12-22 01:24:16 UTC").And.Contain("D207 stays as it was written")
                .And.Contain("GHSA-r5w3-c3gf-w53h, CVE-2026-142212, high (CVSS 7.5, CWE-674)").And.Contain("(5) **Candidate #272 is superseded:**")
                .And.Contain("(6) **Not authorized and not done:** a dispatch, a rerun, the new candidate"));
        }

        [Test]
        public void TheLibraryUses1812_TheCommentsSaySo_AndTheRegressionTestStays()
        {
            string Project = Read("CampertronLibrary", "CampertronLibrary.csproj");
            Assert.That(Project, Does.Contain("<PackageReference Include=\"YamlDotNet\" Version=\"18.1.2\" />").And.Not.Contain("16.3.0"));
            foreach (string Project_ in new[] { "CampertronConsole", "CampertronGUI", "CampertronWeb" })
            {
                Assert.That(Read(Project_, Project_ + ".csproj"), Does.Not.Contain("YamlDotNet"), Project_ + " takes it from the library alone");
            }
            Assert.That(Read("CampertronLibrary", "function", "Base", "Yaml.cs"), Does.Contain("//YamlDotNet's scanner (16.3.0, and still 18.1.2) throws InvalidOperationException"));
            Assert.That(Read("CampertronLibrary", "function", "Base", "YamlDocument.cs"), Does.Contain("// YamlDotNet's scanner (16.3.0, and still 18.1.2) throws this"));
            string Test = Read("CampertronUnitTests", "function", "Base", "YamlRecursionAdvisoryTests.cs");
            Assert.That(Test, Does.Contain("CVE-2026-142212 (GHSA-r5w3-c3gf-w53h)").And.Contain("\"? &a [*a]\\n: x\\n\"").And.Contain("new System.Version(18, 1, 2)"));
            Assert.That(Context("repository-map.md"), Does.Contain("YamlDotNet 18.1.2 (D31; EF Core Tools removed; 16.3.0 until D208, CVE-2026-142212, record §IG)."));
            Assert.That(Context("business-rules-settings.md"), Does.Contain("**YamlDotNet's scanner** (16.3.0, and still 18.1.2 since D208) throws `InvalidOperationException`"));
            string Advisory = Paragraph("**CVE-2026-142212** [V]");
            Assert.That(Advisory, Does.Contain("reviewed by GitHub on 2026-12-21 at 23:22:11 UTC").And.Contain("first patched in 18.1.2"));
            Assert.That(Paragraph("**The fix** [V]"), Does.Contain("for each of the seven projects, \"has no vulnerable packages given the current sources\""));
            Assert.That(Paragraph("**Campertron and the advisory** [V]"), Does.Contain("On 18.1.2 all 15 cases passed."));
            // the scan is as it was: every vulnerable package fails CI's required job and the release's verify job
            Assert.That(Read(".github", "workflows", "ci.yml"), Does.Contain("dotnet list \"$project\" package --vulnerable --include-transitive --format json"));
            Assert.That(Read(".github", "workflows", "release.yml"), Does.Contain("          if [ \"$total\" -gt 0 ]; then\n            echo \"::error::$total vulnerable package(s) found\"\n            exit 1\n"));
        }

        // ---- where v0.7.1 stands ----

        [Test]
        public void TheCandidatePlanReadinessAndPlan_SayANewCandidateIsOwed()
        {
            Assert.That(CandidatePlan(), Does.Contain("Since §IG candidate #272 exists, was accepted and is superseded by the YamlDotNet fix (D208), so a new candidate is owed (§Candidate #272).")
                .And.Contain("so it is superseded before G6: G2 to G5 are owed again for a new candidate on the fix's merge, each with its own approval, and nothing of #272 is reused for it."));
            // (until §IH G2 was "**next, for a new candidate on D208's merge; not approved**" and G6 "not begun; after the new candidate's
            // acceptance"; from §IH until §II G2 to G5 were done for candidate #274 and G6 next: V071Candidate274Tests; since §II G6 is done:
            // V071CuratedNotesTests)
            Assert.That(Row(CandidatePlan(), "G2"), Does.Contain("Before it for candidate #272 (Release dry run #272 on `57011ca`, after #271 failed without a runner), superseded by D208 (§Candidate #272, record §IG)"));
            Assert.That(Row(CandidatePlan(), "G6"), Does.Contain("| **done**: `.github/release-notes/v0.7.1.md` merged by G6's records pull request"));
            string Readiness = Part(Assessment(), "Candidate #272, its acceptance and the YamlDotNet fix");
            Assert.That(Readiness, Does.Contain("**Classification of candidate #272: accepted, then superseded by the YamlDotNet fix (D208) before G6; a new candidate (G2) is next, with its own approval.**")
                .And.Contain("- **Not authorized:** the new candidate and every later gate, each with its own approval; a rerun."));
            // (the plan's next step was the fix's review and a new candidate until §IH; since §IH candidate #274's records, then G6)
            Assert.That(Plan(), Does.Contain("- **The YamlDotNet fix** (§IG, D208):").And.Contain("- **The new candidate** (§IH, D209):"));
        }

        [Test]
        public void TheNotesDraft_NamesTheFix_InUsersWords_AndClaimsNothing()
        {
            Assert.That(Draft(), Does.Contain("its candidate #272 was accepted and is superseded by the YamlDotNet fix (records §IG, D208)"));
            Match Fragment = Regex.Match(Draft(), "<!-- fragment:start -->\n(.*?)<!-- fragment:end -->", RegexOptions.Singleline);
            Assert.That(Fragment.Success, Is.True);
            string Corrections = Part(Fragment.Groups[1].Value, "Corrections", "### ");
            Assert.That(Corrections, Does.Contain("- Campertron now uses version 18.1.2 of YamlDotNet, the library that reads its YAML files, which corrects a security problem in that library (CVE-2026-142212)."));
            Assert.That(V071ReadinessTests.Claims(Fragment.Groups[1].Value), Is.Empty, "no internal name or unsupported claim");
            // the fragment followed a new candidate's acceptance: until §II none existed; since §II D210's alone
            V071CuratedNotesTests.OnlyItsFragment();
        }

        [Test]
        public void TheCurrentState_AuthorizesTheFixAndItsRecords_AndNoCandidate()
        {
            string State = Current();
            // (what the core said from §IG until §IH, moved unchanged to §IH; since §IH candidate #274's acceptance: V071Candidate274Tests)
            Assert.That(PublicationTests.MovedIH("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's approval of 2026-12-22 UTC, \"yes, open the YamlDotNet upgrade PR\", after the report on CVE-2026-142212;")
                .And.Contain("  Not authorized and not begun: a new candidate (its dispatch), the curated notes' fragment (G6), the pre-tag dry run (G7), the tag, a release, any other dependency or product change,")
                .And.Contain("- Next: the maintainer's review of this pull request's report; then, each with the maintainer's own approval, a new candidate on its merge (G2, one manual dispatch, preferably between 00:00 and 13:30 UTC)"));
            Assert.That(PublicationTests.MovedIH("Roadmap position: `v0.7.1`, its gates"), Does.Contain("**Its gates G1 to G5 were done for candidate #272** (§IG)").And.Contain("Then YamlDotNet 18.1.2 for CVE-2026-142212 superseded it (D208): a new candidate is owed."));
            Assert.That(State, Does.Contain("then superseded by YamlDotNet 18.1.2 (D208), which resolves the dependency scan's failure on CVE-2026-142212 since 2026-12-21;"));
            Assert.That(PublicationTests.MovedIH("Repository: the validation baseline"), Does.Match(@"^- The \.NET validation baseline since §IG: [\d,]+ tests \([\d,]+ unit, 978 GUI, 1,081 web;[^\n]*1,045 release-policy cases and 118 documentation-policy tests"));
            Assert.That(PublicationTests.MovedIH("§Changes on `master` since `v0.7.0`: the merges"), Does.Contain("PR #282's merge and its post-merge CI #651, which passed, are recorded in §IG; PR #283's merge is owed to the next record."));
            Assert.That(PublicationTests.MovedIG("Roadmap position: authorized now, not authorized and what is next"), Does.StartWith("- Authorized now (the maintainer's approval, by the instruction of 2026-12-18 UTC, after the review of the second corrections' report): the readiness corrections' third pull request"));
            Assert.That(Regex.Matches(State, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
        }

        [Test]
        public void ThePublishedState_IsUnchanged_AndNothingOfV071IsPublished()
        {
            Assert.That(Paragraph("**After the runs** [V]"), Does.Contain("the same 20 tags, none `v0.7.1`; no `v0.7.1` release; 18 releases, no draft")
                .And.Contain("SHA-256 `667ff33d0f3cdc7aded9b8e56dd687b34fa6d6d6d49859a3573321d8594d8a99`")
                .And.Contain("`latest`, `0.7` and `0.7.0` at `sha256:83a52c568ad840819a3ac30d4a1f6e89dd0d30b3a32af76481f7fa8299274949`"));
            Assert.That(Paragraph("**Where `v0.7.1` stands** [V]"), Does.Contain("Nothing of `v0.7.1` is tagged, released or published")
                .And.Contain("`v0.7.0` stays the latest release, with YamlDotNet 16.3.0 in its archives and image, immutable"));
            // (v0.7.0 was Latest until §IJ, which moved the section; since §IJ v0.7.1 is: V071PublicationTests)
            Assert.That(PublicationTests.MovedIJ("Latest release: `v0.7.0`"), Does.Contain("- **`v0.7.0`, Latest and immutable:**"));
        }

        [Test]
        public void TheRoutesAndLabels_NameRecordIG_AndTheNextFreeLabels()
        {
            // (the router's lines from §IG until §IH, moved unchanged to §IH; since §IH the next labels are §II and D210: V071Candidate274Tests)
            Assert.That(PublicationTests.MovedIH("The router's maintenance: the next labels"), Does.Contain("validation records §IH, §II and so on").And.Contain("decisions D209,"));
            Assert.That(PublicationTests.MovedIH("The authority map: decisions"), Does.Contain("the index of D1 to D208 and"));
            Assert.That(PublicationTests.MovedIH("The authority map: `v0.7.1`"), Does.Contain("since §IG candidate #272, accepted (D207), and YamlDotNet 18.1.2, which supersedes it (D208); its evidence: records §HU, §HV, §HX to §IG |"));
            Assert.That(Context("README.md"), Does.Contain("since §IG candidate #272, accepted (D207), and YamlDotNet 18.1.2, which supersedes it (D208); since §IH"));
            string Routing = Context("task-routing.md");
            Assert.That(Routing, Does.Contain("§IG (D208: YamlDotNet 18.1.2, CVE-2026-142212, `YamlRecursionAdvisoryTests`) |")
                .And.Contain("§IG (PR #282's completion; the final readiness review, dry run #270, candidates #271 and #272, the maintainer's builds and tests, the acceptance, D207; YamlDotNet 18.1.2 for CVE-2026-142212, which supersedes #272, D208), §IH (PR #283's completion;"), "§IH follows it since §IH");
            string History = Context("history/README.md");
            // (the labels after §IG were §IH and D209 until §IH; since §IH §II and D210)
            Assert.That(History, Does.Contain("A new record takes the next free label: §IW, §IX and so on; D217;").And.Contain("§BA to §IV in `validation/`").And.Contain("| D1 to D216, R1 to R8 |")
                .And.Contain("Two new labels, D207 and D208; no rule, technical debt, open question or business-rule section."));
            Assert.That(Context("maintainer-procedures.md"), Does.Contain("with the next free label, §IW or later"));
            Assert.That(Regex.IsMatch(Read("docs", "ai-context", "history", "validation", "ia_v0.7.1.md"), @"(?m)^### IH\. "), Is.False, "§IH is free");
            Assert.That(PublicationTests.MovedIG("The router's maintenance: the next labels"), Does.Contain("decisions D207,").And.Contain("validation records §IG, §IH and so on"));
        }
    }
}
