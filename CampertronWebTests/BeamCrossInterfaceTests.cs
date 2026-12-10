using System.Net;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronWeb.Pages;
using static CampertronWebTests.ConsoleBeamProcessTests;
using static CampertronWebTests.TransferPageTests;
using SystemHost = CampertronWebTests.SystemPageTests.SystemHost;

namespace CampertronWebTests
{
    // The web UI's Beam with the other applications (D154; v0.4.0-beam.md §Validation plan, BM-X, the part phase 23 owes; PT3 runs the
    // rest): web to web, two web UIs in this process; console to web and web to console, the real interactive console on a pseudo-
    // terminal (its own data, home and working folders). Loopback only. The receiver's code is read from its own screen and typed at the
    // sender; the receiver alone previews and applies, and the same package applied by a web UI and by the console leaves the same
    // settings and search files, byte for byte.
    [Platform("Linux")]
    [NonParallelizable]
    public class BeamCrossInterfaceTests
    {
        private TransferPageTests Seams = null!;

        [SetUp]
        public void SetUp()
        {
            Seams = new TransferPageTests();
            Seams.SetUp();
        }

        [TearDown]
        public void TearDown() => Seams.TearDown();

        // the settings and search files by their bytes (the safe writer's .bak, the backup set and the lock left out)
        private static Dictionary<string, string> Saved(string Folder) => Contents(Folder)
            .Where(P => P.Key.EndsWith(".yaml", StringComparison.Ordinal) && P.Key != "Web.yaml").ToDictionary(P => P.Key, P => P.Value);

        // a receiver's settings folder as the console's tests have it (the console's own General.yaml), for a web UI to start in
        private static void ReceiverFiles(string Folder)
        {
            File.WriteAllText(Path.Join(Folder, "General.yaml"), "# the receiver\noutputTo: Console\nrefreshRidbDataDayInterval: 14\nautoRefresh: true\n");
            foreach (string Other in new[] { "Email.yaml", "Ntfy.yaml", "Alpha.yaml", "Bravo.yaml" })
            {
                File.Delete(Path.Join(Folder, Other));
            }
        }

        [Test]
        public async Task WebToWeb_OneWebUIReceives_AnotherSends_AndOnlyTheReceiversConfirmationApplies()
        {
            var (Receiving, Owner) = await BeamPageTests.Scene();
            await using SystemHost _ = Receiving;
            using Browser __ = Owner;
            var (Sending, Sender) = await BeamPageTests.Scene();
            await using SystemHost ___ = Sending;
            using Browser ____ = Sender;
            ReceiverFiles(Receiving.Folder);
            File.WriteAllText(Sending.In("Gamma.yaml"), ResultsPageTests.Search("Third trip"));
            int Port = BeamPageTests.FreePort();
            string Code = BeamPageTests.CodeOf(await BeamPageTests.Listen(Owner, Port));
            await BeamPageTests.SendToReview(Sender, "::1", Port, "SmtpPassword");
            await BeamPageTests.SendNow(Sender, Code);
            WebPage Delivered = await BeamPageTests.Settled(Sender, Sending);
            Assert.That(Said(Delivered, "status"), Does.StartWith("Info: The receiver has the settings."));
            WebPage Arrived = await BeamPageTests.Settled(Owner, Receiving);
            Assert.That(Said(Arrived, "came-by-beam"), Is.Not.Null);
            WebPage Applied = await BeamPageTests.PreviewAndApply(Owner);
            Assert.That(Said(Applied, "result"), Is.EqualTo("Info: " + TransferImportWording.Applied));
            Assert.That(File.ReadAllText(Receiving.In("Gamma.yaml")), Is.EqualTo(ResultsPageTests.Search("Third trip")));
            Assert.That(Directory.GetFiles(Receiving.Folder, TransferImport.PasswordFilePrefix + "*"), Has.Length.EqualTo(1), "the password into a new owner-only file of its own");
            Assert.That(File.ReadAllText(Receiving.In("Email.yaml")), Does.Not.Contain(SmtpCanary), "never as smtpPassword");
            //the sender's page learns nothing of the apply
            Assert.That((await Sender.Get(Address)).Body, Does.Not.Contain(TransferImportWording.Applied));
        }

        // the console sends what its menu chose; the web UI receives with the code its page showed, and its own preview applies
        [Test]
        public async Task ConsoleToWeb_TheConsoleSendsWithThePagesCode_AndTheWebUIsOwnConfirmationApplies()
        {
            var (S, Owner) = await BeamPageTests.Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            ReceiverFiles(S.Folder);
            using ConsoleProcess Sender = OnTerminal();
            Settings(Sender, true);
            int Port = BeamPageTests.FreePort();
            string Code = BeamPageTests.CodeOf(await BeamPageTests.Listen(Owner, Port));
            int Pages = 0;
            Sender.StartOnTerminal(new[] { "--interactive" });
            Answer(Sender, ref Pages, Choose, "9\r");
            Answer(Sender, ref Pages, "  3. Send settings by Beam", "3\r");
            AnswerChoice(Sender, ref Pages, "Continue with these choices");
            // where the receiving Campertron is (D189): Another computer, with the address and port the web UI's receiver shows
            AnswerChoice(Sender, ref Pages, "Another computer");
            Answer(Sender, ref Pages, "Address shown by the receiving Campertron: ", "127.0.0.1\r");
            Answer(Sender, ref Pages, "Port shown by the receiving Campertron (Enter keeps 8791): ", Port + "\r");
            Answer(Sender, ref Pages, "The pairing code the receiver shows (not shown as you type): ", Code + "\r");
            Answer(Sender, ref Pages, "Send these settings now? [y/N]: ", "y\r");
            Assert.That(Sender.WaitFor("Info: The receiver has the settings."), Is.True, Sender.Out);
            Answer(Sender, ref Pages, "  5. Back to the main menu", "5\r", 2);
            Answer(Sender, ref Pages, Choose, "11\r", 2);
            Assert.That(Sender.Exit(60), Is.Zero, Sender.Out);
            WebPage Arrived = await BeamPageTests.Settled(Owner, S);
            Assert.That(Said(Arrived, "came-by-beam"), Is.Not.Null);
            WebPage Applied = await BeamPageTests.PreviewAndApply(Owner);
            Assert.That(Said(Applied, "result"), Is.EqualTo("Info: " + TransferImportWording.Applied));
            Assert.That(File.ReadAllText(S.In("Trip.yaml")), Is.EqualTo("# a trip\ndisplayName: Trip\nautoRun: false\ncampgroundID: '232447'\n"));
            Assert.That(Sender.Out, Does.Not.Contain(Code).And.Not.Contain(TransferImportWording.Applied), "the code typed unseen; the console learns nothing of the apply");
            Assert.That(BeamPageTests.Free(Port), Is.True);
        }

        // the web UI sends to the console's receiver with the code the console's screen showed; the console's own yes applies; and the
        // same package applied by a web UI from the same starting folder leaves the same files, byte for byte (resulting-state parity)
        [Test]
        public async Task WebToConsole_TheWebUISendsWithTheConsolesCode_AndTheConsoleAndAWebUIApplyItAlike()
        {
            var (S, Owner) = await BeamPageTests.Scene(Files: false);
            await using SystemHost _ = S;
            using Browser __ = Owner;
            File.WriteAllText(S.In("General.yaml"), "# the sender\noutputTo: HtmlFile\nrefreshRidbDataDayInterval: 30\nautoRefresh: false\n");
            File.WriteAllText(S.In("Trip.yaml"), "# a trip\ndisplayName: Trip\nautoRun: false\ncampgroundID: '232447'\n");
            using ConsoleProcess Receiver = OnTerminal();
            Settings(Receiver, false);
            int Port = BeamPageTests.FreePort();
            int Pages = 0;
            Receiver.StartOnTerminal(new[] { "--interactive" });
            string Code = StartReceiver(Receiver, Port, ref Pages);
            await BeamPageTests.SendToReview(Owner, "127.0.0.1", Port);
            await BeamPageTests.SendNow(Owner, Code.ToLowerInvariant());
            WebPage Delivered = await BeamPageTests.Settled(Owner, S);
            Assert.That(Said(Delivered, "status"), Does.StartWith("Info: The receiver has the settings."));
            Answer(Receiver, ref Pages, "Settings received by Beam", string.Empty);
            AnswerChoice(Receiver, ref Pages, "Show what the import would change");
            Answer(Receiver, ref Pages, "  1. Apply the import", "1\r");
            Answer(Receiver, ref Pages, "Apply this import to the settings folder now? [y/N]: ", "y\r");
            Answer(Receiver, ref Pages, "  5. Back to the main menu", "5\r", 2);
            Answer(Receiver, ref Pages, Choose, "11\r", 2);
            Assert.That(Receiver.Exit(60), Is.Zero, Receiver.Out);
            Assert.That(Joined(Receiver.Out), Does.Contain("Info: The import was applied."));
            Assert.That(BeamPageTests.Free(Port), Is.True);
            Dictionary<string, string> ByConsole = Saved(Receiver.Settings);

            //the same package (the same saved files) into a web UI whose folder starts as the console's did
            var (W, WebOwner) = await BeamPageTests.Scene(Files: false);
            await using SystemHost ___ = W;
            using Browser ____ = WebOwner;
            File.WriteAllText(W.In("General.yaml"), "# the receiver\noutputTo: Console\nrefreshRidbDataDayInterval: 14\nautoRefresh: true\n");
            Code = BeamPageTests.CodeOf(await BeamPageTests.Listen(WebOwner, Port));
            await BeamPageTests.SendToReview(Owner, "127.0.0.1", Port);
            await BeamPageTests.SendNow(Owner, Code);
            await BeamPageTests.Settled(Owner, S);
            await BeamPageTests.Settled(WebOwner, W);
            Assert.That(Said(await BeamPageTests.PreviewAndApply(WebOwner), "result"), Is.EqualTo("Info: " + TransferImportWording.Applied));
            Assert.That(Saved(W.Folder), Is.EqualTo(ByConsole), "the web UI and the console leave the same files from the same package");
            Assert.That(File.ReadAllText(Path.Join(Receiver.Settings, "General.yaml")), Does.Contain("outputTo: HtmlFile").And.Contain("refreshRidbDataDayInterval: 30"));
        }
    }
}
