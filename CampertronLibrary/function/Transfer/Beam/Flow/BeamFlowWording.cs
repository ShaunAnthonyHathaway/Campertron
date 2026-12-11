using System.Globalization;
using CampertronLibrary.function.Transfer.Flow;

namespace CampertronLibrary.function.Transfer.Beam.Flow
{
    // The words of Beam's steps that every adapter shows (v0.4.0's phase 22, D150; written once here, as the transfer's steps'
    // words are, TransferFlowWording, ER-37). A refusal's or an end's own sentence is BeamWording's; a package's, a preview's and
    // an apply's are the transfer core's. Fixed words: never a code, a key, a value, a secret, a path or a system's text; an
    // address and a port only where they are this receiver's own or what the person typed and the rules accepted.
    internal static class BeamFlowWording
    {
        // ---- the names ----

        internal const string Send = "Send settings by Beam";
        internal const string Receive = "Receive settings by Beam";
        internal const string SendTitle = "Send settings by Beam";
        // what Beam is, beside Export and Import (the console's menu and the desktop card's description)
        internal const string Note = "Beam sends the settings you choose straight to another Campertron that is receiving, or receives them from one; settings that arrive change nothing until you confirm them here.";
        internal const string ReceiveTitle = "Receive settings by Beam";

        internal const string SendExplanation = "Beam sends the saved settings files and the search files you choose straight to another Campertron that is receiving, on this computer or on another computer of your network. You say where the receiving Campertron is and type what it shows: its port, for another computer its address, and its pairing code. Only what is saved is sent.";
        internal const string ReceiveExplanation = "Beam receives settings straight from another Campertron, for one transfer. The receiver shows an address, a port and a one-use pairing code to type at the sender; it stops by itself after one transfer or after 10 minutes. What arrives is shown here first, and nothing is changed until you confirm it here.";
        internal const string NeverSent = "Web.yaml (the web UI's settings), the record of notified openings, the campground data, backups and every other file are never sent.";
        internal const string SecretsExplanation = "Secrets (the SMTP password, ntfy's access token and ntfy's topic) are left out unless you choose each one. Settings with a secret are encrypted for this one transfer: no passphrase is needed.";
        // since phase 22b (D151) shared by both UIs: a send refused before its choices, and a stop under way
        internal const string SendUnsaved = "Save or discard your unsaved changes to the settings or search files first; nothing was sent.";
        internal const string NothingToSend = "There is nothing to send: the settings folder has no settings file and no search file.";
        internal const string StoppingReceiver = "Stopping the receiver.";
        internal const string StoppingSend = "Stopping the send.";
        internal const string DeliveryOnly = "The receiver decides: a receipt says only that the receiver has the settings. Whether they are applied is decided by the person at the receiver, and this Campertron is never told.";

        // ---- receiving: the choices ----

        internal const string ScopeQuestion = "Who may send to this receiver?";
        internal const string ThisComputerOnly = "This computer only";
        internal const string LocalNetwork = "Local network (one of this computer's addresses)";
        internal const string LocalNetworkNote = "A receiver on the local network can be reached by every device that can reach the address you choose. The pairing code protects it. A firewall on this computer may have to allow the port; Campertron changes no firewall.";
        internal const string NoLocalAddress = "This computer has no local network address that Beam can use now. Choose This computer only, or connect to a network first.";
        internal const string AddressQuestion = "Which of this computer's addresses?";
        internal static string AddressChoice(string Address, string Interface) => Interface.Length == 0 ? Address : Address + " (" + Interface + ")";
        internal static string PortHelp => "The port to listen on, from " + BeamFlowRules.LowestPort.ToString(CultureInfo.InvariantCulture) + " to " + BeamFlowRules.HighestPort.ToString(CultureInfo.InvariantCulture) + ". " + BeamFlowRules.RecommendedPort.ToString(CultureInfo.InvariantCulture) + " is recommended; any free port will do, and the sender types the same one.";
        internal const string StartQuestion = "Start the receiver now?";
        internal const string NotStarted = "The receiver was not started.";

        // ---- receiving in Campertron's container (D188; the words every adapter shows, ER-37: an adapter lays them out) ----

        // where Campertron listens, and how a sender reaches it: through the port the container publishes, on the computer that
        // runs the container
        internal static string ContainerListens => "Campertron runs in its container and listens there on port " + BeamContainerRules.ListenPort.ToString(CultureInfo.InvariantCulture) + ". A sender reaches it only through the host port that the container publishes for it, so the container must publish that port.";
        internal const string ContainerSenderConnects = "The sender connects to the computer that runs the container, not to the container itself. On Unraid that is the Unraid server's address on your network.";
        // the Beam port stays on the home network
        internal const string ContainerTrustedNetwork = "Keep the Beam port on your trusted home network. Never forward it from your router.";
        // the address a person types at the sender, and its field's help: the computer that runs the container, never the container
        internal const string ContainerAddressField = "The address the sender types";
        internal const string ContainerAddressHelp = "The IP address of the computer that runs Campertron's container, as another computer on your network reaches it; never a name, and not the container's own address.";
        // the mapped host port a person types at the sender
        internal const string ContainerPortField = "The host port the sender types";
        internal static string ContainerPortHelp => "The host port that is mapped to the container's Beam port, from " + BeamFlowRules.LowestPort.ToString(CultureInfo.InvariantCulture) + " to " + BeamFlowRules.HighestPort.ToString(CultureInfo.InvariantCulture) + ". It is " + BeamContainerRules.DefaultHostPort.ToString(CultureInfo.InvariantCulture) + " unless you mapped another host port; then type that one. Campertron can't see the mapping.";
        // a typed address inside a network of the container itself: accepted, with this
        internal const string ContainerSubnetWarning = "That address is on a network of the container itself, which other computers usually can't reach. Use it only if the container has its own address on your network.";
        // the container's networks could not be read, so a typed address could not be compared with them
        internal const string ContainerAddressNotChecked = "Campertron could not read the container's networks, so it could not check that address against them. It may not be an address that other computers can reach.";
        // the deliberate step after either of them: a page's check box and its refusal without it, a terminal's question
        internal const string ContainerUseAddressLabel = "Use this address anyway";
        internal const string ContainerUseAddressQuestion = "Use this address anyway?";
        internal const string ContainerAddressNotAccepted = "The receiver was not started. Check “" + ContainerUseAddressLabel + "” to use that address, or type another one.";
        internal const string ContainerAddressInvalid = "That is not an address a sender can type. Type the IP address of the computer that runs Campertron's container.";
        internal static string ContainerPortInvalid => "That is not a host port for Beam. Type the host port that is mapped to the container's Beam port, from " + BeamFlowRules.LowestPort.ToString(CultureInfo.InvariantCulture) + " to " + BeamFlowRules.HighestPort.ToString(CultureInfo.InvariantCulture) + ".";
        // what the sender will type, said before a terminal's receiver starts
        internal static string ContainerEndpoint(string Host, int Port) => "The sender will type the address " + Host + " and the port " + Port.ToString(CultureInfo.InvariantCulture) + ".";
        // the two guards: a container's receive asked for where Campertron is not in its container, and a native scope asked for in it
        internal const string ContainerOnly = "Receiving through a published port is only for Campertron in its container. The receiver was not started.";
        internal const string ContainerScopeOnly = "In its container Campertron receives only through the published Beam port. The receiver was not started.";

        // the warning that goes with a container receiver's advertised host; null when it has none
        internal static string? AdvertisedHostWarning(BeamAdvertisedHostState State) => State switch
        {
            BeamAdvertisedHostState.InContainerSubnet => ContainerSubnetWarning,
            BeamAdvertisedHostState.NotChecked => ContainerAddressNotChecked,
            _ => null
        };

        // why a container's receiver did not start, where the native sentence would tell a person to choose what a container
        // does not let them choose (its port and its addresses are fixed); every other category in the core's own sentence
        internal static string ContainerRefusal(BeamProblem Problem) => Problem switch
        {
            BeamProblem.PortInUse => "The container's Beam port is already in use inside the container, so the receiver was not started.",
            BeamProblem.AddressInvalid or BeamProblem.AddressUnavailable or BeamProblem.PortInvalid or BeamProblem.PortNotPermitted => "The receiver could not start listening inside the container.",
            _ => BeamWording.ReceiverWords(BeamOutcome.Failed, Problem)
        };

        // ---- receiving: while it is on ----

        internal const string ReceiverOn = "The receiver is on. Type these at the sender:";
        internal static string Where(bool LocalNetwork, IReadOnlyList<string> Addresses) =>
            (LocalNetwork ? "Address: " : "Address (this computer only): ") + string.Join(" or ", Addresses);
        // the same for a receiver's view: a container's receiver shows its advertised address alone, which is never "this computer only"
        internal static string Where(BeamReceiveView View) => Where(View.LocalNetwork || View.Container, View.Addresses);
        internal static string Port(int Port) => "Port: " + Port.ToString(CultureInfo.InvariantCulture);
        internal const string CodeLabel = "Pairing code";
        internal const string CodeNote = "The pairing code works once, for this receiver only. Give it only to the person who sends.";
        internal static string TimeLeft(TimeSpan Left)
        {
            int Minutes = (int)Math.Ceiling(Math.Max(0, Left.TotalMinutes));
            return Minutes <= 1
                ? "Less than a minute is left before the receiver stops by itself."
                : "The receiver stops by itself in " + Minutes.ToString(CultureInfo.InvariantCulture) + " minutes if no sender pairs.";
        }
        internal static string AttemptFailed(int Left) => Left == 1
            ? "A pairing attempt failed. 1 attempt is left before the receiver stops."
            : "A pairing attempt failed. " + Left.ToString(CultureInfo.InvariantCulture) + " attempts are left before the receiver stops.";
        // a sender of another version of Campertron tried and was refused (PT3's F-03; v0.4.0-beam.md §Error model): the core's own
        // sentence, written once there; nothing of the sender, its versions or the protocol
        internal static string OtherVersionTried => BeamWording.ReceiverWords(BeamOutcome.Refused, BeamProblem.NoCommonVersion);

        // the receiver's status while it is on, as a page or a window shows it whole (since PT3's F-03 and F-04, written once here
        // for the web UI's page and the desktop card's return to waiting): the state's sentence, then the failed attempts with
        // the attempts left, then another version's attempt, each once it happened; never the code
        internal static string ReceiveStatus(BeamReceiveView View)
        {
            string Text = View.Words;
            if (!View.Ended && View.FailedAttempts > 0)
            {
                Text += " " + AttemptFailed(View.AttemptsLeft);
            }
            if (!View.Ended && View.OtherVersionAttempts > 0)
            {
                Text += " " + OtherVersionTried;
            }
            return Text;
        }

        internal static string ReceiveState(BeamReceiveState State) => State switch
        {
            BeamReceiveState.Starting => "Starting the receiver.",
            BeamReceiveState.Listening => "Waiting for a sender.",
            BeamReceiveState.Pairing => "A sender is connecting.",
            BeamReceiveState.Receiving => "A sender paired: receiving the settings. The pairing code can't be used again.",
            BeamReceiveState.Checking => "Checking the settings that arrived.",
            BeamReceiveState.Stopping => "Stopping the receiver.",
            BeamReceiveState.Arrived => "The settings arrived.",
            BeamReceiveState.Refused => "The settings that arrived can't be used.",
            BeamReceiveState.Failed => "The transfer failed.",
            BeamReceiveState.Stopped => "The receiver stopped.",
            _ => "The receiver stopped by itself."
        };

        // ---- receiving: what arrived ----

        internal const string CameByBeam = "These settings came by Beam from another Campertron. Settings with a secret were encrypted for this one transfer; nothing about the sender is shown but the Campertron version that made them.";
        internal const string PackageExpired = "The settings that arrived were not used for 15 minutes, so they were discarded. Nothing was changed. Start a receiver again to receive them again.";
        internal const string NotForThisTransfer = "The settings that arrived can't be used: they are not a Campertron settings package made for this transfer, or they are damaged. Nothing was changed.";

        // a refusal of the shared reader, as a receiver shows it
        internal static string Refused(TransferFailure Failure) => Failure.Problem switch
        {
            TransferProblem.NotAPackage or TransferProblem.Damaged or TransferProblem.Unreadable or TransferProblem.WrongPassphraseOrChanged
                or TransferProblem.PassphraseEmpty or TransferProblem.PassphraseTooShort or TransferProblem.PassphraseTooLong
                or TransferProblem.PassphraseOnlySpaces or TransferProblem.PassphraseInvalid => NotForThisTransfer,
            _ => Failure.Message
        };

        // ---- sending: where the receiving Campertron is (v0.6.1's Send correction, D189; BeamSendDestination): the question,
        // its two choices in this order, their instructions, the fields and the review's line, written once here for every
        // adapter (ER-37); an adapter lays them out. The sender never looks for a receiver: the person says where it is and types
        // what it shows ----

        internal const string DestinationQuestion = "Where is the receiving Campertron?";
        internal const string DestinationThisComputer = "This computer";
        internal const string DestinationAnotherComputer = "Another computer";
        internal const string DestinationThisComputerHelp = "A separate Campertron program on the computer that runs this one, receiving with This computer only. A Campertron can't send to itself.";
        internal const string DestinationAnotherComputerHelp = "A Campertron that shows an address of your network, on another computer or in a container. You enter the address and port it shows.";
        // in Campertron's container the choice is shown and can't be taken: its loopback reaches the container alone
        internal const string DestinationThisComputerUnavailable = "This computer is not available in Campertron's container: there, this computer's own address reaches only the container. To send to a Campertron on the computer that runs the container, choose Another computer.";
        internal const string DestinationThisComputerInContainer = DestinationThisComputer + " (not available in Campertron's container)";
        internal const string DestinationNotChosen = "Choose where the receiving Campertron is: This computer or Another computer.";
        internal const string AnotherComputerInstruction = "On the receiving Campertron, open Receive settings by Beam. Enter the address and port shown there.";
        internal const string ThisComputerInstruction = "In the other Campertron on this computer, open Receive settings by Beam and choose This computer only. Enter the port shown there; this Campertron connects to 127.0.0.1.";
        internal const string ShownAddressField = "Address shown by the receiving Campertron";
        internal const string ShownAddressHelp = "An IP address, such as 192.168.1.20; never a name. Campertron doesn't search your network for receivers.";
        internal const string ShownPortField = "Port shown by the receiving Campertron";
        internal static string ShownPortHelp => "The Beam port it shows, from " + BeamFlowRules.LowestPort.ToString(CultureInfo.InvariantCulture) + " to " + BeamFlowRules.HighestPort.ToString(CultureInfo.InvariantCulture) + "; " + BeamFlowRules.RecommendedPort.ToString(CultureInfo.InvariantCulture) + " unless it shows another. Never a web UI's port.";
        internal static string DestinationName(BeamDestinationKind Kind) => Kind == BeamDestinationKind.ThisComputer ? DestinationThisComputer : DestinationAnotherComputer;
        // the review's line, before anything is sent: the destination's kind, then the receiving Campertron's address and port
        internal static string DestinationReview(BeamDestinationKind Kind, string Address, int Port) =>
            "Destination: " + DestinationName(Kind) + ". The receiving Campertron's address " + Address + ", port " + Port.ToString(CultureInfo.InvariantCulture) + ".";
        internal const string SendRoles = "This Campertron sends; the receiving Campertron shows what arrives. Nothing is sent until you confirm.";

        // ---- sending ----

        internal const string CodeQuestion = "The pairing code the receiver shows";
        internal static string SendSummary(string Address, int Port, int Files) =>
            "Send " + Count(Files, "settings or search file", "settings and search files") + " to " + Address + ", port " + Port.ToString(CultureInfo.InvariantCulture) + ".";
        internal static string SendSecrets(IReadOnlyList<string> Words) => "And these secrets, encrypted for this transfer: " + string.Join(", ", Words) + ".";
        internal const string SendNoSecret = "No secret is sent. The settings travel encrypted on the way.";
        internal const string SendQuestion = "Send these settings now?";
        internal const string NothingSent = "Nothing was sent.";

        // ---- the fields and controls of a window or a page (since phase 23, D154: the desktop GUI's and the web UI's, written once) ----

        internal const string SendHelp = "Choose what to send and where the receiving Campertron is, then type what it shows. Nothing is sent until you confirm it.";
        internal const string ReceiveHelp = "Start a receiver for one transfer: it shows an address, a port and a pairing code to type at the sender. What arrives changes nothing until you confirm it.";
        // a receiver's own end (never a send's step: since D189 a send names the receiving Campertron, never "the receiver" alone)
        internal const string ReceiverHeading = "The receiver";
        internal const string SendNowLabel = "Send now";
        internal const string CodeField = "Pairing code";
        internal const string CodeFieldHelp = "The 12 letters and digits the receiver shows; hyphens, spaces and letter case don't matter. It is not shown as you type.";
        internal const string ReceivePortField = "Port";
        internal const string StartReceiverLabel = "Start the receiver";
        internal const string StartReceiverHelp = "Starts listening for one transfer, for at most 10 minutes. Nothing is changed until you confirm what arrives.";
        internal const string StopReceiverLabel = "Stop the receiver";
        // the code on screen is kept out of the accessibility tree; this is the explicit way to hear it
        internal const string SpellCodeLabel = "Spell the pairing code";
        internal const string SpellCodeHelp = "Shows the pairing code once more with its characters one by one, and moves the focus to it, so that a screen reader reads it.";
        internal const string SpelledLabel = "The pairing code, character by character";
        internal static string Spelled(string Code) => string.Join(" ", Code.Select(C => C == '-' ? "," : C.ToString()));
        internal const string CopyCodeLabel = "Copy the pairing code";
        internal const string CopyAddressLabel = "Copy the address";
        internal const string CopyPortLabel = "Copy the port";
        internal const string CodeName = "The pairing code";
        internal const string AddressName = "The address";
        internal const string PortName = "The port";
        internal static string Copied(string What) => What + " was copied.";

        internal static string SendStep(BeamSendStep Step) => Step switch
        {
            BeamSendStep.Connecting => "Connecting to the receiver.",
            BeamSendStep.Pairing => "Pairing with the receiver.",
            BeamSendStep.Proving => "Checking the pairing code with the receiver.",
            BeamSendStep.Preparing => "The receiver was verified: making the settings ready.",
            BeamSendStep.Sending => "Sending the settings.",
            BeamSendStep.Waiting => "Waiting for the receiver's receipt.",
            BeamSendStep.Delivered => "The receiver has the settings.",
            BeamSendStep.Refused => "The receiver refused.",
            BeamSendStep.Failed => "The send failed.",
            BeamSendStep.Stopped => "The send was stopped.",
            _ => "The send ran out of time."
        };

        private static string Number(int Value) => Value.ToString("N0", CultureInfo.InvariantCulture);
        private static string Count(int Value, string Singular, string Plural) => Number(Value) + " " + (Value == 1 ? Singular : Plural);
    }
}
