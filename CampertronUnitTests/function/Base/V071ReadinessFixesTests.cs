using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §ID, TD-96 and TD-99, read as files of the repository: PR #279's completion and the release-readiness corrections' first
    // pull request; in the source, TD-99's test waits for the receiver's end, Beam's handoff alone marks what came by Beam and the one
    // shared sentence says so, and the GUI's smoke test checks Pushover's editor without a line of its own. The behavior itself runs in
    // BeamCardTests, BeamFlowTests, InteractiveBeamTests, BeamPageTests, SmokeTestTests and PushoverSettingsEditorTests, and the Windows
    // owner-only test in the Windows job. Read-only; nothing is run or fetched.
    public class V071ReadinessFixesTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Context(string Name) => Read("docs", "ai-context", Name);
        private static string Current() => Context("current-state.md");
        private static string Plan() => Context("v0.7.1-plan.md");
        private static string Record() => PublicationTests.RecordID();

        // §ID without the text it moved, and without its controls' tables, which name the defects
        private static string Written() => Record()[..Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)];
        private static string Stated() => Regex.Replace(Written(), @"(?m)^\| X[CD]\d{2} \|[^\n]*\n", string.Empty);

        // a source file's code without its comments, each run of white space one space
        private static string Code(params string[] Parts) => Regex.Replace(Regex.Replace(Read(Parts), @"(?m)^\s*//[^\n]*\n", string.Empty), @"\s+", " ");

        private static string Paragraph(string Lead)
        {
            string Text = Written();
            int From = Text.IndexOf("\n" + Lead, StringComparison.Ordinal);
            Assert.That(From, Is.GreaterThan(0), Lead);
            int To = Text.IndexOf("\n\n", From, StringComparison.Ordinal);
            return To < 0 ? Text[From..] : Text[From..To];
        }

        private static string Part(string Document, string Heading)
        {
            Match Found = Regex.Match(Document, "\n## " + Regex.Escape(Heading) + "\n(.*?)(?=\n## |$)", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, Heading);
            return Found.Groups[1].Value;
        }

        private static IEnumerable<string> Sources() => new[] { "CampertronLibrary", "CampertronConsole", "CampertronGUI", "CampertronWeb" }
            .SelectMany(P => Directory.EnumerateFiles(DocumentationTests.Repo(P), "*.cs", SearchOption.AllDirectories))
            .Where(F => !F.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) && !F.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar));

        [Test]
        public void RecordID_NamesItsApprovalItsLimitsAndItsControls_AndHasNoPlaceholderOrPrivateValue()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "ia_v0.7.1.md");
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).Take(4), Is.EqualTo(new[] { "IA", "IB", "IC", "ID" }));
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(Record(), Does.Not.Match("@[A-Z0-9]+@").And.Not.Contain("/home/").And.Not.Match(@"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").And.Not.Match(@"[\w.+-]+@[\w-]+\.[a-z]{2,}"), "no placeholder, home folder, address or e-mail address");
            string Approval = Paragraph("**The approval** [V]");
            foreach (string Quoted in new[] { "Implement one focused PR addressing four approved items:", "Do not modify GitHub Actions workflows in this PR.", "Use the existing delayed-receiver-end regression technique described in audit section IC.",
                "Correct the shared sentence using existing product terminology.", "Do not claim Windows or macOS execution occurred unless corresponding evidence exists.",
                "Do not change release notes, release templates, candidate documentation, or publication state.", "Do not begin PR 2 or PR 3." })
            {
                Assert.That(Approval, Does.Contain("\"" + Quoted + "\""), Quoted);
            }
            foreach ((string Set, int AtLeast) in new[] { ("XC", 10), ("XD", 8) })
            {
                string[] Controls = Regex.Matches(Record(), @"(?m)^\| (" + Set + @"\d{2}) \| [^|\n]+ \| [1-9]\d* failed[^|\n]* \|$").Select(M => M.Groups[1].Value).ToArray();
                Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Length).Select(I => $"{Set}{I:00}")).And.Length.GreaterThanOrEqualTo(AtLeast), "each control seen");
                Assert.That(Context("history/README.md"), Does.Contain($"{Set}01 to {Set}{Controls.Length:00}"), "the index's number of them");
            }
            Assert.That(Context("history/README.md"), Does.Contain("\n| §ID, with the text moved from `../current-state.md` and `../README.md` (the router) on "));
            Assert.That(PublicationTests.RecordIC(), Does.Contain("this pull request's checks, merge, post-merge CI and cleanup, to the next record (§ID)"), "what §IC owed");
            Assert.That(Paragraph("**Owed** [V]"), Does.Contain("to the next record (§IE)").And.Contain("the Windows job's run of the owner-only test with Pushover's files").And.Contain("the Release dry run's native smoke runs with Pushover's editor"));
            Assert.That(Regex.Matches(Stated(), @"\b(ran|passed|was run|were run) (natively )?(on|in) (Windows|macOS|the Windows job)\b", Loose).Select(M => M.Value), Is.Empty, "no Windows or macOS run is claimed");
        }

        [Test]
        public void PR279sCompletion_IsRecorded()
        {
            string Text = Paragraph("**PR #279's checks and merge** [V]");
            Assert.That(Text, Does.Contain("65 files, 1,375 lines added and 222 removed").And.Contain("the head `d1f8c931a36406eade98e0664e68c155141b5abb`")
                .And.Contain("CI #641 (50182594009, `pull_request`, attempt 1,").And.Contain("Release dry run #264 (50182593935) failed").And.Contain("#264 was not rerun")
                .And.Contain("CI #642 (50189975722, `pull_request`, attempt 1,").And.Contain("Release dry run #265 (50189975637, `pull_request`, attempt 1,")
                .And.Contain("as `ab64cef872908790757609fe16c737009d1c1a61` (parents `f2f4ccd` and `d1f8c93`), a merge commit whose tree is the head's exactly (`132d4298fd37d987d28e5a62d217d36f0d8f1460`)")
                .And.Contain("Post-merge CI #643 (50193115991, `push`, on `ab64cef`, attempt 1,").And.Contain("(`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`) was kept"));
            Assert.That(PublicationTests.MovedIE("§Changes on `master` since `v0.7.0`: the merges"), Does.StartWith("PR #279's merge and its post-merge CI #643, which passed, are recorded in §ID; PR #280's merge is owed to the next record."));
            Assert.That(Paragraph("**The start** [V]"), Does.Contain("release 483757107, Latest, immutable, 17 assets").And.Contain("found no release blocker"));
        }

        // TD-99: after Stop the test waits for the window's Beam to be idle, the teardown's own condition, then for the port; no pause
        [Test]
        public void TD99sTest_WaitsForTheReceiversEnd_ThenForItsPort_AndNothingWaitsATime()
        {
            string Text = Code("CampertronGUITests", "BeamCardTests.WebInterface.cs");
            Assert.That(Text, Does.Contain("Press(Window, Card.StopReceiverCommand); WaitUntil(() => !Apps.Any(A => A.Busy), () => \"the window's receiver stopped\"); WaitUntil(() => BeamPorts.CanBind(IPAddress.Loopback, WindowsPort), () => \"the window's receiver's port closed\");"));
            Assert.That(Regex.Matches(Text, @"Thread\.Sleep|Task\.Delay"), Is.Empty, "no pause");
            Assert.That(Code("CampertronGUITests", "BeamCardTests.cs"), Does.Contain("Assert.That(Apps.Any(A => A.Busy), Is.False, \"a receiver or a send outlived its test\");"), "the teardown's condition, unchanged");
            Assert.That(Paragraph("**TD-99's correction** [V]"), Does.Contain("No sleep was added and no assertion removed or changed; the teardown is unchanged."));
        }

        // TD-96: Beam's handoff alone marks what came by Beam; the one shared sentence says so; nothing else depends on the mark
        [Test]
        public void TD96_BeamsHandoffAloneMarksWhatCameByBeam_AndTheOneSharedSentenceSaysSo()
        {
            string Wording = Code("CampertronLibrary", "function", "Transfer", "Apply", "TransferImportWording.cs");
            Assert.That(Wording, Does.Contain("internal const string EncryptedWithAPassphrase = \" It was encrypted with a passphrase.\";").And.Contain("internal const string EncryptedForThisTransfer = \" It was encrypted for this one transfer.\";")
                .And.Contain("? Made + (Package.CameByBeam ? EncryptedForThisTransfer : EncryptedWithAPassphrase)"));
            Assert.That(Code("CampertronLibrary", "function", "Transfer", "Beam", "Flow", "BeamHandoff.cs"), Does.Contain("Opened = Read.Package.ArrivedByBeam(); return BeamReceiptCode.Received;"));
            Assert.That(Sources().Where(F => File.ReadAllText(F).Contains("ArrivedByBeam()", StringComparison.Ordinal)).Select(Path.GetFileName).OrderBy(N => N, StringComparer.Ordinal), Is.EqualTo(new[] { "BeamHandoff.cs", "TransferPackage.cs" }), "set by the handoff alone");
            // (BeamFlowWording.CameByBeam, BF.CameByBeam in the adapters, is Beam's own sentence, not the package's mark)
            Assert.That(Sources().Where(F => Regex.IsMatch(File.ReadAllText(F), @"(?<!\b(?:BF|BeamFlowWording))\.CameByBeam\b(?! *=)")).Select(Path.GetFileName).OrderBy(N => N, StringComparer.Ordinal), Is.EqualTo(new[] { "TransferImportWording.cs" }), "read by the sentence alone");
            Assert.That(Read("CampertronLibrary", "function", "Transfer", "Beam", "Flow", "BeamFlowWording.cs"), Does.Contain("encrypted for this one transfer"), "Beam's own words");
        }

        // the smoke test's check: right after the settings tab's line, failing the run, with no line of its own; it reads and sends nothing
        [Test]
        public void TheSmokeTest_ChecksPushoversEditor_WithoutALineOfItsOwn_AndReadsNoCredential()
        {
            string Text = Code("CampertronGUI", "SmokeTest.cs");
            int Tab = Text.IndexOf("Line(\"settings-tab\", \"yes general=", StringComparison.Ordinal), Check = Text.IndexOf("string? PushoverProblem = PushoverEditor(SettingsContent!, Settings);", StringComparison.Ordinal), Next = Text.IndexOf("_Waiting = \"the System settings tab\";", StringComparison.Ordinal);
            Assert.That(Tab > 0 && Tab < Check && Check < Next, Is.True, "after the settings tab's line, before the System tab");
            Assert.That(Text, Does.Contain("if (PushoverProblem != null) { Fail(\"the Pushover.yaml editor did not initialize: \" + PushoverProblem); return; }"));
            Assert.That(Text, Does.Contain("internal Func<SettingsView, SettingsViewModel, string?> PushoverEditor { get; init; } = PushoverEditorProblem;"));
            Assert.That(Regex.Matches(Text, @"Line\(""[a-z-]*pushover", Loose), Is.Empty, "no line of its own");
            string Check_ = Text[Text.IndexOf("internal static string? PushoverEditorProblem(", StringComparison.Ordinal)..]; Check_ = Check_[..Check_.IndexOf("return null; }", StringComparison.Ordinal)];
            Assert.That(Regex.Matches(Check_, @"PushoverCredentials\.|ReadAll|Resolve\(|Publish|Send|Write|Save|Test", Loose).Select(M => M.Value), Is.Empty, "it reads, sends and writes nothing");
            string Policy = Read(".github", "release-policy", "release-policy.sh");
            Assert.That(Regex.Match(Policy, @"(?m)^GUI_SMOKE_KEYS=.*$").Value, Does.Not.Contain("pushover"), "the release policy's keys unchanged");
            Assert.That(Policy, Does.Contain("settings-tab '^yes general=editable email=editable ntfy=new web=new$'"));
        }

        [Test]
        public void TD96AndTD99_AreResolved_IndexedAndRecorded_WithTheRulesAndThePlan()
        {
            string Debt = Context("technical-debt.md"), Kept = Context("history/technical-debt.md");
            string Row(string Id) => Debt.Split('\n').Single(L => L.StartsWith("| " + Id + " |", StringComparison.Ordinal));
            Assert.That(Row("TD-96"), Does.Contain("| resolved (§ID, 2026-12-18, PR #280; unreleased): what came by Beam is marked so by Beam's handoff,").And.Contain("| resolved | — | no | — |").And.EndWith("| [TD-96](history/technical-debt.md#td-96) |"));
            Assert.That(Row("TD-99"), Does.Contain("| resolved (§ID, 2026-12-18, PR #280; tests only): the test waits until no Beam application it made is busy,").And.Contain("| resolved | — | no | — |").And.EndWith("| [TD-99](history/technical-debt.md#td-99) |"));
            Assert.That(Debt, Does.Not.Contain("\n### TD-96\n").And.Not.Contain("\n### TD-99\n").And.Contain("\n### TD-98\n")
                .And.Contain("\nResolved or closed items of this section: TD-96, TD-97 (`history/technical-debt.md`).\n").And.Contain("\nResolved or closed items of this section: TD-99 (`history/technical-debt.md`).\n"));
            Assert.That(Kept, Does.Contain("\n### TD-96\n**Issue:** **A Beam transfer's settings are said to be encrypted with a passphrase.**").And.Contain("\n### TD-99\n**Issue:** **A desktop GUI test can look at the window's Beam before its receiver has published its end.**"));
            Assert.That(Regex.Matches(Kept, @"\*\*Disposition:\*\* resolved \(§ID, 2026-12-18; PR #280,"), Has.Count.EqualTo(2));
            Assert.That(Kept, Does.Contain("Released versions, `v0.4.0` to `v0.7.0`, keep the old sentence."));
            Assert.That(Context("business-rules-settings.md"), Does.Contain("Since §ID (TD-96) what the judge hands on is marked as come by Beam (`TransferPackage.CameByBeam`, by `BeamHandoff` only)"));
            Assert.That(Context("engineering-rules.md"), Does.Contain("- Since §ID (TD-96) what the judge hands on is marked as come by Beam").And.Contain("  Since §ID (the readiness corrections' first pull request) it also checks, right after its `settings-tab` line, that Pushover.yaml's editor initialized"));
            Assert.That(Context("release-process.md"), Does.Contain("since §ID Pushover's editor initialized (no line of its own: the run fails)"));
            Assert.That(Part(Plan(), "Where it stands"), Does.Contain("- **The readiness audit's first corrections** (PR #280, §ID)").And.Not.Contain("- **The next step:** the maintainer's review of PR #280;"), "the next step since §IE: V071WindowsSelectionTests");
            Assert.That(Part(Plan(), "What PR 6 leaves for the readiness"), Does.Contain("the words for a package that came by Beam (TD-96, §ID)").And.Contain("nothing of it is begun"));
            Assert.That(Context("decisions.md"), Does.Contain("A new decision takes the next free ID, D211").And.Not.Contain("| D211 |"), "no new decision");
        }

        // (as the current state said it from §ID until §IE, which moved each line it rewrote; V071WindowsSelectionTests reads it since)
        [Test]
        public void TheCurrentState_AuthorizedTheFirstCorrectionsAlone_AndTheRestWaitedForItsOwnApproval()
        {
            string Now = PublicationTests.MovedIE("The top: Last verified") + "\n" + PublicationTests.MovedIE("Repository: the validation baseline");
            string Position = PublicationTests.MovedIE("Roadmap position: authorized now, not authorized and what is next");
            Assert.That(Now, Does.Contain(" UTC (after the release-readiness corrections' first pull request: TD-99, TD-96 and two checks of Pushover, §ID;"));
            Assert.That(PublicationTests.ChangesSinceV070UntilIJ(), Does.Contain("- **`v0.7.1`'s release-readiness corrections, their first pull request:").And.Contain("(no workflow, release-policy or notes change):** PR #280; §ID.\n"));
            Assert.That(Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's approval, by the instruction of 2026-12-18 UTC, after the read-only release-readiness audit of `v0.7.1`): the readiness corrections' first pull request, TD-99's and TD-96's corrections, Pushover's two credential files in the Windows owner-only test and Pushover's editor in the GUI's release smoke test, their tests and their records (§ID), its pull request and its merge; then stop."));
            string NotAuthorized = Position.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "the readiness corrections' second and third pull requests", "`v0.7.1`'s release readiness", "a further change of the settings transfer, of its format or of Beam", "another provider", "any other product code", "a rerun",
                "another dispatch", "publication recovery", "a replaced asset", "a moved or recreated tag", "a candidate, another version", "a change of published notes", "a workflow change", "a site change", "a hosted setting or ruleset", "installer work" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(Position, Does.Contain("- Next: the maintainer's review of this pull request's report; then, each with the maintainer's own approval, the readiness corrections' second and third pull requests"));
            Assert.That(PublicationTests.MovedIE("Open risks: the new forms on Windows and macOS"), Does.Contain("their first runs there are PR #280's checks, owed to the next record."));
            Assert.That(Part(Current(), "Open risks"), Does.Contain("(TD-99, §IC) is corrected since §ID."));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            Assert.That(V070PublicationTests.Claims(Current()).Concat(V070PublicationTests.Claims(Stated())), Is.Empty);
            Assert.That(V071PlanTests.Found(Current()).Concat(V071PlanTests.Found(Stated())).Concat(V071PlanTests.Found(Plan())), Is.Empty);
            foreach ((string Id, string Status) in new[] { ("TD-79", "open"), ("TD-91", "open"), ("TD-92", "open"), ("TD-98", "open"), ("TD-96", "resolved"), ("TD-99", "resolved") })
            {
                Assert.That(Context("technical-debt.md").Split('\n').Single(L => L.StartsWith("| " + Id + " |", StringComparison.Ordinal)), Does.Match(@"\| " + Status + @" \|"), Id);
            }
            Assert.That(Directory.EnumerateFiles(DocumentationTests.Repo("docs", "ai-context"), "v0.7.1-*").Select(Path.GetFileName), Is.EquivalentTo(new[] { "v0.7.1-plan.md", "v0.7.1-readiness.md", "v0.7.1-release-notes-draft.md", "v0.7.1-candidate-testing.md" }), "no readiness, notes' draft or candidate plan until §IF; since §IF those three, no other");
            // no notes until §II; since §II D210's fragment alone
            V071CuratedNotesTests.OnlyItsFragment();
            Match Baseline = Regex.Match(Now, @"- The \.NET validation baseline since §ID: ([\d,]+) tests \(([\d,]+) unit, ([\d,]+) GUI, ([\d,]+) web;");
            Assert.That(Baseline.Success, Is.True);
            Assert.That(Context("test-coverage.md"), Does.Contain("counted the same way: " + Baseline.Groups[2].Value + ", " + Baseline.Groups[3].Value + " and " + Baseline.Groups[4].Value + " cases"), "test-coverage's count of §ID");
            Assert.That(Baseline.Groups[1].Value, Is.EqualTo("8,920"));
        }

        [Test]
        public void TheLabelsAndTheRoutes_NameRecordID_AndTheMovedTextIsKept()
        {
            Assert.That(Context("README.md"), Does.Contain("decisions D211, technical debt TD-101, open questions #69, validation records §IL, §IM and so on (in `history/validation/ih_v0.7.1.md`,").And.Contain("its evidence: records §HU, §HV, §HX to §IJ | `v0.7.1-plan.md`; `v0.7.1-readiness.md`; `v0.7.1-release-notes-draft.md` (a draft); `v0.7.1-candidate-testing.md` (a plan); `.github/release-notes/v0.7.1.md` (the fragment) |"));
            Assert.That(Context("history/README.md"), Does.Contain("§BA to §IK in `validation/`").And.Contain("A new record takes the next free label: §IL, §IM and so on; D211; R9; TD-101; #69; ER-56; business rule §56."));
            // (until §IJ also "PR #279's completion"; since §IJ shorter, the row within 1,000 characters: history/README's index keeps it)
            Assert.That(Context("task-routing.md").Split('\n').Single(L => L.StartsWith("| `v0.7.1`: the shared notification infrastructure and Pushover", StringComparison.Ordinal)), Does.Contain("§ID (the readiness audit's first corrections)"));
            Assert.That(Context("maintainer-procedures.md"), Does.Contain("with the next free label, §IL or later"));
            Assert.That(Read("CLAUDE.md").Length + Context("README.md").Length + Current().Length, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Match Sizes = Regex.Match(Written(), @"has ([\d,]+) characters, 94,889 before: ([\d,]+) below the tests' cap of 126,000 and ([\d,]+) below the policy's limit of 140,000\.");
            Assert.That(Sizes.Success, Is.True);
            int[] Numbers = Sizes.Groups.Cast<Group>().Skip(1).Select(G => int.Parse(G.Value.Replace(",", ""))).ToArray();
            Assert.That(new[] { Numbers[0] + Numbers[1], Numbers[0] + Numbers[2] }, Is.EqualTo(new[] { 126_000, 140_000 }), "the record's numbers agree");
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(10), "§ID holds eight blocks of the current state and two of the router");
            Assert.That(PublicationTests.MovedID("The router's maintenance: the next labels"), Does.Contain("validation records §ID, §IE and so on (in `history/validation/ia_v0.7.1.md`,"));
        }
    }
}
