using System.Net;
using System.Net.Sockets;
using System.Text;
using CampertronLibrary.function.Base;

namespace CampertronUnitTests.function.Base
{
    // ntfy's publish on the wire, before its generic part was shared (v0.7.1's PR 2, D202, business-rules-settings §28, record
    // §HV): written against v0.7.0's publisher and passing there, kept unchanged afterwards. Beside NtfyPublishTests it pins
    // the whole request byte for byte, the answer's limit to the byte, that an answer that is no success is never read, and
    // that the client's handler and the answer are let go whatever happened. Loopback and in-memory handlers only.
    public class NtfyTransportCharacterizationTests
    {
        private const string Topic = "cnryTopicTransport", Token = "tk_cnryTransport";
        private Func<HttpMessageHandler> OriginalHandler = null!;
        private Func<string, string?> OriginalEnvironment = null!;

        [SetUp]
        public void Setup()
        {
            OriginalHandler = NtfyPublisher.CreateHandler;
            OriginalEnvironment = NtfyToken.GetEnvironment;
            NtfyToken.GetEnvironment = Name => null;
        }

        [TearDown]
        public void TearDown()
        {
            NtfyPublisher.CreateHandler = OriginalHandler;
            NtfyToken.GetEnvironment = OriginalEnvironment;
        }

        private static NtfyConfig Config(string Server = "https://ntfy.example.invalid", string Extra = "") =>
            Yaml.LoadSettingsText<NtfyConfig>("enabled: true\nserver: " + Server + "\ntopic: " + Topic + "\n" + Extra);

        private static readonly NtfyMessage Message = new NtfyMessage("3 new openings at Zoë’s CAMP", "Trip\nFri 2026-11-27: A023", "https://www.recreation.gov/camping/campgrounds/232445", 3);

        // ---- the request ----

        // one connection at a time on 127.0.0.1: the whole request as it arrived, then the answer's bytes, then nothing until
        // the test lets go (Close false: the answer is left unfinished)
        private sealed class Server : IDisposable
        {
            private readonly TcpListener Listener = new(IPAddress.Loopback, 0);
            private readonly ManualResetEventSlim LetGo = new();
            internal readonly TaskCompletionSource<string> Request = new(TaskCreationOptions.RunContinuationsAsynchronously);
            internal string Address => "http://127.0.0.1:" + ((IPEndPoint)Listener.LocalEndpoint).Port;

            internal Server(string Answer, bool Close = true)
            {
                Listener.Start();
                Task.Run(() =>
                {
                    using TcpClient Client = Listener.AcceptTcpClient();
                    NetworkStream Stream = Client.GetStream();
                    var Raw = new List<byte>();
                    var Buffer = new byte[4096];
                    while (true)
                    {
                        string Text = Encoding.UTF8.GetString(Raw.ToArray());
                        int End = Text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
                        if (End >= 0)
                        {
                            int Length = int.Parse(System.Text.RegularExpressions.Regex.Match(Text, "Content-Length: ([0-9]+)").Groups[1].Value);
                            if (Raw.Count >= Encoding.UTF8.GetByteCount(Text[..(End + 4)]) + Length) { break; }
                        }
                        int Read = Stream.Read(Buffer, 0, Buffer.Length);
                        if (Read <= 0) { break; }
                        Raw.AddRange(Buffer.Take(Read));
                    }
                    Request.SetResult(Encoding.UTF8.GetString(Raw.ToArray()));
                    Stream.Write(Encoding.UTF8.GetBytes(Answer));
                    if (!Close)
                    {
                        LetGo.Wait(TimeSpan.FromSeconds(60));
                    }
                });
            }
            public void Dispose()
            {
                LetGo.Set();
                Listener.Stop();
            }
        }

        private const string Stored = "{\"id\":\"ok1\",\"event\":\"message\"}";
        private static string Ok(string Body = Stored, int? Length = null) =>
            "HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: " + (Length ?? Encoding.UTF8.GetByteCount(Body)) + "\r\nConnection: close\r\n\r\n" + Body;

        [TestCase(false)]
        [TestCase(true)]
        public void TheWholeRequest_IsTheseBytes(bool WithToken)
        {
            using var Server_ = new Server(Ok());
            NtfyToken.GetEnvironment = Name => WithToken ? Token : null;
            NtfyPublisher.Publish(Config(Server_.Address, "priority: high\ntags:\n- tent\n"), Message);

            string Body = "{\"topic\":\"" + Topic + "\",\"title\":\"3 new openings at Zo\\u00EB\\u2019s CAMP\",\"message\":\"Trip\\nFri 2026-11-27: A023\",\"priority\":4,\"tags\":[\"tent\"]," +
                          "\"click\":\"https://www.recreation.gov/camping/campgrounds/232445\"}";
            Assert.That(Server_.Request.Task.Result, Is.EqualTo(
                "POST / HTTP/1.1\r\n" +
                "Host: " + Server_.Address["http://".Length..] + "\r\n" +
                "Accept: application/json\r\n" +
                "User-Agent: Campertron\r\n" +
                (WithToken ? "Authorization: Bearer " + Token + "\r\n" : "") +
                "Content-Type: application/json; charset=utf-8\r\n" +
                "Content-Length: " + Body.Length + "\r\n\r\n" + Body));
        }

        // ---- the answer ----

        private sealed class Watched : HttpMessageHandler
        {
            internal Func<HttpResponseMessage> Answer = () => throw new AssertionException("no answer given");
            internal int Disposed;
            protected override HttpResponseMessage Send(HttpRequestMessage Request, CancellationToken Cancel) => Answer();
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage Request, CancellationToken Cancel) => Task.FromResult(Answer());
            protected override void Dispose(bool Disposing)
            {
                Disposed++;
                base.Dispose(Disposing);
            }
        }

        // an answer's body: says whether it was read and let go
        private sealed class Body : Stream
        {
            private readonly Stream Bytes;
            private readonly Exception? Broken;
            internal bool Read_, Disposed;
            internal Body(string Text, Exception? Broken = null)
            {
                Bytes = new MemoryStream(Encoding.UTF8.GetBytes(Text));
                this.Broken = Broken;
            }
            public override int Read(byte[] Buffer, int Offset, int Count)
            {
                Read_ = true;
                return Broken != null ? throw Broken : Bytes.Read(Buffer, Offset, Math.Min(Count, 1000));
            }
            protected override void Dispose(bool Disposing)
            {
                Disposed = true;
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
            public override void Write(byte[] Buffer, int Offset, int Count) => throw new NotSupportedException();
        }

        private static (NtfyException? Failure, Watched Handler) Publish(int Status, Body Answer)
        {
            var Handler = new Watched { Answer = () => new HttpResponseMessage((HttpStatusCode)Status) { Content = new StreamContent(Answer) } };
            NtfyPublisher.CreateHandler = () => Handler;
            try
            {
                NtfyPublisher.Publish(Config(), Message);
                return (null, Handler);
            }
            catch (NtfyException Failure)
            {
                return (Failure, Handler);
            }
        }

        private static string Padded(int Bytes)
        {
            const string Head = "{\"id\":\"x\",\"pad\":\"", Tail = "\"}";
            return Head + new string('a', Bytes - Head.Length - Tail.Length) + Tail;
        }

        [Test]
        public void AnAnswerOf64KiB_IsRead_AndOneByteMoreIsRefused_WithItsStatus()
        {
            Assert.That(NtfyPublisher.MaxResponseBytes, Is.EqualTo(65536));
            Assert.That(Publish(200, new Body(Padded(65536))).Failure, Is.Null, "exactly the limit");
            NtfyException Failure = Publish(200, new Body(Padded(65537))).Failure!;
            Assert.That((Failure.Failure, Failure.Status), Is.EqualTo((NtfyFailure.MalformedResponse, (int?)200)));
        }

        [TestCase(199)]
        [TestCase(301)]
        [TestCase(403)]
        [TestCase(503)]
        public void AnAnswerThatIsNoSuccess_IsNeverRead(int Status)
        {
            var Answer = new Body(Stored);
            (NtfyException? Failure, Watched Handler) = Publish(Status, Answer);
            Assert.That((Failure!.Status, Answer.Read_), Is.EqualTo(((int?)Status, false)));
            Assert.That((Answer.Disposed, Handler.Disposed), Is.EqualTo((true, 1)), "and let go with its connection");
        }

        [Test]
        public void ABodyThatBreaksOff_IsAFailureOfItsKind_AndEverythingIsLetGo()
        {
            foreach ((Exception Broken, NtfyFailure Kind, string? Type) in new (Exception, NtfyFailure, string?)[]
            {
                (new IOException("broken " + Topic), NtfyFailure.Network, null),
                (new IOException("reset", new SocketException((int)SocketError.ConnectionReset)), NtfyFailure.Network, null),
                (new IOException("late", new SocketException((int)SocketError.TimedOut)), NtfyFailure.Timeout, null),
                (new OperationCanceledException(), NtfyFailure.Timeout, null),
                (new InvalidOperationException("odd " + Topic), NtfyFailure.Unexpected, "InvalidOperationException")
            })
            {
                var Answer = new Body(Stored, Broken);
                (NtfyException? Failure, Watched Handler) = Publish(200, Answer);
                Assert.That((Failure!.Failure, Failure.Status, Failure.ExceptionType), Is.EqualTo((Kind, (int?)null, Type)), Broken.GetType().Name);
                Assert.That(Failure.TimeoutSeconds, Is.EqualTo(Kind == NtfyFailure.Timeout ? 30 : 0));
                Assert.That(Failure.Message + Failure.InnerException, Does.Not.Contain(Topic));
                Assert.That((Answer.Disposed, Handler.Disposed), Is.EqualTo((true, 1)));
            }
        }

        [Test]
        public void EveryPublish_HasItsOwnClient_LetGoAfterASuccessAndAfterAFailedConnection()
        {
            var Answer = new Body(Stored);
            (NtfyException? Failure, Watched Handler) = Publish(200, Answer);
            Assert.That((Failure, Answer.Disposed, Handler.Disposed), Is.EqualTo(((NtfyException?)null, true, 1)));

            var Made = new List<Watched>();
            NtfyPublisher.CreateHandler = () =>
            {
                var New = new Watched { Answer = () => throw new HttpRequestException("no") };
                Made.Add(New);
                return New;
            };
            Assert.Throws<NtfyException>(() => NtfyPublisher.Publish(Config(), Message));
            Assert.Throws<NtfyException>(() => NtfyPublisher.Publish(Config(), Message));
            Assert.That(Made.Select(H => H.Disposed), Is.EqualTo(new[] { 1, 1 }));
        }

        // a known limitation, unchanged by v0.7.1's PR 2 (TD-94): timeoutSeconds and a cancellation end a publish only until the
        // answer's head is there. A server that sends the head and then nothing holds the publish until it lets go. Correcting
        // it changes these two cases, deliberately
        [TestCase(false)]
        [TestCase(true)]
        public void AnAnswerThatStallsAfterItsHead_HoldsThePublish_UntilTheServerLetsGo(bool Cancels)
        {
            using var Server_ = new Server(Ok(Length: 5000), Close: false);
            using var Cancel = new CancellationTokenSource();
            Task<NtfyException?> Publishing = Task.Run(() =>
            {
                try
                {
                    NtfyPublisher.Publish(Config(Server_.Address, "timeoutSeconds: 1\n"), Message, Cancel.Token);
                    return null;
                }
                catch (NtfyException Failure)
                {
                    return Failure;
                }
            });
            Assert.That(Server_.Request.Task.Wait(TimeSpan.FromSeconds(30)), Is.True);
            if (Cancels)
            {
                Thread.Sleep(300);
                Cancel.Cancel();
            }
            Assert.That(Publishing.Wait(TimeSpan.FromSeconds(2.5)), Is.False, "past timeoutSeconds, and past a cancellation");
            Server_.Dispose();
            Assert.That(Publishing.Wait(TimeSpan.FromSeconds(30)), Is.True);
            Assert.That(Publishing.Result!.Failure, Is.EqualTo(NtfyFailure.Network), "the connection broke off");
        }
    }
}
