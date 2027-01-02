using CampertronLibrary.function.Base;

namespace CampertronUnitTests.function.Base
{
    // Pushover.yaml as a settings file (v0.7.1's PR 3, D202, business-rules-settings §53): its defaults, its validation, what the
    // monitoring's start refuses for outputTo: Notifications, Email.yaml's own switch, the editing session with its two
    // secrets, and a search an earlier version accepted under the file's name, which stays a search. Everything in a
    // temporary folder; every credential is made up, and no text a session, a diagnostic or an error gives holds one.
    public class PushoverSettingsTests : ConfigEditTestBase
    {
        private string Pushover => Path.Join(Folder, "Pushover.yaml");
        private string Ntfy => Path.Join(Folder, "Ntfy.yaml");
        private string Token = string.Empty, User = string.Empty;
        private Func<string, string?> Original = null!;

        [SetUp]
        public void Credentials()
        {
            (Token, User) = (PushoverPublishTests.Made(), PushoverPublishTests.Made());
            Original = PushoverCredentials.GetEnvironment;
            PushoverCredentials.GetEnvironment = Name => throw new AssertionException("the settings' rules read no variable");
        }

        [TearDown]
        public void Restore() => PushoverCredentials.GetEnvironment = Original;

        private string Good(bool Enabled = true) => "enabled: " + (Enabled ? "true" : "false") + "\nappToken: " + Token + "\nuserKey: " + User + "\n";
        private ConfigEditSession<PushoverConfig> Open() => new ConfigEditSession<PushoverConfig>(Folder, () => Now);
        private static List<(ConfigCode Code, ConfigSeverity Severity, string? Key)> Of(IEnumerable<ConfigDiagnostic> Found) => Found.Select(D => (D.Code, D.Severity, D.Key)).ToList();

        private void AssertNoValue(string Text) => Assert.That(Text, Does.Not.Contain(Token).And.Not.Contain(User).And.Not.Contain(Folder));

        private const string EmailText = "smtpServer: smtp.example.invalid\nsmtpPort: 587\nsmtpUsername: u\nsmtpPassword: p\nsendFromAddress: from@example.invalid\nsendToAddressList:\n- to@example.invalid\n";
        private const string NtfyText = "enabled: true\nserver: https://ntfy.example.invalid\ntopic: abc\n";
        private const string SearchText = "displayName: Pushover\ncampgroundID: '232445'\nautoRun: true\nsearchBy: DaysOut\nsearchValue: 30\n";

        // ---- the defaults ----

        [Test]
        public void WithoutTheFile_OrWithoutEnabled_PushoverIsOff_AndNothingIsCreated()
        {
            Assert.That(Yaml.PushoverConfigGetConfig(Folder), Is.Null);
            Assert.That(Directory.GetFileSystemEntries(Folder), Is.Empty);
            foreach (string Text in new[] { "", "# nothing\n", "{}\n" })
            {
                Write(Pushover, Text);
                Assert.That(Yaml.PushoverConfigGetConfig(Folder)?.Enabled ?? false, Is.False, Text);
            }
            PushoverConfig Default = new PushoverConfig();
            Assert.That((Default.Enabled, Default.AppToken, Default.AppTokenFile, Default.UserKey, Default.UserKeyFile, Default.AppTokenFileWritten, Default.UserKeyFileWritten),
                Is.EqualTo((false, (string?)null, (string?)null, (string?)null, (string?)null, false, false)));
            Write(Pushover, Good());
            PushoverConfig Read = Yaml.PushoverConfigGetConfig(Folder)!;
            Assert.That((Read.Enabled, Read.AppToken, Read.UserKey), Is.EqualTo((true, Token, User)));
        }

        // ---- the validation ----

        [Test]
        public void ACompleteFile_HasNoProblem_AndOneThatIsOffSaysSo()
        {
            Assert.That(ConfigValidation.ValidatePushover(Good()), Is.Empty);
            Assert.That(Of(ConfigValidation.ValidatePushover(Good(false))), Is.EqualTo(new[] { (ConfigCode.PushoverDisabled, ConfigSeverity.Info, (string?)"enabled") }));
            Assert.That(Of(ConfigValidation.ValidatePushover("# off\n")), Is.EqualTo(new[] { (ConfigCode.Empty, ConfigSeverity.Warning, (string?)null) }));
        }

        [Test]
        public void EachCredential_IsJudgedByItsOwnKeys()
        {
            foreach ((string Key, string Other) in new[] { ("appToken", "userKey"), ("userKey", "appToken") })
            {
                string Rest = "enabled: true\n" + Other + ": " + User + "\n";
                List<(ConfigCode, ConfigSeverity, string?)> Found(string Text)
                {
                    List<ConfigDiagnostic> All = ConfigValidation.ValidatePushover(Rest + Text);
                    AssertNoValue(string.Join("\n", All));
                    return Of(All);
                }
                Assert.That(Found(""), Is.EqualTo(new[] { (ConfigCode.PushoverCredentialMissing, ConfigSeverity.Warning, (string?)Key) }), "its variable may give it");
                Assert.That(Found(Key + ": ''\n"), Is.EqualTo(new[] { (ConfigCode.PushoverCredentialMissing, ConfigSeverity.Warning, (string?)Key) }));
                Assert.That(Found(Key + ": " + Token[1..] + "\n"), Is.EqualTo(new[] { (ConfigCode.PushoverCredentialInvalid, ConfigSeverity.Error, (string?)Key) }));
                Assert.That(Found(Key + ": " + Token[1..] + "-\n"), Is.EqualTo(new[] { (ConfigCode.PushoverCredentialInvalid, ConfigSeverity.Error, (string?)Key) }));
                Assert.That(Found(Key + "File:\n"), Is.EqualTo(new[] { (ConfigCode.PushoverCredentialFilePathEmpty, ConfigSeverity.Error, (string?)(Key + "File")) }));
                Assert.That(Found(Key + "File: secret\n"), Is.EqualTo(new[] { (ConfigCode.PushoverCredentialFilePathNotAbsolute, ConfigSeverity.Error, (string?)(Key + "File")) }));
                string FullPath = Path.Join(Folder, "absent");
                Assert.That(Found(Key + "File: '" + FullPath + "'\n"), Is.EqualTo(new[] { (ConfigCode.PushoverCredentialFileSet, ConfigSeverity.Info, (string?)(Key + "File")) }), "its file is not opened");
                Assert.That(Found(Key + ": " + Token + "\n" + Key + "File: '" + FullPath + "'\n"), Is.EqualTo(new[]
                {
                    (ConfigCode.PushoverCredentialFileSet, ConfigSeverity.Info, (string?)(Key + "File")), (ConfigCode.PushoverCredentialNotUsed, ConfigSeverity.Warning, (string?)Key)
                }));
            }
        }

        // a token written in the wrong place is not shown by the message about it
        [Test]
        public void AFileThatCantBeUsed_IsSaidWithoutAnyOfItsText()
        {
            foreach ((string Text, ConfigCode Code) in new[]
            {
                (Good() + Token + ": x\n", ConfigCode.UnknownKey), (Good() + "priority: 2\n", ConfigCode.UnknownKey), ("enabled: " + Token + "\n", ConfigCode.InvalidBoolean),
                ("enabled: true\nappToken: [" + Token + "]\n", ConfigCode.NotAScalar), (Good() + "\t" + Token + "\n", ConfigCode.Malformed),
                ("enabled: true\nappToken: " + Token + "\nappToken: " + Token + "\nuserKey: " + User + "\n", ConfigCode.DuplicateKey)
            })
            {
                List<ConfigDiagnostic> Found = ConfigValidation.ValidatePushover(Text);
                Assert.That(Found.Select(D => D.Code), Does.Contain(Code), Code.ToString());
                AssertNoValue(string.Join("\n", Found.Select(D => D + " " + D.Key)));
                Write(Pushover, Text);
                AssertNoValue(Everything(Open()));
                if (Code != ConfigCode.DuplicateKey)
                {
                    Exception Refused = Assert.Catch(() => Yaml.PushoverConfigGetConfig(Folder))!;
                    AssertNoValue(string.Join("\n", ConsoleUi.DescribeFailure(Refused)).Replace(Folder, ""));
                    Assert.That(string.Join("\n", ConsoleUi.DescribeFailure(Refused)), Does.Contain("Pushover.yaml").And.Contain("don't delete the file"));
                }
            }
        }

        // ---- what the start refuses for outputTo: Notifications ----

        private List<ConfigDiagnostic> Start(OutputType Output = OutputType.Notifications) => ConfigValidation.MonitoringStartErrors(Folder, Output, Now);

        [Test]
        public void Notifications_NeedsAProviderThatIsOn()
        {
            foreach (Action Given in new Action[] { () => { }, () => Write(Email, EmailText), () => Write(Ntfy, "enabled: false\ntopic: abc\n"), () => Write(Pushover, Good(false)) })
            {
                Given();
                ConfigDiagnostic Nobody = Start().Single();
                Assert.That((Nobody.Code, Nobody.Severity, Nobody.Key, Nobody.FileName), Is.EqualTo((ConfigCode.NoProviderEnabled, ConfigSeverity.Error, "outputTo", "General.yaml")));
                Assert.That(Nobody.Message, Does.StartWith("outputTo: Notifications sends with every provider that is turned on, and none is."));
            }
            Write(Pushover, Good());
            Assert.That(Start(), Is.Empty);
            File.Delete(Pushover);
            Write(Ntfy, NtfyText);
            Assert.That(Start(), Is.Empty);
            File.Delete(Ntfy);
            Write(Email, EmailText + "enabled: true\n");
            Assert.That(Start(), Is.Empty);
        }

        [Test]
        public void EachProviderThatIsOn_MustBeUsable_AndOneThatIsOffIsNotAsked()
        {
            Write(Pushover, Good());
            Write(Email, "smtpServer: ''\nenabled: true\n");
            Assert.That(Start().Select(D => D.FileKind).Distinct(), Is.EqualTo(new[] { ConfigFileKind.Email }));
            Write(Email, "smtpServer: ''\n");
            Write(Ntfy, "enabled: true\nserver: https://ntfy.example.invalid\n");
            Assert.That(Of(Start()), Is.EqualTo(new[] { (ConfigCode.NtfyTopicMissing, ConfigSeverity.Error, (string?)"topic") }));
            Write(Ntfy, "enabled: false\n");
            Write(Pushover, "enabled: true\nappToken: short\nuserKey: " + User + "\n");
            Assert.That(Of(Start()), Is.EqualTo(new[] { (ConfigCode.PushoverCredentialInvalid, ConfigSeverity.Error, (string?)"appToken") }));
            // a file nobody can read says nothing about being off
            Write(Pushover, Good());
            Write(Ntfy, "enabled: perhaps\n");
            Assert.That(Start().Select(D => D.FileKind), Is.EqualTo(new[] { ConfigFileKind.Ntfy }));
        }

        // outputTo: Email and Ntfy are judged as before, whatever Pushover.yaml and email's switch say
        [Test]
        public void TheTwoOlderOutputs_KnowNothingOfPushover_OrOfEmailsSwitch()
        {
            Write(Email, EmailText + "enabled: false\n");
            Write(Ntfy, NtfyText);
            Write(Pushover, "enabled: true\nappToken: short\n" + Token + ": x\n");
            Assert.That(Start(OutputType.Email), Is.Empty);
            Assert.That(Start(OutputType.Ntfy), Is.Empty);
            Assert.That(ConfigValidation.MonitoringSecretFiles(Folder, OutputType.Email, Now), Is.Empty);
            Assert.That(Start(OutputType.Console), Is.Empty);
        }

        [Test]
        public void TheSecretFilesOfTheProvidersThatAreOn_AreKnown()
        {
            string At(string Name) => Path.Join(Folder, Name);
            string EmailWith(bool On) => EmailText + "smtpPasswordFile: '" + At("p") + "'\n" + (On ? "enabled: true\n" : "");
            Write(Email, EmailWith(true));
            Write(Ntfy, NtfyText + "tokenFile: '" + At("t") + "'\n");
            Write(Pushover, "enabled: true\nappTokenFile: '" + At("a") + "'\nuserKeyFile: '" + At("u") + "'\n");
            List<ConfigValidation.MonitoringSecretFile> Known(OutputType Output) => ConfigValidation.MonitoringSecretFiles(Folder, Output, Now);
            Assert.That(Known(OutputType.Notifications).Select(F => (F.SettingsFile, F.Key, F.FilePath, F.Kind)), Is.EqualTo(new[]
            {
                ("Email.yaml", "smtpPasswordFile", At("p"), "password"), ("Ntfy.yaml", "tokenFile", At("t"), "token"),
                ("Pushover.yaml", "appTokenFile", At("a"), "application token"), ("Pushover.yaml", "userKeyFile", At("u"), "user key")
            }));
            Assert.That(Known(OutputType.Email).Select(F => F.SettingsFile), Is.EqualTo(new[] { "Email.yaml", "Ntfy.yaml" }));
            Write(Email, EmailWith(false));
            Write(Pushover, "appTokenFile: '" + At("a") + "'\n");
            Assert.That(Known(OutputType.Notifications).Select(F => F.SettingsFile), Is.EqualTo(new[] { "Ntfy.yaml" }));
            Assert.That(Known(OutputType.Email).Select(F => F.SettingsFile), Is.EqualTo(new[] { "Email.yaml", "Ntfy.yaml" }));
        }

        // ---- Email.yaml's own switch ----

        [Test]
        public void AnEmailYamlOfAnEarlierVersion_LoadsAndIsOffForNotifications_AndTheSampleKeepsItsBytes()
        {
            Assert.That(Yaml.LoadSettingsText<EmailConfig>(EmailText).Enabled, Is.False);
            Assert.That(ConfigValidation.ValidateEmail(EmailText, true), Is.Empty);
            Yaml.CreateSampleSettingsFile(ConfigFileKind.Email, Folder, null);
            Assert.That(Text(Email), Does.Not.Contain("enabled"), "what a first start writes is unchanged");
            ConfigEditSession<EmailConfig> Session = OpenEmail();
            Assert.That(Session.Value("enabled"), Is.EqualTo(false));
            Session.Set("smtpPort", 25);
            Assert.That(Session.Candidate, Does.Not.Contain("enabled"), "another setting's save adds no switch");
        }

        [Test]
        public void EmailsSwitch_IsSavedAsWritten_AndMakesWhatSendingNeedsNecessary()
        {
            Write(Email, "smtpServer: ''\nsmtpPort: 587\nsendToAddressList:\n- to@example.invalid\nsendFromAddress: from@example.invalid\n");
            Assert.That(ConfigValidation.ValidateEmail(Text(Email), false).Select(D => D.Severity), Has.None.EqualTo(ConfigSeverity.Error));
            ConfigEditSession<EmailConfig> Session = OpenEmail();
            Session.Set("enabled", true);
            Assert.That(Session.CanSave, Is.False, "turned on, email needs its server");
            Session.Set("smtpServer", "smtp.example.invalid");
            Assert.That(Session.Save().Succeeded, Is.True);
            Assert.That(Text(Email), Does.Contain("enabled: true"));
            Assert.That(Yaml.EmailConfigGetConfig(Folder).Enabled, Is.True);
        }

        // ---- the editing session ----

        [Test]
        public void AMissingFile_IsANewOne_ThatOnlyASaveCreates_ForItsOwnerOnly()
        {
            ConfigEditSession<PushoverConfig> Session = Open();
            Assert.That((Session.State, Session.IsNew, Session.IsDirty, Session.FileName), Is.EqualTo((ConfigEditState.Editable, true, false, "Pushover.yaml")));
            Assert.That(Messages(Session), Has.Some.Contains("The form shows the default settings (Pushover off); nothing is written until"));
            Assert.That(Session.Create().Succeeded, Is.False);
            Assert.That(Session.Save().Succeeded, Is.False);
            Assert.That(File.Exists(Pushover), Is.False);

            Session.Set("appToken", Token);
            Session.Set("userKey", User);
            Session.Set("enabled", true);
            AssertNoValue(Everything(Session));
            Assert.That(Session.Preview.Select(L => L.Text), Has.Exactly(2).Contains(ConfigEditSession<PushoverConfig>.Mask));
            ConfigEditResult Result = Session.Save();
            Assert.That((Result.Succeeded, Result.Message), Is.EqualTo((true, "Created Pushover.yaml with your settings.")));
            Assert.That(Text(Pushover), Is.EqualTo("# Pushover.yaml: Pushover notifications of Campertron's unattended monitoring.\nenabled: true\nappToken: " + Token + "\nuserKey: " + User + "\n"));
            if (!OperatingSystem.IsWindows())
            {
                Assert.That(File.GetUnixFileMode(Pushover), Is.EqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite));
            }
            Assert.That(Directory.GetFiles(Folder), Is.EqualTo(new[] { Pushover }), "and no backup of nothing");
            AssertNoValue(Everything(Session));
        }

        // a credential can look like a number to YAML: it is read as the text it is, written by hand or by Save
        [TestCase("7")]
        [TestCase("1e5")]
        [TestCase("0x1")]
        [TestCase("123456789012345678901234567890")]
        public void ACredentialThatLooksLikeANumber_IsReadAsItIs(string Start)
        {
            Token = Start + Token[Start.Length..];
            Assert.That(Token, Has.Length.EqualTo(PushoverCredentials.Length));
            Write(Pushover, Good());
            Assert.That(Yaml.PushoverConfigGetConfig(Folder)!.AppToken, Is.EqualTo(Token));
            Assert.That(ConfigValidation.ValidatePushover(Good()), Is.Empty);

            File.Delete(Pushover);
            ConfigEditSession<PushoverConfig> Session = Open();
            Session.Set("appToken", Token);
            Session.Set("userKey", User);
            Assert.That(Session.Save().Succeeded, Is.True);
            PushoverConfig Saved = Yaml.PushoverConfigGetConfig(Folder)!;
            Assert.That((Saved.AppToken, Saved.UserKey), Is.EqualTo((Token, User)));
        }

        [Test]
        public void BothCredentials_AreSecretsOfTheSession()
        {
            Write(Pushover, Good());
            ConfigEditSession<PushoverConfig> Session = Open();
            Assert.That(Session.SecretKeys, Is.EqualTo(new[] { "appToken", "userKey" }));
            Assert.That(Session.BackupSecretKeys, Is.EqualTo(new[] { "appToken", "userKey" }));
            Assert.That(Session.IsRemovable("appTokenFile") && Session.IsRemovable("userKeyFile"), Is.True, "a cleared path removes its line, never an empty source");
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(Pushover, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.OtherRead);
                Assert.That(Messages(Open()), Does.Contain("Other users of this computer may be able to read Pushover.yaml (its permissions allow it), and it stores a Pushover credential as plain text."));
            }
        }

        // D111 and D112 for a file with two secrets: each one a save takes is in no backup, the other one stays as it was
        [Test]
        public void ASaveThatTakesACredential_LeavesItInNoBackup()
        {
            string Backup = Pushover + ConfigFileReplace.BackupSuffix;
            string NewToken = PushoverPublishTests.Made(), NewUser = PushoverPublishTests.Made();
            void Saves(Action<ConfigEditSession<PushoverConfig>> Edit, string Words, string[] Gone, string[] Kept)
            {
                Write(Pushover, "# mine\n" + Good());
                ConfigEditSession<PushoverConfig> Session = Open();
                Edit(Session);
                ConfigEditResult Result = Session.Save();
                Assert.That((Result.Succeeded, Result.Message), Is.EqualTo((true, "Saved Pushover.yaml. The previous version is in Pushover.yaml.bak" + Words)));
                string Old = Text(Backup);
                Assert.That(Gone.All(V => !Old.Contains(V)) && Kept.All(V => Old.Contains(V)) && Old.StartsWith("# mine\nenabled: true\n"), Is.True, "the backup");
                Assert.That(Yaml.LoadSettingsText<PushoverConfig>(Old).Enabled, Is.True);
                File.Delete(Backup);
            }
            Saves(S => S.Set("enabled", false), ".", Array.Empty<string>(), new[] { Token, User });
            Saves(S => S.Set("appToken", NewToken), ", without its application token.", new[] { Token, NewToken }, new[] { User });
            Saves(S => S.Set("userKey", NewUser), ", without its user key.", new[] { User, NewUser }, new[] { Token });
            Saves(S => { S.Set("appToken", NewToken); S.Set("userKey", NewUser); }, ", without its application token and its user key.", new[] { Token, User, NewToken, NewUser }, Array.Empty<string>());
            Saves(S => S.Remove("appToken"), ", without its application token.", new[] { Token }, new[] { User });
            // the two swapped: neither old value stays, though the saved file holds both
            Saves(S => { S.Set("appToken", User); S.Set("userKey", Token); }, ", without its application token and its user key.", new[] { Token, User }, Array.Empty<string>());
        }

        // a save that would leave the old value in the backup through another setting writes nothing, and says what to do
        [Test]
        public void ACredentialThatAnotherChangedSettingHoldsToo_StopsTheSave()
        {
            string Text_ = "enabled: true\nappToken: " + Token + "\nappTokenFile: '" + Path.Join(Folder, Token) + "'\nuserKey: " + User + "\n";
            Write(Pushover, Text_);
            ConfigEditSession<PushoverConfig> Session = Open();
            Session.Set("appToken", "");
            Session.Remove("appTokenFile");
            ConfigEditResult Result = Session.Save();
            Assert.That((Result.Succeeded, Result.Message), Is.EqualTo((false, "Nothing was saved: the backup of Pushover.yaml would still hold the application token, because another setting this save changes holds it too. Save the other changes first, then the application token's change on its own.")));
            Assert.That(Text(Pushover), Is.EqualTo(Text_));
            Assert.That(Directory.GetFiles(Folder), Has.Length.EqualTo(1));
        }

        // ---- a search that has the file's name already ----

        private void AssertUntouched(byte[] Before) => Assert.That((File.ReadAllBytes(Pushover).SequenceEqual(Before), Directory.GetFiles(Folder, "Pushover*").Length), Is.EqualTo((true, 1)));

        [Test]
        public void ASearchNamedPushoverYaml_IsNeverShownOrWrittenAsPushoversSettings()
        {
            Write(Pushover, SearchText);
            byte[] Before = File.ReadAllBytes(Pushover);
            ConfigEditSession<PushoverConfig> Session = Open();
            Assert.That((Session.State, Session.IsNew, Session.IsDirty, Session.Sha256), Is.EqualTo((ConfigEditState.ReadOnly, false, false, (string?)null)));
            Assert.That(Session.StateReason, Is.EqualTo("Pushover.yaml in the settings folder is a search file, and Pushover's settings need that name. The search works as before; to use Pushover, rename the file first. Campertron does not change it."));
            Assert.That(Session.Notices, Is.Empty, "not judged as Pushover's settings");
            Assert.Throws<InvalidOperationException>(() => Session.Set("enabled", true));
            Assert.That(Session.Save().Succeeded, Is.False);
            Assert.That(Session.Create().Succeeded, Is.False);
            Assert.That(Yaml.PushoverConfigGetConfig(Folder), Is.Null);
            AssertUntouched(Before);

            // renamed by its user, the name is free; nothing else is needed
            File.Move(Pushover, Path.Join(Folder, "Zion.yaml"));
            Assert.That(Session.CheckForExternalChange(), Is.EqualTo(ConfigExternalChange.Reloaded));
            Assert.That((Session.State, Session.IsNew), Is.EqualTo((ConfigEditState.Editable, true)));
        }

        // a search that takes the name while new settings are prepared is not written over either
        [Test]
        public void ASearchThatTakesTheNameMeanwhile_IsNotWrittenOver()
        {
            ConfigEditSession<PushoverConfig> Session = Open();
            Session.Set("appToken", Token);
            Write(Pushover, SearchText);
            byte[] Before = File.ReadAllBytes(Pushover);
            Assert.That(Session.Save().Succeeded, Is.False);
            Assert.That(Session.Conflict, Is.Not.Null);
            Assert.That(Session.ApplyEditsToExternalVersion(true).Succeeded, Is.False);
            AssertUntouched(Before);
            Session.UseExternalVersion();
            Assert.That((Session.State, Session.StateReason), Is.EqualTo((ConfigEditState.ReadOnly, (string?)ConfigFiles.NameTakenMessage(ConfigFiles.PushoverFileName))));
            AssertUntouched(Before);
        }

        [Test]
        public void ASearchNamedPushoverYaml_IsStillASearchToEdit_AndIsJudgedAsOne()
        {
            Write(Pushover, SearchText);
            var Session = new ConfigEditSession<CampertronConfig>(Folder, "Pushover.yaml", () => Now, null);
            Session.Set("searchValue", 45);
            Assert.That(Session.Save().Succeeded, Is.True, string.Join(" ", Messages(Session)));
            Assert.That(Text(Pushover), Does.Contain("searchValue: 45"));
            Assert.That(ConfigValidation.ValidateFile(Pushover, Now, OutputType.Email).Select(D => D.FileKind).Distinct(), Is.Empty.Or.EqualTo(new[] { ConfigFileKind.Search }));
            Assert.That(ConfigValidation.MonitoringSearchErrors(Folder, OutputType.Email, null), Is.Empty, "the monitoring checks it");
            Write(Pushover, Good());
            Assert.Throws<ArgumentException>(() => new ConfigEditSession<CampertronConfig>(Folder, "Pushover.yaml", () => Now, null), "and the settings are no search");
            Assert.That(ConfigValidation.MonitoringSearchErrors(Folder, OutputType.Email, null), Is.Not.Empty);
        }

        // with Notifications the collision is said where nothing else is on, and stops nothing where another provider is
        [Test]
        public void ASearchNamedPushoverYaml_StopsNoOtherProvider()
        {
            Write(Pushover, SearchText);
            ConfigDiagnostic Nobody = Start().Single();
            Assert.That(Nobody.Message, Does.Contain(ConfigValidation.NoProviderMessage).And.EndsWith(ConfigFiles.NameTakenMessage(ConfigFiles.PushoverFileName)));
            Write(Ntfy, NtfyText);
            Assert.That(Start(), Is.Empty);
            Assert.That(Start(OutputType.Ntfy), Is.Empty);
        }

        // the whole folder's check: Pushover.yaml is judged once, as what it is
        [Test]
        public void TheFoldersCheck_JudgesPushoverYamlAsWhatItIs()
        {
            Write(General, "outputTo: Notifications\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: 2026-01-01T00:00:00.0000000Z\nautoRefresh: false\n");
            Write(Email, EmailText);
            Write(Path.Join(Folder, "Zion.yaml"), SearchText);
            List<ConfigDiagnostic> Checked() => ConfigValidation.ValidateFolder(Folder, Now);
            Assert.That(Checked().Where(D => D.Severity == ConfigSeverity.Error).Select(D => D.Code), Is.EqualTo(new[] { ConfigCode.NoProviderEnabled }));
            Write(Pushover, Good());
            Assert.That(Checked().Where(D => D.Severity != ConfigSeverity.Info && D.FileKind != ConfigFileKind.Search), Is.Empty);
            Write(Pushover, "enabled: true\nappToken: short\nuserKey: " + User + "\n");
            Assert.That(Checked().Where(D => D.Severity == ConfigSeverity.Error).Select(D => (D.Code, D.FileName)), Is.EqualTo(new[] { (ConfigCode.PushoverCredentialInvalid, "Pushover.yaml") }));
            Write(Pushover, SearchText);
            Assert.That(Checked().Where(D => D.FileName == "Pushover.yaml").Select(D => D.FileKind).Distinct(), Is.EqualTo(new[] { ConfigFileKind.Search }), "a search, judged as every search");
        }
    }
}
