using System.Net;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Headless.NUnit;
using Avalonia.Styling;
using Campertron.ViewModels;
using Campertron.Views;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronUnitTests.function.Beam.Network;
using static CampertronGUITests.GuiTestHelpers;
using BF = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording;

namespace CampertronGUITests
{
    // PT3's F-06 at the desktop card (business-rules-gui §46): a sender of another version is an event, not the receiver's state.
    // Refused (no common version) and gone, it is said with the status the receiver is in after it, "Waiting for a sender." and
    // the core's sentence, the web UI's words, in one change of the polite status (once, never again at each second); the same
    // receiver goes on (its port, code, 10 minutes, connections and failed attempts), a busy refusal and a wrong code are as
    // before, a later sender of this version pairs; Stop, Escape, the 10 minutes, too many attempts, the window's close and a
    // close that is not the user's each end it, never "waiting" again, and leave nothing. The code stays out of the accessibility
    // tree; the status stays whole in both themes, the system's, the minimum width and a wide window. Raw attempts over loopback in
    // protocol 1's frames (BeamRawAttempts); the receiver's clock is the test's. The order of the looks themselves:
    // BeamListenStatusTests.
    public partial class BeamCardTests
    {
        private static readonly string WaitingAfterOtherVersion = WaitingWords + " " + BF.OtherVersionTried;
        private const string TooManyAttempts = "The receiver was stopped after too many attempts. Start it again for a new code. Nothing was changed.";

        // a sender of another version, refused (1: no common version), and the card's status once it is gone
        private static void OtherVersionAttempt(TransferViewModel Card, int Port, string Expected)
        {
            Assert.That(Raw(() => BeamRawAttempts.Run(Port, BeamRawAttempts.Kind.OtherVersion)), Is.EqualTo((byte)1), "refused: no common version");
            WaitUntil(() => Card.ListenStatus == Expected, () => "waiting again, the attempt said: " + Card.ListenStatus);
        }

        // every value the card's status takes from now on
        private static List<string?> StatusesFromNow(TransferViewModel Card)
        {
            var Seen = new List<string?>();
            Card.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(TransferViewModel.ListenStatus))
                {
                    Seen.Add(Card.ListenStatus);
                }
            };
            return Seen;
        }

        // what the status's block announces from now on (its polite live region's changes of name, as a screen reader gets them)
        private static List<string?> Announced(MainWindow Window)
        {
            var Names = new List<string?>();
            AutomationPeer Peer = ControlAutomationPeer.CreatePeerForElement(InCard<SeverityBlock>(Window, "ListenStatusBlock"));
            Peer.PropertyChanged += (_, e) =>
            {
                if (e.Property == AutomationElementIdentifiers.NameProperty)
                {
                    Names.Add(e.NewValue as string);
                }
            };
            return Names;
        }

        private static void NeverWaiting(List<string?> Seen, string When) =>
            Assert.That(Seen.Where(S => S != null && S.Contains(WaitingWords, StringComparison.Ordinal)), Is.Empty, When + ": " + string.Join(" | ", Seen));

        [AvaloniaTest]
        public void ASenderOfAnotherVersion_IsSaidWithWaiting_OnceOnScreenAndToAssistiveTechnology_TheSameReceiverGoesOn_AndTheRightCodePairs()
        {
            var (Window, _, Card, Port, Code, TimeLeft) = ListeningOnTheClock();
            List<string?> Names = Announced(Window);
            OtherVersionAttempt(Card, Port, WaitingAfterOtherVersion);
            Settle(Window);
            // both: the attempt changed nothing, and the receiver waits; on screen, and one polite announcement, in words
            SeverityBlock Block = InCard<SeverityBlock>(Window, "ListenStatusBlock");
            Assert.That(InCard<TextBlock>(Window, "ListenStatusText").Text, Is.EqualTo(WaitingAfterOtherVersion));
            Assert.That(Block.IsEffectivelyVisible, Is.True);
            Assert.That(Block.AccessibleText, Is.EqualTo("Info: " + WaitingAfterOtherVersion), "the words, not a color alone");
            Assert.That(AutomationProperties.GetLiveSetting(Block), Is.EqualTo(AutomationLiveSetting.Polite));
            Assert.That(Names.Count(N => N == Block.AccessibleText), Is.EqualTo(1), "announced once: " + string.Join(" | ", Names));
            Assert.That(Names.Last(), Is.EqualTo(Block.AccessibleText));
            // the same receiver: on, its code, its 10 minutes, its port
            Assert.That(Card.IsBeamListening, Is.True);
            Assert.That(Card.ShownCode, Is.EqualTo(Code), "the same code");
            Assert.That(Clock_!.HasTimerDueIn(TimeSpan.FromMinutes(8)), Is.True, "the same 10 minutes");
            Assert.That(Clock_.HasTimerDueIn(TimeSpan.FromMinutes(10)), Is.False, "not started again");
            Card.Tick();
            Settle(Window);
            Assert.That(Card.TimeLeftText, Is.EqualTo(TimeLeft));
            Assert.That(BeamPorts.CanBind(IPAddress.Loopback, Port), Is.False, "the same port, still listening");
            Assert.That(HoldsCode(AccessibilityTree(Window), Code), Is.False, "the code is not in the accessibility tree");
            // the seconds after it: the status stays, and nothing is announced again
            int Said = Names.Count;
            for (int Second = 0; Second < 5; Second++)
            {
                Clock_.Advance(TimeSpan.FromSeconds(1));
                Card.Tick();
                Settle(Window);
            }
            Assert.That(Card.ListenStatus, Is.EqualTo(WaitingAfterOtherVersion), "kept until something else happens");
            Assert.That(Names, Has.Count.EqualTo(Said), "nothing announced again: " + string.Join(" | ", Names));
            // a later sender of this version, with the code shown, pairs; the code is then gone, and nothing says waiting
            List<string?> After = StatusesFromNow(Card);
            using var Tx = new BeamApplication();
            (BeamSendFlow? Send, _) = BeamSendFlow.Start(Tx, Sender, Default(Sender), "127.0.0.1", Port, Code);
            using (Send)
            {
                WaitUntil(() => Card.IsImportChoices, () => "the later sender paired: " + Card + " " + Card.ListenStatus);
            }
            NeverWaiting(After, "after the pairing");
            Assert.That(Card.ShownCode, Is.Null);
            Press(Window, Card.CancelCommand);
        }

        [AvaloniaTest]
        public void AfterASenderOfAnotherVersion_ABusyRefusalAndWrongCodesAreAsBefore_CountedFromFive_AndTheFifthEndsIt_NeverWaiting()
        {
            var (Window, _, Card, Port, Code, _) = ListeningOnTheClock();
            OtherVersionAttempt(Card, Port, WaitingAfterOtherVersion);
            // a sender there, a second refused busy, "connecting"; it leaves: waiting again, the event kept
            using (Connected(Window, Card, Port, BeamRawAttempts.Stage.BeforeProof))
            {
            }
            WaitUntil(() => Card.ListenStatus == WaitingAfterOtherVersion, () => "waiting again: " + Card.ListenStatus);
            // wrong codes, as before: each said alone with the attempts left, from five, the same receiver and code
            for (int Left = 4; Left >= 1; Left--)
            {
                Assert.That(Raw(() => BeamRawAttempts.Run(Port, BeamRawAttempts.Kind.WrongProof)), Is.EqualTo((byte)3));
                int Expected = Left;
                WaitUntil(() => Card.ListenStatus == BF.AttemptFailed(Expected), () => "the attempt said: " + Card.ListenStatus);
                Assert.That(Card.IsBeamListening && Card.ShownCode == Code, Is.True);
                Clock_!.Advance(TimeSpan.FromSeconds(1));
            }
            // the fifth: the receiver stops after too many attempts; the end is the result's, never waiting
            List<string?> After = StatusesFromNow(Card);
            Assert.That(Raw(() => BeamRawAttempts.Run(Port, BeamRawAttempts.Kind.WrongProof)), Is.EqualTo((byte)3));
            WaitUntil(() => Card.IsBeamReceiveResult, () => "the end: " + Card + " " + Card.ListenStatus);
            Assert.That(Card.ResultText, Is.EqualTo(TooManyAttempts));
            NeverWaiting(After, "the terminal failure");
            Assert.That(Card.ListenStatus, Is.Null);
            Assert.That(BeamPorts.CanBind(IPAddress.Loopback, Port), Is.True);
        }

        [AvaloniaTest]
        public void ASenderOfAnotherVersion_CountsAsOneOfTheTwentyConnections_AndATwentiethOfAnotherVersionEndsIt_NeverWaiting()
        {
            var (Window, _, Card, Port, _, _) = ListeningOnTheClock();
            OtherVersionAttempt(Card, Port, WaitingAfterOtherVersion);
            // connections 2 to 19: nine senders held, each with a second connection refused busy
            for (int Held = 0; Held < 9; Held++)
            {
                using (Connected(Window, Card, Port, BeamRawAttempts.Stage.BeforeHello))
                {
                }
                WaitUntil(() => Card.ListenStatus == WaitingAfterOtherVersion, () => "waiting again: " + Card.ListenStatus);
            }
            Assert.That(Card.IsBeamListening, Is.True, "19 connections: still on");
            // the twentieth, another sender of another version: refused, and the receiver ends after too many attempts in that look
            List<string?> After = StatusesFromNow(Card);
            Assert.That(Raw(() => BeamRawAttempts.Run(Port, BeamRawAttempts.Kind.OtherVersion)), Is.EqualTo((byte)1));
            WaitUntil(() => Card.IsBeamReceiveResult, () => "the twentieth ended it: " + Card + " " + Card.ListenStatus);
            Assert.That(Card.ResultText, Is.EqualTo(TooManyAttempts));
            NeverWaiting(After, "the twentieth connection's end");
            Assert.That(Card.ListenStatus, Is.Null);
            Assert.That(BeamPorts.CanBind(IPAddress.Loopback, Port), Is.True);
        }

        [AvaloniaTest]
        public void AfterASenderOfAnotherVersion_TheKeyboardReachesEveryControl_AndEscapeStopsTheReceiver_NeverWaiting()
        {
            var (Window, _, Card, Port, _, _) = ListeningOnTheClock();
            OtherVersionAttempt(Card, Port, WaitingAfterOtherVersion);
            AssertInOrder(TabOrder(Window), "CopyAddressButton", "CopyPortButton", "CopyCodeButton", "SpellCodeButton", "StopReceiverButton");
            List<string?> After = StatusesFromNow(Card);
            Window.Focus();
            InCard<Button>(Window, "StopReceiverButton").Focus();
            KeyPress(Window, Key.Escape);
            WaitUntil(() => Card.IsBeamReceiveResult, () => "Escape stopped it: " + Card);
            Assert.That(After.FirstOrDefault(), Is.EqualTo(BF.StoppingReceiver), "the stop said first: " + string.Join(" | ", After));
            NeverWaiting(After, "after Stop");
            Assert.That(Card.ResultText, Is.EqualTo("Stopped. Nothing was changed."));
            Assert.That(BeamPorts.CanBind(IPAddress.Loopback, Port), Is.True);
        }

        [AvaloniaTest]
        public void AfterASenderOfAnotherVersion_TheLastMinuteIsWarned_AndTheTenMinutesStopTheReceiver_NeverWaiting()
        {
            var (Window, _, Card, Port, _, _) = ListeningOnTheClock();
            OtherVersionAttempt(Card, Port, WaitingAfterOtherVersion);
            Clock_!.Advance(TimeSpan.FromMinutes(7));
            Card.Tick();
            Settle(Window);
            Assert.That(Card.IsLastMinute, Is.True, "the last minute's warning");
            Assert.That(Card.ListenStatus, Is.EqualTo(WaitingAfterOtherVersion), "the status kept beside it");
            List<string?> After = StatusesFromNow(Card);
            Clock_.Advance(TimeSpan.FromMinutes(1));
            WaitUntil(() => Card.IsBeamReceiveResult, () => Card.ToString());
            Assert.That(Card.ResultText, Is.EqualTo("The receiver stopped by itself after 10 minutes without a sender. Start it again for a new pairing code. Nothing was changed."));
            NeverWaiting(After, "after the 10 minutes");
            Assert.That(BeamPorts.CanBind(IPAddress.Loopback, Port), Is.True);
        }

        [AvaloniaTest]
        public void TheWindowsClose_AfterASenderOfAnotherVersion_AsksFirst_AndStopAndCloseFreesThePort()
        {
            var (Window, ViewModel, Card, Port, _, _) = ListeningOnTheClock();
            OtherVersionAttempt(Card, Port, WaitingAfterOtherVersion);
            Assert.That(ViewModel.HoldsClose(true), Is.True, "Beam's question first");
            Settle(Window);
            List<string?> After = StatusesFromNow(Card);
            bool Allowed = false;
            ViewModel.CloseAllowed += () => Allowed = true;
            ViewModel.StopBeamAndClose();
            Assert.That(Allowed, Is.True);
            Assert.That(BeamPorts.CanBind(IPAddress.Loopback, Port), Is.True, "the listener closed before the window");
            Assert.That(Card.BeamHoldsClose, Is.False);
            NeverWaiting(After, "after Stop Beam and close");
            Assert.That(Apps.Any(A => A.Busy), Is.False, "nothing of Beam goes on");
        }

        [AvaloniaTest]
        public void ACloseThatIsNotTheUsers_AfterASenderOfAnotherVersion_EndsTheReceiverWithoutAQuestion_AndLeavesNothing()
        {
            var (Window, ViewModel, Card, Port, _, _) = ListeningOnTheClock();
            OtherVersionAttempt(Card, Port, WaitingAfterOtherVersion);
            Assert.That(ViewModel.HoldsClose(false), Is.False, "a shutdown is not held");
            Window.Close();
            Settle(Window);
            Assert.That(BeamPorts.CanBind(IPAddress.Loopback, Port), Is.True, "the window's end stopped the receiver");
            Assert.That(Apps.Any(A => A.Busy), Is.False, "nothing of Beam goes on");
            Assert.That(Card.HasShownCode, Is.False, "the code is gone");
        }

        [AvaloniaTest]
        public void AfterASenderOfAnotherVersion_TheStatusIsWhole_InLightDarkAndTheSystems_AtTheMinimumWidthAndWide()
        {
            foreach (ThemeVariant Theme in new[] { ThemeVariant.Light, ThemeVariant.Dark, ThemeVariant.Default })
            {
                foreach (double Width in new[] { 720.0, 1400.0 })
                {
                    var (Window, _, Card) = Open();
                    Application.Current!.RequestedThemeVariant = Theme;
                    Window.Width = Width;
                    Settle(Window);
                    (int Port, _) = Listen(Window, Card);
                    OtherVersionAttempt(Card, Port, WaitingAfterOtherVersion);
                    Settle(Window);
                    string Where = Theme + " at " + Width;
                    AssertInsideCard(Window, "ListenStatusBlock", "ListenStatusText", "StopReceiverButton", "ShownCodeText", "TimeLeftTextBlock");
                    TextBlock Text = InCard<TextBlock>(Window, "ListenStatusText");
                    Assert.That(Text.Text, Is.EqualTo(WaitingAfterOtherVersion), Where);
                    Assert.That(Text.TextLayout.Height, Is.LessThanOrEqualTo(Text.Bounds.Height + 0.5), Where + ": every line shown");
                    Assert.That(Text.TextLayout.WidthIncludingTrailingWhitespace, Is.LessThanOrEqualTo(Text.Bounds.Width + 0.5), Where + ": wrapped within its box");
                    Assert.That(InCard<SeverityBlock>(Window, "ListenStatusBlock").AccessibleText, Is.EqualTo("Info: " + WaitingAfterOtherVersion), Where);
                    Press(Window, Card.StopReceiverCommand);
                    WaitUntil(() => Card.IsBeamReceiveResult, () => Card.ToString());
                    Press(Window, Card.DoneCommand);
                    Window.Close();
                }
            }
            Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
        }
    }
}
