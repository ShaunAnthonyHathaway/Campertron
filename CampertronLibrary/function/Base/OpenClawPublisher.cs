using System.Globalization;
using System.Text;
using System.Text.Json;
using static ConsoleConfig;

namespace CampertronLibrary.function.Base
{
    // one notification for OpenClaw: its text, the delivery it belongs to (the same for every try of it, NotificationDelivery)
    // and how many openings it tells of
    internal sealed record OpenClawMessage(string Text, string DeliveryId, int Openings);

    // What OpenClaw is told of one search's new openings (v0.7.2's PR 3, D211; business-rules-settings §56). An agent run gets the
    // text every push notification has, after one sentence that says what it is and what to do: the gateway marks it as external.
    // A wake event is not marked, and OpenClaw asks for a short text the sender controls: so it carries no name from
    // recreation.gov, only the search's own name (cleaned), counts, dates, the campground's ID and pages.
    // Both link to each campsite's own page, where it is booked (the maintainer's decision, D213); the campground's page comes
    // only when there are more campsites than links.
    internal static class OpenClawMessages
    {
        internal const int MaxAgentBytes = 3800;
        internal const int MaxWakeChars = 1024;
        internal const int MaxNameChars = 100;
        internal const int MaxAgentLinks = 20;
        internal const int MaxWakeLinks = 5;
        internal const string Request = "Campertron found new campsite openings. Tell your user about them, with the links to book.";
        internal const string TestRequest = "This is a test of Campertron's notifications. Tell your user that it arrived.";
        private const int MaxTitleChars = 200;

        // the notification of one search, or null when its results hold no opening
        internal static OpenClawMessage? Build(ConsoleConfigItem Search, OpenClawMode Mode, string DeliveryId) =>
            (Mode == OpenClawMode.Wake ? Wake(Search) : Agent(Search)) is (string Text, int Openings) ? new OpenClawMessage(Text, DeliveryId, Openings) : null;

        private static (string Text, int Openings)? Agent(ConsoleConfigItem Search)
        {
            OpeningsMessage? Of(int Body) => OpeningsMessages.Build(Search, new OpeningsLimits(MaxTitleChars, Body, Encoding.UTF8.GetByteCount, null, MaxNameChars));
            static string Around(OpeningsMessage M, string Body) => Request + "\n\n" + M.Title + "\n\n" + Body;
            //the title does not depend on the body's limit, so the body gets exactly what it leaves
            return Of(MaxAgentBytes) is OpeningsMessage Whole && Of(MaxAgentBytes - Encoding.UTF8.GetByteCount(Around(Whole, string.Empty))) is OpeningsMessage Message
                ? (Around(Message, Message.Body) + Links(Search), Message.Openings) : null;
        }

        // after the text and its limit: a line for each campsite, with its name as the dates give it and its page
        private static string Links(ConsoleConfigItem Search)
        {
            ResultsHtml.SearchModel Model = ResultsHtml.Build(Search, 1);
            List<(string Name, string? Page)> Sites = OpeningsMessages.Campsites(Model), Linked = Sites.Where(S => S.Page != null).Take(MaxAgentLinks).ToList();
            var Lines = Linked.Select(S => OpeningsMessages.Clean(S.Name, MaxNameChars) + ": " + S.Page).ToList();
            if (Sites.Count > Linked.Count)
            {
                Lines.Add((Linked.Count > 0 ? "…and " : string.Empty) + Count(Sites.Count - Linked.Count, Linked.Count > 0 ? "more site" : "site", Linked.Count > 0 ? "more sites" : "sites")
                    + (OpeningsMessages.CampgroundPage(Model.Header) is string Page ? ", on the campground's page: " + Page : " without a link."));
            }
            return "\n\nBook on recreation.gov:\n" + string.Join("\n", Lines);
        }

        private static (string Text, int Openings)? Wake(ConsoleConfigItem Search)
        {
            ResultsHtml.SearchModel Model = ResultsHtml.Build(Search, 1);
            if (Model.Entries == 0)
            {
                return null;
            }
            //the name can't close its quotation marks
            string Text = Request + " Search \"" + OpeningsMessages.Clean(Model.Name, MaxNameChars).Replace('"', '\'') + "\""
                + (OpeningsMessages.CampgroundId(Model.Header) is string Id ? ", campground " + Id : string.Empty)
                + ": " + Count(Model.Entries, "opening", "openings") + " at " + Count(Model.Sites, "site", "sites") + " on " + Count(Model.Dates, "date", "dates");
            List<(string Name, string? Page)> Sites = OpeningsMessages.Campsites(Model);
            List<string> Linked = Sites.Where(S => S.Page != null).Take(MaxWakeLinks).Select(S => S.Page!).ToList();
            string End = "." + (Linked.Count > 0 ? " Book: " + string.Join(" ", Linked) : string.Empty)
                + (Sites.Count > Linked.Count && OpeningsMessages.CampgroundPage(Model.Header) is string Page ? (Linked.Count > 0 ? " All sites: " : " Book: ") + Page : string.Empty);
            List<string> Dates = OpeningsMessages.Hits(Model).Where(H => H.Date != null).Select(H => H.Date!.Value.Date).Distinct().OrderBy(D => D)
                .Select(D => D.ToString("ddd yyyy-MM-dd", CultureInfo.InvariantCulture)).ToList();
            string More(int Shown) => Shown == Dates.Count ? string.Empty : " and " + Count(Dates.Count - Shown, "more date", "more dates");
            int Fitting = Dates.Count;
            string Listed(int Shown) => Shown == 0 ? string.Empty : ": " + string.Join(", ", Dates.Take(Shown)) + More(Shown);
            while (Fitting > 0 && Text.Length + Listed(Fitting).Length + End.Length > MaxWakeChars)
            {
                Fitting--;
            }
            return (Text + Listed(Fitting) + End, Model.Entries);
        }

        // the test the user asks for: a delivery of its own each time
        internal static OpenClawMessage Test(string DeliveryId) => new OpenClawMessage(TestRequest + " " + TestNotification.NtfyBody, DeliveryId, 0);

        private static string Count(int Value, string Singular, string Plural) =>
            Value.ToString(CultureInfo.InvariantCulture) + " " + (Value == 1 ? Singular : Plural);
    }

    // OpenClaw.yaml's address rules, one place for the validation and the send: the server is ntfy's rule (NtfyEndpoint.TryServer:
    // http or https, a host, an optional port and nothing else), and the address is built from it, hooksPath and the mode's word
    internal static class OpenClawEndpoint
    {
        internal const string DefaultHooksPath = "/hooks";
        internal const int MinTimeoutSeconds = 1;
        internal const int MaxTimeoutSeconds = 120;
        // OpenClaw may take 15 seconds to accept a run; below this a warning
        internal const int ShortTimeoutSeconds = 20;
        internal const int MaxAgentIdChars = 200;

        // starts with '/', is not '/' (OpenClaw refuses it too), and is a path .NET sends exactly as it is written: so no query,
        // fragment, control character, space, backslash, "..", "//" or escaped form of one
        internal static bool IsValidHooksPath(string? HooksPath)
        {
            if (string.IsNullOrEmpty(HooksPath) || HooksPath[0] != '/' || HooksPath.Length == 1 || HooksPath.Contains("//", StringComparison.Ordinal)
                || HooksPath.Contains("..", StringComparison.Ordinal) || HooksPath.IndexOfAny(new[] { '?', '#', '\\', '@' }) >= 0)
            {
                return false;
            }
            return Uri.TryCreate("http://host" + HooksPath, UriKind.Absolute, out Uri? Parsed) && Parsed.Host == "host" && Parsed.AbsolutePath == HooksPath;
        }

        // one line without spaces
        internal static bool IsValidAgentId(string? AgentId) =>
            !string.IsNullOrEmpty(AgentId) && AgentId.Length <= MaxAgentIdChars && !AgentId.Any(C => char.IsWhiteSpace(C) || char.IsControl(C));

        internal static bool TryAddress(OpenClawConfig Config, out Uri? Address)
        {
            Address = null;
            if (!NtfyEndpoint.TryServer(Config.Server, out Uri? Root) || !IsValidHooksPath(Config.EffectiveHooksPath) || !Enum.IsDefined(Config.Mode))
            {
                return false;
            }
            Address = new Uri(Root!, Config.EffectiveHooksPath.TrimEnd('/') + (Config.Mode == OpenClawMode.Wake ? "/wake" : "/agent"));
            return true;
        }
    }

    // why a send failed (business-rules-settings §56)
    internal enum OpenClawFailure
    {
        // server, hooksPath or mode can't be used
        AddressInvalid,
        LinkLocal,
        Dns,
        ConnectionRefused,
        Network,
        Tls,
        Timeout,
        Canceled,
        Redirect,
        // 401
        Unauthorized,
        // 404: the hooks are off, or at another path
        HooksNotFound,
        // 400, 413, 422: this message, or the agent asked for
        Refused,
        // 429
        RateLimited,
        // 409, 502, 503: it can't take work now; a wake event's 503 is a full queue
        Busy,
        ServerError,
        UnexpectedStatus,
        // a 2xx that is not OpenClaw's acceptance
        NotAccepted,
        Unexpected
    }

    // a send that failed: its kind and, for an HTTP answer, the status code. The message is fixed text and the status number
    // only: never the token, the address, the message sent, the answer or an inner exception's message
    internal sealed class OpenClawException : Exception
    {
        internal OpenClawException(OpenClawFailure Failure, int? Status = null, int TimeoutSeconds = 0, string? ExceptionType = null) : base(OpenClawPublisher.Describe(Failure, Status, TimeoutSeconds, ExceptionType)[0])
        {
            this.Failure = Failure;
            this.Status = Status;
            this.TimeoutSeconds = TimeoutSeconds;
            this.ExceptionType = ExceptionType;
        }
        internal OpenClawFailure Failure { get; }
        internal int? Status { get; }
        internal int TimeoutSeconds { get; }
        internal string? ExceptionType { get; }
    }

    // OpenClaw's send (v0.7.2's PR 3, D211; https://docs.openclaw.ai/gateway/config-hooks and
    // https://docs.openclaw.ai/automation/cron-jobs/webhooks, read on 2027-01-01 and 2027-01-02): one POST of a JSON object to the
    // gateway's agent or wake hook, with "Authorization: Bearer <token>", by the providers' one bounded HTTP request
    // (NotificationHttp): timeoutSeconds for all of it, a redirect never followed, never a link-local address, the answer read up
    // to 64 KiB, one attempt. An agent run carries the header Idempotency-Key, one for a delivery and every retry of it, so a
    // gateway that had accepted it starts no second run; a wake event has no such protection. Nothing else OpenClaw would take is
    // sent: no channel, recipient, session, model or wait for the run's end. Accepted is HTTP 200 and OpenClaw's own answer, and
    // says neither that an agent finished nor that a person was told.
    internal static class OpenClawPublisher
    {
        internal const string EnvironmentVariable = "CAMPERTRON_OPENCLAW_TOKEN";
        internal const string IdempotencyHeader = "Idempotency-Key";
        internal const string SenderName = "Campertron";
        internal static readonly BearerTokenNames TokenNames = new BearerTokenNames(ConfigFiles.OpenClawFileName, EnvironmentVariable, "hook token", "OpenClaw",
            "It is hooks.token in OpenClaw's own configuration, not the gateway's token.");

        // the HTTP handler of a send; replaceable so tests can answer without a network
        internal static Func<HttpMessageHandler> CreateHandler { get; set; } = () => NotificationHttp.NewGuardedHandler(OpenClawEndpoint.MaxTimeoutSeconds);

        // the JSON object OpenClaw receives
        internal static byte[] Json(OpenClawConfig Config, OpenClawMessage Message)
        {
            using var Buffer = new MemoryStream();
            using (var Writer = new Utf8JsonWriter(Buffer))
            {
                Writer.WriteStartObject();
                if (Config.Mode == OpenClawMode.Wake)
                {
                    Writer.WriteString("text", Message.Text);
                    Writer.WriteString("mode", "now");
                }
                else
                {
                    Writer.WriteString("message", Message.Text);
                    Writer.WriteString("name", SenderName);
                }
                if (!string.IsNullOrEmpty(Config.AgentId))
                {
                    Writer.WriteString("agentId", Config.AgentId);
                }
                Writer.WriteEndObject();
            }
            return Buffer.ToArray();
        }

        // sends one message, or throws OpenClawException (or BearerTokenException for a token that can't be used, before any
        // connection)
        internal static void Publish(OpenClawConfig Config, OpenClawMessage Message, CancellationToken Cancel = default)
        {
            if (!OpenClawEndpoint.TryAddress(Config, out Uri? Address))
            {
                throw new OpenClawException(OpenClawFailure.AddressInvalid);
            }
            int Seconds = Math.Clamp(Config.TimeoutSeconds, OpenClawEndpoint.MinTimeoutSeconds, OpenClawEndpoint.MaxTimeoutSeconds);
            using HttpRequestMessage Request = NotificationHttp.JsonPost(Address!, Json(Config, Message), BearerTokens.ForSending(Config));
            if (Config.Mode == OpenClawMode.Agent)
            {
                Request.Headers.Add(IdempotencyHeader, Message.DeliveryId);
            }
            int Status;
            byte[]? Body;
            try
            {
                NotificationHttp.RefuseLinkLocal(Address!);
                (Status, Body) = NotificationHttp.Send(CreateHandler(), Request, Seconds, Cancel);
            }
            catch (NotificationHttpException ex)
            {
                throw Failed(ex, Seconds);
            }
            if (Body == null)
            {
                throw new OpenClawException(Status switch
                {
                    >= 300 and < 400 => OpenClawFailure.Redirect,
                    401 => OpenClawFailure.Unauthorized,
                    404 => OpenClawFailure.HooksNotFound,
                    400 or 413 or 422 => OpenClawFailure.Refused,
                    429 => OpenClawFailure.RateLimited,
                    409 or 502 or 503 => OpenClawFailure.Busy,
                    >= 500 and < 600 => OpenClawFailure.ServerError,
                    _ => OpenClawFailure.UnexpectedStatus
                }, Status);
            }
            if (Status != 200 || !Accepted(Body, Config.Mode))
            {
                throw new OpenClawException(OpenClawFailure.NotAccepted, Status);
            }
        }

        // whether an answer is OpenClaw's acceptance: a JSON object with ok true and, for an agent run, its runId, for a wake event
        // what became of it: queued, or coalesced with the same one that already waits. Nothing else of it is read
        internal static bool Accepted(byte[] Body, OpenClawMode Mode)
        {
            try
            {
                using JsonDocument Document = JsonDocument.Parse(Body);
                JsonElement Root = Document.RootElement;
                string? Text(string Name) => Root.TryGetProperty(Name, out JsonElement Value) && Value.ValueKind == JsonValueKind.String ? Value.GetString() : null;
                return Root.ValueKind == JsonValueKind.Object && Root.TryGetProperty("ok", out JsonElement Ok) && Ok.ValueKind == JsonValueKind.True
                    && (Mode == OpenClawMode.Wake ? Text("eventOutcome") is "queued" or "coalesced" : !string.IsNullOrEmpty(Text("runId")));
            }
            catch (Exception ex) when (ex is JsonException || ex is InvalidOperationException)
            {
                //InvalidOperationException: a string that is no valid text
                return false;
            }
        }

        // a request without an answer that can be used, as OpenClaw's failure: its kind only
        private static OpenClawException Failed(NotificationHttpException Error, int Seconds) => Error.Failure switch
        {
            NotificationHttpFailure.LinkLocal => new OpenClawException(OpenClawFailure.LinkLocal),
            NotificationHttpFailure.Dns => new OpenClawException(OpenClawFailure.Dns),
            NotificationHttpFailure.ConnectionRefused => new OpenClawException(OpenClawFailure.ConnectionRefused),
            NotificationHttpFailure.Network => new OpenClawException(OpenClawFailure.Network),
            NotificationHttpFailure.Tls => new OpenClawException(OpenClawFailure.Tls),
            NotificationHttpFailure.Timeout => new OpenClawException(OpenClawFailure.Timeout, null, Seconds),
            NotificationHttpFailure.Canceled => new OpenClawException(OpenClawFailure.Canceled),
            NotificationHttpFailure.AnswerTooLong => new OpenClawException(OpenClawFailure.NotAccepted, Error.Status),
            _ => new OpenClawException(OpenClawFailure.Unexpected, null, 0, Error.ExceptionType)
        };

        // ---- the words ----

        // what to tell the operator: the problem and what to check. Never a value. Again: as NtfyPublisher.Describe's
        internal static List<string> Describe(OpenClawFailure Failure, int? Status, int TimeoutSeconds, string? ExceptionType, string? Again = null)
        {
            string Http = Status != null ? " (HTTP " + Status.Value.ToString(CultureInfo.InvariantCulture) + ")" : string.Empty;
            string Then = Again == null ? "." : ", then " + Again + ".";
            const string Server = "Check server in OpenClaw.yaml, that OpenClaw's gateway is running, and the network. In a container, 127.0.0.1 is the container itself.";
            (string Problem, string Check) = Failure switch
            {
                OpenClawFailure.AddressInvalid => ("server, hooksPath or mode in OpenClaw.yaml can't be used.", "Correct it, then start the monitoring again."),
                OpenClawFailure.LinkLocal => ("server is a link-local address, which Campertron never connects to.",
                    "Write another address of the gateway's computer in server in OpenClaw.yaml."),
                OpenClawFailure.Dns => ("the gateway's name could not be found (DNS).", Server),
                OpenClawFailure.ConnectionRefused => ("OpenClaw's gateway refused the connection.", Server),
                OpenClawFailure.Network => ("the network failed while sending.", Server),
                OpenClawFailure.Tls => ("the encrypted connection to OpenClaw's gateway failed (its certificate is not trusted, or it does not offer https on that port).", Server),
                OpenClawFailure.Timeout => ("OpenClaw did not answer within " + TimeoutSeconds.ToString(CultureInfo.InvariantCulture) + " seconds (timeoutSeconds).", Server),
                OpenClawFailure.Canceled => ("the send was canceled.", Server),
                OpenClawFailure.Redirect => ("the gateway answered with a redirect" + Http + ", which Campertron does not follow.",
                    "Write the gateway's final address in server (for example https instead of http)."),
                OpenClawFailure.Unauthorized => ("OpenClaw refused the hook token" + Http + ".",
                    "Check that the token in tokenFile, CAMPERTRON_OPENCLAW_TOKEN or token is hooks.token in OpenClaw's configuration, not the gateway's token."),
                OpenClawFailure.HooksNotFound => ("OpenClaw has no hook at that address" + Http + ".",
                    "Turn the hooks on in OpenClaw (hooks.enabled), and check that hooksPath in OpenClaw.yaml is OpenClaw's hooks.path."),
                OpenClawFailure.Refused => ("OpenClaw refused the message" + Http + ".",
                    "Check agentId in OpenClaw.yaml, and that OpenClaw allows that agent, or its default one, for hooks (hooks.allowedAgentIds)."),
                OpenClawFailure.RateLimited => ("OpenClaw takes no more requests from Campertron for now" + Http + ".",
                    "It does this after too many wrong tokens: check the hook token."),
                OpenClawFailure.Busy => ("OpenClaw is busy or not ready" + Http + ".",
                    "It may be starting again, or have too much waiting: look at OpenClaw" + Then),
                OpenClawFailure.ServerError => ("OpenClaw failed" + Http + ".", "OpenClaw has a problem: look at its log" + Then),
                OpenClawFailure.UnexpectedStatus => ("OpenClaw gave an unexpected answer" + Http + ".", "Check that server in OpenClaw.yaml is OpenClaw's gateway."),
                OpenClawFailure.NotAccepted => ("the answer" + Http + " does not say that OpenClaw accepted the notification.",
                    "Check that server in OpenClaw.yaml is OpenClaw's gateway, not a proxy's or a login page."),
                _ => ("an unexpected problem stopped the send (" + (ExceptionType ?? "unknown") + ").", Server)
            };
            return new List<string> { "the OpenClaw notification could not be sent: " + Problem, Check };
        }
    }
}
