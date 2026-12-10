using CampertronLibrary.function.Transfer.Beam.Network;
using CampertronLibrary.function.Transfer.Flow;

namespace CampertronLibrary.function.Transfer.Beam.Flow
{
    // A send's steps as an adapter shows them (v0.4.0-beam.md §Sender lifecycle, from the connection on; the selection and the
    // confirmation before it are the adapter's, with the Export's shared choices)
    internal enum BeamSendStep
    {
        Connecting,
        Pairing,
        Proving,
        Preparing,
        Sending,
        Waiting,
        // the ends
        Delivered,
        Refused,
        Failed,
        Stopped,
        Expired
    }

    internal sealed class BeamSendView
    {
        internal BeamSendStep Step { get; init; }
        internal string Words { get; init; } = string.Empty;
        internal bool Ended => Step >= BeamSendStep.Delivered;
        public override string ToString() => Step.ToString();
    }

    // How a send ended: delivered (the receiver has the package, and nothing more: never that it was previewed, confirmed or
    // applied there) or not, and its fixed sentences (the result's; for settings that could not be made ready, the transfer
    // core's own refusal of the choices after it)
    internal sealed class BeamSendOutcome
    {
        internal BeamSendOutcome(BeamSendStep Step, IReadOnlyList<string> Words)
        {
            this.Step = Step;
            this.Words = Words;
        }

        internal BeamSendStep Step { get; }
        internal bool Delivered => Step == BeamSendStep.Delivered;
        internal IReadOnlyList<string> Words { get; }
        public override string ToString() => Step + ": " + string.Join(" ", Words);
    }

    // One send for an adapter (v0.4.0's phase 22, D150; v0.4.0-beam.md §The package in a session, §Sender lifecycle): the
    // application's one activity starts the network layer's send to the IP address and port the person typed, with the code the
    // person typed, once. The package is the Export's, unchanged: only after the receiver proved itself does the session call this
    // flow's builder, which makes it from the person's choices with the shared package construction (TransferExportFlow.Package:
    // the saved folder read again now, each chosen file once, each chosen secret once, verified by the shared reader, in memory
    // only, never a file); with a chosen secret it is the encrypted envelope, whose passphrase is the session's package key as text
    // (D143's design; never shown, typed, kept or written), and without one the plain envelope, which travels inside the session's
    // encrypted record. The package's bytes are cleared by the session once sent. Only the receipt comes back.
    internal sealed class BeamSendFlow : IDisposable
    {
        private readonly object Gate = new object();
        private readonly string ConfigFolder;
        private readonly TransferExportSelection Selection;
        private readonly bool Encrypted;
        private readonly Action? Changed;
        private BeamSend? Send;
        private Task<BeamSendOutcome>? Run;
        private bool Built;
        private string? BuildFailure;

        private BeamSendFlow(string ConfigFolder, TransferExportSelection Selection, Action? Changed)
        {
            this.ConfigFolder = ConfigFolder;
            this.Selection = Selection;
            Encrypted = Selection.Secrets.Any();
            this.Changed = Changed;
        }

        // A send, started now; the flow, or no flow and the refusal's fixed sentence (another send or receive of this application).
        // The address, the port and the code are checked by the send itself before any socket (BeamFlowRules says the same
        // earlier, for a field). Changed: told after every change, from any thread.
        internal static (BeamSendFlow? Flow, string? Refusal) Start(BeamApplication App, string ConfigFolder, TransferExportSelection Selection, string AddressText, int Port, ReadOnlySpan<char> Code, Action? Changed = null)
        {
            ArgumentNullException.ThrowIfNull(App);
            ArgumentNullException.ThrowIfNull(ConfigFolder);
            ArgumentNullException.ThrowIfNull(Selection);
            var Flow = new BeamSendFlow(ConfigFolder, Selection, Changed);
            (BeamSend? Send, Task<BeamResult>? Run, BeamProblem Problem) = App.Own.StartSend(AddressText ?? string.Empty, Port, Code, Flow.Build, new BeamSendOptions { Time = App.Time, Changed = Changed });
            if (Problem != BeamProblem.None || Send == null || Run == null)
            {
                return (null, BeamWording.SenderWords(BeamOutcome.Refused, Problem == BeamProblem.None ? BeamProblem.ActivityRunning : Problem));
            }
            lock (Flow.Gate)
            {
                Flow.Send = Send;
                Flow.Run = Run.ContinueWith(Ended => Flow.Outcome(Ended.Result), CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
            }
            return (Flow, null);
        }

        // A send to where the person said the receiving Campertron is (D189): the adapters' one way to send. A destination is made
        // only by the shared rules (BeamSendDestination.Check); "This computer" is refused again here where this application can't
        // offer it (in Campertron's container), before any socket, so no adapter can start a send that can't arrive. The one
        // activity still decides the rest: a Campertron that receives can't send, to itself or anywhere.
        internal static (BeamSendFlow? Flow, string? Refusal) Start(BeamApplication App, string ConfigFolder, TransferExportSelection Selection, BeamSendDestination Destination, ReadOnlySpan<char> Code, Action? Changed = null)
        {
            ArgumentNullException.ThrowIfNull(App);
            ArgumentNullException.ThrowIfNull(Destination);
            if (BeamSendDestinations.Unavailable(App, Destination.Kind) is string Unavailable)
            {
                return (null, Unavailable);
            }
            return Start(App, ConfigFolder, Selection, Destination.Address, Destination.Port, Code, Changed);
        }

        internal Task<BeamSendOutcome> Completion
        {
            get
            {
                lock (Gate)
                {
                    return Run!;
                }
            }
        }

        internal BeamSendView View()
        {
            BeamSend? Sending;
            bool WasBuilt;
            lock (Gate)
            {
                Sending = Send;
                WasBuilt = Built;
            }
            if (Sending == null)
            {
                // told of a change before Start handed the send over
                return new BeamSendView { Step = BeamSendStep.Connecting, Words = BeamFlowWording.SendStep(BeamSendStep.Connecting) };
            }
            BeamSendStatus S = Sending.Status();
            BeamSendStep Step;
            if (S.Ended)
            {
                Step = S.Result == null ? BeamSendStep.Stopped : Map(S.Result);
            }
            else if (S.State != BeamSendState.Exchanging)
            {
                Step = BeamSendStep.Connecting;
            }
            else
            {
                Step = S.Step switch
                {
                    BeamSenderState.Created or BeamSenderState.Starting or BeamSenderState.HelloSent => BeamSendStep.Pairing,
                    BeamSenderState.WelcomeReceived or BeamSenderState.SenderProofSent => BeamSendStep.Proving,
                    BeamSenderState.ReceiverProofVerified => WasBuilt ? BeamSendStep.Sending : BeamSendStep.Preparing,
                    _ => BeamSendStep.Waiting
                };
            }
            return new BeamSendView { Step = Step, Words = BeamFlowWording.SendStep(Step) };
        }

        // the person's Cancel, or an end of the application: the send ends as stopped and closes its connection
        internal void Cancel() => Send?.Dispose();

        public void Dispose() => Send?.Dispose();

        // the session's builder: called once, after the receiver proved itself, with the session's package key as text
        private byte[]? Build(ReadOnlySpan<char> PackageKeyText, int PackageLimit)
        {
            string? Passphrase = Encrypted ? new string(PackageKeyText) : null;
            TransferExportPackage Made = TransferExportFlow.Package(ConfigFolder, Selection, Passphrase);
            lock (Gate)
            {
                if (Made.Bytes == null)
                {
                    BuildFailure = Made.Outcome.Message;
                    return null;
                }
                Built = true;
            }
            try
            {
                Changed?.Invoke();
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                // a host's own fault never stops the send
            }
            return Made.Bytes;
        }

        private BeamSendOutcome Outcome(BeamResult Result)
        {
            var Words = new List<string> { Result.Message };
            lock (Gate)
            {
                if (Result.Problem == BeamProblem.PackageNotBuilt && BuildFailure != null)
                {
                    Words.Add(BuildFailure);
                }
            }
            return new BeamSendOutcome(Map(Result), Words);
        }

        private static BeamSendStep Map(BeamResult Result) => Result.Outcome switch
        {
            BeamOutcome.Completed => BeamSendStep.Delivered,
            BeamOutcome.Refused => BeamSendStep.Refused,
            BeamOutcome.Cancelled => BeamSendStep.Stopped,
            BeamOutcome.Expired => BeamSendStep.Expired,
            _ => BeamSendStep.Failed
        };
    }

    // The fields' rules a person meets before a send or a receiver starts, in BeamWording's fixed sentences (never the text typed):
    // the network layer's own rules, said early for a field; the send and the start check them again.
    internal static class BeamFlowRules
    {
        internal const int RecommendedPort = BeamNetwork.RecommendedPort;
        internal const int LowestPort = BeamNetwork.LowestPort;
        internal const int HighestPort = BeamNetwork.HighestPort;

        // a receiver's address as a person types it: one IP address, never a name (nothing is resolved)
        internal static string? CheckSendAddress(string? Text) =>
            BeamAddresses.TryParse(Text, out System.Net.IPAddress? Address) && BeamAddresses.CheckSendAddress(Address!) == BeamProblem.None
                ? null
                : BeamWording.SenderWords(BeamOutcome.Refused, BeamProblem.AddressInvalid);

        // a port as a person types it: digits only, 1024 to 65535; empty is the recommended port when Empty allows it
        internal static string? CheckPort(string? Text, bool Sender, out int Port)
        {
            Port = 0;
            string Trimmed = (Text ?? string.Empty).Trim();
            if (Trimmed.Length > 0 && Trimmed.Length <= 5 && Trimmed.All(char.IsAsciiDigit) && int.TryParse(Trimmed, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int Value) && BeamNetwork.IsPort(Value))
            {
                Port = Value;
                return null;
            }
            return Sender ? BeamWording.SenderWords(BeamOutcome.Refused, BeamProblem.PortInvalid) : BeamWording.ReceiverWords(BeamOutcome.Failed, BeamProblem.PortInvalid);
        }

        // a pairing code as a person types it: 12 letters and digits of the code's alphabet, hyphens, spaces and case ignored
        internal static string? CheckCode(ReadOnlySpan<char> Entered)
        {
            byte[]? Normalized = BeamCode.Normalize(Entered);
            if (Normalized == null)
            {
                return BeamWording.SenderWords(BeamOutcome.Refused, BeamProblem.CodeInvalid);
            }
            System.Security.Cryptography.CryptographicOperations.ZeroMemory(Normalized);
            return null;
        }
    }
}
