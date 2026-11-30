using System.Net.Sockets;
using System.Reflection;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Interactive;
using CampertronLibrary.function.Transfer.Beam;
using CampertronLibrary.function.Transfer.Beam.Network;
using CampertronLibrary.function.Transfer.Beam.SelfTest;
using CampertronLibrary.function.Transfer.SelfTest;
using CampertronUnitTests.function.Transfer;
using static CampertronUnitTests.function.Beam.BeamTesting;

namespace CampertronUnitTests.function.Beam
{
    // Beam's release self-test (Beam's native validation, TD-73; CampertronConsole --beam-selftest): every check of the fixed
    // list passes here, a failed or missing check fails the result, the known answers are the independent calculation's, the
    // exchanges run the production sessions, listener and send on loopback only, nothing is left running, bound or printed, and
    // the entry takes nothing and is in no help. Linux and, through the Windows job, Windows; the release workflow runs the
    // command itself on every release target.
    public class BeamSelfTestTests
    {
        private static readonly Regex Line = new Regex(@"^beam-selftest [a-z0-9-]+=(ok|failed|unavailable)$");

        [Test]
        public void EveryCheck_PassesHere_InItsFixedOrder_AndEachLineIsAFixedFact()
        {
            BeamSelfTest.Report Report = BeamSelfTest.Run();
            Assert.That(Report.Checks.Select(C => C.Name), Is.EqualTo(BeamSelfTest.Names));
            Assert.That(BeamSelfTest.Names, Has.Length.EqualTo(25));
            Assert.That(Report.Checks.Where(C => C.Result != BeamSelfTest.Outcome.Ok && !(C.Name == "tcp-ipv6-exchange" && C.Result == BeamSelfTest.Outcome.Unavailable)), Is.Empty,
                string.Join(", ", Report.Checks.Select(C => C.Name + "=" + C.Result)));
            Assert.That(Report.Passed, Is.True);
            List<string> Lines = Report.Lines.ToList();
            Assert.That(Lines[0], Is.EqualTo("beam-selftest runtime=" + System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier + " "
                + System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture));
            Assert.That(Lines.Skip(1), Has.All.Match(Line.ToString()));
            Assert.That(Lines.Last(), Is.EqualTo("beam-selftest result=ok"));
            // IPv6 loopback is judged by the computer's own answer, never assumed
            Assert.That(Report.Checks.Single(C => C.Name == "tcp-ipv6-exchange").Result, Is.EqualTo(Network.BeamNet.HasIPv6Loopback() ? BeamSelfTest.Outcome.Ok : BeamSelfTest.Outcome.Unavailable));
        }

        [Test]
        public void TheTcpChecks_RanTheProductionListenerAndSend_OnLoopback_AndLeftNothing()
        {
            BeamSelfTest.Report Report = BeamSelfTest.Run();
            BeamSelfTest.TcpEvidence Four = Report.Tcp.Single(T => T.Name == "tcp-ipv4-exchange");
            Assert.That((Four.Family, Four.Loopback, Four.Connections, Four.End, Four.TasksLeft), Is.EqualTo((AddressFamily.InterNetwork, true, 1, BeamListenerState.Completed, 0)));
            Assert.That(Four.Port, Is.GreaterThan(0));
            BeamSelfTest.TcpEvidence Wrong = Report.Tcp.Single(T => T.Name == "tcp-wrong-code-refused");
            Assert.That((Wrong.Connections, Wrong.End, Wrong.TasksLeft), Is.EqualTo((1, BeamListenerState.Cancelled, 0)));
            BeamSelfTest.TcpEvidence Stop = Report.Tcp.Single(T => T.Name == "tcp-stop-cleanup");
            Assert.That((Stop.Connections, Stop.End, Stop.TasksLeft), Is.EqualTo((1, BeamListenerState.Cancelled, 0)));
            if (Network.BeamNet.HasIPv6Loopback())
            {
                BeamSelfTest.TcpEvidence Six = Report.Tcp.Single(T => T.Name == "tcp-ipv6-exchange");
                Assert.That((Six.Family, Six.Loopback, Six.Connections, Six.End), Is.EqualTo((AddressFamily.InterNetworkV6, true, 1, BeamListenerState.Completed)));
            }
            // every listener's port is free again: nothing of the run is bound
            foreach (BeamSelfTest.TcpEvidence T in Report.Tcp)
            {
                Assert.That(Network.BeamNet.CanBind(new System.Net.IPEndPoint(T.Family == AddressFamily.InterNetworkV6 ? System.Net.IPAddress.IPv6Loopback : System.Net.IPAddress.Loopback, T.Port)), Is.True, T.Name);
            }
        }

        [Test]
        public void TheKnownAnswers_AreTheIndependentCalculations_ByteForByte()
        {
            foreach (PropertyInfo P in typeof(BeamSelfTestVectors).GetProperties(BindingFlags.Static | BindingFlags.NonPublic))
            {
                PropertyInfo? Tests = typeof(BeamVectors).GetProperty(P.Name, BindingFlags.Static | BindingFlags.NonPublic);
                Assert.That(Tests, Is.Not.Null, P.Name);
                Assert.That((byte[])P.GetValue(null)!, Is.EqualTo((byte[])Tests!.GetValue(null)!), P.Name);
            }
            Assert.That(typeof(BeamSelfTestVectors).GetProperties(BindingFlags.Static | BindingFlags.NonPublic), Has.Length.EqualTo(27));
            Assert.That(BeamSelfTestVectors.Code, Is.EqualTo(BeamVectors.Code));
            Assert.That(BeamSelfTestVectors.EnteredCode, Is.EqualTo(BeamVectors.EnteredCode));
            Assert.That(BeamSelfTestVectors.PackageLimit, Is.EqualTo(BeamVectors.PackageLimit));
        }

        [Test]
        public void AFailedCheck_FailsTheResult_AndNoOtherOutcomeButIPv6sUnavailablePasses()
        {
            foreach (string Name in new[] { "transcript-vector", "code-key-vector", "memory-tamper-refused", "tcp-ipv4-exchange", "tcp-wrong-code-refused", "output-free-of-secrets" })
            {
                BeamSelfTest.Report Report = BeamSelfTest.Run(new BeamSelfTest.Options { Break = Name });
                Assert.That(Report.Passed, Is.False, Name);
                Assert.That(Report.Lines, Does.Contain("beam-selftest " + Name + "=failed").And.Contain("beam-selftest result=failed"), Name);
            }
            string Here = "linux-x64 X64";
            BeamSelfTest.Check[] All = BeamSelfTest.Names.Select(N => new BeamSelfTest.Check(N, BeamSelfTest.Outcome.Ok)).ToArray();
            Assert.That(new BeamSelfTest.Report(Here, All, Array.Empty<BeamSelfTest.TcpEvidence>()).Passed, Is.True);
            BeamSelfTest.Check[] Six = All.Select(C => C.Name == "tcp-ipv6-exchange" ? C with { Result = BeamSelfTest.Outcome.Unavailable } : C).ToArray();
            Assert.That(new BeamSelfTest.Report(Here, Six, Array.Empty<BeamSelfTest.TcpEvidence>()).Passed, Is.True, "IPv6 loopback unavailable");
            BeamSelfTest.Check[] Four = All.Select(C => C.Name == "tcp-ipv4-exchange" ? C with { Result = BeamSelfTest.Outcome.Unavailable } : C).ToArray();
            Assert.That(new BeamSelfTest.Report(Here, Four, Array.Empty<BeamSelfTest.TcpEvidence>()).Passed, Is.False, "only IPv6 may be unavailable");
            Assert.That(new BeamSelfTest.Report(Here, All.Skip(1).ToArray(), Array.Empty<BeamSelfTest.TcpEvidence>()).Passed, Is.False, "a missing check");
            Assert.That(new BeamSelfTest.Report(Here, All.Reverse().ToArray(), Array.Empty<BeamSelfTest.TcpEvidence>()).Passed, Is.False, "another order");
            Assert.That(new BeamSelfTest.Report(Here, Array.Empty<BeamSelfTest.Check>(), Array.Empty<BeamSelfTest.TcpEvidence>()).Passed, Is.False, "no check");
        }

        [Test]
        public void AStepThatTakesTooLong_FailsItsCheck_AndTheRunStillEnds_AndCleansUpAfterIt()
        {
            DateTime Started = DateTime.UtcNow;
            BeamSelfTest.Report Report = BeamSelfTest.Run(new BeamSelfTest.Options { StepLimit = TimeSpan.FromMilliseconds(1) });
            Assert.That(Report.Passed, Is.False);
            Assert.That(Report.Checks.Select(C => C.Name), Is.EqualTo(BeamSelfTest.Names), "every check is reported, in its order");
            Assert.That(Report.Checks.Single(C => C.Name == "tcp-ipv4-exchange").Result, Is.EqualTo(BeamSelfTest.Outcome.Failed));
            // the listeners and sends the checks past their time left behind are ended by the run's own cleanup: every port free
            // again and no task left, whatever the checks did
            Assert.That(Report.Checks.Where(C => C.Name is "ports-released" or "no-task-left").Select(C => C.Result), Is.All.EqualTo(BeamSelfTest.Outcome.Ok));
            Assert.That(DateTime.UtcNow - Started, Is.LessThan(Guard));
        }

        // each check that compares or refuses can fail: given a wrong answer (a known answer's expected bytes changed, or the
        // refusal check's own fault left out), that check fails, by itself, and the result with it, while every other check passes
        [TestCase("hello-welcome-vector")]
        [TestCase("transcript-vector")]
        [TestCase("session-id-vector")]
        [TestCase("code-salt-vector")]
        [TestCase("code-key-vector")]
        [TestCase("key-agreement-vector")]
        [TestCase("hkdf-rfc5869")]
        [TestCase("key-schedule-vector")]
        [TestCase("sender-proof-vector")]
        [TestCase("receiver-proof-vector")]
        [TestCase("sender-record-vector")]
        [TestCase("receiver-record-vector")]
        [TestCase("receipt-vector")]
        [TestCase("record-tamper-refused")]
        [TestCase("memory-tamper-refused")]
        [TestCase("tcp-wrong-code-refused")]
        [TestCase("tcp-stop-cleanup")]
        public void ACheckGivenAWrongAnswer_FailsByItself(string Name)
        {
            BeamSelfTest.Report Report = BeamSelfTest.Run(new BeamSelfTest.Options { WrongAnswer = Name });
            Assert.That(Report.Checks.Single(C => C.Name == Name).Result, Is.EqualTo(BeamSelfTest.Outcome.Failed), Name);
            Assert.That(Report.Passed, Is.False);
            Assert.That(Report.Lines, Does.Contain("beam-selftest result=failed"));
            Assert.That(Report.Checks.Where(C => C.Name != Name && !(C.Name == "tcp-ipv6-exchange" && C.Result == BeamSelfTest.Outcome.Unavailable)).Select(C => C.Name + "=" + C.Result),
                Is.All.EndsWith("=Ok"), "every other check passes");
        }

        [Test]
        public async Task RunAgainAndAgain_OrTwoAtOnce_EachPasses_OnPortsOfItsOwn()
        {
            for (int i = 0; i < 3; i++)
            {
                Assert.That(BeamSelfTest.Run().Passed, Is.True, "run " + i);
            }
            BeamSelfTest.Report[] Both = await Task.WhenAll(Task.Run(() => BeamSelfTest.Run()), Task.Run(() => BeamSelfTest.Run())).WaitAsync(Guard);
            Assert.That(Both.All(R => R.Passed), Is.True, string.Join(" | ", Both.Select(R => string.Join(",", R.Checks.Where(C => C.Result == BeamSelfTest.Outcome.Failed).Select(C => C.Name)))));
            Assert.That(Both[0].Tcp.Select(T => T.Port).Intersect(Both[1].Tcp.Select(T => T.Port)), Is.Empty, "each run's own ports");
        }

        [Test]
        public void TheEntry_IsOnlyTheWholeCommandLine_TakesNothing_AndIsInNoHelp()
        {
            Assert.That(BeamSelfTestCommand.IsRequest(new[] { "--beam-selftest" }), Is.True);
            foreach (string[] Args in new[]
            {
                Array.Empty<string>(), new[] { "--beam-selftest", "127.0.0.1" }, new[] { "--beam-selftest", "--port", "8791" }, new[] { "--beam-selftest=1" },
                new[] { "--Beam-Selftest" }, new[] { "--beam-selftest", "ABCD-EFGH-JKMN" }, new[] { "--beam-selftest", "/tmp/package.json" }, new[] { "--transfer-selftest" },
                new[] { "beam-selftest" }, new[] { " --beam-selftest" }, new[] { "--beam-selftest", "--settings", "x" }
            })
            {
                Assert.That(BeamSelfTestCommand.IsRequest(Args), Is.False, string.Join(" ", Args));
            }
            Assert.That(BeamSelfTestCommand.IsRequest(null), Is.False);
            // no help line names either internal self-test
            Assert.That(ConsoleArguments.HelpLines, Has.None.Contains("selftest").And.None.Contains("beam"));
            // the entry's members: its argument, its check of the command line and its run with a writer: nothing to give it
            Assert.That(typeof(BeamSelfTestCommand).GetMembers(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly).Select(M => M.Name).Order(StringComparer.Ordinal),
                Is.EqualTo(new[] { "Argument", "IsRequest", "Run" }));
            Assert.That(typeof(BeamSelfTestCommand).GetMethod("Run")!.GetParameters().Select(P => P.ParameterType), Is.EqualTo(new[] { typeof(TextWriter) }));
        }

        [Test]
        public void TheEntry_PrintsOnlyItsFixedFacts_NoCodeOrKey_AndExitsZero()
        {
            using var Out = new StringWriter();
            int Code = BeamSelfTestCommand.Run(Out);
            string[] Lines = Out.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(L => L.TrimEnd('\r')).ToArray();
            Assert.That(Code, Is.EqualTo(0), Out.ToString());
            Assert.That(Lines, Has.Length.EqualTo(3 + 25 + 1));
            Assert.That(Lines[1], Is.EqualTo("beam-selftest os-architecture=" + System.Runtime.InteropServices.RuntimeInformation.OSArchitecture));
            Assert.That(Lines[2], Is.EqualTo("beam-selftest protocol=1"));
            Assert.That(Lines.Skip(3), Has.All.Match(Line.ToString()));
            // nothing shaped like a pairing code, a key or a package's bytes
            Assert.That(Lines, Has.None.Match("[A-Z2-9]{4}-?[A-Z2-9]{4}-?[A-Z2-9]{4}").And.None.Match("[0-9a-f]{16}"));
            Assert.That(Out.ToString().Length, Is.LessThan(2048), "bounded output");
        }

        private static readonly Type[] SelfTestTypes = { typeof(BeamSelfTest), typeof(BeamSelfTestLink) };

        [Test]
        public void TheSelfTest_RunsTheProductionCodeOfBeam_NoCryptographyOrSocketsOfItsOwnForTheProtocol()
        {
            HashSet<string> Members = TransferIl.Members(SelfTestTypes).Select(TransferIl.Name).ToHashSet(StringComparer.Ordinal);
            foreach (string Production in new[]
            {
                "CampertronLibrary.function.Transfer.Beam.BeamTranscript::Build", "CampertronLibrary.function.Transfer.Beam.BeamCrypto::CodeSalt",
                "CampertronLibrary.function.Transfer.Beam.BeamCrypto::CodeKey", "CampertronLibrary.function.Transfer.Beam.BeamKeyPair::DeriveZ",
                "CampertronLibrary.function.Transfer.Beam.BeamKeyPair::Create", "CampertronLibrary.function.Transfer.Beam.BeamSessionKeys::Derive",
                "CampertronLibrary.function.Transfer.Beam.BeamCrypto::SenderProof", "CampertronLibrary.function.Transfer.Beam.BeamCrypto::ReceiverProof",
                "CampertronLibrary.function.Transfer.Beam.BeamRecords::Seal", "CampertronLibrary.function.Transfer.Beam.BeamRecords::Open",
                "CampertronLibrary.function.Transfer.Beam.BeamSender::RunAsync", "CampertronLibrary.function.Transfer.Beam.BeamReceiver::RunAsync",
                "CampertronLibrary.function.Transfer.Beam.Network.BeamListener::Start", "CampertronLibrary.function.Transfer.Beam.Network.BeamSend::RunAsync",
                "CampertronLibrary.function.Transfer.Beam.Network.BeamListener::.ctor", "CampertronLibrary.function.Transfer.Beam.Network.BeamSend::.ctor",
                "CampertronLibrary.function.Transfer.Beam.BeamCode::Generate"
            })
            {
                Assert.That(Members, Does.Contain(Production), Production);
            }
            // the protocol's own primitives only through Beam's functions: HKDF directly for RFC 5869's case alone
            foreach (string Own in new[] { "AesGcm", "ECDiffieHellman", "Rfc2898DeriveBytes", "HMACSHA256", "IncrementalHash", "RandomNumberGenerator", "BeamDeterministic" })
            {
                Assert.That(Members.Where(M => M.Contains(Own, StringComparison.Ordinal)), Is.Empty, Own);
            }
            // no name, file, settings, environment, console, process or other host
            foreach (string Forbidden in new[] { "System.Net.Dns", "System.Net.Http", "System.IO.File", "System.IO.Directory", "System.IO.Path", "System.Environment",
                "System.Console", "System.Diagnostics.Process", "ConfigPath", "ConfigFiles", "TransferApply", "TransferImport", "Monitoring", "Thread::Sleep" })
            {
                Assert.That(Members.Where(M => M.Contains(Forbidden, StringComparison.Ordinal)), Is.Empty, Forbidden);
            }
            // a socket of its own only for a raw client in a handshake and the probe that a port is free again: never a listen of
            // its own for an exchange, and never an address but loopback
            Assert.That(Members.Where(M => M.StartsWith("System.Net.Sockets.Socket::", StringComparison.Ordinal)).Distinct().Order(StringComparer.Ordinal), Is.SubsetOf(new[]
            {
                "System.Net.Sockets.Socket::.ctor", "System.Net.Sockets.Socket::Bind", "System.Net.Sockets.Socket::ConnectAsync", "System.Net.Sockets.Socket::Dispose",
                "System.Net.Sockets.Socket::Listen", "System.Net.Sockets.Socket::ReceiveAsync", "System.Net.Sockets.Socket::SendAsync", "System.Net.Sockets.Socket::set_DualMode"
            }));
            Assert.That(Members.Where(M => M.Contains("IPAddress::get_Any") || M.Contains("IPAddress::get_IPv6Any") || M.Contains("IPAddress::Parse")), Is.Empty);
        }

        [Test]
        public void TheSelfTestsSources_NameOnlyLoopback_AndTheEntryCallsItWithoutAnyInput()
        {
            string Folder = Path.Join(RepositoryRoot(), "CampertronLibrary", "function", "Transfer", "Beam", "SelfTest");
            Assert.That(Directory.EnumerateFiles(Folder, "*.cs").Select(Path.GetFileName).Order(StringComparer.Ordinal), Is.EqualTo(new[] { "BeamSelfTest.cs", "BeamSelfTestLink.cs", "BeamSelfTestVectors.cs" }));
            string Source = File.ReadAllText(Path.Join(Folder, "BeamSelfTest.cs"));
            // listeners: explicit loopback only, a port the system chooses; the exchanges' addresses are IPAddress.Loopback and IPv6Loopback
            Assert.That(Regex.Matches(Source, @"new BeamListener\(").Count, Is.EqualTo(1));
            Assert.That(Source, Does.Contain("new BeamListener(BeamScope.ThisComputer, new[] { Loopback }, 0, "));
            Assert.That(Regex.Matches(Source, @"Listen\(R, IPAddress\.(Loopback|IPv6Loopback)\)").Count + Regex.Matches(Source, @"TcpExchange\(R, ""tcp-ipv[46]-exchange"", IPAddress\.(Loopback|IPv6Loopback)").Count, Is.EqualTo(4));
            Assert.That(Source, Does.Not.Contain("IPAddress.Any").And.Not.Contain("IPv6Any").And.Not.Contain("IPAddress.Parse").And.Not.Contain("NetworkInterface"));
            string Entry = File.ReadAllText(Path.Join(RepositoryRoot(), "CampertronLibrary", "function", "Transfer", "SelfTest", "BeamSelfTestCommand.cs"));
            Assert.That(Regex.Matches(Entry, @"BeamSelfTest\.Run\(").Count, Is.EqualTo(1));
            Assert.That(Entry, Does.Contain("BeamSelfTest.Run();").And.Not.Contain("Options"));
            HashSet<string> EntryMembers = TransferIl.Members(new[] { typeof(BeamSelfTestCommand) }).Select(TransferIl.Name).ToHashSet(StringComparer.Ordinal);
            Assert.That(EntryMembers.Where(M => M.Contains("System.Environment") || M.Contains("System.Console") || M.Contains("System.IO.File") || M.Contains("System.Net.")), Is.Empty);
        }
    }
}
