using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Campertron.ViewModels;
using Campertron.Views;
using CampertronLibrary.function.Transfer.Beam.Flow;
using static CampertronGUITests.GuiTestHelpers;
using BF = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording;

namespace CampertronGUITests
{
    // The desktop card's Send destination (v0.6.1's Send correction, D189; ER-50; business-rules-gui §46): after what to send, the
    // shared question "Where is the receiving Campertron?" as two radio buttons, neither checked until the person chooses, each with
    // its words; then the choice's instruction and fields (for Another computer the address the receiving Campertron shows, for
    // either its port, 8791 to start with) and the code. Send… without a choice says so at the question and takes the focus to its
    // first choice. This computer is a separate Campertron program receiving with This computer only, reached at 127.0.0.1; this
    // computer's own addresses are never offered or read for a send. The receiver's own controls are as they were.
    public partial class BeamCardTests
    {
        [AvaloniaTest]
        public void D189_TheDestination_StartsWithNothingChosen_AndRevealsOnlyWhatTheChoiceNeeds()
        {
            var (Window, _, Card) = Open();
            Press(Window, Card.SendBeamCommand);
            Press(Window, Card.ContinueToReceiverCommand);
            Assert.That(Card.StepHeading, Is.EqualTo(BF.SendTitle), "the step's heading is Send settings by Beam, never the receiver alone");
            Assert.That(InCard<TextBlock>(Window, "BeamDestinationHeading").Text, Is.EqualTo(BF.DestinationQuestion));
            RadioButton This = InCard<RadioButton>(Window, "SendToThisComputerRadio"), Another = InCard<RadioButton>(Window, "SendToAnotherComputerRadio");
            Assert.That((This.IsChecked, Another.IsChecked), Is.EqualTo(((bool?)false, (bool?)false)), "nothing chosen by itself");
            Assert.That((This.IsEnabled, Another.IsEnabled), Is.EqualTo((true, true)), "the native desktop GUI offers both");
            Assert.That((AutomationProperties.GetName(This), AutomationProperties.GetHelpText(This)), Is.EqualTo((BF.DestinationThisComputer, BF.DestinationThisComputerHelp)));
            Assert.That((AutomationProperties.GetName(Another), AutomationProperties.GetHelpText(Another)), Is.EqualTo((BF.DestinationAnotherComputer, BF.DestinationAnotherComputerHelp)));
            Assert.That(This.GroupName, Is.EqualTo(Another.GroupName).And.Not.EqualTo("BeamScope"), "one group of their own");
            Assert.That(InCard<StackPanel>(Window, "BeamDestinationDetailsPanel").IsEffectivelyVisible, Is.False, "no blank address before a choice");
            Assert.That(InCard<TextBox>(Window, "BeamAddressBox").IsEffectivelyVisible, Is.False);

            Card.SendToAnotherComputer = true;
            Settle(Window);
            Assert.That(InCard<TextBlock>(Window, "BeamDestinationInstructionText").Text, Is.EqualTo(BF.AnotherComputerInstruction));
            Assert.That(InCard<TextBox>(Window, "BeamAddressBox").IsEffectivelyVisible, Is.True);
            Assert.That(AutomationProperties.GetName(InCard<TextBox>(Window, "BeamAddressBox")), Is.EqualTo("Address shown by the receiving Campertron"));
            Assert.That(AutomationProperties.GetName(InCard<TextBox>(Window, "BeamPortBox")), Is.EqualTo("Port shown by the receiving Campertron"));
            Assert.That((Card.BeamAddress, Card.BeamPort), Is.EqualTo((string.Empty, "8791")), "the port starts at 8791; the address is the person's to type");

            Card.SendToThisComputer = true;
            Settle(Window);
            Assert.That((This.IsChecked, Another.IsChecked), Is.EqualTo(((bool?)true, (bool?)false)), "one choice at a time");
            Assert.That(InCard<TextBlock>(Window, "BeamDestinationInstructionText").Text, Is.EqualTo(BF.ThisComputerInstruction));
            Assert.That(InCard<StackPanel>(Window, "BeamAddressPanel").IsEffectivelyVisible, Is.False, "This computer asks for no address");
            Assert.That(InCard<TextBox>(Window, "BeamPortBox").IsEffectivelyVisible && InCard<TextBox>(Window, "BeamCodeBox").IsEffectivelyVisible, Is.True);
            // no Beam was made to show the question, and nothing read this computer's addresses
            Assert.That(Apps.Any(A => A.Busy), Is.False);
            Press(Window, Card.CancelCommand);
        }

        [AvaloniaTest]
        public void D189_SendWithoutAChoice_SaysSoAtTheQuestion_AndTakesTheFocusToItsFirstChoice()
        {
            var (Window, _, Card) = Open();
            Press(Window, Card.SendBeamCommand);
            Press(Window, Card.ContinueToReceiverCommand);
            Card.PairingCode = "ABCD-EFGH-JKMN";
            Press(Window, Card.AskToSendCommand);
            Settle(Window);
            Assert.That(Card.BeamDestinationError, Is.EqualTo(BF.DestinationNotChosen));
            Assert.That(SeverityOf(InCard<TextBlock>(Window, "BeamDestinationErrorText")), Is.EqualTo("Error"));
            Assert.That(InCard<RadioButton>(Window, "SendToThisComputerRadio").IsFocused, Is.True, "the question's first choice has the focus");
            Assert.That((Card.BeamAddressError, Card.BeamPortError, Card.BeamCodeError), Is.EqualTo(((string?)null, (string?)null, (string?)null)), "one problem at a time: where first");
            Assert.That(Card.IsConfirmingSend, Is.False);
            Card.SendToAnotherComputer = true;
            Settle(Window);
            Assert.That(Card.BeamDestinationError, Is.Null, "a choice clears its problem");
            Card.BeamAddress = "receiver.local";
            Press(Window, Card.AskToSendCommand);
            Assert.That(Card.BeamAddressError, Is.EqualTo("That is not an address to send to. Type the IP address the receiver shows."));
            Assert.That(InCard<TextBox>(Window, "BeamAddressBox").IsFocused, Is.True);
            Assert.That(Apps.Any(A => A.Busy), Is.False, "nothing connected");
            Press(Window, Card.CancelCommand);
        }

        [AvaloniaTest]
        public void D189_ThisComputer_SendsToASeparateReceiver_Over127001_AndTheReviewNamesTheDestinationAndTheRoles()
        {
            var (Window, _, Card) = Open();
            // a separate Campertron of this computer, receiving with This computer only (its own application: another program)
            using var Rx = new BeamApplication();
            int Port = BeamPorts.Free();
            (BeamReceiveFlow? R, _) = BeamReceiveFlow.Start(Rx, false, null, Port);
            using (R)
            {
                Press(Window, Card.SendBeamCommand);
                Press(Window, Card.ContinueToReceiverCommand);
                Card.SendToThisComputer = true;
                Card.BeamPort = Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
                Card.PairingCode = new string(R!.CopyCode()!);
                Press(Window, Card.AskToSendCommand);
                Assert.That(Card.IsConfirmingSend, Is.True);
                Assert.That(Card.BeamSummary, Does.StartWith("Destination: This computer. The receiving Campertron's address 127.0.0.1, port " + Port + "."));
                Assert.That(InCard<TextBlock>(Window, "BeamSendRolesText").Text, Is.EqualTo(BF.SendRoles));
                Press(Window, Card.SendNowCommand);
                WaitUntil(() => Card.IsBeamSendResult, () => "the send's end: " + Card);
                Assert.That(R.Completion.Wait(Long), Is.True);
                Assert.That(R.View().State, Is.EqualTo(BeamReceiveState.Arrived));
                R.TakePackage()?.Discard();
            }
            Assert.That(Card.ResultSeverity, Is.EqualTo("Info"));
            Press(Window, Card.DoneCommand);
        }

        [AvaloniaTest]
        public void D189_TheReceiversOwnControls_AreAsTheyWere()
        {
            var (Window, _, Card) = Open();
            Press(Window, Card.ReceiveBeamCommand);
            Assert.That(InCard<RadioButton>(Window, "ThisComputerOnlyRadio").IsChecked, Is.True, "This computer only, as before");
            Assert.That(InCard<RadioButton>(Window, "LocalNetworkRadio").IsEffectivelyVisible, Is.True);
            string View = File.ReadAllText(Path.Join(CampertronUnitTestsRoot(), "CampertronGUI", "Views", "TransferView.axaml"));
            Assert.That(View, Does.Contain("<RadioButton Name=\"ThisComputerOnlyRadio\" GroupName=\"BeamScope\"").And.Contain("<RadioButton Name=\"LocalNetworkRadio\" GroupName=\"BeamScope\""));
            Assert.That(View, Does.Not.Contain("ReceiverHeading"), "the send's former heading word is gone");
            Press(Window, Card.CancelCommand);
        }

        private static string CampertronUnitTestsRoot()
        {
            string? At = AppContext.BaseDirectory;
            while (At != null && !File.Exists(Path.Join(At, "Campertron.sln")))
            {
                At = Path.GetDirectoryName(At);
            }
            return At ?? throw new AssertionException("the repository");
        }
    }
}
