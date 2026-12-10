using System.Net;
using CampertronLibrary.function.Transfer.Beam.Network;

namespace CampertronLibrary.function.Transfer.Beam.Flow
{
    // One of this computer's own addresses a "Local network" receiver may listen on, as a person chooses it: its text and its
    // interface's name (BeamAddresses.LocalNetwork's, read when asked, never saved). The adapters name only this.
    internal sealed class BeamReceiveAddress
    {
        internal BeamReceiveAddress(IPAddress Address, string InterfaceName)
        {
            this.Address = Address ?? throw new ArgumentNullException(nameof(Address));
            this.InterfaceName = InterfaceName ?? string.Empty;
        }

        internal IPAddress Address { get; }
        internal string InterfaceName { get; }
        internal string Text => Address.ToString();
        public override string ToString() => Text + " (" + InterfaceName + ")";
    }

    // An application's Beam (v0.4.0's phase 22, D150; v0.4.0-beam.md §Roles, §Concurrency and coordination): its one Beam activity
    // (BeamActivity: at most one receiver or one send at a time, never both), and the clock and the address list its flows use.
    // An application keeps one for its whole life (the interactive console's session, the desktop GUI's window) and disposes it
    // at every end, which stops a receiver or a send and discards what either held. It starts nothing by itself: a receiver or a
    // send only by BeamReceiveFlow.Start or BeamSendFlow.Start, which an adapter calls after a person's action. The adapters name
    // only this layer (Beam/Flow), never the protocol core or the network layer.
    internal sealed class BeamApplication : IDisposable
    {
        private readonly BeamActivity Activity = new BeamActivity();
        private readonly Func<IReadOnlyList<BeamReceiveAddress>>? Addresses;
        private readonly Func<IReadOnlyList<BeamAttachedSubnet>?>? Subnets;

        // Time: the clock of the 10 minutes, the second's pause, every step's limits and a received package's 15 minutes (the
        // system's unless a test gives one). Addresses: this computer's own "Local network" addresses (the system's unless a test
        // gives a list). InContainer (D188): whether this Campertron runs in its container, the application's own word (its
        // start's detection, handed in here; Beam reads no environment): false unless it is given, so an application that does
        // not say so can never bind a wildcard. Subnets: the subnets attached to the container's interfaces (the system's unless
        // a test gives a list; null from it when they can't be read).
        internal BeamApplication(TimeProvider? Time = null, Func<IReadOnlyList<BeamReceiveAddress>>? Addresses = null, bool InContainer = false,
            Func<IReadOnlyList<BeamAttachedSubnet>?>? Subnets = null)
        {
            this.Time = Time ?? TimeProvider.System;
            this.Addresses = Addresses;
            this.InContainer = InContainer;
            this.Subnets = Subnets;
        }

        internal TimeProvider Time { get; }

        // whether this application's Beam is a container's (D188): then its one receive is the published-port one
        // (BeamReceiveFlow.StartInContainer), and the two native scopes are refused; otherwise the reverse
        internal bool InContainer { get; }

        // the subnets attached to the container's interfaces now, for the advertised host's rules; null when they can't be read
        // (a list that can't be made counts as that). They go into no view
        internal IReadOnlyList<BeamSubnet>? AttachedSubnets()
        {
            if (Subnets == null)
            {
                return BeamContainerAddresses.AttachedSubnets();
            }
            try
            {
                return Subnets()?.Select(S => S.Subnet).ToList();
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return null;
            }
        }

        // whether a receiver or a send of this application has not ended
        internal bool Busy => Activity.Busy;

        // this computer's own usable "Local network" addresses now, each with its interface's name; empty where there is none
        internal IReadOnlyList<BeamReceiveAddress> LocalNetworkAddresses() =>
            Addresses?.Invoke() ?? BeamAddresses.LocalNetwork().Select(A => new BeamReceiveAddress(A.Address, A.InterfaceName)).ToList();

        internal BeamActivity Own => Activity;

        internal Func<IReadOnlyList<BeamLocalAddress>> LocalAddressesForListener() =>
            () => LocalNetworkAddresses().Select(A => new BeamLocalAddress(A.Address, A.InterfaceName)).ToList();

        // every end of the application: a receiver or a send stops and what it held is discarded
        public void Dispose() => Activity.Dispose();
    }
}
