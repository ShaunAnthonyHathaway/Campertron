using System.Net;
using System.Net.Sockets;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using Campertron;
using Campertron.ViewModels;
using Campertron.Views;
using CampertronLibrary.function.Transfer.Beam.Flow;
using static CampertronGUITests.GuiTestHelpers;
using BF = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording;

namespace CampertronGUITests
{
    // The desktop GUI and Beam's container receive (v0.6.1, D188 (10); ER-50; business-rules-gui §46): the desktop GUI is a native
    // application and gets a guard only, no field. Its own Beam is told that it is not in a container, whatever the environment
    // says, so its card receives as before; and were its Beam a container's all the same, the flow refuses the card's receiver in
    // fixed words before anything is bound. The card's layout and controls are as they were: nothing of a container's receive.
    public partial class BeamCardTests
    {
        private static readonly string[] ContainerVariables = { "DOTNET_RUNNING_IN_CONTAINER", "DOTNET_RUNNING_IN_CONTAINERS" };

        [AvaloniaTest]
        public void TheDesktopsOwnBeam_IsNative_WhateverTheEnvironmentSays_AndItsCardReceivesAsBefore()
        {
            string?[] Before = ContainerVariables.Select(Environment.GetEnvironmentVariable).ToArray();
            try
            {
                // the environment of Campertron's container, for this test only: Load.InContainer says true
                foreach (string Variable in ContainerVariables)
                {
                    Environment.SetEnvironmentVariable(Variable, "true");
                }
                Assert.That(CampertronLibrary.function.RecDotOrg.data.Load.InContainer(), Is.True, "the test's environment says container");
                // the card's own Beam: no seam gives one
                var (Window, ViewModel) = ShowWindow(Transfer: new TransferSeams());
                ShowSettingsTab(Window, MainWindow.SystemSettingsTabIndex);
                Settle(Window);
                TransferViewModel Card = ViewModel.SystemSettings.Transfer!;
                Press(Window, Card.ReceiveBeamCommand);
                Assert.That(Card.IsBeamReceiveSetup, Is.True);
                // the receiver's choices are the input controls they were, in their order: no field was added for a container's receive
                Assert.That(InCard<StackPanel>(Window, "BeamReceiveSetupPanel").GetLogicalDescendants().OfType<Control>().Where(C => C is RadioButton or ComboBox or TextBox or CheckBox or Button).Select(C => C.Name),
                    Is.EqualTo(new[] { "ThisComputerOnlyRadio", "LocalNetworkRadio", "LocalAddressBox", "ReceivePortBox" }));
                Assert.That(InCard<RadioButton>(Window, "ThisComputerOnlyRadio").IsEffectivelyVisible && InCard<RadioButton>(Window, "LocalNetworkRadio").IsEffectivelyVisible, Is.True, "the native scopes, as before");
                int Port = BeamPorts.Free();
                Card.ReceivePort = Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
                Press(Window, Card.StartReceiverCommand);
                Assert.That(Card.IsBeamListening, Is.True, "a native receiver: " + Card.ReceivePortError);
                Assert.That((Card.ListenWhere, Card.ListenPort), Is.EqualTo(("Address (this computer only): 127.0.0.1 or ::1", Port.ToString(System.Globalization.CultureInfo.InvariantCulture))), "this computer only, on the port chosen");
                Assert.That(BeamPorts.CanBind(IPAddress.Loopback, Port), Is.False, "it listens on loopback, on that port");
                Press(Window, Card.StopReceiverCommand);
                WaitUntil(() => Card.IsBeamReceiveResult, () => Card.ToString());
                Assert.That(BeamPorts.CanBind(IPAddress.Loopback, Port), Is.True);
                Press(Window, Card.DoneCommand);
                Window.Close();
            }
            finally
            {
                for (int At = 0; At < ContainerVariables.Length; At++)
                {
                    Environment.SetEnvironmentVariable(ContainerVariables[At], Before[At]);
                }
            }
        }

        [AvaloniaTest]
        public void WereTheCardsBeamAContainers_ItsReceiverIsRefusedInFixedWords_BeforeAnythingIsBound()
        {
            // the container's port held on loopback while the test runs: nothing could bind a wildcard on it, whatever went wrong
            var Shield = new List<Socket>();
            foreach (IPAddress Address in new[] { IPAddress.Loopback, IPAddress.IPv6Loopback })
            {
                var Holder = new Socket(Address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                try
                {
                    if (Address.AddressFamily == AddressFamily.InterNetworkV6)
                    {
                        Holder.DualMode = false;
                    }
                    Holder.Bind(new IPEndPoint(Address, BeamContainerRules.ListenPort));
                    Holder.Listen(1);
                    Shield.Add(Holder);
                }
                catch (SocketException)
                {
                    Holder.Dispose();
                }
            }
            try
            {
                int Read = 0;
                BeamApplication Container()
                {
                    var App = new BeamApplication(Clock_, Addresses, InContainer: true, Subnets: () =>
                    {
                        Read++;
                        return new List<BeamAttachedSubnet> { new BeamAttachedSubnet(IPAddress.Parse("172.17.0.0"), 16) };
                    });
                    lock (Apps)
                    {
                        Apps.Add(App);
                    }
                    return App;
                }
                var (Window, ViewModel) = ShowWindow(Transfer: new TransferSeams { NewBeam = Container });
                ShowSettingsTab(Window, MainWindow.SystemSettingsTabIndex);
                Settle(Window);
                TransferViewModel Card = ViewModel.SystemSettings.Transfer!;
                Press(Window, Card.ReceiveBeamCommand);
                int Port = BeamPorts.Free();
                Card.ReceivePort = Port.ToString(System.Globalization.CultureInfo.InvariantCulture);
                Press(Window, Card.StartReceiverCommand);
                Settle(Window);
                Assert.That(Card.ReceivePortError, Is.EqualTo(BF.ContainerScopeOnly), "the flow's fixed refusal, said where the card says every refusal");
                Assert.That(Card.IsBeamListening, Is.False);
                Assert.That(Card.IsBeamReceiveSetup, Is.True);
                Assert.That(BeamPorts.CanBind(IPAddress.Loopback, Port) && BeamPorts.CanBind(IPAddress.IPv6Loopback, Port), Is.True, "nothing was bound");
                Assert.That(Apps.Single().Busy, Is.False);
                Assert.That(Read, Is.Zero, "nothing of a container's networks is read by the card");
                Assert.That(Copied, Is.Empty);
                Press(Window, Card.CancelCommand);
            }
            finally
            {
                foreach (Socket Holder in Shield)
                {
                    Holder.Dispose();
                }
            }
        }

        // no field, no word and no call of a container's receive in the desktop GUI: its sources say so
        [Test]
        public void TheDesktopGui_HasNoFieldWordOrCallOfAContainersReceive_AndMakesItsBeamNative()
        {
            string Repository = TestContext.CurrentContext.TestDirectory;
            while (!File.Exists(Path.Join(Repository, "Campertron.sln")))
            {
                Repository = Path.GetDirectoryName(Repository)!;
            }
            string Gui = Path.Join(Repository, "CampertronGUI");
            string Beam = File.ReadAllText(Path.Join(Gui, "ViewModels", "TransferViewModel.Beam.cs"));
            Assert.That(Beam, Does.Contain("new BeamApplication(InContainer: false)"), "the card's own Beam is native, in so many words");
            string[] Sources = Directory.GetFiles(Gui, "*.cs", SearchOption.AllDirectories).Concat(Directory.GetFiles(Gui, "*.axaml", SearchOption.AllDirectories))
                .Where(P => !P.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar) && !P.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)).ToArray();
            Assert.That(Sources, Has.Length.GreaterThan(40));
            foreach (string Source in Sources)
            {
                string Text = File.ReadAllText(Source);
                string Name = Path.GetFileName(Source);
                foreach (string Never in new[] { "StartInContainer", "BeamContainerRules", "BeamHostCandidate", "BeamAdvertisedHost", "ContainerAddressField", "ContainerPortField", "ContainerListens",
                    "ContainerSenderConnects", "ContainerUseAddress", "AdvertisedHost", "InContainer: true", "DOTNET_RUNNING_IN_CONTAINER" })
                {
                    Assert.That(Text, Does.Not.Contain(Never), Name + ": " + Never);
                }
                if (Name.StartsWith("TransferView", StringComparison.Ordinal) || Name == "DesktopTransferWording.cs")
                {
                    Assert.That(Text, Does.Not.Contain("Load.InContainer").And.Not.Contain("host port").And.Not.Contain("HostPort"), Name);
                }
            }
            string View = File.ReadAllText(Path.Join(Gui, "Views", "TransferView.axaml"));
            Assert.That(View, Does.Contain("ThisComputerOnlyRadio").And.Contain("LocalNetworkRadio").And.Contain("ReceivePortBox"), "the receiver's own controls, as before");
            Assert.That(View.Contains("ontainer", StringComparison.Ordinal) && System.Text.RegularExpressions.Regex.IsMatch(View, "Name=\"[A-Za-z]*(Container|Advertised|HostPort)"), Is.False, "no control of a container's receive");
        }
    }
}
