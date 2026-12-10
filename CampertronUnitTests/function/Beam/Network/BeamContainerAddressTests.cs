using System.Net;
using CampertronLibrary.function.Transfer.Beam;
using CampertronLibrary.function.Transfer.Beam.Network;

namespace CampertronUnitTests.function.Beam.Network
{
    // The address rules of a container receiver's advertised host (v0.6.1, D188; ER-50): a subnet's bits, the private-use and
    // link-local blocks, what a person may type, what Campertron may offer by itself. Fixed addresses only: nothing is resolved, bound or connected
    // to, and this computer's interfaces are not read (the read itself runs in the isolated namespace, BeamContainerNamespaceTests).
    public class BeamContainerAddressTests
    {
        private static IPAddress A(string Text) => IPAddress.Parse(Text);
        private static BeamSubnet Net(string Address, int Length) => new BeamSubnet(A(Address), Length);

        [TestCase("10.77.0.1", 24, "10.77.0.0", true)]
        [TestCase("10.77.0.1", 24, "10.77.0.255", true)]
        [TestCase("10.77.0.1", 24, "10.77.1.0", false)]
        [TestCase("10.77.0.1", 24, "10.76.255.255", false)]
        // a prefix that ends inside a byte: 172.17.16.0 to 172.17.31.255
        [TestCase("172.17.16.9", 20, "172.17.16.0", true)]
        [TestCase("172.17.16.9", 20, "172.17.31.255", true)]
        [TestCase("172.17.16.9", 20, "172.17.32.0", false)]
        [TestCase("172.17.16.9", 20, "172.17.15.255", false)]
        [TestCase("172.17.0.2", 16, "172.17.255.254", true)]
        [TestCase("172.17.0.2", 16, "172.18.0.1", false)]
        [TestCase("192.168.1.130", 25, "192.168.1.128", true)]
        [TestCase("192.168.1.130", 25, "192.168.1.127", false)]
        [TestCase("192.168.1.130", 31, "192.168.1.131", true)]
        [TestCase("192.168.1.130", 31, "192.168.1.132", false)]
        // the full length: the one address
        [TestCase("172.17.0.2", 32, "172.17.0.2", true)]
        [TestCase("172.17.0.2", 32, "172.17.0.3", false)]
        // length zero: every address of the family
        [TestCase("172.17.0.2", 0, "8.8.8.8", true)]
        [TestCase("172.17.0.2", 0, "192.168.1.20", true)]
        [TestCase("fd77::1", 64, "fd77::ffff:ffff:ffff:ffff", true)]
        [TestCase("fd77::1", 64, "fd77:0:0:1::1", false)]
        [TestCase("fd77::1", 64, "fd76:ffff:ffff:ffff::1", false)]
        [TestCase("fd00:17:0:8000::2", 49, "fd00:17:0:ffff::1", true)]
        [TestCase("fd00:17:0:8000::2", 49, "fd00:17:0:7fff::1", false)]
        [TestCase("fd77::1", 126, "fd77::3", true)]
        [TestCase("fd77::1", 126, "fd77::4", false)]
        [TestCase("fd77::1", 128, "fd77::1", true)]
        [TestCase("fd77::1", 128, "fd77::2", false)]
        [TestCase("fd77::1", 0, "2606:4700::1111", true)]
        // never across the families, whatever the length
        [TestCase("172.17.0.2", 0, "fd77::1", false)]
        [TestCase("fd77::1", 0, "172.17.0.2", false)]
        [TestCase("172.17.0.2", 16, "::ffff:172.17.0.9", false)]
        public void ASubnet_HoldsExactlyTheAddressesWithItsFirstBits(string Address, int Length, string Candidate, bool Inside)
        {
            Assert.That(Net(Address, Length).Contains(A(Candidate)), Is.EqualTo(Inside));
            Assert.That(BeamContainerAddresses.InAny(new[] { Net(Address, Length) }, A(Candidate)), Is.EqualTo(Inside));
        }

        [Test]
        public void ASubnet_RefusesALengthThatCantBeOne_AndIgnoresAZone()
        {
            foreach (int Wrong in new[] { -1, 33, 64, 128 })
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => Net("172.17.0.2", Wrong), Wrong.ToString());
            }
            foreach (int Wrong in new[] { -1, 129, 256 })
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => Net("fd77::1", Wrong), Wrong.ToString());
            }
            Assert.Throws<ArgumentNullException>(() => new BeamSubnet(null!, 8));
            // an interface's own address with the zone the system attaches: the bits decide
            var Zoned = new BeamSubnet(new IPAddress(A("fe80::1").GetAddressBytes(), 7), 64);
            Assert.That(Zoned.Contains(A("fe80::9")), Is.True);
            Assert.That(Zoned.Contains(A("fe81::9")), Is.False);
            Assert.That(Net("fd77::1", 64).Contains(null!), Is.False);
        }

        [Test]
        public void SeveralSubnets_OfSeveralInterfaces_WithDuplicates_AreEachLookedAt()
        {
            BeamSubnet[] Attached = { Net("172.17.0.2", 16), Net("172.17.0.2", 16), Net("10.88.0.5", 24), Net("fd00:17::2", 64), Net("fe80::42:acff:fe11:2", 64), Net("fd00:17::2", 64) };
            foreach (string Inside in new[] { "172.17.0.1", "172.17.200.9", "10.88.0.1", "fd00:17::1", "fe80::1" })
            {
                Assert.That(BeamContainerAddresses.InAny(Attached, A(Inside)), Is.True, Inside);
            }
            foreach (string Outside in new[] { "192.168.1.20", "10.88.1.1", "172.18.0.1", "fd00:18::1", "fd12:3456::10", "127.0.0.1" })
            {
                Assert.That(BeamContainerAddresses.InAny(Attached, A(Outside)), Is.False, Outside);
            }
            Assert.That(BeamContainerAddresses.InAny(Array.Empty<BeamSubnet>(), A("172.17.0.1")), Is.False, "a container without a network holds no address");
        }

        [TestCase("10.0.0.0", true)]
        [TestCase("10.255.255.255", true)]
        [TestCase("9.255.255.255", false)]
        [TestCase("11.0.0.0", false)]
        [TestCase("172.16.0.0", true)]
        [TestCase("172.31.255.255", true)]
        [TestCase("172.15.255.255", false)]
        [TestCase("172.32.0.0", false)]
        [TestCase("192.168.0.0", true)]
        [TestCase("192.168.255.255", true)]
        [TestCase("192.167.255.255", false)]
        [TestCase("192.169.0.0", false)]
        // shared address space, link-local, loopback and the public Internet are not private-use
        [TestCase("100.64.0.1", false)]
        [TestCase("169.254.1.1", false)]
        [TestCase("127.0.0.1", false)]
        [TestCase("8.8.8.8", false)]
        [TestCase("fc00::1", true)]
        [TestCase("fdff:ffff:ffff:ffff:ffff:ffff:ffff:ffff", true)]
        [TestCase("fbff::1", false)]
        [TestCase("fe00::1", false)]
        [TestCase("fe80::1", false)]
        [TestCase("2606:4700::1111", false)]
        [TestCase("::1", false)]
        public void PrivateUse_IsRfc1918_AndTheUniqueLocalBlock(string Address, bool Private)
        {
            Assert.That(BeamContainerAddresses.IsPrivateUse(A(Address)), Is.EqualTo(Private));
        }

        [TestCase("169.254.0.0", true)]
        [TestCase("169.254.255.255", true)]
        [TestCase("169.253.255.255", false)]
        [TestCase("169.255.0.0", false)]
        [TestCase("fe80::1", true)]
        [TestCase("febf:ffff::1", true)]
        [TestCase("fe7f:ffff::1", false)]
        [TestCase("fec0::1", false)]
        [TestCase("192.168.1.20", false)]
        [TestCase("fd77::1", false)]
        public void LinkLocal_Is169254_AndFe80Slash10(string Address, bool LinkLocal)
        {
            Assert.That(BeamContainerAddresses.IsLinkLocal(A(Address)), Is.EqualTo(LinkLocal));
        }

        // what Campertron may offer by itself, before the container's subnets are looked at
        [TestCase("192.168.1.20", true)]
        [TestCase("10.0.0.5", true)]
        [TestCase("172.20.3.4", true)]
        [TestCase("fd12:3456::10", true)]
        [TestCase("0.0.0.0", false)]
        [TestCase("::", false)]
        [TestCase("127.0.0.1", false)]
        [TestCase("::1", false)]
        [TestCase("169.254.1.1", false)]
        [TestCase("fe80::1", false)]
        [TestCase("224.0.0.1", false)]
        [TestCase("ff02::1", false)]
        [TestCase("255.255.255.255", false)]
        [TestCase("240.0.0.1", false)]
        [TestCase("192.0.2.1", false)]
        [TestCase("198.51.100.7", false)]
        [TestCase("203.0.113.9", false)]
        [TestCase("2001:db8::1", false)]
        [TestCase("3fff::1", false)]
        [TestCase("::ffff:192.168.1.20", false)]
        [TestCase("::192.168.1.20", false)]
        [TestCase("8.8.8.8", false)]
        [TestCase("100.64.0.1", false)]
        [TestCase("2606:4700::1111", false)]
        public void WhatMayBeOffered_IsUsable_PrivateUse_AndNeitherLoopbackNorLinkLocal(string Address, bool Offered)
        {
            Assert.That(BeamContainerAddresses.MayBeOffered(A(Address)), Is.EqualTo(Offered));
        }

        [Test]
        public void AZonedAddress_IsNeverOffered_NorTyped()
        {
            var Zoned = new IPAddress(A("fd12:3456::10").GetAddressBytes(), 2);
            Assert.That(BeamContainerAddresses.MayBeOffered(Zoned), Is.False);
            Assert.That(BeamContainerAddresses.CheckAdvertised(Zoned), Is.EqualTo(BeamProblem.AddressInvalid));
        }

        // what a person may type: an address a sender can type, loopback and a public address included
        [TestCase("192.168.1.20", true)]
        [TestCase("172.17.0.5", true)]
        [TestCase("8.8.8.8", true)]
        [TestCase("127.0.0.1", true)]
        [TestCase("::1", true)]
        [TestCase("169.254.1.1", true)]
        [TestCase("fd12:3456::10", true)]
        [TestCase("2606:4700::1111", true)]
        [TestCase("0.0.0.0", false)]
        [TestCase("::", false)]
        [TestCase("0.1.2.3", false)]
        [TestCase("224.0.0.1", false)]
        [TestCase("ff02::1", false)]
        [TestCase("255.255.255.255", false)]
        [TestCase("240.0.0.1", false)]
        [TestCase("192.0.2.1", false)]
        [TestCase("2001:db8::1", false)]
        [TestCase("3fff::1", false)]
        [TestCase("fe80::1", false)]
        [TestCase("::ffff:192.168.1.20", false)]
        [TestCase("::192.168.1.20", false)]
        public void WhatAPersonMayType_IsWhatASenderMayType(string Address, bool Allowed)
        {
            Assert.That(BeamContainerAddresses.CheckAdvertised(A(Address)), Is.EqualTo(Allowed ? BeamProblem.None : BeamProblem.AddressInvalid));
            Assert.That(BeamContainerAddresses.CheckAdvertised(A(Address)), Is.EqualTo(BeamAddresses.CheckSendAddress(A(Address))), "one rule, the sender's");
        }
    }
}
