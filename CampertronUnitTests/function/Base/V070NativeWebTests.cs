using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §HK and v0.7.0's PR E, read as files of the repository: PR #260's checks, its merge and cleanup; the published state
    // unchanged; the packages as they were; D199, the GUI smoke test's web interface step and the packaging checks, indexed and
    // recorded, with ER-28's and ER-54's paragraphs and the documents they amend; the code they name (the probe, the smoke test's
    // lines, the release policy's keys and target, the package step, the IL guards' one exemption); the plan, the current state, the
    // routes and labels; and the core's headroom with the blocks §HK moved out of it first. Read-only; nothing is run, fetched or
    // written.
    public class V070NativeWebTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Record() => PublicationTests.RecordHK();
        private static string Plan() => Read("docs", "ai-context", "v0.7.0-plan.md");
        private static string File_() => Read("docs", "ai-context", "history", "validation", "hi_v0.7.0.md");

        // §HK without the blocks it moved out of the core, which keep the former text as it was
        private static string Written()
        {
            string Record_ = Record();
            int Moved = Record_.IndexOf("**The text moved from the core**", StringComparison.Ordinal);
            Assert.That(Moved, Is.GreaterThan(0));
            return Record_[..Moved];
        }

        // a paragraph of §HK from its bold lead to the next bold lead at a line's start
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

        // a project's own source files (never its build output)
        private static IEnumerable<string> Sources(string Project) => Directory.GetFiles(DocumentationTests.Repo(Project), "*.cs", SearchOption.AllDirectories)
            .Where(F => !F.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal) && !F.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal));

        // the six lines of the web interface's step, in the report's order
        private static readonly string[] WebKeys = { "web-start", "web-ready", "web-health", "web-stop", "web-released", "web-secrets" };

        // ---- the record ----

        [Test]
        public void RecordHK_FollowsHJ_InItsFile_WithItsLabel_AndHasNoPlaceholderOrPrivateValue()
        {
            string File = File_();
            Assert.That(Regex.Matches(File, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "HI", "HJ", "HK", "HL", "HM", "HN", "HO", "HP" }).Or.EqualTo(new[] { "HI", "HJ", "HK", "HL", "HM", "HN" }).Or.EqualTo(new[] { "HI", "HJ", "HK", "HL", "HM" }).Or.EqualTo(new[] { "HI", "HJ", "HK", "HL" }).Or.EqualTo(new[] { "HI", "HJ", "HK" }), "§HK follows §HJ in its file (since §HL, §HL follows it: V070GuidesTests; since §HN, §HN: V070Candidate253Tests)");
            Assert.That(File, Does.Contain("\n### HK. PR #260's completion, and `v0.7.0`'s PR E: the native validation and the packaging checks (D199; ER-28 and ER-54 amended)\n"));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File), Is.LessThan(250_000));
            Assert.That(File.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_004), "no line over 1,000 characters but a quoted core line's");
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "§HK's own lines");
            string Record_ = Record();
            Assert.That(Record_, Does.Not.Contain("@@").And.Not.Contain("PENDING").And.Not.Contain("INTERIM"), "every placeholder filled");
            Assert.That(Regex.IsMatch(Record_, @"@[A-Z0-9]+@"), Is.False, "no placeholder of the record's tool left");
            List<string> Controls = Regex.Matches(Record_, @"(?m)^\| (VE\d{2}) \| [^|\n]+ \| [^|\n]+ \|$").Select(M => M.Groups[1].Value).ToList();
            Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Count).Select(I => $"VE{I:00}")).And.Count.GreaterThanOrEqualTo(19));
            Assert.That(Regex.Matches(Record_, @"(?m)^\| VE\d{2} \| [^|\n]+ \| \d+ failed").Count, Is.EqualTo(Controls.Count), "each seen");
            Assert.That(Read("docs", "ai-context", "history", "README.md"), Does.Contain($"the negative controls VE01 to VE{Controls.Count:00};")
                .And.Contain("| §HK, with the text moved from `../current-state.md`, `../../../CLAUDE.md` and `../README.md` (the router)"));
            // no private value: no address but loopback's own, no e-mail address, no home folder, no code
            Assert.That(Regex.Matches(File, @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").Select(M => M.Value).Where(V => V != "127.0.0.1"), Is.Empty);
            Assert.That(Regex.IsMatch(File, @"[\w.+-]+@[\w-]+\.[a-z]{2,}"), Is.False, "no e-mail address");
            Assert.That(File, Does.Not.Contain("/home/"));
            Assert.That(Regex.IsMatch(File, @"\b[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}\b"), Is.False, "no setup or pairing code");
            Assert.That(Paragraph("**The evidence**"), Does.Contain("`~/campertron-v070-pr-e-evidence/`").And.Contain("No password, cookie, token or setup code is kept."));
            // nothing it claims beyond what happened: no later pull request, no release step
            Assert.That(V070PlanTests.Claims(Written()), Is.Empty);
            Assert.That(V061PublicationTests.Claims(Written()), Does.Not.Contain("an announcement happened").And.Not.Contain("a person tested the published release"));
            Assert.That(Paragraph("**The approval** [V]"), Does.Contain("\"Shaun has explicitly approved PR E, including the necessary release-validation workflow modifications.\"")
                .And.Contain("\"Do not begin PR F. Do not create a release candidate or publish anything.\"")
                .And.Contain("\"Do not confuse successful packaging with successful Web hosting.\"")
                .And.Contain("\"Manual workflow dispatches or reruns remain separately gated.\"")
                .And.Contain("Not authorized by it, and not done: PR F or any later pull request, a manual dispatch or rerun, a candidate, a tag, a publication,"));
        }

        [Test]
        public void PR260sChecks_MergeAndCleanup_AreRecorded()
        {
            string Merge = Paragraph("**PR #260's checks and merge** [V]");
            Assert.That(Merge, Does.Contain("`6d4ae465c38e193a6c4c43d7161c92d421aac47b`, its head")
                .And.Contain("CI #600 (49279396223, `pull_request`, attempt 1) ran on the tested merge `abb8ccf56f1b59693905aaafbcc6558fdddaa79a`")
                .And.Contain("Release dry run #250 (49279396266, attempt 1,").And.Contain("28 a success and 2 skipped")
                .And.Contain("No job failed; nothing was dispatched or rerun.")
                .And.Contain("merged on 2026-12-14 at 12:08:37 UTC as `bdd4bf2698248ec9534b0f999f3c7b5d113ee2e7` (parents `a825544` and `6d4ae46`), a merge commit whose tree is the tested merge's and the head's exactly (`5c78f22c539991d067b3c17f4cf28f5df386f9df`)")
                .And.Contain("Post-merge CI #601 (49282712022, `push`, on `bdd4bf2`, attempt 1,")
                .And.Contain("`CampertronUnitTests` 6,174 passed and 44 skipped of 6,218").And.Contain("\"Total 1986: passed 1923, failed 0, not executed 0\""));
            Assert.That(Paragraph("**The cleanup** [V]"), Does.Contain("`v0.7.0/pr-d-lan-hosting`").And.Contain("was deleted locally and remotely and the references pruned").And.Contain("the one stash of 2026-11-28 kept"));
            Assert.That(Paragraph("**The starting state** [V]"), Does.Contain("`master` and `origin/master` at `bdd4bf2698248ec9534b0f999f3c7b5d113ee2e7` (tree `5c78f22c539991d067b3c17f4cf28f5df386f9df`)").And.Contain("No newer work."));
            Assert.That(Paragraph("**The published state** [V]"), Does.Contain("`6376b3cb0b1806cefb890b53c3c372dbaefa92be`, on `72b4f3d6842d369ffdcd3ca5c4ce86cb5c614c1e`")
                .And.Contain("SHA-256 `f924961cd31d716e5c082fa614b7e86be909957a65e32c1ba85a2a36bee5361b`")
                .And.Contain("`sha256:61f32d4afc3219bc905baef44dc281a03917ba872637655d2c87f8544274fff8`").And.Contain("Unchanged."));
            // §HJ said this merge was owed to the next record; §HK is that record
            Assert.That(PublicationTests.MovedHK("§Changes on `master` since `v0.6.1`: the merges"), Is.EqualTo("PR #259's merge is recorded in §HJ; PR #260's is owed to the next record. The earlier ones: §GF to §HI."));
        }

        [Test]
        public void ThePackagesBefore_WhatWasBuilt_AndTheTests_AreRecorded_WithTheTestsThatHoldThem()
        {
            Assert.That(Paragraph("**The packages before the change** [V]"), Does.Contain("Release dry run #250's eight GUI archives")
                .And.Contain("linux-arm 392 files, linux-arm64, linux-x64, osx-arm64 and osx-x64 393, win-x86 394, win-arm64 and win-x64 395")
                .And.Contain("87 `Microsoft.AspNetCore*.dll`").And.Contain("`Microsoft.AspNetCore.App` 11.0.1")
                .And.Contain("no job required that they must, and none started the web UI in them").And.Contain("`tcp-ipv6-exchange=ok` on all eight smoke jobs"));
            string Built = Paragraph("**What was built** [V]");
            Assert.That(Built, Does.Contain("`CampertronGUI/WebInterfaceProbe.cs` (new)").And.Contain("never a fixed wait").And.Contain("A failed step stops the web interface first.")
                .And.Contain("`SmokeConsole`").And.Contain("`GUI_SMOKE_SECRET_SHAPE`, `_smoke_redacted`").And.Contain("its rule unchanged")
                .And.Contain("No job, target, permission, gate, scan, attestation or publication path changed.")
                .And.Contain("every other forbidden member is still checked in it").And.Contain("`DesktopWebHost.cs` changed in one comment only."));
            // each test the record names is in the suite
            string Tests = Paragraph("**The tests** [V]");
            Assert.That(Tests, Does.Contain("`SmokeTestTests` 16 tests, 17 cases (before 10)").And.Contain("`V070NativeWebTests` (11 tests, 11 cases; `function/Base`)").And.Contain("1,034 cases (before 958)"));
            string Smoke = Read("CampertronGUITests", "SmokeTestTests.cs");
            foreach (string Name in new[] { "WebInterface_AtAPortInUse_FailsTheStart_AndTheWindowCloses", "WebSecrets_ASetupCodeInTheOutput_Fails_WithoutShowingIt", "FreeLoopbackPort_IsFreeOnBothLoopbackAddresses",
                "SmokeConsole_WritesBothStreamsOn_AndRecordsThem", "Answers_WithoutAWebUi_AreUnreachable_AndFailTheLine" })
            {
                Assert.That(Smoke, Does.Contain("public void " + Name + "()"), Name);
            }
            Assert.That(Smoke, Does.Contain("public void Answers_AskEachLoopbackAddressOnItsOwn_AndSayASessionCookie(string Address, string Expected)"));
            Assert.That(Regex.Matches(Smoke, @"(?m)^\s*\[(Test|AvaloniaTest|TestCase)\b").Count, Is.EqualTo(28), "17 cases until §HR, ten more since (TD-93), one more since §ID");
            // the policy's count is the run's: test-coverage names it
            // (the row said 1,034 until §IE, which counted §IB's 1,035 and its own three; 1,038 until §IF, which added seven)
            Assert.That(Read("docs", "ai-context", "test-coverage.md"), Does.Contain("| Release policy (`.github/release-policy/test-release-policy.sh`) | — | 1,045 | — | 1,045 passed (1,035 from §IB, which this row did not count, to §ID; 3 more since §IE; 7 more since §IF) |"));
        }

        [Test]
        public void ThePublishedGuiRun_TheFirstRuns_AndThePlatforms_ClaimNoMoreThanRan()
        {
            string Run = Paragraph("**The published GUI in a nested session** [V]");
            Assert.That(Run, Does.Contain("inside `.github/test-network/run-contained.sh` and `unshare -rm` with a tmpfs over the home folders")
                .And.Contain("`check_gui_smoke_run` accepting them with `linux-x64 X64` (and refusing them for `linux-arm64 Arm64`)")
                .And.Contain("`web-start=running rid=linux-x64 arch=X64 listen=this-computer port=35911 starts=1`")
                .And.Contain("`web-health=ok ipv4=200 ipv6=200 body=ok pages=setup host-check=400 session-cookies=none`")
                .And.Contain("`web-released=yes ipv4=refused ipv6=refused restart=none`").And.Contain("`web-secrets=none setup-code=absent keys=absent paths=absent`")
                .And.Contain("no password file and no `Web.yaml`").And.Contain("0 packets beyond loopback and 0 DNS packets"));
            string First = Paragraph("**This pull request's first runs** [V]");
            Assert.That(First, Does.Contain("CI #602 (49298823982, `pull_request`, attempt 1)").And.Contain("`V070LanWebTests.TheCurrentState_SaysPrDIsMerged_AndAuthorizesPrDAlone`")
                .And.Contain("Neither was rerun.").And.Contain("are owed to the next record"));
            string Platforms = Paragraph("**Platforms** [V where said; I otherwise]");
            Assert.That(Platforms, Does.Contain("natively on linux-x64 and linux-arm64 (`smoke`, under `xvfb-run`) and on win-x64, win-arm64, osx-x64 and osx-arm64 (`native-smoke`)")
                .And.Contain("never native 32-bit Windows").And.Contain("linux-arm's GUI runs nowhere").And.Contain("and none is claimed here."));
            Assert.That(Paragraph("**Limitations:**"), Does.Contain("never the local network's choice (D198), a real browser, a firewall prompt, a screen reader or a person's use")
                .And.Contain("a value it never saw cannot be looked for"));
            Assert.That(Paragraph("**Owed**"), Does.Contain("this pull request's later checks, its native smoke results, its merge, post-merge CI and cleanup, to the next record").And.Contain("then PR F with its own approval"));
        }

        // ---- D199, ER-28, ER-54 and the documents they amend ----

        [Test]
        public void D199_IsIndexedAndRecorded_AfterD198_AndD195sStatusNamesIt()
        {
            string Index = Read("docs", "ai-context", "decisions.md");
            Assert.That(Index, Does.Contain("the current index of the decisions D1 to D216 and").And.Contain("A new decision takes the next free ID, D217").And.Not.Contain("| D217 |"));
            string Row = Index.Split('\n').Single(L => L.StartsWith("| D199 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("[D199](history/decision-log-d181.md#d199)").And.Contain("| 2026-12-14 | current | — | ER-28, ER-54; `release-process.md` §Release workflow; business-rules-gui §52; `v0.7.0-plan.md` |")
                .And.Contain("the GUI smoke test's web interface step").And.Contain("with the target's RID and process architecture").And.Contain("the web UI and its framework required in both apps' packages"));
            Assert.That(Row.Length, Is.LessThanOrEqualTo(1_000));
            Assert.That(Index.Split('\n').Single(L => L.StartsWith("| D195 |", StringComparison.Ordinal)), Does.Contain("current (approved; PR B to PR E implemented by D196 to D199, PR F not begun; amends D62, D76, D81, D83)"));
            string Log = Read("docs", "ai-context", "history", "decision-log-d181.md");
            Match Record_ = Regex.Match(Log, @"\n### D199\b[^\n]*\n(.*?)(?=\n### D|\z)", RegexOptions.Singleline);
            Assert.That(Record_.Success, Is.True, "D199's record follows D198's in the log after D180");
            Assert.That(Log.IndexOf("\n### D198", StringComparison.Ordinal), Is.LessThan(Log.IndexOf("\n### D199", StringComparison.Ordinal)));
            string D199 = Record_.Groups[1].Value;
            for (int I = 1; I <= 7; I++)
            {
                Assert.That(D199, Does.Contain("(" + I + ")"), "(" + I + ")");
            }
            Assert.That(D199, Does.Contain("**Evidence:**").And.Contain("**Stated rationale:**").And.Contain("§HK").And.Contain("linux-arm's GUI runs nowhere")
                .And.Contain("\"Do not confuse successful packaging with successful Web hosting\""));
            Assert.That(D199.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
        }

        [Test]
        public void ER28AndER54_HaveTheSmokeTest_AndTheIndexLineSaysIt()
        {
            string Rules = Read("docs", "ai-context", "engineering-rules.md");
            Assert.That(Rules, Does.Contain("ER-01 to ER-57 are permanent").And.Not.Contain("ER-58"));
            Assert.That(Rules, Does.Contain("  Since D199 (`v0.7.0`'s PR E, record §HK) the GUI's built-in smoke test also starts the web interface the GUI hosts (ER-54) through its Web interface card")
                .And.Contain("each step passing `check_gui_smoke_run` its RID and `EXPECTED_PROCESS_ARCH`, which `web-start` must name")
                .And.Contain("never the local network's choice, a real browser, a firewall prompt or a person's use: never claim them")
                .And.Contain("then the negative controls of history/validation/hi_v0.7.0.md §HK."));
            string Er54 = Part(Rules, "ER-54 The hosted web UI", "### ");
            Assert.That(Er54, Does.Contain("\n  **The smoke test** (D199, `v0.7.0`'s PR E; record §HK; ER-28). `CampertronGUI --smoke-test`'s `WebInterfaceProbe` is the one part of the GUI that makes an HTTP request or opens a socket")
                .And.Contain("it starts and stops the web interface only through the card's Start and Stop, on this computer only").IgnoreCase);
            Assert.That(Er54.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(Rules, Does.Contain("(since D119) `guided-setup` and (since D199) `web-start` to `web-released` and `web-secrets` lines in step with `check_gui_smoke_report`."));
            string Line = Read("CLAUDE.md").Split('\n').Single(L => L.StartsWith("- ER-28 ", StringComparison.Ordinal));
            Assert.That(Line, Does.EndWith(" (§GO). Since D199 the GUI smoke test also runs its hosted web UI on loopback (§HK)."));
            // the line as it was until §HK
            Assert.That(PublicationTests.MovedHK("Invariant index: ER-28"), Does.EndWith("Since D188 web mode's container smoke test always goes on to a container's Beam receive through ports published on loopback only (§GO)."));
        }

        [Test]
        public void TheReleaseProcess_TheRules_TheMapsAndTheProcedures_DescribeTheStep()
        {
            string Process = Read("docs", "ai-context", "release-process.md");
            Assert.That(Process, Does.Contain("since D199 every package of both apps (the GUI hosts the web UI, D197) `CampertronWeb.dll`, `Microsoft.AspNetCore.dll` and Kestrel's server")
                .And.Contain("(since D199 the refusal says so; until then it called that framework the console's alone)")
                .And.Contain("Since D199 (`v0.7.0`'s PR E) the report has the web interface's six lines (ER-28)")
                .And.Contain("this version and, since D199, the RID and process architecture"));
            string Gui = Read("docs", "ai-context", "business-rules-gui.md");
            string R52 = Gui[Gui.IndexOf("\n## 52. GUI web interface (decision D197;", StringComparison.Ordinal)..];
            Assert.That(R52, Does.Contain("and PR E's smoke test (D199; record §HK)").And.Contain("- [V] **The smoke test** (D199, `v0.7.0`'s PR E; ER-28).")
                .And.Contain("nothing is opened, saved or set but `Web.keys`").And.Not.Contain("the smoke test's step (PR E)"));
            Assert.That(R52.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(Read("docs", "ai-context", "architecture.md"), Does.Contain("Since D199 (`v0.7.0`'s PR E) it also starts and stops the web interface the GUI hosts through its card, on loopback (`WebInterfaceProbe`, ER-28, ER-54)"));
            Assert.That(Read("docs", "ai-context", "console-to-gui-map.md"), Does.Contain("since D199 the web interface it hosts started by its card on loopback, answering, stopped and its port released"));
            Assert.That(Read("docs", "ai-context", "feature-inventory.md"), Does.Contain("since D199 also of the web interface it hosts, on loopback (ER-28)"));
            Assert.That(Read("docs", "ai-context", "repository-map.md"), Does.Contain("| `WebInterfaceProbe.cs` | D199 (`v0.7.0`'s PR E, ER-28, ER-54): the smoke test's web interface step."));
            Assert.That(Read("docs", "ai-context", "maintainer-procedures.md"), Does.Contain("Since D199 it also starts the web interface on a free loopback port and writes `Web.keys` into that folder, so run it inside `.github/test-network/run-contained.sh`"));
            Assert.That(Read("docs", "ai-context", "build-and-test.md"), Does.Contain("since D199 starts the web interface on a free loopback port (writes Web.keys)")
                .And.Contain("And since §HK, `v0.7.0`'s PR E, the native validation and the packaging checks"));
        }

        // ---- the code the records name ----

        [Test]
        public void TheCode_IsWhatTheRecordsSay_TheStepTheLinesTheTargetAndThePackages()
        {
            string Probe = Read("CampertronGUI", "WebInterfaceProbe.cs");
            Assert.That(Probe, Does.Contain("internal sealed class WebInterfaceProbe").And.Contain("UseProxy = false, AllowAutoRedirect = false, UseCookies = false")
                .And.Contain("DesktopWebHost.LaunchForbidden = true;").And.Contain("_ViewModel.WindowLauncher = Launch;").And.Contain("\"http://[::1]:\" + At + HealthPath")
                .And.Not.Contain("Process.Start").And.Not.Contain("Dns.").And.Not.Contain("IPAddress.Any").And.Not.Contain("IPv6Any"));
            string Smoke = Read("CampertronGUI", "SmokeTest.cs");
            Assert.That(Smoke, Does.Contain("SmokeConsole Recorded = SmokeConsole.Install();").And.Contain("(Application.Current as App)?.StopWebInterface(Console.Error);")
                .And.Contain("\"the web interface was still on after the application ended\"").And.Contain("\"the web interface was never started\""));
            // the probe starts nothing of its own: only the desktop's host makes a WebInterfaceHost
            Assert.That(Sources("CampertronGUI").Where(F => File.ReadAllText(F).Contains("new WebInterfaceHost(", StringComparison.Ordinal)).Select(Path.GetFileName), Is.EqualTo(new[] { "DesktopWebHost.cs" }));
            // the release policy: the six keys in their places, the target, the secret shape
            string Policy = Read(".github", "release-policy", "release-policy.sh");
            Match Keys = Regex.Match(Policy, @"GUI_SMOKE_KEYS=""([^""]+)""");
            Assert.That(Keys.Success, Is.True);
            List<string> Order = Keys.Groups[1].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
            Assert.That(Order.IndexOf("web-start"), Is.EqualTo(Order.IndexOf("guided-setup") + 1));
            Assert.That(Order.GetRange(Order.IndexOf("web-start"), 5), Is.EqualTo(WebKeys.Take(5)));
            Assert.That(Order.IndexOf("close-requested"), Is.EqualTo(Order.IndexOf("web-released") + 1));
            Assert.That(Order.IndexOf("web-secrets"), Is.EqualTo(Order.IndexOf("closing") + 1));
            Assert.That(Order.IndexOf("shutdown"), Is.EqualTo(Order.IndexOf("web-secrets") + 1));
            Assert.That(Policy, Does.Contain("GUI_SMOKE_SECRET_SHAPE=").And.Contain("_smoke_redacted()").And.Contain("listen=this-computer port=[1-9][0-9]{3,4} starts=1\\$")
                .And.Contain("Microsoft.AspNetCore.App $m.x (the web UI's framework, which the console and the GUI bundle), and no other framework"));
            // the workflow: the package step for both apps and the target passed by both GUI smoke steps
            string Workflow = Read(".github", "workflows", "release.yml");
            Assert.That(Workflow, Does.Contain("for file in CampertronWeb.dll Microsoft.AspNetCore.dll Microsoft.AspNetCore.Server.Kestrel.Core.dll; do")
                .And.Contain("select(.name == \"Microsoft.AspNetCore.App\")] | length == 1"));
            Assert.That(Regex.Matches(Workflow, @"check_gui_smoke_run [^\n]*\\\n\s+""\$RID"" ""\$EXPECTED_PROCESS_ARCH""").Count, Is.EqualTo(2), "smoke and native-smoke pass the target");
            Assert.That(Workflow, Does.Not.Contain("WebInterfaceProbe").And.Not.Contain("DesktopWebHost").And.Not.Contain("WebInterfaceHost"));
        }

        // ---- the plan, the current state and the roadmap ----

        [Test]
        public void ThePlan_SaysPrEIsDone_AndPrFNotBegun()
        {
            string Plan_ = Plan();
            string Stands = Part(Plan_, "Where it stands");
            Assert.That(Stands, Does.Contain("- **PR E** (§HK, D199): the native validation and the packaging checks.")
                .And.Contain("linux-arm's GUI runs nowhere. No product change.")
                .And.Contain("- **The site** (§HT, PR #270): its update (G10's site part), with its own approval:"), "(since §HL PR F is done: V070GuidesTests; since §HM the readiness: V070ReadinessTests; since §HN the candidate: V070Candidate253Tests; since §HO the notes: V070CuratedNotesTests; since §HQ the publication: V070PublicationTests)");
            Assert.That(Plan_, Does.Contain("Since D199 (§HK) the step exists and names each target's RID and process architecture in its report."));
            Assert.That(V070PublicationTests.Claims(Plan_), Is.Empty);
            Assert.That(Plan_.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
        }

        [Test]
        public void TheCurrentState_SaysPrEIsMerged_AndAuthorizesPrEAlone()
        {
            // (as the current state said it from §HK until §HL, which moved each place it rewrote; V070GuidesTests reads it since)
            string Now = Current();
            Assert.That(PublicationTests.MovedHL("The top: Last verified"), Does.StartWith("Last verified: 2026-12-14 UTC (after `v0.7.0`'s PR E, §HK; earlier ones: §HJ back to §DE; former text: §HK)."));
            Assert.That(PublicationTests.MovedHL("Repository: `master`"), Does.Contain("and `v0.7.0`'s PR B to PR E (§HH to §HK; D196 to D199): the desktop GUI hosts the web UI, on this computer only unless its user chooses one address of the local network for a start. Former text: §HK."));
            Assert.That(PublicationTests.MovedHL("Repository: the validation baseline"), Does.StartWith("- The .NET validation baseline since §HK:").And.Contain("1,034 release-policy cases"));
            string Changes = PublicationTests.ChangesSinceV061UntilHQ();
            Assert.That(Changes, Does.Contain("- **`v0.7.0`'s PR E, the native smoke test and package checks: D199:** PR #261; §HK."));
            Assert.That(PublicationTests.MovedHL("§Changes on `master` since `v0.6.1`: the merges"), Is.EqualTo("PR #260's merge is recorded in §HK; PR #261's is owed to the next record. The earlier ones: §GF to §HJ."));
            string Position = PublicationTests.MovedHL("Roadmap position: `v0.7.0`, authorized now, not authorized and what is next");
            Assert.That(Position, Does.Contain("PR B to PR E (D196 to D199, §HH to §HK) added the hosted web infrastructure, the Web interface card, its choice of one local address for a start and the release's smoke test of it on loopback; PR F is not begun."));
            Assert.That(Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's instruction of 2026-12-14 UTC, after Microsoft 365 Copilot's review of PR D: `v0.7.0`'s PR E, its workflow changes included): the native validation and packaging checks, their tests and records (D199, §HK), their pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = Position.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "a rerun", "another dispatch", "publication recovery", "another candidate or version", "a change of the notes or the product beyond PR E", "a change of `campertron-unraid`, its template or the listing",
                "a resubmission", "a hosted setting or ruleset", "`v0.7.0`'s PR F and an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(Position, Does.Contain("- Next: Microsoft 365 Copilot's review of this report, then `v0.7.0`'s PR F, the user guides and screenshots, with its own approval."));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            // the open risks: where it was seen, and the macOS runners' line shorter, its full text in §HK
            string Risks = Part(Now, "Open risks");
            Assert.That(Risks, Does.Contain("- **Seen on Linux only** (the full text: §FL; former text: §HK):").And.Contain("D192's words and D197's and D198's web interface (elsewhere D199's smoke test only);")
                .And.Contain("- **Hosted macOS runners (§GG):** the native osx-arm64 smoke test, which a publication needs, was at times never given a runner (§GG, §GV);").And.Contain("The full text: §HK; former text: §HQ, §IE, §IG, §IH, §IJ, then §IT."));
            Assert.That(PublicationTests.MovedIJ("Open risks: hosted macOS runners"), Does.EndWith("The full text: §HK; former text: §HQ, §IE, §IG, then §IH."), "from §IH until §IJ");
            Assert.That(PublicationTests.MovedIH("Open risks: hosted macOS runners"), Does.EndWith("The full text: §HK; former text: §HQ, §IE, then §IG."), "from §IG until §IH");
            Assert.That(PublicationTests.MovedIE("Open risks: the hosted macOS runners"), Does.StartWith("- **Hosted macOS arm64 runners (§GG):**").And.EndWith("The full text: §HK; former text: §HQ."), "until §IE");
            Assert.That(PublicationTests.MovedHQ("Open risks: the hosted macOS arm64 runners"), Does.EndWith("A tag run's artifacts last 7 days. The full text: §HK."), "until §HQ");
            Assert.That(PublicationTests.MovedHK("Open risks: hosted macOS arm64 runners"), Does.Contain("was three times never given a runner on 2026-12-08, and again in PR #245's dry run #243 (§GV)"));
            Assert.That(PublicationTests.MovedHK("Open risks: seen on Linux only"), Does.Contain("(the full text: §FL; earlier accounts: §EM, §EN, §EO, §ER, §FK; former text: §GV, §HI, then §HJ)"));
            Assert.That(PublicationTests.MovedHQ("Latest release: `v0.6.1`"), Does.Contain("- **`v0.6.1`, Latest and immutable:**"));
            // (the baseline §HK named, 8,186 tests, was test-coverage's until §HL; since, V070GuidesTests compares the current one)
            Assert.That(PublicationTests.MovedHL("Repository: the validation baseline"), Does.StartWith("- The .NET validation baseline since §HK: 8,186 tests (6,229 unit, 946 GUI, 1,011 web;"));
        }

        // ---- the routes, the labels and the core ----

        [Test]
        public void TheRoutesLabelsAndCore_NameRecordHK_D199_TheNextFreeLabels_AndKeepTheHeadroom()
        {
            string Router = DocumentationTests.Router();
            // (the router's places as §HK left them, until §HL moved them; since, V070GuidesTests reads the router, the history's
            // labels, the procedures' next label and TD-91)
            Assert.That(Router, Does.Contain("`decisions.md` (the index of D1 to D216 and R1 to R8;"));
            Assert.That(PublicationTests.MovedHL("The router's authority map: `v0.7.0`"), Does.Contain("its evidence: records §HG to §HK (PR B to PR E: D196 to D199) | `v0.7.0-plan.md` |"));
            Assert.That(PublicationTests.MovedHL("The router's route: `v0.7.0`"), Does.Contain("| records §HG to §HK; decisions D62, D76, D81, D83, D115, D144, D195 to D199; ER-06, ER-28, ER-36,"));
            Assert.That(PublicationTests.MovedHL("The router's maintenance: the next labels"), Does.Contain("New records take the next free label: decisions D200, technical debt TD-91, open questions #68, validation records §HL, §HM and so on (in `history/validation/hi_v0.7.0.md`,"));
            string History = Read("docs", "ai-context", "history", "README.md");
            Assert.That(History, Does.Contain("decisions D1 to D216 and")
                .And.Contain("| D1 to D216, R1 to R8 |").And.Contain("| ER-01 to ER-57 |")
                .And.Contain("§HK (PR #260's completion, and `v0.7.0`'s PR E, the native validation and the packaging checks, D199, 2026-12-14) follows §HJ in `validation/hi_v0.7.0.md`"));
            Assert.That(Read("docs", "ai-context", "open-questions.md"), Does.Not.Contain("\n| #69 |"), "no new question");
            // the core
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            Assert.That(Paragraph("**The core's headroom** [V]"), Does.Contain("At `bdd4bf2` the core was 122,087 characters (`CLAUDE.md` 45,610, the router 51,576, `current-state.md` 24,901): 3,913 below the tests' cap of 126,000")
                // (the core as §HK left it; since §HL the core is §HL's: V070GuidesTests)
                .And.Contain("is 122,137 after it (45,687, 51,565 and 24,885)")
                .And.Contain("3,863 below the tests' cap of 126,000, 7,863 below the policy's warning at 130,000 and 17,863 below its limit of 140,000"));
            string Record_ = Record();
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record_), Is.EqualTo(12), "§HK holds seven blocks of the current state, one of CLAUDE.md and four rows or lines of the router");
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(7));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./\.\./CLAUDE\.md`\*\* \(").Count, Is.EqualTo(1));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(4));
            Assert.That(PublicationTests.MovedHK("The router's maintenance: the next labels"), Does.Contain("decisions D199, technical debt TD-91, open questions #68, validation records §HK, §HL and so on (in `history/validation/hi_v0.7.0.md`"));
            Assert.That(PublicationTests.MovedHK("The router's authority map: decisions"), Does.Contain("`decisions.md` (the index of D1 to D198 and R1 to R8;"));
            // each rewritten place of the current state names §HK
            Assert.That(Regex.Matches(Current() + "\n" + PublicationTests.StateUntilHL(), @"(Former (text|lines|line)|former text|The full text): [^\n]*§HK\b", Loose).Count, Is.GreaterThanOrEqualTo(7));
        }
    }
}
