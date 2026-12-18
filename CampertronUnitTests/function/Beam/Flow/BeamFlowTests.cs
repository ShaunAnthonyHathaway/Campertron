using System.Net;
using SearchFiles = CampertronLibrary.function.Base.SearchFiles;
using Yaml = CampertronLibrary.function.Base.Yaml;
using System.Security.Cryptography;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronLibrary.function.Transfer.Beam;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronLibrary.function.Transfer.Beam.Network;
using CampertronLibrary.function.Transfer.Flow;
using CampertronUnitTests.function.Beam.Network;
using CampertronUnitTests.function.Transfer;
using static CampertronUnitTests.function.Beam.BeamTesting;

namespace CampertronUnitTests.function.Beam.Flow
{
    // Beam's hand-over to the settings transfer (v0.4.0's phase 22, D150; v0.4.0-beam.md §The package in a session, §Preview,
    // confirmation and apply; group BM-A): the receiver's judge reads an authenticated package with the shared reader, an encrypted
    // one with the session's package key and never a person's passphrase; what arrived is the import's, in memory only, for 15
    // minutes without use; the sender's package is the Export's shared construction; a delivery applies and writes nothing, and the
    // sender learns the receipt only. Two temporary settings folders; loopback only; the canaries are searched for in every word.
    [NonParallelizable]
    public class BeamFlowTests
    {
        private string Root = string.Empty;
        private string Sender => Path.Join(Root, "sender");
        private string Receiver => Path.Join(Root, "receiver");

        [SetUp]
        public void Folders()
        {
            Root = Path.Join(Path.GetTempPath(), "CampertronBeamFlow-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Sender);
            Directory.CreateDirectory(Receiver);
            File.WriteAllText(Path.Join(Sender, "General.yaml"), "outputTo: Console\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n");
            File.WriteAllText(Path.Join(Sender, "Email.yaml"), "smtpServer: mail.example.com\nsmtpPort: 587\nsmtpUsername: there@example.com\nsmtpPassword: " + TransferTestBase.SmtpCanary
                + "\nsendToAddressList:\n- there@example.com\nsendFromAddress: there@example.com\n");
            File.WriteAllText(Path.Join(Sender, "Ntfy.yaml"), "enabled: true\nserver: https://ntfy.example.com\ntopic: " + TransferTestBase.TopicCanary + "\n");
            File.WriteAllText(Path.Join(Sender, "Trip.yaml"), TransferApplyTestBase.PackageSearch);
            File.WriteAllText(Path.Join(Sender, "Second.yaml"), "displayName: Second\nautoRun: false\ncampgroundID: '1'\n");
            File.WriteAllText(Path.Join(Receiver, "General.yaml"), TransferApplyTestBase.ReceiverGeneral);
        }

        [TearDown]
        public void Remove()
        {
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, true);
            }
        }

        private Dictionary<string, string> Snapshot(string Folder) => Directory.GetFileSystemEntries(Folder, "*", SearchOption.AllDirectories)
            .ToDictionary(P => Path.GetRelativePath(Folder, P), P => File.Exists(P) ? Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(P))) : "folder");

        private TransferExportChoices Choices(params TransferSecretKind[] Secrets)
        {
            var Made = new TransferExportChoices(TransferExport.Offer(Sender));
            foreach (TransferSecretKind Secret in Secrets)
            {
                Assert.That(Made.Choose(Secret, true), Is.Null);
            }
            return Made;
        }

        private static string Code(BeamReceiveFlow Flow)
        {
            char[]? Shown = Flow.CopyCode();
            Assert.That(Shown, Is.Not.Null, "the code is live");
            return new string(Shown!);
        }

        private static void AssertNoCanary(IEnumerable<string> Words)
        {
            string All = string.Join("\n", Words);
            foreach (string Canary in TransferApplyTestBase.AllCanaries)
            {
                Assert.That(All.Contains(Canary, StringComparison.Ordinal), Is.False, "a sentence holds a secret (" + Canary.Substring(0, 10) + "…)");
            }
            Assert.That(All.Contains(Path.GetTempPath(), StringComparison.Ordinal), Is.False, "a sentence holds a path");
        }

        // a complete beam over loopback: the receiver's flow, the sender's flow, the package taken once
        private async Task<(BeamSendOutcome Sent, BeamReceiveView Ended, BeamReceivedPackage? Received)> Beam(BeamApplication Rx, BeamApplication Tx, TransferExportSelection Selection, string Address = "127.0.0.1")
        {
            int Port = BeamNet.FreePortOfBoth();
            (BeamReceiveFlow? R, string? Refused) = BeamReceiveFlow.Start(Rx, false, null, Port);
            Assert.That(Refused, Is.Null);
            using (R)
            {
                (BeamSendFlow? S, string? NotSent) = BeamSendFlow.Start(Tx, Sender, Selection, Address, Port, Code(R!));
                Assert.That(NotSent, Is.Null);
                using (S)
                {
                    BeamSendOutcome Sent = await S!.Completion.WaitAsync(Guard);
                    await R!.Completion.WaitAsync(Guard);
                    BeamReceiveView End = R.View();
                    return (Sent, End, R.TakePackage());
                }
            }
        }

        // ---- the judge: the shared reader, the session's key, one call ----

        [Test]
        public void TheJudge_ReadsAPlainPackage_WithTheSharedReader_AndHandsItOnOnce()
        {
            TransferPackage Made = TransferTestBase.Package(TransferTestBase.General(), TransferTestBase.Search("Trip.yaml"));
            var Handoff = new BeamHandoff();
            Assert.That(Handoff.Judge(TransferTestBase.Plain(Made), "not used for a plain package"), Is.EqualTo(BeamReceiptCode.Received));
            TransferPackage? Taken = Handoff.Take();
            Assert.That(TransferTestBase.Contents(Taken!), Is.EqualTo(TransferTestBase.Contents(Made)));
            Assert.That(Handoff.Take(), Is.Null, "once");
            Assert.That(Handoff.RefusalWords, Is.Null);
            // a session judges once: a second call is refused and hands nothing on
            Assert.That(Handoff.Judge(TransferTestBase.Plain(Made), ""), Is.EqualTo(BeamReceiptCode.PackageRefused));
            Assert.That(Handoff.Take(), Is.Null);
        }

        [Test]
        public void TheJudge_UnlocksAnEncryptedPackage_WithTheSessionsKey_AndRefusesOneAnotherKeyMade_InBeamsOwnSentence()
        {
            string Key = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
            TransferPackage Made = TransferTestBase.Package(TransferTestBase.Email(), TransferTestBase.SmtpSecret());
            byte[] Bytes = TransferTestBase.Encrypted(Made, Key);
            var Right = new BeamHandoff();
            Assert.That(Right.Judge(Bytes, Key), Is.EqualTo(BeamReceiptCode.Received));
            TransferPackage? Taken = Right.Take();
            Assert.That(Taken!.Encrypted, Is.True);
            Assert.That(TransferTestBase.Contents(Taken), Is.EqualTo(TransferTestBase.Contents(Made)));

            var Wrong = new BeamHandoff();
            Assert.That(Wrong.Judge(Bytes, Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32))), Is.EqualTo(BeamReceiptCode.PackageRefused));
            Assert.That(Wrong.Take(), Is.Null);
            Assert.That(Wrong.RefusalWords, Is.EqualTo(BeamFlowWording.NotForThisTransfer), "never the reader's sentence about a passphrase");
            Assert.That(Wrong.RefusalWords, Does.Not.Contain("passphrase"));
        }

        // TD-96: what the judge hands on is said as what came by Beam, encrypted for this one transfer and never with a passphrase; a
        // plain one keeps the plain package's words, and the same bytes read as a file keep the passphrase's
        [Test]
        public void WhatTheJudgeHandsOn_IsSaidAsWhatCameByBeam_NeverAsEncryptedWithAPassphrase()
        {
            string Key = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
            TransferPackage Made = TransferTestBase.Package(TransferTestBase.Email(), TransferTestBase.SmtpSecret());
            byte[] Bytes = TransferTestBase.Encrypted(Made, Key);
            var Handoff = new BeamHandoff();
            Assert.That(Handoff.Judge(Bytes, Key), Is.EqualTo(BeamReceiptCode.Received));
            TransferPackage Taken = Handoff.Take()!;
            string Made_ = "This settings package was made by Campertron " + Made.ExportedBy + " (package format 1).";
            Assert.That((Taken.CameByBeam, Taken.Encrypted, TransferImportWording.PackageWords(Taken)), Is.EqualTo((true, true, Made_ + " It was encrypted for this one transfer.")));
            Assert.That(TransferTestBase.Contents(Taken), Is.EqualTo(TransferTestBase.Contents(Made)), "the same package");

            TransferPackage AFile = TransferPackageReader.Unlock(TransferPackageReader.Open(Bytes).Locked!, Key).Package!;
            Assert.That((AFile.CameByBeam, TransferImportWording.PackageWords(AFile)), Is.EqualTo((false, Made_ + " It was encrypted with a passphrase.")));

            TransferPackage PlainMade = TransferTestBase.Package(TransferTestBase.General(), TransferTestBase.Search("Trip.yaml"));
            var Plain = new BeamHandoff();
            Assert.That(Plain.Judge(TransferTestBase.Plain(PlainMade), "not used for a plain package"), Is.EqualTo(BeamReceiptCode.Received));
            TransferPackage PlainTaken = Plain.Take()!;
            Assert.That((PlainTaken.CameByBeam, TransferImportWording.PackageWords(PlainTaken)), Is.EqualTo((true,
                "This settings package was made by Campertron " + PlainMade.ExportedBy + " (package format 1). It is not encrypted: its checksums detect damage only, not a change someone made on purpose.")));
        }

        [Test]
        public void TheJudge_RefusesWhatTheSharedReaderRefuses_ANewerFormatAsNewer()
        {
            // not a package, damaged, a plain package that claims a secret, a newer format, over the package limit
            byte[] Plain = TransferTestBase.Plain(TransferTestBase.Package(TransferTestBase.General()));
            byte[] SecretInPlain = TransferTestBase.Bytes(TransferTestBase.PlainJson(TransferTestBase.PayloadJson(new[] { ("general", "General.yaml", "outputTo: Console\n"), ("secret-smtp-password", "smtpPassword", "x") })));
            byte[] Newer = TransferTestBase.Bytes(TransferTestBase.PlainJson(TransferTestBase.PayloadJson(new[] { ("general", "General.yaml", "outputTo: Console\n") }), Version: "3"));
            var Cases = new (byte[] Bytes, BeamReceiptCode Code, string Words)[]
            {
                (TransferTestBase.Bytes("hello"), BeamReceiptCode.PackageRefused, BeamFlowWording.NotForThisTransfer),
                (Plain.AsSpan(0, Plain.Length - 3).ToArray(), BeamReceiptCode.PackageRefused, BeamFlowWording.NotForThisTransfer),
                (SecretInPlain, BeamReceiptCode.PackageRefused, TransferWording.Package(TransferProblem.SecretNotEncrypted).Message),
                (Newer, BeamReceiptCode.PackageNewer, TransferWording.Package(TransferProblem.NewerFormat).Message),
                (new byte[TransferFormat.MaxPackageBytes + 1], BeamReceiptCode.PackageRefused, TransferWording.Package(TransferProblem.TooLarge).Message)
            };
            foreach ((byte[] Bytes, BeamReceiptCode Code, string Words) in Cases)
            {
                var Handoff = new BeamHandoff();
                Assert.That(Handoff.Judge(Bytes, "0123456789abcdef"), Is.EqualTo(Code), Words);
                Assert.That(Handoff.Take(), Is.Null);
                Assert.That(Handoff.RefusalWords, Is.EqualTo(Words));
            }
        }

        // ---- the received package: 15 minutes without use ----

        [Test]
        public void AReceivedPackage_IsDiscarded_After15MinutesWithoutUse_AndEachUseRenewsThem()
        {
            var Time = new ManualTime();
            var Received = new BeamReceivedPackage(TransferTestBase.Package(TransferTestBase.General()), Time);
            Time.Advance(TimeSpan.FromMinutes(14));
            Assert.That(Received.Use(), Is.Not.Null);
            Time.Advance(TimeSpan.FromMinutes(14));
            Assert.That(Received.ExpireIfUnused(), Is.False);
            Assert.That(Received.Use(), Is.Not.Null, "used 14 minutes after its last use");
            Time.Advance(BeamReceivedPackage.UnusedLimit);
            Assert.That(Received.Use(), Is.Null);
            Assert.That(Received.Expired, Is.True);
            Assert.That(Received.Gone, Is.True);
            Assert.That(Received.Use(), Is.Null, "gone for good");

            var Discarded = new BeamReceivedPackage(TransferTestBase.Package(TransferTestBase.General()), Time);
            Discarded.Discard();
            Assert.That(Discarded.Use(), Is.Null);
            Assert.That(Discarded.Expired, Is.False);

            var Looked = new BeamReceivedPackage(TransferTestBase.Package(TransferTestBase.General()), Time);
            Time.Advance(BeamReceivedPackage.UnusedLimit);
            Assert.That(Looked.ExpireIfUnused(), Is.True, "a window's timer discards it without using it");
            Assert.That(Looked.Expired, Is.True);
        }

        // The sender's steps are words of progress only: each is written out here, and none says that the receiver applied,
        // imported or saved anything. The last step of a delivery says no more than that the receiver has the settings; what
        // happens to them there is the outcome's second sentence (phase 24: the control PX24 found no test of a step's words).
        [Test]
        public void TheSendersSteps_AreWrittenOut_AndNoneSaysThatTheReceiverAppliedAnything()
        {
            Assert.That(Enum.GetValues<BeamSendStep>().Select(BeamFlowWording.SendStep), Is.EqualTo(new[]
            {
                "Connecting to the receiver.", "Pairing with the receiver.", "Checking the pairing code with the receiver.",
                "The receiver was verified: making the settings ready.", "Sending the settings.", "Waiting for the receiver's receipt.",
                "The receiver has the settings.", "The receiver refused.", "The send failed.", "The send was stopped.", "The send ran out of time."
            }));
            foreach (BeamSendStep Step in Enum.GetValues<BeamSendStep>())
            {
                Assert.That(BeamFlowWording.SendStep(Step), Does.Not.Contain("appl").And.Not.Contain("import").And.Not.Contain("saved"), Step.ToString());
            }
        }

        // ---- a complete beam: the Export's package in, the import's package out, nothing applied ----

        [Test]
        public async Task ABeam_DeliversTheExportsPackage_InMemory_AppliesAndWritesNothing_AndTheSenderLearnsOnlyTheReceipt()
        {
            Dictionary<string, string> ReceiverBefore = Snapshot(Receiver);
            Dictionary<string, string> SenderBefore = Snapshot(Sender);
            using var Rx = new BeamApplication();
            using var Tx = new BeamApplication();
            TransferExportChoices Chosen = Choices();
            Chosen.Choose("Second.yaml", false);
            TransferExportSelection Selection = Chosen.Selection();

            (BeamSendOutcome Sent, BeamReceiveView End, BeamReceivedPackage? Received) = await Beam(Rx, Tx, Selection);

            Assert.That(Sent.Delivered, Is.True, Sent.ToString());
            Assert.That(Sent.Words, Is.EqualTo(new[] { "The receiver has the settings. They are applied only if the person at the receiver confirms them there." }));
            Assert.That(End.State, Is.EqualTo(BeamReceiveState.Arrived));
            Assert.That(End.EndWords, Is.EqualTo(new[] { "The settings arrived. Nothing is changed until you look at them and confirm." }));
            TransferPackage? Package = Received!.Use();
            // exactly the package the Export's shared construction makes of these choices, without a secret: the plain envelope
            TransferExportPackage Export = TransferExportFlow.Package(Sender, Selection, null);
            Assert.That(TransferTestBase.Contents(Package!), Is.EqualTo(TransferTestBase.Contents(TransferTestBase.Read(Export.Bytes!).Package!)));
            Assert.That(Package!.Encrypted, Is.False);
            Assert.That(Package.Entries.Select(E => E.Name), Is.EqualTo(new[] { "General.yaml", "Email.yaml", "Ntfy.yaml", "Trip.yaml" }), "Second.yaml was left out");
            Assert.That(Package.Entries.Any(E => E.IsSecret), Is.False, "no secret without its choice");
            // a delivery applies and writes nothing, on either computer (the flow names no file: BeamBoundaryTests)
            Assert.That(Snapshot(Receiver), Is.EqualTo(ReceiverBefore));
            Assert.That(Snapshot(Sender), Is.EqualTo(SenderBefore));
            AssertNoCanary(Sent.Words.Concat(End.EndWords).Append(End.Words));
            // both activities are free again, and the port too
            Assert.That(Rx.Busy || Tx.Busy, Is.False);
            Assert.That(BeamNet.CanBind(new IPEndPoint(IPAddress.Loopback, End.Port)), Is.True, "the listener is closed");
        }

        [Test]
        public async Task ASecret_IsSentOnlyWhenChosen_EncryptedWithTheSessionsKey_AndTheReceiverOpensItByItself()
        {
            using var Rx = new BeamApplication();
            using var Tx = new BeamApplication();
            // partial: the SMTP password chosen, the topic left out
            TransferExportSelection Selection = Choices(TransferSecretKind.SmtpPassword).Selection();

            (BeamSendOutcome Sent, BeamReceiveView End, BeamReceivedPackage? Received) = await Beam(Rx, Tx, Selection);

            Assert.That(Sent.Delivered, Is.True, Sent.ToString());
            TransferPackage Package = Received!.Use()!;
            Assert.That(Package.Encrypted, Is.True);
            Assert.That(Package.Entries.Where(E => E.IsSecret).Select(E => E.Kind), Is.EqualTo(new[] { TransferEntryKind.SecretSmtpPassword }));
            Assert.That(Package.Entries.Single(E => E.IsSecret).Text, Is.EqualTo(TransferTestBase.SmtpCanary));
            AssertNoCanary(Sent.Words.Concat(End.EndWords));
        }

        [Test]
        public async Task OverIPv6Loopback_ABeamIsTheSame()
        {
            BeamNet.RequireIPv6();
            using var Rx = new BeamApplication();
            using var Tx = new BeamApplication();
            (BeamSendOutcome Sent, BeamReceiveView End, BeamReceivedPackage? Received) = await Beam(Rx, Tx, Choices().Selection(), "::1");
            Assert.That(Sent.Delivered, Is.True, Sent.ToString());
            Assert.That(End.Addresses, Does.Contain("::1").And.Contain("127.0.0.1"));
            Assert.That(Received!.Use(), Is.Not.Null);
        }

        [Test]
        public async Task ThePreviewOfWhatArrived_IsTheImportsPreview_AndTheApplyTheCoresOnly_AfterTheLocalConfirmation()
        {
            using var Rx = new BeamApplication();
            using var Tx = new BeamApplication();
            TransferExportSelection Selection = Choices().Selection();
            (_, _, BeamReceivedPackage? Received) = await Beam(Rx, Tx, Selection);
            TransferPackage Package = Received!.Use()!;
            Dictionary<string, string> Before = Snapshot(Receiver);
            // the same preview a package file's bytes give
            TransferExportPackage Export = TransferExportFlow.Package(Sender, Selection, null);
            TransferPreview FromBeam = TransferImport.Preview(Receiver, Package);
            TransferPreview FromFile = TransferImport.Preview(Receiver, TransferTestBase.Read(Export.Bytes!).Package!);
            Assert.That(FromBeam.Lines(), Is.EqualTo(FromFile.Lines()));
            Assert.That(Snapshot(Receiver), Is.EqualTo(Before), "a preview writes nothing");
            // the apply is the core's, of the revision shown
            TransferApplyResult Applied = TransferApply.Apply(FromBeam, FromBeam.Revision, TransferApplyTestBase.Idle);
            Assert.That(Applied.Applied, Is.True, Applied.ToString());
            Assert.That(File.ReadAllText(Path.Join(Receiver, "Trip.yaml")), Is.EqualTo(TransferApplyTestBase.PackageSearch));
            // a revision is applied once
            Assert.That(TransferApply.Apply(FromBeam, FromBeam.Revision, TransferApplyTestBase.Idle).Outcome, Is.EqualTo(TransferApplyOutcome.Refused));
        }

        // TD-65 (D160): a search's stayAtOneCampsite arrives as its file says it, and the apply writes it unchanged
        [Test]
        public async Task ABeamedSearch_KeepsStayAtOneCampsite_ByteForByte()
        {
            const string OneCampsite = "displayName: One\nautoRun: true\ncampgroundID: '232447'\nconsecutiveDays: 2\nstayAtOneCampsite: true\n";
            File.WriteAllText(Path.Join(Sender, "One.yaml"), OneCampsite);
            using var Rx = new BeamApplication();
            using var Tx = new BeamApplication();
            var Selection = new TransferExportSelection { Searches = new[] { "One.yaml", "Trip.yaml" } };
            (BeamSendOutcome Sent, _, BeamReceivedPackage? Received) = await Beam(Rx, Tx, Selection);
            Assert.That(Sent.Delivered, Is.True, Sent.ToString());
            TransferPackage Package = Received!.Use()!;
            Assert.That(Package.Entries.Single(E => E.Name == "One.yaml").Text, Is.EqualTo(OneCampsite));
            TransferPreview Preview = TransferImport.Preview(Receiver, Package);
            TransferApplyResult Applied = TransferApply.Apply(Preview, Preview.Revision, TransferApplyTestBase.Idle);
            Assert.That(Applied.Applied, Is.True, Applied.ToString());
            Assert.That(File.ReadAllText(Path.Join(Receiver, "One.yaml")), Is.EqualTo(OneCampsite));
            Assert.That(File.ReadAllText(Path.Join(Receiver, "Trip.yaml")), Is.EqualTo(TransferApplyTestBase.PackageSearch), "a file without the key gets none");
        }

        // TD-66 (D161): a new search, the blank search, arrives as its file says it, and the apply writes it unchanged
        [Test]
        public async Task ABeamedNewBlankSearch_ArrivesByteForByte()
        {
            Assert.That(SearchFiles.Create(Sender, "Blank", out _).Succeeded, Is.True);
            string Blank = File.ReadAllText(Path.Join(Sender, "Blank.yaml"));
            Assert.That(Blank, Is.EqualTo(Yaml.BlankSearchText()));
            using var Rx = new BeamApplication();
            using var Tx = new BeamApplication();
            (BeamSendOutcome Sent, _, BeamReceivedPackage? Received) = await Beam(Rx, Tx, new TransferExportSelection { Searches = new[] { "Blank.yaml" } });
            Assert.That(Sent.Delivered, Is.True, Sent.ToString());
            TransferPackage Package = Received!.Use()!;
            Assert.That(Package.Entries.Single(E => E.Name == "Blank.yaml").Text, Is.EqualTo(Blank));
            TransferPreview Preview = TransferImport.Preview(Receiver, Package);
            TransferApplyResult Applied = TransferApply.Apply(Preview, Preview.Revision, TransferApplyTestBase.Idle);
            Assert.That(Applied.Applied, Is.True, Applied.ToString());
            Assert.That(File.ReadAllText(Path.Join(Receiver, "Blank.yaml")), Is.EqualTo(Blank));
            Assert.That(Yaml.LoadSettingsText<CampertronConfig>(File.ReadAllText(Path.Join(Receiver, "Blank.yaml")))!.CampgroundID, Is.Null);
            Assert.That(Yaml.LoadSettingsText<CampertronConfig>(File.ReadAllText(Path.Join(Receiver, "Blank.yaml")))!.TotalHumans, Is.EqualTo(1), "its one person (D177)");
            CampertronConfig Arrived = Yaml.LoadSettingsText<CampertronConfig>(File.ReadAllText(Path.Join(Receiver, "Blank.yaml")))!;
            Assert.That((Arrived.SearchBy, Arrived.SearchValue), Is.EqualTo((SearchTypes.DaysOut, 1)), "its one day ahead (D178)");
            Assert.That(File.ReadAllText(Path.Join(Receiver, "Blank.yaml")).Replace("\r\n", "\n"), Does.Contain("\nsearchBy: DaysOut\nsearchValue: 1\n"));
        }

        // ---- refusals: what the receiver says, and the one byte the sender learns ----

        [Test]
        public async Task APackageTheReaderRefuses_EndsTheReceiverRefused_InTheReadersWords_AndTheSenderLearnsOnlyThatItCouldNotBeUsed()
        {
            using var Rx = new BeamApplication();
            int Port = BeamNet.FreePortOfBoth();
            (BeamReceiveFlow? R, _) = BeamReceiveFlow.Start(Rx, false, null, Port);
            using (R)
            {
                // a sender of the network layer itself, whose package is not one (as a sender of another program's would be)
                using var Send = new BeamSend("127.0.0.1", Port, Code(R!), (Key, Limit) => TransferTestBase.Bytes("{\"not\": \"a package\"}"));
                BeamResult Sent = await Task.Run(() => Send.RunAsync()).WaitAsync(Guard);
                await R!.Completion.WaitAsync(Guard);
                Assert.That(Sent.Problem, Is.EqualTo(BeamProblem.PackageRefused));
                Assert.That(Sent.Message, Is.EqualTo("The receiver could not use the settings."));
                BeamReceiveView End = R.View();
                Assert.That(End.State, Is.EqualTo(BeamReceiveState.Refused));
                Assert.That(End.EndWords, Is.EqualTo(new[] { "The settings that arrived can't be used. Nothing was changed.", BeamFlowWording.NotForThisTransfer }));
                Assert.That(R.TakePackage(), Is.Null);
            }
        }

        // the receiver's package limit is the transfer core's: a sender is told before it sends one byte more
        [Test]
        public async Task APackageOverTheTransfersLimit_IsRefusedByTheSender_BeforeItIsSent_AndTheReceiverKeepsNothing()
        {
            using var Rx = new BeamApplication();
            int Port = BeamNet.FreePortOfBoth();
            (BeamReceiveFlow? R, _) = BeamReceiveFlow.Start(Rx, false, null, Port);
            using (R)
            {
                using var Send = new BeamSend("127.0.0.1", Port, Code(R!), (Key, Limit) => new byte[TransferFormat.MaxPackageBytes + 1]);
                BeamResult Sent = await Task.Run(() => Send.RunAsync()).WaitAsync(Guard);
                await R!.Completion.WaitAsync(Guard);
                Assert.That(Sent.Problem, Is.EqualTo(BeamProblem.PackageTooLarge), "the Welcome's limit is 1,048,576 bytes");
                Assert.That(R.View().State, Is.Not.EqualTo(BeamReceiveState.Arrived));
                Assert.That(R.TakePackage(), Is.Null);
            }
        }

        [Test]
        public async Task AWrongCode_CountsAsAnAttempt_TheSenderIsToldInOneSentence_AndTheRightCodeThenPairs()
        {
            using var Rx = new BeamApplication();
            using var Tx = new BeamApplication();
            int Port = BeamNet.FreePortOfBoth();
            var Changed = new Changes();
            (BeamReceiveFlow? R, _) = BeamReceiveFlow.Start(Rx, false, null, Port, Changed.Pulse);
            using (R)
            {
                string Right = Code(R!);
                string Wrong = Right[0] == 'A' ? "B" + Right.Substring(1) : "A" + Right.Substring(1);
                (BeamSendFlow? First, _) = BeamSendFlow.Start(Tx, Sender, Choices().Selection(), "127.0.0.1", Port, Wrong);
                BeamSendOutcome Refused = await First!.Completion.WaitAsync(Guard);
                First.Dispose();
                Assert.That(Refused.Step, Is.EqualTo(BeamSendStep.Refused));
                Assert.That(Refused.Words, Is.EqualTo(new[] { "The pairing code was not accepted. Check the code the receiver shows, then send again." }));
                await Changed.Until(() => R!.View().FailedAttempts == 1 && R.View().State == BeamReceiveState.Listening);
                Assert.That(R!.View().AttemptsLeft, Is.EqualTo(4));
                Assert.That(BeamFlowWording.AttemptFailed(R.View().AttemptsLeft), Is.EqualTo("A pairing attempt failed. 4 attempts are left before the receiver stops."));
                // the receiver keeps its code: the right one pairs
                (BeamSendFlow? Second, _) = BeamSendFlow.Start(Tx, Sender, Choices().Selection(), "127.0.0.1", Port, Right.ToLowerInvariant().Replace("-", " "));
                using (Second)
                {
                    Assert.That((await Second!.Completion.WaitAsync(Guard)).Delivered, Is.True);
                }
            }
        }

        // PT3's F-03: a sender of another version is refused (protocol 1's refusal 1, unchanged) and the receiver says so, in the
        // shared sentence, while it keeps listening: no version, address or detail; not a failed proof (the attempts left stay
        // five); the code and the time kept; the right code still pairs
        [Test]
        public async Task ASenderOfAnotherVersion_IsRefused_TheReceiverSaysSoInTheSharedSentence_AndKeepsListening()
        {
            using var Rx = new BeamApplication();
            using var Tx = new BeamApplication();
            int Port = BeamNet.FreePortOfBoth();
            var Changed = new Changes();
            (BeamReceiveFlow? R, _) = BeamReceiveFlow.Start(Rx, false, null, Port, Changed.Pulse);
            using (R)
            {
                string Right = Code(R!);
                BeamReceiveView Before = R!.View();
                Assert.That(Before.OtherVersionAttempts, Is.Zero);
                Assert.That(BeamFlowWording.ReceiveStatus(Before), Is.EqualTo(Before.Words), "nothing more said before an attempt");
                Assert.That(await BeamRawAttempts.Run(Port, BeamRawAttempts.Kind.OtherVersion), Is.EqualTo((byte)1), "protocol 1's refusal: no common version");
                await Changed.Until(() => R.View().OtherVersionAttempts == 1 && R.View().State == BeamReceiveState.Listening);
                BeamReceiveView After = R.View();
                Assert.That(After.FailedAttempts, Is.Zero, "not a failed proof");
                Assert.That(After.AttemptsLeft, Is.EqualTo(5));
                Assert.That(After.Ended, Is.False);
                Assert.That(Code(R), Is.EqualTo(Right), "the same code");
                Assert.That(After.TimeLeft, Is.LessThanOrEqualTo(Before.TimeLeft), "the same ten minutes, not started again");
                Assert.That(BeamFlowWording.OtherVersionTried, Is.EqualTo("A sender with another version of Campertron tried. Nothing was changed."));
                Assert.That(BeamFlowWording.ReceiveStatus(After), Is.EqualTo(After.Words + " " + BeamFlowWording.OtherVersionTried));
                Assert.That(BeamFlowWording.ReceiveStatus(After), Does.Not.Match("[0-9]"), "no version, address, port or detail");
                // a wrong code after it: both are said, each once
                string Wrong = Right[0] == 'A' ? "B" + Right.Substring(1) : "A" + Right.Substring(1);
                (BeamSendFlow? First, _) = BeamSendFlow.Start(Tx, Sender, Choices().Selection(), "127.0.0.1", Port, Wrong);
                await First!.Completion.WaitAsync(Guard);
                First.Dispose();
                await Changed.Until(() => R.View().FailedAttempts == 1 && R.View().State == BeamReceiveState.Listening);
                Assert.That(BeamFlowWording.ReceiveStatus(R.View()), Is.EqualTo(R.View().Words + " " + BeamFlowWording.AttemptFailed(4) + " " + BeamFlowWording.OtherVersionTried));
                (BeamSendFlow? Second, _) = BeamSendFlow.Start(Tx, Sender, Choices().Selection(), "127.0.0.1", Port, Right);
                using (Second)
                {
                    Assert.That((await Second!.Completion.WaitAsync(Guard)).Delivered, Is.True);
                }
                await R.Completion.WaitAsync(Guard);
                Assert.That(R.View().Ended, Is.True);
                Assert.That(BeamFlowWording.ReceiveStatus(R.View()), Is.EqualTo(R.View().Words), "an ended receiver says its end only");
            }
        }

        // the flow's listener's own status (the view shows no count of connections), read through the flow's private field
        private static BeamListenerStatus ListenerStatus(BeamReceiveFlow R) =>
            ((BeamListener)typeof(BeamReceiveFlow).GetField("Listener", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(R)!).Status();

        // PT3's F-04 at the flow: a connection that leaves before it paired (before its Hello, after it, after the Welcome) brings the
        // receiver back to Listening with nothing counted, the same code and the same time; a busy refusal while one is held
        [TestCase("ConnectAndLeave")]
        [TestCase("HelloAndLeave")]
        [TestCase("WelcomeAndLeave")]
        public async Task ASenderThatLeavesBeforeItPaired_BringsTheReceiverBackToListening_NothingCounted(string How)
        {
            BeamRawAttempts.Kind What = Enum.Parse<BeamRawAttempts.Kind>(How);
            using var Rx = new BeamApplication();
            int Port = BeamNet.FreePortOfBoth();
            var Changed = new Changes();
            (BeamReceiveFlow? R, _) = BeamReceiveFlow.Start(Rx, false, null, Port, Changed.Pulse);
            using (R)
            {
                string Right = Code(R!);
                // the attempt's connection was taken and its session ended: the listener counted it and listens again. One status,
                // never the view's version, which an accept loop also moves on, still listening, at its start and between an
                // accept and its session (Release dry run #193: the held sender below then met that session, busy). The listener
                // counts a connection and begins its session under one lock, so a counted connection while it listens is one whose
                // session ended
                Assert.That(await BeamRawAttempts.Run(Port, What), Is.Null);
                await Changed.Until(() => ListenerStatus(R!) is { Connections: 1, State: BeamListenerState.Listening });
                // a held handshake makes the receiver busy for another; when it leaves, the receiver listens again
                using (System.Net.Sockets.Socket Held = await BeamRawAttempts.Hold(Port))
                {
                    await Changed.Until(() => R!.View().State == BeamReceiveState.Pairing);
                    Assert.That(await BeamRawAttempts.Busy(Port), Is.EqualTo((byte)2), "busy");
                }
                await Changed.Until(() => R!.View().State == BeamReceiveState.Listening);
                BeamReceiveView After = R!.View();
                Assert.That(After.FailedAttempts, Is.Zero);
                Assert.That(After.OtherVersionAttempts, Is.Zero);
                Assert.That(After.AttemptsLeft, Is.EqualTo(5));
                Assert.That(Code(R), Is.EqualTo(Right));
                Assert.That(BeamFlowWording.ReceiveStatus(After), Is.EqualTo(BeamFlowWording.ReceiveState(BeamReceiveState.Listening)));
                R.Stop();
                await R.Completion.WaitAsync(Guard);
                Assert.That(BeamNet.CanBind(new IPEndPoint(IPAddress.Loopback, Port)), Is.True);
            }
        }

        [Test]
        public async Task OneActivityForAnApplication_ASecondReceiverOrASendWhileOneIsOn_IsRefusedInFixedWords()
        {
            using var App = new BeamApplication();
            int Port = BeamNet.FreePortOfBoth();
            (BeamReceiveFlow? R, _) = BeamReceiveFlow.Start(App, false, null, Port);
            using (R)
            {
                Assert.That(App.Busy, Is.True);
                (BeamReceiveFlow? Again, string? Refused) = BeamReceiveFlow.Start(App, false, null, BeamNet.FreePortOfBoth());
                Assert.That(Again, Is.Null);
                Assert.That(Refused, Is.EqualTo("Settings are already being sent or received here. Wait for that to end, or stop it first."));
                (BeamSendFlow? Send, string? NotSent) = BeamSendFlow.Start(App, Sender, Choices().Selection(), "127.0.0.1", Port, Code(R!));
                Assert.That(Send, Is.Null);
                Assert.That(NotSent, Is.EqualTo("Settings are already being sent or received here. Wait for that to end, or stop it first."));
                R!.Stop();
                await R.Completion.WaitAsync(Guard);
                Assert.That(R.View().State, Is.EqualTo(BeamReceiveState.Stopped));
                Assert.That(R.View().EndWords, Is.EqualTo(new[] { "Stopped. Nothing was changed." }));
                Assert.That(R.CopyCode(), Is.Null, "the code is gone");
                Assert.That(R.TakePackage(), Is.Null);
                Assert.That(App.Busy, Is.False);
                Assert.That(BeamNet.CanBind(new IPEndPoint(IPAddress.Loopback, Port)), Is.True);
            }
        }

        [Test]
        public void APortInUse_RefusesTheStart_InFixedWords_AndLeavesNothingBound()
        {
            using var App = new BeamApplication();
            int Port = BeamNet.FreePortOfBoth();
            using var Holder = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetwork, System.Net.Sockets.SocketType.Stream, System.Net.Sockets.ProtocolType.Tcp);
            Holder.Bind(new IPEndPoint(IPAddress.Loopback, Port));
            Holder.Listen();
            (BeamReceiveFlow? R, string? Refused) = BeamReceiveFlow.Start(App, false, null, Port);
            Assert.That(R, Is.Null);
            Assert.That(Refused, Is.EqualTo("That port is already in use on this computer. Choose another port."));
            Assert.That(App.Busy, Is.False);
        }

        [Test]
        public async Task TenMinutesWithoutASender_EndTheReceiver_Expired_InItsOwnWords()
        {
            var Time = new ManualTime();
            using var App = new BeamApplication(Time);
            (BeamReceiveFlow? R, _) = BeamReceiveFlow.Start(App, false, null, BeamNet.FreePortOfBoth());
            using (R)
            {
                Assert.That(R!.View().TimeLeft, Is.EqualTo(TimeSpan.FromMinutes(10)));
                Assert.That(BeamFlowWording.TimeLeft(R.View().TimeLeft), Is.EqualTo("The receiver stops by itself in 10 minutes if no sender pairs."));
                await BeamNet.UntilArmed(Time, TimeSpan.FromMinutes(10), "the receiver's 10 minutes");
                Time.Advance(TimeSpan.FromMinutes(9) + TimeSpan.FromSeconds(1));
                Assert.That(BeamFlowWording.TimeLeft(R.View().TimeLeft), Is.EqualTo("Less than a minute is left before the receiver stops by itself."));
                Time.Advance(TimeSpan.FromMinutes(1));
                await R.Completion.WaitAsync(Guard);
                Assert.That(R.View().State, Is.EqualTo(BeamReceiveState.Expired));
                Assert.That(R.View().EndWords, Is.EqualTo(new[] { "The receiver stopped by itself after 10 minutes without a sender. Start it again for a new pairing code. Nothing was changed." }));
            }
        }

        [Test]
        public void LocalNetwork_OffersThisComputersAddressesOnly_AndAnAddressThatIsNotOneIsRefused()
        {
            // a list the test gives: an address of the documentation range (never this computer's, never reached)
            var Offered = new BeamReceiveAddress(IPAddress.Parse("192.0.2.10"), "test0");
            using var App = new BeamApplication(null, () => new[] { Offered });
            Assert.That(App.LocalNetworkAddresses().Select(A => A.ToString()), Is.EqualTo(new[] { "192.0.2.10 (test0)" }));
            (BeamReceiveFlow? R, string? Refused) = BeamReceiveFlow.Start(App, true, Offered, BeamNet.FreePortOfBoth());
            Assert.That(R, Is.Null);
            Assert.That(Refused, Is.EqualTo("That address can't be used for receiving. Choose one of this computer's own addresses."));
            // "Local network" without a chosen address: refused, never every interface
            (R, Refused) = BeamReceiveFlow.Start(App, true, null, BeamNet.FreePortOfBoth());
            Assert.That(R, Is.Null);
            Assert.That(Refused, Is.EqualTo("That address can't be used for receiving. Choose one of this computer's own addresses."));
            Assert.That(App.Busy, Is.False);
        }

        [Test]
        public void TheFieldRules_AreTheNetworksOwn_InFixedWordsThatNeverRepeatTheTextTyped()
        {
            Assert.That(BeamFlowRules.CheckSendAddress("192.168.1.20"), Is.Null);
            Assert.That(BeamFlowRules.CheckSendAddress("::1"), Is.Null);
            Assert.That(BeamFlowRules.CheckSendAddress(" 127.0.0.1 "), Is.Null);
            foreach (string Refused in new[] { "", "receiver.local", "0.0.0.0", "224.0.0.1", "127.1", "010.0.0.1", "fe80::1%eth0", "[::1]", "::" })
            {
                Assert.That(BeamFlowRules.CheckSendAddress(Refused), Is.EqualTo("That is not an address to send to. Type the IP address the receiver shows."), Refused);
            }
            Assert.That(BeamFlowRules.CheckPort("8791", true, out int Port), Is.Null);
            Assert.That(Port, Is.EqualTo(8791));
            foreach (string Refused in new[] { "", "80", "1023", "65536", "8791x", "+8791", " 8 791", "99999999999" })
            {
                Assert.That(BeamFlowRules.CheckPort(Refused, true, out _), Is.EqualTo("That is not a port to send to. Type the port the receiver shows."), Refused);
                Assert.That(BeamFlowRules.CheckPort(Refused, false, out _), Is.EqualTo("That port can't be used for receiving. Choose another port."), Refused);
            }
            Assert.That(BeamFlowRules.CheckCode("abcd-efgh-jkmn"), Is.Null);
            Assert.That(BeamFlowRules.CheckCode("ABCD EFGH JKMN"), Is.Null);
            foreach (string Refused in new[] { "", "ABCD-EFGH-JKM", "ABCD-EFGH-JKMNP", "ABCD-EFGH-JKM0", "ILOU-EFGH-JKMN" })
            {
                Assert.That(BeamFlowRules.CheckCode(Refused), Is.EqualTo("That is not a pairing code: a code has 12 letters and digits, as the receiver shows it."), Refused);
            }
        }

        // a condition looked at after every change a flow tells (never a sleep)
        private sealed class Changes
        {
            private readonly object Gate = new object();
            private TaskCompletionSource Signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            internal void Pulse()
            {
                TaskCompletionSource Old;
                lock (Gate)
                {
                    Old = Signal;
                    Signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                }
                Old.TrySetResult();
            }

            internal async Task Until(Func<bool> Holds)
            {
                DateTime Deadline = DateTime.UtcNow + Guard;
                while (true)
                {
                    Task Wait;
                    lock (Gate)
                    {
                        Wait = Signal.Task;
                    }
                    if (Holds())
                    {
                        return;
                    }
                    TimeSpan Left = Deadline - DateTime.UtcNow;
                    Assert.That(Left, Is.GreaterThan(TimeSpan.Zero), "the condition did not hold in time");
                    await Wait.WaitAsync(Left);
                }
            }
        }
    }
}
