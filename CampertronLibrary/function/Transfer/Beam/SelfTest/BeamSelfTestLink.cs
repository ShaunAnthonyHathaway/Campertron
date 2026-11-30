using System.Threading.Channels;

namespace CampertronLibrary.function.Transfer.Beam.SelfTest
{
    // The release self-test's in-memory connection (Beam's native validation, TD-73): two bounded one-way queues of byte
    // chunks between a sender session and a receiver session of the production core, so the whole exchange runs once without a
    // socket. It carries bytes only and knows nothing of the protocol; for the tamper check it may change one byte at one
    // offset of the sender's direction. Nothing is buffered beyond a few chunks: a writer waits while the queue is full.
    internal sealed class BeamSelfTestLink
    {
        private const int Chunks = 8;

        internal BeamSelfTestLink(long? ChangeAt = null)
        {
            var ToReceiver = Channel.CreateBounded<byte[]>(new BoundedChannelOptions(Chunks) { SingleReader = true, SingleWriter = true });
            var ToSender = Channel.CreateBounded<byte[]>(new BoundedChannelOptions(Chunks) { SingleReader = true, SingleWriter = true });
            Sender = new End(ToSender, ToReceiver, ChangeAt);
            Receiver = new End(ToReceiver, ToSender, null);
        }

        internal BeamConnection Sender { get; }
        internal BeamConnection Receiver { get; }

        private sealed class End : BeamConnection
        {
            private readonly Channel<byte[]> Incoming;
            private readonly Channel<byte[]> Outgoing;
            private readonly long? ChangeAt;
            private byte[] Left = Array.Empty<byte>();
            private int LeftAt;
            private long Written;

            internal End(Channel<byte[]> Incoming, Channel<byte[]> Outgoing, long? ChangeAt)
            {
                this.Incoming = Incoming;
                this.Outgoing = Outgoing;
                this.ChangeAt = ChangeAt;
            }

            internal override async ValueTask<int> ReadAsync(Memory<byte> Buffer, CancellationToken Cancel)
            {
                if (LeftAt >= Left.Length)
                {
                    try
                    {
                        Left = await Incoming.Reader.ReadAsync(Cancel).ConfigureAwait(false);
                        LeftAt = 0;
                    }
                    catch (ChannelClosedException)
                    {
                        // the peer's end, after its bytes
                        return 0;
                    }
                }
                int Count = Math.Min(Buffer.Length, Left.Length - LeftAt);
                Left.AsSpan(LeftAt, Count).CopyTo(Buffer.Span);
                LeftAt += Count;
                return Count;
            }

            internal override async ValueTask WriteAsync(ReadOnlyMemory<byte> Bytes, CancellationToken Cancel)
            {
                if (Bytes.IsEmpty)
                {
                    return;
                }
                byte[] Copy = Bytes.ToArray();
                if (ChangeAt is long At && At >= Written && At < Written + Copy.Length)
                {
                    Copy[At - Written] ^= 0x01;
                }
                Written += Copy.Length;
                try
                {
                    await Outgoing.Writer.WriteAsync(Copy, Cancel).ConfigureAwait(false);
                }
                catch (ChannelClosedException)
                {
                    throw new IOException("The self-test's connection is closed.");
                }
            }

            internal override void Close()
            {
                // the peer reads the end after the bytes already written; a write to this side fails from now on
                Outgoing.Writer.TryComplete();
                Incoming.Writer.TryComplete();
            }
        }
    }
}
