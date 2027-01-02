using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Campertron.ViewModels;
using Campertron.Views;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Transfer.Apply;
using static CampertronGUITests.GuiTestHelpers;
using F = CampertronLibrary.function.Transfer.Flow.TransferFlowWording;
using W = Campertron.DesktopTransferWording;

namespace CampertronGUITests
{
    // OpenClaw's and the webhook's settings through the desktop card (v0.7.2's PR 6): what a package of format 3 needs is said in
    // the choices, the review and the result; their three secrets are choices of their own, never in a word of the window; the
    // import says where each provider then sends before Apply
    public partial class TransferCardTests
    {
        internal static readonly string[] Bearer = { "CANARYopenclawtokendesktop2b6e", "CANARYwebhooktokendesktop9d1f", "CANARYwebhookpathdesktop4a8c" };
        internal static readonly string OpenClawText = "enabled: true\nserver: http://localhost:18789\ntoken: " + Bearer[0] + "\n";
        internal static readonly string WebhookText = "enabled: true\nurl: https://hooks.example.com/in/" + Bearer[2] + "\ntoken: " + Bearer[1] + "\n";
        internal static readonly string NeedsBearer = F.NeedsNewer(3, new[] { "OpenClaw's settings", "the webhook's settings" });
        private Func<string, string?> OriginalBearerEnvironment = null!;

        [SetUp]
        public void GiveNoBearerVariable()
        {
            OriginalBearerEnvironment = BearerTokens.GetEnvironment;
            BearerTokens.GetEnvironment = Name => null;
        }

        [TearDown]
        public void RestoreBearerVariables() => BearerTokens.GetEnvironment = OriginalBearerEnvironment;

        [AvaloniaTest]
        public void OpenClawAndTheWebhook_AreExportedWithWhatTheyNeedSaid_AndImported_WithWhereTheySendSaidFirst()
        {
            Folders.Write("OpenClaw.yaml", OpenClawText);
            Folders.Write("Webhook.yaml", WebhookText);
            var (Window, ViewModel, Card) = Open();
            Press(Window, Card.ExportCommand);
            Assert.That(Card.Files.Select(C => C.Label), Is.EqualTo(new[] { "General.yaml", "Email.yaml", "OpenClaw.yaml", "Webhook.yaml" }));
            Assert.That(Card.Secrets.Skip(3).Select(C => (C.Label, C.IsChecked)), Is.EqualTo(new[] { ("OpenClaw's hook token", false), ("The webhook's address", false), ("The webhook's token", false) }));
            Assert.That((InCard<TextBlock>(Window, "NeedsNewerText").Text, InCard<SeverityBlock>(Window, "NeedsNewerBlock").EffectiveSeverity), Is.EqualTo((NeedsBearer, "Info")));
            Resize(Window, 720, 540);
            AssertFits(Window, 720, new[] { "Info" });
            foreach (TransferChoice Secret in Card.Secrets.Skip(3).ToList())
            {
                Secret.IsChecked = true;
            }
            Settle(Window);
            string File_ = Package("Bearer.json");
            SaveTo(Card, File_);
            Press(Window, Card.ChooseFileCommand);
            Assert.That(Card.ReviewSecrets, Is.EqualTo(new[] { "OpenClaw's hook token", "The webhook's address", "The webhook's token" }));
            Assert.That(InCard<TextBlock>(Window, "ReviewNeedsNewerText").Text, Is.EqualTo(NeedsBearer), "before Write");
            InCard<SecretTextBox>(Window, "PassphraseBox").Text = Passphrase;
            InCard<SecretTextBox>(Window, "PassphraseAgainBox").Text = Passphrase;
            Settle(Window);
            Press(Window, Card.WriteCommand);
            Ended(Window, Card);
            Assert.That(Card.ResultText, Is.EqualTo(F.Exported(4, true, 3, 3)).And.EndWith("Reading it needs Campertron 0.7.2 or later."));
            AssertNothingSecretShown(Window, Card, Bearer);
            Press(Window, Card.DoneCommand);

            File.Delete(Folders.In("OpenClaw.yaml"));
            File.Delete(Folders.In("Webhook.yaml"));
            ViewModel.Settings!.CheckForExternalChanges();
            ImportFrom(Window, Card, File.ReadAllBytes(File_), Passphrase);
            Preview(Window, Card);
            Assert.That(Part(Card, W.OutputToPart), Does.Contain("OpenClaw.yaml turns OpenClaw on for this computer. Only Output Notifications looks at that.")
                .And.Contain("OpenClaw then sends to http://localhost:18789. That address means this computer itself, not the one this settings package comes from.")
                .And.Contain("The webhook then sends to https://hooks.example.com."));
            AssertNothingSecretShown(Window, Card, Bearer);
            Assert.That(File.Exists(Folders.In("OpenClaw.yaml")) || File.Exists(Folders.In("Webhook.yaml")), Is.False, "nothing written by the preview");
            Apply(Window, Card);
            Assert.That(Card.LastApply!.Outcome, Is.EqualTo(TransferApplyOutcome.Applied), Card.LastApply.Failure?.ToString());
            OpenClawConfig Claw = Yaml.LoadSettingsFile<OpenClawConfig>(Folders.In("OpenClaw.yaml"))!;
            WebhookConfig Hook = Yaml.LoadSettingsFile<WebhookConfig>(Folders.In("Webhook.yaml"))!;
            Assert.That((Claw.Enabled, Claw.Token, Hook.Enabled, Hook.Token), Is.EqualTo((true, (string?)null, true, (string?)null)));
            Assert.That((BearerTokens.Resolve(Claw).Value, BearerTokens.Resolve(Hook).Value, Hook.Url), Is.EqualTo((Bearer[0], Bearer[1], "https://hooks.example.com/in/" + Bearer[2])));
            Assert.That((Requested.Count, Emails.Count, Published.Count), Is.EqualTo((0, 0, 0)), "nothing was sent");
            Window.Close();
        }
    }
}
