using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // D190 and record §GT, read as files of the repository: PR #243's completion (CI #564's failure, CI #565, the merge and its
    // post-merge CI #566 at attempt 1) and TD-88 resolved; candidate #242's identity, automated validation and acceptance; the
    // maintainer's personal tests as obtained, never more (PT01 passed, PT03 reported and not itemized, PT02 and PT04 to PT06 not
    // run); the personal-test gate closed with its limits; the Unraid OCI-loading and firewall findings and the cleanup; the curated
    // fragment of v0.6.1 (ER-25's fourth recorded exception), what it says and what it never claims; the readiness, the plans and
    // the current state, which authorize no pre-tag dry run, tag or publication; the routes and labels; and the core's headroom.
    // Read-only; nothing is run, fetched or written.
    public class V061CandidateAcceptanceTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Record() => PublicationTests.RecordGT();
        private static string Fragment() => Read(".github", "release-notes", "v0.6.1.md");
        private static string Readiness() => Read("docs", "ai-context", "v0.6.1-readiness.md");
        private static string CandidatePlan() => Read("docs", "ai-context", "v0.6.1-candidate-testing.md");
        private static string Plan() => Read("docs", "ai-context", "v0.6.1-plan.md");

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

        // a bold-led bullet of §GT's personal tests, by its label
        private static string Bullet(string Text, string Label)
        {
            Match Found = Regex.Match(Text, @"(?m)^- \*\*" + Regex.Escape(Label) + @"[^\n]*(?:\n  [^\n]*)*");
            Assert.That(Found.Success, Is.True, Label);
            return Found.Value;
        }

        // what no current document, record or the fragment may claim after D190, each by a rule a sentence says it is seen by
        internal static readonly (string What, string Pattern)[] FalseClaims =
        {
            ("TD-88 is open", @"\bTD-88 (is|stays|remains) (still )?open\b|^\| TD-88 \|[^\n]*\| open \|"),
            ("a test not performed passed", @"\*\*PT0[2456], (passed|reported passed)|\bPT0[2456] (passed|was passed|is passed)\b|\bPT0[2456] \(on [^)]*\) (passed|was reported passed)\b"),
            ("every personal test ran", @"\ball (the )?(six |five )?personal tests (passed|ran|are (complete|done))\b|\bevery personal test (passed|ran)\b|\bpersonal testing (is|was) complete\b|\bthe personal tests (are|were) complete\b"),
            ("more personal testing is required", @"(?<!\bno )\bmore personal testing (is|are) (still )?(required|needed)\b|\bpersonal tests? (is|are) still (required|needed|owed)\b|\bthe personal-test gate (is|stays|remains) open\b"),
            ("v0.6.1 is published", @"(?<!\b(after|until|once|when|before|unless|if|nothing of|none of) `?)\b`?v?0\.6\.1`? (is|was|has been) (now )?(published|released)\b|`v0\.6\.1`, Latest\b|\bTag `v0\.6\.1`:"),
            ("a pre-tag dry run, a tag or a publication is authorized", @"\b(the )?pre-tag dry run (is|was|has been) (now )?(authorized|approved|dispatched|run)\b|(?<!\bno\b[^.\n]{0,24})\b(the )?(tag|publication) (is|was|has been) (now )?(authorized|approved)\b"),
            ("Phases D and E are complete", @"\bPhases D and E (passed|succeeded|are (complete|done)|were completed)\b|\b(complete|completed) Phases? D (and|or) E\b|\bPhase D\b[^.\n]*\bpassed\b"),
            ("This computer works in a container", @"\bThis computer\*?\*? (works|is available|is offered) in a container\b"),
            ("Beam discovers or remembers receivers", @"\bCampertron (now )?(searches|scans|discovers)\b(?! nothing)|\b(remembers|saves|keeps) (the |your )?(past |last |previous )?(destinations|receivers|addresses)\b"),
        };

        internal static List<string> Claims(string Text) =>
            FalseClaims.Where(C => Regex.IsMatch(Text, C.Pattern, Loose)).Select(C => C.What).ToList();

        private static IEnumerable<(string Name, string Text)> State() => new[]
        {
            ("current-state.md", Current()), ("technical-debt.md", Read("docs", "ai-context", "technical-debt.md")), ("v0.6.1-plan.md", Plan()),
            ("v0.6.1-readiness.md", Part(Readiness(), "Candidate #242 and the release state")), ("v0.6.1-candidate-testing.md", Part(CandidatePlan(), "Candidate #242")),
            ("§GT", Record()), ("the fragment", Fragment()),
        };

        // ---- PR #243 and TD-88 ----

        [Test]
        public void RecordGT_HoldsPr243sCompletion_Ci564sFailure_Ci565_TheMerge_AndItsPostMergeCi566AtAttempt1()
        {
            string A = Regex.Match(Record(), @"\*\*A\. PR #243's completion\*\*.*?(?=\n\*\*B\. )", RegexOptions.Singleline).Value;
            Assert.That(A, Is.Not.Empty);
            // the record starts from PR #243's merge, read before any edit
            Assert.That(Record(), Does.Contain("**The starting state** [V] (read before any edit): `master` and `origin/master` at `8b251f586d2d4825551d40274b2a8af5b54c5899` (tree `f3e2b0bb815b1429181fe08dce9d4b57b0db597b`), the merge of PR #243;"));
            foreach (string Identity in new[] { "`tests/td88-windows-beam-peer-reset`", "c855c028e96e0019a19f168ed113722c5e1b3378", "d5cf253db02aa23e7b28a7d6e85dccdca69d722d",
                "28afda2dca602f035ea451068971c803cb6f4cc8", "403966f00fa0a982bbcef64d822335ed3cff765f", "8b251f586d2d4825551d40274b2a8af5b54c5899", "f3e2b0bb815b1429181fe08dce9d4b57b0db597b" })
            {
                Assert.That(A, Does.Contain(Identity), Identity);
            }
            // CI #564: the test's Windows assumption, its failure, not rerun, corrected by 28afda2
            Assert.That(A, Does.Contain("CI #564 (48682657359, `pull_request`, on `d5cf253`, attempt 1) failed its Windows job in the new regression test")
                .And.Contain("the test assumed that Windows' half close after an abortive reset meets that reset (`EndSending` true), and Windows answered false. It was not rerun.")
                .And.Contain("The commit `28afda2` made the test assert what holds on every platform"));
            Assert.That(A, Does.Contain("CI #565 (48685459224, `pull_request`, on `28afda2`, attempt 1").And.Contain("passed in both jobs"));
            Assert.That(A, Does.Contain("PR #243 was merged on 2026-12-11 at 01:05:14 UTC as `8b251f586d2d4825551d40274b2a8af5b54c5899`"));
            Assert.That(A, Does.Contain("Its post-merge CI #566 (48687213164, `push`, on `8b251f5`, attempt 1").And.Contain("passed in both jobs: the required job (149652989206)")
                .And.Contain("the Windows job (149652988673): \"Total 1946: passed 1883, failed 0, not executed 0\"")
                .And.Contain("the original test `BeamListenerPolicyTests.ABrokenOrPartialMessage_CountsAsAConnection_NeverAsAFailedProof_AndHoldsOnlyItsOwnSlot` passed")
                .And.Contain("`BeamPeersEndTests` 21 of 21"));
            Assert.That(A, Does.Contain("No Windows exclusion was added, nothing was rerun, and no product, library, web, console, GUI, Dockerfile, workflow or release-policy file changed.")
                .And.Contain("The branch was deleted locally and remotely after the merge"));
            Assert.That(V061WindowsHarnessTests.FalseClaims.Where(C => C.What != "TD-88 is resolved" && Regex.IsMatch(A, C.Pattern, Loose)).Select(C => C.What), Is.Empty);
        }

        [Test]
        public void TechnicalDebt88_IsResolved_ByPr243sPostMergeCi566_AndItsRecordIsHistory_WithCi563sFailureKept()
        {
            string Debt = Read("docs", "ai-context", "technical-debt.md");
            string[] Row = Rows(Debt, "TD-88").Single();
            Assert.That(Row[2], Does.StartWith("resolved (§GT, 2026-12-11; tests only): PR #243 merged as `8b251f5`")
                .And.Contain("its post-merge CI #566 passed in both jobs at attempt 1").And.Contain("CI #563 stays a failure, never rerun").And.Contain("no product, library, workflow or release-policy file changed"));
            Assert.That(Row[3], Is.EqualTo("resolved"));
            Assert.That(Row[5], Is.EqualTo("no"), "it blocks nothing");
            Assert.That(Row[8], Is.EqualTo("[TD-88](history/technical-debt.md#td-88)"), "its record is history");
            Assert.That(Part(Debt, "Found by PR #242's post-merge CI #563 (2026-12-10, §GS)").Trim(), Is.EqualTo("Resolved or closed items of this section: TD-88 (`history/technical-debt.md`)."));
            Assert.That(Debt, Does.Not.Contain("### TD-88"));
            string History = Read("docs", "ai-context", "history", "technical-debt.md");
            Match Record_ = Regex.Match(History, @"\n### TD-88\n(.*?)(?=\n## |\n### |$)", RegexOptions.Singleline);
            Assert.That(Record_.Success, Is.True, "TD-88's record is history");
            Assert.That(Record_.Groups[1].Value, Does.Contain("CI #563 (run 48633331761, `push`, on PR #242's merge `403966f`, attempt 1)").And.Contain("CI #563 was not rerun")
                .And.Contain("**Disposition:** resolved (§GT, 2026-12-11; the record above moved unchanged").And.Contain("Its post-merge CI #566 (48687213164, `push`, on `8b251f5`, attempt 1) passed in both jobs")
                .And.Contain("CB02 is met on `8b251f5`. CI #563 stays a failure, never rerun; no Windows exclusion was added"));
            string B = Regex.Match(Record(), @"\*\*B\. TD-88 resolved\*\*[^\n]*").Value;
            Assert.That(B, Does.Contain("CI #563 on `403966f` failed its Windows job and was never rerun, so `403966f` never met CB02").And.Contain("No product defect was proven."));
            Assert.That(Regex.IsMatch(B + Record_.Value, V061WindowsHarnessTests.FalseClaims.Single(C => C.What == "CI #563 passed").Pattern, Loose), Is.False, "CI #563 never passed");
        }

        // ---- candidate #242, its acceptance and the personal tests ----

        [Test]
        public void RecordGT_HoldsCandidate242sIdentity_ItsAutomatedValidation_AndTheAcceptance_WhichIsNoPersonalTest()
        {
            string Record_ = Record();
            string C = Regex.Match(Record_, @"\*\*C\. Candidate #242\*\*.*?(?=\n\*\*D\. )", RegexOptions.Singleline).Value;
            foreach (string Identity in new[] { "run 48693851059, `workflow_dispatch`, attempt 1", "`8b251f586d2d4825551d40274b2a8af5b54c5899` (tree `f3e2b0bb815b1429181fe08dce9d4b57b0db597b`)",
                "`0.0.0-dryrun.242+8b251f586d2d4825551d40274b2a8af5b54c5899`", "28 succeeded, and the two publication jobs", "288,278,016 bytes, SHA-256 `a553b63d5a0f9106b442f184842a04ed434aed752df0b2ff87799c1cc82a092a`",
                "its index `sha256:68e18931c40269b1936a94a7dedc477b5315e6503eaf9ae200fb633bc3b2d31e`", "linux/amd64 `sha256:f8a84d19247d7f8e8d0157214264c5bad80c33b30d825e30e66b7bdfca0fcc62`",
                "linux/arm64 `sha256:3587d6315d70582f140d9210b34fba9d9b0b370b0f462cfe2e3151d5dc07fee1`", "each of `../../v0.6.1-candidate-testing.md` CB01 to CB12", "Nothing of it was a person's test." })
            {
                Assert.That(C, Does.Contain(Identity), Identity);
            }
            // the negative controls, each one row of §GT's table, each detected and restored
            for (int N = 1; N <= 42; N++)
            {
                Assert.That(Regex.IsMatch(Record_, $@"(?m)^\| CA{N:00} \| [^\n]*\| detected[^\n]*; restored \|$"), Is.True, $"CA{N:00}");
            }
            Assert.That(Record_, Does.Contain("All forty-two were detected"));
            Assert.That(Record_, Does.Contain("**D. The acceptance** [V]: on 2026-12-11 the maintainer accepted candidate #242").And.Contain("The acceptance did not itself constitute a personal-test pass"));
            Assert.That(Record_, Does.Contain("\"Candidate #242 accepted. Personal-testing evidence accepted as sufficient for v0.6.1 release progression. No product defect found. Unperformed personal tests remain explicitly documented as unperformed. No additional personal testing is required before the next release gate.\""));
            Assert.That(Record_, Does.Contain("\"Shaun explicitly approved closing Candidate #242's personal-testing gate with the evidence actually obtained.\""));
            // the core keeps no full artifact hash
            Assert.That(Current(), Does.Not.Contain("68e18931c40269b1936a94a7dedc477b5315e6503eaf9ae200fb633bc3b2d31e").And.Not.Contain("a553b63d5a0f9106b442f184842a04ed434aed752df0b2ff87799c1cc82a092a"));
            string Decision = Regex.Match(Read("docs", "ai-context", "history", "decision-log-d181.md"), @"\n### D190\n(.*?)(?=\n### |$)", RegexOptions.Singleline).Groups[1].Value;
            Assert.That(Decision, Does.Contain("The acceptance did not itself constitute a personal-test pass.").And.Contain("ER-25's fourth recorded exception (after D165's, D179's and D186's), the rule unchanged for later versions"));
            Assert.That(Rows(Read("docs", "ai-context", "decisions.md"), "D190").Single()[1], Does.Contain("no pre-tag dry run, tag or publication authorized; §GT"));
        }

        [Test]
        public void ThePersonalTests_AreRecordedAsObtained_PT01Passed_PT03ReportedAndNotItemized_TheRestNotRun()
        {
            string E = Regex.Match(Record(), @"\*\*E\. The personal tests, as obtained\*\*.*?(?=\n\*\*F\. )", RegexOptions.Singleline).Value;
            Assert.That(Bullet(E, "PT01, passed:"), Does.Contain("the maintainer answered \"pass\"").And.Contain("Its desktop-app half was not run"));
            Assert.That(Bullet(E, "PT02, not run:"), Does.Contain("the maintainer's choice"));
            string Pt03 = Bullet(E, "PT03, reported passed by the maintainer, not itemized:");
            Assert.That(Pt03, Does.Contain("The report was not itemized, and no individual observation of it is recorded.").And.Contain("the log neither confirms nor contradicts the report"));
            Assert.That(Regex.IsMatch(Pt03, @"\b(paired|arrived|was delivered|was shown first|confirmed the import|the code matched)\b", Loose), Is.False, "no observation is invented for PT03");
            Assert.That(Bullet(E, "PT04, not run:"), Does.Contain("no send was made"));
            Assert.That(Bullet(E, "PT05, not run:"), Is.Not.Empty);
            Assert.That(Bullet(E, "PT06, not run:"), Does.Contain("the maintainer's choice"));
            Assert.That(E, Does.Contain("The Unraid report is not a validation of the Unraid milestone's Phases D and E").And.Contain("No product defect was reported."));
            // the mapping onto the plan's five
            Assert.That(E, Does.Contain("the package's PT01 is the plan's PT01, its PT03 the plan's PT02, its PT04 the plan's PT03, its PT05 the plan's PT04 and its PT06 the plan's PT05"));
            string[] States = Rows(Part(CandidatePlan(), "The personal tests"), @"PT0\d").Select(R => R[0] + ": " + R[^1]).ToArray();
            Assert.That(States, Has.Length.EqualTo(5));
            Assert.That(States[0], Does.StartWith("PT01: **passed** in the container's web UI"));
            Assert.That(States[1], Does.StartWith("PT02: **reported passed by the maintainer, not itemized** (the package's PT03"));
            Assert.That(States.Skip(2), Is.All.Contains(": **not run** (the package's PT0"));
            // (since §HB `v0.6.1` is published, true where the current documents say it: V061PublicationTests)
            foreach ((string Name, string Text) in State())
            {
                // (since §HF the Unraid milestone's gates are done: what they made true is not checked here, UnraidMilestoneCompleteTests)
                Assert.That(UnraidMilestoneCompleteTests.StillFalse(Name, Claims(Text).Where(W => W != "v0.6.1 is published")), Is.Empty, Name);
            }
        }

        [Test]
        public void TheGate_IsClosedWithItsLimits_NoMoreTestingIsRequired_AndTheFindingsAndCleanupAreRecorded()
        {
            string Record_ = Record();
            string F = Regex.Match(Record_, @"\*\*F\. The gate's decision\*\*[^\n]*").Value;
            Assert.That(F, Does.Contain("the evidence obtained is sufficient for `v0.6.1`'s progression, and no more personal testing is required before the next gate")
                .And.Contain("stay recorded as not performed, evidence limits").And.Contain("The personal-test gate (G4) is closed; it authorizes no tag or publication."));
            string G = Regex.Match(Record_, @"\*\*G\. Unraid's loading of the OCI archive\*\*.*?(?=\n\*\*H\. )", RegexOptions.Singleline).Value;
            Assert.That(G, Does.Contain("an environment finding, not a product defect").And.Contain("\"does not contain a manifest.json\"")
                .And.Contain("the archive's own linux/amd64 manifest").And.Contain("`sha256:2d94ab8f0f0fec1c3580f30035a5ed1110dc8ad5caee63c15e234d2d15311b09`")
                .And.Contain("The published image and the candidate's artifacts were not changed.").And.Contain("the template's later validation (G13); not a release blocker"));
            string H = Regex.Match(Record_, @"\*\*H\. The Linux computer's firewall\*\*[^\n]*").Value;
            Assert.That(H, Does.Contain("No firewall rule was changed.").And.Contain("the file's SHA-256 on the server equalled the artifact's").And.Contain("an environment finding"));
            string I = Regex.Match(Record_, @"\*\*I\. The cleanup\*\*.*?(?=\n\*\*J\. )", RegexOptions.Singleline).Value;
            Assert.That(I, Does.Contain("the container was stopped and removed, the image removed, the test folder and the copied archive deleted").And.Contain("by digest: equal")
                .And.Contain("removed without being opened").And.Contain("Both repositories clean."));
            string J = Regex.Match(Record_, @"\*\*J\. The evidence's limits\*\*[^\n]*").Value;
            foreach (string Limit in new[] { "PT02, PT04, PT05 and PT06 and PT01's desktop half were not performed", "PT03 is a report, not itemized", "Phases D and E have no result with it",
                "`campertron-unraid` has no Beam port", "no Community Applications submission occurred", "the feed's handling of the template's fields is unconfirmed", "`v0.6.1` is not published" })
            {
                Assert.That(J, Does.Contain(Limit), Limit);
            }
            Assert.That(Part(CandidatePlan(), "Candidate #242"), Does.Contain("**The gate is closed with these limits** (D190)").And.Contain("no more personal testing is required"));
            string[] G4 = Rows(Part(CandidatePlan(), "The gates, in order"), "G4").Single();
            // until §GU the cell began "**closed with its limits** (D190)"; since D191 the gate is the maintainer's again for a new
            // candidate, candidate #242's kept beside it (V061ConsoleScreenTests); since §GX candidate #245's (V061Candidate245Tests)
            // (until §HA "**the maintainer's** for candidate #245, run independently, none reported (§Candidate #245)"; since §HA passed, D193)
            Assert.That(G4[2], Does.StartWith("**passed for candidate #245**, as the maintainer reported it (\"passed\", 2026-12-12; D193, record §HA), run independently, not itemized; for candidate #242 closed with its limits (D190)"));
            // nothing a session must not keep: no pairing or setup code, no address but loopback's and the wildcard, no host name
            Assert.That(Regex.IsMatch(Record_, "[A-Z2-9]{4}-[A-Z2-9]{4}-[A-Z2-9]{4}"), Is.False, "no code");
            Assert.That(Regex.Matches(Record_, @"(?<![\d.])(\d{1,3}\.){3}\d{1,3}(?![\d.])").Select(M => M.Value).Distinct(), Is.SubsetOf(new[] { "127.0.0.1", "0.0.0.0" }), "no private address");
            Assert.That(Regex.IsMatch(Record_, @"\bTower\b|@(outlook|gmail)\.", Loose), Is.False, "no host name or email address");
        }

        // ---- the curated fragment ----

        [Test]
        public void TheFragment_Exists_InTheCuratedFormat_AsEr25sFourthRecordedException()
        {
            string Path_ = DocumentationTests.Repo(".github", "release-notes", "v0.6.1.md");
            Assert.That(File.Exists(Path_), Is.True);
            byte[] Bytes = File.ReadAllBytes(Path_);
            Assert.That(Bytes.Take(3), Is.Not.EqualTo(new byte[] { 0xEF, 0xBB, 0xBF }), "no byte-order mark");
            string Text = System.Text.Encoding.UTF8.GetString(Bytes);
            Assert.That(Text, Does.StartWith("## What's new in 0.6.1\n").And.EndWith(".\n").And.Not.EndWith("\n\n").And.Not.Contain("\r"));
            // only curated sections: no generated one, no status line, no archive name of this version
            List<string> Sections = Regex.Matches(Text, @"(?m)^## (.+)$").Select(M => M.Groups[1].Value).ToList();
            Assert.That(Sections, Is.EqualTo(new[] { "What's new in 0.6.1", "How this version was checked", "Known limitations", "Questions and problems" }));
            Assert.That(Regex.IsMatch(Text, @"(?m)^#{1,3} (Downloads|Compatibility|Docker|Verify your download)\b"), Is.False);
            Assert.That(Text, Does.Not.Contain("campertron-console-0.6.1").And.Not.Contain("campertron-gui-0.6.1").And.Not.Contain("Pre-release version").And.Not.Contain("SHA256SUMS"));
            Assert.That(Read("docs", "ai-context", "engineering-rules.md"), Does.Contain("- A fourth recorded exception (D190, §GT): `v0.6.1`'s fragment was merged by the records pull request that recorded candidate #242's acceptance"));
            Assert.That(Read("CLAUDE.md"), Does.Contain("`v0.6.0`'s by D186's; `v0.6.1`'s by D190's; `v0.7.0`'s by D201's; `v0.7.1`'s by D210's; `v0.7.2`'s by D216's); never edit a published body"));
            // §GT names the fragment's bytes as D190 merged it; since §GV (D192) the fragment says more, and §GV names its bytes
            // (V061WordingTests)
            Assert.That(Record(), Does.Contain("`.github/release-notes/v0.6.1.md`, 7,441 bytes, SHA-256 `213fd603ae36ce9b25accf34e0b342feb3cea4aed4d4415ba699bfc68704b54d`"), "§GT names the fragment's bytes");
            Assert.That(Bytes.Length, Is.Not.EqualTo(7_441), "since §GV the fragment is not §GT's");
        }

        [Test]
        public void TheFragment_SaysWhatAContainersUserNeeds_AboutBothPorts_AndTheSendStep()
        {
            string Notes = Fragment();
            foreach (string Point in new[] {
                "**To receive by Beam, publish TCP port 8791.** Inside the container a receiver always listens on TCP port 8791",
                "The `docker run` example under \"Docker\" below publishes only the web UI's port 8790: add `--publish 8791:8791` beside its `--publish 8790:8790`.",
                "**The sender types the address of the computer that runs the container and the host port you published.**",
                "**If you mapped another host port,** for example `--publish 9000:8791`, enter that port, here 9000, on the Receive page. Campertron can't see the mapping.",
                "**The web UI can fill in the address:**", "**An address inside Docker is no longer offered to the sender.**",
                "**Send settings by Beam now asks \"Where is the receiving Campertron?\"** before any address, with two choices: **This computer** and **Another computer**.",
                "**Another computer:** open **Receive settings by Beam** on the receiving Campertron, then type the address and the port it shows",
                "**This computer:** a separate Campertron program on the same computer that is already receiving",
                "**This computer is unavailable in a container,** and the step says why: inside a container this computer's own address reaches only that container, not the computer it runs on or another container.",
                "Campertron doesn't search your network for receivers and keeps no list of past destinations.",
                "**Receiving outside a container is unchanged.**",
                "**Beam's protections are unchanged:** a one-use pairing code, one transfer for each receiver, a receiver that stops by itself after 10 minutes, and settings that arrive are shown first and change nothing until you confirm them.",
                "Publish the web UI's port and the Beam port only on a network you trust. **Never forward either port from your router.**",
                "**Campertron is not yet listed in Unraid Community Applications.** Until it is available there, you can install the container manually using the [Docker guide]" })
            {
                Assert.That(Notes, Does.Contain(Point), Point);
            }
            // the generated Docker section publishes 8790 only; the fragment never says otherwise
            string[] Generated = Read(".github", "release-policy", "release-policy.sh").Split('\n').Where(L => L.Contains("--publish 879", StringComparison.Ordinal)).ToArray();
            Assert.That(Generated, Has.Length.EqualTo(2), "the generated Docker section's two examples");
            Assert.That(Generated, Is.All.Contains("--publish 8790:8790").And.All.Not.Contains("8791"), "the generated examples publish the web UI's port only");
            Assert.That(Regex.IsMatch(Notes, @"\b8791\b[^.\n]*\b(is published|publishes itself|needs no publish)", Loose), Is.False);
        }

        // the one sentence of the fragment on the tests by hand, said as it was obtained and no more
        internal const string HandTests = "- By hand, one person checked the new Send step in a container's web UI and received settings by Beam from another computer into a test container on an Unraid server. Sending from a container to another computer, a host port other than 8791 and Beam between two computers without containers were not tried by hand.\n";

        [Test]
        public void TheFragment_ClaimsNoPublication_NoListing_NoTemplateChange_NoInternalName_AndOnlyTheTestsByHandThatHappened()
        {
            string Notes = Fragment();
            Assert.That(Regex.Matches(Notes, Regex.Escape(HandTests)).Count, Is.EqualTo(1), "the one sentence on the tests by hand");
            string Rest = Notes.Replace(HandTests, string.Empty, StringComparison.Ordinal);
            Assert.That(V061ReadinessTests.NotesClaims(Rest), Is.Empty, "no claim the draft's rules refuse, outside that sentence");
            Assert.That(V061ReadinessTests.NotesClaims(HandTests).Where(W => W != "a person tested it"), Is.Empty, "that sentence claims no Unraid validation, listing or later work");
            Assert.That(Claims(Notes), Is.Empty);
            Assert.That(Regex.IsMatch(Notes, @"\b(Phase [A-G]|gate|candidate|Copilot|maintainer)\b", Loose), Is.False, "no release step, gate or person's role");
            Assert.That(Notes, Does.Contain("The automated tests met recreation.gov, email and ntfy only as local stand-ins."));
        }

        // ---- the readiness, the plans and the current state ----

        [Test]
        public void TheReadinessAndThePlans_ClassifyTheCandidatesCommitOnce_ForTheSeparatelyApprovedPreTagDryRun()
        {
            string Assessment = Readiness();
            string Section = Part(Assessment, "Candidate #242 and the release state");
            Assert.That(Regex.Matches(Section, @"\*\*Classification of `([0-9a-f]{7})`: ([^*]+)\.\*\*").Select(M => M.Groups[1].Value + ": " + M.Groups[2].Value),
                Is.EqualTo(new[] { "8b251f5: ready for the separately approved pre-tag dry run" }));
            Assert.That(Assessment.IndexOf("## Candidate #242 and the release state", StringComparison.Ordinal), Is.LessThan(Assessment.IndexOf("## PR #242's post-merge CI and TD-88", StringComparison.Ordinal)), "read first");
            Assert.That(Assessment, Does.Contain("**Superseded in part a third time** (2026-12-11, D190, record §GT)"));
            Assert.That(Section, Does.Contain("The acceptance did not itself constitute a personal-test pass.").And.Contain("None is authorized by this assessment or by D190."));
            List<string[]> Gates = Rows(Part(CandidatePlan(), "The gates, in order"), @"G\d{1,2}");
            Assert.That(Gates.Select(G => G[0]), Is.EqualTo(Enumerable.Range(1, 15).Select(N => "G" + N)));
            // until §GU candidate #242's G2 to G6 done and G7 next; since D191 G2 to G5 start again for a new candidate, candidate
            // #242's states kept beside them, and G7 waits for that candidate (V061ConsoleScreenTests)
            Assert.That(Gates[1][2], Does.EndWith("for candidate #242 done: Release dry run #242 on `8b251f5`"), "G2");
            Assert.That(Gates[2][2], Does.EndWith("for candidate #242 passed (record §GT)"), "G3");
            Assert.That(Gates[4][2], Does.Contain("candidate #242 accepted (D190, record §GT)"), "G5");
            Assert.That(Gates[5][2], Does.StartWith("**written**: `.github/release-notes/v0.6.1.md`"), "G6");
            Assert.That(Gates[6][2], Does.StartWith("**passed**: Release dry run #246 (48970229747) on `72b4f3d`"), "G7, the pre-tag dry run (until §HA not approved; since §HA authorized, D193, and not run); since §HB passed");
            Assert.That(Gates[7][2], Does.StartWith("**done**: approved by the maintainer's instruction of 2026-12-12;"), "G8, the tag (until §HB not approved; since §HB done)");
            UnraidMilestoneCompleteTests.G11ToG15Done(Gates.Skip(10).Select(G => G[2]), "G11 to G15 (until §HD G10 to G15; since §HD G10's site part approved); since §HF each done");
            Assert.That(Rows(Part(CandidatePlan(), "Automated candidate validation"), @"CB\d\d").Select(R => R[2]), Is.All.StartWith("**passed**"));
            string Stands = Part(Plan(), "Where it stands");
            Assert.That(Stands, Does.Contain("- **TD-88 is resolved** (2026-12-11, §GT; inside step 4)").And.Contain("- **Candidate #242 is accepted and its personal-test gate closed with its limits** (2026-12-11, D190, §GT; inside step 4)")
                .And.Contain("until §GU the pre-tag dry run after candidate #242's records (§GT)."), "the next step as §GT left it, until §GU");
            Assert.That(Read("docs", "ai-context", "v0.6.1-release-notes-draft.md"), Does.Contain("**Since D190 (record §GT) the fragment exists:**"));
            foreach (string Text in new[] { Section, Part(CandidatePlan(), "Candidate #242"), Stands })
            {
                Assert.That(Regex.Matches(V061ReadinessTests.WithoutG8(Text), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
                Assert.That(UnraidMilestoneCompleteTests.StillFalse(V061RevalidationTests.FalseClaims.Where(C => Regex.IsMatch(Text, C.Pattern, Loose)).Select(C => C.What)), Is.Empty, "since §HF what the Unraid milestone made true is not checked here");
            }
        }

        [Test]
        public void TheCurrentState_SaysCandidate242IsAccepted_AuthorizesTheRecordsAlone_AndNextTheSeparatelyApprovedPreTagDryRun()
        {
            string Now = Current();
            string Position = Part(Now, "Roadmap position");
            // the lines as the current state said them from §GT until D191, moved unchanged to §GU (the state since: V061ConsoleScreenTests)
            Assert.That(PublicationTests.MovedGU("Roadmap position: candidate #242 accepted"), Does.StartWith("  **Candidate #242 is accepted and its personal-test gate closed with its limits** (D190, §GT; `v0.6.1-readiness.md`): Release dry run #242 on `8b251f5` passed its automated validation;")
                .And.Contain("of the maintainer's package PT01 passed, PT03 (on Unraid) was reported passed without detail, and PT02 and PT04 to PT06 were not run; no more personal testing is required, and no product defect is known."));
            string[] Lines = PublicationTests.MovedGU("Roadmap position: authorized now").Split('\n');
            string Authorized = Lines.Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal));
            Assert.That(Authorized, Does.StartWith("- Authorized now (Microsoft 365 Copilot's and the maintainer's instruction of 2026-12-11 UTC, D190): this records pull request alone (record §GT,").And.EndWith("; then stop before the pre-tag dry run."));
            Assert.That(Regex.IsMatch(Authorized.Replace("then stop before the pre-tag dry run.", string.Empty, StringComparison.Ordinal), @"\b(pre-tag|tag|publication|publish\w*|GHCR|dispatch\w*|deploy\w*|rerun)\b", Loose), Is.False, "the authorized line names the records only");
            // the closed list as §GT wrote it and as it is since §GU (both keep each item)
            foreach (string NotAuthorized in new[] { Lines.Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal)), PublicationTests.MovedHA("Roadmap position: authorized now").Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal)) })
            {
                foreach (string Closed in new[] { "a manual dispatch", "the pre-tag dry run", "a rerun", "another candidate", "a tag", "a release", "a publication", "a GHCR tag's move", "a site change or deployment",
                    "a change of `campertron-unraid`", "of the Unraid server, of the portal or of the GitHub App", "a submission", "more personal testing", "`v0.7.0` or later work", "an announcement" })
                {
                    Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
                }
            }
            Assert.That(PublicationTests.MovedGU("Roadmap position: next"), Does.StartWith("- Next: this pull request's post-merge CI and Microsoft 365 Copilot's review of its report; then the maintainer's separate approval of the pre-tag dry run on `master`'s commit then, the one next step (`v0.6.1-candidate-testing.md` §The gates, in order: G7, then G8 to G15); each is its own approval."));
            string Blockers = PublicationTests.MovedGU("Release blockers: `v0.6.1`");
            Assert.That(Blockers.Split('\n').Count(L => L.Contains("TD-88 is resolved", StringComparison.Ordinal)), Is.EqualTo(1), "TD-88's resolution said once, as the release blocker it was");
            Assert.That(Blockers, Is.EqualTo("- `v0.6.1`: no release blocker is open (§GT). TD-88 is resolved, and candidate #242 is accepted (D190) in place of the superseded #240 (D189, §GQ); its pre-tag dry run, tag and publication each still need their own approval. Former text: §GQ, §GS, then §GT."));
            Assert.That(PublicationTests.ChangesSinceV060UntilHB(), Does.Contain("- **TD-88's correction: a Windows test helper's race** (no new decision; tests and documents, PR #242's completion): PR #243 (`28afda2`, merged as `8b251f5`); §GS.")
                .And.Contain("- **`v0.6.1`'s candidate #242 accepted, its personal-test gate closed and its curated notes** (D190; TD-88 resolved, PR #243's completion; documents, tests and `.github/release-notes/v0.6.1.md`): PR #244 (`7b6fba6`, merged as `d04cddc`); §GT."));
            Assert.That(PublicationTests.MovedGU("§Changes on `master` since `v0.6.0`: the line of PR #244"), Is.EqualTo("- **`v0.6.1`'s candidate #242 accepted, its personal-test gate closed and its curated notes** (D190; TD-88 resolved, PR #243's completion; documents, tests and `.github/release-notes/v0.6.1.md`): PR #244; §GT."));
            Assert.That(PublicationTests.MovedGU("§Changes on `master` since `v0.6.0`: the merges line"), Does.Contain("PR #242's in §GS; PR #243's in §GT; PR #244's is owed to the next record."));
            // (since §GW the Unraid risk says it shorter and points to §GW, which keeps the sentence)
            Assert.That(PublicationTests.MovedGW("Open risks: the Unraid milestone and container Beam"), Does.Contain("By hand (§GT): the Send step in a container's web UI passed; candidate #242 in a temporary container on Unraid was reported to receive from another computer, without detail;"));
            // (from §GW until §HA, moved unchanged to §HA; since §HA candidate #245's tests beside it)
            Assert.That(PublicationTests.MovedHA("Open risks: the Unraid milestone and container Beam"), Does.Contain("by hand only the Send step in a container's web UI and a receive on Unraid reported without detail (§GT)"));
            // (from §HA until §HM, moved unchanged to §HM; since §HM the line says what §HF reports)
            Assert.That(PublicationTests.MovedHM("Open risks: the Unraid milestone and container Beam"), Does.Contain("by hand the Send step in a container's web UI and, reported without detail, a receive on Unraid (§GT) and candidate #245's tests (§HA);"));
            Assert.That(Part(Now, "Open risks"), Does.Contain("on Unraid only what §HF reports, from one Unraid 7.4.1 server and the maintainer's own tests;"));
            // (until §HB, which moved the section at `v0.6.1`'s publication; V061PublicationTests reads it since)
            Assert.That(PublicationTests.StateUntilHB(), Does.Contain("- **`v0.6.0`, Latest and immutable:**"));
            Assert.That(Regex.Matches(V061ReadinessTests.WithoutG8(Position), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty);
            Assert.That(Regex.Matches(string.Join("\n", Lines), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "as §GT wrote it");
            foreach ((string Name, string Text) in State())
            {
                // (since §HF the Unraid milestone's gates are done: what they made true is not checked here, UnraidMilestoneCompleteTests)
                Assert.That(UnraidMilestoneCompleteTests.StillFalse(Name, V061RevalidationTests.FalseClaims.Where(C => Regex.IsMatch(Text, C.Pattern, Loose)).Select(C => C.What)), Is.Empty, Name);
            }
        }

        // ---- the routes, the labels and the core ----

        [Test]
        public void TheRoutesAndLabels_NameRecordGT_D190_AndTheNextFreeLabels()
        {
            string Router = DocumentationTests.Router();
            // (the authority row as §GT wrote it, moved unchanged to §GU; since §GU the range ends there and the labels follow it;
            // §GU's rows moved unchanged to §GV, and since §GV the range ends there: V061WordingTests)
            Assert.That(PublicationTests.MovedGU("The router's authority map: `v0.6.1`"), Does.Contain("its evidence: records §GM to §GT |"));
            Assert.That(PublicationTests.MovedGV("The router's authority map: `v0.6.1`"), Does.Contain("its evidence: records §GM to §GU |"));
            Assert.That(PublicationTests.MovedGV("The router's maintenance: the next labels"), Does.Contain("New records take the next free label: decisions D192, technical debt TD-89, open questions #68, validation records §GV, §GW and so on"));
            Assert.That(PublicationTests.MovedGV("The router's authority map: decisions"), Does.Contain("`decisions.md` (the index of D1 to D191 and R1 to R8;"));
            Assert.That(PublicationTests.MovedGX("The router's authority map: `v0.6.1`"), Does.Contain("its evidence: records §GM to §GW |"), "until §GX");
            Assert.That(PublicationTests.MovedGZ("The router's authority map: `v0.6.1`"), Does.Contain("its evidence: records §GM to §GY |"), "until §GZ");
            Assert.That(PublicationTests.MovedHA("The router's authority map: `v0.6.1`"), Does.Contain("its evidence: records §GM to §GZ |"), "until §HA");
            Assert.That(PublicationTests.MovedHO("The router's authority map: `v0.6.1`"), Does.Contain("its evidence: records §GM to §HE |"), "until §HO");
            Assert.That(Router, Does.Contain("`.github/release-notes/v0.6.1.md` (the fragment) |")
                .And.Contain("TD-88 (resolved, §GT);").And.Contain("`.github/release-notes/v0.6.1.md` (`v0.6.1`'s fragment, D190)"));
            string History = Read("docs", "ai-context", "history", "README.md");
            Assert.That(History, Does.Contain("| §GT, with the text moved from `../current-state.md` and the rows replaced in `../README.md` (the router) on 2026-12-11 UTC at its end"));
            Assert.That(Read("docs", "ai-context", "history", "validation", "gp_v0.6.1.md"), Does.Not.Contain("\n### GU."), "§GU starts its own file");
            string Index = Read("docs", "ai-context", "decisions.md");
            Assert.That(Index, Does.Contain("| D191 |").And.Contain("| D190 |"), "since §GV D192 is the last (V061WordingTests)");
            Assert.That(Record(), Does.Contain("what happened to this pull request afterwards is owed to the next record (§GU)").And.Contain("to the next record (§GU); Microsoft 365 Copilot's review;"));
        }

        [Test]
        public void TheCore_KeepsItsHeadroom_AndRecordGTHoldsTheTextItMovedFirst()
        {
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin this branch began with (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            string Number(int N) => N.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            string Record_ = Record();
            string First = Record_.Split('\n').Single(L => L.StartsWith("**The core's headroom, first** [V]:", StringComparison.Ordinal));
            Assert.That(First, Does.Contain("At `8b251f5` the core was 122,150 characters (`CLAUDE.md` 44,790, the router 49,732, `current-state.md` 27,628): 3,850 below the tests' cap of 126,000, 7,850 below the policy's warning at 130,000 and 17,850 below its limit of 140,000."));
            string After = Record_.Split('\n').Single(L => L.StartsWith("**The core's headroom, after** [V]:", StringComparison.Ordinal));
            // the core as §GT left it at `d04cddc`; since §GU the core's own numbers are V061ConsoleScreenTests'
            Assert.That(After, Does.Contain("is 122,131 after it (44,812, 49,894 and 27,425): 3,869 below the tests' cap of 126,000, 7,869 below the policy's warning at 130,000 and 17,869 below its limit of 140,000"));
            Assert.That(Number(Total), Is.Not.Empty);
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record_), Is.EqualTo(18), "§GT holds twelve blocks of the current state and six rows of the router");
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(12));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(6));
            Assert.That(PublicationTests.MovedGT("Roadmap position: the readiness waits for TD-88"), Does.StartWith("  **Its readiness waits for TD-88's correction** (§GR, §GS; `v0.6.1-readiness.md`)"));
            Assert.That(PublicationTests.MovedGT("Release blockers: `v0.6.1`"), Does.Contain("- TD-88 (§GS): it blocks a new candidate's dispatch until its tests-only correction is merged"));
            // (since §HH a place it rewrote names §HH alone, and §HH keeps the line it replaced, with the records that line named)
            Assert.That(Regex.Matches(Current() + "\n" + PublicationTests.StateUntilHH() + "\n" + PublicationTests.StateUntilHK(), @"(Former (text|lines|line)|former text|The full text|the full list): [^\n]*§G[T-Z]\b", Loose).Count, Is.GreaterThanOrEqualTo(10), "each rewritten place names §GT or, since, a later record");
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(Read("docs", "ai-context", "history", "validation", "gp_v0.6.1.md")), Is.LessThan(250_000));
            foreach (string Document in new[] { "v0.6.1-readiness.md", "v0.6.1-candidate-testing.md", "v0.6.1-plan.md", "v0.6.1-release-notes-draft.md", "unraid-ca-plan.md" })
            {
                Assert.That(Read("docs", "ai-context", Document).Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), Document);
            }
        }

        // ---- the rules see what they are for ----

        [TestCase("TD-88 is open.", "TD-88 is open")]
        [TestCase("| TD-88 | A race | open (§GS) | open | trigger | a new candidate's dispatch | PR #243 merged | §GS | [TD-88](#td-88) |", "TD-88 is open")]
        [TestCase("- **PT02, passed:** between two computers.", "a test not performed passed")]
        [TestCase("PT05 passed with the host port 9000.", "a test not performed passed")]
        [TestCase("`v0.6.1` was published on Friday.", "v0.6.1 is published")]
        [TestCase("All six personal tests passed.", "every personal test ran")]
        [TestCase("The personal tests are complete.", "every personal test ran")]
        [TestCase("More personal testing is required before the tag.", "more personal testing is required")]
        [TestCase("The personal-test gate stays open.", "more personal testing is required")]
        [TestCase("`v0.6.1` is published.", "v0.6.1 is published")]
        [TestCase("The pre-tag dry run is authorized.", "a pre-tag dry run, a tag or a publication is authorized")]
        [TestCase("The tag is approved.", "a pre-tag dry run, a tag or a publication is authorized")]
        [TestCase("Phases D and E are complete.", "Phases D and E are complete")]
        [TestCase("**This computer** works in a container.", "This computer works in a container")]
        [TestCase("Campertron remembers past destinations.", "Beam discovers or remembers receivers")]
        public void TheRules_SeeWhatTheyAreFor(string Sentence, string What)
        {
            Assert.That(Claims(Sentence), Does.Contain(What));
        }

        [TestCase("TD-88 is resolved (PR #243; CI #566, both jobs at attempt 1).")]
        [TestCase("- **PT02, not run:** the maintainer's choice.")]
        [TestCase("PT02 and PT04 to PT06 were not run; no more personal testing is required, and no product defect is known.")]
        [TestCase("The personal-test gate (G4) is closed; it authorizes no tag or publication.")]
        [TestCase("No tag or publication is authorized by this assessment.")]
        [TestCase("It is corrected after `v0.6.1` is published, under its own approval.")]
        [TestCase("On `master` only: no candidate existed then, and nothing of `v0.6.1` is published.")]
        [TestCase("Nothing of `v0.6.1` is tagged, released or published.")]
        [TestCase("Campertron doesn't search your network for receivers and keeps no list of past destinations.")]
        [TestCase("**This computer is unavailable in a container,** and the step says why.")]
        public void TheRules_LetWhatTheRecordsTrulySayPass(string Sentence)
        {
            Assert.That(Claims(Sentence), Is.Empty);
        }
    }
}
