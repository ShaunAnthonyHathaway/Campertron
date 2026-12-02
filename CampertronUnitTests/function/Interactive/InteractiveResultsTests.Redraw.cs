using RW = CampertronLibrary.function.Forms.ResultsWording;
using W = CampertronLibrary.function.Interactive.Results.InteractiveResultsWording;

namespace CampertronUnitTests.function.Interactive
{
    // PT3's human review, HR-01 (decision D158): Results' choice of search files (each chosen or left out by a number, Select
    // enabled, Select all, Clear selection) is a screen the user changes choice by choice: on a terminal that can, each such choice
    // draws it again whole, its title, then the choice's sentence (carried), then the rest, once. Elsewhere the sentence is said
    // right after the answer, as before.
    public partial class InteractiveResultsTests
    {
        private static object[] ChoicesThenExit() => Script(Into, new object[]
        {
            L("1"), L("2"), L("3"), P(RW.ClearSelectionLabel), P(RW.SelectAllLabel), P(RW.SelectEnabledLabel), P(BackToMain), P("Exit")
        });

        [Test]
        public void D158_EachChoiceOfTheSearchFiles_DrawsResultsAgainWhole_WithItsSentenceAfterTheTitle_OnceEach()
        {
            WriteSearch("Broken.yaml", "Broken", Extra: "searchBy: Nowhere\n");
            WriteSearch("Later.yaml", "Later", AutoRun: false);
            WriteSearch("Trip.yaml", "Trip");
            var Terminal = new MenuTerminal(ChoicesThenExit()) { Redraws = true };

            Assert.That(Run(Terminal), Is.EqualTo(0), Terminal.AllText);
            List<List<(string Kind, string Text)>> Drawn = Terminal.ScreensOf(RW.RunHeading);
            List<int> Places = Terminal.PlacesOf(RW.RunHeading);
            Assert.That(Drawn, Has.Count.EqualTo(7), "arriving, then once for each of the six choices");
            string[] Sentences =
            {
                string.Empty, "Broken.yaml (Broken.yaml) can't be chosen.", "Later (Later.yaml) is chosen.", "Trip (Trip.yaml) is no longer chosen."
            };
            for (int i = 0; i < Drawn.Count; i++)
            {
                List<(string Kind, string Text)> Screen = Drawn[i];
                int Title = Screen.IndexOf(("heading", W.ResultsTitle));
                int Menu = Screen.IndexOf(("heading", RW.RunHeading));
                Assert.That(Title, Is.GreaterThanOrEqualTo(0), i + ": the title");
                Assert.That(Screen.Count(E => E == ("heading", W.ResultsTitle)), Is.EqualTo(1), i + ": one title");
                Assert.That(Screen.Count(E => E == ("heading", RW.RunHeading)), Is.EqualTo(1), i + ": one copy of the choices");
                Assert.That(Screen.IndexOf(("out", W.ResultsNote)), Is.InRange(Title, Menu), i + ": the note");
                if (i > 0)
                {
                    Assert.That(Places[i], Is.EqualTo(Places[i - 1] + 1), i + ": one clear before it");
                }
                if (i is >= 1 and <= 3)
                {
                    int Said = Screen.FindIndex(E => E.Kind == "out" && E.Text.StartsWith(Sentences[i], StringComparison.Ordinal));
                    Assert.That(Said, Is.GreaterThan(Title).And.LessThan(Screen.IndexOf(("out", W.ResultsNote))), i + ": the choice's sentence right after the title");
                }
            }
            foreach (string Sentence in Sentences.Skip(1))
            {
                Assert.That(Terminal.Texts.Count(T => T.StartsWith(Sentence, StringComparison.Ordinal)), Is.EqualTo(1), "said once: " + Sentence);
            }
            Assert.That(Drawn[4], Does.Contain(("out", W.NoneChosen)), "Clear selection's state, now");
            Assert.That(Terminal.Screens[Places[^1] + 1], Does.Not.Contain(("heading", RW.RunHeading)), "Back: the main menu entered as always");
            Assert.That(Requests, Is.Empty, "choosing searches nothing");
        }

        [Test]
        public void D158_OnATerminalThatCantDrawAgain_EachChoicesSentence_FollowsItsAnswer_AsBefore()
        {
            WriteSearch("Broken.yaml", "Broken", Extra: "searchBy: Nowhere\n");
            WriteSearch("Later.yaml", "Later", AutoRun: false);
            WriteSearch("Trip.yaml", "Trip");
            var Terminal = new MenuTerminal(ChoicesThenExit()) { Redraws = false };

            Assert.That(Run(Terminal), Is.EqualTo(0), Terminal.AllText);
            Assert.That(Terminal.ScreensOf(RW.RunHeading), Has.Count.EqualTo(1), "never drawn again");
            foreach (string Sentence in new[] { "Later (Later.yaml) is chosen.", "Trip (Trip.yaml) is no longer chosen." })
            {
                int Said = Terminal.Texts.IndexOf(Sentence);
                Assert.That(Terminal.Written[Said - 1].Kind, Is.EqualTo("prompt"), "right after its answer: " + Sentence);
                Assert.That(Terminal.Written.Skip(Said + 1).Take(2), Is.EqualTo(new[] { ("out", string.Empty), ("heading", W.ResultsTitle) }), "then the next round, as before: " + Sentence);
            }
        }
    }
}
