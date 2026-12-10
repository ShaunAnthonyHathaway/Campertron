using System.Net;
using System.Net.Sockets;
using CampertronLibrary.function.Transfer.Beam;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronLibrary.function.Transfer.Beam.Network;

namespace CampertronUnitTests.function.Beam.Network
{
    // A refusal test of the container scope outside an isolated network namespace: while it runs, the container's port is held on
    // both loopback addresses, so that even with the rule under test broken a wildcard bind on that port would be refused by the
    // system, and no test could ever open a container's listener on this computer's network (ER-51). Where another program holds
    // the port, or the computer lacks the family, the bind would fail as well.
    // Held is whether it holds the port at all: a test that counts on the system's refusal checks it first.
    internal sealed class ContainerPortShield : IDisposable
    {
        private readonly List<Socket> Held = new List<Socket>();
        internal bool Holds => Held.Count > 0;

        internal ContainerPortShield()
        {
            foreach (IPAddress Address in new[] { IPAddress.Loopback, IPAddress.IPv6Loopback })
            {
                var Holder = new Socket(Address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                try
                {
                    if (Address.AddressFamily == AddressFamily.InterNetworkV6)
                    {
                        Holder.DualMode = false;
                    }
                    Holder.Bind(new IPEndPoint(LoopbackOnly.Check(Address), BeamNetwork.ContainerPort));
                    // it listens: a socket that is only bound does not keep a wildcard off its port where the runtime lets
                    // addresses be reused (Linux), a listening one does (found by v0.6.1's adapter tests, record §GO)
                    Holder.Listen(1);
                    Held.Add(Holder);
                }
                catch (SocketException)
                {
                    Holder.Dispose();
                }
            }
        }

        public void Dispose()
        {
            foreach (Socket Holder in Held)
            {
                Holder.Dispose();
            }
            Held.Clear();
        }
    }

    // The container receive scope's binding rules (v0.6.1, D188; ER-49): one more scope that exists only when the host says it
    // runs in Campertron's container; there both wildcards on the fixed container port 8791 and nothing else, with no address and
    // no other port from any caller; the two native scopes refused there; and a wildcard still refused for every native scope and
    // on every native host, whoever asks. Rules only: no test here opens a socket (the wildcard binds themselves run in an
    // isolated network namespace only, BeamContainerNamespaceTests, ER-51).
    public class BeamContainerBindingTests
    {
        private static readonly Func<IReadOnlyList<BeamLocalAddress>> NoLan = () => Array.Empty<BeamLocalAddress>();
        private static readonly BeamPackageJudge Received = (P, K) => BeamReceiptCode.Received;
        private static readonly BeamListenerOptions InContainer = new BeamListenerOptions { InContainer = true };
        private static BeamReceiverSettings Container(int Port = BeamNetwork.ContainerPort, IPAddress? Address = null) =>
            new BeamReceiverSettings { Scope = BeamScope.Container, Port = Port, Address = Address };

        [Test]
        public void TheContainerScope_IsTheThirdScope_AndItsFixedPortIs8791_TheOneNumberEveryContractNames()
        {
            Assert.That(Enum.GetNames<BeamScope>(), Is.EqualTo(new[] { "ThisComputer", "LocalNetwork", "Container" }));
            Assert.That(BeamNetwork.ContainerPort, Is.EqualTo(8791));
            Assert.That(BeamNetwork.ContainerPort, Is.EqualTo(BeamNetwork.RecommendedPort));
            Assert.That(BeamContainerRules.ListenPort, Is.EqualTo(BeamNetwork.ContainerPort));
            Assert.That(BeamContainerRules.DefaultHostPort, Is.EqualTo(BeamNetwork.ContainerPort));
            // a person's default is unchanged: "This computer only" on the recommended port
            var Default = new BeamReceiverSettings();
            Assert.That((Default.Scope, Default.Address, Default.Port), Is.EqualTo((BeamScope.ThisComputer, (IPAddress?)null, 8791)));
            Assert.That(new BeamListenerOptions().InContainer, Is.False, "no host is a container unless it says so");
            Assert.That(new BeamApplication().InContainer, Is.False, "no application is a container's unless it says so");
        }

        [Test]
        public void TheWildcards_AreTheIPv4AndTheIPv6One_EachWhereTheSystemHasTheFamily_AndNoneWhereItHasNeither()
        {
            Assert.That(BeamAddresses.Wildcards(true, true), Is.EqualTo(new[] { IPAddress.Any, IPAddress.IPv6Any }));
            Assert.That(BeamAddresses.Wildcards(true, false), Is.EqualTo(new[] { IPAddress.Any }));
            Assert.That(BeamAddresses.Wildcards(false, true), Is.EqualTo(new[] { IPAddress.IPv6Any }));
            Assert.That(BeamAddresses.Wildcards(false, false), Is.Empty);
            Assert.That(BeamAddresses.Wildcards(), Is.EqualTo(BeamAddresses.Wildcards(Socket.OSSupportsIPv4, Socket.OSSupportsIPv6)));
            foreach (string Yes in new[] { "0.0.0.0", "::" })
            {
                Assert.That(BeamAddresses.IsWildcard(IPAddress.Parse(Yes)), Is.True, Yes);
            }
            foreach (string No in new[] { "127.0.0.1", "::1", "10.77.0.1", "0.0.0.1", "::ffff:0.0.0.0", "fd77::1", "255.255.255.255", "172.17.0.2" })
            {
                Assert.That(BeamAddresses.IsWildcard(IPAddress.Parse(No)), Is.False, No);
            }
            Assert.That(BeamAddresses.IsWildcard(new IPAddress(new byte[16], 3)), Is.False, "a zoned address is no wildcard");
        }

        [Test]
        public void InAContainer_TheScopeResolvesToTheWildcards_OnTheFixedPort()
        {
            Assert.That(BeamBinding.Resolve(Container(), NoLan, true, out IReadOnlyList<IPAddress> Addresses), Is.EqualTo(BeamProblem.None));
            Assert.That(Addresses, Is.EqualTo(BeamAddresses.Wildcards()));
            Assert.That(Addresses, Is.Not.Empty);
            // each family's wildcard alone, as a system with one family gives it
            Assert.That(BeamBinding.ResolveContainer(Container(), BeamAddresses.Wildcards(true, false), out Addresses), Is.EqualTo(BeamProblem.None));
            Assert.That(Addresses, Is.EqualTo(new[] { IPAddress.Any }));
            Assert.That(BeamBinding.ResolveContainer(Container(), BeamAddresses.Wildcards(false, true), out Addresses), Is.EqualTo(BeamProblem.None));
            Assert.That(Addresses, Is.EqualTo(new[] { IPAddress.IPv6Any }));
            // neither family: nothing to listen on, the start is refused
            Assert.That(BeamBinding.ResolveContainer(Container(), BeamAddresses.Wildcards(false, false), out Addresses), Is.EqualTo(BeamProblem.AddressUnavailable));
            Assert.That(Addresses, Is.Empty);
        }

        [Test]
        public void OutsideAContainer_TheContainerScopeIsRefused_AndNothingIsResolved()
        {
            Assert.That(BeamBinding.Resolve(Container(), NoLan, false, out IReadOnlyList<IPAddress> Addresses), Is.EqualTo(BeamProblem.AddressInvalid));
            Assert.That(Addresses, Is.Empty);
            // the native start's own overload never says container
            Assert.That(BeamBinding.Resolve(Container(), NoLan, out Addresses), Is.EqualTo(BeamProblem.AddressInvalid));
            Assert.That(Addresses, Is.Empty);
            // and the application's one activity refuses it before a listener exists: nothing was bound
            using var Shield = new ContainerPortShield();
            using var Activity = new BeamActivity();
            (BeamListener? L, BeamProblem Problem) = Activity.StartReceiver(Container(), Received);
            Assert.That((L, Problem), Is.EqualTo(((BeamListener?)null, BeamProblem.AddressInvalid)));
            (L, Problem) = Activity.StartReceiver(Container(), Received, new BeamListenerOptions { InContainer = false });
            Assert.That((L, Problem), Is.EqualTo(((BeamListener?)null, BeamProblem.AddressInvalid)));
            Assert.That(Activity.Busy, Is.False);
            Assert.That(Activity.CurrentReceiver, Is.Null);
        }

        [Test]
        public void NoCallerChoosesAContainersBind_AnAddressOrAnotherPortIsRefused()
        {
            foreach (string Given in new[] { "0.0.0.0", "::", "127.0.0.1", "10.77.0.1", "172.17.0.2", "fd77::1" })
            {
                Assert.That(BeamBinding.Resolve(Container(Address: IPAddress.Parse(Given)), NoLan, true, out IReadOnlyList<IPAddress> Addresses), Is.EqualTo(BeamProblem.AddressInvalid), Given);
                Assert.That(Addresses, Is.Empty, Given);
            }
            foreach (int Port in new[] { 1024, 8790, 8792, 18791, 65535 })
            {
                Assert.That(BeamBinding.Resolve(Container(Port), NoLan, true, out IReadOnlyList<IPAddress> Addresses), Is.EqualTo(BeamProblem.PortInvalid), Port.ToString());
                Assert.That(Addresses, Is.Empty);
            }
            foreach (int Port in new[] { 0, 1023, 65536, -1 })
            {
                Assert.That(BeamBinding.Resolve(Container(Port), NoLan, true, out _), Is.EqualTo(BeamProblem.PortInvalid), Port.ToString());
            }
            // the helper judges the scope itself
            Assert.That(BeamBinding.ResolveContainer(new BeamReceiverSettings(), BeamAddresses.Wildcards(true, true), out _), Is.EqualTo(BeamProblem.AddressInvalid));
        }

        [Test]
        public void InAContainer_TheTwoNativeScopesAreRefused_AndOnANativeHostTheyResolveAsBefore()
        {
            IPAddress Lan = IPAddress.Parse("10.98.76.54");
            Func<IReadOnlyList<BeamLocalAddress>> OneLan = () => new[] { new BeamLocalAddress(Lan, "test0") };
            Assert.That(BeamBinding.Resolve(new BeamReceiverSettings(), OneLan, true, out IReadOnlyList<IPAddress> Addresses), Is.EqualTo(BeamProblem.AddressInvalid));
            Assert.That(Addresses, Is.Empty);
            Assert.That(BeamBinding.Resolve(new BeamReceiverSettings { Scope = BeamScope.LocalNetwork, Address = Lan, Port = 9000 }, OneLan, true, out Addresses), Is.EqualTo(BeamProblem.AddressInvalid));
            Assert.That(Addresses, Is.Empty);
            // native, unchanged: both overloads give the same
            Assert.That(BeamBinding.Resolve(new BeamReceiverSettings(), OneLan, out Addresses), Is.EqualTo(BeamProblem.None));
            Assert.That(Addresses, Is.EqualTo(BeamAddresses.Loopback()));
            Assert.That(BeamBinding.Resolve(new BeamReceiverSettings(), OneLan, false, out Addresses), Is.EqualTo(BeamProblem.None));
            Assert.That(Addresses, Is.EqualTo(BeamAddresses.Loopback()));
            Assert.That(BeamBinding.Resolve(new BeamReceiverSettings { Scope = BeamScope.LocalNetwork, Address = Lan, Port = 9000 }, OneLan, out Addresses), Is.EqualTo(BeamProblem.None));
            Assert.That(Addresses, Is.EqualTo(new[] { Lan }));
            Assert.That(BeamBinding.Resolve(new BeamReceiverSettings { Scope = BeamScope.LocalNetwork, Address = Lan, Port = 9000 }, OneLan, false, out Addresses), Is.EqualTo(BeamProblem.None));
            Assert.That(Addresses, Is.EqualTo(new[] { Lan }));
        }

        [Test]
        public void AWildcard_IsStillRefused_ForEveryNativeScope_WhoeverAsks_AlsoByAHostThatSaysContainer()
        {
            foreach (IPAddress Wildcard in new[] { IPAddress.Any, IPAddress.IPv6Any })
            {
                Assert.That(BeamAddresses.CheckListenAddress(Wildcard), Is.EqualTo(BeamProblem.AddressInvalid));
                Assert.That(BeamAddresses.CheckSendAddress(Wildcard), Is.EqualTo(BeamProblem.AddressInvalid));
                foreach (bool Says in new[] { false, true })
                {
                    Assert.That(BeamBinding.Resolve(new BeamReceiverSettings { Scope = BeamScope.LocalNetwork, Address = Wildcard, Port = 9000 }, () => new[] { new BeamLocalAddress(Wildcard, "any") }, Says, out IReadOnlyList<IPAddress> Addresses),
                        Is.EqualTo(BeamProblem.AddressInvalid), Wildcard + " " + Says);
                    Assert.That(Addresses, Is.Empty);
                    Assert.That(BeamBinding.Resolve(new BeamReceiverSettings { Address = Wildcard }, NoLan, Says, out Addresses), Is.EqualTo(BeamProblem.AddressInvalid), Wildcard + " " + Says);
                    Assert.That(Addresses, Is.Empty);
                }
                // the listener itself, whoever asks: a native scope never takes a wildcard, with or without the host's word
                foreach (BeamScope Native in new[] { BeamScope.ThisComputer, BeamScope.LocalNetwork })
                {
                    Assert.Throws<ArgumentException>(() => new BeamListener(Native, new[] { Wildcard }, 0, Received), Native + " " + Wildcard);
                    Assert.Throws<ArgumentException>(() => new BeamListener(Native, new[] { Wildcard }, BeamNetwork.ContainerPort, Received), Native + " " + Wildcard);
                    Assert.Throws<ArgumentException>(() => new BeamListener(Native, new[] { Wildcard }, BeamNetwork.ContainerPort, Received, InContainer), Native + " " + Wildcard);
                    Assert.Throws<ArgumentException>(() => new BeamListener(Native, new[] { IPAddress.Loopback, Wildcard }, 0, Received), Native + " " + Wildcard);
                }
            }
            // a native scope's listener in a host that says container is refused whatever its address
            Assert.Throws<ArgumentException>(() => new BeamListener(BeamScope.ThisComputer, new[] { IPAddress.Loopback }, 0, Received, InContainer));
        }

        [Test]
        public void TheListener_TakesTheContainerScope_OnlyInAContainer_OnlyTheWildcards_OnlyOnItsPort()
        {
            // made, never started: a constructor binds nothing
            foreach (IPAddress[] Wildcards in new[] { new[] { IPAddress.Any, IPAddress.IPv6Any }, new[] { IPAddress.Any }, new[] { IPAddress.IPv6Any } })
            {
                using var Made = new BeamListener(BeamScope.Container, Wildcards, BeamNetwork.ContainerPort, Received, InContainer);
                BeamListenerStatus S = Made.Status();
                Assert.That((S.State, S.Scope, S.Listens, S.Endpoints.Count), Is.EqualTo((BeamListenerState.Off, BeamScope.Container, false, 0)));
            }
            IPAddress[] Both = { IPAddress.Any, IPAddress.IPv6Any };
            // not in a container: with the default options, and with options that say so
            Assert.Throws<ArgumentException>(() => new BeamListener(BeamScope.Container, Both, BeamNetwork.ContainerPort, Received));
            Assert.Throws<ArgumentException>(() => new BeamListener(BeamScope.Container, Both, BeamNetwork.ContainerPort, Received, new BeamListenerOptions { InContainer = false }));
            // any address but a wildcard
            foreach (string Wrong in new[] { "127.0.0.1", "::1", "10.77.0.1", "172.17.0.2", "fd77::1", "224.0.0.1", "255.255.255.255", "::ffff:0.0.0.0" })
            {
                Assert.Throws<ArgumentException>(() => new BeamListener(BeamScope.Container, new[] { IPAddress.Parse(Wrong) }, BeamNetwork.ContainerPort, Received, InContainer), Wrong);
                Assert.Throws<ArgumentException>(() => new BeamListener(BeamScope.Container, new[] { IPAddress.Any, IPAddress.Parse(Wrong) }, BeamNetwork.ContainerPort, Received, InContainer), Wrong);
            }
            // any port but the fixed one, the tests' 0 included
            foreach (int Port in new[] { 0, 1024, 8790, 8792, 18791, 65535 })
            {
                Assert.Throws<ArgumentException>(() => new BeamListener(BeamScope.Container, Both, Port, Received, InContainer), Port.ToString());
            }
            // one wildcard of each family at most; none, or three, as for every scope
            Assert.Throws<ArgumentException>(() => new BeamListener(BeamScope.Container, new[] { IPAddress.Any, IPAddress.Any }, BeamNetwork.ContainerPort, Received, InContainer));
            Assert.Throws<ArgumentException>(() => new BeamListener(BeamScope.Container, new[] { IPAddress.IPv6Any, IPAddress.IPv6Any }, BeamNetwork.ContainerPort, Received, InContainer));
            Assert.Throws<ArgumentException>(() => new BeamListener(BeamScope.Container, Array.Empty<IPAddress>(), BeamNetwork.ContainerPort, Received, InContainer));
            Assert.Throws<ArgumentException>(() => new BeamListener(BeamScope.Container, new[] { IPAddress.Any, IPAddress.IPv6Any, IPAddress.Any }, BeamNetwork.ContainerPort, Received, InContainer));
        }

        [Test]
        public void TheLimitsOfAReceiverStart_AreTheProtocolsOwn_WhateverTheScope()
        {
            // the numbers the container scope keeps (D188 (14)): none is a scope's own
            Assert.That(BeamProtocol.ReceiverLifetime, Is.EqualTo(TimeSpan.FromMinutes(10)));
            Assert.That(BeamProtocol.FailedProofPause, Is.EqualTo(TimeSpan.FromSeconds(1)));
            Assert.That(BeamProtocol.MaxFailedProofs, Is.EqualTo(5));
            Assert.That(BeamProtocol.MaxConnections, Is.EqualTo(20));
            Assert.That(BeamProtocol.MaxPackageBytes, Is.EqualTo(1_048_576u));
            Assert.That(BeamNetwork.Backlog, Is.EqualTo(4));
            Assert.That(BeamProtocol.Version, Is.EqualTo((ushort)1));
            // the pairing code: twelve characters of thirty, one start's, whatever the scope
            Assert.That((BeamCode.Alphabet.Length, BeamCode.Length), Is.EqualTo((30, 12)));
            // the listener reads no limit from its scope: the only places its source names the container scope are its guard and
            // the family it may leave out
            string Listener = File.ReadAllText(BeamTesting.NetworkSources().Single(F => Path.GetFileName(F) == "BeamListener.cs"));
            string Code = System.Text.RegularExpressions.Regex.Replace(Listener, @"//[^\n]*", "");
            Assert.That(Code.Split("BeamScope.Container").Length - 1, Is.EqualTo(1));
            Assert.That(Code, Does.Contain("bool Container = Scope == BeamScope.Container;"));
            Assert.That(Code.Split("BeamScope.").Length - 1, Is.EqualTo(2), "the scope decides the guard and the family left out, nothing else");
            Assert.That(Code, Does.Contain("if (Scope != BeamScope.LocalNetwork && ex.SocketErrorCode is SocketError.AddressNotAvailable or SocketError.AddressFamilyNotSupported or SocketError.ProtocolFamilyNotSupported)"));
            // every IPv6 listening socket is IPv6-only, the container's wildcard included: the one place that makes a listening socket
            Assert.That(Code.Split("new Socket(").Length - 1, Is.EqualTo(1));
            Assert.That(Code, Does.Contain("if (Address.AddressFamily == AddressFamily.InterNetworkV6)").And.Contain("Listener.DualMode = false;"));
        }
    }
}
