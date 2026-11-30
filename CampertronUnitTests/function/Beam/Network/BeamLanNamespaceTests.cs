using System.Net;
using System.Net.NetworkInformation;
using CampertronLibrary.function.Transfer.Beam;
using CampertronLibrary.function.Transfer.Beam.Network;
using static CampertronUnitTests.function.Beam.BeamTesting;

namespace CampertronUnitTests.function.Beam.Network
{
    // "Local network" on a real address that is not loopback (v0.4.0's phase 21b; v0.4.0-beam.md §Listening and binding): the
    // one deliberate exception to the network tests' loopback rule, so it runs only in an isolated network namespace whose only
    // interfaces are loopback and the one that holds the address named by CAMPERTRON_BEAM_LAN_TEST, with no gateway (the
    // maintainer's harness, maintainer-procedures.md §Beam's network tests in a namespace). Everywhere else it is ignored, and
    // where the namespace is not isolated it fails before it binds anything. Linux only (unshare's namespaces): on Windows the
    // Windows job's summary lists it as a documented exclusion.
    [Platform(Include = "Linux")]
    public class BeamLanNamespaceTests
    {
        [Test]
        public async Task ALocalNetworkReceiver_BindsTheOneChosenAddress_AndReceivesThere_InAnIsolatedNamespace()
        {
            string? Named = Environment.GetEnvironmentVariable("CAMPERTRON_BEAM_LAN_TEST");
            if (string.IsNullOrEmpty(Named))
            {
                Assert.Ignore("runs only in an isolated network namespace (CAMPERTRON_BEAM_LAN_TEST)");
            }
            IPAddress Lan = IPAddress.Parse(Named!);
            // the isolation, checked before any socket: loopback and the one interface with the address, no gateway anywhere
            NetworkInterface[] Interfaces = NetworkInterface.GetAllNetworkInterfaces();
            NetworkInterface[] Others = Interfaces.Where(I => I.NetworkInterfaceType != NetworkInterfaceType.Loopback).ToArray();
            Assert.That(Others, Has.Length.EqualTo(1), "refused: the namespace has interfaces other than loopback and the test's");
            Assert.That(Others[0].GetIPProperties().UnicastAddresses.Select(U => U.Address), Does.Contain(Lan), "refused: the test's interface does not hold the address");
            Assert.That(Interfaces.SelectMany(I => I.GetIPProperties().GatewayAddresses), Is.Empty, "refused: the namespace has a gateway");

            // the system's own list offers it, with its interface's name
            Assert.That(BeamAddresses.LocalNetwork().Select(A => (A.Address, A.InterfaceName)), Does.Contain((Lan, Others[0].Name)));
            using var Activity = new BeamActivity();
            var Time = new ManualTime();
            byte[]? Judged = null;
            (BeamListener? L, BeamProblem Problem) = Activity.StartReceiver(new BeamReceiverSettings { Scope = BeamScope.LocalNetwork, Address = Lan, Port = BeamNetwork.RecommendedPort },
                (P, K) => { Judged = P.ToArray(); return BeamReceiptCode.Received; }, new BeamListenerOptions { Time = Time });
            Assert.That(Problem, Is.EqualTo(BeamProblem.None));
            BeamListenerStatus S = L!.Status();
            Assert.That(S.Scope, Is.EqualTo(BeamScope.LocalNetwork));
            Assert.That(S.Endpoints, Is.EqualTo(new[] { new IPEndPoint(Lan, BeamNetwork.RecommendedPort) }));
            // nothing else is bound: neither loopback address, on that port
            Assert.That(await BeamNet.Refuses(new IPEndPoint(IPAddress.Loopback, BeamNetwork.RecommendedPort)), Is.True);
            if (BeamNet.HasIPv6Loopback())
            {
                Assert.That(await BeamNet.Refuses(new IPEndPoint(IPAddress.IPv6Loopback, BeamNetwork.RecommendedPort)), Is.True);
            }
            // a sender to that address, as a person types it
            var Send = new BeamSend(Lan.ToString(), BeamNetwork.RecommendedPort, new string(L.CopyShownCode()!), (K, Limit) => Package(321), new BeamSendOptions { Time = Time });
            BeamResult Sent = await Task.Run(() => Send.RunAsync()).WaitAsync(Guard);
            Assert.That(Sent.Completed, Is.True, Sent.ToString());
            Assert.That((await L.Completion.WaitAsync(Guard)).State, Is.EqualTo(BeamListenerState.Completed));
            Assert.That(Judged, Is.EqualTo(Package(321)));
        }
    }
}
