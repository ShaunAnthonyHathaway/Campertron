using CampertronLibrary.function.Base;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronUnitTests.function.Beam;
using CampertronUnitTests.function.Transfer;
using BF = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording;
using F = CampertronLibrary.function.Transfer.Flow.TransferFlowWording;
using W = CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording;

namespace CampertronUnitTests.function.Interactive
{
    // OpenClaw's and the webhook's settings by Beam between two consoles (v0.7.2's PR 6): the Export's own package of format 3 in
    // Beam's unchanged protocol 1, and the receiver's own import of it
    public partial class InteractiveBeamTests
    {
        [Test]
        public async Task ConsoleToConsole_OpenClawAndTheWebhook_ArriveAsTheExportsFormatThree_AndNoSecretIsShown()
        {
            Func<string, string?> Original = BearerTokens.GetEnvironment;
            BearerTokens.GetEnvironment = Name => null;
            try
            {
                File.WriteAllText(Path.Join(Sender, "OpenClaw.yaml"), "enabled: true\nserver: https://claw.example.com\ntoken: " + TransferTestBase.OpenClawTokenCanary + "\n");
                File.WriteAllText(Path.Join(Sender, "Webhook.yaml"), "enabled: true\nurl: " + TransferTestBase.WebhookAddress + "\ntoken: " + TransferTestBase.WebhookTokenCanary + "\n");
                int Port = Free();
                (MenuTerminal Receiving, Func<MenuTerminal> Sending, Func<Task<int>> SenderRun) = ConsoleToConsole(Port,
                    new object[] { P("SECRET OpenClaw's hook token: left out"), P("SECRET the webhook's address: left out"), P("SECRET the webhook's token: left out"), P(W.ContinueSend) },
                    new object[] { P(W.ShowPreview), P(W.ApplyChoice), Yes });
                Assert.That(await Console_(Receiving, Receiver).WaitAsync(BeamTesting.Guard), Is.Zero);
                Assert.That(await SenderRun().WaitAsync(BeamTesting.Guard), Is.Zero);
                MenuTerminal Sent = Sending();

                List<string> Said = Sent.Texts;
                int Secrets = Said.IndexOf(BF.SendSecrets(new[] { "OpenClaw's hook token", "the webhook's address", "the webhook's token" }));
                Assert.That(Secrets, Is.GreaterThan(0));
                Assert.That(Said[Secrets + 1], Is.EqualTo(F.NeedsNewer(3, new[] { "OpenClaw's settings", "the webhook's settings" })), "in the summary, before the y");
                Assert.That(Receiving.Texts, Does.Contain("  OpenClaw then sends to https://claw.example.com.").And.Contain("  The webhook then sends to https://hooks.example.com.").And.Contain("Info: " + TransferImportWording.Applied));
                Assert.That(Receiving.Texts.Any(T => T.EndsWith(" (package format 3). It was encrypted for this one transfer.", StringComparison.Ordinal)), Is.True);
                Assert.That((SecretFileText(Receiver, "OpenClaw.token."), SecretFileText(Receiver, "Webhook.token.")), Is.EqualTo((TransferTestBase.OpenClawTokenCanary, TransferTestBase.WebhookTokenCanary)));
                Assert.That(Yaml.LoadSettingsText<WebhookConfig>(File.ReadAllText(Path.Join(Receiver, "Webhook.yaml")))!.Url, Is.EqualTo(TransferTestBase.WebhookAddress));
                AssertNoCanary(Receiving, Sent);
                string[] Canaries = { TransferTestBase.OpenClawTokenCanary, TransferTestBase.WebhookTokenCanary, TransferTestBase.WebhookPathCanary, TransferTestBase.WebhookQueryCanary };
                Assert.That(Canaries.Any(C => Receiving.AllText.Contains(C) || Sent.AllText.Contains(C)), Is.False, "a line holds a secret");
            }
            finally
            {
                BearerTokens.GetEnvironment = Original;
            }
        }
    }
}
