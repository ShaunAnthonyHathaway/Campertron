using System.Security.Cryptography;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Flow;

namespace CampertronUnitTests.function.Transfer
{
    // Format 2 of the settings package (v0.7.1's PR 5, D205; v0.4.0-settings-transfer.md §Format 2): format 1 with the
    // notification settings v0.7.1 added. Which format an export gets, what each format's reader takes and refuses, format 1's
    // bytes as v0.7.0 wrote them, and what an export offers, reads and leaves out of Pushover.yaml. A part of
    // TransferExportTests, with its folder and helpers, so that the Windows job, which names that class, runs these too.
    public partial class TransferExportTests
    {
        private const string PushoverVariableCanary = "CANARYpushoverenvironment5d2a7";
        private Func<string, string?> OriginalPushoverEnvironment = null!;
        private readonly HashSet<string> PushoverVariablesSet = new();

        [SetUp]
        public void GiveNoPushoverVariable()
        {
            OriginalPushoverEnvironment = PushoverCredentials.GetEnvironment;
            PushoverVariablesSet.Clear();
            PushoverCredentials.GetEnvironment = Name => PushoverVariablesSet.Contains(Name) ? PushoverVariableCanary : null;
        }

        [TearDown]
        public void RestorePushoverVariables() => PushoverCredentials.GetEnvironment = OriginalPushoverEnvironment;

        private const string PlainPushover = "# on this computer\nenabled: true # every trip\nappToken: " + PushoverTokenCanary + "\nuserKey: " + PushoverUserCanary + "\n";
        private const string NotificationsGeneral = "outputTo: Notifications\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n";
        private const string ServerOnly = "smtpServer: mail.example.com\nsmtpPort: 587\n";

        // an export, with the folder compared before and after
        private TransferExportResult ExportOf(TransferExportSelection Selection, string? Passphrase = null)
        {
            Dictionary<string, string> Files = Snapshot();
            TransferExportResult Result = Export(Selection, Passphrase);
            Assert.That(Snapshot(), Is.EqualTo(Files), "the export changed the settings folder");
            return Result;
        }

        // ---- format 1 stays what it was ----

        // the bytes that the code before format 2 (9efabd4) wrote of the same entries: kept here by their length and hash
        [Test]
        public void APackageThatNeedsNothingNew_IsByteForByte_WhatTheEarlierVersionsWrote()
        {
            byte[] Now = Plain(Package(General(), Email(), Ntfy(), Search("Trip.yaml"), Search("\u00C9t\u00E9.yaml", "displayName: \"\u00E9t\u00E9\"\r\ncampgroundID: '1'\r\n")));
            Assert.That((Now.Length, System.Convert.ToHexStringLower(SHA256.HashData(Now))), Is.EqualTo((1404, "148ca43620696ad3e653cbb5454ec26132e28ff9445730631f751825e9b457b8")));
        }

        // an export that chose everything and has every older setting, its Ntfy.yaml off: format 1, whatever Output it has
        [TestCase("Console")]
        [TestCase("HtmlFile")]
        [TestCase("Email")]
        [TestCase("Ntfy")]
        public void TheOlderOutputs_AreExportedAsFormatOne_AndNothingIsSaidAboutANewerCampertron(string Output)
        {
            Write("General.yaml", "outputTo: " + Output + "\nrefreshRidbDataDayInterval: 30\n");
            Write("Email.yaml", ServerOnly);
            Write("Ntfy.yaml", "enabled: false\nserver: https://ntfy.example.com\ntopic: " + TopicCanary + "\n");
            Write("Trip.yaml", "displayName: Trip\ncampgroundID: '232447'\n");
            var Choices = new TransferExportChoices(TransferExport.Offer(Folder));
            Choices.ChooseAllSearches(true);
            Assert.That(Choices.NeedsNewer, Is.Null);
            TransferExportResult Result = ExportOf(Choices.Selection());
            Assert.That((Result.FormatVersion, ReadBack(Result).FormatVersion), Is.EqualTo((1, 1)));
            Assert.That(Text(Result.Package!), Does.StartWith("{\n  \"campertronSettingsPackage\": 1,"));
            Assert.That(TransferFlowWording.Exported(4, false, 0, Result.FormatVersion), Is.EqualTo(TransferFlowWording.Exported(4, false, 0)).And.Not.Contain("0.7.1"));
        }

        // ---- the format is the lowest that carries what was chosen ----

        private const string OutputWhy = "the Output Notifications", SwitchWhy = "email's own Enabled setting", PushoverWhy = "Pushover's settings";

        [TestCase(NotificationsGeneral, null, null, 2, OutputWhy)]
        [TestCase("outputTo: 5\n", null, null, 2, OutputWhy, Description = "its number, as the loader reads it")]
        [TestCase("outputTo: Email\n", ServerOnly, null, 1)]
        [TestCase("outputTo: Email\n", ServerOnly + "enabled: true\n", null, 2, SwitchWhy)]
        [TestCase("outputTo: Email\n", ServerOnly + "enabled: false\n", null, 2, SwitchWhy, Description = "off is a setting too")]
        [TestCase("outputTo: Email\n", ServerOnly + "enabled:\n", null, 2, SwitchWhy, Description = "written without a value: an earlier version can't read the key")]
        [TestCase("outputTo: Ntfy\n", null, null, 1)]
        [TestCase("outputTo: Ntfy\n", null, "enabled: false\n", 2, PushoverWhy, Description = "a provider that is off keeps its settings")]
        [TestCase("outputTo: Console\n", null, "enabled: true\n", 2, PushoverWhy)]
        [TestCase(NotificationsGeneral, ServerOnly + "enabled: true\n", "enabled: true\n", 2, OutputWhy, SwitchWhy, PushoverWhy)]
        [TestCase(NotificationsGeneral, ServerOnly, "enabled: false\n", 2, OutputWhy, PushoverWhy)]
        public void TheFormat_IsTheLowestThatCarriesEverythingChosen_AndWhatNeedsTwoIsNamed(string General_, string? Email_, string? Pushover_, int Format, params string[] Why)
        {
            Write("General.yaml", General_);
            if (Email_ != null)
            {
                Write("Email.yaml", Email_);
            }
            if (Pushover_ != null)
            {
                Write("Pushover.yaml", Pushover_);
            }
            Write("Ntfy.yaml", "enabled: true\nserver: https://ntfy.example.com\n");
            TransferExportOffer Offer = TransferExport.Offer(Folder);
            var All = new TransferExportSelection { General = true, Email = Email_ != null, Ntfy = true, Pushover = Pushover_ != null };
            TransferExportResult Result = ExportOf(All);
            Assert.That((Result.FormatVersion, ReadBack(Result).FormatVersion), Is.EqualTo((Format, Format)));
            Assert.That(Offer.NeedsNewer(All).Words, Is.EqualTo(Why));
            // every text arrives whole: a setting that is off, or that only the newer format carries, is never dropped
            TransferPackage Package_ = ReadBack(Result);
            Assert.That(TextOf(Package_, "General.yaml"), Is.EqualTo(General_));
            Assert.That(Email_ == null || TextOf(Package_, "Email.yaml") == Email_, Is.True);
            Assert.That(Pushover_ == null || TextOf(Package_, "Pushover.yaml") == Pushover_, Is.True);
            // without those files the rest is format 1 again
            Assert.That(Offer.NeedsNewer(new TransferExportSelection { Ntfy = true }).Words, Is.Empty);
            Assert.That(ExportOf(new TransferExportSelection { Ntfy = true }).FormatVersion, Is.EqualTo(1));
        }

        [Test]
        public void WhatNeedsTheNewerFormat_IsSaidBeforeTheExport_AndInItsResult()
        {
            Write("General.yaml", NotificationsGeneral);
            Write("Email.yaml", ServerOnly + "enabled: true\n");
            Write("Pushover.yaml", "enabled: true\n");
            var Choices = new TransferExportChoices(TransferExport.Offer(Folder));
            Assert.That(Choices.NeedsNewer, Is.EqualTo("Because of the Output Notifications, email's own Enabled setting and Pushover's settings, the receiving Campertron must be version 0.7.1 or later: "
                + "an older one can't read these settings and changes nothing."));
            Choices.Choose(TransferEntryKind.General, false);
            Choices.Choose(TransferEntryKind.Email, false);
            Assert.That(Choices.NeedsNewer, Does.StartWith("Because of Pushover's settings, the receiving Campertron"));
            string Target = Path.Join(Folder, "..", "CampertronTransferFormatTwo-" + Guid.NewGuid().ToString("N") + ".campertron-settings");
            try
            {
                TransferExportOutcome Done = TransferExportFlow.Export(Folder, Choices.Selection(), null, Target, false);
                Assert.That(Done.Message, Does.EndWith(", not encrypted. Reading it needs Campertron 0.7.1 or later."));
            }
            finally
            {
                File.Delete(Target);
            }
            Choices.Choose(TransferEntryKind.Pushover, false);
            Assert.That(Choices.NeedsNewer, Is.Null);
        }

        // ---- each reader reads its own format ----

        [TestCase("pushover", "Pushover.yaml", "enabled: true\n")]
        [TestCase("secret-pushover-token", "pushoverToken", PushoverTokenCanary)]
        [TestCase("secret-pushover-user", "pushoverUser", PushoverUserCanary)]
        public void AKindOfFormatTwo_InAFormatOnePackage_RefusesItWhole(string Kind, string Name, string Text_)
        {
            var Entries = new[] { ("general", "General.yaml", "outputTo: Console\n"), (Kind, Name, Text_) };
            TransferReadResult One = Read(Bytes(PlainJson(PayloadJson(Entries))));
            Assert.That((One.Package, One.Failure!.Problem), Is.EqualTo(((TransferPackage?)null, TransferProblem.UnknownKind)), "as Campertron until v0.7.0 answers it");
            Assert.That(Problem(HandEncrypted(PayloadJson(Entries)), PassphraseCanary), Is.EqualTo(TransferProblem.UnknownKind), "encrypted too");
        }

        // the test's own writer, from the design's text: what it writes as format 2 is read, plain and encrypted
        [Test]
        public void FormatTwo_WrittenFromTheDesignsText_IsRead_PlainAndEncrypted()
        {
            var Files = new[] { ("general", "General.yaml", NotificationsGeneral), ("pushover", "Pushover.yaml", "enabled: true\n") };
            TransferReadResult Plain_ = Read(Bytes(PlainJson(PayloadJson(Files, Version: 2), Version: "2")));
            Assert.That(Plain_.Failure?.Message, Is.Null);
            Assert.That((Plain_.Package!.FormatVersion, Plain_.Package.Entries.Count), Is.EqualTo((2, 2)));
            var WithSecrets = Files.Concat(new[] { ("secret-pushover-token", "pushoverToken", PushoverTokenCanary), ("secret-pushover-user", "pushoverUser", PushoverUserCanary) }).ToArray();
            byte[] Encrypted_ = HandEncrypted(Bytes(PayloadJson(WithSecrets, Version: 2)), Version: "2");
            TransferReadResult Opened = TransferPackageReader.Open(Encrypted_);
            Assert.That(Opened.Locked, Is.Not.Null);
            TransferPackage Read_ = Read(Encrypted_, PassphraseCanary).Package!;
            Assert.That((Read_.FormatVersion, Read_.Encrypted), Is.EqualTo((2, true)));
            Assert.That(Read_.Entries.Select(E => E.Kind), Is.EqualTo(new[] { TransferEntryKind.General, TransferEntryKind.Pushover, TransferEntryKind.SecretPushoverToken, TransferEntryKind.SecretPushoverUser }));
            AssertNoCanary("the encrypted package", Encrypted_, PushoverTokenCanary, PushoverUserCanary, PassphraseCanary);
            // a secret in the plain form stays refused in format 2
            Assert.That(Problem(Bytes(PlainJson(PayloadJson(WithSecrets, Version: 2), Version: "2"))), Is.EqualTo(TransferProblem.SecretNotEncrypted));
            Assert.That(Problem(Bytes(PlainJson(PayloadJson(new[] { ("general", "General.yaml", "x: 1\n"), ("pushover", "Pushover.yaml ", "enabled: true\n") }, Version: 2), Version: "2"))), Is.EqualTo(TransferProblem.NameRefused));
            Assert.That(Problem(Bytes(PlainJson(PayloadJson(new[] { ("web", "Web.yaml", "x: 1\n") }, Version: 2), Version: "2"))), Is.EqualTo(TransferProblem.UnknownKind));
        }

        // a later minor use of format 2: a package that says 2 and needs nothing of it is read as what it says
        [Test]
        public void AFormatTwoPackage_ThatNeedsNothingNew_IsStillRead()
        {
            TransferPackage Package_ = Read(Bytes(PlainJson(PayloadJson(new[] { ("general", "General.yaml", "outputTo: Console\n") }, Version: 2), Version: "2"))).Package!;
            Assert.That((Package_.FormatVersion, Package_.Entries.Single().Name), Is.EqualTo((2, "General.yaml")));
        }

        // the header's version can't be exchanged for the other: the list's hash and the encryption's associated data hold it
        [Test]
        public void TheVersion_CanNotBeExchanged_InEitherEnvelope()
        {
            byte[] One = Plain(Package(General())), Two = Plain(Package(Pushover()));
            Assert.That(Problem(Changed(One, "\"campertronSettingsPackage\": 1", "\"campertronSettingsPackage\": 2")), Is.EqualTo(TransferProblem.Damaged));
            Assert.That(Read(Changed(Two, "\"campertronSettingsPackage\": 2", "\"campertronSettingsPackage\": 1")).Package, Is.Null);
            byte[] Locked = Encrypted(Package(Pushover(), PushoverTokenSecret()));
            Assert.That(Read(Locked, PassphraseCanary).Package!.FormatVersion, Is.EqualTo(2));
            Assert.That(Problem(Changed(Locked, "\"campertronSettingsPackage\": 2", "\"campertronSettingsPackage\": 1"), PassphraseCanary), Is.EqualTo(Problem(Locked, "a wrong passphrase")));
            byte[] LockedOne = Encrypted(Package(Email(), SmtpSecret()));
            Assert.That(Problem(Changed(LockedOne, "\"campertronSettingsPackage\": 1", "\"campertronSettingsPackage\": 2"), PassphraseCanary), Is.EqualTo(Problem(LockedOne, "a wrong passphrase")));
        }

        [Test]
        public void ACorruptedFormatTwoPackage_IsRefused_AsFormatOneIs()
        {
            byte[] Good = Plain(Package(Pushover(), Search("Trip.yaml")));
            Assert.That(Problem(Good), Is.Null);
            Assert.That(Problem(Good[..^20]), Is.EqualTo(TransferProblem.Damaged));
            Assert.That(Problem(Changed(Good, "enabled: true", "enabled: fals")), Is.EqualTo(TransferProblem.Damaged), "a text that is not its hash's");
            Assert.That(Problem(Changed(Good, "\"kind\": \"pushover\"", "\"kind\": \"Pushover\"")), Is.EqualTo(TransferProblem.UnknownKind));
            byte[] Locked = Encrypted(Package(Pushover(), PushoverUserSecret()));
            string Cipher = MemberOf(Locked, "ciphertext");
            Assert.That(Problem(WithMember(Locked, "ciphertext", Q(FlipBase64(Cipher))), PassphraseCanary), Is.EqualTo(Problem(Locked, "a wrong passphrase")));
        }

        // a secret without its settings file, or twice: format 1's rules for format 2's kinds
        [Test]
        public void ThePushoverSecrets_FollowTheSecretsRules()
        {
            Assert.That(TransferPackage.Create(ExportedBy, new[] { General(), PushoverTokenSecret() }, out TransferFailure? Failure), Is.Null);
            Assert.That(Failure!.Problem, Is.EqualTo(TransferProblem.SecretWithoutItsFile));
            Assert.That(Failure.Message, Does.Contain("the Pushover application token").And.Not.Contain(PushoverTokenCanary));
            TransferPackage.Create(ExportedBy, new[] { Pushover(), PushoverUserSecret(), PushoverUserSecret() }, out Failure);
            Assert.That(Failure!.Problem, Is.EqualTo(TransferProblem.DuplicateName));
            Assert.That(TransferPackageWriter.WritePlain(Package(Pushover(), PushoverUserSecret())).Failure!.Problem, Is.EqualTo(TransferProblem.SecretNotEncrypted));
            Assert.That(TransferFormat.Kinds.Where(K => TransferFormat.IsSecret(K.Kind)).Select(K => TransferFormat.OwnerOf(TransferFormat.SecretOf(K.Kind))),
                Is.EqualTo(new[] { TransferEntryKind.Email, TransferEntryKind.Ntfy, TransferEntryKind.Ntfy, TransferEntryKind.Pushover, TransferEntryKind.Pushover,
                    TransferEntryKind.OpenClaw, TransferEntryKind.Webhook, TransferEntryKind.Webhook }));
        }

        // ---- a search named Pushover.yaml from an earlier version ----

        [TestCase("Pushover.yaml", "1")]
        [TestCase("pushover.yaml", "1")]
        [TestCase("Pushover.yaml", "2")]
        public void ASearchNamedPushoverYaml_RefusesThePackage_WithWhatToDo(string Name, string Version)
        {
            var Entries = new[] { ("general", "General.yaml", "outputTo: Console\n"), ("search", Name, "displayName: Trip\ncampgroundID: '1'\n") };
            TransferReadResult Result = Read(Bytes(PlainJson(PayloadJson(Entries, Version: int.Parse(Version)), Version: Version)));
            Assert.That(Result.Package, Is.Null, "never read without it, never as Pushover's settings");
            Assert.That(Result.Failure!.Problem, Is.EqualTo(TransferProblem.SearchNamedPushover));
            Assert.That(Result.Failure.Message, Is.EqualTo("This settings package holds a search file named Pushover.yaml, which is now the name of Pushover's settings, so none of it can be read. "
                + "Rename that search file where the package was made, then export or send it again."));
            Assert.That(TransferPackage.Create(ExportedBy, new[] { Search(Name) }, out TransferFailure? Failure), Is.Null);
            Assert.That(Failure!.Problem, Is.EqualTo(TransferProblem.SearchNamedPushover));
            // another kind of that spelling is a refused name, as every other
            Assert.That(Problem(Bytes(PlainJson(PayloadJson(new[] { ("email", "Pushover.yaml", "x: 1\n") })))), Is.EqualTo(TransferProblem.NameRefused));
        }

        // the same for OpenClaw.yaml, a search's name like any other until v0.7.1 (v0.7.2's PR 3); no format carries OpenClaw's settings yet
        [TestCase("OpenClaw.yaml", "1")]
        [TestCase("openclaw.yaml", "2")]
        public void ASearchNamedOpenClawYaml_RefusesThePackage_WithWhatToDo(string Name, string Version)
        {
            var Entries = new[] { ("general", "General.yaml", "outputTo: Console\n"), ("search", Name, "displayName: Trip\ncampgroundID: '1'\n") };
            TransferReadResult Result = Read(Bytes(PlainJson(PayloadJson(Entries, Version: int.Parse(Version)), Version: Version)));
            Assert.That((Result.Package == null, Result.Failure!.Problem), Is.EqualTo((true, TransferProblem.SearchNamedOpenClaw)));
            Assert.That(Result.Failure.Message, Is.EqualTo("This settings package holds a search file named OpenClaw.yaml, which is now the name of OpenClaw's settings, so none of it can be read. "
                + "Rename that search file where the package was made, then export or send it again."));
            Assert.That(TransferPackage.Create(ExportedBy, new[] { Search(Name) }, out TransferFailure? Failure), Is.Null);
            Assert.That(Failure!.Problem, Is.EqualTo(TransferProblem.SearchNamedOpenClaw));
        }

        // the same for Webhook.yaml (v0.7.2's PR 5)
        [TestCase("Webhook.yaml", "1")]
        [TestCase("WEBHOOK.yaml", "2")]
        public void ASearchNamedWebhookYaml_RefusesThePackage_WithWhatToDo(string Name, string Version)
        {
            var Entries = new[] { ("general", "General.yaml", "outputTo: Console\n"), ("search", Name, "displayName: Trip\ncampgroundID: '1'\n") };
            TransferReadResult Result = Read(Bytes(PlainJson(PayloadJson(Entries, Version: int.Parse(Version)), Version: Version)));
            Assert.That((Result.Package == null, Result.Failure!.Problem), Is.EqualTo((true, TransferProblem.SearchNamedWebhook)));
            Assert.That(Result.Failure.Message, Is.EqualTo("This settings package holds a search file named Webhook.yaml, which is now the name of the webhook's settings, so none of it can be read. "
                + "Rename that search file where the package was made, then export or send it again."));
            Assert.That(TransferPackage.Create(ExportedBy, new[] { Search(Name) }, out TransferFailure? Failure), Is.Null);
            Assert.That(Failure!.Problem, Is.EqualTo(TransferProblem.SearchNamedWebhook));
        }

        // ---- what an export offers and reads of Pushover.yaml ----

        [Test]
        public void PushoversSettings_AreExported_WithoutThisComputersKeys_ByTextEdits()
        {
            Write("Pushover.yaml", "# on this computer\nenabled: true # every trip\nappToken: " + PushoverTokenCanary + "\nuserKeyFile: " + In("user.key") + "\n# the end\n");
            File.WriteAllText(In("user.key"), PushoverUserCanary);
            TransferExportResult Result = ExportOf(new TransferExportSelection { Pushover = true });
            Assert.That(Result.Encrypted, Is.False);
            Assert.That(TextOf(ReadBack(Result), "Pushover.yaml"), Is.EqualTo("# on this computer\nenabled: true # every trip\n# the end\n"));
            AssertNoCanary("the package", Result.Package!, PushoverTokenCanary, PushoverUserCanary, Folder);
        }

        // each credential by itself, from its own source: the text of one, the file of the other
        [Test]
        public void EachCredential_IsExportedOnlyWhenChosen_FromItsOwnSource_InTheEncryptedPackage()
        {
            Write("Pushover.yaml", "enabled: true\nappToken: " + PushoverTokenCanary + "\nuserKeyFile: " + In("user.key") + "\n");
            File.WriteAllText(In("user.key"), PushoverUserCanary + "\n");
            TransferExportResult Both = ExportOf(new TransferExportSelection { Pushover = true, PushoverToken = true, PushoverUser = true }, PassphraseCanary);
            Assert.That((Both.Encrypted, Both.FormatVersion), Is.EqualTo((true, 2)));
            AssertNoCanary("the encrypted package", Both.Package!, PushoverTokenCanary, PushoverUserCanary, PassphraseCanary, Folder);
            Assert.That(Contents(ReadBack(Both, PassphraseCanary)), Is.EqualTo(new[] { Pushover(), PushoverTokenSecret(), PushoverUserSecret() }));
            TransferExportResult One = ExportOf(new TransferExportSelection { Pushover = true, PushoverUser = true }, PassphraseCanary);
            Assert.That(Contents(ReadBack(One, PassphraseCanary)), Is.EqualTo(new[] { Pushover(), PushoverUserSecret() }));
            Assert.That(ExportOf(new TransferExportSelection { Pushover = true, PushoverUser = true }).Failure, Is.Not.Null, "never without a passphrase");
        }

        [Test]
        public void ThePushoverCredentials_AreOfferedByTheirSource_NeverAVariablesValue()
        {
            TransferFailure? Note(TransferSecretKind Secret) => TransferExport.Offer(Folder).SecretNote(Secret, new TransferExportSelection { Pushover = true });
            const TransferSecretKind Token = TransferSecretKind.PushoverToken, User = TransferSecretKind.PushoverUser;
            Assert.That(Note(Token)!.Problem, Is.EqualTo(TransferProblem.ExportSecretWithoutFile), "no Pushover.yaml");
            Write("Pushover.yaml", "enabled: true\n");
            Assert.That(Note(Token)!.Message, Is.EqualTo("There is no Pushover application token in Pushover.yaml or in a file to export."));
            Assert.That(Note(User)!.Message, Is.EqualTo("There is no Pushover user key in Pushover.yaml or in a file to export."));
            // the plain text: usable, then one that is not in Pushover's form
            Write("Pushover.yaml", PlainPushover);
            Assert.That((Note(Token), Note(User)), Is.EqualTo(((TransferFailure?)null, (TransferFailure?)null)));
            Write("Pushover.yaml", "enabled: true\nappToken: too-short\n");
            Assert.That(Note(Token)!.Message, Is.EqualTo("The Pushover application token can't be exported: it is not 30 letters and digits, as Pushover's are."));
            // a file that does not exist: never replaced by the text beside it
            Write("Pushover.yaml", PlainPushover + "appTokenFile: " + In("absent") + "\n");
            Assert.That(Note(Token)!.Problem, Is.EqualTo(TransferProblem.ExportSecretFileUnusable));
            Assert.That(Note(Token)!.Message, Does.Not.Contain(Folder));
            TransferExportResult Refused = ExportOf(new TransferExportSelection { Pushover = true, PushoverToken = true }, PassphraseCanary);
            Assert.That((Refused.Package, Refused.Failure!.Problem), Is.EqualTo(((byte[]?)null, TransferProblem.ExportSecretFileUnusable)));
            // a variable that is set comes before the text, and is never exported
            Write("Pushover.yaml", PlainPushover);
            PushoverVariablesSet.Add(PushoverCredentials.AppTokenVariable);
            Assert.That(Note(Token)!.Message, Is.EqualTo("The Pushover application token comes only from the environment variable CAMPERTRON_PUSHOVER_TOKEN, which Campertron never exports; set it on the other computer too."));
            Assert.That(Note(User), Is.Null, "each by itself");
            Refused = ExportOf(new TransferExportSelection { Pushover = true, PushoverToken = true }, PassphraseCanary);
            Assert.That(Refused.Failure!.Problem, Is.EqualTo(TransferProblem.ExportSecretFromEnvironment));
            TransferExportResult Rest = ExportOf(new TransferExportSelection { Pushover = true, PushoverUser = true }, PassphraseCanary);
            Assert.That(ReadBack(Rest, PassphraseCanary).Entries.Select(E => E.Text), Has.None.Contains(PushoverVariableCanary));
            // its Pushover.yaml is not part of the export
            Assert.That(TransferExport.Offer(Folder).SecretNote(User, new TransferExportSelection { General = true })!.Message, Does.Contain("Pushover.yaml"));
        }

        // a file whose text is not a credential stops the export when it is read, with nothing written
        [Test]
        public void ACredentialFileWithSomethingElse_StopsTheExport_AndIsNotRepeated()
        {
            const string NotOne = "CANARY-smtp-3f9a1c7e5b2d4086";
            Write("Pushover.yaml", "enabled: true\nappTokenFile: " + In("app.token") + "\n");
            File.WriteAllText(In("app.token"), NotOne);
            TransferExportResult Result = ExportOf(new TransferExportSelection { Pushover = true, PushoverToken = true }, PassphraseCanary);
            Assert.That(Result.Package, Is.Null);
            Assert.That(Result.Failure!.Message, Does.Contain("the Pushover application token").IgnoreCase.And.Not.Contain(NotOne).And.Not.Contain(Folder));
            AssertNoCanary("the refusal", Result.Failure.Message, Result.ToString());
        }

        [Test]
        public void ACredentialInAComment_OrASettingTheLoaderRefuses_StopsTheExport_OfThatFileByName()
        {
            Write("Pushover.yaml", "# was " + PushoverTokenCanary + "\nenabled: true\nappToken: " + PushoverTokenCanary + "\n");
            TransferExportResult Result = ExportOf(new TransferExportSelection { Pushover = true });
            Assert.That(Result.Failure!.Message, Is.EqualTo("Pushover.yaml holds its application token or user key outside that setting too (for example in a comment), so it can't be exported."));
            foreach (string Malformed in new[] { "enabled: perhaps\n", "enabled: true\nsound: siren\n", "enabled: [true\n" })
            {
                Write("Pushover.yaml", Malformed);
                Result = ExportOf(new TransferExportSelection { Pushover = true });
                Assert.That((Result.Package, Result.Failure?.Problem), Is.EqualTo(((byte[]?)null, (TransferProblem?)TransferProblem.ExportFileRefused)), Malformed);
                Assert.That(Result.Failure!.Message, Does.StartWith("Pushover.yaml ").And.Not.Contain("siren").And.Not.Contain("perhaps"));
            }
        }
    }
}
