using System.Text.Json;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Flow;

namespace CampertronUnitTests.function.Base
{
    // Webhook.yaml as a settings file (v0.7.2's PR 5, D211, D214, business-rules-settings §58): its defaults, its validation, its
    // optional token's three sources without a fallback, what the monitoring's start refuses, the editing session with its two
    // secrets, a search an earlier version accepted under the file's name, the test notification, and an Export that says it is
    // not in it. Everything in a temporary folder; the address's key and the token are made up, and no text anything gives holds one.
    public class WebhookSettingsTests : ConfigEditTestBase
    {
        private const string Variable = "CAMPERTRON_WEBHOOK_TOKEN";
        private const string SearchText = "displayName: Mine\ncampgroundID: '232447'\nautoRun: true\nsearchBy: DaysOut\nsearchValue: 30\n";
        private string Webhook => Path.Join(Folder, "Webhook.yaml");
        private string Token = string.Empty, Key = string.Empty;
        private readonly Dictionary<string, string> Environment_ = new(StringComparer.Ordinal);
        private Func<string, string?> OriginalEnvironment = null!;
        private Func<HttpMessageHandler> OriginalHandler = null!;

        [SetUp]
        public void Seams()
        {
            (Token, Key) = (WebhookPublishTests.Made(), WebhookPublishTests.Made("key-"));
            Environment_.Clear();
            (OriginalEnvironment, OriginalHandler) = (BearerTokens.GetEnvironment, WebhookPublisher.CreateHandler);
            BearerTokens.GetEnvironment = Name => Environment_.TryGetValue(Name, out string? Value) ? Value : null;
            WebhookPublisher.CreateHandler = () => throw new AssertionException("nothing is to be sent");
        }

        [TearDown]
        public void Restore() => (BearerTokens.GetEnvironment, WebhookPublisher.CreateHandler) = (OriginalEnvironment, OriginalHandler);

        private string Url => "https://hooks.example.invalid/in/" + Key;
        private string Good(bool Enabled = true, string More = "") => "enabled: " + (Enabled ? "true" : "false") + "\nurl: " + Url + "\n" + More;
        private ConfigEditSession<WebhookConfig> Open() => new ConfigEditSession<WebhookConfig>(Folder, () => Now);
        private static List<(ConfigCode Code, ConfigSeverity Severity, string? Key)> Of(IEnumerable<ConfigDiagnostic> Found) => Found.Select(D => (D.Code, D.Severity, D.Key)).ToList();
        private void AssertNoValue(string Text) => Assert.That(Text, Does.Not.Contain(Token).And.Not.Contain(Key).And.Not.Contain("hooks.example").And.Not.Contain(Folder));
        private List<ConfigDiagnostic> Start(OutputType Output = OutputType.Notifications) => ConfigValidation.MonitoringStartErrors(Folder, Output, Now);

        // ---- the defaults and the validation ----

        [Test]
        public void WithoutTheFile_OrWithoutEnabled_TheWebhookIsOff_AndNothingIsCreated()
        {
            Assert.That(Yaml.WebhookConfigGetConfig(Folder), Is.Null);
            Assert.That(Directory.GetFileSystemEntries(Folder), Is.Empty);
            Assert.That(YamlDocument.ModelKeys(typeof(WebhookConfig)).Keys, Is.EquivalentTo(new[] { "enabled", "url", "tokenFile", "token", "timeoutSeconds" }));
            Write(Webhook, "url: " + Url + "\n");
            WebhookConfig Read = Yaml.WebhookConfigGetConfig(Folder)!;
            Assert.That((Read.Enabled, Read.TimeoutSeconds, Read.Token, Read.TokenFileWritten), Is.EqualTo((false, 30, (string?)null, false)));
        }

        [TestCase("", null, null)]
        [TestCase("url: ''\n", ConfigCode.WebhookUrlMissing, ConfigSeverity.Error)]
        [TestCase("url: hooks.example.invalid/x\n", ConfigCode.WebhookUrlInvalid, ConfigSeverity.Error)]
        [TestCase("url: https://u:p@hooks.example.invalid\n", ConfigCode.WebhookUrlInvalid, ConfigSeverity.Error)]
        [TestCase("url: https://hooks.example.invalid/x#y\n", ConfigCode.WebhookUrlInvalid, ConfigSeverity.Error)]
        [TestCase("url: http://hooks.example.invalid/x?y=1\n", ConfigCode.WebhookUrlNotHttps, ConfigSeverity.Warning)]
        [TestCase("timeoutSeconds: 0\n", ConfigCode.WebhookTimeoutOutOfRange, ConfigSeverity.Error)]
        [TestCase("timeoutSeconds: 121\n", ConfigCode.WebhookTimeoutOutOfRange, ConfigSeverity.Error)]
        [TestCase("timeoutSeconds: 1\n", null, null)]
        [TestCase("timeoutSeconds: 120\n", null, null)]
        public void EachValue_IsJudgedByItsOwnRule(string Line, object? Code, object? Severity)
        {
            string Name = Line.Split(':')[0];
            string Text = string.Concat(Good().Split('\n', StringSplitOptions.RemoveEmptyEntries).Where(L => Line.Length == 0 || !L.StartsWith(Name + ":")).Select(L => L + "\n")) + Line;
            List<ConfigDiagnostic> Found = ConfigValidation.ValidateWebhook(Text);
            AssertNoValue(string.Join("\n", Found));
            Assert.That(Of(Found), Is.EqualTo(Code == null ? Array.Empty<(ConfigCode, ConfigSeverity, string?)>() : new[] { ((ConfigCode)Code, (ConfigSeverity)Severity!, (string?)Name) }));
            // the start refuses exactly what is an error
            Write(Webhook, Text);
            Assert.That(Start().Select(D => D.Code), Is.EqualTo(Equals(Severity, ConfigSeverity.Error) ? new[] { (ConfigCode)Code! } : Array.Empty<ConfigCode>()));
        }

        [Test]
        public void AFileThatIsOff_SaysSo_AndNeedsNoAddressYet()
        {
            Assert.That(Of(ConfigValidation.ValidateWebhook(Good(false))), Is.EqualTo(new[] { (ConfigCode.WebhookDisabled, ConfigSeverity.Info, (string?)"enabled") }));
            Assert.That(ConfigValidation.ValidateWebhook("enabled: false\n").Select(D => D.Severity), Has.None.EqualTo(ConfigSeverity.Error));
            Assert.That(Of(ConfigValidation.ValidateWebhook("# off\n")), Is.EqualTo(new[] { (ConfigCode.Empty, ConfigSeverity.Warning, (string?)null) }));
        }

        [Test]
        public void TheToken_IsOptional_AndJudgedByItsOwnKeys_WithoutOpeningItsFileOrAVariable()
        {
            BearerTokens.GetEnvironment = Name => throw new AssertionException("the settings' rules read no variable");
            List<(ConfigCode, ConfigSeverity, string?)> Found(string Text)
            {
                List<ConfigDiagnostic> All = ConfigValidation.ValidateWebhook(Good(More: Text));
                AssertNoValue(string.Join("\n", All));
                return Of(All);
            }
            Assert.That(Found(""), Is.Empty, "no token is no problem");
            Assert.That(Found("token: 'a b'\n"), Is.EqualTo(new[] { (ConfigCode.BearerTokenInvalid, ConfigSeverity.Error, (string?)"token") }));
            Assert.That(Found("tokenFile:\n"), Is.EqualTo(new[] { (ConfigCode.BearerTokenFilePathEmpty, ConfigSeverity.Error, (string?)"tokenFile") }));
            Assert.That(Found("tokenFile: secret\n"), Is.EqualTo(new[] { (ConfigCode.BearerTokenFilePathNotAbsolute, ConfigSeverity.Error, (string?)"tokenFile") }));
            Assert.That(Found("token: " + Token + "\ntokenFile: '" + Path.Join(Folder, "absent") + "'\n"), Is.EqualTo(new[] { (ConfigCode.BearerTokenFileSet, ConfigSeverity.Info, (string?)"tokenFile"), (ConfigCode.BearerTokenNotUsed, ConfigSeverity.Warning, (string?)"token") }));
        }

        [Test]
        public void AFileThatCantBeUsed_IsSaidWithoutAnyOfItsText()
        {
            foreach ((string Text, ConfigCode Code) in new[]
            {
                (Good() + Token + ": x\n", ConfigCode.UnknownKey), ("enabled: " + Token + "\n", ConfigCode.InvalidBoolean), ("url: [" + Url + "]\n", ConfigCode.NotAScalar), (Good() + "\t" + Token + "\n", ConfigCode.Malformed)
            })
            {
                List<ConfigDiagnostic> Found = ConfigValidation.ValidateWebhook(Text);
                Assert.That(Found.Select(D => D.Code), Does.Contain(Code), Code.ToString());
                Write(Webhook, Text);
                Exception Refused = Assert.Catch(() => Yaml.WebhookConfigGetConfig(Folder))!;
                string Report = string.Join("\n", ConsoleUi.DescribeFailure(Refused));
                Assert.That(Report, Does.Contain("Webhook.yaml").And.Contain("don't delete the file"));
                AssertNoValue((string.Join("\n", Found.Select(D => D + " " + D.Key)) + Everything(Open()) + Report).Replace(Folder, ""));
            }
        }

        // ---- the token's sources ----

        [Test]
        public void TheToken_ComesFromItsFile_ThenItsVariable_ThenWebhookYaml_OrIsNone()
        {
            WebhookConfig With(string Text) => Yaml.LoadSettingsText<WebhookConfig>(Good(More: Text));
            string Secret = Path.Join(Folder, "webhook.token"), FromFile = WebhookPublishTests.Made(), FromVariable = WebhookPublishTests.Made();
            Write(Secret, FromFile + "\n");
            string FileLine = "tokenFile: '" + Secret + "'\n", Line = "token: " + Token + "\n";
            (BearerTokenSource, string?, bool) Of_(BearerTokenResult R) => (R.Source, R.Value, R.Succeeded);
            Assert.That(Of_(BearerTokens.Resolve(With(""))), Is.EqualTo((BearerTokenSource.Settings, (string?)null, true)), "none");
            Assert.That(Of_(BearerTokens.Resolve(With(Line))), Is.EqualTo((BearerTokenSource.Settings, Token, true)));
            Environment_[Variable] = FromVariable;
            Assert.That(Of_(BearerTokens.Resolve(With(Line))), Is.EqualTo((BearerTokenSource.Environment, FromVariable, true)));
            Assert.That(Of_(BearerTokens.Resolve(With(Line + FileLine))), Is.EqualTo((BearerTokenSource.File, FromFile, true)));
            File.Delete(Secret);
            BearerTokenResult Missing = BearerTokens.Resolve(With(Line + FileLine));
            Assert.That((Missing.Succeeded, Missing.Problem, Missing.FileProblem), Is.EqualTo((false, (BearerTokenProblem?)BearerTokenProblem.FileUnusable, (SecretFileProblem?)SecretFileProblem.Missing)));
            AssertNoValue(string.Join("\n", BearerTokens.Describe(Missing)).Replace(Folder, "") + Missing);
            Environment_[Variable] = string.Empty;
            Assert.That(BearerTokens.Resolve(With("")).Problem, Is.EqualTo(BearerTokenProblem.EnvironmentEmpty), "set, so the user wants one");
        }

        // ---- what the start refuses ----

        [Test]
        public void OnlyNotifications_UsesTheWebhook_AndAMissingTokenIsNoProblem()
        {
            Write(Webhook, Good());
            Assert.That(Start(), Is.Empty);
            Assert.That(ConfigValidation.MissingProviderSecrets(Folder, Now), Is.Empty);
            string Secret = Path.Join(Folder, "t");
            Write(Webhook, Good(More: "tokenFile: '" + Secret + "'\n"));
            Assert.That(ConfigValidation.MonitoringSecretFiles(Folder, OutputType.Notifications, Now).Select(F => (F.SettingsFile, F.Key, F.FilePath, F.Kind)), Is.EqualTo(new[] { ("Webhook.yaml", "tokenFile", Secret, "webhook token") }));
            Assert.That(ConfigValidation.MonitoringSecretFiles(Folder, OutputType.Ntfy, Now), Is.Empty);
            Write(Webhook, "enabled: true\nurl: nowhere\n");
            Assert.That(Start().Select(D => (D.FileName, D.Code)), Is.EqualTo(new[] { ("Webhook.yaml", ConfigCode.WebhookUrlInvalid) }));
            Write(Email, "smtpServer: smtp.example.invalid\nsmtpPort: 587\nsmtpUsername: u\nsmtpPassword: p\nsendFromAddress: from@example.invalid\nsendToAddressList:\n- to@example.invalid\n");
            Assert.That(Start(OutputType.Email), Is.Empty, "the older outputs know nothing of it");
            Write(Webhook, "enabled: false\nurl: nowhere\n");
            Assert.That(Start().Select(D => D.Code), Is.EqualTo(new[] { ConfigCode.NoProviderEnabled }), "off is not asked");
        }

        // ---- the editing session ----

        [Test]
        public void AMissingFile_IsANewOne_ThatOnlyASaveCreates_ForItsOwnerOnly()
        {
            ConfigEditSession<WebhookConfig> Session = Open();
            Assert.That((Session.State, Session.IsNew, Session.IsDirty, Session.FileName), Is.EqualTo((ConfigEditState.Editable, true, false, "Webhook.yaml")));
            Assert.That(Messages(Session), Has.Some.Contains("(the webhook off); nothing is written until"));
            Assert.That(File.Exists(Webhook), Is.False);
            Session.Set("url", Url);
            Session.Set("enabled", true);
            Assert.That(Session.Save().Message, Is.EqualTo("Created Webhook.yaml with your settings."));
            Assert.That(Text(Webhook), Is.EqualTo("# Webhook.yaml: notifications of Campertron's unattended monitoring to a webhook.\nenabled: true\nurl: " + Url + "\n"));
            if (!OperatingSystem.IsWindows())
            {
                Assert.That(File.GetUnixFileMode(Webhook), Is.EqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite));
                File.SetUnixFileMode(Webhook, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.OtherRead);
                Assert.That(Messages(Open()), Does.Contain("Other users of this computer may be able to read Webhook.yaml (its permissions allow it), and the webhook's address or token in it can work like a password."));
            }
        }

        // the address as well as the token: many receivers put their key in it
        [Test]
        public void ASaveThatTakesTheAddressOrTheToken_LeavesItInNoBackup()
        {
            string New = WebhookPublishTests.Made();
            foreach ((Action<ConfigEditSession<WebhookConfig>> Edit, string Without, string[] Gone, string[] Kept) in new (Action<ConfigEditSession<WebhookConfig>>, string, string[], string[])[]
            {
                (S => S.Set("token", New), "its webhook token", new[] { Token, New }, new[] { Key }), (S => S.Remove("token"), "its webhook token", new[] { Token }, new[] { Key }),
                (S => S.Set("url", "https://hooks.example.invalid/" + New), "its address", new[] { Key, New }, new[] { Token })
            })
            {
                Write(Webhook, "# mine\n" + Good(More: "token: " + Token + "\n"));
                ConfigEditSession<WebhookConfig> Session = Open();
                Assert.That((Session.SecretKeys, Session.BackupSecretKeys), Is.EqualTo((new[] { "token" }, new[] { "url", "token" })));
                Edit(Session);
                ConfigEditResult Result = Session.Save();
                Assert.That((Result.Succeeded, Result.Message), Is.EqualTo((true, "Saved Webhook.yaml. The previous version is in Webhook.yaml.bak, without " + Without + ".")));
                string Backup = Text(Webhook + ".bak");
                Assert.That((Gone.Any(Backup.Contains), Kept.All(Backup.Contains), Backup.StartsWith("# mine\nenabled: true\n", StringComparison.Ordinal)), Is.EqualTo((false, true, true)));
                File.Delete(Webhook + ".bak");
            }
        }

        // ---- a search that has the file's name already ----

        [Test]
        public void ASearchNamedWebhookYaml_StaysASearch_AndIsNeverReadShownOrWrittenAsSettings()
        {
            Write(Webhook, SearchText);
            byte[] Before = File.ReadAllBytes(Webhook);
            const string Taken = "Webhook.yaml in the settings folder is a search file, and the webhook's settings need that name. The search works as before; to use the webhook, rename the file first. Campertron does not change it.";
            Assert.That((ConfigFiles.KindOf(Webhook), ConfigFiles.NameIsTaken(Folder, "Webhook.yaml"), ConfigFiles.NameIsTaken(Folder, "OpenClaw.yaml")), Is.EqualTo((ConfigFileKind.Search, true, false)));
            Assert.That(ConfigFiles.SortedSearchFileNames(Folder), Is.EqualTo(new[] { "Webhook.yaml" }));
            Assert.That(ConfigFiles.TakenNames(Folder), Is.EqualTo(new[] { Taken }));
            Assert.That(Yaml.WebhookConfigGetConfig(Folder), Is.Null);
            ConfigEditSession<WebhookConfig> Session = Open();
            Assert.That((Session.State, Session.StateReason), Is.EqualTo((ConfigEditState.ReadOnly, (string?)Taken)));
            Assert.That(Session.Save().Succeeded, Is.False);
            Assert.That(Start().Single().Message, Does.StartWith(ConfigValidation.NoProviderMessage).And.EndWith(Taken));
            Assert.That(TestNotification.SendWebhook(Folder, () => Now).Text, Is.EqualTo("Error: the test notification can't be sent: " + Taken));
            Assert.That(ConfigValidation.MonitoringSearchErrors(Folder, OutputType.Notifications, null), Is.Empty, "the monitoring checks it");
            Assert.That(File.ReadAllBytes(Webhook), Is.EqualTo(Before));
            Assert.That(SearchFileName.Check("webhook", out string _), Does.Contain("Webhook.yaml").And.EndWith("choose another name."), "no new search takes the name");
        }

        [Test]
        public void NoKeyOfTheWebhooksSettings_IsASearchs_AndEitherKindIsToldByItsOwn()
        {
            HashSet<string> Searches = YamlDocument.ModelKeys(typeof(CampertronConfig)).Keys.ToHashSet();
            Assert.That(YamlDocument.ModelKeys(typeof(WebhookConfig)).Keys.Where(Searches.Contains), Is.Empty);
            foreach ((string Text, bool Search) in new[] { (Good(), false), ("", false), ("url: [a\n", false), ("# displayName\n", false), (SearchText, true), (Good() + "displayName: Mine\n", true) })
            {
                Assert.That(ConfigFiles.IsSearchText(Text, "Webhook.yaml"), Is.EqualTo(Search));
            }
        }

        // ---- the test notification ----

        private TestNotificationResult SendIt()
        {
            string[] Before = Directory.GetFileSystemEntries(Folder);
            TestNotificationResult Result = TestNotification.SendWebhook(Folder, () => new DateTime(2027, 1, 2, 14, 3, 0));
            Assert.That(Directory.GetFileSystemEntries(Folder), Is.EqualTo(Before), "nothing written");
            AssertNoValue(Result.Text);
            Assert.That(Result.Text, Does.Not.Contain("cnry"));
            return Result;
        }

        [Test]
        public void ATest_IsOneRequest_OnOrOff_ThatSaysItIsATest_WithANewIdEachTime()
        {
            using var Server = new StandInHttpServer(new StandInHttpServer.Reply(StandInHttpServer.Whole("cnry", 202)));
            WebhookPublisher.CreateHandler = OriginalHandler;
            foreach (string Enabled in new[] { "true", "false" })
            {
                Write(Webhook, "enabled: " + Enabled + "\nurl: " + Server.Address + "/in/" + Key + "\n");
                TestNotificationResult Result = SendIt();
                Assert.That((Result.Sent, Result.Text), Is.EqualTo((true, "Info: the webhook answered with success at 14:03. What its receiver does with the notification shows only there: if nothing arrives, look at that program.")));
            }
            JsonElement[] Bodies = Server.Requests.Select(R => JsonDocument.Parse(R.Split("\r\n\r\n", 2)[1]).RootElement).ToArray();
            Assert.That(Bodies.Select(B => B.GetProperty("event").GetString()), Is.EqualTo(new[] { "test", "test" }));
            Assert.That(Bodies.Select(B => B.GetProperty("id").GetString()), Is.Unique.And.All.Match("^[0-9a-f]{32}$"));
            Assert.That(Server.Requests.First(), Does.StartWith("POST /in/" + Key + " HTTP/1.1\r\n").And.Not.Contain("Authorization"), "no token was set up");
        }

        [Test]
        public void ATest_RefusesWhatTheStartWould_AndSaysAReceiversFailure()
        {
            Assert.That(SendIt().Text, Does.StartWith("Error: the test notification can't be sent: Webhook.yaml does not exist yet."));
            foreach ((string Text, string Words) in new[]
            {
                ("# nothing\n", "Webhook.yaml has no settings."), ("enabled: [\n", "Webhook.yaml can't be read."), ("token: " + Token + "\n", "url is empty"),
                (Good(More: "timeoutSeconds: 0\n"), "timeoutSeconds must be from 1 to 120"), (Good(More: "tokenFile: '" + Path.Join(Folder, "absent") + "'\n"), "the webhook token can't be used: ")
            })
            {
                Write(Webhook, Text);
                TestNotificationResult Result = SendIt();
                Assert.That((Result.Sent, Result.Severity), Is.EqualTo((false, "Error")));
                Assert.That(Result.Text, Does.Contain(Words));
            }
            using var Server = new StandInHttpServer(new StandInHttpServer.Reply(StandInHttpServer.Whole("cnry", 404)));
            WebhookPublisher.CreateHandler = OriginalHandler;
            Write(Webhook, "url: " + Server.Address + "/in/" + Key + "\n");
            Assert.That(SendIt().Text, Does.StartWith("Error: the test notification could not be sent: the receiver has nothing at that address (HTTP 404)."));
            Assert.That(Server.Connections, Is.EqualTo(1));
            WebhookConfig Config = Yaml.LoadSettingsText<WebhookConfig>(Good(More: "token: " + Token + "\ntimeoutSeconds: 0\n"));
            TestNotification.SendWebhook(Config, () => Now, default);
            Assert.That((Config.Token, Config.Url), Is.EqualTo(((string?)null, (string?)null)), "both end with the test, however it ends");
        }

        // ---- Export (the package's format 3: TransferExportTests.FormatThree.cs) ----

        [Test]
        public void AnExport_OffersTheWebhooksSettings_ButNotASearchOfTheirName()
        {
            Write(Path.Join(Folder, "Trip.yaml"), SearchText);
            Write(Webhook, Good());
            TransferExportOffer Offer = TransferExport.Offer(Folder);
            Assert.That((Offer.Has(TransferEntryKind.Webhook), Offer.SearchesNotOffered, Offer.Searches), Is.EqualTo((true, Array.Empty<string>(), new[] { "Trip.yaml" })));
            Write(Webhook, SearchText);
            Offer = TransferExport.Offer(Folder);
            Assert.That((Offer.Has(TransferEntryKind.Webhook), Offer.SearchesNotOffered, Offer.Searches), Is.EqualTo((false, new[] { "Webhook.yaml" }, new[] { "Trip.yaml" })), "named once");
            Assert.That(TransferFlowWording.SearchNotOffered("Webhook.yaml"), Is.EqualTo("Webhook.yaml can't be exported: it is a search file with the name of the webhook's settings. Rename it to export it."));
        }
    }
}
