using System.Security.Cryptography;

namespace CampertronLibrary.function.Transfer.Beam
{
    // how a session ended
    internal enum BeamOutcome
    {
        Completed,
        Refused,
        Failed,
        Cancelled,
        Expired
    }

    // why, as a bounded category: all a result ever says (never a code, a key, a proof, a nonce, a tag, a package's bytes, a
    // path, a name, an exception's message or which check failed)
    internal enum BeamProblem
    {
        None,
        // the entered text is not a code (the sender, before it connects)
        CodeInvalid,
        // this computer has no encryption for a session
        EncryptionUnavailable,
        // the two sides share no protocol version
        NoCommonVersion,
        // the receiver is in another handshake
        ReceiverBusy,
        // the receiver did not accept the sender's proof (the sender's view) or the sender's proof was wrong (the receiver's)
        CodeNotAccepted,
        // the receiver's proof was wrong or missing; nothing was sent
        ReceiverNotVerified,
        // a broken, altered, over-long, out-of-order or cut-off exchange (one category for all of it)
        TransferFailed,
        // the package could not be made
        PackageNotBuilt,
        // the package is larger than the receiver takes
        PackageTooLarge,
        // the receiver could not use the package
        PackageRefused,
        // the package is of a newer Campertron than the receiver
        PackageNewer,
        // the receiver stopped
        ReceiverStopped,
        // a time limit ended the session
        TimedOut,
        // the person or the host stopped the session
        Cancelled,
        // phase 21b's network categories (the listener and the sender; v0.4.0-beam.md §Error model). Each is a category of this
        // computer's own choices or of the connection, never a remote side's detail:
        // the address can't be a receiver's or a sender's (not one IP address; a wildcard, multicast, broadcast, link-local,
        // documentation or mapped address; a name, which is never resolved)
        AddressInvalid,
        // the address is not this computer's, or the computer has no address of that kind now
        AddressUnavailable,
        // the port is outside 1024 to 65535
        PortInvalid,
        // another program, or another receiver, already uses the port
        PortInUse,
        // this computer does not let a program use the port
        PortNotPermitted,
        // the receiver could not go on listening
        ListenerFailed,
        // a receiver start ended after 5 failed proofs or 20 connections (one category for both, the design's)
        TooManyAttempts,
        // the sender could not connect: one category for every cause (no answer, refused, a timeout, no route)
        CouldNotConnect,
        // this application already receives or sends (one Beam activity at a time)
        ActivityRunning
    }

    // A session's end: its outcome, its category and one fixed sentence (BeamWording's). The words were proposals until the
    // adapters' phase; phase 22 (D150) settled them (v0.4.0-beam.md §Error model, §Open items).
    internal class BeamResult
    {
        internal BeamResult(BeamOutcome Outcome, BeamProblem Problem, string Message)
        {
            this.Outcome = Outcome;
            this.Problem = Problem;
            this.Message = Message;
        }

        internal BeamOutcome Outcome { get; }
        internal BeamProblem Problem { get; }
        internal string Message { get; }
        internal bool Completed => Outcome == BeamOutcome.Completed;
        public override string ToString() => Outcome + " (" + Problem + ")";
    }

    // A receiver session's end. The package is the authenticated plaintext, held in memory only, and is the caller's to clear
    // (Dispose); a delivery applies nothing. FailedProof says that a proof was checked and was wrong: the one thing that counts
    // against a receiver's 5 attempts.
    internal sealed class BeamReceived : BeamResult, IDisposable
    {
        internal BeamReceived(BeamOutcome Outcome, BeamProblem Problem, string Message, byte[]? Package = null, bool FailedProof = false) : base(Outcome, Problem, Message)
        {
            this.Package = Package;
            this.FailedProof = FailedProof;
        }

        internal byte[]? Package { get; private set; }
        internal bool FailedProof { get; }

        public void Dispose()
        {
            if (Package != null)
            {
                CryptographicOperations.ZeroMemory(Package);
                Package = null;
            }
        }
    }

    // The fixed sentences of a session's end, one for each category and side; none holds a value.
    internal static class BeamWording
    {
        internal static BeamResult Sender(BeamOutcome Outcome, BeamProblem Problem) => new BeamResult(Outcome, Problem, SenderWords(Outcome, Problem));

        internal static BeamReceived Receiver(BeamOutcome Outcome, BeamProblem Problem, byte[]? Package = null, bool FailedProof = false) =>
            new BeamReceived(Outcome, Problem, ReceiverWords(Outcome, Problem), Package, FailedProof);

        internal static string SenderWords(BeamOutcome Outcome, BeamProblem Problem) => Problem switch
        {
            BeamProblem.None when Outcome == BeamOutcome.Completed => "The receiver has the settings. They are applied only if the person at the receiver confirms them there.",
            BeamProblem.CodeInvalid => "That is not a pairing code: a code has 12 letters and digits, as the receiver shows it.",
            BeamProblem.EncryptionUnavailable => "This computer has no encryption for beaming settings, so nothing was sent.",
            BeamProblem.NoCommonVersion => "This Campertron and the receiver's can't beam to each other. Use Export and Import instead.",
            BeamProblem.ReceiverBusy => "The receiver is busy. Try again.",
            BeamProblem.CodeNotAccepted => "The pairing code was not accepted. Check the code the receiver shows, then send again.",
            BeamProblem.ReceiverNotVerified => "The receiver could not be verified, so nothing was sent.",
            BeamProblem.PackageNotBuilt => "The settings could not be made ready, so nothing was sent.",
            BeamProblem.PackageTooLarge => "The settings are larger than the receiver takes, so nothing was sent.",
            BeamProblem.PackageRefused => "The receiver could not use the settings.",
            BeamProblem.PackageNewer => "The receiver's Campertron is older and can't read these settings.",
            BeamProblem.ReceiverStopped => "The receiver stopped.",
            BeamProblem.TimedOut => "The receiver did not answer in time.",
            BeamProblem.Cancelled => "The send was stopped.",
            BeamProblem.AddressInvalid => "That is not an address to send to. Type the IP address the receiver shows.",
            BeamProblem.PortInvalid => "That is not a port to send to. Type the port the receiver shows.",
            BeamProblem.CouldNotConnect => "Could not connect to the receiver. Check the address and the port, that the receiver is on, and that a firewall on the receiver's computer allows the port.",
            BeamProblem.ActivityRunning => "Settings are already being sent or received here. Wait for that to end, or stop it first.",
            _ => "The transfer failed: the connection was interrupted, or what came back was not valid."
        };

        internal static string ReceiverWords(BeamOutcome Outcome, BeamProblem Problem) => Problem switch
        {
            BeamProblem.None when Outcome == BeamOutcome.Completed => "The settings arrived. Nothing is changed until you look at them and confirm.",
            BeamProblem.EncryptionUnavailable => "This computer has no encryption for beaming settings, so nothing can be received.",
            BeamProblem.NoCommonVersion => "A sender with another version of Campertron tried. Nothing was changed.",
            BeamProblem.CodeNotAccepted => "A pairing attempt failed. Nothing was changed.",
            BeamProblem.PackageRefused => "The settings that arrived can't be used. Nothing was changed.",
            BeamProblem.PackageNewer => "The settings that arrived are of a newer Campertron. Nothing was changed.",
            BeamProblem.ReceiverStopped => "Stopped. Nothing was changed.",
            // the receiver's 10 minutes, without a sender that paired
            BeamProblem.TimedOut when Outcome == BeamOutcome.Expired => "The receiver stopped by itself after 10 minutes without a sender. Start it again for a new pairing code. Nothing was changed.",
            BeamProblem.TimedOut => "The transfer timed out. Nothing was changed.",
            BeamProblem.Cancelled => "Stopped. Nothing was changed.",
            BeamProblem.AddressInvalid => "That address can't be used for receiving. Choose one of this computer's own addresses.",
            BeamProblem.AddressUnavailable => "That address is not available on this computer now. Choose another one.",
            BeamProblem.PortInvalid => "That port can't be used for receiving. Choose another port.",
            BeamProblem.PortInUse => "That port is already in use on this computer. Choose another port.",
            BeamProblem.PortNotPermitted => "This computer does not let Campertron use that port. Choose another port.",
            BeamProblem.ListenerFailed => "The receiver could not go on listening. Nothing was changed.",
            BeamProblem.TooManyAttempts => "The receiver was stopped after too many attempts. Start it again for a new code. Nothing was changed.",
            BeamProblem.ActivityRunning => "Settings are already being sent or received here. Wait for that to end, or stop it first.",
            _ => "The transfer failed: the connection was interrupted, or what arrived was not valid. Nothing was changed."
        };
    }
}
