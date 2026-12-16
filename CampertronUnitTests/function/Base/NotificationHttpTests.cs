using System.Net;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text;
using CampertronLibrary.function.Base;

namespace CampertronUnitTests.function.Base
{
    // The one bounded request the HTTP providers share (v0.7.1's PR 2, D202, business-rules-settings §28, ER-34), by itself:
    // what it refuses, what it bounds, and that a failure is a kind and never an address, a header, a body or the exception
    // that knew them. In-memory handlers only; ntfy over loopback is NtfyPublishTests' and NtfyTransportCharacterizationTests'.
    public class NotificationHttpTests
    {
        private const string Address = "https://provider.example.invalid/cnryPath", Credential = "cnryCredential", Text = "cnryBody";

        private sealed class Answering : HttpMessageHandler
        {
            internal Func<HttpRequestMessage, CancellationToken, HttpResponseMessage> Answer = (R, C) => new HttpResponseMessage(HttpStatusCode.OK);
            internal int Asked, Disposed;
            protected override HttpResponseMessage Send(HttpRequestMessage Request, CancellationToken Cancel)
            {
                Asked++;
                return Answer(Request, Cancel);
            }
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage Request, CancellationToken Cancel) => throw new AssertionException("the request is sent synchronously");
            protected override void Dispose(bool Disposing)
            {
                Disposed++;
                base.Dispose(Disposing);
            }
        }

        private static HttpRequestMessage Request()
        {
            var New = new HttpRequestMessage(HttpMethod.Post, Address) { Content = new StringContent(Text) };
            New.Headers.Add("X-Credential", Credential);
            return New;
        }

        private static (int Status, byte[]? Body) Send(Answering Handler, int Seconds = 30, CancellationToken Cancel = default)
        {
            using HttpRequestMessage Asked = Request();
            return NotificationHttp.Send(Handler, Asked, Seconds, Cancel);
        }

        private static NotificationHttpException Fails(Answering Handler, int Seconds = 30, CancellationToken Cancel = default)
        {
            NotificationHttpException Failure = Assert.Throws<NotificationHttpException>(() => Send(Handler, Seconds, Cancel))!;
            Assert.That(Failure.InnerException, Is.Null);
            Assert.That(Failure.ToString(), Does.Not.Contain("cnry").And.Not.Contain("example.invalid"));
            Assert.That((Handler.Asked, Handler.Disposed), Is.EqualTo((1, 1)), "one attempt, and its client let go");
            return Failure;
        }

        [Test]
        public void TheHandler_FollowsNoRedirect_KeepsNoCookie_AndLeavesTheCertificateCheckToTheSystem()
        {
            using var Handler = (SocketsHttpHandler)NotificationHttp.NewHandler(17);
            Assert.That((Handler.AllowAutoRedirect, Handler.UseCookies, Handler.ConnectTimeout), Is.EqualTo((false, false, TimeSpan.FromSeconds(17))));
            Assert.That(Handler.SslOptions.RemoteCertificateValidationCallback, Is.Null);
            Assert.That(Handler.SslOptions.EnabledSslProtocols, Is.EqualTo(SslProtocols.None), "the system's choice");
            Assert.That((Handler.Credentials, Handler.DefaultProxyCredentials), Is.EqualTo(((ICredentials?)null, (ICredentials?)null)));
            using var Ntfys = (SocketsHttpHandler)NtfyPublisher.CreateHandler();
            Assert.That((Ntfys.AllowAutoRedirect, Ntfys.UseCookies, Ntfys.ConnectTimeout), Is.EqualTo((false, false, TimeSpan.FromSeconds(NtfyEndpoint.MaxTimeoutSeconds))), "ntfy's is the shared one");
        }

        [TestCase(200, true)]
        [TestCase(204, true)]
        [TestCase(299, true)]
        [TestCase(101, false)]
        [TestCase(199, false)]
        [TestCase(300, false)]
        [TestCase(307, false)]
        [TestCase(404, false)]
        [TestCase(500, false)]
        public void AnAnswer_IsItsStatus_AndItsBodyOnlyForA2xx(int Status, bool HasBody)
        {
            var Handler = new Answering { Answer = (R, C) => new HttpResponseMessage((HttpStatusCode)Status) { Content = new ByteArrayContent(Encoding.UTF8.GetBytes("answer")) } };
            (int Got, byte[]? Body) = Send(Handler);
            Assert.That((Got, Body == null ? null : Encoding.UTF8.GetString(Body)), Is.EqualTo((Status, HasBody ? "answer" : null)));
            Assert.That((Handler.Asked, Handler.Disposed), Is.EqualTo((1, 1)));
        }

        [Test]
        public void AnAnswerOverTheLimit_IsRefused_WithItsStatus()
        {
            Answering Of(int Bytes) => new Answering { Answer = (R, C) => new HttpResponseMessage(HttpStatusCode.Created) { Content = new ByteArrayContent(new byte[Bytes]) } };
            Assert.That(Send(Of(NotificationHttp.MaxResponseBytes)).Body, Has.Length.EqualTo(65536));
            NotificationHttpException Failure = Fails(Of(NotificationHttp.MaxResponseBytes + 1));
            Assert.That((Failure.Failure, Failure.Status, Failure.ExceptionType), Is.EqualTo((NotificationHttpFailure.AnswerTooLong, (int?)201, (string?)null)));
        }

        [Test]
        public void EveryFailure_IsItsKindAlone()
        {
            foreach ((Exception Error, NotificationHttpFailure Kind, string? Type) in new (Exception, NotificationHttpFailure, string?)[]
            {
                (new HttpRequestException("cnry", new SocketException((int)SocketError.HostNotFound)), NotificationHttpFailure.Dns, null),
                (new HttpRequestException("cnry", new SocketException((int)SocketError.TryAgain)), NotificationHttpFailure.Dns, null),
                (new HttpRequestException("cnry", new SocketException((int)SocketError.NoData)), NotificationHttpFailure.Dns, null),
                (new HttpRequestException("cnry", new SocketException((int)SocketError.ConnectionRefused)), NotificationHttpFailure.ConnectionRefused, null),
                (new HttpRequestException("cnry", new SocketException((int)SocketError.TimedOut)), NotificationHttpFailure.Timeout, null),
                (new HttpRequestException("cnry", new SocketException((int)SocketError.NetworkUnreachable)), NotificationHttpFailure.Network, null),
                (new HttpRequestException("cnry", new AuthenticationException("cnry")), NotificationHttpFailure.Tls, null),
                (new HttpRequestException("cnry", new IOException("cnry", new AuthenticationException("cnry"))), NotificationHttpFailure.Tls, null),
                (new HttpRequestException("cnry"), NotificationHttpFailure.Network, null),
                (new IOException("cnry"), NotificationHttpFailure.Network, null),
                (new TaskCanceledException("cnry"), NotificationHttpFailure.Timeout, null),
                (new InvalidOperationException("cnry"), NotificationHttpFailure.Unexpected, "InvalidOperationException")
            })
            {
                NotificationHttpException Failure = Fails(new Answering { Answer = (R, C) => throw Error });
                Assert.That((Failure.Failure, Failure.Status, Failure.ExceptionType), Is.EqualTo((Kind, (int?)null, Type)), Error.GetType().Name + " " + Error.InnerException?.GetType().Name);
            }
        }

        [Test]
        public void TheTimeLimit_AndACancellation_EndARequestWithoutAnAnswer_AndAreToldApart()
        {
            var Clock = System.Diagnostics.Stopwatch.StartNew();
            Answering Silent() => new Answering { Answer = (R, C) => { C.WaitHandle.WaitOne(TimeSpan.FromSeconds(60)); C.ThrowIfCancellationRequested(); throw new AssertionException("not ended"); } };
            Assert.That(Fails(Silent(), Seconds: 1).Failure, Is.EqualTo(NotificationHttpFailure.Timeout));
            using var Cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));
            Assert.That(Fails(Silent(), Seconds: 120, Cancel.Token).Failure, Is.EqualTo(NotificationHttpFailure.Canceled));
            Assert.That(Clock.Elapsed, Is.LessThan(TimeSpan.FromSeconds(30)));
        }
    }
}
