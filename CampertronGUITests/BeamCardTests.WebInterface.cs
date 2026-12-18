using System.Globalization;
using System.Net;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Campertron;
using Campertron.ViewModels;
using Campertron.Views;
using CampertronLibrary.function.Forms;
using CampertronWeb;
using static CampertronGUITests.GuiTestHelpers;

namespace CampertronGUITests
{
    // v0.7.0's PR C (D195 M5, M6; D197): the window's close with Beam, the hosted web interface and the monitoring all on asks in this
    // order, one question at a time: Beam's, the web interface's, the monitoring's. Each stop happens before the next question, and Beam
    // and the web interface are kept apart (each its own port).
    public partial class BeamCardTests
    {
        [AvaloniaTest]
        public void TheWindowsClose_WithBeamTheWebInterfaceAndTheMonitoringOn_AsksBeamThenTheWebInterfaceThenTheMonitoring()
        {
            WriteSearch();
            var (Window, ViewModel) = ShowWindow(Transfer: new TransferSeams { NewBeam = NewBeam },
                Web: new DesktopWebHostSeams { OpenBrowser = _ => Task.FromResult(true), Ticker = Timers.Every });
            ShowMonitoringTab(Window);
            Press(ViewModel.MonitoringTab!.StartCommand);
            Waited.Await();
            Waiting(ViewModel);
            ShowSettingsTab(Window, MainWindow.SystemSettingsTabIndex);
            Settle(Window);
            TransferViewModel Card = ViewModel.SystemSettings.Transfer!;
            Card.CopyText = Text => { Copied.Add(Text); return Task.FromResult(true); };
            WebInterfaceViewModel Web = ViewModel.SystemSettings.WebInterface!;
            int WebPort = WebInterfaceTests.StartOn(Window, Web);
            (int BeamPort, _) = Listen(Window, Card);
            Assert.That(BeamPort, Is.Not.EqualTo(WebPort));
            bool Allowed = false;
            ViewModel.CloseAllowed += () => Allowed = true;

            Assert.That(WebInterfaceTests.UserClose(Window), Is.True);
            Settle(Window);
            Assert.That((ViewModel.IsConfirmingBeamClose, ViewModel.IsConfirmingWebClose, ViewModel.IsConfirmingClose), Is.EqualTo((true, false, false)), "Beam's question first");
            ViewModel.StopBeamAndClose();
            Settle(Window);
            Assert.That((ViewModel.IsConfirmingBeamClose, ViewModel.IsConfirmingWebClose, ViewModel.IsConfirmingClose), Is.EqualTo((false, true, false)), "then the web interface's");
            WaitUntil(() => BeamPorts.CanBind(IPAddress.Loopback, BeamPort), () => "Beam's receiver stopped first");
            Assert.That((Web.State, WebInterfaceTests.Closed(WebPort)), Is.EqualTo((WebInterfaceState.Running, false)), "the web interface is untouched by Beam's stop");
            Assert.That(Named<Button>(Window, "KeepWebOpenButton").IsFocused, Is.True);

            Press(Window, ViewModel.StopWebAndCloseCommand);
            WaitUntil(() => ViewModel.IsConfirmingClose, () => "then the monitoring's");
            Settle(Window);
            Assert.That((ViewModel.IsConfirmingBeamClose, ViewModel.IsConfirmingWebClose, Allowed, Window.IsVisible), Is.EqualTo((false, false, false, true)));
            Assert.That((Web.State, WebInterfaceTests.Closed(WebPort)), Is.EqualTo((WebInterfaceState.Stopped, true)), "the web interface stopped before the monitoring's question");
            Assert.That(ViewModel.Monitoring!.Controller.View().Phase, Is.EqualTo(MonitoringControlPhase.Running), "the monitoring is still the user's choice");
            Press(Window, ViewModel.StopAndCloseCommand);
            WaitUntil(() => Allowed, () => "the close goes on once the monitoring stopped");
            Assert.That(LockIsHeld(), Is.False);
        }

        // M6: the window's Beam and the hosted web interface's Beam are two activities of one process, each on its own port, each with its
        // own code; one's stop leaves the other listening
        [AvaloniaTest]
        public void TheWindowsBeamAndTheHostedWebInterfacesBeam_AreTwoActivities_EachOnItsOwnPort()
        {
            Assert.That(new CampertronLibrary.function.WebAccess.WebPasswordFile(Folders.Config).Create(WebInterfaceTests.Password,
                CampertronLibrary.function.WebAccess.WebPasswordHash.MinIterations), Is.True);
            var (Window, ViewModel) = ShowWindow(Transfer: new TransferSeams { NewBeam = NewBeam },
                Web: new DesktopWebHostSeams { OpenBrowser = _ => Task.FromResult(true), Ticker = Timers.Every });
            ShowSettingsTab(Window, MainWindow.SystemSettingsTabIndex);
            Settle(Window);
            TransferViewModel Card = ViewModel.SystemSettings.Transfer!;
            Card.CopyText = Text => { Copied.Add(Text); return Task.FromResult(true); };
            WebInterfaceViewModel Web = ViewModel.SystemSettings.WebInterface!;
            int WebPort = WebInterfaceTests.StartOn(Window, Web);
            (int WindowsPort, string WindowsCode) = Listen(Window, Card);

            using WebInterfaceTests.TestBrowser Owner = WebInterfaceTests.SignedIn(Web);
            TransferAct(Owner, "beamreceive");
            int HostedPort = BeamPorts.Free();
            System.Xml.Linq.XDocument Listening = TransferAct(Owner, "beamstart", ("scope", "this"), ("port", HostedPort.ToString(CultureInfo.InvariantCulture)));
            string HostedCode = WebPeer.Said_(Listening, "beam-code") ?? throw new AssertionException("the hosted web interface's code");
            Assert.That(BeamPorts.Code.IsMatch(HostedCode), Is.True);
            Assert.That(new[] { WindowsPort, HostedPort, WebPort }.Distinct().Count(), Is.EqualTo(3), "each its own port");
            Assert.That((BeamPorts.CanBind(IPAddress.Loopback, WindowsPort), BeamPorts.CanBind(IPAddress.Loopback, HostedPort)), Is.EqualTo((false, false)), "both listen");
            Assert.That(HostedCode, Is.Not.EqualTo(WindowsCode));
            Assert.That((Card.IsBeamListening, InCard<TextBlock>(Window, "ShownCodeText").Text), Is.EqualTo((true, WindowsCode)), "the window's own, untouched");

            //the hosted one stops: the window's listens on
            TransferAct(Owner, "beamstop");
            WaitUntil(() => BeamPorts.CanBind(IPAddress.Loopback, HostedPort), () => "the hosted web interface's receiver stopped");
            Assert.That((Card.IsBeamListening, BeamPorts.CanBind(IPAddress.Loopback, WindowsPort)), Is.EqualTo((true, false)));
            Press(Window, Card.StopReceiverCommand);
            //TD-99: the receiver's end is published once its port closed and every task of it ended (ER-49), and the window's Beam is
            //busy until then: the port alone can be free a moment before that end
            WaitUntil(() => !Apps.Any(A => A.Busy), () => "the window's receiver stopped");
            WaitUntil(() => BeamPorts.CanBind(IPAddress.Loopback, WindowsPort), () => "the window's receiver's port closed");
            Assert.That(Web.State, Is.EqualTo(WebInterfaceState.Running), "Beam's stops leave the web interface running");
        }

        // the transfer page's action of the page shown now (its step's moment), then the page the redirect leads to
        private static System.Xml.Linq.XDocument TransferAct(WebInterfaceTests.TestBrowser Owner, string Handler, params (string Name, string Value)[] Fields)
        {
            System.Xml.Linq.XDocument Shown = Xml(Owner.Get(WebPeer.Address).Body);
            System.Xml.Linq.XElement Form = WebPeer.Form(Shown, Handler) ?? throw new AssertionException("no form " + Handler);
            string State = (string)Form.Descendants("input").Single(I => (string?)I.Attribute("name") == "state").Attribute("value")!;
            var Posted = Owner.Post(WebPeer.Address + "?handler=" + Handler, new[] { ("state", State) }.Concat(Fields).ToArray());
            Assert.That((Posted.Status, Posted.Location), Is.EqualTo((HttpStatusCode.Redirect, WebPeer.Address)), Handler);
            return Xml(Owner.Get(WebPeer.Address).Body);
        }

        private static System.Xml.Linq.XDocument Xml(string Body)
        {
            using var Reader = System.Xml.XmlReader.Create(new StringReader(Body), new System.Xml.XmlReaderSettings { DtdProcessing = System.Xml.DtdProcessing.Ignore, XmlResolver = null });
            return System.Xml.Linq.XDocument.Load(Reader);
        }

        // a transfer's write holds the close before any question; the web interface's question comes after it ends
        [AvaloniaTest]
        public void TheWebInterfacesQuestion_NeverReplacesBeamsOrATransfersHold()
        {
            var (Window, ViewModel) = ShowWindow(Transfer: new TransferSeams { NewBeam = NewBeam },
                Web: new DesktopWebHostSeams { OpenBrowser = _ => Task.FromResult(true), Ticker = Timers.Every });
            ShowSettingsTab(Window, MainWindow.SystemSettingsTabIndex);
            Settle(Window);
            TransferViewModel Card = ViewModel.SystemSettings.Transfer!;
            Card.CopyText = Text => { Copied.Add(Text); return Task.FromResult(true); };
            WebInterfaceViewModel Web = ViewModel.SystemSettings.WebInterface!;
            WebInterfaceTests.StartOn(Window, Web);
            Listen(Window, Card);
            Assert.That(ViewModel.HoldsClose(true), Is.True);
            Assert.That((ViewModel.IsConfirmingBeamClose, ViewModel.IsConfirmingWebClose), Is.EqualTo((true, false)));
            //Beam's question asked again stays the one question
            Assert.That(ViewModel.HoldsClose(true), Is.True);
            Assert.That((ViewModel.IsConfirmingBeamClose, ViewModel.IsConfirmingWebClose), Is.EqualTo((true, false)));
            ViewModel.KeepBeamOpen();
            Settle(Window);
            Assert.That((ViewModel.IsConfirmingBeamClose, ViewModel.IsConfirmingWebClose, Card.IsBeamListening, Web.State), Is.EqualTo((false, false, true, WebInterfaceState.Running)));
            Window.Close();
        }
    }
}
