using CampertronLibrary.function.Base;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Flow;

namespace CampertronUnitTests.function.Base
{
    // OpenClaw.yaml as a settings file (v0.7.2's PR 3, D211, business-rules-settings §56): its defaults, its validation, its
    // token's three sources without a fallback, what the monitoring's start refuses, the editing session with its secret, a
    // search an earlier version accepted under the file's name, the test notification, and an Export that says it is not in
    // it. Everything in a temporary folder; every token is made up, and no text anything gives holds one.
    public class OpenClawSettingsTests : ConfigEditTestBase
    {
        private const string Variable = "CAMPERTRON_OPENCLAW_TOKEN";
        private const string SearchText = "displayName: Mine\ncampgroundID: '232445'\nautoRun: true\nsearchBy: DaysOut\nsearchValue: 30\n";
        private string OpenClaw => Path.Join(Folder, "OpenClaw.yaml");
        private string Token = string.Empty;
        private readonly Dictionary<string, string> Environment_ = new(StringComparer.Ordinal);
        private Func<string, string?> OriginalEnvironment = null!;
        private Func<HttpMessageHandler> OriginalHandler = null!;

        [SetUp]
        public void Seams()
        {
            Token = OpenClawPublishTests.Made();
            Environment_.Clear();
            OriginalEnvironment = BearerTokens.GetEnvironment;
            OriginalHandler = OpenClawPublisher.CreateHandler;
            BearerTokens.GetEnvironment = Name => Environment_.TryGetValue(Name, out string? Value) ? Value : null;
            OpenClawPublisher.CreateHandler = () => throw new AssertionException("nothing is to be sent");
        }

        [TearDown]
        public void Restore()
        {
            BearerTokens.GetEnvironment = OriginalEnvironment;
            OpenClawPublisher.CreateHandler = OriginalHandler;
        }

        private string Good(bool Enabled = true, string More = "") => "enabled: " + (Enabled ? "true" : "false") + "\nserver: https://claw.example.invalid\ntoken: " + Token + "\n" + More;
        private ConfigEditSession<OpenClawConfig> Open() => new ConfigEditSession<OpenClawConfig>(Folder, () => Now);
        private static List<(ConfigCode Code, ConfigSeverity Severity, string? Key)> Of(IEnumerable<ConfigDiagnostic> Found) => Found.Select(D => (D.Code, D.Severity, D.Key)).ToList();
        private void AssertNoValue(string Text) => Assert.That(Text, Does.Not.Contain(Token).And.Not.Contain(Folder));
        private List<ConfigDiagnostic> Start(OutputType Output = OutputType.Notifications) => ConfigValidation.MonitoringStartErrors(Folder, Output, Now);

        // ---- the defaults and the validation ----

        [Test]
        public void WithoutTheFile_OrWithoutEnabled_OpenClawIsOff_AndNothingIsCreated()
        {
            Assert.That(Yaml.OpenClawConfigGetConfig(Folder), Is.Null);
            Assert.That(Directory.GetFileSystemEntries(Folder), Is.Empty);
            Assert.That(YamlDocument.ModelKeys(typeof(OpenClawConfig)).Keys, Is.EquivalentTo(new[] { "enabled", "server", "hooksPath", "mode", "agentId", "tokenFile", "token", "timeoutSeconds" }));
            Write(OpenClaw, "server: https://claw.example.invalid\n");
            OpenClawConfig Read = Yaml.OpenClawConfigGetConfig(Folder)!;
            Assert.That((Read.Enabled, Read.Mode, Read.TimeoutSeconds, Read.EffectiveHooksPath, Read.AgentId, Read.TokenFileWritten), Is.EqualTo((false, OpenClawMode.Agent, 30, "/hooks", (string?)null, false)));
            Write(OpenClaw, Good(More: "mode: wake\n"));
            Assert.That(Yaml.OpenClawConfigGetConfig(Folder)!.Mode, Is.EqualTo(OpenClawMode.Wake), "as every other choice, in any case");
        }

        [TestCase("", null, null)]
        [TestCase("server: ''\n", ConfigCode.OpenClawServerMissing, ConfigSeverity.Error)]
        [TestCase("server: claw\n", ConfigCode.OpenClawServerInvalid, ConfigSeverity.Error)]
        [TestCase("server: https://claw.example.invalid/hooks\n", ConfigCode.OpenClawServerInvalid, ConfigSeverity.Error)]
        [TestCase("server: https://u:p@claw.example.invalid\n", ConfigCode.OpenClawServerInvalid, ConfigSeverity.Error)]
        [TestCase("server: http://claw.example.invalid\n", ConfigCode.OpenClawServerNotHttps, ConfigSeverity.Warning)]
        [TestCase("hooksPath: /\n", ConfigCode.OpenClawHooksPathInvalid, ConfigSeverity.Error)]
        [TestCase("hooksPath: ''\n", ConfigCode.OpenClawHooksPathInvalid, ConfigSeverity.Error)]
        [TestCase("mode: 7\n", ConfigCode.InvalidChoice, ConfigSeverity.Error)]
        [TestCase("mode: nonsense\n", ConfigCode.InvalidChoice, ConfigSeverity.Error)]
        [TestCase("agentId: two words\n", ConfigCode.OpenClawAgentInvalid, ConfigSeverity.Error)]
        [TestCase("agentId: ''\n", null, null)]
        [TestCase("timeoutSeconds: 0\n", ConfigCode.OpenClawTimeoutOutOfRange, ConfigSeverity.Error)]
        [TestCase("timeoutSeconds: 121\n", ConfigCode.OpenClawTimeoutOutOfRange, ConfigSeverity.Error)]
        [TestCase("timeoutSeconds: 120\n", null, null)]
        [TestCase("timeoutSeconds: 20\n", null, null)]
        [TestCase("timeoutSeconds: 19\n", ConfigCode.OpenClawTimeoutShort, ConfigSeverity.Warning)]
        public void EachValue_IsJudgedByItsOwnRule(string Line, object? Code, object? Severity)
        {
            string Key = Line.Split(':')[0];
            string Text = string.Concat(Good().Split('\n', StringSplitOptions.RemoveEmptyEntries).Where(L => Line.Length == 0 || !L.StartsWith(Key + ":")).Select(L => L + "\n")) + Line;
            List<ConfigDiagnostic> Found = ConfigValidation.ValidateOpenClaw(Text);
            AssertNoValue(string.Join("\n", Found));
            Assert.That(Of(Found), Is.EqualTo(Code == null ? Array.Empty<(ConfigCode, ConfigSeverity, string?)>() : new[] { ((ConfigCode)Code, (ConfigSeverity)Severity!, (string?)Key) }));
            // the start refuses exactly what is an error
            Write(OpenClaw, Text);
            Assert.That(Start().Select(D => D.Code), Is.EqualTo(Equals(Severity, ConfigSeverity.Error) ? new[] { (ConfigCode)Code! } : Array.Empty<ConfigCode>()));
        }

        [Test]
        public void AFileThatIsOff_SaysSo_AndNeedsNoServerYet()
        {
            Assert.That(Of(ConfigValidation.ValidateOpenClaw(Good(false))), Is.EqualTo(new[] { (ConfigCode.OpenClawDisabled, ConfigSeverity.Info, (string?)"enabled") }));
            Assert.That(ConfigValidation.ValidateOpenClaw("enabled: false\n").Select(D => D.Severity), Has.None.EqualTo(ConfigSeverity.Error));
            Assert.That(Of(ConfigValidation.ValidateOpenClaw("# off\n")), Is.EqualTo(new[] { (ConfigCode.Empty, ConfigSeverity.Warning, (string?)null) }));
        }

        [Test]
        public void TheToken_IsJudgedByItsOwnKeys_WithoutOpeningItsFileOrAVariable()
        {
            BearerTokens.GetEnvironment = Name => throw new AssertionException("the settings' rules read no variable");
            string Absent = Path.Join(Folder, "absent");
            List<(ConfigCode, ConfigSeverity, string?)> Found(string Text)
            {
                List<ConfigDiagnostic> All = ConfigValidation.ValidateOpenClaw("enabled: true\nserver: https://claw.example.invalid\n" + Text);
                AssertNoValue(string.Join("\n", All));
                return Of(All);
            }
            Assert.That(Found(""), Is.EqualTo(new[] { (ConfigCode.BearerTokenMissing, ConfigSeverity.Warning, (string?)"token") }), "its variable may give it");
            Assert.That(Found("token: 'a b'\n"), Is.EqualTo(new[] { (ConfigCode.BearerTokenInvalid, ConfigSeverity.Error, (string?)"token") }));
            Assert.That(Found("tokenFile:\n"), Is.EqualTo(new[] { (ConfigCode.BearerTokenFilePathEmpty, ConfigSeverity.Error, (string?)"tokenFile") }));
            Assert.That(Found("tokenFile: secret\n"), Is.EqualTo(new[] { (ConfigCode.BearerTokenFilePathNotAbsolute, ConfigSeverity.Error, (string?)"tokenFile") }));
            Assert.That(Found("token: " + Token + "\ntokenFile: '" + Absent + "'\n"), Is.EqualTo(new[] { (ConfigCode.BearerTokenFileSet, ConfigSeverity.Info, (string?)"tokenFile"), (ConfigCode.BearerTokenNotUsed, ConfigSeverity.Warning, (string?)"token") }));
        }

        [Test]
        public void AFileThatCantBeUsed_IsSaidWithoutAnyOfItsText()
        {
            foreach ((string Text, ConfigCode Code) in new[]
            {
                (Good() + Token + ": x\n", ConfigCode.UnknownKey), ("enabled: " + Token + "\n", ConfigCode.InvalidBoolean), ("token: [" + Token + "]\n", ConfigCode.NotAScalar),
                (Good() + "\t" + Token + "\n", ConfigCode.Malformed), (Good(More: "mode: " + Token + "\n"), ConfigCode.InvalidChoice)
            })
            {
                List<ConfigDiagnostic> Found = ConfigValidation.ValidateOpenClaw(Text);
                Assert.That(Found.Select(D => D.Code), Does.Contain(Code), Code.ToString());
                Write(OpenClaw, Text);
                Exception Refused = Assert.Catch(() => Yaml.OpenClawConfigGetConfig(Folder))!;
                string Report = string.Join("\n", ConsoleUi.DescribeFailure(Refused));
                Assert.That(Report, Does.Contain("OpenClaw.yaml").And.Contain("don't delete the file"));
                AssertNoValue((string.Join("\n", Found.Select(D => D + " " + D.Key)) + Everything(Open()) + Report).Replace(Folder, ""));
            }
        }

        // ---- the token's sources ----

        private OpenClawConfig With(string Text) => Yaml.LoadSettingsText<OpenClawConfig>("enabled: true\nserver: https://claw.example.invalid\n" + Text);

        [Test]
        public void TheToken_ComesFromItsFile_ThenItsVariable_ThenOpenClawYaml_AndNeverFromAnotherThen()
        {
            string Secret = Path.Join(Folder, "hook.token"), FromFile = OpenClawPublishTests.Made(), FromVariable = OpenClawPublishTests.Made();
            Write(Secret, FromFile + "\n");
            string FileLine = "tokenFile: '" + Secret + "'\n", Line = "token: " + Token + "\n";
            (BearerTokenSource, string?) Of_(BearerTokenResult R) => (R.Source, R.Value);
            Assert.That(Of_(BearerTokens.Resolve(With(Line))), Is.EqualTo((BearerTokenSource.Settings, Token)));
            Environment_[Variable] = FromVariable;
            Assert.That(Of_(BearerTokens.Resolve(With(Line))), Is.EqualTo((BearerTokenSource.Environment, FromVariable)));
            Assert.That(Of_(BearerTokens.Resolve(With(Line + FileLine))), Is.EqualTo((BearerTokenSource.File, FromFile)));

            void Fails(string Text, BearerTokenProblem Problem, SecretFileProblem? FileProblem = null)
            {
                BearerTokenResult Result = BearerTokens.Resolve(With(Text));
                Assert.That((Result.Succeeded, Result.Value, Result.Problem, Result.FileProblem), Is.EqualTo((false, (string?)null, (BearerTokenProblem?)Problem, FileProblem)), Text);
                string Said = string.Join("\n", BearerTokens.Describe(Result)) + Result + new BearerTokenException(Result);
                AssertNoValue(Said);
                Assert.That(Said, Does.Not.Contain(FromVariable).And.Not.Contain(FromFile).And.Contain("hook token"));
            }
            File.Delete(Secret);
            Fails(Line + FileLine, BearerTokenProblem.FileUnusable, SecretFileProblem.Missing);
            Write(Secret, "two words");
            Fails(Line + FileLine, BearerTokenProblem.Invalid);
            Fails(Line + "tokenFile:\n", BearerTokenProblem.FileUnusable, SecretFileProblem.PathEmpty);
            Environment_[Variable] = string.Empty;
            Fails(Line, BearerTokenProblem.EnvironmentEmpty);
            Environment_[Variable] = "é" + FromVariable;
            Fails(Line, BearerTokenProblem.Invalid);
            Environment_.Clear();
            Fails("", BearerTokenProblem.Missing);
        }

        [Test]
        public void AStart_ResolvesItOnce_AndForgetsItAfterwards()
        {
            string Secret = Path.Join(Folder, "hook.token");
            Write(Secret, Token);
            OpenClawConfig Config = With("token: old-" + Token + "\ntokenFile: '" + Secret + "'\n");
            Assert.That(BearerTokens.ResolveOnce(Config).Succeeded, Is.True);
            File.Delete(Secret);
            Assert.That(BearerTokens.ForSending(Config), Is.EqualTo(Token), "the start's, read once");
            Assert.That(BearerTokens.KnownSecrets(Config), Is.EqualTo(new[] { Token, "old-" + Token }), "both hidden in a report");
            BearerTokens.Drop(Config);
            Assert.That((BearerTokens.KnownSecrets(Config).Count, Config.ResolvedToken), Is.EqualTo((0, (BearerTokenResult?)null)));
            Assert.That(() => BearerTokens.Drop(null), Throws.Nothing);
        }

        // ---- what the start refuses ----

        [Test]
        public void OnlyNotifications_UsesOpenClaw()
        {
            Write(OpenClaw, Good());
            Assert.That(Start(), Is.Empty);
            Write(OpenClaw, "enabled: true\nserver: nowhere\n");
            Assert.That(Start().Select(D => (D.FileName, D.Code)), Is.EqualTo(new[] { ("OpenClaw.yaml", ConfigCode.OpenClawServerInvalid) }));
            Write(Email, "smtpServer: smtp.example.invalid\nsmtpPort: 587\nsmtpUsername: u\nsmtpPassword: p\nsendFromAddress: from@example.invalid\nsendToAddressList:\n- to@example.invalid\n");
            Assert.That(Start(OutputType.Email), Is.Empty, "the older outputs know nothing of it");
            Write(OpenClaw, "enabled: false\nserver: nowhere\n");
            Assert.That(Start().Select(D => D.Code), Is.EqualTo(new[] { ConfigCode.NoProviderEnabled }), "off is not asked");
        }

        [Test]
        public void AMissingToken_IsKnownBeforeAStart_UnlessItsVariableIsSet()
        {
            Write(OpenClaw, "enabled: true\nserver: https://claw.example.invalid\n");
            Assert.That(ConfigValidation.MissingProviderSecrets(Folder, Now).Select(D => D.Code), Is.EqualTo(new[] { ConfigCode.BearerTokenMissing }));
            Environment_[Variable] = Token;
            Assert.That(ConfigValidation.MissingProviderSecrets(Folder, Now), Is.Empty);
            Environment_.Clear();
            foreach (string Text in new[] { Good(), "enabled: false\n", SearchText })
            {
                Write(OpenClaw, Text);
                Assert.That(ConfigValidation.MissingProviderSecrets(Folder, Now), Is.Empty, Text);
            }
            string Secret = Path.Join(Folder, "t");
            Write(OpenClaw, "enabled: true\nserver: https://claw.example.invalid\ntokenFile: '" + Secret + "'\n");
            Assert.That(ConfigValidation.MonitoringSecretFiles(Folder, OutputType.Notifications, Now).Select(F => (F.SettingsFile, F.Key, F.FilePath, F.Kind)), Is.EqualTo(new[] { ("OpenClaw.yaml", "tokenFile", Secret, "hook token") }));
            Assert.That(ConfigValidation.MonitoringSecretFiles(Folder, OutputType.Ntfy, Now), Is.Empty);
        }

        // ---- the editing session ----

        [Test]
        public void AMissingFile_IsANewOne_ThatOnlyASaveCreates_ForItsOwnerOnly()
        {
            ConfigEditSession<OpenClawConfig> Session = Open();
            Assert.That((Session.State, Session.IsNew, Session.IsDirty, Session.FileName), Is.EqualTo((ConfigEditState.Editable, true, false, "OpenClaw.yaml")));
            Assert.That(Messages(Session), Has.Some.Contains("(OpenClaw off); nothing is written until"));
            Assert.That(File.Exists(OpenClaw), Is.False);
            Session.Set("server", "https://claw.example.invalid");
            Session.Set("token", Token);
            Session.Set("enabled", true);
            AssertNoValue(Everything(Session));
            Assert.That(Session.Save().Message, Is.EqualTo("Created OpenClaw.yaml with your settings."));
            Assert.That(Text(OpenClaw), Is.EqualTo("# OpenClaw.yaml: notifications of Campertron's unattended monitoring to OpenClaw.\nenabled: true\ntoken: " + Token + "\nserver: https://claw.example.invalid\n"));
            Assert.That(Directory.GetFiles(Folder), Is.EqualTo(new[] { OpenClaw }));
            if (!OperatingSystem.IsWindows())
            {
                Assert.That(File.GetUnixFileMode(OpenClaw), Is.EqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite));
                File.SetUnixFileMode(OpenClaw, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.OtherRead);
                Assert.That(Messages(Open()), Does.Contain("Other users of this computer may be able to read OpenClaw.yaml (its permissions allow it), and it stores OpenClaw's hook token as plain text."));
            }
        }

        [Test]
        public void ASaveThatTakesTheToken_LeavesItInNoBackup()
        {
            string New = OpenClawPublishTests.Made();
            foreach (Action<ConfigEditSession<OpenClawConfig>> Edit in new Action<ConfigEditSession<OpenClawConfig>>[] { S => S.Set("token", New), S => S.Set("token", ""), S => S.Remove("token") })
            {
                Write(OpenClaw, "# mine\n" + Good());
                ConfigEditSession<OpenClawConfig> Session = Open();
                Assert.That((Session.SecretKeys, Session.BackupSecretKeys), Is.EqualTo((new[] { "token" }, new[] { "token" })));
                Edit(Session);
                ConfigEditResult Result = Session.Save();
                Assert.That((Result.Succeeded, Result.Message), Is.EqualTo((true, "Saved OpenClaw.yaml. The previous version is in OpenClaw.yaml.bak, without its hook token.")));
                Assert.That(Text(OpenClaw + ".bak"), Does.Not.Contain(Token).And.Not.Contain(New).And.StartWith("# mine\nenabled: true\n"));
                File.Delete(OpenClaw + ".bak");
            }
        }

        // ---- a search that has the file's name already ----

        [Test]
        public void ASearchNamedOpenClawYaml_StaysASearch_AndIsNeverReadShownOrWrittenAsSettings()
        {
            Write(OpenClaw, SearchText);
            byte[] Before = File.ReadAllBytes(OpenClaw);
            const string Taken = "OpenClaw.yaml in the settings folder is a search file, and OpenClaw's settings need that name. The search works as before; to use OpenClaw, rename the file first. Campertron does not change it.";
            Assert.That((ConfigFiles.KindOf(OpenClaw), ConfigFiles.NameIsTaken(Folder, "OpenClaw.yaml"), ConfigFiles.NameIsTaken(Folder, "Pushover.yaml")), Is.EqualTo((ConfigFileKind.Search, true, false)));
            Assert.That(ConfigFiles.SortedSearchFileNames(Folder), Is.EqualTo(new[] { "OpenClaw.yaml" }));
            Assert.That(ConfigFiles.TakenNames(Folder), Is.EqualTo(new[] { Taken }));
            Assert.That(Yaml.OpenClawConfigGetConfig(Folder), Is.Null);
            ConfigEditSession<OpenClawConfig> Session = Open();
            Assert.That((Session.State, Session.StateReason), Is.EqualTo((ConfigEditState.ReadOnly, (string?)Taken)));
            Assert.That(Session.Save().Succeeded, Is.False);
            Assert.That(Start().Single().Message, Does.StartWith(ConfigValidation.NoProviderMessage).And.EndWith(Taken));
            Assert.That(TestNotification.SendOpenClaw(Folder, () => Now).Text, Is.EqualTo("Error: the test notification can't be sent: " + Taken));
            Assert.That(ConfigValidation.MonitoringSearchErrors(Folder, OutputType.Notifications, null), Is.Empty, "the monitoring checks it");
            Assert.That(File.ReadAllBytes(OpenClaw), Is.EqualTo(Before));

            Assert.That(SearchFileName.Check("openclaw", out string _), Does.Contain("OpenClaw.yaml").And.EndWith("choose another name."), "no new search takes the name");
        }

        // the keys decide, so no key of a provider's settings may be a search's: each provider's file would be taken for one
        [Test]
        public void NoKeyOfOpenClawsSettings_IsASearchs_AndEitherKindIsToldByItsOwn()
        {
            HashSet<string> Searches = YamlDocument.ModelKeys(typeof(CampertronConfig)).Keys.ToHashSet();
            Assert.That(YamlDocument.ModelKeys(typeof(OpenClawConfig)).Keys.Where(Searches.Contains), Is.Empty);
            foreach ((string Text, bool Search) in new[] { (Good(), false), ("", false), ("server: [a\n", false), ("# displayName\n", false), (SearchText, true), (Good() + "displayName: Mine\n", true), ("autoRun: false\n", true) })
            {
                Assert.That(ConfigFiles.IsSearchText(Text, "OpenClaw.yaml"), Is.EqualTo(Search), Text);
            }
        }

        // ---- the test notification ----

        private TestNotificationResult SendIt()
        {
            string[] Before = Directory.GetFileSystemEntries(Folder);
            TestNotificationResult Result = TestNotification.SendOpenClaw(Folder, () => new DateTime(2027, 1, 2, 14, 3, 0));
            Assert.That(Directory.GetFileSystemEntries(Folder), Is.EqualTo(Before), "nothing written");
            AssertNoValue(Result.Text);
            Assert.That(Result.Text, Does.Not.Contain("cnry"));
            return Result;
        }

        private static string At(StandInHttpServer Server) => "server: " + Server.Address + "\n";

        [Test]
        public void ATest_IsOneAcceptedRequest_OnOrOff_WithANewKeyEachTime_AndSaysWhatItCantKnow()
        {
            using var Server = new StandInHttpServer(new StandInHttpServer.Reply(StandInHttpServer.Whole("{\"ok\":true,\"runId\":\"cnry\"}")));
            OpenClawPublisher.CreateHandler = OriginalHandler;
            foreach (string Enabled in new[] { "true", "false" })
            {
                Write(OpenClaw, "enabled: " + Enabled + "\n" + At(Server) + "token: " + Token + "\n");
                TestNotificationResult Result = SendIt();
                Assert.That((Result.Sent, Result.Text), Is.EqualTo((true, "Info: OpenClaw accepted the test notification at 14:03. Whether its agent tells you about it shows only there: if it doesn't, look at OpenClaw.")));
            }
            string[] Keys = Server.Requests.Select(R => System.Text.RegularExpressions.Regex.Match(R, "Idempotency-Key: ([0-9a-f]{32})\r\n").Groups[1].Value).ToArray();
            Assert.That(Keys, Has.Length.EqualTo(2).And.Unique.And.None.Empty, "OpenClaw would drop a second test with the first one's key");
            Assert.That(Server.Requests.First(), Does.Contain("{\"message\":\"This is a test of Campertron\\u0027s notifications. Tell your user that it arrived. "));
        }

        [Test]
        public void ATest_RefusesWhatTheStartWould_AndSaysAServersFailure()
        {
            Assert.That(SendIt().Text, Does.StartWith("Error: the test notification can't be sent: OpenClaw.yaml does not exist yet."));
            foreach ((string Text, string Words) in new[]
            {
                ("# nothing\n", "OpenClaw.yaml has no settings."), ("enabled: [\n", "OpenClaw.yaml can't be read."), ("token: " + Token + "\n", "server is empty"),
                ("server: https://claw.example.invalid\n", "the OpenClaw hook token can't be used: there is none."), (Good(More: "timeoutSeconds: 0\n"), "timeoutSeconds must be from 1 to 120")
            })
            {
                Write(OpenClaw, Text);
                TestNotificationResult Result = SendIt();
                Assert.That((Result.Sent, Result.Severity), Is.EqualTo((false, "Error")));
                Assert.That(Result.Text, Does.Contain(Words));
            }
            using var Server = new StandInHttpServer(new StandInHttpServer.Reply(StandInHttpServer.Whole("cnry", 401)));
            OpenClawPublisher.CreateHandler = OriginalHandler;
            Write(OpenClaw, At(Server) + "token: " + Token + "\n");
            Assert.That(SendIt().Text, Does.StartWith("Error: the test notification could not be sent: OpenClaw refused the hook token (HTTP 401)."));
            Assert.That(Server.Connections, Is.EqualTo(1));
            OpenClawConfig Config = With("token: " + Token + "\nhooksPath: /\n");
            TestNotification.SendOpenClaw(Config, () => Now, default);
            Assert.That(Config.Token, Is.Null, "the token ends with the test, however it ends");
        }

        // ---- Export (the package's format 3: TransferExportTests.FormatThree.cs) ----

        [Test]
        public void AnExport_OffersOpenClawsSettings_ButNotASearchOfTheirName()
        {
            Write(Path.Join(Folder, "Trip.yaml"), SearchText);
            Write(OpenClaw, Good());
            TransferExportOffer Offer = TransferExport.Offer(Folder);
            Assert.That((Offer.Has(TransferEntryKind.OpenClaw), Offer.SearchesNotOffered, Offer.Searches), Is.EqualTo((true, Array.Empty<string>(), new[] { "Trip.yaml" })));
            Write(OpenClaw, SearchText);
            Offer = TransferExport.Offer(Folder);
            Assert.That((Offer.Has(TransferEntryKind.OpenClaw), Offer.SearchesNotOffered, Offer.Searches), Is.EqualTo((false, new[] { "OpenClaw.yaml" }, new[] { "Trip.yaml" })), "named once");
            Assert.That(TransferFlowWording.SearchNotOffered("OpenClaw.yaml"), Is.EqualTo("OpenClaw.yaml can't be exported: it is a search file with the name of OpenClaw's settings. Rename it to export it."));
        }
    }
}
