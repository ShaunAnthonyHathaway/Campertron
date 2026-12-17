using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using static ConsoleConfig;

namespace CampertronLibrary.function.Base
{
    // one ntfy notification of one search's new openings (decision D67, business-rules §28): OpeningsMessage
    internal sealed class NtfyMessage : OpeningsMessage
    {
        internal NtfyMessage(string Title, string Body, string? Click, int Openings) : base(Title, Body, Click, Openings)
        {
        }
    }

    internal static class NtfyMessages
    {
        // ntfy turns a message over 4,096 bytes into an attachment (https://docs.ntfy.sh/publish/, Limitations): the body
        // stays below that, with room to spare; the title, limited to 1 KB there, is cut far below it
        internal const int MaxBodyBytes = 3800;
        internal const int MaxTitleChars = 200;
        internal const string CampgroundUrlPrefix = OpeningsMessages.CampgroundUrlPrefix;

        private static readonly OpeningsLimits Limits = new OpeningsLimits(MaxTitleChars, MaxBodyBytes, Encoding.UTF8.GetByteCount);

        // the notification of one search, or null when its results hold no opening (OpeningsMessages.Build)
        internal static NtfyMessage? Build(ConsoleConfigItem Search) => OpeningsMessages.Build(Search, Limits) is OpeningsMessage Message
            ? new NtfyMessage(Message.Title, Message.Body, Message.Click, Message.Openings) : null;
    }

    // why a publish failed (business-rules §28)
    internal enum NtfyFailure
    {
        ServerInvalid,
        Dns,
        ConnectionRefused,
        Network,
        Tls,
        Timeout,
        Canceled,
        Redirect,
        Unauthorized,
        Forbidden,
        NotFound,
        TooLarge,
        RateLimited,
        ClientError,
        ServerError,
        UnexpectedStatus,
        MalformedResponse,
        Unexpected
    }

    // a publish that failed: its kind and, for an HTTP answer, the status code. The message is fixed text and the status
    // number only: never the server, the topic, the token, a response body or an inner exception's message
    internal sealed class NtfyException : Exception
    {
        internal NtfyException(NtfyFailure Failure, int? Status = null, int TimeoutSeconds = 0, string? ExceptionType = null) : base(NtfyPublisher.Describe(Failure, Status, TimeoutSeconds, ExceptionType)[0])
        {
            this.Failure = Failure;
            this.Status = Status;
            this.TimeoutSeconds = TimeoutSeconds;
            this.ExceptionType = ExceptionType;
        }
        internal NtfyFailure Failure { get; }
        internal int? Status { get; }
        internal int TimeoutSeconds { get; }
        internal string? ExceptionType { get; }
    }

    // ntfy's publish (decision D67, business-rules §28): one POST of a JSON object to the server's root URL
    // (https://docs.ntfy.sh/publish/, "Publish as JSON"), the topic in the body, "Authorization: Bearer <token>" when a
    // token is configured. Sent by the providers' one bounded HTTP request (NotificationHttp, v0.7.1's PR 2): timeoutSeconds,
    // the answer read up to 64 KiB, redirects never followed (the Authorization header never reaches another address); here
    // is what is ntfy's: the request, the answers' meaning and the words. A 2xx answer is a delivery only when it is
    // ntfy's message (a JSON object with an id); every other answer is a failure of its own kind. Nothing is retried here:
    // the unattended monitoring tells its next check (D67's delivery rule). Nothing is logged.
    internal static class NtfyPublisher
    {
        internal const int MaxResponseBytes = NotificationHttp.MaxResponseBytes;

        // the HTTP handler of a publish: no redirects, no cookies; replaceable so tests can answer without a network
        internal static Func<HttpMessageHandler> CreateHandler { get; set; } = () => NotificationHttp.NewHandler(NtfyEndpoint.MaxTimeoutSeconds);

        // the JSON object ntfy receives
        internal static byte[] Json(NtfyConfig Config, NtfyMessage Message)
        {
            using var Buffer = new MemoryStream();
            using (var Writer = new Utf8JsonWriter(Buffer))
            {
                Writer.WriteStartObject();
                Writer.WriteString("topic", Config.Topic);
                Writer.WriteString("title", Message.Title);
                Writer.WriteString("message", Message.Body);
                Writer.WriteNumber("priority", (int)Config.Priority);
                if (Config.EffectiveTags.Count > 0)
                {
                    Writer.WriteStartArray("tags");
                    foreach (string Tag in Config.EffectiveTags)
                    {
                        Writer.WriteStringValue(Tag);
                    }
                    Writer.WriteEndArray();
                }
                if (Message.Click != null)
                {
                    Writer.WriteString("click", Message.Click);
                }
                Writer.WriteEndObject();
            }
            return Buffer.ToArray();
        }

        // publishes one message, or throws NtfyException (or NtfyTokenException for a token source that can't be used,
        // before any connection)
        internal static void Publish(NtfyConfig Config, NtfyMessage Message, CancellationToken Cancel = default)
        {
            if (!NtfyEndpoint.TryServer(Config.Server, out Uri? Root) || !NtfyEndpoint.IsValidTopic(Config.Topic))
            {
                throw new NtfyException(NtfyFailure.ServerInvalid);
            }
            string? Token = NtfyToken.ForPublishing(Config);
            int Seconds = Math.Clamp(Config.TimeoutSeconds, NtfyEndpoint.MinTimeoutSeconds, NtfyEndpoint.MaxTimeoutSeconds);
            using var Request = new HttpRequestMessage(HttpMethod.Post, Root);
            Request.Content = new ByteArrayContent(Json(Config, Message));
            Request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json") { CharSet = "utf-8" };
            Request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            Request.Headers.UserAgent.Add(new ProductInfoHeaderValue("Campertron", null));
            if (Token != null)
            {
                Request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token);
            }
            int Status;
            byte[]? Body;
            try
            {
                (Status, Body) = NotificationHttp.Send(CreateHandler(), Request, Seconds, Cancel);
            }
            catch (NotificationHttpException ex)
            {
                throw Failed(ex, Seconds);
            }
            if (Body == null)
            {
                throw new NtfyException(Status switch
                {
                    >= 300 and < 400 => NtfyFailure.Redirect,
                    401 => NtfyFailure.Unauthorized,
                    403 => NtfyFailure.Forbidden,
                    404 => NtfyFailure.NotFound,
                    413 => NtfyFailure.TooLarge,
                    429 => NtfyFailure.RateLimited,
                    >= 400 and < 500 => NtfyFailure.ClientError,
                    >= 500 and < 600 => NtfyFailure.ServerError,
                    _ => NtfyFailure.UnexpectedStatus
                }, Status);
            }
            if (!IsNtfyMessage(Body))
            {
                throw new NtfyException(NtfyFailure.MalformedResponse, Status);
            }
        }

        // ntfy answers a publish with the message it stored: a JSON object with its string id
        internal static bool IsNtfyMessage(byte[] Body)
        {
            try
            {
                using JsonDocument Document = JsonDocument.Parse(Body);
                return Document.RootElement.ValueKind == JsonValueKind.Object &&
                       Document.RootElement.TryGetProperty("id", out JsonElement Id) && Id.ValueKind == JsonValueKind.String && Id.GetString()!.Length > 0;
            }
            catch (JsonException)
            {
                return false;
            }
        }

        // a request without an answer that can be used, as ntfy's failure: its kind only
        private static NtfyException Failed(NotificationHttpException Error, int TimeoutSeconds) => Error.Failure switch
        {
            NotificationHttpFailure.Dns => new NtfyException(NtfyFailure.Dns),
            NotificationHttpFailure.ConnectionRefused => new NtfyException(NtfyFailure.ConnectionRefused),
            NotificationHttpFailure.Network => new NtfyException(NtfyFailure.Network),
            NotificationHttpFailure.Tls => new NtfyException(NtfyFailure.Tls),
            NotificationHttpFailure.Timeout => new NtfyException(NtfyFailure.Timeout, null, TimeoutSeconds),
            NotificationHttpFailure.Canceled => new NtfyException(NtfyFailure.Canceled),
            NotificationHttpFailure.AnswerTooLong => new NtfyException(NtfyFailure.MalformedResponse, Error.Status),
            _ => new NtfyException(NtfyFailure.Unexpected, null, 0, Error.ExceptionType)
        };

        // ---- the words ----

        // what to tell the operator: the problem (written after "Error: ") and what to check. Never a value. EndsTheProcess:
        // whether the failure ends the program that sent (email and ntfy mode end with exit code 1, so a container's restart
        // policy starts them again); false where a host's monitoring stops and the program goes on (the desktop GUI, the web
        // UI, the interactive console: their own words then say it starts again only when Start is chosen, PT1). Again: where
        // the program goes on, how the user sends again after a server's error, said in its line ("select Send a test
        // notification again" for a test, which has no line of its own after it); null where the host says it in a line of its
        // own (a host's monitoring). The failure's kind and its problem line never depend on either
        internal static List<string> Describe(NtfyFailure Failure, int? Status, int TimeoutSeconds, string? ExceptionType, bool EndsTheProcess = true, string? Again = null)
        {
            string Http = Status != null ? " (HTTP " + Status.Value.ToString(CultureInfo.InvariantCulture) + ")" : string.Empty;
            string Check = "Check server and topic in Ntfy.yaml, and the network.";
            string Problem;
            switch (Failure)
            {
                case NtfyFailure.ServerInvalid:
                    Problem = "server or topic in Ntfy.yaml can't be used.";
                    break;
                case NtfyFailure.Dns:
                    Problem = "the ntfy server's name could not be found (DNS).";
                    break;
                case NtfyFailure.ConnectionRefused:
                    Problem = "the ntfy server refused the connection.";
                    break;
                case NtfyFailure.Network:
                    Problem = "the network failed while publishing.";
                    break;
                case NtfyFailure.Tls:
                    Problem = "the encrypted connection to the ntfy server failed (its certificate is not trusted, or it does not offer https on that port).";
                    break;
                case NtfyFailure.Timeout:
                    Problem = "the ntfy server did not answer within " + TimeoutSeconds.ToString(CultureInfo.InvariantCulture) + " seconds (timeoutSeconds).";
                    break;
                case NtfyFailure.Canceled:
                    Problem = "the publish was canceled.";
                    break;
                case NtfyFailure.Redirect:
                    Problem = "the ntfy server answered with a redirect" + Http + ", which Campertron does not follow.";
                    Check = "Write the server's final address in server (for example https instead of http).";
                    break;
                case NtfyFailure.Unauthorized:
                    Problem = "the ntfy server wants an access token, or refused the one sent" + Http + ".";
                    Check = "Check the token in tokenFile or CAMPERTRON_NTFY_TOKEN, and that it may publish to the topic.";
                    break;
                case NtfyFailure.Forbidden:
                    Problem = "the ntfy server does not allow publishing to the topic" + Http + ".";
                    Check = "Check the token in tokenFile or CAMPERTRON_NTFY_TOKEN, and that it may publish to the topic.";
                    break;
                case NtfyFailure.NotFound:
                    Problem = "the ntfy server answered \"not found\"" + Http + ".";
                    Check = "Check that server in Ntfy.yaml is an ntfy server's address.";
                    break;
                case NtfyFailure.TooLarge:
                    Problem = "the ntfy server refused the message as too large" + Http + ".";
                    break;
                case NtfyFailure.RateLimited:
                    Problem = "the ntfy server limits how often Campertron may publish" + Http + ".";
                    Check = "Campertron does not publish again at once: fewer searches, or a server or account with higher limits, help.";
                    break;
                case NtfyFailure.ClientError:
                    Problem = "the ntfy server refused the message" + Http + ".";
                    Check = "Check topic, tags and priority in Ntfy.yaml.";
                    break;
                case NtfyFailure.ServerError:
                    Problem = "the ntfy server failed" + Http + ".";
                    Check = EndsTheProcess
                        ? "The server has a problem: check it, then start Campertron again (a restart policy does that by itself)."
                        : "The server has a problem: check it" + (Again == null ? "." : ", then " + Again + ".");
                    break;
                case NtfyFailure.UnexpectedStatus:
                    Problem = "the ntfy server gave an unexpected answer" + Http + ".";
                    break;
                case NtfyFailure.MalformedResponse:
                    Problem = "the server's answer" + Http + " is not an ntfy message, so the delivery can't be confirmed.";
                    Check = "Check that server in Ntfy.yaml is an ntfy server, not a proxy's or a login page.";
                    break;
                default:
                    Problem = "an unexpected problem stopped the publish (" + (ExceptionType ?? "unknown") + ").";
                    break;
            }
            return new List<string> { "the ntfy notification could not be sent: " + Problem, Check };
        }
    }
}
