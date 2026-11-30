using System.Net;
using System.Net.Sockets;
using CampertronLibrary.function.Transfer.Beam;
using CampertronLibrary.function.Transfer.Beam.Network;
using static CampertronUnitTests.function.Beam.BeamTesting;

namespace CampertronUnitTests.function.Beam.Network
{
    // The TCP adapter of the core's connection (v0.4.0's phase 21b; v0.4.0-beam.md §Transport): the same bytes in the same order,
    // short reads and one-byte writes, frames that come together or apart, a half-close, a reset, cancellation, both directions at
    // once, a close from any side and a fixed failure. Loopback only; the core's own sessions and vectors.
    public class BeamTcpConnectionTests
    {
        // a connected pair of loopback sockets
        private static async Task<(Socket Client, Socket Server)> Pair(IPAddress? On = null)
        {
            IPAddress Address = LoopbackOnly.Check(On ?? BeamNet.V4);
            using var Listening = new Socket(Address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
            Listening.Bind(new IPEndPoint(Address, 0));
            Listening.Listen(1);
            Task<Socket> Accept = Listening.AcceptAsync();
            Socket Client = await BeamNet.Connect((IPEndPoint)Listening.LocalEndPoint!);
            return (Client, await Accept.WaitAsync(Guard));
        }

        // a connection that records what came out of its reads
        private sealed class Recording : BeamConnection
        {
            private readonly BeamConnection Inner;
            internal readonly List<byte> Read = new List<byte>();
            internal Recording(BeamConnection Inner) => this.Inner = Inner;

            internal override async ValueTask<int> ReadAsync(Memory<byte> Buffer, CancellationToken Cancel)
            {
                int Count = await Inner.ReadAsync(Buffer, Cancel);
                lock (Read)
                {
                    Read.AddRange(Buffer.Span.Slice(0, Math.Max(0, Count)).ToArray());
                }
                return Count;
            }

            internal override ValueTask WriteAsync(ReadOnlyMemory<byte> Bytes, CancellationToken Cancel) => Inner.WriteAsync(Bytes, Cancel);
            internal override void Close() => Inner.Close();
        }

        [Test]
        public async Task TheVectors_CrossRealTcp_ByteForByte_InBothDirections()
        {
            (Socket Client, Socket Server) = await Pair();
            var SenderSide = new Recording(new BeamTcpConnection(Client));
            var ReceiverSide = new Recording(new BeamTcpConnection(Server));
            var Sender = new BeamSender(SenderSide, BeamVectors.EnteredCode, (T, L) => BeamVectors.Package, SenderVector());
            var Receiver = new BeamReceiver(ReceiverSide, BeamVectors.Code, (B, T) => BeamReceiptCode.Received, ReceiverVector());
            Task<BeamReceived> Got = Task.Run(() => Receiver.RunAsync());
            BeamResult Sent = await Task.Run(() => Sender.RunAsync()).WaitAsync(Guard);
            using BeamReceived Received = await Got.WaitAsync(Guard);
            Assert.That(Sent.Completed && Received.Completed, Is.True, Sent + " / " + Received);
            // what each side read is exactly what the other's vector writes: TCP changed, dropped and added nothing
            Assert.That(ReceiverSide.Read, Is.EqualTo(BeamVectors.ToReceiver));
            Assert.That(SenderSide.Read, Is.EqualTo(BeamVectors.ToSender));
            Assert.That(Received.Package, Is.EqualTo(BeamVectors.Package));
        }

        [TestCase(1)]
        [TestCase(5)]
        [TestCase(65_536)]
        public async Task TheVectors_ThroughARelay_InPiecesOfAnySize_ByteForByte(int Piece)
        {
            using var Listening = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            Listening.Bind(new IPEndPoint(BeamNet.V4, 0));
            Listening.Listen(1);
            await using var Relay = new Relay((IPEndPoint)Listening.LocalEndPoint!) { Piece = Piece }.Started();
            Socket ToRelay = await BeamNet.Connect(Relay.Endpoint);
            Task<BeamReceived> Got = Task.Run(async () =>
            {
                Socket Server = await Listening.AcceptAsync();
                return await new BeamReceiver(new BeamTcpConnection(Server), BeamVectors.Code, (B, T) => BeamReceiptCode.Received, ReceiverVector()).RunAsync();
            });
            BeamResult Sent = await Task.Run(() => new BeamSender(new BeamTcpConnection(ToRelay), BeamVectors.EnteredCode, (T, L) => BeamVectors.Package, SenderVector()).RunAsync()).WaitAsync(Guard);
            using BeamReceived Received = await Got.WaitAsync(Guard);
            Assert.That(Sent.Completed && Received.Completed, Is.True);
            Assert.That(Relay.Received(true), Is.EqualTo(BeamVectors.ToReceiver));
            Assert.That(Relay.Received(false), Is.EqualTo(BeamVectors.ToSender));
        }

        [Test]
        public async Task ShortReads_OneByteWrites_AndFramesThatComeTogether_AreTheSameBytes()
        {
            (Socket Client, Socket Server) = await Pair();
            var A = new BeamTcpConnection(Client);
            var B = new BeamTcpConnection(Server);
            byte[] Two = BeamVectors.ToReceiver;
            // one byte at a time from A
            Task Writes = Task.Run(async () =>
            {
                for (int i = 0; i < Two.Length; i++)
                {
                    await A.WriteAsync(Two.AsMemory(i, 1), default);
                }
            });
            // read in pieces of 1 to 7 bytes, never more than asked
            var Got = new List<byte>();
            byte[] Buffer = new byte[7];
            int Size = 1;
            while (Got.Count < Two.Length)
            {
                int Count = await B.ReadAsync(Buffer.AsMemory(0, Size), default).AsTask().WaitAsync(Guard);
                Assert.That(Count, Is.InRange(1, Size));
                Got.AddRange(Buffer.Take(Count));
                Size = Size % 7 + 1;
            }
            await Writes.WaitAsync(Guard);
            Assert.That(Got, Is.EqualTo(Two));
            // every frame at once: the core's frame reader takes exactly one header at a time
            await A.WriteAsync(Two, default);
            var Header = await BeamFrames.ReadHeaderAsync(B, default).WaitAsync(Guard);
            Assert.That(Header!.Value.Type, Is.EqualTo(BeamMessageType.Hello));
            Assert.That(Header.Value.Length, Is.EqualTo(116u));
            byte[] Body = new byte[116];
            Assert.That(await BeamFrames.ReadExactAsync(B, Body, default).WaitAsync(Guard), Is.True);
            Assert.That(Body, Is.EqualTo(BeamVectors.Hello));
            A.Close();
            B.Close();
        }

        [Test]
        public async Task ALargeWrite_IsDeliveredWhole_WhileTheOtherDirectionMovesToo()
        {
            (Socket Client, Socket Server) = await Pair();
            var A = new BeamTcpConnection(Client);
            var B = new BeamTcpConnection(Server);
            byte[] Big = Package(BeamProtocol.MaxPackageBytes + BeamProtocol.TagBytes + BeamProtocol.FrameHeaderBytes);
            byte[] Back = Package(100_000);
            // both directions at once, each read a little at a time
            async Task<byte[]> ReadAll(BeamConnection From, int Length)
            {
                byte[] Into = new byte[Length];
                int At = 0;
                while (At < Length)
                {
                    int Count = await From.ReadAsync(Into.AsMemory(At, Math.Min(4096, Length - At)), default);
                    Assert.That(Count, Is.GreaterThan(0));
                    At += Count;
                }
                return Into;
            }
            Task WriteA = A.WriteAsync(Big, default).AsTask();
            Task WriteB = B.WriteAsync(Back, default).AsTask();
            Task<byte[]> ReadB = ReadAll(B, Big.Length);
            Task<byte[]> ReadA = ReadAll(A, Back.Length);
            await Task.WhenAll(WriteA, WriteB, ReadA, ReadB).WaitAsync(Guard);
            Assert.That(await ReadB, Is.EqualTo(Big));
            Assert.That(await ReadA, Is.EqualTo(Back));
            A.Close();
            B.Close();
        }

        [Test]
        public async Task AHalfClose_EndsOneDirection_AndTheOtherStillCarriesItsBytes()
        {
            (Socket Client, Socket Server) = await Pair();
            var A = new BeamTcpConnection(Client);
            var B = new BeamTcpConnection(Server);
            await A.WriteAsync(new byte[] { 1, 2, 3 }, default);
            Client.Shutdown(SocketShutdown.Send);
            byte[] Buffer = new byte[8];
            int Count = 0, Total = 0;
            while ((Count = await B.ReadAsync(Buffer.AsMemory(Total), default).AsTask().WaitAsync(Guard)) > 0)
            {
                Total += Count;
            }
            Assert.That(Total, Is.EqualTo(3));
            Assert.That(Count, Is.EqualTo(0), "the end after the bytes");
            // the other direction is open
            await B.WriteAsync(new byte[] { 9, 8 }, default);
            Assert.That(await A.ReadAsync(Buffer, default).AsTask().WaitAsync(Guard), Is.EqualTo(2));
            // Close ends this side after the bytes already written: the peer reads them, then the end
            await B.WriteAsync(new byte[] { 7 }, default);
            B.Close();
            Assert.That(await BeamNet.ReadToEnd(Client), Is.EqualTo(new byte[] { 7 }));
            A.Close();
        }

        [Test]
        public async Task AReset_OrALocalClose_IsOneFixedFailure_NeverTheSystemsText()
        {
            (Socket Client, Socket Server) = await Pair();
            var B = new BeamTcpConnection(Server);
            // the peer resets the connection
            Client.LingerState = new LingerOption(true, 0);
            Client.Dispose();
            var Failure = Assert.CatchAsync<IOException>(async () =>
            {
                byte[] Buffer = new byte[4];
                // a reset reads as an end on some systems and as a failure on others: a write after it fails everywhere
                while (await B.ReadAsync(Buffer, default) > 0)
                {
                }
                for (int i = 0; i < 100; i++)
                {
                    await B.WriteAsync(new byte[1024], default);
                }
            });
            Assert.That(Failure!.Message, Is.EqualTo("The Beam connection broke."));
            Assert.That(Failure.InnerException, Is.Null);
            B.Close();

            // a read or write after this side's own close fails the same way
            (Client, Server) = await Pair();
            var A = new BeamTcpConnection(Client);
            A.Close();
            A.Close();
            Assert.That(A.IsClosed, Is.True);
            Assert.That(Assert.CatchAsync<IOException>(async () => await A.ReadAsync(new byte[1], default))!.Message, Is.EqualTo("The Beam connection broke."));
            Assert.That(Assert.CatchAsync<IOException>(async () => await A.WriteAsync(new byte[1], default))!.Message, Is.EqualTo("The Beam connection broke."));
            Assert.That(await BeamNet.ReadToEnd(Server), Is.Empty);
            Server.Dispose();
        }

        [Test]
        public async Task ACancellation_EndsAWaitingReadOrWrite_AsACancellation()
        {
            (Socket Client, Socket Server) = await Pair();
            var A = new BeamTcpConnection(Client);
            using var Cancel = new CancellationTokenSource();
            ValueTask<int> Waiting = A.ReadAsync(new byte[16], Cancel.Token);
            Assert.That(Waiting.IsCompleted, Is.False);
            Cancel.Cancel();
            Assert.CatchAsync<OperationCanceledException>(async () => await Waiting.AsTask().WaitAsync(Guard));
            // an already cancelled token: no read or write at all
            Assert.CatchAsync<OperationCanceledException>(async () => await A.WriteAsync(new byte[] { 1 }, Cancel.Token));
            A.Close();
            Server.Dispose();
            // an empty buffer is a caller's mistake, not an end
            (Client, Server) = await Pair();
            var B = new BeamTcpConnection(Client);
            Assert.ThrowsAsync<ArgumentException>(async () => await B.ReadAsync(Memory<byte>.Empty, default));
            B.Close();
            Server.Dispose();
        }

        [Test]
        public async Task OverIPv6Loopback_TheSameExchange()
        {
            BeamNet.RequireIPv6();
            (Socket Client, Socket Server) = await Pair(BeamNet.V6);
            Assert.That(((IPEndPoint)Client.RemoteEndPoint!).Address, Is.EqualTo(IPAddress.IPv6Loopback));
            var Sender = new BeamSender(new BeamTcpConnection(Client), BeamVectors.EnteredCode, (T, L) => BeamVectors.Package, SenderVector());
            var Receiver = new BeamReceiver(new BeamTcpConnection(Server), BeamVectors.Code, (B, T) => BeamReceiptCode.Received, ReceiverVector());
            Task<BeamReceived> Got = Task.Run(() => Receiver.RunAsync());
            BeamResult Sent = await Task.Run(() => Sender.RunAsync()).WaitAsync(Guard);
            using BeamReceived Received = await Got.WaitAsync(Guard);
            Assert.That(Sent.Completed && Received.Completed, Is.True);
            Assert.That(Received.Package, Is.EqualTo(BeamVectors.Package));
        }

        [Test]
        public async Task AByteChangedOnTheWire_InAnyMessage_NeverCompletesEitherSide()
        {
            // the first byte of each message's body, and the last byte of the stream, in each direction
            var Offsets = new List<(bool Forward, long At)>
            {
                (true, 5), (true, 120), (true, 121 + 5), (true, 121 + 36), (true, 121 + 37 + 5), (true, BeamVectors.ToReceiver.Length - 1),
                (false, 5), (false, 107), (false, 108 + 5), (false, BeamVectors.ToSender.Length - 1)
            };
            foreach ((bool Forward, long At) in Offsets)
            {
                using var Listening = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                Listening.Bind(new IPEndPoint(BeamNet.V4, 0));
                Listening.Listen(1);
                await using var Relay = new Relay((IPEndPoint)Listening.LocalEndPoint!)
                {
                    Change = (F, O, B) => F == Forward && O == At ? (byte)(B ^ 0x01) : B
                }.Started();
                Socket ToRelay = await BeamNet.Connect(Relay.Endpoint);
                var Time = new ManualTime();
                Task<BeamReceived> Got = Task.Run(async () =>
                {
                    Socket Server = await Listening.AcceptAsync();
                    return await new BeamReceiver(new BeamTcpConnection(Server), BeamVectors.Code, (B, T) => BeamReceiptCode.Received, ReceiverVector(Time)).RunAsync();
                });
                Task<BeamResult> Sent = Task.Run(() => new BeamSender(new BeamTcpConnection(ToRelay), BeamVectors.EnteredCode, (T, L) => BeamVectors.Package, SenderVector(Time)).RunAsync());
                // each side ends by a refusal or the other's close: no time limit is needed (the clock never moves)
                await Task.WhenAll(Sent, Got).WaitAsync(Guard);
                using BeamReceived Received = await Got;
                string Where = (Forward ? "to the receiver " : "to the sender ") + At;
                Assert.That((await Sent).Completed, Is.False, Where);
                // the receiver delivers only when the change was in the receipt, after it delivered (the Welcome is 108 bytes
                // framed, the receiver's proof 37)
                Assert.That(Received.Completed, Is.EqualTo(!Forward && At >= 108 + 37), Where);
            }
        }
    }
}
