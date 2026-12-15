using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §HI and v0.7.0's PR C, read as files of the repository: PR #258's checks, its two approved reruns, its merge and
    // cleanup; the published state unchanged; D197, the desktop GUI's web interface, indexed and recorded, with ER-54's desktop
    // paragraph and its correction (Stopped, not Failed), ER-06's, ER-36's and ER-52's sentences, business rule §52 and the
    // documents it amends; the code they name (DesktopWebHost, the card, the GUI's reference to the web project, the test
    // assembly's own Main, no release workflow changed); the plan, the current state, the routes and labels; and the core's
    // headroom with the blocks §HI moved out of it first, the first record of a new file. Read-only; nothing is run, fetched or
    // written.
    public class V070DesktopWebTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Record() => PublicationTests.RecordHI();
        private static string Plan() => Read("docs", "ai-context", "v0.7.0-plan.md");
        private static string File_() => Read("docs", "ai-context", "history", "validation", "hi_v0.7.0.md");

        // §HI without the blocks it moved out of the core, which keep the former text as it was
        private static string Written()
        {
            string Record_ = Record();
            int Moved = Record_.IndexOf("**The text moved from the core**", StringComparison.Ordinal);
            Assert.That(Moved, Is.GreaterThan(0));
            return Record_[..Moved];
        }

        // a paragraph of §HI from its bold lead to the next bold lead at a line's start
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

        // the GUI project's own source files (never its build output)
        private static IEnumerable<string> GuiSources() => Directory.GetFiles(DocumentationTests.Repo("CampertronGUI"), "*.cs", SearchOption.AllDirectories)
            .Where(F => !F.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal) && !F.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal));

        // ---- the record ----

        [Test]
        public void RecordHI_StartsItsOwnFile_WithItsLabel_AndHasNoPlaceholderOrPrivateValue()
        {
            string File = File_();
            Assert.That(File, Does.StartWith("# Validation records from §HI: `v0.7.0`\n\n> **Historical record — not current authority.** Started on 2026-12-13 UTC by `v0.7.0`'s PR C (PR #259), because `hb_v0.6.1.md`, the file of the records from §HB, neared its size recommendation with §HH (222,567 bytes of about 250 KB,"));
            Assert.That(Regex.Matches(File, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "HI", "HJ", "HK", "HL", "HM", "HN", "HO", "HP" }).Or.EqualTo(new[] { "HI", "HJ", "HK", "HL", "HM", "HN" }).Or.EqualTo(new[] { "HI", "HJ", "HK", "HL", "HM" }).Or.EqualTo(new[] { "HI", "HJ", "HK", "HL" }).Or.EqualTo(new[] { "HI", "HJ", "HK" }).Or.EqualTo(new[] { "HI", "HJ" }).Or.EqualTo(new[] { "HI" }), "§HI begins its file (since §HJ, §HJ follows it: V070LanWebTests; since §HK, §HK: V070NativeWebTests; since §HN, §HN: V070Candidate253Tests)");
            Assert.That(File, Does.Contain("\n### HI. PR #258's completion, and `v0.7.0`'s PR C: the desktop GUI's web interface (D197; ER-54 amended)\n"));
            // the file it follows ends at §HH, near its size recommendation, and stays as it was
            string Before = Read("docs", "ai-context", "history", "validation", "hb_v0.6.1.md");
            Assert.That(Regex.Matches(Before, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).Last(), Is.EqualTo("HH"));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(Before), Is.EqualTo(222_567), "hb_v0.6.1.md is unchanged");
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File), Is.LessThan(250_000));
            Assert.That(File.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_004), "no line over 1,000 characters but a quoted core line's");
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "§HI's own lines");
            string Record_ = Record();
            Assert.That(Record_, Does.Not.Contain("@@").And.Not.Contain("PENDING").And.Not.Contain("INTERIM"), "every placeholder filled");
            List<string> Controls = Regex.Matches(Record_, @"(?m)^\| (VC\d{2}) \| [^|\n]+ \| [^|\n]+ \|$").Select(M => M.Groups[1].Value).ToList();
            Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Count).Select(I => $"VC{I:00}")).And.Count.GreaterThanOrEqualTo(14));
            Assert.That(Regex.Matches(Record_, @"(?m)^\| VC\d{2} \| [^|\n]+ \| (\d+ failed|`check-docs\.sh`)").Count, Is.EqualTo(Controls.Count), "each seen");
            Assert.That(Read("docs", "ai-context", "history", "README.md"), Does.Contain($"the negative controls VC01 to VC{Controls.Count:00};")
                .And.Contain("| §HI, with the text moved from `../current-state.md`, `../../../CLAUDE.md` and `../README.md` (the router)"));
            // no private value: no address but loopback, no e-mail address, no home folder, no code
            Assert.That(Regex.Matches(File, @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").Select(M => M.Value).Where(V => V != "127.0.0.1"), Is.Empty);
            Assert.That(Regex.IsMatch(File, @"[\w.+-]+@[\w-]+\.[a-z]{2,}"), Is.False, "no e-mail address");
            Assert.That(File, Does.Not.Contain("/home/"));
            Assert.That(Regex.IsMatch(File, @"\b[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}\b"), Is.False, "no setup or pairing code");
            Assert.That(Paragraph("**The evidence**"), Does.Contain("`~/campertron-v070-pr-c-evidence/`").And.Contain("No password, cookie, token or setup code is kept."));
            // nothing it claims beyond what happened: no later pull request, no network hosting, no release step
            Assert.That(V070PlanTests.Claims(Written()), Is.Empty);
            Assert.That(V061PublicationTests.Claims(Written()), Does.Not.Contain("an announcement happened").And.Not.Contain("a person tested the published release"));
            Assert.That(Paragraph("**The approval** [V]"), Does.Contain("\"You are authorized to complete PR C autonomously, including implementation, testing, documentation, PR creation, compliant merge, post-merge verification, and safe branch cleanup. Do not begin PR D, E or F.\"")
                .And.Contain("\"A configuration containing networkListening: true must still produce a loopback-only desktop host.\"")
                .And.Contain("\"1. Existing transfer/Beam handling. 2. Hosted Web interface. 3. Desktop monitoring.\"")
                .And.Contain("\"Add a contained Linux process-level test proving that SIGTERM terminates the GUI while its hosted Web interface is running.\"")
                .And.Contain("Not authorized by it, and not done: PR D or any later pull request, a manual dispatch or rerun, a release workflow change,"));
        }

        [Test]
        public void PR258sChecks_ItsTwoApprovedReruns_MergeAndCleanup_AreRecorded()
        {
            string Merge = Paragraph("**PR #258's checks, reruns and merge** [V]");
            Assert.That(Merge, Does.Contain("`7d11445df5e747102fb5613a974d062d04339707`, its head")
                .And.Contain("CI #596 (49153350660, `pull_request`) ran on the tested merge `a884a3da2f99abe6a89f9a5634ff089faf90bbb5`")
                .And.Contain("\"error: Response status code does not indicate success: 500 (Server encountered an internal error. Please try again after some time.)\"")
                .And.Contain("its log names no vulnerable package")
                .And.Contain("\"This approval covers only the two identified failed job reruns and their normal completion workflow.\"")
                .And.Contain("only the two failed jobs were rerun").And.Contain("No commit was made to start a run.")
                .And.Contain("28 a success and 2 skipped")
                .And.Contain("merged on 2026-12-13 at 20:25:18 UTC as `c6f70c63338fab6c92edae670341c1833792a7d0` (parents `d354037` and `7d11445`), a merge commit whose tree is the tested merge's and the head's exactly (`038da4f581be7d1b75b3881844e2d8891f59c15e`)")
                .And.Contain("Post-merge CI #597 (49159462440, `push`, on `c6f70c6`, attempt 1,")
                .And.Contain("\"Total 1986: passed 1923, failed 0, not executed 0\""));
            // a rerun the maintainer approved is said as one; nothing else was dispatched or rerun
            Assert.That(Merge, Does.Contain("Nothing else was dispatched or rerun."));
            Assert.That(Paragraph("**The cleanup** [V]"), Does.Contain("`v0.7.0/pr-b-hosted-web`").And.Contain("was deleted locally and remotely and the references pruned").And.Contain("the one stash of 2026-11-28 kept"));
            Assert.That(Paragraph("**The starting state** [V]"), Does.Contain("`master` and `origin/master` at `c6f70c63338fab6c92edae670341c1833792a7d0` (tree `038da4f581be7d1b75b3881844e2d8891f59c15e`)").And.Contain("No newer work."));
            Assert.That(Paragraph("**The published state** [V]"), Does.Contain("`6376b3cb0b1806cefb890b53c3c372dbaefa92be`, on `72b4f3d6842d369ffdcd3ca5c4ce86cb5c614c1e`")
                .And.Contain("SHA-256 `f924961cd31d716e5c082fa614b7e86be909957a65e32c1ba85a2a36bee5361b`")
                .And.Contain("`sha256:61f32d4afc3219bc905baef44dc281a03917ba872637655d2c87f8544274fff8`").And.Contain("Unchanged."));
            // §HH said this merge was owed to the next record; §HI is that record
            Assert.That(PublicationTests.MovedHI("§Changes on `master` since `v0.6.1`: the merges"), Is.EqualTo("PR #257's merge is recorded in §HH; PR #258's is owed to the next record. The earlier ones: §GF to §HG."));
        }

        [Test]
        public void WhatWasBuilt_TheDefectsCorrected_AndSigterm_AreRecordedWithTheTestsThatHoldThem()
        {
            string Built = Paragraph("**What was built** [V]");
            Assert.That(Built, Does.Contain("`CampertronGUI/DesktopWebHost.cs`").And.Contain("with no address (this computer only, never `Web.yaml`'s `networkListening`)")
                .And.Contain("never a shell").And.Contain("`DesktopWebHost.LaunchForbidden`").And.Contain("`Program.Main` now calls `Program.Run`, which runs `App.StopWebInterface`")
                .And.Contain("`RestartHooks.WebInterfaceOn`").And.Contain("`DesktopMonitoring.Lent`").And.Contain("Web mode and a hosted web UI without them are unchanged."));
            // each defect names a test the GUI suite holds
            string Defects = Paragraph("**Defects found and corrected before the first push** [V]");
            string Tests = Read("CampertronGUITests", "WebInterfaceTests.cs") + Read("CampertronGUITests", "BeamCardTests.WebInterface.cs");
            List<string> Named = Regex.Matches(Defects, @"`(?:BeamCardTests\.)?([A-Z][A-Za-z_]+_[A-Za-z_]+)`").Select(M => M.Groups[1].Value).Distinct().ToList();
            Assert.That(Named, Has.Count.GreaterThanOrEqualTo(4));
            foreach (string Name in Named)
            {
                Assert.That(Tests, Does.Contain("public void " + Name + "()"), Name);
            }
            Assert.That(Paragraph("**SIGTERM** [V]"), Does.Contain("exit code 143").And.Contain("the port no longer accepts a connection")
                .And.Contain("Linux only (`[Platform(\"Linux\")]`); no Windows or macOS claim is made."));
            string Probe = Read("CampertronGUITests", "WebInterfaceSigtermTests.cs");
            Assert.That(Probe, Does.Contain("[Platform(\"Linux\")]").And.Contain("143"));
            Assert.That(Read("CampertronGUITests", "CampertronGUITests.csproj"), Does.Contain("<GenerateProgramFile>false</GenerateProgramFile>"));
            Assert.That(Paragraph("**The dependency and its size** [V]"), Does.Contain("at `c6f70c6` 263 files and 150,755,764 bytes; at this branch's code 393 files and 178,791,643 bytes")
                .And.Contain("So no release workflow change is needed for this reference.").And.Contain("The other targets' sizes and contents were not measured"));
            Assert.That(Paragraph("**Limitations:**"), Does.Contain("no browser was opened, no screen reader run, and no person has used the card")
                .And.Contain("Windows and macOS: neither the card nor the hosted web UI ran there").And.Contain("the local network's choice is PR D's"));
        }

        // ---- D197, ER-54 and the documents they amend ----

        [Test]
        public void D197_IsIndexedAndRecorded_AfterD196_AndD195sStatusNamesIt()
        {
            string Index = Read("docs", "ai-context", "decisions.md");
            Assert.That(Index, Does.Contain("the current index of the decisions D1 to D201 and").And.Contain("A new decision takes the next free ID, D202").And.Not.Contain("| D202 |"));
            string Row = Index.Split('\n').Single(L => L.StartsWith("| D197 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("[D197](history/decision-log-d181.md#d197)").And.Contain("| 2026-12-13 | current | — | ER-54; business-rules-gui §52; `v0.7.0-plan.md` |")
                .And.Contain("never `networkListening`").And.Contain("the setup code on the screen only").And.Contain("SIGTERM ends the GUI (Linux)"));
            Assert.That(Row.Length, Is.LessThanOrEqualTo(1_000));
            Assert.That(Index.Split('\n').Single(L => L.StartsWith("| D195 |", StringComparison.Ordinal)), Does.Contain("current (approved; PR B to PR E implemented by D196 to D199, PR F not begun; amends D62, D76, D81, D83)"), "(since §HJ PR D too)");
            string Log = Read("docs", "ai-context", "history", "decision-log-d181.md");
            Match Record_ = Regex.Match(Log, @"\n### D197\b[^\n]*\n(.*?)(?=\n### D|\z)", RegexOptions.Singleline);
            Assert.That(Record_.Success, Is.True, "D197's record follows D196's in the log after D180");
            Assert.That(Log.IndexOf("\n### D196", StringComparison.Ordinal), Is.LessThan(Log.IndexOf("\n### D197", StringComparison.Ordinal)));
            string D197 = Record_.Groups[1].Value;
            for (int I = 1; I <= 9; I++)
            {
                Assert.That(D197, Does.Contain("(" + I + ")"), "(" + I + ")");
            }
            Assert.That(D197, Does.Contain("**Evidence:**").And.Contain("**Stated rationale:**").And.Contain("§HI").And.Contain("whatever `Web.yaml`'s `networkListening` says"));
        }

        [Test]
        public void ER54_HasTheDesktopGuisHost_ItsCorrection_AndItsIndexLine_AndER06ER36ER52NameIt()
        {
            string Rules = Read("docs", "ai-context", "engineering-rules.md");
            Assert.That(Rules, Does.Contain("ER-01 to ER-54 are permanent").And.Not.Contain("ER-55"));
            string Er54 = Part(Rules, "ER-54 The hosted web UI", "### ");
            Assert.That(Er54, Does.Contain("a host that stops without being asked is Stopped, its fixed words its problem (corrected by §HI: until then this rule said Failed, which the code never did)").And.Not.Contain("says so and is Failed"));
            Assert.That(Er54, Does.Contain("\n  **The desktop GUI's host** (D197, `v0.7.0`'s PR C; business-rules-gui §52; record §HI). Only `DesktopWebHost` starts it")
                .And.Contain("this computer only (`Address` null: never `Web.yaml`'s `networkListening`) unless the card's user chose one address of the local network for it (D198, below)")
                .And.Contain("never in the GUI tests (`DesktopWebHost.LaunchForbidden`)").And.Contain("a programmatic close and the system's shutdown never ask")
                .And.Contain("then the negative controls of history/validation/hi_v0.7.0.md §HI."));
            Assert.That(Er54.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            // the code says Stopped
            Assert.That(Read("CampertronWeb", "WebInterfaceHost.cs"), Does.Contain("EndedByItself"));
            Assert.That(Read("docs", "ai-context", "architecture.md"), Does.Contain("makes it Stopped with a fixed sentence as its problem (corrected by §HI").And.Not.Contain("makes it Failed with a fixed sentence"));
            Assert.That(Part(Rules, "ER-06 GUI startup", "### "), Does.Contain("Since D197 (`v0.7.0`'s PR C, ER-54) `Program.Main` hands its work to `Program.Run`"));
            Assert.That(Rules, Does.Contain("Since D197 (`v0.7.0`'s PR C, ER-54) it is lent to the hosted web interface with the window's `BlockHold` (`DesktopMonitoring.Lent`)")
                .And.Contain("Since D197 (`v0.7.0`'s PR C, ER-54) the restart is skipped, not held, while the desktop GUI's web interface is on (`RestartHooks.WebInterfaceOn`"));
            string[] Claude = Read("CLAUDE.md").Split('\n');
            string Line = Claude.Single(L => L.StartsWith("- ER-54 ", StringComparison.Ordinal));
            Assert.That(Line, Does.StartWith("- ER-54 The hosted web UI (D196): only through `WebInterfaceHost`;").And.Contain("; D197: the desktop GUI's by `DesktopWebHost` only,"));
            // (as they were from §HI until §HJ, which added D198's words: V070LanWebTests reads them since)
            Assert.That(PublicationTests.MovedHJ("Invariant index: ER-54"), Does.EndWith("one start at a time, nothing left listening; D197: the desktop GUI's by `DesktopWebHost` only, on this computer only, stopped before the monitoring."));
            Assert.That(PublicationTests.MovedHJ("Purpose: Beam and the web UI in the GUI"), Does.EndWith(" Since D197 the GUI hosts the web UI there, on this computer only."));
        }

        [Test]
        public void BusinessRule52_TheArchitecture_TheMap_AndTheDocumentsItAmends_DescribeTheDesktopsWebInterface()
        {
            string Gui = Read("docs", "ai-context", "business-rules-gui.md");
            string R52 = Gui[Gui.IndexOf("\n## 52. GUI web interface (decision D197; `DesktopWebHost`, `WebInterfaceViewModel`, `WebInterfaceView`, `DesktopWebWording`, Settings > System)\n", StringComparison.Ordinal)..];
            foreach (string Lead in new[] { "**What it is.**", "**On this computer only.**", "**The port.**", "**The states,**", "**The browser.**", "**The setup code.**", "**The monitoring**", "**The refresh and the restart**", "**The close**", "**Beam**", "**Accessibility and layout.**", "**Not part of it:**" })
            {
                Assert.That(R52, Does.Contain("- [V] " + Lead), Lead);
            }
            Assert.That(R52, Does.Contain("whatever `Web.yaml`'s `networkListening` says").And.Contain("never saved or changed by Campertron").And.Contain("no other port is tried")
                .And.Contain("never a shell, a process of Campertron's or a browser of its own").And.Contain("No screen reader has been run."));
            Assert.That(R52.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(Gui, Does.Contain("- [V] **While the web interface is on** (D197, `v0.7.0`'s PR C, D195's M5; §52; ER-52, ER-54; record §HI)."));
            Assert.That(Read("docs", "ai-context", "business-rules.md"), Does.Contain("| [§52](business-rules-gui.md#52-gui-web-interface-decision-d197-desktopwebhost-webinterfaceviewmodel-webinterfaceview-desktopwebwording-settings--system) | The desktop GUI's web interface (D197)"));
            Assert.That(Read("docs", "ai-context", "business-rules-settings.md"), Does.Contain("(since D197, `v0.7.0`'s PR C, the desktop GUI's, on this computer only by default, since D198,")
                .And.Contain("- [V] **The hosted web UI** (D196, `v0.7.0`'s PR B, ER-54; record §HH)."));
            Assert.That(Read("docs", "ai-context", "architecture.md"), Does.Contain("- [V] **GUI web interface** (`v0.7.0`'s PR C, decision D197, business-rules-gui §52; ER-54).").And.Not.Contain("The desktop GUI does not use it yet"));
            Assert.That(Read("docs", "ai-context", "console-to-gui-map.md"), Does.Contain("| The web interface the desktop GUI hosts (Settings > System, D197, `v0.7.0`'s PR C; business-rules-gui §52) |"));
            Assert.That(Read("docs", "ai-context", "v0.4.0-beam.md"), Does.Contain("A desktop GUI that hosts its web UI (`v0.7.0-plan.md`; since its PR C, D197, business-rules-gui §52) holds two,"));
            string Map = Read("docs", "ai-context", "repository-map.md");
            Assert.That(Map, Does.Contain("| `DesktopWebHost.cs` | D197").And.Contain("| `DesktopWebWording.cs` | D197").And.Contain("| `ViewModels/WebInterfaceViewModel.cs` | D197")
                .And.Contain("| `Views/WebInterfaceView.axaml(.cs)` | The Web interface card (D197)").And.Contain("`WebInterfaceTests.cs` (D197)").And.Contain("`WebInterfaceSigtermTests.cs` and `SigtermProbe.cs` (D197)"));
        }

        // ---- the code the records name ----

        [Test]
        public void TheCode_IsWhatTheRecordsSay_OneOwner_ThisComputerOnly_NoChildProcess_AndNoReleaseWorkflowChanged()
        {
            string Host = Read("CampertronGUI", "DesktopWebHost.cs");
            Assert.That(Host, Does.Contain("internal sealed class DesktopWebHost").And.Contain("new WebInterfaceHost(").And.Contain("Address = null,")
                .And.Not.Contain("Process.Start").And.Not.Contain("networkListening =").And.Not.Contain("NetworkListening"));
            // the façade is named only by the desktop host, its card and the window's model, never started elsewhere
            Assert.That(GuiSources().Where(F => File.ReadAllText(F).Contains("new WebInterfaceHost(", StringComparison.Ordinal)).Select(Path.GetFileName), Is.EqualTo(new[] { "DesktopWebHost.cs" }));
            Assert.That(GuiSources().Where(F => Regex.IsMatch(File.ReadAllText(F), @"Process\.Start\(|ProcessStartInfo\b") && !F.EndsWith("AutomaticRestart.cs", StringComparison.Ordinal)).Select(Path.GetFileName), Is.Empty, "no child process but the restart's own (D62)");
            Assert.That(Read("CampertronGUI", "CampertronGUI.csproj"), Does.Contain("..\\CampertronWeb\\CampertronWeb.csproj").Or.Contain("../CampertronWeb/CampertronWeb.csproj"));
            Assert.That(Read("CampertronGUI", "ViewModels", "WebInterfaceViewModel.cs"), Does.Contain("WebInterfaceHost.MinPort").And.Contain("WebInterfaceHost.MaxPort"));
            Assert.That(Read("CampertronGUI", "Program.cs"), Does.Contain("StopWebInterface"));
            // no workflow names the desktop's web interface: release.yml and ci.yml unchanged by this pull request
            foreach (string Workflow in new[] { "release.yml", "ci.yml" })
            {
                Assert.That(Read(".github", "workflows", Workflow), Does.Not.Contain("WebInterfaceTests").And.Not.Contain("DesktopWebHost").And.Not.Contain("WebInterfaceSigtermTests"), Workflow);
            }
        }

        // ---- the plan, the current state and the roadmap ----

        [Test]
        public void ThePlan_SaysPrCIsDone_AndPrDToPrFNotBegun()
        {
            string Plan_ = Plan();
            string Stands = Part(Plan_, "Where it stands");
            Assert.That(Stands, Does.Contain("- **PR B** (§HH, D196, ER-54): the hosted web infrastructure.")
                .And.Contain("- **PR C** (§HI, D197; ER-54 amended): the desktop GUI's integration.")
                .And.Contain("- **Not begun:** the README's publication-time edits and the site's update after them (G10)."), "(since §HJ PR D is done: V070LanWebTests; since §HK PR E: V070NativeWebTests; since §HL PR F: V070GuidesTests; since §HM the readiness: V070ReadinessTests; since §HN the candidate: V070Candidate253Tests; since §HO the notes: V070CuratedNotesTests; since §HQ the publication: V070PublicationTests)");
            Assert.That(V070PublicationTests.Claims(Plan_), Is.Empty);
            Assert.That(Plan_.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
        }

        [Test]
        public void TheCurrentState_SaysPrCIsMerged_OnThisComputerOnly_AndAuthorizesPrCAlone()
        {
            // (as the current state said it from §HI until §HJ, which moved each place it rewrote; V070LanWebTests reads it since)
            Assert.That(PublicationTests.MovedHJ("The top: Last verified"), Is.EqualTo("Last verified: 2026-12-13 UTC (after `v0.7.0`'s PR C, §HI; earlier ones: §HH back to §DE; former text: §HI). Update this file in the same pull request as any change it describes."));
            Assert.That(PublicationTests.MovedHJ("Repository: `master`"), Does.Contain("and `v0.7.0`'s PR B and PR C (§HH, §HI; D196, D197): the desktop GUI hosts the web UI, on this computer only. Former text: §HI."));
            Assert.That(PublicationTests.MovedHJ("Repository: the validation baseline"), Does.StartWith("- The .NET validation baseline since §HI:"));
            string Now = Current();
            string Changes = PublicationTests.ChangesSinceV061UntilHQ();
            Assert.That(Changes, Does.Contain("- **`v0.7.0`'s PR C, the desktop GUI's web interface: D197, ER-54 amended:** PR #259; §HI."));
            Assert.That(PublicationTests.MovedHJ("§Changes on `master` since `v0.6.1`: the merges"), Is.EqualTo("PR #258's merge is recorded in §HI; PR #259's is owed to the next record. The earlier ones: §GF to §HH."));
            string Position = PublicationTests.MovedHJ("Roadmap position: `v0.7.0`, authorized now, not authorized and what is next");
            Assert.That(Position, Does.Contain("PR B (D196, §HH) added the hosted web infrastructure and PR C (D197, §HI) the desktop GUI's Web interface card, on this computer only; PR D to PR F are not begun."));
            Assert.That(Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's instruction of 2026-12-13 UTC, after Microsoft 365 Copilot's review of PR B: `v0.7.0`'s PR C): the desktop GUI's integration, its tests and records (D197, ER-54, §HI), their pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = Position.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "a rerun", "another dispatch", "publication recovery", "another candidate or version", "a change of the notes or the product beyond PR C", "a change of `campertron-unraid`, its template or the listing",
                "a resubmission", "a hosted setting or ruleset", "`v0.7.0`'s PR D or later work and an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(Position, Does.Contain("- Next: Microsoft 365 Copilot's review of this report, then `v0.7.0`'s PR D, the local network's choice, with its own approval. `v0.7.0`, the desktop-managed web interface (D144, D169, D195), is the next release;"));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap granted no gated step");
            Assert.That(Regex.Matches(Part(Now, "Roadmap position"), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            Assert.That(V070PublicationTests.Claims(Now), Is.Empty);
            // the open risks said where it was seen; the two lines §HI shortened keep their leads and point to it
            Assert.That(PublicationTests.MovedHJ("Open risks: seen on Linux only"), Does.Contain("D191's one current screen, D192's words and D197's web interface;"));
            string Risks = Part(Now, "Open risks");
            Assert.That(Risks, Does.Contain("- **D160, D161 and phases 23c to 25 (§FD to §FH):** Linux x64 only; TD-77 open. The full text: §HI.")
                .And.Contain("- **`v0.6.0` (D181 to D186, §GB to §GG; ER-52, ER-53):** Linux x64, synthetic input and stand-ins; no screen reader, no real download at a start. The full text: §HI."));
            Assert.That(PublicationTests.MovedHI("Open risks: D160, D161 and phases 23c to 25, and `v0.6.0`"), Does.Contain("no person has read a stay's words, the six save-error sentences or the new guides yet").And.Contain("the maintainer's personal tests on Linux only (D186)"));
            // the release state is v0.6.1's, unchanged
            Assert.That(PublicationTests.MovedHQ("Latest release: `v0.6.1`"), Does.Contain("- **`v0.6.1`, Latest and immutable:**"));
            // the baseline the current state named until §HJ is build-and-test's line of §HI
            Match Baseline = Regex.Match(PublicationTests.MovedHJ("Repository: the validation baseline"), @"- The \.NET validation baseline since §HI: ([\d,]+) tests \(([\d,]+) unit, 927 GUI, 1,004 web;");
            Assert.That(Baseline.Success, Is.True);
            Assert.That(Read("docs", "ai-context", "build-and-test.md"), Does.Contain("And since §HI, `v0.7.0`'s PR C, the desktop GUI's web interface").And.Contain(Baseline.Groups[1].Value + " tests: " + Baseline.Groups[2].Value + " `CampertronUnitTests`"));
        }

        // ---- the routes, the labels and the core ----

        [Test]
        public void TheRoutesAndLabels_NameRecordHI_D197_ItsFile_AndTheNextFreeLabels()
        {
            string Router = DocumentationTests.Router();
            Assert.That(Router, Does.Contain("`decisions.md` (the index of D1 to D201 and R1 to R8;")
                .And.Contain("its evidence: records §HG to §HQ (PR B to PR F: D196 to D199)")
                .And.Contain("; decisions D62, D76, D81, D83, D115, D144, D195 to D201")
                .And.Contain("| GUI work | ER-06 to ER-10, ER-14, ER-19, ER-23, ER-35, ER-37, ER-42, ER-52 to ER-54 (the area's rules);").And.Contain("§52 (the web interface, D197);")
                .And.Contain("New records take the next free label: decisions D202, technical debt TD-93, open questions #69, validation records §HR, §HS and so on (in `history/validation/hq_v0.7.0.md`, started when `hi_v0.7.0.md` neared its size recommendation;")
                .And.Contain("engineering rules ER-55 (add its line").And.Contain("- A new business-rule section takes the next global number, §53,"));
            string History = Read("docs", "ai-context", "history", "README.md");
            Assert.That(History, Does.Contain("§BA to §HQ in `validation/`").And.Contain("`business-rules.md` §1 to §52; decisions D1 to D201 and")
                .And.Contain("A new record takes the next free label: §HR, §HS and so on; D202; R9; TD-93; #69; ER-55; business rule §53.")
                .And.Contain("| §HB to §HH | `validation/hb_v0.6.1.md` (§Validation record index) |").And.Contain("| §HI to §HP | `validation/hi_v0.7.0.md` (§Validation record index) |")
                .And.Contain("| D1 to D201, R1 to R8 |").And.Contain("| ER-01 to ER-54 |")
                .And.Contain("so §HI (PR #258's completion, and `v0.7.0`'s PR C, the desktop GUI's web interface, D197, 2026-12-13) starts a new file, `validation/hi_v0.7.0.md`"));
            Assert.That(Read("docs", "ai-context", "maintainer-procedures.md"), Does.Contain("with the next free label, §HR or later"));
            Assert.That(Read("docs", "ai-context", "open-questions.md"), Does.Not.Contain("\n| #69 |"), "no new question");
            Assert.That(Read("docs", "ai-context", "technical-debt.md"), Does.Not.Contain("| TD-93 |"), "no new item");
        }

        [Test]
        public void TheCore_KeepsItsHeadroom_AndRecordHIHoldsTheTextItMovedFirst()
        {
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            Assert.That(Paragraph("**The core's headroom** [V]"), Does.Contain("At `c6f70c6` the core was 122,103 characters (`CLAUDE.md` 45,247, the router 51,503, `current-state.md` 25,353): 3,897 below the tests' cap of 126,000")
                // (the core as §HI left it; since §HJ the core is §HJ's: V070LanWebTests)
                .And.Contain("is 122,117 after it (45,417, 51,561 and 25,139)")
                .And.Contain("3,883 below the tests' cap of 126,000, 7,883 below the policy's warning at 130,000 and 17,883 below its limit of 140,000"));
            string Record_ = Record();
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record_), Is.EqualTo(15), "§HI holds seven blocks of the current state, two of CLAUDE.md and six rows or lines of the router");
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(7));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./\.\./CLAUDE\.md`\*\* \(").Count, Is.EqualTo(2));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(6));
            Assert.That(PublicationTests.MovedHI("The top: Last verified"), Does.StartWith("Last verified: 2026-12-13 UTC (after `v0.7.0`'s PR B, §HH;"));
            Assert.That(PublicationTests.MovedHI("Repository: the validation baseline"), Does.StartWith("- The .NET validation baseline since §HH: 8,038 tests (6,157 unit, 880 GUI, 1,001 web;"));
            Assert.That(PublicationTests.MovedHI("The router's maintenance: the next labels"), Does.Contain("decisions D197, technical debt TD-91, open questions #68, validation records §HI, §HJ and so on (in `history/validation/hb_v0.6.1.md`"));
            Assert.That(PublicationTests.MovedHI("Invariant index: ER-54"), Does.EndWith("one start at a time, nothing left listening."));
            Assert.That(PublicationTests.MovedHI("Roadmap position: `v0.7.0`, authorized now, not authorized and what is next"), Does.Contain("PR B (D196, §HH) adds the hosted web infrastructure, which nothing uses yet: the desktop GUI does not host the web UI, and PR C to PR F are not begun."));
            // each rewritten place of the current state names §HI
            Assert.That(Regex.Matches(Current() + "\n" + PublicationTests.StateUntilHJ(), @"(Former (text|lines|line)|former text|The full text): [^\n]*§HI\b", Loose).Count, Is.GreaterThanOrEqualTo(7));
        }
    }
}
