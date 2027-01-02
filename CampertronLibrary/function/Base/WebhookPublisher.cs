using System.Globalization;
using System.Text;
using System.Text.Json;
using static ConsoleConfig;

namespace CampertronLibrary.function.Base
{
    // one campsite of a notification: its cleaned name, each night it is open, and the page that books it, when it has one
    internal sealed record WebhookCampsite(string Name, IReadOnlyList<DateTime> Dates, string? Link);

    // one notification for the webhook, before it is JSON. Search is null for the test, which is about no search
    internal sealed record WebhookMessage(string Event, string Title, string Body, string? Link, string? Search, int Openings, IReadOnlyList<WebhookCampsite> Campsites, string DeliveryId);

    // What the webhook is told of one search's new openings (v0.7.2's PR 5, D211, D214; business-rules-settings §58): the push
    // notifications' own title and text with ntfy's limits and every name cleaned, the campground's page, and, so that a
    // program needs to read no text, every open campsite with its dates and the page that books it (the maintainer's decision, D214)
    internal static class WebhookMessages
    {
        internal const string OpeningsEvent = "openings";
        internal const string TestEvent = "test";
        internal const int MaxTitleChars = 200;
        internal const int MaxBodyBytes = 3800;
        internal const int MaxNameChars = 100;

        // the notification of one search, or null when its results hold no opening
        internal static WebhookMessage? Build(ConsoleConfigItem Search, string DeliveryId)
        {
            if (OpeningsMessages.Build(Search, new OpeningsLimits(MaxTitleChars, MaxBodyBytes, Encoding.UTF8.GetByteCount, null, MaxNameChars)) is not OpeningsMessage Message)
            {
                return null;
            }
            ResultsHtml.SearchModel Model = ResultsHtml.Build(Search, 1);
            List<WebhookCampsite> Campsites = OpeningsMessages.CampsitesWithDates(Model).Select(S => new WebhookCampsite(OpeningsMessages.Clean(S.Name, MaxNameChars), S.Dates, S.Page)).ToList();
            return new WebhookMessage(OpeningsEvent, Message.Title, Message.Body, Message.Click, OpeningsMessages.Clean(Model.Name, MaxNameChars), Message.Openings, Campsites, DeliveryId);
        }

        // the test the user asks for: a delivery of its own each time
        internal static WebhookMessage Test(string DeliveryId) =>
            new WebhookMessage(TestEvent, TestNotification.NtfyTitle, TestNotification.NtfyBody, null, null, 0, Array.Empty<WebhookCampsite>(), DeliveryId);
    }

    // Webhook.yaml's address rule, one place for the validation and the send: http or https, a host, an optional port, a path and
    // a query; no user name or password, no fragment, and nothing .NET would silently change into another address
    internal static class WebhookEndpoint
    {
        internal const int MinTimeoutSeconds = 1;
        internal const int MaxTimeoutSeconds = 120;

        internal static bool TryAddress(string? Url, out Uri? Address)
        {
            Address = null;
            if (string.IsNullOrEmpty(Url) || Url.Any(C => char.IsWhiteSpace(C) || char.IsControl(C)) || Url.IndexOfAny(new[] { '#', '\\' }) >= 0)
            {
                return false;
            }
            int Authority = Url.IndexOf("://", StringComparison.Ordinal);
            if (Authority < 0 || !Uri.TryCreate(Url, UriKind.Absolute, out Uri? Parsed) || Parsed.Scheme != Uri.UriSchemeHttps && Parsed.Scheme != Uri.UriSchemeHttp
                || string.IsNullOrEmpty(Parsed.Host))
            {
                return false;
            }
            //an '@' before the path is a user name's, also an empty one; in the path or the query it is a character like another
            int End = Url.IndexOfAny(new[] { '/', '?' }, Authority + 3);
            if (Url.IndexOf('@', Authority + 3, (End < 0 ? Url.Length : End) - Authority - 3) >= 0)
            {
                return false;
            }
            Address = Parsed;
            return true;
        }

        internal static bool IsHttps(Uri Address) => Address.Scheme == Uri.UriSchemeHttps;

        // What a failure's report hides of the address, for many receivers put their key in it: the whole of it, as it is
        // written and as .NET writes it, and its path and its query as secrets of their own
        internal static IReadOnlyList<string> Secrets(string? Url)
        {
            if (string.IsNullOrEmpty(Url))
            {
                return Array.Empty<string>();
            }
            var Out = new List<string> { Url };
            if (TryAddress(Url, out Uri? Address))
            {
                Out.AddRange(new[] { Address!.AbsoluteUri, Address.PathAndQuery, Address.AbsolutePath, Address.Query, Address.Query.TrimStart('?') });
                //as it is written: .NET escapes what is no plain character
                string Written = Url.Substring(Url.IndexOf("://", StringComparison.Ordinal) + 3);
                int Path = Written.IndexOfAny(new[] { '/', '?' });
                if (Path >= 0)
                {
                    Out.Add(Written.Substring(Path));
                    Out.AddRange(Written.Substring(Path).Split('?', 2));
                }
            }
            //a path that is '/' alone is none, and hiding it would hide every '/' of a report
            return Out.Where(Part => Part.Length > 1).Distinct(StringComparer.Ordinal).ToList();
        }
    }

    // why a send failed (business-rules-settings §58)
    internal enum WebhookFailure
    {
        // url can't be used
        AddressInvalid,
        LinkLocal,
        Dns,
        ConnectionRefused,
        Network,
        Tls,
        Timeout,
        Canceled,
        Redirect,
        // 401, 403
        Unauthorized,
        // 404, 410
        NotFound,
        // 400, 413, 422: this message
        Refused,
        // 429
        RateLimited,
        ServerError,
        UnexpectedStatus,
        Unexpected
    }

    // a send that failed: its kind and, for an HTTP answer, the status code. The message is fixed text and the status number
    // only: never the token, the address, the message sent, the answer or an inner exception's message
    internal sealed class WebhookException : Exception
    {
        internal WebhookException(WebhookFailure Failure, int? Status = null, int TimeoutSeconds = 0, string? ExceptionType = null) : base(WebhookPublisher.Describe(Failure, Status, TimeoutSeconds, ExceptionType)[0])
        {
            this.Failure = Failure;
            this.Status = Status;
            this.TimeoutSeconds = TimeoutSeconds;
            this.ExceptionType = ExceptionType;
        }
        internal WebhookFailure Failure { get; }
        internal int? Status { get; }
        internal int TimeoutSeconds { get; }
        internal string? ExceptionType { get; }
    }

    // The webhook's send (v0.7.2's PR 5, D211, D214): one POST of one fixed JSON object to the address the user gives, with
    // "Authorization: Bearer <token>" only when a token is configured, by the providers' one bounded HTTP request
    // (NotificationHttp): timeoutSeconds for all of it, a redirect never followed, never a link-local address, one attempt. Any
    // 2xx is delivered, by its status alone: no answer's body is read, however long it is. What the receiver does with it is not
    // known here. No template, other method, header of the user's or signature.
    internal static class WebhookPublisher
    {
        internal const string EnvironmentVariable = "CAMPERTRON_WEBHOOK_TOKEN";
        internal const string Source = "Campertron";
        internal static readonly BearerTokenNames TokenNames = new BearerTokenNames(ConfigFiles.WebhookFileName, EnvironmentVariable, "webhook token", "webhook",
            "It is the token your receiver expects.", Optional: true);

        // the HTTP handler of a send; replaceable so tests can answer without a network
        internal static Func<HttpMessageHandler> CreateHandler { get; set; } = () => NotificationHttp.NewGuardedHandler(WebhookEndpoint.MaxTimeoutSeconds);

        // the JSON object the receiver gets: the same fields each time, null where there is nothing to say. A later version may
        // add a field; none of these changes its meaning
        internal static byte[] Json(WebhookMessage Message)
        {
            using var Buffer = new MemoryStream();
            using (var Writer = new Utf8JsonWriter(Buffer))
            {
                Writer.WriteStartObject();
                Writer.WriteString("source", Source);
                Writer.WriteString("event", Message.Event);
                Writer.WriteString("id", Message.DeliveryId);
                Writer.WriteString("title", Message.Title);
                Writer.WriteString("message", Message.Body);
                Writer.WriteString("link", Message.Link);
                Writer.WriteString("search", Message.Search);
                Writer.WriteNumber("openings", Message.Openings);
                Writer.WriteStartArray("campsites");
                foreach (WebhookCampsite Campsite in Message.Campsites)
                {
                    Writer.WriteStartObject();
                    Writer.WriteString("name", Campsite.Name);
                    Writer.WriteStartArray("dates");
                    foreach (DateTime Date in Campsite.Dates)
                    {
                        Writer.WriteStringValue(Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                    }
                    Writer.WriteEndArray();
                    Writer.WriteString("link", Campsite.Link);
                    Writer.WriteEndObject();
                }
                Writer.WriteEndArray();
                Writer.WriteEndObject();
            }
            return Buffer.ToArray();
        }

        // sends one message, or throws WebhookException (or BearerTokenException for a configured token that can't be used,
        // before any connection)
        internal static void Publish(WebhookConfig Config, WebhookMessage Message, CancellationToken Cancel = default)
        {
            if (!WebhookEndpoint.TryAddress(Config.Url, out Uri? Address))
            {
                throw new WebhookException(WebhookFailure.AddressInvalid);
            }
            int Seconds = Math.Clamp(Config.TimeoutSeconds, WebhookEndpoint.MinTimeoutSeconds, WebhookEndpoint.MaxTimeoutSeconds);
            using HttpRequestMessage Request = NotificationHttp.JsonPost(Address!, Json(Message), BearerTokens.ForSending(Config));
            int Status;
            try
            {
                NotificationHttp.RefuseLinkLocal(Address!);
                Status = NotificationHttp.SendForStatus(CreateHandler(), Request, Seconds, Cancel);
            }
            catch (NotificationHttpException ex)
            {
                throw Failed(ex, Seconds);
            }
            if (Status is < 200 or >= 300)
            {
                throw new WebhookException(Status switch
                {
                    >= 300 and < 400 => WebhookFailure.Redirect,
                    401 or 403 => WebhookFailure.Unauthorized,
                    404 or 410 => WebhookFailure.NotFound,
                    400 or 413 or 422 => WebhookFailure.Refused,
                    429 => WebhookFailure.RateLimited,
                    >= 500 and < 600 => WebhookFailure.ServerError,
                    _ => WebhookFailure.UnexpectedStatus
                }, Status);
            }
        }

        // a request without an answer, as the webhook's failure: its kind only
        private static WebhookException Failed(NotificationHttpException Error, int Seconds) => Error.Failure switch
        {
            NotificationHttpFailure.LinkLocal => new WebhookException(WebhookFailure.LinkLocal),
            NotificationHttpFailure.Dns => new WebhookException(WebhookFailure.Dns),
            NotificationHttpFailure.ConnectionRefused => new WebhookException(WebhookFailure.ConnectionRefused),
            NotificationHttpFailure.Network => new WebhookException(WebhookFailure.Network),
            NotificationHttpFailure.Tls => new WebhookException(WebhookFailure.Tls),
            NotificationHttpFailure.Timeout => new WebhookException(WebhookFailure.Timeout, null, Seconds),
            NotificationHttpFailure.Canceled => new WebhookException(WebhookFailure.Canceled),
            _ => new WebhookException(WebhookFailure.Unexpected, null, 0, Error.ExceptionType)
        };

        // ---- the words ----

        // what to tell the operator: the problem and what to check. Never a value. Again: as NtfyPublisher.Describe's
        internal static List<string> Describe(WebhookFailure Failure, int? Status, int TimeoutSeconds, string? ExceptionType, string? Again = null)
        {
            string Http = Status != null ? " (HTTP " + Status.Value.ToString(CultureInfo.InvariantCulture) + ")" : string.Empty;
            string Then = Again == null ? "." : ", then " + Again + ".";
            const string Receiver = "Check url in Webhook.yaml, that the program that receives it is running, and the network. In a container, 127.0.0.1 is the container itself.";
            (string Problem, string Check) = Failure switch
            {
                WebhookFailure.AddressInvalid => ("url in Webhook.yaml can't be used.", "Correct it, then start the monitoring again."),
                WebhookFailure.LinkLocal => ("url is a link-local address, which Campertron never connects to.", "Write another address of the receiving computer in url in Webhook.yaml."),
                WebhookFailure.Dns => ("the receiver's name could not be found (DNS).", Receiver),
                WebhookFailure.ConnectionRefused => ("the receiver refused the connection.", Receiver),
                WebhookFailure.Network => ("the network failed while sending.", Receiver),
                WebhookFailure.Tls => ("the encrypted connection to the receiver failed (its certificate is not trusted, or it does not offer https on that port).", Receiver),
                WebhookFailure.Timeout => ("the receiver did not answer within " + TimeoutSeconds.ToString(CultureInfo.InvariantCulture) + " seconds (timeoutSeconds).", Receiver),
                WebhookFailure.Canceled => ("the send was canceled.", Receiver),
                WebhookFailure.Redirect => ("the receiver answered with a redirect" + Http + ", which Campertron does not follow.",
                    "Write the receiver's final address in url (for example https instead of http)."),
                WebhookFailure.Unauthorized => ("the receiver refused the request" + Http + ".",
                    "Check the token in tokenFile, CAMPERTRON_WEBHOOK_TOKEN or token, if the receiver needs one, and the key in url, if it has one there."),
                WebhookFailure.NotFound => ("the receiver has nothing at that address" + Http + ".", "Check the path of url in Webhook.yaml, and that the webhook is turned on where it is received."),
                WebhookFailure.Refused => ("the receiver refused the message" + Http + ".",
                    "It must take the JSON object Campertron sends: a service that needs a format of its own, such as Slack or Discord, needs a program between them that translates."),
                WebhookFailure.RateLimited => ("the receiver takes no more requests from Campertron for now" + Http + ".", "Look at the receiver's limits" + Then),
                WebhookFailure.ServerError => ("the receiver failed" + Http + ".", "It has a problem: look at its log" + Then),
                WebhookFailure.UnexpectedStatus => ("the receiver gave an unexpected answer" + Http + ".", "Check that url in Webhook.yaml is the receiver's address for a POST."),
                _ => ("an unexpected problem stopped the send (" + (ExceptionType ?? "unknown") + ").", Receiver)
            };
            return new List<string> { "the webhook notification could not be sent: " + Problem, Check };
        }
    }
}
