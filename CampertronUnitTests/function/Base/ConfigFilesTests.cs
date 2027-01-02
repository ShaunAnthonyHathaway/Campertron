using System.Globalization;
using System.Reflection;
using CampertronLibrary.function.Base;

namespace CampertronUnitTests.function.Base
{
    // Which settings file a file is (ConfigFiles, D41): one ordinal, case-insensitive rule for every caller, the same in
    // every culture. Before D41 the search loader lower-cased the path with the current culture, so in Turkish
    // "EMAIL.yaml" became "emaıl.yaml" and was loaded as a search file. Discovery stays the top-level *.yaml files.
    public class ConfigFilesTests
    {
        private string Root = string.Empty;
        private CultureInfo OriginalCulture = null!;
        private TextWriter OriginalOut = null!;
        private TextWriter OriginalError = null!;

        [SetUp]
        public void Setup()
        {
            Root = Path.Join(Path.GetTempPath(), "CampertronConfigFilesTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Root);
            OriginalCulture = CultureInfo.CurrentCulture;
            OriginalOut = Console.Out;
            OriginalError = Console.Error;
            Console.SetOut(new StringWriter());
            Console.SetError(new StringWriter());
        }

        [TearDown]
        public void TearDown()
        {
            CultureInfo.CurrentCulture = OriginalCulture;
            Console.SetOut(OriginalOut);
            Console.SetError(OriginalError);
            Directory.Delete(Root, true);
        }

        private static readonly string[] Cultures = { "tr-TR", "az-Latn-AZ", "lt-LT", "de-DE", "ja-JP", "en-US", "" };

        [TestCase("General.yaml", "General")]
        [TestCase("general.yaml", "General")]
        [TestCase("GENERAL.YAML", "General")]
        [TestCase("GeNeRaL.yAmL", "General")]
        [TestCase("Email.yaml", "Email")]
        [TestCase("email.yaml", "Email")]
        [TestCase("EMAIL.YAML", "Email")]
        [TestCase("EMAIL.yaml", "Email")]
        [TestCase("eMaIl.YaMl", "Email")]
        [TestCase("Pushover.yaml", "Pushover")]
        [TestCase("PUSHOVER.YAML", "Pushover")]
        [TestCase("pushOver.yaml", "Pushover")]
        [TestCase("Pushover.yml", "Search")]
        [TestCase("Pushover2.yaml", "Search")]
        [TestCase("ZionConfig.yaml", "Search")]
        [TestCase("General2.yaml", "Search")]
        [TestCase("MyEmail.yaml", "Search")]
        [TestCase("General.yml", "Search")]
        [TestCase(" General.yaml", "Search")]
        [TestCase("EMA\u0130L.yaml", "Search")]
        [TestCase("Ema\u0131l.yaml", "Search")]
        public void Classify_IsOrdinalAndCaseInsensitive_InEveryCulture(string Name, string ExpectedKind)
        {
            ConfigFileKind Expected = Enum.Parse<ConfigFileKind>(ExpectedKind);
            foreach (string Culture in Cultures)
            {
                CultureInfo.CurrentCulture = new CultureInfo(Culture);
                Assert.That(ConfigFiles.Classify(Name), Is.EqualTo(Expected), Culture);
                Assert.That(ConfigFiles.Classify(Path.Join(Root, Name)), Is.EqualTo(Expected), "a path is classified by its file name");
            }
        }

        [Test]
        public void SearchFiles_AreTheTopLevelYamlFiles_ExceptGeneralAndEmail()
        {
            foreach (string Name in new[] { "General.yaml", "EMAIL.yaml", "Trip.yaml", "Other.yaml", "Old.yml", "Trip.yaml.bak", "General.yaml.bak",
                "General.yaml." + Guid.NewGuid().ToString("N") + ".tmp", "Trip.yaml." + Guid.NewGuid().ToString("N") + ".tmp", "notes.txt" })
            {
                File.WriteAllText(Path.Join(Root, Name), "x: 1\n");
            }
            Directory.CreateDirectory(Path.Join(Root, "sub"));
            File.WriteAllText(Path.Join(Root, "sub", "Nested.yaml"), "x: 1\n");

            foreach (string Culture in Cultures)
            {
                CultureInfo.CurrentCulture = new CultureInfo(Culture);
                Assert.That(ConfigFiles.SearchFiles(Root).Select(Path.GetFileName).OrderBy(N => N, StringComparer.Ordinal), Is.EqualTo(new[] { "Other.yaml", "Trip.yaml" }), Culture);
            }
        }

        // ---- Pushover.yaml (v0.7.1's PR 3, D202): until v0.7.1 a search could have the name ----

        private const string SearchText = "displayName: Mine\ncampgroundID: '232445'\nautoRun: true\n";

        // the content decides, and what can't be told apart stays what it was: a search
        [TestCase("enabled: true\nappToken: a\nuserKey: b\n", false)]
        [TestCase("enabled: false\n", false)]
        [TestCase("# my notes: displayName\n", false)]
        [TestCase("", false)]
        [TestCase("appToken: [a\n", false)]
        [TestCase("notes:\n  displayName: Mine\n", false)]
        [TestCase(SearchText, true)]
        [TestCase("autoRun: false\n", true)]
        [TestCase("enabled: true\nappToken: a\ndisplayName: Mine\n", true)]
        [TestCase("displayName: Mine\nsearchDates: [2026-12-16\n", true)]
        [TestCase("\"displayName: Mine\n", true)]
        public void AFileNamedPushoverYaml_IsWhatItsContentSays(string Text, bool Search)
        {
            string Mine = Path.Join(Root, "Pushover.yaml");
            File.WriteAllText(Mine, Text);
            File.WriteAllText(Path.Join(Root, "Trip.yaml"), SearchText);
            byte[] Before = File.ReadAllBytes(Mine);
            Assert.That(ConfigFiles.KindOf(Mine), Is.EqualTo(Search ? ConfigFileKind.Search : ConfigFileKind.Pushover));
            Assert.That(ConfigFiles.NameIsTaken(Root, "Pushover.yaml"), Is.EqualTo(Search));
            Assert.That(ConfigFiles.SearchFiles(Root).Select(Path.GetFileName), Is.EquivalentTo(Search ? new[] { "Pushover.yaml", "Trip.yaml" } : new[] { "Trip.yaml" }));
            Assert.That(CurrentConfiguration.SearchFileCount(Root), Is.EqualTo(Search ? 2 : 1));
            Assert.That(File.ReadAllBytes(Mine), Is.EqualTo(Before));
        }

        // a file too large to read, or held by another program, is left to the searches' loader, which says it
        [Test]
        public void APushoverYamlThatCantBeRead_StaysASearch_AndAMissingOneIsNone()
        {
            Assert.That((ConfigFiles.NameIsTaken(Root, "Pushover.yaml"), ConfigFiles.KindOf(Path.Join(Root, "Pushover.yaml"))), Is.EqualTo((false, ConfigFileKind.Pushover)));
            File.WriteAllText(Path.Join(Root, "Pushover.yaml"), "# " + new string('x', (int)ConfigFileReplace.MaxBytes));
            Assert.That(ConfigFiles.NameIsTaken(Root, "Pushover.yaml"), Is.True);
            File.WriteAllText(Path.Join(Root, "Pushover.yaml"), SearchText);
            using (new FileStream(Path.Join(Root, "Pushover.yaml"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                Assert.That(ConfigFiles.NameIsTaken(Root, "Pushover.yaml"), Is.True);
            }
        }

        // the name in another case: the same file on a case-insensitive file system, another one elsewhere
        [Test]
        public void ASearchWithTheNameInAnotherCase_StaysASearch()
        {
            File.WriteAllText(Path.Join(Root, "PUSHOVER.yaml"), SearchText);
            Assert.That(ConfigFiles.SortedSearchFileNames(Root), Is.EqualTo(new[] { "PUSHOVER.yaml" }));
            Assert.That(ConfigFiles.NameIsTaken(Root, "Pushover.yaml"), Is.EqualTo(File.Exists(Path.Join(Root, "Pushover.yaml"))));
        }

        // what the settings' editing session does with each: a search is never shown, written, renamed or backed up as
        // Pushover's settings; a new file is written only when the name is free
        [Test]
        public void PushoversEditingSession_NeverTouchesASearch_AndCreatesOnlyWhereTheNameIsFree()
        {
            string Mine = Path.Join(Root, "Pushover.yaml");
            File.WriteAllText(Mine, SearchText);
            byte[] Before = File.ReadAllBytes(Mine);
            var Taken = new ConfigEditSession<PushoverConfig>(Root);
            Assert.That((Taken.State, Taken.StateReason), Is.EqualTo((ConfigEditState.ReadOnly, ConfigFiles.NameTakenMessage(ConfigFiles.PushoverFileName))));
            Assert.That(Taken.Save().Succeeded, Is.False);
            Assert.That(Directory.GetFileSystemEntries(Root), Is.EqualTo(new[] { Mine }));
            Assert.That(File.ReadAllBytes(Mine), Is.EqualTo(Before));

            File.Delete(Mine);
            var Free = new ConfigEditSession<PushoverConfig>(Root);
            Free.Set("enabled", true);
            Assert.That(File.Exists(Mine), Is.False, "only Save writes");
            File.WriteAllText(Mine, SearchText);
            Assert.That(Free.Save().Succeeded, Is.False, "a search that took the name meanwhile");
            Assert.That(File.ReadAllBytes(Mine), Is.EqualTo(Before));
            File.Delete(Mine);
            Free = new ConfigEditSession<PushoverConfig>(Root);
            Free.Set("enabled", true);
            Assert.That(Free.Save().Succeeded, Is.True);
            Assert.That(ConfigFiles.KindOf(Mine), Is.EqualTo(ConfigFileKind.Pushover));
            Assert.That(Yaml.PushoverConfigGetConfig(Root)!.Enabled, Is.True);
        }

        [Test]
        public void InTurkish_TheSearchLoader_NeverReadsEmailYamlAsASearch()
        {
            // the email settings under an upper-case name, and one disabled search: before D41 the loader lower-cased
            // "EMAIL.yaml" to "emaıl.yaml" in Turkish and failed on its keys as a search file
            File.WriteAllText(Path.Join(Root, "EMAIL.yaml"), "smtpServer: smtp.example.org\nsmtpPort: 587\n");
            File.WriteAllText(Path.Join(Root, "GENERAL.yaml"), "outputTo: Console\n");
            File.WriteAllText(Path.Join(Root, "Trip.yaml"), "displayName: Trip\nautoRun: false\n");

            foreach (string Culture in Cultures)
            {
                CultureInfo.CurrentCulture = new CultureInfo(Culture);
                Assert.That(Yaml.CampertronConfigGetConfigs(Root), Is.Empty, Culture);
            }
        }

        [Test]
        public void ViewConfig_AndTheFailureMessages_UseTheSameRule()
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
            File.WriteAllText(Path.Join(Root, "EMAIL.yaml"), "smtpServer: x\n");
            File.WriteAllText(Path.Join(Root, "Trip.yaml"), "displayName: Trip\n");
            var Config = new CampertronInternalConfig { ConfigPath = Root, CachePath = Root, GeneralConfig = new GeneralConfig() };

            List<string> Lines = Menu.ViewConfigLines(Config, DateTime.UtcNow, CultureInfo.InvariantCulture).Select(L => L.Text).ToList();
            Assert.That(Lines.Single(L => L.Contains("Searches")), Does.EndWith("1 search file"));

            var Failure = new InvalidOperationException("inner text");
            ConsoleUi.NoteFile(Failure, Path.Join(Root, "EMAIL.yaml"));
            List<string> Described = ConsoleUi.DescribeFailure(Failure);
            Assert.That(Described[2], Is.EqualTo("Fix the file in a text editor or in the GUI (Settings > Campertron > Email.yaml). Don't delete it to start over: Campertron would create an empty one, without your email settings or smtpPasswordFile."), "EMAIL.yaml is Email.yaml");
        }

        [Test]
        public void EveryFormerCaller_UsesTheSharedRule_AndNoneLowerCasesAName()
        {
            const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
            MethodBase[] Callers =
            {
                // the loader's body (since D64 the public method passes its warning and count to an overload; since D73 that one
                // passes them, with WarnDates and EditedText, to this one, which the start and the GUI's check share; since D131
                // it can also give the loaded searches' file names, since D134 a settings transfer's candidate, and since D171 the
                // monitoring's clock for its searches)
                typeof(Yaml).GetMethod(nameof(Yaml.CampertronConfigGetConfigs), All, new[] { typeof(string), typeof(bool), typeof(bool), typeof(Action<string>), typeof(Func<string, string?>), typeof(int).MakeByRefType(), typeof(List<string>), typeof(ConfigCandidate), typeof(Func<DateTime>) })!,
                // View Config's count since D60: CurrentConfiguration, shared with the GUI's Settings > System
                typeof(CurrentConfiguration).GetMethod(nameof(CurrentConfiguration.SearchFileCount), All)!,
                // the body every DescribeFailure overload calls (since D66 the public one passes its secret to it)
                typeof(ConsoleUi).GetMethod(nameof(ConsoleUi.DescribeFailure), All, new[] { typeof(Exception), typeof(IReadOnlyList<string>), typeof(EmailConfig) })!
            };
            Assert.That(YamlDocumentPreservationTests.ReferencedMembers(typeof(Yaml).GetMethod(nameof(Yaml.CampertronConfigGetConfigs), All, new[] { typeof(string), typeof(bool), typeof(bool), typeof(int).MakeByRefType() })!)
                .Count(M => M.Name == nameof(Yaml.CampertronConfigGetConfigs)), Is.EqualTo(1), "D64's overload delegates to the body");
            Assert.That(YamlDocumentPreservationTests.ReferencedMembers(typeof(Menu).GetMethod(nameof(Menu.ViewConfigLines), All)!)
                .Select(M => (M.DeclaringType?.FullName ?? "?") + "::" + M.Name), Does.Contain("CampertronLibrary.function.Base.CurrentConfiguration::Describe"),
                "View Config shows CurrentConfiguration's items");
            foreach (MethodBase Caller in Callers)
            {
                List<string> Called = YamlDocumentPreservationTests.ReferencedMembers(Caller).Select(M => (M.DeclaringType?.FullName ?? "?") + "::" + M.Name).ToList();
                Assert.That(Called.Any(C => C.StartsWith("CampertronLibrary.function.Base.ConfigFiles::", StringComparison.Ordinal)), Is.True, Caller.Name);
                Assert.That(Called.Where(C => C.StartsWith("System.String::ToLower", StringComparison.Ordinal) || C.StartsWith("System.String::ToUpper", StringComparison.Ordinal)), Is.Empty, Caller.Name);
            }
            List<string> ClassifyCalls = YamlDocumentPreservationTests.ReferencedMembers(typeof(ConfigFiles).GetMethod(nameof(ConfigFiles.Classify), All)!)
                .Select(M => (M.DeclaringType?.FullName ?? "?") + "::" + M.Name).ToList();
            Assert.That(ClassifyCalls, Does.Contain("System.String::Equals"));
            Assert.That(ClassifyCalls.Where(C => C.Contains("ToLower") || C.Contains("ToUpper") || C.Contains("CultureInfo")), Is.Empty);
        }
    }
}
