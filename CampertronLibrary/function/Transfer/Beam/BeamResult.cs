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
        Cancelled
    }

    // A session's end: its outcome, its category and one fixed sentence (BeamWording's). The words are proposals, reviewed
    // with the adapters' phases (v0.4.0-beam.md §Error model, §Open items).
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
            BeamProblem.CodeNotAccepted => "The code was not accepted.",
            BeamProblem.ReceiverNotVerified => "The receiver could not be verified, so nothing was sent.",
            BeamProblem.PackageNotBuilt => "The settings could not be made ready, so nothing was sent.",
            BeamProblem.PackageTooLarge => "The settings are larger than the receiver takes, so nothing was sent.",
            BeamProblem.PackageRefused => "The receiver could not use the settings.",
            BeamProblem.PackageNewer => "The receiver's Campertron is older and can't read these settings.",
            BeamProblem.ReceiverStopped => "The receiver stopped.",
            BeamProblem.TimedOut => "The receiver did not answer in time. Nothing was applied.",
            BeamProblem.Cancelled => "Stopped. Nothing was applied.",
            _ => "The transfer failed."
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
            BeamProblem.TimedOut => "The transfer timed out. Nothing was changed.",
            BeamProblem.Cancelled => "Stopped. Nothing was changed.",
            _ => "The transfer failed. Nothing was changed."
        };
    }
}
