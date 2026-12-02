using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace CampertronWebTests
{
    // D159 (CI run 474): a run of .github/test-network/run-contained.sh nested in the suite's own, whose command is a DNS probe
    // with the test's own destinations: one DNS query (a single UDP datagram to port 53, the A record of a name that can't
    // exist) to each address given, never a lookup through the computer's resolver configuration. That configuration is the
    // runner's (/etc/resolv.conf, which every containment inherits): run 474's named a resolver beyond loopback, so its lookup
    // was counted beyond loopback beside its DNS packets. Before the probe, the command records the boundary as it sees it: its
    // namespaces and user, the routes, the class of the resolver configuration, /run and its masks (a containment's own tmpfs
    // over it: a nested one adds one over the one it inherits), the proxy variables (classes and counts).
    // What the run left is read whole as soon as it ends (Capture), before anything is judged; the judgement is fixed
    // (NestedCapture.Problems); a failure's diagnostic (NestedCapture.Diagnostic) is built from that capture, bounded and
    // sanitized (counts, classes, the recorded destinations' address, protocol and port, the namespaces' identities; never an
    // environment value, a line of another shape or a packet) and goes into the failure's message, which CI's log keeps; the
    // folder is removed only after (Dispose).
    internal sealed class NestedContainment : IDisposable
    {
        internal string Folder { get; }
        internal string EvidenceFolder => Path.Join(Folder, "evidence");
        internal IReadOnlyList<NestedProbe> Probes { get; }
        internal string OwnNet { get; }
        internal string OwnUid { get; }
        internal int OwnRunMasks { get; }
        internal NestedCapture? Captured { get; private set; }
        internal bool Removed { get; private set; }

        internal NestedContainment(string Folder, IReadOnlyList<NestedProbe> Probes, string OwnNet, string OwnUid, int OwnRunMasks)
        {
            this.Folder = Folder;
            this.Probes = Probes;
            this.OwnNet = OwnNet;
            this.OwnUid = OwnUid;
            this.OwnRunMasks = OwnRunMasks;
        }

        internal static string NewFolder() => Path.Join(Path.GetTempPath(), "CampertronNestedContainment-" + Guid.NewGuid().ToString("N"));

        // this test process's own network namespace and user, which the nested containment's must differ from and run as
        internal static string OwnNetNamespace() => new FileInfo("/proc/self/ns/net").LinkTarget ?? "unknown";

        internal static string OwnUserId() =>
            File.ReadAllLines("/proc/self/status").Single(L => L.StartsWith("Uid:", StringComparison.Ordinal)).Split('\t', StringSplitOptions.RemoveEmptyEntries)[1];

        // the containments' masks of /run this test process sees: the tmpfs mounts named campertron-contained on it
        internal static int OwnRunMaskCount() => File.ReadAllLines("/proc/self/mountinfo").Count(L =>
        {
            string[] Fields = L.Split(' ');
            int Dash = Array.IndexOf(Fields, "-");
            return Fields.Length > 4 && Fields[4] == "/run" && Dash > 0 && Dash + 2 < Fields.Length && Fields[Dash + 1] == "tmpfs" && Fields[Dash + 2] == "campertron-contained";
        });

        // the boundary first, then the probe (its program the next argument): R the record, P the program, then the addresses
        private const string ProbeScript = """
            R=$1; P=$2; shift 2
            {
                echo "probe process: uid $(id -u), $(readlink /proc/self/ns/net), $(readlink /proc/self/ns/pid)"
                echo "default routes: $( { ip route show default; ip -6 route show default; } | awk '{ for (i = 1; i < NF; i++) if ($i == "dev") print $(i + 1) }' | sort -u | tr '\n' ' ')"
                for A in "$@"; do
                    echo "route to $A: $(ip route get "$A" 2> /dev/null | awk '{ for (i = 1; i < NF; i++) if ($i == "dev") { print "dev " $(i + 1); exit } }')"
                done
                if [ -L /etc/resolv.conf ] && [ ! -e /etc/resolv.conf ]; then
                    echo "resolver configuration: a link to a file that is not there (in the masked /run): the resolver library's default"
                elif [ ! -r /etc/resolv.conf ]; then
                    echo "resolver configuration: none readable"
                else
                    echo "resolver configuration: $([ -L /etc/resolv.conf ] && echo "a link to a file" || echo "a file") naming $(awk '$1 == "nameserver" { if ($2 ~ /^127\./ || $2 == "::1") l++; else b++ } END { printf "%d loopback and %d beyond loopback", l, b }' /etc/resolv.conf) resolver(s)"
                fi
                if [ -e /run/systemd ] || [ -e /run/dbus ]; then echo "/run: NOT masked"; else echo "/run: masked"; fi
                echo "/run masks: $(awk '$5 == "/run" { for (i = 7; i < NF - 1; i++) if ($i == "-") { if ($(i + 1) == "tmpfs" && $(i + 2) == "campertron-contained") n++; break } } END { print n + 0 }' /proc/self/mountinfo)"
                echo "proxy variables: $(env | grep -ciE '^(http|https|all|no|auto)_proxy=')"
            } > "$R"
            exec python3 -I -c "$P" "$R" "$@"
            """;

        // one query to each address, its outcome waited for at most a second: refused (nothing listens there), no answer, an
        // answer (traffic that got through), or not sent
        private const string ProbeProgram = """
            import errno, socket, sys
            record, addresses = sys.argv[1], sys.argv[2:]
            name = b"campertron-dns-probe.invalid"
            query = b"\xc4\x74\x01\x00\x00\x01\x00\x00\x00\x00\x00\x00" + b"".join(bytes([len(p)]) + p for p in name.split(b".")) + b"\x00\x00\x01\x00\x01"
            with open(record, "a") as out:
                for address in addresses:
                    with socket.socket(socket.AF_INET6 if ":" in address else socket.AF_INET, socket.SOCK_DGRAM) as s:
                        s.settimeout(1)
                        try:
                            s.connect((address, 53))
                            s.send(query)
                            s.recv(512)
                            outcome = "answered"
                        except ConnectionRefusedError:
                            outcome = "refused"
                        except TimeoutError:
                            outcome = "no answer"
                        except OSError as error:
                            outcome = "not sent (" + errno.errorcode.get(error.errno, "error") + ")"
                    out.write("probe " + address + " udp 53: " + outcome + "\n")
            """;

        // the run, then its capture at once (before anything is judged)
        internal static NestedContainment Run(string Script, params string[] Addresses)
        {
            var Run = new NestedContainment(NewFolder(), Addresses.Select(A => new NestedProbe(A)).ToList(), OwnNetNamespace(), OwnUserId(), OwnRunMaskCount());
            Directory.CreateDirectory(Run.Folder);
            var Info = new ProcessStartInfo("/bin/bash") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (string Argument in new[] { Script, "--evidence", Run.EvidenceFolder, "--", "bash", "-c", ProbeScript, "probe", Path.Join(Run.EvidenceFolder, "probe.txt"), ProbeProgram }.Concat(Addresses))
            {
                Info.ArgumentList.Add(Argument);
            }
            using Process Started = Process.Start(Info)!;
            Task<string> Out = Started.StandardOutput.ReadToEndAsync(), Err = Started.StandardError.ReadToEndAsync();
            bool Ended = Started.WaitForExit(60000);
            if (!Ended)
            {
                Started.Kill(true);
                Started.WaitForExit();
            }
            Run.Capture(Ended ? Started.ExitCode : -1);
            return Run;
        }

        internal void Capture(int ContainmentExit) => Captured = NestedCapture.Read(EvidenceFolder, ContainmentExit);

        // null when the run recorded exactly what its probe did, else the diagnostic of what it recorded
        internal string? Failure()
        {
            NestedCapture Capture_ = Captured ?? throw new InvalidOperationException("The run's evidence was never captured.");
            IReadOnlyList<string> Problems = Capture_.Problems(Probes, OwnNet, OwnUid, OwnRunMasks);
            return Problems.Count == 0 ? null : Capture_.Diagnostic(Probes, OwnNet, Problems);
        }

        public void Dispose()
        {
            if (Directory.Exists(Folder))
            {
                Directory.Delete(Folder, true);
            }
            Removed = !Directory.Exists(Folder);
        }
    }

    // one destination of the probe: a loopback one is refused (nothing listens on port 53 there) and counted as DNS only; one
    // beyond loopback gets no answer (the only route there leads into the containment's dummy interface) and is counted as DNS
    // and beyond loopback
    internal sealed record NestedProbe(string Address)
    {
        internal bool Loopback => Address.StartsWith("127.", StringComparison.Ordinal) || Address == "::1";
        internal bool Six => Address.Contains(':');
        internal string DnsSet => Six ? "dns6" : "dns4";
        internal string BeyondSet => Six ? "beyond6" : "beyond4";
        internal string DnsElement => Address + " . udp";
        internal string BeyondElement => Address + " . udp . 53";
        internal string Outcome => Loopback ? "refused" : "no answer";
        internal string Device => Loopback ? "lo" : "ctn0";
    }

    internal sealed class NestedCapture
    {
        internal const int MaxDiagnostic = 6000;
        private const int MaxShown = 16;
        internal static readonly string[] Files = { "summary.txt", "nft.txt", "namespaces.txt", "containment.txt", "started", "probe.txt", "left-processes.txt", "left-listeners.txt" };
        internal static readonly string[] SetNames = { "dns4", "dns6", "beyond4", "beyond6", "icmp4", "icmp6" };
        // the containment's self-test's own destinations (run-contained.sh --self-test), never a nested run's
        private static readonly string[] SelfTests = { "192.0.2.1 . tcp . 443", "192.168.77.7 . tcp . 80", "2001:db8::7 . tcp . 443" };
        private static readonly Regex SummaryLine = new(@"^(command exit code|packets beyond loopback|DNS packets|attempts beyond loopback or DNS recorded|processes left running|processes exited, not yet reaped|sockets left listening|loopback TCP ports connected to|processes in the containment's namespaces after its end|command ran as user): [A-Za-z0-9 ,.()'-]*$");
        private static readonly Regex ProbeLine = new(@"^(probe process|default routes|route to [0-9a-f.:]+|resolver configuration|/run|/run masks|proxy variables|probe [0-9a-f.:]+ udp 53): [A-Za-z0-9 ,.:;()\[\]/'-]*$");
        private static readonly Regex Element = new(@"^([0-9a-f.:]+ \. (udp|tcp)( \. [0-9]+)?|[0-9.]+|[0-9a-f:]+ \. [a-z0-9-]+)$");
        private static readonly Regex Safe = new(@"^[A-Za-z0-9 .:/_\[\]*%-]+$");

        internal int ContainmentExit { get; private init; }
        internal List<string> Missing { get; } = new();
        internal List<string> Summary { get; } = new();
        internal Dictionary<string, List<string>> Sets { get; } = SetNames.ToDictionary(N => N, _ => new List<string>());
        internal int OtherShapes { get; private set; }
        internal string? NestedNet { get; private set; }
        internal string? NestedPid { get; private set; }
        internal List<string> Routes { get; } = new();
        internal string? RanAs { get; private set; }
        internal List<string> Probe { get; } = new();
        internal List<string> Left { get; } = new();

        internal static NestedCapture Read(string Evidence, int ContainmentExit)
        {
            var Capture = new NestedCapture { ContainmentExit = ContainmentExit };
            var Text = new Dictionary<string, string[]>();
            foreach (string Name in Files)
            {
                string Path_ = Path.Join(Evidence, Name);
                if (File.Exists(Path_))
                {
                    Text[Name] = File.ReadAllLines(Path_);
                }
                else
                {
                    Capture.Missing.Add(Name);
                }
            }
            string[] Lines(string Name) => Text.TryGetValue(Name, out string[]? Found) ? Found : Array.Empty<string>();
            Capture.Summary.AddRange(Lines("summary.txt").Where(L => SummaryLine.IsMatch(L)));
            Capture.ReadSets(Lines("nft.txt"));
            foreach (string Line in Lines("namespaces.txt"))
            {
                if (Regex.IsMatch(Line, @"^net:\[[0-9]+\]$"))
                {
                    Capture.NestedNet = Line;
                }
                else if (Regex.IsMatch(Line, @"^pid:\[[0-9]+\]$"))
                {
                    Capture.NestedPid = Line;
                }
            }
            bool InRoutes = false;
            foreach (string Line in Lines("containment.txt"))
            {
                if (Line == "# routes")
                {
                    InRoutes = true;
                }
                else if (InRoutes && Safe.IsMatch(Line) && Capture.Routes.Count < 12)
                {
                    Capture.Routes.Add(Line);
                }
            }
            string Started = string.Join("", Lines("started")).Trim();
            Capture.RanAs = Regex.IsMatch(Started, "^[0-9]{1,10}$") ? Started : null;
            Capture.Probe.AddRange(Lines("probe.txt").Where(L => ProbeLine.IsMatch(L)).Take(40));
            Capture.Left.AddRange(Lines("left-processes.txt").Concat(Lines("left-listeners.txt")).Select(L => L.Trim()).Where(L => L.Length > 0 && Safe.IsMatch(L)).Take(8));
            return Capture;
        }

        // nft list table's sets: "set NAME {", then (when it has any) "elements = { A,", more lines, "Z }"
        private void ReadSets(string[] Nft)
        {
            string? Set = null;
            var Collected = new StringBuilder();
            bool InElements = false;
            foreach (string Raw in Nft)
            {
                string Line = Raw.Trim();
                Match Opens = Regex.Match(Line, @"^set ([a-z0-9]+) \{$");
                if (Opens.Success)
                {
                    Set = Opens.Groups[1].Value;
                    continue;
                }
                if (Set == null)
                {
                    continue;
                }
                if (!InElements && Line.StartsWith("elements = {", StringComparison.Ordinal))
                {
                    InElements = true;
                    Collected.Clear();
                    Line = Line["elements = {".Length..];
                }
                if (InElements)
                {
                    int End = Line.IndexOf('}');
                    Collected.Append(End >= 0 ? Line[..End] : Line).Append(',');
                    if (End >= 0)
                    {
                        InElements = false;
                        foreach (string Item in Collected.ToString().Split(',').Select(I => I.Trim()).Where(I => I.Length > 0))
                        {
                            if (Sets.TryGetValue(Set, out List<string>? Into) && Element.IsMatch(Item))
                            {
                                Into.Add(Item);
                            }
                            else
                            {
                                OtherShapes++;
                            }
                        }
                    }
                    continue;
                }
                if (Line == "}")
                {
                    Set = null;
                }
            }
        }

        private int? Count(string Label)
        {
            string? Line = Summary.FirstOrDefault(L => L.StartsWith(Label + ": ", StringComparison.Ordinal));
            Match Number = Line == null ? Match.Empty : Regex.Match(Line[(Label.Length + 2)..], "^[0-9]+");
            return Number.Success ? int.Parse(Number.Value, System.Globalization.CultureInfo.InvariantCulture) : null;
        }

        // what each recorded destination is: the probe's, the containment self-test's own, or one nothing here asked for
        internal static string Kind(string Set, string Item, IReadOnlyList<NestedProbe> Probes)
        {
            if (Probes.Any(P => (Set == P.DnsSet && Item == P.DnsElement) || (!P.Loopback && Set == P.BeyondSet && Item == P.BeyondElement)))
            {
                return "the probe's";
            }
            if (SelfTests.Contains(Item))
            {
                return "the containment self-test's own probe, not this run's";
            }
            if (Set == "icmp6" && Regex.IsMatch(Item, @" \. (nd-router-solicit|mld2-listener-report)$"))
            {
                return "the kernel's own (the containment does not count it)";
            }
            return Set.StartsWith("dns", StringComparison.Ordinal) && Regex.IsMatch(Item, @"^(127\.|::1 )")
                ? "unexpected: a DNS packet to a loopback resolver the probe did not ask (a lookup through the resolver configuration)"
                : "unexpected: not the probe's";
        }

        internal static string OutcomeKind(string Outcome) => Outcome switch
        {
            "refused" => "blocked: refused, nothing listens on port 53 in the containment",
            "no answer" => "blocked: no answer within its bound (the only route beyond loopback leads into the dummy interface)",
            "answered" => "NOT blocked: an answer came back",
            _ => "not sent",
        };

        // the fixed judgement: the containment failed the run, counted exactly the probe's packets, recorded exactly its
        // destinations, the probe got no answer, the boundary held (/run masked by the nested containment itself, one tmpfs more
        // than this process sees), the evidence is the nested containment's own, nothing was left
        internal IReadOnlyList<string> Problems(IReadOnlyList<NestedProbe> Probes, string OwnNet, string OwnUid, int OwnRunMasks)
        {
            var Found = new List<string>();
            foreach (string Name in Missing)
            {
                Found.Add("the evidence was not there to read: " + Name);
            }
            if (ContainmentExit != 3)
            {
                Found.Add("the containment's exit code: " + ContainmentExit + ", not 3 (an attempt it recorded fails the run)");
            }
            void Expect(string Label, int Wanted)
            {
                int? Got = Count(Label);
                if (Got != Wanted)
                {
                    Found.Add(Label + ": " + (Got?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "not recorded") + ", expected " + Wanted);
                }
            }
            Expect("command exit code", 0);
            Expect("DNS packets", Probes.Count);
            Expect("packets beyond loopback", Probes.Count(P => !P.Loopback));
            Expect("processes left running", 0);
            Expect("sockets left listening", 0);
            Expect("processes in the containment's namespaces after its end", 0);
            foreach (string Set in SetNames)
            {
                var Wanted = Probes.Where(P => P.DnsSet == Set).Select(P => P.DnsElement)
                    .Concat(Probes.Where(P => !P.Loopback && P.BeyondSet == Set).Select(P => P.BeyondElement)).ToList();
                foreach (string Item in Sets[Set].Where(I => !Wanted.Contains(I) && !Kind(Set, I, Probes).StartsWith("the kernel's", StringComparison.Ordinal)))
                {
                    Found.Add("recorded in " + Set + ", not by the probe: " + Item + " (" + Kind(Set, Item, Probes) + ")");
                }
                foreach (string Item in Wanted.Where(W => !Sets[Set].Contains(W)))
                {
                    Found.Add("the probe's destination not recorded in " + Set + ": " + Item);
                }
            }
            if (OtherShapes > 0)
            {
                Found.Add(OtherShapes + " recorded element(s) of another shape");
            }
            foreach (NestedProbe P in Probes)
            {
                string[] Said = Probe.Where(L => L.StartsWith("probe " + P.Address + " udp 53: ", StringComparison.Ordinal)).ToArray();
                string? Outcome = Said.Length == 1 ? Said[0][("probe " + P.Address + " udp 53: ").Length..] : null;
                if (Outcome == "answered")
                {
                    Found.Add("an answer came back from " + P.Address + ": the probe reached a resolver");
                }
                else if (Outcome != P.Outcome)
                {
                    Found.Add("the probe's outcome for " + P.Address + ": " + (Outcome ?? "not recorded once") + ", expected " + P.Outcome);
                }
                if (!Probe.Contains("route to " + P.Address + ": dev " + P.Device))
                {
                    Found.Add("the route to " + P.Address + " is not through " + P.Device);
                }
            }
            foreach (string Line in new[] { "default routes: ctn0 ", "/run: masked", "/run masks: " + (OwnRunMasks + 1), "proxy variables: 0" })
            {
                if (!Probe.Contains(Line))
                {
                    Found.Add("the boundary as the probe saw it lacks: " + Line.Trim());
                }
            }
            string? Process = Probe.FirstOrDefault(L => L.StartsWith("probe process: ", StringComparison.Ordinal));
            if (Process == null || !Process.StartsWith("probe process: uid " + OwnUid + ", ", StringComparison.Ordinal) || OwnUid == "0")
            {
                Found.Add("the probe did not run as this test's user (" + OwnUid + ")");
            }
            if (RanAs != OwnUid)
            {
                Found.Add("the command ran as user " + (RanAs ?? "not recorded") + ", not " + OwnUid);
            }
            if (NestedNet == null || NestedNet == OwnNet)
            {
                Found.Add("the evidence is not a nested containment's: its network namespace is " + (NestedNet == null ? "not recorded" : "this test process's own"));
            }
            else if (Process == null || !Process.Contains(", " + NestedNet + ", ", StringComparison.Ordinal))
            {
                Found.Add("the probe did not run in the nested containment's network namespace");
            }
            return Found;
        }

        // bounded and sanitized: only lines of the shapes read above, a few of each, and the problems
        internal string Diagnostic(IReadOnlyList<NestedProbe> Probes, string OwnNet, IReadOnlyList<string> Problems)
        {
            var Text = new StringBuilder();
            Text.AppendLine("the nested containment's run (D159: its own evidence, not the run's around it) of a DNS probe to " + string.Join(", ", Probes.Select(P => P.Address)));
            Text.AppendLine("containment exit code: " + ContainmentExit);
            Text.AppendLine("namespaces: nested " + (NestedNet ?? "net not recorded") + " " + (NestedPid ?? "pid not recorded") + "; this test process " + OwnNet
                + (NestedNet != null && NestedNet != OwnNet ? " (another)" : " (NOT another)"));
            Text.AppendLine("the boundary as the probe saw it, and its outcomes:");
            foreach (string Line in Probe.Take(MaxShown))
            {
                Match Outcome = Regex.Match(Line, @"^probe [0-9a-f.:]+ udp 53: (.*)$");
                Text.AppendLine("  " + Line + (Outcome.Success ? " (" + OutcomeKind(Outcome.Groups[1].Value) + ")" : ""));
            }
            Text.AppendLine("the containment's record (summary.txt):");
            foreach (string Line in Summary)
            {
                Text.AppendLine("  " + Line);
            }
            Text.AppendLine("recorded destinations (nft.txt: address, protocol and port):");
            foreach (string Set in SetNames)
            {
                foreach (string Item in Sets[Set].Take(MaxShown))
                {
                    Text.AppendLine("  " + Set + " " + Item + ": " + Kind(Set, Item, Probes));
                }
                if (Sets[Set].Count > MaxShown)
                {
                    Text.AppendLine("  " + Set + ": and " + (Sets[Set].Count - MaxShown) + " more");
                }
            }
            if (OtherShapes > 0)
            {
                Text.AppendLine("  " + OtherShapes + " element(s) of another shape, not shown");
            }
            Text.AppendLine("routes in the containment (containment.txt):");
            foreach (string Line in Routes)
            {
                Text.AppendLine("  " + Line);
            }
            Text.AppendLine("left running or listening: " + (Left.Count == 0 ? "nothing" : string.Join("; ", Left)));
            Text.AppendLine("the command ran as user: " + (RanAs ?? "not recorded"));
            Text.AppendLine("evidence not there to read: " + (Missing.Count == 0 ? "none" : string.Join(", ", Missing)));
            Text.AppendLine("problems:");
            foreach (string Problem in Problems.Take(MaxShown * 2))
            {
                Text.AppendLine("  - " + Problem);
            }
            string Whole = Text.ToString();
            return Whole.Length <= MaxDiagnostic ? Whole : Whole[..(MaxDiagnostic - 40)] + "\n(cut at " + (MaxDiagnostic - 40) + " characters)\n";
        }
    }
}
