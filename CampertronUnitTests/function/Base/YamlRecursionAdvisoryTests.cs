using System.Reflection;
using CampertronLibrary.function.Base;
using YamlDotNet.Core;

namespace CampertronUnitTests.function.Base
{
    // CVE-2026-142212 (GHSA-r5w3-c3gf-w53h): before 18.1.2, YamlDotNet's representation model hashed a self-aliasing
    // sequence used as a mapping key without end, a stack overflow no handler can catch. Campertron never uses that model;
    // every settings text, search file and imported package's file goes through the bounded scan and the deserializer
    // (Yaml.LoadSettingsText), the validation (ConfigValidation) and the editor (YamlDocument). Each of them is given the
    // advisory's shapes here and must refuse them as an ordinary YAML error or a refusal, with the process still running.
    // In memory only; no file, folder or network is used.
    public class YamlRecursionAdvisoryTests
    {
        // the advisory's shapes: an anchored sequence that holds an alias to itself, used as a mapping key, at the root and
        // under a property, in flow and block style, with an explicit and an implicit key
        internal static readonly string[] Shapes =
        {
            "? &a [*a]\n: x\n",
            "&a [*a]: x\n",
            "? &a\n  - *a\n: x\n",
            "outputTo:\n  ? &a [*a]\n  : x\n",
            "searchName: x\nfilters:\n  &a [*a]: x\n",
            "{&a [*a]: x}\n",
            "? &a [[*a], *a]\n: x\n? *a\n: y\n",
        };

        private static void RefusedByTheLoader<T>(string Text)
        {
            Assert.That(() => Yaml.LoadSettingsText<T>(Text), Throws.InstanceOf<YamlException>().Or.InstanceOf<Yaml.SettingsLimitException>(),
                typeof(T).Name + ": " + Text);
        }

        [TestCaseSource(nameof(Shapes))]
        public void EveryLoader_RefusesTheAdvisorysDocument_AsAnOrdinaryYamlError(string Text)
        {
            RefusedByTheLoader<GeneralConfig>(Text);
            RefusedByTheLoader<EmailConfig>(Text);
            RefusedByTheLoader<NtfyConfig>(Text);
            RefusedByTheLoader<PushoverConfig>(Text);
            RefusedByTheLoader<WebConfig>(Text);
            RefusedByTheLoader<CampertronConfig>(Text);
        }

        [TestCaseSource(nameof(Shapes))]
        public void TheValidationAndTheEditor_RefuseTheAdvisorysDocument_WithoutThrowing(string Text)
        {
            DateTime Now = new DateTime(2026, 12, 22, 12, 0, 0, DateTimeKind.Local);
            foreach ((string Name, List<ConfigDiagnostic> Found) in new[]
            {
                ("General.yaml", ConfigValidation.ValidateGeneral(Text, Now)),
                ("Email.yaml", ConfigValidation.ValidateEmail(Text, true)),
                ("Ntfy.yaml", ConfigValidation.ValidateNtfy(Text, true)),
                ("Pushover.yaml", ConfigValidation.ValidatePushover(Text)),
                ("Web.yaml", ConfigValidation.ValidateWeb(Text)),
                ("a search file", ConfigValidation.ValidateSearch(Text, "Search.yaml", Now)),
            })
            {
                Assert.That(Found.Any(D => D.Severity == ConfigSeverity.Error), Is.True, Name + " is refused: " + Text);
            }
            Assert.That(() => YamlDocument.Analyze(Text), Throws.Nothing, "the editor reads it without throwing; the validation above refuses it");
            Assert.That(() => Yaml.TopLevelKeys(Text, out bool _), Throws.Nothing, "naming its top-level keys stays safe");
            Assert.That(() => ConfigFiles.IsSearchText(Text, "Pushover.yaml"), Throws.Nothing, "telling a search from settings stays safe");
        }

        [Test]
        public void TheProjectUsesAFixedYamlDotNet_AndNoRepresentationModel()
        {
            // the package's version (the assembly's own is its major version only, 16.0.0.0 for 16.3.0)
            string Informational = typeof(YamlException).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
            System.Text.RegularExpressions.Match Number = System.Text.RegularExpressions.Regex.Match(Informational, @"^(\d+)\.(\d+)\.(\d+)");
            Assert.That(Number.Success, Is.True, Informational);
            var Library = new System.Version(int.Parse(Number.Groups[1].Value), int.Parse(Number.Groups[2].Value), int.Parse(Number.Groups[3].Value));
            Assert.That(Library, Is.GreaterThanOrEqualTo(new System.Version(18, 1, 2)), "CVE-2026-142212 is corrected in 18.1.2 (" + Informational + ")");
            string Root = DocumentationTests.RepositoryRoot();
            foreach (string Project in new[] { "CampertronLibrary", "CampertronConsole", "CampertronGUI", "CampertronWeb" })
            {
                foreach (string Source in Directory.GetFiles(Path.Join(Root, Project), "*.cs", SearchOption.AllDirectories)
                    .Where(F => !F.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) && !F.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar)))
                {
                    Assert.That(File.ReadAllText(Source), Does.Not.Contain("YamlDotNet.RepresentationModel").And.Not.Contain("YamlStream"), Path.GetRelativePath(Root, Source));
                }
            }
        }
    }
}
