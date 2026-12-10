using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Transfer.Beam;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronLibrary.function.Transfer.Beam.Network;
using CampertronUnitTests.function.Beam.Network;
using static CampertronUnitTests.function.Beam.BeamTesting;

namespace CampertronUnitTests.function.Beam.Flow
{
    // The advertised endpoint of a container's receive (v0.6.1, D188; ER-50): the address a person types at the sender and the
    // host port, each a value of one receive; the default an adapter may propose for the address; the guards that keep a
    // container's receive in a container and the native scopes out of it; and what a view shows, which is never where a
    // container's listener is bound. Rules, words and sources only, with a given list of the container's subnets: no test here
    // opens a socket, resolves a name or reads this computer's interfaces.
    public class BeamAdvertisedTests
    {
        // a bridge container's interface (Docker's default bridge), a second network, and their IPv6 addresses, one twice
        private static IReadOnlyList<BeamAttachedSubnet> Bridge() => new[]
        {
            new BeamAttachedSubnet(IPAddress.Parse("172.17.0.2"), 16),
            new BeamAttachedSubnet(IPAddress.Parse("10.88.0.5"), 24),
            new BeamAttachedSubnet(IPAddress.Parse("fd00:17::2"), 64),
            new BeamAttachedSubnet(IPAddress.Parse("fe80::42:acff:fe11:2"), 64),
            new BeamAttachedSubnet(IPAddress.Parse("172.17.0.2"), 16)
        };

        private static BeamApplication InContainer(Func<IReadOnlyList<BeamAttachedSubnet>?>? Subnets = null) => new BeamApplication(InContainer: true, Subnets: Subnets ?? Bridge);
        private static BeamApplication Native() => new BeamApplication(Subnets: Bridge);

        // ---- the default an adapter proposes ----

        [TestCase("192.168.1.20", "192.168.1.20")]
        [TestCase("10.0.0.5", "10.0.0.5")]
        [TestCase("172.20.3.4", "172.20.3.4")]
        [TestCase(" 192.168.1.20 ", "192.168.1.20")]
        [TestCase("fd12:3456::10", "fd12:3456::10")]
        [TestCase("FD12:3456:0:0:0:0:0:10", "fd12:3456::10")]
        public void APrivateAddressOutsideTheContainersSubnets_IsOffered_InItsPlainForm(string Proposed, string Offered)
        {
            using BeamApplication App = InContainer();
            BeamHostCandidate Candidate = BeamContainerRules.Candidate(App, Proposed);
            Assert.That((Candidate.State, Candidate.Host, Candidate.Offered), Is.EqualTo((BeamHostCandidateState.Accepted, Offered, true)));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("\t")]
        public void NothingProposed_IsNoCandidate(string? Proposed)
        {
            using BeamApplication App = InContainer();
            BeamHostCandidate Candidate = BeamContainerRules.Candidate(App, Proposed);
            Assert.That((Candidate.State, Candidate.Host, Candidate.Offered), Is.EqualTo((BeamHostCandidateState.None, string.Empty, false)));
        }

        // a name is never resolved: it is not an address
        [TestCase("tower")]
        [TestCase("tower.local")]
        [TestCase("localhost")]
        [TestCase("unraid.example.com")]
        [TestCase("192.168.1.20.example.com")]
        // an address with something around it: an adapter hands in the address alone
        [TestCase("192.168.1.20:8791")]
        [TestCase("[fd12:3456::10]")]
        [TestCase("[fd12:3456::10]:8791")]
        [TestCase("192.168.1.20/24")]
        [TestCase("http://192.168.1.20")]
        // spellings read no other way
        [TestCase("192.168.01.20")]
        [TestCase("192.168.1")]
        [TestCase("0xc0.0xa8.1.20")]
        [TestCase("3232235796")]
        // wildcards, loopback, link-local
        [TestCase("0.0.0.0")]
        [TestCase("::")]
        [TestCase("127.0.0.1")]
        [TestCase("127.8.9.10")]
        [TestCase("::1")]
        [TestCase("169.254.1.1")]
        [TestCase("fe80::1")]
        // multicast, broadcast, reserved, documentation
        [TestCase("224.0.0.1")]
        [TestCase("239.255.255.250")]
        [TestCase("ff02::1")]
        [TestCase("255.255.255.255")]
        [TestCase("240.0.0.1")]
        [TestCase("0.1.2.3")]
        [TestCase("192.0.2.1")]
        [TestCase("198.51.100.7")]
        [TestCase("203.0.113.9")]
        [TestCase("2001:db8::1")]
        [TestCase("3fff::1")]
        // mapped, embedded, zoned
        [TestCase("::ffff:192.168.1.20")]
        [TestCase("::192.168.1.20")]
        [TestCase("fe80::1%eth0")]
        [TestCase("fd12:3456::10%1")]
        // not private-use: the public Internet and the shared address space
        [TestCase("8.8.8.8")]
        [TestCase("1.1.1.1")]
        [TestCase("100.64.0.1")]
        [TestCase("172.32.0.1")]
        [TestCase("2606:4700::1111")]
        // inside a subnet attached to the container: its own address, its gateway, a neighbour, on each network and family
        [TestCase("172.17.0.2")]
        [TestCase("172.17.0.1")]
        [TestCase("172.17.255.254")]
        [TestCase("10.88.0.1")]
        [TestCase("fd00:17::1")]
        [TestCase("fd00:17::2")]
        public void EverythingElseThatIsProposed_IsRejected_WithNothingInTheAnswer(string Proposed)
        {
            using BeamApplication App = InContainer();
            BeamHostCandidate Candidate = BeamContainerRules.Candidate(App, Proposed);
            Assert.That((Candidate.State, Candidate.Host, Candidate.Offered), Is.EqualTo((BeamHostCandidateState.Rejected, string.Empty, false)));
        }

        [Test]
        public void WhenTheInterfacesCantBeRead_NothingIsOffered_AndNothingIsThrown()
        {
            using (BeamApplication Unreadable = InContainer(() => null))
            {
                BeamHostCandidate Candidate = BeamContainerRules.Candidate(Unreadable, "192.168.1.20");
                Assert.That((Candidate.State, Candidate.Host, Candidate.Offered), Is.EqualTo((BeamHostCandidateState.InspectionUnavailable, string.Empty, false)));
                Assert.That(Unreadable.AttachedSubnets(), Is.Null);
                // what would be rejected anyway stays rejected; nothing proposed stays nothing
                Assert.That(BeamContainerRules.Candidate(Unreadable, "8.8.8.8").State, Is.EqualTo(BeamHostCandidateState.Rejected));
                Assert.That(BeamContainerRules.Candidate(Unreadable, "tower.local").State, Is.EqualTo(BeamHostCandidateState.Rejected));
                Assert.That(BeamContainerRules.Candidate(Unreadable, null).State, Is.EqualTo(BeamHostCandidateState.None));
            }
            // a list that can't be made, or that holds what can't be a subnet, counts as unread
            using (BeamApplication Failing = InContainer(() => throw new InvalidOperationException("no interfaces")))
            {
                BeamHostCandidate Candidate = null!;
                Assert.DoesNotThrow(() => Candidate = BeamContainerRules.Candidate(Failing, "192.168.1.20"));
                Assert.That((Candidate.State, Candidate.Host), Is.EqualTo((BeamHostCandidateState.InspectionUnavailable, string.Empty)));
            }
            using (BeamApplication Malformed = InContainer(() => new[] { new BeamAttachedSubnet(IPAddress.Parse("172.17.0.2"), 99) }))
            {
                Assert.That(BeamContainerRules.Candidate(Malformed, "192.168.1.20").State, Is.EqualTo(BeamHostCandidateState.InspectionUnavailable));
            }
        }

        [Test]
        public void ACandidatesRule_LooksAtEverySubnet_APrefixOfZeroHoldsItsWholeFamily_AndAFullOneItsOneAddress()
        {
            using (BeamApplication Whole = InContainer(() => new[] { new BeamAttachedSubnet(IPAddress.Parse("172.17.0.2"), 0) }))
            {
                Assert.That(BeamContainerRules.Candidate(Whole, "192.168.1.20").State, Is.EqualTo(BeamHostCandidateState.Rejected));
                Assert.That(BeamContainerRules.Candidate(Whole, "fd12:3456::10").State, Is.EqualTo(BeamHostCandidateState.Accepted), "the other family is not held by it");
            }
            using (BeamApplication One = InContainer(() => new[] { new BeamAttachedSubnet(IPAddress.Parse("192.168.1.20"), 32), new BeamAttachedSubnet(IPAddress.Parse("fd12:3456::10"), 128) }))
            {
                Assert.That(BeamContainerRules.Candidate(One, "192.168.1.20").State, Is.EqualTo(BeamHostCandidateState.Rejected));
                Assert.That(BeamContainerRules.Candidate(One, "192.168.1.21").State, Is.EqualTo(BeamHostCandidateState.Accepted));
                Assert.That(BeamContainerRules.Candidate(One, "fd12:3456::10").State, Is.EqualTo(BeamHostCandidateState.Rejected));
                Assert.That(BeamContainerRules.Candidate(One, "fd12:3456::11").State, Is.EqualTo(BeamHostCandidateState.Accepted));
            }
            using (BeamApplication None = InContainer(() => Array.Empty<BeamAttachedSubnet>()))
            {
                Assert.That(BeamContainerRules.Candidate(None, "172.17.0.1").State, Is.EqualTo(BeamHostCandidateState.Accepted), "a container without a network holds no subnet");
            }
        }

        [Test]
        public void OutsideAContainer_NothingIsEverOffered()
        {
            using BeamApplication App = Native();
            foreach (string Proposed in new[] { "192.168.1.20", "fd12:3456::10", "172.17.0.1", "tower.local" })
            {
                BeamHostCandidate Candidate = BeamContainerRules.Candidate(App, Proposed);
                Assert.That((Candidate.State, Candidate.Host, Candidate.Offered), Is.EqualTo((BeamHostCandidateState.None, string.Empty, false)), Proposed);
            }
        }

        [Test]
        public void TheAnswerToAProposal_HoldsNoAddressOfTheContainer_AndNoRejectedProposal()
        {
            // its whole contract: a state, the offered address, and whether it is offered
            string[] Members = typeof(BeamHostCandidate).GetMembers(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Where(M => M.MemberType is MemberTypes.Property or MemberTypes.Field).Select(M => M.Name).Where(N => !N.StartsWith('<')).OrderBy(N => N, StringComparer.Ordinal).ToArray();
            Assert.That(Members, Is.EqualTo(new[] { "Host", "Offered", "State" }));
            Assert.That(Enum.GetNames<BeamHostCandidateState>(), Is.EqualTo(new[] { "None", "Accepted", "Rejected", "InspectionUnavailable" }));
            using BeamApplication App = InContainer();
            foreach (string Proposed in new[] { "172.17.0.2", "172.17.0.1", "fd00:17::1", "8.8.8.8", "tower.local" })
            {
                BeamHostCandidate Candidate = BeamContainerRules.Candidate(App, Proposed);
                Assert.That(Candidate.Host, Is.Empty, Proposed);
                Assert.That(Candidate.ToString(), Is.EqualTo("Rejected"), Proposed);
            }
            // the typed address's judgment likewise: the person's own address, never the container's
            string[] Checked = typeof(BeamAdvertisedHost).GetMembers(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Where(M => M.MemberType is MemberTypes.Property or MemberTypes.Field).Select(M => M.Name).Where(N => !N.StartsWith('<')).OrderBy(N => N, StringComparer.Ordinal).ToArray();
            Assert.That(Checked, Is.EqualTo(new[] { "State", "Text", "Usable", "Warns", "Words" }));
            BeamAdvertisedHost Typed = BeamContainerRules.CheckHost(App, "172.17.0.9");
            Assert.That(Typed.Words, Does.Not.Contain("172.17").And.Not.Contain("/16").And.Not.Contain("fd00"));
            Assert.That(Typed.ToString(), Is.EqualTo("InContainerSubnet"));
        }

        // ---- the address a person types ----

        [TestCase("192.168.1.20", "192.168.1.20")]
        [TestCase(" 192.168.1.20\t", "192.168.1.20")]
        [TestCase("10.0.0.5", "10.0.0.5")]
        [TestCase("fd12:3456::10", "fd12:3456::10")]
        [TestCase("FD12:3456:0:0:0:0:0:10", "fd12:3456::10")]
        // a person may type what Campertron never offers: a public address, loopback for a sender on the computer that runs the
        // container, an IPv4 link-local address
        [TestCase("8.8.8.8", "8.8.8.8")]
        [TestCase("2606:4700::1111", "2606:4700::1111")]
        [TestCase("127.0.0.1", "127.0.0.1")]
        [TestCase("::1", "::1")]
        [TestCase("169.254.1.1", "169.254.1.1")]
        public void ATypedAddressOutsideTheContainersSubnets_IsAccepted_WithoutAWarning(string Typed, string Text)
        {
            using BeamApplication App = InContainer();
            BeamAdvertisedHost Host = BeamContainerRules.CheckHost(App, Typed);
            Assert.That((Host.State, Host.Text, Host.Usable, Host.Warns, Host.Words), Is.EqualTo((BeamAdvertisedHostState.Accepted, Text, true, false, (string?)null)));
        }

        [TestCase("172.17.0.2")]
        [TestCase("172.17.0.1")]
        [TestCase("172.17.200.9")]
        [TestCase("10.88.0.77")]
        [TestCase("fd00:17::1")]
        [TestCase("fd00:17::ffff")]
        public void ATypedAddressInsideAContainersSubnet_IsAccepted_OnlyWithTheFixedWarning(string Typed)
        {
            using BeamApplication App = InContainer();
            BeamAdvertisedHost Host = BeamContainerRules.CheckHost(App, Typed);
            Assert.That((Host.State, Host.Text, Host.Usable, Host.Warns), Is.EqualTo((BeamAdvertisedHostState.InContainerSubnet, IPAddress.Parse(Typed).ToString(), true, true)));
            Assert.That(Host.Words, Is.EqualTo(BeamFlowWording.ContainerSubnetWarning));
            Assert.That(BeamFlowWording.AdvertisedHostWarning(Host.State), Is.EqualTo(BeamFlowWording.ContainerSubnetWarning));
            // it is never the address Campertron offers
            Assert.That(BeamContainerRules.Candidate(App, Typed).Offered, Is.False);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("tower")]
        [TestCase("tower.local")]
        [TestCase("localhost")]
        [TestCase("192.168.1.20:8791")]
        [TestCase("[fd12:3456::10]")]
        [TestCase("192.168.01.20")]
        [TestCase("0.0.0.0")]
        [TestCase("::")]
        [TestCase("224.0.0.1")]
        [TestCase("ff02::1")]
        [TestCase("255.255.255.255")]
        [TestCase("240.0.0.1")]
        [TestCase("192.0.2.1")]
        [TestCase("2001:db8::1")]
        [TestCase("::ffff:192.168.1.20")]
        [TestCase("fe80::1")]
        [TestCase("fe80::1%eth0")]
        [TestCase("fd12:3456::10%1")]
        public void ATypedTextThatIsNotAnAddressASenderCanType_IsRefused(string? Typed)
        {
            using BeamApplication App = InContainer();
            BeamAdvertisedHost Host = BeamContainerRules.CheckHost(App, Typed);
            Assert.That((Host.State, Host.Text, Host.Usable, Host.Warns), Is.EqualTo((BeamAdvertisedHostState.Invalid, string.Empty, false, false)));
            Assert.That(Host.Words, Is.EqualTo(BeamFlowWording.ContainerAddressInvalid));
            (BeamAdvertisedEndpoint? Endpoint, string? Refusal) = BeamContainerRules.Endpoint(App, Typed, BeamContainerRules.DefaultHostPort);
            Assert.That((Endpoint, Refusal), Is.EqualTo(((BeamAdvertisedEndpoint?)null, BeamFlowWording.ContainerAddressInvalid)));
        }

        [Test]
        public void ATypedAddress_ThatCantBeCompared_IsAcceptedAsNotChecked_AndSaysSo()
        {
            using BeamApplication App = InContainer(() => null);
            foreach (string Typed in new[] { "192.168.1.20", "172.17.0.2", "fd12:3456::10" })
            {
                BeamAdvertisedHost Host = BeamContainerRules.CheckHost(App, Typed);
                Assert.That((Host.State, Host.Text, Host.Usable, Host.Warns, Host.Words), Is.EqualTo((BeamAdvertisedHostState.NotChecked, Typed, true, true, BeamFlowWording.ContainerAddressNotChecked)), Typed);
            }
            Assert.That(BeamContainerRules.CheckHost(App, "tower.local").State, Is.EqualTo(BeamAdvertisedHostState.Invalid), "what is no address stays refused");
            Assert.That(BeamFlowWording.AdvertisedHostWarning(BeamAdvertisedHostState.NotChecked), Is.EqualTo(BeamFlowWording.ContainerAddressNotChecked));
            Assert.That(BeamFlowWording.AdvertisedHostWarning(BeamAdvertisedHostState.Accepted), Is.Null);
            Assert.That(BeamFlowWording.AdvertisedHostWarning(BeamAdvertisedHostState.Invalid), Is.Null);
        }

        // ---- the host port ----

        [TestCase("8791", 8791)]
        [TestCase("1024", 1024)]
        [TestCase("65535", 65535)]
        [TestCase("18791", 18791)]
        [TestCase(" 8791 ", 8791)]
        public void AHostPortFrom1024To65535_IsAccepted(string Text, int Port)
        {
            Assert.That(BeamContainerRules.CheckHostPort(Text, out int Read), Is.Null);
            Assert.That(Read, Is.EqualTo(Port));
            Assert.That(BeamContainerRules.IsHostPort(Port), Is.True);
        }

        [TestCase("1023")]
        [TestCase("0")]
        [TestCase("65536")]
        [TestCase("80")]
        [TestCase("")]
        [TestCase(null)]
        [TestCase("-8791")]
        [TestCase("+8791")]
        [TestCase("8791.0")]
        [TestCase("87 91")]
        [TestCase("eight")]
        [TestCase("999999")]
        public void AnyOtherHostPort_IsRefused_InTheFixedSentence(string? Text)
        {
            Assert.That(BeamContainerRules.CheckHostPort(Text, out int Read), Is.EqualTo(BeamFlowWording.ContainerPortInvalid));
            Assert.That(Read, Is.EqualTo(0));
        }

        [Test]
        public void TheHostPortsRule_IsTheOneRuleOfEveryBeamPort_AndChangesNothingOfTheListenPort()
        {
            foreach (int Port in new[] { 1024, 8791, 18791, 65535 })
            {
                Assert.That(BeamContainerRules.IsHostPort(Port), Is.EqualTo(BeamNetwork.IsPort(Port)), Port.ToString());
                Assert.That(BeamContainerRules.IsHostPort(Port), Is.True);
            }
            foreach (int Port in new[] { int.MinValue, -1, 0, 1, 1023, 65536, 100_000, int.MaxValue })
            {
                Assert.That(BeamContainerRules.IsHostPort(Port), Is.False, Port.ToString());
                using BeamApplication App = InContainer();
                Assert.That(BeamContainerRules.Endpoint(App, "192.168.1.20", Port), Is.EqualTo(((BeamAdvertisedEndpoint?)null, BeamFlowWording.ContainerPortInvalid)), Port.ToString());
            }
            // another host port is another advertised port, and the same listen port
            using (BeamApplication App = InContainer())
            {
                (BeamAdvertisedEndpoint? Endpoint, string? Refusal) = BeamContainerRules.Endpoint(App, "192.168.1.20", 18791);
                Assert.That(Refusal, Is.Null);
                Assert.That((Endpoint!.Host, Endpoint.Port, Endpoint.HostState), Is.EqualTo(("192.168.1.20", 18791, BeamAdvertisedHostState.Accepted)));
                Assert.That(BeamContainerRules.ListenPort, Is.EqualTo(8791));
                Assert.That(BeamNetwork.ContainerPort, Is.EqualTo(8791));
            }
            // the start gives the listener the fixed port and no address, whatever is advertised: read from the source, since a
            // container's start binds a wildcard and so runs in an isolated namespace only
            string Flow = Code("Flow", "BeamReceiveFlow.cs");
            Assert.That(Flow, Does.Contain("return Begin(App, new BeamReceiverSettings { Scope = BeamScope.Container, Port = BeamNetwork.ContainerPort }, Endpoint, Changed);"));
            Assert.That(Flow.Split("BeamScope.Container").Length - 1, Is.EqualTo(4), "the start, and the view's three looks at the scope");
            Assert.That(Regex.IsMatch(Flow, @"Port\s*=\s*(HostPort|Endpoint\.Port|Advertised\.Port)"), Is.False, "the advertised port is never a bind's port");
        }

        // ---- the endpoint a receive starts with, and the guards ----

        [Test]
        public void TheEndpoint_IsJudgedByTheLibrary_WhateverAnAdapterJudged_AndCarriesTheWarningsState()
        {
            using BeamApplication App = InContainer();
            (BeamAdvertisedEndpoint? Plain, string? Refusal) = BeamContainerRules.Endpoint(App, " 192.168.1.20 ", 8791);
            Assert.That(Refusal, Is.Null);
            Assert.That((Plain!.Host, Plain.Port, Plain.HostState), Is.EqualTo(("192.168.1.20", 8791, BeamAdvertisedHostState.Accepted)));
            (BeamAdvertisedEndpoint? Warned, Refusal) = BeamContainerRules.Endpoint(App, "172.17.0.2", 8791);
            Assert.That(Refusal, Is.Null);
            Assert.That((Warned!.Host, Warned.Port, Warned.HostState), Is.EqualTo(("172.17.0.2", 8791, BeamAdvertisedHostState.InContainerSubnet)));
            using BeamApplication Unreadable = InContainer(() => null);
            (BeamAdvertisedEndpoint? Unchecked, Refusal) = BeamContainerRules.Endpoint(Unreadable, "192.168.1.20", 8791);
            Assert.That((Unchecked!.Host, Unchecked.HostState, Refusal), Is.EqualTo(("192.168.1.20", BeamAdvertisedHostState.NotChecked, (string?)null)));
        }

        [Test]
        public void OutsideAContainer_AContainersReceiveIsRefused_BeforeAnythingIsBound()
        {
            using var Shield = new ContainerPortShield();
            using BeamApplication App = Native();
            Assert.That(App.InContainer, Is.False);
            Assert.That(BeamContainerRules.Endpoint(App, "192.168.1.20", 8791), Is.EqualTo(((BeamAdvertisedEndpoint?)null, BeamFlowWording.ContainerOnly)));
            BeamAdvertisedHost Host = BeamContainerRules.CheckHost(App, "192.168.1.20");
            Assert.That((Host.State, Host.Text, Host.Words), Is.EqualTo((BeamAdvertisedHostState.Invalid, string.Empty, BeamFlowWording.ContainerOnly)));
            int Changes = 0;
            (BeamReceiveFlow? Flow, string? Refusal) = BeamReceiveFlow.StartInContainer(App, "192.168.1.20", 8791, () => Changes++);
            Assert.That((Flow, Refusal), Is.EqualTo(((BeamReceiveFlow?)null, BeamFlowWording.ContainerOnly)));
            Assert.That((App.Busy, App.Own.CurrentReceiver, Changes), Is.EqualTo((false, (BeamListener?)null, 0)), "no listener was made");
            // the default application, as the desktop GUI and every adapter makes it today, is never a container's
            using var Default = new BeamApplication();
            Assert.That(BeamReceiveFlow.StartInContainer(Default, "192.168.1.20", 8791), Is.EqualTo(((BeamReceiveFlow?)null, BeamFlowWording.ContainerOnly)));
            Assert.That(Default.Own.CurrentReceiver, Is.Null);
        }

        [Test]
        public void InAContainer_ARefusedEndpoint_StartsNothing_AndTheNativeScopesAreRefused_BeforeAnythingIsBound()
        {
            using var Shield = new ContainerPortShield();
            using BeamApplication App = InContainer();
            foreach ((string? Host, int Port, string Words) in new[]
            {
                ("tower.local", 8791, BeamFlowWording.ContainerAddressInvalid), ((string?)null, 8791, BeamFlowWording.ContainerAddressInvalid), ("0.0.0.0", 8791, BeamFlowWording.ContainerAddressInvalid),
                ("192.168.1.20", 1023, BeamFlowWording.ContainerPortInvalid), ("192.168.1.20", 65536, BeamFlowWording.ContainerPortInvalid), ("192.168.1.20", 0, BeamFlowWording.ContainerPortInvalid)
            })
            {
                Assert.That(BeamReceiveFlow.StartInContainer(App, Host, Port), Is.EqualTo(((BeamReceiveFlow?)null, Words)), Host + " " + Port);
                Assert.That((App.Busy, App.Own.CurrentReceiver), Is.EqualTo((false, (BeamListener?)null)));
            }
            // "This computer only" and "Local network": neither exists in a container
            int Free = BeamNet.FreePort(BeamNet.V4);
            Assert.That(BeamReceiveFlow.Start(App, false, null, Free), Is.EqualTo(((BeamReceiveFlow?)null, BeamFlowWording.ContainerScopeOnly)));
            Assert.That(BeamReceiveFlow.Start(App, true, new BeamReceiveAddress(IPAddress.Parse("10.98.76.54"), "test0"), Free), Is.EqualTo(((BeamReceiveFlow?)null, BeamFlowWording.ContainerScopeOnly)));
            Assert.That((App.Busy, App.Own.CurrentReceiver), Is.EqualTo((false, (BeamListener?)null)));
            Assert.That(BeamNet.CanBind(new IPEndPoint(BeamNet.V4, Free)), Is.True, "nothing was bound");
        }

        // ---- what a view shows ----

        [Test]
        public void AContainersView_ShowsTheAdvertisedEndpointOnly_NeverAWildcard_NeverAnAddressOfTheContainer()
        {
            var Advertised = new BeamAdvertisedEndpoint("192.168.1.20", 18791, BeamAdvertisedHostState.Accepted);
            // whatever the listener bound: the wildcards, or (if a defect bound them) the container's own addresses
            foreach (string[] Bound in new[] { new[] { "0.0.0.0", "::" }, new[] { "0.0.0.0" }, new[] { "::" }, new[] { "172.17.0.2", "fd00:17::2" }, new[] { "127.0.0.1", "::1" }, Array.Empty<string>() })
            {
                var Status = new BeamListenerStatus
                {
                    State = BeamListenerState.Listening, Scope = BeamScope.Container, Port = BeamNetwork.ContainerPort,
                    Endpoints = Bound.Select(B => new IPEndPoint(IPAddress.Parse(B), BeamNetwork.ContainerPort)).ToArray()
                };
                (IReadOnlyList<string> Addresses, int Port) = BeamReceiveFlow.Shown(Status, Advertised);
                Assert.That(Addresses, Is.EqualTo(new[] { "192.168.1.20" }), string.Join(",", Bound));
                Assert.That(Port, Is.EqualTo(18791));
                // and without an advertised endpoint nothing at all: a bound endpoint is never the fallback
                (Addresses, Port) = BeamReceiveFlow.Shown(Status, null);
                Assert.That((Addresses.Count, Port), Is.EqualTo((0, 0)), string.Join(",", Bound));
            }
        }

        [Test]
        public void ANativeView_ShowsTheListenersOwnEndpoints_AsBefore_AndIgnoresAnAdvertisedOne()
        {
            foreach (BeamScope Scope in new[] { BeamScope.ThisComputer, BeamScope.LocalNetwork })
            {
                string[] Bound = Scope == BeamScope.ThisComputer ? new[] { "127.0.0.1", "::1" } : new[] { "10.98.76.54" };
                var Status = new BeamListenerStatus { State = BeamListenerState.Listening, Scope = Scope, Port = 9000, Endpoints = Bound.Select(B => new IPEndPoint(IPAddress.Parse(B), 9000)).ToArray() };
                Assert.That(BeamReceiveFlow.Shown(Status, null), Is.EqualTo(((IReadOnlyList<string>)Bound, 9000)).Using<(IReadOnlyList<string>, int)>((X, Y) => X.Item1.SequenceEqual(Y.Item1) && X.Item2 == Y.Item2));
                (IReadOnlyList<string> Addresses, int Port) = BeamReceiveFlow.Shown(Status, new BeamAdvertisedEndpoint("192.168.1.20", 18791, BeamAdvertisedHostState.Accepted));
                Assert.That(Addresses, Is.EqualTo(Bound));
                Assert.That(Port, Is.EqualTo(9000));
            }
            // the view's contract: the address and port a person types at the sender, and the container's two additions
            string[] Fields = typeof(BeamReceiveView).GetProperties(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Select(P => P.Name).OrderBy(N => N, StringComparer.Ordinal).ToArray();
            Assert.That(Fields, Is.EqualTo(new[] { "Addresses", "AdvertisedHost", "AttemptsLeft", "CodeLive", "Container", "EndWords", "Ended", "FailedAttempts", "LocalNetwork", "OtherVersionAttempts", "Port", "State", "TimeLeft", "Version", "Words" }));
            Assert.That(Fields.Any(F => F.Contains("Bound") || F.Contains("Endpoint") || F.Contains("Subnet") || F.Contains("Interface")), Is.False);
            var Default = new BeamReceiveView();
            Assert.That((Default.Container, Default.AdvertisedHost, Default.LocalNetwork), Is.EqualTo((false, BeamAdvertisedHostState.Accepted, false)));
        }

        [Test]
        public void TheView_IsMadeFromWhatIsShown_AndTheFlowKeepsNoOtherWayToAnEndpoint()
        {
            string Flow = Code("Flow", "BeamReceiveFlow.cs");
            Assert.That(Flow, Does.Contain("(IReadOnlyList<string> Addresses, int Port) = Shown(S, Advertised);"));
            Assert.That(Flow, Does.Contain("Addresses = Addresses,").And.Contain("Port = Port,"));
            // the listener's endpoints and port are read in one place, the native branch of what is shown
            Assert.That(Flow.Split("S.Endpoints").Length - 1, Is.EqualTo(1));
            Assert.That(Flow.Split("S.Port").Length - 1, Is.EqualTo(1));
            Assert.That(Flow, Does.Contain("return (S.Endpoints.Select(E => E.Address.ToString()).ToList(), S.Port);"));
            Assert.That(Flow, Does.Contain("return Advertised == null ? (Array.Empty<string>(), 0) : (new[] { Advertised.Host }, Advertised.Port);"));
            // the flow hands out no endpoint of its listener
            MemberInfo[] Members = typeof(BeamReceiveFlow).GetMembers(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            Assert.That(Members.Where(M => M.MemberType is MemberTypes.Property or MemberTypes.Method).Select(M => M.Name).Where(N => N.Contains("Endpoint") || N.Contains("Bound") || N.Contains("Listener") && N != "Listener"), Is.Empty);
        }

        // ---- the shared words ----

        [Test]
        public void TheSharedWords_TellTheSixMeaningsApart_AndHoldNoAddressAndNoOtherNumber()
        {
            var Words = new Dictionary<string, string>
            {
                ["the address the sender types"] = BeamFlowWording.ContainerAddressField,
                ["its help"] = BeamFlowWording.ContainerAddressHelp,
                ["the mapped host port the sender types"] = BeamFlowWording.ContainerPortField,
                ["its help "] = BeamFlowWording.ContainerPortHelp,
                ["the container's own listener"] = BeamFlowWording.ContainerListens,
                ["the typed container-subnet warning"] = BeamFlowWording.ContainerSubnetWarning,
                ["the address not checked"] = BeamFlowWording.ContainerAddressNotChecked,
                ["an invalid address"] = BeamFlowWording.ContainerAddressInvalid,
                ["an invalid port"] = BeamFlowWording.ContainerPortInvalid,
                ["not in a container"] = BeamFlowWording.ContainerOnly,
                ["a native scope in a container"] = BeamFlowWording.ContainerScopeOnly,
                ["the container's port in use"] = BeamFlowWording.ContainerRefusal(BeamProblem.PortInUse),
                ["the container could not listen"] = BeamFlowWording.ContainerRefusal(BeamProblem.AddressUnavailable)
            };
            Assert.That(Words.Values.Distinct().Count(), Is.EqualTo(Words.Count), "each meaning has its own words");
            foreach ((string Meaning, string Text) in Words)
            {
                Assert.That(Text, Is.Not.Empty, Meaning);
                Assert.That(Text, Is.EqualTo(Text.Trim()), Meaning);
                Assert.That(Regex.IsMatch(Text, @"\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}|[0-9a-f]{1,4}::|docker0|eth0|bridge", RegexOptions.IgnoreCase), Is.False, Meaning + ": an address or an interface");
                // the only numbers: the ports' range and the container's port
                Assert.That(Regex.Matches(Text, @"\d+").Select(M => M.Value).Distinct().Except(new[] { "1024", "65535", "8791" }), Is.Empty, Meaning);
                Assert.That(Text, Does.Not.Contain("Choose another port").And.Not.Contain("one of this computer's own addresses"), Meaning + ": a container's port and addresses are not a person's to choose");
            }
            Assert.That(BeamFlowWording.ContainerAddressField, Is.Not.EqualTo(BeamFlowWording.ContainerPortField));
            Assert.That(BeamFlowWording.ContainerPortHelp, Does.Contain("1024").And.Contain("65535").And.Contain("8791"));
            Assert.That(BeamFlowWording.ContainerPortInvalid, Does.Contain("1024").And.Contain("65535"));
            Assert.That(BeamFlowWording.ContainerListens, Does.Contain("8791"));
            // every category that is not the container's own keeps the core's sentence
            foreach (BeamProblem Problem in new[] { BeamProblem.EncryptionUnavailable, BeamProblem.ActivityRunning, BeamProblem.ListenerFailed, BeamProblem.TooManyAttempts })
            {
                Assert.That(BeamFlowWording.ContainerRefusal(Problem), Is.EqualTo(BeamWording.ReceiverWords(BeamOutcome.Failed, Problem)), Problem.ToString());
            }
            foreach (BeamProblem Problem in new[] { BeamProblem.AddressInvalid, BeamProblem.AddressUnavailable, BeamProblem.PortInvalid, BeamProblem.PortNotPermitted })
            {
                Assert.That(BeamFlowWording.ContainerRefusal(Problem), Is.EqualTo("The receiver could not start listening inside the container."), Problem.ToString());
            }
            // the port's number is written once, in the network's constants: no word's source holds it
            Assert.That(Code("Flow", "BeamFlowWording.cs"), Does.Not.Contain("8791"));
            Assert.That(Code("Flow", "BeamAdvertised.cs"), Does.Not.Contain("8791"));
            Assert.That(Code("Flow", "BeamReceiveFlow.cs"), Does.Not.Contain("8791"));
            Assert.That(Code("Network", "BeamContainer.cs"), Does.Not.Contain("8791"));
            Assert.That(Code("Network", "BeamNetwork.cs").Split("8791").Length - 1, Is.EqualTo(1));
            Assert.That(Code("Network", "BeamListener.cs"), Does.Not.Contain("8791"));
        }

        // ---- nothing saved, configured, resolved or looked for; no toolkit ----

        private static string Code(string Folder, string Name) =>
            Regex.Replace(File.ReadAllText(Path.Join(RepositoryRoot(), "CampertronLibrary", "function", "Transfer", "Beam", Folder, Name)), @"//[^\n]*", "");

        private static IEnumerable<(string Name, string Text)> BeamCode() =>
            ProductSources().Select(F => (Path.GetRelativePath(RepositoryRoot(), F).Replace('\\', '/'), Regex.Replace(File.ReadAllText(F), @"//[^\n]*", "")));

        // no name resolved and nothing looked for on the network; no setting, file, environment value or command line; no web or
        // window toolkit (the web UI will hand in a text after its own checks, never a request)
        [TestCase("Dns")]
        [TestCase("GetHostAddresses")]
        [TestCase("GetHostEntry")]
        [TestCase("GetHostName")]
        [TestCase("new Ping")]
        [TestCase("PingReply")]
        [TestCase("Icmp")]
        [TestCase("TraceRoute")]
        [TestCase("HttpClient")]
        [TestCase("WebRequest")]
        [TestCase("Upnp")]
        [TestCase("Mdns")]
        [TestCase("GatewayAddresses")]
        [TestCase("docker.sock")]
        [TestCase("/proc/")]
        [TestCase("/sys/")]
        [TestCase("GetEnvironmentVariable")]
        [TestCase("Environment.")]
        [TestCase("GetCommandLineArgs")]
        [TestCase("DOTNET_RUNNING_IN_CONTAINER")]
        [TestCase("CAMPERTRON_")]
        [TestCase("Yaml.")]
        [TestCase("YamlDocument")]
        [TestCase("GeneralConfig")]
        [TestCase("WebConfig")]
        [TestCase("ConfigEditSession")]
        [TestCase("ConfigFileReplace")]
        [TestCase("AspNetCore")]
        [TestCase("HttpContext")]
        [TestCase("HttpRequest")]
        [TestCase("IHeaderDictionary")]
        [TestCase("Forwarded")]
        [TestCase("Avalonia")]
        [TestCase("Razor")]
        [TestCase("Load.InContainer")]
        public void TheContainersRules_HoldNoWordOf_ANamesLookup_AProbe_ASetting_AVariable_AnOption_OrAToolkit(string Word)
        {
            foreach (string Name in new[] { "Flow/BeamAdvertised.cs", "Flow/BeamApplication.cs", "Flow/BeamReceiveFlow.cs", "Flow/BeamFlowWording.cs", "Network/BeamContainer.cs", "Network/BeamNetwork.cs", "Network/BeamListener.cs", "Network/BeamActivity.cs" })
            {
                string[] Parts = Name.Split('/');
                Assert.That(Code(Parts[0], Parts[1]), Does.Not.Contain(Word), Name);
            }
        }

        // nothing is looked for on the network: the flow names no network interface, connection or echo request at all, and the
        // container's address rules read the interfaces and open nothing
        [Test]
        public void NothingIsProbed_TheFlowNamesNoConnection_AndTheAddressRulesOnlyReadTheInterfaces()
        {
            string[] Probes = { @"\bPing\b", @"\bPingReply\b", @"\bTcpClient\b", @"\bUdpClient\b", @"\bHttpClient\b", @"\bConnect(Async)?\s*\(", @"\bSend(Async|To|ToAsync)?\s*\(", @"\bPoll\s*\(", @"\bDns\b", @"\bGetHost\w*\s*\(", @"\bTraceroute\b", @"\bArp\b" };
            foreach (string Name in new[] { "Flow/BeamAdvertised.cs", "Flow/BeamApplication.cs", "Flow/BeamReceiveFlow.cs", "Flow/BeamFlowWording.cs", "Flow/BeamHandoff.cs", "Network/BeamContainer.cs" })
            {
                string[] Parts = Name.Split('/');
                string Text = Code(Parts[0], Parts[1]);
                foreach (string Probe in Probes)
                {
                    Assert.That(Regex.Matches(Text, Probe).Select(M => M.Value), Is.Empty, Name + ": " + Probe);
                }
                if (Parts[0] == "Flow")
                {
                    Assert.That(Text, Does.Not.Contain("NetworkInformation").And.Not.Contain("NetworkInterface").And.Not.Contain("Socket"), Name);
                }
            }
            // the one read of the interfaces is the network layer's, and it asks for addresses and prefix lengths only
            string Rules = Code("Network", "BeamContainer.cs");
            Assert.That(Rules.Split("NetworkInterface.GetAllNetworkInterfaces()").Length - 1, Is.EqualTo(1));
            Assert.That(Rules, Does.Contain("PrefixLength").And.Not.Contain("GatewayAddresses").And.Not.Contain("DnsAddresses").And.Not.Contain("DhcpServerAddresses").And.Not.Contain("GetPhysicalAddress"));
            Assert.That(Code("Flow", "BeamApplication.cs").Split("BeamContainerAddresses.AttachedSubnets()").Length - 1, Is.EqualTo(1), "read when asked, by the application, in one place");
        }

        [Test]
        public void TheAdvertisedEndpoint_IsSavedNowhere_AndNoSettingVariableOrOptionWasAdded()
        {
            string Root = RepositoryRoot();
            // no settings model, validation or settings writer knows it
            foreach (string Folder in new[] { Path.Join(Root, "CampertronLibrary", "class"), Path.Join(Root, "CampertronLibrary", "function", "Base"), Path.Join(Root, "CampertronLibrary", "function", "WebAccess") })
            {
                foreach (string Source in Directory.EnumerateFiles(Folder, "*.cs", SearchOption.AllDirectories))
                {
                    string Text = File.ReadAllText(Source);
                    Assert.That(Text, Does.Not.Contain("Advertis").IgnoreCase, Path.GetFileName(Source));
                    Assert.That(Regex.IsMatch(Text, @"\bbeam(Host|Port|Address|Advertised)\w*", RegexOptions.IgnoreCase), Is.False, Path.GetFileName(Source) + ": a Beam setting");
                }
            }
            // the settings files' models: no key of Beam at all
            foreach (Type Model in new[] { typeof(GeneralConfig), typeof(WebConfig) })
            {
                Assert.That(Model.GetProperties().Select(P => P.Name).Where(N => N.Contains("Beam", StringComparison.OrdinalIgnoreCase) || N.Contains("Advertis", StringComparison.OrdinalIgnoreCase)), Is.Empty, Model.Name);
            }
            // the command line: the product's arguments are the ones it had, and Beam's only one is the self-test's
            var Arguments = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string Project in new[] { "CampertronLibrary", "CampertronConsole", "CampertronGUI", "CampertronWeb" })
            {
                foreach (string Source in Directory.EnumerateFiles(Path.Join(Root, Project), "*.cs", SearchOption.AllDirectories).Where(F => !F.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) && !F.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar)))
                {
                    Arguments.UnionWith(Regex.Matches(File.ReadAllText(Source), @"""(--[a-z][a-z-]*)""").Select(M => M.Groups[1].Value));
                }
            }
            Assert.That(Arguments, Is.EqualTo(new[] { "--beam-selftest", "--classic", "--healthcheck", "--help", "--interactive", "--listen", "--monitor", "--port", "--smoke-test", "--transfer-selftest", "--version", "--web" }));
            // where Campertron runs is told by the start's own detection (Load.InContainer; the classic console's menu reads the
            // same two names for its screen): no other file reads .NET's variable, and Beam reads none at all
            var Detections = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string Project in new[] { "CampertronLibrary", "CampertronConsole", "CampertronGUI", "CampertronWeb" })
            {
                foreach (string Source in Directory.EnumerateFiles(Path.Join(Root, Project), "*.cs", SearchOption.AllDirectories).Where(F => !F.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) && !F.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar)))
                {
                    if (Regex.Replace(File.ReadAllText(Source), @"//[^\n]*", "").Contains("DOTNET_RUNNING_IN_CONTAINER"))
                    {
                        Detections.Add(Path.GetFileName(Source));
                    }
                }
            }
            Assert.That(Detections, Is.EqualTo(new[] { "Load.cs", "Menu.cs" }), "no second container detection");
            foreach ((string Name, string Text) in BeamCode())
            {
                Assert.That(Text, Does.Not.Contain("GetEnvironmentVariable").And.Not.Contain("InContainer()"), Name);
            }
            // the application's word is a constructor's value, false unless given
            ParameterInfo Says = typeof(BeamApplication).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Single().GetParameters().Single(P => P.Name == "InContainer");
            Assert.That((Says.ParameterType, Says.HasDefaultValue, Says.DefaultValue), Is.EqualTo((typeof(bool), true, (object)false)));
            Assert.That(typeof(BeamApplication).GetProperty("InContainer", BindingFlags.Instance | BindingFlags.NonPublic)!.CanWrite, Is.False);
        }

        [Test]
        public void TheLibrary_DependsOnNoWebAndNoWindowToolkit_ItsProjectAndItsAssemblySayTheSame()
        {
            string Project = File.ReadAllText(Path.Join(RepositoryRoot(), "CampertronLibrary", "CampertronLibrary.csproj"));
            foreach (string Word in new[] { "FrameworkReference", "AspNetCore", "Avalonia", "ProjectReference", "Microsoft.NET.Sdk.Web", "Microsoft.NET.Sdk.Razor" })
            {
                Assert.That(Project, Does.Not.Contain(Word), Word);
            }
            Assert.That(Regex.Matches(Project, @"<PackageReference Include=""([^""]+)""").Select(M => M.Groups[1].Value).OrderBy(N => N, StringComparer.Ordinal).ToArray(),
                Has.Length.EqualTo(4).And.None.Contains("Avalonia").And.None.Contains("AspNetCore"));
            string[] Referenced = typeof(BeamApplication).Assembly.GetReferencedAssemblies().Select(A => A.Name ?? "").ToArray();
            Assert.That(Referenced.Where(N => N.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal) || N.StartsWith("Avalonia", StringComparison.Ordinal) || N.StartsWith("Microsoft.Extensions.Hosting", StringComparison.Ordinal)), Is.Empty);
            foreach ((string Name, string Text) in BeamCode())
            {
                Assert.That(Text, Does.Not.Contain("AspNetCore").And.Not.Contain("Avalonia").And.Not.Contain("HttpContext").And.Not.Contain("IConsole").And.Not.Contain("InteractiveTerminal"), Name);
            }
        }

        // Since v0.6.1's adapters (record §GO; until then, §GN, no adapter said container): each application makes its Beam with
        // its host's word, the web UI and the interactive console by Load.InContainer's, the desktop GUI a fixed false; the two
        // start a container's receive in a container and the native one as before; the desktop GUI and everything else of the
        // applications name nothing of a container's receive
        [Test]
        public void TheAdaptersHandBeamTheirHostsWord_TheWebUiAndTheConsoleStartAContainersReceive_AndTheDesktopGuiNeverDoes()
        {
            string Root = RepositoryRoot();
            (string File, string Holds)[] Adapters =
            {
                ("CampertronLibrary/function/Interactive/InteractiveConsole.cs", "Beam ??= Seams.NewBeam?.Invoke() ?? new CampertronLibrary.function.Transfer.Beam.Flow.BeamApplication(InContainer: Load.InContainer());"),
                ("CampertronLibrary/function/Interactive/Transfer/InteractiveTransferOperation.cs", "internal Func<BeamApplication>? NewBeam { get; init; }"),
                ("CampertronLibrary/function/Interactive/Transfer/InteractiveBeam.cs", "BeamReceiveFlow.Start(App, LocalNetwork, Address, "),
                ("CampertronLibrary/function/Interactive/Transfer/InteractiveBeam.cs", "BeamReceiveFlow.StartInContainer(App, Host.Text, HostPort)"),
                ("CampertronGUI/ViewModels/TransferViewModel.Beam.cs", "private BeamApplication BeamApp => _Beam ??= (_Seams.NewBeam ?? (() => new BeamApplication(InContainer: false)))();"),
                ("CampertronGUI/ViewModels/TransferViewModel.Beam.cs", "BeamReceiveFlow.Start(BeamApp, ReceiveOnLocalNetwork, SelectedLocalAddress?.Address, Port, () => Post(RefreshReceiver));"),
                ("CampertronWeb/WebBeam.cs", "private BeamApplication AppLocked() => _App ??= new BeamApplication(_Settings.BeamTime,"),
                ("CampertronWeb/WebBeam.cs", "InContainer: _Settings.ContainerMode,"),
                ("CampertronWeb/WebBeam.cs", "BeamReceiveFlow.Start(AppLocked(), LocalNetwork, Address, Port);"),
                ("CampertronWeb/WebBeam.cs", "BeamReceiveFlow.StartInContainer(AppLocked(), Host, HostPort);")
            };
            foreach ((string Name, string Holds) in Adapters)
            {
                Assert.That(File.ReadAllText(Path.Join(Root, Name)), Does.Contain(Holds), Name);
            }
            // who may name a container's receive: the web UI's Beam, its page and its session, and the console's Beam; who may say
            // the host's word: the three places above. Nothing else of an application, and nothing of the desktop GUI but its false
            string[] Receive =
            {
                "CampertronWeb/WebBeam.cs", "CampertronWeb/WebTransfer.cs", "CampertronWeb/Pages/Transfer.cshtml", "CampertronWeb/Pages/Transfer.cshtml.cs",
                "CampertronLibrary/function/Interactive/Transfer/InteractiveBeam.cs"
            };
            string[] Word_ = { "CampertronWeb/WebBeam.cs", "CampertronLibrary/function/Interactive/InteractiveConsole.cs", "CampertronGUI/ViewModels/TransferViewModel.Beam.cs" };
            var Named = new List<string>();
            foreach (string Project in new[] { "CampertronConsole", "CampertronGUI", "CampertronWeb", Path.Join("CampertronLibrary", "function", "Interactive"), Path.Join("CampertronLibrary", "function", "Forms") })
            {
                foreach (string Source in Directory.EnumerateFiles(Path.Join(Root, Project), "*", SearchOption.AllDirectories)
                    .Where(F => (F.EndsWith(".cs") || F.EndsWith(".cshtml") || F.EndsWith(".axaml")) && !F.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar) && !F.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar)))
                {
                    string Relative = Path.GetRelativePath(Root, Source).Replace('\\', '/');
                    string Text = File.ReadAllText(Source);
                    if (!Receive.Contains(Relative))
                    {
                        foreach (string Word in new[] { "StartInContainer", "BeamContainerRules", "BeamAdvertised", "BeamHostCandidate", "BeamAttachedSubnet", "ContainerAddressField", "ContainerPortField", "ContainerSubnetWarning" })
                        {
                            Assert.That(Text, Does.Not.Contain(Word), Relative + ": " + Word);
                        }
                    }
                    else
                    {
                        Named.Add(Relative);
                    }
                    if (!Word_.Contains(Relative))
                    {
                        Assert.That(Text, Does.Not.Contain("InContainer: "), Relative + ": the host's word is said in three places only");
                    }
                    Assert.That(Text, Does.Not.Contain("DOTNET_RUNNING_IN_CONTAINER"), Relative + ": no second container detection");
                }
            }
            Assert.That(Named.OrderBy(N => N, StringComparer.Ordinal), Is.EqualTo(Receive.OrderBy(N => N, StringComparer.Ordinal)), "each named file exists");
            // the desktop GUI's one word is false, and it has no call of a container's receive
            string Desktop = File.ReadAllText(Path.Join(Root, "CampertronGUI", "ViewModels", "TransferViewModel.Beam.cs"));
            Assert.That(Desktop, Does.Not.Contain("InContainer: true").And.Not.Contain("Load.InContainer"));
        }
    }
}
