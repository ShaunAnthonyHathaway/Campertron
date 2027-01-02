using CampertronLibrary.function.Base;
using CampertronLibrary.function.Transfer.Beam.Flow;
using static CampertronWebTests.SystemPageTests;
using static CampertronWebTests.TransferPageTests;

namespace CampertronWebTests
{
    // OpenClaw's and the webhook's settings by Beam between two web UIs (v0.7.2's PR 6): what the receiver needs is said on the
    // review before its confirmation; the receiving page says where they then send before its own
    public partial class BeamPageTests
    {
        [Test]
        public async Task WebToWeb_OpenClawAndTheWebhook_SayWhatTheyNeedBeforeTheSend_AndArriveWithTheirSecrets()
        {
            Func<string, string?> Original = BearerTokens.GetEnvironment;
            BearerTokens.GetEnvironment = Name => null;
            try
            {
                var (Receiving, Owner) = await Scene();
                await using SystemHost _ = Receiving;
                using Browser __ = Owner;
                var (Sending, Sender) = await Scene();
                await using SystemHost ___ = Sending;
                using Browser ____ = Sender;
                WriteOwnerOnly(Sending.In("OpenClaw.yaml"), OpenClawText);
                WriteOwnerOnly(Sending.In("Webhook.yaml"), WebhookText);
                int Port = FreePort();
                string Code = CodeOf(await Listen(Owner, Port));
                WebPage Review = await SendToReview(Sender, "127.0.0.1", Port, "OpenClawToken", "WebhookUrl", "WebhookToken");
                Assert.That(Said(Review, "beam-secrets"), Is.EqualTo("Warning: " + BeamFlowWording.SendSecrets(new[] { "OpenClaw's hook token", "the webhook's address", "the webhook's token" })));
                Assert.That(Said(Review, "needs-newer"), Is.EqualTo(NeedsBearer));
                await SendNow(Sender, Code);
                WebPage Delivered = await Settled(Sender, Sending);
                Assert.That(Said(Delivered, "status"), Does.StartWith("Info: The receiver has the settings."));
                WebPage Arrived = await Settled(Owner, Receiving);
                Assert.That(Said(Arrived, "package-words"), Does.EndWith(" (package format 3). It was encrypted for this one transfer."));
                WebPage Previewed = await Act(Owner, "select", Checked(await Owner.Get(TransferPageTests.Address), "select").Append(("action", "show")).ToArray());
                Assert.That(Previewed.Text(), Does.Contain("The webhook then sends to https://hooks.example.com."));
                WebPage Applied = await Act(Owner, "apply", ("confirm", CampertronWeb.Pages.TransferModel.ConfirmValue));
                OpenClawConfig Claw = Yaml.LoadSettingsFile<OpenClawConfig>(Receiving.In("OpenClaw.yaml"))!;
                WebhookConfig Hook = Yaml.LoadSettingsFile<WebhookConfig>(Receiving.In("Webhook.yaml"))!;
                Assert.That((Claw.Token, Hook.Token, BearerTokens.Resolve(Claw).Value, BearerTokens.Resolve(Hook).Value, Hook.Url),
                    Is.EqualTo(((string?)null, (string?)null, OpenClawToken, WebhookToken, "https://hooks.example.com/in/" + WebhookPath)));
                string[] Bodies = { Review.Body, Delivered.Body, Arrived.Body, Previewed.Body, Applied.Body };
                AssertNothingSecret(Receiving, Owner, Code, Bodies);
                Assert.That(Bodies.Any(Body => Bearer.Any(Body.Contains)), Is.False, "a secret is in a page");
            }
            finally
            {
                BearerTokens.GetEnvironment = Original;
            }
        }
    }
}
