using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using static ConsoleConfig;

namespace CampertronLibrary.function.Base
{
    // one Pushover notification of one search's new openings, within Pushover's limits (https://pushover.net/api: a message of
    // at most 1,024 characters, a title of at most 250 and a supplementary URL of at most 512)
    internal static class PushoverMessages
    {
        // counted in UTF-16 units, so never more than Pushover's characters
        internal const int MaxBodyChars = 1024;
        internal const int MaxTitleChars = 200;
        internal const int MaxLineChars = 200;
        internal const int MaxUrlChars = 512;
        private static readonly OpeningsLimits Limits = new OpeningsLimits(MaxTitleChars, MaxBodyChars, Text => Text.Length, MaxLineChars);

        // the notification of one search, or null when its results hold no opening
        internal static OpeningsMessage? Build(ConsoleConfigItem Search) => OpeningsMessages.Build(Search, Limits);
    }

    // why a send failed (business-rules-settings §53)
    internal enum PushoverFailure
    {
        Dns,
        ConnectionRefused,
        Network,
        Tls,
        Timeout,
        Canceled,
        Redirect,
        // 401, 403: the credentials
        Unauthorized,
        // any other 4xx but 429: Pushover names the token, the user key or the message in its answer, which is never read
        Refused,
        RateLimited,
        ServerError,
        UnexpectedStatus,
        // HTTP 200, and Pushover's own status says no
        NotAccepted,
        // HTTP 200, and the answer is not Pushover's
        MalformedResponse,
        Unexpected
    }

    // a send that failed: its kind and, for an HTTP answer, the status code. The message is fixed text and the status number
    // only: never a credential, the message sent, the answer or an inner exception's message
    internal sealed class PushoverException : Exception
    {
        internal PushoverException(PushoverFailure Failure, int? Status = null, int TimeoutSeconds = 0, string? ExceptionType = null) : base(PushoverPublisher.Describe(Failure, Status, TimeoutSeconds, ExceptionType)[0])
        {
            this.Failure = Failure;
            this.Status = Status;
            this.TimeoutSeconds = TimeoutSeconds;
            this.ExceptionType = ExceptionType;
        }
        internal PushoverFailure Failure { get; }
        internal int? Status { get; }
        internal int TimeoutSeconds { get; }
        internal string? ExceptionType { get; }
    }

    // Pushover's send (v0.7.1's PR 3, D202; https://pushover.net/api, read on 2026-12-16): one HTTPS POST of a form to its one
    // messages address, which no setting, variable or argument changes; the two credentials in the body, as Pushover documents
    // it, never in an address or a header. Sent by the providers' one bounded HTTP request (NotificationHttp): one time limit
    // for all of it, a redirect never followed, the system's certificate check, the answer read up to 64 KiB, one attempt.
    // Pushover took a message only with HTTP 200 and status 1; every other answer is a failure of its own kind. No priority,
    // sound, device, retry, expiry or receipt is sent, so a message has Pushover's normal priority. Nothing is sent again
    // here: Pushover asks for no repeat of a refused message, and the unattended monitoring stops (D67's delivery rule).
    internal static class PushoverPublisher
    {
        internal const string Address = "https://api.pushover.net/1/messages.json";
        // the whole request's limit: ntfy's default; not a setting
        internal const int TimeoutSeconds = 30;

        // the HTTP handler of a send; replaceable so tests can answer without a network
        internal static Func<HttpMessageHandler> CreateHandler { get; set; } = () => NotificationHttp.NewHandler(TimeoutSeconds);

        // sends one message, or throws PushoverException (or PushoverCredentialException for a credential that can't be used,
        // before any connection). Seconds is the tests' shorter limit
        internal static void Publish(PushoverConfig Config, OpeningsMessage Message, CancellationToken Cancel = default, int Seconds = TimeoutSeconds)
        {
            var Form = new List<KeyValuePair<string, string>>
            {
                new("token", PushoverCredentials.ForSending(Config, PushoverCredential.AppToken)),
                new("user", PushoverCredentials.ForSending(Config, PushoverCredential.UserKey)),
                new("title", Message.Title),
                new("message", Message.Body)
            };
            if (Message.Click?.Length <= PushoverMessages.MaxUrlChars)
            {
                Form.Add(new("url", Message.Click));
            }
            using var Request = new HttpRequestMessage(HttpMethod.Post, Address);
            Request.Content = new FormUrlEncodedContent(Form);
            Request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            Request.Headers.UserAgent.Add(new ProductInfoHeaderValue("Campertron", null));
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
            if (Status != 200 || Body == null)
            {
                throw new PushoverException(Status switch
                {
                    >= 300 and < 400 => PushoverFailure.Redirect,
                    401 or 403 => PushoverFailure.Unauthorized,
                    429 => PushoverFailure.RateLimited,
                    >= 400 and < 500 => PushoverFailure.Refused,
                    >= 500 and < 600 => PushoverFailure.ServerError,
                    _ => PushoverFailure.UnexpectedStatus
                }, Status);
            }
            if (Accepted(Body) is not bool Taken)
            {
                throw new PushoverException(PushoverFailure.MalformedResponse, Status);
            }
            if (!Taken)
            {
                throw new PushoverException(PushoverFailure.NotAccepted, Status);
            }
        }

        // whether Pushover's answer says that it took the message (a JSON object whose status is 1), or null when the answer is
        // not Pushover's. Nothing else of it is read
        internal static bool? Accepted(byte[] Body)
        {
            try
            {
                using JsonDocument Document = JsonDocument.Parse(Body);
                return Document.RootElement.ValueKind == JsonValueKind.Object &&
                       Document.RootElement.TryGetProperty("status", out JsonElement Status) && Status.ValueKind == JsonValueKind.Number
                    ? Status.TryGetInt32(out int Number) && Number == 1
                    : null;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        // a request without an answer that can be used, as Pushover's failure: its kind only
        private static PushoverException Failed(NotificationHttpException Error, int Seconds) => Error.Failure switch
        {
            NotificationHttpFailure.Dns => new PushoverException(PushoverFailure.Dns),
            NotificationHttpFailure.ConnectionRefused => new PushoverException(PushoverFailure.ConnectionRefused),
            NotificationHttpFailure.Network => new PushoverException(PushoverFailure.Network),
            NotificationHttpFailure.Tls => new PushoverException(PushoverFailure.Tls),
            NotificationHttpFailure.Timeout => new PushoverException(PushoverFailure.Timeout, null, Seconds),
            NotificationHttpFailure.Canceled => new PushoverException(PushoverFailure.Canceled),
            NotificationHttpFailure.AnswerTooLong => new PushoverException(PushoverFailure.MalformedResponse, Error.Status),
            _ => new PushoverException(PushoverFailure.Unexpected, null, 0, Error.ExceptionType)
        };

        // ---- the words ----

        // what to tell the operator: the problem (written after "Error: ") and what to check. Never a value. EndsTheProcess and
        // Again as NtfyPublisher.Describe has them
        internal static List<string> Describe(PushoverFailure Failure, int? Status, int TimeoutSeconds, string? ExceptionType, bool EndsTheProcess = true, string? Again = null)
        {
            string Http = Status != null ? " (HTTP " + Status.Value.ToString(CultureInfo.InvariantCulture) + ")" : string.Empty;
            const string Credentials = "Check the application token and the user key, in Pushover.yaml or where it says they are.";
            const string Network = "Check the network: Campertron sends to api.pushover.net over HTTPS.";
            (string Problem, string Check) = Failure switch
            {
                PushoverFailure.Dns => ("Pushover's address could not be found (DNS).", Network),
                PushoverFailure.ConnectionRefused => ("Pushover refused the connection.", Network),
                PushoverFailure.Network => ("the network failed while sending.", Network),
                PushoverFailure.Tls => ("the encrypted connection to Pushover failed (its certificate is not trusted).",
                    "Check this computer's clock and certificates, and that nothing on the network answers in Pushover's place."),
                PushoverFailure.Timeout => ("Pushover did not answer within " + TimeoutSeconds.ToString(CultureInfo.InvariantCulture) + " seconds.", Network),
                PushoverFailure.Canceled => ("the send was canceled.", Network),
                PushoverFailure.Redirect => ("Pushover answered with a redirect" + Http + ", which Campertron does not follow.", Network),
                PushoverFailure.Unauthorized => ("Pushover refused the credentials" + Http + ".", Credentials),
                PushoverFailure.Refused => ("Pushover refused the application token, the user key or the message" + Http + ".", Credentials),
                PushoverFailure.RateLimited => ("Pushover takes no more messages from your account for now" + Http + ".",
                    "Campertron does not send again at once: your account's monthly limit may be used up, which Pushover shows on its dashboard. Fewer searches help."),
                PushoverFailure.ServerError => ("Pushover failed" + Http + ".", EndsTheProcess
                    ? "Pushover has a problem: wait a little, then start Campertron again (a restart policy does that by itself)."
                    : "Pushover has a problem: wait a little" + (Again == null ? "." : ", then " + Again + ".")),
                PushoverFailure.UnexpectedStatus => ("Pushover gave an unexpected answer" + Http + ".", Network),
                PushoverFailure.NotAccepted => ("Pushover answered that it did not take the message" + Http + ".", Credentials),
                PushoverFailure.MalformedResponse => ("the answer" + Http + " is not Pushover's, so the delivery can't be confirmed.",
                    "Check that nothing on the network, such as a proxy's or a login page, answers in Pushover's place."),
                _ => ("an unexpected problem stopped the send (" + (ExceptionType ?? "unknown") + ").", Network)
            };
            return new List<string> { "the Pushover notification could not be sent: " + Problem, Check };
        }
    }
}
