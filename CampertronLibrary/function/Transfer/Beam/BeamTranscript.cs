using System.Buffers.Binary;
using System.Numerics;
using System.Security.Cryptography;

namespace CampertronLibrary.function.Transfer.Beam
{
    // A P-256 public key in the one encoding protocol 1 takes (v0.4.0-beam.md §The canonical transcript): the uncompressed point
    // of 65 bytes, 0x04, then X and Y as 32 big-endian bytes each. Refused here, before the platform's import: any other first
    // byte (a compressed or hybrid point), any other length, a coordinate that is not below the curve's prime, and a point that
    // is not on the curve (the curve's own equation). The point at infinity has no such encoding.
    internal static class BeamPoint
    {
        // P-256's field prime and its b, big-endian (FIPS 186-4, D.1.2.3)
        private static readonly byte[] PrimeBytes = Convert.FromHexString("FFFFFFFF00000001000000000000000000000000FFFFFFFFFFFFFFFFFFFFFFFF");
        private static readonly BigInteger Prime = new BigInteger(PrimeBytes, isUnsigned: true, isBigEndian: true);
        private static readonly BigInteger B = new BigInteger(Convert.FromHexString("5AC635D8AA3A93E7B3EBBD55769886BC651D06B0CC53B0F63BCE3C3E27D2604B"), isUnsigned: true, isBigEndian: true);

        internal static bool IsCanonical(ReadOnlySpan<byte> Key)
        {
            if (Key.Length != BeamProtocol.PublicKeyBytes || Key[0] != 0x04)
            {
                return false;
            }
            ReadOnlySpan<byte> XBytes = Key.Slice(1, BeamProtocol.CoordinateBytes);
            ReadOnlySpan<byte> YBytes = Key.Slice(1 + BeamProtocol.CoordinateBytes, BeamProtocol.CoordinateBytes);
            // big-endian bytes of one length compare as the numbers do
            if (XBytes.SequenceCompareTo(PrimeBytes) >= 0 || YBytes.SequenceCompareTo(PrimeBytes) >= 0)
            {
                return false;
            }
            var X = new BigInteger(XBytes, isUnsigned: true, isBigEndian: true);
            var Y = new BigInteger(YBytes, isUnsigned: true, isBigEndian: true);
            // y^2 = x^3 - 3x + b (mod p)
            BigInteger Left = Y * Y % Prime;
            BigInteger Right = ((X * X % Prime * X) - (3 * X) + B) % Prime;
            if (Right.Sign < 0)
            {
                Right += Prime;
            }
            return Left == Right;
        }
    }

    // The Hello, message 1 (sender to receiver, unprotected): the mark, the count n of offered versions (1 to 8), the n versions
    // (2 bytes each, strictly ascending, so none twice), the sender's 32-byte nonce and its public key: exactly 114 + 2n bytes.
    internal sealed class BeamHello
    {
        internal BeamHello(ushort[] Versions, byte[] Nonce, byte[] PublicKey)
        {
            this.Versions = Versions;
            this.Nonce = Nonce;
            this.PublicKey = PublicKey;
        }

        internal ushort[] Versions { get; }
        internal byte[] Nonce { get; }
        internal byte[] PublicKey { get; }

        // whether the values are canonical: 1 to 8 versions from 1 up in strictly ascending order, a 32-byte nonce, a canonical key
        internal bool IsCanonical
        {
            get
            {
                if (Versions.Length < BeamProtocol.MinOfferedVersions || Versions.Length > BeamProtocol.MaxOfferedVersions || Versions[0] == 0)
                {
                    return false;
                }
                for (int i = 1; i < Versions.Length; i++)
                {
                    if (Versions[i] <= Versions[i - 1])
                    {
                        return false;
                    }
                }
                return Nonce.Length == BeamProtocol.NonceBytes && BeamPoint.IsCanonical(PublicKey);
            }
        }

        internal byte[] Write()
        {
            if (!IsCanonical)
            {
                throw new InvalidOperationException("A Hello's values are not canonical.");
            }
            byte[] Body = new byte[BeamProtocol.HelloFixedBytes + 2 * Versions.Length];
            BeamProtocol.Mark.CopyTo(Body);
            int At = BeamProtocol.MarkBytes;
            Body[At++] = (byte)Versions.Length;
            foreach (ushort Version in Versions)
            {
                BinaryPrimitives.WriteUInt16BigEndian(Body.AsSpan(At), Version);
                At += 2;
            }
            Nonce.CopyTo(Body.AsSpan(At));
            At += BeamProtocol.NonceBytes;
            PublicKey.CopyTo(Body.AsSpan(At));
            return Body;
        }

        // the Hello of a body, or null for anything that is not exactly one canonical Hello
        internal static BeamHello? Parse(ReadOnlySpan<byte> Body)
        {
            if (Body.Length < BeamProtocol.HelloFixedBytes + 2 || Body.Length > BeamProtocol.MaxHelloBytes || !Body.Slice(0, BeamProtocol.MarkBytes).SequenceEqual(BeamProtocol.Mark))
            {
                return null;
            }
            int Count = Body[BeamProtocol.MarkBytes];
            if (Count < BeamProtocol.MinOfferedVersions || Count > BeamProtocol.MaxOfferedVersions || Body.Length != BeamProtocol.HelloFixedBytes + 2 * Count)
            {
                return null;
            }
            int At = BeamProtocol.MarkBytes + 1;
            ushort[] Versions = new ushort[Count];
            for (int i = 0; i < Count; i++)
            {
                Versions[i] = BinaryPrimitives.ReadUInt16BigEndian(Body.Slice(At));
                At += 2;
            }
            var Hello = new BeamHello(Versions, Body.Slice(At, BeamProtocol.NonceBytes).ToArray(), Body.Slice(At + BeamProtocol.NonceBytes, BeamProtocol.PublicKeyBytes).ToArray());
            return Hello.IsCanonical ? Hello : null;
        }

        public override string ToString() => "BeamHello: " + Versions.Length + " versions";
    }

    // The Welcome, message 2 (receiver to sender, unprotected): the version selected, the receiver's 32-byte nonce, its public
    // key and its package limit (the greatest package length in bytes, 1 to 1,048,576): exactly 103 bytes.
    internal sealed class BeamWelcome
    {
        internal BeamWelcome(ushort Version, byte[] Nonce, byte[] PublicKey, uint PackageLimit)
        {
            this.Version = Version;
            this.Nonce = Nonce;
            this.PublicKey = PublicKey;
            this.PackageLimit = PackageLimit;
        }

        internal ushort Version { get; }
        internal byte[] Nonce { get; }
        internal byte[] PublicKey { get; }
        internal uint PackageLimit { get; }

        internal bool IsCanonical =>
            Version != 0 && Nonce.Length == BeamProtocol.NonceBytes && BeamPoint.IsCanonical(PublicKey) && PackageLimit >= 1 && PackageLimit <= BeamProtocol.MaxPackageBytes;

        internal byte[] Write()
        {
            if (!IsCanonical)
            {
                throw new InvalidOperationException("A Welcome's values are not canonical.");
            }
            byte[] Body = new byte[BeamProtocol.WelcomeBytes];
            BinaryPrimitives.WriteUInt16BigEndian(Body, Version);
            Nonce.CopyTo(Body.AsSpan(2));
            PublicKey.CopyTo(Body.AsSpan(2 + BeamProtocol.NonceBytes));
            BinaryPrimitives.WriteUInt32BigEndian(Body.AsSpan(2 + BeamProtocol.NonceBytes + BeamProtocol.PublicKeyBytes), PackageLimit);
            return Body;
        }

        internal static BeamWelcome? Parse(ReadOnlySpan<byte> Body)
        {
            if (Body.Length != BeamProtocol.WelcomeBytes)
            {
                return null;
            }
            var Welcome = new BeamWelcome(
                BinaryPrimitives.ReadUInt16BigEndian(Body),
                Body.Slice(2, BeamProtocol.NonceBytes).ToArray(),
                Body.Slice(2 + BeamProtocol.NonceBytes, BeamProtocol.PublicKeyBytes).ToArray(),
                BinaryPrimitives.ReadUInt32BigEndian(Body.Slice(2 + BeamProtocol.NonceBytes + BeamProtocol.PublicKeyBytes)));
            return Welcome.IsCanonical ? Welcome : null;
        }

        public override string ToString() => "BeamWelcome: version " + Version;
    }

    // The canonical transcript T (D146; v0.4.0-beam.md §The canonical transcript): one byte string both peers build from the
    // values of the first two messages, the same bytes on both sides, and the only representation of the handshake that is ever
    // hashed or authenticated. Built from the values, never copied from a message's bytes or serialized from an object; every
    // integer unsigned and big-endian; every field of fixed width but the offered versions, whose count comes before them:
    //   the domain label (28) | the selected version (2) | n (1) | the offered versions (2n) | "sender" (6) | the sender's
    //   nonce (32) | the sender's key (65) | "receiver" (8) | the receiver's nonce (32) | the receiver's key (65) | the package
    //   limit (4): 243 + 2n bytes, at most 259.
    // Only a canonical Hello and Welcome give one, and only when the Welcome selects a version the Hello offered.
    internal static class BeamTranscript
    {
        internal static byte[]? Build(BeamHello Hello, BeamWelcome Welcome)
        {
            if (!Hello.IsCanonical || !Welcome.IsCanonical || Array.IndexOf(Hello.Versions, Welcome.Version) < 0)
            {
                return null;
            }
            byte[] T = new byte[BeamProtocol.TranscriptFixedBytes + 2 * Hello.Versions.Length];
            int At = 0;
            BeamProtocol.TranscriptLabel.CopyTo(T.AsSpan(At));
            At += BeamProtocol.TranscriptLabel.Length;
            BinaryPrimitives.WriteUInt16BigEndian(T.AsSpan(At), Welcome.Version);
            At += 2;
            T[At++] = (byte)Hello.Versions.Length;
            foreach (ushort Version in Hello.Versions)
            {
                BinaryPrimitives.WriteUInt16BigEndian(T.AsSpan(At), Version);
                At += 2;
            }
            BeamProtocol.SenderRole.CopyTo(T.AsSpan(At));
            At += BeamProtocol.SenderRole.Length;
            Hello.Nonce.CopyTo(T.AsSpan(At));
            At += BeamProtocol.NonceBytes;
            Hello.PublicKey.CopyTo(T.AsSpan(At));
            At += BeamProtocol.PublicKeyBytes;
            BeamProtocol.ReceiverRole.CopyTo(T.AsSpan(At));
            At += BeamProtocol.ReceiverRole.Length;
            Welcome.Nonce.CopyTo(T.AsSpan(At));
            At += BeamProtocol.NonceBytes;
            Welcome.PublicKey.CopyTo(T.AsSpan(At));
            At += BeamProtocol.PublicKeyBytes;
            BinaryPrimitives.WriteUInt32BigEndian(T.AsSpan(At), Welcome.PackageLimit);
            At += 4;
            if (At != T.Length)
            {
                throw new InvalidOperationException("The canonical transcript's length is wrong.");
            }
            return T;
        }

        // the session's identity: sid = SHA-256(T)
        internal static byte[] SessionId(ReadOnlySpan<byte> T) => SHA256.HashData(T);
    }
}
