using CampertronLibrary.function.Interactive;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronUnitTests.function.Transfer;
using F = CampertronLibrary.function.Transfer.Flow.TransferFlowWording;
using W = CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording;

namespace CampertronUnitTests.function.Interactive
{
    // PT3's human review, HR-01 (decision D158, amending D130): Export's, Import's and the search-file part's choices, each
    // included or left out by a number, drew one more copy of their screen below the last after every choice. Now, on a terminal
    // that can draw a screen again (MenuTerminal.Redraws: one that clears and knows its size), each choice that stays on the
    // screen clears it once and draws it whole: its title and explanations, a notice the choice carried, its states and its
    // question, one copy. Continue and Back leave without one more; the screen they reach keeps how it is entered (D130). Since
    // D191 an answer the choice can't use draws it again too. A terminal that can't goes on below exactly as before. Judged by
    // the terminal's recorded clears and lines.
    public partial class InteractiveTransferTests
    {
        private const string ExportMenu = W.ChooseWhatToExport;
        private const string ImportMenu = W.ChooseWhatToImport;

        // a drawing of Export's screen holds its top, in order, before its one menu
        private static void AssertExportTop(List<(string Kind, string Text)> Screen, string At)
        {
            int Title = Screen.IndexOf(("heading", W.ExportTitle));
            int Menu = Screen.IndexOf(("heading", ExportMenu));
            Assert.That(Title, Is.GreaterThanOrEqualTo(0), At + ": the title");
            Assert.That(Screen.IndexOf(("out", F.ExportExplanation)), Is.InRange(Title, Menu), At + ": the explanation");
            Assert.That(Screen.IndexOf(("out", F.NeverExported)), Is.InRange(Title, Menu), At + ": what is never exported");
            Assert.That(Screen.IndexOf(("out", F.SecretsExplanation)), Is.InRange(Title, Menu), At + ": the secrets' explanation");
            Assert.That(Screen.IndexOf(("out", W.SecretsHeading)), Is.InRange(Title, Menu), At + ": the secrets' heading");
            Assert.That(Screen.Count(E => E == ("heading", ExportMenu)), Is.EqualTo(1), At + ": one copy of the menu");
            Assert.That(Screen.Count(E => E == ("heading", W.ExportTitle)), Is.EqualTo(1), At + ": one title");
        }

        // whether each drawing of the menu under Heading directly follows the one before (one clear between them, nothing
        // else drawn between)
        private static void AssertConsecutive(MenuTerminal Terminal, string Heading)
        {
            List<int> Places = Terminal.PlacesOf(Heading);
            for (int i = 1; i < Places.Count; i++)
            {
                Assert.That(Places[i], Is.EqualTo(Places[i - 1] + 1), "one clear between drawing " + (i - 1) + " and " + i);
            }
        }

        [Test]
        public void D158_EachExportChoice_DrawsTheWholeScreenAgain_OneClearAndOneMenuEach_WithItsTopAndItsNewStates()
        {
            SenderFiles();
            var Terminal = new MenuTerminal(Script(IntoExport, new object[]
            {
                P("SECRET ntfy's topic: left out"), P("Email.yaml: included"), P("General.yaml: included"), P(W.BackToExportAndImport)
            }, OutToExit)) { Redraws = true };

            Assert.That(Run(Terminal, Sender), Is.Zero);
            List<List<(string Kind, string Text)>> Drawn = Terminal.ScreensOf(ExportMenu);
            Assert.That(Drawn, Has.Count.EqualTo(4), "arriving, then once for each of the three choices");
            for (int i = 0; i < Drawn.Count; i++)
            {
                AssertExportTop(Drawn[i], "drawing " + i);
            }
            AssertConsecutive(Terminal, ExportMenu);
            List<List<string>> Menus = Terminal.MenusOf(ExportMenu);
            Assert.That(Menus[0], Does.Contain("General.yaml: included").And.Contain("Email.yaml: included").And.Contain("SECRET ntfy's topic: left out"));
            Assert.That(Menus[1], Does.Contain("Email.yaml: included").And.Contain("SECRET ntfy's topic: included"), "the state each drawing shows is the one now");
            Assert.That(Menus[2], Does.Contain("Email.yaml: left out").And.Contain("SECRET the SMTP password: not available"));
            Assert.That(Menus[3], Does.Contain("General.yaml: left out").And.Contain("Email.yaml: left out").And.Contain("SECRET ntfy's topic: included"));
            // Back: no drawing of Export again; the menu it reaches is entered as always (cleared, D130), once
            List<(string Kind, string Text)> After = Terminal.Screens[Terminal.PlacesOf(ExportMenu)[^1] + 1];
            Assert.That(After, Does.Contain(("heading", W.Choices)).And.Not.Contain(("heading", ExportMenu)).And.Not.Contain(("heading", W.ExportTitle)));
            AssertNoCanary(Terminal);
        }

        [Test]
        public void D158_ASecretThatCantBeChosen_IsSaidOnce_AtTheTopOfTheScreenDrawnAgain_AndNotAgainAfterTheNextChoice()
        {
            SenderFiles();
            File.WriteAllText(Path.Join(Sender, "Email.yaml"), SenderEmail.Replace("smtpPassword: " + SmtpCanary + "\n", string.Empty));
            Environment_[SmtpPassword.EnvironmentVariable] = EnvironmentCanary;
            var Terminal = new MenuTerminal(Script(IntoExport, new object[]
            {
                P("SECRET the SMTP password: not available"), P("Ntfy.yaml: included"), P(W.BackToExportAndImport)
            }, OutToExit)) { Redraws = true };

            Assert.That(Run(Terminal, Sender), Is.Zero);
            string Refused = "Info: " + TransferWording.ExportSecret(TransferProblem.ExportSecretFromEnvironment, TransferSecretKind.SmtpPassword).Message;
            List<List<(string Kind, string Text)>> Drawn = Terminal.ScreensOf(ExportMenu);
            Assert.That(Drawn, Has.Count.EqualTo(3), "a choice that changes nothing asks again, on its screen drawn again");
            Assert.That(Drawn[0], Does.Not.Contain(("out", Refused)));
            int At = Drawn[1].IndexOf(("out", Refused));
            Assert.That(At, Is.GreaterThan(Drawn[1].IndexOf(("out", F.SecretsExplanation))), "after the screen's top");
            Assert.That(At, Is.LessThan(Drawn[1].IndexOf(("heading", ExportMenu))), "before its choices");
            AssertExportTop(Drawn[1], "the drawing with the refusal");
            Assert.That(Drawn[2], Does.Not.Contain(("out", Refused)), "said once, never carried on");
            Assert.That(Terminal.Texts.Count(T => T == Refused), Is.EqualTo(1));
            AssertNoCanary(Terminal);
        }

        // a terminal that clears but can't draw a screen again (its size unknown), and one that can't clear (dumb, no TERM):
        // every choice goes on below, as before D158, with the refusal where it was said before
        [TestCase(true)]
        [TestCase(false)]
        public void D158_OnATerminalThatCantDrawAgain_EachChoiceGoesOnBelow_AsBefore(bool CanClear)
        {
            SenderFiles();
            File.WriteAllText(Path.Join(Sender, "Email.yaml"), SenderEmail.Replace("smtpPassword: " + SmtpCanary + "\n", string.Empty));
            Environment_[SmtpPassword.EnvironmentVariable] = EnvironmentCanary;
            var Terminal = new MenuTerminal(Script(IntoExport, new object[]
            {
                P("Email.yaml: included"), P("Email.yaml: left out"), P("SECRET the SMTP password: not available"), P(W.BackToExportAndImport)
            }, OutToExit)) { CanClear = CanClear, Redraws = false };

            Assert.That(Run(Terminal, Sender), Is.Zero);
            List<List<(string Kind, string Text)>> Drawn = Terminal.ScreensOf(ExportMenu);
            Assert.That(Drawn, Has.Count.EqualTo(1), "never drawn again");
            Assert.That(Drawn[0].Count(E => E == ("heading", ExportMenu)), Is.EqualTo(4), "four rounds below each other");
            Assert.That(Drawn[0].Count(E => E == ("heading", W.ExportTitle)), Is.EqualTo(1), "the top once, as before");
            string Refused = "Info: " + TransferWording.ExportSecret(TransferProblem.ExportSecretFromEnvironment, TransferSecretKind.SmtpPassword).Message;
            int Said = Drawn[0].IndexOf(("out", Refused));
            List<int> Menus = Drawn[0].Select((E, i) => (E, i)).Where(X => X.E == ("heading", ExportMenu)).Select(X => X.i).ToList();
            Assert.That(Said, Is.InRange(Menus[2], Menus[3]), "said right after its answer, before the next round");
            if (!CanClear)
            {
                Assert.That(Terminal.Clears, Is.Zero);
            }
        }

        [Test]
        public void D158_Continue_LeavesWithoutDrawingTheChoicesAgain_TheReviewFollowsTheLastCopy()
        {
            SenderFiles();
            var Terminal = new MenuTerminal(Script(IntoExport, new object[] { P("Email.yaml: included"), P(Continue), L(Package_), Yes }, OutToExit)) { Redraws = true };

            Assert.That(Run(Terminal, Sender), Is.Zero);
            Assert.That(Terminal.MenusOf(ExportMenu), Has.Count.EqualTo(2));
            Assert.That(Terminal.ScreensOf(ExportMenu), Has.Count.EqualTo(2), "arriving, then the one choice: Continue draws nothing more");
            List<(string Kind, string Text)> Last = Terminal.ScreensOf(ExportMenu).Last();
            Assert.That(Last.FindIndex(E => E.Kind == "prompt"), Is.LessThan(Last.IndexOf(("heading", W.ReviewHeading))), "the review below Continue's own answer, on the same drawing");
            Assert.That(Last, Does.Contain(("heading", W.ReviewHeading)), "no clear between the last choices and the review");
            Assert.That(Last.Count(E => E == ("heading", ExportMenu)), Is.EqualTo(1), "the choices not written again");
            Assert.That(Terminal.ScreensOf(W.ReviewHeading), Has.Count.EqualTo(1));
            Assert.That(ReadBack(Package_).Entries.Select(E => E.Name), Does.Not.Contain("Email.yaml"));
        }

        // since D191 (the maintainer's finding on candidate #242): an answer the choice can't use draws the screen again, its top,
        // then why it is asked again, then the one copy of its choices; never the choices once more below the answer
        [Test]
        public void D191_AnInvalidNumber_DrawsTheScreenAgain_WithWhyItIsAskedAgain_AndOneCopyOfTheChoices()
        {
            SenderFiles();
            var Terminal = new MenuTerminal(Script(IntoExport, new object[] { L("99"), P("Email.yaml: included"), P(W.BackToExportAndImport) }, OutToExit)) { Redraws = true };

            Assert.That(Run(Terminal, Sender), Is.Zero);
            List<List<(string Kind, string Text)>> Drawn = Terminal.ScreensOf(ExportMenu);
            string Why = InteractiveWording.NotAChoice(9);
            Assert.That(Drawn, Has.Count.EqualTo(3), "arriving, the answer it can't use, the valid choice");
            AssertConsecutive(Terminal, ExportMenu);
            AssertExportTop(Drawn[1], "asked again");
            Assert.That(Drawn[1].IndexOf(("out", Why)), Is.InRange(Drawn[1].IndexOf(("heading", W.ExportTitle)), Drawn[1].IndexOf(("heading", ExportMenu))), "why, above the choices");
            Assert.That(Drawn[0].Any(E => E.Text == Why), Is.False, "never said below the answer first");
            Assert.That(Drawn[2].Any(E => E.Text == Why), Is.False, "gone once a choice was taken");
            Assert.That(Terminal.Texts.Count(T => T == Why), Is.EqualTo(1), "said once");
        }

        [Test]
        public void D158_TheSearchFilePart_DrawsItselfAgainPerChoice_AndExportIsEnteredAgainWhole_WhenItsDone()
        {
            SenderFiles();
            File.WriteAllText(Path.Join(Sender, "Zion.yaml"), "displayName: Zion\ncampgroundID: '232445'\n");
            var Terminal = new MenuTerminal(Script(IntoExport, new object[]
            {
                P("Search files: 2 of 2 included"), P("Trip.yaml: included"), P("Zion.yaml: included"), P(W.LeaveAllOut), P(W.Done), P(W.BackToExportAndImport)
            }, OutToExit)) { Redraws = true };

            Assert.That(Run(Terminal, Sender), Is.Zero);
            List<List<(string Kind, string Text)>> Part = Terminal.ScreensOf(W.ChooseSearches);
            Assert.That(Part, Has.Count.EqualTo(4), "arriving, then once for each of the three choices");
            AssertConsecutive(Terminal, W.ChooseSearches);
            foreach (List<(string Kind, string Text)> Screen in Part)
            {
                Assert.That(Screen.Count(E => E == ("heading", W.ChooseSearches)), Is.EqualTo(1));
                Assert.That(Screen.Any(E => E.Text == W.Part(1, 2, 2)), Is.True, "the part's line on each drawing");
            }
            Assert.That(Terminal.MenusOf(W.ChooseSearches)[2], Does.Contain("Trip.yaml: left out").And.Contain("Zion.yaml: left out"));
            // Done: Export entered again, whole (D130 clears on coming back; its top written again with it)
            List<List<(string Kind, string Text)>> Export = Terminal.ScreensOf(ExportMenu);
            Assert.That(Export, Has.Count.EqualTo(2));
            AssertExportTop(Export[1], "Export after the part");
            Assert.That(Terminal.PlacesOf(ExportMenu)[1], Is.EqualTo(Terminal.PlacesOf(W.ChooseSearches)[^1] + 1), "one clear: the part's Done is no drawing of its own");
            Assert.That(Terminal.MenusOf(ExportMenu)[1], Does.Contain("Search files: 0 of 2 included"));
        }

        // Import: the same, with its package's words and what it holds on every drawing, and a refused secret carried
        [Test]
        public void D158_EachImportChoice_DrawsTheWholeScreenAgain_WithThePackagesWords_AndARefusalSaidOnce()
        {
            ReceiverFiles("Here.yaml");
            PackageFile(true, Usual.Append(Entry(TransferEntryKind.Ntfy, "Ntfy.yaml", TransferApplyTestBase.PackageNtfy))
                .Append(TransferTestBase.SmtpSecret()).Append(TransferTestBase.TopicSecret()).ToArray());
            var Terminal = new MenuTerminal(Script(IntoImport, new object[]
            {
                L(Package_), L(PassphraseCanary), P("Email.yaml: included"), P("SECRET the SMTP password: not available"), P("Ntfy.yaml: included"), P(W.BackToExportAndImport)
            }, OutToExit)) { Redraws = true };

            Assert.That(Run(Terminal, Receiver), Is.Zero);
            List<List<(string Kind, string Text)>> Drawn = Terminal.ScreensOf(ImportMenu);
            Assert.That(Drawn, Has.Count.EqualTo(4), "arriving, then once for each of the three choices");
            AssertConsecutive(Terminal, ImportMenu);
            string Holds = F.Holds(3, 1, 2);
            for (int i = 0; i < Drawn.Count; i++)
            {
                List<(string Kind, string Text)> Screen = Drawn[i];
                int Title = Screen.IndexOf(("heading", W.ImportTitle));
                int Menu = Screen.IndexOf(("heading", ImportMenu));
                Assert.That(Title, Is.GreaterThanOrEqualTo(0), i + ": the title");
                Assert.That(Screen.IndexOf(("out", F.ImportExplanation)), Is.InRange(Title, Menu), i + ": the explanation");
                Assert.That(Screen.IndexOf(("heading", W.PackageHeading)), Is.InRange(Title, Menu), i + ": the package's heading");
                Assert.That(Screen.IndexOf(("out", Holds)), Is.InRange(Title, Menu), i + ": what it holds");
                Assert.That(Screen.Count(E => E == ("heading", ImportMenu)), Is.EqualTo(1), i + ": one copy of the menu");
            }
            string Refused = "Info: " + F.ImportSecretNeedsItsFile(TransferSecretKind.SmtpPassword);
            Assert.That(Drawn[2].IndexOf(("out", Refused)), Is.InRange(Drawn[2].IndexOf(("out", Holds)), Drawn[2].IndexOf(("heading", ImportMenu))), "the refusal at the drawing's top");
            Assert.That(Terminal.Texts.Count(T => T == Refused), Is.EqualTo(1), "said once");
            Assert.That(Terminal.MenusOf(ImportMenu)[3], Does.Contain("Email.yaml: left out").And.Contain("Ntfy.yaml: left out"));
            Assert.That(Terminal.ScreensOf(W.Choices).Last(), Does.Not.Contain(("heading", ImportMenu)), "Back: the menu it reaches, entered as always");
            AssertNoCanary(Terminal);
        }
    }
}
