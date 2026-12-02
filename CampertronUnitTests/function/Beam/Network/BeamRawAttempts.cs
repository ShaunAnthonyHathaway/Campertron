using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using CampertronLibrary.function.Transfer.Beam;

namespace CampertronUnitTests.function.Beam.Network
{
    // A sender that never pairs, over loopback TCP, in protocol 1's own frames (PT3's F-03 and F-04): what a port probe, another
    // program, a sender of another version or a wrong code does to a receiver that listens. One file, compiled into the unit, GUI
    // and web suites (their projects link it), so that each receiver meets the same attempts. Loopback only; nothing is sent but
    // these frames, and no attempt can pair (it has no code).
    internal static class BeamRawAttempts
    {
        internal enum Kind
        {
            // a connection closed before its Hello (a port probe)
            ConnectAndLeave,
            // a right Hello, then closed before the Welcome is read
            HelloAndLeave,
            // a right Hello and the Welcome read, then closed before a proof
            WelcomeAndLeave,
            // a Hello that offers only protocol 2: the receiver refuses it (no common version)
            OtherVersion,
            // a right Hello, the Welcome, then a proof that is wrong: the receiver refuses it (the pairing failed)
            WrongProof
        }

        private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

        // the attempt, to the receiver's port on a loopback address; the refusal's byte when the receiver answered one
        internal static async Task<byte?> Run(int Port, Kind What, IPAddress? At = null)
        {
            using Socket Peer = await Connect(Port, At);
            byte? Refusal = null;
            if (What != Kind.ConnectAndLeave)
            {
                using BeamKeyPair Pair = BeamKeyPair.Create();
                ushort Version = What == Kind.OtherVersion ? (ushort)2 : BeamProtocol.Version;
                await Send(Peer, BeamMessageType.Hello, new BeamHello(new[] { Version }, RandomNumberGenerator.GetBytes(32), Pair.PublicKey).Write());
                if (What == Kind.OtherVersion)
                {
                    Refusal = await ReadRefusal(Peer);
                }
                else if (What is Kind.WelcomeAndLeave or Kind.WrongProof)
                {
                    (BeamMessageType Type, byte[] _) = await Read(Peer);
                    Assert.That(Type, Is.EqualTo(BeamMessageType.Welcome), "the receiver's Welcome");
                    if (What == Kind.WrongProof)
                    {
                        await Send(Peer, BeamMessageType.SenderProof, RandomNumberGenerator.GetBytes(BeamProtocol.ProofBytes));
                        Refusal = await ReadRefusal(Peer);
                    }
                }
            }
            Peer.Close();
            return Refusal;
        }

        // where a held sender stops in its handshake: connected and nothing sent, its Hello sent (the Welcome not read), or the
        // Welcome read and no proof sent
        internal enum Stage
        {
            BeforeHello,
            AfterHello,
            BeforeProof
        }

        // a sender in its handshake that stays there until the test closes it: the receiver is busy for every other connection
        // meanwhile, and takes it back to listening when it leaves
        internal static async Task<Socket> Hold(int Port, Stage Until = Stage.BeforeProof, IPAddress? At = null)
        {
            Socket Peer = await Connect(Port, At);
            try
            {
                if (Until != Stage.BeforeHello)
                {
                    using BeamKeyPair Pair = BeamKeyPair.Create();
                    await Send(Peer, BeamMessageType.Hello, new BeamHello(new[] { BeamProtocol.Version }, RandomNumberGenerator.GetBytes(32), Pair.PublicKey).Write());
                }
                if (Until == Stage.BeforeProof)
                {
                    (BeamMessageType Type, byte[] _) = await Read(Peer);
                    Assert.That(Type, Is.EqualTo(BeamMessageType.Welcome));
                }
                return Peer;
            }
            catch
            {
                Peer.Dispose();
                throw;
            }
        }

        // another connection while one is held: a right Hello, answered "busy" (the refusal's byte)
        internal static async Task<byte?> Busy(int Port, IPAddress? At = null)
        {
            using Socket Peer = await Connect(Port, At);
            using BeamKeyPair Pair = BeamKeyPair.Create();
            await Send(Peer, BeamMessageType.Hello, new BeamHello(new[] { BeamProtocol.Version }, RandomNumberGenerator.GetBytes(32), Pair.PublicKey).Write());
            byte? Refusal = await ReadRefusal(Peer);
            Peer.Close();
            return Refusal;
        }

        private static async Task<Socket> Connect(int Port, IPAddress? At)
        {
            IPAddress Address = At ?? IPAddress.Loopback;
            Assert.That(IPAddress.IsLoopback(Address), Is.True, "a raw attempt goes to a loopback address only");
            var Peer = new Socket(Address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
            try
            {
                await Peer.ConnectAsync(new IPEndPoint(Address, Port)).WaitAsync(Limit);
                return Peer;
            }
            catch
            {
                Peer.Dispose();
                throw;
            }
        }

        private static async Task Send(Socket Peer, BeamMessageType Type, byte[] Body)
        {
            byte[] Frame = new byte[BeamProtocol.FrameHeaderBytes + Body.Length];
            Frame[0] = (byte)Type;
            BinaryPrimitives.WriteUInt32BigEndian(Frame.AsSpan(1), (uint)Body.Length);
            Body.CopyTo(Frame, BeamProtocol.FrameHeaderBytes);
            await Peer.SendAsync(Frame, SocketFlags.None).WaitAsync(Limit);
        }

        private static async Task<byte?> ReadRefusal(Socket Peer)
        {
            (BeamMessageType Type, byte[] Body) = await Read(Peer);
            Assert.That(Type, Is.EqualTo(BeamMessageType.Refusal), "the receiver's refusal");
            return Body[0];
        }

        private static async Task<(BeamMessageType Type, byte[] Body)> Read(Socket Peer)
        {
            byte[] Header = await Exact(Peer, BeamProtocol.FrameHeaderBytes);
            uint Length = BinaryPrimitives.ReadUInt32BigEndian(Header.AsSpan(1));
            Assert.That(Length, Is.LessThanOrEqualTo(1024u), "a handshake's message");
            return ((BeamMessageType)Header[0], await Exact(Peer, (int)Length));
        }

        private static async Task<byte[]> Exact(Socket Peer, int Count)
        {
            byte[] Buffer = new byte[Count];
            int Read = 0;
            while (Read < Count)
            {
                int Got = await Peer.ReceiveAsync(Buffer.AsMemory(Read), SocketFlags.None).AsTask().WaitAsync(Limit);
                Assert.That(Got, Is.GreaterThan(0), "the receiver closed before its answer");
                Read += Got;
            }
            return Buffer;
        }
    }
}
