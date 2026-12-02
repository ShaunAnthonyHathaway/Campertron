using CampertronLibrary.function.Interactive;
using CampertronLibrary.function.Transfer.Apply;
using CampertronUnitTests.function.Beam;
using BF = CampertronLibrary.function.Transfer.Beam.Flow.BeamFlowWording;
using F = CampertronLibrary.function.Transfer.Flow.TransferFlowWording;
using W = CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording;

namespace CampertronUnitTests.function.Interactive
{
    // PT3's human review, HR-01 (decision D158): Beam's send chooses with Export's own choices (the review's own sequence: the
    // three secrets by number, then one more), and a received package is imported with Import's; each choice draws its screen
    // again whole on a terminal that can, with the send's or the arrival's own top, once.
    public partial class InteractiveBeamTests
    {
        [Test]
        public void D158_EachChoiceOfASend_DrawsTheWholeScreenAgain_WithTheSendsOwnTop_AndBackLeavesWithoutOneMore()
        {
            SenderFiles();
            var Terminal = new MenuTerminal(Script(IntoSend, new object[]
            {
                P(SmtpChoice), P(TopicChoice), P("Email.yaml: included"), P("SECRET ntfy's topic: included"), P(W.BackToExportAndImport)
            }, OutToExit)) { Redraws = true };

            Assert.That(InteractiveConsole.Run(Session(Terminal, Sender)), Is.Zero);
            List<List<(string Kind, string Text)>> Drawn = Terminal.ScreensOf(W.ChooseWhatToSend);
            List<int> Places = Terminal.PlacesOf(W.ChooseWhatToSend);
            Assert.That(Drawn, Has.Count.EqualTo(5), "arriving, then once for each of the four choices");
            for (int i = 0; i < Drawn.Count; i++)
            {
                List<(string Kind, string Text)> Screen = Drawn[i];
                int Title = Screen.IndexOf(("heading", BF.SendTitle));
                int Menu = Screen.IndexOf(("heading", W.ChooseWhatToSend));
                Assert.That(Title, Is.GreaterThanOrEqualTo(0), i + ": the send's title");
                Assert.That(Screen.IndexOf(("out", BF.SendExplanation)), Is.InRange(Title, Menu), i + ": its explanation");
                Assert.That(Screen.IndexOf(("out", BF.NeverSent)), Is.InRange(Title, Menu), i + ": what is never sent");
                Assert.That(Screen.IndexOf(("out", BF.SecretsExplanation)), Is.InRange(Title, Menu), i + ": the secrets' explanation");
                Assert.That(Screen.Count(E => E == ("heading", W.ChooseWhatToSend)), Is.EqualTo(1), i + ": one copy of the menu");
                Assert.That(Screen.Any(E => E.Text == F.ExportExplanation || E == ("heading", W.ExportTitle)), Is.False, i + ": never Export's words");
                if (i > 0)
                {
                    Assert.That(Places[i], Is.EqualTo(Places[i - 1] + 1), i + ": one clear before it");
                }
            }
            List<List<string>> Menus = Terminal.MenusOf(W.ChooseWhatToSend);
            Assert.That(Menus[1], Does.Contain("SECRET the SMTP password: included"));
            Assert.That(Menus[2], Does.Contain("SECRET ntfy's topic: included"));
            Assert.That(Menus[3], Does.Contain("Email.yaml: left out").And.Contain("SECRET the SMTP password: not available"));
            Assert.That(Menus[4], Does.Contain("SECRET ntfy's topic: left out"));
            Assert.That(Terminal.Screens[Places[^1] + 1], Does.Contain(("heading", W.Choices)).And.Not.Contain(("heading", W.ChooseWhatToSend)), "Back: Export and Import entered as always");
            Assert.That(Terminal.SecretReads, Is.Zero, "nothing asked: no code, no passphrase");
            AssertNoCanary(Terminal);
        }

        [Test]
        public async Task D158_AReceivedPackagesChoices_DrawTheWholeScreenAgain_WithWhatArrived_OnceEach()
        {
            CopyReceiver();
            int Port = Free();
            (MenuTerminal Receiving, Func<MenuTerminal> Sending, Func<Task<int>> SenderRun) = ConsoleToConsole(Port,
                new object[] { P(W.ContinueSend) },
                new object[] { P("Email.yaml: included"), P("Ntfy.yaml: included"), P(W.ShowPreview), P(W.ApplyChoice), Yes });
            Receiving.Redraws = true;

            Assert.That(await Console_(Receiving, Receiver).WaitAsync(BeamTesting.Guard), Is.Zero);
            Assert.That(await SenderRun().WaitAsync(BeamTesting.Guard), Is.Zero);
            List<List<(string Kind, string Text)>> Drawn = Receiving.ScreensOf(W.ChooseWhatToImport);
            List<int> Places = Receiving.PlacesOf(W.ChooseWhatToImport);
            Assert.That(Drawn, Has.Count.EqualTo(3), "arriving, then once for each of the two choices");
            string Holds = F.Holds(3, 1, 0);
            for (int i = 0; i < Drawn.Count; i++)
            {
                List<(string Kind, string Text)> Screen = Drawn[i];
                int Title = Screen.IndexOf(("heading", W.ReceivedTitle));
                int Menu = Screen.IndexOf(("heading", W.ChooseWhatToImport));
                Assert.That(Title, Is.GreaterThanOrEqualTo(0), i + ": the arrival's title");
                Assert.That(Screen.IndexOf(("out", BF.CameByBeam)), Is.InRange(Title, Menu), i + ": where it came from");
                Assert.That(Screen.IndexOf(("heading", W.PackageHeading)), Is.InRange(Title, Menu), i + ": the package's heading");
                Assert.That(Screen.IndexOf(("out", Holds)), Is.InRange(Title, Menu), i + ": what it holds");
                Assert.That(Screen.Count(E => E == ("heading", W.ChooseWhatToImport)), Is.EqualTo(1), i + ": one copy of the menu");
                Assert.That(Screen.Any(E => ShownCode.IsMatch(E.Text)), Is.False, i + ": never the code");
                if (i > 0)
                {
                    Assert.That(Places[i], Is.EqualTo(Places[i - 1] + 1), i + ": one clear before it");
                }
            }
            Assert.That(Receiving.MenusOf(W.ChooseWhatToImport)[2], Does.Contain("Email.yaml: left out").And.Contain("Ntfy.yaml: left out"));
            Assert.That(File.ReadAllText(Path.Join(Receiver, "Email.yaml")), Is.EqualTo(File.ReadAllText(Path.Join(Copy, "Email.yaml"))), "left out: this computer's own kept");
            Assert.That(Receiving.Texts, Does.Contain("Info: " + TransferImportWording.Applied));
            AssertNoCanary(Receiving, Sending());
        }
    }
}
