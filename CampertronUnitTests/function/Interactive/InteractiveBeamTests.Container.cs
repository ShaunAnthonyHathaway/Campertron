using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Interactive;
using CampertronLibrary.function.Interactive.Transfer;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronLibrary.function.Transfer.Beam;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronLibrary.function.Transfer.Flow;
using CampertronUnitTests.function.Beam;
using CampertronUnitTests.function.Beam.Network;
using BF = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording;
using W = CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording;

namespace CampertronUnitTests.function.Interactive
{
    // The interactive console's Receive in Campertron's container (v0.6.1, D188; ER-45, ER-49 to ER-51; business-rules §43): a
    // console whose Beam is told that it runs in the container asks for what the sender types, the address and the host port, says
    // it back, and listens through the flow's container receive; it offers no scope, lists no address of the container and never
    // prints where the container's listener is bound. A container's receiver binds a wildcard, so the tests that do not listen hold
    // the container's port on loopback while they run (ContainerPortShield), and the ones that listen run only in an isolated
    // network namespace, as the Local-network case does (CAMPERTRON_BEAM_LAN_TEST; ER-51), ignored everywhere else.
    public partial class InteractiveBeamTests
    {
        private const string HostAddress = "192.168.1.20";
        private const string InsideAttached = "172.17.0.9";
        private static readonly string[] NeverInAContainer = { "This computer only", "Local network", "this computer only", "0.0.0.0", "[::]", "::0", "eth0", "172.17.0.7" };

        // a console in Campertron's container: the container's networks as given (Readable false: they can't be read), and an
        // address list that stands for the container's own interface, which a container's receive never reads
        private int ContainerAddressReads;
        private void InItsContainer(bool Readable = true, IReadOnlyList<BeamAttachedSubnet>? Attached = null)
        {
            InContainer = true;
            ContainerAddressReads = 0;
            Addresses = () =>
            {
                Interlocked.Increment(ref ContainerAddressReads);
                return new List<BeamReceiveAddress> { new BeamReceiveAddress(IPAddress.Parse("172.17.0.7"), "eth0") };
            };
            Subnets = () => Readable ? Attached ?? new List<BeamAttachedSubnet> { new BeamAttachedSubnet(IPAddress.Parse("172.17.0.0"), 16) } : null;
            InteractiveTransfer.Seams = Seams();
        }

        private static string AddressPrompt => BF.ContainerAddressField + ": ";
        private static string PortPrompt => BF.ContainerPortField + InteractiveWording.EnterKeeps("8791");

        private void AssertNothingNativeOrBound(MenuTerminal Terminal)
        {
            foreach (string Word in NeverInAContainer)
            {
                Assert.That(Terminal.AllText.Contains(Word, StringComparison.Ordinal), Is.False, "a container's receive wrote: " + Word);
            }
            Assert.That(Terminal.MenusOf(BF.ScopeQuestion), Is.Empty, "no scope is offered in a container");
            Assert.That(Terminal.MenusOf(BF.AddressQuestion), Is.Empty, "no address of the container is listed");
            Assert.That(ContainerAddressReads, Is.Zero, "no interface is read for a container's receive");
        }

        // the address is asked first; a name is refused in the rule's words and asked again; Enter keeps 8791; the endpoint is said
        // back before the y, and a start declined listens nowhere
        [Test]
        public void InAContainer_ReceiveAsksForTheAddressAndTheHostPort_SaysThemBack_AndOffersNoScopeOrAddressOfTheContainer()
        {
            InItsContainer();
            using var Shield = new ContainerPortShield();
            var Receiving = new MenuTerminal(Script(IntoReceive, new object[] { L("tower"), L("192.168.1.20:8791"), L(" " + HostAddress + " "), L(""), No, TerminalInput.Escape }, OutToExit));

            Assert.That(InteractiveConsole.Run(Session(Receiving, Receiver)), Is.Zero);
            Assert.That(Receiving.Texts, Does.Contain(BF.ReceiveExplanation).And.Contain(BF.ContainerListens).And.Contain(BF.ContainerSenderConnects).And.Contain(BF.ContainerTrustedNetwork)
                .And.Contain(BF.ContainerAddressHelp).And.Contain(BF.ContainerPortHelp));
            Assert.That(Receiving.Texts.Count(T => T == BF.ContainerAddressInvalid), Is.EqualTo(2), "each address that can't be typed is said, and asked again");
            Assert.That(Receiving.Prompts.Where(P_ => P_ == AddressPrompt).Count(), Is.EqualTo(4), "three answers, then once more after the start was declined");
            Assert.That(Receiving.Prompts, Does.Contain(PortPrompt), "Enter keeps 8791");
            Assert.That(Receiving.Texts, Does.Contain(BF.ContainerEndpoint(HostAddress, 8791)), "the advertised endpoint, said before the y");
            int Said = Receiving.Texts.IndexOf(BF.ContainerEndpoint(HostAddress, 8791));
            Assert.That(Receiving.Prompts.Any(P_ => P_.StartsWith(BF.StartQuestion, StringComparison.Ordinal)), Is.True);
            Assert.That(Receiving.Texts.FindIndex(Said, T => T.StartsWith(BF.StartQuestion, StringComparison.Ordinal)), Is.GreaterThan(Said), "the y comes after it");
            Assert.That(Receiving.Texts, Does.Contain("Info: " + BF.NotStarted));
            Assert.That(Receiving.Texts.Any(T => ShownCode.IsMatch(T)), Is.False, "no code without a receiver");
            Assert.That(Receiving.Texts, Does.Not.Contain(BF.PortHelp), "the native port's help is not a container's");
            AssertNothingNativeOrBound(Receiving);
            Assert.That(Apps.All(A => !A.Busy), Is.True);
            AssertNoCanary(Receiving);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AnAddressAcceptedOnlyWithAWarning_IsSaidWithItsWarning_AndNeedsAYes_NoByDefault(bool Readable)
        {
            InItsContainer(Readable);
            using var Shield = new ContainerPortShield();
            string Typed = Readable ? InsideAttached : HostAddress;
            string Warning = Readable ? BF.ContainerSubnetWarning : BF.ContainerAddressNotChecked;
            // Enter (No by default) asks for the address again; then a y, another host port, and the start declined
            var Receiving = new MenuTerminal(Script(IntoReceive, new object[] { L(Typed), L(""), L(Typed), Yes, L("18791"), No, TerminalInput.Escape }, OutToExit));

            Assert.That(InteractiveConsole.Run(Session(Receiving, Receiver)), Is.Zero);
            Assert.That(Receiving.Texts.Count(T => T == "Warning: " + Warning), Is.EqualTo(2), "the fixed warning, each time the address is typed");
            Assert.That(Receiving.Prompts.Count(P_ => P_.StartsWith(BF.ContainerUseAddressQuestion, StringComparison.Ordinal)), Is.EqualTo(2));
            Assert.That(Receiving.Prompts.First(P_ => P_.StartsWith(BF.ContainerUseAddressQuestion, StringComparison.Ordinal)), Does.Contain("y/N"), "No by default");
            Assert.That(Receiving.Texts.Count(T => T == BF.ContainerEndpoint(Typed, 18791)), Is.EqualTo(1), "only after the y");
            Assert.That(Receiving.AllText.Contains("recommended", StringComparison.OrdinalIgnoreCase), Is.False);
            Assert.That(Receiving.Texts.Any(T => ShownCode.IsMatch(T)), Is.False);
            AssertNothingNativeOrBound(Receiving);
        }

        [Test]
        public void AHostPortOutOfRange_IsSaidInTheRulesWords_AndAskedAgain_UntilOneFromTheRange()
        {
            InItsContainer();
            using var Shield = new ContainerPortShield();
            var Receiving = new MenuTerminal(Script(IntoReceive, new object[] { L(HostAddress), L("1023"), L("65536"), L("eight"), L("65535"), No, L(HostAddress), L("1024"), No, TerminalInput.Escape }, OutToExit));

            Assert.That(InteractiveConsole.Run(Session(Receiving, Receiver)), Is.Zero);
            Assert.That(Receiving.Texts.Count(T => T == BF.ContainerPortInvalid), Is.EqualTo(3));
            Assert.That(Receiving.Texts, Does.Contain(BF.ContainerEndpoint(HostAddress, 65535)).And.Contain(BF.ContainerEndpoint(HostAddress, 1024)));
            Assert.That(Receiving.Texts.Any(T => ShownCode.IsMatch(T)), Is.False);
            AssertNothingNativeOrBound(Receiving);
        }

        // the start is the flow's container receive: it asks the system for the container's own port, held here, whatever host
        // port was typed, so it is refused in the flow's words; the host port typed is never bound
        [Test]
        public async Task AConfirmedStart_BindsTheContainersOwnPort_NeverTheHostPortTyped_AndARefusalIsSaid()
        {
            InItsContainer();
            using var Shield = new ContainerPortShield();
            Assume.That(Shield.Holds, Is.True, "the container's port is held by this test");
            int HostPort = Free();
            var Receiving = new MenuTerminal(Script(IntoReceive, new object[] { L(HostAddress), L(HostPort), Yes, TerminalInput.Escape }, OutToExit));

            Task<int> Run = Console_(Receiving, Receiver);
            try
            {
                Assert.That(await Run.WaitAsync(TimeSpan.FromSeconds(20)), Is.Zero);
            }
            catch (TimeoutException)
            {
                Assert.Fail("the console did not end: " + string.Join(" | ", Receiving.Written.TakeLast(14).Select(W_ => W_.Kind + ":" + W_.Text)));
            }
            Assert.That(Receiving.Texts, Does.Contain("Error: " + BF.ContainerRefusal(BeamProblem.PortInUse)), "the container's port, held here, was the one it asked for");
            Assert.That(BeamNet.CanBind(new IPEndPoint(IPAddress.Loopback, HostPort)) && BeamNet.CanBind(new IPEndPoint(IPAddress.IPv6Loopback, HostPort)), Is.True, "the host port typed was never bound");
            Assert.That(Receiving.Texts.Any(T => ShownCode.IsMatch(T)), Is.False, "no code without a receiver");
            Assert.That(Receiving.Prompts.Count(P_ => P_ == AddressPrompt), Is.EqualTo(2), "the fields again after the refusal");
            AssertNothingNativeOrBound(Receiving);
            Assert.That(Apps.All(A => !A.Busy), Is.True);
        }

        // a native console's Beam is not a container's: the scope and the port as before, nothing of a container's receive
        [Test]
        public void OnANativeHost_TheConsolesReceive_IsUnchanged_AndSaysNothingOfAContainer()
        {
            int Port = Free();
            var Receiving = new MenuTerminal(Script(IntoReceive, new object[] { P(BF.ThisComputerOnly), L(Port), No, P(W.BackToExportAndImport) }, OutToExit));

            Assert.That(InteractiveConsole.Run(Session(Receiving, Receiver)), Is.Zero);
            Assert.That(Receiving.MenusOf(BF.ScopeQuestion).First(), Is.EqualTo(new[] { BF.ThisComputerOnly, BF.LocalNetwork, W.BackToExportAndImport }));
            Assert.That(Receiving.Texts, Does.Contain(BF.PortHelp).And.Contain("Info: " + BF.NotStarted));
            foreach (string Word in new[] { BF.ContainerListens, BF.ContainerSenderConnects, BF.ContainerTrustedNetwork, BF.ContainerAddressHelp, BF.ContainerPortHelp })
            {
                Assert.That(Receiving.Texts, Does.Not.Contain(Word));
            }
            Assert.That(Receiving.AllText.Contains("container", StringComparison.OrdinalIgnoreCase) || Receiving.AllText.Contains("host port", StringComparison.Ordinal), Is.False);
            Assert.That(Receiving.Prompts.Any(P_ => P_.StartsWith(BF.ContainerAddressField, StringComparison.Ordinal)), Is.False);
            Assert.That(Apps.Single().InContainer, Is.False);
        }

        // the console's own Beam is told what Load.InContainer says, by its session alone (the seam gives none by itself): nothing
        // in the console's Beam adapter reads the environment or asks Load
        [Test]
        public void TheConsolesBeam_IsToldWhatLoadInContainerSays_AndNothingElseDecidesIt()
        {
            Assert.That(new InteractiveTransferSeams().NewBeam, Is.Null, "the seam is a test's; the console's own Beam is its session's");
            var Own = Session(new MenuTerminal(), Path.Join(Root, "own"));
            try
            {
                Assert.That(Own.BeamFor(new InteractiveTransferSeams()).InContainer, Is.EqualTo(CampertronLibrary.function.RecDotOrg.data.Load.InContainer()));
            }
            finally
            {
                Own.EndBeam();
            }
            string Repository = TestContext.CurrentContext.TestDirectory;
            while (!File.Exists(Path.Join(Repository, "Campertron.sln")))
            {
                Repository = Path.GetDirectoryName(Repository)!;
            }
            string Folder = Path.Join(Repository, "CampertronLibrary", "function", "Interactive", "Transfer");
            string Console__ = File.ReadAllText(Path.Join(Path.GetDirectoryName(Folder)!, "InteractiveConsole.cs"));
            Assert.That(Console__, Does.Contain("Beam ??= Seams.NewBeam?.Invoke() ?? new CampertronLibrary.function.Transfer.Beam.Flow.BeamApplication(InContainer: Load.InContainer());"));
            Assert.That(Regex.Matches(Console__, @"new [\w.]*BeamApplication\(").Count, Is.EqualTo(1), "one place makes the console's Beam");
            foreach (string Source in Directory.GetFiles(Folder, "*.cs"))
            {
                string Text = File.ReadAllText(Source);
                Assert.That(Text, Does.Not.Contain("DOTNET_RUNNING_IN_CONTAINER").And.Not.Contain("GetEnvironmentVariable").And.Not.Contain("/.dockerenv").And.Not.Contain("cgroup"), Path.GetFileName(Source));
                Assert.That(Regex.IsMatch(Text, @"Load\.InContainer\(|new BeamApplication\("), Is.False, Path.GetFileName(Source) + ": the one place is the session's");
            }
        }

        // ---- a real container receiver, in an isolated network namespace only ----

        private static IPAddress NamespaceAddressOrIgnore()
        {
            string? Named = Environment.GetEnvironmentVariable("CAMPERTRON_BEAM_LAN_TEST");
            if (string.IsNullOrEmpty(Named) || !OperatingSystem.IsLinux())
            {
                Assert.Ignore("runs only in an isolated network namespace (CAMPERTRON_BEAM_LAN_TEST): a container's receiver binds a wildcard");
            }
            IPAddress Lan = IPAddress.Parse(Named!);
            System.Net.NetworkInformation.NetworkInterface[] Interfaces = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces();
            System.Net.NetworkInformation.NetworkInterface[] Others = Interfaces.Where(I => I.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Loopback).ToArray();
            Assert.That(Others, Has.Length.EqualTo(1), "refused: the namespace has interfaces other than loopback and the test's");
            Assert.That(Others[0].GetIPProperties().UnicastAddresses.Select(U => U.Address), Does.Contain(Lan), "refused: the test's interface does not hold the address");
            Assert.That(Interfaces.SelectMany(I => I.GetIPProperties().GatewayAddresses), Is.Empty, "refused: the namespace has a gateway");
            return Lan;
        }

        // a probe's own wildcard bind, in the isolated namespace only (its callers passed NamespaceAddressOrIgnore)
        private static bool WildcardFree(IPAddress Address, int Port)
        {
            using var Probe = new Socket(Address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
            if (Address.AddressFamily == AddressFamily.InterNetworkV6)
            {
                Probe.DualMode = false;
            }
            try
            {
                Probe.Bind(new IPEndPoint(Address, Port));
                return true;
            }
            catch (SocketException)
            {
                return false;
            }
        }

        private static bool ContainerPortFree() => WildcardFree(IPAddress.Any, 8791) && WildcardFree(IPAddress.IPv6Any, 8791);

        [Test]
        [Platform(Include = "Linux")]
        public async Task InAContainer_InAnIsolatedNamespace_TheConsoleShowsOnlyTheAdvertisedEndpoint_ListensOnTheContainersPort_AndReceivesOnce()
        {
            IPAddress Lan = NamespaceAddressOrIgnore();
            InItsContainer(Attached: new List<BeamAttachedSubnet> { new BeamAttachedSubnet(Lan, 24) });
            Dictionary<string, string> Before = Snapshot(Receiver);
            using var Tx = new BeamApplication();
            MenuTerminal Receiving = null!;
            Task<BeamSendOutcome>? Sent = null;
            Receiving = new MenuTerminal(Script(IntoReceive, new object[]
            {
                L(HostAddress), L("23456"), Yes,
                Do(() =>
                {
                    Assert.That(ContainerPortFree(), Is.False, "it listens on the container's port");
                    Assert.That(WildcardFree(IPAddress.Any, 23456), Is.True, "and never on the host port typed");
                    Assert.That(Snapshot(Receiver), Is.EqualTo(Before), "nothing is saved for a receive");
                    // the sender reaches the container's port through the namespace's own interface, as a published port leads it
                    Sent = BeamSendFlow.Start(Tx, Sender, new TransferExportChoices(TransferExport.Offer(Sender)).Selection(), Lan.ToString(), 8791, CodeOf(Receiving)).Flow!.Completion;
                }),
                P(W.ShowPreview), P(W.ApplyChoice), Yes
            }, OutToExit));

            Assert.That(await Console_(Receiving, Receiver).WaitAsync(BeamTesting.Guard), Is.Zero);
            Assert.That((await Sent!.WaitAsync(BeamTesting.Guard)).Delivered, Is.True);
            Assert.That(Receiving.Texts, Does.Contain(BF.ReceiverOn).And.Contain("Address: " + HostAddress).And.Contain(BF.Port(23456)).And.Contain(BF.CodeLabel + ":"));
            Assert.That(Receiving.Texts, Does.Contain(BF.ContainerEndpoint(HostAddress, 23456)));
            Assert.That(Receiving.Texts.Count(T => ShownCode.IsMatch(T)), Is.EqualTo(1), "the code once, on a line of its own");
            Assert.That(Receiving.Texts, Does.Not.Contain(BF.Port(8791)).And.Not.Contain(BF.LocalNetworkNote), "never the bound port");
            Assert.That(Receiving.AllText.Contains(Lan.ToString(), StringComparison.Ordinal) || Receiving.AllText.Contains("127.0.0.1", StringComparison.Ordinal), Is.False, "nor an address of the container");
            Assert.That(Receiving.Texts, Does.Contain(BF.CameByBeam).And.Contain("Info: " + TransferImportWording.Applied), "previewed, then applied after the y");
            Assert.That(ContainerPortFree(), Is.True, "one transfer: the port closed");
            AssertNothingNativeOrBound(Receiving);
            AssertNoCanary(Receiving);
        }

        [TestCase("Esc")]
        [TestCase("Signal")]
        [TestCase("TenMinutes")]
        [Platform(Include = "Linux")]
        public async Task InAContainer_InAnIsolatedNamespace_EscASignalOrTenMinutes_EndTheReceiver_AndNoListenerIsLeft(string How)
        {
            NamespaceAddressOrIgnore();
            Clock = new ManualTime();
            ManualTime Time = Clock;
            InItsContainer();
            Dictionary<string, string> Before = Snapshot(Receiver);
            object End = How switch
            {
                "Esc" => new Press(TerminalInputKind.Escape),
                "Signal" => Do(() => AskToStop!()),
                _ => new Press(TerminalInputKind.Unavailable, () =>
                {
                    Time.Advance(TimeSpan.FromMinutes(10) + TimeSpan.FromSeconds(1));
                    return true;
                })
            };
            var Receiving = new MenuTerminal(Script(IntoReceive, new object[] { L(HostAddress), L(""), Yes, Do(() => Assert.That(ContainerPortFree(), Is.False, "it listens")), End },
                How == "Signal" ? Array.Empty<object>() : OutToExit));

            Assert.That(await Console_(Receiving, Receiver).WaitAsync(BeamTesting.Guard), Is.Zero);
            Assert.That(Receiving.Texts, Does.Contain("Address: " + HostAddress).And.Contain(BF.Port(8791)).And.Contain(BF.TimeLeft(TimeSpan.FromMinutes(10))));
            Assert.That(Receiving.Texts, Does.Contain(How switch
            {
                "Esc" => "Info: Stopped. Nothing was changed.",
                "Signal" => W.ReceiverAskedToStop,
                _ => "Info: The receiver stopped by itself after 10 minutes without a sender. Start it again for a new pairing code. Nothing was changed."
            }));
            Assert.That(ContainerPortFree(), Is.True, "no listener is left");
            Assert.That(Apps.All(A => !A.Busy), Is.True);
            Assert.That(Snapshot(Receiver), Is.EqualTo(Before));
            AssertNothingNativeOrBound(Receiving);
        }
    }
}
