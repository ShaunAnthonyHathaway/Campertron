using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;

namespace CampertronUnitTests.function.Transfer
{
    // An import of OpenClaw's and the webhook's settings (v0.7.2's PR 6; v0.4.0-settings-transfer.md §Format 3): each file with
    // this computer's own token and address kept, an imported token only in a new owner-only file, an imported address only in an
    // owner-only Webhook.yaml, where each provider then sends said before anything is applied, a search of either name never
    // touched, and every failure leaving the folder as it was. A part of TransferSecretImportTests, so that the Windows job,
    // which names that class, runs these too
    public partial class TransferSecretImportTests
    {
        private const string PackageOpenClaw = "# their gateway\nenabled: true\nserver: https://claw.example.com:18789\nmode: Wake\n";
        private const string PackageWebhook = "# their receiver\nenabled: true # on there\ntimeoutSeconds: 20\n";
        private const string ReceiverOpenClaw = "# this computer's gateway\nenabled: false\nserver: http://127.0.0.1:18789\ntoken: " + ReceiverOpenClawTokenCanary + "\n";
        private const string ReceiverAddress = "https://own.example.org/" + ReceiverWebhookPathCanary;
        private const string ReceiverWebhook = "# this computer's receiver\nenabled: false\nurl: " + ReceiverAddress + "\ntoken: " + ReceiverWebhookTokenCanary + "\n";

        private OpenClawConfig Claw() => Yaml.LoadSettingsText<OpenClawConfig>(Read_("OpenClaw.yaml"))!;
        private WebhookConfig Hook() => Yaml.LoadSettingsText<WebhookConfig>(Read_("Webhook.yaml"))!;

        private void ReceiverOfBoth()
        {
            Receiver();
            WriteOwnerOnly("OpenClaw.yaml", ReceiverOpenClaw);
            WriteOwnerOnly("Webhook.yaml", ReceiverWebhook);
        }

        private static readonly Dictionary<string, string[]> Own = new()
        {
            ["Email.yaml"] = new[] { ReceiverPasswordCanary }, ["Ntfy.yaml"] = new[] { ReceiverTopicCanary }
        };

        // ---- the settings and their secrets ----

        [Test]
        public void NewFiles_AreOwnerOnly_TheTokensInNewFilesOfTheirOwn_TheAddressInItsSettings()
        {
            Receiver();
            TransferPreview Preview = PreviewOf(ImportPackage(OpenClaw(PackageOpenClaw), Webhook(PackageWebhook), OpenClawTokenSecret(), WebhookUrlSecret(), WebhookTokenSecret()));
            Assert.That(Preview.Secrets.Select(S => (S.Kind, S.Decision)), Is.EqualTo(new[]
            {
                (TransferSecretKind.OpenClawToken, TransferImportSecretDecision.Imported), (TransferSecretKind.WebhookUrl, TransferImportSecretDecision.Imported),
                (TransferSecretKind.WebhookToken, TransferImportSecretDecision.Imported)
            }));
            IReadOnlyList<string> Lines = Preview.Lines();
            foreach (string Said in new[]
            {
                "OpenClaw's hook token will be imported into a new file of Campertron's that only you can read, and OpenClaw.yaml will name it as the token file; it is not written into OpenClaw.yaml.",
                "The webhook's address will be imported into Webhook.yaml, which only you can read.",
                "The webhook's token will be imported into a new file of Campertron's that only you can read, and Webhook.yaml will name it as the token file; it is not written into Webhook.yaml.",
                "OpenClaw.yaml turns OpenClaw on for this computer. Only Output Notifications looks at that.",
                "Webhook.yaml turns the webhook on for this computer. Only Output Notifications looks at that.",
                "OpenClaw then sends to https://claw.example.com:18789.", "The webhook then sends to https://hooks.example.com."
            })
            {
                Assert.That(Lines, Does.Contain(Said));
            }
            Assert.That(Lines, Has.None.Contains("of this computer is sent to that address"), "it has none");
            TransferApplyResult Result = Applied(Preview);
            Assert.That(Result.Applied, Is.True, Result.Message);
            string ClawToken = SecretFileOf("OpenClaw.token")!, HookToken = SecretFileOf("Webhook.token")!;
            Assert.That(Regex.IsMatch(ClawToken, @"^OpenClaw\.token\.[0-9a-f]{32}$") && Regex.IsMatch(HookToken, @"^Webhook\.token\.[0-9a-f]{32}$"), Is.True);
            Assert.That((Read_(ClawToken), Read_(HookToken)), Is.EqualTo((OpenClawTokenCanary, WebhookTokenCanary)));
            Assert.That(Read_("OpenClaw.yaml"), Does.StartWith(PackageOpenClaw), "the package's text, its comments too");
            Assert.That(Read_("Webhook.yaml"), Does.StartWith(PackageWebhook));
            Assert.That((Claw().Token, Claw().TokenFile, Hook().Token, Hook().TokenFile, Hook().Url), Is.EqualTo(((string?)null, In(ClawToken), (string?)null, In(HookToken), WebhookAddress)));
            Assert.That((BearerTokens.Resolve(Claw()).Value, BearerTokens.Resolve(Hook()).Value), Is.EqualTo((OpenClawTokenCanary, WebhookTokenCanary)), "the monitoring finds both");
            AssertOwnerOnly(In("OpenClaw.yaml"), In("Webhook.yaml"), In(ClawToken), In(HookToken));
            AssertCanariesOnlyIn(new Dictionary<string, string[]>(Own)
            {
                [ClawToken] = new[] { OpenClawTokenCanary }, [HookToken] = new[] { WebhookTokenCanary }, ["Webhook.yaml"] = new[] { WebhookPathCanary, WebhookQueryCanary }
            });
            AssertShowsNoSecretOrPath(Preview, Result);
            Assert.That((Read_("General.yaml"), Read_("Email.yaml"), Read_("Ntfy.yaml")), Is.EqualTo((ReceiverGeneral, ReceiverEmail, ReceiverNtfy)), "what the package does not hold is not touched");
        }

        // a package without a secret says nothing about it: this computer's own stays, and no backup holds one
        [Test]
        public void WithoutSecrets_ThisComputersOwnStay_AndTheBackupsHoldNone()
        {
            ReceiverOfBoth();
            TransferPreview Preview = PreviewOf(ImportPackage(OpenClaw(PackageOpenClaw), Webhook(PackageWebhook)));
            Assert.That(Preview.Kept, Is.EqualTo(new[] { ("OpenClaw.yaml", "token"), ("Webhook.yaml", "url"), ("Webhook.yaml", "token") }));
            TransferApplyResult Result = Applied(Preview);
            Assert.That(Result.Applied, Is.True, Result.Message);
            Assert.That((Claw().Enabled, Claw().Token, Claw().TokenFileWritten, Claw().Server), Is.EqualTo((true, ReceiverOpenClawTokenCanary, false, "https://claw.example.com:18789")));
            Assert.That((Hook().Enabled, Hook().Token, Hook().TokenFileWritten, Hook().Url), Is.EqualTo((true, ReceiverWebhookTokenCanary, false, ReceiverAddress)));
            foreach (string Backup in new[] { "OpenClaw.yaml.bak", "Webhook.yaml.bak" })
            {
                foreach (string Text_ in new[] { Read_(Backup), File.ReadAllText(Path.Join(Folder, TransferBackupSet.FolderName, Backup)) })
                {
                    Assert.That(Text_, Does.Contain("token: ''").And.Contain("# this computer's"));
                    Assert.That(Text_.Contains("url: ''"), Is.EqualTo(Backup == "Webhook.yaml.bak"));
                }
            }
            AssertCanariesOnlyIn(new Dictionary<string, string[]>(Own)
            {
                ["OpenClaw.yaml"] = new[] { ReceiverOpenClawTokenCanary }, ["Webhook.yaml"] = new[] { ReceiverWebhookTokenCanary, ReceiverWebhookPathCanary }
            });
            AssertOwnerOnly(In("OpenClaw.yaml"), In("Webhook.yaml"));
            AssertShowsNoSecretOrPath(Preview, Result);
        }

        // a path of the other computer, or a value someone wrote into the package by hand, is never this computer's
        [Test]
        public void ThePackagesOwnPathsValuesAndAddress_NeverArrive()
        {
            Receiver();
            TransferPreview Preview = PreviewOf(ImportPackage(OpenClaw("enabled: false\ntoken: " + OpenClawTokenCanary + "\ntokenFile: /their/claw\n"),
                Webhook("enabled: false\nurl: " + WebhookAddress + "\ntoken: " + WebhookTokenCanary + "\ntokenFile: /their/hook\n")));
            AssertShowsNoSecretOrPath(Preview);
            Assert.That(Applied(Preview).Applied, Is.True);
            Assert.That((Read_("OpenClaw.yaml"), Read_("Webhook.yaml")), Is.EqualTo(("enabled: false\n", "enabled: false\n")));
            AssertCanariesOnlyIn(Own);
        }

        [Test]
        public void ASecretThatCanNotBeUsed_OrIsLeftOut_IsNotImported_AndTheRestIs()
        {
            ReceiverOfBoth();
            TransferPreview Preview = PreviewOf(ImportPackage(OpenClaw(PackageOpenClaw), Webhook(PackageWebhook), OpenClawTokenSecret("two words"), WebhookUrlSecret("ftp://odd.example.com/x"), WebhookTokenSecret()),
                new TransferImportChoices { SecretsLeftOut = new[] { TransferSecretKind.WebhookToken } });
            Assert.That(Preview.Secrets.Select(S => S.Decision), Is.EqualTo(new[] { TransferImportSecretDecision.RefusedUnusable, TransferImportSecretDecision.RefusedUnusable, TransferImportSecretDecision.LeftOut }));
            Assert.That(Preview.Lines(), Does.Contain("The webhook's address is not imported: it is not an address Campertron can send to. This computer's own address stays as it is."));
            Assert.That(string.Join("\n", Preview.Lines()), Does.Not.Contain("two words").And.Not.Contain("odd.example.com"));
            Assert.That(Applied(Preview).Applied, Is.True);
            Assert.That((Claw().Token, Hook().Url, Hook().Token), Is.EqualTo((ReceiverOpenClawTokenCanary, ReceiverAddress, ReceiverWebhookTokenCanary)));
            Assert.That((SecretFileOf("OpenClaw.token"), SecretFileOf("Webhook.token")), Is.EqualTo(((string?)null, (string?)null)));
            // a file left out: its secrets too
            Preview = PreviewOf(ImportPackage(OpenClaw(PackageOpenClaw), Webhook(PackageWebhook), OpenClawTokenSecret()), new TransferImportChoices { LeftOut = new[] { "OpenClaw.yaml" } });
            Assert.That(Preview.Lines(), Does.Contain("OpenClaw's hook token is not imported, because OpenClaw.yaml is left out of the import."));
        }

        // the address is a secret in the settings file itself: only where nobody else can read that file
        [Test]
        public void TheAddress_IsNotImported_IntoAFileOthersCanRead_AndAChangeOfThatRefusesTheApply()
        {
            if (!OnUnix())
            {
                return;
            }
            Receiver();
            Write("Webhook.yaml", ReceiverWebhook);
            File.SetUnixFileMode(In("Webhook.yaml"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead);
            TransferPackage Package_ = ImportPackage(Webhook(PackageWebhook), WebhookUrlSecret());
            TransferPreview Preview = PreviewOf(Package_);
            Assert.That(Preview.Secrets.Single().Decision, Is.EqualTo(TransferImportSecretDecision.RefusedReadableByOthers));
            Assert.That(Preview.Lines(), Does.Contain("The webhook's address is not imported: other users of this computer could read Webhook.yaml. This computer's own address stays as it is."));
            Assert.That(Applied(Preview).Applied, Is.True);
            Assert.That(Hook().Url, Is.EqualTo(ReceiverAddress));
            // the file was this user's alone at the preview and is not at the apply: nothing is written
            File.SetUnixFileMode(In("Webhook.yaml"), UnixFileMode.UserRead | UnixFileMode.UserWrite);
            Preview = PreviewOf(Package_);
            Assert.That(Preview.Secrets.Single().Decision, Is.EqualTo(TransferImportSecretDecision.Imported));
            File.SetUnixFileMode(In("Webhook.yaml"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.OtherRead);
            Assert.That(Applied(Preview).Applied, Is.False);
            Assert.That(Read_("Webhook.yaml"), Does.Not.Contain(WebhookPathCanary));
        }

        // on without an address here or in the package: incomplete, said, and not a refusal, as ntfy without its topic
        [Test]
        public void AWebhookOnWithoutAnAddress_IsImported_AndSaidToBeIncomplete()
        {
            Receiver();
            TransferPreview Preview = PreviewOf(ImportPackage(Webhook(PackageWebhook)));
            Assert.That(Preview.Refusals, Is.Empty);
            Assert.That(Preview.Lines(), Does.Contain("The webhook stays incomplete after the import: it is on, but Webhook.yaml has no address, so Output Notifications can't start until you enter one or turn the webhook off.")
                .And.None.Contains("then sends to"));
            Assert.That(Applied(Preview).Applied, Is.True);
            Assert.That((Hook().Enabled, Hook().Url), Is.EqualTo((true, (string?)null)));
        }

        [Test]
        public void ASecondImport_GetsNewTokenFiles_AndRemovesOnlyTheOnesItSuperseded()
        {
            Receiver();
            Write("OpenClaw.token", ReceiverOpenClawTokenCanary);
            Import(ImportPackage(OpenClaw(PackageOpenClaw), Webhook(PackageWebhook), OpenClawTokenSecret(), WebhookUrlSecret(), WebhookTokenSecret()));
            string FirstClaw = SecretFileOf("OpenClaw.token.")!, FirstHook = SecretFileOf("Webhook.token.")!;
            TransferApplyResult Second = Import(ImportPackage(OpenClaw(PackageOpenClaw), OpenClawTokenSecret("another-token-1")));
            Assert.That(Second.Warnings, Is.Empty);
            Assert.That((File.Exists(In(FirstClaw)), File.Exists(In(FirstHook))), Is.EqualTo((false, true)), "only the one that was replaced");
            Assert.That(Read_("OpenClaw.token"), Is.EqualTo(ReceiverOpenClawTokenCanary), "a file of the user's own is never removed");
            // one that the other provider names too is kept
            string Shared = SecretFileOf("OpenClaw.token.")!;
            WriteOwnerOnly("Webhook.yaml", "enabled: false\ntokenFile: " + In(Shared) + "\n");
            TransferApplyResult Third = Import(ImportPackage(OpenClaw(PackageOpenClaw), OpenClawTokenSecret("another-token-2")));
            Assert.That(Third.Warnings, Is.EqualTo(new[] { TransferImportWording.CleanupWarning }));
            Assert.That(File.Exists(In(Shared)), Is.True);
        }

        // ---- where a provider then sends ----

        // the package names the gateway, so an import could send this computer's own token to another one: said before the y
        [TestCase("text")]
        [TestCase("file")]
        [TestCase("variable")]
        public void AnotherGateway_WithThisComputersToken_IsSaid_ByItsServerOnly(string Source)
        {
            Receiver();
            WriteOwnerOnly("OpenClaw.yaml", "enabled: true\nserver: http://127.0.0.1:18789\n" + (Source == "text" ? "token: " + ReceiverOpenClawTokenCanary : Source == "file" ? "tokenFile: " + In("my.token") : "mode: Agent") + "\n");
            Write("my.token", ReceiverOpenClawTokenCanary);
            //the variable is named whether this process has it or not: the monitoring may run where the import does not
            const string VariableSent = "CAMPERTRON_OPENCLAW_TOKEN, where it is set on this computer, is sent to that address: import this only if you trust it.";
            const string Sent = "OpenClaw's hook token of this computer is sent to that address: import this only if you trust it.";
            TransferPreview Preview = PreviewOf(ImportPackage(OpenClaw(PackageOpenClaw + "hooksPath: /secret-hooks\n")));
            Assert.That(Preview.Lines(), Does.Contain("OpenClaw then sends to https://claw.example.com:18789.").And.Contain(Source == "variable" ? VariableSent : Sent));
            Assert.That(string.Join("\n", Preview.Lines()), Does.Not.Contain("secret-hooks"));
            AssertShowsNoSecretOrPath(Preview);
            // with the package's own token this computer's is not sent there
            Preview = PreviewOf(ImportPackage(OpenClaw(PackageOpenClaw), OpenClawTokenSecret()));
            Assert.That(Preview.Lines(), Does.Contain("OpenClaw then sends to https://claw.example.com:18789.").And.None.Contains("is sent to that address"));
            // one that is off sends its test there all the same (v0.7.2's readiness, §IU), and one whose server stays is no news
            Assert.That(PreviewOf(ImportPackage(OpenClaw("enabled: false\nserver: https://claw.example.com\n"))).Lines(),
                Does.Contain("OpenClaw is off after the import. A test notification, and every notification once you turn it on, goes to https://claw.example.com.").And.Contain(Source == "variable" ? VariableSent : Sent));
            Assert.That(PreviewOf(ImportPackage(OpenClaw("enabled: false\nserver: http://127.0.0.1:18789\n"))).Lines(), Has.None.Contains("goes to http"));
            Assert.That(PreviewOf(ImportPackage(OpenClaw("enabled: true\nserver: http://127.0.0.1:18789\nmode: Wake\n"))).Lines(), Has.None.Contains("then sends to"));
        }

        // a loopback address is the receiving computer's own: said, because the sender's gateway is not there
        [TestCase("http://127.0.0.1:18789", "http://127.0.0.1:18789")]
        [TestCase("http://localhost:18789", "http://localhost:18789")]
        [TestCase("http://[::1]:18789", "http://[::1]:18789")]
        public void ALoopbackGateway_IsSaidToBeThisComputer(string Server, string Shown)
        {
            Receiver();
            TransferPreview Preview = PreviewOf(ImportPackage(OpenClaw("enabled: true\nserver: " + Server + "\n")));
            Assert.That(Preview.Lines(), Does.Contain("OpenClaw then sends to " + Shown + ". That address means this computer itself, not the one this settings package comes from."));
        }

        [Test]
        public void AnotherWebhookAddress_WithThisComputersToken_IsSaid_ByItsServerOnly()
        {
            Receiver();
            WriteOwnerOnly("Webhook.yaml", ReceiverWebhook.Replace("enabled: false", "enabled: true"));
            const string Sent = "The webhook's token of this computer is sent to that address: import this only if you trust it.";
            TransferPreview Preview = PreviewOf(ImportPackage(Webhook(PackageWebhook), WebhookUrlSecret()));
            Assert.That(Preview.Lines(), Does.Contain("The webhook then sends to https://hooks.example.com.").And.Contain(Sent));
            AssertShowsNoSecretOrPath(Preview);
            // turned on with its own address: said where it sends, and nothing of a token that stays with its own receiver
            WriteOwnerOnly("Webhook.yaml", ReceiverWebhook);
            Preview = PreviewOf(ImportPackage(Webhook(PackageWebhook)));
            Assert.That(Preview.Lines(), Does.Contain("The webhook then sends to https://own.example.org.").And.None.EqualTo(Sent));
            // a name in other letters is shown as it is asked for, so it can't pass for another
            Preview = PreviewOf(ImportPackage(Webhook(PackageWebhook), WebhookUrlSecret("https://h\u043E\u043Eks.example.com/a")));
            Assert.That(Preview.Lines(), Has.Some.Contains("The webhook then sends to https://xn--"));
        }

        // on a server many people share, the path alone decides who receives it: another one is said, never the path
        [Test]
        public void AnotherAddressOfTheSameServer_IsSaid_WithThisComputersToken()
        {
            Receiver();
            WriteOwnerOnly("Webhook.yaml", ReceiverWebhook.Replace("enabled: false", "enabled: true"));
            TransferPreview Preview = PreviewOf(ImportPackage(Webhook(PackageWebhook), WebhookUrlSecret("https://own.example.org/theirs")));
            Assert.That(Preview.Lines(), Does.Contain("The webhook then sends to another address of https://own.example.org.")
                .And.Contain("The webhook's token of this computer is sent to that address: import this only if you trust it."));
            Assert.That(string.Join("\n", Preview.Lines()), Does.Not.Contain("theirs"));
            Assert.That(PreviewOf(ImportPackage(Webhook(PackageWebhook), WebhookUrlSecret(ReceiverAddress))).Lines(), Has.None.Contains("then sends to"), "its own");
        }

        // a name without an ASCII form made the preview fail; it is never shown, and it is another server
        [TestCase("https://a\u200Db.com")]
        [TestCase("https://xn--\u00E9.com")]
        public void AServerWithoutAValidName_IsSaidSo(string Server)
        {
            Receiver();
            IReadOnlyList<string> Lines = PreviewOf(ImportPackage(OpenClaw("enabled: true\nserver: \"" + Server + "\"\n"), NtfyFile(PackageNtfy.Replace("https://ntfy.example.com", "\"" + Server + "\"")),
                EmailFile(PackageEmail.Replace("mail.example.com", "\"" + Server["https://".Length..] + "\"")))).Lines();
            Assert.That(Lines, Does.Contain("OpenClaw then sends to a server whose name is not a valid one.").And.Contain("Ntfy then sends to a server whose name is not a valid one.")
                .And.Contain("Email then sends through another server, whose name in Email.yaml is not a valid one."));
        }

        // ---- email's and ntfy's servers ----

        private const string TopicSent = "Ntfy's topic of this computer is sent to that address: import this only if you trust it.";
        private const string PasswordSent = "The SMTP password of this computer is sent to that address: import this only if you trust it.";
        private const string NtfyVariableSent = "CAMPERTRON_NTFY_TOKEN, where it is set on this computer, is sent to that address: import this only if you trust it.";
        private const string EmailVariableSent = "CAMPERTRON_EMAIL_PASSWORD, where it is set on this computer, is sent to that address: import this only if you trust it.";

        private static (TransferEntryKind, string, string) EmailFile(string Text) => (TransferEntryKind.Email, "Email.yaml", Text);

        private static (TransferEntryKind, string, string) NtfyFile(string Text) => (TransferEntryKind.Ntfy, "Ntfy.yaml", Text);

        private static string[] Sent(TransferPreview Preview) => Preview.Lines().Where(L => L.Contains("then sends") || L.Contains("is sent to that") || L.Contains("are sent to that")).ToArray();

        // a package of any format, the first one's too
        [Test]
        public void AnotherMailServer_WithThisComputersPassword_IsSaid_WhetherEmailIsOnOrNot()
        {
            Receiver();
            TransferPreview Preview = PreviewOf(ImportPackage(EmailFile(PackageEmail)));
            Assert.That(Sent(Preview), Is.EqualTo(new[] { "Email then sends through the server mail.example.com:587.", PasswordSent }));
            AssertShowsNoSecretOrPath(Preview);
            // the package's own password: this computer's is not sent there
            Assert.That(Sent(PreviewOf(ImportPackage(EmailFile(PackageEmail), SmtpSecret()))), Is.EqualTo(new[] { "Email then sends through the server mail.example.com:587." }));
            // a password file is this computer's own too
            WriteOwnerOnly("Email.yaml", ReceiverEmail.Replace("smtpPassword: " + ReceiverPasswordCanary, "smtpPasswordFile: " + In("my.password")));
            Write("my.password", ReceiverPasswordCanary);
            Assert.That(Sent(PreviewOf(ImportPackage(EmailFile(PackageEmail)))), Has.Member(PasswordSent));
            // without either the variable is the source, and an import doesn't read it
            WriteOwnerOnly("Email.yaml", ReceiverEmail.Replace("smtpPassword: " + ReceiverPasswordCanary + "\n", string.Empty));
            Assert.That(Sent(PreviewOf(ImportPackage(EmailFile(PackageEmail)))), Is.EqualTo(new[] { "Email then sends through the server mail.example.com:587.", EmailVariableSent }));
        }

        [TestCase("old.example.org", 25, null, Description = "the server this computer has")]
        [TestCase("OLD.example.org", 25, null, Description = "a name's letters' case is no other server")]
        [TestCase("old.example.org", 2525, "the server old.example.org:2525.", Description = "another port is another program")]
        [TestCase("localhost", 25, "the server localhost:25. That address means this computer itself, not the one this settings package comes from.")]
        [TestCase("'::1'", 25, "the server [::1]:25. That address means this computer itself, not the one this settings package comes from.")]
        [TestCase("\u043Eld.example.org", 25, "the server xn--ld-emc.example.org:25.", Description = "a letter that only looks the same")]
        [TestCase("'mail.example.com/old.example.org'", 25, "another server, whose name in Email.yaml is not a valid one.")]
        public void AMailServer_IsSaid_OnlyWhereItIsAnother_AndAsItIsAskedFor(string Server, int Port, string? Said)
        {
            Receiver();
            string Text = PackageEmail.Replace("mail.example.com", Server).Replace("587", Port.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Assert.That(Sent(PreviewOf(ImportPackage(EmailFile(Text)))), Is.EqualTo(Said == null ? Array.Empty<string>() : new[] { "Email then sends through " + Said, PasswordSent }));
        }

        [Test]
        public void EmailTurnedOn_WithItsOwnServer_IsSaid_WithoutAWarning()
        {
            Receiver();
            string Same = PackageEmail.Replace("mail.example.com", "old.example.org").Replace("587", "25") + "enabled: true\n";
            Assert.That(Sent(PreviewOf(ImportPackage(EmailFile(Same)))), Is.EqualTo(new[] { "Email then sends through the server old.example.org:25." }));
            WriteOwnerOnly("Email.yaml", ReceiverEmail + "enabled: true\n");
            Assert.That(Sent(PreviewOf(ImportPackage(EmailFile(Same)))), Is.Empty);
        }

        [Test]
        public void AnotherNtfyServer_WithThisComputersTopicOrToken_IsSaid()
        {
            const string To = "Ntfy then sends to https://ntfy.example.com.";
            Receiver();
            TransferPreview Preview = PreviewOf(ImportPackage(NtfyFile(PackageNtfy)));
            Assert.That(Sent(Preview), Is.EqualTo(new[] { To, TopicSent, NtfyVariableSent }));
            AssertShowsNoSecretOrPath(Preview);
            Write("my.token", ReceiverTokenCanary);
            WriteOwnerOnly("Ntfy.yaml", ReceiverNtfy + "tokenFile: " + In("my.token") + "\n");
            Assert.That(Sent(PreviewOf(ImportPackage(NtfyFile(PackageNtfy)))), Is.EqualTo(new[] { To, "Ntfy's topic and ntfy's access token of this computer are sent to that address: import this only if you trust it." }));
            // what the package brings is not this computer's
            Assert.That(Sent(PreviewOf(ImportPackage(NtfyFile(PackageNtfy), TokenSecret()))), Is.EqualTo(new[] { To, TopicSent }));
            Assert.That(Sent(PreviewOf(ImportPackage(NtfyFile(PackageNtfy), TokenSecret(), TopicSecret()))), Is.EqualTo(new[] { To }));
            // off its test goes there all the same; turned on with this computer's own server it is said without a warning, and on before it is no news
            Assert.That(Sent(PreviewOf(ImportPackage(NtfyFile(PackageNtfy.Replace("enabled: true", "enabled: false"))))),
                Is.EqualTo(new[] { "Ntfy's topic and ntfy's access token of this computer are sent to that address: import this only if you trust it." }));
            Assert.That(PreviewOf(ImportPackage(NtfyFile(PackageNtfy.Replace("enabled: true", "enabled: false")))).Lines(),
                Does.Contain("Ntfy is off after the import. A test notification, and every notification once you turn it on, goes to https://ntfy.example.com."));
            string Same = PackageNtfy.Replace("ntfy.example.com", "ntfy.example.org");
            Assert.That(Sent(PreviewOf(ImportPackage(NtfyFile(Same)))), Is.EqualTo(new[] { "Ntfy then sends to https://ntfy.example.org." }));
            WriteOwnerOnly("Ntfy.yaml", ReceiverNtfy.Replace("enabled: false", "enabled: true"));
            Assert.That(Sent(PreviewOf(ImportPackage(NtfyFile(Same)))), Is.Empty);
            Assert.That(Sent(PreviewOf(ImportPackage(NtfyFile(Same.Replace("https:", "http:"))))), Is.EqualTo(new[] { "Ntfy then sends to http://ntfy.example.org.", TopicSent, NtfyVariableSent }));
        }

        // ---- Output Notifications ----

        [TestCase("openclaw", false, Description = "on without a token")]
        [TestCase("openclaw secrets", true)]
        [TestCase("webhook", false, Description = "on without an address")]
        [TestCase("webhook secrets", true)]
        [TestCase("openclaw webhook secrets", true)]
        public void OutputNotifications_IsTaken_OnlyWhereTheMonitoringCouldStart_WithTheNewProviders(string On, bool Accepted)
        {
            Receiver();
            var Entries = new List<(TransferEntryKind, string, string)> { General(Notify), Search("Trip.yaml", PackageSearch), OpenClaw(On.Contains("openclaw") ? PackageOpenClaw : "enabled: false\n"), Webhook(On.Contains("webhook") ? PackageWebhook : "enabled: false\n") };
            if (On.Contains("secrets"))
            {
                Entries.AddRange(new[] { OpenClawTokenSecret(), WebhookUrlSecret() });
            }
            TransferPreview Preview = PreviewOf(ImportPackage(Entries.ToArray()));
            Assert.That(Preview.OutputTo.Decision, Is.EqualTo(Accepted ? TransferOutputToDecision.Accepted : TransferOutputToDecision.Excluded), string.Join(" / ", Preview.OutputTo.Words));
            if (Accepted)
            {
                Assert.That(Preview.OutputTo.Words, Has.Some.EqualTo("With Output Notifications, the monitoring of this computer then sends with "
                    + (On.Contains("openclaw") && On.Contains("webhook") ? "OpenClaw and the webhook" : On.Contains("openclaw") ? "OpenClaw" : "the webhook") + "."));
            }
            Assert.That(Applied(Preview).Applied, Is.True, "the rest is imported either way");
            Assert.That(Yaml.LoadSettingsText<GeneralConfig>(Read_("General.yaml"))!.OutputTo, Is.EqualTo(Accepted ? OutputType.Notifications : OutputType.Console));
        }

        // ---- malformed settings ----

        [TestCase("OpenClaw.yaml", "enabled: perhaps\n")]
        [TestCase("OpenClaw.yaml", "enabled: true\nmode: Shout\n")]
        [TestCase("Webhook.yaml", "enabled: true\nheader: x\n")]
        [TestCase("Webhook.yaml", "displayName: Trip\ncampgroundID: '1'\n", Description = "a search under the settings' kind")]
        public void MalformedSettings_RefuseThePackage_AndNothingIsWritten(string Name, string Malformed)
        {
            ReceiverOfBoth();
            Dictionary<string, string> Before = Snapshot();
            TransferPreview Preview = PreviewOf(ImportPackage(General(PackageGeneral), Name == "OpenClaw.yaml" ? OpenClaw(Malformed) : Webhook(Malformed), Search("Trip.yaml", PackageSearch)));
            Assert.That(Preview.Refusals.Select(R => (R.Problem, R.Name)), Is.EqualTo(new[] { (TransferImportProblem.PackageFileUnloadable, (string?)Name) }));
            Assert.That(Applied(Preview).Applied, Is.False);
            Assert.That(Snapshot(Relative => Relative == TransferApplyLock.FileName), Is.EqualTo(Before));
        }

        [TestCase("# " + OpenClawTokenCanary)]
        [TestCase("# " + WebhookAddress)]
        public void ACarriedSecret_InTheSettingsTextItself_RefusesThatFile(string Comment)
        {
            bool Claw_ = Comment.Contains(OpenClawTokenCanary);
            TransferPreview Preview = PreviewOf(Claw_ ? ImportPackage(OpenClaw(Comment + "\nenabled: true\n"), OpenClawTokenSecret()) : ImportPackage(Webhook(Comment + "\nenabled: true\n"), WebhookUrlSecret()));
            Assert.That(Preview.Refusals.Select(R => (R.Problem, R.Name)), Does.Contain((TransferImportProblem.PackageFileHoldsSecret, (string?)(Claw_ ? "OpenClaw.yaml" : "Webhook.yaml"))));
            AssertShowsNoSecretOrPath(Preview);
        }

        // ---- a search of either name on this computer ----

        [TestCase("OpenClaw.yaml", "OpenClaw's")]
        [TestCase("Webhook.yaml", "the webhook's")]
        public void ASearchOfTheName_IsNeverWrittenOver_BeforeOrAfterThePreview(string Name, string Whose)
        {
            Receiver();
            Write(Name, SearchUnderTheName);
            Dictionary<string, string> Before = Snapshot();
            TransferPackage Package_ = Name == "OpenClaw.yaml" ? ImportPackage(General(PackageGeneral), OpenClaw(PackageOpenClaw), OpenClawTokenSecret()) : ImportPackage(General(PackageGeneral), Webhook(PackageWebhook), WebhookTokenSecret());
            TransferPreview Preview = PreviewOf(Package_);
            Assert.That(Preview.Refusals.Select(R => R.Message), Is.EqualTo(new[]
            {
                Name + " on this computer is a search file, so " + Whose + " settings can't be imported: the import never writes over a search file with them. Leave " + Name + " out of the import, or rename the search file first."
            }));
            Assert.That(Applied(Preview).Outcome, Is.EqualTo(TransferApplyOutcome.Refused));
            Assert.That(Snapshot(Relative => Relative == TransferApplyLock.FileName), Is.EqualTo(Before));
            Import(Package_, new TransferImportChoices { LeftOut = new[] { Name } });
            Assert.That(Read_(Name), Is.EqualTo(SearchUnderTheName));
            // it took the name after the preview
            File.Delete(In(Name));
            Preview = PreviewOf(Package_);
            Assert.That(Preview.CanApply, Is.True);
            Write(Name, SearchUnderTheName);
            Assert.That(Applied(Preview).Outcome, Is.EqualTo(TransferApplyOutcome.Refused));
            Assert.That(Read_(Name), Is.EqualTo(SearchUnderTheName));
        }

        // a search of the name names no secret file, so it never keeps a superseded one of Campertron's
        [Test]
        public void ASearchOfTheName_DoesNotKeepASupersededSecretFile()
        {
            Receiver();
            Write("OpenClaw.yaml", SearchUnderTheName);
            Write("Webhook.yaml", SearchUnderTheName);
            Import(WithSecrets(Topic: false));
            string First = SecretFileOf("Ntfy.token")!;
            Assert.That(Import(WithSecrets(Topic: false)).Warnings, Is.Empty);
            Assert.That(File.Exists(In(First)), Is.False);
        }

        [TestCase("openclaw.yaml", "OpenClaw.yaml")]
        [TestCase("WEBHOOK.yaml", "Webhook.yaml")]
        public void ANameThatDiffersInCaseOnly_IsAConflict(string There, string Name)
        {
            Receiver();
            Write(There, "enabled: false\n");
            if (File.Exists(In(Name)))
            {
                Assert.Ignore("a file system that does not tell the case of names apart: the two names are one file");
            }
            TransferPreview Preview = PreviewOf(ImportPackage(Name == "OpenClaw.yaml" ? OpenClaw(PackageOpenClaw) : Webhook(PackageWebhook)));
            Assert.That(Preview.Refusals.Select(R => (R.Problem, R.Name)), Is.EqualTo(new[] { (TransferImportProblem.CaseOnlyConflict, (string?)Name) }));
        }

        // a package of an earlier format on a computer that uses them: nothing of them is lost
        [Test]
        public void AnOlderPackage_LeavesBothFilesAsTheyAre()
        {
            ReceiverOfBoth();
            Import(ImportPackage(Email(PackageEmail + "enabled: true\n"), Pushover("enabled: false\n")));
            Import(FormatOne(("general", "General.yaml", PackageGeneral)));
            Assert.That((Read_("OpenClaw.yaml"), Read_("Webhook.yaml")), Is.EqualTo((ReceiverOpenClaw, ReceiverWebhook)));
        }

        // ---- a failure at every step ----

        private static TransferPackage BothWithSecrets() => ImportPackage(General(Notify), Ntfy(PackageNtfy), Pushover(PackagePushover), OpenClaw(PackageOpenClaw), Webhook(PackageWebhook), Search("Trip.yaml", PackageSearch),
            PushoverTokenSecret(), PushoverUserSecret(), OpenClawTokenSecret(), WebhookUrlSecret(), WebhookTokenSecret());

        private (string Claw, string Hook) BothBefore()
        {
            foreach (string Entry in Directory.EnumerateFileSystemEntries(Folder))
            {
                if (Directory.Exists(Entry)) { Directory.Delete(Entry, true); } else { File.Delete(Entry); }
            }
            TransferApply.Step = (Name, Path_) => { };
            ConfigFileReplace.Step = (Name, Path_) => { };
            ReceiverOfBoth();
            Import(ImportPackage(OpenClaw("enabled: false\n"), Webhook("enabled: false\n"), OpenClawTokenSecret(ReceiverOpenClawTokenCanary), WebhookTokenSecret(ReceiverWebhookTokenCanary)));
            Steps.Clear();
            TransferApply.Step = (Name, Path_) => Steps.Add(Name);
            ConfigFileReplace.Step = (Name, Path_) => Steps.Add("replace:" + Name);
            return (SecretFileOf("OpenClaw.token.")!, SecretFileOf("Webhook.token.")!);
        }

        [Test]
        public void AFailureAtEveryStep_LeavesBothFilesAsTheyWere_OrStaysApplied_AfterTheCommit()
        {
            BothBefore();
            Assert.That(Applied(PreviewOf(BothWithSecrets())).Applied, Is.True);
            Assert.That(Steps.Where(S => S.StartsWith("write:", StringComparison.Ordinal)), Is.EqualTo(new[] { "write:Trip.yaml", "write:Webhook.yaml", "write:OpenClaw.yaml", "write:Pushover.yaml", "write:Ntfy.yaml", "write:General.yaml" }));
            Assert.That(Steps.Where(S => S.StartsWith("cleanup:", StringComparison.Ordinal)), Is.EqualTo(new[] { "cleanup:openclaw-token", "cleanup:webhook-token" }));
            var Points = Steps.Select((Step, At) => (Step, Occurrence: Steps.Take(At + 1).Count(S => S == Step))).ToList();
            foreach ((string Step, int Occurrence) in Points)
            {
                string Label = Step + " #" + Occurrence;
                (string OldClaw, string OldHook) = BothBefore();
                Dictionary<string, string> Files = Settings();
                TransferPreview Preview = PreviewOf(BothWithSecrets());
                FailAt(Step, Occurrence);
                TransferApplyResult Result = Applied(Preview);
                AssertShowsNoSecretOrPath(Preview, Result);
                Assert.That(Directory.EnumerateFileSystemEntries(Folder, "*.tmp"), Is.Empty, Label);
                if (Step == "release" || Step.StartsWith("cleanup:", StringComparison.Ordinal))
                {
                    Assert.That((Result.Outcome, Claw().Enabled, Hook().Url), Is.EqualTo((TransferApplyOutcome.Applied, true, WebhookAddress)), Label);
                    continue;
                }
                Assert.That(Result.Applied, Is.False, Label);
                Assert.That(Settings(), Is.EqualTo(Files), Label + ": every file byte for byte as before, no new one, its mode too");
                AssertCanariesOnlyIn(new Dictionary<string, string[]>(Own)
                {
                    ["OpenClaw.yaml"] = new[] { ReceiverOpenClawTokenCanary }, ["Webhook.yaml"] = new[] { ReceiverWebhookTokenCanary, ReceiverWebhookPathCanary },
                    [OldClaw] = new[] { ReceiverOpenClawTokenCanary }, [OldHook] = new[] { ReceiverWebhookTokenCanary }
                });
            }
        }

        [Test]
        public void ARollbackThatFailsToo_NamesTheProvidersFiles()
        {
            BothBefore();
            TransferPreview Preview = PreviewOf(BothWithSecrets());
            TransferApply.Step = (Name, Path_) =>
            {
                if (Name is "commit" or "rollback:OpenClaw.yaml" or "rollback:Webhook.yaml")
                {
                    throw new IOException("injected at " + Name);
                }
            };
            TransferApplyResult Result = Applied(Preview);
            Assert.That(Result.Outcome, Is.EqualTo(TransferApplyOutcome.FailedNotRestored));
            Assert.That(Result.NotRestored, Is.EquivalentTo(new[] { "OpenClaw.yaml", "Webhook.yaml", "the new file for OpenClaw's hook token", "the new file for the webhook's token" }));
            AssertShowsNoSecretOrPath(Preview, Result);
        }
    }
}
