using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.RecDotOrg.data;
using CampertronUnitTests.function.Base;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace CampertronUnitTests.function.Forms
{
    // New search's one creation (TD-66, v0.4.0's phase 23b), at the shared form layer's level, the way every host reaches it:
    // SearchFiles.Create, the searches form's New search (the desktop GUI's Searches tab, the web UI's searches pages and the
    // interactive console's Searches menu) and the guided setup's (GuidedSetupFlow.NewSearch, all three guided setups). The
    // characterization of 45bb3b0 (K01 to K08): one creation for every entry point, written at once once a name is accepted
    // (D44, ER-14), create-only, never before; Revert and Reload return to the file written; Save As keeps its source's values;
    // the explicit example stays the Zion example. Temporary folders only; no network, no database.
    public class NewSearchTests : ConfigEditTestBase
    {
        private const string Campground = "232447";

        // a user's search with a value in every setting New search writes, none of them the example's
        private const string UserSearch = "displayName: Lake trip\nautoRun: true\ncampgroundID: '232447'\ntotalHumans: 4\nsearchBy: MonthsOut\nsearchValue: 3\n" +
            "searchValueDates: []\nshowMonday: false\nshowTuesday: false\nshowWednesday: false\nshowThursday: false\nshowFriday: true\nshowSaturday: true\nshowSunday: false\n" +
            "filterMatching: Contains\nincludeEquipment:\n- RV\nexcludeEquipment: []\nincludeSites:\n- '012'\nexcludeSites: []\nincludeAttributes: []\nexcludeAttributes: []\n" +
            "includeCampsiteType: []\nexcludeCampsiteType: []\nconsecutiveDays: 2\nstayAtOneCampsite: true\n";

        private string In(string Name) => Path.Join(Folder, Name);

        private SearchesViewModel Form()
        {
            var Entries = new List<CampgroundPickerEntry> { new CampgroundPickerEntry(new CampgroundChoice(Campground, "UPPER PINES", "YOSEMITE VALLEY", "CA"), "Yosemite National Park") };
            var Searches = new SearchesViewModel(Folder, () => Now, () => Entries,
                () => new FilterChoiceSource(Id => CampgroundFilterChoices.None(Id), () => "db", Job => Job(), Job => { Job(); return Task.CompletedTask; }));
            Searches.Show();
            return Searches;
        }

        private static string Serialized(CampertronConfig Search) =>
            new SerializerBuilder().WithNamingConvention(CamelCaseNamingConvention.Instance).Build().Serialize(Search);

        private SearchFileViewModel Open(SearchesViewModel Searches, string FileName)
        {
            Searches.SelectedFile = Searches.Files.Single(F => F.FileName == FileName);
            return Searches.SelectedFile;
        }

        // K01: every entry point of the library writes the shared creation's bytes, in either place's words
        [Test]
        public void EveryEntryPoint_WritesTheSharedCreationsBytes()
        {
            Assert.That(SearchFiles.Create(Folder, "Shared tab", out _).Succeeded, Is.True);
            Assert.That(SearchFiles.Create(Folder, "Shared menu", out _, SearchPlace.Menu).Succeeded, Is.True);
            SearchesViewModel Tab = Form();
            Tab.NewSearchName = "Form tab";
            Tab.NewSearch();
            SearchesViewModel Menu = Form();
            Menu.UseSearchPlace(SearchPlace.Menu);
            Menu.NewSearchName = "Form menu";
            Menu.NewSearchCommand.Execute(null);
            SearchesViewModel Guided = Form();
            Guided.NewSearchName = "Guided";
            Assert.That(GuidedSetupFlow.NewSearch(Guided).CreatedFile, Is.EqualTo("Guided.yaml"));

            string Expected = Text(In("Shared tab.yaml"));
            foreach (string Name in new[] { "Shared menu.yaml", "Form tab.yaml", "Form menu.yaml", "Guided.yaml" })
            {
                Assert.That(Text(In(Name)), Is.EqualTo(Expected), Name);
            }
        }

        // K02: TD-66's defect as found on 45bb3b0: a new search is the example search with only autoRun false
        [Test]
        public void ANewSearch_AsFound_IsTheExampleSearch_NotEnabled()
        {
            Assert.That(SearchFiles.Create(Folder, "Trip", out _).Succeeded, Is.True);

            CampertronConfig Sample = Yaml.SearchSampleConfig();
            Sample.AutoRun = false;
            Assert.That(Text(In("Trip.yaml")), Is.EqualTo(Serialized(Sample)));
        }

        // K03: nothing is written until a name is accepted, by the form or by the guided setup
        [TestCase("")]
        [TestCase(" leading space")]
        [TestCase("../outside")]
        [TestCase("General")]
        [TestCase("trip.yml")]
        public void NothingIsWritten_UntilANameIsAccepted(string Name)
        {
            SearchesViewModel Searches = Form();
            Searches.NewSearchName = Name;
            Searches.NewSearch();
            Assert.That(Searches.NewSearchIsError, Is.True);
            Searches.NewSearchName = Name;
            Assert.That(GuidedSetupFlow.NewSearch(Searches).CreatedFile, Is.Null);

            Assert.That(Directory.GetFileSystemEntries(Folder), Is.Empty);
            Assert.That(File.Exists(Path.Join(Path.GetDirectoryName(Folder)!, "outside.yaml")), Is.False);
        }

        // K04: once a name is accepted the file is written at once, before any Save, create-only, with no backup or temporary
        // file and a new file's default permissions
        [Test]
        public void ANewSearch_IsWrittenAtOnce_CreateOnly_WithoutABackupOrTemporaryFile()
        {
            SearchesViewModel Searches = Form();
            Searches.NewSearchName = "Trip";
            Searches.NewSearch();

            Assert.That(Searches.NewSearchIsError, Is.False, Searches.NewSearchMessage);
            Assert.That(Files(), Is.EqualTo(new[] { "Trip.yaml" }), "written at once: no backup, no temporary file");
            Assert.That(Searches.SelectedFile?.FileName, Is.EqualTo("Trip.yaml"), "its form opens");
            Assert.That(Searches.SelectedFile!.IsDirty, Is.False, "nothing to save: the form shows the file");
            string Written = Text(In("Trip.yaml"));

            foreach (string Again in new[] { "Trip", "trip", "Trip.yaml" })
            {
                Searches.NewSearchName = Again;
                Searches.NewSearch();
                Assert.That(Searches.NewSearchIsError, Is.True, Again);
                Assert.That(Searches.NewSearchMessage, Does.EndWith("Nothing was written."), Again);
            }
            Assert.That(Files(), Is.EqualTo(new[] { "Trip.yaml" }));
            Assert.That(Text(In("Trip.yaml")), Is.EqualTo(Written), "never written over");
            if (!OperatingSystem.IsWindows())
            {
                string Probe = Path.Join(Folder, "probe.txt");
                File.WriteAllText(Probe, string.Empty);
                Assert.That(File.GetUnixFileMode(In("Trip.yaml")), Is.EqualTo(File.GetUnixFileMode(Probe)), "a new file's default permissions");
                File.Delete(Probe);
            }
        }

        // K05: Revert returns an edited new search to the file written, and Reload and another form read that file
        [Test]
        public void RevertAndReload_ReturnToTheFileWritten()
        {
            SearchesViewModel Searches = Form();
            Searches.NewSearchName = "Trip";
            Searches.NewSearch();
            SearchFileViewModel Trip = Searches.SelectedFile!;
            string Written = Text(In("Trip.yaml"));
            (string, string, string, string) Shown = (Trip.DisplayName.Text, Trip.TotalHumans.Text, Trip.SearchValue.Text, Trip.ConsecutiveDays.Text);

            Trip.DisplayName.Text = "Edited";
            Trip.TotalHumans.Text = "6";
            Trip.SearchValue.Text = "12";
            Assert.That(Trip.IsDirty, Is.True);
            Trip.RevertCommand.Execute(null);
            Assert.That((Trip.DisplayName.Text, Trip.TotalHumans.Text, Trip.SearchValue.Text, Trip.ConsecutiveDays.Text), Is.EqualTo(Shown));
            Assert.That(Trip.IsDirty, Is.False);

            Trip.ReloadCommand.Execute(null);
            Assert.That((Trip.DisplayName.Text, Trip.TotalHumans.Text, Trip.SearchValue.Text, Trip.ConsecutiveDays.Text), Is.EqualTo(Shown));
            SearchFileViewModel Again = Open(Form(), "Trip.yaml");
            Assert.That((Again.DisplayName.Text, Again.TotalHumans.Text, Again.SearchValue.Text, Again.ConsecutiveDays.Text), Is.EqualTo(Shown));
            Assert.That(Text(In("Trip.yaml")), Is.EqualTo(Written), "nothing written");
        }

        // K06: Save As writes its source's values, never the new search's
        [Test]
        public void SaveAs_KeepsItsSourcesValues()
        {
            Write(In("Lake.yaml"), UserSearch);
            SearchesViewModel Searches = Form();
            Open(Searches, "Lake.yaml");
            Searches.SaveAsName = "Lake copy";
            Searches.SaveAs();

            Assert.That(Searches.SaveAsIsError, Is.False, Searches.SaveAsMessage);
            Assert.That(Text(In("Lake copy.yaml")), Is.EqualTo(UserSearch));
            Assert.That(Text(In("Lake.yaml")), Is.EqualTo(UserSearch));
        }

        // K07: the explicit example (the console's ZionConfig.yaml, ER-15) is the Zion example, enabled
        [Test]
        public void TheExplicitExample_IsTheZionExample_Enabled()
        {
            CampertronConfig Written = Yaml.CampertronConfigGenerateSampleConfig(Folder);
            CampertronConfig Loaded = Yaml.LoadSettingsFile<CampertronConfig>(In("ZionConfig.yaml"));

            Assert.That(Text(In("ZionConfig.yaml")), Is.EqualTo(Serialized(Yaml.SearchSampleConfig())));
            foreach (CampertronConfig C in new[] { Written, Loaded, Yaml.SearchSampleConfig() })
            {
                Assert.That((C.DisplayName, C.AutoRun, C.CampgroundID, C.TotalHumans, C.SearchBy, C.SearchValue, C.ConsecutiveDays, C.FilterMatching, C.StayAtOneCampsite),
                    Is.EqualTo(("Zion non-group tent friendly sites", true, "232445", (int?)2, SearchTypes.DaysOut, 7, 1, (FilterMatchMode?)FilterMatchMode.Exact, false)));
                Assert.That(C.IncludeEquipment, Is.EqualTo(new[] { "Tent", "SMALL TENT", "LARGE TENT OVER 9X12`" }));
                Assert.That(C.IncludeAttributes, Is.EqualTo(new[] { "Shade:Yes", "Campfire Allowed:Yes" }));
                Assert.That(C.ExcludeCampsiteType, Is.EqualTo(new[] { "GROUP TENT ONLY AREA NONELECTRIC" }));
            }
        }

        // K08: a new search after the example and another search are edited (unsaved) is the shared creation's bytes; their
        // edits stay theirs and their files are unchanged
        [Test]
        public void ANewSearch_AfterTheExampleAndAnotherSearchAreEdited_IsTheSharedCreationsBytes()
        {
            Yaml.CampertronConfigGenerateSampleConfig(Folder);
            Write(In("Lake.yaml"), UserSearch);
            string Example = Text(In("ZionConfig.yaml"));
            SearchesViewModel Searches = Form();
            SearchFileViewModel Zion = Open(Searches, "ZionConfig.yaml");
            Zion.DisplayName.Text = "Edited example";
            SearchFileViewModel Lake = Open(Searches, "Lake.yaml");
            Lake.TotalHumans.Text = "9";

            Searches.NewSearchName = "After";
            Searches.NewSearch();

            string Oracle = In("oracle");
            Directory.CreateDirectory(Oracle);
            Assert.That(SearchFiles.Create(Oracle, "After", out _).Succeeded, Is.True);
            Assert.That(Text(In("After.yaml")), Is.EqualTo(Text(Path.Join(Oracle, "After.yaml"))));
            Assert.That((Zion.IsDirty, Zion.DisplayName.Text, Lake.IsDirty, Lake.TotalHumans.Text), Is.EqualTo((true, "Edited example", true, "9")), "their edits stay theirs");
            Assert.That((Text(In("ZionConfig.yaml")), Text(In("Lake.yaml"))), Is.EqualTo((Example, UserSearch)), "their files are unchanged");
        }
    }
}
