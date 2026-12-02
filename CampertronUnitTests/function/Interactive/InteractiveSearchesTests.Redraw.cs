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
    // and draws it whole (its heading, explanations, the form's messages and the state now, one menu); its first round follows
    // the form as before, the round after a screen of its own ended (Done, Esc) goes on below as before, and so does a round
    // after anything still to be read (a find that matched nothing).
    public partial class InteractiveSearchesTests
    {
        // how often the drawing holds the line Kind/Text
        private static int Count(List<(string Kind, string Text)> Screen, string Kind, string Text) => Screen.Count(E => E == (Kind, Text));

        [Test]
        public void D158_EachDayCheckedOrUnchecked_DrawsTheDaysAgainWhole_OnceEach_AndDoneGoesBackToTheFormBelow()
        {
            Write(Alpha, AlphaText);
            var Terminal = new MenuTerminal(Script(Into("Alpha.yaml"), new object[]
            {
                P("Change Days of the week"), P("Sunday: checked"), P("Monday: checked"), P("Done"), End
            })) { Redraws = true };

            Run(Terminal);
            List<List<(string Kind, string Text)>> Drawn = Terminal.ScreensOf(SW.WeekdaysHeading);
            List<int> Places = Terminal.PlacesOf(SW.WeekdaysHeading);
            Assert.That(Drawn, Has.Count.EqualTo(3), "the first round below the form, then once for each of the two days");
            Assert.That(Drawn[0].Any(E => E.Text.EndsWith(". Change Campsite filters", StringComparison.Ordinal)), Is.True, "the first round follows the form, as before");
            for (int i = 0; i < Drawn.Count; i++)
            {
                Assert.That(Count(Drawn[i], "heading", SW.WeekdaysHeading), Is.EqualTo(2), i + ": the days' heading and their question, once each");
                Assert.That(Count(Drawn[i], "out", SW.WeekdaysNote), Is.EqualTo(1), i + ": the note");
                Assert.That(Count(Drawn[i], "out", W.DaysHow), Is.EqualTo(1), i + ": how to choose");
                if (i > 0)
                {
                    Assert.That(Places[i], Is.EqualTo(Places[i - 1] + 1), i + ": one clear before it");
                    Assert.That(Drawn[i].TakeWhile(E => E != ("heading", SW.WeekdaysHeading)).All(E => E == ("out", string.Empty)), Is.True,
                        i + ": the days from the drawing's top (a heading's empty line before it), no copy of the form above them");
                }
            }
            List<List<string>> Menus = Terminal.MenusOf(SW.WeekdaysHeading);
            Assert.That(Menus[1], Does.Contain("Sunday: not checked" + IW.Changed).And.Contain("Monday: checked"));
            Assert.That(Menus[2], Does.Contain("Sunday: not checked" + IW.Changed).And.Contain("Monday: not checked" + IW.Changed));
            // Done: the form's choices below the last drawing of the days, no clear (the form keeps how it is entered)
            Assert.That(Drawn[^1].Any(E => E.Text.EndsWith(". Change Days of the week", StringComparison.Ordinal)), Is.True, "the form follows below");
            Assert.That(Terminal.Screens.Count, Is.EqualTo(Places[^1] + 1), "nothing cleared after Done");
            Assert.That(Text(Alpha), Is.EqualTo(AlphaText), "nothing saved");
        }

        [Test]
        public void D158_AFiltersValuesAndList_AreDrawnAgainPerChoice_WithTheFormsMessage_AndEachDoneGoesBackBelow()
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
            // the values: their first round below the list, then once for each of the two values
            List<List<(string Kind, string Text)>> Checked = Terminal.ScreensOf(Values);
            List<int> CheckedAt = Terminal.PlacesOf(Values);
            Assert.That(Checked, Has.Count.EqualTo(3));
            Assert.That(CheckedAt[2], Is.EqualTo(CheckedAt[1] + 1).And.EqualTo(CheckedAt[0] + 2));
            for (int i = 1; i < Checked.Count; i++)
            {
                Assert.That(Count(Checked[i], "heading", Values), Is.EqualTo(2), i + ": the values' heading and question, once each");
                Assert.That(Count(Checked[i], "out", W.CheckHow), Is.EqualTo(1), i + ": how to check");
            }
            Assert.That(Terminal.MenusOf(Values)[2], Does.Contain("Tent, 14 campsites, checked").And.Contain("RV, 3 campsites, checked"));
            // Done: the list's round below, no clear; then the value added draws the list again, its form's message at its place
            Assert.That(Checked[^1].Contains(("heading", List)), Is.True, "the list follows the values' Done below");
            List<List<(string Kind, string Text)>> Listed = Terminal.ScreensOf(List);
            List<int> ListedAt = Terminal.PlacesOf(List);
            Assert.That(ListedAt[^1], Is.EqualTo(CheckedAt[^1] + 1), "one clear: for the value added, not for Done");
            List<(string Kind, string Text)> Added = Listed[^1];
            Assert.That(Count(Added, "out", "Info: Added as typed."), Is.EqualTo(1), "the form's message on the list drawn again");
            Assert.That(Count(Added, "heading", List), Is.EqualTo(2));
            Assert.That(Added.Any(E => E.Text == Equipment.CustomHint), Is.False, "the typed value's question is not drawn again");
            Assert.That(Added, Does.Contain(("heading", SW.FiltersHeading)), "the filters follow the list's Done below");
            Assert.That(Terminal.Screens.Count, Is.EqualTo(ListedAt[^1] + 1), "nothing cleared after the Done of the list, the filters or the form");
            Assert.That(Text(Alpha), Is.EqualTo(AlphaText), "nothing saved");
        }

        [Test]
        public void D158_TheCampground_IsDrawnAgainAfterEachChange_WithTheFormsMessage_ButAFindThatMatchedNothingStaysReadable()
        {
            Write(Alpha, AlphaText);
            SearchFileViewModel Oracle_ = Form(Folder).Files.Single(F => F.FileName == "Alpha.yaml");
            string Picker = Oracle_.Campground.AccessibleName;
            Oracle_.Campground.TypedId = "999999";
            Oracle_.Campground.UseTypedIdCommand.Execute(null);
            Assert.That(Oracle_.Campground.HasTypedIdMessage, Is.True, "the oracle refuses the ID");
            string Refused = Oracle_.Campground.TypedIdMessage!;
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
            Assert.That(Drawn, Has.Count.EqualTo(3), "the first round below the form, then once for the campground chosen and once for the ID typed");
            Assert.That(Places[2], Is.EqualTo(Places[1] + 1).And.EqualTo(Places[0] + 2));
            Assert.That(Drawn[1].Any(E => E.Text.StartsWith(IW.Now(string.Empty), StringComparison.Ordinal) && E.Text.Contains("WATCHMAN", StringComparison.Ordinal)), Is.True, "the campground now");
            Assert.That(Drawn[1].Any(E => E.Text.Contains(Refused, StringComparison.Ordinal)), Is.False);
            // the form's refusal on the drawing after it, at its place in the round (once in each round shown, as the form holds it)
            int SecondRound = Drawn[2].Select((E, At) => (E, At)).Where(X => X.E == ("heading", Picker)).Select(X => X.At).ElementAt(2);
            Assert.That(Drawn[2].Take(SecondRound).Count(E => E.Text.Contains(Refused, StringComparison.Ordinal)), Is.EqualTo(1), "the form's refusal, once in the round drawn again");
            // the find that matched nothing said so: the next round goes on below it, on the same drawing
            Assert.That(Count(Drawn[2], "heading", Picker), Is.EqualTo(4), "two rounds on the last drawing: the one after the ID and the one after the find");
            Assert.That(Terminal.Screens.Count, Is.EqualTo(Places[^1] + 1), "nothing cleared after the find or after Done");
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
