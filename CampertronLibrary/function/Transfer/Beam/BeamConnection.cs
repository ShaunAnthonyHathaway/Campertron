using System.Buffers.Binary;
using System.Security.Cryptography;

namespace CampertronLibrary.function.Transfer.Beam
{
    // What the protocol core needs of a connection (v0.4.0's phase 21a): ordered bytes in both directions, read and written
    // asynchronously, cancellable, with an end. Nothing of an address, a port, a listener or how the connection came to be:
    // the tests give an in-memory one, and phase 21b a network one. An abstract class, as the interactive console's terminal
    // is (the tests' seam); the library has no interfaces.
    internal abstract class BeamConnection
    {
        // reads at least one byte and at most the buffer's length; 0 is the end of the peer's bytes. May return fewer bytes
        // than asked (a short read). Throws OperationCanceledException when cancelled, IOException when the connection broke.
        internal abstract ValueTask<int> ReadAsync(Memory<byte> Buffer, CancellationToken Cancel);

        // writes all the bytes, in order, or throws (OperationCanceledException, IOException)
        internal abstract ValueTask WriteAsync(ReadOnlyMemory<byte> Bytes, CancellationToken Cancel);

        // ends this side: its peer reads the end after the bytes already written; safe to call more than once
        internal abstract void Close();
    }

    // A message's frame (v0.4.0-beam.md §Transport): one type byte, a 4-byte big-endian body length, the body. No length is
    // trusted before it is checked, and nothing is read or allocated beyond what the caller's check allows.
    internal static class BeamFrames
    {
        internal static async Task WriteAsync(BeamConnection Connection, BeamMessageType Type, ReadOnlyMemory<byte> Body, CancellationToken Cancel)
        {
            byte[] Frame = new byte[BeamProtocol.FrameHeaderBytes + Body.Length];
            try
            {
                Frame[0] = (byte)Type;
                BinaryPrimitives.WriteUInt32BigEndian(Frame.AsSpan(1), (uint)Body.Length);
                Body.CopyTo(Frame.AsMemory(BeamProtocol.FrameHeaderBytes));
                await Connection.WriteAsync(Frame, Cancel).ConfigureAwait(false);
            }
            finally
            {
                // a frame may hold a proof; an encrypted record needs no clearing, and clearing it costs nothing
                CryptographicOperations.ZeroMemory(Frame);
            }
        }

        // fills the buffer; false when the peer's bytes end first. With Idle, each read must bring a byte within that time
        // (an OperationCanceledException otherwise, as for the caller's own cancellation).
        internal static async Task<bool> ReadExactAsync(BeamConnection Connection, Memory<byte> Buffer, CancellationToken Cancel, TimeProvider? Time = null, TimeSpan? Idle = null)
        {
            int Read = 0;
            while (Read < Buffer.Length)
            {
                int Count;
                if (Idle is TimeSpan IdleTime && Time != null)
                {
                    using var IdleEnd = new CancellationTokenSource(IdleTime, Time);
                    using var Both = CancellationTokenSource.CreateLinkedTokenSource(Cancel, IdleEnd.Token);
                    Count = await Connection.ReadAsync(Buffer.Slice(Read), Both.Token).ConfigureAwait(false);
                }
                else
                {
                    Count = await Connection.ReadAsync(Buffer.Slice(Read), Cancel).ConfigureAwait(false);
                }
                if (Count <= 0 || Count > Buffer.Length - Read)
                {
                    return false;
                }
                Read += Count;
            }
            return true;
        }

        // the next frame's type and body length, or null when the peer's bytes end first. With Idle, each read of the header must
        // bring a byte within that time too, its first byte included (PT3's F-02: the package's 15 seconds without a byte)
        internal static async Task<(BeamMessageType Type, uint Length)?> ReadHeaderAsync(BeamConnection Connection, CancellationToken Cancel, TimeProvider? Time = null, TimeSpan? Idle = null)
        {
            byte[] Header = new byte[BeamProtocol.FrameHeaderBytes];
            if (!await ReadExactAsync(Connection, Header, Cancel, Time, Idle).ConfigureAwait(false))
            {
                return null;
            }
            return ((BeamMessageType)Header[0], BinaryPrimitives.ReadUInt32BigEndian(Header.AsSpan(1)));
        }
    }
}
