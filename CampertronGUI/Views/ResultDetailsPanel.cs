using Avalonia;
using Avalonia.Controls;
using System;

namespace Campertron.Views
{
    // The Results tab's details between the choice of search ("Results of", above) and the actions (below) (decision D158,
    // PT3's human review, HR-02: a failed result's summary scrolled in a small box under the choice while the empty list
    // below it kept hundreds of pixels). Three children, in this order: the selected result's summary (a scroll viewer), the
    // words said when it has no opening, and its openings list; any of them may be hidden, and Spacing is put between those
    // shown. The summary gets the height it needs, up to all of the room when the result has no opening and up to half of it
    // when it has (the list then never lower than ListMinimum), so it scrolls only when it can't fit there; the words come
    // whole; the list has the rest, a bounded height, so it virtualizes. Ordinary measuring: nothing here reads the window, a
    // view model or a size found after a layout, so one layout pass decides it.
    public sealed class ResultDetailsPanel : Panel
    {
        public static readonly StyledProperty<double> SpacingProperty =
            AvaloniaProperty.Register<ResultDetailsPanel, double>(nameof(Spacing), 6);

        // the openings list's least height while it has rows (the least useful list: two or three rows)
        public static readonly StyledProperty<double> ListMinimumProperty =
            AvaloniaProperty.Register<ResultDetailsPanel, double>(nameof(ListMinimum), 72);

        static ResultDetailsPanel()
        {
            AffectsMeasure<ResultDetailsPanel>(SpacingProperty, ListMinimumProperty);
        }

        public double Spacing
        {
            get => GetValue(SpacingProperty);
            set => SetValue(SpacingProperty, value);
        }

        public double ListMinimum
        {
            get => GetValue(ListMinimumProperty);
            set => SetValue(ListMinimumProperty, value);
        }

        private Control? Summary => Children.Count > 0 ? Children[0] : null;
        private Control? Empty => Children.Count > 1 ? Children[1] : null;
        private Control? List => Children.Count > 2 ? Children[2] : null;

        // the list holds rows (an ItemsControl with items): it keeps its share; without rows its room is the summary's
        private bool ListHasRows => List is ItemsControl Items && Items.ItemCount > 0;

        // the height the list keeps whatever the summary needs, of Room (the height without the words and the gaps)
        private double ListLeast(double Room) => ListHasRows ? Math.Min(Room, Math.Max(ListMinimum, Room / 2)) : 0;

        // a part that takes its place and a gap before the next: the summary and the words when shown, the list when it has
        // rows (a list without rows takes no gap: its room is the summary's)
        private bool Takes(Control? Part) => Part != null && Part.IsVisible && (!ReferenceEquals(Part, List) || ListHasRows);

        private double Gaps()
        {
            int Shown = (Takes(Summary) ? 1 : 0) + (Takes(Empty) ? 1 : 0) + (Takes(List) ? 1 : 0);
            return Shown > 1 ? Spacing * (Shown - 1) : 0;
        }

        protected override Size MeasureOverride(Size Available)
        {
            double Width = Available.Width;
            double Gap = Gaps();
            double Words = 0;
            if (Empty != null)
            {
                Empty.Measure(new Size(Width, double.PositiveInfinity));
                Words = Empty.IsVisible ? Empty.DesiredSize.Height : 0;
            }
            if (double.IsInfinity(Available.Height))
            {
                // no bound (never in the tab, whose frame fills its viewport): each part as high as it wants
                Summary?.Measure(new Size(Width, double.PositiveInfinity));
                List?.Measure(new Size(Width, double.PositiveInfinity));
                return new Size(WidestOf(Width), (Summary?.DesiredSize.Height ?? 0) + Words + (List?.DesiredSize.Height ?? 0) + Gap);
            }
            double Room = Math.Max(0, Available.Height - Words - Gap);
            double SummaryHeight = 0;
            if (Summary != null)
            {
                Summary.Measure(new Size(Width, Math.Max(0, Room - ListLeast(Room))));
                SummaryHeight = Summary.IsVisible ? Summary.DesiredSize.Height : 0;
            }
            List?.Measure(new Size(Width, Math.Max(0, Room - SummaryHeight)));
            return new Size(WidestOf(Width), Available.Height);
        }

        protected override Size ArrangeOverride(Size Final)
        {
            double Width = Final.Width;
            double Gap = Spacing;
            double Words = Empty != null && Empty.IsVisible ? Empty.DesiredSize.Height : 0;
            double Room = Math.Max(0, Final.Height - Words - Gaps());
            double SummaryHeight = Summary != null && Summary.IsVisible ? Math.Min(Summary.DesiredSize.Height, Math.Max(0, Room - ListLeast(Room))) : 0;
            double Top = 0;
            bool Placed = false;
            // each part below the last one placed, a gap between two that take their place; the list in the rest
            void Place(Control? Part, double Height, bool Rest)
            {
                if (Part == null)
                {
                    return;
                }
                bool Counts = Takes(Part);
                if (Counts && Placed)
                {
                    Top += Gap;
                }
                Part.Arrange(new Rect(0, Top, Width, Rest ? Math.Max(0, Final.Height - Top) : Height));
                if (Counts)
                {
                    Top += Height;
                    Placed = true;
                }
            }
            Place(Summary, SummaryHeight, false);
            Place(Empty, Words, false);
            Place(List, 0, true);
            return Final;
        }

        // the width the parts want, never more than there is (an unbounded width: the widest part's)
        private double WidestOf(double Width)
        {
            if (!double.IsInfinity(Width))
            {
                return Width;
            }
            double Widest = 0;
            foreach (Control Child in Children)
            {
                Widest = Math.Max(Widest, Child.DesiredSize.Width);
            }
            return Widest;
        }
    }
}
