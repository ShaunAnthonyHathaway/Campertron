using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.RecDotOrg.data;
using CampertronLibrary.function.RecDotOrg.search;
using CampertronUnitTests.function.Base;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace CampertronUnitTests.function.Forms
{
    // New search's one creation (TD-66, v0.4.0's phase 23b), at the shared form layer's level, the way every host reaches it:
    // SearchFiles.Create, the searches form's New search (the desktop GUI's Searches tab, the web UI's searches pages and the
    // interactive console's Searches menu) and the guided setup's (GuidedSetupFlow.NewSearch, all three guided setups). The
    // characterization of 45bb3b0 (NK01 to NK08): one creation for every entry point, written at once once a name is accepted
    // (D44, ER-14), create-only, never before; Revert and Reload return to the file written; Save As keeps its source's values;
    // the explicit example stays the Zion example. Since the correction (D161; NB01 to NB17) a new search is the blank search
    // (Yaml.BlankSearchConfig), in every entry point: only the neutral values a search file needs, a new instance with its
    // own lists every time, its campground null (never '', TD-59), its warnings saying what is missing and nothing stopping
    // its save, skipped by a run without a request, never checked by the monitoring while it is not enabled. Temporary
    // folders only; no network, no database.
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

        // NK01: every entry point of the library writes the shared creation's bytes, in either place's words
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

        // NK02, inverted by the correction (TD-66's defect as found on 45bb3b0 was the example search with only autoRun false):
        // a new search is the blank search, with no value of the example's
        [Test]
        public void ANewSearch_IsTheBlankSearch_NotTheExample()
        {
            Assert.That(SearchFiles.Create(Folder, "Trip", out _).Succeeded, Is.True);

            string Written = Text(In("Trip.yaml"));
            Assert.That(Written, Is.EqualTo(Yaml.BlankSearchText()));
            Assert.That(Serialized(Yaml.LoadSettingsText<CampertronConfig>(Written)), Is.EqualTo(Serialized(Yaml.BlankSearchConfig())), "the blank search's values exactly");
            CampertronConfig Sample = Yaml.SearchSampleConfig();
            Sample.AutoRun = false;
            Assert.That(Written, Is.Not.EqualTo(Serialized(Sample)));
            NoExampleValue(Written);
        }

        // NK03: nothing is written until a name is accepted, by the form or by the guided setup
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

        // NK04: once a name is accepted the file is written at once, before any Save, create-only, with no backup or temporary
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

        // NK05: Revert returns an edited new search to the file written, and Reload and another form read that file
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

        // NK06: Save As writes its source's values, never the new search's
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

        // NK07: the explicit example (the console's ZionConfig.yaml, ER-15) is the Zion example, enabled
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

        // NK08: a new search after the example and another search are edited (unsaved) is the shared creation's bytes; their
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
        // ---- the blank search (TD-66's correction, D161) ----

        // every value the example search has, in the forms a file can hold it: none is in a new search
        private static readonly string[] ExampleValues =
        {
            "232445", "Zion", "non-group", "Tent", "TENT", "Shade", "Campfire", "GROUP", "searchValue: 7", "totalHumans: 2", "9X12"
        };

        private static void Choose(CampgroundSettingField Field)
        {
            Field.FilterText = "upper";
            Field.SelectMatch(Campground);
            Field.UseSelected();
        }

        private static void NoExampleValue(string Written)
        {
            foreach (string Value in ExampleValues)
            {
                Assert.That(Written, Does.Not.Contain(Value), Value);
            }
        }

        private static void IsBlank(CampertronConfig C, string Where)
        {
            Assert.That((C.DisplayName, C.AutoRun, C.CampgroundID, C.TotalHumans, C.SearchBy, C.SearchValue, C.ConsecutiveDays, C.FilterMatching, C.StayAtOneCampsite),
                Is.EqualTo(((string?)null, false, (string?)null, (int?)1, SearchTypes.DaysOut, 1, 1, (FilterMatchMode?)FilterMatchMode.Exact, false)), Where);
            Assert.That(new[] { C.ShowMonday, C.ShowTuesday, C.ShowWednesday, C.ShowThursday, C.ShowFriday, C.ShowSaturday, C.ShowSunday }, Has.All.True, Where + ": every day of the week");
            foreach (List<string>? List in new[] { C.SearchValueDates, C.IncludeEquipment, C.ExcludeEquipment, C.IncludeSites, C.ExcludeSites, C.IncludeAttributes,
                C.ExcludeAttributes, C.IncludeCampsiteType, C.ExcludeCampsiteType })
            {
                Assert.That(List, Is.Not.Null.And.Empty, Where + ": an empty list");
            }
        }

        // NB01: the blank search's values, as built and as a new file loads, are the neutral ones only
        [Test]
        public void TheBlankSearch_HasOnlyTheNeutralValues()
        {
            IsBlank(Yaml.BlankSearchConfig(), "built");
            Assert.That(SearchFiles.Create(Folder, "Trip", out _).Succeeded, Is.True);
            IsBlank(Yaml.LoadSettingsFile<CampertronConfig>(In("Trip.yaml")), "loaded");
        }

        // NB02: its text is fixed, the serializer's with an empty value as its key and colon alone, and its campground and name
        // load as null (never ''); its people are one person (D177, TD-84; before, empty and null)
        [Test]
        public void TheBlankSearchsText_IsFixed_AndItsCampgroundIsNull()
        {
            const string Expected = "displayName:\nautoRun: false\ncampgroundID:\ntotalHumans: 1\nsearchBy: DaysOut\nsearchValue: 1\nsearchValueDates: []\n" +
                "showMonday: true\nshowTuesday: true\nshowWednesday: true\nshowThursday: true\nshowFriday: true\nshowSaturday: true\nshowSunday: true\n" +
                "filterMatching: Exact\nincludeEquipment: []\nexcludeEquipment: []\nincludeSites: []\nexcludeSites: []\nincludeAttributes: []\n" +
                "excludeAttributes: []\nincludeCampsiteType: []\nexcludeCampsiteType: []\nconsecutiveDays: 1\nstayAtOneCampsite: false\n";
            Assert.That(Yaml.BlankSearchText().Replace("\r\n", "\n"), Is.EqualTo(Expected));
            string Once = Yaml.BlankSearchText();
            string Again = Yaml.BlankSearchText();
            Assert.That(Again, Is.EqualTo(Once), "the same bytes every time");
            CampertronConfig Loaded = Yaml.LoadSettingsText<CampertronConfig>(Yaml.BlankSearchText());
            Assert.That(Loaded.CampgroundID, Is.Null, "null, which a search skips; never '' (TD-59)");
            Assert.That((Loaded.TotalHumans, Loaded.DisplayName), Is.EqualTo(((int?)1, (string?)null)));
        }

        // NB03: every setting of a search file is one the blank search decides: a new one must be decided here first
        [Test]
        public void EverySettingOfASearchFile_HasItsBlankValueDecided()
        {
            string[] Settings = typeof(CampertronConfig).GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
                .Where(P => P.CanWrite && P.GetSetMethod() != null).Select(P => P.Name).OrderBy(N => N, StringComparer.Ordinal).ToArray();
            Assert.That(Settings, Is.EqualTo(new[]
            {
                "AutoRun", "CampgroundID", "ConsecutiveDays", "DisplayName", "ExcludeAttributes", "ExcludeCampsiteType", "ExcludeEquipment", "ExcludeSites",
                "FilterMatching", "IncludeAttributes", "IncludeCampsiteType", "IncludeEquipment", "IncludeSites", "SearchBy", "SearchValue", "SearchValueDates",
                "ShowFriday", "ShowMonday", "ShowSaturday", "ShowSunday", "ShowThursday", "ShowTuesday", "ShowWednesday", "StayAtOneCampsite", "TotalHumans"
            }.OrderBy(N => N, StringComparer.Ordinal)), "IsBlank checks each of these");
            var Keys = new YamlDotNet.Serialization.DeserializerBuilder().Build().Deserialize<Dictionary<string, object?>>(Yaml.BlankSearchText()).Keys;
            Assert.That(Keys.Count, Is.EqualTo(Settings.Length), "the file writes every one of them");
        }

        // NB04: each blank search is a new instance with lists of its own: changing one changes no other, nor the next
        [Test]
        public void EachBlankSearch_IsANewInstance_WithListsOfItsOwn()
        {
            CampertronConfig A = Yaml.BlankSearchConfig();
            CampertronConfig B = Yaml.BlankSearchConfig();
            CampertronConfig Example = Yaml.SearchSampleConfig();
            List<string>?[] Of(CampertronConfig C) => new[] { C.SearchValueDates, C.IncludeEquipment, C.ExcludeEquipment, C.IncludeSites, C.ExcludeSites,
                C.IncludeAttributes, C.ExcludeAttributes, C.IncludeCampsiteType, C.ExcludeCampsiteType };
            List<string>?[] All = Of(A).Concat(Of(B)).Concat(Of(Example)).ToArray();
            Assert.That(All.Distinct(ReferenceEqualityComparer.Instance).Count(), Is.EqualTo(All.Length), "no list is shared");
            Assert.That(ReferenceEquals(A, B), Is.False);

            foreach (List<string>? List in Of(A))
            {
                List!.Add("changed");
            }
            A.CampgroundID = "232445";
            A.DisplayName = "Changed";
            IsBlank(B, "the other");
            IsBlank(Yaml.BlankSearchConfig(), "the next");
            Assert.That(Yaml.BlankSearchText(), Does.Not.Contain("changed").And.Not.Contain("Changed"));
        }

        // NB05: every entry point writes the blank search (NK01's bytes are the blank search's)
        [Test]
        public void EveryEntryPoint_WritesTheBlankSearch()
        {
            SearchesViewModel Tab = Form();
            Tab.NewSearchName = "Form tab";
            Tab.NewSearch();
            SearchesViewModel Menu = Form();
            Menu.UseSearchPlace(SearchPlace.Menu);
            Menu.NewSearchName = "Form menu";
            Menu.NewSearch();
            SearchesViewModel Guided = Form();
            Guided.NewSearchName = "Guided";
            GuidedSetupFlow.NewSearch(Guided);
            Assert.That(SearchFiles.Create(Folder, "Shared", out _, SearchPlace.Menu).Succeeded, Is.True);

            foreach (string Name in new[] { "Form tab.yaml", "Form menu.yaml", "Guided.yaml", "Shared.yaml" })
            {
                Assert.That(Text(In(Name)), Is.EqualTo(Yaml.BlankSearchText()), Name);
            }
        }

        // NB06: a search created, filled in, saved and created again: the next one is blank, the first one keeps its values
        [Test]
        public void ANewSearch_AfterAnotherWasFilledInAndSaved_IsBlank()
        {
            SearchesViewModel Searches = Form();
            Searches.NewSearchName = "First";
            Searches.NewSearch();
            SearchFileViewModel First = Searches.SelectedFile!;
            First.DisplayName.Text = "First trip";
            First.TotalHumans.Text = "5";
            First.ConsecutiveDays.Text = "3";
            First.StayAtOneCampsite.IsChecked = true;
            First.SaveCommand.Execute(null);
            Assert.That(First.IsDirty, Is.False, First.StatusText);
            string Saved = Text(In("First.yaml"));

            Searches.NewSearchName = "Second";
            Searches.NewSearch();

            Assert.That(Text(In("Second.yaml")), Is.EqualTo(Yaml.BlankSearchText()));
            Assert.That(Text(In("First.yaml")), Is.EqualTo(Saved));
            CampertronConfig Kept = Yaml.LoadSettingsFile<CampertronConfig>(In("First.yaml"));
            Assert.That((Kept.DisplayName, Kept.TotalHumans, Kept.ConsecutiveDays, Kept.StayAtOneCampsite), Is.EqualTo(("First trip", (int?)5, 3, true)));
        }

        // NB07: two forms over one folder (two web sessions, the desktop GUI and the console) create blank searches of their own
        [Test]
        public void TwoFormsOverOneFolder_EachCreateTheBlankSearch()
        {
            SearchesViewModel One = Form();
            SearchesViewModel Two = Form();
            One.NewSearchName = "One";
            One.NewSearch();
            One.SelectedFile!.DisplayName.Text = "Edited in one";
            Choose(One.SelectedFile.Campground);
            Two.NewSearchName = "Two";
            Two.NewSearch();

            Assert.That(Text(In("Two.yaml")), Is.EqualTo(Yaml.BlankSearchText()));
            Assert.That(Text(In("One.yaml")), Is.EqualTo(Yaml.BlankSearchText()), "the first form's edits are not saved");
            Assert.That(Two.SelectedFile!.DisplayName.Text, Is.Empty);
        }

        // NB08: the blank search's warnings say what is missing (since D177 no longer the people: one person; since D178 no
        // longer a window: DaysOut 1, TD-85); nothing of it is an error, so it saves as it is and once filled in
        [Test]
        public void TheBlankSearchsWarnings_SayWhatIsMissing_AndNothingStopsItsSave()
        {
            List<ConfigDiagnostic> Found = ConfigValidation.ValidateSearch(Yaml.BlankSearchText(), "Trip.yaml", Now);
            Assert.That(Found.Where(D => D.Severity == ConfigSeverity.Error), Is.Empty);
            Assert.That(Found.Where(D => D.Severity == ConfigSeverity.Warning).Select(D => D.Code), Is.EquivalentTo(new[]
            {
                ConfigCode.DisplayNameMissing, ConfigCode.CampgroundIdMissing
            }));
            Assert.That(Found.Select(D => D.Code), Does.Contain(ConfigCode.SearchDisabled).And.Not.Contain(ConfigCode.NoWeekdays).And.Not.Contain(ConfigCode.ConsecutiveDaysBelowOne));

            SearchesViewModel Searches = Form();
            Searches.NewSearchName = "Trip";
            Searches.NewSearch();
            SearchFileViewModel Trip = Searches.SelectedFile!;
            Trip.SearchValue.Text = "30";
            Assert.That(Trip.CanSave, Is.True, Trip.StatusText);
            Trip.SaveCommand.Execute(null);
            Assert.That(Trip.IsDirty, Is.False, Trip.StatusText);
            CampertronConfig Saved = Yaml.LoadSettingsFile<CampertronConfig>(In("Trip.yaml"));
            Assert.That((Saved.SearchValue, Saved.CampgroundID, Saved.TotalHumans, Saved.DisplayName), Is.EqualTo((30, (string?)null, (int?)1, (string?)null)), "nothing filled in for the user but the blank search's one person (D177)");
        }

        // NB09: a run of the blank search skips it for its missing campground: nothing to request
        [Test]
        public void ARunOfTheBlankSearch_SkipsIt_WithoutARequest()
        {
            Assert.That(SearchFiles.Create(Folder, "Trip", out _).Succeeded, Is.True);

            SearchPlanEntry Entry = CampsiteSearch.LoadEntry(Folder, "Trip.yaml", Now);
            Assert.That(Entry.State, Is.EqualTo(SearchPlanState.Skipped));
            Assert.That(Entry.Issues.Select(I => I.Code), Is.EqualTo(new[] { SearchIssueCode.CampgroundIdMissing }));
        }

        // NB10: the monitoring checks no new search: not enabled, none to check; enabled without a campground, still none
        // (D64's refusal, unchanged)
        [Test]
        public void TheMonitoring_ChecksNoNewSearch_EnabledOrNot()
        {
            Assert.That(SearchFiles.Create(Folder, "Trip", out _).Succeeded, Is.True);
            Assert.That(CampertronLibrary.function.RecDotOrg.data.Load.CheckSearchesToCheck(1, Array.Empty<CampertronConfig>()),
                Is.EqualTo(CampertronLibrary.function.RecDotOrg.data.Load.EmailStartProblem.NoneEnabled));
            Assert.That(ConfigValidation.MonitoringSearchErrors(Folder, OutputType.Email).Select(D => D.Code), Is.EqualTo(new[] { ConfigCode.MonitoringNoSearch }));

            SearchesViewModel Searches = Form();
            SearchFileViewModel Trip = Open(Searches, "Trip.yaml");
            Trip.AutoRun.IsChecked = true;
            Trip.SaveCommand.Execute(null);
            Assert.That(Yaml.LoadSettingsFile<CampertronConfig>(In("Trip.yaml")).AutoRun, Is.True);
            CampertronConfig Enabled = Yaml.LoadSettingsFile<CampertronConfig>(In("Trip.yaml"));
            Assert.That(CampertronLibrary.function.RecDotOrg.data.Load.CheckSearchesToCheck(1, new[] { Enabled }),
                Is.EqualTo(CampertronLibrary.function.RecDotOrg.data.Load.EmailStartProblem.NoCampground));
            Assert.That(ConfigValidation.MonitoringSearchErrors(Folder, OutputType.Ntfy).Select(D => D.Code), Is.EqualTo(new[] { ConfigCode.MonitoringNoSearch }));
        }

        // NB11: TD-59's boundary, unchanged: the blank search's campground is null; a file's '' stays '' (not the blank search's)
        [Test]
        public void TheBlankSearchsNullCampground_StaysDistinctFromAnEmptyOne()
        {
            Write(In("Empty.yaml"), "displayName: Empty\nautoRun: false\ncampgroundID: ''\n");
            Assert.That(SearchFiles.Create(Folder, "Blank", out _).Succeeded, Is.True);

            Assert.That(Yaml.LoadSettingsFile<CampertronConfig>(In("Blank.yaml")).CampgroundID, Is.Null);
            Assert.That(Yaml.LoadSettingsFile<CampertronConfig>(In("Empty.yaml")).CampgroundID, Is.EqualTo(string.Empty), "TD-59's '' as before");
            Assert.That(ConfigValidation.ValidateSearch(Text(In("Empty.yaml")), "Empty.yaml", Now).Select(D => D.Code), Does.Contain(ConfigCode.CampgroundIdMissing));
            Assert.That(Text(In("Empty.yaml")), Is.EqualTo("displayName: Empty\nautoRun: false\ncampgroundID: ''\n"));
        }

        // NB12: the guided setup's New search is the blank search; the choices its step shows are the only values a user adds
        [Test]
        public void TheGuidedSetupsNewSearch_IsBlank_AndKeepsOnlyTheChoicesMade()
        {
            SearchesViewModel Searches = Form();
            Searches.NewSearchName = "Guided";
            Assert.That(GuidedSetupFlow.NewSearch(Searches).CreatedFile, Is.EqualTo("Guided.yaml"));
            Assert.That(Text(In("Guided.yaml")), Is.EqualTo(Yaml.BlankSearchText()));
            SearchFileViewModel Guided = Searches.SelectedFile!;
            Choose(Guided.Campground);
            Guided.SearchValue.Text = "14";
            Guided.TotalHumans.Text = "3";
            Guided.AutoRun.IsChecked = true;
            Guided.SaveCommand.Execute(null);
            Assert.That(Guided.IsDirty, Is.False, Guided.StatusText);

            CampertronConfig Saved = Yaml.LoadSettingsFile<CampertronConfig>(In("Guided.yaml"));
            Assert.That((Saved.CampgroundID, Saved.SearchValue, Saved.TotalHumans, Saved.AutoRun), Is.EqualTo((Campground, 14, (int?)3, true)));
            Saved.CampgroundID = null;
            Saved.SearchValue = 1;
            Saved.TotalHumans = 1;
            Saved.AutoRun = false;
            IsBlank(Saved, "the settings the step did not show");
        }

        // NB13: a failed write leaves no file, partial or temporary, and says so
        [Test]
        public void AFailedWrite_LeavesNoFile()
        {
            ConfigFileReplace.Step = (Name, Path_) =>
            {
                if (Name == "temporary-written")
                {
                    throw new IOException("the disk refused the write");
                }
            };
            SearchesViewModel Searches = Form();
            Searches.NewSearchName = "Trip";
            Searches.NewSearch();

            Assert.That(Searches.NewSearchIsError, Is.True);
            //the operating system's error by its kind, never its own text (#65, D162)
            Assert.That(Searches.NewSearchMessage, Is.EqualTo(SettingsFileError.Words(SettingsFileError.Kind.Other, "Trip.yaml")));
            Assert.That(Directory.GetFileSystemEntries(Folder), Is.Empty, "no file, partial or temporary");
            Assert.That(Searches.SelectedFile, Is.Null);
        }

        // NB14: New search's words say the search is blank, never the example's, in either place
        [Test]
        public void NewSearchsWords_SayItIsBlank()
        {
            Assert.That(SearchesWording.NewSearchHelp, Is.EqualTo("The file is created in the settings folder with .yaml added, as a blank search to fill in, not enabled (autoRun: false)."));
            Assert.That(SearchesWording.NewSearchNote, Is.EqualTo("A new search starts blank and is not enabled: the Results tab runs it when you select it, "
                + "and the monitoring and the classic console's Search run it once you enable it and save. Search files are never deleted here."));
            Assert.That(SearchFiles.Create(Folder, "Trip", out _).Message, Is.EqualTo("Created Trip.yaml, a blank search: choose its campground, dates and number of people. "
                + "It is not enabled (autoRun: false): the Results tab runs it when you select it, and the monitoring and the classic console's Search run it once you enable it and save."));
            Assert.That(SearchFiles.Create(Folder, "Menu", out _, SearchPlace.Menu).Message, Does.Contain("the Results menu runs it"));
            //the interactive console's guided setup (the desktop GUI's and the web UI's are pinned in their suites)
            Assert.That(CampertronLibrary.function.Interactive.GuidedSetup.InteractiveGuidedSetupWording.SearchHelp, Is.EqualTo("Campertron checks the searches that are Enabled (autoRun). "
                + "Create a search, choose its campground, the dates and the number of people, turn Enabled (autoRun) on and save it. "
                + "Its other settings start with every day of the week checked and no filter: change them in Searches, in the main menu."));
            foreach (string Words in new[] { SearchesWording.NewSearchHelp, SearchesWording.NewSearchNote, SearchesWording.NewSearchNoteIn(SearchPlace.Menu),
                CampertronLibrary.function.Interactive.GuidedSetup.InteractiveGuidedSetupWording.SearchHelp })
            {
                Assert.That(Words, Does.Not.Contain("example"));
            }
        }

        // NB15: Save As of the blank search writes it, and of a user's search its values: never the other's
        [Test]
        public void SaveAs_OfANewSearch_WritesItsOwnValues()
        {
            Write(In("Lake.yaml"), UserSearch);
            SearchesViewModel Searches = Form();
            Searches.NewSearchName = "Trip";
            Searches.NewSearch();
            Searches.SaveAsName = "Trip copy";
            Searches.SaveAs();
            Assert.That(Text(In("Trip copy.yaml")), Is.EqualTo(Yaml.BlankSearchText()));
            Open(Searches, "Lake.yaml");
            Searches.SaveAsName = "Lake copy";
            Searches.SaveAs();
            Assert.That(Text(In("Lake copy.yaml")), Is.EqualTo(UserSearch));
        }

        // NB17: filling in the blank search's empty values writes each right after its colon, with no space left behind
        [Test]
        public void FillingInTheBlankSearch_LeavesNoTrailingSpace()
        {
            SearchesViewModel Searches = Form();
            Searches.NewSearchName = "Trip";
            Searches.NewSearch();
            SearchFileViewModel Trip = Searches.SelectedFile!;
            Trip.DisplayName.Text = "Lake trip";
            Choose(Trip.Campground);
            Trip.TotalHumans.Text = "4";
            Trip.SaveCommand.Execute(null);
            Assert.That(Trip.IsDirty, Is.False, Trip.StatusText);

            string Saved = Text(In("Trip.yaml")).Replace("\r\n", "\n");
            Assert.That(Saved.Split('\n').Where(L => L.EndsWith(' ') || L.EndsWith('\t')), Is.Empty, Saved);
            Assert.That(Saved, Does.StartWith("displayName: Lake trip\nautoRun: false\ncampgroundID: " + Campground + "\ntotalHumans: 4\nsearchBy: DaysOut\n"));
            CampertronConfig Loaded = Yaml.LoadSettingsFile<CampertronConfig>(In("Trip.yaml"));
            Assert.That((Loaded.DisplayName, Loaded.CampgroundID, Loaded.TotalHumans), Is.EqualTo(("Lake trip", Campground, (int?)4)));
        }

        // NB16: the explicit example, after New search's correction, is still the Zion example (NK07), and New search after it
        // is blank
        [Test]
        public void TheExplicitExample_StaysTheExample_AndANewSearchAfterItIsBlank()
        {
            Yaml.CampertronConfigGenerateSampleConfig(Folder);
            SearchesViewModel Searches = Form();
            Open(Searches, "ZionConfig.yaml").DisplayName.Text = "Edited example";
            Searches.NewSearchName = "After";
            Searches.NewSearch();

            Assert.That(Text(In("After.yaml")), Is.EqualTo(Yaml.BlankSearchText()));
            Assert.That(Text(In("ZionConfig.yaml")), Is.EqualTo(Serialized(Yaml.SearchSampleConfig())));
            Assert.That(Yaml.SearchSampleConfig().CampgroundID, Is.EqualTo("232445"));
        }
    }
}
