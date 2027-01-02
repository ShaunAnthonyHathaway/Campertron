using CampertronLibrary.function.Base;
using CampertronLibrary.function.Transfer.Apply;
using CampertronLibrary.function.Transfer.Flow;
using static CampertronWebTests.SystemPageTests;

namespace CampertronWebTests
{
    // OpenClaw's and the webhook's settings on the web UI's transfer page (v0.7.2's PR 6): what a package of format 3 needs is said
    // on the review before its confirmation and in the result; their three secrets are choices of their own, in no page, header,
    // console line or the session's memory of the transfer; the import says where each provider then sends before its confirmation
    public partial class TransferPageTests
    {
        internal const string OpenClawToken = "CANARYopenclawtokenweb5c9e2a17";
        internal const string WebhookToken = "CANARYwebhooktokenweb1f7b4d60";
        internal const string WebhookPath = "CANARYwebhookpathweb8e3a6c52";
        internal const string OpenClawText = "enabled: true\nserver: http://127.0.0.1:18789\ntoken: " + OpenClawToken + "\n";
        internal const string WebhookText = "enabled: true\nurl: https://hooks.example.com/in/" + WebhookPath + "\ntoken: " + WebhookToken + "\n";
        internal static readonly string NeedsBearer = TransferFlowWording.NeedsNewer(3, new[] { "OpenClaw's settings", "the webhook's settings" });
        internal static readonly string[] Bearer = { OpenClawToken, WebhookToken, WebhookPath };
        private Func<string, string?> OriginalBearerEnvironment = null!;

        [SetUp]
        public void GiveNoBearerVariable()
        {
            OriginalBearerEnvironment = BearerTokens.GetEnvironment;
            BearerTokens.GetEnvironment = Name => null;
        }

        [TearDown]
        public void RestoreBearerVariables() => BearerTokens.GetEnvironment = OriginalBearerEnvironment;

        [Test]
        public async Task OpenClawAndTheWebhook_AreDownloadedWithWhatTheyNeedSaid_AndImported_WithWhereTheySendSaidFirst()
        {
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            WriteOwnerOnly(S.In("OpenClaw.yaml"), OpenClawText);
            WriteOwnerOnly(S.In("Webhook.yaml"), WebhookText);
            var Pages = new List<WebPage>();
            WebPage Choices = await Act(Owner, "export");
            Assert.That(FormOf(Choices, "choose")!.Descendants("input").Where(I => (string?)I.Attribute("name") == "secret").Select(I => (string?)I.Attribute("value")),
                Is.EqualTo(new[] { "SmtpPassword", "NtfyToken", "NtfyTopic", "OpenClawToken", "WebhookUrl", "WebhookToken" }));
            Pages.Add(Choices);
            WebPage Review = await Act(Owner, "choose", Checked(Choices, "choose").Concat(new[] { ("secret", "OpenClawToken"), ("secret", "WebhookUrl"), ("secret", "WebhookToken"), ("action", "continue") }).ToArray());
            Pages.Add(Review);
            Assert.That(Items(Review, "will-hold-secrets"), Is.EqualTo(new[] { "OpenClaw's hook token", "The webhook's address", "The webhook's token" }));
            Assert.That(Said(Review, "needs-newer"), Is.EqualTo(NeedsBearer));
            WebPage File_ = await Download(Owner, true, Passphrase, Passphrase);
            Pages.Add(await Owner.Get(Address));
            Assert.That(Said(Pages[^1], "result"), Does.Contain("Reading it needs Campertron 0.7.2 or later."));
            string Package = System.Text.Encoding.UTF8.GetString(File_.Bytes);
            Assert.That(Package, Does.Contain("\"campertronSettingsPackage\": 3,"));
            Assert.That(Bearer.Any(Package.Contains), Is.False, "encrypted");
            string Held = string.Join("\n", StringsOf(OnlyWorkspace(S).Transfer));
            Assert.That(Bearer.Any(Held.Contains), Is.False, "nothing of them is kept by the export");

            await Act(Owner, "cancel");
            File.Delete(S.In("OpenClaw.yaml"));
            File.Delete(S.In("Webhook.yaml"));
            Pages.Add(await ImportToChoices(Owner, File_.Bytes, Passphrase));
            WebPage Preview_ = await Preview(Owner);
            Pages.Add(Preview_);
            Assert.That(Preview_.Text(), Does.Contain("OpenClaw then sends to http://127.0.0.1:18789. That address means this computer itself, not the one this settings package comes from.")
                .And.Contain("The webhook then sends to https://hooks.example.com."));
            Assert.That(File.Exists(S.In("OpenClaw.yaml")) || File.Exists(S.In("Webhook.yaml")), Is.False, "nothing written by the preview");
            WebPage Applied = await Apply(Owner);
            Pages.Add(Applied);
            Assert.That(Said(Applied, "result"), Does.StartWith("Info: " + TransferImportWording.Applied));
            OpenClawConfig Claw = Yaml.LoadSettingsFile<OpenClawConfig>(S.In("OpenClaw.yaml"))!;
            WebhookConfig Hook = Yaml.LoadSettingsFile<WebhookConfig>(S.In("Webhook.yaml"))!;
            Assert.That((Claw.Token, Hook.Token, BearerTokens.Resolve(Claw).Value, BearerTokens.Resolve(Hook).Value, Hook.Url),
                Is.EqualTo(((string?)null, (string?)null, OpenClawToken, WebhookToken, "https://hooks.example.com/in/" + WebhookPath)));
            foreach (WebPage Page in Pages)
            {
                AssertNoCanary("a page", Everything(Page), Bearer);
            }
            AssertNoCanary("the console", string.Join("\n", S.Host.Lines.Concat(S.Host.Warnings).Concat(S.Host.Errors)), Bearer);
        }
    }
}
