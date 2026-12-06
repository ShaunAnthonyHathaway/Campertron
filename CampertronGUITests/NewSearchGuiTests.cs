using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.VisualTree;
using Campertron;
using Campertron.ViewModels;
using Campertron.Views;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using static CampertronGUITests.GuiTestHelpers;

namespace CampertronGUITests
{
    // TD-66 (D161): the desktop GUI's New search, from the Searches tab's own controls and from Monitoring > Guided setup,
    // writes the blank search (Yaml.BlankSearchText), and its editor shows it empty: no name or campground, one night
    // across campsites, every day of the week, exact matching, no filter, not enabled; since D177 (TD-84) one person, shown
    // in the People box itself; since D178 (TD-85; before, DaysOut 0, today only) DaysOut 1, shown in its own box and list.
    // A new search after another was edited or saved is blank again. The window's stand-ins only: nothing reaches the network.
    public class NewSearchGuiTests : DesktopMonitoringTestBase
    {
        private const string Console = "outputTo: Console\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: 2026-01-01T00:00:00.0000000Z\nautoRefresh: false\n";

        private static T In<T>(Control Root, string Name) where T : Control =>
            Root.GetVisualDescendants().OfType<T>().SingleOrDefault(c => c.Name == Name) ?? throw new AssertionException(Name + " not found");

        private static void Click(Button Button, MainWindow Window)
        {
            Assert.That(Button.IsEffectivelyEnabled, Is.True, Button.Name + " is disabled");
            Button.Command!.Execute(null);
            Settle(Window);
        }

        private static void IsShownBlank(SearchFileViewModel Search)
        {
            Assert.That((Search.IsDirty, Search.Session.Candidate), Is.EqualTo((false, (string?)null)), "the editor holds the file as written, unchanged");
            Assert.That((Search.DisplayName.Text, Search.TotalHumans.Text, Search.SearchValue.Text, Search.ConsecutiveDays.Text), Is.EqualTo((string.Empty, "1", "1", "1")));
            Assert.That(Search.SearchValue.HasMessage, Is.False, "no today-only warning (D178): " + Search.SearchValue.MessageText);
            Assert.That((Search.AutoRun.IsChecked, Search.StayAtOneCampsite.IsChecked, Search.Campground.Id), Is.EqualTo((false, false, (string?)null)));
            Assert.That(Search.Weekdays.Select(D => D.IsChecked), Has.All.True);
            Assert.That(Search.Matching.Selected!.Value, Is.EqualTo(FilterMatchMode.Exact));
            Assert.That(Search.SearchBy.Selected!.Value, Is.EqualTo(SearchTypes.DaysOut));
        }

        // NG01: the Searches tab's name box and Create search: the blank search, shown empty; another new search after the
        // first was filled in and saved, and after an unsaved edit, is blank again
        [AvaloniaTest]
        public void TheSearchesTabsNewSearch_WritesTheBlankSearch_AndShowsItEmpty_EveryTime()
        {
            Folders.Write("General.yaml", Console);
            var (Window, ViewModel) = ShowWindow();
            Tabs(Window).SelectedIndex = MainWindow.SearchesTabIndex;
            Settle(Window);
            SearchesView View = Named<SearchesView>(Window, "SearchesContent");
            SearchesViewModel Searches = ViewModel.Searches!;

            View.FindControl<TextBox>("NewSearchNameBox")!.Text = "Desktop trip";
            Settle(Window);
            View.FindControl<Button>("NewSearchButton")!.Command!.Execute(null);
            Settle(Window);
            Assert.That(File.ReadAllText(Folders.In("Desktop trip.yaml")), Is.EqualTo(Yaml.BlankSearchText()));
            SearchFileViewModel First = Searches.SelectedFile!;
            Assert.That(First.FileName, Is.EqualTo("Desktop trip.yaml"));
            IsShownBlank(First);

            First.DisplayName.Text = "Filled in";
            First.TotalHumans.Text = "3";
            First.SaveCommand.Execute(null);
            Settle(Window);
            Assert.That(First.IsDirty, Is.False, First.StatusText);
            First.ConsecutiveDays.Text = "4";
            View.FindControl<TextBox>("NewSearchNameBox")!.Text = "Desktop second";
            Settle(Window);
            View.FindControl<Button>("NewSearchButton")!.Command!.Execute(null);
            Settle(Window);

            Assert.That(File.ReadAllText(Folders.In("Desktop second.yaml")), Is.EqualTo(Yaml.BlankSearchText()));
            IsShownBlank(Searches.SelectedFile!);
            Assert.That((First.IsDirty, First.ConsecutiveDays.Text), Is.EqualTo((true, "4")), "the first search's unsaved edit stays its own");
            Assert.That(Yaml.LoadSettingsFile<CampertronConfig>(Folders.In("Desktop trip.yaml")).DisplayName, Is.EqualTo("Filled in"));
            Window.Close();
        }

        // NG02: Monitoring > Guided setup's New search: the blank search, its guided editor showing it empty
        [AvaloniaTest]
        public void TheGuidedSetupsNewSearch_WritesTheBlankSearch_AndShowsItEmpty()
        {
            Folders.Write("General.yaml", Console);
            var (Window, ViewModel) = ShowWindow();
            Named<TabControl>(Window, "MonitoringTabControl").SelectedIndex = MainWindow.GuidedSetupTabIndex;
            Tabs(Window).SelectedIndex = MainWindow.MonitoringTabIndex;
            Settle(Window);
            GuidedSetupViewModel Guided = ViewModel.GuidedSetup!;
            Assert.That(Guided.Step, Is.EqualTo(GuidedSetupStep.Search));
            GuidedSetupView View = Named<GuidedSetupView>(Window, "GuidedSetupContent");

            View.FindControl<TextBox>("GuidedNewSearchNameBox")!.Text = "Guided trip";
            Settle(Window);
            View.FindControl<Button>("GuidedNewSearchButton")!.Command!.Execute(null);
            Settle(Window);

            Assert.That(File.ReadAllText(Folders.In("Guided trip.yaml")), Is.EqualTo(Yaml.BlankSearchText()));
            Assert.That(Guided.IsSearchStep, Is.True);
            IsShownBlank(Guided.Search!);
            Assert.That(In<TextBox>(In<SearchFileView>(View, "GuidedSearchEditor"), "TotalHumansBox").Text, Is.EqualTo("1"), "one person, in the guided editor's own box (D177)");
            Assert.That(Guided.CreatedText, Does.Contain("a blank search").And.Not.Contain("example"));
            Assert.That(DesktopGuidedSetupWording.SearchHelp, Is.EqualTo("Campertron checks the searches that are Enabled (autoRun). Create a search, choose its campground, "
                + "the dates and the number of people, check Enabled (autoRun) and save it. Its other settings start with every day of the week checked and no filter: change them in the Searches tab."));
            Window.Close();
        }

        // NG03 (TD-84, D177): the Searches tab's editor shows People 1 in its own box before any edit; Save with People
        // untouched writes totalHumans: 1; a change reverted with Revert changes, Reload from disk and the file opened in a
        // new window show 1 again
        [AvaloniaTest]
        public void TheSearchesTabsNewSearch_ShowsOnePerson_SavesItUntouched_AndRevertAndReloadKeepIt()
        {
            Folders.Write("General.yaml", Console);
            var (Window, ViewModel) = ShowWindow();
            Tabs(Window).SelectedIndex = MainWindow.SearchesTabIndex;
            Settle(Window);
            SearchesView View = Named<SearchesView>(Window, "SearchesContent");
            View.FindControl<TextBox>("NewSearchNameBox")!.Text = "Desktop trip";
            Settle(Window);
            View.FindControl<Button>("NewSearchButton")!.Command!.Execute(null);
            Settle(Window);
            SearchFileView Editor = In<SearchFileView>(View, "SearchEditor");
            TextBox People = In<TextBox>(Editor, "TotalHumansBox");
            Assert.That(People.Text, Is.EqualTo("1"), "before any edit");

            In<TextBox>(Editor, "DisplayNameBox").Text = "Desktop trip";
            Settle(Window);
            Click(In<Button>(Editor, "SaveButton"), Window);
            string Saved = File.ReadAllText(Folders.In("Desktop trip.yaml"));
            Assert.That(Saved, Is.EqualTo(Yaml.BlankSearchText().Replace("displayName:\n", "displayName: Desktop trip\n")), "only the name changed; totalHumans: 1 as created");
            Assert.That(Yaml.LoadSettingsFile<CampertronConfig>(Folders.In("Desktop trip.yaml")).TotalHumans, Is.EqualTo(1));

            People.Text = "6";
            Settle(Window);
            Assert.That(ViewModel.Searches!.SelectedFile!.IsDirty, Is.True);
            Click(In<Button>(Editor, "RevertButton"), Window);
            Assert.That(People.Text, Is.EqualTo("1"), "after Revert changes");
            Click(In<Button>(Editor, "ReloadButton"), Window);
            Assert.That(In<TextBox>(In<SearchFileView>(View, "SearchEditor"), "TotalHumansBox").Text, Is.EqualTo("1"), "after Reload from disk");
            Assert.That(File.ReadAllText(Folders.In("Desktop trip.yaml")), Is.EqualTo(Saved), "Revert and Reload write nothing");
            Window.Close();

            var (Again, AgainModel) = ShowWindow();
            Tabs(Again).SelectedIndex = MainWindow.SearchesTabIndex;
            Settle(Again);
            AgainModel.Searches!.SelectedFile = AgainModel.Searches.Files.Single(F => F.FileName == "Desktop trip.yaml");
            Settle(Again);
            Assert.That(In<TextBox>(In<SearchFileView>(Named<SearchesView>(Again, "SearchesContent"), "SearchEditor"), "TotalHumansBox").Text, Is.EqualTo("1"), "opened again");
            Assert.That(File.ReadAllText(Folders.In("Desktop trip.yaml")), Is.EqualTo(Saved));
            Again.Close();
        }

        // NG04 (TD-85, D178): the Searches tab's editor shows DaysOut in its own list and 1 in its own box before any edit,
        // with no today-only warning; Save with the window untouched writes searchValue: 1; a change to 0 reverted with
        // Revert changes, Reload from disk and the file opened in a new window show 1 again
        [AvaloniaTest]
        public void TheSearchesTabsNewSearch_ShowsDaysOutOne_SavesItUntouched_AndRevertAndReloadKeepIt()
        {
            Folders.Write("General.yaml", Console);
            var (Window, ViewModel) = ShowWindow();
            Tabs(Window).SelectedIndex = MainWindow.SearchesTabIndex;
            Settle(Window);
            SearchesView View = Named<SearchesView>(Window, "SearchesContent");
            View.FindControl<TextBox>("NewSearchNameBox")!.Text = "Desktop trip";
            Settle(Window);
            View.FindControl<Button>("NewSearchButton")!.Command!.Execute(null);
            Settle(Window);
            SearchFileView Editor = In<SearchFileView>(View, "SearchEditor");
            TextBox Days = In<TextBox>(Editor, "SearchValueBox");
            Assert.That(Days.Text, Is.EqualTo("1"), "before any edit");
            Assert.That((In<ComboBox>(Editor, "SearchByComboBox").SelectedItem as SettingChoice)?.Value, Is.EqualTo(SearchTypes.DaysOut));
            Assert.That(In<TextBox>(Editor, "TotalHumansBox").Text, Is.EqualTo("1"), "D177's one person kept");
            Assert.That(ViewModel.Searches!.SelectedFile!.SearchValue.HasMessage, Is.False, "no today-only warning");

            In<TextBox>(Editor, "DisplayNameBox").Text = "Desktop trip";
            Settle(Window);
            Click(In<Button>(Editor, "SaveButton"), Window);
            string Saved = File.ReadAllText(Folders.In("Desktop trip.yaml"));
            Assert.That(Saved, Is.EqualTo(Yaml.BlankSearchText().Replace("displayName:\n", "displayName: Desktop trip\n")), "only the name changed; searchValue: 1 as created");
            Assert.That(Saved.Replace("\r\n", "\n"), Does.Contain("\nsearchBy: DaysOut\nsearchValue: 1\n"));
            Assert.That(Yaml.LoadSettingsFile<CampertronConfig>(Folders.In("Desktop trip.yaml")).SearchValue, Is.EqualTo(1));

            Days.Text = "0";
            Settle(Window);
            Assert.That(ViewModel.Searches!.SelectedFile!.IsDirty, Is.True);
            Assert.That(ViewModel.Searches.SelectedFile.SearchValue.IsWarning, Is.True, "a user's own 0 is warned, as before");
            Click(In<Button>(Editor, "RevertButton"), Window);
            Assert.That(Days.Text, Is.EqualTo("1"), "after Revert changes");
            Click(In<Button>(Editor, "ReloadButton"), Window);
            Assert.That(In<TextBox>(In<SearchFileView>(View, "SearchEditor"), "SearchValueBox").Text, Is.EqualTo("1"), "after Reload from disk");
            Assert.That(File.ReadAllText(Folders.In("Desktop trip.yaml")), Is.EqualTo(Saved), "Revert and Reload write nothing");
            Window.Close();

            var (Again, AgainModel) = ShowWindow();
            Tabs(Again).SelectedIndex = MainWindow.SearchesTabIndex;
            Settle(Again);
            AgainModel.Searches!.SelectedFile = AgainModel.Searches.Files.Single(F => F.FileName == "Desktop trip.yaml");
            Settle(Again);
            Assert.That(In<TextBox>(In<SearchFileView>(Named<SearchesView>(Again, "SearchesContent"), "SearchEditor"), "SearchValueBox").Text, Is.EqualTo("1"), "opened again");
            Assert.That(File.ReadAllText(Folders.In("Desktop trip.yaml")), Is.EqualTo(Saved));
            Again.Close();
        }
    }
}
