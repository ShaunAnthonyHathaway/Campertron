using System.Diagnostics;
using System.Net;
using System.Text;
using CampertronLibrary.function.Base;

namespace CampertronUnitTests.function.Base
{
    // TD-94 (v0.7.1, record §HX, business-rules-settings §28): a provider's request has one time limit, and a cancellation,
    // for all of it, from the connection to the answer's last byte. Until TD-94's correction both ended with the answer's
    // head, so a server that stalled in its answer's body held the send. The product's own handler against a server on
    // 127.0.0.1 that stops at each point. The server, the request and the handler say when the request is there, so a
    // cancellation comes there and not after a pause; what takes time is a time limit and the runtime's own clean-up.
    public class NotificationHttpTimeLimitTests
    {
        private static readonly TimeSpan Guard = TimeSpan.FromSeconds(60);
        private const string Canary = "cnryServerText";

        // where a request can be when nothing more comes: before the answer's head, where the limit always held, and in the
        // answer's body, which was TD-94
        private static readonly string[] BeforeTheHead = { "connecting", "in the TLS handshake", "sending the request", "waiting for the answer", "in half a head" };
        private static readonly string[] InTheBody = { "after the head alone", "in half a body", "in chunks without the last", "in a body without length and end", "in a body of a byte now and then" };
        private static IEnumerable<string> Everywhere => BeforeTheHead.Concat(InTheBody);

        private const string Part = "{\"id\":\"" + Canary;

        // one request that stops Where it says, and what tells that it is there
        private sealed class Stopped : IDisposable
        {
            private readonly string Where;
            private readonly StandInHttpServer Server;
            private readonly Endless Request_ = new();
            private readonly ManualResetEventSlim Connecting = new(false), ConnectingEnded = new(false);
            private readonly WatchedHandler Handler;
            private readonly Stopwatch Clock = Stopwatch.StartNew();
            internal readonly Task<(int Status, byte[]? Body, NotificationHttpException? Failure)> Sending;
            internal TimeSpan Took { get; private set; }
            internal bool IsInTheBody => InTheBody.Contains(Where);

            internal Stopped(string Where, int Seconds, CancellationToken Cancel = default)
            {
                this.Where = Where;
                (StandInHttpServer.Reply Reply, int Bytes) = Where switch
                {
                    "connecting" or "in the TLS handshake" or "sending the request" => (new StandInHttpServer.Reply("", Asks: false), 0),
                    "waiting for the answer" => (new(""), 0),
                    "in half a head" => (new("HTTP/1.1 200 OK\r\nContent-"), 0),
                    "after the head alone" => (new(StandInHttpServer.Head("Content-Length: 5000\r\n")), 0),
                    "in half a body" => (HalfABody, Part.Length),
                    "in chunks without the last" => (new(StandInHttpServer.Head("Transfer-Encoding: chunked\r\n") + Part.Length.ToString("x") + "\r\n" + Part + "\r\n"), Part.Length),
                    "in a body without length and end" => (new(StandInHttpServer.Head("Connection: close\r\n") + StandInHttpServer.Stored), StandInHttpServer.Stored.Length),
                    "in a body of a byte now and then" => (HalfABody with { Drip = TimeSpan.FromMilliseconds(50) }, Part.Length),
                    _ => throw new ArgumentOutOfRangeException(nameof(Where))
                };
                Server = new StandInHttpServer(Reply);
                var Product = (SocketsHttpHandler)NotificationHttp.NewHandler(NtfyEndpoint.MaxTimeoutSeconds);
                if (Where == "connecting")
                {
                    // as a server that drops the connection's packets, or a name whose lookup does not end
                    Product.ConnectCallback = async (Context, Ending) =>
                    {
                        Connecting.Set();
                        try
                        {
                            await Task.Delay(Timeout.InfiniteTimeSpan, Ending);
                        }
                        finally
                        {
                            ConnectingEnded.Set();
                        }
                        throw new AssertionException("not reached");
                    };
                }
                Handler = new WatchedHandler(Product, Bytes);
                string Address = Where == "in the TLS handshake" ? "https://127.0.0.1:" + Server.Port : Server.Address;
                Sending = Send(Handler, Request(Address, Where == "sending the request" ? Request_ : null), Seconds, Cancel);
                Sending.ContinueWith(Ended => Took = Clock.Elapsed, TaskContinuationOptions.ExecuteSynchronously);
            }

            internal bool IsThere() => Where switch
            {
                "connecting" => Connecting.Wait(Guard),
                "in the TLS handshake" => SpinWait.SpinUntil(() => Server.Connections == 1, Guard),
                "sending the request" => Request_.Sending.Wait(Guard),
                "waiting for the answer" or "in half a head" => Server.Asked.Wait(Guard),
                _ => Handler.Reading.Wait(Guard)
            };

            // the operation ended, not only the wait for it: no read goes on, the body and the client's handler are let go,
            // so is the limit (its timer and its place on the caller's token), and the server sees the connection end
            internal void AssertLetGo()
            {
                Assert.That(Volatile.Read(ref Handler.Unfinished), Is.Zero, Where + ": no read goes on behind the send");
                Assert.That((Handler.Disposed, Handler.HeadCame.IsSet, Handler.BodiesDisposed > 0), Is.EqualTo((1, IsInTheBody, IsInTheBody)), Where);
                if (IsInTheBody)
                {
                    Assert.Throws<ObjectDisposedException>(() => _ = Handler.ReadToken.WaitHandle, Where + ": the limit's own source is let go");
                }
                if (Where == "connecting")
                {
                    Assert.That(ConnectingEnded.Wait(Guard), Is.True, "the runtime ends the attempt itself, a few seconds later");
                    Assert.That(Server.Connections, Is.Zero);
                    return;
                }
                Server.ReadNow.TrySetResult();
                Assert.That(Server.Ended.Wait(Guard), Is.True, Where + ": the server sees the connection end");
                Assert.That(Server.Connections, Is.EqualTo(1), Where + ": one attempt");
            }

            public void Dispose()
            {
                Server.Dispose();
                Handler.Dispose();
            }
        }

        private static StandInHttpServer.Reply HalfABody => new(StandInHttpServer.Head("Content-Length: 5000\r\n") + Part);

        // a request that never ends to a server that does not read it: the write waits
        private sealed class Endless : HttpContent
        {
            internal readonly ManualResetEventSlim Sending = new(false);
            protected override void SerializeToStream(Stream To, TransportContext? Context, CancellationToken Cancel)
            {
                var Bytes = new byte[65536];
                while (true)
                {
                    To.Write(Bytes, 0, Bytes.Length);
                    Sending.Set();
                }
            }
            protected override Task SerializeToStreamAsync(Stream To, TransportContext? Context) => throw new AssertionException("the request is sent synchronously");
            protected override bool TryComputeLength(out long Length)
            {
                Length = 0;
                return false;
            }
        }

        private static WatchedHandler Product(int AfterBytes = 0) => new(NotificationHttp.NewHandler(NtfyEndpoint.MaxTimeoutSeconds), AfterBytes);

        private static HttpRequestMessage Request(string Address, HttpContent? Body = null) => new(HttpMethod.Post, Address) { Content = Body ?? new StringContent("{\"topic\":\"t\"}") };

        // the send on a thread of its own: its answer, or its failure
        private static Task<(int Status, byte[]? Body, NotificationHttpException? Failure)> Send(HttpMessageHandler Handler, HttpRequestMessage Asked, int Seconds, CancellationToken Cancel = default) =>
            Task.Factory.StartNew(() =>
            {
                using (Asked)
                {
                    try
                    {
                        (int Status, byte[]? Body) = NotificationHttp.Send(Handler, Asked, Seconds, Cancel);
                        return (Status, Body, (NotificationHttpException?)null);
                    }
                    catch (NotificationHttpException Failure)
                    {
                        return (0, null, Failure);
                    }
                }
            }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

        private static NotificationHttpException Failed(Task<(int Status, byte[]? Body, NotificationHttpException? Failure)> Sending)
        {
            Assert.That(Sending.Wait(Guard), Is.True, "the send ended");
            Assert.That(Sending.Result.Failure, Is.Not.Null, "and failed");
            Assert.That(Sending.Result.Failure!.ToString(), Does.Not.Contain("cnry").And.Not.Contain("127.0.0.1"), "nothing of the server's, and no address");
            return Sending.Result.Failure;
        }

        // ---- answers that end ----

        [TestCase("with its length")]
        [TestCase("in chunks")]
        [TestCase("until the server closes")]
        [TestCase("after a pause")]
        public void AnAnswerThatEnds_IsReadWhole_HoweverItComes(string How)
        {
            const string Body = StandInHttpServer.Stored;
            using var Server = new StandInHttpServer(How switch
            {
                "with its length" => new StandInHttpServer.Reply(StandInHttpServer.Whole()),
                "in chunks" => new StandInHttpServer.Reply(StandInHttpServer.Head("Transfer-Encoding: chunked\r\n") + "5\r\n" + Body[..5] + "\r\n" + (Body.Length - 5).ToString("x") + "\r\n" + Body[5..] + "\r\n0\r\n\r\n"),
                "until the server closes" => new StandInHttpServer.Reply(StandInHttpServer.Head("Connection: close\r\n") + Body, Closes: true),
                _ => new StandInHttpServer.Reply(StandInHttpServer.Whole(), After: TimeSpan.FromMilliseconds(300))
            });
            WatchedHandler Handler = Product();
            var Sending = Send(Handler, Request(Server.Address), 60);
            Assert.That(Sending.Wait(Guard), Is.True);
            Assert.That((Sending.Result.Status, Encoding.UTF8.GetString(Sending.Result.Body!)), Is.EqualTo((200, Body)));
            Assert.That((Handler.Disposed, Handler.BodiesDisposed > 0, Server.Connections), Is.EqualTo((1, true, 1)));
            Assert.That(Server.Ended.Wait(Guard), Is.True, "its connection ended with it");
        }

        // ---- an end wherever the request is ----

        [TestCaseSource(nameof(Everywhere))]
        public void ACancellation_EndsTheRequest_WhereverItIs_AndItsConnectionWithIt(string Where)
        {
            using var Cancel = new CancellationTokenSource();
            using var Asked = new Stopped(Where, 120, Cancel.Token);
            Assert.That(Asked.IsThere(), Is.True, "the request is there");
            Assert.That(Asked.Sending.IsCompleted, Is.False);
            Cancel.Cancel();
            Assert.That(Failed(Asked.Sending).Failure, Is.EqualTo(NotificationHttpFailure.Canceled));
            Asked.AssertLetGo();
        }

        // all at the same time, so a limit long enough for a slow machine to be there is waited for once
        [Test]
        public void TheTimeLimit_EndsTheRequest_WhereverItIs_AndItsConnectionWithIt()
        {
            const int Seconds = 5;
            List<Stopped> Requests = Everywhere.Select(Where => new Stopped(Where, Seconds)).ToList();
            try
            {
                foreach ((string Where, Stopped Asked) in Everywhere.Zip(Requests))
                {
                    Assert.That(Asked.IsThere(), Is.True, Where);
                    NotificationHttpException Failure = Failed(Asked.Sending);
                    Assert.That((Failure.Failure, Failure.Status, Failure.ExceptionType), Is.EqualTo((NotificationHttpFailure.Timeout, (int?)null, (string?)null)), Where);
                    Assert.That(SpinWait.SpinUntil(() => Asked.Took > TimeSpan.Zero, Guard), Is.True);
                    Assert.That(Asked.Took, Is.GreaterThan(TimeSpan.FromSeconds(Seconds - 0.5)).And.LessThan(TimeSpan.FromSeconds(2 * Seconds - 0.5)), Where + ": at its limit");
                    Asked.AssertLetGo();
                }
            }
            finally
            {
                Requests.ForEach(Asked => Asked.Dispose());
            }
        }

        // one limit for all of it: an answer whose head comes as the limit ends has no time left for its body. A limit that
        // began again with the head would give the body's read a token that is not yet ended
        [Test]
        public void TheTimeLimit_IsOneForTheWholeRequest_NotOneForEachPart()
        {
            bool? EndedAlready = null;
            var Body = new Asking(Cancel =>
            {
                EndedAlready = Cancel.IsCancellationRequested;
                Cancel.ThrowIfCancellationRequested();
            });
            var Handler = new InMemory(Body, Cancel => Cancel.WaitHandle.WaitOne(Guard));
            NotificationHttpException Failure = Assert.Throws<NotificationHttpException>(() => NotificationHttp.Send(Handler, Request("https://provider.example.invalid/"), 1, default))!;
            Assert.That((Failure.Failure, EndedAlready), Is.EqualTo((NotificationHttpFailure.Timeout, (bool?)true)));
        }

        // a cancellation that comes while the limit ends the read is a cancellation, as it is before the answer's head
        [Test]
        public void ACancellation_GoesBeforeTheTimeLimit_WhenBothCame()
        {
            using var Caller = new CancellationTokenSource();
            var Handler = new InMemory(new Asking(Cancel =>
            {
                Assert.That(Cancel.WaitHandle.WaitOne(Guard), Is.True, "the limit ends the read");
                Assert.That(Caller.IsCancellationRequested, Is.False);
                Caller.Cancel();
                Cancel.ThrowIfCancellationRequested();
            }));
            NotificationHttpException Failure = Assert.Throws<NotificationHttpException>(() => NotificationHttp.Send(Handler, Request("https://provider.example.invalid/"), 1, Caller.Token))!;
            Assert.That(Failure.Failure, Is.EqualTo(NotificationHttpFailure.Canceled));
        }

        [Test]
        public void ACancellation_BeforeTheConnection_MakesNone()
        {
            using var Server = new StandInHttpServer(new StandInHttpServer.Reply(StandInHttpServer.Whole()));
            WatchedHandler Handler = Product();
            Assert.That(Failed(Send(Handler, Request(Server.Address), 60, new CancellationToken(canceled: true))).Failure, Is.EqualTo(NotificationHttpFailure.Canceled));
            Assert.That((Server.Connections, Handler.HeadCame.IsSet, Handler.Disposed), Is.EqualTo((0, false, 1)));
        }

        // an answer in memory, its head after Before
        private sealed class InMemory(Stream Body, Action<CancellationToken>? Before = null) : HttpMessageHandler
        {
            protected override HttpResponseMessage Send(HttpRequestMessage Request, CancellationToken Cancel)
            {
                Before?.Invoke(Cancel);
                return new(HttpStatusCode.OK) { Content = new StreamContent(Body) };
            }
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage Request, CancellationToken Cancel) => throw new AssertionException("the request is sent synchronously");
        }

        // a body without bytes that says with which token it is read
        private sealed class Asking(Action<CancellationToken> Asked) : MemoryStream
        {
            public override ValueTask<int> ReadAsync(Memory<byte> Buffer, CancellationToken Cancel = default)
            {
                Asked(Cancel);
                return ValueTask.FromResult(0);
            }
        }

        // ---- what the correction keeps ----

        // the size limit on the wire: 64 KiB is read; one byte more is refused as soon as it is there, not at the time limit
        [Test]
        public void TheSizeLimit_IsToTheByte_AndIsFoundWithoutWaitingForTheRest()
        {
            using (var Server = new StandInHttpServer(new StandInHttpServer.Reply(StandInHttpServer.Whole(new string('a', NotificationHttp.MaxResponseBytes)))))
            {
                var Sending = Send(Product(), Request(Server.Address), 60);
                Assert.That(Sending.Wait(Guard), Is.True);
                Assert.That((Sending.Result.Status, Sending.Result.Body?.Length), Is.EqualTo((200, (int?)65536)));
            }
            using (var Server = new StandInHttpServer(new StandInHttpServer.Reply(StandInHttpServer.Head("Content-Length: 200000\r\n") + new string('a', NotificationHttp.MaxResponseBytes + 1))))
            {
                NotificationHttpException Failure = Failed(Send(Product(), Request(Server.Address), 120));
                Assert.That((Failure.Failure, Failure.Status), Is.EqualTo((NotificationHttpFailure.AnswerTooLong, (int?)200)));
                Assert.That(Server.Ended.Wait(Guard), Is.True);
            }
        }

        // an answer that is no success is its status at once, whatever its body does; a redirect goes nowhere
        [TestCase(307)]
        [TestCase(403)]
        [TestCase(503)]
        public void AnAnswerThatIsNoSuccess_NeedsNoBody_AndARedirectIsNotFollowed(int Status)
        {
            using var Elsewhere = new StandInHttpServer(new StandInHttpServer.Reply(StandInHttpServer.Whole()));
            using var Server = new StandInHttpServer(new StandInHttpServer.Reply("HTTP/1.1 " + Status + " X\r\nLocation: " + Elsewhere.Address + "/\r\nSet-Cookie: a=b\r\nContent-Length: 5000\r\n\r\n"));
            WatchedHandler Handler = Product();
            var Sending = Send(Handler, Request(Server.Address), 120);
            Assert.That(Sending.Wait(Guard), Is.True);
            Assert.That((Sending.Result.Status, Sending.Result.Body, Sending.Result.Failure), Is.EqualTo((Status, (byte[]?)null, (NotificationHttpException?)null)));
            Assert.That((Handler.Reading.IsSet, Handler.Disposed), Is.EqualTo((false, 1)), "its body is not read");
            Assert.That(Server.Ended.Wait(Guard), Is.True, "and its connection ends");
            Assert.That((Server.Connections, Elsewhere.Connections), Is.EqualTo((1, 0)));
        }

        // nothing of a request that stalled is left for the next one, with the same token of a caller that goes on
        [Test]
        public void AfterAStall_TheNextRequestsAreTheirOwn()
        {
            using var Going = new CancellationTokenSource();
            using var Server = new StandInHttpServer(Number => Number % 2 == 1 ? HalfABody : new StandInHttpServer.Reply(StandInHttpServer.Whole()));
            for (int Round = 1; Round <= 3; Round++)
            {
                Assert.That(Failed(Send(Product(), Request(Server.Address), 1, Going.Token)).Failure, Is.EqualTo(NotificationHttpFailure.Timeout));
                var Sending = Send(Product(), Request(Server.Address), 60, Going.Token);
                Assert.That(Sending.Wait(Guard), Is.True);
                Assert.That((Sending.Result.Status, Encoding.UTF8.GetString(Sending.Result.Body!)), Is.EqualTo((200, StandInHttpServer.Stored)));
                Assert.That((Server.Ended.Wait(Guard), Server.Ended.Wait(Guard)), Is.EqualTo((true, true)));
                Assert.That(Server.Connections, Is.EqualTo(2 * Round));
            }
        }
    }
}
