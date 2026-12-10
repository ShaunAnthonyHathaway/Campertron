using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Beam;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronLibrary.function.Transfer.Beam.Network;
using CampertronLibrary.function.Transfer.Flow;
using CampertronUnitTests.function.Beam.Network;
using static CampertronUnitTests.function.Beam.BeamTesting;

namespace CampertronUnitTests.function.Beam.Flow
{
    // Send's destination (v0.6.1's Send correction, D189; record §GQ): where the receiving Campertron is, the one shared answer every
    // adapter asks for. This computer is a separate Campertron of the same computer receiving with "This computer only", reached at
    // 127.0.0.1, never this Campertron itself (its one activity) and not in Campertron's container (its loopback is its own);
    // Another computer is the address and port a receiver shows, judged by the network layer's own rules. A kind must be chosen;
    // nothing is looked for, resolved, probed or kept; this computer's own addresses are never read for it; the protocol is not
    // touched. The host combinations the characterization established run here over loopback (two applications stand for two
    // Campertron programs: the library has no static state); what no Campertron can do is tested as refused, never as passing.
    [NonParallelizable]
    public class BeamSendDestinationTests
    {
        private string Root = string.Empty;

        [SetUp]
        public void Folders()
        {
            Root = Path.Join(Path.GetTempPath(), "CampertronBeamDestination-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Root);
            File.WriteAllText(Path.Join(Root, "General.yaml"), "outputTo: Console\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n");
        }

        [TearDown]
        public void Remove()
        {
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, true);
            }
        }

        // a native application whose "Local network" list is a canary that fails the test if it is ever read for a send
        private static BeamApplication Native(Action? Read = null) => new BeamApplication(Addresses: () =>
        {
            Read?.Invoke();
            return new[] { new BeamReceiveAddress(IPAddress.Parse("192.0.2.77"), "canary0") };
        });

        private static BeamApplication InContainer() => new BeamApplication(InContainer: true,
            Subnets: () => new[] { new BeamAttachedSubnet(IPAddress.Parse("172.17.0.2"), 16) });

        private static string AddressInvalid => BeamWording.SenderWords(BeamOutcome.Refused, BeamProblem.AddressInvalid);
        private static string PortInvalid => BeamWording.SenderWords(BeamOutcome.Refused, BeamProblem.PortInvalid);

        private TransferExportSelection Selection() => new TransferExportChoices(TransferExport.Offer(Root)).Selection();

        private static string Code(BeamReceiveFlow Flow)
        {
            char[]? Shown = Flow.CopyCode();
            Assert.That(Shown, Is.Not.Null, "the code is live");
            return new string(Shown!);
        }

        // ---- the domain ----

        [Test]
        public void TheKinds_AreThisComputerThenAnotherComputer_InTheirSharedWords()
        {
            Assert.That(BeamSendDestinations.Kinds, Is.EqualTo(new[] { BeamDestinationKind.ThisComputer, BeamDestinationKind.AnotherComputer }));
            Assert.That(BeamSendDestinations.Kinds.Select(BeamFlowWording.DestinationName), Is.EqualTo(new[] { "This computer", "Another computer" }));
            Assert.That(BeamFlowWording.DestinationQuestion, Is.EqualTo("Where is the receiving Campertron?"));
            Assert.That(BeamFlowWording.AnotherComputerInstruction, Is.EqualTo("On the receiving Campertron, open Receive settings by Beam. Enter the address and port shown there."));
            Assert.That((BeamFlowWording.ShownAddressField, BeamFlowWording.ShownPortField), Is.EqualTo(("Address shown by the receiving Campertron", "Port shown by the receiving Campertron")));
            // the instructions make the separate receiving program explicit and claim no discovery
            Assert.That(BeamFlowWording.DestinationThisComputerHelp, Does.Contain("A separate Campertron program").And.Contain("This computer only").And.Contain("A Campertron can't send to itself."));
            Assert.That(BeamFlowWording.ThisComputerInstruction, Does.Contain("In the other Campertron on this computer").And.Contain("127.0.0.1"));
            Assert.That(BeamFlowWording.ShownAddressHelp, Does.Contain("never a name").And.Contain("doesn't search your network for receivers"));
            string All = string.Join("\n", typeof(BeamFlowWording).GetFields(BindingFlags.Static | BindingFlags.NonPublic).Where(F => F.IsLiteral).Select(F => (string)F.GetRawConstantValue()!));
            Assert.That(All, Does.Not.Contain("The receiver's address").And.Not.Contain("The receiver's port"), "the ambiguous send fields are gone");
            Assert.That(Regex.IsMatch(BeamFlowWording.ShownAddressHelp + BeamFlowWording.AnotherComputerInstruction + BeamFlowWording.DestinationAnotherComputerHelp,
                @"\b(finds?|discovers?|detects?|scans?|looks? for) (the |a )?(receivers?|computers?|Campertrons?)\b", RegexOptions.IgnoreCase), Is.False, "nothing claims a discovery");
        }

        [Test]
        public void ThisComputer_IsTheLoopbackOfASeparateProgram_WithThePortItShows()
        {
            using BeamApplication App = Native(() => Assert.Fail("this computer's own addresses were read for a send"));
            (BeamSendDestination? Made, BeamDestinationProblems Problems) = BeamSendDestination.Check(App, BeamDestinationKind.ThisComputer, null, "8791");
            Assert.That(Problems.Any, Is.False);
            Assert.That((Made!.Kind, Made.Address, Made.Port), Is.EqualTo((BeamDestinationKind.ThisComputer, "127.0.0.1", 8791)));
            Assert.That(Made.Review, Is.EqualTo("Destination: This computer. The receiving Campertron's address 127.0.0.1, port 8791."));
            // an address given with it is never used: This computer is always the loopback
            Assert.That(BeamSendDestination.Check(App, BeamDestinationKind.ThisComputer, "192.168.1.20", "9000").Destination!.Address, Is.EqualTo("127.0.0.1"));
            Assert.That(BeamSendDestinations.Offers(App, BeamDestinationKind.ThisComputer), Is.True);
            Assert.That(BeamSendDestinations.Unavailable(App, BeamDestinationKind.ThisComputer), Is.Null);
        }

        [Test]
        public void AnotherComputer_IsTheAddressAndPortTheReceiverShows_TrimmedAndOtherwiseAsTyped()
        {
            using BeamApplication App = Native(() => Assert.Fail("this computer's own addresses were read for a send"));
            foreach ((string Typed, string Expected) in new[] { (" 192.168.1.20 ", "192.168.1.20"), ("10.0.0.7", "10.0.0.7"), ("fd00::5", "fd00::5"), ("127.0.0.1", "127.0.0.1"), ("::1", "::1") })
            {
                (BeamSendDestination? Made, BeamDestinationProblems Problems) = BeamSendDestination.Check(App, BeamDestinationKind.AnotherComputer, Typed, "8791");
                Assert.That(Problems.Any, Is.False, Typed);
                Assert.That((Made!.Kind, Made.Address, Made.Port), Is.EqualTo((BeamDestinationKind.AnotherComputer, Expected, 8791)), Typed);
            }
            Assert.That(BeamSendDestination.Check(App, BeamDestinationKind.AnotherComputer, "192.168.1.20", "9000").Destination!.Review,
                Is.EqualTo("Destination: Another computer. The receiving Campertron's address 192.168.1.20, port 9000."));
        }

        [Test]
        public void AKind_MustBeChosen_AndNothingElseIsJudgedWithoutOne()
        {
            using BeamApplication App = Native();
            (BeamSendDestination? Made, BeamDestinationProblems Problems) = BeamSendDestination.Check(App, null, "192.168.1.20", "8791");
            Assert.That(Made, Is.Null);
            Assert.That((Problems.Kind, Problems.Address, Problems.Port), Is.EqualTo((BeamFlowWording.DestinationNotChosen, (string?)null, (string?)null)));
            Assert.That(BeamSendDestinations.Parse(null, "this", "another"), Is.Null);
            Assert.That(BeamSendDestinations.Parse("", "this", "another"), Is.Null);
            Assert.That(BeamSendDestinations.Parse("This", "this", "another"), Is.Null, "an adapter's value exactly, never another spelling");
            Assert.That(BeamSendDestinations.Parse("both", "this", "another"), Is.Null);
            Assert.That((BeamSendDestinations.Parse("this", "this", "another"), BeamSendDestinations.Parse("another", "this", "another")),
                Is.EqualTo(((BeamDestinationKind?)BeamDestinationKind.ThisComputer, (BeamDestinationKind?)BeamDestinationKind.AnotherComputer)));
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("camp.example")]
        [TestCase("localhost")]
        [TestCase("0.0.0.0")]
        [TestCase("::")]
        [TestCase("255.255.255.255")]
        [TestCase("224.0.0.1")]
        [TestCase("::ffff:192.168.1.20")]
        [TestCase("fe80::1%2")]
        [TestCase("127.1")]
        [TestCase("010.0.0.1")]
        [TestCase("192.168.1.20:8791")]
        [TestCase("256.1.1.1")]
        public void AnotherComputer_RefusesWhatTheNetworkLayerRefuses_InItsFixedWords(string Typed)
        {
            using BeamApplication App = Native();
            (BeamSendDestination? Made, BeamDestinationProblems Problems) = BeamSendDestination.Check(App, BeamDestinationKind.AnotherComputer, Typed, "8791");
            Assert.That(Made, Is.Null);
            Assert.That((Problems.Kind, Problems.Address, Problems.Port), Is.EqualTo(((string?)null, AddressInvalid, (string?)null)));
            if (Typed.Trim().Length > 0)
            {
                Assert.That(Problems.Address, Does.Not.Contain(Typed.Trim()), "the words never repeat what was typed");
            }
        }

        [TestCase("", true)]
        [TestCase("1023", true)]
        [TestCase("65536", false)]
        [TestCase("80", false)]
        [TestCase("8791x", true)]
        [TestCase("-8791", false)]
        [TestCase("+8791", false)]
        [TestCase("123456", true)]
        public void ThePort_IsTheSharedRule_From1024To65535(string Typed, bool ThisComputer)
        {
            BeamDestinationKind Kind = ThisComputer ? BeamDestinationKind.ThisComputer : BeamDestinationKind.AnotherComputer;
            using BeamApplication App = Native();
            (BeamSendDestination? Made, BeamDestinationProblems Problems) = BeamSendDestination.Check(App, Kind, "192.168.1.20", Typed);
            Assert.That(Made, Is.Null);
            Assert.That(Problems.Port, Is.EqualTo(PortInvalid));
            Assert.That(Problems.Kind, Is.Null);
        }

        [Test]
        public void ThePortRange_AndTheStartingPort_AreTheSharedOnes()
        {
            using BeamApplication App = Native();
            foreach (string Typed in new[] { "1024", "8791", "65535", " 9000 " })
            {
                Assert.That(BeamSendDestination.Check(App, BeamDestinationKind.ThisComputer, null, Typed).Destination, Is.Not.Null, Typed);
            }
            Assert.That(BeamSendDestinations.StartingPort, Is.EqualTo("8791"), "every adapter starts the port at 8791");
            Assert.That(BeamFlowWording.ShownPortHelp, Is.EqualTo("The Beam port it shows, from 1024 to 65535; 8791 unless it shows another. Never a web UI's port."));
            // both problems at once, so the first field with one takes the focus
            BeamDestinationProblems Both = BeamSendDestination.Check(App, BeamDestinationKind.AnotherComputer, "camp.example", "80").Problems;
            Assert.That((Both.Address, Both.Port), Is.EqualTo((AddressInvalid, PortInvalid)));
        }

        // ---- the hosts: what the characterization established (record §GQ) ----

        [Test]
        public void InCampertronsContainer_ThisComputerIsRefusedWithItsReason_AndAnotherComputerIsAsNatively()
        {
            using BeamApplication App = InContainer();
            Assert.That(BeamSendDestinations.Offers(App, BeamDestinationKind.ThisComputer), Is.False);
            Assert.That(BeamSendDestinations.Offers(App, BeamDestinationKind.AnotherComputer), Is.True);
            Assert.That(BeamSendDestinations.Unavailable(App, BeamDestinationKind.ThisComputer), Is.EqualTo(BeamFlowWording.DestinationThisComputerUnavailable));
            (BeamSendDestination? Made, BeamDestinationProblems Problems) = BeamSendDestination.Check(App, BeamDestinationKind.ThisComputer, null, "8791");
            Assert.That(Made, Is.Null, "the container's loopback is the container's own: no destination is made of it");
            Assert.That(Problems.Kind, Is.EqualTo(BeamFlowWording.DestinationThisComputerUnavailable));
            Assert.That(BeamFlowWording.DestinationThisComputerUnavailable, Does.Contain("not available in Campertron's container").And.Contain("choose Another computer"));
            Assert.That(BeamFlowWording.DestinationThisComputerUnavailable, Does.Not.Contain("172.").And.Not.Contain("Docker").And.Not.Contain("bridge"), "no Docker internals");
            // Another computer from a container: the address a receiver shows, never one of the container's networks suggested
            Assert.That(BeamSendDestination.Check(App, BeamDestinationKind.AnotherComputer, "192.168.1.20", "8791").Destination!.Address, Is.EqualTo("192.168.1.20"));
        }

        [Test]
        public void InCampertronsContainer_AThisComputerSend_IsRefusedBeforeAnySocket()
        {
            using BeamApplication Native_ = Native();
            BeamSendDestination ThisComputer = BeamSendDestination.Check(Native_, BeamDestinationKind.ThisComputer, null, BeamNet.FreePortOfBoth().ToString(System.Globalization.CultureInfo.InvariantCulture)).Destination!;
            using BeamApplication App = InContainer();
            (BeamSendFlow? Flow, string? Refusal) = BeamSendFlow.Start(App, Root, Selection(), ThisComputer, "ABCD-EFGH-JKMN");
            Assert.That(Flow, Is.Null);
            Assert.That(Refusal, Is.EqualTo(BeamFlowWording.DestinationThisComputerUnavailable));
            Assert.That(App.Busy, Is.False, "nothing was started");
        }

        [Test]
        public async Task ASeparateNativeProgram_ReceivingThisComputerOnly_GetsThisComputersSend_Over127001()
        {
            // two applications, as two Campertron programs of one computer: one receives with "This computer only", the other sends
            using BeamApplication Receiver = Native(() => Assert.Fail("a This computer only receiver reads no address list"));
            using BeamApplication Sender = Native(() => Assert.Fail("this computer's own addresses were read for a send"));
            int Port = BeamNet.FreePortOfBoth();
            (BeamReceiveFlow? R, string? Refused) = BeamReceiveFlow.Start(Receiver, false, null, Port);
            Assert.That(Refused, Is.Null);
            using (R)
            {
                Assert.That(R!.View().Addresses, Does.Contain("127.0.0.1"), "what the receiver shows holds the address This computer sends to");
                (BeamSendDestination? Destination, _) = BeamSendDestination.Check(Sender, BeamDestinationKind.ThisComputer, null, Port.ToString(System.Globalization.CultureInfo.InvariantCulture));
                (BeamSendFlow? S, string? NotSent) = BeamSendFlow.Start(Sender, Root, Selection(), Destination!, Code(R));
                Assert.That(NotSent, Is.Null);
                using (S)
                {
                    BeamSendOutcome Sent = await S!.Completion.WaitAsync(Guard);
                    Assert.That(Sent.Delivered, Is.True, Sent.ToString());
                    await R.Completion.WaitAsync(Guard);
                }
                Assert.That(R.View().State, Is.EqualTo(BeamReceiveState.Arrived));
                R.TakePackage()?.Discard();
            }
            Assert.That((Receiver.Busy, Sender.Busy), Is.EqualTo((false, false)));
        }

        [Test]
        public async Task OneCampertron_CantSendToItself_ItsOneActivityRefusesTheSendWhileItReceives()
        {
            using BeamApplication App = Native();
            int Port = BeamNet.FreePortOfBoth();
            (BeamReceiveFlow? R, _) = BeamReceiveFlow.Start(App, false, null, Port);
            using (R)
            {
                BeamSendDestination Self = BeamSendDestination.Check(App, BeamDestinationKind.ThisComputer, null, Port.ToString(System.Globalization.CultureInfo.InvariantCulture)).Destination!;
                (BeamSendFlow? S, string? NotSent) = BeamSendFlow.Start(App, Root, Selection(), Self, Code(R!));
                Assert.That(S, Is.Null);
                Assert.That(NotSent, Is.EqualTo("Settings are already being sent or received here. Wait for that to end, or stop it first."));
                Assert.That(R!.View().State, Is.EqualTo(BeamReceiveState.Listening), "the receiver was not touched: no sender connected");
                Assert.That(R.View().FailedAttempts, Is.Zero);
                R.Stop();
                await R.Completion.WaitAsync(Guard);
            }
            Assert.That(BeamFlowWording.DestinationThisComputerHelp, Does.Contain("A Campertron can't send to itself."), "the words say so before anything is tried");
        }

        [Test]
        public async Task ANativeSender_ReachesAReceiverByWhatItShows_AsAnotherComputer()
        {
            // the receiver shows an address and a port (a "This computer only" one shows 127.0.0.1 here; a container's receiver shows
            // its advertised endpoint, BeamContainerNamespaceTests): Another computer types what is shown, nothing else
            using BeamApplication Receiver = Native();
            using BeamApplication Sender = Native(() => Assert.Fail("this computer's own addresses were read for a send"));
            int Port = BeamNet.FreePortOfBoth();
            (BeamReceiveFlow? R, _) = BeamReceiveFlow.Start(Receiver, false, null, Port);
            using (R)
            {
                BeamReceiveView Shown = R!.View();
                (BeamSendDestination? Destination, _) = BeamSendDestination.Check(Sender, BeamDestinationKind.AnotherComputer, Shown.Addresses.First(), Shown.Port.ToString(System.Globalization.CultureInfo.InvariantCulture));
                (BeamSendFlow? S, _) = BeamSendFlow.Start(Sender, Root, Selection(), Destination!, Code(R));
                using (S)
                {
                    Assert.That((await S!.Completion.WaitAsync(Guard)).Delivered, Is.True);
                    await R.Completion.WaitAsync(Guard);
                }
                R.TakePackage()?.Discard();
            }
        }

        // ---- what it is not ----

        [Test]
        public void TheDestination_LooksForNothing_ResolvesNothing_ReadsNoInterface_AndKeepsNothing()
        {
            string Source = File.ReadAllText(Path.Join(BeamTesting.RepositoryRoot(), "CampertronLibrary", "function", "Transfer", "Beam", "Flow", "BeamSendDestination.cs"));
            string Code_ = string.Join("\n", Source.Split('\n').Where(L => !L.TrimStart().StartsWith("//", StringComparison.Ordinal)));
            foreach (string Word in new[] { "Dns", "GetHostEntry", "GetHostAddresses", "NetworkInterface", "LocalNetworkAddresses", "LocalNetwork(", "Socket", "Ping", "Broadcast",
                "Multicast", "File.", "Directory.", "Environment.", "Yaml", "ConfigFiles", "Settings", "History", "Save", "BeamTranscript", "BeamProtocol", "BeamCrypto" })
            {
                Assert.That(Code_, Does.Not.Contain(Word), Word);
            }
            // no static state but read-only fields; the kinds can't be changed by anyone
            FieldInfo[] Statics = new[] { typeof(BeamSendDestinations), typeof(BeamSendDestination) }
                .SelectMany(T => T.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)).ToArray();
            Assert.That(Statics.Where(F => !F.IsInitOnly && !F.IsLiteral).Select(F => F.Name), Is.Empty);
            Assert.That(BeamSendDestinations.Kinds, Is.Not.InstanceOf<BeamDestinationKind[]>(), "the kinds are a read-only list, not an array a caller could change");
            // a destination has no setter and no constructor a caller can reach: only Check makes one
            Assert.That(typeof(BeamSendDestination).GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).All(C => C.IsPrivate), Is.True);
            Assert.That(typeof(BeamSendDestination).GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Where(P => P.SetMethod != null), Is.Empty);
            // nothing of it reaches the protocol: no transcript or message names an address or a port (D188 (15))
            string Core = File.ReadAllText(Path.Join(BeamTesting.RepositoryRoot(), "CampertronLibrary", "function", "Transfer", "Beam", "BeamTranscript.cs"));
            Assert.That(Core, Does.Not.Contain("IPAddress").And.Not.Contain("Destination"));
        }

        [Test]
        public void TheAdapters_SendOnlyThroughADestination_AndNoneListsThisComputersAddressesForASend()
        {
            string Root_ = BeamTesting.RepositoryRoot();
            string Console_ = File.ReadAllText(Path.Join(Root_, "CampertronLibrary", "function", "Interactive", "Transfer", "InteractiveBeam.cs"));
            string Web = File.ReadAllText(Path.Join(Root_, "CampertronWeb", "WebBeam.cs"));
            string Desktop = File.ReadAllText(Path.Join(Root_, "CampertronGUI", "ViewModels", "TransferViewModel.Beam.cs"));
            foreach ((string Name, string Text) in new[] { ("console", Console_), ("web", Web), ("desktop", Desktop) })
            {
                MatchCollection Starts = Regex.Matches(Text, @"BeamSendFlow\.Start\(([^;]*)\);");
                Assert.That(Starts, Has.Count.EqualTo(1), Name + ": one send start");
                Assert.That(Starts[0].Groups[1].Value, Does.Contain("Destination").Or.Contain("Target"), Name + ": the send starts from a destination the shared rules made");
                Assert.That(Text, Does.Contain("BeamSendDestination"), Name);
            }
            // the console's send asks the shared question by the shared selector, and its destination never comes from a list of addresses
            string Ask = Console_.Substring(Console_.IndexOf("private static (bool InputEnded, BeamSendDestination? Destination) AskDestination", StringComparison.Ordinal));
            Ask = Ask.Substring(0, Ask.IndexOf("// a port: Enter keeps", StringComparison.Ordinal));
            Assert.That(Ask, Does.Contain("Prompts.Choose(BF.DestinationQuestion").And.Not.Contain("LocalNetworkAddresses").And.Not.Contain("AddressChoice"));
        }
    }
}
