using System.Net;
using CampertronLibrary.function.Base;

namespace CampertronWebTests
{
    // TD-66 (D161): the web UI's New search, on the searches pages and in the guided setup, writes the blank search
    // (Yaml.BlankSearchText), and its page shows it empty: no name, campground or people, today's window (DaysOut 0), one
    // night, every day of the week, not enabled, nothing of the example's. Each browser session's form is its own: a second
    // session's New search is blank whatever the first one's form holds. On the real host with the campground data in memory.
    public class NewSearchWebTests
    {
        private static string FileOf(WebTestHost Host, string Name) => Path.Join(Host.Folder, Name);

        private static string? Value(WebPage Page, string Key) => SettingsForm.Element(Page, "f-" + Key)?.Attribute("value")?.Value;

        private static string? Checked(WebPage Page, string Key) => SettingsForm.Element(Page, "f-" + Key)?.Attribute("checked")?.Value;

        // what the example search has, as a page could show it (its campground's ID is also the typed ID's hint, so not here)
        private static readonly string[] ExampleWords = { "Zion", "non-group", "WATCHMAN", "SMALL TENT", "LARGE TENT", "Shade:Yes", "Campfire Allowed", "GROUP TENT ONLY" };

        private static void IsShownBlank(WebPage Page)
        {
            Assert.That((Value(Page, "displayName") ?? string.Empty, Value(Page, "totalHumans") ?? string.Empty, Value(Page, "searchValue"), Value(Page, "consecutiveDays")),
                Is.EqualTo((string.Empty, string.Empty, "0", "1")));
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
            Assert.That(Value(Editor, "totalHumans") ?? string.Empty, Is.Empty);
            Assert.That(Checked(Editor, "autoRun"), Is.Null);
            foreach (string Word in ExampleWords)
            {
                Assert.That(Editor.Text(), Does.Not.Contain(Word), Word);
            }
        }
    }
}
