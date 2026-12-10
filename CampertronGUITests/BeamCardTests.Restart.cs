using System.Net;
using System.Net.Sockets;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.VisualTree;
using Campertron;
using Campertron.ViewModels;
using Campertron.Views;
using CampertronLibrary.function.RecDotOrg.api;
using CampertronLibrary.function.Transfer.Beam.Flow;
using static CampertronGUITests.GuiTestHelpers;

namespace CampertronGUITests
{
    // v0.6.0 (Parity Sync), finding PS-05: the automatic restart after a refresh of the campground data (D62) and Beam
    // (D151), in the real window on the headless platform, with this class's own Beam fixture (loopback only) and the
    // refresh tests' faked refresh and restart (CampgroundDataTests' TestRefresh: nothing is downloaded, no process starts,
    // and "Campertron ends" is a counter). PR 1 pinned what the audit read in the code: the restart was withheld only for
    // unsaved changes in Settings or Searches, never for Beam, and its end took Beam with it unasked. Since PR 2 the
    // restart waits while Beam needs the person's attention, as the window's close question understands that (a receiver
    // that is on, a send that runs, settings that arrived and were not imported or discarded): the card says why, nothing
    // of Beam is stopped, imported, discarded or written for it, and once the person has resolved it through Beam's own
    // controls the restart goes on as always. Without Beam the restart is as it was.
    public partial class BeamCardTests
    {
        public enum BeamAtTheRestart
        {
            // nothing of Beam (AutomaticRestartTests pins the restart itself)
            None,
            // a receiver listens: its port open, its code on the screen
            Listening,
            // a send waits for its receiver's answer
            Sending,
            // settings arrived and wait for this person's preview and yes; nothing of them is saved
            ReceivedNotApplied,
        }

        private (MainWindow Window, MainWindowViewModel ViewModel, TransferViewModel Card, TestRefresh Refresh) OpenWithARefresh()
        {
            var Refresh = new TestRefresh();
            var (Window, ViewModel) = ShowWindow(Refresh: Refresh.Seams(), Transfer: new TransferSeams { NewBeam = NewBeam });
            ShowSettingsTab(Window, MainWindow.SystemSettingsTabIndex);
            Settle(Window);
            TransferViewModel Card = ViewModel.SystemSettings.Transfer!;
            Card.CopyText = Text => { Copied.Add(Text); return Task.FromResult(true); };
            return (Window, ViewModel, Card, Refresh);
        }

        // Refresh campground data…, Start refresh, and the refresh ends as one that installed new data
        private static void RefreshInstalls(MainWindow Window, CampgroundDataViewModel Data, TestRefresh Refresh)
        {
            Press(Window, Data.RefreshCommand);
            Press(Window, Data.StartCommand);
            Assert.That(Refresh.WaitForCall(), Is.True, "the refresh ran");
            Refresh.Finish(new RidbRefreshResult(RidbRefreshOutcome.Refreshed, RidbRefreshStage.Completed, true, DateTime.UtcNow, TimeSpan.FromSeconds(1), RidbRefreshResult.NoProblems,
                null, null, false));
            WaitUntil(() => !Data.IsRunning, () => "the refresh did not end");
            Settle(Window);
        }

        // Beam in one of its states, as a person would have left it; Port: the receiver's, where one listens
        private (int Port, BeamSendFlow? Send) PutBeamIn(BeamAtTheRestart State, MainWindow Window, TransferViewModel Card, Socket Silent, BeamApplication Tx)
        {
            switch (State)
            {
                case BeamAtTheRestart.Listening:
                    return (Listen(Window, Card).Port, null);
                case BeamAtTheRestart.Sending:
                    Silent.Bind(new IPEndPoint(IPAddress.Loopback, 0));
                    Silent.Listen();
                    Press(Window, Card.SendBeamCommand);
                    Press(Window, Card.ContinueToReceiverCommand);
                    Card.SendToAnotherComputer = true;
                    Card.BeamAddress = "127.0.0.1";
                    Card.BeamPort = ((IPEndPoint)Silent.LocalEndPoint!).Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    Card.PairingCode = "ABCD-EFGH-JKMN";
                    Press(Window, Card.AskToSendCommand);
                    Press(Window, Card.SendNowCommand);
                    Assert.That(Card.IsBeamSending, Is.True);
                    return (0, null);
                case BeamAtTheRestart.ReceivedNotApplied:
                    (int At, string Code) = Listen(Window, Card);
                    (BeamSendFlow? Send, _) = BeamSendFlow.Start(Tx, Sender, Default(Sender), "127.0.0.1", At, Code);
                    WaitUntil(() => Card.IsImportChoices, () => "settings arrived: " + Card);
                    Assert.That(Card.CameByBeam, Is.True);
                    return (At, Send);
                default:
                    return (0, null);
            }
        }

        // the second's look of the card while its restart waits (the refresh tests' manual timers hold its ticker)
        private void ASecondPasses(MainWindow Window, CampgroundDataViewModel Data)
        {
            Data.Tick();
            Settle(Window);
        }

        // PS-05: with nothing of Beam on, the automatic restart after a refresh is as it always was: its handoff is made
        // at once and Campertron ends; nothing waits and nothing is asked (AutomaticRestartTests pins the restart itself)
        [AvaloniaTest]
        public void WithNothingOfBeamOn_TheAutomaticRestartAfterARefresh_IsAsItWas()
        {
            var (Window, ViewModel, Card, Refresh) = OpenWithARefresh();
            CampgroundDataViewModel Data = ViewModel.SystemSettings.CampgroundData!;
            Assert.That(Card.BeamHoldsClose, Is.False);

            RefreshInstalls(Window, Data, Refresh);
            Assert.That(Data.IsRestartWaiting, Is.False, "nothing to wait for");
            CampgroundDataTests.WaitForRestart(Data);
            Settle(Window);

            Assert.That(Refresh.Handoffs.Count, Is.EqualTo(1));
            Assert.That(Data.LastRestart!.Succeeded, Is.True);
            Assert.That(Refresh.Exits, Is.EqualTo(1), "Campertron ends");
            Assert.That((Data.NeedsManualRestart, Data.IsRestartWaiting), Is.EqualTo((false, false)));
            Assert.That((ViewModel.IsConfirmingBeamClose, ViewModel.IsAskingAboutClose), Is.EqualTo((false, false)));
            Assert.That(ViewModel.HoldsClose(false), Is.False, "the application's own end is never held");
        }

        // PS-05. Whatever Beam is doing, a refresh can be started (only an import's apply holds it back). When it has
        // installed its data and Beam is on (a receiver listens, a send runs, or settings arrived and wait for their
        // preview), the automatic restart is withheld: no handoff is made and Campertron does not end. The card says that
        // the restart waits and why, and what to do. Nothing of Beam is touched: the receiver still listens on its port,
        // the send still runs, what arrived still waits, nothing is saved, and no question is put in the person's way.
        // Each second the card looks again and, while Beam is on, does nothing. Once the person has ended Beam through its
        // own controls (Stop receiver; Cancel, which also discards what arrived), the restart goes on as always
        [AvaloniaTest]
        public void TheAutomaticRestartAfterARefresh_WaitsWhileBeamIsOn_SaysWhy_TouchesNothingOfBeam_AndGoesOnOnceThePersonHasEndedIt(
            [Values(BeamAtTheRestart.Listening, BeamAtTheRestart.Sending, BeamAtTheRestart.ReceivedNotApplied)] BeamAtTheRestart State)
        {
            var (Window, ViewModel, Card, Refresh) = OpenWithARefresh();
            CampgroundDataViewModel Data = ViewModel.SystemSettings.CampgroundData!;
            Dictionary<string, string> Before = Saved(Folders.Config);
            using var Silent = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            using var Tx = new BeamApplication();
            BeamSendFlow? Send = null;
            try
            {
                (int Port, Send) = PutBeamIn(State, Window, Card, Silent, Tx);
                Assert.That(Card.BeamHoldsClose, Is.True, "what a person's close would be asked about");
                Assert.That(Saved(Folders.Config), Is.EqualTo(Before), "nothing of Beam is saved before a yes");

                // the refresh is offered and runs, whatever Beam does
                RefreshInstalls(Window, Data, Refresh);

                // the restart waits
                Assert.That((Data.IsRestartWaiting, Data.IsRestarting, Data.NeedsManualRestart), Is.EqualTo((true, false, false)));
                Assert.That((Refresh.Handoffs.Count, Refresh.Exits), Is.EqualTo((0, 0)), "no handoff was made and Campertron did not end");
                Assert.That(Data.LastRestart, Is.Null, "no restart was attempted");
                Assert.That(Data.StatusText, Is.EqualTo(CampgroundDataViewModel.RestartWaitingText));
                Assert.That(Data.StatusText, Does.Contain("waiting because Beam needs your attention").And.Contain("Campertron then restarts")
                    .And.Contain("import or discard what arrived"), "why it waits, what to do, and what happens then");
                Assert.That(Window.GetVisualDescendants().OfType<TextBlock>().Single(T => T.Name == "RefreshStatusText").Text, Is.EqualTo(CampgroundDataViewModel.RestartWaitingText), "on the card, its live status line");
                Assert.That((Data.CanRequest, Data.ShowsRefreshButton), Is.EqualTo((false, false)), "no other refresh meanwhile");
                Assert.That((ViewModel.IsConfirmingBeamClose, ViewModel.IsAskingAboutClose), Is.EqualTo((false, false)), "no question is put in the person's way");

                // nothing of Beam was touched, and a second's look while it is on changes nothing
                for (int Look = 0; Look < 3; Look++)
                {
                    ASecondPasses(Window, Data);
                }
                Assert.That((Data.IsRestartWaiting, Refresh.Handoffs.Count, Refresh.Exits), Is.EqualTo((true, 0, 0)));
                Assert.That(Card.BeamHoldsClose, Is.True, "Beam is as it was");
                switch (State)
                {
                    case BeamAtTheRestart.Listening:
                        Assert.That(Card.IsBeamListening, Is.True, "still listening");
                        Assert.That(BeamPorts.CanBind(IPAddress.Loopback, Port), Is.False, "its port still open");
                        break;
                    case BeamAtTheRestart.Sending:
                        Assert.That(Card.IsBeamSending, Is.True, "still sending");
                        break;
                    case BeamAtTheRestart.ReceivedNotApplied:
                        Assert.That((Card.IsImportChoices, Card.CameByBeam), Is.EqualTo((true, true)), "what arrived still waits for its preview");
                        break;
                }
                Assert.That(Saved(Folders.Config), Is.EqualTo(Before), "nothing was applied or written for the restart");

                // the person ends Beam through its own controls: the receiver is stopped, the send or what arrived is canceled
                Press(Window, State == BeamAtTheRestart.Listening ? Card.StopReceiverCommand : Card.CancelCommand);
                WaitUntil(() => !Card.BeamHoldsClose, () => "Beam ended: " + Card);
                WaitUntil(() => !Apps.Any(A => A.Busy), () => "Beam stopped");
                Assert.That((Refresh.Handoffs.Count, Refresh.Exits), Is.EqualTo((0, 0)), "ending Beam restarts nothing by itself: the card's next look does");

                // then the restart goes on as always
                ASecondPasses(Window, Data);
                CampgroundDataTests.WaitForRestart(Data);
                Settle(Window);
                Assert.That(Data.IsRestartWaiting, Is.False);
                Assert.That(Refresh.Handoffs.Count, Is.EqualTo(1), "the handoff is made");
                Assert.That(Data.LastRestart!.Succeeded, Is.True);
                Assert.That(Refresh.Exits, Is.EqualTo(1), "and Campertron ends");
                Assert.That(Data.NeedsManualRestart, Is.False);
                Assert.That(Saved(Folders.Config), Is.EqualTo(Before), "what was discarded was never saved");
            }
            finally
            {
                Send?.Dispose();
            }
        }

        // PS-05: settings that arrived are never applied for the restart, but the person may import them while it waits
        // (the wait is not a refresh that runs, which an apply refuses): after their preview and their yes the import is
        // applied as always, what arrived is gone with it, and the restart then goes on
        [AvaloniaTest]
        public void WhileTheRestartWaits_ThePersonCanImportWhatArrived_AndTheRestartFollowsTheImport()
        {
            var (Window, ViewModel, Card, Refresh) = OpenWithARefresh();
            CampgroundDataViewModel Data = ViewModel.SystemSettings.CampgroundData!;
            using var Silent = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            using var Tx = new BeamApplication();
            (_, BeamSendFlow? Send) = PutBeamIn(BeamAtTheRestart.ReceivedNotApplied, Window, Card, Silent, Tx);
            using (Send)
            {
                Dictionary<string, string> Before = Saved(Folders.Config);
                RefreshInstalls(Window, Data, Refresh);
                Assert.That(Data.IsRestartWaiting, Is.True);
                ASecondPasses(Window, Data);
                Assert.That(Saved(Folders.Config), Is.EqualTo(Before), "nothing is applied by the wait");
                Assert.That(Card.LastApply, Is.Null);

                Press(Window, Card.ShowPreviewCommand);
                WaitUntil(() => Card.IsImportPreview, () => Card.ToString());
                ASecondPasses(Window, Data);
                Assert.That((Data.IsRestartWaiting, Refresh.Handoffs.Count), Is.EqualTo((true, 0)), "a preview applies nothing and the restart still waits");
                Press(Window, Card.ApplyCommand);
                Press(Window, Card.ApplyNowCommand);
                WaitUntil(() => !Card.IsBusy, () => Card.ToString());
                Assert.That(Card.LastApply!.Applied, Is.True, Card.LastApply.ToString());
                Assert.That(Card.BeamHoldsClose, Is.False, "what arrived was applied and is gone");

                ASecondPasses(Window, Data);
                CampgroundDataTests.WaitForRestart(Data);
                Assert.That((Refresh.Handoffs.Count, Refresh.Exits, Data.LastRestart!.Succeeded), Is.EqualTo((1, 1, true)), "the restart follows the import");
            }
        }

        // PS-05: while the restart waits, the person's close of the window is the ordinary one. It asks Beam's question;
        // Keep Campertron open leaves everything as it was, the restart still waiting. Stop Beam and close stops Beam and
        // closes the window, and the restart that waited never happens: no handoff, no new Campertron, while the window
        // the person closed goes away (the new campground data is used by the next start)
        [AvaloniaTest]
        public void WhileTheRestartWaits_ThePersonsCloseAsksBeamsQuestion_AndStopBeamAndCloseClosesWithoutARestart()
        {
            var (Window, ViewModel, Card, Refresh) = OpenWithARefresh();
            CampgroundDataViewModel Data = ViewModel.SystemSettings.CampgroundData!;
            (int Port, _) = Listen(Window, Card);
            RefreshInstalls(Window, Data, Refresh);
            Assert.That(Data.IsRestartWaiting, Is.True);

            Assert.That(ViewModel.HoldsClose(true), Is.True, "a person's close asks about Beam, as always");
            Assert.That(ViewModel.IsConfirmingBeamClose, Is.True);
            ASecondPasses(Window, Data);
            ViewModel.KeepBeamOpen();
            Settle(Window);
            Assert.That((ViewModel.IsConfirmingBeamClose, Card.IsBeamListening, Data.IsRestartWaiting), Is.EqualTo((false, true, true)), "Keep Campertron open: as it was");
            Assert.That((Refresh.Handoffs.Count, Refresh.Exits), Is.EqualTo((0, 0)));

            Assert.That(ViewModel.HoldsClose(true), Is.True);
            ViewModel.StopBeamAndClose();
            WaitUntil(() => !Apps.Any(A => A.Busy), () => "the receiver stopped");
            WaitUntil(() => BeamPorts.CanBind(IPAddress.Loopback, Port), () => "the receiver's port closed");
            Assert.That(Card.BeamHoldsClose, Is.False);
            //Beam no longer holds the restart, but the window is closing: a second's look starts no new Campertron
            ASecondPasses(Window, Data);
            Assert.That((Refresh.Handoffs.Count, Refresh.Exits), Is.EqualTo((0, 0)), "no restart while the window closes");
            Assert.That(ViewModel.HoldsClose(true), Is.False, "the close is allowed");
            Window.Close();
            Assert.That(Window.IsVisible, Is.False);
            Data.Tick();
            Assert.That((Refresh.Handoffs.Count, Refresh.Exits, Data.LastRestart), Is.EqualTo((0, 0, (RestartAttempt?)null)), "and none after it");
        }

        // PS-05: the restart never starts under the close's question. The person closes the window while the restart waits
        // and is asked about Beam; the receiver then ends without them (here stopped by its own command, as after its ten
        // minutes). Beam no longer holds the restart, but the question is still on the screen: a second's look restarts
        // nothing. Keep Campertron open closes the question, and the next look lets the restart go on as always
        [AvaloniaTest]
        public void WhileTheClosesQuestionIsShown_TheRestartDoesNotStart_ThoughBeamHasEnded_AndGoesOnAfterKeepCampertronOpen()
        {
            var (Window, ViewModel, Card, Refresh) = OpenWithARefresh();
            CampgroundDataViewModel Data = ViewModel.SystemSettings.CampgroundData!;
            Listen(Window, Card);
            RefreshInstalls(Window, Data, Refresh);
            Assert.That(Data.IsRestartWaiting, Is.True);

            Assert.That(ViewModel.HoldsClose(true), Is.True, "a person's close asks about Beam");
            Assert.That(ViewModel.IsConfirmingBeamClose, Is.True);
            Press(Window, Card.StopReceiverCommand);
            WaitUntil(() => !Card.BeamHoldsClose, () => "the receiver ended: " + Card);
            WaitUntil(() => !Apps.Any(A => A.Busy), () => "Beam stopped");

            for (int Look = 0; Look < 3; Look++)
            {
                ASecondPasses(Window, Data);
            }
            Assert.That((ViewModel.IsConfirmingBeamClose, Data.IsRestartWaiting), Is.EqualTo((true, true)), "the question is still the person's, and the restart waits for its answer");
            Assert.That((Refresh.Handoffs.Count, Refresh.Exits), Is.EqualTo((0, 0)), "no restart under the question");
            Assert.That(Data.LastRestart, Is.Null);
            Assert.That(Data.StatusText, Is.EqualTo(CampgroundDataViewModel.RestartWaitingText));

            ViewModel.KeepBeamOpen();
            Settle(Window);
            Assert.That((Refresh.Handoffs.Count, Refresh.Exits), Is.EqualTo((0, 0)), "the answer restarts nothing by itself: the card's next look does");
            ASecondPasses(Window, Data);
            CampgroundDataTests.WaitForRestart(Data);
            Settle(Window);
            Assert.That(Data.IsRestartWaiting, Is.False);
            Assert.That((Refresh.Handoffs.Count, Refresh.Exits), Is.EqualTo((1, 1)), "the handoff is made and Campertron ends");
            Assert.That(Data.LastRestart!.Succeeded, Is.True);
        }

        // PS-05: when the wait ends, the restart's own checks are made again. An edit the person began meanwhile in Settings
        // is not lost to the restart: it does not happen, and the card says so in the words it always had for that
        [AvaloniaTest]
        public void AnEditBegunWhileTheRestartWaits_IsNotLost_TheRestartThenDoesNotHappen_AndTheCardSaysWhy()
        {
            var (Window, ViewModel, Card, Refresh) = OpenWithARefresh();
            CampgroundDataViewModel Data = ViewModel.SystemSettings.CampgroundData!;
            Listen(Window, Card);
            RefreshInstalls(Window, Data, Refresh);
            Assert.That(Data.IsRestartWaiting, Is.True);

            ViewModel.Settings!.General.RefreshInterval.Text = "12";
            Settle(Window);
            Assert.That(ViewModel.Settings.HasUnsavedChanges, Is.True);
            ASecondPasses(Window, Data);
            Assert.That(Data.IsRestartWaiting, Is.True, "Beam is still on: the restart still waits");

            Press(Window, Card.StopReceiverCommand);
            WaitUntil(() => !Card.BeamHoldsClose, () => "the receiver stopped: " + Card);
            ASecondPasses(Window, Data);

            Assert.That((Refresh.Handoffs.Count, Refresh.Exits), Is.EqualTo((0, 0)), "no handoff, no end");
            Assert.That((Data.IsRestartWaiting, Data.IsRestarting, Data.NeedsManualRestart), Is.EqualTo((false, false, true)));
            Assert.That(Data.StatusText, Does.StartWith(CampgroundDataViewModel.UnsavedChangesText));
            Assert.That(Data.CanRequest, Is.True, "the card is free again");
            Assert.That(ViewModel.Settings.General.RefreshInterval.Text, Is.EqualTo("12"), "the edit is still there");
        }

        // PS-05: an unsaved change in Settings or Searches withholds the automatic restart for good, as it always did
        // (AutomaticRestartTests.UnsavedChangesInAnyEditor_PreventTheAutomaticRestart), with Beam on as without it: nothing
        // waits, the receiver goes on listening, and the window says why it did not restart
        [AvaloniaTest]
        public void AnUnsavedSettingsChange_WithholdsTheAutomaticRestart_AndAListeningReceiverStaysOn()
        {
            var (Window, ViewModel, Card, Refresh) = OpenWithARefresh();
            CampgroundDataViewModel Data = ViewModel.SystemSettings.CampgroundData!;
            (int Port, _) = Listen(Window, Card);
            ViewModel.Settings!.General.RefreshInterval.Text = "12";
            Settle(Window);
            Assert.That(ViewModel.Settings.HasUnsavedChanges, Is.True);

            RefreshInstalls(Window, Data, Refresh);
            Settle(Window);

            Assert.That((Refresh.Handoffs.Count, Refresh.Exits), Is.EqualTo((0, 0)), "no handoff, no end");
            Assert.That((Data.IsRestarting, Data.IsRestartWaiting, Data.NeedsManualRestart), Is.EqualTo((false, false, true)));
            Assert.That(Data.StatusText, Does.StartWith(CampgroundDataViewModel.UnsavedChangesText));
            Assert.That(Card.IsBeamListening, Is.True, "the receiver stays on");
            Assert.That(BeamPorts.CanBind(IPAddress.Loopback, Port), Is.False);
            Assert.That(ViewModel.HoldsClose(true), Is.True, "and a person's close still asks about it");
            ViewModel.StopBeamAndClose();
            WaitUntil(() => !Apps.Any(A => A.Busy), () => "the receiver stopped");
        }
    }
}
