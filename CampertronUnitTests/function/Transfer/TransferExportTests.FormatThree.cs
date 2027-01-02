using System.Security.Cryptography;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Flow;

namespace CampertronUnitTests.function.Transfer
{
    // Format 3 of the settings package (v0.7.2's PR 6; v0.4.0-settings-transfer.md §Format 3): format 2 with OpenClaw's and the
    // webhook's settings and their three secrets. Which format an export gets, what each reader takes and refuses, format 2's
    // bytes as v0.7.1 wrote them, and what an export offers, reads and leaves out of the two files. A part of
    // TransferExportTests, so that the Windows job, which names that class, runs these too.
    public partial class TransferExportTests
    {
        private Func<string, string?> OriginalBearerEnvironment = null!;
        private readonly HashSet<string> BearerVariablesSet = new();

        [SetUp]
        public void GiveNoBearerVariable()
        {
            OriginalBearerEnvironment = BearerTokens.GetEnvironment;
            BearerVariablesSet.Clear();
            BearerTokens.GetEnvironment = Name => BearerVariablesSet.Contains(Name) ? EnvironmentCanary : null;
        }

        [TearDown]
        public void RestoreBearerVariables() => BearerTokens.GetEnvironment = OriginalBearerEnvironment;

        private const string OpenClawWhy = "OpenClaw's settings", WebhookWhy = "the webhook's settings";
        private const string PlainOpenClaw = "# on this computer\nenabled: true\nserver: https://claw.example.com\ntoken: " + OpenClawTokenCanary + "\nmode: Wake\n";
        private const string PlainWebhook = "# on this computer\nenabled: true\nurl: " + WebhookAddress + "\ntoken: " + WebhookTokenCanary + "\ntimeoutSeconds: 20\n";

        // ---- the older formats stay what they were ----

        // the bytes that v0.7.1's writer (5594ee5) wrote of the same entries: kept here by their length and hash
        [Test]
        public void APackageOfFormatTwo_IsByteForByte_WhatTheEarlierVersionWrote()
        {
            byte[] Now = Plain(Package(General(NotificationsGeneral), Email(ServerOnly + "enabled: true\n"), Ntfy(), Pushover(), Search("Trip.yaml")));
            Assert.That(Text(Now), Does.StartWith("{\n  \"campertronSettingsPackage\": 2,"));
            Assert.That((Now.Length, System.Convert.ToHexStringLower(SHA256.HashData(Now))), Is.EqualTo((1364, "2358c431b408b517094b07ed623701d86a1669a493285280f9efe1a85130c501")));
        }

        [TestCase(null, null, 2, OutputWhy, PushoverWhy)]
        [TestCase("enabled: false\n", null, 3, OpenClawWhy, Description = "off is a setting too")]
        [TestCase(null, "enabled: false\n", 3, WebhookWhy)]
        [TestCase("enabled: true\nserver: https://claw.example.com\n", "enabled: true\n", 3, OpenClawWhy, WebhookWhy)]
        public void TheFormat_IsThree_OnlyWithOpenClawOrTheWebhook_AndOnlyTheyAreNamedAsItsReason(string? OpenClaw_, string? Webhook_, int Format, params string[] Why)
        {
            Write("General.yaml", NotificationsGeneral);
            Write("Pushover.yaml", "enabled: true\n");
            if (OpenClaw_ != null)
            {
                Write("OpenClaw.yaml", OpenClaw_);
            }
            if (Webhook_ != null)
            {
                Write("Webhook.yaml", Webhook_);
            }
            TransferExportOffer Offer = TransferExport.Offer(Folder);
            var All = new TransferExportSelection { General = true, Pushover = true, OpenClaw = OpenClaw_ != null, Webhook = Webhook_ != null };
            TransferExportResult Result = ExportOf(All);
            TransferPackage Package_ = ReadBack(Result);
            Assert.That((Result.FormatVersion, Package_.FormatVersion), Is.EqualTo((Format, Format)));
            (int Needed, IReadOnlyList<string> Words) = Offer.NeedsNewer(All);
            Assert.That(Needed, Is.EqualTo(Format));
            Assert.That(Words, Is.EqualTo(Why));
            Assert.That(OpenClaw_ == null || TextOf(Package_, "OpenClaw.yaml") == OpenClaw_, Is.True);
            Assert.That(Webhook_ == null || TextOf(Package_, "Webhook.yaml") == Webhook_, Is.True);
            // without the two the rest is format 2 again
            Assert.That(ExportOf(new TransferExportSelection { General = true, Pushover = true }).FormatVersion, Is.EqualTo(2));
        }

        [Test]
        public void WhatNeedsFormatThree_IsSaidBeforeTheExport_AndInItsResult()
        {
            Write("General.yaml", NotificationsGeneral);
            Write("OpenClaw.yaml", "enabled: false\n");
            Write("Webhook.yaml", "enabled: false\n");
            var Choices = new TransferExportChoices(TransferExport.Offer(Folder));
            Assert.That(Choices.NeedsNewer, Is.EqualTo("Because of OpenClaw's settings and the webhook's settings, the receiving Campertron must be version 0.7.2 or later: "
                + "an older one can't read these settings and changes nothing."));
            Assert.That(TransferFlowWording.Exported(3, false, 0, 3), Does.EndWith("Reading it needs Campertron 0.7.2 or later."));
            Choices.Choose(TransferEntryKind.OpenClaw, false);
            Assert.That(Choices.NeedsNewer, Does.StartWith("Because of the webhook's settings, the receiving Campertron must be version 0.7.2"));
            Choices.Choose(TransferEntryKind.Webhook, false);
            Assert.That(Choices.NeedsNewer, Does.StartWith("Because of the Output Notifications, the receiving Campertron must be version 0.7.1"));
        }

        // ---- each reader reads its own format ----

        [TestCase("openclaw", "OpenClaw.yaml", "enabled: true\n")]
        [TestCase("webhook", "Webhook.yaml", "enabled: true\n")]
        [TestCase("secret-openclaw-token", "openClawToken", OpenClawTokenCanary)]
        [TestCase("secret-webhook-url", "webhookUrl", WebhookAddress)]
        [TestCase("secret-webhook-token", "webhookToken", WebhookTokenCanary)]
        public void AKindOfFormatThree_InAnOlderFormatsPackage_RefusesItWhole(string Kind, string Name, string Text_)
        {
            var Entries = new[] { ("general", "General.yaml", "outputTo: Console\n"), (Kind, Name, Text_) };
            foreach (int Version in new[] { 1, 2 })
            {
                TransferReadResult Result = Read(Bytes(PlainJson(PayloadJson(Entries, Version: Version), Version: Version.ToString())));
                Assert.That((Result.Package, Result.Failure!.Problem), Is.EqualTo(((TransferPackage?)null, TransferProblem.UnknownKind)), "format " + Version);
            }
        }

        // the test's own writer, from the design's text: what it writes as format 3 is read, plain and encrypted
        [Test]
        public void FormatThree_WrittenFromTheDesignsText_IsRead_PlainAndEncrypted()
        {
            var Files = new[] { ("general", "General.yaml", NotificationsGeneral), ("pushover", "Pushover.yaml", "enabled: true\n"), ("openclaw", "OpenClaw.yaml", "enabled: true\n"), ("webhook", "Webhook.yaml", "enabled: true\n") };
            TransferReadResult Plain_ = Read(Bytes(PlainJson(PayloadJson(Files, Version: 3), Version: "3")));
            Assert.That(Plain_.Failure?.Message, Is.Null);
            Assert.That((Plain_.Package!.FormatVersion, Plain_.Package.Entries.Count), Is.EqualTo((3, 4)));
            var WithSecrets = Files.Concat(new[] { ("secret-openclaw-token", "openClawToken", OpenClawTokenCanary), ("secret-webhook-url", "webhookUrl", WebhookAddress), ("secret-webhook-token", "webhookToken", WebhookTokenCanary) }).ToArray();
            byte[] Encrypted_ = HandEncrypted(Bytes(PayloadJson(WithSecrets, Version: 3)), Version: "3");
            TransferPackage Read_ = Read(Encrypted_, PassphraseCanary).Package!;
            Assert.That((Read_.FormatVersion, Read_.Encrypted), Is.EqualTo((3, true)));
            Assert.That(Read_.Entries.Select(E => E.Kind), Is.EqualTo(new[] { TransferEntryKind.General, TransferEntryKind.Pushover, TransferEntryKind.OpenClaw, TransferEntryKind.Webhook,
                TransferEntryKind.SecretOpenClawToken, TransferEntryKind.SecretWebhookUrl, TransferEntryKind.SecretWebhookToken }));
            AssertNoCanary("the encrypted package", Encrypted_, OpenClawTokenCanary, WebhookPathCanary, WebhookQueryCanary, WebhookTokenCanary, PassphraseCanary);
            Assert.That(Problem(Bytes(PlainJson(PayloadJson(WithSecrets, Version: 3), Version: "3"))), Is.EqualTo(TransferProblem.SecretNotEncrypted));
            Assert.That(Problem(Bytes(PlainJson(PayloadJson(new[] { ("webhook", "webhook.yaml", "enabled: true\n") }, Version: 3), Version: "3"))), Is.EqualTo(TransferProblem.NameRefused));
            Assert.That(Problem(Bytes(PlainJson(PayloadJson(new[] { ("web", "Web.yaml", "x: 1\n") }, Version: 3), Version: "3"))), Is.EqualTo(TransferProblem.UnknownKind));
        }

        [Test]
        public void TheVersionThree_CanNotBeExchanged_InEitherEnvelope()
        {
            byte[] Three = Plain(Package(OpenClaw(), Webhook()));
            Assert.That(Read(Changed(Three, "\"campertronSettingsPackage\": 3", "\"campertronSettingsPackage\": 2")).Package, Is.Null);
            byte[] Locked = Encrypted(Package(Webhook(), WebhookUrlSecret()));
            Assert.That(Read(Locked, PassphraseCanary).Package!.FormatVersion, Is.EqualTo(3));
            foreach (string Other in new[] { "1", "2" })
            {
                Assert.That(Problem(Changed(Locked, "\"campertronSettingsPackage\": 3", "\"campertronSettingsPackage\": " + Other), PassphraseCanary), Is.EqualTo(Problem(Locked, "a wrong passphrase")));
            }
        }

        [Test]
        public void TheNewSecrets_FollowTheSecretsRules()
        {
            foreach ((TransferEntryKind, string, string) Secret in new[] { OpenClawTokenSecret(), WebhookUrlSecret(), WebhookTokenSecret() })
            {
                Assert.That(TransferPackage.Create(ExportedBy, new[] { General(), Secret }, out TransferFailure? Failure), Is.Null);
                Assert.That(Failure!.Problem, Is.EqualTo(TransferProblem.SecretWithoutItsFile));
                AssertNoCanary("the refusal", Failure.Message);
                TransferPackage.Create(ExportedBy, new[] { OpenClaw(), Webhook(), Secret, Secret }, out Failure);
                Assert.That(Failure!.Problem, Is.EqualTo(TransferProblem.DuplicateName));
                Assert.That(TransferPackageWriter.WritePlain(Package(OpenClaw(), Webhook(), Secret)).Failure!.Problem, Is.EqualTo(TransferProblem.SecretNotEncrypted));
            }
        }

        // ---- what an export offers and reads of the two files ----

        [Test]
        public void TheirSettings_AreExported_WithoutThisComputersKeys_ByTextEdits()
        {
            Write("OpenClaw.yaml", "# mine\nenabled: true # all trips\nserver: https://claw.example.com\ntoken: " + OpenClawTokenCanary + "\ntokenFile: " + In("claw.token") + "\nmode: Wake\n# the end\n");
            Write("Webhook.yaml", "# mine\nenabled: true\nurl: " + WebhookAddress + "\ntoken: " + WebhookTokenCanary + "\ntokenFile: " + In("hook.token") + "\ntimeoutSeconds: 20\n# the end\n");
            TransferExportResult Result = ExportOf(new TransferExportSelection { OpenClaw = true, Webhook = true });
            Assert.That(Result.Encrypted, Is.False);
            TransferPackage Package_ = ReadBack(Result);
            Assert.That(TextOf(Package_, "OpenClaw.yaml"), Is.EqualTo("# mine\nenabled: true # all trips\nserver: https://claw.example.com\nmode: Wake\n# the end\n"));
            Assert.That(TextOf(Package_, "Webhook.yaml"), Is.EqualTo("# mine\nenabled: true\ntimeoutSeconds: 20\n# the end\n"));
            AssertNoCanary("the package", Result.Package!, OpenClawTokenCanary, WebhookTokenCanary, WebhookPathCanary, WebhookQueryCanary, Folder);
        }

        // each secret by itself, from its own source: the text or the file
        [TestCase(false)]
        [TestCase(true)]
        public void EachSecret_IsExportedOnlyWhenChosen_FromItsOwnSource_InTheEncryptedPackage(bool FromFiles)
        {
            Write("OpenClaw.yaml", "enabled: true\n" + (FromFiles ? "tokenFile: " + In("claw.token") : "token: " + OpenClawTokenCanary) + "\n");
            Write("Webhook.yaml", "enabled: true\nurl: " + WebhookAddress + "\n" + (FromFiles ? "tokenFile: " + In("hook.token") : "token: " + WebhookTokenCanary) + "\n");
            if (FromFiles)
            {
                File.WriteAllText(In("claw.token"), OpenClawTokenCanary + "\n");
                File.WriteAllText(In("hook.token"), WebhookTokenCanary);
            }
            var Files = new (TransferEntryKind, string, string)[] { OpenClaw("enabled: true\n"), Webhook("enabled: true\n") };
            TransferExportResult All = ExportOf(new TransferExportSelection { OpenClaw = true, Webhook = true, OpenClawToken = true, WebhookUrl = true, WebhookToken = true }, PassphraseCanary);
            Assert.That((All.Encrypted, All.FormatVersion), Is.EqualTo((true, 3)), All.Failure?.Message);
            AssertNoCanary("the encrypted package", All.Package!, OpenClawTokenCanary, WebhookTokenCanary, WebhookPathCanary, WebhookQueryCanary, PassphraseCanary, Folder);
            Assert.That(Contents(ReadBack(All, PassphraseCanary)), Is.EqualTo(Files.Concat(new[] { OpenClawTokenSecret(), WebhookUrlSecret(), WebhookTokenSecret() })));
            foreach ((TransferExportSelection Selection, (TransferEntryKind, string, string) Secret) in new[]
            {
                (new TransferExportSelection { OpenClaw = true, Webhook = true, OpenClawToken = true }, OpenClawTokenSecret()),
                (new TransferExportSelection { OpenClaw = true, Webhook = true, WebhookUrl = true }, WebhookUrlSecret()),
                (new TransferExportSelection { OpenClaw = true, Webhook = true, WebhookToken = true }, WebhookTokenSecret())
            })
            {
                Assert.That(Contents(ReadBack(ExportOf(Selection, PassphraseCanary), PassphraseCanary)), Is.EqualTo(Files.Append(Secret)));
                Assert.That(ExportOf(Selection).Failure, Is.Not.Null, "never without a passphrase");
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TheTokens_AreOfferedByTheirSource_NeverAVariablesValue(bool OfOpenClaw)
        {
            TransferSecretKind Secret = OfOpenClaw ? TransferSecretKind.OpenClawToken : TransferSecretKind.WebhookToken;
            string File_ = OfOpenClaw ? "OpenClaw.yaml" : "Webhook.yaml", Plain_ = OfOpenClaw ? PlainOpenClaw : PlainWebhook;
            var Chosen = new TransferExportSelection { OpenClaw = OfOpenClaw, Webhook = !OfOpenClaw, OpenClawToken = OfOpenClaw, WebhookToken = !OfOpenClaw };
            TransferFailure? Note() => TransferExport.Offer(Folder).SecretNote(Secret, Chosen);
            Assert.That(Note()!.Problem, Is.EqualTo(TransferProblem.ExportSecretWithoutFile));
            Write(File_, "enabled: true\n");
            Assert.That(Note()!.Message, Is.EqualTo(OfOpenClaw ? "There is no OpenClaw hook token in OpenClaw.yaml or in a file to export." : "There is no webhook token in Webhook.yaml or in a file to export."));
            Write(File_, Plain_);
            Assert.That(Note(), Is.Null);
            // one that a header can't carry
            Write(File_, "enabled: true\ntoken: two words\n");
            Assert.That(Note()!.Problem, Is.EqualTo(TransferProblem.ExportSecretUnusable));
            Assert.That(Note()!.Message, Does.Contain("characters a token can't have").And.Not.Contain("two words"));
            // a file that does not exist: never replaced by the text beside it
            Write(File_, Plain_ + "tokenFile: " + In("absent") + "\n");
            Assert.That(Note()!.Problem, Is.EqualTo(TransferProblem.ExportSecretFileUnusable));
            TransferExportResult Refused = ExportOf(Chosen, PassphraseCanary);
            Assert.That((Refused.Package, Refused.Failure!.Problem), Is.EqualTo(((byte[]?)null, TransferProblem.ExportSecretFileUnusable)));
            Assert.That(Refused.Failure.Message, Does.Not.Contain(Folder));
            // a file whose text no header can carry stops the export when it is read, and is not repeated
            File.WriteAllText(In("odd.token"), "two words");
            Write(File_, "enabled: true\ntokenFile: " + In("odd.token") + "\n");
            Refused = ExportOf(Chosen, PassphraseCanary);
            Assert.That(Refused.Failure!.Message, Does.Contain("characters a token can't have").And.Not.Contain("two words").And.Not.Contain(Folder));
            // a variable that is set comes before the text, and is never exported
            Write(File_, Plain_);
            string Variable = OfOpenClaw ? "CAMPERTRON_OPENCLAW_TOKEN" : "CAMPERTRON_WEBHOOK_TOKEN";
            BearerVariablesSet.Add(Variable);
            Assert.That(Note()!.Problem, Is.EqualTo(TransferProblem.ExportSecretFromEnvironment));
            Assert.That(Note()!.Message, Does.Contain(Variable).And.Not.Contain(EnvironmentCanary));
            Refused = ExportOf(Chosen, PassphraseCanary);
            Assert.That((Refused.Package, Refused.Failure!.Problem), Is.EqualTo(((byte[]?)null, TransferProblem.ExportSecretFromEnvironment)));
        }

        [Test]
        public void TheAddress_IsOfferedWhereItCouldBeUsed_AndNeverRepeated()
        {
            var Chosen = new TransferExportSelection { Webhook = true, WebhookUrl = true };
            TransferFailure? Note() => TransferExport.Offer(Folder).SecretNote(TransferSecretKind.WebhookUrl, Chosen);
            Assert.That(Note()!.Problem, Is.EqualTo(TransferProblem.ExportSecretWithoutFile));
            Write("Webhook.yaml", "enabled: true\n");
            Assert.That(Note()!.Message, Is.EqualTo("There is no webhook address in Webhook.yaml to export."));
            Write("Webhook.yaml", PlainWebhook);
            Assert.That(Note(), Is.Null);
            Write("Webhook.yaml", "enabled: true\nurl: ftp://hooks.example.com/" + WebhookPathCanary + "\n");
            Assert.That(Note()!.Message, Is.EqualTo("The webhook's address can't be exported: it is not an address Campertron can send to."));
            TransferExportResult Refused = ExportOf(Chosen, PassphraseCanary);
            Assert.That((Refused.Package, Refused.Failure!.Problem), Is.EqualTo(((byte[]?)null, TransferProblem.ExportSecretUnusable)));
            AssertNoCanary("the refusal", Refused.Failure.Message, Refused.ToString()!);
        }

        // the address is a secret as a whole and in its parts: a path or a query kept in a comment would carry the key
        [TestCase("OpenClaw.yaml", "# was " + OpenClawTokenCanary)]
        [TestCase("Webhook.yaml", "# was " + WebhookTokenCanary)]
        [TestCase("Webhook.yaml", "# was " + WebhookAddress)]
        [TestCase("Webhook.yaml", "# path /services/" + WebhookPathCanary)]
        [TestCase("Webhook.yaml", "# key=" + WebhookQueryCanary)]
        public void ASecretOutsideItsSetting_KeepsTheFileOut_ByName(string Name, string Comment)
        {
            Write(Name, Comment + "\n" + (Name == "OpenClaw.yaml" ? PlainOpenClaw : PlainWebhook));
            TransferExportResult Result = ExportOf(new TransferExportSelection { OpenClaw = Name == "OpenClaw.yaml", Webhook = Name == "Webhook.yaml" });
            Assert.That((Result.Package, Result.Failure!.Problem, Result.Failure.Name), Is.EqualTo(((byte[]?)null, TransferProblem.ExportFileHoldsSecret, (string?)Name)));
            AssertNoCanary("the refusal", Result.Failure.Message);
        }

        // a token that moved to its file but stayed commented out in the settings: the export reads no file to compare it with
        [TestCase("OpenClaw.yaml", "#token: " + OpenClawTokenCanary, true)]
        [TestCase("Webhook.yaml", "  # token: '" + WebhookTokenCanary + "'", true)]
        [TestCase("Webhook.yaml", "# url: " + WebhookAddress, true)]
        [TestCase("OpenClaw.yaml", "# token: ''", false)]
        [TestCase("OpenClaw.yaml", "# token:", false)]
        [TestCase("Webhook.yaml", "# the bearer token: see the guide", false)]
        public void ACommentedOutSecret_KeepsTheFileOut_ByName(string Name, string Comment, bool Refused)
        {
            Write(Name, "enabled: true\n" + Comment + "\ntokenFile: " + Path.Join(Folder, "my.token") + "\n");
            TransferExportResult Result = ExportOf(new TransferExportSelection { OpenClaw = Name == "OpenClaw.yaml", Webhook = Name == "Webhook.yaml" });
            Assert.That((Result.Package == null, Result.Failure?.Problem), Is.EqualTo((Refused, Refused ? (TransferProblem?)TransferProblem.ExportFileHoldsSecret : null)));
            AssertNoCanary("the refusal", Result.Failure?.Message ?? string.Empty);
        }

        // a short path is a word like another: it does not keep the file from being exported
        [Test]
        public void AShortPath_DoesNotStopTheExport()
        {
            Write("Webhook.yaml", "# goes to /hook\nenabled: true\nurl: https://hooks.example.com/hook\n");
            Assert.That(ExportOf(new TransferExportSelection { Webhook = true }).Failure, Is.Null);
        }

        [TestCase("OpenClaw.yaml", "enabled: true\nmode: Shout\n")]
        [TestCase("Webhook.yaml", "enabled: perhaps\n")]
        [TestCase("Webhook.yaml", "enabled: true\nheader: x\n")]
        [TestCase("OpenClaw.yaml", "displayName: Lake\ncampgroundID: '7'\n", true, Description = "a search that took the name since the offer: no settings of that provider")]
        [TestCase("Webhook.yaml", "displayName: Lake\ncampgroundID: '7'\n", true)]
        public void AFileThatIsNotItsSettings_IsNeverExported(string Name, string Text_, bool Search_ = false)
        {
            Write(Name, Text_);
            TransferExportResult Result = ExportOf(new TransferExportSelection { OpenClaw = Name == "OpenClaw.yaml", Webhook = Name == "Webhook.yaml" });
            Assert.That((Result.Package, Result.Failure?.Problem), Is.EqualTo(((byte[]?)null, (TransferProblem?)(Search_ ? TransferProblem.ExportFileMissing : TransferProblem.ExportFileRefused))));
            Assert.That(Result.Failure!.Message, Does.StartWith(Name + " ").And.Not.Contain("Shout").And.Not.Contain("perhaps").And.Not.Contain("Lake"));
        }
    }
}
