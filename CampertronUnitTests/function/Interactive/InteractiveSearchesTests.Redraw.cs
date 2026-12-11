using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Interactive;
using IW = CampertronLibrary.function.Interactive.Settings.InteractiveSettingsWording;
using SW = CampertronLibrary.function.Forms.SearchesWording;
using W = CampertronLibrary.function.Interactive.Searches.InteractiveSearchesWording;

namespace CampertronUnitTests.function.Interactive
{
    // PT3's human review, HR-01 (decision D158): the search form's screens of choices (the days of the week, the campsite
    // filters' lists and their values, the campground) wrote one more copy of themselves below the last after every choice, and
    // were never cleared. Now, on a terminal that can draw a screen again, each choice that stays on such a screen clears it once
    // and draws it whole (its heading, explanations, the form's messages and the state now, one menu). Since D191 (the
    // maintainer's finding on candidate #242) so does every other round: the first (it replaces the form's choices), the round
    // after a screen of its own ended (Done, Esc: the screen above drawn again) and a round after anything still to be read (a
    // find that matched nothing: kept on the round drawn again, right before its question).
    public partial class InteractiveSearchesTests
    {
        // how often the drawing holds the line Kind/Text
        private static int Count(List<(string Kind, string Text)> Screen, string Kind, string Text) => Screen.Count(E => E == (Kind, Text));

        [Test]
        public void D191_EachRoundOfTheDays_IsDrawnWhole_OnceEach_AndDoneDrawsTheFormAgain()
        {
            Write(Alpha, AlphaText);
            var Terminal = new MenuTerminal(Script(Into("Alpha.yaml"), new object[]
            {
                P("Change Days of the week"), P("Sunday: checked"), P("Monday: checked"), P("Done"), End
            })) { Redraws = true };

            Run(Terminal);
            List<List<(string Kind, string Text)>> Drawn = Terminal.ScreensOf(SW.WeekdaysHeading);
            List<int> Places = Terminal.PlacesOf(SW.WeekdaysHeading);
            Assert.That(Drawn, Has.Count.EqualTo(3), "the first round on a drawing of its own, then once for each of the two days");
            Assert.That(Drawn[0].Any(E => E.Text.EndsWith(". Change Campsite filters", StringComparison.Ordinal)), Is.False, "no copy of the form's choices above the days");
            for (int i = 0; i < Drawn.Count; i++)
            {
                Assert.That(Count(Drawn[i], "heading", SW.WeekdaysHeading), Is.EqualTo(2), i + ": the days' heading and their question, once each");
                Assert.That(Count(Drawn[i], "out", SW.WeekdaysNote), Is.EqualTo(1), i + ": the note");
                Assert.That(Count(Drawn[i], "out", W.DaysHow), Is.EqualTo(1), i + ": how to choose");
                Assert.That(Places[i], Is.EqualTo(Places[0] + i), i + ": one clear before it");
                Assert.That(Drawn[i].TakeWhile(E => E != ("heading", SW.WeekdaysHeading)).All(E => E == ("out", string.Empty)), Is.True,
                    i + ": the days from the drawing's top (a heading's empty line before it), no copy of the form above them");
            }
            List<List<string>> Menus = Terminal.MenusOf(SW.WeekdaysHeading);
            Assert.That(Menus[1], Does.Contain("Sunday: not checked" + IW.Changed).And.Contain("Monday: checked"));
            Assert.That(Menus[2], Does.Contain("Sunday: not checked" + IW.Changed).And.Contain("Monday: not checked" + IW.Changed));
            // Done: the form drawn again, on a drawing of its own
            Assert.That(Terminal.Screens.Count, Is.EqualTo(Places[^1] + 2), "one clear after Done");
            Assert.That(Terminal.Screens[^1].Any(E => E.Text.EndsWith(". Change Days of the week", StringComparison.Ordinal)), Is.True, "the form's choices");
            Assert.That(Terminal.Screens[^1].Contains(("heading", SW.WeekdaysHeading)), Is.False, "no copy of the days with them");
            Assert.That(Text(Alpha), Is.EqualTo(AlphaText), "nothing saved");
        }

        [Test]
        public void D191_AFiltersValuesAndList_AreDrawnWholePerRound_WithTheFormsMessage_AndEachDoneDrawsTheScreenAbove()
        {
            Write(Alpha, AlphaText);
            FilterSelectorField Equipment = Form(Folder).Files.Single(F => F.FileName == "Alpha.yaml").IncludeEquipment;
            string Values = Equipment.ListName;
            string List = Equipment.AccessibleName;
            var Terminal = new MenuTerminal(Script(Into("Alpha.yaml"), new object[]
            {
                P("Change Campsite filters"), P("Change Include equipment (includeEquipment)"),
                P(W.CheckValues), P("Tent, 14 campsites, not checked"), P("RV, 3 campsites, not checked"), P("Done"),
                P("Add the value to includeEquipment"), L("Kayak"),
                P("Done"), P("Done"), End
            })) { Redraws = true };

            Run(Terminal);
            // the values: their first round on a drawing of its own, then once for each of the two values
            List<List<(string Kind, string Text)>> Checked = Terminal.ScreensOf(Values);
            List<int> CheckedAt = Terminal.PlacesOf(Values);
            Assert.That(Checked, Has.Count.EqualTo(3));
            Assert.That(CheckedAt[2], Is.EqualTo(CheckedAt[1] + 1).And.EqualTo(CheckedAt[0] + 2));
            for (int i = 0; i < Checked.Count; i++)
            {
                Assert.That(Count(Checked[i], "heading", Values), Is.EqualTo(2), i + ": the values' heading and question, once each");
                Assert.That(Count(Checked[i], "out", W.CheckHow), Is.EqualTo(1), i + ": how to check");
                Assert.That(Checked[i].Contains(("heading", List)), Is.False, i + ": no copy of the list with them");
            }
            Assert.That(Terminal.MenusOf(Values)[2], Does.Contain("Tent, 14 campsites, checked").And.Contain("RV, 3 campsites, checked"));
            // Done: the list drawn again; then the value added draws it again, its form's message at its place
            List<List<(string Kind, string Text)>> Listed = Terminal.ScreensOf(List);
            List<int> ListedAt = Terminal.PlacesOf(List);
            Assert.That(ListedAt.TakeLast(2), Is.EqualTo(new[] { CheckedAt[^1] + 1, CheckedAt[^1] + 2 }), "one clear for Done, one for the value added");
            List<(string Kind, string Text)> Added = Listed[^1];
            Assert.That(Count(Added, "out", "Info: Added as typed."), Is.EqualTo(1), "the form's message on the list drawn again");
            Assert.That(Count(Added, "heading", List), Is.EqualTo(2));
            Assert.That(Added.Any(E => E.Text == Equipment.CustomHint), Is.False, "the typed value's question is not drawn again");
            Assert.That(Added.Contains(("heading", SW.FiltersHeading)), Is.False, "no copy of the filters below the list");
            // the list's Done: the filters drawn again; their Done: the form drawn again
            List<List<(string Kind, string Text)>> All = Terminal.Screens;
            Assert.That(All, Has.Count.EqualTo(ListedAt[^1] + 3), "one clear for each Done");
            Assert.That(All[^2].Contains(("heading", SW.FiltersHeading)) && !All[^2].Contains(("heading", List)), Is.True, "the filters alone");
            Assert.That(All[^1].Any(E => E.Text.EndsWith(". Change Campsite filters", StringComparison.Ordinal)) && !All[^1].Contains(("heading", SW.FiltersHeading)), Is.True, "the form alone");
            Assert.That(Text(Alpha), Is.EqualTo(AlphaText), "nothing saved");
        }

        [Test]
        public void D191_TheCampground_IsDrawnWholePerRound_WithTheFormsMessage_AndAFindThatMatchedNothingStaysOnIt()
        {
            Write(Alpha, AlphaText);
            SearchFileViewModel Oracle_ = Form(Folder).Files.Single(F => F.FileName == "Alpha.yaml");
            string Picker = Oracle_.Campground.AccessibleName;
            Oracle_.Campground.TypedId = "999999";
            Oracle_.Campground.UseTypedIdCommand.Execute(null);
            Assert.That(Oracle_.Campground.HasTypedIdMessage, Is.True, "the oracle refuses the ID");
            string Refused = Oracle_.Campground.TypedIdMessage!;
            Oracle_.Campground.FilterText = "nothing like it";
            string NoMatch = Oracle_.Campground.MatchSummary;
            var Terminal = new MenuTerminal(Script(Into("Alpha.yaml"), new object[]
            {
                P("Change Campground (campgroundID)"), P("Find a campground"), L("zion"), P(Watchman.AccessibleName),
                P("Or enter a campground ID"), L("999999"),
                P("Find a campground"), L("nothing like it"),
                P("Done"), End
            })) { Redraws = true };

            Run(Terminal);
            List<List<(string Kind, string Text)>> Drawn = Terminal.ScreensOf(Picker);
            List<int> Places = Terminal.PlacesOf(Picker);
            Assert.That(Drawn, Has.Count.EqualTo(4), "the first round, then once for the campground chosen, once for the ID typed and once for the find that matched nothing");
            for (int i = 0; i < Drawn.Count; i++)
            {
                Assert.That(Places[i], Is.EqualTo(Places[0] + i), i + ": one clear before it");
                Assert.That(Count(Drawn[i], "heading", Picker), Is.EqualTo(2), i + ": one round: the heading and its question");
            }
            Assert.That(Drawn[1].Any(E => E.Text.StartsWith(IW.Now(string.Empty), StringComparison.Ordinal) && E.Text.Contains("WATCHMAN", StringComparison.Ordinal)), Is.True, "the campground now");
            Assert.That(Drawn[1].Any(E => E.Text.Contains(Refused, StringComparison.Ordinal)), Is.False);
            // the form's refusal on the drawing after it, at its place in the round (once, as the form holds it)
            Assert.That(Drawn[2].Count(E => E.Text.Contains(Refused, StringComparison.Ordinal)), Is.EqualTo(1), "the form's refusal, once in the round drawn again");
            // the find that matched nothing: what it said kept on the round drawn again, right before its question
            List<(string Kind, string Text)> Last = Drawn[3];
            int Question = Last.LastIndexOf(("heading", Picker));
            Assert.That(Last.IndexOf(("out", NoMatch)), Is.EqualTo(Question - 2), "the find's words right before the question (its heading's empty line between)");
            Assert.That(Last.Count(E => E.Text == NoMatch), Is.EqualTo(1), "said once on it");
            Assert.That(Terminal.Screens.Count, Is.EqualTo(Places[^1] + 2), "Done: the form drawn again");
            Assert.That(Text(Alpha), Is.EqualTo(AlphaText), "nothing saved");
        }

        // a terminal that can't draw a screen again: the days go on below each other as before, never cleared
        [TestCase(true)]
        [TestCase(false)]
        public void D158_OnATerminalThatCantDrawAgain_TheDaysGoOnBelow_AsBefore(bool CanClear)
        {
            Write(Alpha, AlphaText);
            var Terminal = new MenuTerminal(Script(Into("Alpha.yaml"), new object[]
            {
                P("Change Days of the week"), P("Sunday: checked"), P("Monday: checked"), P("Done"), End
            })) { CanClear = CanClear, Redraws = false };

            Run(Terminal);
            List<List<(string Kind, string Text)>> Drawn = Terminal.ScreensOf(SW.WeekdaysHeading);
            Assert.That(Drawn, Has.Count.EqualTo(1));
            Assert.That(Count(Drawn[0], "heading", SW.WeekdaysHeading), Is.EqualTo(6), "three rounds below each other");
        }
    }
}
