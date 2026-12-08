using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Interactive.Settings;
using CampertronLibrary.function.Transfer.Apply;
using CampertronLibrary.function.Transfer.Beam.Flow;
using W = CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording;

namespace CampertronLibrary.function.Interactive.Transfer
{
    // The interactive console's Export and Import (v0.4.0's phase 17, D136; business-rules §43; v0.4.0-settings-transfer.md
    // §Console adapter): an adapter of the transfer core and nothing more. Export (InteractiveTransferExport) and Import
    // (InteractiveTransferImport) show the core's offer, choices, preview and results and hand it the user's answers; every rule
    // is the core's: what a package may hold and why a secret can't be chosen (TransferExport, TransferExportChoices), the
    // package, its encryption and the passphrase's rules (TransferExport.Build, TransferPackageReader), the package's file and
    // its path (TransferPackageFile), what of a package is taken (TransferImportSelection), the candidate, the outputTo gate,
    // the preview and its revision (TransferImport.Preview), the apply with its lock, backup set, secret files, order,
    // read-back and rollback (TransferApply.Apply). No allow-list, cryptography, YAML, validation, writer, secret file, backup,
    // lock or rollback of its own, and no word a step of both other UIs will show: those are the core's (TransferFlowWording).
    //  - Entering it, its menu and Back read nothing but where the settings folder is (as Status finds it): no secret, package,
    //    backup or lock; nothing is written, started, stopped, searched or refreshed.
    //  - It is reached only from the main menu: no argument exports or imports (D132 point 7, open question #66).
    //  - Back, Esc and Ctrl+C at its menu go back to the main menu; the end of the input ends the console.
    internal static class InteractiveTransfer
    {
        // the console's own facts and waits (tests only change them)
        internal static InteractiveTransferSeams Seams = new InteractiveTransferSeams();

        private static readonly SettingsMenuWords Words = new SettingsMenuWords(W.Title, W.Choices, W.BackToExportAndImport, W.NoFolder, W.FolderMissing, W.ContainerFolderMissing);

        // the main menu's Export and Import
        internal static InteractiveStep Run(InteractiveSession Session)
        {
            InteractivePrompts Prompts = Session.Prompts;
            //a screen of its own, started on a cleared screen on arrival and on each return to it (D130)
            InteractiveScreen Here = Prompts.Screen();
            //since v0.4.0's phase 22 (D150): Beam's send and receive, beside Export and Import
            var Choices = new List<string> { W.Export, W.Import, BeamFlowWording.Send, BeamFlowWording.Receive, InteractiveSettingsWording.BackToMainMenu };
            while (true)
            {
                Here.Show();
                Prompts.Heading(W.Title);
                Prompts.Say(W.Note);
                Prompts.Say(W.BeamNote);
                PromptResult<int> Picked = Prompts.Choose(W.Choices, Choices, ChoiceStart.FirstMarked);
                if (Picked.End == PromptEnd.EndOfInput || Picked.End == PromptEnd.Unavailable)
                {
                    return InteractiveStep.EndOfInput;
                }
                if (!Picked.IsAnswered || Picked.Value == 4)
                {
                    //Back, Esc or Ctrl+C: the main menu again
                    return InteractiveStep.Done;
                }
                //the settings folder as it is now, each time: never created here
                string? Settings = InteractiveSettingsMenu.SettingsFolder(Session, Words);
                if (Settings == null)
                {
                    continue;
                }
                InteractiveStep Step = Picked.Value switch
                {
                    0 => InteractiveTransferExport.Run(Session, Settings, Seams),
                    1 => InteractiveTransferImport.Run(Session, Settings, Seams),
                    2 => InteractiveBeam.Send(Session, Settings, Seams),
                    _ => InteractiveBeam.Receive(Session, Settings, Seams)
                };
                if (Step == InteractiveStep.EndOfInput || Step == InteractiveStep.Stopped)
                {
                    return Step;
                }
            }
        }

        // the search files of an export's or an import's choices, a part of PartSize at a time on a screen of their own (so a
        // folder or a package with many is never one long list): a number includes or leaves out one, and every one can be
        // included or left out at once. Done, Esc and Ctrl+C go back; false at the end of the input. The names are shown with
        // their control characters replaced
        internal const int PartSize = 25;

        internal static bool ChooseSearches(InteractivePrompts Prompts, IReadOnlyList<string> Names, Func<string, bool> IsChosen, Action<string, bool> Choose, Action<bool> ChooseAll)
        {
            InteractiveScreen Here = Prompts.Screen();
            int First = 0;
            //where the parts before the one shown began (D182, PS-14), so the previous part is the one that was shown
            var Earlier = new Stack<int>();
            bool Again = false;
            while (true)
            {
                //since D158 (PT3's HR-01): a round after a choice that stays here (a file included or left out, all of them,
                //another part) is drawn again whole where the terminal can, never one more copy below the last
                if (Again)
                {
                    Here.Redraw();
                }
                else
                {
                    Here.Show();
                }
                Again = true;
                //since D182 (PS-14): the largest part the screen can mark (InteractivePrompts.PartSize), judged by the choices
                //that part would show: its search files, include all, leave all out, the next part, the previous one and Done
                (List<string> Options, int Last, int IncludeAll, int Next, int Previous) Part(int Files)
                {
                    int Last = Math.Min(First + Files, Names.Count);
                    var Options = new List<string>();
                    for (int At = First; At < Last; At++)
                    {
                        Options.Add(W.SearchChoice(InteractiveSettingsForm.Visible(Names[At]), IsChosen(Names[At])));
                    }
                    int IncludeAll = Options.Count;
                    Options.Add(W.IncludeAll);
                    Options.Add(W.LeaveAllOut);
                    int Next = Last < Names.Count ? Options.Count : -1;
                    if (Next >= 0)
                    {
                        Options.Add(W.NextPart);
                    }
                    int Previous = First > 0 ? Options.Count : -1;
                    if (Previous >= 0)
                    {
                        Options.Add(W.PreviousPart);
                    }
                    Options.Add(W.Done);
                    return (Options, Last, IncludeAll, Next, Previous);
                }
                int Size = Prompts.PartSize(PartSize, Files => Part(Files).Options);
                (List<string> Options, int Last, int IncludeAll, int Next, int Previous) = Part(Size);
                Prompts.Say(W.Part(First + 1, Last, Names.Count));
                //the search files check and uncheck: nothing is marked (D166)
                PromptResult<int> Picked = Prompts.Choose(W.ChooseSearches, Options, ChoiceStart.NothingMarked);
                if (Picked.End == PromptEnd.EndOfInput || Picked.End == PromptEnd.Unavailable)
                {
                    return false;
                }
                if (!Picked.IsAnswered || Picked.Value == Options.Count - 1)
                {
                    return true;
                }
                int Chosen = Picked.Value;
                if (Chosen < IncludeAll)
                {
                    string Name = Names[First + Chosen];
                    Choose(Name, !IsChosen(Name));
                }
                else if (Chosen == IncludeAll)
                {
                    ChooseAll(true);
                }
                else if (Chosen == IncludeAll + 1)
                {
                    ChooseAll(false);
                }
                else if (Chosen == Next)
                {
                    Earlier.Push(First);
                    First += Size;
                }
                else if (Chosen == Previous)
                {
                    //the part shown before this one, where it began (a part's size can differ with the screen's height)
                    First = Earlier.Count > 0 ? Earlier.Pop() : Math.Max(0, First - Size);
                }
            }
        }

        // a sentence the console shows with its severity's word first, as every result of it is shown (MessageSeverity), its
        // control characters replaced
        internal static void Result(InteractivePrompts Prompts, string Text, string Severity) =>
            Prompts.Say(Shown(Text, Severity));

        // since D158 (PT3's HR-01): a choice's own sentence (a secret that can't be chosen), said once at the top of its screen
        // drawn again (InteractivePrompts.Carry, Redraw), in the same words as Result's; where the screen is not drawn again it
        // comes just where Result would have put it
        internal static void CarryResult(InteractivePrompts Prompts, string Text, string Severity) =>
            Prompts.Carry(Shown(Text, Severity));

        private static string Shown(string Text, string Severity) => InteractiveSettingsForm.Visible(MessageSeverity.AccessibleText(Text, Severity));

        // this console's facts an apply asks for after its confirmation and before its lock (TransferApplyHost)
        internal static TransferApplyHost Host(InteractiveSession Session, InteractiveTransferSeams Seams) => new TransferApplyHost(
            Seams.HasUnsavedChanges,
            Seams.IsRefreshing,
            () => Seams.IsMonitoringStarting(Session));

        // this console's monitoring is starting: its controller starts or restarts it (a start reads the settings files then)
        internal static bool MonitoringStarting(InteractiveSession Session) =>
            Session.Monitoring?.Controller.View().Busy is MonitoringControlBusy.Starting or MonitoringControlBusy.Restarting;
    }
}
