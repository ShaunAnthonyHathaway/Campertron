using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.RecDotOrg.data;
using CampertronLibrary.function.RecDotOrg.search;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronUnitTests.function.Base;
using CampertronUnitTests.function.Transfer;

namespace CampertronUnitTests.function.Forms
{
    // TD-84 (D177; v0.5.0's candidate #217, the maintainer's personal test): a new blank search had no number of people
    // (totalHumans empty, D161), and a search without one finds no campsite, so a new search saved with its campground and
    // dates only found nothing. Since D177 the one shared factory (Yaml.BlankSearchConfig) gives a new search one person,
    // which every host's New search and guided setup write (the desktop GUI, the web UI and the interactive console all
    // reach it through SearchFiles.Create and the shared form). These tests hold that at the shared form layer's level:
    // the factory, the form's People before any edit, a save that leaves People untouched, Revert and Reload, the guided
    // setup, Export and Import, the example kept apart, the other neutral values unchanged; and they write down, without
    // changing it, how a file's own totalHumans that is missing, empty, 0 or below is shown and read (D177 decides nothing
    // about it, and nothing rewrites such a file). Temporary folders only; no network, no database.
    public class NewSearchPeopleDefaultTests : ConfigEditTestBase
    {
        private const string Campground = "232447";

        private string In(string Name) => Path.Join(Folder, Name);

        private SearchesViewModel Form()
        {
            var Entries = new List<CampgroundPickerEntry> { new CampgroundPickerEntry(new CampgroundChoice(Campground, "UPPER PINES", "YOSEMITE VALLEY", "CA"), "Yosemite National Park") };
            var Searches = new SearchesViewModel(Folder, () => Now, () => Entries,
                () => new FilterChoiceSource(Id => CampgroundFilterChoices.None(Id), () => "db", Job => Job(), Job => { Job(); return Task.CompletedTask; }));
            Searches.Show();
            return Searches;
        }

        private SearchFileViewModel Open(SearchesViewModel Searches, string FileName)
        {
            Searches.SelectedFile = Searches.Files.Single(F => F.FileName == FileName);
            return Searches.SelectedFile;
        }

        private static void Choose(CampgroundSettingField Field)
        {
            Field.FilterText = "upper";
            Field.SelectMatch(Campground);
            Field.UseSelected();
        }

        private SearchFileViewModel NewSearch(SearchesViewModel Searches, string Name)
        {
            Searches.NewSearchName = Name;
            Searches.NewSearch();
            Assert.That(Searches.SelectedFile?.FileName, Is.EqualTo(Name + ".yaml"), Searches.NewSearchMessage);
            return Searches.SelectedFile!;
        }

        // NP01: the shared factory gives a new search one person, in the object, its text and the file a creation writes
        [Test]
        public void TheSharedFactory_GivesANewSearchOnePerson()
        {
            Assert.That(Yaml.BlankSearchConfig().TotalHumans, Is.EqualTo(1));
            Assert.That(Yaml.BlankSearchText().Replace("\r\n", "\n"), Does.Contain("\ncampgroundID:\ntotalHumans: 1\nsearchBy: DaysOut\n"));
            Assert.That(Yaml.LoadSettingsText<CampertronConfig>(Yaml.BlankSearchText())!.TotalHumans, Is.EqualTo(1));
            Assert.That(SearchFiles.Create(Folder, "Trip", out _).Succeeded, Is.True);
            Assert.That(Text(In("Trip.yaml")), Is.EqualTo(Yaml.BlankSearchText()));
            Assert.That(Yaml.LoadSettingsFile<CampertronConfig>(In("Trip.yaml")).TotalHumans, Is.EqualTo(1));
            //each one a new instance: a change to one is not the next one's
            CampertronConfig Changed = Yaml.BlankSearchConfig();
            Changed.TotalHumans = 6;
            Assert.That(Yaml.BlankSearchConfig().TotalHumans, Is.EqualTo(1));
        }

        // NP02: every entry point's new search shows People 1 before any edit, unchanged (nothing to save), with no warning on it
        [Test]
        public void EveryEntryPoint_ShowsOnePerson_BeforeAnyEdit()
        {
            SearchFileViewModel Tab = NewSearch(Form(), "Form tab");
            SearchesViewModel MenuForm = Form();
            MenuForm.UseSearchPlace(SearchPlace.Menu);
            SearchFileViewModel Menu = NewSearch(MenuForm, "Form menu");
            SearchesViewModel GuidedForm = Form();
            GuidedForm.NewSearchName = "Guided";
            Assert.That(GuidedSetupFlow.NewSearch(GuidedForm).CreatedFile, Is.EqualTo("Guided.yaml"));
            Assert.That(SearchFiles.Create(Folder, "Shared", out _, SearchPlace.Menu).Succeeded, Is.True);
            SearchFileViewModel Shared = Open(Form(), "Shared.yaml");

            foreach ((string Where, SearchFileViewModel File) in new[] { ("tab", Tab), ("menu", Menu), ("guided", GuidedForm.SelectedFile!), ("shared", Shared) })
            {
                Assert.That(File.TotalHumans.Text, Is.EqualTo("1"), Where);
                Assert.That((File.IsDirty, File.TotalHumans.IsChanged, File.TotalHumans.IsError), Is.EqualTo((false, false, false)), Where);
                Assert.That(Text(In(File.FileName)), Is.EqualTo(Yaml.BlankSearchText()), Where);
            }
        }

        // NP03: the exact defect (TD-84): a new search given its name, campground and dates, People never touched, saves
        // totalHumans: 1 (the creation's line, kept by the save's text edit) and loads as one person
        [Test]
        public void ANewSearch_SavedWithoutTouchingPeople_KeepsTotalHumansOne()
        {
            SearchFileViewModel Trip = NewSearch(Form(), "Trip");
            Trip.DisplayName.Text = "Lake trip";
            Choose(Trip.Campground);
            Trip.SearchValue.Text = "30";
            Assert.That(Trip.TotalHumans.Text, Is.EqualTo("1"));
            Assert.That(Trip.CanSave, Is.True, Trip.StatusText);
            Trip.SaveCommand.Execute(null);
            Assert.That(Trip.IsDirty, Is.False, Trip.StatusText);

            string Saved = Text(In("Trip.yaml")).Replace("\r\n", "\n");
            Assert.That(Saved, Does.StartWith("displayName: Lake trip\nautoRun: false\ncampgroundID: " + Campground + "\ntotalHumans: 1\nsearchBy: DaysOut\nsearchValue: 30\n"));
            CampertronConfig Loaded = Yaml.LoadSettingsFile<CampertronConfig>(In("Trip.yaml"));
            Assert.That((Loaded.DisplayName, Loaded.CampgroundID, Loaded.TotalHumans, Loaded.SearchValue), Is.EqualTo(("Lake trip", Campground, (int?)1, 30)));
            Assert.That(ConfigValidation.ValidateSearch(Saved, "Trip.yaml", Now).Select(D => D.Code), Does.Not.Contain(ConfigCode.TotalHumansMissing));
            Assert.That(Trip.TotalHumans.Text, Is.EqualTo("1"), "the form after the save");
        }

        // NP04: Revert and Reload give People 1 back after it was changed or emptied, and another form reads 1 from the file
        [Test]
        public void RevertAndReload_KeepOnePerson()
        {
            SearchesViewModel Searches = Form();
            SearchFileViewModel Trip = NewSearch(Searches, "Trip");
            string Written = Text(In("Trip.yaml"));

            Trip.TotalHumans.Text = "6";
            Assert.That((Trip.IsDirty, Trip.TotalHumans.IsChanged), Is.EqualTo((true, true)));
            Trip.RevertCommand.Execute(null);
            Assert.That((Trip.TotalHumans.Text, Trip.IsDirty), Is.EqualTo(("1", false)));

            Trip.TotalHumans.Text = string.Empty;
            Assert.That(Trip.IsDirty, Is.True, "emptying it is a change");
            Trip.RevertCommand.Execute(null);
            Assert.That((Trip.TotalHumans.Text, Trip.IsDirty), Is.EqualTo(("1", false)));

            Trip.ReloadCommand.Execute(null);
            Assert.That(Trip.TotalHumans.Text, Is.EqualTo("1"));
            Assert.That(Open(Form(), "Trip.yaml").TotalHumans.Text, Is.EqualTo("1"), "another form (another session or interface) over the file");
            Assert.That(Text(In("Trip.yaml")), Is.EqualTo(Written), "Revert and Reload write nothing");

            //saved with another edit, then reloaded: still one person
            Trip.SearchValue.Text = "14";
            Trip.SaveCommand.Execute(null);
            Assert.That(Trip.IsDirty, Is.False, Trip.StatusText);
            Trip.ReloadCommand.Execute(null);
            Assert.That(Trip.TotalHumans.Text, Is.EqualTo("1"));
            Assert.That(Yaml.LoadSettingsFile<CampertronConfig>(In("Trip.yaml")).TotalHumans, Is.EqualTo(1));
        }

        // NP05: a user's own number of people is theirs: typed, saved and reloaded as typed, and Revert returns to it
        [Test]
        public void AUsersOwnNumberOfPeople_IsSavedAsTyped()
        {
            SearchFileViewModel Trip = NewSearch(Form(), "Trip");
            Trip.TotalHumans.Text = "4";
            Trip.SaveCommand.Execute(null);
            Assert.That(Trip.IsDirty, Is.False, Trip.StatusText);
            Assert.That(Text(In("Trip.yaml")), Does.Contain("totalHumans: 4\n").And.Not.Contain("totalHumans: 1\n"));
            Trip.TotalHumans.Text = "1";
            Trip.RevertCommand.Execute(null);
            Assert.That(Trip.TotalHumans.Text, Is.EqualTo("4"));
            Assert.That(Open(Form(), "Trip.yaml").TotalHumans.Text, Is.EqualTo("4"));
        }

        // NP06: the guided setup's New search shows People 1, and its step saves one person when the user adds only the
        // campground, the window and Enabled (autoRun): ready for the monitoring
        [Test]
        public void TheGuidedSetupsNewSearch_ShowsOnePerson_AndSavesIt()
        {
            SearchesViewModel Searches = Form();
            Searches.NewSearchName = "Guided";
            Assert.That(GuidedSetupFlow.NewSearch(Searches).CreatedFile, Is.EqualTo("Guided.yaml"));
            SearchFileViewModel Guided = Searches.SelectedFile!;
            Assert.That(Guided.TotalHumans.Text, Is.EqualTo("1"));
            Choose(Guided.Campground);
            Guided.SearchValue.Text = "14";
            Guided.AutoRun.IsChecked = true;
            Guided.SaveCommand.Execute(null);
            Assert.That(Guided.IsDirty, Is.False, Guided.StatusText);

            CampertronConfig Saved = Yaml.LoadSettingsFile<CampertronConfig>(In("Guided.yaml"));
            Assert.That((Saved.CampgroundID, Saved.SearchValue, Saved.TotalHumans, Saved.AutoRun), Is.EqualTo((Campground, 14, (int?)1, true)));
            Assert.That(GuidedSetupStatus.Read(Folder, Now).SearchReady, Is.True, "an enabled search the monitoring can check");
        }

        // NP07: the example stays the Zion example with its own two people, and none of its values reaches a new search
        [Test]
        public void TheExample_KeepsItsValues_AndNoneReachesANewSearch()
        {
            Yaml.CampertronConfigGenerateSampleConfig(Folder);
            string Example = Text(In("ZionConfig.yaml"));
            SearchFileViewModel After = NewSearch(Form(), "After");

            CampertronConfig Zion = Yaml.LoadSettingsFile<CampertronConfig>(In("ZionConfig.yaml"));
            Assert.That((Zion.CampgroundID, Zion.TotalHumans, Zion.AutoRun), Is.EqualTo(("232445", (int?)2, true)));
            Assert.That(Yaml.SearchSampleConfig().TotalHumans, Is.EqualTo(2));
            Assert.That(Text(In("ZionConfig.yaml")), Is.EqualTo(Example), "the example is not written by New search");
            Assert.That(Text(In("After.yaml")), Is.EqualTo(Yaml.BlankSearchText()));
            Assert.That(After.TotalHumans.Text, Is.EqualTo("1"));
            foreach (string Value in new[] { "232445", "Zion", "totalHumans: 2", "searchValue: 7", "Tent", "Shade", "Campfire", "GROUP", "non-group" })
            {
                Assert.That(Text(In("After.yaml")), Does.Not.Contain(Value), Value);
            }
        }

        // NP08: the blank search's other neutral values are D161's, unchanged but its window (D178: DaysOut 1, TD-85)
        [Test]
        public void TheBlankSearchsOtherValues_AreUnchanged()
        {
            CampertronConfig C = Yaml.LoadSettingsText<CampertronConfig>(Yaml.BlankSearchText())!;
            Assert.That((C.DisplayName, C.AutoRun, C.CampgroundID, C.SearchBy, C.SearchValue, C.ConsecutiveDays, C.StayAtOneCampsite, C.FilterMatching),
                Is.EqualTo(((string?)null, false, (string?)null, SearchTypes.DaysOut, 1, 1, false, (FilterMatchMode?)FilterMatchMode.Exact)));
            Assert.That(new[] { C.ShowMonday, C.ShowTuesday, C.ShowWednesday, C.ShowThursday, C.ShowFriday, C.ShowSaturday, C.ShowSunday }, Has.All.True);
            foreach (List<string>? List in new[] { C.SearchValueDates, C.IncludeEquipment, C.ExcludeEquipment, C.IncludeSites, C.ExcludeSites, C.IncludeAttributes,
                C.ExcludeAttributes, C.IncludeCampsiteType, C.ExcludeCampsiteType })
            {
                Assert.That(List, Is.Not.Null.And.Empty);
            }
            //its warnings: what is still missing (a name, a campground); no longer the people, nor since D178 a window
            Assert.That(ConfigValidation.ValidateSearch(Yaml.BlankSearchText(), "Trip.yaml", Now).Where(D => D.Severity == ConfigSeverity.Warning).Select(D => D.Code),
                Is.EquivalentTo(new[] { ConfigCode.DisplayNameMissing, ConfigCode.CampgroundIdMissing }));
        }

        // NP09: a file's own totalHumans, written by a user or an older Campertron, is shown and read as written: missing or
        // empty is no number (shown empty), 0 and below are shown as they are, each still warned as before; opening, reading,
        // Reload, Revert, planning a run and the validation write nothing to it (D177 changes no existing file's meaning)
        [TestCase("Missing.yaml", null, "", null, true)]
        [TestCase("Empty.yaml", "totalHumans:", "", null, true)]
        [TestCase("Zero.yaml", "totalHumans: 0", "0", 0, true)]
        [TestCase("Negative.yaml", "totalHumans: -2", "-2", -2, true)]
        [TestCase("One.yaml", "totalHumans: 1", "1", 1, false)]
        [TestCase("Three.yaml", "totalHumans: 3", "3", 3, false)]
        public void AFilesOwnPeople_AreShownAndReadAsWritten_AndTheFileIsNeverRewritten(string FileName, string? PeopleLine, string Shown, int? Read, bool Warned)
        {
            string Written = "displayName: Kept\nautoRun: false\ncampgroundID: '" + Campground + "'\n" + (PeopleLine == null ? string.Empty : PeopleLine + "\n") +
                "searchBy: DaysOut\nsearchValue: 7\nconsecutiveDays: 1\n";
            Write(In(FileName), Written);
            DateTime Before = File.GetLastWriteTimeUtc(In(FileName));

            Assert.That(Yaml.LoadSettingsFile<CampertronConfig>(In(FileName)).TotalHumans, Is.EqualTo(Read));
            Assert.That(ConfigValidation.ValidateSearch(Written, FileName, Now).Any(D => D.Code == ConfigCode.TotalHumansMissing), Is.EqualTo(Warned));
            SearchesViewModel Searches = Form();
            SearchFileViewModel File_ = Open(Searches, FileName);
            Assert.That((File_.TotalHumans.Text, File_.IsDirty), Is.EqualTo((Shown, false)), "shown as written, nothing to save");
            File_.ReloadCommand.Execute(null);
            File_.TotalHumans.Text = "5";
            File_.RevertCommand.Execute(null);
            Assert.That(File_.TotalHumans.Text, Is.EqualTo(Shown));
            Assert.That(Open(Form(), FileName).TotalHumans.Text, Is.EqualTo(Shown));
            Assert.That(CampsiteSearch.LoadEntry(Folder, FileName, Now).Search?.TotalHumans, Is.EqualTo(Read), "a run reads it as written");
            //a New search beside it changes nothing of it
            NewSearch(Searches, "Beside");

            Assert.That(Text(In(FileName)), Is.EqualTo(Written), "never rewritten");
            Assert.That(File.GetLastWriteTimeUtc(In(FileName)), Is.EqualTo(Before));
            Assert.That(File.Exists(In(FileName + ".bak")), Is.False);
        }

        // NP10: Export and Import carry a new search's one person and a file's missing people each as written, byte for byte
        [Test]
        public void ExportAndImport_KeepANewSearchsOnePerson_AndAFilesMissingPeople()
        {
            string Sender = Path.Join(Folder, "sender");
            string Receiver = Path.Join(Folder, "receiver");
            Directory.CreateDirectory(Sender);
            Directory.CreateDirectory(Receiver);
            Assert.That(SearchFiles.Create(Sender, "Blank", out _).Succeeded, Is.True);
            const string Old = "displayName: Old\nautoRun: false\ncampgroundID: '232447'\nsearchBy: DaysOut\nsearchValue: 7\n";
            File.WriteAllText(Path.Join(Sender, "Old.yaml"), Old);

            TransferExportResult Exported = TransferExport.Build(Sender, new TransferExportSelection { Searches = new[] { "Blank.yaml", "Old.yaml" } }, null, "0.5.0");
            Assert.That(Exported.Failure, Is.Null);
            TransferReadResult ReadBack = TransferPackageReader.Open(Exported.Package!);
            Assert.That(ReadBack.Package, Is.Not.Null, ReadBack.ToString());
            TransferPreview Preview = TransferImport.Preview(Receiver, ReadBack.Package!);
            TransferApplyResult Applied = TransferApply.Apply(Preview, Preview.Revision, TransferApplyTestBase.Idle);
            Assert.That(Applied.Applied, Is.True, Applied.Message);

            Assert.That(File.ReadAllText(Path.Join(Receiver, "Blank.yaml")), Is.EqualTo(Yaml.BlankSearchText()));
            Assert.That(Yaml.LoadSettingsFile<CampertronConfig>(Path.Join(Receiver, "Blank.yaml")).TotalHumans, Is.EqualTo(1));
            Assert.That(File.ReadAllText(Path.Join(Receiver, "Old.yaml")), Is.EqualTo(Old), "a file without people stays without: nothing added on the way");
            Assert.That(Yaml.LoadSettingsFile<CampertronConfig>(Path.Join(Receiver, "Old.yaml")).TotalHumans, Is.Null);
        }
    }
}
