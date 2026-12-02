using System.Net.Http;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Campertron;
using Campertron.ViewModels;
using Campertron.Views;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.RecDotOrg.search;
using static CampertronGUITests.GuiTestHelpers;
using static CampertronGUITests.ResultsTestHelpers;

namespace CampertronGUITests
{
    // The Results tab's details between "Results of" and the actions (decision D158, PT3's human review, HR-02): a failed
    // result's summary scrolled in a small box just under the choice while the empty openings list below it kept hundreds of
    // pixels, and a scroll kept from before hid its first line under the choice after another result was chosen. Now the
    // summary takes the room it needs (all of it without openings, at most half with them, ResultDetailsPanel), scrolls only
    // when it can't fit, is a Tab stop only then, and every other result, new run and return to the tab shows it from its
    // beginning; a resize keeps a scroll that is still valid. The real window on the headless platform, in Light, Dark and
    // System, at the window's least size and larger ones; judged by bounds, viewports, extents, offsets and focus.
    public class ResultsSummaryLayoutTests
    {
        private ResultsFolders Folders = null!;

        [SetUp]
        public void CreateFolders() => Folders = new ResultsFolders();

        [TearDown]
        public void DeleteFolders()
        {
            Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
            Folders.Dispose();
        }

        // the window's least size (MainWindow's MinWidth and MinHeight), the usual ones, a taller and a wider one
        private static readonly (double W, double H)[] Sizes = { (720, 540), (800, 600), (1024, 768), (1280, 800), (1280, 1024), (1024, 1200), (1920, 1080) };

        private static void Settle(Window Window)
        {
            for (int i = 0; i < 3; i++)
            {
                Dispatcher.UIThread.RunJobs();
                Window.UpdateLayout();
            }
            Dispatcher.UIThread.RunJobs();
        }

        private static ResultsView View(MainWindow Window) => Named<ResultsView>(Window, "ResultsContent");

        private static T In<T>(MainWindow Window, string Name) where T : Control =>
            View(Window).GetVisualDescendants().OfType<T>().FirstOrDefault(c => c.Name == Name) ?? throw new AssertionException(Name + " not found");

        private static ScrollViewer Summary(MainWindow Window) => In<ScrollViewer>(Window, "ResultSummaryScroll");

        private static double Top(Control Control, Visual Of) => Control.TranslatePoint(new Point(0, 0), Of)!.Value.Y;
        private static double Bottom(Control Control, Visual Of) => Top(Control, Of) + Control.Bounds.Height;

        private static bool Scrolls(ScrollViewer Scroll) => Scroll.Extent.Height > Scroll.Viewport.Height + 0.5;

        // PT3's review: two searches, every request refused (as PT3's containment refuses recreation.gov), both failed
        private (MainWindow Window, ResultsViewModel Results) AfterFailedRuns(TestGov? Gov = null)
        {
            Folders.Write("pt3-shared.yaml", ResultsFolders.Search("PT3 shared kept by receiver", false, Value: 45));
            Folders.Write("pt3-receiver-only.yaml", ResultsFolders.Search("PT3 receiver only", false, Value: 15, Consecutive: 2));
            Gov ??= new TestGov();
            Gov.Answer = (_, _) => throw new HttpRequestException("refused (a test's stand-in)");
            return After(Seams(Gov, new ManualTimers(), RetryDelay: TimeSpan.FromMilliseconds(5)));
        }

        private (MainWindow Window, ResultsViewModel Results) After(ResultsSeams Seams)
        {
            var (Window, ViewModel) = Folders.ShowWindow(Seams);
            Tabs(Window).SelectedIndex = MainWindow.ResultsTabIndex;
            Settle(Window);
            ResultsViewModel Results = ViewModel.Results!;
            Results.SelectAllCommand.Execute(null);
            Run(Results);
            Settle(Window);
            return (Window, Results);
        }

        // what the details show: each region's place and size, the summary's scroll and focus
        private sealed record Geometry(double SelectorBottom, double SummaryTop, double SummaryHeight, double SummaryExtent, double Offset,
            double FirstTop, bool TabStop, double WordsHeight, double ListTop, double ListHeight, double ActionsTop, double CardBottom, double ClientHeight,
            double CardWidth, double SummaryWidth, bool Wide, bool TabScrolls, double TabExtentBottom);

        // the summary's first line: the run's own problems when it has any (a canceled run's, for one), else the result's status
        private static Control FirstLine(MainWindow Window)
        {
            ItemsControl RunIssues = In<ItemsControl>(Window, "RunIssues");
            return RunIssues.IsVisible ? RunIssues : In<TextBlock>(Window, "ResultStatusText");
        }

        private static Geometry Measure(MainWindow Window)
        {
            Settle(Window);
            ScrollViewer Scroll = Summary(Window);
            ListBox List = In<ListBox>(Window, "ResultRowsList");
            TextBlock Words = In<TextBlock>(Window, "ResultEmptyText");
            Border Card = In<Border>(Window, "ResultsCard");
            ScrollViewer Tab = In<ScrollViewer>(Window, "ResultsScroll");
            return new Geometry(Bottom(In<ComboBox>(Window, "ResultSearchChoice"), Window), Top(Scroll, Window), Scroll.Viewport.Height, Scroll.Extent.Height, Scroll.Offset.Y,
                Top(FirstLine(Window), Scroll), Scroll.IsTabStop, Words.IsVisible ? Words.Bounds.Height : 0, Top(List, Window), List.Bounds.Height,
                Top(In<Button>(Window, "OpenBookingButton"), Window), Bottom(Card, Window), Window.ClientSize.Height, Card.Bounds.Width, Scroll.Bounds.Width,
                In<ResponsiveColumns>(Window, "ResultsColumn").IsWide, Scrolls(Tab), Top(Tab, Window) - Tab.Offset.Y + Tab.Extent.Height);
        }

        // what holds for every result at every size: the choice, the summary, the words, the list and the actions each in a
        // region of their own, in that order, inside the card and the window; the summary from its beginning; it scrolls only
        // when the list has no room left to give, and is a Tab stop exactly then; nothing wider than the card
        private static void AssertRegions(Geometry G, string At, bool HasRows)
        {
            Assert.That(G.SummaryTop, Is.GreaterThanOrEqualTo(G.SelectorBottom + 5.5), At + ": the summary starts below the choice, never under it");
            Assert.That(G.FirstTop, Is.EqualTo(0).Within(0.5), At + ": the summary's first line at its top (offset " + G.Offset + ")");
            Assert.That(G.ListTop, Is.GreaterThanOrEqualTo(G.SummaryTop + G.SummaryHeight + G.WordsHeight - 0.5), At + ": the list below the summary and the words");
            Assert.That(G.ListTop + G.ListHeight, Is.LessThanOrEqualTo(G.ActionsTop + 0.5), At + ": the list ends above the actions");
            Assert.That(G.ActionsTop, Is.LessThan(G.CardBottom), At + ": the actions inside the card");
            if (!G.TabScrolls)
            {
                Assert.That(G.CardBottom, Is.LessThanOrEqualTo(G.ClientHeight + 0.5), At + ": the card, its actions too, inside the window");
            }
            else
            {
                // business-rules-gui §20: a window too low for the run card and a usable results card (a wide font at 720x540)
                // scrolls the tab instead of squeezing the results; the actions are then reached by its scroll
                Assert.That(G.CardBottom, Is.LessThanOrEqualTo(G.TabExtentBottom + 0.5), At + ": the card, its actions too, inside the tab's scroll");
            }
            Assert.That(G.SummaryWidth, Is.LessThanOrEqualTo(G.CardWidth), At + ": nothing wider than the card");
            bool Scrolling = G.SummaryExtent > G.SummaryHeight + 0.5;
            Assert.That(G.TabStop, Is.EqualTo(Scrolling), At + ": a Tab stop exactly while it scrolls");
            if (HasRows)
            {
                Assert.That(G.ListHeight, Is.GreaterThanOrEqualTo(72 - 0.5), At + ": a list with rows keeps its least height");
                Assert.That(G.ListHeight, Is.GreaterThanOrEqualTo(G.SummaryHeight - 0.5).Or.GreaterThanOrEqualTo(72 - 0.5), At + ": with rows the summary takes at most half");
            }
            else if (Scrolling)
            {
                Assert.That(G.ListHeight, Is.LessThanOrEqualTo(0.5), At + ": a summary that scrolls while the empty list keeps room");
            }
        }

        // ---- the review's state: failed results at every size and theme ----

        [AvaloniaTest]
        public void FailedResults_TakeTheEmptyListsRoom_AtEverySize_TheSameInEveryTheme()
        {
            var (Window, Results) = AfterFailedRuns();
            var ByTheme = new Dictionary<string, List<Geometry>>();
            foreach (ThemeVariant Theme in new[] { ThemeVariant.Light, ThemeVariant.Dark, ThemeVariant.Default })
            {
                Application.Current!.RequestedThemeVariant = Theme;
                var Each = new List<Geometry>();
                foreach (var (W, H) in Sizes)
                {
                    Resize(Window, W, H);
                    foreach (ResultSearchViewModel Result in Results.ResultSearches)
                    {
                        Results.SelectedResult = Result;
                        Geometry G = Measure(Window);
                        string At = Theme + " " + W + "x" + H + " " + Result.FileName;
                        Assert.That(Result.StatusText, Is.EqualTo("Failed: no month could be checked"), At);
                        AssertRegions(G, At, HasRows: false);
                        if (H >= 768)
                        {
                            // the review's window sizes: the whole summary shows, and nothing of it is hidden
                            Assert.That(G.SummaryHeight, Is.EqualTo(G.SummaryExtent).Within(0.5), At + ": the summary whole");
                            Assert.That(G.TabScrolls, Is.False, At + ": the tab does not scroll (business-rules-gui §20)");
                        }
                        Each.Add(G);
                    }
                }
                ByTheme[Theme.ToString()] = Each;
            }
            Assert.That(ByTheme["Dark"], Is.EqualTo(ByTheme["Light"]), "Dark's geometry is Light's");
            Assert.That(ByTheme["Default"], Is.EqualTo(ByTheme["Light"]), "System's geometry is Light's");
            Window.Close();
        }

        // ---- other results: an incomplete one, an empty one, a few openings, many openings, a long summary ----

        private static SearchMonthResult Month(int Month, bool Checked) => new SearchMonthResult(new DateTime(2027, Month, 1), Checked, Checked ? null : SearchIssueCode.NetworkFailure);
        private static SearchIssue NotChecked(int Month) => new SearchIssue(SearchIssueCode.NetworkFailure, SearchIssueSeverity.Error,
            "recreation.gov could not be reached, so this month was not checked.", null, new DateTime(2027, Month, 1), null, 3);
        private static IEnumerable<SearchOpening> Openings(int Sites, int Nights) => Enumerable.Range(1, Nights)
            .SelectMany(Night => Enumerable.Range(1, Sites).Select(Site => Opening((990000000 + Site).ToString(), new DateTime(2027, 7, Night), Name: Site.ToString("000"))));

        private static SearchRunResult EveryKind() => RunResult(SearchRunStatus.CompletedWithProblems,
            Result("Incomplete.yaml", SearchState.Incomplete, Openings(2, 2), Months: new[] { Month(7, true), Month(8, false) }, Issues: new[] { NotChecked(8) }),
            Result("Empty.yaml", SearchState.Complete, Array.Empty<SearchOpening>()),
            Result("Few.yaml", SearchState.Complete, Openings(3, 1)),
            Result("Many.yaml", SearchState.Complete, Openings(40, 30)),
            Result("Long summary.yaml", SearchState.Incomplete, Openings(5, 3),
                Months: new[] { Month(7, true) }.Concat(Enumerable.Range(8, 5).Select(M => Month(M, false))).ToArray(), Issues: Enumerable.Range(8, 5).Select(NotChecked).ToArray()),
            Result("Long and empty.yaml", SearchState.Failed, Array.Empty<SearchOpening>(),
                Months: Enumerable.Range(7, 6).Select(M => Month(M, false)).ToArray(), Issues: Enumerable.Range(7, 6).Select(NotChecked).ToArray()));

        [AvaloniaTest]
        public void EveryKindOfResult_KeepsItsRegions_TheListItsShare_AndTheSummaryItsBeginning()
        {
            Folders.Write("Alpha.yaml", ResultsFolders.Search("Alpha", true));
            SearchRunResult Kinds = EveryKind();
            var (Window, Results) = After(Seams(new TestGov(), new ManualTimers(), Run: (_, _, _, _) => Kinds));
            Assert.That(Results.ResultSearches.Count, Is.EqualTo(6));
            foreach (var (W, H) in Sizes)
            {
                Resize(Window, W, H);
                foreach (ResultSearchViewModel Result in Results.ResultSearches)
                {
                    Results.SelectedResult = Result;
                    Geometry G = Measure(Window);
                    string At = W + "x" + H + " " + Result.FileName;
                    bool HasRows = Result.Rows.Count > 0;
                    AssertRegions(G, At, HasRows);
                    if (!HasRows && H >= 768 && Result.FileName != "Long and empty.yaml")
                    {
                        Assert.That(G.SummaryHeight, Is.EqualTo(G.SummaryExtent).Within(0.5), At + ": the summary whole");
                    }
                    if (HasRows)
                    {
                        // with openings: the summary at most half of the room the list and it share
                        double Shared = G.SummaryHeight + G.ListHeight;
                        Assert.That(G.SummaryHeight, Is.LessThanOrEqualTo(Shared / 2 + 0.5).Or.EqualTo(G.SummaryExtent).Within(0.5), At + ": the summary within half, or whole");
                        ListBox List = In<ListBox>(Window, "ResultRowsList");
                        Assert.That(List.ItemsPanelRoot, Is.InstanceOf<VirtualizingStackPanel>(), At);
                    }
                }
            }
            // a long summary with openings, in a large window: whole, the list keeps the rest; without openings: whole too
            Resize(Window, 1920, 1080);
            Results.SelectedResult = Results.ResultSearches.Single(R => R.FileName == "Long summary.yaml");
            Geometry Long = Measure(Window);
            Assert.That(Long.SummaryHeight, Is.EqualTo(Long.SummaryExtent).Within(0.5));
            Assert.That(Long.ListHeight, Is.GreaterThan(Long.SummaryHeight));
            // the many openings stay virtualized in the list's bounded height
            Results.SelectedResult = Results.ResultSearches.Single(R => R.FileName == "Many.yaml");
            Settle(Window);
            ListBox Rows = In<ListBox>(Window, "ResultRowsList");
            Assert.That(Rows.ItemCount, Is.GreaterThan(1000));
            Assert.That(Rows.GetRealizedContainers().Count(), Is.InRange(1, 100));
            Window.Close();
        }

        // ---- the scroll: another result, a new run, a return to the tab, a resize ----

        // HR-02's own regression: at the window's least size (the failed summary scrolls there), a scroll of about 9 pixels
        // hid part of the first line under the choice; another result chosen kept it. Now: the beginning, at once
        [AvaloniaTest]
        public void AScrolledSummary_ShowsAnotherResultFromItsBeginning_AndTheEmptyListNeverKeepsRoomBesideIt()
        {
            var (Window, Results) = AfterFailedRuns();
            Resize(Window, 720, 540);
            ScrollViewer Scroll = Summary(Window);
            Geometry Before = Measure(Window);
            Assert.That(Scrolls(Scroll), Is.True, "the failed summary scrolls at 720x540: " + Before);
            // at the least size the summary has all the room the empty list leaves (the results card at its least height, §20),
            // its first line whole at its top: the status and the problems as far as they fit, the rest reached by its scroll
            Panel Details = In<Panel>(Window, "ResultDetails");
            Assert.That(Before.SummaryHeight + Before.WordsHeight + (Before.WordsHeight > 0 ? 6 : 0), Is.EqualTo(Details.Bounds.Height).Within(0.5), "the summary takes the details' whole room");
            Control Line = FirstLine(Window);
            Assert.That(Top(Line, Scroll) + Math.Min(Line.Bounds.Height, 16), Is.LessThanOrEqualTo(Before.SummaryHeight + 0.5), "its first line shows whole");
            Scroll.Offset = new Vector(0, 9);
            Geometry Scrolled = Measure(Window);
            Assert.That(Scrolled.Offset, Is.EqualTo(9).Within(0.5));
            Assert.That(Scrolled.FirstTop, Is.EqualTo(-9).Within(0.5), "the first line partly above the viewport while scrolled");
            ResultSearchViewModel First = Results.SelectedResult!;
            Results.SelectedResult = Results.ResultSearches.First(R => !ReferenceEquals(R, First));
            Geometry Other = Measure(Window);
            Assert.That(Other.Offset, Is.EqualTo(0), "another result from its beginning");
            Assert.That(Other.FirstTop, Is.EqualTo(0).Within(0.5), "its first line at the top");
            Assert.That(Other.ListHeight, Is.LessThanOrEqualTo(0.5), "no empty list keeps room while the summary scrolls");
            Scroll.Offset = new Vector(0, 9);
            Results.SelectedResult = First;
            Assert.That(Measure(Window).Offset, Is.EqualTo(0), "the first again, from its beginning");
            Window.Close();
        }

        [AvaloniaTest]
        public void ANewRun_AndAReturnToTheTab_ShowTheSummaryFromItsBeginning_WhileTheRunHidesTheResults()
        {
            var Gov = new TestGov();
            var (Window, Results) = AfterFailedRuns(Gov);
            Resize(Window, 720, 540);
            ScrollViewer Scroll = Summary(Window);
            // a return to the tab
            Scroll.Offset = new Vector(0, 9);
            Settle(Window);
            Tabs(Window).SelectedIndex = MainWindow.SearchesTabIndex;
            Settle(Window);
            Tabs(Window).SelectedIndex = MainWindow.ResultsTabIndex;
            Assert.That(Measure(Window).Offset, Is.EqualTo(0), "the tab shown again: the selected result from its beginning");
            Assert.That(Results.SelectedResult!.FileName, Is.EqualTo("pt3-receiver-only.yaml").Or.EqualTo("pt3-shared.yaml"), "the choice kept (business-rules-gui §21)");
            // a new run: while it runs the results card is hidden; its results from their beginning
            Scroll.Offset = new Vector(0, 9);
            Settle(Window);
            Gov.Answer = TestGov.Stall;
            Start(Results);
            Settle(Window);
            Assert.That(Results.IsRunning, Is.True);
            Assert.That(In<Border>(Window, "ResultsCard").IsVisible, Is.False, "running: no results shown");
            Results.CancelCommand.Execute(null);
            WaitForEnd(Results);
            Geometry Ended = Measure(Window);
            Assert.That(In<Border>(Window, "ResultsCard").IsVisible, Is.True);
            Assert.That(Ended.Offset, Is.EqualTo(0), "a new run's results from their beginning");
            Assert.That(Ended.FirstTop, Is.EqualTo(0).Within(0.5));
            Window.Close();
        }

        [AvaloniaTest]
        public void AResize_KeepsAScrollThatIsStillValid_AndClampsOrResetsOneThatIsNot()
        {
            var (Window, _) = AfterFailedRuns();
            Resize(Window, 720, 540);
            ScrollViewer Scroll = Summary(Window);
            double Hidden = Scroll.Extent.Height - Scroll.Viewport.Height;
            Assert.That(Hidden, Is.GreaterThan(4), "it scrolls at the least size");
            Scroll.Offset = new Vector(0, 3);
            Resize(Window, 721, 540);
            Assert.That(Measure(Window).Offset, Is.EqualTo(3).Within(0.5), "the same result, still scrolling: its scroll kept");
            Scroll.Offset = new Vector(0, Hidden);
            Resize(Window, 720, 552);
            Geometry Taller = Measure(Window);
            Assert.That(Taller.Offset, Is.LessThanOrEqualTo(Math.Max(0, Taller.SummaryExtent - Taller.SummaryHeight) + 0.5), "clamped to what still scrolls");
            Resize(Window, 1024, 768);
            Geometry Fits = Measure(Window);
            Assert.That(Fits.SummaryHeight, Is.EqualTo(Fits.SummaryExtent).Within(0.5));
            Assert.That(Fits.Offset, Is.EqualTo(0), "everything fits: from its beginning");
            Window.Close();
        }

        // ---- the keyboard ----

        [AvaloniaTest]
        public void TheKeyboard_ReachesAndScrollsTheSummary_OnlyWhileItScrolls()
        {
            var (Window, _) = AfterFailedRuns();
            Resize(Window, 720, 540);
            ScrollViewer Scroll = Summary(Window);
            Assert.That(Scrolls(Scroll), Is.True);
            In<ComboBox>(Window, "ResultSearchChoice").Focus(NavigationMethod.Tab);
            Settle(Window);
            Window.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
            Settle(Window);
            Assert.That(Focused(Window), Is.SameAs(Scroll), "Tab from the choice: the summary that scrolls");
            Window.KeyPress(Key.Down, RawInputModifiers.None, PhysicalKey.ArrowDown, null);
            Settle(Window);
            Assert.That(Scroll.Offset.Y, Is.GreaterThan(0), "Down scrolls it");
            Window.KeyPress(Key.Home, RawInputModifiers.None, PhysicalKey.Home, null);
            Settle(Window);
            Assert.That(Scroll.Offset.Y, Is.EqualTo(0), "Home back to its beginning");
            Window.KeyPress(Key.End, RawInputModifiers.None, PhysicalKey.End, null);
            Settle(Window);
            Assert.That(Scroll.Offset.Y, Is.EqualTo(Scroll.Extent.Height - Scroll.Viewport.Height).Within(0.5), "End to its end");
            // a window where it fits: no needless stop
            Resize(Window, 1280, 800);
            Settle(Window);
            Assert.That(Scrolls(Scroll), Is.False);
            Assert.That(Scroll.IsTabStop, Is.False);
            In<ComboBox>(Window, "ResultSearchChoice").Focus(NavigationMethod.Tab);
            Settle(Window);
            Window.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
            Settle(Window);
            Assert.That(Focused(Window), Is.Not.SameAs(Scroll), "a summary that fits is not a Tab stop");
            Window.Close();
        }

        // ---- the actions ----

        // the actions keep their state (enabled only for a chosen campsite), and stay in the window; at the least size, where
        // the headless platform's font makes the tab scroll (business-rules-gui §20: a low window or a wide font scrolls the
        // tab instead of squeezing the results), they are reached by the tab's own scroll, the summary and list unchanged
        [AvaloniaTest]
        [TestCase(720, 540)]
        [TestCase(1024, 768)]
        [TestCase(1280, 800)]
        public void TheActions_StayReachable_WithTheirStateForAChosenCampsite(int Width, int Height)
        {
            Folders.Write("Alpha.yaml", ResultsFolders.Search("Alpha", true));
            SearchRunResult Kinds = EveryKind();
            var (Window, Results) = After(Seams(new TestGov(), new ManualTimers(), Run: (_, _, _, _) => Kinds));
            Resize(Window, Width, Height);
            Results.SelectedResult = Results.ResultSearches.Single(R => R.FileName == "Long summary.yaml");
            Settle(Window);
            Button Open = In<Button>(Window, "OpenBookingButton");
            Button[] Actions = { Open, In<Button>(Window, "CopyIdButton"), In<Button>(Window, "CopyLinkButton") };
            Assert.That(Actions.Select(A => A.IsEffectivelyEnabled), Is.All.False, "nothing chosen yet");
            ListBox List = In<ListBox>(Window, "ResultRowsList");
            Results.SelectedRow = Results.SelectedRows.First(Row => Row.HasCampsite);
            Settle(Window);
            Assert.That(Actions.Select(A => A.IsEffectivelyEnabled), Is.All.True, "a campsite chosen: its actions");
            Assert.That(List.Bounds.Height, Is.GreaterThanOrEqualTo(72 - 0.5));
            ScrollViewer Tab = In<ScrollViewer>(Window, "ResultsScroll");
            if (Height >= 768)
            {
                Assert.That(Scrolls(Tab), Is.False, "the tab does not scroll from 1024x768 up");
            }
            else
            {
                Tab.Offset = new Vector(0, Tab.Extent.Height - Tab.Viewport.Height);
                Settle(Window);
            }
            foreach (Button Action in Actions)
            {
                Assert.That(Bottom(Action, Window), Is.LessThanOrEqualTo(Window.ClientSize.Height + 0.5), Action.Name + " in the window");
                Assert.That(Top(Action, Window), Is.GreaterThanOrEqualTo(Bottom(List, Window) - 0.5), Action.Name + " below the list");
                Assert.That(Bottom(Action, Window), Is.LessThanOrEqualTo(Bottom(In<Border>(Window, "ResultsCard"), Window) + 0.5), Action.Name + " inside the card, never cut off");
            }
            Window.Close();
        }
    }
}
