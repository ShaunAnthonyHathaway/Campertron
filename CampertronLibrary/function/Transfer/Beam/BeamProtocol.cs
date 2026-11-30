using System.Security.Cryptography;

namespace CampertronLibrary.function.Transfer.Beam
{
    // a message's type: the first byte of its frame. The numbers are protocol 1's (the design's message numbers; the refusal 7)
    internal enum BeamMessageType : byte
    {
        Hello = 1,
        Welcome = 2,
        SenderProof = 3,
        ReceiverProof = 4,
        Package = 5,
        Receipt = 6,
        Refusal = 7
    }

    // the one byte of a refusal, sent unprotected in place of the Welcome or of the receiver's proof
    internal enum BeamRefusalCode : byte
    {
        NoCommonVersion = 1,
        Busy = 2,
        PairingFailed = 3
    }

    // the result byte of a receipt: all a sender ever learns about its package
    internal enum BeamReceiptCode : byte
    {
        // the receiver has the package; it is applied only if the person at the receiver confirms it there
        Received = 1,
        // the receiver could not use the package
        PackageRefused = 2,
        // the package is of a newer Campertron than the receiver
        PackageNewer = 3,
        // the receiver stopped
        ReceiverStopped = 4
    }

    // Beam protocol 1 (v0.4.0's phase 21a; D143, D145, D146; v0.4.0-beam.md, the design that is the authority for every name,
    // number and label here): the constants of the messages, the canonical transcript, the key schedule and the limits. Nothing
    // here is negotiated but the protocol version; another function, label, length or count would be another protocol version.
    internal static class BeamProtocol
    {
        internal const ushort Version = 1;

        // a frame: one type byte, a 4-byte big-endian body length, the body
        internal const int FrameHeaderBytes = 5;

        // the Hello's 16-byte mark: the 15 ASCII characters CAMPERTRON-BEAM and one zero byte
        internal static ReadOnlySpan<byte> Mark => "CAMPERTRON-BEAM\0"u8;
        internal const int MarkBytes = 16;

        internal const int NonceBytes = 32;
        // an uncompressed P-256 point: 0x04, X and Y as 32 big-endian bytes each
        internal const int PublicKeyBytes = 65;
        internal const int CoordinateBytes = 32;
        internal const int HashBytes = 32;
        internal const int KeyBytes = 32;
        internal const int ProofBytes = 32;
        internal const int TagBytes = 16;
        internal const int RecordNonceBytes = 12;

        internal const int MinOfferedVersions = 1;
        internal const int MaxOfferedVersions = 8;

        // the package inside a session: the transfer package's own limit (TransferFormat), never weakened here
        internal const int MaxPackageBytes = TransferFormat.MaxPackageBytes;

        // the messages' exact and greatest body lengths
        internal const int HelloFixedBytes = MarkBytes + 1 + NonceBytes + PublicKeyBytes;      // 114, and 2 for each offered version
        internal const int MaxHelloBytes = HelloFixedBytes + 2 * MaxOfferedVersions;           // 130
        internal const int WelcomeBytes = 2 + NonceBytes + PublicKeyBytes + 4;                 // 103
        internal const int RefusalBytes = 1;
        internal const int ReceiptPlainBytes = 1 + HashBytes;                                  // 33
        internal const int ReceiptBytes = ReceiptPlainBytes + TagBytes;                        // 49

        // the canonical transcript: 243 bytes and 2 for each offered version, at most 259
        internal const int TranscriptFixedBytes = 243;
        internal const int MaxTranscriptBytes = TranscriptFixedBytes + 2 * MaxOfferedVersions;

        // the labels, exact ASCII without an ending byte
        internal static ReadOnlySpan<byte> TranscriptLabel => "Campertron Beam 1 transcript"u8;
        internal static ReadOnlySpan<byte> SenderRole => "sender"u8;
        internal static ReadOnlySpan<byte> ReceiverRole => "receiver"u8;
        internal static ReadOnlySpan<byte> CodeSaltLabel => "Campertron Beam 1 code salt"u8;
        internal static ReadOnlySpan<byte> SenderProofKeyLabel => "Campertron Beam 1 sender proof key"u8;
        internal static ReadOnlySpan<byte> ReceiverProofKeyLabel => "Campertron Beam 1 receiver proof key"u8;
        internal static ReadOnlySpan<byte> SenderRecordKeyLabel => "Campertron Beam 1 sender record key"u8;
        internal static ReadOnlySpan<byte> ReceiverRecordKeyLabel => "Campertron Beam 1 receiver record key"u8;
        internal static ReadOnlySpan<byte> PackageKeyLabel => "Campertron Beam 1 package key"u8;
        internal static ReadOnlySpan<byte> SenderProofLabel => "Campertron Beam 1 sender proof"u8;
        internal static ReadOnlySpan<byte> ReceiverProofLabel => "Campertron Beam 1 receiver proof"u8;
        internal static ReadOnlySpan<byte> RecordLabel => "Campertron Beam 1 record"u8;

        // the code key: PBKDF2-HMAC-SHA-256, exactly this count, 32 bytes
        internal const int CodeKeyIterations = 600_000;
        internal static readonly HashAlgorithmName Hash = HashAlgorithmName.SHA256;

        // the limits of time (the design's §Limits); policy of the implementation, not of the protocol
        internal static readonly TimeSpan HelloTimeout = TimeSpan.FromSeconds(10);
        internal static readonly TimeSpan SenderProofTimeout = TimeSpan.FromSeconds(30);
        internal static readonly TimeSpan PackageTimeout = TimeSpan.FromSeconds(60);
        internal static readonly TimeSpan PackageIdleTimeout = TimeSpan.FromSeconds(15);
        internal static readonly TimeSpan SenderAnswerTimeout = TimeSpan.FromSeconds(30);
        internal static readonly TimeSpan SenderTotalTimeout = TimeSpan.FromMinutes(2);
        internal static readonly TimeSpan ReceiverLifetime = TimeSpan.FromMinutes(10);
        internal static readonly TimeSpan FailedProofPause = TimeSpan.FromSeconds(1);
        internal const int MaxFailedProofs = 5;
        internal const int MaxConnections = 20;
    }

    // The attempts of one receiver start (the design's §Pairing code and ceremony, §Limits): 5 failed proofs or 20 connections of
    // any kind end the receiver. A pure count: the listener that counts connections across a receiver's life is phase 21b's.
    internal sealed class BeamAttempts
    {
        internal int Connections { get; private set; }
        internal int FailedProofs { get; private set; }
        internal int FailedProofsLeft => Math.Max(0, BeamProtocol.MaxFailedProofs - FailedProofs);
        // the receiver must end: no further connection is accepted and its code is never accepted again
        internal bool Ended => FailedProofs >= BeamProtocol.MaxFailedProofs || Connections >= BeamProtocol.MaxConnections;

        // a connection of any kind arrived; false when the receiver has ended and must not serve it
        internal bool Connection()
        {
            if (Ended)
            {
                return false;
            }
            Connections++;
            return true;
        }

        // a proof was checked and was wrong
        internal void FailedProof()
        {
            if (FailedProofs < BeamProtocol.MaxFailedProofs)
            {
                FailedProofs++;
            }
        }
    }
}
