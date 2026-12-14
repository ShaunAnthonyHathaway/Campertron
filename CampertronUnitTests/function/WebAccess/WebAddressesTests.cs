using System.Net;
using CampertronLibrary.function.WebAccess;
using CampertronUnitTests.function.Base;

namespace CampertronUnitTests.function.WebAccess
{
    // Where a hosted web UI may listen (v0.7.0's PR D, D198; D195 M4; ER-54): the library's host-neutral address helper, the web
    // UI's own and not Beam's (D144). Its rules are pure; its list and its check read the system's description of its network
    // connections, given here by the test, or read for real where the test only looks (nothing listens or sends here)
    public class WebAddressesTests
    {
        private static IPAddress A(string Text) => IPAddress.Parse(Text);

        [TestCase("0.0.0.0")]
        [TestCase("::")]
        [TestCase("255.255.255.255")]
        [TestCase("224.0.0.1")]
        [TestCase("239.255.255.250")]
        [TestCase("240.0.0.1")]
        [TestCase("169.254.10.20")]
        [TestCase("0.1.2.3")]
        [TestCase("ff02::1")]
        [TestCase("ff05::2")]
        [TestCase("fe80::1")]
        [TestCase("fe80::1%2")]
        [TestCase("fd77::1%3")]
        [TestCase("fec0::1")]
        [TestCase("::ffff:127.0.0.1")]
        [TestCase("::ffff:192.168.1.20")]
        [TestCase("::192.168.1.20")]
        [TestCase("::2")]
        public void EveryAddressAtOnce_Multicast_Broadcast_Reserved_LinkLocal_Zoned_SiteLocal_AndIPv4WrittenAsIPv6_AreNeverUsable(string Text)
        {
            Assert.That(WebAddresses.IsUsable(A(Text)), Is.False);
            Assert.That(WebAddresses.IsLocalNetwork(A(Text)), Is.False);
            Assert.That(WebAddresses.IsThisComputers(A(Text), () => new[] { new WebInterfaceFacts("eth0", true, false, new[] { A(Text) }) }), Is.False,
                "never this computer's for a start, even where a connection lists it");
        }

        [TestCase("192.168.1.20", true)]
        [TestCase("10.0.0.5", true)]
        [TestCase("172.16.4.1", true)]
        [TestCase("100.64.0.9", true)]
        [TestCase("203.0.113.5", true)]
        [TestCase("fd77::1", true)]
        [TestCase("2001:db8::5", true)]
        [TestCase("2a01:4f8::1", true)]
        [TestCase("127.0.0.1", false)]
        [TestCase("127.0.0.2", false)]
        [TestCase("::1", false)]
        public void OneUnicastAddressOfEitherFamily_IsUsable_AndTheLocalNetworksUnlessItIsLoopback(string Text, bool LocalNetwork)
        {
            Assert.That(WebAddresses.IsUsable(A(Text)), Is.True);
            Assert.That(WebAddresses.IsLocalNetwork(A(Text)), Is.EqualTo(LocalNetwork));
        }

        // the list: connections that are up and not loopback, each usable address once with its connection's name, IPv4 before IPv6
        [Test]
        public void TheLocalNetworksList_TakesConnectionsThatAreUp_NotLoopback_EachUsableAddressOnce_IPv4First_WithItsConnectionsName()
        {
            var Facts = new[]
            {
                // the loopback connection, with an address a system may also put on it (a service's): never offered, it is this
                // computer's own connection, not the local network's (the gap the negative control NC02 of §HJ found)
                new WebInterfaceFacts("lo", true, true, new[] { A("127.0.0.1"), A("::1"), A("10.99.0.1"), A("fd99::1") }),
                new WebInterfaceFacts("wlan0", true, false, new[] { A("fd77::5"), A("192.168.1.20"), A("fe80::1%3"), A("169.254.3.3") }),
                new WebInterfaceFacts("eth1", false, false, new[] { A("10.0.0.9") }),
                new WebInterfaceFacts("tun0", true, false, new[] { A("10.8.0.2"), A("192.168.1.20") }),
                new WebInterfaceFacts("Wi-Fi 2", true, false, new[] { new IPAddress(A("2001:db8::7").GetAddressBytes(), 12) })
            };
            IReadOnlyList<WebLocalAddress> Found = WebAddresses.LocalNetwork(Facts);
            Assert.That(Found.Select(F => (F.Address.ToString(), F.InterfaceName)), Is.EqualTo(new[]
            {
                ("192.168.1.20", "wlan0"), ("10.8.0.2", "tun0"), ("fd77::5", "wlan0"), ("2001:db8::7", "Wi-Fi 2")
            }), "the zone a system attaches to a global address is dropped; a link-local address, a connection that is down and loopback are never listed");
            Assert.That(Found.Where(F => F.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6).Select(F => F.Address.ScopeId), Has.All.EqualTo(0L));
            Assert.That(Found[0].ToString(), Is.EqualTo("192.168.1.20 (wlan0)"), "as the desktop GUI's list shows it");
            Assert.That(WebAddresses.LocalNetwork(Array.Empty<WebInterfaceFacts>()), Is.Empty);
        }

        // this computer's: a loopback address always; else an address a connection that is up has now (its zone ignored)
        [Test]
        public void ThisComputersAddresses_AreLoopbackAlways_ElseOnlyOnesAConnectionThatIsUpHasNow()
        {
            int Reads = 0;
            Func<IEnumerable<WebInterfaceFacts>> Facts = () =>
            {
                Reads++;
                return new[]
                {
                    new WebInterfaceFacts("wlan0", true, false, new[] { A("192.168.1.20"), new IPAddress(A("fd77::5").GetAddressBytes(), 4) }),
                    new WebInterfaceFacts("eth1", false, false, new[] { A("10.0.0.9") })
                };
            };
            Assert.That(WebAddresses.IsThisComputers(A("192.168.1.20"), Facts), Is.True);
            Assert.That(WebAddresses.IsThisComputers(A("fd77::5"), Facts), Is.True);
            Assert.That(WebAddresses.IsThisComputers(A("10.0.0.9"), Facts), Is.False, "its connection is down");
            Assert.That(WebAddresses.IsThisComputers(A("192.168.1.21"), Facts), Is.False);
            int Before = Reads;
            Assert.That(WebAddresses.IsThisComputers(A("127.0.0.1"), Facts) && WebAddresses.IsThisComputers(A("127.0.0.2"), Facts) && WebAddresses.IsThisComputers(A("::1"), Facts), Is.True);
            Assert.That(Reads, Is.EqualTo(Before), "loopback needs no look at the connections");
            Assert.That(WebAddresses.IsThisComputers(A("0.0.0.0"), Facts), Is.False);
        }

        [TestCase("192.168.1.20", 8790, "http://192.168.1.20:8790/")]
        [TestCase("127.0.0.1", 1024, "http://127.0.0.1:1024/")]
        [TestCase("fd77::1", 8790, "http://[fd77::1]:8790/")]
        [TestCase("2001:db8:0:0:0:0:0:5", 65535, "http://[2001:db8::5]:65535/")]
        [TestCase("::1", 8790, "http://[::1]:8790/")]
        public void TheBrowsersAddress_IsHttpTheAddressAndThePort_IPv6InBrackets_NeverAName(string Address, int Port, string Expected)
        {
            Uri Built = WebAddresses.BrowserAddress(new IPEndPoint(A(Address), Port));
            Assert.That(Built.AbsoluteUri, Is.EqualTo(Expected));
            Assert.That((Built.Query, Built.Fragment, Built.UserInfo, Built.AbsolutePath), Is.EqualTo((string.Empty, string.Empty, string.Empty, "/")), "no token, code or path");
            Assert.That(WebAddresses.BrowserAddress(new IPEndPoint(new IPAddress(A("fd77::1").GetAddressBytes(), 7), 8790)).AbsoluteUri, Is.EqualTo("http://[fd77::1]:8790/"),
                "a zone a system attached is never in a browser's address");
        }

        // the system's own list and check, read for real (nothing listens or sends): only usable local-network addresses, each of them
        // this computer's; loopback this computer's; never every address at once or a documentation address
        [Test]
        public void TheSystemsOwnList_HoldsOnlyUsableLocalNetworkAddressesOfThisComputer()
        {
            IReadOnlyList<WebLocalAddress> Found = WebAddresses.LocalNetwork();
            Assert.That(Found.Select(F => F.Address), Has.All.Matches<IPAddress>(WebAddresses.IsLocalNetwork));
            Assert.That(Found.Select(F => F.Address), Has.All.Matches<IPAddress>(WebAddresses.IsThisComputers));
            Assert.That(Found.Select(F => F.Address).Distinct().Count(), Is.EqualTo(Found.Count));
            Assert.That(Found.Select(F => F.InterfaceName), Has.All.Not.Empty);
            Assert.That(WebAddresses.IsThisComputers(IPAddress.Loopback), Is.True);
            Assert.That(WebAddresses.IsThisComputers(IPAddress.Any) || WebAddresses.IsThisComputers(IPAddress.IPv6Any), Is.False);
            Assert.That(WebAddresses.IsThisComputers(A("192.0.2.10")) || WebAddresses.IsThisComputers(A("2001:db8::10")), Is.False);
        }

        // host-neutral, the web UI's own (D144): nothing of Beam's network layer, and Beam's nothing of it
        [Test]
        public void TheHelper_UsesNothingOfBeam_AndNeitherDoTheHostedWebUIOrTheDesktopsCard()
        {
            string Root = DocumentationTests.RepositoryRoot();
            foreach (string File_ in new[] { "CampertronLibrary/function/WebAccess/WebAddresses.cs", "CampertronWeb/WebInterfaceHost.cs", "CampertronGUI/DesktopWebHost.cs",
                "CampertronGUI/ViewModels/WebInterfaceViewModel.cs" })
            {
                string Text = File.ReadAllText(Path.Join(Root, File_));
                Assert.That(Text, Does.Not.Contain("Transfer.Beam").And.Not.Contain("BeamAddresses").And.Not.Contain("BeamNetwork").And.Not.Contain("BeamScope"), File_);
            }
            foreach (string Beam in Directory.GetFiles(Path.Join(Root, "CampertronLibrary", "function", "Transfer", "Beam"), "*.cs", SearchOption.AllDirectories))
            {
                Assert.That(File.ReadAllText(Beam), Does.Not.Contain("WebAddresses"), Beam);
            }
        }
    }
}
