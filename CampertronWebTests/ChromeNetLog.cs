using System.Net;
using System.Text.Json;

namespace CampertronWebTests
{
    // What one Chrome instance's own NetLog says about the network (TD-75, §EU, D153): every URL request, name resolution, proxy
    // decision and socket of its network service, from its start to its end. Only loopback is in policy (the tests' web UI and
    // DevTools on 127.0.0.1). Out of policy, and a violation: a request to any other host; a name resolved by DNS (a resolution
    // of anything but the resolver rule's ~notfound or a loopback address); a proxy configured or used; a TCP connect, or a UDP
    // connect that sends, to anything but loopback. An attempt counts whether or not it succeeded.
    // The residual, recorded and not a violation while each of its rules holds (D153): the three requests of Chrome's own
    // services that no supported switch, feature, preference or policy removed (validation record §EU), and the host resolver's
    // IPv6 reachability probe. A residual request is exactly its identity (its scheme, host, port and path, its query's
    // parameter names, its method, its load flags and its traffic annotation), comes from the browser's own service (no
    // initiator: no page asked for it) of a browser started hardened (its NetLog's command line holds every ChromeLaunch switch),
    // never connects or transfers a byte, and ends either refused inside the browser by the resolver rule
    // (net::ERR_NAME_NOT_RESOLVED; the log holds no DNS or system resolution at all) or cancelled by the browser's close (a
    // CANCELLED event at or after the moment the harness closed it, and an end without an error, as Chrome logs a request open
    // at its close; CI run 448). Its first begins within the startup window, 15 seconds after the browser's start; a later one
    // only as a retry after an earlier one of it was refused, and none after the close began. The probe is a UDP connect to
    // its one address by the host resolver's probe socket that sends nothing, its first within the startup window, none after
    // the close began. Anything else is a violation: another identity, shape, process or time, a success, a cancel before the
    // close, a log cut short before the outcome (no evidence of either). Its descriptions are sanitized: a scheme, host, port
    // and path, the traffic annotation, an error number; never a query's value, a header, cookie, body or the profile's data.
    internal sealed class ChromeNetLogReport
    {
        internal List<string> Violations { get; } = new();
        internal SortedDictionary<string, int> Residual { get; } = new(StringComparer.Ordinal);
        internal SortedSet<string> Loopback { get; } = new(StringComparer.Ordinal);
        // when each residual first began after the browser's start (milliseconds), for the evidence
        internal SortedDictionary<string, long> FirstAfterStart { get; } = new(StringComparer.Ordinal);
        internal int Events { get; set; }
        // the URL requests, loopback's too, that the browser's close cancelled before their outcome
        internal int Cancelled { get; set; }
        // false when the log was cut short (a browser killed at once); what it holds is still read
        internal bool Complete { get; set; }
        // the browser's version, as its NetLog says
        internal string Version { get; set; } = "unknown";
    }

    internal static class ChromeNetLog
    {
        internal sealed record ResidualRequest(string Url, string[] Query, string Method, int LoadFlags, string Annotation, string What);

        internal static readonly ResidualRequest[] Residuals =
        {
            new("https://accounts.google.com/ListAccounts", new[] { "gpsia", "source", "json", "laf" }, "POST", 0, "35565745",
                "the account manager's cookie check (AccountReconcilor, GaiaAuthFetcher)"),
            new("https://android.clients.google.com/checkin", Array.Empty<string>(), "POST", 64, "65957842", "GCM's check-in"),
            new("https://update.googleapis.com/service/update2/json", new[] { "cup2key", "cup2hreq" }, "POST", 80, "54845618",
                "the component updater's on-demand check")
        };

        // the host resolver's IPv6 reachability probe: a UDP connect to this address that sends nothing
        internal const string Probe = "[2001:4860:4860::8888]:443";
        internal const string ProbeWhat = "the host resolver's IPv6 reachability probe (a UDP connect that sends nothing)";

        // a request of the browser's own: no page (no origin) asked for it
        internal const string BrowserInitiated = "not an origin";
        internal static readonly TimeSpan StartupWindow = TimeSpan.FromSeconds(15);
        // the harness's clock and the log's own may differ by this much at the close
        internal static readonly TimeSpan CloseTolerance = TimeSpan.FromSeconds(1);

        internal const string Refused = " (refused inside the browser)";
        internal const string CancelledAtClose = " (cancelled by the browser's close before it connected)";

        private const int NameNotResolved = -105;

        // the events that mean a connection made or bytes moved (to anything)
        private static readonly HashSet<string> Transfers = new(StringComparer.Ordinal)
        {
            "URL_REQUEST_DELEGATE_CONNECTED", "HTTP_TRANSACTION_SEND_REQUEST", "HTTP_TRANSACTION_SEND_REQUEST_HEADERS",
            "HTTP_TRANSACTION_READ_RESPONSE_HEADERS", "URL_REQUEST_JOB_BYTES_READ", "URL_REQUEST_JOB_FILTERED_BYTES_READ",
            "SOCKET_BYTES_SENT", "SOCKET_BYTES_RECEIVED", "UDP_BYTES_SENT", "UDP_BYTES_RECEIVED"
        };

        // ClosedAt: when the harness began the browser's close (its DevTools close, or the kill); unknown, the log's end
        internal static ChromeNetLogReport Read(string Path_, DateTimeOffset? ClosedAt = null)
        {
            if (!File.Exists(Path_))
            {
                var Missing = new ChromeNetLogReport();
                Missing.Violations.Add("the browser's NetLog is missing, so its network was not observed");
                return Missing;
            }
            return Parse(File.ReadAllText(Path_), ClosedAt);
        }

        private sealed class Source
        {
            internal int Type = -1;
            internal long Begin = -1;
            internal string? Url;
            internal string? Annotation;
            internal string? Method;
            internal string? Initiator;
            internal string? RequestType;
            internal int? LoadFlags;
            internal int? Error;
            internal bool Ended;
            internal long EndedAt = -1;
            internal long CancelledAt = -1;
            internal bool Transferred;
            internal bool Sent;
            internal int DependsOn = -1;
            internal List<(string Address, long At)> Udp { get; } = new();
        }

        internal static ChromeNetLogReport Parse(string Text, DateTimeOffset? ClosedAt = null)
        {
            var Report = new ChromeNetLogReport();
            JsonDocument Document;
            try
            {
                Document = JsonDocument.Parse(Text);
                Report.Complete = true;
            }
            catch (JsonException)
            {
                // cut short: the events written so far (Chrome writes one event a line, each ending ","), up to the last whole one;
                // or cut in the log's end, after its events were closed (TD-89): every event
                JsonDocument? Read_ = Repaired(Text) ?? EventsClosed(Text) ?? Repaired(Text[..Math.Max(0, Text.LastIndexOf(",\n", StringComparison.Ordinal))]);
                if (Read_ == null)
                {
                    Report.Violations.Add("the browser's NetLog could not be read, so its network was not observed");
                    return Report;
                }
                Document = Read_;
            }
            using (Document)
            {
                try
                {
                    Judge(Document.RootElement, Report, ClosedAt);
                }
                catch (Exception Unexpected) when (Unexpected is InvalidOperationException or KeyNotFoundException or FormatException)
                {
                    Report.Violations.Add("the browser's NetLog could not be read, so its network was not observed");
                }
            }
            return Report;
        }

        // how Chrome ends its log (TD-89): a "]" put over the comma after its last event, then the polled data in a write of its
        // own, then the log's last "}". A browser killed between those writes, as a network service still ending its log when the
        // harness stops it, leaves every event whole and the end cut
        internal const string EventsEnd = "}],\n\"polledData\": ";

        // a log cut in its end: its events, closed by their own "]", and the log's "}". The events' "]" is the one after the last
        // event's "}" that the polled data follows, or the cut does; inside an event a "}]" is never followed by a line's end (an
        // event is one line), and a text cut there does not parse with one "}" added. A log without events is read, if at all,
        // with none, which is not observed
        private static JsonDocument? EventsClosed(string Text)
        {
            int At = Text.IndexOf(EventsEnd, StringComparison.Ordinal);
            string Cut = Text.TrimEnd();
            for (int Length = EventsEnd.Length - 1; At < 0 && Length >= 2; Length--)
            {
                if (Cut.EndsWith(EventsEnd[..Length], StringComparison.Ordinal))
                {
                    At = Cut.Length - Length;
                }
            }
            if (At < 0)
            {
                return null;
            }
            try
            {
                return JsonDocument.Parse(Text[..(At + 2)] + "}");
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static JsonDocument? Repaired(string Text)
        {
            string Cut = Text.TrimEnd().TrimEnd(',');
            if (!Cut.EndsWith("]}", StringComparison.Ordinal))
            {
                Cut += "]}";
            }
            try
            {
                return JsonDocument.Parse(Cut);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static void Judge(JsonElement Root, ChromeNetLogReport Report, DateTimeOffset? ClosedAt)
        {
            JsonElement Constants = Root.GetProperty("constants");
            var Types = new Dictionary<int, string>();
            foreach (JsonProperty Type in Constants.GetProperty("logEventTypes").EnumerateObject())
            {
                Types[Type.Value.GetInt32()] = Type.Name;
            }
            int ProbeSocket = Constants.TryGetProperty("logSourceType", out JsonElement SourceTypes) && SourceTypes.ValueKind == JsonValueKind.Object
                && SourceTypes.TryGetProperty("UDP_CLIENT_SOCKET", out JsonElement Udp) ? Udp.GetInt32() : -2;
            long TickOffset = Constants.TryGetProperty("timeTickOffset", out JsonElement Offset) && long.TryParse(Offset.ToString(), out long Ticks) ? Ticks : 0;
            string CommandLine = string.Empty;
            if (Constants.TryGetProperty("clientInfo", out JsonElement Client) && Client.ValueKind == JsonValueKind.Object)
            {
                CommandLine = Text_(Client, "command_line") ?? string.Empty;
                Report.Version = Text_(Client, "version") ?? "unknown";
            }
            // the browser that wrote the log: started hardened (every switch of ChromeLaunch's)
            bool Hardened = ChromeLaunch.Hardening.All(Switch => CommandLine.Contains(Switch, StringComparison.Ordinal));
            var Sources = new Dictionary<long, Source>();
            if (!Root.TryGetProperty("events", out JsonElement Events))
            {
                Report.Violations.Add("the browser's NetLog holds no events, so its network was not observed");
                return;
            }
            long Start = long.MaxValue, End = long.MinValue;
            foreach (JsonElement Event in Events.EnumerateArray())
            {
                Report.Events++;
                string Type = Types.TryGetValue(Event.GetProperty("type").GetInt32(), out string? Named) ? Named : "?";
                JsonElement Of_ = Event.GetProperty("source");
                long Id = Of_.GetProperty("id").GetInt64();
                long Time = Event.TryGetProperty("time", out JsonElement At) && long.TryParse(At.ToString(), out long When) ? When : 0;
                Start = Math.Min(Start, Time);
                End = Math.Max(End, Time);
                int Phase = Event.TryGetProperty("phase", out JsonElement P) ? P.GetInt32() : 0;
                JsonElement Params = Event.TryGetProperty("params", out JsonElement Found) && Found.ValueKind == JsonValueKind.Object ? Found : default;
                if (!Sources.TryGetValue(Id, out Source? Of))
                {
                    Sources[Id] = Of = new Source { Type = Of_.TryGetProperty("type", out JsonElement SourceType) ? SourceType.GetInt32() : -1 };
                }
                if (Of.DependsOn < 0 && Params.ValueKind == JsonValueKind.Object && Params.TryGetProperty("source_dependency", out JsonElement Dependency)
                    && Dependency.ValueKind == JsonValueKind.Object && Dependency.TryGetProperty("type", out JsonElement DependencyType))
                {
                    Of.DependsOn = DependencyType.GetInt32();
                }
                // a URL request's own record (its REQUEST_ALIVE: the URL, the traffic annotation, its begin and end; its first
                // URL_REQUEST_START_JOB: the method, initiator, load flags and type); other sources that only name its URL (a
                // stream job, a CORS check) are not requests of their own
                if (Type == "REQUEST_ALIVE" && Phase == 1 && Text_(Params, "url") is string Url)
                {
                    Of.Url = Url;
                    Of.Begin = Time;
                }
                if (Text_(Params, "traffic_annotation") is string Annotation)
                {
                    Of.Annotation = Annotation;
                }
                if (Type == "URL_REQUEST_START_JOB" && Phase == 1 && Of.Method == null)
                {
                    Of.Method = Text_(Params, "method");
                    Of.Initiator = Text_(Params, "initiator");
                    Of.RequestType = Text_(Params, "request_type");
                    Of.LoadFlags = int.TryParse(Text_(Params, "load_flags"), out int Flags) ? Flags : null;
                }
                if ((Type == "REQUEST_ALIVE" || Type == "URL_REQUEST_START_JOB") && Phase == 2 && Text_(Params, "net_error") is string Error
                    && int.TryParse(Error, out int Number))
                {
                    Of.Error = Number;
                }
                // its end (Chrome writes no error for a success or a cancel), a cancel, a connection made or bytes moved
                if (Type == "REQUEST_ALIVE" && Phase == 2)
                {
                    Of.Ended = true;
                    Of.EndedAt = Time;
                }
                else if (Type == "CANCELLED" && Of.CancelledAt < 0)
                {
                    Of.CancelledAt = Time;
                }
                if (Transfers.Contains(Type))
                {
                    Of.Transferred = true;
                    Of.Sent |= Type is "UDP_BYTES_SENT" or "SOCKET_BYTES_SENT";
                }
                if (Type.Contains("DNS_TRANSACTION", StringComparison.Ordinal) || Type.Contains("SYSTEM_TASK", StringComparison.Ordinal)
                    || Type.Contains("DNS_TASK", StringComparison.Ordinal) || Type.Contains("MDNS", StringComparison.Ordinal))
                {
                    Add(Report, "a name resolution by DNS or the system (" + Type + ")");
                }
                else if (Type == "HOST_RESOLVER_MANAGER_REQUEST" && Phase == 1 && Text_(Params, "host") is string Host && !Unresolvable(Host) && !Loopback(Host))
                {
                    Add(Report, "a host name resolved: " + Clean(Host));
                }
                else if (Type == "PROXY_RESOLUTION_SERVICE_RESOLVED_PROXY_LIST" && Text_(Params, "proxy_info") is string Proxy && Proxy != "DIRECT")
                {
                    Add(Report, "a proxy used (" + Clean(Proxy) + ")");
                }
                else if (Type == "PROXY_CONFIG_CHANGED" && Params.ValueKind == JsonValueKind.Object && Params.TryGetProperty("new_config", out JsonElement Config)
                    && Config.ValueKind == JsonValueKind.Object && Config.EnumerateObject().Any())
                {
                    Add(Report, "a proxy configured (" + string.Join(", ", Config.EnumerateObject().Select(C => C.Name)) + ")");
                }
                else if ((Type == "TCP_CONNECT_ATTEMPT" || Type == "TCP_CONNECT") && Phase != 2)
                {
                    foreach (string Address in Addresses(Params))
                    {
                        if (Loopback(Address))
                        {
                            Report.Loopback.Add("tcp " + Address);
                        }
                        else
                        {
                            Add(Report, "a TCP connect to " + Address);
                        }
                    }
                }
                else if (Type == "UDP_CONNECT" && Phase != 2 && Text_(Params, "address") is string UdpAddress)
                {
                    if (Loopback(UdpAddress))
                    {
                        Report.Loopback.Add("udp " + UdpAddress);
                    }
                    else
                    {
                        Of.Udp.Add((UdpAddress, Time));
                    }
                }
            }
            if (Start == long.MaxValue)
            {
                Report.Violations.Add("the browser's NetLog holds no events, so its network was not observed");
                return;
            }
            // the close in the log's own time: the harness's moment, or the log's end
            long Close = ClosedAt is DateTimeOffset Closed && TickOffset != 0 ? Closed.ToUnixTimeMilliseconds() - TickOffset : End;
            long Window = (long)StartupWindow.TotalMilliseconds, Tolerance = (long)CloseTolerance.TotalMilliseconds;
            string Origin = Hardened ? string.Empty : "from a browser not started hardened (its NetLog's command line lacks a switch of ChromeLaunch's)";

            // the probe: its one address, from the host resolver's probe socket, nothing sent, its first in the startup window,
            // none after the close began
            bool FirstProbe = true;
            foreach ((Source Of, string Address, long At) in Sources.Values.SelectMany(S => S.Udp.Select(U => (S, U.Address, U.At))).OrderBy(U => U.At))
            {
                string? Problem = Address != Probe ? "a UDP connect to " + Address + (Of.Sent ? ", which sent" : string.Empty)
                    : Origin.Length > 0 ? Origin
                    : Of.Transferred ? "it sent or received"
                    : Of.DependsOn != ProbeSocket ? "not from the host resolver's probe socket"
                    : FirstProbe && At - Start > Window ? "its first came " + Seconds(At - Start) + " after the browser's start, outside the startup window"
                    : At > Close + Tolerance ? "it came after the browser's close began"
                    : null;
                if (Problem == null)
                {
                    if (FirstProbe)
                    {
                        Report.FirstAfterStart[ProbeWhat] = At - Start;
                    }
                    FirstProbe = false;
                    Count(Report, ProbeWhat);
                }
                else if (Address != Probe)
                {
                    Add(Report, Problem);
                }
                else
                {
                    Add(Report, "the documented residual " + ProbeWhat + " (" + Probe + ") out of its rule: " + Problem);
                }
            }

            // the URL requests, in the order they began (a residual's retries after its first)
            var Refusals = new Dictionary<ResidualRequest, List<long>>();
            var Seen = new HashSet<ResidualRequest>();
            foreach (Source Of in Sources.Values.Where(S => S.Url != null).OrderBy(S => S.Begin))
            {
                if (!Uri.TryCreate(Of.Url, UriKind.Absolute, out Uri? Address_) || Address_.Scheme is not ("http" or "https" or "ws" or "wss"))
                {
                    continue;
                }
                // the scheme, host, port and path: no user, password, query or fragment
                string Plain = Address_.Scheme + "://" + Address_.Authority + Address_.AbsolutePath;
                bool Cancelled = Of.CancelledAt >= 0 && Of.Ended && Of.Error == null;
                if (Cancelled)
                {
                    Report.Cancelled++;
                }
                if (Loopback(Address_.Host))
                {
                    Report.Loopback.Add(Address_.Scheme + " " + Address_.Host + ":" + Address_.Port.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    continue;
                }
                ResidualRequest? Known = Residuals.FirstOrDefault(R => R.Url == Plain && R.Annotation == Of.Annotation);
                if (Known == null)
                {
                    Add(Report, "a request to " + Plain + " (traffic annotation " + (Of.Annotation ?? "none") + ", net error " + (Of.Error?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "none") + ")");
                    continue;
                }
                List<long> Before = Refusals.TryGetValue(Known, out List<long>? Earlier) ? Earlier : Refusals[Known] = new List<long>();
                bool First = Seen.Add(Known);
                string[] Query = Address_.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries).Select(Pair => Pair.Split('=')[0]).ToArray();
                bool IsRefused = Of.Ended && Of.Error == NameNotResolved && Of.CancelledAt < 0;
                bool IsCancelledAtClose = Cancelled && Of.CancelledAt >= Close - Tolerance;
                bool CutOpen = !Of.Ended && !Report.Complete;
                const string Cut = "the log was cut short before its outcome: no evidence of its refusal or of its cancellation at the close";
                string? Problem = Of.Method == null && CutOpen ? Cut
                    : Of.Method != Known.Method ? "its method is " + (Of.Method ?? "unknown") + ", not " + Known.Method
                    : !Query.SequenceEqual(Known.Query) ? "its query's parameters are " + (Query.Length == 0 ? "none" : string.Join(", ", Query)) + ", not " + (Known.Query.Length == 0 ? "none" : string.Join(", ", Known.Query))
                    : Of.LoadFlags != Known.LoadFlags ? "its load flags are " + (Of.LoadFlags?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "unknown") + ", not " + Known.LoadFlags.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    : Of.Initiator != BrowserInitiated ? "a page asked for it (its initiator is " + (Of.Initiator == null ? "unknown" : Clean(Of.Initiator)) + "), not the browser's own service"
                    : Of.RequestType is not (null or "other") ? "its request type is " + Of.RequestType
                    : Origin.Length > 0 ? Origin
                    : Of.Transferred ? "it connected or moved bytes"
                    : First && Of.Begin - Start > Window ? "its first began " + Seconds(Of.Begin - Start) + " after the browser's start, outside the startup window"
                    : !First && !Before.Any(Refusal => Refusal <= Of.Begin) ? "it began with no earlier one refused: not a retry"
                    : Of.Begin > Close + Tolerance ? "it began after the browser's close began"
                    : IsRefused || IsCancelledAtClose ? null
                    : CutOpen ? Cut
                    : Of.CancelledAt >= 0 ? "it was cancelled before the browser's close (an unrecognized cancellation)"
                    : !Of.Ended ? "the whole log holds no outcome of it"
                    : Of.Error == null ? "it ended without an error (a success)"
                    : "it ended with net error " + Of.Error.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (Problem != null)
                {
                    Add(Report, "the documented residual " + Known.What + " (" + Plain + ") out of its rule: " + Problem);
                    continue;
                }
                if (First)
                {
                    Report.FirstAfterStart[Known.What] = Of.Begin - Start;
                }
                if (IsRefused)
                {
                    Before.Add(Of.EndedAt);
                }
                Count(Report, Known.What + ": " + Known.Url + (IsRefused ? Refused : CancelledAtClose));
            }
        }

        private static void Add(ChromeNetLogReport Report, string What)
        {
            if (!Report.Violations.Contains(What))
            {
                Report.Violations.Add(What);
            }
        }

        private static string Seconds(long Milliseconds) => (Milliseconds / 1000.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s";

        private static void Count(ChromeNetLogReport Report, string What) => Report.Residual[What] = Report.Residual.GetValueOrDefault(What) + 1;

        private static string? Text_(JsonElement Params, string Name) =>
            Params.ValueKind == JsonValueKind.Object && Params.TryGetProperty(Name, out JsonElement Value)
                ? (Value.ValueKind == JsonValueKind.String ? Value.GetString() : Value.ToString()) : null;

        private static IEnumerable<string> Addresses(JsonElement Params)
        {
            if (Text_(Params, "address") is string One)
            {
                yield return One;
            }
            if (Params.ValueKind == JsonValueKind.Object && Params.TryGetProperty("address_list", out JsonElement List) && List.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement Each in List.EnumerateArray())
                {
                    yield return Each.ToString();
                }
            }
        }

        // the resolver rule's answer for every name ("~notfound"): nothing is asked of DNS
        private static bool Unresolvable(string Host) => Host.Contains("://~notfound", StringComparison.Ordinal) || Host == "~notfound";

        // a loopback address, alone or with a scheme and port ("127.0.0.1", "http://127.0.0.1:5000", "[::1]:443")
        internal static bool Loopback(string Where)
        {
            string Host = Where;
            if (Uri.TryCreate(Where, UriKind.Absolute, out Uri? AsUri) && AsUri.Host.Length > 0 && Where.Contains("://", StringComparison.Ordinal))
            {
                Host = AsUri.Host;
            }
            else if (IPEndPoint.TryParse(Where, out IPEndPoint? End))
            {
                return IPAddress.IsLoopback(End.Address);
            }
            Host = Host.Trim('[', ']');
            return IPAddress.TryParse(Host, out IPAddress? Address) && IPAddress.IsLoopback(Address);
        }

        // a host or proxy text without a query or credentials
        private static string Clean(string Text)
        {
            int Query = Text.IndexOfAny(new[] { '?', '#' });
            string Cut = Query < 0 ? Text : Text[..Query];
            int At = Cut.IndexOf('@', StringComparison.Ordinal);
            return At < 0 ? Cut : Cut[(At + 1)..];
        }
    }

    // The run's record of every instance's report (its durable evidence, BrowserNetworkGuard writes it at the run's end)
    internal static class BrowserNetwork
    {
        private static readonly object Gate = new object();
        internal static int Instances { get; private set; }
        internal static int Incomplete { get; private set; }
        internal static int Cancelled { get; private set; }
        internal static List<string> Violations { get; } = new();
        internal static SortedDictionary<string, int> Residual { get; } = new(StringComparer.Ordinal);
        internal static SortedSet<string> Loopback { get; } = new(StringComparer.Ordinal);
        // the browsers' versions, as their NetLogs say, and how late each residual first began (the latest of every instance's)
        internal static SortedSet<string> Versions { get; } = new(StringComparer.Ordinal);
        internal static SortedDictionary<string, long> LatestFirstAfterStart { get; } = new(StringComparer.Ordinal);

        internal static void Record(ChromeNetLogReport Report, string Instance)
        {
            lock (Gate)
            {
                Instances++;
                Versions.Add(Report.Version);
                foreach ((string What, long After) in Report.FirstAfterStart)
                {
                    LatestFirstAfterStart[What] = Math.Max(After, LatestFirstAfterStart.GetValueOrDefault(What));
                }
                if (!Report.Complete)
                {
                    Incomplete++;
                }
                Cancelled += Report.Cancelled;
                foreach (string Violation in Report.Violations)
                {
                    Violations.Add(Instance + ": " + Violation);
                }
                foreach ((string What, int Count) in Report.Residual)
                {
                    Residual[What] = Residual.GetValueOrDefault(What) + Count;
                }
                foreach (string Endpoint in Report.Loopback)
                {
                    // the kind and address of each loopback endpoint; its port changes from run to run
                    Loopback.Add(Endpoint[..(Endpoint.LastIndexOf(':') < 0 ? Endpoint.Length : Endpoint.LastIndexOf(':'))]);
                }
            }
        }

        // a test that put a violation there on purpose takes it back
        internal static void Forget(string Instance)
        {
            lock (Gate)
            {
                Violations.RemoveAll(V => V.StartsWith(Instance + ": ", StringComparison.Ordinal));
            }
        }

        // the violations of one instance (a test that caused them looks at them before it takes them back)
        internal static List<string> Of(string Instance)
        {
            lock (Gate)
            {
                return Violations.Where(V => V.StartsWith(Instance + ": ", StringComparison.Ordinal)).Select(V => V[(Instance.Length + 2)..]).ToList();
            }
        }
    }
}
