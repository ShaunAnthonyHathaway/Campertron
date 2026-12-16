using System.Net.Http;
using System.Net.Sockets;
using System.Security.Authentication;

namespace CampertronLibrary.function.Base
{
    // why a provider's request got no answer that can be used
    internal enum NotificationHttpFailure
    {
        Dns,
        ConnectionRefused,
        Network,
        Tls,
        Timeout,
        Canceled,
        AnswerTooLong,
        Unexpected
    }

    // its kind, the status of an answer that was too long and, for Unexpected, the exception's type name: never an address, a
    // header, a body or the exception itself, whose message can name them. A provider says it in its own words
    internal sealed class NotificationHttpException : Exception
    {
        internal NotificationHttpException(NotificationHttpFailure Failure, int? Status = null, string? ExceptionType = null) : base("a notification's request failed (" + Failure + ").")
        {
            this.Failure = Failure;
            this.Status = Status;
            this.ExceptionType = ExceptionType;
        }
        internal NotificationHttpFailure Failure { get; }
        internal int? Status { get; }
        internal string? ExceptionType { get; }
    }

    // One request of a notification provider that speaks HTTP (v0.7.1's PR 2, D202: the part of ntfy's publish that is not
    // ntfy's; business-rules-settings §28). Email is SMTP and has no part in it. The provider writes the request (its
    // address, headers and body), reads the answer and says a failure in its own words. Here: a client of its own for each
    // request, let go with it; no redirect followed, so a credential never reaches another address; no cookies; the
    // system's certificate check; one time limit for all of it, from the connection to the answer's last byte; a 2xx answer
    // read up to 64 KiB and any other never read; one attempt.
    internal static class NotificationHttp
    {
        internal const int MaxResponseBytes = 64 * 1024;

        internal static HttpMessageHandler NewHandler(int ConnectTimeoutSeconds) => new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            ConnectTimeout = TimeSpan.FromSeconds(ConnectTimeoutSeconds)
        };

        // the answer's status and, for a 2xx, its body, or NotificationHttpException. The handler is disposed. TimeoutSeconds
        // and Cancel end it wherever it is, while the body is read too, and close its connection (TD-94). HttpClient.Timeout
        // would end with the answer's head, so the limit is a token of the whole request's
        internal static (int Status, byte[]? Body) Send(HttpMessageHandler Handler, HttpRequestMessage Request, int TimeoutSeconds, CancellationToken Cancel)
        {
            using var Client = new HttpClient(Handler, disposeHandler: true) { Timeout = Timeout.InfiniteTimeSpan };
            using var Limit = CancellationTokenSource.CreateLinkedTokenSource(Cancel);
            Limit.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));
            try
            {
                using HttpResponseMessage Response = Client.Send(Request, HttpCompletionOption.ResponseHeadersRead, Limit.Token);
                int Status = (int)Response.StatusCode;
                return (Status, Status >= 200 && Status < 300 ? ReadBounded(Response, Status, Limit.Token) : null);
            }
            catch (Exception ex) when (ex is not NotificationHttpException)
            {
                throw Classify(ex, Cancel);
            }
        }

        // the stream's synchronous Read takes no token, so the body is read by ReadAsync, which closes the connection when
        // Limit ends it
        private static byte[] ReadBounded(HttpResponseMessage Response, int Status, CancellationToken Limit)
        {
            using Stream Content = Response.Content.ReadAsStream(Limit);
            byte[] Buffer = new byte[MaxResponseBytes + 1];
            int Count = 0;
            int Read;
            while (Count < Buffer.Length && (Read = Content.ReadAsync(Buffer.AsMemory(Count), Limit).AsTask().GetAwaiter().GetResult()) > 0)
            {
                Count += Read;
            }
            if (Count > MaxResponseBytes)
            {
                throw new NotificationHttpException(NotificationHttpFailure.AnswerTooLong, Status);
            }
            return Buffer.AsSpan(0, Count).ToArray();
        }

        // a failure without an answer, by its kind; the exception's own message (which can name the address) is dropped
        private static NotificationHttpException Classify(Exception Error, CancellationToken Cancel)
        {
            if (Error is OperationCanceledException)
            {
                return new NotificationHttpException(Cancel.IsCancellationRequested ? NotificationHttpFailure.Canceled : NotificationHttpFailure.Timeout);
            }
            for (Exception? Inner = Error; Inner != null; Inner = Inner.InnerException)
            {
                if (Inner is AuthenticationException)
                {
                    return new NotificationHttpException(NotificationHttpFailure.Tls);
                }
                if (Inner is SocketException Socket)
                {
                    return new NotificationHttpException(Socket.SocketErrorCode switch
                    {
                        SocketError.HostNotFound or SocketError.TryAgain or SocketError.NoData => NotificationHttpFailure.Dns,
                        SocketError.ConnectionRefused => NotificationHttpFailure.ConnectionRefused,
                        SocketError.TimedOut => NotificationHttpFailure.Timeout,
                        _ => NotificationHttpFailure.Network
                    });
                }
            }
            return Error is HttpRequestException || Error is IOException
                ? new NotificationHttpException(NotificationHttpFailure.Network)
                : new NotificationHttpException(NotificationHttpFailure.Unexpected, null, Error.GetType().Name);
        }
    }
}
