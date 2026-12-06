using System.Net;
using CampertronLibrary.function.Base;

namespace CampertronWebTests
{
    // TD-66 (D161): the web UI's New search, on the searches pages and in the guided setup, writes the blank search
    // (Yaml.BlankSearchText), and its page shows it empty: no name or campground, one night, every day of the week, not
    // enabled, nothing of the example's; since D177 (TD-84) one person in its People field; since D178 (TD-85; before,
    // DaysOut 0, today only) DaysOut 1, its first choice checked and 1 in its field. Each browser session's form is its own: a
    // second session's New search is blank whatever the first one's form holds. On the real host with the campground data in memory.
    public class NewSearchWebTests
    {
        private static string FileOf(WebTestHost Host, string Name) => Path.Join(Host.Folder, Name);

        private static string? Value(WebPage Page, string Key) => SettingsForm.Element(Page, "f-" + Key)?.Attribute("value")?.Value;

        private static string? Checked(WebPage Page, string Key) => SettingsForm.Element(Page, "f-" + Key)?.Attribute("checked")?.Value;

        // what the example search has, as a page could show it (its campground's ID is also the typed ID's hint, so not here)
        private static readonly string[] ExampleWords = { "Zion", "non-group", "WATCHMAN", "SMALL TENT", "LARGE TENT", "Shade:Yes", "Campfire Allowed", "GROUP TENT ONLY" };

        private const string TodayOnly = "today is never matched";

        private static void IsShownBlank(WebPage Page)
        {
            Assert.That((Value(Page, "displayName") ?? string.Empty, Value(Page, "totalHumans") ?? string.Empty, Value(Page, "searchValue"), Value(Page, "consecutiveDays")),
                Is.EqualTo((string.Empty, "1", "1", "1")));
            Assert.That(Checked(Page, "searchBy-0"), Is.EqualTo("checked"), "DaysOut, the first of searchBy's choices");
            Assert.That(Page.Text(), Does.Not.Contain(TodayOnly), "no today-only warning (D178)");
            Assert.That(Checked(Page, "autoRun"), Is.Null, "not enabled");
            foreach (string Word in ExampleWords)
            {
                Assert.That(Page.Text(), Does.Not.Contain(Word), Word);
            }
        }

        // NW01: the searches page's New search: the blank search, its page empty; a second session's is blank too, whatever
        // the first session's form holds
        [Test]
        public async Task TheSearchesPagesNewSearch_WritesTheBlankSearch_InEverySession()
        {
            await using WebTestHost Host = await SearchesPageTests.Start();
            using Browser One = await Host.SignedIn();
            WebPage Page = await One.Get("/searches");
            WebPage Created = await One.Post("/searches?handler=create", SearchForm.Fields(Page, "create", ("new.name", "Web trip")).ToArray());
            Assert.That(Created.Location, Is.EqualTo("/searches/Web%20trip.yaml"));
            Assert.That(File.ReadAllText(FileOf(Host, "Web trip.yaml")), Is.EqualTo(Yaml.BlankSearchText()));
            WebPage Editor = await One.Get(Created.Location!);
            IsShownBlank(Editor);
            Assert.That(Checked(Editor, "showMonday"), Is.EqualTo("checked"), "every day of the week");
            Assert.That(Checked(Editor, "stayAtOneCampsite"), Is.Null, "across campsites");

            //the first session's form holds an edit, not saved (Check changes keeps it in the session's form)
            WebPage Edited = await One.Post(Created.Location!, SearchForm.Fields(Editor, "check", ("f.displayName", "Unsaved name"), ("f.totalHumans", "7")).ToArray());
            Assert.That(Edited.Status, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(File.ReadAllText(FileOf(Host, "Web trip.yaml")), Is.EqualTo(Yaml.BlankSearchText()), "nothing saved");

            using Browser Two = await Host.SignedIn();
            WebPage Other = await Two.Get("/searches");
            WebPage Second = await Two.Post("/searches?handler=create", SearchForm.Fields(Other, "create", ("new.name", "Second trip")).ToArray());
            Assert.That(Second.Location, Is.EqualTo("/searches/Second%20trip.yaml"));
            Assert.That(File.ReadAllText(FileOf(Host, "Second trip.yaml")), Is.EqualTo(Yaml.BlankSearchText()));
            IsShownBlank(await Two.Get(Second.Location!));

            //and the first session's own next New search
            WebPage Third = await One.Post("/searches?handler=create", SearchForm.Fields(await One.Get("/searches"), "create", ("new.name", "Third trip")).ToArray());
            Assert.That(Third.Location, Is.EqualTo("/searches/Third%20trip.yaml"));
            Assert.That(File.ReadAllText(FileOf(Host, "Third trip.yaml")), Is.EqualTo(Yaml.BlankSearchText()));
        }

        // NW02: the guided setup's New search: the blank search, its guided page empty
        [Test]
        public async Task TheGuidedSetupsNewSearch_WritesTheBlankSearch()
        {
            await using WebTestHost Host = await GuidedSetupPageTests.Start();
            File.WriteAllText(FileOf(Host, "Email.yaml"), GuidedSetupPageTests.ValidEmail("an-unused-password"));
            using Browser Owner = await Host.SignedIn();
            const string List = "/guided-setup/email/search";
            WebPage Page = await Owner.Get(List);
            WebPage Created = await Owner.Post(List + "?handler=create", GuidedForm.Fields(Page, List, null, ("new.name", "Guided trip")).ToArray());
            Assert.That(Created.Location, Is.EqualTo("/guided-setup/email/search/Guided%20trip.yaml"));
            Assert.That(File.ReadAllText(FileOf(Host, "Guided trip.yaml")), Is.EqualTo(Yaml.BlankSearchText()));
            WebPage Editor = await Owner.Get(Created.Location!);
            Assert.That(SettingsForm.Element(Editor, "created")!.Value, Does.Contain("a blank search").And.Not.Contain("example"));
            Assert.That(Value(Editor, "totalHumans"), Is.EqualTo("1"), "one person (D177)");
            Assert.That((Value(Editor, "searchValue"), Checked(Editor, "searchBy-0")), Is.EqualTo(("1", "checked")), "DaysOut 1 (D178)");
            Assert.That(Editor.Text(), Does.Not.Contain(TodayOnly));
            Assert.That(Checked(Editor, "autoRun"), Is.Null);
            foreach (string Word in ExampleWords)
            {
                Assert.That(Editor.Text(), Does.Not.Contain(Word), Word);
            }

            //TD-84 (D177): its step given a campground and Enabled (autoRun) only, People untouched, saves one person and is ready
            WebPage Used = await Owner.Post(Created.Location!, GuidedForm.Fields(Editor, Created.Location!, "use-campground-id", ("campground.id", SearchesPageTests.Campground)).ToArray());
            WebPage Ready = await Owner.Post(Created.Location!, GuidedForm.Fields(Used, Created.Location!, "continue", ("f.autoRun", "true")).ToArray());
            Assert.That(Ready.Location, Is.EqualTo("/guided-setup/email/turn-on"), "saved and on to the last step");
            string Saved = File.ReadAllText(FileOf(Host, "Guided trip.yaml"));
            Assert.That(Saved, Does.Contain("\ntotalHumans: 1\n").And.Contain("\nautoRun: true\n").And.Contain("campgroundID: " + SearchesPageTests.Campground + "\n"));
            Assert.That(Saved, Does.Contain("\nsearchBy: DaysOut\nsearchValue: 1\n"), "its window untouched: DaysOut 1 (D178)");
            Assert.That(Yaml.LoadSettingsText<CampertronConfig>(Saved).TotalHumans, Is.EqualTo(1));
        }

        // NW03 (TD-84, D177): the searches page's New search shows People 1 before any edit; Save with People untouched
        // writes totalHumans: 1; a change reverted, Reload from disk and the page opened again in another session show 1
        [Test]
        public async Task TheSearchesPagesNewSearch_ShowsOnePerson_SavesItUntouched_AndRevertAndReloadKeepIt()
        {
            await using WebTestHost Host = await SearchesPageTests.Start();
            using Browser One = await Host.SignedIn();
            WebPage Created = await One.Post("/searches?handler=create", SearchForm.Fields(await One.Get("/searches"), "create", ("new.name", "Web trip")).ToArray());
            string Address = Created.Location!;
            WebPage Editor = await One.Get(Address);
            Assert.That(Value(Editor, "totalHumans"), Is.EqualTo("1"), "before any edit");

            WebPage AfterSave = await One.Post(Address, SearchForm.Fields(Editor, "save", ("f.displayName", "Web trip")).ToArray());
            Assert.That(AfterSave.Status, Is.AnyOf(HttpStatusCode.OK, HttpStatusCode.SeeOther, HttpStatusCode.Redirect));
            string Saved = File.ReadAllText(FileOf(Host, "Web trip.yaml"));
            Assert.That(Saved, Is.EqualTo(Yaml.BlankSearchText().Replace("displayName:\n", "displayName: Web trip\n")), "only the name changed; totalHumans: 1 as created");
            Assert.That(Yaml.LoadSettingsText<CampertronConfig>(Saved).TotalHumans, Is.EqualTo(1));

            WebPage Shown = await One.Get(Address);
            Assert.That(Value(Shown, "totalHumans"), Is.EqualTo("1"), "after the save");
            WebPage Changed = await One.Post(Address, SearchForm.Fields(Shown, "check", ("f.totalHumans", "6")).ToArray());
            Assert.That(Value(Changed, "totalHumans"), Is.EqualTo("6"));
            WebPage Reverted = await One.Post(Address, SearchForm.Fields(Changed, "revert").ToArray());
            Assert.That(Value(Reverted, "totalHumans"), Is.EqualTo("1"), "after Revert changes");
            WebPage Reloaded = await One.Post(Address, SearchForm.Fields(Reverted, "reload").ToArray());
            Assert.That(Value(Reloaded.Location == null ? Reloaded : await One.Get(Reloaded.Location), "totalHumans"), Is.EqualTo("1"), "after Reload from disk");
            using Browser Two = await Host.SignedIn();
            Assert.That(Value(await Two.Get(Address), "totalHumans"), Is.EqualTo("1"), "another session");
            Assert.That(File.ReadAllText(FileOf(Host, "Web trip.yaml")), Is.EqualTo(Saved), "Revert and Reload write nothing");
        }

        // NW04 (TD-85, D178): the searches page's New search shows DaysOut checked and 1 before any edit, without the
        // today-only warning; Save with the window untouched writes searchValue: 1; a change to 0 (then warned, as any file's
        // 0) reverted, Reload from disk and the page opened again in another session show 1
        [Test]
        public async Task TheSearchesPagesNewSearch_ShowsDaysOutOne_SavesItUntouched_AndRevertAndReloadKeepIt()
        {
            await using WebTestHost Host = await SearchesPageTests.Start();
            using Browser One = await Host.SignedIn();
            WebPage Created = await One.Post("/searches?handler=create", SearchForm.Fields(await One.Get("/searches"), "create", ("new.name", "Web trip")).ToArray());
            string Address = Created.Location!;
            WebPage Editor = await One.Get(Address);
            Assert.That((Value(Editor, "searchValue"), Checked(Editor, "searchBy-0")), Is.EqualTo(("1", "checked")), "before any edit");
            Assert.That(Editor.Text(), Does.Not.Contain(TodayOnly));

            await One.Post(Address, SearchForm.Fields(Editor, "save", ("f.displayName", "Web trip")).ToArray());
            string Saved = File.ReadAllText(FileOf(Host, "Web trip.yaml"));
            Assert.That(Saved, Is.EqualTo(Yaml.BlankSearchText().Replace("displayName:\n", "displayName: Web trip\n")), "only the name changed; searchValue: 1 as created");
            Assert.That(Saved.Replace("\r\n", "\n"), Does.Contain("\nsearchBy: DaysOut\nsearchValue: 1\n"));
            Assert.That(Yaml.LoadSettingsText<CampertronConfig>(Saved).SearchValue, Is.EqualTo(1));

            WebPage Shown = await One.Get(Address);
            Assert.That(Value(Shown, "searchValue"), Is.EqualTo("1"), "after the save");
            WebPage Changed = await One.Post(Address, SearchForm.Fields(Shown, "check", ("f.searchValue", "0")).ToArray());
            Assert.That(Value(Changed, "searchValue"), Is.EqualTo("0"));
            Assert.That(Changed.Text(), Does.Contain(TodayOnly), "a user's own 0 is warned, as before");
            WebPage Reverted = await One.Post(Address, SearchForm.Fields(Changed, "revert").ToArray());
            Assert.That(Value(Reverted, "searchValue"), Is.EqualTo("1"), "after Revert changes");
            WebPage Reloaded = await One.Post(Address, SearchForm.Fields(Reverted, "reload").ToArray());
            WebPage AfterReload = Reloaded.Location == null ? Reloaded : await One.Get(Reloaded.Location);
            Assert.That((Value(AfterReload, "searchValue"), Checked(AfterReload, "searchBy-0")), Is.EqualTo(("1", "checked")), "after Reload from disk");
            using Browser Two = await Host.SignedIn();
            Assert.That(Value(await Two.Get(Address), "searchValue"), Is.EqualTo("1"), "another session");
            Assert.That(File.ReadAllText(FileOf(Host, "Web trip.yaml")), Is.EqualTo(Saved), "Revert and Reload write nothing");
        }
    }
}
