using System.Reflection;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Beam;
using static CampertronUnitTests.function.Beam.BeamTesting;

namespace CampertronUnitTests.function.Beam
{
    // What phase 21a's protocol core is not (v0.4.0's phase 21a; v0.4.0-beam.md §Implementation sequence): no socket, listener,
    // address or port; no application, console, file, settings folder or apply; no package, serializer or platform-endian
    // number; no fixed input in production. Read from the sources and the assembly. Since phase 21b the network's files are in
    // the core's folder Network (BeamNetworkBoundaryTests); the core's seven files at the folder's top stay as they were.
    public class BeamBoundaryTests
    {
        private static string AllSources() => string.Join("\n", ProductSources().Select(File.ReadAllText));

        [Test]
        public void TheCore_HasItsSevenFiles_NoPublicType_AndNoStaticStateThatChanges()
        {
            Assert.That(CoreSources().Select(Path.GetFileName).OrderBy(N => N, StringComparer.Ordinal), Is.EqualTo(new[]
            {
                "BeamCode.cs", "BeamConnection.cs", "BeamCrypto.cs", "BeamProtocol.cs", "BeamResult.cs", "BeamSession.cs", "BeamTranscript.cs"
            }));
            // the core's namespace and, since phase 21b, the network's
            Type[] Types = typeof(BeamProtocol).Assembly.GetTypes().Where(T => T.Namespace == "CampertronLibrary.function.Transfer.Beam" || T.Namespace == "CampertronLibrary.function.Transfer.Beam.Network"
                || T.Namespace == "CampertronLibrary.function.Transfer.Beam.SelfTest" || T.Namespace == "CampertronLibrary.function.Transfer.Beam.Flow").ToArray();
            Assert.That(Types, Is.Not.Empty);
            Assert.That(Types.Where(T => T.IsPublic || T.IsNestedPublic).Select(T => T.Name), Is.Empty);
            // every static field is read-only: no receiver, session or seam is kept in a static
            var Mutable = Types.Where(T => !T.Name.StartsWith('<'))
                .SelectMany(T => T.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                .Where(F => !F.IsInitOnly && !F.IsLiteral && !F.Name.StartsWith('<'))
                .Select(F => F.DeclaringType!.Name + "." + F.Name);
            Assert.That(Mutable, Is.Empty);
        }

        [TestCase("System.Net")]
        [TestCase("Socket")]
        [TestCase("TcpListener")]
        [TestCase("TcpClient")]
        [TestCase("UdpClient")]
        [TestCase("NetworkStream")]
        [TestCase("IPAddress")]
        [TestCase("IPEndPoint")]
        [TestCase("HttpClient")]
        [TestCase("Dns.")]
        [TestCase("File.")]
        [TestCase("Directory.")]
        [TestCase("FileStream")]
        [TestCase("Path.")]
        [TestCase("Console")]
        [TestCase("Environment.")]
        [TestCase("Process")]
        [TestCase("Avalonia")]
        [TestCase("AspNetCore")]
        [TestCase("ConfigFiles")]
        [TestCase("ConfigPath")]
        [TestCase("TransferApply")]
        [TestCase("TransferImport")]
        [TestCase("TransferExport")]
        [TestCase("TransferPackageReader")]
        [TestCase("Monitoring")]
        [TestCase("Json")]
        [TestCase("Serializ")]
        [TestCase("BitConverter")]
        [TestCase("CultureInfo")]
        [TestCase("Thread.Sleep")]
        [TestCase("Task.Delay")]
        [TestCase("DateTime")]
        [TestCase("new Random")]
        [TestCase("Random.Shared")]
        public void TheCoresSources_HoldNoWordOf_ANetworkAFileAnApplicationOrASerializer(string Word)
        {
            foreach (string Source in CoreSources())
            {
                Assert.That(File.ReadAllText(Source), Does.Not.Contain(Word), Path.GetFileName(Source));
            }
        }

        // Since v0.4.0's phase 22 (D150) the applications use Beam, but only through its flow (Beam/Flow: BeamApplication,
        // BeamReceiveFlow, BeamSendFlow, BeamFlowRules, BeamFlowWording, BeamReceivedPackage, BeamReceiveAddress and their views):
        // outside function/Transfer/Beam no source names the protocol core, the network layer or their results, by a whole
        // identifier, and no namespace of Beam but the flow's. The interactive console's files (phase 22a), since phase 22b the
        // desktop GUI's Export and Import card and since phase 23 (D154) the web UI's transfer page with its Beam, session state and
        // words use it; no other application file.
        private static readonly string[] CoreAndNetworkTypes =
        {
            "BeamSender", "BeamReceiver", "BeamReceived", "BeamCode", "BeamConnection", "BeamDeterministic", "BeamProtocol", "BeamCrypto", "BeamSession", "BeamTranscript",
            "BeamResult", "BeamWording", "BeamProblem", "BeamOutcome", "BeamOptions", "BeamPackageBuilder", "BeamPackageJudge", "BeamReceiptCode",
            "BeamListener", "BeamListenerOptions", "BeamListenerStatus", "BeamListenerState", "BeamSend", "BeamSendOptions", "BeamSendStatus", "BeamSendState",
            "BeamActivity", "BeamTcpConnection", "BeamNetwork", "BeamAddresses", "BeamBinding", "BeamScope", "BeamReceiverSettings", "BeamLocalAddress", "BeamHandoff"
        };

        [Test]
        public void TheApplications_UseBeamOnlyThroughItsFlow_TheInteractiveConsoleTheDesktopCardAndTheWebPageOnly()
        {
            string Root = RepositoryRoot();
            string Beam = Path.Join(Root, "CampertronLibrary", "function", "Transfer", "Beam") + Path.DirectorySeparatorChar;
            var Users = new List<string>();
            foreach (string Project in new[] { "CampertronLibrary", "CampertronConsole", "CampertronGUI", "CampertronWeb" })
            {
                foreach (string Source in Directory.EnumerateFiles(Path.Join(Root, Project), "*.cs*", SearchOption.AllDirectories))
                {
                    string Relative = Path.GetRelativePath(Root, Source).Replace('\\', '/');
                    if (Source.StartsWith(Beam, StringComparison.Ordinal) || Relative.Contains("/obj/") || Relative.Contains("/bin/"))
                    {
                        continue;
                    }
                    string Text = File.ReadAllText(Source);
                    // since Beam's native validation (TD-73) the release self-test's public entry, beside the transfer's, names the
                    // self-test only: its using directive and its one call, nothing else of Beam
                    if (Relative == "CampertronLibrary/function/Transfer/SelfTest/BeamSelfTestCommand.cs")
                    {
                        Assert.That(Text.Split("using CampertronLibrary.function.Transfer.Beam.SelfTest;").Length - 1, Is.EqualTo(1));
                        Assert.That(Text.Split("BeamSelfTest.Run()").Length - 1, Is.EqualTo(1));
                        Text = Text.Replace("using CampertronLibrary.function.Transfer.Beam.SelfTest;", "").Replace("BeamSelfTest.Run()", "").Replace("BeamSelfTest.Report", "");
                    }
                    foreach (string Word in CoreAndNetworkTypes)
                    {
                        Assert.That(Regex.IsMatch(Text, @"\b" + Word + @"\b"), Is.False, Relative + ": " + Word);
                    }
                    // no namespace of Beam but the flow's
                    Assert.That(Regex.IsMatch(Text, @"Transfer\.Beam(?!\.Flow\b)"), Is.False, Relative + ": a namespace of Beam other than its flow");
                    if (Text.Contains("Transfer.Beam.Flow", StringComparison.Ordinal))
                    {
                        Users.Add(Relative);
                    }
                }
            }
            string[] Desktop = { "CampertronGUI/ViewModels/TransferViewModel.cs", "CampertronGUI/ViewModels/TransferViewModel.Beam.cs", "CampertronGUI/DesktopTransferWording.cs" };
            Assert.That(Users.All(U => U.StartsWith("CampertronLibrary/function/Interactive/", StringComparison.Ordinal) || Desktop.Contains(U) || U.StartsWith("CampertronWeb/", StringComparison.Ordinal)), Is.True, string.Join(", ", Users));
            Assert.That(Users, Does.Contain("CampertronLibrary/function/Interactive/Transfer/InteractiveBeam.cs"));
            Assert.That(Users.Where(U => U.StartsWith("CampertronGUI/", StringComparison.Ordinal)), Is.EquivalentTo(Desktop));
            string[] Web = { "CampertronWeb/Pages/Transfer.cshtml", "CampertronWeb/Pages/Transfer.cshtml.cs", "CampertronWeb/WebBeam.cs", "CampertronWeb/WebTransfer.cs", "CampertronWeb/WebTransferWording.cs" };
            Assert.That(Users.Where(U => U.StartsWith("CampertronWeb/", StringComparison.Ordinal)), Is.EquivalentTo(Web));
            Assert.That(Users.Any(U => U.StartsWith("CampertronConsole/", StringComparison.Ordinal)), Is.False);
            // no project gained a package
            Assert.That(File.ReadAllText(Path.Join(Root, "CampertronLibrary", "CampertronLibrary.csproj")).Split("<PackageReference").Length - 1, Is.EqualTo(4));
        }

        // the flow's own files: no socket, no apply, no confirmation of its own, and the hand-off's one reader
        [Test]
        public void TheFlow_HasItsFiles_NamesNoSocket_AndHandsThePackageToTheSharedReaderOnly()
        {
            string Flow = Path.Join(RepositoryRoot(), "CampertronLibrary", "function", "Transfer", "Beam", "Flow");
            Assert.That(Directory.EnumerateFiles(Flow, "*.cs").Select(Path.GetFileName).OrderBy(N => N, StringComparer.Ordinal), Is.EqualTo(new[]
            {
                "BeamAdvertised.cs", "BeamApplication.cs", "BeamFlowWording.cs", "BeamHandoff.cs", "BeamReceiveFlow.cs", "BeamSendDestination.cs", "BeamSendFlow.cs"
            }), "since v0.6.1's Send correction (D189) Send's destination is the flow's own file");
            string All = string.Join("\n", Directory.EnumerateFiles(Flow, "*.cs").Select(File.ReadAllText));
            Assert.That(All, Does.Not.Contain("System.Net.Sockets").And.Not.Contain("Socket"));
            foreach (string Word in new[] { "TransferApply", "TransferImport.", "TransferPackageFile", "File.", "Directory.", "Path.", "Console", "Environment." })
            {
                Assert.That(All, Does.Not.Contain(Word), Word);
            }
            string Handoff = File.ReadAllText(Path.Join(Flow, "BeamHandoff.cs"));
            Assert.That(Handoff.Split("TransferPackageReader.Open(").Length - 1, Is.EqualTo(1));
            Assert.That(Handoff.Split("TransferPackageReader.Unlock(").Length - 1, Is.EqualTo(1));
            // the sender's package is the Export's shared construction, once
            string Send = File.ReadAllText(Path.Join(Flow, "BeamSendFlow.cs"));
            Assert.That(Send.Split("TransferExportFlow.Package(").Length - 1, Is.EqualTo(1));
            Assert.That(Send, Does.Not.Contain("TransferPackageWriter").And.Not.Contain("TransferExport.Build("));
            // the listener's limit is the transfer core's
            Assert.That(File.ReadAllText(Path.Join(Flow, "BeamReceiveFlow.cs")), Does.Contain("PackageLimit = (uint)TransferFormat.MaxPackageBytes"));
            Assert.That((int)BeamProtocol.MaxPackageBytes, Is.EqualTo(TransferFormat.MaxPackageBytes));
        }

        [Test]
        public async Task FixedInputs_AreTheTestsOnly_ProductionMakesNone_AndEverySessionItsOwnNonceAndKey()
        {
            string Root = RepositoryRoot();
            int Constructions = 0, FromParameters = 0;
            foreach (string Project in new[] { "CampertronLibrary", "CampertronConsole", "CampertronGUI", "CampertronWeb" })
            {
                foreach (string Source in Directory.EnumerateFiles(Path.Join(Root, Project), "*.cs", SearchOption.AllDirectories))
                {
                    string Text = File.ReadAllText(Source);
                    Constructions += Text.Split("new BeamDeterministic(").Length - 1;
                    FromParameters += Text.Split("BeamKeyPair.FromParameters(").Length - 1;
                }
            }
            Assert.That(Constructions, Is.EqualTo(0), "no product code makes fixed inputs");
            // a session's own choice between the fixed key and a new one; and since Beam's native validation (TD-73) the release
            // self-test's two known-answer key pairs, outside any session (BeamSelfTest.KeyAgreement)
            Assert.That(FromParameters, Is.EqualTo(3));
            string SelfTest = File.ReadAllText(ProductSources().Single(F => Path.GetFileName(F) == "BeamSelfTest.cs"));
            Assert.That(SelfTest.Split("BeamKeyPair.FromParameters(").Length - 1, Is.EqualTo(2));
            Assert.That(SelfTest, Does.Not.Contain("BeamDeterministic").And.Not.Contain("Deterministic ="));
            string Session = File.ReadAllText(ProductSources().Single(F => Path.GetFileName(F) == "BeamSession.cs"));
            Assert.That(Session, Does.Contain("Options.Deterministic != null ? (byte[])Options.Deterministic.Nonce.Clone() : RandomNumberGenerator.GetBytes(BeamProtocol.NonceBytes)"));
            Assert.That(Session, Does.Contain("Options.Deterministic != null ? BeamKeyPair.FromParameters(Options.Deterministic.Key) : BeamKeyPair.Create()"));
            Assert.That(new BeamOptions().Deterministic, Is.Null);
            Assert.That(new BeamOptions().Time, Is.SameAs(TimeProvider.System));
            // three sessions with default options: three different Hellos and Welcomes
            var Hellos = new HashSet<string>();
            var Welcomes = new HashSet<string>();
            for (int i = 0; i < 3; i++)
            {
                var P = new Pair();
                await P.Run();
                Hellos.Add(Convert.ToHexString(P.Link.ToReceiver.Written.Take(121).ToArray()));
                Welcomes.Add(Convert.ToHexString(P.Link.ToSender.Written.Take(108).ToArray()));
            }
            Assert.That(Hellos, Has.Count.EqualTo(3));
            Assert.That(Welcomes, Has.Count.EqualTo(3));
        }

        [Test]
        public void TheProtocol_HasNoMessageThatConfirmsOrApplies_AndTheCoreNoWordOfIt()
        {
            Assert.That(Enum.GetNames<BeamMessageType>(), Is.EqualTo(new[] { "Hello", "Welcome", "SenderProof", "ReceiverProof", "Package", "Receipt", "Refusal" }));
            Assert.That(Enum.GetValues<BeamRefusalCode>().Select(C => (byte)C), Is.EqualTo(new byte[] { 1, 2, 3 }));
            Assert.That(Enum.GetValues<BeamReceiptCode>().Select(C => (byte)C), Is.EqualTo(new byte[] { 1, 2, 3, 4 }));
            // "apply" appears only in the words that say a delivery applies nothing
            foreach (string Line in AllSources().Split('\n').Where(L => L.Contains("Apply", StringComparison.Ordinal) || L.Contains("Confirm", StringComparison.Ordinal)))
            {
                Assert.Fail("a word of applying or confirming in the core: " + Line.Trim());
            }
            Assert.That(BeamWording.SenderWords(BeamOutcome.Completed, BeamProblem.None), Does.Contain("applied only if the person at the receiver confirms them there"));
            Assert.That(BeamWording.ReceiverWords(BeamOutcome.Completed, BeamProblem.None), Does.Contain("Nothing is changed until you look at them and confirm"));
        }
    }
}
