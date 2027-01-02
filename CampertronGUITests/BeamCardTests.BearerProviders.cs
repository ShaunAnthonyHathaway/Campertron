using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using Campertron.ViewModels;
using CampertronLibrary.function.Base;
using static CampertronGUITests.GuiTestHelpers;
using BF = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording;

namespace CampertronGUITests
{
    // OpenClaw's and the webhook's settings by Beam between two cards (v0.7.2's PR 6): what the receiver needs is said before
    // Send, and the other card's import is the core's own
    public partial class BeamCardTests
    {
        [AvaloniaTest]
        public void DesktopToDesktop_OpenClawAndTheWebhook_SayWhatTheyNeedBeforeTheSend_AndArriveWithTheirSecrets()
        {
            Func<string, string?> Original = BearerTokens.GetEnvironment;
            BearerTokens.GetEnvironment = Name => null;
            try
            {
                string[] Bearer = TransferCardTests.Bearer;
                Folders.Write("OpenClaw.yaml", TransferCardTests.OpenClawText);
                Folders.Write("Webhook.yaml", TransferCardTests.WebhookText);
                var (Window, _, Card) = Open();
                var Other = new TransferViewModel(Sender, new TransferHostFacts(), new TransferSeams { NewBeam = NewBeam, Post = Job => Dispatcher.UIThread.Post(Job) });
                Other.ReceiveBeamCommand.Execute(null);
                int Port = BeamPorts.Free();
                Other.ReceivePort = Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
                Other.StartReceiverCommand.Execute(null);
                WaitUntil(() => Other.ShownCode != null, () => "the other card listens: " + Other);

                Press(Window, Card.SendBeamCommand);
                foreach (TransferChoice Choice in Card.Secrets.Where(S => S.Label.Contains("OpenClaw") || S.Label.Contains("webhook")).ToList())
                {
                    Choice.IsChecked = true;
                }
                Press(Window, Card.ContinueToReceiverCommand);
                Card.SendToAnotherComputer = true;
                Card.BeamAddress = "127.0.0.1";
                Card.BeamPort = Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
                Card.PairingCode = Other.ShownCode!;
                Press(Window, Card.AskToSendCommand);
                TextBlock Needs = InCard<TextBlock>(Window, "BeamNeedsNewerText");
                Assert.That((Card.IsConfirmingSend, Needs.Text, Needs.IsEffectivelyVisible), Is.EqualTo((true, TransferCardTests.NeedsBearer, true)), "said while Send asks");
                Assert.That(Card.BeamSummarySecrets, Is.EqualTo(BF.SendSecrets(new[] { "OpenClaw's hook token", "the webhook's address", "the webhook's token" })));
                Press(Window, Card.SendNowCommand);
                WaitUntil(() => Card.IsBeamSendResult && Other.IsImportChoices, () => "delivered: " + Card + " / " + Other);
                Assert.That(Other.PackageText, Does.EndWith(" (package format 3). It was encrypted for this one transfer."));
                Other.ShowPreviewCommand.Execute(null);
                WaitUntil(() => Other.IsImportPreview, () => "the preview: " + Other);
                List<string> Lines = Other.PreviewParts.SelectMany(P => P.Lines).ToList();
                Assert.That(Lines, Has.Some.EqualTo("The webhook then sends to https://hooks.example.com."));
                Assert.That(Bearer.Any(string.Join("\n", Lines).Contains), Is.False, "a secret is in the preview");
                Other.ApplyCommand.Execute(null);
                Other.ApplyNowCommand.Execute(null);
                WaitUntil(() => Other.IsImportResult && !Other.IsBusy, () => "the apply's end: " + Other);

                OpenClawConfig Claw = Yaml.LoadSettingsFile<OpenClawConfig>(Path.Join(Sender, "OpenClaw.yaml"))!;
                WebhookConfig Hook = Yaml.LoadSettingsFile<WebhookConfig>(Path.Join(Sender, "Webhook.yaml"))!;
                Assert.That((Claw.Token, Hook.Token, BearerTokens.Resolve(Claw).Value, BearerTokens.Resolve(Hook).Value, Hook.Url),
                    Is.EqualTo(((string?)null, (string?)null, Bearer[0], Bearer[1], "https://hooks.example.com/in/" + Bearer[2])));
                Assert.That(Bearer.Any(string.Join("\n", AccessibilityTree(Window)).Contains), Is.False, "a secret is in the window");
                Other.Detach();
            }
            finally
            {
                BearerTokens.GetEnvironment = Original;
            }
        }
    }
}
