using System.Net;
using System.Net.Sockets;
using CampertronLibrary.function.Transfer.Beam;
using CampertronLibrary.function.Transfer.Beam.Network;

namespace CampertronUnitTests.function.Beam.Network
{
    // The addresses' and ports' rules (v0.4.0's phase 21b; v0.4.0-beam.md §Listening and binding, §Sender lifecycle): what a
    // receiver may listen on, what a sender may send to, how an address is typed, and the ports. No socket is bound here; the
    // system's list of interfaces is read, never used to bind.
    public class BeamAddressTests
    {
        [Test]
        public void ThePortsAndLimits_AreTheDesigns_8791Recommended_1024To65535_OneConnectionAtATime()
        {
            Assert.That(BeamNetwork.RecommendedPort, Is.EqualTo(8791));
            Assert.That(BeamNetwork.LowestPort, Is.EqualTo(1024));
            Assert.That(BeamNetwork.HighestPort, Is.EqualTo(65535));
            Assert.That(BeamNetwork.ConnectTimeout, Is.EqualTo(TimeSpan.FromSeconds(10)));
            Assert.That(BeamNetwork.Backlog, Is.InRange(1, 8));
            foreach (int Port in new[] { 1024, 1025, 8790, 8791, 8792, 65534, 65535 })
            {
                Assert.That(BeamNetwork.IsPort(Port), Is.True, Port.ToString());
            }
            foreach (int Port in new[] { int.MinValue, -1, 0, 1, 80, 443, 1023, 65536, 70000, int.MaxValue })
            {
                Assert.That(BeamNetwork.IsPort(Port), Is.False, Port.ToString());
            }
            // the defaults of a start: this computer only, the recommended port, no address
            var Settings = new BeamReceiverSettings();
            Assert.That(Settings.Scope, Is.EqualTo(BeamScope.ThisComputer));
            Assert.That(Settings.Port, Is.EqualTo(8791));
            Assert.That(Settings.Address, Is.Null);
        }

        [TestCase("127.0.0.1", "127.0.0.1")]
        [TestCase("  127.0.0.1\t", "127.0.0.1")]
        [TestCase("192.168.1.20", "192.168.1.20")]
        [TestCase("10.0.0.255", "10.0.0.255")]
        [TestCase("0.0.0.0", "0.0.0.0")]
        [TestCase("255.255.255.255", "255.255.255.255")]
        [TestCase("::1", "::1")]
        [TestCase("FD00::1", "fd00::1")]
        [TestCase("2001:0DB8:0000:0000:0000:0000:0000:0001", "2001:db8::1")]
        [TestCase("fe80::1", "fe80::1")]
        [TestCase("::ffff:192.168.1.20", "::ffff:192.168.1.20")]
        public void AnAddress_IsReadOnlyAsOneIPAddress(string Text, string Read)
        {
            Assert.That(BeamAddresses.TryParse(Text, out IPAddress? Address), Is.True);
            Assert.That(Address!.ToString(), Is.EqualTo(Read));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("localhost")]
        [TestCase("receiver.example")]
        [TestCase("example.com")]
        [TestCase("127.1")]
        [TestCase("127.0.1")]
        [TestCase("2130706433")]
        [TestCase("0x7f.0.0.1")]
        [TestCase("010.0.0.1")]
        [TestCase("127.0.0.01")]
        [TestCase("127.0.0.256")]
        [TestCase("127.0.0.1.")]
        [TestCase("127.0.0.1:8791")]
        [TestCase("127.0.0.1/8")]
        [TestCase("-1.0.0.1")]
        [TestCase("+1.0.0.1")]
        [TestCase("١٢٧.0.0.1")]
        [TestCase("[::1]")]
        [TestCase("[::1]:8791")]
        [TestCase("fe80::1%2")]
        [TestCase("fe80::1%eth0")]
        [TestCase("::1/128")]
        [TestCase("::g")]
        [TestCase("1:2:3:4:5:6:7:8:9")]
        [TestCase("1111:2222:3333:4444:5555:6666:7777:8888:9999")]
        public void AnythingElse_IsNoAddress_AndNoNameIsEverResolved(string? Text)
        {
            Assert.That(BeamAddresses.TryParse(Text, out IPAddress? Address), Is.False);
            Assert.That(Address, Is.Null);
        }

        [Test]
        public void AnOverLongText_IsNotLookedAt()
        {
            Assert.That(BeamAddresses.TryParse(new string('1', 46), out _), Is.False);
            Assert.That(BeamAddresses.TryParse("0000:0000:0000:0000:0000:ffff:192.168.100.200", out IPAddress? Longest), Is.True);
            Assert.That(Longest!.AddressFamily, Is.EqualTo(AddressFamily.InterNetworkV6));
        }

        // a receiver of "Local network": one unicast address of one family, not loopback, not link-local IPv6, not a wildcard
        [TestCase("192.168.1.20", true)]
        [TestCase("10.1.2.3", true)]
        [TestCase("172.17.0.2", true)]
        [TestCase("169.254.10.20", true)]
        [TestCase("100.64.0.1", true)]
        [TestCase("fd12:3456:789a::1", true)]
        [TestCase("2a00:1450::1", true)]
        [TestCase("0.0.0.0", false)]
        [TestCase("0.1.2.3", false)]
        [TestCase("::", false)]
        [TestCase("127.0.0.1", false)]
        [TestCase("127.0.0.2", false)]
        [TestCase("::1", false)]
        [TestCase("224.0.0.1", false)]
        [TestCase("239.255.255.250", false)]
        [TestCase("255.255.255.255", false)]
        [TestCase("240.0.0.1", false)]
        [TestCase("ff02::1", false)]
        [TestCase("ff05::fb", false)]
        [TestCase("fe80::1", false)]
        [TestCase("febf::1", false)]
        [TestCase("::ffff:192.168.1.20", false)]
        [TestCase("::192.168.1.20", false)]
        [TestCase("192.0.2.1", false)]
        [TestCase("198.51.100.1", false)]
        [TestCase("203.0.113.1", false)]
        [TestCase("2001:db8::1", false)]
        [TestCase("3fff::1", false)]
        [TestCase("3fff:fff::1", false)]
        public void AListeningAddress_IsOneUnicastAddressOfThisKind(string Text, bool Allowed)
        {
            Assert.That(IPAddress.TryParse(Text, out IPAddress? Address), Is.True);
            Assert.That(BeamAddresses.CheckListenAddress(Address!), Is.EqualTo(Allowed ? BeamProblem.None : BeamProblem.AddressInvalid));
        }

        // a sender's target: the same, and this computer's loopback addresses too
        [TestCase("127.0.0.1", true)]
        [TestCase("127.0.0.2", true)]
        [TestCase("::1", true)]
        [TestCase("192.168.1.20", true)]
        [TestCase("fd12:3456:789a::1", true)]
        [TestCase("0.0.0.0", false)]
        [TestCase("::", false)]
        [TestCase("255.255.255.255", false)]
        [TestCase("224.0.0.251", false)]
        [TestCase("ff02::fb", false)]
        [TestCase("fe80::1", false)]
        [TestCase("::ffff:127.0.0.1", false)]
        [TestCase("192.0.2.1", false)]
        [TestCase("2001:db8::1", false)]
        public void ASendersTarget_IsOneUnicastAddress_OrThisComputersLoopback(string Text, bool Allowed)
        {
            Assert.That(IPAddress.TryParse(Text, out IPAddress? Address), Is.True);
            Assert.That(BeamAddresses.CheckSendAddress(Address!), Is.EqualTo(Allowed ? BeamProblem.None : BeamProblem.AddressInvalid));
        }

        [Test]
        public void AZone_IsRefused_OnAnyIPv6Address()
        {
            var Zoned = new IPAddress(IPAddress.Parse("fd12::1").GetAddressBytes(), 3);
            Assert.That(BeamAddresses.CheckListenAddress(Zoned), Is.EqualTo(BeamProblem.AddressInvalid));
            Assert.That(BeamAddresses.CheckSendAddress(Zoned), Is.EqualTo(BeamProblem.AddressInvalid));
            var ZonedLoopback = new IPAddress(IPAddress.IPv6Loopback.GetAddressBytes(), 1);
            Assert.That(BeamAddresses.CheckSendAddress(ZonedLoopback), Is.EqualTo(BeamProblem.AddressInvalid));
        }

        [Test]
        public void ThisComputerOnly_IsTheLoopbackAddresses_IPv4First_EachWhereTheSystemHasTheFamily()
        {
            IReadOnlyList<IPAddress> Loopback = BeamAddresses.Loopback();
            var Expected = new List<IPAddress>();
            if (Socket.OSSupportsIPv4)
            {
                Expected.Add(IPAddress.Loopback);
            }
            if (Socket.OSSupportsIPv6)
            {
                Expected.Add(IPAddress.IPv6Loopback);
            }
            Assert.That(Loopback, Is.EqualTo(Expected));
            Assert.That(Loopback.All(IPAddress.IsLoopback), Is.True);
            Assert.That(Loopback, Does.Not.Contain(IPAddress.Any).And.Not.Contain(IPAddress.IPv6Any));
        }

        [Test]
        public void TheLocalNetworksAddresses_AreThisComputersOwn_NeverLoopbackLinkLocalOrAWildcard()
        {
            // read from the system, never bound here
            IReadOnlyList<BeamLocalAddress> Local = BeamAddresses.LocalNetwork();
            foreach (BeamLocalAddress Choice in Local)
            {
                Assert.That(BeamAddresses.CheckListenAddress(Choice.Address), Is.EqualTo(BeamProblem.None), Choice.Address.ToString());
                Assert.That(IPAddress.IsLoopback(Choice.Address), Is.False);
                Assert.That(Choice.Address.IsIPv6LinkLocal, Is.False);
                if (Choice.Address.AddressFamily == AddressFamily.InterNetworkV6)
                {
                    Assert.That(Choice.Address.ScopeId, Is.EqualTo(0));
                }
                Assert.That(Choice.InterfaceName, Is.Not.Empty);
            }
            Assert.That(Local.Select(C => C.Address).Distinct().Count(), Is.EqualTo(Local.Count), "each address once");
        }

        private static readonly IPAddress Lan = IPAddress.Parse("10.98.76.54");
        private static IReadOnlyList<BeamLocalAddress> OneLan() => new[] { new BeamLocalAddress(Lan, "test0") };

        [Test]
        public void TheBinding_IsTheLoopbackAddresses_ByDefault_AndExactlyTheChosenAddress_OtherwiseRefused()
        {
            Assert.That(BeamBinding.Resolve(new BeamReceiverSettings(), OneLan, out IReadOnlyList<IPAddress> Addresses), Is.EqualTo(BeamProblem.None));
            Assert.That(Addresses, Is.EqualTo(BeamAddresses.Loopback()));

            // "Local network": exactly the one chosen address, never more
            Assert.That(BeamBinding.Resolve(new BeamReceiverSettings { Scope = BeamScope.LocalNetwork, Address = Lan, Port = 9000 }, OneLan, out Addresses), Is.EqualTo(BeamProblem.None));
            Assert.That(Addresses, Is.EqualTo(new[] { Lan }));

            // a requested address is never ignored: with "This computer only" it is refused
            Assert.That(BeamBinding.Resolve(new BeamReceiverSettings { Address = Lan }, OneLan, out Addresses), Is.EqualTo(BeamProblem.AddressInvalid));
            Assert.That(Addresses, Is.Empty);
            Assert.That(BeamBinding.Resolve(new BeamReceiverSettings { Address = IPAddress.Loopback }, OneLan, out _), Is.EqualTo(BeamProblem.AddressInvalid));
            // "Local network" needs one, and never a wildcard, loopback, multicast, broadcast or link-local one
            foreach (IPAddress? Wrong in new IPAddress?[] { null, IPAddress.Any, IPAddress.IPv6Any, IPAddress.Loopback, IPAddress.IPv6Loopback, IPAddress.Broadcast,
                IPAddress.Parse("224.0.0.1"), IPAddress.Parse("ff02::1"), IPAddress.Parse("fe80::1"), IPAddress.Parse("::ffff:10.98.76.54") })
            {
                Assert.That(BeamBinding.Resolve(new BeamReceiverSettings { Scope = BeamScope.LocalNetwork, Address = Wrong }, () => new[] { new BeamLocalAddress(Wrong ?? Lan, "test0") }, out Addresses),
                    Is.EqualTo(BeamProblem.AddressInvalid), Wrong?.ToString() ?? "none");
                Assert.That(Addresses, Is.Empty);
            }
            // an address that is not this computer's
            Assert.That(BeamBinding.Resolve(new BeamReceiverSettings { Scope = BeamScope.LocalNetwork, Address = IPAddress.Parse("10.98.76.55") }, OneLan, out Addresses), Is.EqualTo(BeamProblem.AddressUnavailable));
            Assert.That(Addresses, Is.Empty);
            // an unknown scope
            Assert.That(BeamBinding.Resolve(new BeamReceiverSettings { Scope = (BeamScope)7 }, OneLan, out _), Is.EqualTo(BeamProblem.AddressInvalid));
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(80)]
        [TestCase(1023)]
        [TestCase(65536)]
        public void APortOutsideTheRange_IsRefused_ForEitherScope_PortZeroIncluded(int Port)
        {
            Assert.That(BeamBinding.Resolve(new BeamReceiverSettings { Port = Port }, OneLan, out IReadOnlyList<IPAddress> Addresses), Is.EqualTo(BeamProblem.PortInvalid));
            Assert.That(Addresses, Is.Empty);
            Assert.That(BeamBinding.Resolve(new BeamReceiverSettings { Scope = BeamScope.LocalNetwork, Address = Lan, Port = Port }, OneLan, out _), Is.EqualTo(BeamProblem.PortInvalid));
        }

        [TestCase(SocketError.AddressAlreadyInUse, "PortInUse")]
        [TestCase(SocketError.AddressNotAvailable, "AddressUnavailable")]
        [TestCase(SocketError.AddressFamilyNotSupported, "AddressUnavailable")]
        [TestCase(SocketError.ProtocolFamilyNotSupported, "AddressUnavailable")]
        [TestCase(SocketError.AccessDenied, "PortNotPermitted")]
        [TestCase(SocketError.NetworkDown, "ListenerFailed")]
        [TestCase(SocketError.TooManyOpenSockets, "ListenerFailed")]
        [TestCase(SocketError.SocketError, "ListenerFailed")]
        public void ABindsFailure_IsACategory_NeverTheSystemsText(SocketError Error, string Problem)
        {
            Assert.That(BeamBinding.Problem(Error), Is.EqualTo(Enum.Parse<BeamProblem>(Problem)));
        }
    }
}
