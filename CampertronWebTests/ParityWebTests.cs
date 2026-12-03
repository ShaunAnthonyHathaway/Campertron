using System.Net;
using System.Xml.Linq;
using CampertronParity;

namespace CampertronWebTests
{
    // v0.4.0's phase 24: the pairwise parity suite in the web UI. Every step of ParityScenarios through the real host's pages,
    // as a browser's forms send them (the page's own fields, its revision and token, one button at a time): the file as another
    // interface left it, the same entries, and the file, its backup and the form's sentence that ParityGolden writes out, which
    // the interactive console and the desktop GUI must leave too (ParityConsoleTests, ParityDesktopTests). No page shows the SMTP
    // password; the topic is shown only on the Ntfy.yaml page. Nothing is sent, searched or started.
    public class ParityWebTests
    {
        private static string PathOf(ParityStep Step) => Step.IsSearch ? "/searches/" + Step.File : "/settings/" + Step.File.Substring(0, Step.File.Length - ".yaml".Length).ToLowerInvariant();

        private static List<(string Name, string Value)> Fields(ParityStep Step, WebPage Page, string Action) =>
            Step.IsSearch ? SearchForm.Fields(Page, Action) : SettingsForm.Fields(Page, Action);

        private static void Set(List<(string Name, string Value)> Fields, string Name, string? Value)
        {
            Fields.RemoveAll(F => F.Name == Name);
            if (Value != null)
            {
                //before the button, as a form sends them
                Fields.Insert(Fields.Count - 1, (Name, Value));
            }
        }

        // the position of a choice on the page: the radio button whose label starts with the value's name
        private static string ChoiceIndex(WebPage Page, string Key, string Value)
        {
            string Prefix = "f-" + Key + "-";
            XElement Label = Page.Xml().Descendants("label").Single(L => ((string?)L.Attribute("for") ?? "").StartsWith(Prefix, StringComparison.Ordinal)
                && (L.Value.Trim() == Value || L.Value.Trim().StartsWith(Value + ":", StringComparison.Ordinal)));
            return ((string)Label.Attribute("for")!).Substring(Prefix.Length);
        }

        // the web UI with the campground every interface's test data holds, in memory
        private static Task<WebTestHost> Start() => SearchesPageTests.Start(Configure: Settings => Settings.Campgrounds = () => SearchesPageTests.Campgrounds()
            .Append(new CampgroundPickerEntry(new CampgroundChoice(ParityScenarios.CampgroundId, ParityScenarios.CampgroundName, "ALPHAVILLE", "UT"), "Fixture Recreation Area One")).ToList());

        private static IEnumerable<string> Steps => ParityScenarios.Steps.Select(S => S.Name);

        [TestCaseSource(nameof(Steps))]
        public async Task TheWebUI_LeavesTheFileItsBackupAndTheFormsSentence_AsEveryInterfaceDoes(string Name)
        {
            ParityStep Step = ParityScenarios.Steps.Single(S => S.Name == Name);
            await using WebTestHost Host = await Start();
            string Target = Path.Join(Host.Folder, Step.File);
            File.WriteAllText(Path.Join(Host.Folder, "General.yaml"), ParityScenarios.GeneralBefore);
            if (Step.Before != null)
            {
                File.WriteAllText(Target, Step.Before);
            }
            using Browser Owner = await Host.SignedIn();
            string Address = PathOf(Step);
            WebPage Page = await Owner.Get(Address);
            Assert.That(Page.Status, Is.EqualTo(HttpStatusCode.OK));
            var Pages = new List<WebPage> { Page };

            //the entries typed so far, sent with the next button (a list's Add and the campground's Use are buttons of their own)
            var Typed = new List<(string Name, string? Value)>();
            async Task Press(string Action)
            {
                List<(string Name, string Value)> Sent = Fields(Step, Page, Action);
                foreach ((string Key, string? Value) in Typed)
                {
                    Set(Sent, Key, Value);
                }
                Typed.Clear();
                Page = await Owner.Post(Address, Sent.ToArray());
                Assert.That(Page.Status, Is.EqualTo(HttpStatusCode.OK), Action);
                Pages.Add(Page);
            }
            if (Step.External != null)
            {
                File.WriteAllText(Target, Step.External);
                await Press("reload");
            }
            foreach (ParityEdit Edit in Step.Edits)
            {
                switch (Edit.Kind)
                {
                    case ParityKind.Text:
                        Typed.Add(("f." + Edit.Key, Edit.Value));
                        break;
                    case ParityKind.Secret:
                        Typed.Add(("secret." + Edit.Key, Edit.Value));
                        break;
                    case ParityKind.Check:
                        //a check box that is not checked sends nothing
                        Typed.Add(("f." + Edit.Key, Edit.Value == "true" ? "true" : null));
                        break;
                    case ParityKind.Choice:
                        Typed.Add(("f." + Edit.Key, ChoiceIndex(Page, Edit.Key, Edit.Value)));
                        break;
                    case ParityKind.AddRow:
                        await Press("row-add." + Edit.Key);
                        int Rows = int.Parse(Fields(Step, Page, "save").Single(F => F.Name == "rows." + Edit.Key).Value, System.Globalization.CultureInfo.InvariantCulture);
                        Typed.Add(("f." + Edit.Key + "." + (Rows - 1).ToString(System.Globalization.CultureInfo.InvariantCulture), Edit.Value));
                        break;
                    case ParityKind.Campground:
                        Typed.Add(("campground.id", Edit.Value));
                        await Press("use-campground-id");
                        break;
                }
            }
            await Press(Step.Action switch { ParityAction.Create => "create", ParityAction.Revert => "revert", _ => "save" });

            Assert.That(File.ReadAllText(Target), Is.EqualTo(Step.After), "the file");
            Assert.That(File.Exists(Target + ".bak") ? File.ReadAllText(Target + ".bak") : null, Is.EqualTo(Step.Backup), "its backup");
            Assert.That(Page.Text(), Does.Contain(Step.Status), "the form's sentence");
            if (Step.Action == ParityAction.Refused)
            {
                Assert.That(Page.Text(), Does.Contain(ParityGolden.Refused), "the web UI's Save is answered by the form");
            }
            foreach (WebPage Shown in Pages)
            {
                Assert.That(Shown.Body.Contains(ParityScenarios.FirstPassword, StringComparison.Ordinal) || Shown.Body.Contains(ParityScenarios.SecondPassword, StringComparison.Ordinal), Is.False,
                    "a page held the SMTP password (not repeated here)");
                if (Step.File != "Ntfy.yaml")
                {
                    Assert.That(Shown.Body.Contains(ParityScenarios.FirstTopic, StringComparison.Ordinal) || Shown.Body.Contains(ParityScenarios.SecondTopic, StringComparison.Ordinal), Is.False);
                }
            }
            Assert.That(File.Exists(Path.Join(Host.Folder, "Camp.History")), Is.False, "no monitoring's history");
        }

        // a search file with a setting this version does not know: the page offers no entry and no Save, says why in the form's
        // words, and leaves the file as it is
        [Test]
        public async Task ASearchFileWithAnUnknownSetting_IsNotEditedByTheWebUI_WhichSaysWhy()
        {
            await using WebTestHost Host = await Start();
            string Target = Path.Join(Host.Folder, ParityScenarios.SearchFile);
            File.WriteAllText(Path.Join(Host.Folder, "General.yaml"), ParityScenarios.GeneralBefore);
            File.WriteAllText(Target, ParityScenarios.UnknownKeySearch);
            using Browser Owner = await Host.SignedIn();
            WebPage Page = await Owner.Get("/searches/" + ParityScenarios.SearchFile);

            Assert.That(Page.Text(), Does.Contain(ParityGolden.UnknownKeyState).And.Contain(ParityGolden.UnknownKeyNotice.Substring("Error: ".Length)));
            List<(string Name, string Value)> Sent = SearchForm.Fields(Page, "save");
            Assert.That(Sent.Where(F => F.Name.StartsWith("f.", StringComparison.Ordinal)), Is.Empty, "no entry can be sent");
            Sent.Insert(0, ("f.totalHumans", "9"));
            WebPage After = await Owner.Post("/searches/" + ParityScenarios.SearchFile, Sent.ToArray());
            Assert.That(After.Status, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(File.ReadAllText(Target), Is.EqualTo(ParityScenarios.UnknownKeySearch), "a forged entry and Save change nothing");
            Assert.That(File.Exists(Target + ".bak"), Is.False);
        }
    }
}
