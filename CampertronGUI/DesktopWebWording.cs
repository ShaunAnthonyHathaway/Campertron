using CampertronLibrary.function.WebAccess;
using CampertronWeb;
using System.Collections.Generic;

namespace Campertron
{
    // The desktop GUI's words of the web interface it hosts (v0.7.0's PR C, D195 M2, M5, M7, D197; business-rules-gui §52): Settings >
    // System > Web interface, the close's question while it is on and what the window says when it waits for its stop; since PR D
    // (D198) where it listens for one start, this computer only or the local network, and the confirmation without a password.
    // Desktop-only (D195 M2): no other interface manages a web interface. Fixed words: never a path, a setup code in a sentence, a
    // password, an exception's message or a request's address; the only addresses shown are the one a browser opens, built from
    // where it listens, and this computer's own addresses on the list the user chooses from.
    public static class DesktopWebWording
    {
        public const string Heading = "Web interface";
        public const string Intro = "Campertron can run its web interface while this window is open, so that you can use it in a browser too. "
            + "It listens on this computer only unless you choose the local network below, and starts only when you select Start: never by itself, not "
            + "even after a restart. Closing Campertron stops it.";
        public const string SignInNote = "The browser asks for the web interface's password. While none is set, this card shows a one-time setup code to set one.";

        // ---- where it listens, for this start only (D195 M4, D198) ----
        public const string ListeningLabel = "Where it listens";
        public const string ThisComputerLabel = "This computer only";
        public const string ThisComputerHelp = "Only browsers on this computer can reach the web interface. Each start begins with this choice.";
        public const string LocalNetworkLabel = "Local network";
        public const string LocalNetworkHelp = "Browsers on other devices can reach the web interface at one address of this computer that you choose, for this start only.";
        public const string NetworkNote = "On the local network, anyone who can reach the address you choose can open the web interface's sign-in page: keep its "
            + "password on, and use a network you trust. Your operating system may ask whether to let Campertron accept connections; Campertron changes no "
            + "firewall rule. This choice is for one start: the next start is on this computer only again, and nothing is saved.";
        public const string NetworkAddressLabel = "Address of this computer";
        public const string NetworkAddressHelp = "The addresses this computer has now on its network connections that are up, each with its connection's name. "
            + "The web interface listens on the one you choose only, never on every address.";
        public const string ChooseAddressPlaceholder = "Choose an address";
        public const string RefreshAddressesLabel = "Refresh the list";
        public const string RefreshAddressesHelp = "Reads this computer's addresses again";
        public const string NoAddresses = "This computer has no address on a local network that the web interface can use now. Connect to a network, then select "
            + "Refresh the list, or choose This computer only.";
        public const string ChooseAddress = "Choose an address of this computer on the list.";
        public const string AddressNoLonger = "This computer doesn't have that address now, so the web interface was not started. The list was read again: "
            + "choose an address.";

        // ---- the password off on the local network: D81's warning and confirmation, at each such start (D195 M4, D198) ----
        public const string NoPasswordHeading = "Start without a password?";
        public const string NoPasswordWarning = WebAccessRule.Warning;
        public const string NoPasswordNote = "The web interface's password is turned off. This is asked at each start on the local network while it is off.";
        public const string NoPasswordConfirmLabel = "Start without a password, reachable from the network";
        public const string NoPasswordCancelLabel = "Don't start";
        public const string NoPasswordCancelHelp = "Closes this question; nothing starts (Escape)";

        // ---- the port, for this start only (D195 M4) ----
        public const string PortLabel = "Port";
        public const string PortHelp = "From 1024 to 65535; 8790 unless you choose another. It is used for this start only: Campertron does not save it and never tries "
            + "another port by itself.";
        public const string PortError = "Enter a port from 1024 to 65535.";

        // ---- the actions ----
        public const string StartLabel = "Start";
        public const string StartName = "Start the web interface";
        public const string StartHelp = "Starts the web interface where you chose, then opens it in your browser";
        public const string StopLabel = "Stop";
        public const string StopName = "Stop the web interface";
        public const string StopHelp = "Stops the web interface: browsers can't reach it any more and their sessions end";
        public const string OpenLabel = "Open in browser";
        public const string OpenHelp = "Opens the web interface's address in your default browser";
        public const string CopyAddressLabel = "Copy address";
        public const string CopyAddressHelp = "Copies the web interface's address, to paste it into a browser";

        // ---- the state (the card's status line, announced when the state changes) ----
        public const string StoppedText = "The web interface is off.";
        public const string StartingText = "The web interface is starting…";
        public const string StoppingText = "The web interface is stopping…";
        public const string FailedText = "The web interface couldn't start.";
        public static string RunningText(string Address) => "The web interface is on at " + Address + ", on this computer only.";
        public static string RunningOnNetworkText(string Address) => "The web interface is on at " + Address + ", on the local network.";
        // it still listens there, but the card's last look found that this computer no longer has the address (D198)
        public static string AddressGoneText(string Address) => "The web interface is on, but this computer no longer has the address it listens on, " + Address
            + ": browsers can't reach it there. Stop it, then start it again.";
        public const string AddressLabel = "Address";

        // the state's own words; Address: where a browser opens it while it runs; OnNetwork: at one address of this computer on its
        // local network (D198), AddressGone: which the computer no longer has
        internal static string StateText(WebInterfaceState State, string? Address, bool OnNetwork = false, bool AddressGone = false) => State switch
        {
            WebInterfaceState.Starting => StartingText,
            WebInterfaceState.Running => !OnNetwork ? RunningText(Address ?? string.Empty)
                : AddressGone ? AddressGoneText(Address ?? string.Empty) : RunningOnNetworkText(Address ?? string.Empty),
            WebInterfaceState.Stopping => StoppingText,
            WebInterfaceState.Failed => FailedText,
            _ => StoppedText
        };

        // the hosted web UI's own fixed words (WebInterfaceHost.Problem: a refused or failed start, or an end without Stop), in one paragraph
        internal static string? ProblemText(IReadOnlyList<string> Problem) => Problem.Count == 0 ? null : string.Join(" ", Problem);

        public const string RestartingUnavailable = "Start is unavailable while Campertron restarts to use the new campground data.";

        // ---- the browser (D195: once after each start, and on request) ----
        public static string BrowserFailed(string Address) => "Campertron couldn't open your browser. The web interface is on: open " + Address
            + " in a browser yourself, or select Copy address and paste it there.";
        public const string AddressCopied = "The address was copied.";
        public const string AddressNotCopied = "Campertron couldn't copy the address.";

        // ---- the setup code (D195 M7): on the screen only, as Beam's pairing code (ER-50) ----
        public const string CodeHeading = "One-time setup code";
        public const string CodeNote = "No password is set for the web interface yet. In the browser, enter this code and choose a password. The code is shown "
            + "only here; it can be used once, within 30 minutes, and the web interface's setup page can ask for a new one.";
        public const string CopyCodeLabel = "Copy the setup code";
        public const string SpellCodeLabel = "Spell the setup code";
        public const string SpellCodeHelp = "Shows the setup code once more, one character at a time, for a screen reader";
        public const string SpelledLabel = "The setup code, one character at a time";
        public const string CodeCopied = "The setup code was copied.";
        public const string CodeNotCopied = "Campertron couldn't copy the setup code.";
        // a password is required and none is set, but no code reached this card (D195 M7: a path back without weakening the sign-in)
        public const string CodeMissing = "No password is set for the web interface yet, and Campertron couldn't show its one-time setup code here. "
            + "Stop the web interface and start it again: this card then shows a new code.";

        // the setup code spelled for a screen reader, as Beam's (BeamFlowWording.Spelled: each character, a hyphen a pause)
        internal static string Spelled(string Code) => DesktopTransferWording.Spelled(Code);

        // ---- the window's close while it is on (D195 M5): after Beam's question, before the monitoring's ----
        public const string CloseHeading = "The web interface is on";
        public const string CloseText = "Closing Campertron stops its web interface: browsers can't reach it until you open Campertron and start it again. "
            + "Nothing is saved or changed.";
        public const string KeepOpenLabel = "Keep Campertron open";
        public const string KeepOpenHelp = "Close this question; the web interface stays on (Escape)";
        public const string StopAndCloseLabel = "Stop the web interface and close";
        public const string StopAndCloseHelp = "Stops the web interface, then closes Campertron";
        public const string CloseStoppingText = "Stopping the web interface… Campertron closes when it has stopped. A refresh of the campground data that is "
            + "installing, or an import being applied, finishes first.";

        // the process waits after the window closed (Program.Main), on standard error: what it waits for, never a path or an address
        internal const string StillStoppingLine = "Campertron: the web interface is still stopping: a refresh of the campground data that is installing, or an import "
            + "being applied, finishes first.";
    }
}
