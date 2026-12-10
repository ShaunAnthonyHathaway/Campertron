using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Beam;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronLibrary.function.Transfer.Beam.Network;
using CampertronLibrary.function.Transfer.Flow;
using static CampertronUnitTests.function.Beam.BeamTesting;

namespace CampertronUnitTests.function.Beam.Network
{
    // A container's receiver on real sockets (v0.6.1, D188; ER-49, ER-51): the wildcard binds on the fixed container port 8791,
    // the second deliberate exception to the network tests' loopback rule. A wildcard reaches every interface a system has, so
    // these tests run only in an isolated network namespace whose only interfaces are loopback and the one that holds the address
    // named by CAMPERTRON_BEAM_LAN_TEST, with no gateway (the maintainer's harness, maintainer-procedures.md §Beam's network
    // tests in a namespace). Everywhere else each is ignored (CI's containment too, whose namespace names no such address), and
    // where the namespace is not isolated each fails before it binds anything. The namespace's dummy interface stands for the
    // container's own network: its subnets are the attached ones. Linux only (unshare's namespaces).
    [Platform(Include = "Linux")]
    [NonParallelizable]
    public class BeamContainerNamespaceTests
    {
        private const int Port = BeamNetwork.ContainerPort;
        private IPAddress Lan = IPAddress.None;
        private IPAddress? Lan6;
        private string Root = "";

        [SetUp]
        public void OnlyInAnIsolatedNamespace()
        {
            string? Named = Environment.GetEnvironmentVariable("CAMPERTRON_BEAM_LAN_TEST");
            if (string.IsNullOrEmpty(Named))
            {
                Assert.Ignore("runs only in an isolated network namespace (CAMPERTRON_BEAM_LAN_TEST)");
            }
            Lan = IPAddress.Parse(Named!);
            // the isolation, checked before any socket: loopback and the one interface with the address, no gateway anywhere
            NetworkInterface[] Interfaces = NetworkInterface.GetAllNetworkInterfaces();
            NetworkInterface[] Others = Interfaces.Where(I => I.NetworkInterfaceType != NetworkInterfaceType.Loopback).ToArray();
            Assert.That(Others, Has.Length.EqualTo(1), "refused: the namespace has interfaces other than loopback and the test's");
            IPAddress[] Held = Others[0].GetIPProperties().UnicastAddresses.Select(U => U.Address).ToArray();
            Assert.That(Held, Does.Contain(Lan), "refused: the test's interface does not hold the address");
            Assert.That(Interfaces.SelectMany(I => I.GetIPProperties().GatewayAddresses), Is.Empty, "refused: the namespace has a gateway");
            string? Named6 = Environment.GetEnvironmentVariable("CAMPERTRON_BEAM_LAN_TEST6");
            Lan6 = string.IsNullOrEmpty(Named6) ? null : IPAddress.Parse(Named6);
            if (Lan6 != null)
            {
                Assert.That(Held, Does.Contain(Lan6), "refused: the test's interface does not hold the IPv6 address");
            }
            Root = Path.Join(Path.GetTempPath(), "CampertronBeamContainer-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Root);
            File.WriteAllText(Path.Join(Root, "General.yaml"), "outputTo: Console\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n");
            AssertNothingListens("before the test");
        }

        [TearDown]
        public void NothingIsLeft()
        {
            if (Root.Length > 0 && Directory.Exists(Root))
            {
                Directory.Delete(Root, true);
                // no listener of a test outlives it: both wildcards can be bound again
                AssertNothingListens("after the test");
            }
        }

        // ---- the namespace's own helpers: these addresses are the namespace's, never this computer's network ----

        private static bool CanBindNow(IPAddress Address)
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

        private static void AssertNothingListens(string When)
        {
            Assert.That(CanBindNow(IPAddress.Any), Is.True, "the IPv4 wildcard on the container's port is free " + When);
            Assert.That(CanBindNow(IPAddress.IPv6Any), Is.True, "the IPv6 wildcard on the container's port is free " + When);
        }

        private static async Task<bool> Answers(IPAddress Address, int At = Port)
        {
            using var Client = new Socket(Address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
            try
            {
                await Client.ConnectAsync(new IPEndPoint(Address, At)).WaitAsync(Guard);
                return true;
            }
            catch (SocketException ex) when (ex.SocketErrorCode == SocketError.ConnectionRefused)
            {
                return false;
            }
        }

        private static string Code(BeamReceiveFlow Flow)
        {
            char[]? Shown = Flow.CopyCode();
            Assert.That(Shown, Is.Not.Null, "the code is live");
            return new string(Shown!);
        }

        private static BeamApplication InContainer(TimeProvider? Time = null) => new BeamApplication(Time, InContainer: true);

        // ---- the bind ----

        [Test]
        public async Task AContainersReceiver_BindsBothWildcardsOn8791_AsTwoSockets_AndShowsOnlyTheAdvertisedEndpoint()
        {
            using BeamApplication App = InContainer();
            int Changes = 0;
            (BeamReceiveFlow? Flow, string? Refusal) = BeamReceiveFlow.StartInContainer(App, "192.168.1.20", 18791, () => Interlocked.Increment(ref Changes));
            Assert.That(Refusal, Is.Null);
            using (Flow)
            {
                // where it is bound: the listener's own status, which no view carries
                BeamListenerStatus S = App.Own.CurrentReceiver!.Status();
                Assert.That((S.State, S.Scope, S.Port, S.Listens), Is.EqualTo((BeamListenerState.Listening, BeamScope.Container, 8791, true)));
                Assert.That(S.Endpoints, Is.EqualTo(new[] { new IPEndPoint(IPAddress.Any, 8791), new IPEndPoint(IPAddress.IPv6Any, 8791) }),
                    "two sockets: an IPv6 wildcard that also took IPv4 could not have been bound beside the IPv4 one");
                // what a person is shown, copies and types at the sender: the advertised endpoint only
                BeamReceiveView View = Flow!.View();
                Assert.That((View.State, View.Container, View.LocalNetwork, View.AdvertisedHost, View.CodeLive), Is.EqualTo((BeamReceiveState.Listening, true, false, BeamAdvertisedHostState.Accepted, true)));
                Assert.That(View.Addresses, Is.EqualTo(new[] { "192.168.1.20" }));
                Assert.That(View.Port, Is.EqualTo(18791));
                foreach (string Never in new[] { "0.0.0.0", "::", Lan.ToString(), "127.0.0.1", "::1" })
                {
                    Assert.That(View.Addresses, Does.Not.Contain(Never));
                }
                Assert.That(View.TimeLeft, Is.GreaterThan(TimeSpan.FromMinutes(9)).And.LessThanOrEqualTo(BeamProtocol.ReceiverLifetime));
                // reached on every address of the namespace, on the fixed port; the advertised port chose nothing of the bind
                Assert.That(await Answers(IPAddress.Loopback), Is.True, "127.0.0.1");
                Assert.That(await Answers(Lan), Is.True, Lan.ToString());
                Assert.That(await Answers(IPAddress.IPv6Loopback), Is.True, "::1");
                if (Lan6 != null)
                {
                    Assert.That(await Answers(Lan6), Is.True, Lan6.ToString());
                }
                Assert.That(await Answers(IPAddress.Loopback, 18791), Is.False, "nothing listens on the advertised port");
                Assert.That(await Answers(Lan, 18791), Is.False);
                // one receiver at a time, as for every scope
                Assert.That(BeamReceiveFlow.StartInContainer(App, "192.168.1.20", 18791).Refusal, Is.EqualTo(BeamWording.ReceiverWords(BeamOutcome.Failed, BeamProblem.ActivityRunning)));
                // the person's Stop: the end is published after every socket closed
                Flow.Stop();
                await Flow.Completion.WaitAsync(Guard);
                Assert.That(Flow.View().State, Is.EqualTo(BeamReceiveState.Stopped));
                Assert.That(Flow.View().Addresses, Is.EqualTo(new[] { "192.168.1.20" }), "an ended view still names no bound address");
                AssertNothingListens("after Stop");
                Assert.That(Flow.CopyCode(), Is.Null, "no code after the end");
                Assert.That(Flow.TakePackage(), Is.Null);
            }
            Assert.That(App.Busy, Is.False);
            Assert.That(Changes, Is.GreaterThan(0));
        }

        [Test]
        public void TheNamespacesInterface_IsReadAsAnAttachedSubnet_SoItsAddressesAreNeverOffered_AndWarnWhenTyped()
        {
            IReadOnlyList<BeamSubnet>? Attached = BeamContainerAddresses.AttachedSubnets();
            Assert.That(Attached, Is.Not.Null);
            byte[] Next = Lan.GetAddressBytes();
            Next[3] = (byte)(Next[3] == 200 ? 201 : 200);
            var Neighbour = new IPAddress(Next);
            Assert.That(BeamContainerAddresses.InAny(Attached!, Lan), Is.True);
            Assert.That(BeamContainerAddresses.InAny(Attached!, Neighbour), Is.True, "the interface's prefix was read, not only its address");
            Assert.That(BeamContainerAddresses.InAny(Attached!, IPAddress.Parse("192.168.1.20")), Is.False);
            Assert.That(BeamContainerAddresses.InAny(Attached!, IPAddress.Loopback), Is.False, "loopback's own subnet is not an attached one");
            if (Lan6 != null)
            {
                byte[] Next6 = Lan6.GetAddressBytes();
                Next6[15] ^= 0x40;
                Assert.That(BeamContainerAddresses.InAny(Attached!, new IPAddress(Next6)), Is.True);
                Assert.That(BeamContainerAddresses.InAny(Attached!, IPAddress.Parse("fd12:3456::10")), Is.False);
            }
            using BeamApplication App = InContainer();
            Assert.That(BeamContainerRules.Candidate(App, Lan.ToString()).State, Is.EqualTo(BeamHostCandidateState.Rejected));
            Assert.That(BeamContainerRules.Candidate(App, Neighbour.ToString()).State, Is.EqualTo(BeamHostCandidateState.Rejected));
            BeamHostCandidate Offered = BeamContainerRules.Candidate(App, "192.168.1.20");
            Assert.That((Offered.State, Offered.Host), Is.EqualTo((BeamHostCandidateState.Accepted, "192.168.1.20")));
            BeamAdvertisedHost Typed = BeamContainerRules.CheckHost(App, Neighbour.ToString());
            Assert.That((Typed.State, Typed.Usable, Typed.Words), Is.EqualTo((BeamAdvertisedHostState.InContainerSubnet, true, BeamFlowWording.ContainerSubnetWarning)));
            Assert.That(BeamContainerRules.CheckHost(App, "192.168.1.20").State, Is.EqualTo(BeamAdvertisedHostState.Accepted));
        }

        // ---- a transfer: the sender types the advertised endpoint ----

        [Test]
        public async Task ASender_TypesTheAdvertisedAddressAndPort_ThePackageArrivesOnce_NothingIsApplied_AndThePortCloses()
        {
            using BeamApplication Rx = InContainer();
            using var Tx = new BeamApplication();
            // the namespace has no port mapping, so the host port that reaches the container's port is that port itself, and the
            // address that reaches it is the namespace's own: a manually typed container-subnet address, accepted with its warning
            (BeamReceiveFlow? R, string? Refusal) = BeamReceiveFlow.StartInContainer(Rx, Lan.ToString(), BeamContainerRules.DefaultHostPort);
            Assert.That(Refusal, Is.Null);
            using (R)
            {
                BeamReceiveView Shown = R!.View();
                Assert.That(Shown.AdvertisedHost, Is.EqualTo(BeamAdvertisedHostState.InContainerSubnet), "typed by a person, kept with its warning");
                Assert.That(BeamFlowWording.AdvertisedHostWarning(Shown.AdvertisedHost), Is.EqualTo(BeamFlowWording.ContainerSubnetWarning));
                Assert.That(Shown.Addresses, Is.EqualTo(new[] { Lan.ToString() }));
                Assert.That(Shown.Port, Is.EqualTo(8791));
                // the sender is given the view's address and port and nothing of the listener
                string TypedAddress = Shown.Addresses.Single();
                Assert.That(IPAddress.Parse(TypedAddress), Is.Not.EqualTo(IPAddress.Any).And.Not.EqualTo(IPAddress.IPv6Any));
                TransferExportSelection Selection = new TransferExportChoices(TransferExport.Offer(Root)).Selection();
                (BeamSendFlow? S, string? NotSent) = BeamSendFlow.Start(Tx, Root, Selection, TypedAddress, Shown.Port, Code(R));
                Assert.That(NotSent, Is.Null);
                using (S)
                {
                    BeamSendOutcome Sent = await S!.Completion.WaitAsync(Guard);
                    Assert.That(Sent.Delivered, Is.True, Sent.ToString());
                    await R.Completion.WaitAsync(Guard);
                }
                BeamReceiveView End = R.View();
                Assert.That((End.State, End.CodeLive, End.Container), Is.EqualTo((BeamReceiveState.Arrived, false, true)));
                Assert.That(End.Addresses, Is.EqualTo(new[] { Lan.ToString() }));
                // one transfer: the port closed behind it, the code is gone, a second sender reaches nothing
                AssertNothingListens("after the delivery");
                Assert.That(await Answers(Lan), Is.False);
                Assert.That(R.CopyCode(), Is.Null);
                // what arrived is in memory for the receiver's own preview and confirmation: taken once, nothing written
                string[] Before = Directory.GetFileSystemEntries(Root, "*", SearchOption.AllDirectories);
                BeamReceivedPackage? Received = R.TakePackage();
                Assert.That(Received, Is.Not.Null);
                Assert.That(R.TakePackage(), Is.Null, "once");
                Assert.That(Directory.GetFileSystemEntries(Root, "*", SearchOption.AllDirectories), Is.EqualTo(Before), "a delivery applies nothing");
                Received!.Discard();
            }
            Assert.That((Rx.Busy, Tx.Busy), Is.EqualTo((false, false)));
        }

        // ---- every end closes every listener ----

        [Test]
        public async Task TheTenMinutes_EndAContainersReceiver_AndCloseBothListeners()
        {
            var Time = new ManualTime();
            using BeamApplication App = InContainer(Time);
            (BeamReceiveFlow? Flow, string? Refusal) = BeamReceiveFlow.StartInContainer(App, "192.168.1.20", 8791);
            Assert.That(Refusal, Is.Null);
            using (Flow)
            {
                Assert.That(Flow!.View().TimeLeft, Is.EqualTo(TimeSpan.FromMinutes(10)));
                await BeamNet.UntilArmed(Time, BeamProtocol.ReceiverLifetime, "the receiver's ten minutes");
                Time.Advance(BeamProtocol.ReceiverLifetime - TimeSpan.FromSeconds(1));
                Assert.That(Flow.View().State, Is.EqualTo(BeamReceiveState.Listening), "a second before its end");
                Assert.That(await Answers(IPAddress.Loopback), Is.True);
                Time.Advance(TimeSpan.FromSeconds(1));
                await Flow.Completion.WaitAsync(Guard);
                BeamReceiveView End = Flow.View();
                Assert.That(End.State, Is.EqualTo(BeamReceiveState.Expired));
                Assert.That(End.CodeLive, Is.False);
                AssertNothingListens("after the ten minutes");
                Assert.That(Flow.TakePackage(), Is.Null);
            }
        }

        [Test]
        public async Task TheTwentiethConnection_EndsAContainersReceiver_AndClosesBothListeners()
        {
            using BeamApplication App = InContainer();
            (BeamReceiveFlow? Flow, string? Refusal) = BeamReceiveFlow.StartInContainer(App, "192.168.1.20", 8791);
            Assert.That(Refusal, Is.Null);
            using (Flow)
            {
                // connections on both families count as one start's: the limit is the start's, not a socket's
                for (int i = 1; i <= BeamProtocol.MaxConnections; i++)
                {
                    await BeamRawAttempts.Run(Port, BeamRawAttempts.Kind.ConnectAndLeave, i % 2 == 0 ? IPAddress.IPv6Loopback : IPAddress.Loopback);
                }
                await Flow!.Completion.WaitAsync(Guard);
                Assert.That(Flow.View().State, Is.EqualTo(BeamReceiveState.Failed));
                Assert.That(Flow.View().CodeLive, Is.False);
                AssertNothingListens("after the twentieth connection");
            }
        }

        [Test]
        public async Task AWrongCode_IsCountedOnce_AndTheFifthEndsAContainersReceiver()
        {
            var Time = new ManualTime();
            using BeamApplication App = InContainer(Time);
            (BeamReceiveFlow? Flow, string? Refusal) = BeamReceiveFlow.StartInContainer(App, "192.168.1.20", 8791);
            Assert.That(Refusal, Is.Null);
            using (Flow)
            {
                for (int i = 1; i <= BeamProtocol.MaxFailedProofs; i++)
                {
                    await BeamRawAttempts.Run(Port, BeamRawAttempts.Kind.WrongProof);
                    if (i < BeamProtocol.MaxFailedProofs)
                    {
                        // the second's pause after each, on the receiver's clock: nothing is accepted meanwhile
                        await BeamNet.UntilArmed(Time, BeamProtocol.FailedProofPause, "the pause after a wrong proof");
                        Assert.That(Flow!.View().FailedAttempts, Is.EqualTo(i));
                        Assert.That(Flow.View().AttemptsLeft, Is.EqualTo(BeamProtocol.MaxFailedProofs - i));
                        Time.Advance(BeamProtocol.FailedProofPause);
                    }
                }
                await Flow!.Completion.WaitAsync(Guard);
                BeamReceiveView End = Flow.View();
                Assert.That((End.State, End.FailedAttempts, End.AttemptsLeft, End.CodeLive), Is.EqualTo((BeamReceiveState.Failed, 5, 0, false)));
                AssertNothingListens("after the fifth wrong code");
            }
        }

        // ---- a start that can't bind ----

        [Test]
        public void AContainersPortInUse_RefusesTheStart_InTheContainersWords_AndLeavesNothingBound()
        {
            using BeamApplication App = InContainer();
            // the IPv4 wildcard held: the first bind fails
            using (var Held = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp))
            {
                Held.Bind(new IPEndPoint(IPAddress.Any, Port));
                Held.Listen(1);
                (BeamReceiveFlow? Flow, string? Refusal) = BeamReceiveFlow.StartInContainer(App, "192.168.1.20", 8791);
                Assert.That((Flow, Refusal), Is.EqualTo(((BeamReceiveFlow?)null, BeamFlowWording.ContainerRefusal(BeamProblem.PortInUse))));
                Assert.That(Refusal, Does.Not.Contain("Choose another port"), "a container's port is not a person's to choose");
                Assert.That(CanBindNow(IPAddress.IPv6Any), Is.True, "the other family was not left bound");
                Assert.That((App.Busy, App.Own.CurrentReceiver?.Status().Listens ?? false), Is.EqualTo((false, false)), "the start that failed listens nowhere");
            }
            AssertNothingListens("after the refused start");
            // the IPv6 wildcard held: the IPv4 one was bound first, and is closed again (a start is all of its listeners or none)
            using (var Held6 = new Socket(AddressFamily.InterNetworkV6, SocketType.Stream, ProtocolType.Tcp) { DualMode = false })
            {
                Held6.Bind(new IPEndPoint(IPAddress.IPv6Any, Port));
                Held6.Listen(1);
                (BeamReceiveFlow? Flow, string? Refusal) = BeamReceiveFlow.StartInContainer(App, "192.168.1.20", 8791);
                Assert.That((Flow, Refusal), Is.EqualTo(((BeamReceiveFlow?)null, BeamFlowWording.ContainerRefusal(BeamProblem.PortInUse))));
                Assert.That(CanBindNow(IPAddress.Any), Is.True, "the IPv4 listener of the failed start was closed");
                Assert.That((App.Busy, App.Own.CurrentReceiver?.Status().Listens ?? false), Is.EqualTo((false, false)), "the start that failed listens nowhere");
            }
            AssertNothingListens("after the partial start");
            // and the application starts a receiver afterwards
            (BeamReceiveFlow? Later, string? None) = BeamReceiveFlow.StartInContainer(App, "192.168.1.20", 8791);
            Assert.That(None, Is.Null);
            Later!.Dispose();
            Later.Completion.Wait(Guard);
        }

        // ---- the native scopes, beside it ----

        [Test]
        public async Task ANativeApplication_InTheSameNamespace_StillBindsLoopbackOnly_AndRefusesAContainersReceive()
        {
            using var App = new BeamApplication();
            Assert.That(BeamReceiveFlow.StartInContainer(App, "192.168.1.20", 8791), Is.EqualTo(((BeamReceiveFlow?)null, BeamFlowWording.ContainerOnly)));
            AssertNothingListens("after the refused container receive");
            (BeamReceiveFlow? Flow, string? Refusal) = BeamReceiveFlow.Start(App, false, null, Port);
            Assert.That(Refusal, Is.Null);
            using (Flow)
            {
                BeamListenerStatus S = App.Own.CurrentReceiver!.Status();
                Assert.That(S.Endpoints.Select(E => E.Address), Is.EqualTo(new[] { IPAddress.Loopback, IPAddress.IPv6Loopback }));
                BeamReceiveView View = Flow!.View();
                Assert.That((View.Container, View.LocalNetwork, View.Port), Is.EqualTo((false, false, 8791)));
                Assert.That(View.Addresses, Is.EqualTo(new[] { "127.0.0.1", "::1" }), "a native view shows where it listens, as before");
                Assert.That(await Answers(Lan), Is.False, "the namespace's own address is not listened on");
                Flow.Stop();
                await Flow.Completion.WaitAsync(Guard);
            }
            AssertNothingListens("after the native receiver");
        }
    }
}
