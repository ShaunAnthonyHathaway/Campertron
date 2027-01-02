using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §IE, read as files of the repository: PR #280's completion and the release-readiness corrections' second pull request,
    // the Windows CI job's test selection. In the workflow the 13 notification classes by name, the job's permissions and actions as
    // they were, the mark of a test outside the selection named before the tests and handed to the summary, and the class outside
    // the selection selected by no entry. The selection itself is checked by windows-test-summary.py (--check-selection, a case of
    // test-release-policy.sh) and its run by the Windows job. Read-only; nothing is run or fetched.
    public class V071WindowsSelectionTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Context(string Name) => Read("docs", "ai-context", Name);
        private static string Current() => Context("current-state.md");
        private static string Plan() => Context("v0.7.1-plan.md");
        private static string Record() => PublicationTests.RecordIE();

        // the classes §IE added to the Windows job's filter, below CampertronUnitTests.function
        internal static readonly string[] Added = { "Base.NotificationHttpTests", "Base.NotificationHttpTimeLimitTests", "Base.NtfyTransportCharacterizationTests",
            "Base.PushoverCredentialsTests", "Base.PushoverSettingsTests", "Base.PushoverPublishTests", "Base.TestNotificationPushoverTests",
            "RecDotOrg.monitoring.NotificationsModeTests", "RecDotOrg.monitoring.NotificationSenderTests", "RecDotOrg.monitoring.NotificationProviderCharacterizationTests",
            "Forms.NotificationsFormsTests", "Forms.PushoverFormTests", "Interactive.InteractivePushoverTests" };

        // §IE without the text it moved, and without its controls' tables, which name the defects
        private static string Written() => Record()[..Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)];
        private static string Stated() => Regex.Replace(Written(), @"(?m)^\| X[EFG]\d{2} \|[^\n]*\n", string.Empty);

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

        // the Windows job, the last of ci.yml's jobs, and its filter's entries as written
        private static string Job()
        {
            string Workflow = Read(".github", "workflows", "ci.yml").Replace("\r\n", "\n");
            int From = Workflow.IndexOf("\n  windows-settings-files:\n", StringComparison.Ordinal);
            Assert.That(From, Is.GreaterThan(0));
            Assert.That(Regex.Matches(Workflow[(From + 1)..], @"(?m)^  [a-z-]+:$"), Has.Count.EqualTo(1), "the last job");
            return Workflow[From..];
        }

        private static string[] Entries()
        {
            Match Filter = Regex.Match(Job(), @"\n +\$filter = @\(\n(.*?)\n +\) -join '\|'\n", RegexOptions.Singleline);
            Assert.That(Filter.Success, Is.True, "one filter");
            string[] Lines = Filter.Groups[1].Value.Split('\n');
            Assert.That(Lines.Where(L => !Regex.IsMatch(L, @"^ +'FullyQualifiedName~CampertronUnitTests\.function\.[A-Za-z.]+'$")), Is.Empty, "each line one entry");
            return Lines.Select(L => L.Trim().Trim('\'')["FullyQualifiedName~".Length..]).ToArray();
        }

        private static string Summary() => Read(".github", "release-policy", "windows-test-summary.py").Replace("\r\n", "\n");

        private static string[] WindowsClasses()
        {
            Match Found = Regex.Match(Summary(), @"\nWINDOWS_CLASSES = \((.*?)\n\)\n", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "WINDOWS_CLASSES");
            return Regex.Matches(Found.Groups[1].Value, "\"(CampertronUnitTests\\.function\\.[A-Za-z.]+)\"").Select(M => M.Groups[1].Value).ToArray();
        }

        [Test]
        public void RecordIE_NamesItsApprovalItsLimitsAndItsControls_AndHasNoPlaceholderOrPrivateValue()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "ia_v0.7.1.md");
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).Take(5), Is.EqualTo(new[] { "IA", "IB", "IC", "ID", "IE" }));
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(Record(), Does.Not.Match("@[A-Z0-9]+@").And.Not.Contain("/home/").And.Not.Match(@"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").And.Not.Match(@"[\w.+-]+@[\w-]+\.[a-z]{2,}"), "no placeholder, home folder, address or e-mail address");
            string Approval = Paragraph("**The approval** [V]");
            foreach (string Quoted in new[] { "Shaun explicitly authorizes the focused Windows CI workflow change by executing this prompt.", "Do not begin PR 3.",
                "Correct the Windows CI test-selection gap identified during v0.7.1 readiness.", "This is a test-coverage correction.", "Do not modify application functionality.",
                "Modify only the workflow configuration necessary to correct the Windows test selection.", "Do not expand workflow permissions.", "Do not redesign CI.",
                "Do not assume every Linux test is appropriate for Windows.", "Ensure the updated selection cannot silently fall back to running unintended tests.", "Do not fix TD-98 in this PR." })
            {
                Assert.That(Approval, Does.Contain("\"" + Quoted + "\""), Quoted);
            }
            string Later = Paragraph("**The approval of TD-100's correction** [V]");
            foreach (string Quoted in new[] { "Correct the demonstrated GUI test race before merging PR #281.", "Do not rerun CI #647.", "Implement the smallest deterministic test-only synchronization correction.",
                "Do not change production GUI behavior.", "Do not lower the expected count.", "Use TD-100 if it remains the next available technical-debt identifier.", "Mark it resolved only after the correction is verified." })
            {
                Assert.That(Later, Does.Contain("\"" + Quoted + "\""), Quoted);
            }
            foreach ((string Set, int AtLeast) in new[] { ("XE", 21), ("XF", 8), ("XG", 9) })
            {
                string[] Controls = Regex.Matches(Record(), @"(?m)^\| (" + Set + @"\d{2}) \| [^|\n]+ \| [1-9]\d* failed[^|\n]* \|$").Select(M => M.Groups[1].Value).ToArray();
                Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Length).Select(I => $"{Set}{I:00}")).And.Length.GreaterThanOrEqualTo(AtLeast), "each control seen");
                Assert.That(Context("history/README.md"), Does.Contain($"{Set}01 to {Set}{Controls.Length:00}"), "the index's number of them");
            }
            Assert.That(Context("history/README.md"), Does.Contain("\n| §IE, with the text moved from `../current-state.md` and `../README.md` (the router) on "));
            Assert.That(PublicationTests.RecordID(), Does.Contain("this pull request's checks, merge, post-merge CI and cleanup, to the next record (§IE)"), "what §ID owed");
            Assert.That(Paragraph("**Owed** [V]"), Does.Contain("to the next record (§IF)").And.Contain("among them the Windows job's run on the final head, whose selection is CI #647's").And.Contain("this pull request changes no user-facing text."));
            Assert.That(Paragraph("**What stays uncertain** [I]"), Does.Contain("the 13 classes have one Windows run of the corrected head, CI #647's, every case of it passed; the stand-in's cause in CI #646 stays inferred:").And.Contain("Which of TD-100's two paths CI #647 met was not observed."));
            // what Windows and macOS ran is PR #280's checks' and this pull request's own checks' (CI #646, CI #647) alone; this work claims no other run there
            string Claimable = Stated().Replace(Paragraph("**What PR #280's checks showed on Windows and on each release target** [V]"), string.Empty)
                .Replace(Paragraph("**This pull request's first checks, and the defect they found** [V]"), string.Empty)
                .Replace(Paragraph("**The corrected head's checks, and an older test's race** [V]"), string.Empty);
            Assert.That(Regex.Matches(Claimable, @"\b(ran|passed|was run|were run) (natively )?(on|in) (Windows|macOS|the Windows job)\b", Loose).Select(M => M.Value), Is.Empty, "no Windows or macOS run is claimed");
        }

        // the first Windows run of the 13 classes (CI #646) found one test's stand-in unusable there; the stand-in is corrected, the assertion kept
        [Test]
        public void TheFirstWindowsRun_FoundTheStandInsEphemeralKey_AndItsCorrectionKeepsTheAssertion()
        {
            string Text = Paragraph("**This pull request's first checks, and the defect they found** [V]");
            Assert.That(Text, Does.Contain("CI #646 (50236936808, `pull_request`, attempt 1, on `e03d915`").And.Contain("its required job (154940063264,")
                .And.Contain("Its Windows job (154940063036,").And.Contain("\"Total 2326: passed 2260, failed 1, not executed 0\"")
                .And.Contain("\"Other test classes the job intends: 37; run: 37; classes with results: 80\"").And.Contain("\"A test outside the selection ran: no\"")
                .And.Contain("`PushoverPublishTests.ACertificateTheSystemDoesNotTrust_EndsTheSend_BeforeTheCredentialsAreSent`, \"Expected: Tls But was: Network\"")
                .And.Contain("[I] So the stand-in's own handshake ended").And.Contain("its three assertions are unchanged"));
            Assert.That(Text, Does.Not.Contain("@DRY267@"));
            Assert.That(Paragraph("**Why these 13 suit Windows** [V]"), Does.Contain("That reading missed one thing Windows lacks: its TLS (Schannel) cannot serve a certificate whose key is ephemeral"));
            string Test = Read("CampertronUnitTests", "function", "Base", "PushoverPublishTests.cs").Replace("\r\n", "\n");
            int From = Test.IndexOf("public void ACertificateTheSystemDoesNotTrust_EndsTheSend_BeforeTheCredentialsAreSent()", StringComparison.Ordinal);
            Assert.That(From, Is.GreaterThan(0));
            string Body = Test[From..Test.IndexOf("\n        }\n", From, StringComparison.Ordinal)];
            Assert.That(Body, Does.Contain("X509CertificateLoader.LoadPkcs12(Created.Export(X509ContentType.Pkcs12), null)").And.Contain("await Secure.AuthenticateAsServerAsync(Certificate);"), "the stand-in serves the reloaded certificate");
            Assert.That(Body, Does.Contain("Assert.That(Seen, Is.EqualTo(PushoverFailure.Tls),").And.Contain("Assert.That((Received, Handler.Passed), Is.EqualTo((0, 1)),"), "the assertions kept");
        }

        [Test]
        public void PR280sCompletion_IsRecorded_WithItsWindowsOwnerOnlyTestAndItsSevenNativeSmokeRuns()
        {
            string Text = Paragraph("**PR #280's checks and merge** [V]");
            Assert.That(Text, Does.Contain("75 files, 727 lines added and 185 removed").And.Contain("the head `1883cdbc2521628c4936266b5010f5133417c049`")
                .And.Contain("CI #644 (50215084523, `pull_request`, attempt 1,").And.Contain("Release dry run #266 (50215084675, `pull_request`, attempt 1,")
                .And.Contain("as `008c9ee31ee1ceba16164d7f6136a6178dc89f7c` (parents `ab64cef` and `1883cdb`), a merge commit whose tree is the head's exactly (`4caa74f58d4835eabe87898c5dc1eafd70ace6fb`)")
                .And.Contain("Post-merge CI #645 (50217535090, `push`, on `008c9ee`, attempt 1,").And.Contain("\"Total 2085: passed 2020, failed 0, not executed 0\"")
                .And.Contain("(`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`) was kept"));
            string Evidence = Paragraph("**What PR #280's checks showed on Windows and on each release target** [V]");
            Assert.That(Evidence, Does.Contain("`TransferWindowsAclTests.ANewSecretFile_HasOneProtectedEntry_ForTheCurrentUser_WhoOwnsIt`, whose files since §ID include `Pushover.token.<id>` and `Pushover.user.<id>`, passed natively")
                .And.Contain("\"Windows ACL tests passed: 6 of 6\""));
            foreach (string Job in new[] { "linux-x64 (154875364476)", "linux-arm64 (154875364505)", "win-x64 (154875364516)", "win-arm64 (154875364544)", "win-x86 on 64-bit Windows (154875364504)", "osx-x64 (154875364496)", "osx-arm64 (154875364497)" })
            {
                Assert.That(Evidence, Does.Contain(Job), Job);
            }
            Assert.That(Evidence, Does.Contain("`SMOKE settings-tab=yes general=editable email=editable ntfy=new web=new` and `SMOKE result=pass`").And.Contain("not a person's use of it, a screen reader, or a send"));
            // (until §IF the current state's; §IF records PR #281's merge and moved the line)
            Assert.That(PublicationTests.MovedIF("§Changes on `master` since `v0.7.0`: the merges"), Does.Contain("PR #280's merge and its post-merge CI #645, which passed, are recorded in §IE; PR #281's merge is owed to the next record."));
            Assert.That(Paragraph("**The start** [V]"), Does.Contain("release 483757107, Latest, immutable, not a draft, 17 assets"));
        }

        [Test]
        public void TheWindowsJob_NamesTheThirteenClasses_AndTheSummaryIntendsEachOfThem()
        {
            string[] Entries_ = Entries(), Intended = WindowsClasses();
            Assert.That(Entries_, Is.Unique.And.Length.EqualTo(64), "39 entries until §IE, 13 more, and 12 more since §IU (OpenClaw, the webhook, the retries and a block)");
            Assert.That(Intended, Is.Unique.And.Length.EqualTo(49), "24 named classes until §IE, 13 more, and 12 more since §IU");
            string Listed = Paragraph("**How the job selected its tests, and what it lacked** [V]");
            foreach (string Name in Added)
            {
                string Full = "CampertronUnitTests.function." + Name, Short = Name[(Name.LastIndexOf('.') + 1)..];
                Assert.That(Entries_.Count(E => E == Full), Is.EqualTo(1), Full);
                Assert.That(Intended, Does.Contain(Full), Full);
                Assert.That(Directory.EnumerateFiles(DocumentationTests.Repo("CampertronUnitTests", "function"), Short + ".cs", SearchOption.AllDirectories).Count(), Is.EqualTo(1), Short + "'s source");
                Assert.That(Listed, Does.Contain("`" + Short + "` ("), Short + " in the record");
            }
            Assert.That(Entries_.Where(E => E.EndsWith(".", StringComparison.Ordinal)), Is.EqualTo(new[] { "CampertronUnitTests.function.Beam." }), "one folder's entry");
        }

        [Test]
        public void TheWindowsJob_KeepsItsPermissionsAndActions_AndHandsTheSummaryItsWorkflowAndTheMark()
        {
            string Workflow = Read(".github", "workflows", "ci.yml").Replace("\r\n", "\n"), Job_ = Job();
            Assert.That(Regex.Matches(Workflow, @"(?m)^ *permissions:"), Has.Count.EqualTo(1));
            Assert.That(Workflow, Does.Contain("\npermissions:\n  contents: read\n\n"));
            Assert.That(Regex.Matches(Job_, @"(?m)^ +uses: .*$").Select(M => M.Value.Trim()), Is.EqualTo(new[] {
                "uses: actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1 # v7.0.1", "uses: actions/setup-dotnet@a98b56852c35b8e3190ac28c8c2271da59106c68 # v6.0.0" }), "the job's actions, as they were");
            Assert.That(Job_, Does.Contain("    runs-on: windows-2025\n    timeout-minutes: 30\n").And.Not.Contain("secrets.").And.Not.Contain("continue-on-error"));
            string Mark = OutsideTheWindowsSelectionTests.MarkVariable;
            Assert.That(Job_, Does.Contain("          $mark = Join-Path $env:RUNNER_TEMP ('outside-selection-' + [guid]::NewGuid().ToString('N') + '.mark')\n")
                .And.Contain("          if (Test-Path -LiteralPath $mark) { Write-Output \"::error::the mark of a test outside the selection exists before the tests\"; exit 1 }\n")
                .And.Contain("          \"" + Mark + "=$mark\" | Out-File -FilePath $env:GITHUB_ENV -Append -Encoding utf8\n")
                .And.Contain("            --workflow .github/workflows/ci.yml --outside-mark \"$env:" + Mark + "\"\n"));
            int Prepare = Job_.IndexOf("      - name: Prepare an isolated user folder", StringComparison.Ordinal), Test = Job_.IndexOf("      - name: Test the settings-file suites (Release)", StringComparison.Ordinal);
            int Summarize = Job_.IndexOf("      - name: Summarize the Windows test results", StringComparison.Ordinal), Last = Job_.IndexOf("      - name: Check that no real data folder was used", StringComparison.Ordinal);
            Assert.That(Prepare > 0 && Prepare < Test && Test < Summarize && Summarize < Last, Is.True, "the steps in their order");
            Assert.That(Job_[Test..Summarize], Does.Not.Contain(Mark).And.Contain("            --filter $filter --logger"), "the tests see the mark only by the environment");
            Assert.That(Read("CampertronUnitTests", "CampertronUnitTests.runsettings"), Does.Contain("<AssemblySelectLimit>1000000</AssemblySelectLimit>"), "the adapter's limit (CI #632)");
        }

        [Test]
        public void TheClassOutsideTheSelection_IsSelectedByNoEntry_InAnyCase_AndTheSummaryNamesIt()
        {
            string Outside = typeof(OutsideTheWindowsSelectionTests).FullName!;
            Assert.That(Outside, Is.EqualTo("CampertronUnitTests.function.Base.OutsideTheWindowsSelectionTests"));
            Assert.That(Entries().Where(E => (Outside + ".").Contains(E, StringComparison.OrdinalIgnoreCase)), Is.Empty, "no entry selects it, whatever the case");
            Assert.That(WindowsClasses(), Does.Not.Contain(Outside));
            Assert.That(Summary(), Does.Contain("OUTSIDE_CLASS = \"" + Outside + "\"\n"));
            Assert.That(typeof(OutsideTheWindowsSelectionTests).GetCustomAttributes(typeof(TestFixtureAttribute), false), Has.Length.EqualTo(1));
            Assert.That(Paragraph("**The correction** [V]"), Does.Contain("`OutsideTheWindowsSelectionTests` (`CampertronUnitTests/function/Base`, 2 tests): outside every entry by its name;"));
        }

        [Test]
        public void HYsSentence_IsCorrectedBesideIt_AndTheRecordAboveIsUnchanged()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "hq_v0.7.0.md").Replace("\r\n", "\n");
            int HY = File_.IndexOf("\n### HY. ", StringComparison.Ordinal), HZ = File_.IndexOf("\n### HZ. ", StringComparison.Ordinal);
            int Note = File_.IndexOf("\n\n**Correction, 2026-12-18 UTC (recorded by PR #281, §IE; the record above is unchanged):** the Windows job ran none of PR 3's own classes; its list named them only since §IE, which says what it ran.\n\n### HZ. ", StringComparison.Ordinal);
            Assert.That(HY > 0 && HY < Note && Note < HZ, Is.True, "beside §HY, at its end");
            Assert.That(File_[Note..HZ].Trim('\n').Split('\n'), Has.Length.EqualTo(1), "one paragraph");
            Assert.That(File_[HY..Note], Does.Contain(" The Windows job runs the settings', the name's and the transfer's tests natively; on macOS nothing of it ran."), "the sentence itself unchanged");
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(Read("docs", "ai-context", "history", "validation", "hq_v0.7.0.md")), Is.LessThan(250_000), "the file's cap, which keeps the pointer short");
            Assert.That(Paragraph("**A correction of §HY** [V]"), Does.Contain("It ran none of PR 3's own classes (`PushoverSettingsTests`, `PushoverCredentialsTests`, `PushoverPublishTests`, `TestNotificationPushoverTests`, `NotificationsModeTests`, `NotificationsFormsTests`, nor PR 2's `NotificationSenderTests`), for its list named none of them until this record;")
                .And.Contain("§HY's \"What stays uncertain\" says \"The Windows job runs the settings', the name's and the transfer's tests natively\"."));
            Assert.That(PublicationTests.VerifiedMovedBlocks(PublicationTests.RecordHY()), Is.GreaterThan(0), "§HY's moved text still verifies");
        }

        [Test]
        public void TheCurrentState_AuthorizesTheSecondCorrectionAlone_AndTheRestWaitsForItsOwnApproval()
        {
            // (until §IF the current state's own lines; §IF moved them unchanged: the top, the baseline and the authorization's three)
            string Now = Current(), Position = PublicationTests.MovedIF("Roadmap position: authorized now, not authorized and what is next");
            Assert.That(PublicationTests.MovedIF("The top: Last verified"), Does.Contain(" UTC (after the release-readiness corrections' second pull request: the Windows CI job's test selection, §IE;"));
            Assert.That(PublicationTests.ChangesSinceV070UntilIJ(), Does.Contain("- **`v0.7.1`'s release-readiness corrections, their second pull request:").And.Contain("(the workflow change the maintainer's instruction approved; no product code, permission, trigger, action or notes change), and TD-100 corrected (a desktop GUI test's helper waits for each start's browser opening; a test alone):** PR #281; §IE.\n"));
            Assert.That(Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's approval, by the instruction of 2026-12-18 UTC, after the review of the first corrections' report): the readiness corrections' second pull request, the Windows CI job's test selection (the focused workflow change that instruction approved), its regression checks, its tests and its records (§IE), its pull request and its merge, and, by the instruction of the same day after this pull request's progress report, TD-100's correction in it (tests only); then stop."));
            string NotAuthorized = Position.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "the readiness corrections' third pull request", "the separate final release-readiness review", "`v0.7.1`'s release readiness", "a further change of the settings transfer, of its format or of Beam",
                "another provider", "any product code", "a rerun", "another dispatch", "publication recovery", "a replaced asset", "a moved or recreated tag", "a candidate, another version", "a change of published notes",
                "any other workflow change", "a site change", "a hosted setting or ruleset", "installer work" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(Position, Does.Contain("- Next: the maintainer's review of this pull request's report; then, each with the maintainer's own approval, the readiness corrections' third pull request (the readiness documents and the release notes' template), a separate final release-readiness review and `v0.7.1`'s release readiness"));
            Assert.That(Part(Now, "Open risks"), Does.Contain("- **The new forms on Windows and macOS, in part (§HZ, §IA, §IE):** since §IE the Windows job runs").And.Contain("their first native run, PR #281's CI #646, found one test's stand-in unusable there, corrected in §IE; with it CI #647 ran all 13 there, their 241 cases passed"));
            Assert.That(Part(Now, "Open risks"), Does.Contain("(TD-99, §IC) is corrected since §ID. One that counted the hosted web UI's browser openings before a start had ended (TD-100, PR #281's CI #647) is corrected since §IE, and one whose key's release met its window's close (TD-101, CI #680) since §IS. Former text: §IB to §IE, then §IS."));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            Assert.That(V070PublicationTests.Claims(Now).Concat(V070PublicationTests.Claims(Stated())), Is.Empty);
            Assert.That(V071PlanTests.Found(Now).Concat(V071PlanTests.Found(Stated())).Concat(V071PlanTests.Found(Plan())), Is.Empty);
            foreach ((string Id, string Status) in new[] { ("TD-79", "open"), ("TD-91", "open"), ("TD-92", "open"), ("TD-98", "open"), ("TD-96", "resolved"), ("TD-99", "resolved"), ("TD-100", "resolved") })
            {
                Assert.That(Context("technical-debt.md").Split('\n').Single(L => L.StartsWith("| " + Id + " |", StringComparison.Ordinal)), Does.Match(@"\| " + Status + @" \|"), Id);
            }
            Assert.That(Context("technical-debt.md"), Does.Not.Contain("| TD-103 |"), "no technical debt but TD-100");
            Assert.That(Context("decisions.md"), Does.Contain("A new decision takes the next free ID, D217").And.Not.Contain("| D217 |"), "no new decision");
            Assert.That(Directory.EnumerateFiles(DocumentationTests.Repo("docs", "ai-context"), "v0.7.1-*").Select(Path.GetFileName), Is.EquivalentTo(new[] { "v0.7.1-plan.md", "v0.7.1-readiness.md", "v0.7.1-release-notes-draft.md", "v0.7.1-candidate-testing.md" }), "no readiness, notes' draft or candidate plan until §IF; since §IF those three, no other");
            // no notes until §II; since §II D210's fragment alone
            V071CuratedNotesTests.OnlyItsFragment();
            // (§IE's baseline, 8,934 tests, 1,038 release-policy cases, moved to §IF; test-coverage's totals are §IF's since)
            string BaselineIE = PublicationTests.MovedIF("Repository: the validation baseline");
            Match Baseline = Regex.Match(BaselineIE, @"- The \.NET validation baseline since §IE: ([\d,]+) tests \(([\d,]+) unit, ([\d,]+) GUI, ([\d,]+) web;");
            Assert.That(Baseline.Success, Is.True);
            Assert.That(Baseline.Groups.Cast<Group>().Skip(1).Select(G => G.Value), Is.EqualTo(new[] { "8,934", "6,875", "978", "1,081" }), "§IE's totals");
            Assert.That(BaselineIE, Does.Contain(", 1,038 release-policy cases and 118 documentation-policy tests (in CI 117 and one skipped)"));
        }

        [Test]
        public void TheLabelsAndTheRoutes_NameRecordIE_AndTheMovedTextIsKept()
        {
            Assert.That(Context("README.md"), Does.Contain("decisions D217, technical debt TD-103, open questions #69, validation records §IW, §IX and so on (in `history/validation/in_v0.7.2.md`,").And.Contain("its evidence: records §HU, §HV, §HX to §IJ | `v0.7.1-plan.md`; `v0.7.1-readiness.md`; `v0.7.1-release-notes-draft.md` (a draft); `v0.7.1-candidate-testing.md` (a plan); `.github/release-notes/v0.7.1.md` (the fragment) |"));
            Assert.That(Context("history/README.md"), Does.Contain("§BA to §IV in `validation/`").And.Contain("A new record takes the next free label: §IW, §IX and so on; D217; R9; TD-103; #69; ER-58; business rule §60.").And.Contain("TD-01 to TD-102; open questions #1 to #68;"));
            string[] Routes = Context("task-routing.md").Split('\n');
            // (until §IJ also "PR #280's completion"; since §IJ shorter, the row within 1,000 characters: history/README's index keeps it)
            Assert.That(Routes.Single(L => L.StartsWith("| `v0.7.1`: the shared notification infrastructure and Pushover", StringComparison.Ordinal)), Does.Contain("§IE (the Windows job's selection)"));
            Assert.That(Routes.Single(L => L.StartsWith("| CI |", StringComparison.Ordinal)), Does.Contain("§IE (the Windows job's selection checked against its intent)"));
            Assert.That(Context("maintainer-procedures.md"), Does.Contain("with the next free label, §IW or later"));
            Assert.That(Read("CLAUDE.md").Length + Context("README.md").Length + Current().Length, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Match Sizes = Regex.Match(Written(), @"has ([\d,]+) characters, ([\d,]+) before: ([\d,]+) below the tests' cap of 126,000 and ([\d,]+) below the policy's limit of 140,000\.");
            Assert.That(Sizes.Success, Is.True);
            int[] Numbers = Sizes.Groups.Cast<Group>().Skip(1).Select(G => int.Parse(G.Value.Replace(",", ""))).ToArray();
            Assert.That(new[] { Numbers[0] + Numbers[2], Numbers[0] + Numbers[3] }, Is.EqualTo(new[] { 126_000, 140_000 }), "the record's numbers agree");
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(12), "§IE holds nine blocks of the current state and three of the router");
            Assert.That(PublicationTests.MovedIE("The authority map: the technical debt"), Does.Contain("`technical-debt.md` (TD-01 to TD-99;"));
            Assert.That(PublicationTests.MovedIE("Open risks: TD-79"), Does.EndWith("(TD-99, §IC) is corrected since §ID. Former text: §IB, §IC, then §ID."));
            Assert.That(PublicationTests.MovedIE("The router's maintenance: the next labels"), Does.Contain("validation records §IE, §IF and so on (in `history/validation/ia_v0.7.1.md`,"));
            Assert.That(PublicationTests.MovedIE("Repository: the validation baseline"), Does.StartWith("- The .NET validation baseline since §ID: 8,920 tests (6,862 unit, 977 GUI, 1,081 web;"));
        }

        // the corrected head's checks (CI #647): the 13 classes passed in the Windows job; its required job met an older GUI test's race,
        // TD-100, corrected in the test's helper (StartOn waits for the start's browser opening), the expected count kept, with a
        // regression test; the product's rule, a start that still runs at its end opens the browser, unchanged
        [Test]
        public void TheCorrectedHeadsChecks_RanTheThirteenOnWindows_AndMetTD100_ATestsRaceCorrectedInItsHelper()
        {
            string Text = Paragraph("**The corrected head's checks, and an older test's race** [V]");
            Assert.That(Text, Does.Contain("CI #647 (50246436646, `pull_request`, attempt 1, on `381cc6b`").And.Contain("\"Total 2326: passed 2261, failed 0, not executed 0\"")
                .And.Contain("the Windows job ran the 13 classes with the corrected stand-in").And.Contain("`WebInterfaceTests.Stop_ClosesThePort_AndAStartAgain_IsANewWebInterface_OpenedOnceMore`")
                .And.Contain("\"Expected: (5, 5)\"").And.Contain("\"But was: (5, 4)\"").And.Contain("CI #647 is not rerun").And.Contain("Release dry run #268 (50246436631"));
            string Debt = Paragraph("**TD-100** [V]");
            Assert.That(Debt, Does.Contain("[I] Which of the two CI #647 met was not observed").And.Contain("No product defect").And.Contain("`BrowserAsked`"));
            string Row = Context("technical-debt.md").Split('\n').Single(L => L.StartsWith("| TD-100 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("| resolved (§IE, 2026-12-18, PR #281; tests only)").And.EndWith("| [TD-100](history/technical-debt.md#td-100) |"));
            Assert.That(Context("technical-debt.md"), Does.Contain("\n## Found by PR #281's CI #647 (2026-12-18, §IE)\nResolved or closed items of this section: TD-100 (`history/technical-debt.md`).\n"));
            Assert.That(Context("history/technical-debt.md"), Does.Contain("\n## Found by PR #281's CI #647 (2026-12-18, §IE)\n\n### TD-100\n**Issue:** ").And.Contain("\n**Disposition:** resolved (§IE, 2026-12-18;"));
            string Tests = Read("CampertronGUITests", "WebInterfaceTests.cs").Replace("\r\n", "\n");
            string Start = Tests[Tests.IndexOf("internal static int StartOn(", StringComparison.Ordinal)..];
            Start = Start[..Start.IndexOf("\n        }\n", StringComparison.Ordinal)];
            Assert.That(Start, Does.Contain("int Asked = Card.BrowserOpenings;").And.Contain("BrowserAsked(Card, Asked);").And.Not.Contain("Sleep"), "StartOn waits for the opening, by the bounded wait");
            Assert.That(Tests, Does.Contain("WaitUntil(() => Card.BrowserOpenings > Before,").And.Contain("public void TheBrowsersOpening_ComesWithTheStartsEnd_AfterTheCardShowsRunning_AndStartOnWaitsForIt()"));
            Assert.That(Tests, Does.Contain("Assert.That((Web.Hosts.Count, Web.Opened.Count), Is.EqualTo((5, 5)));").And.Contain("Assert.That(Web.Opened, Has.Count.EqualTo(2), \"once for each start\");"), "the counts kept");
            Assert.That(Read("CampertronGUI", "DesktopWebHost.cs"), Does.Contain("if (Started && State == WebInterfaceState.Running && this.Address is Uri Shown)"), "the product's rule");
            string Checker = Read(".github", "docs-policy", "check-docs.sh");
            Assert.That(Regex.Matches(Checker, Regex.Escape(@"TD-[0-9][0-9][0-9]? \|/")).Count, Is.EqualTo(3), "the checker reads an index row of three digits, TD-100's");
            Assert.That(Checker, Does.Not.Contain(@"/^\| TD-[0-9][0-9] \|/"), "and none of two digits only");
            Assert.That(Context("test-coverage.md"), Does.Contain("| `WebInterfaceTests` | `CampertronGUITests` | `CampertronGUITests/WebInterfaceTests.Network.cs`, `CampertronGUITests/WebInterfaceTests.cs` | 42 | 56 | — |"));
        }

        [Test]
        public void TheDocuments_DescribeTheSelection_ItsChecks_AndWhatStaysOutside()
        {
            string Build = Context("build-and-test.md"), Coverage = Context("test-coverage.md");
            Assert.That(Build, Does.Contain(" Since §IE the Windows job's filter selects 2,326 of them, and its run proves that the filter applied: `OutsideTheWindowsSelectionTests`, which no entry selects,")
                .And.Contain("since §IE (the readiness corrections' second pull request, a workflow change the maintainer's instruction approved) the notification settings' library and console classes of `v0.7.1` (13:")
                .And.Contain(" Since §IE also: a class the job should run joins `WINDOWS_CLASSES` (the summary) and the filter together, or `--check-selection`"));
            Assert.That(Coverage, Does.Contain("  Since §IE (the readiness corrections' second pull request; a workflow change the maintainer's instruction of 2026-12-18 UTC approved) the list also names `v0.7.1`'s notification classes:")
                .And.Contain("(13 classes, 241 cases): 52 entries, 80 classes (37 by name, 18 transfer, 25 Beam), 2,326 cases on Linux. Their first native Windows run, this pull request's CI #646, found one test's stand-in unusable there (`PushoverPublishTests`' certificate, corrected in §IE); with it the corrected head's CI #647 ran all 13 there, their 241 cases passed.")
                .And.Contain("| The Windows CI job's test summary (`.github/release-policy/test-windows-test-summary.py`, Python, any platform; one case of the release policy) | 1 | 39 | — | 39 passed (15 more since §IE) |")
                .And.Contain("| Release policy (`.github/release-policy/test-release-policy.sh`) | — | 1,045 | — | 1,045 passed (1,035 from §IB, which this row did not count, to §ID; 3 more since §IE; 7 more since §IF) |"));
            foreach (string Name in Added)
            {
                string Short = Name[(Name.LastIndexOf('.') + 1)..];
                Assert.That(Build, Does.Contain("`" + Short + "`"), Short + " in build-and-test");
            }
            Assert.That(Context("repository-map.md"), Does.Contain("Its tests are `test-windows-test-summary.py` (39 since §IE;"));
            Assert.That(Context("engineering-rules.md"), Does.Contain("  Since §IE the summary also checks the job's whole selection against what it intends (`WINDOWS_CLASSES`, the transfer's and Beam's rules):"));
            Assert.That(Part(Plan(), "Where it stands"), Does.Contain("- **The readiness audit's second correction** (PR #281, §IE):").And.Contain("- **The next step:** none of this plan's: `v0.7.1` is closed (§IM). What the maintainer approved after it is D211's and D212's, in `v0.7.2-plan.md`."), "from §II until §IJ the notes' records, then G7; from §IJ until §IK the publication's records, then G10; from §IK until §IL the README's records, then G10's site part; from §IL until §IM the site's records, then its deployment's record; since §IM the closeout's, then the review");
            // (the next step was the maintainer's review of PR #281 until §IF; from §IF until §IG PR #282's; from §IG until §IH the fix's, then a new
            // candidate; from §IH until §II candidate #274's records, then G6; since §II the notes' records, then G7)
            Assert.That(Part(Plan(), "Risks and what stays open"), Does.Contain(" Since §IE the job names the library's and the console's classes of them (13), its summary requiring each; the desktop GUI's and the web UI's stay Linux-only."));
            string Outside = Paragraph("**What stays outside the selection, and why** [V]");
            foreach (string Kept in new[] { "`ConsoleStartProcessTests`", "`InteractiveBeamTests`", "`BeamLanNamespaceTests`", "`BeamContainerNamespaceTests`", "`NtfyStartTests`", "the bounded obligation's (§DJ, §DO)" })
            {
                Assert.That(Outside, Does.Contain(Kept), Kept);
            }
        }
    }
}
