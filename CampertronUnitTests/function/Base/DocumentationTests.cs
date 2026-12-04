using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Transfer;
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
        };

        [Test]
        public void TheUserDocuments_MakeNoClaimTheProductDoesNotKeep()
        {
            var Found = new List<string>();
            var Texts = UserDocuments().Select(D => (Name: Relative(D), Text: File.ReadAllText(D))).ToList();
            Texts.Add(("the release notes' draft", NotesFragment()));
            foreach ((string Name, string Text) in Texts)
            {
                foreach ((string Claim, string Pattern) in FalseClaims)
                {
                    Found.AddRange(Claims(Text, Pattern).Select(S => Name + ": " + Claim + ": " + S));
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
            //the unattended Monitoring's --monitor and the classic console's --classic among them), not just the word somewhere
            foreach (string Row in new[] { "| **Desktop app** | `CampertronGUI` |", "| **Web UI** | `CampertronConsole --web` |",
                "| **Interactive console** | `CampertronConsole` in a terminal |", "| **Unattended Monitoring** | `CampertronConsole --monitor` |",
                "| **Classic console** | `CampertronConsole --classic` |" })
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
            foreach (string Text in new[] { Read("README.md"), Guide("searches.md"), Guide("upgrading.md"), NotesFragment() })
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
            foreach (string Text in new[] { Read("README.md"), Guide("searches.md"), Guide("upgrading.md"), NotesFragment() })
            {
                Assert.That(Text, Does.Contain(StayWording.MayChange.TrimEnd('.')), "the sentence a stay across campsites carries");
                Assert.That(Text, Does.Contain(StayWording.OneCampsite), "the option's name");
            }
            Assert.That(Guide("searches.md"), Does.Contain("`stayAtOneCampsite`").And.Contain("`consecutiveDays`"));
        }

        // the compatibility behavior the upgrade guide describes is the one the product has: a file without the key searches
        // across campsites, and the option keeps the earlier search
        [Test]
        public void TheUpgradeGuide_DescribesTheCompatibilityBehaviorTheProductHas()
        {
            string SouthRim = Read("examples", "0.1", "SouthRimConfig.yaml");
            Assert.That(SouthRim, Does.Not.Contain("stayAtOneCampsite"), "the example of a file written before 0.4.0");
            CampertronConfig Loaded = Yaml.LoadSettingsText<CampertronConfig>(SouthRim);
            Assert.That((Loaded.ConsecutiveDays > 1, Loaded.StayAtOneCampsite), Is.EqualTo((true, false)), "a file without the key searches across campsites");
            foreach (string Text in new[] { Guide("upgrading.md"), NotesFragment() })
            {
                Assert.That(Text, Does.Contain("`stayAtOneCampsite: true`"), "how to keep the earlier search");
                Assert.That(Claims(Text, @"\b(existing|your) search(es| files?)?\b[^.]*\b(keeps?|still|continues?|remains?)\b[^.]*\b(one campsite|as before|unchanged)\b"), Is.Empty,
                    "no claim that existing consecutive searches stay at one campsite");
                Assert.That(Regex.IsMatch(Text, @"every existing search file|Each of them now also shows stays that require changing campsites"), Is.True,
                    "existing searches of consecutive nights change");
                Assert.That(Regex.IsMatch(Text, @"Nothing rewrites your files|converts nothing", RegexOptions.IgnoreCase), Is.True, "no migration is claimed");
                Assert.That(Regex.IsMatch(Text, @"0\.3\.0\b[^.\n]*(can't|cannot) read a search file that has it"), Is.True, "going back: 0.3.0 refuses the new key");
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
            Assert.That(Beam, Does.Contain("Campertron publishes no port by itself").And.Contain("the container itself").And.Contain("--publish " + BeamNetwork.RecommendedPort));
            Assert.That(Docker, Does.Contain("1654").And.Contain("/config").And.Contain("/cache").And.Contain("linux/amd64").And.Contain("linux/arm64"));
            Assert.That(Docker, Does.Contain("There is no Community Applications template"));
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

        // nothing leads to a download, a tag, a page or an image of a version that is not published
        [Test]
        public void NoUserDocument_LinksAnUnpublishedVersionsAssets()
        {
            var Found = new List<string>();
            foreach (string Document in UserDocuments())
            {
                Found.AddRange(Regex.Matches(File.ReadAllText(Document),
                        @"releases/(tag|download)/v0\.4|/(blob|tree)/v0\.4|campertronconsole:0\.4|Campertron(Console|GUI)-0\.4|(?<!\b(until|once|when|after|before|if)\b[^.\n]{0,60})\b0\.4\.0 is (now )?(available|published|released|out)\b",
                        RegexOptions.IgnoreCase)
                    .Select(M => Relative(Document) + ": " + M.Value));
            }
            Assert.That(Found, Is.Empty, string.Join("\n", Found));
        }

        // ---- links and images ----

        private static string Anchor(string Heading)
        {
            string Text = Regex.Replace(Heading.Trim().ToLowerInvariant(), @"[`*]", "");
            Text = Regex.Replace(Text, @"\[([^\]]*)\]\([^)]*\)", "$1");
            return Regex.Replace(Text, @"[^\w\- ]", "").Replace(' ', '-');
        }

        private static HashSet<string> Anchors(string File_) =>
            Regex.Matches(File.ReadAllText(File_).Replace("\r\n", "\n"), @"^#{1,6}\s+(.+)$", RegexOptions.Multiline).Select(M => Anchor(M.Groups[1].Value)).ToHashSet();

        private static IEnumerable<string> Targets(string Text) =>
            Regex.Matches(Text, @"\]\(([^)\s]+)\)|(?:src|href)=""([^""]+)""").Select(M => M.Groups[1].Success ? M.Groups[1].Value : M.Groups[2].Value);

        private static readonly string[] ApprovedLinks =
        {
            "https://github.com/ShaunAnthonyHathaway/Campertron/releases/latest",
            "https://github.com/ShaunAnthonyHathaway/Campertron/releases/tag/v0.3.0",
            "https://github.com/ShaunAnthonyHathaway/Campertron/blob/v0.3.0/README.md",
            "https://github.com/ShaunAnthonyHathaway/Campertron/issues",
            "https://github.com/ShaunAnthonyHathaway/Campertron/pkgs/container/campertronconsole",
            "https://campertron.com/",
            "https://www.recreation.gov",
            "https://ntfy.sh",
            "https://docs.ntfy.sh/faq/",
            "https://cli.github.com/",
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

        // ---- the release notes ----

        [Test]
        public void TheReleaseNotesDraft_IsAFragmentWithItsSections_ThatNamesBothCorrections()
        {
            string Fragment = NotesFragment();
            string[] Lines = Fragment.Split('\n');
            Assert.That(Lines[0], Is.EqualTo("## What's new in 0.4.0"));
            foreach (string Heading in new[] { "## Upgrading from 0.3.0", "## Going back to 0.3.0", "## Upgrading from an earlier version", "## How this version was checked",
                "## Known limitations", "## Questions and problems", "### Consecutive stays may now change campsites", "### A new search starts blank",
                "### Export and Import", "### Beam", "### The interactive console", "### The desktop app" })
            {
                Assert.That(Lines, Does.Contain(Heading), "the draft has " + Heading);
            }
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
            //since D166: candidate #204 existed and was rejected before any CT was recorded; still no result, no candidate under test
            Assert.That(Plan, Does.Contain("Nothing in it has been run to a result, no candidate is under test, and nothing here is marked passed"));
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
