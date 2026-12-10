using CampertronLibrary.function.Transfer.Beam.Network;

namespace CampertronLibrary.function.Transfer.Beam.Flow
{
    // Where the receiving Campertron is, as the person says it before a send (v0.6.1's Send correction, D189; ER-50): the one
    // shared answer to "Where is the receiving Campertron?" that every adapter asks, written once here (ER-37), never an adapter's
    // own flag.
    //  - This computer: a separate Campertron program on the computer that runs this one, receiving with "This computer only",
    //    which listens on this computer's loopback (BeamScope.ThisComputer: 127.0.0.1, and ::1 where the system has it). The send
    //    connects to 127.0.0.1, the address such a receiver always listens on where the system has IPv4. Never this Campertron
    //    itself: its one Beam activity (BeamActivity) refuses a send while it receives, so one Campertron never sends to itself.
    //    Not available in Campertron's container: there the loopback is the container's own network namespace, which reaches no
    //    Campertron of the computer that runs the container, and a container's receiver has no "This computer only" (D188 (6)).
    //  - Another computer: any receiver whose address the person can read on its screen (another computer of the network, or a
    //    receiver in a container, which shows the address and host port it was given): the address and the port it shows, as
    //    typed, judged by the network layer's own rules (one IP address, never a name; 1024 to 65535).
    // Nothing is looked for, resolved, probed or saved: this computer's own addresses are never offered as a destination, no name
    // is resolved, the network is not searched for receivers, and a destination lives only as long as the adapter's step; nothing
    // of it reaches the protocol, whose transcript holds no address or port.
    internal enum BeamDestinationKind
    {
        ThisComputer,
        AnotherComputer
    }

    // One destination the rules accepted: its kind, the IP address the send connects to and the port; made only by its Check,
    // so This computer is always 127.0.0.1 and Another computer always a typed address the rules took
    internal sealed class BeamSendDestination
    {
        private BeamSendDestination(BeamDestinationKind Kind, string Address, int Port)
        {
            this.Kind = Kind;
            this.Address = Address;
            this.Port = Port;
        }

        internal BeamDestinationKind Kind { get; }
        // the IP address the send connects to
        internal string Address { get; }
        internal int Port { get; }
        // the review's line: the destination's kind, its address and its port
        internal string Review => BeamFlowWording.DestinationReview(Kind, Address, Port);
        public override string ToString() => Kind.ToString();

        // The person's answers judged (D189): the kind (none chosen, or one this application does not offer, is a problem), then
        // for Another computer the address as typed, and for either the port as typed (empty is not the recommended port here: an
        // adapter starts the field with it). Every problem is said at once; a destination only when there is none. Nothing is
        // resolved or probed, and this computer's own addresses are not read.
        internal static (BeamSendDestination? Destination, BeamDestinationProblems Problems) Check(BeamApplication App, BeamDestinationKind? Kind, string? AddressText, string? PortText) =>
            Check((App ?? throw new ArgumentNullException(nameof(App))).InContainer, Kind, AddressText, PortText);

        // the same, for an adapter that knows its application's container word before its Beam is made (the web UI's host and the
        // desktop GUI, which make their Beam only to send or receive): InContainer is the word its Beam is, or will be, given
        internal static (BeamSendDestination? Destination, BeamDestinationProblems Problems) Check(bool InContainer, BeamDestinationKind? Kind, string? AddressText, string? PortText)
        {
            string? KindProblem = Kind == null ? BeamFlowWording.DestinationNotChosen : BeamSendDestinations.Unavailable(InContainer, Kind.Value);
            string? AddressProblem = Kind == BeamDestinationKind.AnotherComputer ? BeamFlowRules.CheckSendAddress(AddressText) : null;
            string? PortProblem = Kind == null ? null : BeamFlowRules.CheckPort(PortText, true, out _);
            var Problems = new BeamDestinationProblems { Kind = KindProblem, Address = AddressProblem, Port = PortProblem };
            if (Problems.Any)
            {
                return (null, Problems);
            }
            BeamFlowRules.CheckPort(PortText, true, out int Port);
            string Address = Kind == BeamDestinationKind.ThisComputer ? BeamSendDestinations.ThisComputerAddress : AddressText!.Trim();
            return (new BeamSendDestination(Kind!.Value, Address, Port), Problems);
        }
    }

    // The answers' problems, each in the shared rules' fixed words (never the text typed), null where an answer can be used
    internal sealed class BeamDestinationProblems
    {
        internal string? Kind { get; init; }
        internal string? Address { get; init; }
        internal string? Port { get; init; }
        internal bool Any => Kind != null || Address != null || Port != null;
    }

    // The destination's rules (D189): the kinds in their order, which of them an application offers, and an adapter's value read
    internal static class BeamSendDestinations
    {
        // the address a "This computer" send connects to: the IPv4 loopback, where a "This computer only" receiver listens
        internal const string ThisComputerAddress = "127.0.0.1";

        // the kinds in the order every adapter shows them
        internal static readonly IReadOnlyList<BeamDestinationKind> Kinds = Array.AsReadOnly(new[] { BeamDestinationKind.ThisComputer, BeamDestinationKind.AnotherComputer });

        // whether an application may send to "This computer": a native one only (a container's loopback is its own)
        internal static bool Offers(BeamApplication App, BeamDestinationKind Kind) => Offers((App ?? throw new ArgumentNullException(nameof(App))).InContainer, Kind);
        internal static bool Offers(bool InContainer, BeamDestinationKind Kind) => Kind == BeamDestinationKind.AnotherComputer || !InContainer;

        // why a kind can't be chosen in this application, or null when it can
        internal static string? Unavailable(BeamApplication App, BeamDestinationKind Kind) => Unavailable((App ?? throw new ArgumentNullException(nameof(App))).InContainer, Kind);
        internal static string? Unavailable(bool InContainer, BeamDestinationKind Kind) => Offers(InContainer, Kind) ? null : BeamFlowWording.DestinationThisComputerUnavailable;

        // a kind as an adapter's answer gives it (its own value for it), or null for anything else
        internal static BeamDestinationKind? Parse(string? Value, string ThisComputerValue, string AnotherComputerValue) =>
            string.Equals(Value, ThisComputerValue, StringComparison.Ordinal) ? BeamDestinationKind.ThisComputer
            : string.Equals(Value, AnotherComputerValue, StringComparison.Ordinal) ? BeamDestinationKind.AnotherComputer
            : null;

        // the port a destination's field starts with: the recommended one
        internal static string StartingPort => BeamNetwork.RecommendedPort.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
