using System.Net;
using CampertronLibrary.function.Transfer.Beam.Network;

namespace CampertronLibrary.function.Transfer.Beam.Flow
{
    // One subnet attached to an interface of the container, as an application's Beam is given them (D188): an address of the
    // interface and its prefix length. The system's, read when asked, unless a test gives a list; never saved and never shown.
    internal sealed class BeamAttachedSubnet
    {
        internal BeamAttachedSubnet(IPAddress Address, int PrefixLength)
        {
            Subnet = new BeamSubnet(Address, PrefixLength);
        }

        internal BeamSubnet Subnet { get; }
    }

    // How an address a person typed stands as a container receiver's advertised host
    internal enum BeamAdvertisedHostState
    {
        // not an address a sender can type (a name, a wildcard, a multicast, broadcast, reserved, documentation, mapped or zoned
        // address, an IPv6 link-local one): refused
        Invalid,
        Accepted,
        // inside a subnet attached to the container itself: accepted with a fixed warning, because a container with its own
        // address on the network (macvlan, ipvlan, host networking) makes it right; never offered by Campertron
        InContainerSubnet,
        // the container's interfaces could not be read, so the address could not be compared with them: accepted, and said
        NotChecked
    }

    // The judgment of a typed advertised host: its state, the address as a sender types it, and the state's fixed sentence.
    // It holds nothing of the container's interfaces.
    internal sealed class BeamAdvertisedHost
    {
        internal BeamAdvertisedHost(BeamAdvertisedHostState State, string Text, string? Words)
        {
            this.State = State;
            this.Text = Text;
            this.Words = Words;
        }

        internal BeamAdvertisedHostState State { get; }
        // the address in its plain form; empty when it was refused
        internal string Text { get; }
        // the refusal's or the warning's sentence; null for an address accepted without one
        internal string? Words { get; }
        internal bool Usable => State != BeamAdvertisedHostState.Invalid;
        internal bool Warns => State is BeamAdvertisedHostState.InContainerSubnet or BeamAdvertisedHostState.NotChecked;
        public override string ToString() => State.ToString();
    }

    // What became of an address an adapter proposed as the advertised host's default
    internal enum BeamHostCandidateState
    {
        // nothing was proposed, or this Campertron is not in a container
        None,
        Accepted,
        // proposed and not offered: a name or anything that is not one IP address, a wildcard, loopback, link-local, multicast,
        // broadcast, reserved, documentation, mapped or zoned address, an address that is not private-use, or one inside a
        // subnet attached to the container. Which of them is not said
        Rejected,
        // the container's interfaces could not be read: nothing is offered
        InspectionUnavailable
    }

    // The answer to a proposed default: the address only when it is offered. A rejected proposal and the container's own
    // addresses are in no field of it.
    internal sealed class BeamHostCandidate
    {
        internal BeamHostCandidate(BeamHostCandidateState State, string Host)
        {
            this.State = State;
            this.Host = Host;
        }

        internal BeamHostCandidateState State { get; }
        // the address to put into the editable field; empty unless it is offered
        internal string Host { get; }
        internal bool Offered => State == BeamHostCandidateState.Accepted;
        public override string ToString() => State.ToString();
    }

    // The advertised endpoint of one container receive (D188, ER-50): the address and the host port a person types at the
    // sender, each as the rules accepted it. Made by BeamContainerRules.Endpoint only; a value of that one receive, never saved.
    // It is never where the listener is bound.
    internal sealed class BeamAdvertisedEndpoint
    {
        internal BeamAdvertisedEndpoint(string Host, int Port, BeamAdvertisedHostState HostState)
        {
            this.Host = Host;
            this.Port = Port;
            this.HostState = HostState;
        }

        internal string Host { get; }
        internal int Port { get; }
        // Accepted, InContainerSubnet or NotChecked: the warning an adapter shows with it
        internal BeamAdvertisedHostState HostState { get; }
    }

    // The rules of a container's receive that every adapter uses (D188; written once here, ER-37): the advertised host as a
    // person types it, the advertised host port, a proposed default for the host, and the endpoint a receive starts with. No
    // name is resolved, nothing is looked for on the network, nothing is read from a request, a setting, the environment or a
    // command line, and nothing is saved: an adapter hands in texts and gets judgments.
    internal static class BeamContainerRules
    {
        // the port a container's receiver listens on inside the container: fixed
        internal const int ListenPort = BeamNetwork.ContainerPort;
        // the host port an adapter's field starts with: the same number, the mapping a template makes by default
        internal const int DefaultHostPort = BeamNetwork.ContainerPort;

        // An advertised host as a person types it: one IP address a sender can type, never a name. Inside a subnet attached to
        // the container it is accepted with the warning's state; when the interfaces can't be read it is accepted as not checked.
        internal static BeamAdvertisedHost CheckHost(BeamApplication App, string? Typed)
        {
            ArgumentNullException.ThrowIfNull(App);
            if (!App.InContainer)
            {
                return new BeamAdvertisedHost(BeamAdvertisedHostState.Invalid, string.Empty, BeamFlowWording.ContainerOnly);
            }
            if (!BeamAddresses.TryParse(Typed, out IPAddress? Address) || BeamContainerAddresses.CheckAdvertised(Address!) != BeamProblem.None)
            {
                return new BeamAdvertisedHost(BeamAdvertisedHostState.Invalid, string.Empty, BeamFlowWording.ContainerAddressInvalid);
            }
            IReadOnlyList<BeamSubnet>? Subnets = App.AttachedSubnets();
            if (Subnets == null)
            {
                return new BeamAdvertisedHost(BeamAdvertisedHostState.NotChecked, Address!.ToString(), BeamFlowWording.ContainerAddressNotChecked);
            }
            return BeamContainerAddresses.InAny(Subnets, Address!)
                ? new BeamAdvertisedHost(BeamAdvertisedHostState.InContainerSubnet, Address!.ToString(), BeamFlowWording.ContainerSubnetWarning)
                : new BeamAdvertisedHost(BeamAdvertisedHostState.Accepted, Address!.ToString(), null);
        }

        // the advertised host port: 1024 to 65535, the range of every Beam port (BeamNetwork.IsPort, the one rule)
        internal static bool IsHostPort(int Port) => BeamNetwork.IsPort(Port);

        // an advertised host port as a person types it: digits only, 1024 to 65535; null when it is one, else the fixed sentence
        internal static string? CheckHostPort(string? Text, out int Port) =>
            BeamFlowRules.CheckPort(Text, false, out Port) == null ? null : BeamFlowWording.ContainerPortInvalid;

        // A default for the advertised host that an adapter proposes (the web UI's, from the signed-in owner's own request after
        // its checks, D188 (7)): offered only when it is one IP address that is usable, private-use, neither loopback nor
        // link-local, and outside every subnet attached to the container; nothing is offered when the interfaces can't be read.
        // It fills an editable field and is no authority to bind. Never throws for a proposal.
        internal static BeamHostCandidate Candidate(BeamApplication App, string? Proposed)
        {
            ArgumentNullException.ThrowIfNull(App);
            if (!App.InContainer || string.IsNullOrWhiteSpace(Proposed))
            {
                return new BeamHostCandidate(BeamHostCandidateState.None, string.Empty);
            }
            if (!BeamAddresses.TryParse(Proposed, out IPAddress? Address) || !BeamContainerAddresses.MayBeOffered(Address!))
            {
                return new BeamHostCandidate(BeamHostCandidateState.Rejected, string.Empty);
            }
            IReadOnlyList<BeamSubnet>? Subnets = App.AttachedSubnets();
            if (Subnets == null)
            {
                return new BeamHostCandidate(BeamHostCandidateState.InspectionUnavailable, string.Empty);
            }
            return BeamContainerAddresses.InAny(Subnets, Address!)
                ? new BeamHostCandidate(BeamHostCandidateState.Rejected, string.Empty)
                : new BeamHostCandidate(BeamHostCandidateState.Accepted, Address!.ToString());
        }

        // The advertised endpoint a container's receive starts with, judged here whatever an adapter judged before: the endpoint,
        // or none and the refusal's fixed sentence (not in a container, an address a sender can't type, a port out of range).
        internal static (BeamAdvertisedEndpoint? Endpoint, string? Refusal) Endpoint(BeamApplication App, string? Host, int HostPort)
        {
            ArgumentNullException.ThrowIfNull(App);
            if (!App.InContainer)
            {
                return (null, BeamFlowWording.ContainerOnly);
            }
            BeamAdvertisedHost Checked = CheckHost(App, Host);
            if (!Checked.Usable)
            {
                return (null, Checked.Words);
            }
            if (!IsHostPort(HostPort))
            {
                return (null, BeamFlowWording.ContainerPortInvalid);
            }
            return (new BeamAdvertisedEndpoint(Checked.Text, HostPort, Checked.State), null);
        }
    }
}
