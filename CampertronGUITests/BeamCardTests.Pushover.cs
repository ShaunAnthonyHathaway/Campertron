using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using Campertron.ViewModels;
using Campertron.Views;
using CampertronLibrary.function.Base;
using static CampertronGUITests.GuiTestHelpers;
using BF = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording;
using F = CampertronLibrary.function.Transfer.Flow.TransferFlowWording;

namespace CampertronGUITests
{
    // v0.7.1's notification settings by Beam between two cards (its PR 5, D205): what the receiver needs is said in the window's
    // send step before Send, the package is the Export's, and the other card's import is the core's own
    public partial class BeamCardTests
    {
        [AvaloniaTest]
        public void DesktopToDesktop_TheNotificationSettings_SayWhatTheyNeedBeforeTheSend_AndArriveWithBothCredentials()
        {
            Func<string, string?> Original = PushoverCredentials.GetEnvironment;
            PushoverCredentials.GetEnvironment = Name => null;
            try
            {
                string[] Pushover = TransferCardTests.Pushover;
                Folders.Write("Pushover.yaml", "enabled: true\nappToken: " + Pushover[0] + "\nuserKey: " + Pushover[1] + "\n");
                var (Window, _, Card) = Open();
                var Other = new TransferViewModel(Sender, new TransferHostFacts(), new TransferSeams { NewBeam = NewBeam, Post = Job => Dispatcher.UIThread.Post(Job) });
                Other.ReceiveBeamCommand.Execute(null);
                int Port = BeamPorts.Free();
                Other.ReceivePort = Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
                Other.StartReceiverCommand.Execute(null);
                WaitUntil(() => Other.ShownCode != null, () => "the other card listens: " + Other);

                Press(Window, Card.SendBeamCommand);
                foreach (TransferChoice Choice in Card.Secrets.Where(S => S.Label.Contains("Pushover")).ToList())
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
                Assert.That((Card.IsConfirmingSend, Needs.Text, Needs.IsEffectivelyVisible), Is.EqualTo((true, F.NeedsNewer(2, new[] { "Pushover's settings" }), true)), "said while Send asks");
                Assert.That(Card.BeamSummarySecrets, Is.EqualTo(BF.SendSecrets(new[] { "the Pushover application token", "the Pushover user key" })));
                Press(Window, Card.SendNowCommand);
                WaitUntil(() => Card.IsBeamSendResult && Other.IsImportChoices, () => "delivered: " + Card + " / " + Other);
                Assert.That(Card.ResultText, Does.StartWith("The receiver has the settings."));
                //TD-96: what came by Beam was encrypted for this one transfer, never with a passphrase; in the preview too
                const string ForThisTransfer = " (package format 2). It was encrypted for this one transfer.";
                Assert.That(Other.PackageText, Does.StartWith("This settings package was made by Campertron ").And.EndWith(ForThisTransfer));
                Other.ShowPreviewCommand.Execute(null);
                WaitUntil(() => Other.IsImportPreview, () => "the preview: " + Other);
                Assert.That(Other.PreviewParts[0].Lines, Has.Count.EqualTo(1).And.All.EndWith(ForThisTransfer));
                Other.ApplyCommand.Execute(null);
                Other.ApplyNowCommand.Execute(null);
                WaitUntil(() => Other.IsImportResult && !Other.IsBusy, () => "the apply's end: " + Other);

                string Text = File.ReadAllText(Path.Join(Sender, "Pushover.yaml"));
                PushoverConfig Got = Yaml.LoadSettingsText<PushoverConfig>(Text)!;
                Assert.That((Got.Enabled, PushoverCredentials.All.Select(C => PushoverCredentials.Resolve(Got, C).Value).SequenceEqual(Pushover)), Is.EqualTo((true, true)));
                Assert.That(Pushover.Any(Text.Contains) || Pushover.Any(string.Join("\n", AccessibilityTree(Window)).Contains), Is.False, "a credential is in a file's text or the window");
                Other.Detach();
            }
            finally
            {
                PushoverCredentials.GetEnvironment = Original;
            }
        }
    }
}
