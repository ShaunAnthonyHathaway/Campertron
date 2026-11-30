using System.Buffers.Binary;
using System.Security.Cryptography;

namespace CampertronLibrary.function.Transfer.Beam
{
    // One side's ephemeral P-256 key pair, new for every session, never exported or kept; disposed with the session.
    internal sealed class BeamKeyPair : IDisposable
    {
        private readonly ECDiffieHellman Key;

        private BeamKeyPair(ECDiffieHellman Key)
        {
            this.Key = Key;
            ECParameters Public = Key.ExportParameters(includePrivateParameters: false);
            PublicKey = Encode(Public.Q);
        }

        // the public key in protocol 1's one encoding
        internal byte[] PublicKey { get; }

        internal static BeamKeyPair Create() => new BeamKeyPair(ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256));

        // a key pair of given parameters: the known-answer vectors only, the tests' (BeamDeterministic) and the release self-test's
        // (BeamSelfTest, outside any session); production sessions' keys are Create's
        internal static BeamKeyPair FromParameters(ECParameters Parameters) => new BeamKeyPair(ECDiffieHellman.Create(Parameters));

        private static byte[] Encode(ECPoint Point)
        {
            if (Point.X == null || Point.Y == null || Point.X.Length > BeamProtocol.CoordinateBytes || Point.Y.Length > BeamProtocol.CoordinateBytes)
            {
                throw new CryptographicException("The key pair has no P-256 point.");
            }
            byte[] Encoded = new byte[BeamProtocol.PublicKeyBytes];
            Encoded[0] = 0x04;
            Point.X.CopyTo(Encoded.AsSpan(1 + BeamProtocol.CoordinateBytes - Point.X.Length));
            Point.Y.CopyTo(Encoded.AsSpan(1 + 2 * BeamProtocol.CoordinateBytes - Point.Y.Length));
            return Encoded;
        }

        // z = SHA-256(x), x the x-coordinate of the key agreement's shared point as exactly 32 big-endian bytes
        // (ECDiffieHellman.DeriveKeyFromHash with SHA-256 and nothing added). Null for a peer key that is not canonical, equals
        // one's own, or that the platform refuses to import or use. The caller clears the result.
        internal byte[]? DeriveZ(ReadOnlySpan<byte> PeerPublicKey)
        {
            if (!BeamPoint.IsCanonical(PeerPublicKey) || PeerPublicKey.SequenceEqual(PublicKey))
            {
                return null;
            }
            try
            {
                var Parameters = new ECParameters
                {
                    Curve = ECCurve.NamedCurves.nistP256,
                    Q = new ECPoint
                    {
                        X = PeerPublicKey.Slice(1, BeamProtocol.CoordinateBytes).ToArray(),
                        Y = PeerPublicKey.Slice(1 + BeamProtocol.CoordinateBytes, BeamProtocol.CoordinateBytes).ToArray()
                    }
                };
                using ECDiffieHellman Peer = ECDiffieHellman.Create(Parameters);
                using ECDiffieHellmanPublicKey Public = Peer.PublicKey;
                return Key.DeriveKeyFromHash(Public, BeamProtocol.Hash);
            }
            catch (CryptographicException)
            {
                return null;
            }
        }

        public void Dispose() => Key.Dispose();
    }

    // The five keys of a session (v0.4.0-beam.md §The key schedule), each 32 bytes, each with one use; cleared on Dispose.
    internal sealed class BeamSessionKeys : IDisposable
    {
        private BeamSessionKeys()
        {
        }

        internal byte[] SenderProofKey { get; } = new byte[BeamProtocol.KeyBytes];
        internal byte[] ReceiverProofKey { get; } = new byte[BeamProtocol.KeyBytes];
        internal byte[] SenderRecordKey { get; } = new byte[BeamProtocol.KeyBytes];
        internal byte[] ReceiverRecordKey { get; } = new byte[BeamProtocol.KeyBytes];
        internal byte[] PackageKey { get; } = new byte[BeamProtocol.KeyBytes];

        // PRK = HKDF-Extract(salt: the code key; input keying material: z); each key = HKDF-Expand(PRK, its label, a zero
        // byte, sid; 32 bytes). RFC 5869 with HMAC-SHA-256. Neither secret alone gives the keys.
        internal static BeamSessionKeys Derive(ReadOnlySpan<byte> CodeKey, ReadOnlySpan<byte> Z, ReadOnlySpan<byte> SessionId)
        {
            if (CodeKey.Length != BeamProtocol.KeyBytes || Z.Length != BeamProtocol.HashBytes || SessionId.Length != BeamProtocol.HashBytes)
            {
                throw new ArgumentException("The key schedule's inputs have fixed lengths.");
            }
            var Keys = new BeamSessionKeys();
            Span<byte> Prk = stackalloc byte[BeamProtocol.KeyBytes];
            try
            {
                HKDF.Extract(BeamProtocol.Hash, Z, CodeKey, Prk);
                Expand(Prk, BeamProtocol.SenderProofKeyLabel, SessionId, Keys.SenderProofKey);
                Expand(Prk, BeamProtocol.ReceiverProofKeyLabel, SessionId, Keys.ReceiverProofKey);
                Expand(Prk, BeamProtocol.SenderRecordKeyLabel, SessionId, Keys.SenderRecordKey);
                Expand(Prk, BeamProtocol.ReceiverRecordKeyLabel, SessionId, Keys.ReceiverRecordKey);
                Expand(Prk, BeamProtocol.PackageKeyLabel, SessionId, Keys.PackageKey);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(Prk);
            }
            return Keys;
        }

        private static void Expand(ReadOnlySpan<byte> Prk, ReadOnlySpan<byte> Label, ReadOnlySpan<byte> SessionId, Span<byte> Key)
        {
            Span<byte> Info = stackalloc byte[Label.Length + 1 + SessionId.Length];
            BeamCrypto.Labeled(Label, SessionId, Info);
            HKDF.Expand(BeamProtocol.Hash, Prk, Key, Info);
        }

        // the package key as 64 lower-case hexadecimal digits: the envelope's passphrase when a secret was chosen. Written into
        // the caller's 64 characters, which the caller clears.
        internal void PackageKeyText(Span<char> Text)
        {
            if (!Convert.TryToHexStringLower(PackageKey, Text, out int Written) || Written != 2 * BeamProtocol.KeyBytes)
            {
                throw new ArgumentException("The package key's text has 64 characters.", nameof(Text));
            }
        }

        public void Dispose()
        {
            CryptographicOperations.ZeroMemory(SenderProofKey);
            CryptographicOperations.ZeroMemory(ReceiverProofKey);
            CryptographicOperations.ZeroMemory(SenderRecordKey);
            CryptographicOperations.ZeroMemory(ReceiverRecordKey);
            CryptographicOperations.ZeroMemory(PackageKey);
        }
    }

    // One direction's record protection: AES-256-GCM with that direction's record key and a nonce that is 4 zero bytes and the
    // direction's 8-byte big-endian message counter, from zero. The counter is never sent, never repeats and never wraps: a
    // key and nonce pair is used once (in protocol 1 each direction sends one record).
    internal sealed class BeamRecords
    {
        private readonly byte[] Key;
        private readonly byte[] SessionId;
        private ulong Counter;
        private bool Exhausted;

        internal BeamRecords(byte[] Key, byte[] SessionId, ulong First = 0)
        {
            if (Key.Length != BeamProtocol.KeyBytes || SessionId.Length != BeamProtocol.HashBytes)
            {
                throw new ArgumentException("A record key and a session's identity have 32 bytes each.");
            }
            this.Key = Key;
            this.SessionId = SessionId;
            Counter = First;
        }

        // the next record's body: the ciphertext and then the 16-byte tag
        internal byte[] Seal(BeamMessageType Type, ReadOnlySpan<byte> Plaintext)
        {
            ulong Used = Take();
            return BeamCrypto.Seal(Key, Used, Type, SessionId, Plaintext);
        }

        // the next record's plaintext, or null when it is not that record (a failed tag); nothing unauthenticated is returned.
        // The counter moves only for a record that was the right one.
        internal byte[]? Open(BeamMessageType Type, ReadOnlySpan<byte> Body)
        {
            if (Exhausted)
            {
                throw new InvalidOperationException("The record counter is used up.");
            }
            byte[]? Plaintext = BeamCrypto.Open(Key, Counter, Type, SessionId, Body);
            if (Plaintext != null)
            {
                Take();
            }
            return Plaintext;
        }

        private ulong Take()
        {
            if (Exhausted)
            {
                throw new InvalidOperationException("The record counter is used up.");
            }
            ulong Used = Counter;
            if (Counter == ulong.MaxValue)
            {
                Exhausted = true;
            }
            else
            {
                Counter++;
            }
            return Used;
        }
    }

    // Beam's cryptography (D143 point 4, D146; v0.4.0-beam.md §Cryptographic protocol): .NET's own only, no package and no
    // primitive of Campertron's. SHA-256, HMAC-SHA-256, PBKDF2 (Rfc2898DeriveBytes.Pbkdf2), HKDF (RFC 5869), AES-256-GCM,
    // fixed-time comparison. Nothing here is negotiated.
    internal static class BeamCrypto
    {
        // whether this platform has what a session needs; where it does not, nothing listens, connects, encrypts or decrypts
        internal static bool IsSupported => TransferCrypto.IsSupported;

        // the label, one zero byte, the session's identity
        internal static void Labeled(ReadOnlySpan<byte> Label, ReadOnlySpan<byte> SessionId, Span<byte> Into)
        {
            Label.CopyTo(Into);
            Into[Label.Length] = 0;
            SessionId.CopyTo(Into.Slice(Label.Length + 1));
        }

        // code salt = SHA-256(the code salt's label followed by T): a domain-separated digest of this session's transcript
        internal static byte[] CodeSalt(ReadOnlySpan<byte> T)
        {
            using IncrementalHash Digest = IncrementalHash.CreateHash(BeamProtocol.Hash);
            Digest.AppendData(BeamProtocol.CodeSaltLabel);
            Digest.AppendData(T);
            return Digest.GetHashAndReset();
        }

        // the code key: PBKDF2-HMAC-SHA-256 over the code's 12 ASCII bytes and the code salt, exactly 600,000 iterations, 32
        // bytes. The caller clears it.
        internal static byte[] CodeKey(ReadOnlySpan<byte> Code, ReadOnlySpan<byte> CodeSalt)
        {
            if (Code.Length != BeamCode.Length || CodeSalt.Length != BeamProtocol.HashBytes)
            {
                throw new ArgumentException("The code has 12 bytes and its salt 32.");
            }
            return Rfc2898DeriveBytes.Pbkdf2(Code, CodeSalt, BeamProtocol.CodeKeyIterations, BeamProtocol.Hash, BeamProtocol.KeyBytes);
        }

        // the sender's proof: HMAC-SHA-256(the sender's proof key; its label, a zero byte, sid)
        internal static byte[] SenderProof(ReadOnlySpan<byte> SenderProofKey, ReadOnlySpan<byte> SessionId)
        {
            Span<byte> Data = stackalloc byte[BeamProtocol.SenderProofLabel.Length + 1 + SessionId.Length];
            Labeled(BeamProtocol.SenderProofLabel, SessionId, Data);
            return HMACSHA256.HashData(SenderProofKey, Data);
        }

        // the receiver's proof: HMAC-SHA-256(the receiver's proof key; its label, a zero byte, sid, the sender's proof)
        internal static byte[] ReceiverProof(ReadOnlySpan<byte> ReceiverProofKey, ReadOnlySpan<byte> SessionId, ReadOnlySpan<byte> SenderProof)
        {
            int Head = BeamProtocol.ReceiverProofLabel.Length + 1 + SessionId.Length;
            Span<byte> Data = stackalloc byte[Head + SenderProof.Length];
            Labeled(BeamProtocol.ReceiverProofLabel, SessionId, Data);
            SenderProof.CopyTo(Data.Slice(Head));
            return HMACSHA256.HashData(ReceiverProofKey, Data);
        }

        // whether two proofs are the same, in a time that does not depend on where they differ
        internal static bool SameProof(ReadOnlySpan<byte> Left, ReadOnlySpan<byte> Right) =>
            Left.Length == BeamProtocol.ProofBytes && Right.Length == BeamProtocol.ProofBytes && CryptographicOperations.FixedTimeEquals(Left, Right);

        // a record's associated data: the record's label, a zero byte, sid, the message's type (1 byte) and its body length
        // (4 bytes, big-endian: the ciphertext and the tag)
        internal static byte[] AssociatedData(ReadOnlySpan<byte> SessionId, BeamMessageType Type, int BodyLength)
        {
            int Head = BeamProtocol.RecordLabel.Length + 1 + SessionId.Length;
            byte[] Data = new byte[Head + 1 + 4];
            Labeled(BeamProtocol.RecordLabel, SessionId, Data);
            Data[Head] = (byte)Type;
            BinaryPrimitives.WriteUInt32BigEndian(Data.AsSpan(Head + 1), (uint)BodyLength);
            return Data;
        }

        private static void RecordNonce(ulong Counter, Span<byte> Nonce)
        {
            Nonce.Clear();
            BinaryPrimitives.WriteUInt64BigEndian(Nonce.Slice(BeamProtocol.RecordNonceBytes - 8), Counter);
        }

        internal static byte[] Seal(ReadOnlySpan<byte> Key, ulong Counter, BeamMessageType Type, ReadOnlySpan<byte> SessionId, ReadOnlySpan<byte> Plaintext)
        {
            byte[] Body = new byte[Plaintext.Length + BeamProtocol.TagBytes];
            Span<byte> Nonce = stackalloc byte[BeamProtocol.RecordNonceBytes];
            RecordNonce(Counter, Nonce);
            using var Cipher = new AesGcm(Key, BeamProtocol.TagBytes);
            Cipher.Encrypt(Nonce, Plaintext, Body.AsSpan(0, Plaintext.Length), Body.AsSpan(Plaintext.Length), AssociatedData(SessionId, Type, Body.Length));
            return Body;
        }

        // the plaintext, or null when the key, the counter, the type, the session, the length, the ciphertext or the tag is not
        // the one sealed (one answer for all of them); a plaintext is returned only after its tag was checked
        internal static byte[]? Open(ReadOnlySpan<byte> Key, ulong Counter, BeamMessageType Type, ReadOnlySpan<byte> SessionId, ReadOnlySpan<byte> Body)
        {
            if (Body.Length < BeamProtocol.TagBytes)
            {
                return null;
            }
            int Length = Body.Length - BeamProtocol.TagBytes;
            byte[] Plaintext = new byte[Length];
            Span<byte> Nonce = stackalloc byte[BeamProtocol.RecordNonceBytes];
            RecordNonce(Counter, Nonce);
            try
            {
                using var Cipher = new AesGcm(Key, BeamProtocol.TagBytes);
                Cipher.Decrypt(Nonce, Body.Slice(0, Length), Body.Slice(Length), Plaintext, AssociatedData(SessionId, Type, Body.Length));
                return Plaintext;
            }
            catch (CryptographicException)
            {
                CryptographicOperations.ZeroMemory(Plaintext);
                return null;
            }
        }
    }
}
