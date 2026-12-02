using System.Net;
using System.Net.Sockets;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Campertron.ViewModels;
using Campertron.Views;
using CampertronUnitTests.function.Beam.Network;
using static CampertronGUITests.GuiTestHelpers;
using BF = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording;

namespace CampertronGUITests
{
    // PT3's F-03 and F-04 at the desktop card (business-rules-gui §46): a sender that leaves before it paired brings the card's status
    // from "A sender is connecting." back to waiting, with the same receiver, code, port and time and nothing counted (before the
    // correction it stayed on "connecting"); a sender of another version is said in the shared sentence, since PT3's F-06 with the
    // waiting status, never alone (BeamCardVersionTests); a wrong code after it is still counted from five; Stop, the 10 minutes and
    // the window's close while a sender is there each end the receiver as before. Raw attempts over loopback in protocol 1's frames
    // (BeamRawAttempts); the receiver's clock is the test's.
    public partial class BeamCardTests
    {
        private static readonly string WaitingWords = BF.ReceiveState(CampertronLibrary.function.Transfer.Beam.Flow.BeamReceiveState.Listening);
        private static readonly string ConnectingWords = BF.ReceiveState(CampertronLibrary.function.Transfer.Beam.Flow.BeamReceiveState.Pairing);

        // a raw attempt off the UI thread (its awaits must not need the dispatcher this thread holds), awaited here
        private static T Raw<T>(Func<Task<T>> Attempt) => Task.Run(Attempt).GetAwaiter().GetResult();

        // a receiver started on the test's clock, two of its 10 minutes gone: its port, code and the time left the card shows
        private (MainWindow Window, MainWindowViewModel ViewModel, TransferViewModel Card, int Port, string Code, string TimeLeft) ListeningOnTheClock()
        {
            Clock_ = new BeamClock();
            var (Window, ViewModel, Card) = Open();
            (int Port, string Code) = Listen(Window, Card);
            WaitUntil(() => Clock_.HasTimerDueIn(TimeSpan.FromMinutes(10)), () => "the 10 minutes armed");
            Clock_.Advance(TimeSpan.FromMinutes(2));
            Card.Tick();
            Settle(Window);
            Assert.That(Card.ListenStatus, Is.EqualTo(WaitingWords));
            return (Window, ViewModel, Card, Port, Code, Card.TimeLeftText!);
        }

        // a sender held at Stage until the card says a sender is connecting; a second connection meanwhile is refused busy
        private static Socket Connected(MainWindow Window, TransferViewModel Card, int Port, BeamRawAttempts.Stage Stage)
        {
            Socket Held = Raw(() => BeamRawAttempts.Hold(Port, Stage));
            WaitUntil(() => Card.ListenStatus == ConnectingWords, () => "connecting: " + Card.ListenStatus);
            Assert.That(Raw(() => BeamRawAttempts.Busy(Port)), Is.EqualTo((byte)2), "busy while one is there");
            Settle(Window);
            Assert.That(Card.ListenStatus, Is.EqualTo(ConnectingWords), "a busy refusal changes nothing of the status");
            return Held;
        }

        [AvaloniaTest]
        [TestCase("BeforeHello")]
        [TestCase("AfterHello")]
        [TestCase("BeforeProof")]
        public void ASenderThatLeavesBeforeItPaired_BringsTheCardBackToWaiting_TheSameCodeAndTime_NothingCounted(string Where)
        {
            var (Window, _, Card, Port, Code, TimeLeft) = ListeningOnTheClock();
            using (Connected(Window, Card, Port, Enum.Parse<BeamRawAttempts.Stage>(Where)))
            {
            }
            WaitUntil(() => Card.ListenStatus == WaitingWords, () => "waiting again: " + Card.ListenStatus);
            Assert.That(Card.IsBeamListening, Is.True, "the same receiver");
            Assert.That(Card.ShownCode, Is.EqualTo(Code), "the same code");
            Assert.That(Clock_!.HasTimerDueIn(TimeSpan.FromMinutes(8)), Is.True, "the same 10 minutes");
            Assert.That(Clock_.HasTimerDueIn(TimeSpan.FromMinutes(10)), Is.False, "not started again");
            Card.Tick();
            Settle(Window);
            Assert.That(Card.TimeLeftText, Is.EqualTo(TimeLeft));
            Assert.That(BeamPorts.CanBind(IPAddress.Loopback, Port), Is.False, "the same port, still listening");
            // nothing was counted: a wrong code now is the first of five
            Assert.That(Raw(() => BeamRawAttempts.Run(Port, BeamRawAttempts.Kind.WrongProof)), Is.EqualTo((byte)3));
            WaitUntil(() => Card.ListenStatus == BF.AttemptFailed(4), () => "the attempt said: " + Card.ListenStatus);
            Press(Window, Card.StopReceiverCommand);
            WaitUntil(() => Card.IsBeamReceiveResult, () => Card.ToString());
            Assert.That(BeamPorts.CanBind(IPAddress.Loopback, Port), Is.True);
        }

        // a wrong code's count is kept through a sender that leaves, and the next is the fourth; then a sender of another version is
        // said once in the shared sentence, with the waiting status and the count (PT3's F-06), and is not a failed proof; the right
        // code then pairs
        [AvaloniaTest]
        public void TheCount_IsKeptThroughASenderThatLeaves_ASenderOfAnotherVersionIsSaid_AndTheRightCodeStillPairs()
        {
            var (Window, _, Card, Port, Code, _) = ListeningOnTheClock();
            Assert.That(Raw(() => BeamRawAttempts.Run(Port, BeamRawAttempts.Kind.WrongProof)), Is.EqualTo((byte)3));
            WaitUntil(() => Card.ListenStatus == BF.AttemptFailed(4), () => Card.ListenStatus ?? string.Empty);
            Clock_!.Advance(TimeSpan.FromSeconds(1));
            using (Connected(Window, Card, Port, BeamRawAttempts.Stage.BeforeProof))
            {
            }
            WaitUntil(() => Card.ListenStatus == WaitingWords + " " + BF.AttemptFailed(4), () => "waiting, the count kept: " + Card.ListenStatus);
            Assert.That(Raw(() => BeamRawAttempts.Run(Port, BeamRawAttempts.Kind.OtherVersion)), Is.EqualTo((byte)1));
            string WaitingAgain = WaitingWords + " " + BF.AttemptFailed(4) + " " + BF.OtherVersionTried;
            WaitUntil(() => Card.ListenStatus == WaitingAgain, () => "another version, said with waiting, never alone: " + Card.ListenStatus);
            Assert.That(InCard<TextBlock>(Window, "ListenStatusText").Text, Is.EqualTo(WaitingAgain), "on screen, in the polite live status");
            Assert.That(Avalonia.Automation.AutomationProperties.GetLiveSetting(InCard<TextBlock>(Window, "ListenStatusText")), Is.EqualTo(Avalonia.Automation.AutomationLiveSetting.Polite));
            Assert.That(Card.ShownCode, Is.EqualTo(Code));
            Assert.That(Raw(() => BeamRawAttempts.Run(Port, BeamRawAttempts.Kind.WrongProof)), Is.EqualTo((byte)3));
            WaitUntil(() => Card.ListenStatus == BF.AttemptFailed(3), () => "the second failed proof, not the third: " + Card.ListenStatus);
            Clock_.Advance(TimeSpan.FromSeconds(1));
            using var Tx = new CampertronLibrary.function.Transfer.Beam.Flow.BeamApplication();
            (CampertronLibrary.function.Transfer.Beam.Flow.BeamSendFlow? Send, _) = CampertronLibrary.function.Transfer.Beam.Flow.BeamSendFlow.Start(Tx, Sender, Default(Sender), "127.0.0.1", Port, Code);
            using (Send)
            {
                WaitUntil(() => Card.IsImportChoices, () => Card.ToString());
            }
            Press(Window, Card.CancelCommand);
        }

        // Stop while a sender is there: the card says it stops, never "waiting" again, and nothing is left
        [AvaloniaTest]
        public void Stop_WhileASenderIsThere_EndsTheReceiver_NeverWaitingAgain_AndNothingIsLeft()
        {
            var (Window, _, Card, Port, _, _) = ListeningOnTheClock();
            Socket Held = Connected(Window, Card, Port, BeamRawAttempts.Stage.BeforeProof);
            try
            {
                Press(Window, Card.StopReceiverCommand);
                Assert.That(Card.ListenStatus, Is.Not.EqualTo(WaitingWords));
            }
            finally
            {
                Held.Dispose();
            }
            WaitUntil(() => Card.IsBeamReceiveResult, () => Card.ToString());
            Assert.That(Card.ResultText, Is.EqualTo("Stopped. Nothing was changed."));
            Assert.That(BeamPorts.CanBind(IPAddress.Loopback, Port), Is.True);
        }

        // the 10 minutes while a sender that has not paired is there: the receiver stops by itself, as without one
        [AvaloniaTest]
        public void TheTenMinutes_WhileASenderIsThere_StopTheReceiver_InItsWords()
        {
            var (Window, _, Card, Port, _, _) = ListeningOnTheClock();
            using (Connected(Window, Card, Port, BeamRawAttempts.Stage.BeforeProof))
            {
                Clock_!.Advance(TimeSpan.FromMinutes(8));
                WaitUntil(() => Card.IsBeamReceiveResult, () => Card.ToString());
            }
            Assert.That(Card.ResultText, Is.EqualTo("The receiver stopped by itself after 10 minutes without a sender. Start it again for a new pairing code. Nothing was changed."));
            Assert.That(BeamPorts.CanBind(IPAddress.Loopback, Port), Is.True);
        }

        // the window's close while a sender is there: asked first; Stop Beam and close frees the port and closes the connection
        [AvaloniaTest]
        public void TheWindowsClose_WhileASenderIsThere_AsksFirst_AndStopAndCloseFreesThePortAndTheConnection()
        {
            var (Window, ViewModel, Card, Port, _, _) = ListeningOnTheClock();
            using Socket Held = Connected(Window, Card, Port, BeamRawAttempts.Stage.BeforeProof);
            Assert.That(ViewModel.HoldsClose(true), Is.True);
            Settle(Window);
            bool Allowed = false;
            ViewModel.CloseAllowed += () => Allowed = true;
            ViewModel.StopBeamAndClose();
            Assert.That(Allowed, Is.True);
            Assert.That(BeamPorts.CanBind(IPAddress.Loopback, Port), Is.True, "the listener closed before the window");
            Held.ReceiveTimeout = 10000;
            byte[] Buffer = new byte[64];
            Assert.That(() => { while (Held.Receive(Buffer) > 0) { } }, Throws.Nothing, "the connection was closed");
            Assert.That(Card.BeamHoldsClose, Is.False);
        }
    }
}
