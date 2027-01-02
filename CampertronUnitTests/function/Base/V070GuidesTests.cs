using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §HL and v0.7.0's PR F, read as files of the repository: PR #261's checks, its merge and cleanup and the native web
    // lines of its dry run; the published state unchanged; the README and the user guides on the web interface the desktop GUI
    // hosts, in the application's own words (each word a guide gives the card is a literal of the GUI's or the web UI's source);
    // ss22, its record and its method; TD-91; the plan, the current state, the routes and labels; and the core's headroom with
    // the blocks §HL moved out of it first. Read-only; nothing is run, fetched or written.
    public class V070GuidesTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Multiline;

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Current() => Read("docs", "ai-context", "current-state.md");
        private static string Record() => PublicationTests.RecordHL();
        private static string Plan() => Read("docs", "ai-context", "v0.7.0-plan.md");
        private static string File_() => Read("docs", "ai-context", "history", "validation", "hi_v0.7.0.md");
        private static string Guide(string Name) => Read("docs", Name);
        private static string Wording() => Read("CampertronGUI", "DesktopWebWording.cs");

        // §HL without the blocks it moved out of the core, which keep the former text as it was
        private static string Written()
        {
            string Record_ = Record();
            int Moved = Record_.IndexOf("**The text moved from the core**", StringComparison.Ordinal);
            Assert.That(Moved, Is.GreaterThan(0));
            return Record_[..Moved];
        }

        // a paragraph of §HL from its bold lead to the next bold lead at a line's start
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

        // the card's words a guide names, each a string literal of the GUI's wording (the button's or the label's whole text)
        private static readonly string[] CardWords =
        {
            "Web interface", "Where it listens", "This computer only", "Local network", "Address of this computer", "Refresh the list", "Port", "Start", "Stop",
            "Open in browser", "Copy address", "One-time setup code", "Copy the setup code", "Spell the setup code", "Start without a password?",
            "Start without a password, reachable from the network", "Keep Campertron open", "Stop the web interface and close",
        };

        // ---- the record ----

        [Test]
        public void RecordHL_FollowsHK_InItsFile_WithItsLabel_AndHasNoPlaceholderOrPrivateValue()
        {
            string File = File_();
            Assert.That(Regex.Matches(File, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value), Is.EqualTo(new[] { "HI", "HJ", "HK", "HL", "HM", "HN", "HO", "HP" }).Or.EqualTo(new[] { "HI", "HJ", "HK", "HL", "HM", "HN" }).Or.EqualTo(new[] { "HI", "HJ", "HK", "HL", "HM" }).Or.EqualTo(new[] { "HI", "HJ", "HK", "HL" }), "§HL follows §HK in its file (since §HM, §HM follows it: V070ReadinessTests; since §HN, §HN: V070Candidate253Tests)");
            Assert.That(File, Does.Contain("\n### HL. PR #261's completion, and `v0.7.0`'s PR F: the user guides and the Web interface card's screenshot\n"));
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(File), Is.LessThan(250_000));
            Assert.That(File.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_004), "no line over 1,000 characters but a quoted core line's");
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "§HL's own lines");
            string Record_ = Record();
            Assert.That(Record_, Does.Not.Contain("@@").And.Not.Contain("PENDING").And.Not.Contain("INTERIM"), "every placeholder filled");
            Assert.That(Regex.IsMatch(Record_, @"@[A-Z0-9]+@"), Is.False, "no placeholder of the record's tool left");
            List<string> Controls = Regex.Matches(Record_, @"(?m)^\| (VF\d{2}) \| [^|\n]+ \| [^|\n]+ \|$").Select(M => M.Groups[1].Value).ToList();
            Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Count).Select(I => $"VF{I:00}")).And.Count.GreaterThanOrEqualTo(12));
            Assert.That(Regex.Matches(Record_, @"(?m)^\| VF\d{2} \| [^|\n]+ \| \d+ failed").Count, Is.EqualTo(Controls.Count), "each seen");
            Assert.That(Paragraph("**The negative controls** [V]"), Does.Contain($"(VF01 to VF{Controls.Count:00};"));
            Assert.That(Read("docs", "ai-context", "history", "README.md"), Does.Contain($"the negative controls VF01 to VF{Controls.Count:00};")
                .And.Contain("| §HL, with the text moved from `../current-state.md` and `../README.md` (the router)"));
            // no private value: no address but loopback's own (not even the namespace's documentation address), no e-mail address, no
            // home folder, no code
            Assert.That(Regex.Matches(File, @"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").Select(M => M.Value).Where(V => V != "127.0.0.1"), Is.Empty);
            Assert.That(Regex.IsMatch(File, @"[\w.+-]+@[\w-]+\.[a-z]{2,}"), Is.False, "no e-mail address");
            Assert.That(File, Does.Not.Contain("/home/"));
            Assert.That(Regex.IsMatch(File, @"\b[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}\b"), Is.False, "no setup or pairing code");
            Assert.That(Paragraph("**The evidence**"), Does.Contain("`~/campertron-v070-pr-f-evidence/`").And.Contain("No password, cookie, token or setup code is kept."));
            // nothing it claims beyond what happened: no release step, no person's test, no announcement
            Assert.That(V070PlanTests.Claims(Written()), Is.Empty);
            Assert.That(V061PublicationTests.Claims(Written()), Does.Not.Contain("an announcement happened").And.Not.Contain("a person tested the published release"));
            Assert.That(Paragraph("**The approval** [V]"), Does.Contain("\"Shaun has explicitly approved PR F.\"")
                .And.Contain("Do not begin release candidate creation.\"")
                .And.Contain("\"Do not fabricate screenshots or substitute mockups while claiming they show the application.\"")
                .And.Contain("\"Do not update campertron.com. Do not modify website deployment settings. Do not dispatch Pages workflows.\"")
                .And.Contain("Not authorized by it, and not done: a product change, the readiness, a manual dispatch or rerun, a candidate, a tag, a publication,"));
        }

        [Test]
        public void PR261sChecks_MergeAndCleanup_AndTheNativeWebLines_AreRecorded()
        {
            string Checks = Paragraph("**PR #261's checks and merge** [V]");
            Assert.That(Checks, Does.Contain("CI #603 (49311334838, `pull_request`, attempt 1, 14:38:20 to 14:47:49 UTC) ran on the tested merge `79189d666398b248bd15fe96d19b1aff3161a0e0`")
                .And.Contain("`CampertronUnitTests` 6,185 passed and 44 skipped of 6,229, `CampertronGUITests` 946 of 946, `CampertronWebTests` 1,005 passed and 6 skipped of 1,011")
                .And.Contain("\"Total 1986: passed 1923, failed 0, not executed 0\"")
                .And.Contain("Release dry run #252 (49311335166, `pull_request`, attempt 1, 14:38:20 to 15:01:38 UTC) passed")
                .And.Contain("28 a success and 2 skipped (`Publish image to GHCR`, `Create GitHub release`, as in every dry run). No job failed; nothing was dispatched or rerun.")
                .And.Contain("merged on 2026-12-14 at 15:03:04 UTC as `6696d44ecd3f9f85c73441f9d14254723ff26e22` (parents `bdd4bf2` and `ae1d45e`)")
                .And.Contain("(`674bce9ecfa6f4b41c0ffa7b801ef0e625bbb556`). The merge started no Release run and no Pages run")
                .And.Contain("Post-merge CI #604 (49316561024, `push`, on `6696d44`, attempt 1, 15:03:07 to 15:14:58 UTC) passed"));
            // the native lines: six targets natively, win-x86 as compatibility execution, linux-arm's GUI nowhere
            foreach (string Target in new[] { "linux-x64 X64 (151742569053, port 35197)", "linux-arm64 Arm64 (151742569002, 42373)", "win-x64 X64 (151742569119, 54084)",
                "win-arm64 Arm64 (151742569116, 57631)", "osx-x64 X64 (151742569251, 49213)", "osx-arm64 Arm64 (151742569149, 49214) natively",
                "win-x86 X86 (151742569167, 55269) as compatibility execution on 64-bit Windows" })
            {
                Assert.That(Checks, Does.Contain(Target), Target);
            }
            Assert.That(Checks, Does.Contain("\"ok ipv4=200 ipv6=200 body=ok pages=setup host-check=400 session-cookies=none\"")
                .And.Contain("\"yes ipv4=refused ipv6=refused restart=none\"").And.Contain("\"none setup-code=absent keys=absent paths=absent\"")
                .And.Contain("linux-arm (emulated, 151742569044) ran the console's self-tests only"));
            Assert.That(Paragraph("**The cleanup** [V]"), Does.Contain("the branch `v0.7.0/pr-e-native-web-smoke`, which held no commit `master` lacked (its head `ae1d45e` is a parent of `6696d44`)")
                .And.Contain("the one stash of 2026-11-28 kept"));
            Assert.That(Paragraph("**The published state** [V]"), Does.Contain("the tag `v0.6.1`, object `6376b3cb0b1806cefb890b53c3c372dbaefa92be`")
                .And.Contain("release 479468453 immutable, Latest, not a draft, `prerelease: false`, 17 assets, its body 13,934 bytes, SHA-256 `f924961cd31d716e5c082fa614b7e86be909957a65e32c1ba85a2a36bee5361b`")
                .And.Contain("`sha256:61f32d4afc3219bc905baef44dc281a03917ba872637655d2c87f8544274fff8`").And.Contain("Unchanged."));
            Assert.That(Paragraph("**The starting state** [V]"), Does.Contain("`master` and `origin/master` at `6696d44ecd3f9f85c73441f9d14254723ff26e22`"));
        }

        // ---- the guides ----

        [Test]
        public void TheReadme_SaysTheDesktopAppRunsTheWebUI_OnThisComputerOnly_AndKeepsTheStandaloneStart()
        {
            string Readme = Read("README.md");
            Assert.That(Readme, Does.Contain("the [latest release](https://github.com/ShaunAnthonyHathaway/Campertron/releases/latest).\n\n## What it does\n"), "§HL's sentence on the main branch stood here until the publication's edits (§HS), v0.7.1's from §IB until §IK");
            // (the interfaces' table unchanged: ReadmeInterfacesTableTests holds it; the section below it gives both starts)
            Assert.That(ReadmeInterfacesTableTests.Starts.Single(S => S.Interface == "Web UI").Start, Is.EqualTo("<code>CampertronConsole --web</code>"));
            string Web = Part(Readme, "The web UI");
            Assert.That(Web, Does.StartWith("\n**From the desktop app:** under **Settings** > **System** > **Web interface**, select **Start**, and your default browser opens the web UI. It listens on this computer only, unless you deliberately choose **Local network** and one address of this computer for that start.")
                .And.Contain("While no password is set, the card shows the one-time **setup code**. Closing the desktop app stops the web UI. [The desktop app guide](docs/desktop.md#web-interface) shows the card.")
                .And.Contain("**On its own,** for a computer or server that stays on:\n\n```sh\n./CampertronConsole --web\n```")
                .And.Contain("Web mode listens on port 8790 on **every network interface**").And.Contain("- **It speaks plain HTTP.**"));
            Assert.That(Readme, Does.Contain("- The desktop app and the interactive console monitor only while they are open, and the web UI the desktop app runs stops with it; for monitoring around the clock use web mode, the classic console or the container."));
            // no claim the README must not make: experimental, no HTTPS promised, no firewall configured
            Assert.That(Regex.IsMatch(Readme, @"\bexperimental\b|\bHTTPS\b[^.\n]*\b(built in|by itself)\b|\bconfigures? (the |your )?firewall", Loose), Is.False);
        }

        [Test]
        public void TheDesktopGuide_DescribesTheCard_InTheAppsOwnWords()
        {
            string Desktop = Guide("desktop.md");
            string Card = Part(Desktop, "Web interface");
            string Source = Wording();
            foreach (string Words in CardWords)
            {
                Assert.That(Source, Does.Contain("\"" + Words + "\""), "the GUI's literal: " + Words);
                Assert.That(Regex.IsMatch(Card, @"\*\*" + Regex.Escape(Words) + @":?\*\*"), Is.True, "docs/desktop.md §Web interface, in bold (a lead with its colon): " + Words);
            }
            Assert.That(Card, Does.Contain("<img src=\"ss22.png\" width=\"787\" alt=\"The desktop app's Web interface card in the dark theme, on: the web interface is on at http://127.0.0.1:8790/, on this computer only;"));
            Assert.That(Card, Does.Contain("It runs only while the app's window is open, and starts only when you select **Start**: never by itself, not even after a restart.")
                .And.Contain("**This computer only**, the default, means only browsers on this computer can reach it")
                .And.Contain("it never listens on every address. Either choice is for one start: the next start is on this computer only again, and nothing is saved.")
                .And.Contain("8790 unless you type another, from 1024 to 65535, for this start only.").And.Contain("Campertron never tries another port by itself.")
                .And.Contain("The code is shown only on the card and works once, within 30 minutes")
                .And.Contain("The web UI speaks plain HTTP. Your operating system may ask whether to let Campertron accept connections; Campertron changes no firewall rule")
                .And.Contain("each start on the local network first asks **Start without a password?**")
                .And.Contain("**Closing the app stops the web interface.**")
                .And.Contain("Starting or stopping the web interface doesn't start or stop it.")
                .And.Contain("the window's Beam and the web UI's Beam are separate"));
            // the restart, the tabs, the intro and what was tested
            Assert.That(Desktop, Does.Contain("**System**: the theme, the current configuration, the campground data, **Export and Import** and the **Web interface**.")
                .And.Contain("while its web interface is on it doesn't restart, and starts the Monitoring again without restarting.")
                .And.Contain("the app restarts itself afterwards, unless its web interface is on: then close the app and open it again to use the new data.")
                .And.Contain("start its web interface on this computer only, check its answers, stop it and close. Its web interface on the local network was tested on Linux only, in an isolated network, and no test let the app open a real browser."));
            // no internal name, key or class in the section
            Assert.That(Regex.IsMatch(Card, @"\b(DesktopWebHost|WebInterfaceHost|networkListening|passwordProtection|ViewModel|Kestrel)\b"), Is.False);
        }

        [Test]
        public void TheWebGuide_TellsItsThreeWaysApart_AndNetworkListeningIsNotTheDesktopApps()
        {
            string Web = Guide("web-ui.md");
            string Where = Part(Web, "Where it runs");
            Assert.That(Where, Does.Contain("| **Web mode** | `CampertronConsole --web` | on every network interface, unless `--listen` or `Web.yaml` say otherwise | with Ctrl+C or its service |")
                .And.Contain("| **From the desktop app** | **Start** on its [Web interface card](desktop.md#web-interface) | on this computer only, unless you choose one local network address for that start | with **Stop**, or when you close the desktop app |")
                .And.Contain("| **In a container** | the image with `--web` ([Docker](docker.md)) | on the ports you publish | when the container stops |")
                .And.Contain("This guide describes web mode; a container's web UI is web mode, and needs no desktop app."));
            Assert.That(Read("CampertronWeb", "WebHostWords.cs"), Does.Contain("\"Show a new setup code in Campertron's window\""));
            Assert.That(Web, Does.Contain("(from the desktop app, **Show a new setup code in Campertron's window**)")
                .And.Contain("When the desktop app runs the web UI, its **Web interface** card shows the setup code instead, while no password is set.")
                .And.Contain("From the desktop app: **Stop** on its card, delete `Web.password` and **Start** again: the card shows a new setup code.")
                .And.Contain("When the desktop app runs the web UI, this page shows and controls the desktop app's own Monitoring")
                .And.Contain("The desktop app's web UI doesn't use it: its card asks where to listen at each start. |")
                .And.Contain("The desktop app's web UI stops with **Stop** on its card, or when you close the desktop app, which asks first while it is on."));
            // networkListening's own help says the same, in the shared form
            Assert.That(Read("CampertronLibrary", "function", "Forms", "WebSettingsViewModel.cs"), Does.Contain("the desktop GUI's Web interface card doesn't use it"));
        }

        [Test]
        public void TheTroubleshootingGuide_CoversTheCardsProblems_InTheAppsWords()
        {
            string Web = Part(Guide("troubleshooting.md"), "The web UI");
            foreach (string Lead in new[] { "**The desktop app's web interface couldn't start: \"it can't listen on port …\".**", "**The browser didn't open.**",
                "**\"This computer doesn't have that address now\".**", "**Other devices can't reach the desktop app's web interface.**",
                "**The card doesn't show a setup code.**", "**The web UI stopped when I closed the desktop app.**" })
            {
                Assert.That(Web, Does.Contain("\n" + Lead + " "), Lead);
            }
            // each quoted word is the application's
            Assert.That(Read("CampertronWeb", "WebMode.cs"), Does.Contain("\"it can't listen on port \""));
            Assert.That(Wording(), Does.Contain("\"Campertron couldn't open your browser. The web interface is on: open \"")
                .And.Contain("\"This computer doesn't have that address now, so the web interface was not started.").And.Contain(", on the local network.\""));
            Assert.That(Web, Does.Contain("The card says \"Campertron couldn't open your browser.\", and the web interface is still on")
                .And.Contain("Campertron never tries another port by itself").And.Contain("Campertron changes no firewall rule.")
                .And.Contain("For a web UI that stays on, use web mode (`CampertronConsole --web`) or the container."));
            Assert.That(Guide("troubleshooting.md"), Does.Contain("- The desktop app's web interface runs only while the app is open. On the local network anyone who can reach the address you choose can open its sign-in page, and Campertron never changes a firewall."));
        }

        [Test]
        public void TheOtherGuides_AgreeWithTheDesktopAppsWebUI()
        {
            Assert.That(Guide("security.md"), Does.Contain("| Web UI setup code | memory | once, in web mode's output (from the desktop app, on its **Web interface** card), while no password is set |")
                .And.Contain("- **The desktop app's web interface listens on this computer only** unless you choose **Local network** and one address of this computer, for one start;"));
            Assert.That(Guide("getting-started.md"), Does.Contain("| Web UI | `CampertronConsole --web`, or **Start** on the desktop app's **Web interface** card, then a browser | [The web UI](web-ui.md) |")
                .And.Contain("| After a refresh of the campground data | restarts itself, unless its web interface is on | restart web mode yourself |")
                .And.Contain("The web UI's column is web mode's."));
            Assert.That(Guide("notifications.md"), Does.Contain("| Web UI (web mode) | by itself whenever web mode starts")
                .And.Contain("The web UI the desktop app runs shows and controls the desktop app's Monitoring, and never starts or stops it."));
            Assert.That(Guide("transfer.md"), Does.Contain("and the web UI the desktop app runs uses `CampertronGUI.exe`'s;")
                .And.Not.Contain("The web UI runs inside `CampertronConsole.exe`"));
            Assert.That(Guide("platforms.md"), Does.Contain("The desktop app opens its real window, looks at its data, starts its web interface on this computer only, checks its answers, stops it and closes.")
                .And.Contain("- **The desktop app's web interface beyond this computer.**"));
            // the guides still name no version (PS-17)
            foreach (string Name in new[] { "desktop.md", "web-ui.md", "troubleshooting.md", "security.md", "getting-started.md", "notifications.md", "transfer.md", "platforms.md" })
            {
                // (since §IB the transfer guide names the first version that reads the newer notification settings, once: a minimum
                // version, as Beam's 0.4.0 is; since v0.7.2's PR 7 the version that brings OpenClaw and the webhook likewise, and what 0.7.1
                // does with their files)
                Assert.That(Regex.Matches(Guide(Name), @"[^.\n]*\b0\.7\.\d\b[^.\n]*").Select(M => M.Value.Trim()),
                    Is.EqualTo(Name switch
                    {
                        "transfer.md" => new[] { "Some notification settings can be read only by Campertron 0.7.1 or newer: `outputTo: Notifications`, `enabled` in `Email",
                            "yaml`** (package format 3) needs Campertron 0.7.2 or newer at the receiver, in the same way: an older one refuses it too" },
                        "notifications.md" => new[] { "It is used only with `outputTo: Notifications` and needs Campertron 0.7.2 or newer", "It is used only with `outputTo: Notifications` and needs Campertron 0.7.2 or newer",
                            "Version 0.7.1 knows all of these, but takes `OpenClaw", "For version 0.7.1, move only the last two, and change `outputTo` only if no other provider is turned on" },
                        _ => System.Array.Empty<string>()
                    }), Name);
            }
        }

        // ---- the screenshot and TD-91 ----

        [Test]
        public void TheScreenshot_IsRecorded_ShownByTheDesktopGuide_AndItsMethodRecorded()
        {
            string Documentation = Read("docs", "ai-context", "v0.4.0-documentation.md");
            Assert.That(Documentation, Does.Contain("| `docs/ss22.png` | 1574×895 | 109,896 | `2f96370b8cf8b7eb580fa45c867d4db481021de0015a9d6a04c0d3d970be1297` | `CampertronGUI`, a real window under a nested KWin, 1000×890 at 1.6, cut to the card | `docs/desktop.md` |")
                .And.Contain("`ss22` is new on 2026-12-14 UTC for `v0.7.0`'s PR F (record §HL)"));
            string Procedures = Read("docs", "ai-context", "maintainer-procedures.md");
            Assert.That(Procedures, Does.Contain("| `docs/ss22.png` | GUI, Settings > System > **Web interface**, on, on this computer only at `http://127.0.0.1:8790/`, with a password set, so no setup code, **Dark** |")
                .And.Contain("- **The capture of §HL** (2026-12-14 UTC, `ss22`):"));
            Assert.That(Paragraph("**The screenshot** [V]"), Does.Contain("`docs/ss22.png`, 1574×895, 109,896 bytes, SHA-256 `2f96370b8cf8b7eb580fa45c867d4db481021de0015a9d6a04c0d3d970be1297`")
                .And.Contain("the launcher wrote a throwaway password (random, never written down, kept or shown)")
                .And.Contain("`run-contained.sh` said 0 packets beyond loopback, 0 DNS packets"));
            // the site shows none of it before the publication (D87)
            Assert.That(File.Exists(DocumentationTests.Repo("site", "img", "ss22.png")), Is.False);
            Assert.That(Read("site", "index.html"), Does.Not.Contain("Web interface card"));
            // only the desktop guide shows it
            Assert.That(Directory.GetFiles(DocumentationTests.Repo("docs"), "*.md").Concat(new[] { DocumentationTests.Repo("README.md") })
                .Where(F => File.ReadAllText(F).Contains("ss22.png", StringComparison.Ordinal)).Select(Path.GetFileName), Is.EqualTo(new[] { "desktop.md" }));
        }

        [Test]
        public void TD91_IsIndexedAndRecorded_AndTheXamlIsAsItSays()
        {
            string Debt = Read("docs", "ai-context", "technical-debt.md");
            Assert.That(Debt, Does.Contain("| TD-91 | The desktop GUI's Web interface card centers its **Address of this computer** list under its left-aligned label:")
                .And.Contain("| open | approval | no | the maintainer's approval of the correction, before `v0.7.0`'s candidate or later | §HL | [TD-91](#td-91) |")
                .And.Contain("\n## Found by `v0.7.0`'s PR F (2026-12-14, §HL)\n\n### TD-91\n")
                .And.Contain("This file is the current authority for the technical debt TD-01 to TD-102:"));
            // the record stays true while the XAML is as it says: when it is corrected, this test and TD-91 change together
            string Xaml = Read("CampertronGUI", "Views", "WebInterfaceView.axaml");
            Assert.That(Regex.IsMatch(Xaml, @"<ComboBox Name=""WebInterfaceAddressBox""[^>]*HorizontalAlignment=""Stretch"" MaxWidth=""560"""), Is.True);
            Assert.That(Paragraph("**Defects found** [V]"), Does.Contain("recorded as TD-91 (open, not blocking; its correction needs its own approval)"));
            Assert.That(Read("docs", "ai-context", "business-rules-gui.md"), Does.Contain("TD-91: the address list is centered under its label (open).")
                .And.Not.Contain("the user guides and screenshots (PR F)"));
        }

        // ---- the plan, the current state ----

        [Test]
        public void ThePlan_SaysPrFIsDone_AndTheReadinessNotBegun()
        {
            string Plan_ = Plan();
            string Stands = Part(Plan_, "Where it stands");
            Assert.That(Stands, Does.Contain("- **PR F** (§HL): the user documentation and the card's screenshot.")
                .And.Contain("Found: TD-91, the address list centered under its label, open. No product change.")
                .And.Contain("- **The site** (§HT, PR #270): its update (G10's site part), with its own approval:"), "(since §HM the readiness is done: V070ReadinessTests; since §HN the candidate: V070Candidate253Tests; since §HO the notes: V070CuratedNotesTests; since §HQ the publication: V070PublicationTests)");
            Assert.That(Plan_, Does.Contain("the README's publication-time edits (its note on the main branch removed, §HL) and the site after it."));
            Assert.That(V070PublicationTests.Claims(Plan_), Is.Empty);
            Assert.That(Plan_.Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
        }

        [Test]
        public void TheCurrentState_SaysPrFIsMerged_AndAuthorizesPrFAlone()
        {
            // (as the current state said it from §HL until §HM, which moved each place it rewrote; V070ReadinessTests reads it since)
            string Now = Current();
            Assert.That(PublicationTests.MovedHM("The top: Last verified"), Does.StartWith("Last verified: 2026-12-14 UTC (after `v0.7.0`'s PR F, §HL; earlier ones: §HK back to §DE; former text: §HL)."));
            // (the line §HM wrote and the roadmap's line, as they stood until §HQ moved them when `v0.7.0` was published)
            Assert.That(PublicationTests.MovedHQ("Repository: `master` and its account"), Does.Contain("and `v0.7.0`'s PR B to PR F (§HH to §HL; D196 to D199):"));
            Assert.That(PublicationTests.MovedHM("Repository: `master`"), Does.Contain("and `v0.7.0`'s PR B to PR F (§HH to §HL; D196 to D199):").And.Contain("Former text: §HL."));
            string Changes = PublicationTests.ChangesSinceV061UntilHQ();
            Assert.That(Changes, Does.Contain("- **`v0.7.0`'s PR F, the user guides and the card's screenshot `ss22`:** PR #262; §HL.")
                .And.Contain("Since §HL the README and the guides describe `master`'s desktop-managed web interface"));
            Assert.That(PublicationTests.MovedHM("§Changes on `master` since `v0.6.1`: the merges"), Is.EqualTo("PR #261's merge is recorded in §HL; PR #262's is owed to the next record. The earlier ones: §GF to §HK."));
            Assert.That(PublicationTests.MovedHQ("Roadmap position: `v0.7.0`, its readiness, candidate and notes"), Does.Contain("PR B to PR F (D196 to D199, §HH to §HL)").And.Contain("TD-91 is open."));
            string Position = PublicationTests.MovedHM("Roadmap position: `v0.7.0`, authorized now, not authorized and what is next");
            Assert.That(Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's instruction of 2026-12-14 UTC, after Microsoft 365 Copilot's review of PR E: `v0.7.0`'s PR F): the user documentation and screenshots, their validation and records (§HL), their pull request and its merge; then stop for Microsoft 365 Copilot's review."));
            string NotAuthorized = Position.Split('\n').Single(L => L.StartsWith("  Not authorized and not begun:", StringComparison.Ordinal));
            foreach (string Closed in new[] { "a rerun", "another dispatch", "publication recovery", "another candidate or version", "a change of the notes or the product", "a site change",
                "a change of `campertron-unraid`, its template or the listing", "a resubmission", "a hosted setting or ruleset", "`v0.7.0`'s readiness and an announcement" })
            {
                Assert.That(NotAuthorized, Does.Contain(Closed), Closed);
            }
            Assert.That(Position, Does.Contain("- Next: Microsoft 365 Copilot's review of this report, then `v0.7.0`'s readiness"));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap granted no gated step");
            Assert.That(Regex.Matches(Part(Now, "Roadmap position"), V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            Assert.That(V070PublicationTests.Claims(Now), Is.Empty);
            Assert.That(PublicationTests.MovedHQ("Latest release: `v0.6.1`"), Does.Contain("- **`v0.6.1`, Latest and immutable:**"));
            // the baseline it named then (since §HM the readiness's: V070ReadinessTests)
            Assert.That(PublicationTests.MovedHM("Repository: the validation baseline"), Does.StartWith("- The .NET validation baseline since §HL:").And.Contain("1,034 release-policy cases"));
        }

        // ---- the routes, the labels and the core ----

        [Test]
        public void TheRoutesLabelsAndCore_NameRecordHL_TD91_TheNextFreeLabels_AndKeepTheHeadroom()
        {
            string Router = DocumentationTests.Router();
            Assert.That(Router, Does.Contain("`decisions.md` (the index of D1 to D214 and R1 to R8;")
                .And.Contain("`technical-debt.md` (TD-01 to TD-102;")
                .And.Contain("its evidence: records §HG to §HQ (PR B to PR F: D196 to D199) | `v0.7.0-plan.md`;")
                .And.Contain("| records §HG to §HQ; decisions D62, D76, D81, D83, D115, D144, D195 to D201; ER-06, ER-28, ER-36,")
                .And.Contain("New records take the next free label: decisions D215, technical debt TD-103, open questions #69, validation records §IV, §IW and so on (in `history/validation/in_v0.7.2.md`, started when `ih_v0.7.1.md` neared"));
            string History = Read("docs", "ai-context", "history", "README.md");
            Assert.That(History, Does.Contain("§BA to §IU in `validation/`").And.Contain("TD-01 to TD-102;")
                .And.Contain("A new record takes the next free label: §IV, §IW and so on; D215; R9; TD-103; #69; ER-58; business rule §60.")
                .And.Contain("| TD-01 to TD-102 |")
                .And.Contain("§HL (PR #261's completion, and `v0.7.0`'s PR F, the user guides and the Web interface card's screenshot, 2026-12-14) follows §HK in `validation/hi_v0.7.0.md`"));
            Assert.That(Read("docs", "ai-context", "maintainer-procedures.md"), Does.Contain("with the next free label, §IV or later"));
            Assert.That(Read("docs", "ai-context", "open-questions.md"), Does.Not.Contain("\n| #69 |"), "no new question");
            Assert.That(Read("docs", "ai-context", "decisions.md"), Does.Not.Contain("| D215 |"), "no new decision: PR F changes no behavior");
            Assert.That(Read("CLAUDE.md"), Does.Not.Contain("§HL"), "PR F adds nothing to CLAUDE.md");
            // the core
            string[] Core = { Read("CLAUDE.md"), Read("docs", "ai-context", "README.md"), Read("docs", "ai-context", "current-state.md") };
            int Total = Core.Sum(T => T.Length);
            Assert.That(Total, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Assert.That(126_000 - Total, Is.GreaterThanOrEqualTo(3_850), "at least the margin §GS left (3,850)");
            Assert.That(Core.SelectMany(T => T.Split('\n')).Max(L => L.Length), Is.LessThanOrEqualTo(1_000), "no core line over 1,000 characters");
            Assert.That(Paragraph("**The core's headroom** [V]"), Does.Contain("At `6696d44` the core was 122,137 characters (`CLAUDE.md` 45,687, the router 51,565, `current-state.md` 24,885): 3,863 below the tests' cap of 126,000")
                // (the core as §HL left it; since §HM the core is §HM's: V070ReadinessTests)
                .And.Contain("is 122,135 after it (45,687, 51,565 and 24,883)")
                .And.Contain("3,865 below the tests' cap of 126,000, 7,865 below the policy's warning at 130,000 and 17,865 below its limit of 140,000"));
            string Record_ = Record();
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record_), Is.EqualTo(10), "§HL holds six blocks of the current state and four rows or lines of the router");
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./current-state\.md`\*\* \(").Count, Is.EqualTo(6));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./\.\./CLAUDE\.md`\*\* \(").Count, Is.EqualTo(0));
            Assert.That(Regex.Matches(Record_, @"(?m)^- \*\*[^\n]*; `\.\./\.\./README\.md`, the router\*\* \(").Count, Is.EqualTo(4));
            Assert.That(PublicationTests.MovedHL("The router's maintenance: the next labels"), Does.Contain("decisions D200, technical debt TD-91, open questions #68, validation records §HL, §HM and so on (in `history/validation/hi_v0.7.0.md`"));
            Assert.That(PublicationTests.MovedHL("The router's authority map: technical debt"), Does.Contain("`technical-debt.md` (TD-01 to TD-90;"));
            // each rewritten place of the current state names §HL
            Assert.That(Regex.Matches(Current() + "\n" + PublicationTests.StateUntilHM() + "\n" + PublicationTests.StateUntilHQ(), @"(Former (text|lines|line)|former text|The full text): [^\n]*§HL\b", Loose).Count, Is.GreaterThanOrEqualTo(6), "the six rewritten places of the current state that had a former text (since §HM some moved there)");
        }
    }
}
