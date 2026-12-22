using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §HH and v0.7.0's PR B, read as files of the repository: PR #257's checks, merge and cleanup; the published state
    // unchanged; the lifetime as the contained probe found it; D196, the reusable hosted web infrastructure, indexed and recorded,
    // with ER-54, ER-38's sentence, the architecture and business rule §31; the code it names (the façade in CampertronWeb, its
    // hosted lifetime, its tests, one line of ci.yml's Windows job, no desktop part); the plan, the current state, the routes and
    // labels; and the core's headroom with the blocks §HH moved out of it first. Read-only; nothing is run, fetched or written.
    public class V070HostedWebTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Record() => PublicationTests.RecordHH();
        private static string Plan() => Read("docs", "ai-context", "v0.7.0-plan.md");

        // §HH without the blocks it moved out of the core, which keep the former text as it was
        private static string Written()
        {
            string Record_ = Record();
            int Moved = Record_.IndexOf("**The text moved from the core**", StringComparison.Ordinal);
            Assert.That(Moved, Is.GreaterThan(0));
            return Record_[..Moved];
        }

        // a paragraph of §HH from its bold lead to the next bold lead at a line's start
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

        // ---- the record ----

        [Test]
        public void RecordHH_FollowsHG_InItsFile_WithItsLabel_AndHasNoPlaceholderOrPrivateValue()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "hb_v0.6.1.md");
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "HB", "HC", "HD", "HE", "HF", "HG", "HH" }), "§HH follows §HG in its file");
            Assert.That(File_, Does.Contain("\n### HH. PR #257's completion, and `v0.7.0`'s PR B: the reusable hosted web infrastructure (D196, ER-54)\n"));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File_), Is.LessThan(250_000), "the file stays under its size recommendation");
            Assert.That(File_.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_004), "no line over 1,000 characters but a quoted core line's");
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "§HH's own lines");
            string Record_ = Record();
            Assert.That(Record_, Does.Not.Contain("@@").And.Not.Contain("PENDING").And.Not.Contain("INTERIM"), "every placeholder filled");
            List<string> Controls = Regex.Matches(Record_, @"(?m)^\| (VB\d{2}) \| [^|\n]+ \| [^|\n]+ \|$").Select(M => M.Groups[1].Value).ToList();
            Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Count).Select(I => $"VB{I:00}")).And.Count.GreaterThanOrEqualTo(12));
            Assert.That(Regex.Matches(Record_, @"(?m)^\| VB\d{2} \| [^|\n]+ \| (\d+ failed|`check-docs\.sh`)").Count, Is.EqualTo(Controls.Count), "each seen");
            Assert.That(Read("docs", "ai-context", "history", "README.md"), Does.Contain($"the negative controls VB01 to VB{Controls.Count:00};").And.Contain("| §HH, with the text moved from `../current-state.md` and `../README.md` (the router)"));
            // no private value: no address but loopback, no e-mail address, no home folder, no code
            Assert.That(Regex.Matches(Record_, @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").Select(M => M.Value).Where(V => V != "127.0.0.1"), Is.Empty);
            Assert.That(Regex.IsMatch(Record_, @"[\w.+-]+@[\w-]+\.[a-z]{2,}"), Is.False, "no e-mail address");
            Assert.That(Record_, Does.Not.Contain("/home/"));
            Assert.That(Regex.IsMatch(Record_, @"\b[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}\b"), Is.False, "no setup or pairing code");
            Assert.That(Paragraph("**The evidence**"), Does.Contain("`~/campertron-v070-pr-b-evidence/`").And.Contain("No password, cookie, token or setup code is kept."));
            // nothing it claims beyond what happened: no later pull request, no desktop hosting, no release step
            Assert.That(V070PlanTests.Claims(Written()), Is.Empty);
            Assert.That(V061PublicationTests.Claims(Written()), Does.Not.Contain("an announcement happened").And.Not.Contain("a person tested the published release"));
            Assert.That(Paragraph("**The approval** [V]"), Does.Contain("\"You are authorized to complete PR B autonomously.\" \"Do not begin PR C, D, E or F.\"")
                .And.Contain("\"Investigate and test the actual host lifetime behavior.\" \"Do not treat the audit's SIGTERM hypothesis as proven.\" \"Preserve standalone console signal handling.\"")
                .And.Contain("\"Do not edit release workflows in PR B unless an unexpected genuine blocker requires separate approval.\"")
                .And.Contain("Not authorized by it, and not done: PR C or any later pull request, a manual dispatch or rerun, a candidate, a tag, a publication, a GHCR change, a site deployment, a hosted setting,"));
        }

        [Test]
        public void PR257sChecksMergeAndCleanup_AreRecorded_WithItsTreeTheHeadsAndNoReleaseOrPagesRun()
        {
            string Merge = Paragraph("**PR #257's checks and merge** [V]");
            Assert.That(Merge, Does.Contain("its commits `87bffc5d37549cf9b0982f1b7bf0ddfc040ea661` the tests and `29ca497e49f013ef6ba3c74e3a5a568ed9635bb6` the records, its head")
                .And.Contain("CI #594 (49124097645, `pull_request`, attempt 1, 14:52:19 to 15:02:39 UTC) ran on the tested merge `35a0d3a268b6c325d8cd6f1439e9d308960f8aa5` (parents `261e51c` and `29ca497`, tree `3c61df8771883330cca3f6bee7cc6982373a6fd6`)")
                .And.Contain("`CampertronUnitTests` 6,100 passed and 44 skipped of 6,144, `CampertronGUITests` 880 of 880, `CampertronWebTests` 955 passed and 5 skipped of 960")
                .And.Contain("\"Total 1950: passed 1887, failed 0, not executed 0\"")
                .And.Contain("merged on 2026-12-13 at 15:03:20 UTC as `d354037edf2896bb88a32e80defc750fc0337826` (parents `261e51c` and `29ca497`), a merge commit whose tree is the tested merge's and the head's exactly (`3c61df8771883330cca3f6bee7cc6982373a6fd6`)")
                .And.Contain("Post-merge CI #595 (49125243127, `push`, on `d354037`, attempt 1,")
                .And.Contain("No Release dry run (its path filter) and no Pages run").And.Contain("Nothing was dispatched or rerun."));
            Assert.That(Paragraph("**The cleanup** [V]"), Does.Contain("`v0.7.0/pr-a-records`").And.Contain("was deleted locally and remotely and the references pruned").And.Contain("the one stash of 2026-11-28 kept"));
            Assert.That(Paragraph("**The starting state** [V]"), Does.Contain("`master` and `origin/master` at `d354037edf2896bb88a32e80defc750fc0337826` (tree `3c61df8771883330cca3f6bee7cc6982373a6fd6`)").And.Contain("No newer work."));
            Assert.That(Paragraph("**The published state** [V]"), Does.Contain("`6376b3cb0b1806cefb890b53c3c372dbaefa92be`, on `72b4f3d6842d369ffdcd3ca5c4ce86cb5c614c1e`")
                .And.Contain("SHA-256 `f924961cd31d716e5c082fa614b7e86be909957a65e32c1ba85a2a36bee5361b`")
                .And.Contain("`sha256:61f32d4afc3219bc905baef44dc281a03917ba872637655d2c87f8544274fff8`").And.Contain("Unchanged."));
            // §HG said this merge was owed to the next record; §HH is that record
            Assert.That(PublicationTests.MovedHH("§Changes on `master` since `v0.6.1`: the merges"), Is.EqualTo("PR #256's merge is recorded in §HG; PR #257's is owed to the next record. The earlier ones: §GF to §HF."));
        }

        [Test]
        public void TheLifetime_IsRecordedAsTheProbeFoundIt_NotAsTheAuditsHypothesis()
        {
            string Lifetime = Paragraph("**The lifetime, investigated** [V]");
            Assert.That(Lifetime, Does.Contain("registers .NET's console lifetime (`ConsoleLifetime`), which handles Ctrl+C, SIGINT, SIGQUIT and SIGTERM")
                .And.Contain("ran inside `.github/test-network/run-contained.sh` with a new temporary data folder")
                .And.Contain("\"alive 3 s after SIGTERM: yes; exit code 0\"").And.Contain("\"alive 3 s after SIGTERM: no; exit code 143\"")
                .And.Contain("0 packets beyond loopback, 0 DNS packets, nothing left running or listening")
                .And.Contain("web mode keeps the console lifetime").And.Contain("The GUI process's own SIGTERM test is PR C's."));
            // the code is what the record says: the hosted build alone swaps the lifetime, and the hosted lifetime handles no signal
            string Host = Read("CampertronWeb", "CampertronWebHost.cs");
            Assert.That(Host, Does.Contain("RemoveAll<IHostLifetime>()").And.Contain("WebHostedLifetime"));
            string Facade = Read("CampertronWeb", "WebInterfaceHost.cs");
            Assert.That(Facade, Does.Contain("internal sealed class WebHostedLifetime : IHostLifetime").And.Not.Contain("PosixSignalRegistration").And.Not.Contain("Console.CancelKeyPress"));
            Assert.That(Paragraph("**Limitations:**"), Does.Contain("The probe is one Linux run of each mode with one signal (SIGTERM)").And.Contain("Windows and macOS hosting"));
        }

        // ---- D196, ER-54 and the documents they amend ----

        [Test]
        public void D196_IsIndexedAndRecorded_AfterD195_AndD195sStatusNamesIt()
        {
            string Index = Read("docs", "ai-context", "decisions.md");
            Assert.That(Index, Does.Contain("the current index of the decisions D1 to D208 and").And.Contain("A new decision takes the next free ID, D209").And.Not.Contain("| D209 |"));
            string Row = Index.Split('\n').Single(L => L.StartsWith("| D196 |", StringComparison.Ordinal));
            Assert.That(Row, Does.Contain("[D196](history/decision-log-d181.md#d196)").And.Contain("| 2026-12-13 | current | — | ER-54; business-rules-settings §31; `v0.7.0-plan.md` |")
                .And.Contain("never `Web.yaml`'s `networkListening`").And.Contain("the setup code only to the application's callback").And.Contain("no desktop part (PR C)"));
            Assert.That(Row.Length, Is.LessThanOrEqualTo(1_000));
            // (from §HH until §HI its PR B alone was implemented; since §HI its PR C too, by D197)
            Assert.That(Index.Split('\n').Single(L => L.StartsWith("| D195 |", StringComparison.Ordinal)), Does.Contain("current (approved; PR B to PR E implemented by D196 to D199, PR F not begun; amends D62, D76, D81, D83)"));
            string Log = Read("docs", "ai-context", "history", "decision-log-d181.md");
            Match Record_ = Regex.Match(Log, @"\n### D196\b[^\n]*\n(.*?)(?=\n### D|\z)", RegexOptions.Singleline);
            Assert.That(Record_.Success, Is.True, "D196's record follows D195's in the log after D180");
            Assert.That(Log.IndexOf("\n### D195", StringComparison.Ordinal), Is.LessThan(Log.IndexOf("\n### D196", StringComparison.Ordinal)));
            string D196 = Record_.Groups[1].Value;
            for (int I = 1; I <= 9; I++)
            {
                Assert.That(D196, Does.Contain("(" + I + ")"), "(" + I + ")");
            }
            Assert.That(D196, Does.Contain("**Evidence:**").And.Contain("**Stated rationale:**").And.Contain("§HH")
                .And.Contain("(the process still alive three seconds after the signal, its own loop running to its end, then exit code 0)"));
        }

        [Test]
        public void ER54_IsTheHostedWebUisRule_IndexedInTheCore_AndER38NamesIt()
        {
            string Rules = Read("docs", "ai-context", "engineering-rules.md");
            Assert.That(Rules, Does.Contain("ER-01 to ER-55 are permanent").And.Not.Contain("ER-56"));
            string Er54 = Part(Rules, "ER-54 The hosted web UI", "### ");
            Assert.That(Rules, Does.Contain(Er54.TrimEnd() + "\n\n### ER-55 Pushover and `outputTo: Notifications`\n"), "since §HY ER-55 is the last rule; until then ER-54");
            foreach (string Lead in new[] { "**Where it listens.**", "**Its lifetime.**", "**Its words.**", "**The setup code.**", "**The monitoring.**", "**Its resources.**" })
            {
                Assert.That(Er54, Does.Contain("\n  " + Lead), Lead);
            }
            Assert.That(Er54, Does.Contain("never a second web server, a hosting framework, a child `CampertronConsole --web` or a copy of a request check")
                .And.Contain("never `Web.yaml`'s `networkListening` or `--listen`").And.Contain("a port in use is a refusal in fixed words, never another port; nothing saved, no firewall change.")
                .And.Contain("never standard output or error, a host log, a command line, an environment variable or a browser's address; no automatic sign-in and no token in an address.")
                .And.Contain("never starts it with its own start, never shuts it down with its stop or disposal")
                .And.Contain("No new lock").And.Contain("then the negative controls of history/validation/hb_v0.6.1.md §HH."));
            Assert.That(Part(Rules, "ER-38 Web mode: the web host and its security", "### "), Does.Contain("  Since D196 (`v0.7.0`'s PR B, record §HH) an application may host this web UI in its own process, only through `WebInterfaceHost` (ER-54):"));
            string[] Claude = Read("CLAUDE.md").Split('\n');
            int At = Array.FindIndex(Claude, L => L.StartsWith("- ER-54 ", StringComparison.Ordinal));
            Assert.That(At, Is.GreaterThan(0));
            Assert.That(Claude[At - 1], Does.StartWith("- ER-53 "), "the index line follows ER-53's");
            // (as PR B wrote it; since §HI the line goes on with D197's desktop host, and §HI keeps the line it replaced)
            Assert.That(PublicationTests.MovedHI("Invariant index: ER-54"), Is.EqualTo("- ER-54 The hosted web UI (D196): only through `WebInterfaceHost`; loopback unless one address is named, never `Web.yaml`'s; no console lifetime; the setup code only to its callback; the monitoring borrowed, never started or stopped by it; one start at a time, nothing left listening."));
            Assert.That(Claude[At], Does.StartWith("- ER-54 The hosted web UI (D196): only through `WebInterfaceHost`; loopback unless one address is named, never `Web.yaml`'s; no console lifetime; the setup code only to its callback; the monitoring borrowed, never started or stopped by it; one start at a time, nothing left listening;"));
            Assert.That(DocumentationTests.Router(), Does.Contain("| Rules for changing each area, and the checks to run afterwards | `engineering-rules.md` (ER-01 to ER-55) |")
                .And.Contain("| ER-38, ER-54, ER-13, ER-17, ER-18; business-rules-settings §31,"));
        }

        [Test]
        public void TheArchitecture_TheBusinessRules_AndTheRepositoryMap_DescribeTheHostedWebUi()
        {
            string Architecture = Read("docs", "ai-context", "architecture.md");
            Assert.That(Architecture, Does.Contain("- [V] **The hosted web UI** (D196, `v0.7.0`'s PR B,").And.Contain("`BorrowedMonitoring`"));
            string Rules31 = Read("docs", "ai-context", "business-rules-settings.md");
            Assert.That(Rules31, Does.Contain("- [V] **The hosted web UI** (D196, `v0.7.0`'s PR B, ER-54; record §HH).")
                .And.Contain("the console's own process, since D196 also the hosted web UI (`WebInterfaceHostTests`; `test-coverage.md`)."));
            Assert.That(Rules31.IndexOf("**The hosted web UI** (D196", StringComparison.Ordinal), Is.GreaterThan(Rules31.IndexOf("\n## 31. Web mode", StringComparison.Ordinal)).And.LessThan(Rules31.IndexOf("\n## 32.", StringComparison.Ordinal)), "in §31");
            string Map = Read("docs", "ai-context", "repository-map.md");
            Assert.That(Map, Does.Contain("`BorrowedMonitoring.cs`").And.Contain("`WebInterfaceHost.cs`").And.Contain("`WebHostWords.cs`").And.Contain("`WebInterfaceHostTests.cs`"));
        }

        // ---- the code the records name ----

        [Test]
        public void TheCode_IsWhatTheRecordsSay_TheFacadeAndItsTests_OneLineOfCi_AndNoDesktopPart()
        {
            Assert.That(Read("CampertronWeb", "WebInterfaceHost.cs"), Does.Contain("public sealed class WebInterfaceHost : IAsyncDisposable").And.Contain("public enum WebInterfaceState")
                .And.Contain("public sealed class WebInterfaceOptions").And.Not.Contain("Process.Start"));
            Assert.That(Read("CampertronLibrary", "function", "Forms", "BorrowedMonitoring.cs"), Does.Contain("public sealed class BorrowedMonitoring"));
            Assert.That(Read("CampertronWebTests", "WebInterfaceHostTests.cs"), Does.Contain("public class WebInterfaceHostTests"));
            // one line of ci.yml's Windows job, and no release workflow changed by it
            string Ci = Read(".github", "workflows", "ci.yml");
            Assert.That(Ci, Does.Contain("'FullyQualifiedName~CampertronUnitTests.function.Forms.MonitoringControllerTests'").And.Not.Contain("WebInterfaceHostTests"));
            Assert.That(Read(".github", "workflows", "release.yml"), Does.Not.Contain("WebInterfaceHost").And.Not.Contain("MonitoringControllerTests"));
            // nothing used it at §HH; since D197 (§HI, PR C) the desktop GUI does, and only its DesktopWebHost makes a façade
            Assert.That(Read("CampertronGUI", "CampertronGUI.csproj"), Does.Contain("CampertronWeb"));
            Assert.That(Directory.GetFiles(DocumentationTests.Repo("CampertronGUI"), "*.cs", SearchOption.AllDirectories).Where(F => !F.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal) && !F.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                .Where(F => File.ReadAllText(F).Contains("new WebInterfaceHost(", StringComparison.Ordinal)).Select(Path.GetFileName), Is.EqualTo(new[] { "DesktopWebHost.cs" }), "one desktop owner");
            Assert.That(Paragraph("**What was built** [V]"), Does.Contain("`ci.yml`'s Windows job: one filter line, `MonitoringControllerTests`, with the job's comment."));
        }

        // ---- the plan, the current state and the roadmap ----

        [Test]
        public void ThePlan_SaysPrBIsDone_AndPrCToPrFNotBegun()
        {
            string Plan_ = Plan();
            string Stands = Part(Plan_, "Where it stands");
            Assert.That(Stands, Does.Contain("- **PR B** (§HH, D196, ER-54): the hosted web infrastructure.")
                // (since §HI PR C is done too, and the plan names PR D next)
                .And.Contain("- **PR C** (§HI, D197; ER-54 amended): the desktop GUI's integration.")
                .And.Contain("- **The site** (§HT, PR #270): its update (G10's site part), with its own approval:"), "(since §HJ PR D is done too: V070LanWebTests; since §HK PR E: V070NativeWebTests; since §HL PR F: V070GuidesTests; since §HM the readiness: V070ReadinessTests; since §HN the candidate: V070Candidate253Tests; since §HO the notes: V070CuratedNotesTests; since §HQ the publication: V070PublicationTests)");
            Assert.That(Plan_, Does.Contain("Its evidence is record §HG in `history/validation/hb_v0.6.1.md`, PR B's record §HH beside it;"));
            Assert.That(V070PublicationTests.Claims(Plan_), Is.Empty);
            Assert.That(Plan_.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
        }

        [Test]
        public void TheCurrentState_SaysPrBIsMerged_NothingUsesIt_AndAuthorizesPrBAlone()
        {
            // (as the current state said it from §HH until §HI, which moved each place it rewrote; V070DesktopWebTests reads it since)
            Assert.That(PublicationTests.MovedHI("The top: Last verified"), Is.EqualTo("Last verified: 2026-12-13 UTC (after `v0.7.0`'s PR B, §HH; earlier ones: §HG back to §DE; former text: §HH). Update this file in the same pull request as any change it describes."));
            Assert.That(PublicationTests.MovedHI("Repository: `master`"), Does.Contain("and `v0.7.0`'s PR B (§HH, D196): the hosted web infrastructure, which nothing uses yet. Former text: §HH."));
            Assert.That(PublicationTests.MovedHI("Repository: the validation baseline"), Does.StartWith("- The .NET validation baseline since §HH:"));
            string Now = Current();
            string Changes = PublicationTests.ChangesSinceV061UntilHQ();
            Assert.That(Changes, Does.Contain("- **`v0.7.0`'s PR B, the hosted web infrastructure: D196, ER-54 (nothing uses it yet):** PR #258; §HH."));
            Assert.That(PublicationTests.MovedHI("§Changes on `master` since `v0.6.1`: the merges"), Is.EqualTo("PR #257's merge is recorded in §HH; PR #258's is owed to the next record. The earlier ones: §GF to §HG."));
            string Position = PublicationTests.MovedHI("Roadmap position: `v0.7.0`, authorized now, not authorized and what is next");
            Assert.That(Position, Does.Contain("PR B (D196, §HH) adds the hosted web infrastructure, which nothing uses yet: the desktop GUI does not host the web UI, and PR C to PR F are not begun."));
            Assert.That(Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's instruction of 2026-12-13 UTC, after Microsoft 365 Copilot's review of PR A: `v0.7.0`'s PR B): the hosted web infrastructure, its tests and records (D196, ER-54, §HH), a line of `ci.yml`'s Windows job, their pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = Position.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "a rerun", "another dispatch", "publication recovery", "another candidate or version", "a change of the notes or the product beyond PR B", "a change of `campertron-unraid`, its template or the listing",
                "a resubmission", "a hosted setting or ruleset", "`v0.7.0`'s PR C or later work and an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(Position, Does.Contain("- Next: Microsoft 365 Copilot's review of this report, then `v0.7.0`'s PR C, the desktop integration, with its own approval. `v0.7.0`, the desktop-managed web interface (D144, D169, D195), is the next release; each of its pull requests starts only with its own approval, and nothing later is pulled forward."));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap granted no gated step");
            Assert.That(Regex.Matches(Part(Now, "Roadmap position"), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            Assert.That(V070PublicationTests.Claims(Now), Is.Empty);
            // the release state is v0.6.1's, unchanged
            Assert.That(PublicationTests.MovedHQ("Latest release: `v0.6.1`"), Does.Contain("- **`v0.6.1`, Latest and immutable:**"));
            // the baseline the current state named until §HI is build-and-test's line of §HH
            Match Baseline = Regex.Match(PublicationTests.MovedHI("Repository: the validation baseline"), @"- The \.NET validation baseline since §HH: ([\d,]+) tests \(([\d,]+) unit, 880 GUI, 1,001 web;");
            Assert.That(Baseline.Success, Is.True);
            Assert.That(Read("docs", "ai-context", "build-and-test.md"), Does.Contain("And since §HH, `v0.7.0`'s PR B, the reusable hosted web infrastructure").And.Contain(Baseline.Groups[1].Value + " tests: " + Baseline.Groups[2].Value + " `CampertronUnitTests`"));
        }

        // ---- the routes, the labels and the core ----

        [Test]
        public void TheRoutesAndLabels_NameRecordHH_D196_ER54_AndTheNextFreeLabels()
        {
            string Router = DocumentationTests.Router();
            Assert.That(Router, Does.Contain("`decisions.md` (the index of D1 to D208 and R1 to R8;")
                .And.Contain("the scope, the risks; its readiness, the notes' draft and the candidate plan (§HM); candidate #253, accepted (D200, §HN); its curated notes (D201, §HO); its pre-tag dry run, its tag and its publication (§HQ); its evidence: records §HG to §HQ (PR B to PR F: D196 to D199)")
                .And.Contain("§Product rules; ER-54; then each area's route (web mode, GUI work, the monitoring) | records §HG to §HQ")
                .And.Contain("§EL (D140, TD-71: the handler's one identity); decisions D79 to D86, D92, D140, D196;")
                .And.Contain("New records take the next free label: decisions D209, technical debt TD-101, open questions #69, validation records §IH, §II and so on (in `history/validation/ia_v0.7.1.md`, started when `hq_v0.7.0.md` neared")
                .And.Contain("engineering rules ER-56 (add its line"));
            // (the two rows as PR B wrote them; since §HI they name §HI and D197 too, and §HI keeps the rows they replaced)
            Assert.That(PublicationTests.MovedHI("The router's authority map: `v0.7.0`"), Does.Contain("its evidence: records §HG, §HH (PR B, D196) | `v0.7.0-plan.md` |"));
            // (the two rows as they were from §HJ until §HK, which named its records as one range)
            Assert.That(PublicationTests.MovedHK("The router's authority map: `v0.7.0`"), Does.Contain("the scope, the risks; its evidence: records §HG, §HH (PR B, D196)"));
            Assert.That(PublicationTests.MovedHK("The router's route: `v0.7.0`"), Does.Contain("§Product rules; ER-54; then each area's route (web mode, GUI work, the monitoring) | records §HG to §HJ"));
            Assert.That(PublicationTests.MovedHI("The router's route: `v0.7.0`"), Does.Contain("| records §HG, §HH; decisions D62, D76, D81, D83, D115, D144, D195, D196;"));
            string History = Read("docs", "ai-context", "history", "README.md");
            Assert.That(History, Does.Contain("§BA to §IG in `validation/`").And.Contain("A new record takes the next free label: §IH, §II and so on; D209; R9; TD-101; #69; ER-56;")
                .And.Contain("| D1 to D208, R1 to R8 |").And.Contain("| ER-01 to ER-55 |")
                .And.Contain("§HH (PR #257's completion, and `v0.7.0`'s PR B, the hosted web infrastructure, D196, 2026-12-13) follows §HG; the file stays under its size recommendation; new label: ER-54."));
            Assert.That(Read("docs", "ai-context", "maintainer-procedures.md"), Does.Contain("with the next free label, §IH or later"));
            Assert.That(Read("docs", "ai-context", "open-questions.md"), Does.Not.Contain("\n| #69 |"), "no new question");
            Assert.That(Read("docs", "ai-context", "technical-debt.md"), Does.Not.Contain("| TD-101 |"), "no new item");
        }

        [Test]
        public void TheCore_KeepsItsHeadroom_AndRecordHHHoldsTheTextItMovedFirst()
        {
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            // (as the core was after §HH's pull request; since §HI V070DesktopWebTests reads it as it is)
            Assert.That(Paragraph("**The core's headroom** [V]"), Does.Contain("At `d354037` the core was 122,047 characters (`CLAUDE.md` 44,962, the router 51,452, `current-state.md` 25,633): 3,953 below the tests' cap of 126,000")
                .And.Contain("is 122,103 after it (45,247, 51,503 and 25,353)")
                .And.Contain("3,897 below the tests' cap of 126,000, 7,897 below the policy's warning at 130,000 and 17,897 below its limit of 140,000"));
            string Record_ = Record();
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record_), Is.EqualTo(12), "§HH holds six blocks of the current state and six rows of the router");
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(6));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(6));
            Assert.That(PublicationTests.MovedHH("The top: Last verified"), Does.StartWith("Last verified: 2026-12-13 UTC (after `v0.7.0`'s decisions and plan, §HG;"));
            Assert.That(PublicationTests.MovedHH("Repository: the validation baseline"), Does.StartWith("- The .NET validation baseline since §HG: 7,984 tests (6,144 unit, 880 GUI, 960 web;"));
            Assert.That(PublicationTests.MovedHH("The router's maintenance: the next labels"), Does.Contain("decisions D196, technical debt TD-91, open questions #68, validation records §HH, §HI and so on"));
            Assert.That(PublicationTests.MovedHH("The router's authority map: engineering rules"), Does.Contain("(ER-01 to ER-53)"));
            Assert.That(PublicationTests.MovedHH("The router's route: web mode"), Does.Contain("| ER-38, ER-13, ER-17, ER-18;").And.Contain("decisions D79 to D86, D92, D140;"));
            // each rewritten place of the current state names §HH
            // (since §HI a place it rewrote names §HI alone, and §HI keeps the line it replaced, with the records that line named)
            Assert.That(Regex.Matches(Current() + "\n" + PublicationTests.StateUntilHI() + "\n" + PublicationTests.StateUntilHJ(), @"(Former (text|lines|line)|former text|The full text): [^\n]*§HH\b", Loose).Count, Is.GreaterThanOrEqualTo(6));
        }
    }
}
