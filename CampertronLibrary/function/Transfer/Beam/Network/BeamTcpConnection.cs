using System.Net.Sockets;

namespace CampertronLibrary.function.Transfer.Beam.Network
{
    // A connected TCP socket as the protocol core's connection (v0.4.0's phase 21b): the same ordered bytes in both directions
    // that the core reads and writes, and nothing else. No framing, buffering, read-ahead or time limit of its own: a read asks
    // the system for at most the buffer the core gives (so nothing beyond the message the core expects is ever taken off the
    // socket), a write loops until every byte was handed to the system, and the core's own limits and cancellation govern both.
    // It owns its socket: Close ends this side after the bytes already written and releases the socket, once, from any thread.
    // A broken socket is an IOException with a fixed text, never the system's; a cancellation is an OperationCanceledException.
    internal sealed class BeamTcpConnection : BeamConnection
    {
        private readonly Socket Socket;
        private int Closed;

        internal BeamTcpConnection(Socket Socket)
        {
            this.Socket = Socket ?? throw new ArgumentNullException(nameof(Socket));
            try
            {
                // the handshake's small messages go out at once, without waiting for an acknowledgement
                Socket.NoDelay = true;
            }
            catch (Exception ex) when (ex is SocketException || ex is ObjectDisposedException)
            {
                // a socket that is already gone fails at its first read or write
            }
        }

        internal bool IsClosed => Volatile.Read(ref Closed) != 0;

        internal override async ValueTask<int> ReadAsync(Memory<byte> Buffer, CancellationToken Cancel)
        {
            if (Buffer.IsEmpty)
            {
                throw new ArgumentException("A read needs room for a byte.", nameof(Buffer));
            }
            try
            {
                return await Socket.ReceiveAsync(Buffer, SocketFlags.None, Cancel).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is SocketException || ex is ObjectDisposedException)
            {
                Cancel.ThrowIfCancellationRequested();
                throw Broken();
            }
        }

        internal override async ValueTask WriteAsync(ReadOnlyMemory<byte> Bytes, CancellationToken Cancel)
        {
            int At = 0;
            try
            {
                while (At < Bytes.Length)
                {
                    int Sent = await Socket.SendAsync(Bytes.Slice(At), SocketFlags.None, Cancel).ConfigureAwait(false);
                    if (Sent <= 0)
                    {
                        throw Broken();
                    }
                    At += Sent;
                }
            }
            catch (Exception ex) when (ex is SocketException || ex is ObjectDisposedException)
            {
                Cancel.ThrowIfCancellationRequested();
                throw Broken();
            }
        }

        internal override void Close()
        {
            if (Interlocked.Exchange(ref Closed, 1) != 0)
            {
                return;
            }
            try
            {
                // the peer reads the end after the bytes already written
                Socket.Shutdown(SocketShutdown.Send);
            }
            catch (Exception ex) when (ex is SocketException || ex is ObjectDisposedException)
            {
                // a connection that is already broken needs no end of its own
            }
            Socket.Dispose();
        }

        private static IOException Broken() => new IOException("The Beam connection broke.");
    }
}
