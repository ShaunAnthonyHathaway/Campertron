using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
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
        // the address is link-local, which this provider's handler never connects to (NewGuardedHandler)
        LinkLocal,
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

        // The same for a provider whose user gives any address (v0.7.2: OpenClaw, the webhook): it never connects to a link-local one
        // (169.254.0.0/16, fe80::/10), where a cloud computer's metadata service is. Judged by the addresses the name has when it
        // connects, the ones it then connects to, so a name that changes meanwhile gains nothing; through a proxy, which
        // resolves the name itself, only an address written as one is known (RefuseLinkLocal, which the senders call first). Other private addresses are the normal case at home
        internal static HttpMessageHandler NewGuardedHandler(int ConnectTimeoutSeconds) => new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            ConnectTimeout = TimeSpan.FromSeconds(ConnectTimeoutSeconds),
            ConnectCallback = ConnectGuarded
        };

        // the addresses of a host's name; replaceable so tests can give a name its addresses without DNS
        internal static Func<string, CancellationToken, Task<IPAddress[]>> Resolve { get; set; } = (Host, Cancel) => Dns.GetHostAddressesAsync(Host, Cancel);

        internal static bool IsLinkLocal(IPAddress Address)
        {
            IPAddress Plain = Address.IsIPv4MappedToIPv6 ? Address.MapToIPv4() : Address;
            byte[] Bytes = Plain.GetAddressBytes();
            return Plain.AddressFamily == AddressFamily.InterNetwork ? Bytes[0] == 169 && Bytes[1] == 254 : Plain.IsIPv6LinkLocal;
        }

        // refuses an address written as a link-local one before anything is sent: through a proxy an https request's connection
        // is a tunnel, whose request names the proxy's side and not the address (v0.7.2's readiness, §IU)
        internal static void RefuseLinkLocal(Uri Address)
        {
            if (IPAddress.TryParse(Address.DnsSafeHost, out IPAddress? Written) && IsLinkLocal(Written))
            {
                throw new NotificationHttpException(NotificationHttpFailure.LinkLocal);
            }
        }

        private static async ValueTask<Stream> ConnectGuarded(SocketsHttpConnectionContext Context, CancellationToken Cancel)
        {
            string Host = Context.DnsEndPoint.Host;
            IPAddress[] Found = IPAddress.TryParse(Host, out IPAddress? Literal) ? new[] { Literal } : await Resolve(Host, Cancel).ConfigureAwait(false);
            IPAddress[] Usable = Found.Where(A => !IsLinkLocal(A)).ToArray();
            if (Usable.Length == 0)
            {
                throw new NotificationHttpException(Found.Length > 0 ? NotificationHttpFailure.LinkLocal : NotificationHttpFailure.Dns);
            }
            var Connection = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try
            {
                await Connection.ConnectAsync(Usable, Context.DnsEndPoint.Port, Cancel).ConfigureAwait(false);
                return new NetworkStream(Connection, ownsSocket: true);
            }
            catch
            {
                Connection.Dispose();
                throw;
            }
        }

        // a POST of a JSON object as the providers send it, with the bearer token when there is one: never in the address
        internal static HttpRequestMessage JsonPost(Uri Address, byte[] Json, string? BearerToken)
        {
            var Request = new HttpRequestMessage(HttpMethod.Post, Address) { Content = new ByteArrayContent(Json) };
            Request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json") { CharSet = "utf-8" };
            Request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            Request.Headers.UserAgent.Add(new ProductInfoHeaderValue("Campertron", null));
            if (BearerToken != null)
            {
                Request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", BearerToken);
            }
            return Request;
        }

        // the answer's status and, for a 2xx, its body, or NotificationHttpException. The handler is disposed. TimeoutSeconds
        // and Cancel end it wherever it is, while the body is read too, and close its connection (TD-94). HttpClient.Timeout
        // would end with the answer's head, so the limit is a token of the whole request's
        internal static (int Status, byte[]? Body) Send(HttpMessageHandler Handler, HttpRequestMessage Request, int TimeoutSeconds, CancellationToken Cancel) =>
            Send(Handler, Request, TimeoutSeconds, true, Cancel);

        // the same for a provider that judges the answer by its status alone (v0.7.2's PR 5, the webhook): no body is read, so a
        // long or endless one, or one that breaks off, changes nothing
        internal static int SendForStatus(HttpMessageHandler Handler, HttpRequestMessage Request, int TimeoutSeconds, CancellationToken Cancel) =>
            Send(Handler, Request, TimeoutSeconds, false, Cancel).Status;

        private static (int Status, byte[]? Body) Send(HttpMessageHandler Handler, HttpRequestMessage Request, int TimeoutSeconds, bool ReadBody, CancellationToken Cancel)
        {
            using var Client = new HttpClient(Handler, disposeHandler: true) { Timeout = Timeout.InfiniteTimeSpan };
            using var Limit = CancellationTokenSource.CreateLinkedTokenSource(Cancel);
            Limit.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));
            try
            {
                using HttpResponseMessage Response = Client.Send(Request, HttpCompletionOption.ResponseHeadersRead, Limit.Token);
                int Status = (int)Response.StatusCode;
                return (Status, ReadBody && Status >= 200 && Status < 300 ? ReadBounded(Response, Status, Limit.Token) : null);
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
                //the guarded connection's own refusal, which HttpClient wraps
                if (Inner is NotificationHttpException Known)
                {
                    return Known;
                }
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
