using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Campertron;
using Campertron.ViewModels;
using Campertron.Views;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using static CampertronGUITests.GuiTestHelpers;

namespace CampertronGUITests
{
    // TD-66 (D161): the desktop GUI's New search, from the Searches tab's own controls and from Monitoring > Guided setup,
    // writes the blank search (Yaml.BlankSearchText), and its editor shows it empty: no name, campground or people, today's
    // window (DaysOut 0), one night across campsites, every day of the week, exact matching, no filter, not enabled. A new
    // search after another was edited or saved is blank again. The window's stand-ins only: nothing reaches the network.
    public class NewSearchGuiTests : DesktopMonitoringTestBase
    {
        private const string Console = "outputTo: Console\nrefreshRidbDataDayInterval: 30\nlastRidbDataRefresh: 2026-01-01T00:00:00.0000000Z\nautoRefresh: false\n";

        private static void IsShownBlank(SearchFileViewModel Search)
        {
            Assert.That((Search.IsDirty, Search.Session.Candidate), Is.EqualTo((false, (string?)null)), "the editor holds the file as written, unchanged");
            Assert.That((Search.DisplayName.Text, Search.TotalHumans.Text, Search.SearchValue.Text, Search.ConsecutiveDays.Text), Is.EqualTo((string.Empty, string.Empty, "0", "1")));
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
            Assert.That(Guided.CreatedText, Does.Contain("a blank search").And.Not.Contain("example"));
            Assert.That(DesktopGuidedSetupWording.SearchHelp, Is.EqualTo("Campertron checks the searches that are Enabled (autoRun). Create a search, choose its campground, "
                + "the dates and the number of people, check Enabled (autoRun) and save it. Its other settings start with every day of the week checked and no filter: change them in the Searches tab."));
            Window.Close();
        }
    }
}
