using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Beam;
using CampertronLibrary.function.Transfer.Beam.Network;

namespace CampertronUnitTests.function.Base
{
    // The user documentation of v0.4.0 (phase 25, D164): README.md, the guides in docs/, the examples' pages, the README's
    // screenshots, the release notes' draft and the candidate-testing plan, read as files of the repository.
    // What is checked is what a reader would be misled by, not how a sentence is formatted: a feature the README no longer
    // names, a claim the product does not keep (New search copying the example, a stay at one campsite where moving is needed,
    // Beam finding receivers, a sender applying, a reverse proxy carrying Beam, a port published or a firewall changed by
    // itself, linux-arm on native hardware), a number that differs from the product's constant, an example that no longer
    // loads, a link or an image that leads nowhere, a screenshot with metadata or a wide empty border, and a published
    // release's notes changed. A claim is looked for sentence by sentence, and a sentence that denies it ("never", "no",
    // "doesn't") is not the claim. Read-only on the repository; nothing is run, fetched or written outside a temporary folder.
    // Since D168 (record §FL) also: Beam's evidence between a Linux and a Windows computer and its limits, the receiving
    // computer's firewall without a firewall turned off or a rule left behind, the connection troubleshooting, no private
    // address, pairing code or internal name, no guidance for upgrading from or going back to an earlier version (the
    // pre-1.0 documentation rule), and the historical records kept as they were.
    public class DocumentationTests
    {
        internal const string LinuxArmSentence = "The Linux ARM build is exercised under pinned QEMU user-mode emulation during release validation. "
            + "This is compatibility evidence, not native-hardware testing.";
        private static readonly DateTime Now = new DateTime(2026, 12, 3, 12, 0, 0, DateTimeKind.Local);

        // ---- the files ----

        internal static string RepositoryRoot()
        {
            for (DirectoryInfo? At = new DirectoryInfo(TestContext.CurrentContext.TestDirectory); At != null; At = At.Parent)
            {
                if (File.Exists(Path.Join(At.FullName, "Campertron.sln")) && Directory.Exists(Path.Join(At.FullName, "docs")))
                {
                    return At.FullName;
                }
            }
            Assert.Fail("the repository (Campertron.sln and docs/) was not found above the test folder");
            return string.Empty;
        }

        internal static string Repo(params string[] Parts) => Path.Join(new[] { RepositoryRoot() }.Concat(Parts).ToArray());
        internal static string Read(params string[] Parts) => File.ReadAllText(Repo(Parts)).Replace("\r\n", "\n");
        // the router with the routing table, which is a file of its own since 2026-12-15 (history/README.md §Routing table move)
        internal static string Router() => Read("docs", "ai-context", "README.md") + "\n" + Read("docs", "ai-context", "task-routing.md");
        private static string Relative(string FullPath) => Path.GetRelativePath(RepositoryRoot(), FullPath).Replace('\\', '/');

        // README.md, the guides directly in docs/ and every README of examples/: what a user reads
        private static List<string> UserDocuments()
        {
            var Found = new List<string> { Repo("README.md") };
            Found.AddRange(Directory.GetFiles(Repo("docs"), "*.md", SearchOption.TopDirectoryOnly).OrderBy(F => F, StringComparer.Ordinal));
            Found.AddRange(Directory.GetFiles(Repo("examples"), "README.md", SearchOption.AllDirectories).OrderBy(F => F, StringComparer.Ordinal));
            return Found;
        }

        private static string Guide(string Name) => Read("docs", Name);

        // the proposed fragment of the release notes: the text between the draft's two marker lines
        internal static string NotesFragment()
        {
            string Draft = Read("docs", "ai-context", "v0.4.0-release-notes-draft.md");
            Match Found = Regex.Match(Draft, "<!-- fragment:start -->\n(.*)\n<!-- fragment:end -->", RegexOptions.Singleline);
            Assert.That(Found.Success, Is.True, "the draft holds its fragment between the two marker lines");
            return Found.Groups[1].Value;
        }

        // ---- claims, sentence by sentence ----

        private static readonly Regex Denial = new Regex(
            @"\b(no|not|never|none|nothing|neither|nor|without|unless|cannot|isn't|aren't|doesn't|don't|can't|won't|wasn't|weren't|no longer|used to|instead of)\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        internal static IEnumerable<string> Sentences(string Text) =>
            Regex.Split(Text.Replace('’', '\''), @"(?<=[.!?])\s+|\n+").Select(S => S.Trim()).Where(S => S.Length > 0);

        // the sentences that make a claim: they match its pattern and deny nothing
        internal static List<string> Claims(string Text, string Pattern) =>
            Sentences(Text).Where(S => Regex.IsMatch(S, Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant) && !Denial.IsMatch(S)).ToList();

        // claims the product does not keep, each with the pattern of a sentence that would make it
        internal static readonly (string Claim, string Pattern)[] FalseClaims =
        {
            ("New search copies the example", @"\bNew search\b.*\bcop(y|ies|ied)\b.*\bexample\b|\bNew search\b.*\bstarts? (from|with) the (Zion )?example\b"),
            ("Beam finds receivers", @"\bBeam\b.*\b(discovers?|discovery|finds? (the )?(receivers?|other computers?|other Campertrons?)|looks for|scans for|announces?)\b|\bBeam discovery\b"),
            ("a sender applies", @"\bsender\b.*\b(appl(y|ies|ied)|confirms?)\b|\bremote apply\b"),
            ("a reverse proxy carries Beam", @"\breverse proxy\b.*\b(forwards?|carr(y|ies)|exposes?|serves?|passes)\b.*\bBeam\b|\bBeam\b.*\b(through|behind|over) (the|a|your) reverse proxy\b"),
            ("a firewall or router is set up by Campertron", @"\b(opens?|configures?|changes?|sets up|adds?)\b[^.]{0,40}\b(firewall|router)\b.*\b(automatically|by itself|for you)\b|\bautomatic(ally)? (firewall|LAN|router)\b"),
            ("Beam's port is published by itself", @"\bBeam\b.*\bport\b.*\b(published|exposed|opened)\b.*\b(automatically|by itself|by default)\b|\b(automatically|by default)\b.*\bpublish(es|ed)?\b.*\bBeam\b"),
            ("a relay or cloud service carries Beam", @"\b(cloud relay|relay server|through the cloud|cloud service)\b.*\bBeam\b|\bBeam\b.*\b(cloud relay|relay server|through the cloud)\b"),
            ("linux-arm on native hardware", @"(\blinux-arm\b(?!64)|\b32-bit ARM\b|\bLinux ARM build\b).*\b((started|run|runs|tested|exercised) natively|on (real|native)( [\w-]+){0,2} hardware|native-hardware test(ed|ing))\b"),
            ("data that was not checked is no availability", @"\b(not checked|didn't answer|unchecked)\b.*\b(no availability|is full|fully booked|nothing (is )?open)\b"),
            ("an Unraid Community Applications template", @"\bCommunity Applications\b"),
            ("Campertron serves HTTPS itself", @"\b(built-in HTTPS|HTTPS server of its own|serves HTTPS itself|supports HTTPS directly)\b"),
            ("the desktop app says whether the variables are set", @"\bdesktop app\b.*\b(shows?|says?|tells?)\b.*\bwhether\b.*\bCAMPERTRON_"),
            ("a stay at the same campsite where moving is allowed", @"\bsame campsite\b"),
            ("Beam tested on macOS", @"\bBeam\b[^.]*\b(tested|used|works|worked|passed)\b[^.]*\bmacOS\b|\bmacOS\b[^.]*\bBeam\b[^.]*\b(tested|used|works|worked|passed)\b"),
            ("Beam tested with a container", @"\bBeam\b[^.]*\b(tested|used|works|worked|passed)\b[^.]*\bcontainer\b|\bcontainer\b[^.]*\bBeam\b[^.]*\b(tested|works|worked|passed)\b"),
            ("Beam on one computer only", @"\bBeam\b[^.]*\b(tested|used)\b[^.]*\bon one computer\b|\bBeam (on|over) a real network\b"),
            ("a firewall to be turned off", @"\b(disable|turn (it |the firewall |a firewall )?off|switch (it )?off|stop|deactivate)\b[^.]*\bfirewall\b|\bfirewall\b[^.]*\b(disabled|turned off|switched off)\b|\bufw disable\b|\bstate off\b"),
        };

        [Test]
        public void TheUserDocuments_MakeNoClaimTheProductDoesNotKeep()
        {
            var Found = new List<string>();
            var Texts = UserDocuments().Select(D => (Name: Relative(D), Text: File.ReadAllText(D))).ToList();
            Texts.Add(("the release notes' draft", NotesFragment()));
            // (since §HF Campertron is listed: the Docker guide's Unraid section and the troubleshooting page's line name Community
            // Applications, those two sentences only, and every other user document still names none)
            var Listed = new Dictionary<string, string>
            {
                ["docs/docker.md"] = "Campertron is in Unraid's Community Applications ([its listing](https://ca.unraid.net/apps/campertron-0z9097h0yswtsh))",
                ["docs/troubleshooting.md"] = "install Campertron from Community Applications ([Docker guide](docker.md#unraid))",
            };
            foreach ((string Name, string Text) in Texts)
            {
                foreach ((string Claim, string Pattern) in FalseClaims)
                {
                    List<string> Seen = Claims(Text, Pattern);
                    if (Claim == "an Unraid Community Applications template" && Listed.TryGetValue(Name, out string? Allowed))
                    {
                        Assert.That(Seen.Count(S => S.Contains(Allowed, StringComparison.Ordinal)), Is.EqualTo(1), Name);
                        Seen = Seen.Where(S => !S.Contains(Allowed, StringComparison.Ordinal)).ToList();
                    }
                    Found.AddRange(Seen.Select(S => Name + ": " + Claim + ": " + S));
                }
            }
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
        }

        // the denial rule itself: a plain claim is found, the same claim denied is not
        [Test]
        public void AClaim_IsFoundWhenItIsMade_AndNotWhenItIsDenied()
        {
            string Pattern = FalseClaims.Single(C => C.Claim == "Beam finds receivers").Pattern;
            Assert.That(Claims("Beam discovers receivers on your network.", Pattern), Has.Count.EqualTo(1));
            Assert.That(Claims("Beam never discovers receivers on your network.", Pattern), Is.Empty);
            Assert.That(Claims("It doesn’t look for other computers. Beam is on.", Pattern), Is.Empty);
        }

        // ---- the README: a front door ----

        [Test]
        public void TheReadme_NamesEveryInterfaceAndFeatureArea_AndLinksEachGuide()
        {
            string Readme = Read("README.md");
            foreach (string Word in new[] { "Campgrounds", "Searches", "Results", "Monitoring", "Guided setup", "Export", "Import", "Beam", "--interactive", "--classic", "--monitor", "--web",
                "desktop app", "web UI", "Docker", "ntfy", "Stay at one campsite without moving" })
            {
                Assert.That(Readme, Does.Contain(Word), "README.md names " + Word);
            }
            //the table of interfaces gives each one's start in its own row (since D166 the start without arguments in a terminal,
            //the unattended Monitoring's --monitor and the classic console's --classic among them), not just the word somewhere;
            //since §GR an HTML table (ReadmeInterfacesTableTests)
            foreach (string Row in new[] { "<tr><td><strong>Desktop app</strong></td><td><code>CampertronGUI</code></td>",
                "<tr><td><strong>Web UI</strong></td><td><code>CampertronConsole --web</code></td>",
                "<tr><td><strong>Interactive console</strong></td><td><code>CampertronConsole</code> in a terminal</td>",
                "<tr><td><strong>Unattended Monitoring</strong></td><td><code>CampertronConsole --monitor</code></td>",
                "<tr><td><strong>Classic console</strong></td><td><code>CampertronConsole --classic</code></td>" })
            {
                Assert.That(Readme, Does.Contain(Row), "README.md's table of interfaces has the row " + Row);
            }
            foreach (string GuideFile in Directory.GetFiles(Repo("docs"), "*.md", SearchOption.TopDirectoryOnly))
            {
                string Guide_ = Path.GetFileName(GuideFile);
                Assert.That(Readme, Does.Contain("(docs/" + Guide_), "README.md links docs/" + Guide_);
            }
        }

        // the README of v0.3.0 was 38,180 bytes and 476 lines; phase 25 made it a front door of about half that
        [Test]
        public void TheReadme_StaysAConciseFrontDoor()
        {
            string Readme = Read("README.md");
            Assert.That(System.Text.Encoding.UTF8.GetByteCount(Readme), Is.LessThanOrEqualTo(24_000), "README.md's bytes: the details belong in docs/");
            Assert.That(Readme.Split('\n').Length, Is.LessThanOrEqualTo(280), "README.md's lines");
            Assert.That(Regex.Matches(Readme, "^```yaml$", RegexOptions.Multiline), Is.Empty, "the settings examples are in docs/notifications.md");
        }

        // ---- searches: New search and consecutive stays, in the product's own words ----

        [Test]
        public void TheGuides_SayThatNewSearchStartsBlank_AndWhereTheExampleComesFrom()
        {
            foreach (string Text in new[] { Read("README.md"), Guide("searches.md"), NotesFragment() })
            {
                Assert.That(Regex.IsMatch(Text, @"New search[^\n]{0,200}\bblank\b|\bblank\b[^\n]{0,200}New search", RegexOptions.IgnoreCase), Is.True,
                    "New search and blank in one passage");
            }
            //since D166 the start without arguments in a terminal is the interactive console: the example comes from the classic one
            Assert.That(Guide("searches.md"), Does.Contain("ZionConfig.yaml").And.Contain("classic console (`CampertronConsole --classic`)"));
            //D166: the unattended Monitoring has its own documented start, in the console guide and in each container recipe
            Assert.That(Guide("console.md"), Does.Contain("## Unattended Monitoring").And.Contain("| `CampertronConsole --monitor` |"));
            Assert.That(Guide("docker.md"), Does.Contain("campertronconsole:<version> --monitor").And.Contain("command: [\"--monitor\"]"));
            Assert.That(Read("examples", "notifications", "docker", "compose.yaml"), Does.Contain("command: [\"--monitor\"]"));
            Assert.That(Yaml.BlankSearchConfig().AutoRun, Is.False);
            Assert.That(Yaml.BlankSearchConfig().CampgroundID, Is.Null);
        }

        [Test]
        public void TheGuides_SayAStayAcrossCampsitesInTheProductsWords()
        {
            foreach (string Text in new[] { Read("README.md"), Guide("searches.md"), NotesFragment() })
            {
                Assert.That(Text, Does.Contain(StayWording.MayChange.TrimEnd('.')), "the sentence a stay across campsites carries");
                Assert.That(Text, Does.Contain(StayWording.OneCampsite), "the option's name");
            }
            Assert.That(Guide("searches.md"), Does.Contain("`stayAtOneCampsite`").And.Contain("`consecutiveDays`"));
        }

        // the compatibility behavior the documents describe is the one the product has: a file without the key searches across
        // campsites, and the option keeps the earlier search. Since D168 (the pre-1.0 documentation rule) there is no upgrade
        // guide: the notes keep only the one file-format warning, that 0.3.0 can't read the new key
        [Test]
        public void TheCompatibilityBehavior_IsTheProducts_AndOnlyTheFileFormatWarningIsKept()
        {
            string SouthRim = Read("examples", "0.1", "SouthRimConfig.yaml");
            Assert.That(SouthRim, Does.Not.Contain("stayAtOneCampsite"), "the example of a file without the key");
            CampertronConfig Loaded = Yaml.LoadSettingsText<CampertronConfig>(SouthRim);
            Assert.That((Loaded.ConsecutiveDays > 1, Loaded.StayAtOneCampsite), Is.EqualTo((true, false)), "a file without the key searches across campsites");
            Assert.That(Guide("searches.md"), Does.Contain("**A search file without `stayAtOneCampsite`** is read as not checked"), "the guide says what the missing key means");
            Assert.That(File.Exists(Repo("docs", "upgrading.md")), Is.False, "no upgrade guide before 1.0 (D168)");
            foreach (string Text in new[] { Guide("searches.md"), NotesFragment() })
            {
                Assert.That(Text, Does.Contain("`stayAtOneCampsite: true`"), "how to keep a search at one campsite");
                Assert.That(Claims(Text, @"\b(existing|your) search(es| files?)?\b[^.]*\b(keeps?|still|continues?|remains?)\b[^.]*\b(one campsite|as before|unchanged)\b"), Is.Empty,
                    "no claim that existing consecutive searches stay at one campsite");
            }
            string Notes = NotesFragment();
            Assert.That(Notes, Does.Contain("A search of two or more consecutive nights now also finds stays that require changing campsites"), "the change of existing searches");
            Assert.That(Notes, Does.Contain("nothing rewrites them"), "no migration is claimed");
            Assert.That(Regex.Matches(Notes, @"(can't|cannot) be read by 0\.3\.0").Count, Is.EqualTo(1), "the one file-format warning: 0.3.0 refuses the new key");
        }

        // ---- the pre-1.0 documentation rule (D168): the current product, no migration audience ----

        private static readonly (string What, string Pattern)[] MigrationGuidance =
        {
            ("an upgrade guide or step", @"\bupgrad(e|es|ed|ing)\b"),
            ("a way back", @"\bgoing back to\b|\bgo back to (version )?\d|\broll ?back\b|\bdowngrad\w*"),
            ("an earlier version's behavior beside the current one", @"\b(of|in|as in|than in) earlier versions\b|\bearlier versions? (ignore|ignored|did|had|used|started)\b|\bimages before \d|\bsince (version )?0\.\d"),
            ("a heading for upgrading or going back", @"^#+ [^\n]*(Upgrad|Going back|Roll ?back|Downgrad)"),
        };

        [Test]
        public void TheCurrentDocuments_GiveNoUpgradeOrRollbackGuidance_ForAnAudienceBefore1_0()
        {
            var Texts = UserDocuments().Select(D => (Name: Relative(D), Text: File.ReadAllText(D).Replace("\r\n", "\n"))).ToList();
            Texts.Add(("the curated notes' fragment", Read(".github", "release-notes", "v0.4.0.md")));
            //(since D179, §FX, v0.5.0's fragment too, published since §FY)
            Texts.Add(("v0.5.0's curated notes' fragment", Read(".github", "release-notes", "v0.5.0.md")));
            //(since D186, §GF, v0.6.0's fragment too, before its publication)
            Texts.Add(("v0.6.0's curated notes' fragment", Read(".github", "release-notes", "v0.6.0.md")));
            // (since D201, §HO, v0.7.0's fragment too, before its publication)
            Texts.Add(("v0.7.0's curated notes' fragment", Read(".github", "release-notes", "v0.7.0.md")));
            var Found = new List<string>();
            foreach ((string Name, string Text) in Texts)
            {
                foreach ((string What, string Pattern) in MigrationGuidance)
                {
                    Found.AddRange(Regex.Matches(Text, Pattern, RegexOptions.IgnoreCase | RegexOptions.Multiline).Select(M => Name + ": " + What + ": " + M.Value));
                }
            }
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
            // what the rule keeps: the current release named (since its README's edits, record §IK, the published 0.7.1; from §HS to
            // §IK 0.7.0, from §HC to §HS 0.6.1, from §GH to §HC 0.6.0, before them 0.5.0, §FY, and 0.4.0, §FM), and a warning that prevents a real harm
            Assert.That(Read("README.md"), Does.Contain("**Current release:** [Campertron 0.7.1](https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.7.1)"));
            Assert.That(Guide("security.md"), Does.Contain("Backups made by versions before 0.3.0"), "the backup that can still hold a password");
            // the patterns see what they must
            foreach (string Sentence in new[] { "## Upgrading from 0.3.0", "Upgrade to the new version.", "Going back to 0.3.0 needs this.", "This is the console of earlier versions.",
                "Images before 0.4.0 ignore it.", "It does too, as in earlier versions." })
            {
                Assert.That(MigrationGuidance.Any(G => Regex.IsMatch(Sentence, G.Pattern, RegexOptions.IgnoreCase | RegexOptions.Multiline)), Is.True, "seen: " + Sentence);
            }
        }

        // ---- Beam and the transfer: the numbers are the product's ----

        [Test]
        public void TheTransferGuide_GivesTheProductsNumbers()
        {
            string Transfer = Guide("transfer.md");
            Assert.That(Transfer, Does.Contain(BeamNetwork.RecommendedPort.ToString() + " is recommended"));
            Assert.That(Transfer, Does.Contain("from " + BeamNetwork.LowestPort + " to " + BeamNetwork.HighestPort));
            Assert.That(Transfer, Does.Contain(TransferFormat.MaxPackageBytes.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " bytes"));
            foreach (string Words in new[] { "This computer only", "Local network", "pairing code", "10 minutes", "5 failed", "15 minutes", "Campertron settings.json",
                "Campertron.transfer.backup", "Manual recovery needed", "Web.yaml", "Camp.History", "is not encrypted", "preview" })
            {
                Assert.That(Transfer, Does.Contain(Words), "docs/transfer.md: " + Words);
            }
        }

        [Test]
        public void TheWebGuide_CoversSignInTheProxyTheUploadLimitAndBeamsOwnPort()
        {
            string Web = Guide("web-ui.md");
            foreach (string Heading in new[] { "## Start it", "## The password and sessions", "## Export, Import and Beam", "## Keep it safe on your network",
                "## HTTPS through a reverse proxy", "## Web.yaml", "## Health check", "## Stopping" })
            {
                Assert.That(Web.Split('\n'), Does.Contain(Heading), "docs/web-ui.md has " + Heading);
            }
            string Upload = (TransferFormat.MaxPackageBytes + 65_536).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            Assert.That(Upload, Is.EqualTo("1,114,112"));
            string Proxy = Regex.Match(Web, "## HTTPS through a reverse proxy\n(.*?)\n## ", RegexOptions.Singleline).Groups[1].Value;
            Assert.That(Proxy, Does.Contain(Upload), "the reverse proxy's section says the upload's size");
            Assert.That(Proxy, Does.Contain("doesn't carry Beam"));
            foreach (string Words in new[] { "setup code", "plain HTTP", "--listen", "trustedProxies", "allowedHosts", "Sign out", "port of its own", "8790", BeamNetwork.RecommendedPort.ToString() })
            {
                Assert.That(Web, Does.Contain(Words), "docs/web-ui.md: " + Words);
            }
        }

        [Test]
        public void TheDockerGuide_SaysThatABeamPortIsPublishedDeliberately()
        {
            string Docker = Guide("docker.md");
            string Beam = Regex.Match(Docker, "### Beam in a container\n(.*?)\n## ", RegexOptions.Singleline).Groups[1].Value;
            // since v0.6.1 (D188, record §GO): a container's receiver is reached through the published port, on the container's
            // port 8791; the guide's own tests are BeamContainerDocumentsTests'
            Assert.That(Beam, Does.Contain("Campertron publishes no port by itself").And.Contain("the container itself").And.Contain("--publish " + BeamNetwork.ContainerPort + ":" + BeamNetwork.ContainerPort));
            Assert.That(Docker, Does.Contain("1654").And.Contain("/config").And.Contain("/cache").And.Contain("linux/amd64").And.Contain("linux/arm64"));
            // (until §HF "Campertron is not yet listed in Unraid Community Applications"; since §HF it is)
            Assert.That(Docker, Does.Contain("Campertron is in Unraid's Community Applications ([its listing](https://ca.unraid.net/apps/campertron-0z9097h0yswtsh))").And.Not.Contain("not yet listed"));
        }

        // ---- linux-arm: the maintainer's sentence, word for word ----

        [Test]
        public void TheLinuxArmSentence_IsWordForWord_WhereverThePlatformsAreDescribed()
        {
            Assert.That(Read("README.md"), Does.Contain(LinuxArmSentence));
            Assert.That(Guide("platforms.md"), Does.Contain(LinuxArmSentence));
            Assert.That(NotesFragment(), Does.Contain(LinuxArmSentence));
            Assert.That(Read(".github", "release-policy", "release-policy.sh"), Does.Contain(LinuxArmSentence).And.Not.Contain("is not run in CI"));
        }

        // ---- what a user document may not say about the version ----

        [Test]
        public void TheUserDocuments_GiveNoBetaOrPrereleaseGuidance_AndNoStaleStatementOfAnEarlierVersion()
        {
            string[] Stale =
            {
                @"desktop app\W+(has no guided setup|doesn't monitor)", "web-only", "since version 0\\.3\\.0", "0\\.2\\.0 or newer", "new in 0\\.[23]\\.0",
                "It searches only when you ask; for notifications", "Campsites\\.yaml", "does not update by itself", "runs at startup",
            };
            var Found = new List<string>();
            foreach (string Document in UserDocuments())
            {
                string Text = File.ReadAllText(Document);
                Found.AddRange(Regex.Matches(Text, @"\bbeta\b|\bpre-?release\b|\bpreview\.\d", RegexOptions.IgnoreCase).Select(M => Relative(Document) + ": " + M.Value));
                Found.AddRange(Stale.SelectMany(S => Regex.Matches(Text, S, RegexOptions.IgnoreCase)).Select(M => Relative(Document) + ": " + M.Value));
            }
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
        }

        // nothing leads to a download, a tag, a page or an image of a version that is not published (since record §IK, the
        // README's edits for the published 0.7.1, it is; from §HS 0.7.0, from §HC 0.6.1, from §GH 0.6.0, before them 0.5.0, §FY, and 0.4.0, §FM;
        // any later version is not)
        private const string Unpublished = @"(?:0\.(?:7\.(?:[2-9]|[1-9]\d)|[89]|[1-9]\d)|[1-9]\d*\.\d+)";

        [Test]
        public void NoUserDocument_LinksAnUnpublishedVersionsAssets()
        {
            string Pattern = @"releases/(tag|download)/v" + Unpublished + @"|/(blob|tree)/v" + Unpublished + @"|campertronconsole:" + Unpublished + @"|Campertron(Console|GUI)-" + Unpublished
                + @"|(?<!\b(until|once|when|after|before|if)\b[^.\n]{0,60})\b" + Unpublished + @"\.\d+ is (now )?(available|published|released|out)\b";
            var Found = new List<string>();
            foreach (string Document in UserDocuments())
            {
                Found.AddRange(Regex.Matches(File.ReadAllText(Document), Pattern, RegexOptions.IgnoreCase).Select(M => Relative(Document) + ": " + M.Value));
            }
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
            // the pattern sees a later version's assets, and not the published one's
            Assert.That(Regex.IsMatch("campertronconsole:0.7.2", Pattern), Is.True);
            Assert.That(Regex.IsMatch("releases/tag/v0.7.10", Pattern), Is.True);
            Assert.That(Regex.IsMatch("releases/tag/v0.8.0", Pattern), Is.True);
            Assert.That(Regex.IsMatch("releases/tag/v0.10.0", Pattern), Is.True);
            Assert.That(Regex.IsMatch("releases/tag/v1.0.0", Pattern), Is.True);
            Assert.That(Regex.IsMatch("campertronconsole:0.7.1 and releases/tag/v0.7.1", Pattern), Is.False, "published since §IJ, named by the README since §IK");
            Assert.That(Regex.IsMatch("campertronconsole:0.7.0 and releases/tag/v0.7.0", Pattern), Is.False, "published since §HQ, named by the README from §HS to §IK");
            Assert.That(Regex.IsMatch("campertronconsole:0.6.1 and releases/tag/v0.6.1", Pattern), Is.False);
            Assert.That(Regex.IsMatch("campertronconsole:0.6.0 and releases/tag/v0.6.0", Pattern), Is.False);
            Assert.That(Regex.IsMatch("campertronconsole:0.5.0 and releases/tag/v0.5.0", Pattern), Is.False);
            Assert.That(Regex.IsMatch("campertronconsole:0.4.0 and releases/tag/v0.4.0", Pattern), Is.False);
        }

        // ---- links and images ----

        private static string Anchor(string Heading)
        {
            string Text = Regex.Replace(Heading.Trim().ToLowerInvariant(), @"[`*]", "");
            Text = Regex.Replace(Text, @"\[([^\]]*)\]\([^)]*\)", "$1");
            return Regex.Replace(Text, @"[^\w\- ]", "").Replace(' ', '-');
        }

        internal static HashSet<string> Anchors(string File_) =>
            Regex.Matches(File.ReadAllText(File_).Replace("\r\n", "\n"), @"^#{1,6}\s+(.+)$", RegexOptions.Multiline).Select(M => Anchor(M.Groups[1].Value)).ToHashSet();

        private static IEnumerable<string> Targets(string Text) =>
            Regex.Matches(Text, @"\]\(([^)\s]+)\)|(?:src|href)=""([^""]+)""").Select(M => M.Groups[1].Success ? M.Groups[1].Value : M.Groups[2].Value);

        private static readonly string[] ApprovedLinks =
        {
            "https://github.com/ShaunAnthonyHathaway/Campertron/releases/latest",
            // (since the README's edits for the published 0.7.1, §IK, its release page; from §HS to §IK 0.7.0's, from §HC to §HS 0.6.1's, from §GH to §HC 0.6.0's)
            "https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.7.1",
            "https://github.com/ShaunAnthonyHathaway/Campertron/issues",
            "https://github.com/ShaunAnthonyHathaway/Campertron/pkgs/container/campertronconsole",
            "https://campertron.com/",
            "https://www.recreation.gov",
            "https://ntfy.sh",
            "https://docs.ntfy.sh/faq/",
            "https://cli.github.com/",
            // (since v0.7.2's PR 7: OpenClaw and its guide to the hooks)
            "https://docs.openclaw.ai",
            "https://docs.openclaw.ai/automation/cron-jobs/webhooks",
            // (since §HF, the Unraid milestone complete: Campertron's Community Applications listing and the template repository's
            // README, which the Docker guide's Unraid section leads to)
            "https://ca.unraid.net/apps/campertron-0z9097h0yswtsh",
            "https://github.com/ShaunAnthonyHathaway/campertron-unraid#readme",
        };

        [Test]
        public void EveryLinkAndImage_OfAUserDocument_LeadsSomewhere()
        {
            var Found = new List<string>();
            foreach (string Document in UserDocuments())
            {
                foreach (string Target in Targets(File.ReadAllText(Document)))
                {
                    if (Regex.IsMatch(Target, "^[a-z]+:", RegexOptions.IgnoreCase))
                    {
                        if (!ApprovedLinks.Contains(Target))
                        {
                            Found.Add(Relative(Document) + ": a link that is not one of the approved stable targets: " + Target);
                        }
                        continue;
                    }
                    string[] Parts = Target.Split('#', 2);
                    string File_ = Parts[0].Length == 0 ? Document : Path.GetFullPath(Path.Join(Path.GetDirectoryName(Document), Parts[0]));
                    if (!File.Exists(File_) && !Directory.Exists(File_))
                    {
                        Found.Add(Relative(Document) + ": " + Target + " does not exist");
                    }
                    else if (Parts.Length == 2 && File_.EndsWith(".md", StringComparison.Ordinal) && !Anchors(File_).Contains(Parts[1]))
                    {
                        Found.Add(Relative(Document) + ": " + Target + " names no heading of that file");
                    }
                }
            }
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
        }

        // the addresses the published site and the generated release notes lead to stay
        [Test]
        public void TheAnchorsOthersLinkTo_Stay()
        {
            Assert.That(Anchors(Repo("README.md")), Is.SupersetOf(new[] { "run-it-with-docker", "if-your-computer-blocks-the-program", "questions-and-problems",
                "set-up-your-searches", "the-web-ui", "which-file-do-i-need" }));
            Assert.That(Anchors(Repo("docs", "web-ui.md")), Is.SupersetOf(new[] { "https-through-a-reverse-proxy", "webyaml", "health-check" }));
        }

        // ---- the screenshots ----

        private sealed record Png(int Width, int Height, int Channels, List<string> Chunks, byte[] Pixels);

        // a non-interlaced 8-bit RGB or RGBA PNG, read whole: its chunks' names and its pixels
        private static Png ReadPng(string File_)
        {
            byte[] Bytes = File.ReadAllBytes(File_);
            Assert.That(Bytes.Take(8), Is.EqualTo(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }), Relative(File_) + " is a PNG");
            var Chunks = new List<string>();
            using var Data = new MemoryStream();
            int Width = 0, Height = 0, Channels = 0;
            for (int At = 8; At + 12 <= Bytes.Length;)
            {
                int Length = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(Bytes.AsSpan(At, 4));
                string Type = System.Text.Encoding.ASCII.GetString(Bytes, At + 4, 4);
                Chunks.Add(Type);
                if (Type == "IHDR")
                {
                    Width = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(Bytes.AsSpan(At + 8, 4));
                    Height = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(Bytes.AsSpan(At + 12, 4));
                    Assert.That((Bytes[At + 16], Bytes[At + 20]), Is.EqualTo(((byte)8, (byte)0)), Relative(File_) + ": 8 bits a channel, not interlaced");
                    Channels = Bytes[At + 17] == 2 ? 3 : Bytes[At + 17] == 6 ? 4 : 0;
                    Assert.That(Channels, Is.Not.Zero, Relative(File_) + ": RGB or RGBA");
                }
                else if (Type == "IDAT")
                {
                    Data.Write(Bytes, At + 8, Length);
                }
                At += 12 + Length;
            }
            Data.Position = 0;
            using var Inflated = new MemoryStream();
            using (var Zlib = new ZLibStream(Data, CompressionMode.Decompress))
            {
                Zlib.CopyTo(Inflated);
            }
            byte[] Raw = Inflated.ToArray();
            int Stride = Width * Channels;
            Assert.That(Raw.Length, Is.EqualTo((Stride + 1) * Height), Relative(File_) + ": its pixel data's length");
            byte[] Pixels = new byte[Stride * Height];
            for (int Y = 0; Y < Height; Y++)
            {
                int Filter = Raw[Y * (Stride + 1)];
                for (int X = 0; X < Stride; X++)
                {
                    int Value = Raw[Y * (Stride + 1) + 1 + X];
                    int Left = X >= Channels ? Pixels[Y * Stride + X - Channels] : 0;
                    int Up = Y > 0 ? Pixels[(Y - 1) * Stride + X] : 0;
                    int UpLeft = Y > 0 && X >= Channels ? Pixels[(Y - 1) * Stride + X - Channels] : 0;
                    int Predicted = Filter switch
                    {
                        0 => 0,
                        1 => Left,
                        2 => Up,
                        3 => (Left + Up) / 2,
                        _ => Paeth(Left, Up, UpLeft),
                    };
                    Pixels[Y * Stride + X] = (byte)(Value + Predicted);
                }
            }
            return new Png(Width, Height, Channels, Chunks, Pixels);
        }

        private static int Paeth(int Left, int Up, int UpLeft)
        {
            int Estimate = Left + Up - UpLeft;
            int FromLeft = Math.Abs(Estimate - Left), FromUp = Math.Abs(Estimate - Up), FromUpLeft = Math.Abs(Estimate - UpLeft);
            return FromLeft <= FromUp && FromLeft <= FromUpLeft ? Left : FromUp <= FromUpLeft ? Up : UpLeft;
        }

        // how many rows or columns from one edge hold one color only: an empty border
        internal static int[] EmptyBorders(int Width, int Height, int Channels, byte[] Pixels)
        {
            bool RowIsOneColor(int Y)
            {
                for (int X = 1; X < Width; X++)
                {
                    for (int C = 0; C < Channels; C++)
                    {
                        if (Pixels[(Y * Width + X) * Channels + C] != Pixels[Y * Width * Channels + C]) { return false; }
                    }
                }
                return true;
            }
            bool ColumnIsOneColor(int X)
            {
                for (int Y = 1; Y < Height; Y++)
                {
                    for (int C = 0; C < Channels; C++)
                    {
                        if (Pixels[(Y * Width + X) * Channels + C] != Pixels[X * Channels + C]) { return false; }
                    }
                }
                return true;
            }
            int Top = 0, Bottom = 0, Left = 0, Right = 0;
            while (Top < Height && RowIsOneColor(Top)) { Top++; }
            while (Bottom < Height - Top && RowIsOneColor(Height - 1 - Bottom)) { Bottom++; }
            while (Left < Width && ColumnIsOneColor(Left)) { Left++; }
            while (Right < Width - Left && ColumnIsOneColor(Width - 1 - Right)) { Right++; }
            return new[] { Top, Bottom, Left, Right };
        }

        private static List<string> Screenshots() =>
            Directory.GetFiles(Repo("docs"), "ss*.png", SearchOption.TopDirectoryOnly).OrderBy(F => F, StringComparer.Ordinal).ToList();

        [Test]
        public void EveryScreenshot_IsShownByAUserDocument_AndEveryImageShownExists()
        {
            string All = string.Join("\n", UserDocuments().Select(File.ReadAllText));
            foreach (string Screenshot in Screenshots())
            {
                Assert.That(Regex.IsMatch(All, @"[""(/]" + Regex.Escape(Path.GetFileName(Screenshot)) + @"[""?)]"), Is.True,
                    Relative(Screenshot) + " is shown by README.md or a guide (a screenshot nothing shows is removed)");
            }
            foreach (string Document in UserDocuments())
            {
                foreach (Match Image in Regex.Matches(File.ReadAllText(Document), @"<img\b[^>]*>"))
                {
                    Assert.That(Regex.IsMatch(Image.Value, @"\balt=""[^""]{20,}"""), Is.True, Relative(Document) + ": an image without a description: " + Image.Value);
                }
            }
        }

        // a screenshot is a plain picture of a stable size: no text, time or EXIF chunk that could carry a path, a name or a
        // code, at most 1,600 pixels a side and 400,000 bytes, and cut to its content (the applications' own margins are
        // at most 46 pixels of one color; 64 is the bound)
        [Test]
        public void EveryScreenshot_IsCutToItsContent_OfAStableSize_AndCarriesNoMetadata()
        {
            Assert.That(Screenshots(), Is.Not.Empty);
            foreach (string Screenshot in Screenshots())
            {
                Png Image = ReadPng(Screenshot);
                Assert.That(Image.Chunks.Distinct(), Is.EquivalentTo(new[] { "IHDR", "IDAT", "IEND" }), Relative(Screenshot) + ": only the picture's own chunks");
                Assert.That((Image.Width, Image.Height), Is.EqualTo((Math.Clamp(Image.Width, 600, 1_600), Math.Clamp(Image.Height, 300, 1_600))), Relative(Screenshot) + ": its size");
                Assert.That(new FileInfo(Screenshot).Length, Is.LessThanOrEqualTo(400_000), Relative(Screenshot) + ": its bytes");
                Assert.That(EmptyBorders(Image.Width, Image.Height, Image.Channels, Image.Pixels), Is.All.LessThanOrEqualTo(64),
                    Relative(Screenshot) + ": an empty border (top, bottom, left, right) wider than the application's own margin");
            }
        }

        [Test]
        public void AnEmptyBorder_IsMeasured()
        {
            byte[] Pixels = new byte[10 * 8 * 3];
            Pixels[(3 * 10 + 4) * 3] = 200;
            Pixels[(4 * 10 + 6) * 3 + 1] = 90;
            Assert.That(EmptyBorders(10, 8, 3, Pixels), Is.EqualTo(new[] { 3, 3, 4, 3 }));
        }

        // the screenshots' records (v0.4.0-documentation.md §Screenshots) are of the files as they are: a screenshot replaced
        // without its record, or a record of a file that is gone, fails
        [Test]
        public void TheScreenshotRecords_AreOfTheFilesAsTheyAre()
        {
            var Records = Regex.Matches(Read("docs", "ai-context", "v0.4.0-documentation.md"),
                    @"^\| `docs/(ss\d+\.png)` \| (\d+)×(\d+) \| ([\d,]+) \| `([0-9a-f]{64})` \|", RegexOptions.Multiline)
                .ToDictionary(M => M.Groups[1].Value, M => (int.Parse(M.Groups[2].Value), int.Parse(M.Groups[3].Value), long.Parse(M.Groups[4].Value.Replace(",", "")), M.Groups[5].Value));
            Assert.That(Records.Keys, Is.EquivalentTo(Screenshots().Select(Path.GetFileName)), "one record for each screenshot");
            foreach (string Screenshot in Screenshots())
            {
                Png Image = ReadPng(Screenshot);
                string Hash = System.Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Screenshot))).ToLowerInvariant();
                Assert.That(Records[Path.GetFileName(Screenshot)], Is.EqualTo((Image.Width, Image.Height, new FileInfo(Screenshot).Length, Hash)), Relative(Screenshot));
            }
        }

        // ---- no person's path, address or secret ----

        [Test]
        public void TheUserDocumentsAndExamples_NameNoPersonsPathAddressOrSecret()
        {
            var Files = UserDocuments().Concat(Directory.GetFiles(Repo("examples"), "*", SearchOption.AllDirectories)).Distinct()
                .Append(Repo("docs", "ai-context", "v0.4.0-release-notes-draft.md")).ToList();
            var Found = new List<string>();
            foreach (string File_ in Files)
            {
                string Text = File.ReadAllText(File_);
                Found.AddRange(Regex.Matches(Text, @"/home/(?!you\b|camper\b)[A-Za-z0-9_.-]+|/Users/(?!you\b)[A-Za-z0-9_.-]+|[A-Z]:\\Users\\(?!<you>|you\b)[^\\\s]+")
                    .Select(M => Relative(File_) + ": a person's folder: " + M.Value));
                Found.AddRange(Regex.Matches(Text, @"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}")
                    .Where(M => !M.Value.EndsWith("@example.com", StringComparison.Ordinal) && !M.Value.EndsWith("@example.net", StringComparison.Ordinal))
                    .Select(M => Relative(File_) + ": an email address that is not a placeholder: " + M.Value));
                Found.AddRange(Regex.Matches(Text, @"^\s*(smtpPassword|topic):[ \t]*(\S.*)$", RegexOptions.Multiline)
                    .Where(M => !new[] { "''", "your-app-password", "your-password-or-app-password", "campertron-<random>" }.Contains(M.Groups[2].Value.Trim()))
                    .Select(M => Relative(File_) + ": a value that is not a placeholder: " + M.Value.Trim()));
                Found.AddRange(Regex.Matches(Text, @"\b[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}\b")
                    .Where(M => M.Value != "XXXX-XXXX-XXXX")
                    .Select(M => Relative(File_) + ": a code as a setup or pairing code is written: " + M.Value));
                Found.AddRange(Regex.Matches(Text, @"\btk_[A-Za-z0-9]{8,}|\b(password|passphrase|token)\s*[:=]\s*[""']?[A-Za-z0-9!@#$%^&*]{12,}", RegexOptions.IgnoreCase)
                    .Select(M => Relative(File_) + ": what looks like a secret: " + M.Value));
            }
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
        }

        // ---- the examples ----

        private static List<string> ExampleSearchFiles() =>
            Directory.GetFiles(Repo("examples"), "*.yaml", SearchOption.AllDirectories)
                .Where(F => ConfigFiles.Classify(Path.GetFileName(F)) == ConfigFileKind.Search && Path.GetFileName(F) != "compose.yaml")
                .OrderBy(F => F, StringComparer.Ordinal).ToList();

        [Test]
        public void EveryExampleSearch_LoadsWithTheStrictLoader_AndValidatesWithoutAnError()
        {
            Assert.That(ExampleSearchFiles().Select(Relative), Is.SupersetOf(new[] { "examples/0.1/ZionConfig.yaml", "examples/0.1/SouthRimConfig.yaml",
                "examples/searches/MovingStay.yaml", "examples/searches/StayAtOneCampsite.yaml", "examples/searches/BlankSearch.yaml" }));
            foreach (string Example in ExampleSearchFiles())
            {
                string Text = File.ReadAllText(Example);
                Assert.That(() => Yaml.LoadSettingsText<CampertronConfig>(Text), Throws.Nothing, Relative(Example) + ": the current schema, no unknown key");
                Assert.That(YamlDocument.Analyze(Text).Diagnostics, Is.Empty, Relative(Example) + ": the editor reads it");
                Assert.That(ConfigValidation.ValidateSearch(Text, Path.GetFileName(Example), Now).Where(D => D.Severity == ConfigSeverity.Error).Select(D => D.Code), Is.Empty,
                    Relative(Example));
            }
        }

        // copying an example of examples/searches starts nothing; the enabled examples are the documented ones
        [Test]
        public void OnlyTheDocumentedExamples_AreEnabled()
        {
            var Enabled = ExampleSearchFiles().Where(E => Yaml.LoadSettingsText<CampertronConfig>(File.ReadAllText(E)).AutoRun).Select(Relative).ToList();
            Assert.That(Enabled.Where(E => E.StartsWith("examples/searches/", StringComparison.Ordinal)), Is.Empty, "no example of examples/searches is enabled");
            Assert.That(Enabled, Is.All.Matches<string>(E => E.StartsWith("examples/0.1/", StringComparison.Ordinal) || E.StartsWith("examples/notifications/", StringComparison.Ordinal)),
                "enabled: the two example searches of examples/0.1 and the notification examples' own search");
            string Page = Read("examples", "0.1", "README.md");
            Assert.That(Page, Does.Contain("Both are enabled"), "examples/0.1/README.md says that its two searches are enabled");
        }

        [Test]
        public void TheStayExamples_AreWhatTheirNamesSay_AndTheBlankExampleIsWhatNewSearchWrites()
        {
            CampertronConfig Moving = Yaml.LoadSettingsText<CampertronConfig>(Read("examples", "searches", "MovingStay.yaml"));
            CampertronConfig One = Yaml.LoadSettingsText<CampertronConfig>(Read("examples", "searches", "StayAtOneCampsite.yaml"));
            Assert.That((Moving.ConsecutiveDays, Moving.StayAtOneCampsite), Is.EqualTo((3, false)));
            Assert.That((One.ConsecutiveDays, One.StayAtOneCampsite), Is.EqualTo((3, true)));
            Assert.That(Read("examples", "searches", "MovingStay.yaml"), Does.Contain(StayWording.MayChange.TrimEnd('.').ToLowerInvariant().Substring(0, 30)).IgnoreCase);
            string Blank = string.Join("\n", Read("examples", "searches", "BlankSearch.yaml").Split('\n').Where(L => !L.StartsWith('#')));
            Assert.That(Blank.TrimEnd(), Is.EqualTo(Yaml.BlankSearchText().Replace("\r\n", "\n").TrimEnd()), "examples/searches/BlankSearch.yaml without its comments");
        }

        [Test]
        public void TheWebExamples_AreTheDefaults_AndPublishNoBeamPort()
        {
            string Web = Read("examples", "web", "Web.yaml");
            Assert.That(ConfigValidation.ValidateWeb(Web).Where(D => D.Severity == ConfigSeverity.Error), Is.Empty);
            WebConfig Loaded = Yaml.LoadSettingsText<WebConfig>(Web);
            Assert.That((Loaded.PasswordProtection, Loaded.NetworkListening), Is.EqualTo((new WebConfig().PasswordProtection, new WebConfig().NetworkListening)), "the defaults");
            string Compose = Read("examples", "web", "compose.yaml");
            var Published = Regex.Matches(Compose, @"^\s*-\s*""([0-9.:]+)""\s*$", RegexOptions.Multiline).Select(M => M.Groups[1].Value).ToList();
            Assert.That(Published, Is.EqualTo(new[] { "8790:8790" }), "only the web UI's port is published; Beam's is a comment");
            Assert.That(Compose, Does.Contain("# - \"" + BeamNetwork.RecommendedPort + ":" + BeamNetwork.RecommendedPort + "\""));
            Assert.That(Compose, Does.Contain("campertronconsole:<version>").And.Contain("--healthcheck"));
        }

        // ---- no passage twice ----

        [Test]
        public void NoLongPassage_IsWrittenInTwoUserDocuments()
        {
            var Seen = new Dictionary<string, string>(StringComparer.Ordinal);
            var Found = new List<string>();
            foreach (string Document in UserDocuments())
            {
                foreach (string Line in File.ReadAllLines(Document).Select(L => L.Trim()).Where(L => L.Length >= 160 && L != LinuxArmSentence).Distinct())
                {
                    if (Seen.TryGetValue(Line, out string? First))
                    {
                        Found.Add(Relative(Document) + " repeats " + First + ": " + Line.Substring(0, 80));
                    }
                    else
                    {
                        Seen[Line] = Relative(Document);
                    }
                }
            }
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
        }

        // ---- Beam between two computers (D168, record §FL): what was tested, and nothing more ----

        private const string BeamPairs = "between a Linux computer and a Windows computer, in both directions, with every pairing of the desktop app, the web UI and the interactive console";

        [Test]
        public void TheBeamEvidence_IsLinuxAndWindowsBothWays_AReceiveIntoAContainerOnUnraid_AndMacOSStaysUntested()
        {
            foreach ((string Name, string Text) in new[] { ("README.md", Read("README.md")), ("docs/transfer.md", Guide("transfer.md")), ("docs/platforms.md", Guide("platforms.md")) })
            {
                Assert.That(Text, Does.Contain(BeamPairs), Name + ": both directions and every pairing");
            }
            Assert.That(NotesFragment(), Does.Contain("Beam was tested between a Linux computer and a Windows computer, in both directions, with every pairing of the desktop app, the web UI and the interactive console."));
            Assert.That(Read("README.md"), Does.Contain("It was not tested on macOS."));
            // since v0.6.1 (D188, record §GO) the release checks receive through a container's published port on one computer;
            // since the README's edits for the published 0.6.1 (record §HC) the documents say, as the published notes do, that by
            // hand settings were received from another computer into a container on an Unraid server (reported passed, §GT), and
            // claim nothing of a send from a container (until §HC: "a container receiving from another computer" not tested)
            Assert.That(Guide("transfer.md"), Does.Contain("In a container, the release checks receive through a published port on one computer, and by hand settings were received from another computer into a container on an Unraid server. Not tested: macOS with another computer, two Linux or two Windows computers, a router between two networks and a VPN."));
            Assert.That(Guide("platforms.md"), Does.Contain("By hand, settings were also received from another computer into a container on an Unraid server. Not tested: macOS with another computer"));
            Assert.That(Guide("troubleshooting.md"), Does.Contain("Between two computers, Beam was tested only with Linux and Windows, and by receiving from another computer into a container on an Unraid server; not with macOS"));
            Assert.That(Guide("docker.md"), Does.Contain("The release checks receive by Beam through a published port on one computer only; by hand, settings were received from another computer into a container on an Unraid server."));
            Assert.That(Read("README.md"), Does.Contain("Between two computers it was tested with Linux and Windows, and by receiving from another computer into a container on an Unraid server: not with macOS or across a router or VPN."));
            Assert.That(Read(".github", "release-notes", "v0.6.1.md"), Does.Contain("received settings by Beam from another computer into a test container on an Unraid server"), "the published notes' words, which the documents follow");
            var Untested = new List<string>();
            foreach (string Document in UserDocuments())
            {
                Untested.AddRange(Regex.Matches(File.ReadAllText(Document), @"a container receiving from another computer|or with a container\b|between a container and another computer it was not part of the tests|\b(?:send(?:ing|s)?|sent)\b[^.\n]{0,60}?\bfrom (?:a|the|inside a|inside the) container\b[^.\n]*\b(?:tested|tried|worked)\b|\b(?:tested|tried)\b[^.\n]*\b(?:send(?:ing|s)?|sent)\b[^.\n]{0,60}?\bfrom (?:a|the|inside a|inside the) container\b", RegexOptions.IgnoreCase)
                    .Select(M => Relative(Document) + ": " + M.Value));
            }
            Assert.That(Untested, Is.Empty, "no document says a container's receive from another computer was untested, or claims a send from a container:\n" + string.Join("\n", Untested));
            Assert.That(NotesFragment(), Does.Contain("**Beam between two computers was tested only between Linux and Windows:** not on macOS"));
            // the same-computer limitation is gone everywhere a user reads
            var Stale = new List<string>();
            foreach (string Document in UserDocuments())
            {
                string Text = File.ReadAllText(Document);
                Stale.AddRange(Regex.Matches(Text, @"tested between Campertrons on one computer|not tested between two real computers|Beam (on|over) a real network|no second computer|no two real computers", RegexOptions.IgnoreCase)
                    .Select(M => Relative(Document) + ": " + M.Value));
            }
            Stale.AddRange(Regex.Matches(NotesFragment(), @"on one computer only|untested:|no second computer", RegexOptions.IgnoreCase).Select(M => "the notes: " + M.Value));
            Assert.That(Stale, Is.Empty, string.Join("\n", Stale));
            // a claim beyond the evidence is seen
            string Pattern = FalseClaims.Single(C => C.Claim == "Beam tested on macOS").Pattern;
            Assert.That(Claims("Beam was tested between macOS and Windows.", Pattern), Has.Count.EqualTo(1));
            Assert.That(Claims("Beam was not tested on macOS.", Pattern), Is.Empty);
            Pattern = FalseClaims.Single(C => C.Claim == "Beam tested with a container").Pattern;
            Assert.That(Claims("Beam was tested with a Windows-hosted container.", Pattern), Has.Count.EqualTo(1));
        }

        // the receiving computer's firewall: allowed narrowly, never turned off, every rule added with its removal
        [Test]
        public void TheFirewallGuidance_AllowsOnePortNarrowly_RemovesWhatItAdds_AndNeverTurnsAFirewallOff()
        {
            string Transfer = Guide("transfer.md");
            string Firewalls = Regex.Match(Transfer, "### Firewalls\n(.*?)\n### ", RegexOptions.Singleline).Groups[1].Value;
            Assert.That(Firewalls, Is.Not.Empty, "docs/transfer.md has its Firewalls section");
            foreach (string Words in new[] { "inbound TCP connections on the port its receiver shows, normally " + BeamNetwork.RecommendedPort, "Allow Beam only on a trusted private network",
                "Don't turn a firewall off", "Remove a rule you added for a transfer", "Campertron never changes a firewall",
                "Windows may show its firewall question", "`CampertronGUI.exe` and `CampertronConsole.exe`", "Web mode runs inside `CampertronConsole.exe`", "the web UI the desktop app runs uses `CampertronGUI.exe`'s", "**Private networks**",
                "**Linux.**", "sudo ufw allow from SENDER_ADDRESS to any port RECEIVER_PORT proto tcp", "sudo ufw delete allow from SENDER_ADDRESS to any port RECEIVER_PORT proto tcp" })
            {
                Assert.That(Firewalls, Does.Contain(Words), "docs/transfer.md §Firewalls: " + Words);
            }
            Assert.That(BeamNetwork.RecommendedPort, Is.EqualTo(8791));
            // each rule a command adds is removed by the same document, scoped to one sender and kept off the permanent set
            foreach (Match Added in Regex.Matches(Firewalls, @"New-NetFirewallRule -DisplayName ""([^""]+)""[^\n]*"))
            {
                Assert.That(Added.Value, Does.Contain("-RemoteAddress SENDER_ADDRESS").And.Contain("-Profile Private").And.Contain("-LocalPort RECEIVER_PORT"));
                Assert.That(Firewalls, Does.Contain("Remove-NetFirewallRule -DisplayName \"" + Added.Groups[1].Value + "\""));
            }
            foreach (Match Added in Regex.Matches(Firewalls, @"--add-rich-rule='([^']+)'"))
            {
                Assert.That(Added.Groups[1].Value, Does.Contain("source address=\"SENDER_ADDRESS\""));
                Assert.That(Firewalls, Does.Contain("--remove-rich-rule='" + Added.Groups[1].Value + "'"));
            }
            Assert.That(Regex.Matches(Firewalls, @"New-NetFirewallRule|--add-rich-rule|ufw allow").Count, Is.EqualTo(3), "one rule for each firewall named");
            // nothing anywhere a user reads turns a firewall off, opens a port to everyone or keeps a rule for good
            var Found = new List<string>();
            foreach (string Document in UserDocuments())
            {
                Found.AddRange(Regex.Matches(File.ReadAllText(Document),
                        @"ufw disable|ufw allow \d|ufw allow [^\n]*from any|Set-NetFirewallProfile|netsh advfirewall set \w+ state off|systemctl (stop|disable|mask) (firewalld|ufw)|iptables -F|--permanent --add|--add[^\n]*--permanent|-RemoteAddress Any",
                        RegexOptions.IgnoreCase)
                    .Select(M => Relative(Document) + ": " + M.Value));
            }
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
            // the README says it briefly and points to the guide
            Assert.That(Read("README.md"), Does.Contain("The receiving computer's firewall must allow inbound TCP connections on the port the receiver shows, normally 8791")
                .And.Contain("Allow Beam only on a trusted private network").And.Contain("Windows may ask once for each program"));
            string TurnOff = FalseClaims.Single(C => C.Claim == "a firewall to be turned off").Pattern;
            Assert.That(Claims("Turn off the firewall for the transfer.", TurnOff), Has.Count.EqualTo(1));
            Assert.That(Claims("Don't turn a firewall off for Beam.", TurnOff), Is.Empty);
        }

        // the connection troubleshooting: the receiver waiting, the commands with placeholders, the five cases told apart
        [Test]
        public void TheBeamTroubleshooting_TellsTheFiveCasesApart_WithPlaceholders_AndTheProductsSentence()
        {
            string Section = Regex.Match(Guide("transfer.md"), "### If Beam can't connect\n(.*?)\n### ", RegexOptions.Singleline).Groups[1].Value;
            Assert.That(Section, Is.Not.Empty);
            Assert.That(Section, Does.Contain("\"" + BeamWording.SenderWords(BeamOutcome.Failed, BeamProblem.CouldNotConnect) + "\""), "the sender's own sentence");
            Assert.That(Section, Does.Contain("\"" + BeamWording.SenderWords(BeamOutcome.Refused, BeamProblem.NoCommonVersion) + "\""), "the versions' sentence");
            foreach (string Words in new[] { "**Keep the receiver waiting**", "`Test-NetConnection RECEIVER_ADDRESS -Port RECEIVER_PORT`", "`TcpTestSucceeded : True`", "`ss -ltnp`",
                "`Get-NetTCPConnection -State Listen -LocalPort RECEIVER_PORT`", "20 connections without a pairing", "5 wrong codes", "10 minutes" })
            {
                Assert.That(Section, Does.Contain(Words), "docs/transfer.md §If Beam can't connect: " + Words);
            }
            string[] Cases =
            {
                "| Nothing listens on the port |", "| It listens only on `127.0.0.1` and `::1`", "| It listens on its address, but the test fails |",
                "| The test still fails with the port allowed |", "| The test succeeds, but Beam fails |",
            };
            foreach (string Case in Cases)
            {
                Assert.That(Section, Does.Contain(Case), "the case " + Case);
            }
            Assert.That(Guide("troubleshooting.md"), Does.Contain("(transfer.md#if-beam-cant-connect)").And.Contain("(transfer.md#firewalls)"));
        }

        // no private address of a real network, no pairing or setup code, no internal name where a user reads
        private static readonly string[] ApprovedPrivateAddresses = { "172.18.0.0/16", "172.18.0.2" };

        [Test]
        public void TheUserDocuments_NameNoPrivateAddress_NoPairingCode_AndNoInternalName()
        {
            var Files = UserDocuments().Concat(Directory.GetFiles(Repo("examples"), "*", SearchOption.AllDirectories)).Distinct()
                .Append(Repo(".github", "release-notes", "v0.4.0.md")).Append(Repo(".github", "release-notes", "v0.5.0.md")).Append(Repo(".github", "release-notes", "v0.6.0.md")).Append(Repo(".github", "release-notes", "v0.7.0.md")).ToList();
            var Found = new List<string>();
            foreach (string File_ in Files)
            {
                string Text = File.ReadAllText(File_);
                Found.AddRange(Regex.Matches(Text, @"\b(10\.\d{1,3}\.\d{1,3}\.\d{1,3}|192\.168\.\d{1,3}\.\d{1,3}|172\.(1[6-9]|2\d|3[01])\.\d{1,3}\.\d{1,3}(/\d+)?|169\.254\.\d{1,3}\.\d{1,3})\b|\bf[cd][0-9a-f]{2}:[0-9a-f:]+|\bfe80:[0-9a-f:]*", RegexOptions.IgnoreCase)
                    .Where(M => !ApprovedPrivateAddresses.Contains(M.Value))
                    .Select(M => Relative(File_) + ": a private address: " + M.Value));
                Found.AddRange(Regex.Matches(Text, @"\b[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}\b|\b(?=[A-Z0-9]*\d)(?=[A-Z0-9]*[A-Z])[A-Z0-9]{12}\b").Where(M => M.Value != "XXXX-XXXX-XXXX")
                    .Select(M => Relative(File_) + ": what looks like a pairing code: " + M.Value));
                if (!File_.EndsWith(".yaml", StringComparison.Ordinal))
                {
                    // (the maintainer's own sentence in v0.7.0's fragment says "release candidate", approved in these words: D201, §HO)
                    if (File_.EndsWith("v0.7.0.md", StringComparison.Ordinal))
                    {
                        Text = Text.Replace(V070CuratedNotesTests.Approved, "", StringComparison.Ordinal);
                    }
                    Found.AddRange(Regex.Matches(Text, @"\b(CT|EC)\d{2}\b|\b(MX|BW|RD|DC|CD|FW|PA|RL|PX|HG|SV|MB|CN|LE|DS|RV|RF|CV)\d{2}[a-z]?\b|\bS[AF]-\d{2}\b|\bV050\b|\bTD-\d+\b|\bD1\d{2}\b|§[A-Z]{1,2}\b|\bcandidate\b|\bdry run\b|\bOOM\b|\bscratch\b|/tmp/")
                        .Select(M => Relative(File_) + ": an internal name: " + M.Value));
                }
            }
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
        }

        // the historical records are kept as they are (D169 changes none): the closed files byte for byte, and the open ones up to
        // the record this pull request adds
        private static readonly (string File, string Sha256)[] ClosedHistory =
        {
            ("docs/ai-context/history/validation/a-w_2026-11-10_to_beta.10.md", "878b16850dbaa481d1507536b717809a43608c32f758bfa8620640b495daf2ec"),
            ("docs/ai-context/history/validation/ad-ax_preview.2.md", "9cd97c0fd1cba204c7cf381197077ae8df9a6bf22621397024fb917bab753aa1"),
            ("docs/ai-context/history/validation/ay-az_v0.1.0.md", "861d50a8b29c79544be783c9436d226a864ac19fa03fea54ad95e6894107bd64"),
            ("docs/ai-context/history/validation/ba_v0.1.1.md", "b77e6e6475fd10fbae8dc7d6e3d1b9e52c9d6589fabc81cd43af3cb4740df995"),
            ("docs/ai-context/history/validation/bv_v0.2.0.md", "f61bedb2391732f16f237399f994b0d45aae4954146c66e8969cb2c9de50b0dd"),
            ("docs/ai-context/history/validation/co_v0.3.0.md", "3ef692855720de1694d823044591ed98eb9f3f4ca0cfeac69c6e94d09d48355b"),
            ("docs/ai-context/history/validation/cz_v0.3.0.md", "9f0144018ec5c6c274006ccf8ae5264b46449630ebd4d45c407bc30570a51235"),
            ("docs/ai-context/history/validation/dj_v0.4.0.md", "e812384e27b77feb8fb68da1bda80162b2fa1cd00cda52c8fb59da1ca097242f"),
            ("docs/ai-context/history/validation/ds_v0.4.0.md", "f3740096da391c982992e9fe1a2e60afa5308457486e484725e95f17fd211794"),
            ("docs/ai-context/history/validation/dz_v0.4.0.md", "887d14465ac3d0e745c9db9e2e62488e85bd9cb849c8e3694ae7d6e666baa1b6"),
            ("docs/ai-context/history/validation/eh_v0.4.0.md", "a47c94a578f38966b7744f69145102c3630d9bc9806a96fc0ad6bde0d149ff25"),
            ("docs/ai-context/history/validation/en_v0.4.0.md", "007c6ad1b60d335e18bcc5eeda862fcc9f320220ed34624f8c2223b3c9909708"),
            ("docs/ai-context/history/validation/eu_v0.4.0.md", "212bd25d960931fbfbc3a255485b434e050c00735327f07d970ff37999b5683c"),
            ("docs/ai-context/history/validation/ey_v0.4.0.md", "e591dcfe02f6fd30b95edd85f3eaf9c8825159cbabc5d284652339d84d1916f9"),
            ("docs/ai-context/history/validation/ff_v0.4.0.md", "81cb2f3a13ba29835ad329b7a9fd78ca22bac5dcf3ac0a943c840aba5e99e8d3"),
            ("docs/ai-context/history/validation/fk_v0.4.0.md", "98889fce41fc6801705519f2f518e9b7657599366955cb3a0b9ce0e529960172"),
            ("docs/ai-context/history/validation/fp_v0.5.0.md", "244bc4693cd604fe00641a7092711c6d4a23d937226aac17d4dea04fa0cc8325"),
            ("docs/ai-context/history/validation/x-ac_preview.1.md", "72222f87a06aa0a27218d043737b5166d9fe13e2eb787ddee22282fe5f82d891"),
            ("docs/ai-context/history/decision-log.md", "4ed65618d179d40feecb40700cc311e9fc6d2e6e4188435d5554191067abfd68"),
            ("docs/ai-context/history/decision-log-d79.md", "4e08039817a0071bd4743815a3cade5b8192ccf32bdf03233a1688cb23343fe1"),
            // closed with D180, near its size recommendation; the decisions after it are in decision-log-d181.md (record §GB)
            ("docs/ai-context/history/decision-log-d132.md", "0ae3e50df0b460d36cffc0fb906fc2e3f234e454986b2072a5e0c70ac1cf33ec"),
            // closed with §GB, at its size recommendation; the records after it are in gc_v0.6.0.md (record §GC)
            ("docs/ai-context/history/validation/fv_v0.5.0.md", "6be049154ff55a307f9f510ae4e4d9f872f75a66f87008ce3c6714fdd7739f95"),
            // closed with §GH, near its size recommendation; the records after it are in gi_v0.6.0.md (record §GI)
            ("docs/ai-context/history/validation/gc_v0.6.0.md", "3ec8bee89b612b864cae24066f150c942dfa85c938155a4f4607726204cb7d4c"),
        };

        private static readonly (string File, string Before, string Sha256)[] OpenHistory =
        {
            // (until §GE the pins ended before §GD and before D183, the records PR #230 was still writing; until §GF before §GE
            // and before D185, PR #231's; until §GG before §GF, PR #232's; since §GG the record file is pinned before §GG, the
            // record PR #233 writes; since §GH before §GH, the record PR #234 writes, and §GG with it; the decision log still
            // before D186, since neither pull request takes a decision; since §GI gc_v0.6.0.md is closed and the new record file is
            // pinned before §GI, the records the site's update writes, §GI and §GJ)
            ("docs/ai-context/history/validation/gi_v0.6.0.md", "\n### GI. ", "9d937b844594424b8d30f79bf91858e55041cbc8adec628af30ec78929c4311d"),
            ("docs/ai-context/history/decision-log-d181.md", "\n### D186\n", "1d2fc47eb2e33f10427eeb3e0c4a5deebe37593dec653c95f42f430f90e71423"),
        };

        [Test]
        public void TheHistoricalRecords_AreNotRewritten()
        {
            foreach ((string File_, string Sha256) in ClosedHistory)
            {
                string Hash = System.Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Repo(File_.Split('/'))))).ToLowerInvariant();
                Assert.That(Hash, Is.EqualTo(Sha256), File_ + " is a closed historical record and is never rewritten");
            }
            foreach ((string File_, string Before, string Sha256) in OpenHistory)
            {
                byte[] Bytes = File.ReadAllBytes(Repo(File_.Split('/')));
                string Text = System.Text.Encoding.UTF8.GetString(Bytes);
                int At = Text.IndexOf(Before, StringComparison.Ordinal);
                Assert.That(At, Is.GreaterThan(0), File_ + " holds " + Before.Trim());
                byte[] Kept = System.Text.Encoding.UTF8.GetBytes(Text.Substring(0, At));
                Assert.That(System.Convert.ToHexString(SHA256.HashData(Kept)).ToLowerInvariant(), Is.EqualTo(Sha256), File_ + ": the records before " + Before.Trim() + " are unchanged");
            }
        }

        // ---- the release notes ----

        [Test]
        public void TheReleaseNotesDraft_IsAFragmentWithItsSections_ThatNamesBothCorrections()
        {
            string Fragment = NotesFragment();
            string[] Lines = Fragment.Split('\n');
            Assert.That(Lines[0], Is.EqualTo("## What's new in 0.4.0"));
            foreach (string Heading in new[] { "## How this version was checked",
                "## Known limitations", "## Questions and problems", "### Consecutive stays may now change campsites", "### A new search starts blank",
                "### Export and Import", "### Beam", "### The interactive console", "### The desktop app" })
            {
                Assert.That(Lines, Does.Contain(Heading), "the draft has " + Heading);
            }
            //since D168 (the pre-1.0 documentation rule) no section for upgrading from, or going back to, an earlier version
            Assert.That(Lines.Where(L => Regex.IsMatch(L, @"^#+ .*(Upgrading|Going back)")), Is.Empty, "no upgrade or way back");
            Assert.That(Lines.Where(L => L.StartsWith("# ", StringComparison.Ordinal) || new[] { "## Downloads", "## Docker", "## Verify your download",
                "## Compatibility with older versions" }.Contains(L)), Is.Empty, "nothing the workflow generates");
            Assert.That(Regex.Matches(Fragment, @"\bD\d{2,3}\b|\bTD-\d+\b|\bPR ?#\d+|#\d{2,3}\b|\bphase \d+\w?\b|§[A-Z]{1,2}\b|\bER-\d+\b|\bPT[123]\b|\b(PA|SF|PX|SX)-?\d{2}\b")
                .Select(M => M.Value), Is.Empty, "no internal name");
            Assert.That(Regex.Matches(Fragment, @"Campertron(Console|GUI)-\S+\.(zip|tar\.gz)|\*\*(Pre-release version|Stable release)\.\*\*").Select(M => M.Value), Is.Empty);
            Assert.That(Regex.IsMatch(Fragment, "[^\n]\n$") || !Fragment.EndsWith("\n", StringComparison.Ordinal), Is.True);
        }

        // a published release's notes are a historical record (ER-25): these bytes are the published ones
        private static readonly (string File, string Sha256)[] PublishedNotes =
        {
            ("v0.1.0-beta.10.md", "c91c0173e5ffab581ce885e9c9315d468379354ccf7f3f14c9e7d1dddd12a705"),
            ("v0.1.0-preview.1.md", "2c9eee717637dd06b5d677574610c2408a59a0f315d2f3a126c02ba58d966589"),
            ("v0.1.0-preview.2.md", "a1e45bfef2891502862640bf3961f5435ad7594e33f8e423f6afbb2f87d74d6b"),
            ("v0.1.0.md", "4fc696a04f905fa879e97dd4816c52b241981135839079f4c1c5a8de444d4fe8"),
            ("v0.1.1.md", "e236cd7ec7ee779b35e6531c369dd2a2f673bfc97f78c568f9c6cc9fb0dde95a"),
            ("v0.2.0.md", "9317c4f27a06b32f10fd86ec7471c9a62c674c826835ff23eb8ed6a639e337d6"),
            ("v0.3.0.md", "a396ec46a23394f105ddcda293e3a5e1b94a72bb81ddb92e8634986379baec1e"),
            ("v0.4.0.md", "79ec9fb41cf570d3196365813b406cf76b573cb32820d21f242f966fa9af4add"),
            ("v0.5.0.md", "9893f059705e390516cb0d4558aecca9d5cd7cf28ffef8ccbd82e6e6c46b6cd0"),
        };

        [Test]
        public void ThePublishedReleaseNotes_AreUnchanged()
        {
            foreach ((string File_, string Sha256) in PublishedNotes)
            {
                string Hash = System.Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Repo(".github", "release-notes", File_)))).ToLowerInvariant();
                Assert.That(Hash, Is.EqualTo(Sha256), ".github/release-notes/" + File_ + " is a published release's record and never rewritten");
            }
            Assert.That(Directory.GetFiles(Repo(".github", "release-notes"), "v*.md").Select(Path.GetFileName), Is.SupersetOf(PublishedNotes.Select(N => N.File)));
        }

        // ---- the candidate-testing plan and the website's draft ----

        [Test]
        public void TheCandidateTestingPlan_IsAPlan_ThatRepeatsNoAutomatedCheckByHand()
        {
            string Plan = Read("docs", "ai-context", "v0.4.0-candidate-testing.md");
            //since D166: candidate #204 existed and was rejected before any CT was recorded; since D168 (record §FL) candidate #208's
            //personal tests are accepted as passed, and that result is recorded in §FL and the readiness audit, not in the plan's tables
            Assert.That(Plan, Does.Contain("The plan's own tables mark nothing passed"));
            Assert.That(Plan, Does.Contain("candidate #208").And.Contain("§FL"));
            string Tests = Regex.Match(Plan, "## The personal tests\n(.*?)\n### What the personal tests don't include", RegexOptions.Singleline).Groups[1].Value;
            Assert.That(Tests, Is.Not.Empty);
            int Rows = Regex.Matches(Tests, @"^\| CT\d{2} \|", RegexOptions.Multiline).Count;
            Assert.That(Rows, Is.InRange(10, 30), "a personal test session, not a test suite");
            Assert.That(Regex.Matches(Tests, @"dotnet test|\b(full|whole|entire|complete) (test )?suite\b|\b(all|every) (the )?(automated |unit |GUI |web )?tests?\b|check-docs|test-release-policy|every validation rule|each of the \d{3,}",
                RegexOptions.IgnoreCase).Select(M => M.Value), Is.Empty, "nothing asks the maintainer to repeat automated validation");
            string Checklist = Regex.Match(Plan, "## The final-readiness checklist\n(.*)", RegexOptions.Singleline).Groups[1].Value;
            Assert.That(Regex.Matches(Checklist, @"^\| RL\d{2} \|", RegexOptions.Multiline).Count, Is.GreaterThanOrEqualTo(15));
            Assert.That(Regex.Matches(Checklist, @"^\| RL\d{2} \|[^\n]*\|\s*\**(passed|pass|done and passed|ready)\**\s*\|", RegexOptions.Multiline | RegexOptions.IgnoreCase), Is.Empty,
                "phase 25 marks no readiness item passed");
            Assert.That(Checklist, Does.Contain("TD-67").And.Contain("reserved for the readiness"));
        }

        [Test]
        public void TheWebsitesDraftCopy_ClaimsNothingBeforeThePublication()
        {
            string Record = Read("docs", "ai-context", "v0.4.0-documentation.md");
            string Website = Regex.Match(Record, "\n## Website\n(.*?)\n## ", RegexOptions.Singleline).Groups[1].Value;
            Assert.That(Website, Does.Contain("after `v0.4.0`'s publication").And.Contain("not deployed"));
            Assert.That(Regex.Matches(Website, @"\b(is|are) (now )?(available|live|published|out)\b|\bDownload (Campertron )?0\.4\.0\b|\bnow live\b|\bjust released\b", RegexOptions.IgnoreCase)
                .Select(M => M.Value), Is.Empty, "the draft copy describes features, not an availability");
        }
    }
}
