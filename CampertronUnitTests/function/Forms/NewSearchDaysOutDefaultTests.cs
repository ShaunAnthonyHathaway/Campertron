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
    // TD-85 (D178; v0.5.0's candidate #219, the maintainer's personal test): a new blank search looked 0 days ahead
    // (searchBy DaysOut, searchValue 0, D161), which is today only, and today is never matched (an opening's night is local
    // midnight, older than any time of the day; business-rules §3), so a new search saved with its campground only found
    // nothing, and its own form warned "searchValue is 0: the search looks at today only, and today is never matched.".
    // Since D178 the one shared factory (Yaml.BlankSearchConfig) gives a new search DaysOut 1 (today and tomorrow, of which
    // tomorrow can be matched), which every host's New search and guided setup write (the desktop GUI, the web UI and the
    // interactive console all reach it through SearchFiles.Create and the shared form). These tests hold that at the shared
    // form layer's level: the factory, the form before any edit without the 0 warning, a save that leaves the window
    // untouched, Revert and Reload, a change of searchBy as before, the guided setup, Export and Import, the example kept
    // apart, the other neutral values (D161's, D177's one person) unchanged; and they write down, without changing it, how a
    // file's own searchValue that is missing, 0, negative, 1 or more is shown, read and searched under each searchBy (D178
    // decides nothing about it, and nothing rewrites such a file). Temporary folders only; no network, no database.
    public class NewSearchDaysOutDefaultTests : ConfigEditTestBase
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

        private static void Select(SearchFileViewModel File_, SearchTypes Type) => File_.SearchBy.Selected = File_.SearchBy.Choices.Single(C => C.Value.Equals(Type));

        private static object? SearchByShown(SearchFileViewModel File_) => File_.SearchBy.Selected?.Value;

        // the days from Now's day to Last's, as GenerateSearchDates builds them
        private static List<DateTime> Days(DateTime Last)
        {
            var Today = new DateTime(Now.Year, Now.Month, Now.Day);
            return Enumerable.Range(0, (Last.Date - Today).Days + 1).Select(I => Today.AddDays(I)).ToList();
        }

        // ND01: the shared factory gives a new search DaysOut 1, in the object, its text and the file a creation writes, with
        // D177's one person and the other neutral values kept
        [Test]
        public void TheSharedFactory_GivesANewSearchDaysOutOne()
        {
            CampertronConfig Built = Yaml.BlankSearchConfig();
            Assert.That((Built.SearchBy, Built.SearchValue, Built.TotalHumans, Built.ConsecutiveDays, Built.StayAtOneCampsite, Built.AutoRun),
                Is.EqualTo((SearchTypes.DaysOut, 1, (int?)1, 1, false, false)));
            Assert.That(Yaml.BlankSearchText().Replace("\r\n", "\n"), Does.Contain("\ntotalHumans: 1\nsearchBy: DaysOut\nsearchValue: 1\nsearchValueDates: []\n"));
            Assert.That(Yaml.LoadSettingsText<CampertronConfig>(Yaml.BlankSearchText())!.SearchValue, Is.EqualTo(1));
            Assert.That(SearchFiles.Create(Folder, "Trip", out _).Succeeded, Is.True);
            Assert.That(Text(In("Trip.yaml")), Is.EqualTo(Yaml.BlankSearchText()));
            CampertronConfig Loaded = Yaml.LoadSettingsFile<CampertronConfig>(In("Trip.yaml"));
            Assert.That((Loaded.SearchBy, Loaded.SearchValue, Loaded.TotalHumans, Loaded.ConsecutiveDays), Is.EqualTo((SearchTypes.DaysOut, 1, (int?)1, 1)));
            //each one a new instance: a change to one is not the next one's
            Built.SearchValue = 30;
            Built.SearchBy = SearchTypes.MonthsOut;
            Assert.That((Yaml.BlankSearchConfig().SearchBy, Yaml.BlankSearchConfig().SearchValue), Is.EqualTo((SearchTypes.DaysOut, 1)));
        }

        // ND02: every entry point's new search shows DaysOut and 1 before any edit, unchanged (nothing to save), with no
        // warning on the window (the defect's "searchValue is 0" warning is gone), People 1, one night, across campsites,
        // not enabled
        [Test]
        public void EveryEntryPoint_ShowsDaysOutOne_BeforeAnyEdit_WithoutTheTodayOnlyWarning()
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

            foreach ((string Where, SearchFileViewModel File_) in new[] { ("tab", Tab), ("menu", Menu), ("guided", GuidedForm.SelectedFile!), ("shared", Shared) })
            {
                Assert.That((SearchByShown(File_), File_.SearchValue.Text), Is.EqualTo(((object?)SearchTypes.DaysOut, "1")), Where);
                Assert.That((File_.TotalHumans.Text, File_.ConsecutiveDays.Text, File_.StayAtOneCampsite.IsChecked, File_.AutoRun.IsChecked), Is.EqualTo(("1", "1", false, false)), Where);
                Assert.That((File_.IsDirty, File_.SearchValue.IsChanged, File_.SearchValue.HasMessage, File_.SearchBy.HasMessage), Is.EqualTo((false, false, false, false)),
                    Where + ": " + File_.SearchValue.MessageText);
                Assert.That(Text(In(File_.FileName)), Is.EqualTo(Yaml.BlankSearchText()), Where);
            }
        }

        // ND03: the exact defect (TD-85): a new search given only its name and campground, its window never touched, saves
        // searchValue: 1 (the creation's line, kept by the save's text edit), loads as DaysOut 1 and no longer warns that it
        // looks at today only; a run plans today and tomorrow for it
        [Test]
        public void ANewSearch_SavedWithoutTouchingItsWindow_KeepsSearchValueOne()
        {
            SearchFileViewModel Trip = NewSearch(Form(), "Trip");
            Trip.DisplayName.Text = "Lake trip";
            Choose(Trip.Campground);
            Assert.That((SearchByShown(Trip), Trip.SearchValue.Text), Is.EqualTo(((object?)SearchTypes.DaysOut, "1")));
            Assert.That(Trip.CanSave, Is.True, Trip.StatusText);
            Trip.SaveCommand.Execute(null);
            Assert.That(Trip.IsDirty, Is.False, Trip.StatusText);

            string Saved = Text(In("Trip.yaml")).Replace("\r\n", "\n");
            Assert.That(Saved, Does.StartWith("displayName: Lake trip\nautoRun: false\ncampgroundID: " + Campground + "\ntotalHumans: 1\nsearchBy: DaysOut\nsearchValue: 1\n"));
            Assert.That(Saved, Does.Contain("\nconsecutiveDays: 1\n"));
            CampertronConfig Loaded = Yaml.LoadSettingsFile<CampertronConfig>(In("Trip.yaml"));
            Assert.That((Loaded.SearchBy, Loaded.SearchValue, Loaded.TotalHumans, Loaded.ConsecutiveDays), Is.EqualTo((SearchTypes.DaysOut, 1, (int?)1, 1)));
            Assert.That(ConfigValidation.ValidateSearch(Saved, "Trip.yaml", Now).Select(D => D.Code), Does.Not.Contain(ConfigCode.SearchValueZero));
            Assert.That((Trip.SearchValue.Text, Trip.SearchValue.HasMessage), Is.EqualTo(("1", false)), "the form after the save");
            SearchPlanEntry Planned = CampsiteSearch.LoadEntry(Folder, "Trip.yaml", Now);
            Assert.That(Planned.State, Is.EqualTo(SearchPlanState.Ready));
            Assert.That(Planned.Search!.GetSearchDates(), Is.EqualTo(Days(Now.AddDays(1))), "today and tomorrow (tomorrow is the night that can be matched)");
        }

        // ND04: Revert and Reload give 1 back after it was changed to 0 (the warning then shown is the validation's, as for
        // any file's 0) or emptied, and another form reads 1 from the file
        [Test]
        public void RevertAndReload_KeepOneDay()
        {
            SearchesViewModel Searches = Form();
            SearchFileViewModel Trip = NewSearch(Searches, "Trip");
            string Written = Text(In("Trip.yaml"));

            Trip.SearchValue.Text = "0";
            Assert.That((Trip.IsDirty, Trip.SearchValue.IsChanged), Is.EqualTo((true, true)));
            Assert.That(Trip.SearchValue.MessageText, Is.EqualTo("Warning: searchValue is 0: the search looks at today only, and today is never matched."),
                "a user's own 0 is still warned, as before");
            Trip.RevertCommand.Execute(null);
            Assert.That((Trip.SearchValue.Text, Trip.IsDirty, Trip.SearchValue.HasMessage), Is.EqualTo(("1", false, false)));

            Trip.SearchValue.Text = string.Empty;
            Assert.That((Trip.SearchValue.MessageText, Trip.CanSave), Is.EqualTo(("Error: Enter a whole number, such as 7.", false)),
                "an emptied box is the form's input error, as before: nothing to save");
            Assert.That((Trip.IsDirty, Trip.RevertCommand.CanExecute(null)), Is.EqualTo((false, true)),
                "nothing would be written, and since D182 (PS-09) the entry can be taken back all the same: the shared form's Revert, a search file's too");
            Trip.RevertCommand.Execute(null);
            Assert.That((Trip.SearchValue.Text, Trip.IsDirty, Trip.SearchValue.HasMessage, Trip.RevertCommand.CanExecute(null)), Is.EqualTo(("1", false, false, false)), "Revert gives the file's 1 back");
            Trip.SearchValue.Text = string.Empty;
            Trip.SearchValue.Text = "1";
            Assert.That((Trip.SearchValue.Text, Trip.IsDirty, Trip.SearchValue.HasMessage), Is.EqualTo(("1", false, false)), "typed back: the file's 1, unchanged");

            Trip.ReloadCommand.Execute(null);
            Assert.That(Trip.SearchValue.Text, Is.EqualTo("1"));
            Assert.That(Open(Form(), "Trip.yaml").SearchValue.Text, Is.EqualTo("1"), "another form (another session or interface) over the file");
            Assert.That(Text(In("Trip.yaml")), Is.EqualTo(Written), "Revert and Reload write nothing");

            //saved with another edit, then reloaded: still 1
            Trip.TotalHumans.Text = "2";
            Trip.SaveCommand.Execute(null);
            Assert.That(Trip.IsDirty, Is.False, Trip.StatusText);
            Trip.ReloadCommand.Execute(null);
            Assert.That(Trip.SearchValue.Text, Is.EqualTo("1"));
            Assert.That(Yaml.LoadSettingsFile<CampertronConfig>(In("Trip.yaml")).SearchValue, Is.EqualTo(1));
        }

        // ND05: a user's own window is theirs: typed, saved and reloaded as typed, and Revert returns to it; and a change of
        // searchBy changes no searchValue (the form has no reset, as before D178): MonthsOut with an untouched new search is
        // one month ahead (a run plans today to a month ahead), and back on DaysOut it is 1 again
        [Test]
        public void AUsersOwnWindow_IsSavedAsTyped_AndAChangeOfSearchByKeepsTheValue()
        {
            SearchFileViewModel Trip = NewSearch(Form(), "Trip");
            Choose(Trip.Campground);
            Select(Trip, SearchTypes.MonthsOut);
            Assert.That(Trip.SearchValue.Text, Is.EqualTo("1"), "MonthsOut keeps the value");
            Select(Trip, SearchTypes.SpecificDates);
            Assert.That(Trip.SearchValue.Text, Is.EqualTo("1"), "SpecificDates keeps it too (it does not use it)");
            Select(Trip, SearchTypes.DaysOut);
            Assert.That((Trip.SearchValue.Text, Trip.SearchValue.IsChanged), Is.EqualTo(("1", false)));
            Select(Trip, SearchTypes.MonthsOut);
            Trip.SaveCommand.Execute(null);
            Assert.That(Trip.IsDirty, Is.False, Trip.StatusText);
            Assert.That(Text(In("Trip.yaml")).Replace("\r\n", "\n"), Does.Contain("\nsearchBy: MonthsOut\nsearchValue: 1\n"));
            SearchPlanEntry Planned = CampsiteSearch.LoadEntry(Folder, "Trip.yaml", Now);
            Assert.That(Planned.State, Is.EqualTo(SearchPlanState.Ready));
            Assert.That((Planned.Search!.SearchBy, Planned.Search.SearchValue), Is.EqualTo((SearchTypes.MonthsOut, 1)));
            Assert.That(Planned.Search.GetSearchDates(), Is.EqualTo(Days(new DateTime(Now.Year, Now.Month, Now.Day).AddMonths(1))), "MonthsOut's dates, as before");

            Trip.SearchValue.Text = "9";
            Select(Trip, SearchTypes.DaysOut);
            Trip.SaveCommand.Execute(null);
            Assert.That(Text(In("Trip.yaml")).Replace("\r\n", "\n"), Does.Contain("\nsearchBy: DaysOut\nsearchValue: 9\n"));
            Trip.SearchValue.Text = "1";
            Trip.RevertCommand.Execute(null);
            Assert.That(Trip.SearchValue.Text, Is.EqualTo("9"));
            Assert.That(Open(Form(), "Trip.yaml").SearchValue.Text, Is.EqualTo("9"));
        }

        // ND06: the guided setup's New search shows DaysOut 1, and its step saves 1 when the user adds only the campground and
        // Enabled (autoRun): ready for the monitoring, without the window ever touched
        [Test]
        public void TheGuidedSetupsNewSearch_ShowsOneDay_AndSavesIt()
        {
            SearchesViewModel Searches = Form();
            Searches.NewSearchName = "Guided";
            Assert.That(GuidedSetupFlow.NewSearch(Searches).CreatedFile, Is.EqualTo("Guided.yaml"));
            SearchFileViewModel Guided = Searches.SelectedFile!;
            Assert.That((SearchByShown(Guided), Guided.SearchValue.Text, Guided.SearchValue.HasMessage), Is.EqualTo(((object?)SearchTypes.DaysOut, "1", false)));
            Choose(Guided.Campground);
            Guided.AutoRun.IsChecked = true;
            Guided.SaveCommand.Execute(null);
            Assert.That(Guided.IsDirty, Is.False, Guided.StatusText);

            CampertronConfig Saved = Yaml.LoadSettingsFile<CampertronConfig>(In("Guided.yaml"));
            Assert.That((Saved.CampgroundID, Saved.SearchBy, Saved.SearchValue, Saved.TotalHumans, Saved.ConsecutiveDays, Saved.AutoRun),
                Is.EqualTo((Campground, SearchTypes.DaysOut, 1, (int?)1, 1, true)));
            Assert.That(GuidedSetupStatus.Read(Folder, Now).SearchReady, Is.True, "an enabled search the monitoring can check");
        }

        // ND07: the example stays the Zion example with its own seven days, and none of its values reaches a new search
        [Test]
        public void TheExample_KeepsItsSevenDays_AndNoneReachesANewSearch()
        {
            Yaml.CampertronConfigGenerateSampleConfig(Folder);
            string Example = Text(In("ZionConfig.yaml"));
            SearchFileViewModel After = NewSearch(Form(), "After");

            CampertronConfig Zion = Yaml.LoadSettingsFile<CampertronConfig>(In("ZionConfig.yaml"));
            Assert.That((Zion.SearchBy, Zion.SearchValue, Zion.TotalHumans, Zion.AutoRun), Is.EqualTo((SearchTypes.DaysOut, 7, (int?)2, true)));
            Assert.That(Yaml.SearchSampleConfig().SearchValue, Is.EqualTo(7));
            Assert.That(Text(In("ZionConfig.yaml")), Is.EqualTo(Example), "the example is not written by New search");
            Assert.That(Text(In("After.yaml")), Is.EqualTo(Yaml.BlankSearchText()));
            Assert.That((After.SearchValue.Text, After.TotalHumans.Text), Is.EqualTo(("1", "1")));
            foreach (string Value in new[] { "232445", "Zion", "totalHumans: 2", "searchValue: 7", "Tent", "Shade", "Campfire", "GROUP", "non-group" })
            {
                Assert.That(Text(In("After.yaml")), Does.Not.Contain(Value), Value);
            }
        }

        // ND08: the blank search's other neutral values are D161's and D177's, unchanged, and its warnings say only what is
        // still missing: a name and a campground (no longer a window)
        [Test]
        public void TheBlankSearchsOtherValues_AreUnchanged_AndOnlyTheNameAndCampgroundAreWarned()
        {
            CampertronConfig C = Yaml.LoadSettingsText<CampertronConfig>(Yaml.BlankSearchText())!;
            Assert.That((C.DisplayName, C.AutoRun, C.CampgroundID, C.TotalHumans, C.ConsecutiveDays, C.StayAtOneCampsite, C.FilterMatching),
                Is.EqualTo(((string?)null, false, (string?)null, (int?)1, 1, false, (FilterMatchMode?)FilterMatchMode.Exact)));
            Assert.That(new[] { C.ShowMonday, C.ShowTuesday, C.ShowWednesday, C.ShowThursday, C.ShowFriday, C.ShowSaturday, C.ShowSunday }, Has.All.True);
            foreach (List<string>? List in new[] { C.SearchValueDates, C.IncludeEquipment, C.ExcludeEquipment, C.IncludeSites, C.ExcludeSites, C.IncludeAttributes,
                C.ExcludeAttributes, C.IncludeCampsiteType, C.ExcludeCampsiteType })
            {
                Assert.That(List, Is.Not.Null.And.Empty);
            }
            Assert.That(ConfigValidation.ValidateSearch(Yaml.BlankSearchText(), "Trip.yaml", Now).Where(D => D.Severity == ConfigSeverity.Warning).Select(D => D.Code),
                Is.EquivalentTo(new[] { ConfigCode.DisplayNameMissing, ConfigCode.CampgroundIdMissing }));
        }

        // ND09: a file's own searchValue, written by a user or an older Campertron, is shown, read and searched as written
        // under each searchBy, unchanged by D178: missing reads as 0 (an int; shown 0), so with DaysOut or MonthsOut missing
        // and 0 look at today only and are warned, a negative one is refused (Invalid), 1 and more are today to that many
        // days or months ahead; SpecificDates, Until and StartEndDate never use it. Opening, Reload, Revert, planning a run
        // and a New search beside it write nothing to the file
        private static IEnumerable<TestCaseData> ExistingValues()
        {
            foreach (SearchTypes Type in new[] { SearchTypes.DaysOut, SearchTypes.MonthsOut, SearchTypes.SpecificDates, SearchTypes.Until, SearchTypes.StartEndDate })
            {
                foreach (string? Value in new[] { null, "0", "-3", "1", "9" })
                {
                    yield return new TestCaseData(Type, Value).SetName("AFilesOwnSearchValue_IsShownReadAndSearchedAsWritten(" + Type + ", " + (Value ?? "missing") + ")");
                }
            }
        }

        [TestCaseSource(nameof(ExistingValues))]
        public void AFilesOwnSearchValue_IsShownReadAndSearchedAsWritten(SearchTypes Type, string? Value)
        {
            string Dates = Type switch
            {
                SearchTypes.SpecificDates => "searchValueDates:\n- 2026-12-05\n- 2026-12-07\n",
                SearchTypes.Until => "searchValueDates:\n- 2026-11-20\n",
                SearchTypes.StartEndDate => "searchValueDates:\n- 2026-12-01\n- 2026-12-03\n",
                _ => string.Empty
            };
            string Written = "displayName: Kept\nautoRun: false\ncampgroundID: '" + Campground + "'\ntotalHumans: 2\nsearchBy: " + Type + "\n" +
                (Value == null ? string.Empty : "searchValue: " + Value + "\n") + Dates + "consecutiveDays: 1\n";
            Write(In("Kept.yaml"), Written);
            DateTime Before = File.GetLastWriteTimeUtc(In("Kept.yaml"));
            int Read = Value == null ? 0 : int.Parse(Value, System.Globalization.CultureInfo.InvariantCulture);
            bool UsesIt = Type is SearchTypes.DaysOut or SearchTypes.MonthsOut;

            Assert.That(Yaml.LoadSettingsFile<CampertronConfig>(In("Kept.yaml")).SearchValue, Is.EqualTo(Read), "missing reads as 0");
            List<ConfigCode> Codes = ConfigValidation.ValidateSearch(Written, "Kept.yaml", Now).Select(D => D.Code).ToList();
            Assert.That(Codes.Contains(ConfigCode.SearchValueZero), Is.EqualTo(UsesIt && Read == 0), "the 0 warning");
            Assert.That(Codes.Contains(ConfigCode.SearchValueNegative), Is.EqualTo(UsesIt && Read < 0), "the negative refusal");

            SearchesViewModel Searches = Form();
            SearchFileViewModel File_ = Open(Searches, "Kept.yaml");
            string Shown = Read.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Assert.That((File_.SearchValue.Text, SearchByShown(File_), File_.IsDirty), Is.EqualTo((Shown, (object?)Type, false)), "shown as read, nothing to save");
            File_.ReloadCommand.Execute(null);
            File_.SearchValue.Text = "5";
            File_.RevertCommand.Execute(null);
            Assert.That(File_.SearchValue.Text, Is.EqualTo(Shown));
            Assert.That(Open(Form(), "Kept.yaml").SearchValue.Text, Is.EqualTo(Shown));

            SearchPlanEntry Planned = CampsiteSearch.LoadEntry(Folder, "Kept.yaml", Now);
            if (UsesIt && Read < 0)
            {
                Assert.That(Planned.State, Is.EqualTo(SearchPlanState.Invalid), "a negative window is refused, as before");
            }
            else
            {
                Assert.That(Planned.State, Is.EqualTo(SearchPlanState.Ready));
                var Today = new DateTime(Now.Year, Now.Month, Now.Day);
                List<DateTime> Expected = Type switch
                {
                    SearchTypes.DaysOut => Days(Today.AddDays(Read)),
                    SearchTypes.MonthsOut => Days(Today.AddMonths(Read)),
                    SearchTypes.SpecificDates => new List<DateTime> { new DateTime(2026, 12, 5), new DateTime(2026, 12, 7) },
                    SearchTypes.Until => Days(new DateTime(2026, 11, 20)),
                    _ => Days(new DateTime(2026, 12, 3)).Where(D => D >= new DateTime(2026, 12, 1)).ToList()
                };
                Assert.That(Planned.Search!.GetSearchDates(), Is.EqualTo(Expected), "the dates a run searches, as before D178");
                Assert.That(Planned.Search.SearchValue, Is.EqualTo(Read));
            }
            //a New search beside it changes nothing of it
            NewSearch(Searches, "Beside");

            Assert.That(Text(In("Kept.yaml")), Is.EqualTo(Written), "never rewritten");
            Assert.That(File.GetLastWriteTimeUtc(In("Kept.yaml")), Is.EqualTo(Before));
            Assert.That(File.Exists(In("Kept.yaml.bak")), Is.False);
        }

        // ND10: Export and Import carry a new search's DaysOut 1 and a file's missing searchValue each as written, byte for byte
        [Test]
        public void ExportAndImport_KeepANewSearchsOneDay_AndAFilesMissingValue()
        {
            string Sender = Path.Join(Folder, "sender");
            string Receiver = Path.Join(Folder, "receiver");
            Directory.CreateDirectory(Sender);
            Directory.CreateDirectory(Receiver);
            Assert.That(SearchFiles.Create(Sender, "Blank", out _).Succeeded, Is.True);
            const string Old = "displayName: Old\nautoRun: false\ncampgroundID: '232447'\ntotalHumans: 2\nsearchBy: DaysOut\n";
            File.WriteAllText(Path.Join(Sender, "Old.yaml"), Old);

            TransferExportResult Exported = TransferExport.Build(Sender, new TransferExportSelection { Searches = new[] { "Blank.yaml", "Old.yaml" } }, null, "0.5.0");
            Assert.That(Exported.Failure, Is.Null);
            TransferReadResult ReadBack = TransferPackageReader.Open(Exported.Package!);
            Assert.That(ReadBack.Package, Is.Not.Null, ReadBack.ToString());
            TransferPreview Preview = TransferImport.Preview(Receiver, ReadBack.Package!);
            TransferApplyResult Applied = TransferApply.Apply(Preview, Preview.Revision, TransferApplyTestBase.Idle);
            Assert.That(Applied.Applied, Is.True, Applied.Message);

            Assert.That(File.ReadAllText(Path.Join(Receiver, "Blank.yaml")), Is.EqualTo(Yaml.BlankSearchText()));
            CampertronConfig Blank = Yaml.LoadSettingsFile<CampertronConfig>(Path.Join(Receiver, "Blank.yaml"));
            Assert.That((Blank.SearchBy, Blank.SearchValue, Blank.TotalHumans), Is.EqualTo((SearchTypes.DaysOut, 1, (int?)1)));
            Assert.That(File.ReadAllText(Path.Join(Receiver, "Old.yaml")), Is.EqualTo(Old), "a file without searchValue stays without: nothing added on the way");
            Assert.That(Yaml.LoadSettingsFile<CampertronConfig>(Path.Join(Receiver, "Old.yaml")).SearchValue, Is.EqualTo(0));
        }
    }
}
