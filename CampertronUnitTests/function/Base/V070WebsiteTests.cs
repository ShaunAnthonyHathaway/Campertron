using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace CampertronUnitTests.function.Base
{
    // Record §HT and G10's site part, read as files of the repository: PR #269's completion; campertron.com's page, which names the
    // published 0.7.0 as its current release and says that the desktop app can run the web UI, in the words of the README, the guides
    // and the published notes, beside the web UI on its own; nothing of it the product doesn't do; the record's audit, hashes, links
    // and browser checks against the page; the page's deployment called owed until §HU, which records it as done (V071PlanTests); the gates, the plan, the readiness and the procedures; the labels, the core and the text §HT moved out of it.
    // WebsiteTests reads the rest of the page. Read-only; nothing is run, fetched or written.
    public class V070WebsiteTests
    {
        private const RegexOptions Loose = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
        private const string Release = "https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.7.0";

        private static string Read(params string[] Parts) => DocumentationTests.Read(Parts);
        private static string Context(string Name) => Read("docs", "ai-context", Name);
        private static string Current() => Context("current-state.md");
        private static string Page() => Read("site", "index.html");
        private static string Record() => PublicationTests.RecordHT();

        // §HT without the blocks it moved out of the core, which keep the former text as it was
        private static string Written() => Record()[..Record().IndexOf("**The text moved from the core**", StringComparison.Ordinal)];

        // a paragraph of §HT from its bold lead to the next bold lead at a line's start
        private static string Paragraph(string Lead)
        {
            int Start = Written().IndexOf("\n" + Lead, StringComparison.Ordinal);
            Assert.That(Start, Is.GreaterThan(0), Lead);
            string From = Written()[(Start + 1)..];
            Match Next = Regex.Match(From, @"\n\*\*[^\n]*\*\*");
            return Next.Success ? From[..Next.Index] : From;
        }

        private static string Part(string Document, string Heading)
        {
            Match Found = Regex.Match(Document + "\n## ", "\n## " + Regex.Escape(Heading) + "\n(.*?)(?=\n## )", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "the section \"" + Heading + "\" exists");
            return Found.Groups[1].Value;
        }

        // what the page must not say of the web UI the desktop app runs, each a thing `v0.7.0` doesn't do
        private static readonly (string What, string Pattern)[] NotSo =
        {
            ("the web UI needs the desktop app", @"\bweb (UI|interface)\b[^.]*\b(needs|requires|depends on|works only (from|with|in))\b[^.]*\bdesktop app\b|\bonly (from|with|in|through) the desktop app\b"),
            ("the desktop app's web UI is open to the network without a choice", @"\bfrom the desktop app,? it listens on (?!this computer only\b)|\bdesktop app\b(?![^.]*\b(unless|if you)\b)[^.]*\bother (devices|computers)\b[^.]*\b(open|reach|use)\b"),
            ("the web UI goes on after the app", @"\b(keeps running|stays on|goes on|continues|keeps monitoring)\b[^.]*\b(after|when|once)\b[^.]*\b(close|closed|closing|quit)\b[^.]*\bapp\b"),
            ("the web UI asks for no password", @"\b(no|without a|needs no|asks for no) password\b"),
            ("the web UI starts by itself", @"\bweb (UI|interface)\b[^.]*\b(starts|opens|runs) (by itself|automatically|whenever|as soon as)\b"),
            ("the web UI serves HTTPS", @"\b(it|web UI|web interface|Campertron) (serves|uses|provides|supports|speaks) HTTPS\b"),
        };

        private static List<string> Found(string Text) =>
            Text.Split('\n').SelectMany(DocumentationTests.Sentences).SelectMany(S => NotSo.Where(N => Regex.IsMatch(S, N.Pattern, Loose)).Select(N => N.What + ": " + S)).ToList();

        [TestCase("The web UI needs the desktop app.", "the web UI needs the desktop app")]
        [TestCase("You can start the web UI only from the desktop app.", "the web UI needs the desktop app")]
        [TestCase("Started from the desktop app, it listens on your local network.", "the desktop app's web UI is open to the network without a choice")]
        [TestCase("The desktop app runs the web UI, so other devices can open it.", "the desktop app's web UI is open to the network without a choice")]
        [TestCase("The web UI keeps running after you close the desktop app.", "the web UI goes on after the app")]
        [TestCase("On this computer it asks for no password.", "the web UI asks for no password")]
        [TestCase("The web UI starts automatically with the desktop app.", "the web UI starts by itself")]
        [TestCase("From the desktop app it serves HTTPS.", "the web UI serves HTTPS")]
        public void TheRule_SeesWhatTheProductDoesNot(string Sentence, string Expected) => Assert.That(Found(Sentence), Is.EqualTo(new[] { Expected + ": " + Sentence }));

        // ---- the page ----

        [Test]
        public void ThePage_SaysTheDesktopAppRunsTheWebUI_AsTheReadmeTheGuidesAndTheNotesDo()
        {
            string Seen = WebsiteTests.Visible(Page());
            // the desktop app's card: where, Start, the default browser
            Assert.That(Seen, Does.Contain("It can run the web UI too: under Settings > System > Web interface, select Start, and your default browser opens it."));
            string Readme = Read("README.md").Replace("\r\n", "\n"), Desktop = Part(Read("docs", "desktop.md").Replace("\r\n", "\n"), "Web interface"), Web = Read("docs", "web-ui.md").Replace("\r\n", "\n"), Notes = Read(".github", "release-notes", "v0.7.0.md");
            Assert.That(Readme, Does.Contain("under **Settings** > **System** > **Web interface**, select **Start**, and your default browser opens the web UI."));
            Assert.That(Notes, Does.Contain("- **Settings > System > Web interface:** select **Start**, and your default browser opens the web UI."));
            // this computer only, unless its user chooses, in the README's words
            const string Listens = "this computer only, unless you deliberately choose Local network and one address of this computer for that start.";
            Assert.That(Seen, Does.Contain("Started from the desktop app, it listens on " + Listens));
            Assert.That(Readme.Replace("**", ""), Does.Contain("It listens on " + Listens));
            Assert.That(Web, Does.Contain("| on this computer only, unless you choose one local network address for that start | with **Stop**, or when you close the desktop app |"));
            // the password as ever, the setup code in the app
            Assert.That(Seen, Does.Contain("It asks for a password by default. The first start gives you a one-time setup code, in its output or in the desktop app; you enter it in the browser and choose the password."));
            Assert.That(Desktop, Does.Contain("While no password is set, the card shows a **One-time setup code**"));
            // one Monitoring, and the end with the app
            Assert.That(Seen, Does.Contain("Start it from the desktop app: it shares the app's Monitoring, and closing the app stops it.").And.Contain("and the web UI the desktop app runs stops with it."));
            Assert.That(Desktop, Does.Contain("- **One Monitoring:** the web UI's **Monitoring** page shows and controls the app's own Monitoring").And.Contain("- **Closing the app stops the web interface.**"));
            // the program a firewall asks about
            Assert.That(Seen, Does.Contain("Started on its own, the web UI runs inside CampertronConsole.exe, so it generally uses the console's answer when it is the same file in the same folder; started from the desktop app, it uses CampertronGUI.exe's."));
            Assert.That(Read("docs", "transfer.md"), Does.Contain("and the web UI the desktop app runs uses `CampertronGUI.exe`'s;"));
        }

        [Test]
        public void ThePage_KeepsTheWebUIOnItsOwn_TheConsoleAndTheContainer_AndClaimsNothingTheProductDoesNot()
        {
            string Seen = WebsiteTests.Visible(Page());
            Assert.That(Seen, Does.Contain("Or run it on its own, without the desktop app: CampertronConsole with --web on a computer or server that stays on, used from your home network.")
                .And.Contain("Started on its own, it listens on every network interface by default, so other devices on your network can open it.")
                .And.Contain("For monitoring around the clock, use the web UI on its own, CampertronConsole --monitor or the container.")
                .And.Contain("It monitors unattended, or runs the web UI with --web on port 8790.")
                .And.Contain("or CampertronConsole in a terminal for the interactive console, or with --web for the web UI."));
            Assert.That(Found(Seen), Is.Empty);
            // the card names the product's own place and buttons
            Assert.That(Read("CampertronGUI", "Views", "MainWindow.axaml") + string.Concat(Directory.EnumerateFiles(DocumentationTests.Repo("CampertronGUI", "Views"), "*.axaml").Select(File.ReadAllText)), Does.Contain("Web interface"));
            // (the page §HT made, which named 0.7.0 and no other; since §IL the page names 0.7.1 in those places: V071WebsiteTests)
            string Made = WebsiteTests.PageOfV070();
            Assert.That(Regex.Matches(Made, @"0\.\d+\.\d+(?!\.)").Select(M => M.Value).Where(V => V != "0.0.1").Distinct(), Is.EqualTo(new[] { "0.7.0" }), "the published release and no other");
            Assert.That(Regex.Matches(Made, Regex.Escape(Release)).Count, Is.EqualTo(4), "its four places lead to its own page");
        }

        // ---- the record ----

        [Test]
        public void RecordHT_FollowsHS_NamesItsApproval_AndHasNoPlaceholderOrPrivateValue()
        {
            string File_ = Read("docs", "ai-context", "history", "validation", "hq_v0.7.0.md");
            Assert.That(Regex.Matches(File_, @"(?m)^### ([A-Z]{2})\. ").Select(M => M.Groups[1].Value).Take(4), Is.EqualTo(new[] { "HQ", "HR", "HS", "HT" }));
            Assert.That(Written().Split('\n').Max(L => L.Length), Is.LessThanOrEqualTo(1_000));
            Assert.That(Record(), Does.Not.Match("@[A-Z0-9]+@").And.Not.Contain("/home/").And.Not.Match(@"\b\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}\b").And.Not.Match(@"[\w.+-]+@[\w-]+\.[a-z]{2,}"), "no placeholder, home folder, address or e-mail address");
            Assert.That(Paragraph("**The approval** [V]"), Does.Contain("\"Shaun authorizes this focused website update and its normal deployment by choosing to execute this prompt.\"")
                .And.Contain("\"This authorization includes the existing GitHub Pages deployment triggered by the approved website changes.\"").And.Contain("Not authorized by it: a manual dispatch or a rerun, a tag, a release, a recovery, a published artifact's change,"));
            Assert.That(Paragraph("**The starting state** [V]"), Does.Contain("release 483757107, Latest, immutable").And.Contain("on `d3a5d872d368756e251253c6e960bdc53133fffb`").And.Contain("`sha256:83a52c568ad840819a3ac30d4a1f6e89dd0d30b3a32af76481f7fa8299274949`")
                .And.Contain("(`06ed0fa7a54985d01b54ce2f51c1926325cc41b6`)"));
            string[] Controls = Regex.Matches(Record(), @"(?m)^\| (SW\d{2}) \| [^|\n]+ \| \d+ failed[^|\n]* \|$").Select(M => M.Groups[1].Value).ToArray();
            Assert.That(Controls, Is.EqualTo(Enumerable.Range(1, Controls.Length).Select(I => $"SW{I:00}")).And.Length.GreaterThanOrEqualTo(12), "each control seen");
            Assert.That(Context("history/README.md"), Does.Contain("\n| §HT, with the text moved from `../current-state.md` and `../README.md` (the router) on ").And.Contain($"the negative controls SW01 to SW{Controls.Length:00} | `validation/hq_v0.7.0.md` |"));
        }

        [Test]
        public void PR269sCompletion_IsRecorded_AndTheReadmesCloseoutChangedNoPublishedArtifact()
        {
            Assert.That(Paragraph("**A. PR #269's completion** [V]"), Does.Contain("48 files, 452 lines added and 183 removed, its commits `947646b` (the README), `06fa2a7` (the records) and the head `1b15603bfa8301994091d6e1ca9c05c76489fa25` (the tests)")
                .And.Contain("CI #619 (49679687105, `pull_request`, attempt 1,").And.Contain("as `614ea6d1afc50f43d78cfc9f35dde42adeb69e58` (parents `8eff86b` and `1b15603`), a merge commit whose tree is the head's exactly (`e0a988af764a861c070adfa4bb2be9e76e1af734`)")
                .And.Contain("CI #620 (49681352237, `push`, on `614ea6d`, attempt 1,").And.Contain("`CampertronUnitTests` 6,331 passed and 44 skipped of 6,375").And.Contain("the branch held no commit `master` lacked and was deleted locally and remotely")
                .And.Contain("`master`, the one worktree and the stash were kept").And.Contain("the README's closeout changed no published artifact. G10's README part is complete."));
            Assert.That(PublicationTests.RecordHS(), Does.Contain("To the next record (§HT): this pull request's checks, merge, post-merge CI and cleanup."), "what §HS owed");
        }

        [Test]
        public void TheAuditTheCorrectionsTheLinksAndTheBrowser_AreRecorded_AsThePageHasThem()
        {
            // (the page §HT made, rebuilt from the present one since §IL, which changed its version and seven sentences)
            string Corrections = Paragraph("**C. The corrections** [V]"), Html = WebsiteTests.PageOfV070();
            byte[] Bytes = System.Text.Encoding.UTF8.GetBytes(Html);
            Assert.That(Corrections, Does.Contain("`site/index.html` is " + Bytes.Length.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " bytes, SHA-256 `" + Convert.ToHexStringLower(SHA256.HashData(Bytes)) + "`, blob `"
                + Convert.ToHexStringLower(SHA1.HashData(System.Text.Encoding.ASCII.GetBytes("blob " + Bytes.Length + "\0").Concat(Bytes).ToArray())) + "`."), "the page's identity");
            Assert.That(Corrections, Does.Contain("`" + Release + "`").And.Contain("never `/releases/latest`"));
            // each sentence the record quotes is the page's, as far as it quotes it
            string Seen = WebsiteTests.Visible(Html);
            List<string> Quoted = Regex.Matches(Corrections, "\"([^\"\n]{40,})\"").SelectMany(M => M.Groups[1].Value.Split('…')).Select(Q => Q.Trim(' ', ';', ',')).Where(Q => Q.Length > 0).ToList();
            Assert.That(Quoted, Has.Count.GreaterThanOrEqualTo(8));
            Assert.That(Quoted.Where(Q => !Seen.Contains(Q, StringComparison.Ordinal)), Is.Empty);
            Assert.That(WebsiteTests.SentencesOfV070sUpdate, Has.Length.EqualTo(6), "the record's five places, the network's two sentences apart");
            Assert.That(Paragraph("**B. The site's audit** [V]"), Does.Contain("the current release, `0.6.1`, in the four places D170 allows (lines 55, 57, 218 and 221);").And.Contain("(lines 89 and 94), the firewall note's sentence on the program the web UI runs in (192), the web UI's setup code and listening (206 and 207) and what monitors only while it is open (237)."));
            string[] Former = WebsiteTests.PageOfV061().Split('\n');
            Assert.That(Enumerable.Range(1, Former.Length).Where(N => Former[N - 1].Contains("0.6.1", StringComparison.Ordinal)), Is.EqualTo(new[] { 55, 57, 218, 221 }));
            string[] Now = Html.Split('\n');
            Assert.That(Enumerable.Range(1, Former.Length).Where(N => !Now.Contains(Former[N - 1])), Is.EqualTo(new[] { 55, 57, 89, 94, 192, 206, 207, 218, 221, 237 }), "the lines the update changed");
            List<string> External = Regex.Matches(Html + Read("site", "404.html"), @"href=""(https://[^""]+)""").Select(M => M.Groups[1].Value).Distinct().ToList();
            Assert.That((External.Count, External.Count(U => U.Contains('#', StringComparison.Ordinal)), Regex.Matches(Html, @"href=""(#[^""]+)""").Select(M => M.Groups[1].Value).Distinct().Count()), Is.EqualTo((26, 7, 9)));
            Assert.That(Paragraph("**D. The links** [V]"), Does.Contain("the page's 26 addresses outside it").And.Contain("the seven anchors exist on GitHub's pages, and the nine links inside the page lead to its sections."));
            Assert.That(Paragraph("**E. The screenshots** [V]"), Does.StartWith("**E. The screenshots** [V]: none changed and none added."));
            Assert.That(Regex.Matches(Html, @"src=""img/(ss\d+)\.png""").Select(M => M.Groups[1].Value).Order(StringComparer.Ordinal), Is.EqualTo(new[] { "ss14", "ss17", "ss18", "ss19", "ss21" }));
            Assert.That(Paragraph("**F. The site in a browser** [V]"), Does.Contain("At 320, 390, 768, 1024, 1280 and 1920 pixels in light and dark: no horizontal scrolling").And.Contain("at least 7:1 (the lowest 7.50 in light and 9.68 in dark)")
                .And.Contain("then 37 stops in the document's order").And.Contain("axe-core 4.14.1").And.Contain("no violation and nothing incomplete").And.Contain("0 packets beyond loopback, 0 DNS packets"));
            Assert.That(Paragraph("**Limitations:**"), Does.Contain("with no screen reader and no other browser; no person has looked at the updated page yet"));
        }

        // ---- the current documents ----

        [Test]
        public void TheCurrentState_NamesTheSitesUpdate_ItsDeploymentOwed_AndAuthorizesNothingElse()
        {
            // (as the current state said it from §HT until §HU, which moved each line it rewrote; V071PlanTests reads it since)
            string Now = Current(), Position = PublicationTests.MovedHU("Roadmap position: `v0.7.0`'s gates") + "\n" + PublicationTests.MovedHU("Roadmap position: authorized now, not authorized and what is next");
            Assert.That(PublicationTests.MovedHU("The top: Last verified") + PublicationTests.MovedHU("Repository: `master`"), Does.Contain("Last verified: 2026-12-16 UTC (after the site's update for the published `v0.7.0`, §HT;").And.Contain("and the site's update (§HT): documents, tests and the site only."));
            Assert.That(PublicationTests.ChangesSinceV070UntilIJ(), Does.Contain("- **The site's update for `v0.7.0` (G10's site part; no product code):** PR #270; §HT.\n"));
            Assert.That(PublicationTests.MovedHU("§Changes on `master` since `v0.7.0`: the merges, README and site"), Does.Contain("PR #269's merge and its post-merge CI #620 are recorded in §HT; PR #270's merge, with its Pages deployment, is owed to the next record.")
                .And.Contain("Since §HT `site/` names `v0.7.0` too, in its four places, and says that the desktop app can run the web UI, on this computer only unless its user chooses otherwise, beside the web UI on its own."));
            Assert.That(Position.Split('\n').Single(L => L.StartsWith("- Authorized now", StringComparison.Ordinal)), Is.EqualTo(
                "- Authorized now (the maintainer's approval, by the instruction of 2026-12-16 UTC, after Microsoft 365 Copilot's review of the README's closeout): the site's update for the published `v0.7.0` with its records (G10's site part, §HT), its pull request and its merge, whose push deploys the site through `pages.yml`, and that deployment's check; then stop for Microsoft 365 Copilot's review."));
            Assert.That(Position, Does.Contain("Of G10 the README's part is done (§HS); the site's is in PR #270 (§HT), its deployment's record owed.").And.Contain("a manual Pages run, another deployment or a deployment's recovery, a DNS, Cloudflare or Pages setting,")
                .And.Contain("`v0.7.1`'s audit and an announcement. Former lines: §HT."));
            Assert.That(Regex.Matches(Position, V061ReadinessTests.GrantsOrClaims, Loose).Select(M => M.Value), Is.Empty, "the roadmap grants no gated step");
            foreach ((string Name, string Text) in new[] { ("the current state", Now), ("§HT", Written()), ("the gates", Context("v0.7.0-candidate-testing.md")), ("the plan", Context("v0.7.0-plan.md")), ("the readiness", Context("v0.7.0-readiness.md")),
                ("the release procedure", Context("release-process.md")) })
            {
                Assert.That(V070PublicationTests.Claims(Text), Is.Empty, Name + " calls `v0.7.1` implemented or a later version begun");
            }
            Assert.That(Regex.IsMatch(Now, @"\bPages (run )?#\d"), Is.False, "the current state names no Pages run");
            Match Baseline = Regex.Match(PublicationTests.MovedHU("Repository: the validation baseline"), @"- The \.NET validation baseline since §HT: ([\d,]+) tests \(([\d,]+) unit, ([\d,]+) GUI, ([\d,]+) web;");
            Assert.That(Baseline.Success, Is.True);
            Assert.That(Context("test-coverage.md"), Does.Contain("counted the same way: " + Baseline.Groups[2].Value + ", " + Baseline.Groups[3].Value + " and " + Baseline.Groups[4].Value + " cases in 243, 52 and 69 classes; 9 new test methods (16 cases)"), "test-coverage's account of §HT");
            Assert.That(Baseline.Groups[1].Value, Is.EqualTo("8,358"));
        }

        [Test]
        public void G10sSitePart_IsApprovedAndMade_InTheGatesThePlanTheReadinessAndTheProcedures()
        {
            Assert.That(Context("v0.7.0-candidate-testing.md"), Does.Contain("**the site's part done**: PR #270, approved by the maintainer's instruction of 2026-12-16 (record §HT), deployed by its merge and checked live (record §HU) |\n")
                .And.Contain("and its site part by PR #270 (§HT), each with its own approval; the site is deployed and checked live (§HU), so every gate is closed."));
            Assert.That(Context("v0.7.0-plan.md"), Does.Contain("- **The site** (§HT, PR #270): its update (G10's site part), with its own approval: `v0.7.0` is its current release, and it says that the desktop app can run the web UI, beside the web UI on its own. Its merge deployed it, and the live site was checked against the merged `site/`, file by file (§HU). No product change.\n")
                .And.Contain("- **Closed:** nothing of G1 to G10 is left (§HU, 2026-12-16).").And.Not.Contain("- **Not begun:**"));
            Assert.That(Part(Context("v0.7.0-readiness.md"), "The publication"), Does.Contain("- **And the site** (§HT, 2026-12-16): its update is PR #270, with its own approval (G10's site part); its merge deployed it, and the live site was checked (§HU).")
                .And.Contain("- **Not authorized:** a change of the tag, the release, its notes, its assets or its image; an announcement."));
            Assert.That(Context("release-process.md"), Does.Contain("\n     For `v0.7.0` it is PR #270's, after the README's edits, with its own approval (G10, §HT): the version in the same places and the sentences on the web UI the desktop app runs; no screenshot; deployed by its merge and checked live (§HU).\n"));
            Assert.That(Context("maintainer-procedures.md"), Does.Contain("for `v0.7.0` PR #270's, its version and the sentences on the web UI the desktop app runs, no screenshot (§HT)"), "(since §IL v0.7.1's follows)");
            Assert.That(Paragraph("**Owed** [V]"), Does.Contain("with its one Pages deployment (`pages.yml`, started by the merge, never by a dispatch)").And.Contain("to the next record (§HU), with the next work and not in a pull request of their own.")
                .And.Contain("TD-79, TD-91, TD-92 and open question #68 stay open."));
            Assert.That(Paragraph("**Unchanged and not done** [V]"), Does.Contain("Before this pull request's merge nothing of the site's deployment ran.").And.Contain("Nothing was dispatched or rerun, and nothing was announced."));
            // what is left beside it is as the files show
            Assert.That(Read("docs", "docker.md"), Does.Contain("replace `<version>` with a published version, such as `0.6.1`."));
        }

        [Test]
        public void TheLabelsAndTheRoutes_NameRecordHT_AndTheCoreKeepsItsHeadroom()
        {
            Assert.That(Context("README.md"), Does.Contain("decisions D211, technical debt TD-101, open questions #69, validation records §IM, §IN and so on"));
            Assert.That(Context("history/README.md"), Does.Contain("§BA to §IL in `validation/`").And.Contain("A new record takes the next free label: §IM, §IN and so on; D211; R9; TD-101; #69; ER-56; business rule §56."));
            Assert.That(Context("task-routing.md").Split('\n').Single(L => L.StartsWith("| Landing page work", StringComparison.Ordinal)), Does.Contain("§HD (the site after `v0.6.1`), §HT (after `v0.7.0`)"), "(since §IL §IL follows)");
            Assert.That(Context("maintainer-procedures.md"), Does.Contain("with the next free label, §IM or later"));
            int Core = Read("CLAUDE.md").Length + Context("README.md").Length + Current().Length;
            Assert.That(Core, Is.LessThanOrEqualTo(126_000), "the tests' cap");
            Match Sizes = Regex.Match(Written(), @"has ([\d,]+) characters, ([\d,]+) before: ([\d,]+) below the tests' cap of 126,000 and ([\d,]+) below the policy's limit of 140,000\.");
            Assert.That(Sizes.Success, Is.True);
            int[] Numbers = Sizes.Groups.Cast<Group>().Skip(1).Select(G => int.Parse(G.Value.Replace(",", ""))).ToArray();
            Assert.That(new[] { Numbers[0] + Numbers[2], Numbers[0] + Numbers[3] }, Is.EqualTo(new[] { 126_000, 140_000 }), "the record's numbers agree");
            Assert.That(PublicationTests.VerifiedMovedBlocks(Record()), Is.EqualTo(7), "§HT holds six blocks of the current state and one of the router");
            Assert.That(PublicationTests.MovedHT("The router's maintenance: the next labels"), Does.Contain("validation records §HT, §HU and so on (in `history/validation/hq_v0.7.0.md`,"));
        }
    }
}
