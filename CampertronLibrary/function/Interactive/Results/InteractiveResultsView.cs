using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Interactive.Campgrounds;
using RW = CampertronLibrary.function.Forms.ResultsWording;
using W = CampertronLibrary.function.Interactive.Results.InteractiveResultsWording;

namespace CampertronLibrary.function.Interactive.Results
{
    // The last run's results at a terminal (v0.4.0's phase 10, D126; business-rules §43): the session's shared ResultsOutcome,
    // which is read only (nothing here searches, reads a file or the campground data, or asks recreation.gov again):
    //  - its status line (the summary and the elapsed time), when it ended (ResultsWording.EndedAgo, when it is looked at
    //    later), its problems, and a choice of its searches when there are several (each by the shared ChoiceLabel);
    //  - a search's result in the shared words (its status, campground, counts, months checked and not checked, problems
    //    and warnings, why nothing is listed) and its rows a page at a time (the shared ResultsListing, PageSize openings or
    //    stays, in its order: single nights by night and campsite ID, consecutive nights by campsite with its stays), each
    //    row by its shared accessible name, with the shared Next rows and Previous rows and the range shown (never a
    //    silent cut);
    //  - a row's campsite: its shared texts, and its booking link only as the shared BookingLink accepts it (ResultsLink),
    //    written as plain text alone on its line so the terminal can copy it, else the shared words why it is not shown;
    //    its ID alone on request. No browser is opened and nothing is copied by Campertron (a terminal has no clipboard).
    // Every text of the results reaches the terminal with its control characters replaced.
    internal static class InteractiveResultsView
    {
        // JustEnded: the run's end was just said, so its status line is not said again
        internal static ListEnd Show(InteractivePrompts Prompts, InteractiveResultsState State, bool JustEnded)
        {
            if (State.Outcome is not ResultsOutcome Outcome)
            {
                Prompts.Say(W.NoResultsYet);
                return ListEnd.Back;
            }
            //since D130 (PT1): the last run's results, one search's rows and a campsite are each a screen of their own
            InteractiveScreen Here = Prompts.Screen();
            while (true)
            {
                Here.Show();
                Prompts.Heading(RW.LastRunHeading);
                if (!JustEnded)
                {
                    if (State.Status != null)
                    {
                        Prompts.Say(InteractiveResults.Safe(State.Status));
                    }
                    Prompts.Say(RW.EndedAgo(InteractiveResults.Seams.Time.GetElapsedTime(State.OutcomeEndedAt)));
                }
                JustEnded = false;
                foreach (string Line in Outcome.IssueLines)
                {
                    Prompts.Say(InteractiveResults.Safe(Line));
                }
                if (Outcome.Searches.Count == 1)
                {
                    return ShowSearch(Prompts, Outcome.Searches[0], W.BackToResults);
                }
                var Choices = Outcome.Searches.Select(S => InteractiveResults.Safe(S.ChoiceLabel)).Append(W.BackToResults).ToList();
                if (Outcome.Searches.Count > 0)
                {
                    Prompts.Say(W.ChooseSearch);
                }
                PromptResult<int> Picked = Prompts.Choose(RW.ResultsOfName, Choices, ChoiceStart.FirstMarked);
                if (Picked.End == PromptEnd.EndOfInput || Picked.End == PromptEnd.Unavailable)
                {
                    return ListEnd.EndOfInput;
                }
                if (!Picked.IsAnswered || Picked.Value == Choices.Count - 1)
                {
                    return ListEnd.Back;
                }
                if (ShowSearch(Prompts, Outcome.Searches[Picked.Value], W.BackToSearches) == ListEnd.EndOfInput)
                {
                    return ListEnd.EndOfInput;
                }
            }
        }

        // one search's result and its rows, a page at a time, until Back (BackLabel), Esc, Ctrl+C or the end of the input.
        // Lines: what is said of the search above its rows instead of a run's (since v0.4.0's phase 11, D127: the monitoring's
        // last check, whose search has no run of its own: the shared words the web UI's monitoring page shows)
        internal static ListEnd ShowSearch(InteractivePrompts Prompts, ResultSearchViewModel Search, string BackLabel, IReadOnlyList<string>? Lines = null)
        {
            //the first row of the page shown, counted from 0, and where the pages before it began (since D182 a page's size
            //follows the screen, PS-14: the next page begins after the last row shown, the previous page is the one that was)
            int FirstUnit = 0;
            var Earlier = new Stack<int>();
            InteractiveScreen Here = Prompts.Screen();
            int ShownFirst = FirstUnit;
            while (true)
            {
                if (FirstUnit != ShownFirst)
                {
                    //another page of the rows: a new screen
                    Here = Prompts.Screen();
                }
                Here.Show();
                Prompts.Heading(InteractiveResults.Safe(Search.Title));
                foreach (string Line in Lines ?? new[] { Search.StatusText, Search.CampgroundText, Search.CountsText, Search.MonthsText }.Concat(Search.IssueLines))
                {
                    Prompts.Say("  " + InteractiveResults.Safe(Line), "    ");
                }
                if (Lines == null && Search.HasEmptyText)
                {
                    Prompts.Say("  " + Search.EmptyText, "    ");
                }
                //since D182 (PS-14): the largest page the screen can mark (InteractivePrompts.PartSize), judged by the choices
                //that page would show: its rows from FirstUnit on, the next page, the previous one and the way back. On a
                //terminal that marks nothing every page has W.PageSize rows, and these are the pages as they always were
                (ResultsListing Listing, List<(ResultsListingGroup Group, ResultsListingItem Item)> Rows, List<string> Choices, int NextAt, int PreviousAt) PageOf(int Size)
                {
                    ResultsListing Listing = ResultsListing.From(Search, FirstUnit, Size);
                    var Rows = new List<(ResultsListingGroup Group, ResultsListingItem Item)>();
                    foreach (ResultsListingGroup Group in Listing.Groups)
                    {
                        foreach (ResultsListingItem Item in Group.Items)
                        {
                            Rows.Add((Group, Item));
                        }
                    }
                    var Choices = Rows.Select(R => InteractiveResults.Safe(RowOf(R.Item).AccessibleName)).ToList();
                    int NextAt = Listing.HasNext ? Choices.Count : -1;
                    if (Listing.HasNext)
                    {
                        Choices.Add(RW.NextRows);
                    }
                    int PreviousAt = Listing.HasPrevious ? Choices.Count : -1;
                    if (Listing.HasPrevious)
                    {
                        Choices.Add(RW.PreviousRows);
                    }
                    Choices.Add(BackLabel);
                    return (Listing, Rows, Choices, NextAt, PreviousAt);
                }
                int PageSize = Prompts.PartSize(W.PageSize, Size => PageOf(Size).Choices);
                (ResultsListing Listing, List<(ResultsListingGroup Group, ResultsListingItem Item)> Rows, List<string> Choices, int NextAt, int PreviousAt) = PageOf(PageSize);
                ShownFirst = FirstUnit;
                if (Listing.RangeText != null)
                {
                    Prompts.Say(Listing.RangeText);
                }
                if (Rows.Count > 0)
                {
                    Prompts.Say(W.ChooseCampsite);
                }
                PromptResult<int> Picked = Prompts.Choose(RW.OpeningsName, Choices, ChoiceStart.FirstMarked);
                if (Picked.End == PromptEnd.EndOfInput || Picked.End == PromptEnd.Unavailable)
                {
                    return ListEnd.EndOfInput;
                }
                if (!Picked.IsAnswered || Picked.Value == Choices.Count - 1)
                {
                    return ListEnd.Back;
                }
                if (Picked.Value == NextAt)
                {
                    //the row after this page's last
                    Earlier.Push(FirstUnit);
                    FirstUnit += PageSize;
                }
                else if (Picked.Value == PreviousAt)
                {
                    //the page shown before this one, where it began
                    FirstUnit = Earlier.Count > 0 ? Earlier.Pop() : Math.Max(0, FirstUnit - PageSize);
                }
                else if (Campsite(Prompts, Rows[Picked.Value].Group, Rows[Picked.Value].Item) == ListEnd.EndOfInput)
                {
                    return ListEnd.EndOfInput;
                }
            }
        }

        private static ResultRow RowOf(ResultsListingItem Item) => (ResultRow?)Item.Opening ?? Item.Stay!;

        // a row's campsite: its texts, its booking link (or why there is none) and its ID, until Back
        private static ListEnd Campsite(InteractivePrompts Prompts, ResultsListingGroup Group, ResultsListingItem Item)
        {
            ResultRow Row = RowOf(Item);
            //an opening's link is its own; a stay's is its campsite's (the group's), as the shared listing gives them
            ResultsLink? Link = Item.Link ?? Group.Link;
            InteractiveScreen Here = Prompts.Screen();
            while (true)
            {
                Here.Show();
                Prompts.Heading(InteractiveResults.Safe(Row.CampsiteTitle ?? W.Campsite));
                Prompts.Say("  " + W.CampsiteIdLabel + ": " + InteractiveResults.Safe(Row.CampsiteId), "    ");
                if (Item.Opening is ResultOpeningRow Opening)
                {
                    Prompts.Say("  " + InteractiveResults.Safe(Opening.AccessibleName), "    ");
                    if (Opening.Stay is ResultAcrossStayRow AcrossStay)
                    {
                        //TD-65: the consecutive stay across campsites this night belongs to
                        Prompts.Say("  " + W.StayLabel + ": " + InteractiveResults.Safe(AcrossStay.Text), "    ");
                        Prompts.Say("  " + InteractiveResults.Safe(AcrossStay.EveryNightText), "    ");
                    }
                }
                if (Item.Stay is ResultStayRow Stay)
                {
                    Prompts.Say("  " + W.StayLabel + ": " + InteractiveResults.Safe(Stay.Text), "    ");
                    if (Group.Site is ResultSiteRow Site)
                    {
                        Prompts.Say("  " + W.StaysLabel + ": " + InteractiveResults.Safe(Site.StaysText), "    ");
                        if (Site.HasDetails)
                        {
                            Prompts.Say("  " + W.DetailsLabel + ": " + InteractiveResults.Safe(Site.Details), "    ");
                        }
                    }
                }
                bool Shown = Link?.Href != null;
                if (Shown)
                {
                    Prompts.Say(InteractiveResults.Safe(Link!.Text) + ":");
                    Alone(Prompts, Link.Href!);
                }
                else
                {
                    Prompts.Say(RW.NoBookingLink);
                }
                var Choices = new List<string>();
                if (Shown)
                {
                    Choices.Add(W.ShowLink);
                }
                Choices.Add(W.ShowId);
                Choices.Add(W.BackToRows);
                PromptResult<int> Picked = Prompts.Choose(W.Choices, Choices, ChoiceStart.FirstMarked);
                if (Picked.End == PromptEnd.EndOfInput || Picked.End == PromptEnd.Unavailable)
                {
                    return ListEnd.EndOfInput;
                }
                if (!Picked.IsAnswered || Picked.Value == Choices.Count - 1)
                {
                    return ListEnd.Back;
                }
                Prompts.Say(W.CopyHow);
                Alone(Prompts, Shown && Picked.Value == 0 ? Link!.Href! : Row.CampsiteId ?? string.Empty);
            }
        }

        // a link or an ID alone on its line, never wrapped or indented, so the terminal copies it whole
        private static void Alone(InteractivePrompts Prompts, string Text)
        {
            Prompts.Terminal.WriteLine(InteractiveResults.Safe(Text));
            Prompts.Wrote();
        }
    }
}
