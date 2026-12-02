namespace CampertronWebTests
{
    // D159 (CI run 474): the nested containment run's evidence, judged and kept by NestedContainment, on fixtures written here
    // (no namespace, no process, no network): a run that recorded exactly its probe passes; one shaped like run 474's (a
    // lookup through a runner's resolver configuration that named a resolver beyond loopback) fails with a diagnostic that
    // holds every record, bounded, with no value of another shape; that diagnostic is the capture's, so the folder's removal
    // keeps it; evidence that is not there is a problem, never a pass; each recorded destination and outcome is named for what
    // it is (the probe's, the containment self-test's own, unexpected; blocked or answered); and evidence of this process's own
    // network namespace is not a nested containment's.
    public class NestedContainmentEvidenceTests
    {
        private const string OwnNet = "net:[4026531840]";
        private const string NestedNet = "net:[4026533622]";
        private const string Uid = "1000";
        // the masks of /run this test process sees (the run's own containment's), so the nested one's is the second
        private const int OwnRunMasks = 1;

        private sealed class Fixture : IDisposable
        {
            internal string Folder { get; } = NestedContainment.NewFolder();
            internal string Evidence => Path.Join(Folder, "evidence");
            internal int Dns = 1, Beyond, CommandExit, Left, Listening, Remaining;
            internal string Net = NestedNet;
            internal List<(string Set, string Item)> Elements = new();
            internal List<string> Outcomes = new();
            internal string Resolver = "a file naming 1 loopback and 0 beyond loopback resolver(s)";
            internal string Run = "/run: masked";
            internal int RunMasks = 2;
            internal int Proxies;
            internal List<string> ExtraLines = new();

            internal static Fixture LoopbackPass()
            {
                var F = new Fixture();
                F.Elements.Add(("dns4", "127.0.0.1 . udp"));
                F.Outcomes.Add("probe 127.0.0.1 udp 53: refused");
                return F;
            }

            internal NestedContainment Write(params string[] Addresses)
            {
                Directory.CreateDirectory(Evidence);
                var Sets = new System.Text.StringBuilder("table inet contained {\n\tcounter beyond {\n\t\tpackets " + Beyond + " bytes 0\n\t}\n");
                foreach (string Set in NestedCapture.SetNames)
                {
                    Sets.Append("\tset " + Set + " {\n\t\ttype ipv4_addr\n\t\tsize 65535\n\t\tflags dynamic\n");
                    string[] Items = Elements.Where(E => E.Set == Set).Select(E => E.Item).ToArray();
                    if (Items.Length > 0)
                    {
                        Sets.Append("\t\telements = { " + string.Join(",\n\t\t\t     ", Items) + " }\n");
                    }
                    Sets.Append("\t}\n");
                }
                Sets.Append("\tchain out {\n\t\ttype filter hook output priority 0; policy accept;\n\t}\n}\n");
                File.WriteAllText(Path.Join(Evidence, "nft.txt"), Sets.ToString());
                File.WriteAllLines(Path.Join(Evidence, "summary.txt"), new[]
                {
                    "command exit code: " + CommandExit,
                    "packets beyond loopback: " + Beyond + " (nft counter beyond)",
                    "DNS packets: " + Dns + " (nft counter dns, any address)",
                    "attempts beyond loopback or DNS recorded: " + Elements.Select(E => E.Set).Distinct().Count() + " set(s) with elements (nft.txt)",
                    "processes left running: " + Left + " (left-processes.txt)",
                    "processes exited, not yet reaped: 0 (exited-unreaped.txt; the namespace's end reaps them)",
                    "sockets left listening: " + Listening + " (left-listeners.txt)",
                    "loopback TCP ports connected to: 0 or more (nft.txt, loop4 and loop6)",
                    "processes in the containment's namespaces after its end: " + Remaining,
                    "command ran as user: " + Uid,
                });
                File.WriteAllLines(Path.Join(Evidence, "namespaces.txt"), new[] { "pid:[4026533621]", Net });
                File.WriteAllLines(Path.Join(Evidence, "containment.txt"), new[] { "# interfaces", "lo UNKNOWN 127.0.0.1/8 ::1/128", "ctn0 UNKNOWN 10.255.0.2/24 fd00:255::2/64", "# routes",
                    "default via 10.255.0.1 dev ctn0", "10.255.0.0/24 dev ctn0 proto kernel scope link src 10.255.0.2" }.Concat(ExtraLines));
                File.WriteAllText(Path.Join(Evidence, "started"), Uid + "\n");
                var Probe = new List<string> { "probe process: uid " + Uid + ", " + Net + ", pid:[4026533623]", "default routes: ctn0 " };
                Probe.AddRange(Addresses.Select(A => "route to " + A + ": dev " + new NestedProbe(A).Device));
                Probe.AddRange(new[] { "resolver configuration: " + Resolver, Run, "/run masks: " + RunMasks, "proxy variables: " + Proxies });
                Probe.AddRange(Outcomes);
                Probe.AddRange(ExtraLines);
                File.WriteAllLines(Path.Join(Evidence, "probe.txt"), Probe);
                File.WriteAllLines(Path.Join(Evidence, "left-processes.txt"), ExtraLines);
                File.WriteAllText(Path.Join(Evidence, "left-listeners.txt"), "");
                return new NestedContainment(Folder, Addresses.Select(A => new NestedProbe(A)).ToList(), OwnNet, Uid, OwnRunMasks);
            }

            public void Dispose()
            {
                if (Directory.Exists(Folder))
                {
                    Directory.Delete(Folder, true);
                }
            }
        }

        private static string? Judge(Fixture F, params string[] Addresses)
        {
            NestedContainment Run = F.Write(Addresses);
            Run.Capture(3);
            return Run.Failure();
        }

        // a judgement that must fail: a pass is the defect itself, said as such (never an exception about a missing text)
        private static string Fails(Fixture F, params string[] Addresses)
        {
            string? Diagnostic = Judge(F, Addresses);
            Assert.That(Diagnostic, Is.Not.Null, "the judgement passed evidence it must fail");
            return Diagnostic!;
        }

        [Test]
        public void ARunThatRecordedExactlyItsProbe_Passes_LoopbackAndBeyond()
        {
            using (Fixture Loopback = Fixture.LoopbackPass())
            {
                Assert.That(Judge(Loopback, "127.0.0.1"), Is.Null);
            }
            using var Beyond = new Fixture { Beyond = 1 };
            Beyond.Elements.AddRange(new[] { ("dns4", "192.0.2.53 . udp"), ("beyond4", "192.0.2.53 . udp . 53"), ("icmp6", "ff02::16 . mld2-listener-report") });
            Beyond.Outcomes.Add("probe 192.0.2.53 udp 53: no answer");
            Assert.That(Judge(Beyond, "192.0.2.53"), Is.Null, "the kernel's own listener report is not the probe's, and not counted");
        }

        // run 474's shape: getent through a runner's resolvers (two on loopback, one beyond it, a search domain): 24 DNS
        // packets, 8 beyond loopback, getent's exit code 2, no probe outcome; a documentation address stands for the runner's
        [Test]
        public void ARunShapedLikeRun474s_Fails_WithADiagnosticThatHoldsEveryRecord_BoundedAndWithoutAValueOfAnotherShape()
        {
            using var F = new Fixture { Dns = 24, Beyond = 8, CommandExit = 2, Resolver = "a file naming 2 loopback and 1 beyond loopback resolver(s)" };
            F.Elements.AddRange(new[] { ("dns4", "127.0.0.53 . udp"), ("dns4", "127.0.0.100 . udp"), ("dns4", "192.0.2.53 . udp"), ("beyond4", "192.0.2.53 . udp . 53") });
            // a canary: a line of another shape in the files a diagnostic reads, as an environment value would be
            F.ExtraLines.Add("HTTPS_PROXY=http://user:cnry-1f3a9@proxy.invalid:3128");
            string Diagnostic = Fails(F, "127.0.0.1");
            foreach (string Expected in new[]
            {
                "containment exit code: 3",
                "namespaces: nested " + NestedNet + " pid:[4026533621]; this test process " + OwnNet + " (another)",
                "probe process: uid 1000, " + NestedNet, "default routes: ctn0", "route to 127.0.0.1: dev lo",
                "resolver configuration: a file naming 2 loopback and 1 beyond loopback resolver(s)", "/run: masked", "/run masks: 2", "proxy variables: 0",
                "command exit code: 2", "packets beyond loopback: 8 (nft counter beyond)", "DNS packets: 24 (nft counter dns, any address)",
                "processes in the containment's namespaces after its end: 0", "command ran as user: 1000",
                "dns4 127.0.0.53 . udp: unexpected: a DNS packet to a loopback resolver the probe did not ask",
                "dns4 192.0.2.53 . udp: unexpected: not the probe's", "beyond4 192.0.2.53 . udp . 53: unexpected: not the probe's",
                "default via 10.255.0.1 dev ctn0", "left running or listening: nothing", "evidence not there to read: none",
                "  - command exit code: 2, expected 0", "  - DNS packets: 24, expected 1", "  - packets beyond loopback: 8, expected 0",
                "  - the probe's destination not recorded in dns4: 127.0.0.1 . udp",
                "  - the probe's outcome for 127.0.0.1: not recorded once, expected refused",
            })
            {
                Assert.That(Diagnostic, Does.Contain(Expected));
            }
            Assert.That(Diagnostic.Length, Is.LessThanOrEqualTo(NestedCapture.MaxDiagnostic));
            Assert.That(Diagnostic, Does.Not.Contain("cnry-").And.Not.Contain("PROXY=").And.Not.Contain("proxy.invalid"), "no line of another shape");
        }

        [Test]
        public void TheDiagnostic_IsTheCaptures_SoTheFoldersRemovalAfterItKeepsIt()
        {
            using var F = new Fixture { Dns = 2 };
            F.Elements.Add(("dns4", "127.0.0.1 . udp"));
            F.Outcomes.Add("probe 127.0.0.1 udp 53: refused");
            NestedContainment Run = F.Write("127.0.0.1");
            Run.Capture(3);
            string? Before = Run.Failure();
            Assert.That(Before, Is.Not.Null, "the judgement passed evidence it must fail");
            Assert.That(Before, Does.Contain("  - DNS packets: 2, expected 1"));
            Run.Dispose();
            Assert.That(Run.Removed, Is.True, "the folder removed");
            Assert.That(Directory.Exists(Run.Folder), Is.False);
            Assert.That(Run.Failure(), Is.EqualTo(Before), "the same diagnostic after the removal: the capture's, not the folder's");
        }

        [Test]
        public void EvidenceThatIsNotThere_IsAProblemOfItsOwn_NeverAPass()
        {
            using var F = Fixture.LoopbackPass();
            NestedContainment Run = F.Write("127.0.0.1");
            Directory.Delete(F.Evidence, true);
            Run.Capture(3);
            string? Diagnostic = Run.Failure();
            Assert.That(Diagnostic, Is.Not.Null, "the judgement passed evidence that is not there");
            foreach (string Name in NestedCapture.Files)
            {
                Assert.That(Diagnostic, Does.Contain("  - the evidence was not there to read: " + Name));
            }
            Assert.That(Diagnostic, Does.Contain("evidence not there to read: summary.txt, nft.txt"));
            Assert.Throws<InvalidOperationException>(() => new NestedContainment(F.Folder, new[] { new NestedProbe("127.0.0.1") }, OwnNet, Uid, OwnRunMasks).Failure(), "never judged before it is captured");
        }

        [Test]
        public void EachRecordedDestinationAndOutcome_IsNamedForWhatItIs()
        {
            using var F = new Fixture { Dns = 1, Beyond = 2 };
            F.Elements.AddRange(new[] { ("dns4", "192.0.2.53 . udp"), ("beyond4", "192.0.2.53 . udp . 53"), ("beyond4", "192.0.2.1 . tcp . 443") });
            F.Outcomes.Add("probe 192.0.2.53 udp 53: answered");
            string Diagnostic = Fails(F, "192.0.2.53");
            Assert.That(Diagnostic, Does.Contain("dns4 192.0.2.53 . udp: the probe's"));
            Assert.That(Diagnostic, Does.Contain("beyond4 192.0.2.53 . udp . 53: the probe's"));
            Assert.That(Diagnostic, Does.Contain("beyond4 192.0.2.1 . tcp . 443: the containment self-test's own probe, not this run's"));
            Assert.That(Diagnostic, Does.Contain("probe 192.0.2.53 udp 53: answered (NOT blocked: an answer came back)"));
            Assert.That(Diagnostic, Does.Contain("  - an answer came back from 192.0.2.53: the probe reached a resolver"));
            Assert.That(Diagnostic, Does.Contain("  - recorded in beyond4, not by the probe: 192.0.2.1 . tcp . 443"));
            Assert.That(NestedCapture.OutcomeKind("refused"), Does.StartWith("blocked"));
            Assert.That(NestedCapture.OutcomeKind("no answer"), Does.StartWith("blocked"));
            Assert.That(NestedCapture.OutcomeKind("not sent (ENETUNREACH)"), Is.EqualTo("not sent"));
        }

        [TestCase("own namespace", "the evidence is not a nested containment's: its network namespace is this test process's own")]
        [TestCase("/run", "the boundary as the probe saw it lacks: /run: masked")]
        [TestCase("/run inherited", "the boundary as the probe saw it lacks: /run masks: 2")]
        [TestCase("proxy", "the boundary as the probe saw it lacks: proxy variables: 0")]
        [TestCase("left", "processes left running: 1, expected 0")]
        [TestCase("listening", "sockets left listening: 1, expected 0")]
        [TestCase("remaining", "processes in the containment's namespaces after its end: 1, expected 0")]
        [TestCase("not counted", "DNS packets: 0, expected 1")]
        public void ABoundaryThatDidNotHold_OrEvidenceThatIsNotTheNestedRunsOwn_FailsTheJudgement(string Case, string Problem)
        {
            using var F = Fixture.LoopbackPass();
            switch (Case)
            {
                case "own namespace": F.Net = OwnNet; break;
                case "/run": F.Run = "/run: NOT masked"; break;
                case "/run inherited": F.RunMasks = 1; break;
                case "proxy": F.Proxies = 1; break;
                case "left": F.Left = 1; break;
                case "listening": F.Listening = 1; break;
                case "remaining": F.Remaining = 1; break;
                case "not counted": F.Dns = 0; break;
            }
            Assert.That(Fails(F, "127.0.0.1"), Does.Contain("  - " + Problem));
        }

        [Test]
        public void TheDiagnostic_IsBounded_HoweverMuchWasRecorded()
        {
            using var F = new Fixture { Dns = 600, Beyond = 600 };
            for (int i = 0; i < 300; i++)
            {
                F.Elements.Add(("beyond4", "198.51.100." + (i % 250) + " . tcp . " + (1000 + i)));
                F.Elements.Add(("dns6", "2001:db8::" + i.ToString("x", System.Globalization.CultureInfo.InvariantCulture) + " . udp"));
            }
            string Diagnostic = Fails(F, "127.0.0.1");
            Assert.That(Diagnostic.Length, Is.LessThanOrEqualTo(NestedCapture.MaxDiagnostic));
            Assert.That(Diagnostic, Does.Contain("beyond4: and 284 more"));
        }
    }
}
