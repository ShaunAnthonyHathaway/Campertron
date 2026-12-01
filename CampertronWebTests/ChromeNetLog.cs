using System.Net;
using System.Text.Json;

namespace CampertronWebTests
{
    // What one Chrome instance's own NetLog says about the network (TD-75, §EU): every URL request, name resolution, proxy
    // decision and socket of its network service, from its start to its end. Only loopback is in policy (the tests' web UI and
    // DevTools on 127.0.0.1). Out of policy, and a violation: a request to any other host; a name resolved by DNS (a resolution
    // of anything but the resolver rule's ~notfound or a loopback address); a proxy configured or used; a TCP connect, or a UDP
    // connect that sends, to anything but loopback. An attempt counts whether or not it succeeded.
    // The residual, recorded and not a violation while it stays so (TD-75 open): the three requests of Chrome 155's own
    // services that no supported switch, feature, preference or policy removed (validation record §EU), each only when it never
    // connected and it ended refused by the resolver rule (net::ERR_NAME_NOT_RESOLVED) before any DNS, proxy or socket, or the
    // log holds no outcome of it: the browser's close cancelled it first (a CANCELLED event and an end without an error, as
    // Chrome logs every request open at its close), or the log was cut short before it (both since CI run 448); and the host resolver's
    // IPv6 reachability probe, a UDP connect that sends nothing. Any other outcome is a violation, an end without an error
    // that was not cancelled (a success) too. Its descriptions are sanitized: a scheme, host, port and path, the
    // traffic annotation, an error number; never a query, header, cookie, body or the profile's data.
    internal sealed class ChromeNetLogReport
    {
        internal List<string> Violations { get; } = new();
        internal SortedDictionary<string, int> Residual { get; } = new(StringComparer.Ordinal);
        internal SortedSet<string> Loopback { get; } = new(StringComparer.Ordinal);
        internal int Events { get; set; }
        // the URL requests, loopback's too, that the browser's close cancelled before their outcome
        internal int Cancelled { get; set; }
        // false when the log was cut short (a browser killed at once); what it holds is still read
        internal bool Complete { get; set; }
    }

    internal static class ChromeNetLog
    {
        internal sealed record ResidualRequest(string Url, string Annotation, string What);

        internal static readonly ResidualRequest[] Residuals =
        {
            new("https://accounts.google.com/ListAccounts", "35565745", "the account manager's cookie check (AccountReconcilor, GaiaAuthFetcher)"),
            new("https://android.clients.google.com/checkin", "65957842", "GCM's check-in"),
            new("https://update.googleapis.com/service/update2/json", "54845618", "the component updater's on-demand check")
        };

        // the host resolver's IPv6 reachability probe: a UDP connect to this address that sends nothing
        internal const string Probe = "[2001:4860:4860::8888]:443";
        internal const string ProbeWhat = "the host resolver's IPv6 reachability probe (a UDP connect that sends nothing)";

        private const int NameNotResolved = -105;

        internal static ChromeNetLogReport Read(string Path_)
        {
            if (!File.Exists(Path_))
            {
                var Missing = new ChromeNetLogReport();
                Missing.Violations.Add("the browser's NetLog is missing, so its network was not observed");
                return Missing;
            }
            return Parse(File.ReadAllText(Path_));
        }

        private sealed class Source
        {
            internal string? Url;
            internal string? Annotation;
            internal int? Error;
            internal bool Ended;
            internal bool Cancelled;
            internal bool Connected;
            internal bool Sent;
            internal List<string> Udp { get; } = new();
        }

        internal static ChromeNetLogReport Parse(string Text)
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
                // cut short: the events written so far
                string Cut = Text.TrimEnd().TrimEnd(',');
                if (!Cut.EndsWith("]}", StringComparison.Ordinal))
                {
                    Cut += "]}";
                }
                try
                {
                    Document = JsonDocument.Parse(Cut);
                }
                catch (JsonException)
                {
                    Report.Violations.Add("the browser's NetLog could not be read, so its network was not observed");
                    return Report;
                }
            }
            using (Document)
            {
                try
                {
                    Judge(Document.RootElement, Report);
                }
                catch (Exception Unexpected) when (Unexpected is InvalidOperationException or KeyNotFoundException or FormatException)
                {
                    Report.Violations.Add("the browser's NetLog could not be read, so its network was not observed");
                }
            }
            return Report;
        }

        private static void Judge(JsonElement Root, ChromeNetLogReport Report)
        {
            {
                var Types = new Dictionary<int, string>();
                foreach (JsonProperty Type in Root.GetProperty("constants").GetProperty("logEventTypes").EnumerateObject())
                {
                    Types[Type.Value.GetInt32()] = Type.Name;
                }
                var Sources = new Dictionary<long, Source>();
                if (!Root.TryGetProperty("events", out JsonElement Events))
                {
                    Report.Violations.Add("the browser's NetLog holds no events, so its network was not observed");
                    return;
                }
                foreach (JsonElement Event in Events.EnumerateArray())
                {
                    Report.Events++;
                    string Type = Types.TryGetValue(Event.GetProperty("type").GetInt32(), out string? Named) ? Named : "?";
                    long Id = Event.GetProperty("source").GetProperty("id").GetInt64();
                    int Phase = Event.TryGetProperty("phase", out JsonElement P) ? P.GetInt32() : 0;
                    JsonElement Params = Event.TryGetProperty("params", out JsonElement Found) && Found.ValueKind == JsonValueKind.Object ? Found : default;
                    if (!Sources.TryGetValue(Id, out Source? Of))
                    {
                        Sources[Id] = Of = new Source();
                    }
                    // a URL request's own record (its REQUEST_ALIVE: the URL, the traffic annotation, the end's error); other
                    // sources that only name its URL (a stream job, a CORS check) are not requests of their own
                    if (Type == "REQUEST_ALIVE" && Phase == 1 && Text_(Params, "url") is string Url)
                    {
                        Of.Url = Url;
                    }
                    if (Text_(Params, "traffic_annotation") is string Annotation)
                    {
                        Of.Annotation = Annotation;
                    }
                    if ((Type == "REQUEST_ALIVE" || Type == "URL_REQUEST_START_JOB") && Phase == 2 && Text_(Params, "net_error") is string Error
                        && int.TryParse(Error, out int Number))
                    {
                        Of.Error = Number;
                    }
                    // its end (Chrome writes no error for a success or a cancel), a cancel, and a connection made (to anything)
                    if (Type == "REQUEST_ALIVE" && Phase == 2)
                    {
                        Of.Ended = true;
                    }
                    else if (Type == "CANCELLED")
                    {
                        Of.Cancelled = true;
                    }
                    else if (Type == "URL_REQUEST_DELEGATE_CONNECTED" || Type == "HTTP_TRANSACTION_SEND_REQUEST")
                    {
                        Of.Connected = true;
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
                            Of.Udp.Add(UdpAddress);
                        }
                    }
                    else if (Type == "UDP_BYTES_SENT" || Type == "SOCKET_BYTES_SENT")
                    {
                        Of.Sent = true;
                    }
                }
                foreach (Source Of in Sources.Values)
                {
                    foreach (string Address in Of.Udp)
                    {
                        if (Address == Probe && !Of.Sent)
                        {
                            Count(Report, ProbeWhat);
                        }
                        else
                        {
                            Add(Report, "a UDP connect to " + Address + (Of.Sent ? ", which sent" : string.Empty));
                        }
                    }
                    if (Of.Url == null || !Uri.TryCreate(Of.Url, UriKind.Absolute, out Uri? Address_) || Address_.Scheme is not ("http" or "https" or "ws" or "wss"))
                    {
                        continue;
                    }
                    // the scheme, host, port and path: no user, password, query or fragment
                    string Plain = Address_.Scheme + "://" + Address_.Authority + Address_.AbsolutePath;
                    bool CancelledAtClose = Of.Cancelled && Of.Ended && Of.Error == null;
                    if (CancelledAtClose)
                    {
                        Report.Cancelled++;
                    }
                    if (Loopback(Address_.Host))
                    {
                        Report.Loopback.Add(Address_.Scheme + " " + Address_.Host + ":" + Address_.Port.ToString(System.Globalization.CultureInfo.InvariantCulture));
                        continue;
                    }
                    ResidualRequest? Known = Residuals.FirstOrDefault(R => R.Url == Plain && R.Annotation == Of.Annotation);
                    string? Outcome = Known == null || Of.Connected ? null
                        : Of.Error == NameNotResolved ? string.Empty
                        : CancelledAtClose ? " (cancelled by the browser's close before an outcome)"
                        : Of.Error == null && !Of.Ended && !Report.Complete ? " (the log cut short before its outcome)"
                        : null;
                    if (Known != null && Outcome != null)
                    {
                        Count(Report, Known.What + ": " + Known.Url + Outcome);
                    }
                    else
                    {
                        Add(Report, "a request to " + Plain + " (traffic annotation " + (Of.Annotation ?? "none") + ", net error " + (Of.Error?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "none") + ")");
                    }
                }
            }
        }

        private static void Add(ChromeNetLogReport Report, string What)
        {
            if (!Report.Violations.Contains(What))
            {
                Report.Violations.Add(What);
            }
        }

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

        internal static void Record(ChromeNetLogReport Report, string Instance)
        {
            lock (Gate)
            {
                Instances++;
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
    }
}
