using CampertronLibrary.function.Base;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronUnitTests.function.Transfer;
using F = CampertronLibrary.function.Transfer.Flow.TransferFlowWording;
using W = CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording;

namespace CampertronUnitTests.function.Interactive
{
    // OpenClaw's and the webhook's settings through the console's Export and Import (v0.7.2's PR 6): a package of format 3, what
    // it needs said before the y and in the result, each secret only when it is chosen, and the import's preview saying where
    // each provider then sends
    public partial class InteractiveTransferTests
    {
        private static readonly string[] BearerCanaries = { TransferTestBase.OpenClawTokenCanary, TransferTestBase.WebhookTokenCanary, TransferTestBase.WebhookPathCanary, TransferTestBase.WebhookQueryCanary };
        private Func<string, string?> OriginalBearerEnvironment = null!;

        [SetUp]
        public void GiveNoBearerVariable()
        {
            OriginalBearerEnvironment = BearerTokens.GetEnvironment;
            BearerTokens.GetEnvironment = Name => null;
        }

        [TearDown]
        public void RestoreBearerVariables() => BearerTokens.GetEnvironment = OriginalBearerEnvironment;

        private void BearerSender()
        {
            SenderFiles();
            File.WriteAllText(Path.Join(Sender, "OpenClaw.yaml"), "# the gateway\nenabled: true\nserver: http://127.0.0.1:18789\ntoken: " + TransferTestBase.OpenClawTokenCanary + "\n");
            File.WriteAllText(Path.Join(Sender, "Webhook.yaml"), "# the receiver\nenabled: true\nurl: " + TransferTestBase.WebhookAddress + "\ntoken: " + TransferTestBase.WebhookTokenCanary + "\n");
        }

        private static void AssertNoBearerCanary(MenuTerminal Terminal)
        {
            AssertNoCanary(Terminal);
            Assert.That(BearerCanaries.Any(Terminal.AllText.Contains), Is.False, "a line holds a token or a part of the address");
        }

        [Test]
        public void ARoundTripOfOpenClawAndTheWebhook_SaysWhatItNeeds_ShowsNoSecret_AndSaysWhereTheyThenSend()
        {
            BearerSender();
            ReceiverFiles();
            var Out_ = new MenuTerminal(Script(IntoExport, new object[]
            {
                P("SECRET OpenClaw's hook token: left out"), P("SECRET the webhook's address: left out"), P("SECRET the webhook's token: left out"),
                P(Continue), L(Package_), L(PassphraseCanary), L(PassphraseCanary), Yes
            }, OutToExit));
            Assert.That(Run(Out_, Sender), Is.Zero);
            Assert.That(Out_.MenusOf(W.ChooseWhatToExport).First(), Is.EqualTo(new[]
            {
                "General.yaml: included", "Email.yaml: included", "Ntfy.yaml: included", "OpenClaw.yaml: included", "Webhook.yaml: included", "Search files: 1 of 1 included", "SECRET the SMTP password: left out",
                "SECRET ntfy's access token: not available", "SECRET ntfy's topic: left out", "SECRET OpenClaw's hook token: left out", "SECRET the webhook's address: left out", "SECRET the webhook's token: left out",
                Continue, W.BackToExportAndImport
            }));
            string Result = "Info: " + F.Exported(6, true, 3, 3);
            Assert.That(Result, Does.EndWith("Reading it needs Campertron 0.7.2 or later."));
            AssertInOrder(Out_, new[] { F.EncryptedPackage, F.NeedsNewer(3, new[] { "OpenClaw's settings", "the webhook's settings" }), Result });
            byte[] Bytes = File.ReadAllBytes(Package_);
            Assert.That(BearerCanaries.Any(C => TransferSelfTest.Holds(Bytes, C)), Is.False, "encrypted");
            AssertNoBearerCanary(Out_);

            var In = new MenuTerminal(Script(IntoImport, new object[] { L(Package_), L(PassphraseCanary), P(W.ShowPreview), P(W.ApplyChoice), Yes }, OutToExit));
            Assert.That(Run(In, Receiver), Is.Zero);
            Assert.That(In.MenusOf(W.ChooseWhatToImport).First(), Does.Contain("OpenClaw.yaml: included").And.Contain("Webhook.yaml: included").And.Contain("SECRET OpenClaw's hook token: included")
                .And.Contain("SECRET the webhook's address: included").And.Contain("SECRET the webhook's token: included"));
            foreach (string Said in new[]
            {
                "OpenClaw.yaml turns OpenClaw on for this computer. Only Output Notifications looks at that.", "Webhook.yaml turns the webhook on for this computer. Only Output Notifications looks at that.",
                "OpenClaw then sends to http://127.0.0.1:18789. That address means this computer itself, not the one this settings package comes from.", "The webhook then sends to https://hooks.example.com."
            })
            {
                Assert.That(In.Texts, Does.Contain("  " + Said));
                Assert.That(In.Texts.IndexOf("  " + Said), Is.LessThan(In.Texts.IndexOf("Info: " + TransferImportWording.Applied)), "before the y");
            }
            AssertNoBearerCanary(In);

            OpenClawConfig Claw = Yaml.LoadSettingsText<OpenClawConfig>(File.ReadAllText(Path.Join(Receiver, "OpenClaw.yaml")))!;
            WebhookConfig Hook = Yaml.LoadSettingsText<WebhookConfig>(File.ReadAllText(Path.Join(Receiver, "Webhook.yaml")))!;
            Assert.That((Claw.Enabled, Claw.Token, Hook.Enabled, Hook.Token, Hook.Url), Is.EqualTo((true, (string?)null, true, (string?)null, TransferTestBase.WebhookAddress)));
            Assert.That((BearerTokens.Resolve(Claw).Value, BearerTokens.Resolve(Hook).Value), Is.EqualTo((TransferTestBase.OpenClawTokenCanary, TransferTestBase.WebhookTokenCanary)));
        }

        // no secret chosen: a readable package without one; the folder as it was
        [Test]
        public void ADefaultExportOfOpenClawAndTheWebhook_HoldsNoSecret()
        {
            BearerSender();
            Dictionary<string, string> Before = Snapshot(Sender);
            var Terminal = new MenuTerminal(Script(IntoExport, new object[] { P(Continue), L(Package_), Yes }, OutToExit));
            Assert.That(Run(Terminal, Sender), Is.Zero);
            AssertInOrder(Terminal, new[] { F.PlainPackage, F.NeedsNewer(3, new[] { "OpenClaw's settings", "the webhook's settings" }), "Info: " + F.Exported(6, false, 0, 3) });
            TransferPackage Read = ReadBack(Package_);
            Assert.That((Read.FormatVersion, Read.Entries.Single(E => E.Name == "OpenClaw.yaml").Text, Read.Entries.Single(E => E.Name == "Webhook.yaml").Text),
                Is.EqualTo((3, "# the gateway\nenabled: true\nserver: http://127.0.0.1:18789\n", "# the receiver\nenabled: true\n")));
            Assert.That(Snapshot(Sender), Is.EqualTo(Before));
            AssertNoBearerCanary(Terminal);
        }
    }
}
