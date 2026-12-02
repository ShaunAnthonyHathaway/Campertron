using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Campertron.ViewModels;
using System;
using System.ComponentModel;
using System.Threading.Tasks;

namespace Campertron.Views
{
    public partial class ResultsView : UserControl
    {
        // the least height of the results card (the choice of search, a summary line, the list's minimum and the actions)
        internal const double ResultsCardMinHeight = 260;

        public ResultsView()
        {
            InitializeComponent();
            ResultsScroll.PropertyChanged += (_, e) =>
            {
                if (e.Property == ScrollViewer.ViewportProperty)
                {
                    FitFrame();
                }
            };
            RunCard.SizeChanged += (_, _) => FitFrame();
            // D106: the two-column layout gives the run card its own column, so the heights are fitted again when it changes
            ResultsColumn.PropertyChanged += (_, e) =>
            {
                if (e.Property == ResponsiveColumns.IsWideProperty)
                {
                    Fit(Bounds.Height);
                }
            };
            // D158 (PT3's HR-02) and D159 (HR-02-R1): the summary takes the focus only while it scrolls, never a needless stop or
            // a click's target; focused, the arrow keys, Page Up and Page Down, Home and End scroll it (SummaryKeyDown), so its
            // hidden lines are reachable by the keyboard. Its extent or viewport changes with another result, a new run's and a
            // resize, so each of them decides it again (FitSummaryFocus)
            ResultSummaryScroll.PropertyChanged += (_, e) =>
            {
                if (e.Property == ScrollViewer.ExtentProperty || e.Property == ScrollViewer.ViewportProperty)
                {
                    FitSummaryFocus();
                }
            };
            ResultSummaryScroll.KeyDown += SummaryKeyDown;
        }

        // D159 (PT3's HR-02-R1): one state, SummaryScrolls, decides whether the summary can take the focus: focusable (a
        // click's, and its automation peer's keyboard focusability, follow it) and a Tab stop, both while it scrolls and
        // neither while everything fits. A summary that stops scrolling while it has the focus first gives it to the choice
        // above it ("Results of": the control before it in the reading and Tab order, there and enabled whenever the summary
        // is), shown as a keyboard focus; where that can't take it, no control keeps a focus it can't use
        private void FitSummaryFocus()
        {
            bool Scrolls = SummaryScrolls;
            if (!Scrolls && ResultSummaryScroll.IsFocused && !ResultSearchChoice.Focus(NavigationMethod.Tab))
            {
                TopLevel.GetTopLevel(this)?.FocusManager?.Focus(null);
            }
            ResultSummaryScroll.Focusable = Scrolls;
            ResultSummaryScroll.IsTabStop = Scrolls;
        }

        // the focused summary itself (not a text inside it that has the focus), while it scrolls, without a modifier
        private void SummaryKeyDown(object? Sender, KeyEventArgs e)
        {
            if (!ReferenceEquals(e.Source, ResultSummaryScroll) || !SummaryScrolls || e.KeyModifiers != KeyModifiers.None)
            {
                return;
            }
            switch (e.Key)
            {
                case Key.Up: ResultSummaryScroll.LineUp(); break;
                case Key.Down: ResultSummaryScroll.LineDown(); break;
                case Key.PageUp: ResultSummaryScroll.PageUp(); break;
                case Key.PageDown: ResultSummaryScroll.PageDown(); break;
                case Key.Home: ResultSummaryScroll.ScrollToHome(); break;
                case Key.End: ResultSummaryScroll.ScrollToEnd(); break;
                default: return;
            }
            e.Handled = true;
        }

        // the selected result's summary needs more height than it has (it scrolls)
        internal bool SummaryScrolls => ResultSummaryScroll.Extent.Height > ResultSummaryScroll.Viewport.Height + 0.5;

        // D158 (PT3's HR-02): another result (chosen, or a new run's), and each time the tab is shown again (its content back
        // in the window), is shown from the beginning of its summary: a scroll kept from before never hides its first lines
        // under the choice. A resize keeps a scroll that is still valid (the scroll viewer clamps it, to the top once
        // everything fits)
        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            ShowSummaryFromTop();
        }

        private void ShowSummaryFromTop()
        {
            if (ResultSummaryScroll.Offset.Y != 0)
            {
                ResultSummaryScroll.Offset = new Vector(ResultSummaryScroll.Offset.X, 0);
            }
        }

        // The booking page opens through the platform's launcher (Avalonia's ILauncher: a checked https link to show, no
        // command line, no shell), and copies go to the clipboard, both only on the user's action; a view model that
        // already has them (tests) keeps its own.
        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
            if (_Watched != null)
            {
                _Watched.PropertyChanged -= ViewModel_PropertyChanged;
                _Watched = null;
            }
            if (DataContext is ResultsViewModel ViewModel)
            {
                ViewModel.LinkLauncher ??= Launch;
                ViewModel.CopyText ??= Copy;
                _Watched = ViewModel;
                ViewModel.PropertyChanged += ViewModel_PropertyChanged;
            }
            Fit(Bounds.Height);
        }

        private ResultsViewModel? _Watched;

        private void ViewModel_PropertyChanged(object? Sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ResultsViewModel.HasResults))
            {
                Fit(Bounds.Height);
            }
            if (e.PropertyName is nameof(ResultsViewModel.SelectedResult) or nameof(ResultsViewModel.ResultSearches) or nameof(ResultsViewModel.RunIssueLines))
            {
                ShowSummaryFromTop();
            }
        }

        private async Task<bool> Launch(Uri Link)
        {
            TopLevel? Top = TopLevel.GetTopLevel(this);
            return Top != null && await Top.Launcher.LaunchUriAsync(Link);
        }

        private Task<bool> Copy(string Text)
        {
            return CampgroundDetailsView.CopyTextAsync(TopLevel.GetTopLevel(this)?.Clipboard, Text);
        }

        // A low window keeps the result list usable: the list of search files gets smaller, and smaller still once there are
        // results (it scrolls; Start stays where it is). The controls above the result list (Start, Cancel, the status) keep
        // their size. In the two-column layout (D106) the run card has a column of its own beside the results, so its list of
        // search files may take more of the height. The selected result's summary is not sized here since D158 (PT3's HR-02):
        // ResultDetailsPanel gives it the room the results card has, no longer a share of the window's height.
        protected override void OnSizeChanged(SizeChangedEventArgs e)
        {
            base.OnSizeChanged(e);
            Fit(e.NewSize.Height);
        }

        // The frame fills the viewport, so the result list's star row is bounded (virtualization needs a bounded height); with
        // results it is never lower than the run card and the results card's least height (side by side in the two-column
        // layout, D106: the higher of the two), so a low window (or a wide font) scrolls the tab instead of squeezing the list
        // under the actions.
        private void FitFrame()
        {
            double Viewport = ResultsScroll.Viewport.Height;
            if (Viewport <= 0)
            {
                return;
            }
            bool Results = (DataContext as ResultsViewModel)?.HasResults == true;
            double Least = !Results ? 0
                : ResultsColumn.IsWide ? Math.Max(RunCard.Bounds.Height, ResultsCardMinHeight) + 8
                : RunCard.Bounds.Height + 8 + ResultsCardMinHeight + 8;
            double Wanted = Math.Max(Viewport, Least);
            if (Math.Abs(ResultsFrame.Height - Wanted) > 0.5 || double.IsNaN(ResultsFrame.Height))
            {
                ResultsFrame.Height = Wanted;
            }
        }

        private void Fit(double Height)
        {
            FitFrame();
            if (Height <= 0)
            {
                return;
            }
            bool Results = (DataContext as ResultsViewModel)?.HasResults == true;
            SearchChoicesScroll.MaxHeight = ResultsColumn.IsWide ? Math.Clamp(Height * 0.5, 64, 640)
                : Results ? Math.Clamp(Height * 0.1, 44, 180) : Math.Clamp(Height * 0.3, 64, 320);
        }
    }
}
