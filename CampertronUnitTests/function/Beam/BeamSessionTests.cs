using System.Security.Cryptography;
using CampertronLibrary.function.Transfer.Beam;
using static CampertronUnitTests.function.Beam.BeamTesting;

namespace CampertronUnitTests.function.Beam
{
    // A sender and a receiver over an in-memory connection (v0.4.0's phase 21a; v0.4.0-beam.md §Protocol messages, §One transfer,
    // one use, §Receiver lifecycle, §Sender lifecycle, §Error model): the exact bytes of a whole exchange, every refusal and
    // failure as one bounded category, the checked states, the time limits by a clock the tests move, cancellation and disposal
    // at every wait. Synthetic packages only; nothing is applied, read from a settings folder or sent to a network.
    public class BeamSessionTests
    {
        // where each message starts in its direction's stream (a frame is 5 bytes and its body)
        internal const int HelloAt = 0, SenderProofAt = 121, PackageAt = 158;
        internal const int WelcomeAt = 0, ReceiverProofAt = 108, ReceiptAt = 145;

        private static void AssertQuiet(Pair P)
        {
            Assert.That(P.Time.ActiveTimers, Is.EqualTo(0), "no time limit left running");
            Assert.That(P.Link.ToReceiver.ReaderWaiting || P.Link.ToSender.ReaderWaiting || P.Link.ToReceiver.WriterWaiting || P.Link.ToSender.WriterWaiting, Is.False, "nothing left waiting");
            Assert.That(P.Link.Sender.Closes, Is.GreaterThanOrEqualTo(1));
            Assert.That(P.Link.Receiver.Closes, Is.GreaterThanOrEqualTo(1));
            Assert.That(BeamStates.IsEnd(P.Sender!.State) && BeamStates.IsEnd(P.Receiver!.State), Is.True);
        }

        [Test]
        public async Task AWholeExchange_IsTheVectorsBytesInBothDirections_OnePackage_OneReceipt()
        {
            var P = new Pair();
            P.SenderOptions = SenderVector(P.Time);
            P.ReceiverOptions = ReceiverVector(P.Time);
            P.SenderCode = BeamVectors.EnteredCode;
            (BeamResult Sent, BeamReceived Got) = await P.Run();
            Assert.That(Sent.Outcome, Is.EqualTo(BeamOutcome.Completed));
            Assert.That(Sent.Problem, Is.EqualTo(BeamProblem.None));
            Assert.That(Got.Outcome, Is.EqualTo(BeamOutcome.Completed));
            Assert.That(P.Link.ToReceiver.Written, Is.EqualTo(BeamVectors.ToReceiver), "the Hello, the sender's proof and the package's record");
            Assert.That(P.Link.ToSender.Written, Is.EqualTo(BeamVectors.ToSender), "the Welcome, the receiver's proof and the receipt's record");
            Assert.That(Got.Package, Is.EqualTo(BeamVectors.Package));
            Assert.That(Got.FailedProof, Is.False);
            Assert.That(P.Builds, Is.EqualTo(1));
            Assert.That(P.Judgments, Is.EqualTo(1));
            Assert.That(P.SenderKeyText, Is.EqualTo(Convert.ToHexStringLower(BeamVectors.PackageKey)), "the package key as 64 lower-case hexadecimal digits");
            Assert.That(P.ReceiverKeyText, Is.EqualTo(P.SenderKeyText));
            Assert.That(P.Sender!.State, Is.EqualTo(BeamSenderState.Completed));
            Assert.That(P.Receiver!.State, Is.EqualTo(BeamReceiverState.Completed));
            AssertQuiet(P);
            Got.Dispose();
            Assert.That(Got.Package, Is.Null, "the delivered package is cleared with its result");
        }

        [TestCase(1)]
        [TestCase(1000)]
        [TestCase(65_536)]
        [TestCase(1_048_576)]
        public async Task APackageOfAnyAllowedLength_Arrives_ByteForByte_WithNewKeysAndNoncesEveryTime(int Length)
        {
            var P = new Pair { PackageBytes = Package(Length) };
            P.Link.ToReceiver.Capacity = 65_536;
            (BeamResult Sent, BeamReceived Got) = await P.Run();
            Assert.That(Sent.Completed, Is.True);
            Assert.That(Got.Package, Is.EqualTo(Package(Length)));
            Assert.That(P.Link.ToReceiver.Written.Take(121), Is.Not.EqualTo(BeamVectors.ToReceiver.Take(121)), "a session without fixed inputs makes its own nonce and key");
            // the package is nowhere readable on the connection
            if (Length >= 1000)
            {
                Assert.That(Contains(P.Link.ToReceiver.Written, Package(Length).AsSpan(0, 64).ToArray()), Is.False);
            }
            AssertQuiet(P);
        }

        [Test]
        public async Task TwoSessions_ShareNoNonceKeyOrProof()
        {
            var One = new Pair();
            var Two = new Pair();
            await One.Run();
            await Two.Run();
            byte[] A = One.Link.ToReceiver.Written.ToArray(), B = Two.Link.ToReceiver.Written.ToArray();
            Assert.That(A.AsSpan(24, 32).ToArray(), Is.Not.EqualTo(B.AsSpan(24, 32).ToArray()), "the sender's nonce");
            Assert.That(A.AsSpan(56, 65).ToArray(), Is.Not.EqualTo(B.AsSpan(56, 65).ToArray()), "the sender's key");
            Assert.That(A.AsSpan(SenderProofAt + 5, 32).ToArray(), Is.Not.EqualTo(B.AsSpan(SenderProofAt + 5, 32).ToArray()), "the sender's proof");
            Assert.That(One.SenderKeyText, Is.Not.EqualTo(Two.SenderKeyText), "the package key");
        }

        [TestCase("TESTCDE23457")]
        [TestCase("ZZZZZZZZZZZZ")]
        [TestCase("23456789ABCD")]
        public async Task AWrongCode_IsOneAnswerOnBothSides_OneFailedProof_NothingBuiltOrDelivered(string Wrong)
        {
            var P = new Pair { SenderCode = Wrong };
            (BeamResult Sent, BeamReceived Got) = await P.Run();
            Assert.That(Sent.Outcome, Is.EqualTo(BeamOutcome.Refused));
            Assert.That(Sent.Problem, Is.EqualTo(BeamProblem.CodeNotAccepted));
            Assert.That(Sent.Message, Is.EqualTo("The pairing code was not accepted. Check the code the receiver shows, then send again."));
            Assert.That(Got.Outcome, Is.EqualTo(BeamOutcome.Refused));
            Assert.That(Got.Problem, Is.EqualTo(BeamProblem.CodeNotAccepted));
            Assert.That(Got.FailedProof, Is.True, "the one thing that counts against a receiver's attempts");
            Assert.That(Got.Package, Is.Null);
            Assert.That(P.Builds + P.Judgments, Is.EqualTo(0));
            // the receiver said only its Welcome and the one refusal byte
            Assert.That(P.Link.ToSender.Written, Has.Count.EqualTo(108 + 6));
            Assert.That(P.Link.ToSender.Written.Skip(108), Is.EqualTo(new byte[] { 7, 0, 0, 0, 1, 3 }));
            Assert.That(P.Link.ToReceiver.Written, Has.Count.EqualTo(PackageAt), "the Hello and a proof, nothing more");
            AssertQuiet(P);
        }

        [TestCase("")]
        [TestCase("TESTCDE2345")]
        [TestCase("TESTCDE2345O")]
        public async Task ATextThatIsNoCode_IsRefusedAtTheSender_BeforeAnythingIsSent(string Entered)
        {
            var P = new Pair { SenderCode = Entered };
            (BeamResult Sent, BeamReceived Got) = await P.Run();
            Assert.That(Sent.Outcome, Is.EqualTo(BeamOutcome.Refused));
            Assert.That(Sent.Problem, Is.EqualTo(BeamProblem.CodeInvalid));
            Assert.That(P.Link.ToReceiver.Written, Is.Empty);
            Assert.That(Got.FailedProof, Is.False, "it used no attempt");
            Assert.That(Got.Outcome, Is.EqualTo(BeamOutcome.Failed));
        }

        [Test]
        public async Task ASenderOfOtherVersions_IsRefusedWithOneByte_AndNothingElseIsSaid()
        {
            var P = new Pair();
            P.SenderOptions = new BeamOptions { Time = P.Time, Versions = new ushort[] { 2, 3 } };
            (BeamResult Sent, BeamReceived Got) = await P.Run();
            Assert.That(Sent.Outcome, Is.EqualTo(BeamOutcome.Refused));
            Assert.That(Sent.Problem, Is.EqualTo(BeamProblem.NoCommonVersion));
            Assert.That(Got.Outcome, Is.EqualTo(BeamOutcome.Refused));
            Assert.That(Got.Problem, Is.EqualTo(BeamProblem.NoCommonVersion));
            Assert.That(Got.FailedProof, Is.False);
            Assert.That(P.Link.ToSender.Written, Is.EqualTo(new byte[] { 7, 0, 0, 0, 1, 1 }));
            // a sender that also offers 1 is served with 1
            var Mixed = new Pair();
            Mixed.SenderOptions = new BeamOptions { Time = Mixed.Time, Versions = new ushort[] { 1, 2, 7 } };
            (Sent, Got) = await Mixed.Run();
            Assert.That(Sent.Completed && Got.Completed, Is.True);
            Assert.That(Mixed.Link.ToSender.Written.Skip(5).Take(2), Is.EqualTo(new byte[] { 0, 1 }), "the version selected is 1");
        }

        [Test]
        public async Task TheReceiversPackageLimit_IsAuthoritative_ALongerPackageIsNeverSent()
        {
            var P = new Pair { PackageBytes = Package(101) };
            P.ReceiverOptions = new BeamOptions { Time = P.Time, PackageLimit = 100 };
            (BeamResult Sent, BeamReceived Got) = await P.Run();
            Assert.That(Sent.Outcome, Is.EqualTo(BeamOutcome.Failed));
            Assert.That(Sent.Problem, Is.EqualTo(BeamProblem.PackageTooLarge));
            Assert.That(P.Link.ToReceiver.Written, Has.Count.EqualTo(PackageAt), "no package frame");
            Assert.That(Got.Completed, Is.False);
            Assert.That(P.Judgments, Is.EqualTo(0));
            var Exact = new Pair { PackageBytes = Package(100) };
            Exact.ReceiverOptions = new BeamOptions { Time = Exact.Time, PackageLimit = 100 };
            (Sent, Got) = await Exact.Run();
            Assert.That(Sent.Completed && Got.Completed, Is.True);
            // an empty package and no package
            var Empty = new Pair { PackageBytes = Array.Empty<byte>() };
            Assert.That((await Empty.Run()).Sender.Problem, Is.EqualTo(BeamProblem.PackageTooLarge));
            var None = new Pair { PackageBytes = null };
            Assert.That((await None.Run()).Sender.Problem, Is.EqualTo(BeamProblem.PackageNotBuilt));
            Assert.Throws<ArgumentException>(() => new BeamReceiver(new BeamLink().Receiver, BeamVectors.Code, (B, T) => BeamReceiptCode.Received, new BeamOptions { PackageLimit = 0 }));
            Assert.Throws<ArgumentException>(() => new BeamReceiver(new BeamLink().Receiver, BeamVectors.Code, (B, T) => BeamReceiptCode.Received, new BeamOptions { PackageLimit = 1_048_577 }));
            Assert.Throws<ArgumentException>(() => new BeamReceiver(new BeamLink().Receiver, "NOTACODE", (B, T) => BeamReceiptCode.Received));
        }

        [TestCase(2, "PackageRefused")]
        [TestCase(3, "PackageNewer")]
        [TestCase(4, "ReceiverStopped")]
        [TestCase(99, "PackageRefused")]
        public async Task TheReceipt_SaysOnlyItsOneResult_AndARefusedPackageIsNotKept(int ReceiptCode, string ProblemName)
        {
            BeamProblem Problem = Enum.Parse<BeamProblem>(ProblemName);
            var P = new Pair { Receipt = (BeamReceiptCode)ReceiptCode };
            (BeamResult Sent, BeamReceived Got) = await P.Run();
            Assert.That(Sent.Outcome, Is.EqualTo(BeamOutcome.Refused));
            Assert.That(Sent.Problem, Is.EqualTo(Problem));
            Assert.That(Got.Outcome, Is.EqualTo(BeamOutcome.Refused));
            Assert.That(Got.Problem, Is.EqualTo(Problem));
            Assert.That(Got.Package, Is.Null);
            Assert.That(P.Sender!.State, Is.EqualTo(BeamSenderState.Refused));
            // the receipt is 1 byte and a hash under the record's tag: 49 bytes, whatever the result
            Assert.That(P.Link.ToSender.Written, Has.Count.EqualTo(ReceiptAt + 5 + 49));
        }

        private static IEnumerable<TestCaseData> Tampered()
        {
            yield return new TestCaseData(true, HelloAt + 30, "CodeNotAccepted", false).SetName("TamperedHello_TheSendersNonce");
            yield return new TestCaseData(true, HelloAt + 22, "NoCommonVersion", false).SetName("TamperedHello_TheOfferedVersion");
            yield return new TestCaseData(false, WelcomeAt + 20, "CodeNotAccepted", false).SetName("TamperedWelcome_TheReceiversNonce");
            yield return new TestCaseData(false, WelcomeAt + 107, "TransferFailed", false).SetName("TamperedWelcome_ThePackageLimitAboveItsRange");
            yield return new TestCaseData(true, SenderProofAt + 9, "CodeNotAccepted", false).SetName("TamperedSenderProof");
            yield return new TestCaseData(false, ReceiverProofAt + 9, "ReceiverNotVerified", false).SetName("TamperedReceiverProof");
            yield return new TestCaseData(true, PackageAt + 9, "TransferFailed", false).SetName("TamperedPackage_ItsCiphertext");
            yield return new TestCaseData(true, PackageAt + 5 + 74 + 15, "TransferFailed", false).SetName("TamperedPackage_ItsTag");
            yield return new TestCaseData(false, ReceiptAt + 9, "TransferFailed", true).SetName("TamperedReceipt");
        }

        [TestCaseSource(nameof(Tampered))]
        public async Task AMessageChangedOnTheWay_NeverCompletesTheSender_AndReleasesNoPackageUnlessItWasAuthenticated(bool ToReceiver, int At, string SenderProblemName, bool ReceiverCompletes)
        {
            BeamProblem SenderProblem = Enum.Parse<BeamProblem>(SenderProblemName);
            var P = new Pair();
            (ToReceiver ? P.Link.ToReceiver : P.Link.ToSender).Change = (Offset, Value) => new[] { Offset == At ? (byte)(Value ^ 0x01) : Value };
            (BeamResult Sent, BeamReceived Got) = await P.Run();
            Assert.That(Sent.Completed, Is.False);
            Assert.That(Sent.Problem, Is.EqualTo(SenderProblem));
            Assert.That(Got.Completed, Is.EqualTo(ReceiverCompletes), "a receiver completes only with a package whose tag it checked");
            Assert.That(P.Judgments, Is.EqualTo(ReceiverCompletes ? 1 : 0), "no unauthenticated package reaches the caller");
            if (SenderProblem == BeamProblem.ReceiverNotVerified)
            {
                Assert.That(P.Builds, Is.EqualTo(0), "no package is made for a receiver that did not prove itself");
                Assert.That(P.Link.ToReceiver.Written, Has.Count.EqualTo(PackageAt));
            }
            AssertQuiet(P);
        }

        [Test]
        public async Task AReceiver_TakesNoPackageBeforeTheProofs_NoSecondOne_AndChecksADeclaredLengthBeforeItReads()
        {
            // a package in place of the sender's proof
            var Link = new BeamLink();
            int Judgments = 0;
            var Receiver = new BeamReceiver(Link.Receiver, BeamVectors.Code, (B, T) => { Judgments++; return BeamReceiptCode.Received; });
            Task<BeamReceived> Run = Receiver.RunAsync();
            using (var Raw = new RawPeer())
            {
                await RawPeer.Write(Link.Sender, BeamMessageType.Hello, new BeamHello(new ushort[] { 1 }, Raw.Nonce, Raw.KeyPair.PublicKey).Write());
                await RawPeer.Read(Link.Sender);
                await RawPeer.Write(Link.Sender, BeamMessageType.Package, new byte[40]);
                BeamReceived Got = await Run.WaitAsync(Guard);
                Assert.That(Got.Outcome, Is.EqualTo(BeamOutcome.Failed));
                Assert.That(Got.FailedProof, Is.False, "a broken handshake is not a failed proof");
                Assert.That(Judgments, Is.EqualTo(0));
            }

            // a declared length above the limit: refused from the header, the body never awaited
            Link = new BeamLink();
            Receiver = new BeamReceiver(Link.Receiver, BeamVectors.Code, (B, T) => { Judgments++; return BeamReceiptCode.Received; }, new BeamOptions { PackageLimit = 1000 });
            Run = Receiver.RunAsync();
            using (var Raw = new RawPeer())
            {
                await Raw.HandshakeAsSender(Link.Sender);
                byte[] Header = { (byte)BeamMessageType.Package, 0, 0, 0x03, 0xF9 };   // 1,017: the limit, the tag and one byte
                await Link.Sender.WriteAsync(Header, default);
                BeamReceived Got = await Run.WaitAsync(Guard);
                Assert.That(Got.Outcome, Is.EqualTo(BeamOutcome.Failed));
                Assert.That(Got.Problem, Is.EqualTo(BeamProblem.TransferFailed));
                Assert.That(Judgments, Is.EqualTo(0));
            }

            // two packages: the first is taken, the second never read
            Link = new BeamLink();
            Receiver = new BeamReceiver(Link.Receiver, BeamVectors.Code, (B, T) => { Judgments++; return BeamReceiptCode.Received; });
            Run = Receiver.RunAsync();
            using (var Raw = new RawPeer())
            {
                await Raw.HandshakeAsSender(Link.Sender);
                var Records = new BeamRecords(Raw.Keys!.SenderRecordKey, Raw.Sid!);
                await RawPeer.Write(Link.Sender, BeamMessageType.Package, Records.Seal(BeamMessageType.Package, Package(10)));
                await RawPeer.Write(Link.Sender, BeamMessageType.Package, Records.Seal(BeamMessageType.Package, Package(20)));
                BeamReceived Got = await Run.WaitAsync(Guard);
                Assert.That(Got.Completed, Is.True);
                Assert.That(Got.Package, Is.EqualTo(Package(10)));
                Assert.That(Judgments, Is.EqualTo(1), "one package for a session");
                Assert.That(Receiver.State, Is.EqualTo(BeamReceiverState.Completed));
                Assert.ThrowsAsync<InvalidOperationException>(() => Receiver.RunAsync(), "a session runs once: nothing after its end");
            }

            // a record under the second counter, or under the receiver's own key, is no package
            foreach (bool WrongKey in new[] { false, true })
            {
                Link = new BeamLink();
                Receiver = new BeamReceiver(Link.Receiver, BeamVectors.Code, (B, T) => { Judgments++; return BeamReceiptCode.Received; });
                Run = Receiver.RunAsync();
                using var Raw = new RawPeer();
                await Raw.HandshakeAsSender(Link.Sender);
                byte[] Record = WrongKey
                    ? BeamCrypto.Seal(Raw.Keys!.ReceiverRecordKey, 0, BeamMessageType.Package, Raw.Sid!, Package(10))
                    : BeamCrypto.Seal(Raw.Keys!.SenderRecordKey, 1, BeamMessageType.Package, Raw.Sid!, Package(10));
                await RawPeer.Write(Link.Sender, BeamMessageType.Package, Record);
                Assert.That((await Run.WaitAsync(Guard)).Outcome, Is.EqualTo(BeamOutcome.Failed));
            }
            Assert.That(Judgments, Is.EqualTo(1));
        }

        [Test]
        public async Task ASender_AcceptsOnlyAReceiptOfItsOwnPackage_AndNoMessageOutOfItsTurnOrRole()
        {
            // a receipt with another package's hash, with an unknown result, and one that was never sealed for this session
            foreach (string Case in new[] { "another hash", "an unknown result", "another counter", "right" })
            {
                var Link = new BeamLink();
                var Sender = new BeamSender(Link.Sender, BeamVectors.Code, (T, L) => Package(50));
                Task<BeamResult> Run = Sender.RunAsync();
                using var Raw = new RawPeer();
                await Raw.HandshakeAsReceiver(Link.Receiver);
                (BeamMessageType Type, byte[] Body) = await RawPeer.Read(Link.Receiver);
                Assert.That(Type, Is.EqualTo(BeamMessageType.Package));
                byte[] Receipt = new byte[33];
                Receipt[0] = Case == "an unknown result" ? (byte)0 : (byte)1;
                SHA256.HashData(Case == "another hash" ? Package(51) : Package(50), Receipt.AsSpan(1));
                byte[] Record = BeamCrypto.Seal(Raw.Keys!.ReceiverRecordKey, Case == "another counter" ? 1ul : 0ul, BeamMessageType.Receipt, Raw.Sid!, Receipt);
                await RawPeer.Write(Link.Receiver, BeamMessageType.Receipt, Record);
                BeamResult Sent = await Run.WaitAsync(Guard);
                Assert.That(Sent.Completed, Is.EqualTo(Case == "right"), Case);
                if (Case != "right")
                {
                    Assert.That(Sent.Problem, Is.EqualTo(BeamProblem.TransferFailed), Case);
                }
            }

            // messages of the wrong role or turn in place of the Welcome
            foreach ((BeamMessageType Type, int Length) in new[] { (BeamMessageType.Hello, 116), (BeamMessageType.SenderProof, 32), (BeamMessageType.ReceiverProof, 32), (BeamMessageType.Package, 40), (BeamMessageType.Receipt, 49), ((BeamMessageType)0, 1), ((BeamMessageType)8, 1), (BeamMessageType.Welcome, 102), (BeamMessageType.Welcome, 104), (BeamMessageType.Refusal, 2) })
            {
                var Link = new BeamLink();
                var Sender = new BeamSender(Link.Sender, BeamVectors.Code, (T, L) => Package(50));
                Task<BeamResult> Run = Sender.RunAsync();
                await RawPeer.Read(Link.Receiver);
                await RawPeer.Write(Link.Receiver, Type, new byte[Length]);
                BeamResult Sent = await Run.WaitAsync(Guard);
                Assert.That(Sent.Outcome, Is.EqualTo(BeamOutcome.Failed), Type + " " + Length);
                Assert.That(Sent.Problem, Is.EqualTo(BeamProblem.TransferFailed));
            }

            // a receipt, or a refusal that belongs to the first answer, in place of the receiver's proof
            foreach ((BeamMessageType Type, byte[] Body, BeamOutcome Outcome) in new[] { (BeamMessageType.Receipt, new byte[49], BeamOutcome.Failed), (BeamMessageType.Refusal, new byte[] { 1 }, BeamOutcome.Failed), (BeamMessageType.Refusal, new byte[] { 2 }, BeamOutcome.Failed), (BeamMessageType.Refusal, new byte[] { 3 }, BeamOutcome.Refused) })
            {
                var Link = new BeamLink();
                int Builds = 0;
                var Sender = new BeamSender(Link.Sender, BeamVectors.Code, (T, L) => { Builds++; return Package(50); });
                Task<BeamResult> Run = Sender.RunAsync();
                using var Raw = new RawPeer();
                Raw.Hello = BeamHello.Parse((await RawPeer.Read(Link.Receiver)).Body)!;
                await RawPeer.Write(Link.Receiver, BeamMessageType.Welcome, new BeamWelcome(1, Raw.Nonce, Raw.KeyPair.PublicKey, 1000).Write());
                await RawPeer.Read(Link.Receiver);
                await RawPeer.Write(Link.Receiver, Type, Body);
                BeamResult Sent = await Run.WaitAsync(Guard);
                Assert.That(Sent.Outcome, Is.EqualTo(Outcome));
                Assert.That(Builds, Is.EqualTo(0));
            }

            // a busy receiver's one byte
            {
                var Link = new BeamLink();
                var Sender = new BeamSender(Link.Sender, BeamVectors.Code, (T, L) => Package(50));
                Task<BeamResult> Run = Sender.RunAsync();
                await RawPeer.Read(Link.Receiver);
                await RawPeer.Write(Link.Receiver, BeamMessageType.Refusal, new[] { (byte)BeamRefusalCode.Busy });
                BeamResult Sent = await Run.WaitAsync(Guard);
                Assert.That(Sent.Outcome, Is.EqualTo(BeamOutcome.Refused));
                Assert.That(Sent.Problem, Is.EqualTo(BeamProblem.ReceiverBusy));
            }

            // a Welcome with the sender's own key (a key reflected) or a version that was not offered
            foreach (string Case in new[] { "own key", "version 2" })
            {
                var Link = new BeamLink();
                var Sender = new BeamSender(Link.Sender, BeamVectors.Code, (T, L) => Package(50));
                Task<BeamResult> Run = Sender.RunAsync();
                BeamHello Hello = BeamHello.Parse((await RawPeer.Read(Link.Receiver)).Body)!;
                using BeamKeyPair Other = BeamKeyPair.Create();
                byte[] Welcome = new BeamWelcome(Case == "version 2" ? (ushort)2 : (ushort)1, new byte[32], Case == "own key" ? Hello.PublicKey : Other.PublicKey, 1000).Write();
                await RawPeer.Write(Link.Receiver, BeamMessageType.Welcome, Welcome);
                BeamResult Sent = await Run.WaitAsync(Guard);
                Assert.That(Sent.Outcome, Is.EqualTo(BeamOutcome.Failed), Case);
                Assert.That(Link.ToReceiver.Written, Has.Count.EqualTo(SenderProofAt), "no proof was sent: " + Case);
            }
        }

        // the six waits: which direction's stream is held, at which message
        private static readonly (string Name, bool ToReceiver, int At, BeamSenderState Sender, BeamReceiverState Receiver)[] Waits =
        {
            ("the Hello", true, HelloAt, BeamSenderState.HelloSent, BeamReceiverState.Starting),
            ("the Welcome", false, WelcomeAt, BeamSenderState.HelloSent, BeamReceiverState.WelcomeSent),
            ("the sender's proof", true, SenderProofAt, BeamSenderState.SenderProofSent, BeamReceiverState.WelcomeSent),
            ("the receiver's proof", false, ReceiverProofAt, BeamSenderState.SenderProofSent, BeamReceiverState.ReceiverProofSent),
            ("the package", true, PackageAt, BeamSenderState.PackageSent, BeamReceiverState.ReceiverProofSent),
            ("the receipt", false, ReceiptAt, BeamSenderState.PackageSent, BeamReceiverState.Completed)
        };

        private static async Task<Pair> HeldAt(int Wait, CancellationToken SenderCancel = default, CancellationToken ReceiverCancel = default)
        {
            var P = new Pair();
            (Waits[Wait].ToReceiver ? P.Link.ToReceiver : P.Link.ToSender).HoldAt = Waits[Wait].At;
            P.Start(SenderCancel, ReceiverCancel);
            // until every side that still runs waits for bytes that are held
            await P.Link.Until(() => P.Link.Stalled(P.SenderRun!.IsCompleted, P.ReceiverRun!.IsCompleted)).WaitAsync(Guard);
            Assert.That(P.Sender!.State, Is.EqualTo(Waits[Wait].Sender), Waits[Wait].Name);
            if (Waits[Wait].Receiver != BeamReceiverState.Completed)
            {
                Assert.That(P.Receiver!.State, Is.EqualTo(Waits[Wait].Receiver), Waits[Wait].Name);
            }
            return P;
        }

        [Test]
        public async Task ATimeLimit_EndsEveryWait_AsExpired_NothingDelivered_NothingLeftRunning([Range(0, 5)] int Wait)
        {
            Pair P = await HeldAt(Wait);
            (BeamResult Sent, BeamReceived Got) = await P.Finish();
            Assert.That(Sent.Completed, Is.False);
            // the side whose bytes are held waits for nothing and expires; the other expires too or sees the connection end
            Assert.That(new[] { Sent.Outcome, Got.Outcome }, Has.Some.EqualTo(BeamOutcome.Expired), Waits[Wait].Name);
            Assert.That(Sent.Outcome, Is.EqualTo(BeamOutcome.Expired).Or.EqualTo(BeamOutcome.Failed));
            if (Wait < 5)
            {
                Assert.That(Got.Completed, Is.False);
                Assert.That(Got.Package, Is.Null);
                Assert.That(Got.Outcome, Is.EqualTo(BeamOutcome.Expired).Or.EqualTo(BeamOutcome.Failed));
            }
            Assert.That(new[] { Sent, Got }.Where(R => R.Outcome == BeamOutcome.Expired).All(R => R.Problem == BeamProblem.TimedOut), Is.True);
            AssertQuiet(P);
        }

        [Test]
        public async Task ACancellation_EndsEveryWait_AsCancelled_AndTheOtherSideEnds([Range(0, 5)] int Wait, [Values] bool CancelSender)
        {
            using var Cancel = new CancellationTokenSource();
            Pair P = CancelSender ? await HeldAt(Wait, SenderCancel: Cancel.Token) : await HeldAt(Wait, ReceiverCancel: Cancel.Token);
            bool ReceiverDone = P.ReceiverRun!.IsCompleted;
            Cancel.Cancel();
            (BeamResult Sent, BeamReceived Got) = await P.Finish();
            if (CancelSender)
            {
                Assert.That(Sent.Outcome, Is.EqualTo(BeamOutcome.Cancelled), Waits[Wait].Name);
                Assert.That(Sent.Problem, Is.EqualTo(BeamProblem.Cancelled));
                Assert.That(P.Sender!.State, Is.EqualTo(BeamSenderState.Cancelled));
            }
            else if (!ReceiverDone)
            {
                Assert.That(Got.Outcome, Is.EqualTo(BeamOutcome.Cancelled), Waits[Wait].Name);
                Assert.That(P.Receiver!.State, Is.EqualTo(BeamReceiverState.Cancelled));
            }
            Assert.That(Sent.Completed, Is.False);
            AssertQuiet(P);
        }

        // TD-67's occurrence in CI #459 (ACancellation_…(0,True): the sender's outcome Failed where Cancelled was expected).
        // The link's stall is read from ReaderWaiting, which stays true while a reader that the link's last change woke is on
        // its way back to its wait. A cancellation that arrives then finds no wait to end; the pair's Finish sees the stall,
        // moves the time, the receiver expires and closes, and the reader, which had looked at the cancellation before it
        // was asked for, read the end of the stream at the gate: Failed. The link now looks at the cancellation at the gate
        // too, so a read that was cancelled before it could see the end ends as cancelled, whichever came first.
        // TD-80 (Release dry run #206): this test's own setup woke the reader once, and that wake-up was spent when the reader
        // was already past its look at the hook (on its way back to its wait, ReaderWaiting still true): the hook was never
        // reached. The setup (BeamBetweenWaits) now wakes it again each time it waits again, bounded, until the hook is reached.
        [Test]
        public async Task ACancellation_ThatArrivesWhileTheReaderIsBetweenItsWaits_StillEndsAsCancelled()
        {
            using var Cancel = new CancellationTokenSource();
            Pair P = await HeldAt(0, SenderCancel: Cancel.Token);
            using var Setup = new BeamBetweenWaits(P, Cancel);
            if (!await Setup.Reach())
            {
                string Why = Setup.Describe();
                Assert.Fail(Why + " " + await Setup.CleanUp());
            }
            int Wakes = Setup.Wakes;
            Assert.That(Setup.Reached, Is.True, "the sender's reader is past its look at the cancellation and before the gate");
            Assert.That(Setup.WakesWhenReached, Is.EqualTo(Wakes), "no wake-up after the hook was reached");
            Assert.That(Setup.CancelledWhenReached, Is.False, "the cancellation comes only after the hook");
            Assert.That(P.Link.ToSender.ReaderWaiting, Is.True, "and the link still says that it waits");
            Cancel.Cancel();
            Task<(BeamResult Sender, BeamReceived Receiver)> Finishing = P.Finish();
            // the stall moves the time: the receiver, which never got the Hello, expires and closes its end
            await P.ReceiverRun!.WaitAsync(Guard);
            Setup.LetGo();
            (BeamResult Sent, BeamReceived Got) = await Finishing;
            Assert.That(Got.Outcome, Is.EqualTo(BeamOutcome.Expired));
            Assert.That(Sent.Outcome, Is.EqualTo(BeamOutcome.Cancelled), "cancelled, not failed by the end of the stream it read afterwards");
            Assert.That(Sent.Problem, Is.EqualTo(BeamProblem.Cancelled));
            Assert.That(P.Sender!.State, Is.EqualTo(BeamSenderState.Cancelled));
            Assert.That(Setup.Wakes, Is.EqualTo(Wakes), "no wake-up once the setup returned");
            Assert.That(Setup.HeldToItsBound, Is.False, "the reader in the hook was let go by the test, not by the hook's own bound");
            AssertQuiet(P);
        }

        // TD-80's interleaving, forced: the sender's reader truly waits (it took its wait on the link's current change), a change
        // wakes it, and it is held just past its look at the hook (empty then) and before it waits again, until Go's task ends:
        // where Release dry run #206's reader was when the guard test's one wake-up came. Never a time: each step is a condition.
        private static async Task HoldPastTheLook(Pair P, Func<Task> Go)
        {
            BeamPipe Pipe = P.Link.ToSender;
            while (true)
            {
                var Took = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                lock (P.Link.Gate)
                {
                    if (Pipe.ReaderAwaitsTheNextChange)
                    {
                        Pipe.WaitTaken = null;
                        break;
                    }
                    // on its way back to its wait: until it took it
                    Pipe.WaitTaken = () => Took.TrySetResult();
                }
                await Took.Task.WaitAsync(Guard);
            }
            var Held = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Pipe.AfterHookLook = () =>
            {
                Pipe.AfterHookLook = null;
                Task Next = Go();
                Held.TrySetResult();
                Next.Wait(Guard);
            };
            lock (P.Link.Gate)
            {
                P.Link.Pulse();
            }
            await Held.Task.WaitAsync(Guard);
            lock (P.Link.Gate)
            {
                Assert.That(Pipe.ReaderWaiting, Is.True, "ReaderWaiting still says that the reader waits");
                Assert.That(P.Link.Stalled(P.SenderRun!.IsCompleted, P.ReceiverRun!.IsCompleted), Is.True, "so the link says that the pair is stalled, HeldAt's condition");
                Assert.That(Pipe.ReaderAwaitsTheNextChange, Is.False, "while the reader is on its way back to its wait");
            }
        }

        // TD-80 (Release dry run #206), the regression: in the forced interleaving the setup's first wake-up is spent on the reader
        // held past its look at the hook, which then takes its wait again. One wake-up, the old setup's, leaves the hook unreached
        // with nothing left to wake the reader (the old test then waited out its guard); the setup wakes it once more and reaches it.
        // Either way the cancellation that follows ends the sender as Cancelled, the receiver expires and nothing is left.
        [Test]
        public async Task TheBetweenWaitsSetup_ReachesTheHook_WhenItsFirstWakeUpIsSpentOnAReaderPastItsLook_OneWakeUpNever([Values] bool OneWakeUpOnly)
        {
            using var Cancel = new CancellationTokenSource();
            Pair P = await HeldAt(0, SenderCancel: Cancel.Token);
            // held until the link's next change after its look: the setup's first wake-up
            await HoldPastTheLook(P, () =>
            {
                lock (P.Link.Gate)
                {
                    return P.Link.Changed;
                }
            });
            using var Setup = new BeamBetweenWaits(P, Cancel);
            bool Reached = await Setup.Reach(MaxWakes: OneWakeUpOnly ? 1 : BeamBetweenWaits.WakeLimit);
            int Wakes = Setup.Wakes;
            Assert.That(Setup.Retakes, Is.EqualTo(1), "the first wake-up was spent: the reader took its wait again after it");
            if (OneWakeUpOnly)
            {
                Assert.That(Reached, Is.False, "one wake-up never reaches the hook here");
                Assert.That(Setup.Stopped, Is.EqualTo(BeamBetweenWaits.WakeLimitReached), Setup.Describe());
                Assert.That(Wakes, Is.EqualTo(1));
                lock (P.Link.Gate)
                {
                    Assert.That(P.Link.ToSender.ReaderAwaitsTheNextChange, Is.True, "the reader waits for a change that nothing makes");
                    Assert.That(P.Link.Stalled(P.SenderRun!.IsCompleted, P.ReceiverRun!.IsCompleted), Is.True, "and the pair is stalled: no time moves, no side writes");
                }
                Assert.That(Setup.Reached, Is.False);
                Cancel.Cancel();
            }
            else
            {
                Assert.That(Reached, Is.True, Setup.Describe());
                Assert.That(Setup.Stopped, Is.EqualTo(BeamBetweenWaits.HookReached));
                Assert.That(Wakes, Is.EqualTo(2), "one more wake-up, after the reader took its wait again");
                Assert.That(Setup.WakesWhenReached, Is.EqualTo(Wakes), "no wake-up after the hook was reached");
                Assert.That(Setup.CancelledWhenReached, Is.False, "the cancellation comes only after the hook");
                Cancel.Cancel();
            }
            Task<(BeamResult Sender, BeamReceived Receiver)> Finishing = P.Finish();
            await P.ReceiverRun!.WaitAsync(Guard);
            Setup.LetGo();
            (BeamResult Sent, BeamReceived Got) = await Finishing;
            Assert.That(Got.Outcome, Is.EqualTo(BeamOutcome.Expired), "the receiver, which never got the Hello, expired");
            Assert.That(Sent.Outcome, Is.EqualTo(BeamOutcome.Cancelled), "cancelled, not failed by the end of the stream");
            Assert.That(Sent.Problem, Is.EqualTo(BeamProblem.Cancelled));
            Assert.That(P.Sender!.State, Is.EqualTo(BeamSenderState.Cancelled));
            Assert.That(Setup.Wakes, Is.EqualTo(Wakes), "no wake-up once the setup returned");
            Assert.That(Setup.HeldToItsBound, Is.False, "the reader in the hook was let go by the test, not by the hook's own bound");
            AssertQuiet(P);
        }

        // TD-80: where the hook cannot be reached (the reader held past its look until the test lets it go), the setup wakes once,
        // stops at once when the cancellation comes, when the receiver ends or at its bound, never wakes again, says why with the
        // state it saw, and its cleanup leaves the sender cancelled, the receiver expired and nothing running or waiting.
        [TestCase("cancellation")]
        [TestCase("receiver")]
        [TestCase("bound")]
        public async Task TheBetweenWaitsSetup_StopsWakingAtOnce_AndSaysWhy_WhenTheHookCannotBeReached(string Stop)
        {
            using var Cancel = new CancellationTokenSource();
            Pair P = await HeldAt(0, SenderCancel: Cancel.Token);
            var Go = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            await HoldPastTheLook(P, () => Go.Task);
            using var Setup = new BeamBetweenWaits(P, Cancel);
            // the stop comes during the setup's wait, after its first wake-up
            Task During = Stop switch
            {
                "cancellation" => Task.Run(async () =>
                {
                    await P.Link.Until(() => Setup.Wakes >= 1);
                    Cancel.Cancel();
                }),
                "receiver" => Task.Run(async () =>
                {
                    await P.Link.Until(() => Setup.Wakes >= 1);
                    P.Time.Advance(BeamProtocol.HelloTimeout);
                }),
                _ => Task.CompletedTask
            };
            bool Reached = await Setup.Reach(TimeBound: Stop == "bound" ? TimeSpan.FromSeconds(1) : null);
            await During.WaitAsync(Guard);
            string Why = Setup.Describe();
            Assert.That(Reached, Is.False);
            Assert.That(Setup.Stopped, Is.EqualTo(Stop switch
            {
                "cancellation" => BeamBetweenWaits.CancellationCame,
                "receiver" => BeamBetweenWaits.ReceiverEnded,
                _ => BeamBetweenWaits.TimeBoundReached
            }), Why);
            Assert.That(Setup.Wakes, Is.EqualTo(1), "one wake-up, and none after the stop");
            if (Stop == "bound")
            {
                Assert.That(Setup.Elapsed, Is.GreaterThanOrEqualTo(TimeSpan.FromSeconds(1)), Why);
            }
            // the cleanup, in the guard test's order: the sender cancelled, the stall moves the time and the receiver expires, then
            // the reader let go finds the cancellation at the gate
            Cancel.Cancel();
            Task<string> Cleaning = Setup.CleanUp();
            await P.ReceiverRun!.WaitAsync(Guard);
            Go.TrySetResult();
            string Cleanup = await Cleaning;
            foreach (string Said in new[]
            {
                "the setup stopped because " + Setup.Stopped, "Hook reached: False", "The reader waiting: True", "awaiting the next change: False",
                "took its wait again: 0 times", "Wake-ups: 1 of at most " + BeamBetweenWaits.WakeLimit, "Elapsed: ", "The sender: HelloSent, its run ",
                "the receiver: " + (Stop == "receiver" ? "Expired, its run RanToCompletion" : "Starting, its run "), "The link stalled: ", "unread: ", "time limits running: "
            })
            {
                Assert.That(Why, Does.Contain(Said));
            }
            Assert.That(Cleanup, Does.Contain("the pair ended: the sender Cancelled, the receiver Expired; time limits running: 0; anything left waiting: False."));
            Assert.That(Setup.Wakes, Is.EqualTo(1), "and none during the cleanup");
            Assert.That(P.Sender!.State, Is.EqualTo(BeamSenderState.Cancelled));
            Assert.That(P.Receiver!.State, Is.EqualTo(BeamReceiverState.Expired));
            AssertQuiet(P);
        }

        // TD-80: the setup of these tests and the link they use wait only for the link's conditions: no sleep, no delay, no spin
        [TestCase("Thread.Sleep")]
        [TestCase("Task.Delay")]
        [TestCase("SpinWait")]
        public void TheBetweenWaitsSetup_AndTheLink_NeverSleep_TheyWaitForConditions(string Word)
        {
            string Folder = Path.Join(RepositoryRoot(), "CampertronUnitTests", "function", "Beam");
            foreach (string File in new[] { "BeamBetweenWaits.cs", "BeamTestSupport.cs", "BeamSessionTests.cs" })
            {
                string Text = System.IO.File.ReadAllText(Path.Join(Folder, File));
                // this test's own cases name the words
                Text = Text.Replace("[TestCase(\"" + Word + "\")]", "");
                Assert.That(Text, Does.Not.Contain(Word), File);
            }
        }

        [Test]
        public async Task BothSidesCancelled_OrDisposedWhileTheyRun_EndAsCancelled_ThenDisposed_NothingLeft()
        {
            using var Cancel = new CancellationTokenSource();
            Pair P = await HeldAt(2, Cancel.Token, Cancel.Token);
            Cancel.Cancel();
            (BeamResult Sent, BeamReceived Got) = await P.Finish();
            // each ends as cancelled, or as failed when the other's close reached it first; neither completes
            Assert.That(new[] { Sent.Outcome, Got.Outcome }, Has.Some.EqualTo(BeamOutcome.Cancelled));
            Assert.That(new[] { Sent.Outcome, Got.Outcome }, Is.All.EqualTo(BeamOutcome.Cancelled).Or.EqualTo(BeamOutcome.Failed));
            AssertQuiet(P);

            // disposal of a running session stops it; its state ends as disposed
            for (int Wait = 0; Wait < 5; Wait++)
            {
                P = await HeldAt(Wait);
                P.Sender!.Dispose();
                P.Receiver!.Dispose();
                (Sent, Got) = await P.Finish();
                Assert.That(Sent.Outcome, Is.EqualTo(BeamOutcome.Cancelled), "the side disposed first");
                Assert.That(Got.Outcome, Is.EqualTo(BeamOutcome.Cancelled).Or.EqualTo(BeamOutcome.Failed), "disposed, or the sender's close reached it first");
                Assert.That(P.Sender.State, Is.EqualTo(BeamSenderState.Disposed));
                Assert.That(P.Receiver.State, Is.EqualTo(BeamReceiverState.Disposed));
                Assert.That(P.Time.ActiveTimers, Is.EqualTo(0));
                Assert.ThrowsAsync<InvalidOperationException>(() => P.Sender.RunAsync());
                P.Sender.Dispose();
            }

            // disposal before a run and after one
            var Unused = new BeamSender(new BeamLink().Sender, BeamVectors.Code, (T, L) => Package(1));
            Unused.Dispose();
            Assert.That(Unused.State, Is.EqualTo(BeamSenderState.Disposed));
            Assert.ThrowsAsync<InvalidOperationException>(() => Unused.RunAsync());
            var Done = new Pair();
            await Done.Run();
            Done.Sender!.Dispose();
            Done.Receiver!.Dispose();
            Assert.That(Done.Sender.State, Is.EqualTo(BeamSenderState.Disposed));
            Assert.That(Done.Receiver.State, Is.EqualTo(BeamReceiverState.Disposed));
            Assert.That(Done.Sender.TryMove(BeamSenderState.Completed), Is.False, "nothing after disposal");
        }

        [Test]
        public async Task TheTimeLimits_AreTheDesigns_TheReceiverWaitsTenSecondsForAHello_ThePackageFifteenWithoutAByte()
        {
            Assert.That(BeamProtocol.HelloTimeout, Is.EqualTo(TimeSpan.FromSeconds(10)));
            Assert.That(BeamProtocol.SenderProofTimeout, Is.EqualTo(TimeSpan.FromSeconds(30)));
            Assert.That(BeamProtocol.PackageTimeout, Is.EqualTo(TimeSpan.FromSeconds(60)));
            Assert.That(BeamProtocol.PackageIdleTimeout, Is.EqualTo(TimeSpan.FromSeconds(15)));
            Assert.That(BeamProtocol.SenderAnswerTimeout, Is.EqualTo(TimeSpan.FromSeconds(30)));
            Assert.That(BeamProtocol.SenderTotalTimeout, Is.EqualTo(TimeSpan.FromMinutes(2)));

            // a receiver alone: nothing at 9 seconds, expired after 10
            var Time = new ManualTime();
            var Link = new BeamLink();
            var Receiver = new BeamReceiver(Link.Receiver, BeamVectors.Code, (B, T) => BeamReceiptCode.Received, new BeamOptions { Time = Time });
            Task<BeamReceived> Run = Receiver.RunAsync();
            await Link.Until(() => Link.ToReceiver.Starved).WaitAsync(Guard);
            Time.Advance(TimeSpan.FromSeconds(9));
            Assert.That(Run.IsCompleted, Is.False);
            Time.Advance(TimeSpan.FromSeconds(1));
            BeamReceived Got = await Run.WaitAsync(Guard);
            Assert.That(Got.Outcome, Is.EqualTo(BeamOutcome.Expired));
            Assert.That(Got.FailedProof, Is.False);

            // a package that stops arriving: the receiver gives it 15 seconds without a byte
            Link = new BeamLink();
            Receiver = new BeamReceiver(Link.Receiver, BeamVectors.Code, (B, T) => BeamReceiptCode.Received, new BeamOptions { Time = Time });
            Run = Receiver.RunAsync();
            using (var Raw = new RawPeer())
            {
                await Raw.HandshakeAsSender(Link.Sender);
                byte[] Record = BeamCrypto.Seal(Raw.Keys!.SenderRecordKey, 0, BeamMessageType.Package, Raw.Sid!, Package(500));
                byte[] Frame = new byte[] { 5, 0, 0, (byte)(Record.Length >> 8), (byte)Record.Length }.Concat(Record.Take(200)).ToArray();
                await Link.Sender.WriteAsync(Frame, default);
                await Link.Until(() => Link.ToReceiver.Starved).WaitAsync(Guard);
                Time.Advance(TimeSpan.FromSeconds(14));
                Assert.That(Run.IsCompleted, Is.False);
                Time.Advance(TimeSpan.FromSeconds(1));
                Got = await Run.WaitAsync(Guard);
                Assert.That(Got.Outcome, Is.EqualTo(BeamOutcome.Expired));
                Assert.That(Got.Package, Is.Null);
            }

            // a sender ends after its two minutes in all, whatever the steps' own limits would still allow
            Link = new BeamLink();
            Link.ToSender.HoldAt = ReceiverProofAt;
            var Sender = new BeamSender(Link.Sender, BeamVectors.Code, (T, L) => Package(1), new BeamOptions { Time = Time });
            Task<BeamResult> Sending = Sender.RunAsync();
            using (var Raw = new RawPeer())
            {
                Raw.Hello = BeamHello.Parse((await RawPeer.Read(Link.Receiver)).Body)!;
                await RawPeer.Write(Link.Receiver, BeamMessageType.Welcome, new BeamWelcome(1, Raw.Nonce, Raw.KeyPair.PublicKey, 1000).Write());
                await RawPeer.Read(Link.Receiver);
                await Link.Until(() => Link.ToSender.Starved).WaitAsync(Guard);
                Time.Advance(TimeSpan.FromSeconds(29));
                Assert.That(Sending.IsCompleted, Is.False);
                Time.Advance(TimeSpan.FromSeconds(1));
                Assert.That((await Sending.WaitAsync(Guard)).Outcome, Is.EqualTo(BeamOutcome.Expired));
            }
            Assert.That(Time.ActiveTimers, Is.EqualTo(0));
        }

        [Test]
        public void TheStates_AllowOnlyTheNextStepAnEndOrDisposal_AndAnEndOnlyDisposal()
        {
            // the relation written out independently: steps in order, ends, disposal
            var SenderSteps = new[] { BeamSenderState.Created, BeamSenderState.Starting, BeamSenderState.HelloSent, BeamSenderState.WelcomeReceived, BeamSenderState.SenderProofSent, BeamSenderState.ReceiverProofVerified, BeamSenderState.PackageSent, BeamSenderState.ReceiptVerified };
            var SenderEnds = new[] { BeamSenderState.Completed, BeamSenderState.Refused, BeamSenderState.Failed, BeamSenderState.Cancelled, BeamSenderState.Expired };
            foreach (BeamSenderState From in Enum.GetValues<BeamSenderState>())
            {
                foreach (BeamSenderState To in Enum.GetValues<BeamSenderState>())
                {
                    int Step = Array.IndexOf(SenderSteps, From);
                    bool Expected =
                        From != BeamSenderState.Disposed && From != To && (
                            To == BeamSenderState.Disposed
                            || (Step >= 0 && Step + 1 < SenderSteps.Length && To == SenderSteps[Step + 1])
                            || (Step >= 1 && SenderEnds.Contains(To) && (To != BeamSenderState.Completed || From == BeamSenderState.ReceiptVerified)));
                    Assert.That(BeamStates.Allowed(From, To), Is.EqualTo(Expected), From + " to " + To);
                }
            }
            var ReceiverSteps = new[] { BeamReceiverState.Created, BeamReceiverState.Starting, BeamReceiverState.HelloReceived, BeamReceiverState.WelcomeSent, BeamReceiverState.SenderProofVerified, BeamReceiverState.ReceiverProofSent, BeamReceiverState.PackageReceived, BeamReceiverState.ReceiptSent };
            var ReceiverEnds = new[] { BeamReceiverState.Completed, BeamReceiverState.Refused, BeamReceiverState.Failed, BeamReceiverState.Cancelled, BeamReceiverState.Expired };
            foreach (BeamReceiverState From in Enum.GetValues<BeamReceiverState>())
            {
                foreach (BeamReceiverState To in Enum.GetValues<BeamReceiverState>())
                {
                    int Step = Array.IndexOf(ReceiverSteps, From);
                    bool Expected =
                        From != BeamReceiverState.Disposed && From != To && (
                            To == BeamReceiverState.Disposed
                            || (Step >= 0 && Step + 1 < ReceiverSteps.Length && To == ReceiverSteps[Step + 1])
                            || (Step >= 1 && ReceiverEnds.Contains(To) && (To != BeamReceiverState.Completed || From == BeamReceiverState.ReceiptSent)));
                    Assert.That(BeamStates.Allowed(From, To), Is.EqualTo(Expected), From + " to " + To);
                }
            }
            // a session's own state can't be moved past a step
            var Sender = new BeamSender(new BeamLink().Sender, BeamVectors.Code, (T, L) => Package(1));
            Assert.That(Sender.State, Is.EqualTo(BeamSenderState.Created));
            foreach (BeamSenderState To in new[] { BeamSenderState.HelloSent, BeamSenderState.ReceiverProofVerified, BeamSenderState.PackageSent, BeamSenderState.Completed, BeamSenderState.Failed, BeamSenderState.Created })
            {
                Assert.That(Sender.TryMove(To), Is.False, To.ToString());
            }
            var Receiver = new BeamReceiver(new BeamLink().Receiver, BeamVectors.Code, (B, T) => BeamReceiptCode.Received);
            foreach (BeamReceiverState To in new[] { BeamReceiverState.SenderProofVerified, BeamReceiverState.PackageReceived, BeamReceiverState.ReceiptSent, BeamReceiverState.Completed })
            {
                Assert.That(Receiver.TryMove(To), Is.False, To.ToString());
            }
            var Machine = new BeamStateMachine<BeamSenderState>(BeamSenderState.Completed, BeamStates.Allowed);
            Assert.Throws<InvalidOperationException>(() => Machine.Move(BeamSenderState.Starting), "no way back from an end");
            Assert.That(Machine.TryMove(BeamSenderState.Disposed), Is.True);
            Assert.That(Machine.TryMove(BeamSenderState.Disposed), Is.False);
        }

        internal static bool Contains(IReadOnlyList<byte> Haystack, byte[] Needle)
        {
            for (int At = 0; At + Needle.Length <= Haystack.Count; At++)
            {
                int i = 0;
                while (i < Needle.Length && Haystack[At + i] == Needle[i])
                {
                    i++;
                }
                if (i == Needle.Length)
                {
                    return true;
                }
            }
            return false;
        }

        [Test]
        public async Task NoResultSentenceOrByteOnTheConnection_HoldsTheCode_AKey_OrThePackage()
        {
            byte[] Canary = System.Text.Encoding.ASCII.GetBytes("CANARY-PACKAGE-TEXT-0123456789-CANARY");
            var Runs = new List<(Pair P, BeamResult Sent, BeamReceived Got)>();
            foreach ((string SenderCode, BeamReceiptCode Receipt) in new[] { (BeamVectors.Code, BeamReceiptCode.Received), ("TESTCDE23457", BeamReceiptCode.Received), (BeamVectors.Code, BeamReceiptCode.PackageRefused) })
            {
                var P = new Pair { SenderCode = SenderCode, Receipt = Receipt, PackageBytes = Canary };
                P.SenderOptions = SenderVector(P.Time);
                P.ReceiverOptions = ReceiverVector(P.Time);
                (BeamResult Sent, BeamReceived Got) = await P.Run();
                Runs.Add((P, Sent, Got));
            }
            byte[][] Secrets =
            {
                System.Text.Encoding.ASCII.GetBytes(BeamVectors.Code), System.Text.Encoding.ASCII.GetBytes("TESTCDE23457"), System.Text.Encoding.ASCII.GetBytes("TEST-CDE2-3456"),
                Canary, BeamVectors.CodeKey, BeamVectors.Z, BeamVectors.SharedX, BeamVectors.Prk, BeamVectors.SenderPrivateKey, BeamVectors.ReceiverPrivateKey,
                BeamVectors.SenderProofKey, BeamVectors.ReceiverProofKey, BeamVectors.SenderRecordKey, BeamVectors.ReceiverRecordKey, BeamVectors.PackageKey
            };
            foreach ((Pair P, BeamResult Sent, BeamReceived Got) in Runs)
            {
                foreach (byte[] Secret in Secrets)
                {
                    Assert.That(Contains(P.Link.ToReceiver.Written, Secret), Is.False);
                    Assert.That(Contains(P.Link.ToSender.Written, Secret), Is.False);
                }
                foreach (string Text in new[] { Sent.Message, Sent.ToString(), Got.Message, Got.ToString(), P.Sender!.ToString()!, P.Receiver!.ToString()! })
                {
                    foreach (string Word in new[] { "TESTCDE", "CDE2", "CANARY", Convert.ToHexStringLower(BeamVectors.PackageKey), Convert.ToHexString(BeamVectors.PackageKey) })
                    {
                        Assert.That(Text, Does.Not.Contain(Word).IgnoreCase);
                    }
                }
            }
            // every sentence is fixed: none holds a digit run, a brace or a value of a session
            foreach (BeamOutcome Outcome in Enum.GetValues<BeamOutcome>())
            {
                foreach (BeamProblem Problem in Enum.GetValues<BeamProblem>())
                {
                    foreach (string Words in new[] { BeamWording.SenderWords(Outcome, Problem), BeamWording.ReceiverWords(Outcome, Problem) })
                    {
                        Assert.That(Words, Is.Not.Empty);
                        Assert.That(Words, Does.Not.Contain("{").And.Not.Contain("\\").And.Not.Contain("/"));
                        Assert.That(System.Text.RegularExpressions.Regex.IsMatch(Words, "[0-9]{3}"), Is.False, Words);
                    }
                }
            }
            // an end's exception holds a category only
            Assert.That(new BeamEnd(BeamOutcome.Failed, BeamProblem.TransferFailed).Message, Is.EqualTo("TransferFailed"));
        }
    }
}
