using CampertronLibrary.function.Base;

namespace CampertronUnitTests.function.Base
{
    // Pushover's two credentials (v0.7.1's PR 3, D202, business-rules-settings §53): each from its file, else its variable,
    // else Pushover.yaml, and never from another source, or from the other credential, when the one that applies can't be
    // used (the rule of D66 and D67). The variables are the test's own; every value is made up; no text shows one.
    public class PushoverCredentialsTests
    {
        private string Root = string.Empty;
        private Func<string, string?> Original = null!;
        private readonly Dictionary<string, string> Environment_ = new(StringComparer.Ordinal);
        private readonly List<string> Asked = new();
        private readonly List<string> Values = new();
        private static readonly PushoverCredential[] Both = { PushoverCredential.AppToken, PushoverCredential.UserKey };

        [SetUp]
        public void Setup()
        {
            Root = Path.Join(Path.GetTempPath(), "CampertronPushoverCredentialsTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Root);
            Environment_.Clear();
            Asked.Clear();
            Values.Clear();
            Original = PushoverCredentials.GetEnvironment;
            PushoverCredentials.GetEnvironment = Name =>
            {
                Asked.Add(Name);
                return Environment_.TryGetValue(Name, out string? Value) ? Value : null;
            };
        }

        [TearDown]
        public void TearDown()
        {
            PushoverCredentials.GetEnvironment = Original;
            Directory.Delete(Root, true);
        }

        private string New()
        {
            string Value = PushoverPublishTests.Made();
            Values.Add(Value);
            return Value;
        }

        private string FileWith(string Content, string Name = "secret")
        {
            string FilePath = Path.Join(Root, Name);
            File.WriteAllText(FilePath, Content);
            return FilePath;
        }

        private static PushoverConfig Config(string Text) => Yaml.LoadSettingsText<PushoverConfig>("enabled: true\n" + Text);

        private void AssertNoValue(string Text)
        {
            foreach (string Value in Values)
            {
                Assert.That(Text, Does.Not.Contain(Value));
            }
            Assert.That(Text, Does.Not.Contain(Root));
        }

        [Test]
        public void TheNames_AreTheDocumentedOnes()
        {
            Assert.That(PushoverCredentials.All, Is.EqualTo(Both));
            Assert.That(Both.Select(C => (PushoverCredentials.FileKey(C), PushoverCredentials.Variable(C), PushoverCredentials.Key(C), PushoverCredentials.Words(C))), Is.EqualTo(new[]
            {
                ("appTokenFile", "CAMPERTRON_PUSHOVER_TOKEN", "appToken", "the Pushover application token"),
                ("userKeyFile", "CAMPERTRON_PUSHOVER_USER", "userKey", "the Pushover user key")
            }));
            Assert.That(YamlDocument.ModelKeys(typeof(PushoverConfig)).Keys, Is.EqualTo(new[] { "enabled", "appToken", "appTokenFile", "userKey", "userKeyFile" }));
        }

        [Test]
        public void EachCredential_ComesFromItsFile_ThenItsVariable_ThenPushoverYaml()
        {
            foreach (PushoverCredential Credential in Both)
            {
                (string Key, string FileKey, string Variable) = (PushoverCredentials.Key(Credential), PushoverCredentials.FileKey(Credential), PushoverCredentials.Variable(Credential));
                (string InFile, string InVariable, string InYaml) = (New(), New(), New());
                string TheFile = FileWith(InFile + "\n");
                Environment_[Variable] = InVariable;
                void Is_(string Text, PushoverCredentialSource Source, string Value)
                {
                    PushoverCredentialResult Result = PushoverCredentials.Resolve(Config(Text), Credential);
                    Assert.That((Result.Credential, Result.Source, Result.Value, Result.Problem), Is.EqualTo((Credential, Source, Value, (PushoverCredentialProblem?)null)));
                    AssertNoValue(Result.ToString());
                }
                Is_(Key + ": " + InYaml + "\n" + FileKey + ": '" + TheFile + "'\n", PushoverCredentialSource.File, InFile);
                Is_(Key + ": " + InYaml + "\n", PushoverCredentialSource.Environment, InVariable);
                Environment_.Remove(Variable);
                Is_(Key + ": " + InYaml + "\n", PushoverCredentialSource.PushoverYaml, InYaml);
            }
        }

        // the no-fallback rule: the source that applies is the only one, whatever the others hold
        [Test]
        public void ASourceThatCantBeUsed_IsItsOwnProblem_NeverAnotherSource()
        {
            foreach (PushoverCredential Credential in Both)
            {
                PushoverCredential Other = Both.Single(C => C != Credential);
                (string Key, string FileKey, string Variable) = (PushoverCredentials.Key(Credential), PushoverCredentials.FileKey(Credential), PushoverCredentials.Variable(Credential));
                string Good = New(), OtherGood = New();
                string Rest = PushoverCredentials.Key(Other) + ": " + OtherGood + "\n";
                PushoverCredentialResult Of(string Text) => PushoverCredentials.Resolve(Config(Rest + Text), Credential);
                void Fails(PushoverCredentialResult Result, PushoverCredentialSource Source, PushoverCredentialProblem Problem, SecretFileProblem? InFile = null)
                {
                    Assert.That((Result.Source, Result.Value, Result.Problem, Result.FileProblem), Is.EqualTo((Source, (string?)null, (PushoverCredentialProblem?)Problem, InFile)));
                    List<string> Lines = PushoverCredentials.Describe(Result);
                    Assert.That(Lines, Has.Count.EqualTo(3));
                    Assert.That(Lines[0], Does.StartWith(PushoverCredentials.Words(Credential) + " can't be used: "));
                    Assert.That(Lines[2], Is.EqualTo("Campertron never uses another source when the one configured can't be used (the order is " + FileKey + ", then " + Variable + ", then " + Key + ")."));
                    Assert.That(new PushoverCredentialException(Result).Message, Is.EqualTo(Lines[0]));
                    AssertNoValue(Result + string.Join("\n", Lines));
                }
                Environment_[Variable] = Good;
                string Plain = Key + ": " + Good + "\n";
                Fails(Of(Plain + FileKey + ":\n"), PushoverCredentialSource.File, PushoverCredentialProblem.FileUnusable, SecretFileProblem.PathEmpty);
                Fails(Of(Plain + FileKey + ": relative\n"), PushoverCredentialSource.File, PushoverCredentialProblem.FileUnusable, SecretFileProblem.PathNotAbsolute);
                Fails(Of(Plain + FileKey + ": '" + Path.Join(Root, "absent") + "'\n"), PushoverCredentialSource.File, PushoverCredentialProblem.FileUnusable, SecretFileProblem.Missing);
                Fails(Of(Plain + FileKey + ": '" + FileWith("") + "'\n"), PushoverCredentialSource.File, PushoverCredentialProblem.FileUnusable, SecretFileProblem.Empty);
                Fails(Of(Plain + FileKey + ": '" + FileWith(New() + "\n" + New()) + "'\n"), PushoverCredentialSource.File, PushoverCredentialProblem.FileUnusable, SecretFileProblem.HasLineBreak);
                Fails(Of(Plain + FileKey + ": '" + FileWith(New() + " ") + "'\n"), PushoverCredentialSource.File, PushoverCredentialProblem.Invalid);
                Environment_[Variable] = "";
                Fails(Of(Plain), PushoverCredentialSource.Environment, PushoverCredentialProblem.EnvironmentEmpty);
                Environment_[Variable] = New() + "x";
                Fails(Of(Plain), PushoverCredentialSource.Environment, PushoverCredentialProblem.Invalid);
                Environment_.Remove(Variable);
                // the other credential's variable and value are no source either
                Environment_[PushoverCredentials.Variable(Other)] = New();
                Fails(Of(""), PushoverCredentialSource.PushoverYaml, PushoverCredentialProblem.Missing);
                Fails(Of(Key + ": ''\n"), PushoverCredentialSource.PushoverYaml, PushoverCredentialProblem.Missing);
                Fails(Of(Key + ": " + New()[1..] + "\n"), PushoverCredentialSource.PushoverYaml, PushoverCredentialProblem.Invalid);
                Environment_.Clear();
            }
        }

        [Test]
        public void TheForm_IsThirtyLettersAndDigits()
        {
            string Good = New();
            Assert.That(PushoverCredentials.IsValid(Good), Is.True);
            Assert.That(PushoverCredentials.IsValid(Good.ToUpperInvariant()), Is.True);
            foreach (string? Bad in new[] { null, "", Good[1..], Good + "a", Good[1..] + " ", Good[1..] + "-", Good[1..] + "é", Good[1..] + "\u0661", Good[1..] + "\n", "https://api.pushover.net/abcde1" })
            {
                Assert.That(PushoverCredentials.IsValid(Bad), Is.False, Bad?.Length.ToString());
            }
        }

        // the start reads each source once; every send after it uses what the start read (as the password and ntfy's token)
        [Test]
        public void TheStart_ResolvesBothOnce_AndASendReadsNothingAgain()
        {
            (string Token, string User) = (New(), New());
            string TheFile = FileWith(Token);
            PushoverConfig Pushover = Config("appTokenFile: '" + TheFile + "'\n");
            Environment_[PushoverCredentials.UserKeyVariable] = User;
            Assert.That(PushoverCredentials.Problem(Pushover), Is.Null);
            File.Delete(TheFile);
            Environment_.Clear();
            Asked.Clear();
            Assert.That(Both.Select(C => PushoverCredentials.ForSending(Pushover, C)), Is.EqualTo(new[] { Token, User }));
            Assert.That(Asked, Is.Empty);
        }

        [Test]
        public void AProblem_IsNotKept_AndTheTokenIsSaidFirst()
        {
            PushoverConfig Pushover = Config("");
            Assert.That(PushoverCredentials.Problem(Pushover)!.Credential, Is.EqualTo(PushoverCredential.AppToken));
            Environment_[PushoverCredentials.AppTokenVariable] = New();
            Assert.That(PushoverCredentials.Problem(Pushover)!.Credential, Is.EqualTo(PushoverCredential.UserKey));
            Environment_[PushoverCredentials.UserKeyVariable] = New();
            Assert.That(PushoverCredentials.Problem(Pushover), Is.Null);
            Environment_.Clear();
            Assert.That(Assert.Throws<PushoverCredentialException>(() => PushoverCredentials.ForSending(Config("appToken: " + New() + "\nuserKey: short\n"), PushoverCredential.UserKey))!.Result.Problem,
                Is.EqualTo(PushoverCredentialProblem.Invalid));
        }

        [Test]
        public void TheKnownSecrets_AreWhatWasResolvedAndWhatTheFileHolds_AndAreForgotten()
        {
            (string Token, string User, string Unused) = (New(), New(), New());
            Environment_[PushoverCredentials.AppTokenVariable] = Token;
            PushoverConfig Pushover = Config("appToken: " + Unused + "\nuserKey: " + User + "\n");
            Assert.That(PushoverCredentials.KnownSecrets(Pushover), Is.EquivalentTo(new[] { Unused, User }));
            PushoverCredentials.Problem(Pushover);
            Assert.That(PushoverCredentials.KnownSecrets(Pushover), Is.EquivalentTo(new[] { Token, Unused, User }));
            PushoverCredentials.Drop(Pushover);
            Assert.That(PushoverCredentials.KnownSecrets(Pushover), Is.Empty);
            Assert.That((Pushover.AppToken, Pushover.UserKey, Pushover.ResolvedAppToken, Pushover.ResolvedUserKey), Is.EqualTo(((string?)null, (string?)null, (PushoverCredentialResult?)null, (PushoverCredentialResult?)null)));
            Assert.That(PushoverCredentials.KnownSecrets(null), Is.Empty);
            Assert.That(() => PushoverCredentials.Drop(null), Throws.Nothing);
        }

        // yes or no, never the value (ER-53), and what is asked for is the two names only
        [Test]
        public void WhetherAVariableIsSet_IsYesOrNo()
        {
            Assert.That(Both.Select(PushoverCredentials.VariableIsSet), Is.EqualTo(new[] { false, false }));
            Environment_[PushoverCredentials.UserKeyVariable] = "";
            Assert.That(Both.Select(PushoverCredentials.VariableIsSet), Is.EqualTo(new[] { false, true }));
            Assert.That(Asked.Distinct(), Is.EqualTo(new[] { "CAMPERTRON_PUSHOVER_TOKEN", "CAMPERTRON_PUSHOVER_USER" }));
        }

        // the resolved values are no settings: the serializer and the editor's keys don't have them
        [Test]
        public void TheSettings_AreNeverWrittenWithAResolvedCredential()
        {
            PushoverConfig Pushover = Config("appToken: " + New() + "\n");
            Environment_[PushoverCredentials.UserKeyVariable] = New();
            PushoverCredentials.Problem(Pushover);
            string Written = new YamlDotNet.Serialization.SerializerBuilder().WithNamingConvention(YamlDotNet.Serialization.NamingConventions.CamelCaseNamingConvention.Instance).Build().Serialize(Pushover);
            Assert.That(Written.ReplaceLineEndings("\n"), Is.EqualTo("enabled: true\nappToken: " + Values[0] + "\n"));
        }
    }
}
