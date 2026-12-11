using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Interactive.Settings;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronLibrary.function.Transfer.Files;
using CampertronLibrary.function.Transfer.Flow;
using F = CampertronLibrary.function.Transfer.Flow.TransferFlowWording;
using W = CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording;

namespace CampertronLibrary.function.Interactive.Transfer
{
    // The interactive console's Import (v0.4.0's phase 17, D136; v0.4.0-settings-transfer.md §Console adapter): a typed path
    // (TransferPackageFile's rules and bounded read), the shared reader (TransferPackageReader.Open, and for an encrypted package
    // Unlock with the passphrase typed without echo: one sentence for a wrong passphrase and a changed package), the package's
    // facts, the shared choices (TransferImportSelection: every file and secret at first, a secret only with its file), the
    // core's preview of the candidate (TransferImport.Preview, built again whenever it is shown, from the saved folder as it is
    // then), its sentences in their order a part at a time, the confirmation (No by default) and the core's apply
    // (TransferApply.Apply with this console's facts, InteractiveTransfer.Host), whose result is said in its own words.
    //  - Nothing is written before the confirmation; the apply can't be cancelled once it began (InteractiveTransferOperation),
    //    and it ends applied or rolled back.
    //  - A preview is confirmed and applied once: a refused apply comes back to the choices, and the next apply is of a preview
    //    built again. Nothing of a preview or a package is kept after Import is left.
    //  - It never starts, stops or restarts the monitoring, runs a search, sends a test or opens an editor afterwards.
    internal static class InteractiveTransferImport
    {
        // how many of the preview's sentences are shown before "Press Enter to continue."
        internal const int PreviewPart = 20;

        private enum Next
        {
            Continue,
            Back,
            EndOfInput
        }

        internal static InteractiveStep Run(InteractiveSession Session, string Settings, InteractiveTransferSeams Seams)
        {
            InteractivePrompts Prompts = Session.Prompts;
            InteractiveScreen Here = Prompts.Screen();
            Here.Show();
            Prompts.Heading(W.ImportTitle);
            Prompts.Say(F.ImportExplanation);
            (Next Opened, TransferPackage? Package, InteractiveStep After) = AskPackage(Prompts, Seams);
            if (After != InteractiveStep.Done)
            {
                return After;
            }
            if (Opened == Next.EndOfInput)
            {
                return InteractiveStep.EndOfInput;
            }
            if (Opened == Next.Back || Package == null)
            {
                return InteractiveStep.Done;
            }
            //since D191: the package read, the screen starts again from its title where the terminal can draw it again (the
            //path and the passphrase answered, what reading it said kept after the explanation), then the package's words
            Here.Redraw(() =>
            {
                Prompts.Heading(W.ImportTitle);
                Prompts.Say(F.ImportExplanation);
            });
            Prompts.Heading(W.PackageHeading);
            Prompts.Say(TransferImportWording.PackageWords(Package));
            //since D158 (PT3's HR-01): the screen's top, written again when a choice draws the screen again (not the package's
            //question: its answer is the package shown)
            Action Top = () =>
            {
                Prompts.Heading(W.ImportTitle);
                Prompts.Say(F.ImportExplanation);
                Prompts.Heading(W.PackageHeading);
                Prompts.Say(TransferImportWording.PackageWords(Package));
            };
            return ImportPackage(Session, Settings, Seams, Here, Package, Top);
        }

        // An import once its package was read (v0.4.0's phase 22, D150: shared by an Import's file and a Beam delivery, so both
        // go through the same choices, preview, confirmation and apply): the package's counts, the choices, the core's preview,
        // the confirmation (No by default) and the core's apply. Use: for a Beam delivery, its package for each preview and each
        // apply (BeamReceivedPackage.Use), null once it was not used for 15 minutes; Gone is then said and nothing is applied.
        // Top (since D158): the screen's top above the package's counts, written again when a choice draws the screen again
        internal static InteractiveStep ImportPackage(InteractiveSession Session, string Settings, InteractiveTransferSeams Seams, InteractiveScreen Here, TransferPackage Package,
            Action Top, Func<TransferPackage?>? Use = null, string? Gone = null)
        {
            InteractivePrompts Prompts = Session.Prompts;
            var Selection = new TransferImportSelection(Package);
            Prompts.Say(F.Holds(Selection.Files.Count, Selection.Searches.Count, Selection.Secrets.Count));
            Action Whole = () =>
            {
                Top();
                Prompts.Say(F.Holds(Selection.Files.Count, Selection.Searches.Count, Selection.Secrets.Count));
            };
            while (true)
            {
                Next Chosen = Choose(Prompts, Here, Selection, Whole);
                if (Chosen == Next.EndOfInput)
                {
                    return InteractiveStep.EndOfInput;
                }
                if (Chosen == Next.Back)
                {
                    return InteractiveStep.Done;
                }
                if (Use != null && Use() == null)
                {
                    InteractiveTransfer.Result(Prompts, Gone ?? F.NothingImported, MessageSeverity.Warning);
                    return InteractiveStep.Done;
                }
                //the candidate and its preview, from the saved folder as it is now and these choices
                TransferPreview Preview = TransferImport.Preview(Settings, Package, Selection.Choices(), SearchPlace.Menu);
                ShowPreview(Prompts, Preview);
                var Options = new List<string>();
                if (Preview.CanApply)
                {
                    Options.Add(W.ApplyChoice);
                }
                Options.Add(W.ChangeChoices);
                Options.Add(W.BackToExportAndImport);
                //Apply asks for a y ([y/N]) before anything is written: the first choice marked (D166)
                PromptResult<int> Picked = Prompts.Choose(W.PreviewHeading, Options, ChoiceStart.FirstMarked);
                if (Picked.End == PromptEnd.EndOfInput || Picked.End == PromptEnd.Unavailable)
                {
                    return InteractiveStep.EndOfInput;
                }
                if (!Picked.IsAnswered || Options[Picked.Value] == W.ChangeChoices)
                {
                    continue;
                }
                if (Options[Picked.Value] == W.BackToExportAndImport)
                {
                    return InteractiveStep.Done;
                }
                PromptResult<bool> Apply = Prompts.Confirm(W.ApplyQuestion, false);
                if (Apply.End == PromptEnd.EndOfInput || Apply.End == PromptEnd.Unavailable)
                {
                    return InteractiveStep.EndOfInput;
                }
                if (!Apply.IsAnswered || !Apply.Value)
                {
                    InteractiveTransfer.Result(Prompts, F.NothingImported, MessageSeverity.Info);
                    continue;
                }
                if (Use != null && Use() == null)
                {
                    InteractiveTransfer.Result(Prompts, Gone ?? F.NothingImported, MessageSeverity.Warning);
                    return InteractiveStep.Done;
                }
                TransferApplyHost Host = InteractiveTransfer.Host(Session, Seams);
                TransferApplyResult Result = InteractiveTransferOperation.Run(Prompts, Seams, "apply", F.Applying, F.StillApplying,
                    () => TransferApply.Apply(Preview, Preview.Revision, Host), out InteractiveStep AfterApply);
                ShowResult(Prompts, Result);
                if (AfterApply != InteractiveStep.Done)
                {
                    return AfterApply;
                }
                if (Result.Outcome == TransferApplyOutcome.Refused)
                {
                    //nothing was written: back to the choices, and the next apply is of a preview built again
                    continue;
                }
                return InteractiveStep.Done;
            }
        }

        // the package: a typed path, its bytes (bounded), the shared reader, and for an encrypted one its passphrase, asked
        // without echo up to the prompts' number of attempts. A refusal is said in the core's words and the path asked again
        private static (Next, TransferPackage?, InteractiveStep) AskPackage(InteractivePrompts Prompts, InteractiveTransferSeams Seams)
        {
            Prompts.Say(W.ImportPathHelp);
            //since D191: a path or a passphrase asked again draws the screen again where the terminal can, never one more
            //question below
            InteractivePrompts.ScreenPlace Asking = Prompts.Place();
            while (true)
            {
                Prompts.Again(Asking);
                PromptResult<string> Typed = Prompts.Text(W.ImportPathQuestion, true, Answer => TransferPackageFile.CheckSource(Answer, out _)?.Message);
                if (Typed.End == PromptEnd.EndOfInput || Typed.End == PromptEnd.Unavailable)
                {
                    return (Next.EndOfInput, null, InteractiveStep.Done);
                }
                if (!Typed.IsAnswered)
                {
                    return (Next.Back, null, InteractiveStep.Done);
                }
                if (TransferPackageFile.CheckSource(Typed.Value, out string FullPath) is TransferFileFailure Gone)
                {
                    InteractiveTransfer.Result(Prompts, Gone.Message, MessageSeverity.Error);
                    continue;
                }
                byte[]? Bytes = TransferPackageFile.Read(FullPath, out TransferFileFailure? Unread);
                if (Bytes == null)
                {
                    InteractiveTransfer.Result(Prompts, Unread!.Message, MessageSeverity.Error);
                    continue;
                }
                TransferReadResult Read = TransferPackageReader.Open(Bytes);
                if (Read.Package != null)
                {
                    return (Next.Continue, Read.Package, InteractiveStep.Done);
                }
                if (Read.Locked == null)
                {
                    InteractiveTransfer.Result(Prompts, Read.Failure!.Message, MessageSeverity.Error);
                    continue;
                }
                Prompts.Say(F.Encrypted);
                InteractivePrompts.ScreenPlace Unlocking = Prompts.Place();
                for (int Tries = 0; Tries < InteractivePrompts.DefaultAttempts; Tries++)
                {
                    Prompts.Again(Unlocking);
                    PromptResult<SecretText> Passphrase = Prompts.Secret(W.PassphraseImportQuestion);
                    if (Passphrase.End == PromptEnd.EndOfInput)
                    {
                        return (Next.EndOfInput, null, InteractiveStep.Done);
                    }
                    if (!Passphrase.IsAnswered)
                    {
                        return (Next.Back, null, InteractiveStep.Done);
                    }
                    TransferLockedPackage Locked = Read.Locked;
                    SecretText Typed_ = Passphrase.Value!;
                    TransferReadResult Unlocked = InteractiveTransferOperation.Run(Prompts, Seams, "unlock", F.Unlocking, F.StillUnlocking,
                        () => TransferPackageReader.Unlock(Locked, Typed_.Reveal()), out InteractiveStep After);
                    if (After != InteractiveStep.Done)
                    {
                        return (Next.Back, null, After);
                    }
                    if (Unlocked.Package != null)
                    {
                        return (Next.Continue, Unlocked.Package, InteractiveStep.Done);
                    }
                    InteractiveTransfer.Result(Prompts, Unlocked.Failure!.Message, MessageSeverity.Error);
                }
                Prompts.Say(InteractiveWording.TooManyAttempts);
                return (Next.Back, null, InteractiveStep.Done);
            }
        }

        // the choices, until the preview is asked for, Back (also Esc and Ctrl+C) or the end of the input. Since D158 (PT3's
        // HR-01) a round after a choice that stays here (a file, the search files or a secret included or left out) is drawn
        // again whole where the terminal can, Top first, never one more copy below the last
        private static Next Choose(InteractivePrompts Prompts, InteractiveScreen Here, TransferImportSelection Selection, Action Top)
        {
            while (true)
            {
                //since D158 (PT3's HR-01): a round after a choice that stays here (a file, the search files or a secret included
                //or left out) is drawn again whole where the terminal can, never one more copy below the last; since D191 every
                //round (also after a step that came back here: a problem said, a question answered), Top first and what the last
                //step said after it. A round right after the screen's top was written (nothing answered since) follows it
                Here.Redraw(Top);
                var Options = new List<string>();
                var Actions = new List<Func<Next?>>();
                foreach (TransferEntryKind File in Selection.Files)
                {
                    Options.Add(W.FileChoice(TransferImportSelection.FileName(File), Selection.IsChosen(File)));
                    Actions.Add(() =>
                    {
                        Selection.Choose(File, !Selection.IsChosen(File));
                        return null;
                    });
                }
                if (Selection.Searches.Count > 0)
                {
                    Options.Add(W.SearchesChoice(Selection.SearchesChosenCount, Selection.Searches.Count));
                    Actions.Add(() => InteractiveTransfer.ChooseSearches(Prompts, Selection.Searches, Selection.IsChosen, Selection.Choose, Selection.ChooseAllSearches) ? null : Next.EndOfInput);
                }
                if (Selection.Secrets.Count > 0)
                {
                    Prompts.Say(W.SecretsImportHeading);
                }
                foreach (TransferSecretKind Secret in Selection.Secrets)
                {
                    string Words = TransferWording.SecretWords(Secret);
                    string? Note = Selection.IsChosen(Secret) ? null : Selection.SecretNote(Secret);
                    if (Note != null)
                    {
                        Prompts.Say("  " + W.Unavailable(Words, Note), "    ");
                    }
                    Options.Add(W.SecretChoice(Words, Selection.IsChosen(Secret), Note == null));
                    Actions.Add(() =>
                    {
                        if (Selection.Choose(Secret, !Selection.IsChosen(Secret)) is string Refused)
                        {
                            //said with the screen drawn again (D158)
                            InteractiveTransfer.CarryResult(Prompts, Refused, MessageSeverity.Info);
                        }
                        return null;
                    });
                }
                Options.Add(W.ShowPreview);
                Actions.Add(() => Next.Continue);
                Options.Add(W.BackToExportAndImport);
                Actions.Add(() => Next.Back);
                //the files and secrets check and uncheck: nothing is marked (D166)
                PromptResult<int> Picked = Prompts.Choose(W.ChooseWhatToImport, Options, ChoiceStart.NothingMarked);
                if (Picked.End == PromptEnd.EndOfInput || Picked.End == PromptEnd.Unavailable)
                {
                    return Next.EndOfInput;
                }
                if (!Picked.IsAnswered)
                {
                    return Next.Back;
                }
                if (Actions[Picked.Value]() is Next Done)
                {
                    return Done;
                }
            }
        }

        // The preview's sentences exactly as the core gives them (TransferPreview.Lines' order), under a heading for each part
        // that has any, with their control characters replaced; "Press Enter to continue." after each PreviewPart of them while
        // more follow. Nothing of it is a value, a secret or a path
        internal static void ShowPreview(InteractivePrompts Prompts, TransferPreview Preview)
        {
            var Parts = new List<(string Heading, IReadOnlyList<string> Lines)>
            {
                (W.PackageHeading, new[] { Preview.PackageWords }),
                (W.FilesHeading, Preview.Files.Select(F_ => F_.Words)
                    .Concat(Preview.Preserved.Count > 0 || Preview.Files.Any(F_ => F_.IsSearch) ? new[] { TransferImportWording.OthersNotTouched } : Array.Empty<string>()).ToList()),
                (W.KeptHeading, Preview.Kept.Select(K => TransferImportWording.Kept(K.File, K.Key)).ToList()),
                (W.SecretsPreviewHeading, Preview.Secrets.SelectMany(S => S.Words).ToList()),
                (W.OutputToHeading, Preview.OutputTo.Words),
                (W.WarningsHeading, Preview.Warnings.Concat(Preview.Findings.Select(TransferImportWording.Validation)).ToList()),
                (W.RefusalsHeading, Preview.Refusals.Select(R => R.Message).ToList()),
                (W.BackupHeading, new[] { Preview.BackupWords }),
                (W.AfterHeading, Preview.RestartWords)
            };
            Prompts.Heading(W.PreviewHeading);
            int Shown = 0;
            int All = Parts.Sum(P => P.Lines.Count);
            foreach ((string Heading, IReadOnlyList<string> Lines) in Parts.Where(P => P.Lines.Count > 0))
            {
                Prompts.Say(Heading + ":");
                foreach (string Line in Lines)
                {
                    if (Shown > 0 && Shown % PreviewPart == 0 && Shown < All)
                    {
                        Prompts.Continue();
                    }
                    Prompts.Say("  " + InteractiveSettingsForm.Visible(Line), "    ");
                    Shown++;
                }
            }
        }

        // an apply's result in its own words: applied (with its warnings and what reads the files when), refused before any
        // write, failed with nothing changed, or failed with files not restored, which is a manual recovery and said so first
        private static void ShowResult(InteractivePrompts Prompts, TransferApplyResult Result)
        {
            switch (Result.Outcome)
            {
                case TransferApplyOutcome.Applied:
                    InteractiveTransfer.Result(Prompts, Result.Message, MessageSeverity.Info);
                    foreach (string Warning in Result.Warnings)
                    {
                        InteractiveTransfer.Result(Prompts, Warning, MessageSeverity.Warning);
                    }
                    foreach (string Line in Result.RestartWords)
                    {
                        Prompts.Say(InteractiveSettingsForm.Visible(Line));
                    }
                    break;
                case TransferApplyOutcome.FailedNotRestored:
                    Prompts.Heading(F.ManualRecovery);
                    InteractiveTransfer.Result(Prompts, Result.Message, MessageSeverity.Error);
                    break;
                default:
                    InteractiveTransfer.Result(Prompts, Result.Message, MessageSeverity.Error);
                    break;
            }
        }
    }
}
