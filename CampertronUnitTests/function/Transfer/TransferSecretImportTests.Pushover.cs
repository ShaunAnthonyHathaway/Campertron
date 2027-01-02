using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;

namespace CampertronUnitTests.function.Transfer
{
    // An import of v0.7.1's notification settings (its PR 5, D205; v0.4.0-settings-transfer.md §Format 2): Pushover.yaml with
    // this computer's own credentials kept, each imported credential in a new owner-only file of its own, email's own switch,
    // Output Notifications only where the monitoring could start with it, what the import turns on or off said before it is
    // applied, a search named Pushover.yaml never touched, and every failure leaving the folder as it was. A part of
    // TransferSecretImportTests, so that the Windows job, which names that class, runs these too
    public partial class TransferSecretImportTests
    {
        private static readonly Regex PushoverTokenName = new Regex(@"^Pushover\.token\.[0-9a-f]{32}$"), PushoverUserName = new Regex(@"^Pushover\.user\.[0-9a-f]{32}$");
        private const string Notify = "outputTo: Notifications\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n";
        private const string SearchUnderTheName = "# the user's own search\ndisplayName: Pushover Lake\nautoRun: true\ncampgroundID: '7'\n";

        private PushoverConfig Written() => Yaml.LoadSettingsText<PushoverConfig>(Read_("Pushover.yaml"))!;

        private static void AssertOwnerOnly(params string[] Paths)
        {
            if (!OperatingSystem.IsWindows())
            {
                Assert.That(Paths.Select(ModeOf), Is.All.EqualTo(UnixFileMode.UserRead | UnixFileMode.UserWrite));
            }
        }

        // ---- Pushover's settings and credentials ----

        [Test]
        public void ANewPushoverYaml_IsOwnerOnly_AndNamesANewFileForEachCredential_WithNoValueInIt()
        {
            Receiver();
            TransferPreview Preview = PreviewOf(ImportPackage(Pushover(PackagePushover), PushoverTokenSecret(), PushoverUserSecret()));
            Assert.That(Preview.Secrets.Select(S => (S.Kind, S.Decision, S.Before)), Is.EqualTo(new[]
            {
                (TransferSecretKind.PushoverToken, TransferImportSecretDecision.Imported, TransferImportSecretSource.VariableOrNone),
                (TransferSecretKind.PushoverUser, TransferImportSecretDecision.Imported, TransferImportSecretSource.VariableOrNone)
            }));
            IReadOnlyList<string> Lines = Preview.Lines();
            foreach (string Said in new[]
            {
                "The Pushover application token will be imported into a new file of Campertron's that only you can read, and Pushover.yaml will name it as the application token file; it is not written into Pushover.yaml.",
                "The Pushover application token then comes from that new file instead of CAMPERTRON_PUSHOVER_TOKEN, where it is set.",
                "The Pushover user key will be imported into a new file of Campertron's that only you can read, and Pushover.yaml will name it as the user key file; it is not written into Pushover.yaml.",
                "The Pushover user key then comes from that new file instead of CAMPERTRON_PUSHOVER_USER, where it is set.",
                "Pushover.yaml turns Pushover on for this computer. Only Output Notifications looks at that.", TransferImportWording.PathIsThisComputers
            })
            {
                Assert.That(Lines, Does.Contain(Said));
            }
            TransferApplyResult Result = Applied(Preview);
            Assert.That(Result.Applied, Is.True, Result.Message);
            string Token = SecretFileOf("Pushover.token")!, User = SecretFileOf("Pushover.user")!;
            Assert.That(PushoverTokenName.IsMatch(Token) && PushoverUserName.IsMatch(User), Is.True, "Pushover.token.<32 hex> and Pushover.user.<32 hex>");
            Assert.That((Read_(Token), Read_(User)), Is.EqualTo((PushoverTokenCanary, PushoverUserCanary)));
            Assert.That(Read_("Pushover.yaml"), Does.StartWith(PackagePushover), "the package's text, its comments too");
            PushoverConfig P = Written();
            Assert.That((P.Enabled, P.AppToken, P.UserKey, P.AppTokenFile, P.UserKeyFile), Is.EqualTo((true, (string?)null, (string?)null, In(Token), In(User))));
            Assert.That(PushoverCredentials.All.Select(C => PushoverCredentials.Resolve(P, C).Value), Is.EqualTo(new[] { PushoverTokenCanary, PushoverUserCanary }), "the monitoring finds both");
            AssertOwnerOnly(In("Pushover.yaml"), In(Token), In(User));
            AssertCanariesOnlyIn(new Dictionary<string, string[]>
            {
                [Token] = new[] { PushoverTokenCanary }, [User] = new[] { PushoverUserCanary }, ["Email.yaml"] = new[] { ReceiverPasswordCanary }, ["Ntfy.yaml"] = new[] { ReceiverTopicCanary }
            });
            AssertShowsNoSecretOrPath(Preview, Result);
            Assert.That((Read_("General.yaml"), Read_("Email.yaml"), Read_("Ntfy.yaml")), Is.EqualTo((ReceiverGeneral, ReceiverEmail, ReceiverNtfy)), "what the package does not hold is not touched");
        }

        // a package without a credential says nothing about it: this computer's own text, and its file, stay
        [Test]
        public void WithoutACredential_ThisComputersOwnStays_TextAndFile_EachByItself_AndTheBackupsHoldNone()
        {
            Receiver();
            WritePushover("# this computer's\nenabled: false\nappToken: " + ReceiverPushoverTokenCanary + "\nuserKeyFile: " + In("my-user.key") + "\n");
            Write("my-user.key", ReceiverPushoverUserCanary);
            TransferPreview Preview = PreviewOf(ImportPackage(Pushover(PackagePushover)));
            Assert.That(Preview.Kept, Is.EqualTo(new[] { ("Pushover.yaml", "appToken"), ("Pushover.yaml", "userKeyFile") }));
            TransferApplyResult Result = Applied(Preview);
            PushoverConfig P = Written();
            Assert.That((P.Enabled, P.AppToken, P.AppTokenFileWritten, P.UserKey, P.UserKeyFile), Is.EqualTo((true, ReceiverPushoverTokenCanary, false, (string?)null, In("my-user.key"))));
            Assert.That(Read_("my-user.key"), Is.EqualTo(ReceiverPushoverUserCanary));
            Assert.That(File.ReadAllText(Path.Join(Folder, TransferBackupSet.FolderName, "Pushover.yaml.bak")), Is.EqualTo("# this computer's\nenabled: false\nappToken: ''\nuserKeyFile: " + In("my-user.key") + "\n"));
            Assert.That(Read_("Pushover.yaml.bak"), Does.Contain("appToken: ''"), "the rolling backup too");
            AssertCanariesOnlyIn(new Dictionary<string, string[]>
            {
                ["Pushover.yaml"] = new[] { ReceiverPushoverTokenCanary }, ["my-user.key"] = new[] { ReceiverPushoverUserCanary },
                ["Email.yaml"] = new[] { ReceiverPasswordCanary }, ["Ntfy.yaml"] = new[] { ReceiverTopicCanary }
            });
            AssertOwnerOnly(In("Pushover.yaml"));
            AssertShowsNoSecretOrPath(Preview, Result);
        }

        // one credential carried, the other not: the carried one's file is named, the other stays this computer's; the text this
        // computer has beside it stays too, and the file comes first (the no-fallback rule)
        [Test]
        public void OneCredentialCarried_ChangesOnlyItsOwnSource()
        {
            WritePushover();
            TransferPreview Preview = PreviewOf(ImportPackage(Pushover(PackagePushover), PushoverUserSecret()));
            Assert.That(Preview.Lines(), Does.Contain("The Pushover user key then comes from that new file instead of the one stored in Pushover.yaml (or CAMPERTRON_PUSHOVER_USER, where it is set)."));
            Applied(Preview);
            PushoverConfig P = Written();
            string User = SecretFileOf("Pushover.user")!;
            Assert.That((P.AppToken, P.AppTokenFileWritten, P.UserKey, P.UserKeyFile), Is.EqualTo((ReceiverPushoverTokenCanary, false, ReceiverPushoverUserCanary, In(User))));
            Assert.That(SecretFileOf("Pushover.token"), Is.Null);
            Assert.That(PushoverCredentials.All.Select(C => PushoverCredentials.Resolve(P, C).Value), Is.EqualTo(new[] { ReceiverPushoverTokenCanary, PushoverUserCanary }));
        }

        // a file of the other computer, or a value someone wrote into the package by hand, is never this computer's
        [Test]
        public void ThePackagesOwnPathsAndValues_NeverArrive()
        {
            Receiver();
            TransferPreview Preview = PreviewOf(ImportPackage(Pushover("enabled: true\nappToken: " + PushoverTokenCanary + "\nuserKeyFile: /their/user.key\n")));
            AssertShowsNoSecretOrPath(Preview);
            Applied(Preview);
            Assert.That(Read_("Pushover.yaml"), Is.EqualTo("enabled: true\n"));
            AssertCanariesOnlyIn(new Dictionary<string, string[]> { ["Email.yaml"] = new[] { ReceiverPasswordCanary }, ["Ntfy.yaml"] = new[] { ReceiverTopicCanary } });
        }

        [Test]
        public void ACredentialNotInPushoversForm_OrLeftOut_IsNotImported_AndTheRestIs()
        {
            WritePushover();
            const string NotOne = "not-a-pushover-credential";
            TransferPreview Preview = PreviewOf(ImportPackage(Pushover(PackagePushover), PushoverTokenSecret(NotOne), PushoverUserSecret()),
                new TransferImportChoices { SecretsLeftOut = new[] { TransferSecretKind.PushoverUser } });
            Assert.That(Preview.Secrets.Select(S => S.Decision), Is.EqualTo(new[] { TransferImportSecretDecision.RefusedUnusable, TransferImportSecretDecision.LeftOut }));
            Assert.That(Preview.Lines(), Does.Contain("The Pushover application token is not imported: it is not 30 letters and digits, as Pushover's are. This computer's own setting stays as it is.")
                .And.Contain("The Pushover user key is left out of the import, as chosen; this computer's own stays as it is."));
            Assert.That(string.Join("\n", Preview.Lines()), Does.Not.Contain(NotOne));
            Applied(Preview);
            PushoverConfig P = Written();
            Assert.That((P.Enabled, P.AppToken, P.UserKey, P.AppTokenFileWritten, P.UserKeyFileWritten), Is.EqualTo((true, ReceiverPushoverTokenCanary, ReceiverPushoverUserCanary, false, false)));
            Assert.That(FilesBelow().Select(F => Path.GetFileName(F)).Where(N => N.StartsWith("Pushover.token") || N.StartsWith("Pushover.user")), Is.Empty);
            // Pushover.yaml left out: its secrets too
            Preview = PreviewOf(ImportPackage(General(PackageGeneral), Pushover(PackagePushover), PushoverTokenSecret()), new TransferImportChoices { LeftOut = new[] { "Pushover.yaml" } });
            Assert.That(Preview.Lines(), Does.Contain("The Pushover application token is not imported, because Pushover.yaml is left out of the import."));
        }

        [Test]
        public void ASecondImport_GetsNewFiles_AndRemovesOnlyTheOnesItSuperseded()
        {
            Write("Pushover.token", ReceiverPushoverTokenCanary);
            TransferPackage Both = ImportPackage(Pushover(PackagePushover), PushoverTokenSecret(), PushoverUserSecret());
            Import(Both);
            string FirstToken = SecretFileOf("Pushover.token.")!, FirstUser = SecretFileOf("Pushover.user.")!;
            // only the token this time: the first user key's file is still named, so it stays
            TransferApplyResult Second = Import(ImportPackage(Pushover("enabled: false\n"), PushoverTokenSecret(ReceiverPushoverTokenCanary)));
            Assert.That(Second.Warnings, Is.Empty);
            Assert.That(File.Exists(In(FirstToken)), Is.False);
            Assert.That((SecretFileOf("Pushover.user."), Written().UserKeyFile), Is.EqualTo((FirstUser, In(FirstUser))));
            Assert.That(Read_(SecretFileOf("Pushover.token.")!), Is.EqualTo(ReceiverPushoverTokenCanary));
            Assert.That(Read_("Pushover.token"), Is.EqualTo(ReceiverPushoverTokenCanary), "a file of the user's own is never removed");
            // a file that Email.yaml names too is not removed
            string Shared = SecretFileOf("Pushover.user.")!;
            Write("Email.yaml", "smtpServer: mail.example.com\nsmtpPasswordFile: " + In(Shared) + "\n");
            TransferApplyResult Third = Import(ImportPackage(Pushover(PackagePushover), PushoverUserSecret()));
            Assert.That(Third.Warnings, Is.EqualTo(new[] { TransferImportWording.CleanupWarning }));
            Assert.That(File.Exists(In(Shared)), Is.True);
        }

        // the user's own search under Pushover's name names no secret file, so it never keeps a superseded one of Campertron's (NX26)
        [Test]
        public void ASearchNamedPushoverYaml_DoesNotKeepASupersededSecretFile()
        {
            Receiver();
            Write("Pushover.yaml", SearchUnderTheName);
            Import(WithSecrets(Topic: false));
            string FirstPassword = SecretFileOf("Email.password")!, FirstToken = SecretFileOf("Ntfy.token")!;
            TransferApplyResult Second = Import(WithSecrets(Topic: false));
            Assert.That(Second.Warnings, Is.Empty);
            Assert.That((File.Exists(In(FirstPassword)), File.Exists(In(FirstToken))), Is.EqualTo((false, false)));
            Assert.That(Read_("Pushover.yaml"), Is.EqualTo(SearchUnderTheName));
        }

        // a Pushover that is on without a credential: said in the validation's own words, not a refusal
        [Test]
        public void PushoverOnWithoutCredentials_IsImported_AndWhatIsMissingIsSaid()
        {
            Receiver();
            TransferPreview Preview = PreviewOf(ImportPackage(Pushover(PackagePushover)));
            Assert.That(Preview.CanApply, Is.True);
            Assert.That(Preview.Findings.Select(F => (F.Code, F.Key)), Is.EqualTo(new[] { (ConfigCode.PushoverCredentialMissing, "appToken"), (ConfigCode.PushoverCredentialMissing, "userKey") }));
            Assert.That(Applied(Preview).Applied, Is.True);
        }

        // ---- malformed settings ----

        [TestCase("enabled: perhaps\n")]
        [TestCase("enabled: true\npriority: 2\n")]
        [TestCase("enabled: [true\n")]
        [TestCase("displayName: Trip\ncampgroundID: '1'\n", Description = "a search under the settings' kind")]
        public void MalformedPushoverSettings_RefuseThePackage_AndNothingIsWritten(string Malformed)
        {
            Receiver();
            WritePushover();
            Dictionary<string, string> Before = Snapshot();
            TransferPreview Preview = PreviewOf(ImportPackage(General(PackageGeneral), Pushover(Malformed), Search("Trip.yaml", PackageSearch)));
            Assert.That(Preview.Refusals.Select(R => (R.Problem, R.Name)), Is.EqualTo(new[] { (TransferImportProblem.PackageFileUnloadable, (string?)"Pushover.yaml") }));
            Assert.That(Applied(Preview).Outcome, Is.Not.EqualTo(TransferApplyOutcome.Applied));
            Assert.That(Snapshot(Relative => Relative == TransferApplyLock.FileName), Is.EqualTo(Before));
        }

        [Test]
        public void ACarriedCredential_InTheSettingsTextItself_RefusesThatFile()
        {
            TransferPreview Preview = PreviewOf(ImportPackage(Pushover("# " + PushoverTokenCanary + "\nenabled: true\n"), PushoverTokenSecret()));
            Assert.That(Preview.Refusals.Select(R => (R.Problem, R.Name)), Does.Contain((TransferImportProblem.PackageFileHoldsSecret, (string?)"Pushover.yaml")));
            AssertShowsNoSecretOrPath(Preview);
        }

        // ---- a search named Pushover.yaml on this computer ----

        [Test]
        public void ASearchNamedPushoverYaml_IsNeverWrittenOver_ByPushoversSettings()
        {
            Receiver();
            Write("Pushover.yaml", SearchUnderTheName);
            Dictionary<string, string> Before = Snapshot();
            TransferPackage Package_ = ImportPackage(General(PackageGeneral), Pushover(PackagePushover), PushoverTokenSecret());
            TransferPreview Preview = PreviewOf(Package_);
            Assert.That(Preview.Refusals.Select(R => R.Message), Is.EqualTo(new[]
            {
                "Pushover.yaml on this computer is a search file, so Pushover's settings can't be imported: the import never writes over a search file with them. "
                + "Leave Pushover.yaml out of the import, or rename the search file first."
            }));
            Assert.That(Preview.Preserved, Does.Contain("Pushover.yaml"));
            Assert.That(Applied(Preview).Outcome, Is.EqualTo(TransferApplyOutcome.Refused));
            Assert.That(Snapshot(Relative => Relative == TransferApplyLock.FileName), Is.EqualTo(Before));
            // left out, as the sentence says: the rest is imported and the search stays, byte for byte, a search
            Import(Package_, new TransferImportChoices { LeftOut = new[] { "Pushover.yaml" } });
            Assert.That(Read_("Pushover.yaml"), Is.EqualTo(SearchUnderTheName));
            Assert.That(ConfigFiles.SortedSearchFileNames(Folder), Is.EqualTo(new[] { "Pushover.yaml" }));
            Assert.That(Read_("General.yaml"), Does.Contain("refreshRidbDataDayInterval: 30"));
        }

        // the search took the name after the preview: the apply's own look finds it, and writes nothing
        [Test]
        public void ASearchThatTookTheName_AfterThePreview_StopsTheApply()
        {
            Receiver();
            TransferPreview Preview = PreviewOf(ImportPackage(General(PackageGeneral), Pushover(PackagePushover)));
            Assert.That(Preview.CanApply, Is.True);
            Write("Pushover.yaml", SearchUnderTheName);
            Assert.That(Applied(Preview).Outcome, Is.EqualTo(TransferApplyOutcome.Refused));
            Assert.That((Read_("Pushover.yaml"), Read_("General.yaml")), Is.EqualTo((SearchUnderTheName, ReceiverGeneral)));
        }

        [Test]
        public void AFileWhoseNameDiffersInCaseOnly_IsAConflict_NeverASecondFile()
        {
            Receiver();
            Write("pushover.yaml", "enabled: false\n");
            if (File.Exists(In("Pushover.yaml")))
            {
                Assert.Ignore("a file system that does not tell the case of names apart: the two names are one file");
            }
            TransferPreview Preview = PreviewOf(ImportPackage(Pushover(PackagePushover)));
            Assert.That(Preview.Refusals.Select(R => (R.Problem, R.Name)), Is.EqualTo(new[] { (TransferImportProblem.CaseOnlyConflict, (string?)"Pushover.yaml") }));
            Assert.That(Read_("pushover.yaml"), Is.EqualTo("enabled: false\n"));
        }

        // ---- email's own switch ----

        [TestCase("enabled: true\n", "enabled: false\n", false, "Email.yaml turns email off for this computer. Only Output Notifications looks at that.")]
        [TestCase("", "enabled: true\n", true, "Email.yaml turns email on for this computer. Only Output Notifications looks at that.")]
        [TestCase("enabled: true\n", "enabled: true\n", true, null)]
        [TestCase("enabled: false\n", "enabled: false\n", false, null)]
        public void AFormatTwoPackagesEmailSwitch_IsTaken_AndAChangeIsSaid(string Here, string There, bool After, string? Said)
        {
            Receiver();
            Write("Email.yaml", ReceiverEmail + Here);
            TransferPackage Package_ = ImportPackage(Email(PackageEmail + There));
            Assert.That(Package_.FormatVersion, Is.EqualTo(2));
            TransferPreview Preview = PreviewOf(Package_);
            Assert.That(Preview.Kept, Has.None.EqualTo(("Email.yaml", "enabled")));
            Assert.That(Preview.Lines().Where(L => L.Contains(" turns email ")), Is.EqualTo(Said == null ? Array.Empty<string>() : new[] { Said }));
            Applied(Preview);
            EmailConfig E = Yaml.LoadSettingsText<EmailConfig>(Read_("Email.yaml"))!;
            Assert.That((E.Enabled, E.SmtpServer, E.SmtpPassword), Is.EqualTo((After, "mail.example.com", ReceiverPasswordCanary)));
        }

        // ---- Output Notifications ----

        // who starts: what the start of the monitoring would accept on this computer, its variables asked for by yes or no
        [TestCase("", "", false, Description = "no provider is on")]
        [TestCase("ntfy", "", true)]
        [TestCase("pushover", "", false, Description = "Pushover is on and has no credentials here")]
        [TestCase("pushover", "CAMPERTRON_PUSHOVER_TOKEN", false, Description = "one of the two")]
        [TestCase("pushover", "CAMPERTRON_PUSHOVER_TOKEN CAMPERTRON_PUSHOVER_USER", true)]
        [TestCase("pushover secrets", "", true)]
        [TestCase("ntfy pushover", "", false, Description = "one provider that can't send stops the start, as the monitoring's")]
        [TestCase("ntfy pushover secrets", "", true)]
        public void OutputNotifications_IsTaken_OnlyWhereTheMonitoringCouldStart(string On, string Variables, bool Accepted)
        {
            Receiver();
            PushoverVariablesSet.UnionWith(Variables.Split(' ', StringSplitOptions.RemoveEmptyEntries));
            var Entries = new List<(TransferEntryKind, string, string)> { General(Notify), Search("Trip.yaml", PackageSearch), Ntfy(On.Contains("ntfy") ? PackageNtfy : "enabled: false\n"), Pushover(On.Contains("pushover") ? "enabled: true\n" : "enabled: false\n") };
            if (On.Contains("secrets"))
            {
                Entries.Add(PushoverTokenSecret());
                Entries.Add(PushoverUserSecret());
            }
            TransferPreview Preview = PreviewOf(ImportPackage(Entries.ToArray()));
            Assert.That(Preview.OutputTo.Decision, Is.EqualTo(Accepted ? TransferOutputToDecision.Accepted : TransferOutputToDecision.Excluded), string.Join(" / ", Preview.OutputTo.Words));
            TransferApplyResult Result = Applied(Preview);
            Assert.That(Result.Applied, Is.True, "the rest is imported either way");
            GeneralConfig G = Yaml.LoadSettingsText<GeneralConfig>(Read_("General.yaml"))!;
            Assert.That(G.OutputTo, Is.EqualTo(Accepted ? OutputType.Notifications : OutputType.Console), "never another Output than the package's or this computer's");
            // the gate's answer is the start's own: the folder as it now is, judged without a package
            var Now = ConfigValidation.MonitoringStartErrors(Folder, OutputType.Notifications, DateTime.Now).Concat(ConfigValidation.MissingPushoverCredentials(Folder, DateTime.Now))
                .Concat(ConfigValidation.MonitoringSearchErrors(Folder, OutputType.Notifications)).ToList();
            Assert.That(Now.Count == 0, Is.EqualTo(Accepted), string.Join(" / ", Now.Select(D => D.Message)));
            AssertShowsNoSecretOrPath(Preview, Result);
            AssertCanariesOnlyIn(new Dictionary<string, string[]>
            {
                ["Email.yaml"] = new[] { ReceiverPasswordCanary }, ["Ntfy.yaml"] = new[] { ReceiverTopicCanary },
                [SecretFileOf("Pushover.token") ?? "-"] = new[] { PushoverTokenCanary }, [SecretFileOf("Pushover.user") ?? "-"] = new[] { PushoverUserCanary }
            });
        }

        [Test]
        public void TheProvidersThatThenSend_AreNamed_AndWhatTheImportTurnsOnOrOff()
        {
            Receiver();
            Write("General.yaml", "outputTo: Notifications\nautoRefresh: true\n");
            Write("Email.yaml", ReceiverEmail + "enabled: true\n");
            Write("Trip.yaml", PackageSearch);
            // format 2: ntfy and Pushover turned on, email kept on (its file is not in the package)
            TransferPreview Preview = PreviewOf(ImportPackage(Ntfy(PackageNtfy), Pushover(PackagePushover), PushoverTokenSecret(), PushoverUserSecret()));
            Assert.That(Preview.OutputTo.Words.TakeLast(6), Is.EqualTo(new[]
            {
                "Ntfy.yaml turns ntfy on for this computer.", "Pushover.yaml turns Pushover on for this computer.",
                // where ntfy then sends (v0.7.2's PR 6); Pushover's address is fixed
                "Ntfy then sends to https://ntfy.example.com.", TopicSent, NtfyVariableSent,
                "With Output Notifications, the monitoring of this computer then sends with email, ntfy and Pushover."
            }));
            // format 1, as it always was: ntfy is taken as before, and only what Output Notifications then sends with is added
            Preview = PreviewOf(FormatOne(("ntfy", "Ntfy.yaml", PackageNtfy)));
            Assert.That(Preview.OutputTo.Words.Last(), Is.EqualTo("With Output Notifications, the monitoring of this computer then sends with email and ntfy."));
            Assert.That(Preview.Lines(), Has.None.Contains(" turns ntfy "));
            // a package that turns them off, on the older Output: said, though that Output does not look at them
            Receiver();
            WritePushover("enabled: true\n");
            Preview = PreviewOf(ImportPackage(Pushover("enabled: false\n")));
            Assert.That(Preview.OutputTo.Words, Does.Contain("Pushover.yaml turns Pushover off for this computer. Only Output Notifications looks at that.").And.None.Contains("then sends with"));
        }

        // a package of an earlier version on a computer that uses what is new: nothing of it is lost
        [Test]
        public void AFormatOnePackage_KeepsWhatItCanNotCarry()
        {
            Receiver();
            Write("General.yaml", "outputTo: Notifications\nautoRefresh: true\n");
            Write("Email.yaml", ReceiverEmail + "enabled: true\n");
            WritePushover();
            Write("Trip.yaml", PackageSearch);
            byte[] Pushover_ = BytesOf("Pushover.yaml");
            TransferPreview Preview = PreviewOf(FormatOne(("email", "Email.yaml", PackageEmail), ("ntfy", "Ntfy.yaml", PackageNtfy)));
            Assert.That(Preview.Kept, Does.Contain(("Email.yaml", "enabled")));
            Assert.That(Applied(Preview).Applied, Is.True);
            Assert.That(BytesOf("Pushover.yaml"), Is.EqualTo(Pushover_));
            Assert.That(Yaml.LoadSettingsText<EmailConfig>(Read_("Email.yaml"))!.Enabled, Is.True);
            Assert.That(Yaml.LoadSettingsText<GeneralConfig>(Read_("General.yaml"))!.OutputTo, Is.EqualTo(OutputType.Notifications));
            // its General.yaml with an older Output changes this computer's, as an import always did, and says so
            Preview = PreviewOf(FormatOne(("general", "General.yaml", PackageGeneral)));
            Assert.That((Preview.OutputTo.Decision, Preview.OutputTo.Result), Is.EqualTo((TransferOutputToDecision.Accepted, (OutputType?)OutputType.Console)));
        }

        // ---- a failure at every step ----

        private string OldToken = string.Empty, OldUser = string.Empty;

        private void Scenario()
        {
            foreach (string Entry in Directory.EnumerateFileSystemEntries(Folder))
            {
                if (Directory.Exists(Entry)) { Directory.Delete(Entry, true); } else { File.Delete(Entry); }
            }
            TransferApply.Step = (Name, Path_) => { };
            ConfigFileReplace.Step = (Name, Path_) => { };
            Receiver();
            WritePushover("enabled: false\n");
            Import(ImportPackage(Pushover("enabled: false # here\n"), PushoverTokenSecret(ReceiverPushoverTokenCanary), PushoverUserSecret(ReceiverPushoverUserCanary)));
            (OldToken, OldUser) = (SecretFileOf("Pushover.token.")!, SecretFileOf("Pushover.user.")!);
            Steps.Clear();
            TransferApply.Step = (Name, Path_) => Steps.Add(Name);
            ConfigFileReplace.Step = (Name, Path_) => Steps.Add("replace:" + Name);
        }

        private static TransferPackage Everything() => ImportPackage(General(Notify), Email(PackageEmail + "enabled: true\n"), Ntfy(PackageNtfy), Pushover(PackagePushover), Search("Trip.yaml", PackageSearch),
            PushoverTokenSecret(), PushoverUserSecret());

        [Test]
        public void AFailureAtEveryStep_LeavesEveryFileAsItWas_OrStaysApplied_AfterTheCommit()
        {
            Scenario();
            Assert.That(Applied(PreviewOf(Everything())).Applied, Is.True);
            List<string> Order = Steps.Where(S => !S.StartsWith("replace:", StringComparison.Ordinal)).ToList();
            Assert.That(Order.Where(S => S.StartsWith("write:", StringComparison.Ordinal)), Is.EqualTo(new[] { "write:Trip.yaml", "write:Pushover.yaml", "write:Ntfy.yaml", "write:Email.yaml", "write:General.yaml" }));
            Assert.That(Order.IndexOf("secret-placed:pushover-user"), Is.InRange(0, Order.IndexOf("write:Trip.yaml")), "the secret files before the settings that name them");
            Assert.That(Order.Where(S => S.StartsWith("cleanup:", StringComparison.Ordinal)), Is.EqualTo(new[] { "cleanup:pushover-token", "cleanup:pushover-user" }));
            var Points = Steps.Select((Step, At) => (Step, Occurrence: Steps.Take(At + 1).Count(S => S == Step))).ToList();
            Assert.That(Points.Count(P => Regex.IsMatch(P.Step, "^secret-(create|permission|verify|placed):pushover-(token|user)$")), Is.EqualTo(8));
            foreach ((string Step, int Occurrence) in Points)
            {
                string Label = Step + " #" + Occurrence;
                Scenario();
                Dictionary<string, string> Files = Settings();
                TransferPreview Preview = PreviewOf(Everything());
                FailAt(Step, Occurrence);
                TransferApplyResult Result = Applied(Preview);
                TransferApply.Step = (Name, Path_) => { };
                ConfigFileReplace.Step = (Name, Path_) => { };
                AssertShowsNoSecretOrPath(Preview, Result);
                Assert.That(Directory.EnumerateFileSystemEntries(Folder, "*.tmp"), Is.Empty, Label);
                if (Step == "release" || Step.StartsWith("cleanup:", StringComparison.Ordinal))
                {
                    Assert.That(Result.Outcome, Is.EqualTo(TransferApplyOutcome.Applied), Label);
                    Assert.That(Written().Enabled, Is.True, Label);
                    continue;
                }
                Assert.That(Result.Applied, Is.False, Label);
                Assert.That(Settings(), Is.EqualTo(Files), Label + ": every file byte for byte as before, no new one, its mode too");
                AssertCanariesOnlyIn(new Dictionary<string, string[]>
                {
                    ["Email.yaml"] = new[] { ReceiverPasswordCanary }, ["Ntfy.yaml"] = new[] { ReceiverTopicCanary },
                    [OldToken] = new[] { ReceiverPushoverTokenCanary }, [OldUser] = new[] { ReceiverPushoverUserCanary }
                });
            }
        }

        [Test]
        public void ARollbackThatFailsToo_NamesWhatStayed_AndKeepsTheSecretFilesThatAreNamed()
        {
            Scenario();
            TransferPreview Preview = PreviewOf(Everything());
            TransferApply.Step = (Name, Path_) =>
            {
                if (Name == "commit" || Name == "rollback:Pushover.yaml")
                {
                    throw new IOException("injected at " + Name);
                }
            };
            TransferApplyResult Result = Applied(Preview);
            Assert.That(Result.Outcome, Is.EqualTo(TransferApplyOutcome.FailedNotRestored));
            Assert.That(Result.NotRestored, Is.EquivalentTo(new[] { "Pushover.yaml", "the new file for the Pushover application token", "the new file for the Pushover user key" }));
            Assert.That(Result.Message, Does.Contain("holds the earlier settings without their passwords, tokens, topic, webhook address and Pushover credentials"));
            Assert.That(File.ReadAllText(Path.Join(Folder, TransferBackupSet.FolderName, "Pushover.yaml.bak")), Does.StartWith("enabled: false # here\n"));
            AssertShowsNoSecretOrPath(Preview, Result);
        }

        // a folder that can't be written: refused before or at the first write, nothing half there
        [Test]
        public void AFolderThatCanNotBeWritten_KeepsEverything()
        {
            if (!OnUnix())
            {
                return;
            }
            Receiver();
            WritePushover();
            TransferPreview Preview = PreviewOf(ImportPackage(Pushover(PackagePushover), PushoverTokenSecret()));
            Dictionary<string, string> Before = Snapshot();
            File.SetUnixFileMode(Folder, UnixFileMode.UserRead | UnixFileMode.UserExecute);
            TransferApplyResult Result;
            try
            {
                if (Environment.UserName == "root")
                {
                    Assert.Ignore("root writes in spite of the mode");
                }
                Result = Applied(Preview);
            }
            finally
            {
                File.SetUnixFileMode(Folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }
            Assert.That(Result.Applied, Is.False);
            Assert.That(Snapshot(Relative => Relative == TransferApplyLock.FileName), Is.EqualTo(Before));
            AssertShowsNoSecretOrPath(Preview, Result);
        }

        // a backup set that v0.7.0 made may hold a search named Pushover.yaml: still Campertron's own set, replaced as every other
        [Test]
        public void AnEarlierBackupSet_WithASearchOfThatName_IsReplaced_AsEveryEarlierSet()
        {
            Receiver();
            Import(ImportPackage(General(PackageGeneral)));
            string Set = Path.Join(Folder, TransferBackupSet.FolderName);
            File.WriteAllText(Path.Join(Set, "Pushover.yaml.bak"), SearchUnderTheName);
            Import(ImportPackage(Pushover(PackagePushover), General(ReceiverGeneral.Replace("14", "21"))));
            Assert.That(Directory.EnumerateFiles(Set).Select(F => Path.GetFileName(F)).Order(StringComparer.Ordinal), Is.EqualTo(new[] { TransferBackupSet.ContentsName, "General.yaml.bak" }.Order(StringComparer.Ordinal)));
        }
    }
}
