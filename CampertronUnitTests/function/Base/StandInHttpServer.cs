using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace CampertronUnitTests.function.Base
{
    // An HTTP server on 127.0.0.1 that answers as the test says and can stop at any point (TD-94): it says when it has a
    // whole request and when the client has ended a connection, so a test waits for that and not for a time. It never ends a
    // connection that is to stall; Dispose ends whatever is left and waits for it, so no test leaves a listener behind.
    internal sealed class StandInHttpServer : IDisposable
    {
        // what one connection gets: After a pause (none by default) Answer's bytes, then one more byte every Drip, if given;
        // then the server closes (Closes) or says nothing more. Asks false: it never reads the request
        internal sealed record Reply(string Answer, bool Closes = false, TimeSpan After = default, TimeSpan Drip = default, bool Asks = true);

        internal const string Stored = "{\"id\":\"ok1\",\"event\":\"message\"}";
        // a whole answer with its length
        internal static string Whole(string Body = Stored, int Status = 200, string Extra = "") =>
            "HTTP/1.1 " + Status + " X\r\nContent-Type: application/json\r\nContent-Length: " + Encoding.UTF8.GetByteCount(Body) + "\r\n" + Extra + "\r\n" + Body;
        // a 200's head, whatever follows it
        internal static string Head(string Headers) => "HTTP/1.1 200 OK\r\nContent-Type: application/json\r\n" + Headers + "\r\n";

        private readonly TcpListener Listener = new(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource Quit = new();
        private readonly Func<int, Reply> Replies;
        private readonly ConcurrentBag<Task> Connections_ = new();
        private readonly Task Accepting;
        private int Accepted;

        // released once for each whole request, and once for each connection the client ended
        internal readonly SemaphoreSlim Asked = new(0), Ended = new(0);
        internal readonly ConcurrentQueue<string> Requests = new();
        // a server that does not read its request (Asks false) reads what came, to the connection's end, once this is set
        internal readonly TaskCompletionSource ReadNow = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal int Connections => Volatile.Read(ref Accepted);
        internal int Port { get; }
        internal string Address => "http://127.0.0.1:" + Port;

        internal StandInHttpServer(Reply Always) : this(Number => Always) { }

        // Replies: by the connection's number, from 1
        internal StandInHttpServer(Func<int, Reply> Replies)
        {
            this.Replies = Replies;
            Listener.Start();
            Port = ((IPEndPoint)Listener.LocalEndpoint).Port;
            Accepting = Task.Run(async () =>
            {
                try
                {
                    while (true)
                    {
                        Socket Client = await Listener.AcceptSocketAsync(Quit.Token);
                        int Number = Interlocked.Increment(ref Accepted);
                        Connections_.Add(Task.Run(() => Serve(Client, this.Replies(Number))));
                    }
                }
                catch (Exception ex) when (ex is OperationCanceledException or SocketException or ObjectDisposedException)
                {
                }
            });
        }

        private async Task Serve(Socket Client, Reply Reply)
        {
            using (Client)
            {
                try
                {
                    var Buffer = new byte[65536];
                    if (!Reply.Asks)
                    {
                        await ReadNow.Task.WaitAsync(Quit.Token);
                        await UntilTheClientEnds(Client, Buffer);
                        return;
                    }
                    if (!await ReadRequest(Client, Buffer))
                    {
                        Ended.Release();
                        return;
                    }
                    Asked.Release();
                    if (Reply.After > TimeSpan.Zero)
                    {
                        await Task.Delay(Reply.After, Quit.Token);
                    }
                    await Client.SendAsync(Encoding.UTF8.GetBytes(Reply.Answer), Quit.Token);
                    if (Reply.Closes)
                    {
                        Client.Shutdown(SocketShutdown.Send);
                    }
                    using var Dripping = CancellationTokenSource.CreateLinkedTokenSource(Quit.Token);
                    Task Drip = Reply.Drip > TimeSpan.Zero ? SendSlowly(Client, Reply.Drip, Dripping.Token) : Task.CompletedTask;
                    await UntilTheClientEnds(Client, Buffer);
                    Dripping.Cancel();
                    await Drip;
                }
                catch (SocketException)
                {
                    // the client ended the connection before or while it was answered
                    Ended.Release();
                }
                catch (OperationCanceledException)
                {
                }
            }
        }

        private async Task UntilTheClientEnds(Socket Client, byte[] Buffer)
        {
            try
            {
                while (await Client.ReceiveAsync(Buffer, Quit.Token) > 0)
                {
                }
            }
            catch (SocketException)
            {
            }
            Ended.Release();
        }

        private static async Task SendSlowly(Socket Client, TimeSpan Every, CancellationToken Stop)
        {
            try
            {
                while (true)
                {
                    await Task.Delay(Every, Stop);
                    await Client.SendAsync(new[] { (byte)' ' }, Stop);
                }
            }
            catch (Exception ex) when (ex is OperationCanceledException or SocketException)
            {
            }
        }

        private async Task<bool> ReadRequest(Socket Client, byte[] Buffer)
        {
            var Raw = new MemoryStream();
            while (true)
            {
                string Text = Encoding.Latin1.GetString(Raw.ToArray());
                int End = Text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
                if (End >= 0)
                {
                    var Length = System.Text.RegularExpressions.Regex.Match(Text[..End], "Content-Length: ([0-9]+)");
                    if (Raw.Length >= End + 4 + (Length.Success ? int.Parse(Length.Groups[1].Value) : 0))
                    {
                        Requests.Enqueue(Encoding.UTF8.GetString(Raw.ToArray()));
                        return true;
                    }
                }
                int Count;
                try
                {
                    Count = await Client.ReceiveAsync(Buffer, Quit.Token);
                }
                catch (SocketException)
                {
                    return false;
                }
                if (Count == 0)
                {
                    return false;
                }
                Raw.Write(Buffer, 0, Count);
            }
        }

        public void Dispose()
        {
            // the accepts end first, by their token, and the listener after them: an accept asked of a stopped listener throws
            // InvalidOperationException, which a loop between two accepts met when the listener was stopped first
            Quit.Cancel();
            Accepting.Wait(TimeSpan.FromSeconds(30));
            Listener.Stop();
            Task.WhenAll(Connections_).Wait(TimeSpan.FromSeconds(30));
        }
    }

    // a provider's own handler, watched: when the answer's head is there, when a read waits after AfterBytes of the body,
    // the token the body's reads get, and what was let go. Nothing it forwards is changed
    internal sealed class WatchedHandler : DelegatingHandler
    {
        internal WatchedHandler(HttpMessageHandler Inner, int AfterBytes = 0) : base(Inner)
        {
            this.AfterBytes = AfterBytes;
        }
        private readonly int AfterBytes;
        internal readonly ManualResetEventSlim HeadCame = new(false), Reading = new(false);
        internal CancellationToken ReadToken;
        internal int Unfinished, Disposed, BodiesDisposed;

        protected override HttpResponseMessage Send(HttpRequestMessage Request, CancellationToken Cancel)
        {
            HttpResponseMessage Answer = base.Send(Request, Cancel);
            HttpContent Original = Answer.Content;
            Answer.Content = new StreamContent(new Body(this, Original));
            HeadCame.Set();
            return Answer;
        }

        protected override void Dispose(bool Disposing)
        {
            Interlocked.Increment(ref Disposed);
            base.Dispose(Disposing);
        }

        private sealed class Body : Stream
        {
            private readonly WatchedHandler Owner;
            private readonly HttpContent Original;
            private readonly Stream Bytes;
            private int Count;
            internal Body(WatchedHandler Owner, HttpContent Original)
            {
                this.Owner = Owner;
                this.Original = Original;
                Bytes = Original.ReadAsStream();
            }
            private void Begin(CancellationToken Cancel)
            {
                Owner.ReadToken = Cancel;
                Interlocked.Increment(ref Owner.Unfinished);
            }
            private int End(int Read)
            {
                Count += Read;
                return Read;
            }
            public override int Read(byte[] Buffer, int Offset, int Length)
            {
                Begin(default);
                try
                {
                    if (Count >= Owner.AfterBytes)
                    {
                        Owner.Reading.Set();
                    }
                    return End(Bytes.Read(Buffer, Offset, Length));
                }
                finally
                {
                    Interlocked.Decrement(ref Owner.Unfinished);
                }
            }
            public override async ValueTask<int> ReadAsync(Memory<byte> Buffer, CancellationToken Cancel = default)
            {
                Begin(Cancel);
                try
                {
                    ValueTask<int> Asked = Bytes.ReadAsync(Buffer, Cancel);
                    if (Count >= Owner.AfterBytes)
                    {
                        Owner.Reading.Set();
                    }
                    return End(await Asked.ConfigureAwait(false));
                }
                finally
                {
                    Interlocked.Decrement(ref Owner.Unfinished);
                }
            }
            protected override void Dispose(bool Disposing)
            {
                Interlocked.Increment(ref Owner.BodiesDisposed);
                Bytes.Dispose();
                Original.Dispose();
                base.Dispose(Disposing);
            }
            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override long Seek(long Offset, SeekOrigin Origin) => throw new NotSupportedException();
            public override void SetLength(long Value) => throw new NotSupportedException();
            public override void Write(byte[] Buffer, int Offset, int Length) => throw new NotSupportedException();
        }
    }
}
