using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §HJ and v0.7.0's PR D, read as files of the repository: PR #259's checks, its merge and cleanup; the published state
    // unchanged; D198, the local network's choice for the desktop GUI's web interface, indexed and recorded, with ER-54's paragraph,
    // business rule §52's and the documents it amends; the code they name (WebAddresses, the web UI's own and not Beam's, the
    // façade's checks, the card's choice for one start, nothing saved, no release workflow changed); the plan, the current state,
    // the routes and labels; and the core's headroom with the blocks §HJ moved out of it first. Read-only; nothing is run,
    // fetched or written.
    public class V070LanWebTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Record() => PublicationTests.RecordHJ();
        private static string Plan() => Read("docs", "ai-context", "v0.7.0-plan.md");
        private static string File_() => Read("docs", "ai-context", "history", "validation", "hi_v0.7.0.md");

        // §HJ without the blocks it moved out of the core, which keep the former text as it was
        private static string Written()
        {
            string Record_ = Record();
            int Moved = Record_.IndexOf("**The text moved from the core**", StringComparison.Ordinal);
            Assert.That(Moved, Is.GreaterThan(0));
            return Record_[..Moved];
        }

        // a paragraph of §HJ from its bold lead to the next bold lead at a line's start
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

        // ---- the record ----

        [Test]
        public void RecordHJ_FollowsHI_InItsFile_WithItsLabel_AndHasNoPlaceholderOrPrivateValue()
        {
            string File = File_();
            Assert.That(Regex.Matches(File, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "HI", "HJ", "HK", "HL", "HM", "HN", "HO", "HP" }).Or.EqualTo(new[] { "HI", "HJ", "HK", "HL", "HM", "HN" }).Or.EqualTo(new[] { "HI", "HJ", "HK", "HL", "HM" }).Or.EqualTo(new[] { "HI", "HJ", "HK", "HL" }).Or.EqualTo(new[] { "HI", "HJ", "HK" }).Or.EqualTo(new[] { "HI", "HJ" }), "§HJ follows §HI in its file (since §HK, §HK follows it: V070NativeWebTests; since §HL, §HL: V070GuidesTests; since §HN, §HN: V070Candidate253Tests)");
            Assert.That(File, Does.Contain("\n### HJ. PR #259's completion, and `v0.7.0`'s PR D: the local network, deliberate (D198; ER-54 amended)\n"));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File), Is.LessThan(250_000));
            Assert.That(File.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_004), "no line over 1,000 characters but a quoted core line's");
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "§HJ's own lines");
            string Record_ = Record();
            Assert.That(Record_, Does.Not.Contain("@@").And.Not.Contain("PENDING").And.Not.Contain("INTERIM"), "every placeholder filled");
            List<string> Controls = Regex.Matches(Record_, @"(?m)^\| (VD\d{2}) \| [^|\n]+ \| [^|\n]+ \|$").Select(M => M.Groups[1].Value).ToList();
            Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Count).Select(I => $"VD{I:00}")).And.Count.GreaterThanOrEqualTo(20));
            Assert.That(Regex.Matches(Record_, @"(?m)^\| VD\d{2} \| [^|\n]+ \| (\d+ failed|`check-docs\.sh`)").Count, Is.EqualTo(Controls.Count), "each seen");
            Assert.That(Read("docs", "ai-context", "history", "README.md"), Does.Contain($"the negative controls VD01 to VD{Controls.Count:00};")
                .And.Contain("| §HJ, with the text moved from `../current-state.md`, `../../../CLAUDE.md` and `../README.md` (the router)"));
            // no private value: no address but loopback's own (the stand-ins are named, never written), no e-mail address, no home
            // folder, no code
            Assert.That(Regex.Matches(File, @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").Select(M => M.Value).Where(V => V != "127.0.0.1"), Is.Empty);
            Assert.That(Regex.IsMatch(File, @"[\w.+-]+@[\w-]+\.[a-z]{2,}"), Is.False, "no e-mail address");
            Assert.That(File, Does.Not.Contain("/home/"));
            Assert.That(Regex.IsMatch(File, @"\b[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}\b"), Is.False, "no setup or pairing code");
            Assert.That(Paragraph("**The evidence**"), Does.Contain("`~/campertron-v070-pr-d-evidence/`").And.Contain("No password, cookie, token or setup code is kept."));
            // nothing it claims beyond what happened: no later pull request, no release step
            Assert.That(V070PlanTests.Claims(Written()), Is.Empty);
            Assert.That(V061PublicationTests.Claims(Written()), Does.Not.Contain("an announcement happened").And.Not.Contain("a person tested the published release"));
            Assert.That(Paragraph("**The approval** [V]"), Does.Contain("\"You are authorized to complete PR D autonomously. Do not begin PR E or PR F.\"")
                .And.Contain("\"Starting the Web interface must never implicitly authorize LAN exposure.\"")
                .And.Contain("\"Do not save: Listening mode. Selected LAN address. Port.\"")
                .And.Contain("\"Require that confirmation at each LAN start. Do not treat an earlier confirmation as permanent consent.\"")
                .And.Contain("\"Do not introduce a new background network-monitoring subsystem.\"")
                .And.Contain("Not authorized by it, and not done: PR E or any later pull request, a manual dispatch or rerun, a release workflow change,"));
        }

        [Test]
        public void PR259sChecks_MergeAndCleanup_AreRecorded()
        {
            string Merge = Paragraph("**PR #259's checks and merge** [V]");
            Assert.That(Merge, Does.Contain("`66c56f1ae97c3515691d4a937f75b9e5cd7ab81a`, its head")
                .And.Contain("CI #598 (49200879348, `pull_request`, attempt 1) ran on the tested merge `e068315833e340201ea3e96c98e3906422ea2d2e`")
                .And.Contain("Release dry run #249 (49200879315, attempt 1,").And.Contain("28 a success and 2 skipped")
                .And.Contain("No job failed; nothing was dispatched or rerun.")
                .And.Contain("merged on 2026-12-14 at 03:06:34 UTC as `a825544a749bfcdc433e61c48b613421cd76cdab` (parents `c6f70c6` and `66c56f1`), a merge commit whose tree is the tested merge's and the head's exactly (`99207caa71f727edf04e8f86081b9bafef8f2b29`)")
                .And.Contain("Post-merge CI #599 (49202997952, `push`, on `a825544`, attempt 1,")
                .And.Contain("`CampertronUnitTests` 6,124 passed and 44 skipped of 6,168").And.Contain("\"Total 1986: passed 1923, failed 0, not executed 0\""));
            Assert.That(Paragraph("**The cleanup** [V]"), Does.Contain("`v0.7.0/pr-c-desktop-web`").And.Contain("was deleted locally and remotely and the references pruned").And.Contain("the one stash of 2026-11-28 kept"));
            Assert.That(Paragraph("**The starting state** [V]"), Does.Contain("`master` and `origin/master` at `a825544a749bfcdc433e61c48b613421cd76cdab` (tree `99207caa71f727edf04e8f86081b9bafef8f2b29`)").And.Contain("No newer work."));
            Assert.That(Paragraph("**The published state** [V]"), Does.Contain("`6376b3cb0b1806cefb890b53c3c372dbaefa92be`, on `72b4f3d6842d369ffdcd3ca5c4ce86cb5c614c1e`")
                .And.Contain("SHA-256 `f924961cd31d716e5c082fa614b7e86be909957a65e32c1ba85a2a36bee5361b`")
                .And.Contain("`sha256:61f32d4afc3219bc905baef44dc281a03917ba872637655d2c87f8544274fff8`").And.Contain("Unchanged."));
            // §HI said this merge was owed to the next record; §HJ is that record
            Assert.That(PublicationTests.MovedHJ("§Changes on `master` since `v0.6.1`: the merges"), Is.EqualTo("PR #258's merge is recorded in §HI; PR #259's is owed to the next record. The earlier ones: §GF to §HH."));
        }

        [Test]
        public void WhatWasBuilt_TheDefectsCorrected_TheNamespaceAndThePlatforms_AreRecordedWithTheTestsThatHoldThem()
        {
            string Built = Paragraph("**What was built** [V]");
            Assert.That(Built, Does.Contain("`CampertronLibrary/function/WebAccess/WebAddresses.cs`").And.Contain("no reference to Beam's network layer, nor Beam's to it")
                .And.Contain("`NotThisComputersText`, without the address").And.Contain("`NotConfirmedText`").And.Contain("no address chosen for the user")
                .And.Contain("`ResetNetwork`").And.Contain("No new tab or card.").And.Contain("web mode's `--web`, `--listen`, `--port` and `--healthcheck`"));
            // each defect names a test the suites hold
            string Defects = Paragraph("**Defects found and corrected before the first push** [V]");
            string Tests = Read("CampertronGUITests", "WebInterfaceTests.Network.cs") + Read("CampertronUnitTests", "function", "WebAccess", "WebAddressesTests.cs");
            List<string> Named = Regex.Matches(Defects, @"`([A-Z][A-Za-z0-9]+_[A-Za-z0-9_]+)`").Select(M => M.Groups[1].Value).Distinct().ToList();
            Assert.That(Named, Has.Count.EqualTo(2));
            foreach (string Name in Named)
            {
                Assert.That(Tests, Does.Contain("public void " + Name + "()"), Name);
            }
            Assert.That(Paragraph("**The local network in a namespace** [V]"), Does.Contain("ran inside `unshare -rn`").And.Contain("3 passed")
                .And.Contain("The dummy interface's transmitted packets did not grow, and no UDP datagram was sent."));
            Assert.That(Read("CampertronWebTests", "WebInterfaceHostTests.cs"), Does.Contain("public async Task LocalNetwork_InAnIsolatedNamespace_TheHostedWebUIListensOnTheChosenAddressOnly_IPv4AndIPv6_AndAnAddressGoneIsRefused()")
                .And.Contain("CAMPERTRON_BEAM_LAN_TEST6"));
            Assert.That(Paragraph("**Cross-platform**"), Does.Contain("[Platform(Include = \"Linux,Win\")]").And.Contain("that native evidence is PR E's, and none is claimed here."));
            Assert.That(Paragraph("**Limitations:**"), Does.Contain("no browser was opened, no screen reader run, and no person has used the card")
                .And.Contain("No other device reached the web interface, and no firewall's prompt was seen"));
        }

        // ---- D198, ER-54 and the documents they amend ----

        [Test]
        public void D198_IsIndexedAndRecorded_AfterD197_AndD195sStatusNamesIt()
        {
            string Index = Read("docs", "ai-context", "decisions.md");
            Assert.That(Index, Does.Contain("the current index of the decisions D1 to D209 and").And.Contain("A new decision takes the next free ID, D210").And.Not.Contain("| D210 |"));
            string Row = Index.Split('\n').Single(L => L.StartsWith("| D198 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("[D198](history/decision-log-d181.md#d198)").And.Contain("| 2026-12-14 | current | — | ER-54; business-rules-gui §52; `v0.7.0-plan.md` |")
                .And.Contain("for that start only, nothing saved").And.Contain("never a wildcard").And.Contain("D81's warning confirmed at each such start"));
            Assert.That(Row.Length, Is.LessThanOrEqualTo(1_000));
            Assert.That(Index.Split('\n').Single(L => L.StartsWith("| D195 |", StringComparison.Ordinal)), Does.Contain("current (approved; PR B to PR E implemented by D196 to D199, PR F not begun; amends D62, D76, D81, D83)"));
            string Log = Read("docs", "ai-context", "history", "decision-log-d181.md");
            Match Record_ = Regex.Match(Log, @"\n### D198\b[^\n]*\n(.*?)(?=\n### D|\z)", RegexOptions.Singleline);
            Assert.That(Record_.Success, Is.True, "D198's record follows D197's in the log after D180");
            Assert.That(Log.IndexOf("\n### D197", StringComparison.Ordinal), Is.LessThan(Log.IndexOf("\n### D198", StringComparison.Ordinal)));
            string D198 = Record_.Groups[1].Value;
            for (int I = 1; I <= 8; I++)
            {
                Assert.That(D198, Does.Contain("(" + I + ")"), "(" + I + ")");
            }
            Assert.That(D198, Does.Contain("**Evidence:**").And.Contain("**Stated rationale:**").And.Contain("§HJ").And.Contain("This refines §HG's \"not watched\""));
        }

        [Test]
        public void ER54_HasTheLocalNetwork_AndItsIndexLine_AndThePurposeSaysIt()
        {
            string Rules = Read("docs", "ai-context", "engineering-rules.md");
            Assert.That(Rules, Does.Contain("ER-01 to ER-55 are permanent").And.Not.Contain("ER-56"));
            string Er54 = Part(Rules, "ER-54 The hosted web UI", "### ");
            Assert.That(Er54, Does.Contain("\n  **The local network** (D198, `v0.7.0`'s PR D; business-rules-gui §52; record §HJ). The card offers This computer only, the default and every start's beginning,")
                .And.Contain("never Beam's: ER-49 stays Beam's").And.Contain("nothing of it is saved anywhere, and `networkListening` never decides it")
                .And.Contain("the façade refuses one without `NoPasswordConfirmed`").And.Contain("no watcher of its own, nothing stopped or moved")
                .And.Contain("then the negative controls of history/validation/hi_v0.7.0.md §HJ."));
            Assert.That(Er54, Does.Contain("this computer only (`Address` null: never `Web.yaml`'s `networkListening`) unless the card's user chose one address of the local network for it (D198, below)"));
            Assert.That(Er54.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            string[] Claude = Read("CLAUDE.md").Split('\n');
            Assert.That(Claude.Single(L => L.StartsWith("- ER-54 ", StringComparison.Ordinal)), Does.StartWith("- ER-54 The hosted web UI (D196): only through `WebInterfaceHost`;")
                .And.EndWith("; D197: the desktop GUI's by `DesktopWebHost` only, stopped before the monitoring; D198: there loopback unless one chosen local address for one start, nothing saved, no password only once that start confirms D81's warning."));
            Assert.That(Claude.Single(L => L.StartsWith("Since D151 the GUI also sends", StringComparison.Ordinal)), Does.EndWith(" Since D197 the GUI hosts the web UI there, on this computer only unless its user chooses one address of the local network for a start (D198)."));
            // the lines as they were until §HJ
            Assert.That(PublicationTests.MovedHJ("Invariant index: ER-54"), Does.EndWith("; D197: the desktop GUI's by `DesktopWebHost` only, on this computer only, stopped before the monitoring."));
            Assert.That(PublicationTests.MovedHJ("Purpose: Beam and the web UI in the GUI"), Does.EndWith(" Since D197 the GUI hosts the web UI there, on this computer only."));
        }

        [Test]
        public void BusinessRule52_TheSettingsRules_TheArchitecture_TheMapAndTheProcedure_DescribeTheLocalNetwork()
        {
            string Gui = Read("docs", "ai-context", "business-rules-gui.md");
            string R52 = Gui[Gui.IndexOf("\n## 52. GUI web interface (decision D197;", StringComparison.Ordinal)..];
            Assert.That(R52, Does.Contain("with PR D's local network (D198; record §HJ)").And.Contain("- [V] **The local network** (D198, D195's M4).")
                .And.Contain("No address is chosen for the user.").And.Contain("\"Choose an address of this computer on the list.\"")
                .And.Contain("**Start without a password?**").And.Contain("it is asked at every such start")
                .And.Contain("Once a start ends, stopped or failed, the card is This computer only again; a new window too.")
                .And.Contain("- [V] **Not part of it:** a saved port, choice or address, a watcher of the network, a firewall change,"));
            Assert.That(R52.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            string Settings = Read("docs", "ai-context", "business-rules-settings.md");
            Assert.That(Settings, Does.Contain("since D198, PR D, at one address of the local network its user chose for a start: business-rules-gui §52)")
                .And.Contain("Since D198 a named address this computer doesn't have now is refused before anything is prepared or bound")
                .And.Contain("(since D198 Listen on the network's ends: \"It is for the web UI started on its own (CampertronConsole --web) and in a container: the desktop GUI's Web interface card doesn't use it, and asks where to listen at each start.\")"));
            Assert.That(Read("docs", "ai-context", "architecture.md"), Does.Contain("  The local network (D198, PR D; business-rules-gui §52): Local network reads `WebAddresses.LocalNetwork`").And.Contain("never Beam's `BeamAddresses`"));
            string Map = Read("docs", "ai-context", "repository-map.md");
            Assert.That(Map, Does.Contain("since D198 `WebAddresses` (where a hosted web UI may listen:").And.Contain("its part `WebInterfaceTests.Network.cs` (D198:"));
            Assert.That(Read("docs", "ai-context", "maintainer-procedures.md"), Does.Contain("Since D198 (§HJ) the same command also runs the desktop's hosted web UI on the local network (`WebInterfaceHostTests.LocalNetwork_InAnIsolatedNamespace_…`"));
        }

        // ---- the code the records name ----

        [Test]
        public void TheCode_IsWhatTheRecordsSay_TheHelperIsTheWebUIs_NothingSaved_AndNoReleaseWorkflowChanged()
        {
            string Helper = Read("CampertronLibrary", "function", "WebAccess", "WebAddresses.cs");
            Assert.That(Helper, Does.Contain("internal static class WebAddresses").And.Contain("NetworkInterface.GetAllNetworkInterfaces()")
                .And.Not.Contain("Transfer.Beam").And.Not.Contain("BeamAddresses").And.Not.Contain("Dns.").And.Not.Contain("File."));
            // the desktop's start names the card's address, never Web.yaml's networkListening; the façade checks it and the
            // confirmation
            string Host = Read("CampertronGUI", "DesktopWebHost.cs");
            Assert.That(Host, Does.Contain("Address = Address,").And.Contain("NoPasswordConfirmed = NoPasswordConfirmed,").And.Not.Contain("NetworkListening").And.Not.Contain("networkListening ="));
            string Facade = Read("CampertronWeb", "WebInterfaceHost.cs");
            Assert.That(Facade, Does.Contain("WebAddresses.IsThisComputers").And.Contain("!_Options.NoPasswordConfirmed").And.Contain("IsUsableAddress(IPAddress Address) => WebAddresses.IsUsable(Address)"));
            // nothing of the choice is written: the card's model writes no file and names no settings key
            string Card = Read("CampertronGUI", "ViewModels", "WebInterfaceViewModel.cs");
            Assert.That(Card, Does.Not.Contain("File.").And.Not.Contain("ConfigEditSession").And.Not.Contain("preferences.json").And.Not.Contain("ThemePreference"));
            Assert.That(Sources("CampertronGUI").Where(F => File.ReadAllText(F).Contains("new WebInterfaceHost(", StringComparison.Ordinal)).Select(Path.GetFileName), Is.EqualTo(new[] { "DesktopWebHost.cs" }));
            // web mode's own start never names an address list or the confirmation
            Assert.That(Read("CampertronWeb", "WebMode.cs"), Does.Not.Contain("WebAddresses.LocalNetwork").And.Not.Contain("NoPasswordConfirmed"));
            foreach (string Workflow in new[] { "release.yml", "ci.yml" })
            {
                Assert.That(Read(".github", "workflows", Workflow), Does.Not.Contain("WebAddresses").And.Not.Contain("WebInterfaceTests").And.Not.Contain("LocalNetwork_InAnIsolatedNamespace_TheHostedWebUI"), Workflow);
            }
        }

        // ---- the plan, the current state and the roadmap ----

        [Test]
        public void ThePlan_SaysPrDIsDone_AndPrEAndPrFNotBegun()
        {
            string Plan_ = Plan();
            string Stands = Part(Plan_, "Where it stands");
            Assert.That(Stands, Does.Contain("- **PR D** (§HJ, D198; ER-54 amended): the local network, deliberate.")
                .And.Contain("- **The site** (§HT, PR #270): its update (G10's site part), with its own approval:"), "(since §HK PR E is done: V070NativeWebTests; since §HL PR F: V070GuidesTests; since §HM the readiness: V070ReadinessTests; since §HN the candidate: V070Candidate253Tests; since §HO the notes: V070CuratedNotesTests; since §HQ the publication: V070PublicationTests)");
            Assert.That(Part(Plan_, "Network listening (M4; PR D)"), Does.Contain("  Since D198 (§HJ) the card's own timer").And.Contain("still no watcher of its own, and nothing stopped or moved."));
            Assert.That(V070PublicationTests.Claims(Plan_), Is.Empty);
            Assert.That(Plan_.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
        }

        [Test]
        public void TheCurrentState_SaysPrDIsMerged_AndAuthorizesPrDAlone()
        {
            // (as the current state said it from §HJ until §HK, which moved each place it rewrote; V070NativeWebTests reads it since)
            Assert.That(PublicationTests.MovedHK("The top: Last verified"), Is.EqualTo("Last verified: 2026-12-14 UTC (after `v0.7.0`'s PR D, §HJ; earlier ones: §HI back to §DE; former text: §HJ). Update this file in the same pull request as any change it describes."));
            Assert.That(PublicationTests.MovedHK("Repository: `master`"), Does.Contain("and `v0.7.0`'s PR B to PR D (§HH to §HJ; D196 to D198): the desktop GUI hosts the web UI, on this computer only unless its user chooses one address of the local network for a start. Former text: §HJ."));
            Assert.That(PublicationTests.MovedHK("Repository: the validation baseline"), Does.StartWith("- The .NET validation baseline since §HJ:"));
            string Now = Current();
            string Changes = PublicationTests.ChangesSinceV061UntilHQ();
            Assert.That(Changes, Does.Contain("- **`v0.7.0`'s PR D, the local network's choice: D198, ER-54 amended:** PR #260; §HJ."));
            Assert.That(PublicationTests.MovedHK("§Changes on `master` since `v0.6.1`: the merges"), Is.EqualTo("PR #259's merge is recorded in §HJ; PR #260's is owed to the next record. The earlier ones: §GF to §HI."));
            string Position = PublicationTests.MovedHK("Roadmap position: `v0.7.0`, authorized now, not authorized and what is next");
            Assert.That(Position, Does.Contain("PR B (D196, §HH) added the hosted web infrastructure, PR C (D197, §HI) the desktop GUI's Web interface card and PR D (D198, §HJ) its deliberate choice of one address of the local network for a start; PR E and PR F are not begun."));
            Assert.That(Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's instruction of 2026-12-14 UTC, after Microsoft 365 Copilot's review of PR C: `v0.7.0`'s PR D): the local network's choice, its tests and records (D198, ER-54, §HJ), their pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = Position.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "a rerun", "another dispatch", "publication recovery", "another candidate or version", "a change of the notes or the product beyond PR D", "a change of `campertron-unraid`, its template or the listing",
                "a resubmission", "a hosted setting or ruleset", "`v0.7.0`'s PR E or later work and an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(Position, Does.Contain("- Next: Microsoft 365 Copilot's review of this report, then `v0.7.0`'s PR E, the native validation and packaging checks, with its own approval."));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap granted no gated step");
            Assert.That(Regex.Matches(Part(Now, "Roadmap position"), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            Assert.That(V070PublicationTests.Claims(Now), Is.Empty);
            // the open risks said where it was seen; the two lines §HJ shortened keep their leads and point to it
            Assert.That(PublicationTests.MovedHK("Open risks: seen on Linux only"), Does.Contain("D191's one current screen, D192's words and D197's and D198's web interface;"));
            string Risks = Part(Now, "Open risks");
            Assert.That(Risks, Does.Contain("- **TD-49, unresolved:** `Email.yaml` can keep the SMTP password in plain text,").And.Contain("accepted for `v0.4.0` (D162). The full text: §HJ.")
                .And.Contain("TD-50, #15 and TD-54 open. The full text: §HJ."));
            Assert.That(PublicationTests.MovedHJ("Open risks: TD-49"), Does.Contain("(a password file or `CAMPERTRON_EMAIL_PASSWORD` keeps it out, D66)").And.EndWith("Its full account: `eu_v0.4.0.md` §EU; this line's former text: §FF."));
            Assert.That(PublicationTests.MovedHQ("Latest release: `v0.6.1`"), Does.Contain("- **`v0.6.1`, Latest and immutable:**"));
            // the baseline the current state named until §HK is build-and-test's line of §HJ
            Match Baseline = Regex.Match(PublicationTests.MovedHK("Repository: the validation baseline"), @"- The \.NET validation baseline since §HJ: ([\d,]+) tests \(([\d,]+) unit, 939 GUI, 1,011 web;");
            Assert.That(Baseline.Success, Is.True);
            Assert.That(Read("docs", "ai-context", "build-and-test.md"), Does.Contain("And since §HJ, `v0.7.0`'s PR D, the local network's choice").And.Contain(Baseline.Groups[1].Value + " tests: " + Baseline.Groups[2].Value + " `CampertronUnitTests`"));
        }

        // ---- the routes, the labels and the core ----

        [Test]
        public void TheRoutesAndLabels_NameRecordHJ_D198_AndTheNextFreeLabels()
        {
            string Router = DocumentationTests.Router();
            Assert.That(Router, Does.Contain("`decisions.md` (the index of D1 to D209 and R1 to R8;")
                .And.Contain("its evidence: records §HG to §HQ (PR B to PR F: D196 to D199) | `v0.7.0-plan.md`;")
                .And.Contain("| records §HG to §HQ; decisions D62, D76, D81, D83, D115, D144, D195 to D201;")
                .And.Contain("New records take the next free label: decisions D210, technical debt TD-101, open questions #69, validation records §II, §IJ and so on (in `history/validation/ih_v0.7.1.md`, started when `ia_v0.7.1.md` passed")
                .And.Contain("engineering rules ER-56 (add its line").And.Contain("- A new business-rule section takes the next global number, §56,"));
            // (the two rows as they were from §HJ until §HK, which named §HK and D199 in them)
            Assert.That(PublicationTests.MovedHK("The router's authority map: `v0.7.0`"), Does.Contain("its evidence: records §HG, §HH (PR B, D196), §HI (PR C, D197), §HJ (PR D, D198) | `v0.7.0-plan.md` |"));
            Assert.That(PublicationTests.MovedHK("The router's route: `v0.7.0`"), Does.Contain("| records §HG to §HJ; decisions D62, D76, D81, D83, D115, D144, D195 to D198;"));
            string History = Read("docs", "ai-context", "history", "README.md");
            Assert.That(History, Does.Contain("§BA to §IH in `validation/`").And.Contain("`business-rules.md` §1 to §55; decisions D1 to D209 and")
                .And.Contain("A new record takes the next free label: §II, §IJ and so on; D210; R9; TD-101; #69; ER-56; business rule §56.")
                .And.Contain("| D1 to D209, R1 to R8 |").And.Contain("| ER-01 to ER-55 |")
                .And.Contain("§HJ (PR #259's completion, and `v0.7.0`'s PR D, the local network's choice, D198, 2026-12-14) follows §HI in `validation/hi_v0.7.0.md`"));
            Assert.That(Read("docs", "ai-context", "maintainer-procedures.md"), Does.Contain("with the next free label, §II or later"));
            Assert.That(Read("docs", "ai-context", "open-questions.md"), Does.Not.Contain("\n| #69 |"), "no new question");
            Assert.That(Read("docs", "ai-context", "technical-debt.md"), Does.Not.Contain("| TD-101 |"), "no new item");
        }

        [Test]
        public void TheCore_KeepsItsHeadroom_AndRecordHJHoldsTheTextItMovedFirst()
        {
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            Assert.That(Paragraph("**The core's headroom** [V]"), Does.Contain("At `a825544` the core was 122,117 characters (`CLAUDE.md` 45,417, the router 51,561, `current-state.md` 25,139): 3,883 below the tests' cap of 126,000")
                // (the core as §HJ left it; since §HK the core is §HK's: V070NativeWebTests)
                .And.Contain("is 122,087 after it (45,610, 51,576 and 24,901)")
                .And.Contain("3,913 below the tests' cap of 126,000, 7,913 below the policy's warning at 130,000 and 17,913 below its limit of 140,000"));
            string Record_ = Record();
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record_), Is.EqualTo(14), "§HJ holds eight blocks of the current state, two of CLAUDE.md and four rows or lines of the router");
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(8));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./\.\./CLAUDE\.md`\*\* \(").Count, Is.EqualTo(2));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(4));
            Assert.That(PublicationTests.MovedHJ("The top: Last verified"), Does.StartWith("Last verified: 2026-12-13 UTC (after `v0.7.0`'s PR C, §HI;"));
            Assert.That(PublicationTests.MovedHJ("Repository: the validation baseline"), Does.StartWith("- The .NET validation baseline since §HI: 8,099 tests (6,168 unit, 927 GUI, 1,004 web;"));
            Assert.That(PublicationTests.MovedHJ("The router's maintenance: the next labels"), Does.Contain("decisions D198, technical debt TD-91, open questions #68, validation records §HJ, §HK and so on (in `history/validation/hi_v0.7.0.md`"));
            Assert.That(PublicationTests.MovedHJ("Roadmap position: `v0.7.0`, authorized now, not authorized and what is next"), Does.Contain("PR B (D196, §HH) added the hosted web infrastructure and PR C (D197, §HI) the desktop GUI's Web interface card, on this computer only; PR D to PR F are not begun."));
            // each rewritten place of the current state names §HJ
            Assert.That(Regex.Matches(Current() + "\n" + PublicationTests.StateUntilHK(), @"(Former (text|lines|line)|former text|The full text): [^\n]*§HJ\b", Loose).Count, Is.GreaterThanOrEqualTo(8));
        }
    }
}
