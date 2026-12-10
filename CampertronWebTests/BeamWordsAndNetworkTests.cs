using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronWeb.Pages;
using static CampertronWebTests.TransferPageTests;
using SystemHost = CampertronWebTests.SystemPageTests.SystemHost;

namespace CampertronWebTests
{
    // Beam's words both UIs show are the shared flow's (ER-37; D154): the web UI's own Beam words and the desktop GUI's own Beam words
    // hold no sentence of each other's; each takes what both say from BeamFlowWording. And the web suite's one test that listens beyond
    // loopback: Local network on an isolated namespace's own dummy interface, as the network layer's BeamLanNamespaceTests, ignored
    // everywhere else, never on a computer's real network.
    public partial class BeamPageTests
    {
        private static string RepositoryRoot()
        {
            var Here = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (!File.Exists(Path.Join(Here.FullName, "Campertron.sln")))
            {
                Here = Here.Parent ?? throw new AssertionException("the repository above the test folder");
            }
            return Here.FullName;
        }

        // the string literals of a file's Beam part (from its heading to the file's end)
        private static List<string> BeamLiterals(string Relative, string Heading)
        {
            string Text = File.ReadAllText(Path.Join(RepositoryRoot(), Relative));
            int At = Text.IndexOf(Heading, StringComparison.Ordinal);
            Assert.That(At, Is.GreaterThanOrEqualTo(0), Relative + ": its Beam part");
            return Regex.Matches(Text.Substring(At), "\"((?:[^\"\\\\]|\\\\.)*)\"").Select(M => M.Groups[1].Value).Where(L => L.Length >= 3).ToList();
        }

        [Test]
        public void TheWebUIsAndTheDesktopGUIsOwnBeamWords_ShareNoSentence_TheSharedOnesAreTheFlows()
        {
            List<string> Web = BeamLiterals("CampertronWeb/WebTransferWording.cs", "---- Beam (v0.4.0's phase 23");
            List<string> Desktop = BeamLiterals("CampertronGUI/DesktopTransferWording.cs", "---- Beam (since v0.4.0's phase 22b");
            Assert.That(Web, Has.Count.GreaterThan(20), "the web UI's own Beam words were read");
            Assert.That(Web.Intersect(Desktop, StringComparer.Ordinal), Is.Empty, "a sentence both UIs show belongs in BeamFlowWording");
            //what both show, from the flow
            Assert.That((WebTransferWording.SendBeamHelp, WebTransferWording.ReceiveBeamHelp, WebTransferWording.SendNowLabel, WebTransferWording.ReceiveResultHeading),
                Is.EqualTo((BeamFlowWording.SendHelp, BeamFlowWording.ReceiveHelp, BeamFlowWording.SendNowLabel, BeamFlowWording.ReceiverHeading)));
            Assert.That(WebTransferWording.SendBeamLabel, Is.EqualTo(BeamFlowWording.Send + "…"));
            Assert.That(WebTransferWording.ReceiveBeamLabel, Is.EqualTo(BeamFlowWording.Receive + "…"));
            //no word of the web UI's own holds a value, a key, a path or a limit of the transfer
            foreach (string Word in Web)
            {
                Assert.That(Word, Does.Not.Contain("600,000").And.Not.Contain("1,048,576").And.Not.Contain("smtpPassword").And.Not.Contain("/config"), Word);
            }
        }

        // The address of the isolated namespace's one other interface (maintainer-procedures.md §Beam's network tests in a namespace:
        // loopback and one dummy interface, no gateway), as CAMPERTRON_BEAM_LAN_TEST (IPv4) or CAMPERTRON_BEAM_LAN_TEST6 (IPv6) names
        // it; null everywhere else (every other run, CI's and the containment's included: the containment counts any packet to an
        // address that is not loopback). Refused before anything binds unless the namespace is exactly that
        private static IPAddress? NamespaceAddress(AddressFamily Family)
        {
            string? Named = Environment.GetEnvironmentVariable(Family == AddressFamily.InterNetwork ? "CAMPERTRON_BEAM_LAN_TEST" : "CAMPERTRON_BEAM_LAN_TEST6");
            if (string.IsNullOrEmpty(Named) || !OperatingSystem.IsLinux())
            {
                return null;
            }
            NetworkInterface[] Interfaces = NetworkInterface.GetAllNetworkInterfaces();
            NetworkInterface[] Others = Interfaces.Where(I => I.NetworkInterfaceType != NetworkInterfaceType.Loopback).ToArray();
            Assert.That(Others, Has.Length.EqualTo(1), "refused: the namespace has interfaces other than loopback and the test's");
            Assert.That(Interfaces.SelectMany(I => I.GetIPProperties().GatewayAddresses), Is.Empty, "refused: the namespace has a gateway");
            IPAddress Address = IPAddress.Parse(Named);
            Assert.That(Others[0].GetIPProperties().UnicastAddresses.Any(U => U.Address.Equals(Address)), Is.True, "refused: the address is not the namespace's own");
            return Address;
        }

        // Local network on one address of this computer's own (the isolated namespace's dummy interface): the receiver listens there
        // only (never loopback, never another address or family), a peer on that address pairs and delivers, and the port closes
        [TestCase(AddressFamily.InterNetwork)]
        [TestCase(AddressFamily.InterNetworkV6)]
        public async Task LocalNetwork_InAnIsolatedNamespace_ListensOnTheChosenAddressOnly_AndAPeerThereDelivers(AddressFamily Family)
        {
            IPAddress? Address = NamespaceAddress(Family);
            if (Address == null)
            {
                Assert.Ignore("runs only in an isolated network namespace (CAMPERTRON_BEAM_LAN_TEST, CAMPERTRON_BEAM_LAN_TEST6): no test listens on a computer's real network");
            }
            var (S, Owner) = await Scene(Addresses: new List<(IPAddress, string)> { (Address!, "bm0") });
            await using SystemHost _ = S;
            using Browser __ = Owner;
            string Peer = PeerFolder(false);
            try
            {
                int Port = FreePort();
                WebPage Listening = await Listen(Owner, Port, Address!.ToString());
                string Code = CodeOf(Listening);
                Assert.That(Said(Listening, "beam-where"), Is.EqualTo(BeamFlowWording.Where(true, new[] { Address.ToString() })));
                Assert.That(CanBind(Address, Port), Is.False, "it listens on the address chosen");
                Assert.That(Free(Port), Is.True, "and on no loopback address");
                Assert.That((await PeerSend(Peer, Port, Code, Address.ToString())).Delivered, Is.True);
                Assert.That(CanBind(Address, Port), Is.True, "closed at the pairing");
                Assert.That(FormOf(await Settled(Owner, S), "select"), Is.Not.Null);
            }
            finally
            {
                Directory.Delete(Peer, true);
            }
        }
    }
}
