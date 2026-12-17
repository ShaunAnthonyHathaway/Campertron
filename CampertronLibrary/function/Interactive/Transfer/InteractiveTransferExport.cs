using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Interactive.Settings;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Files;
using CampertronLibrary.function.Transfer.Flow;
using F = CampertronLibrary.function.Transfer.Flow.TransferFlowWording;
using W = CampertronLibrary.function.Interactive.Transfer.InteractiveTransferWording;

namespace CampertronLibrary.function.Interactive.Transfer
{
    // The interactive console's Export (v0.4.0's phase 17, D136; v0.4.0-settings-transfer.md §Console adapter): the saved
    // settings folder's offer and the shared choices (TransferExportChoices), shown as numbered choices that include or leave
    // out each settings file, the search files (a part at a time) and each secret; then what the package will hold, a typed
    // path (TransferPackageFile's rules), the passphrase twice without echo when a secret is chosen, the confirmation (No by
    // default), and the core's export to that file (TransferExportFlow), which writes nothing in the settings folder.
    //  - Only what is saved: the offer and the package are read from the saved files when they are made, never from an editor
    //    (none holds an unsaved change here, InteractiveTransferSeams); a secret is read only by the export itself, once, and
    //    only when it was chosen; an environment variable's value never.
    //  - An existing file is replaced only after its own question's y (No by default); otherwise the user types another path.
    //  - The passphrase is a SecretText, never written back or kept after the export; two that differ are said and asked again.
    //  - The write can't be cancelled once it began (InteractiveTransferOperation); before it, Esc and Ctrl+C cancel the
    //    question to the choices, Back and Esc at the choices go back to the Export and Import menu, and the end of the input
    //    ends the console with nothing written.
    internal static class InteractiveTransferExport
    {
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
            Introduce(Prompts);
            if (Seams.HasUnsavedChanges())
            {
                InteractiveTransfer.Result(Prompts, F.ExportUnsaved, MessageSeverity.Error);
                return InteractiveStep.Done;
            }
            //what the saved folder offers, read now: no secret and no value of a file is read for it
            var Choices = new TransferExportChoices(TransferExport.Offer(Settings));
            if (!Choices.HasAnything)
            {
                InteractiveTransfer.Result(Prompts, F.NothingToExport, MessageSeverity.Info);
                return InteractiveStep.Done;
            }
            Offered(Prompts, Choices, F.SecretsExplanation);
            //since D158 (PT3's HR-01): the screen's top, written again when a choice draws the screen again
            Action Top = () =>
            {
                Introduce(Prompts);
                Offered(Prompts, Choices, F.SecretsExplanation);
            };
            while (true)
            {
                Next Chosen = Choose(Prompts, Here, Choices, W.ChooseWhatToExport, Top);
                if (Chosen == Next.EndOfInput)
                {
                    return InteractiveStep.EndOfInput;
                }
                if (Chosen == Next.Back)
                {
                    return InteractiveStep.Done;
                }
                if (Choices.Problem is TransferFailure Nothing)
                {
                    InteractiveTransfer.Result(Prompts, Nothing.Message, MessageSeverity.Error);
                    continue;
                }
                Review(Prompts, Choices);
                (Next AfterPath, string FullPath, bool Replace) = AskPath(Prompts, Settings);
                if (AfterPath == Next.EndOfInput)
                {
                    return InteractiveStep.EndOfInput;
                }
                if (AfterPath == Next.Back)
                {
                    continue;
                }
                SecretText? Passphrase = null;
                if (Choices.Encrypted)
                {
                    (Next AfterPassphrase, Passphrase) = AskPassphrase(Prompts);
                    if (AfterPassphrase == Next.EndOfInput)
                    {
                        return InteractiveStep.EndOfInput;
                    }
                    if (AfterPassphrase == Next.Back)
                    {
                        continue;
                    }
                }
                Prompts.Say(W.WillWriteTo(InteractiveSettingsForm.Visible(FullPath)));
                PromptResult<bool> Write = Prompts.Confirm(W.WriteQuestion, false);
                if (Write.End == PromptEnd.EndOfInput || Write.End == PromptEnd.Unavailable)
                {
                    return InteractiveStep.EndOfInput;
                }
                if (!Write.IsAnswered || !Write.Value)
                {
                    InteractiveTransfer.Result(Prompts, F.NothingWritten, MessageSeverity.Info);
                    continue;
                }
                TransferExportSelection Selection = Choices.Selection();
                TransferExportOutcome Outcome = InteractiveTransferOperation.Run(Prompts, Seams, "export", Choices.Encrypted ? F.WritingEncrypted : F.Writing, F.StillWriting,
                    () => TransferExportFlow.Export(Settings, Selection, Passphrase?.Reveal(), FullPath, Replace), out InteractiveStep After);
                Passphrase = null;
                InteractiveTransfer.Result(Prompts, Outcome.Message, Outcome.Written ? MessageSeverity.Info : MessageSeverity.Error);
                return After;
            }
        }

        // Export's title and explanations, at the top of its screen
        private static void Introduce(InteractivePrompts Prompts)
        {
            Prompts.Heading(W.ExportTitle);
            Prompts.Say(F.ExportExplanation);
            Prompts.Say(F.NeverExported);
        }

        // what the offer says before the choices: each search file not offered, then the secrets' explanation (Export's or a
        // Beam send's)
        internal static void Offered(InteractivePrompts Prompts, TransferExportChoices Choices, string SecretsExplanation)
        {
            foreach (string Name in Choices.SearchesNotOffered)
            {
                InteractiveTransfer.Result(Prompts, F.SearchNotOffered(InteractiveSettingsForm.Visible(Name)), MessageSeverity.Warning);
            }
            Prompts.Say(SecretsExplanation);
        }

        // the choices, until Continue, Back (also Esc and Ctrl+C) or the end of the input; each number includes or leaves out.
        // Since v0.4.0's phase 22 (D150) also a Beam send's, under its own title (InteractiveBeam). Top (since D158): the
        // screen's top, written again when a choice draws the screen again
        internal static ExportChoice ChooseToSend(InteractivePrompts Prompts, InteractiveScreen Here, TransferExportChoices Choices, string Title, Action Top) => Choose(Prompts, Here, Choices, Title, Top) switch
        {
            Next.Continue => ExportChoice.Continue,
            Next.Back => ExportChoice.Back,
            _ => ExportChoice.EndOfInput
        };

        internal enum ExportChoice
        {
            Continue,
            Back,
            EndOfInput
        }

        private static Next Choose(InteractivePrompts Prompts, InteractiveScreen Here, TransferExportChoices Choices, string Title, Action Top)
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
                foreach (TransferEntryKind File in Choices.Files)
                {
                    Options.Add(W.FileChoice(TransferExportChoices.FileName(File), Choices.IsChosen(File)));
                    Actions.Add(() =>
                    {
                        Choices.Choose(File, !Choices.IsChosen(File));
                        return null;
                    });
                }
                if (Choices.Searches.Count > 0)
                {
                    Options.Add(W.SearchesChoice(Choices.SearchesChosenCount, Choices.Searches.Count));
                    Actions.Add(() => InteractiveTransfer.ChooseSearches(Prompts, Choices.Searches, Choices.IsChosen, Choices.Choose, Choices.ChooseAllSearches) ? null : Next.EndOfInput);
                }
                //the secrets, apart and named by their kind only: never a value
                Prompts.Say(W.SecretsHeading);
                foreach (TransferSecretKind Secret in Choices.SecretsListed)
                {
                    string Words = TransferWording.SecretWords(Secret);
                    TransferFailure? Note = Choices.IsChosen(Secret) ? null : Choices.SecretNote(Secret);
                    if (Note != null)
                    {
                        Prompts.Say("  " + W.Unavailable(Words, InteractiveSettingsForm.Visible(Note.Message)), "    ");
                    }
                    Options.Add(W.SecretChoice(Words, Choices.IsChosen(Secret), Note == null));
                    Actions.Add(() =>
                    {
                        if (Choices.Choose(Secret, !Choices.IsChosen(Secret)) is TransferFailure Refused)
                        {
                            //said with the screen drawn again (D158)
                            InteractiveTransfer.CarryResult(Prompts, Refused.Message, MessageSeverity.Info);
                        }
                        return null;
                    });
                }
                Options.Add(W.ContinueExport);
                Actions.Add(() => Next.Continue);
                Options.Add(W.BackToExportAndImport);
                Actions.Add(() => Next.Back);
                //the files and secrets check and uncheck: nothing is marked (D166)
                PromptResult<int> Picked = Prompts.Choose(Title, Options, ChoiceStart.NothingMarked);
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

        // what the package will hold: the files by name (a part, then how many more), the secrets by kind, whether it is
        // encrypted and what that means
        private static void Review(InteractivePrompts Prompts, TransferExportChoices Choices)
        {
            Prompts.Heading(W.ReviewHeading);
            List<string> Names = Choices.Files.Where(Choices.IsChosen).Select(TransferExportChoices.FileName)
                .Concat(Choices.Searches.Where(Choices.IsChosen).Select(InteractiveSettingsForm.Visible)).ToList();
            Prompts.Say(W.WillHold(Names.Take(InteractiveTransfer.PartSize).ToList(), Math.Max(0, Names.Count - InteractiveTransfer.PartSize)));
            if (Choices.Encrypted)
            {
                Prompts.Say(W.WillHoldSecrets(Choices.SecretsListed.Where(Choices.IsChosen).Select(TransferWording.SecretWords).ToList()));
                Prompts.Say(F.EncryptedPackage);
            }
            else
            {
                Prompts.Say(F.PlainPackage);
            }
            SayNeedsNewer(Prompts, Choices);
        }

        // what these choices need at the receiver (format 2), before an export or a send is confirmed; nothing for format 1
        internal static void SayNeedsNewer(InteractivePrompts Prompts, TransferExportChoices Choices)
        {
            if (Choices.NeedsNewer is string Newer)
            {
                Prompts.Say(Newer);
            }
        }

        // the package's path: TransferPackageFile's rules judge each answer; an existing file is replaced only after its own
        // question's y, else another path is asked. Back: Esc or Ctrl+C at a question, or no usable answer
        private static (Next, string, bool) AskPath(InteractivePrompts Prompts, string Settings)
        {
            Prompts.Say(W.PathHelp);
            //since D191: a path asked again draws the screen again where the terminal can, never one more question below
            InteractivePrompts.ScreenPlace Asking = Prompts.Place();
            while (true)
            {
                Prompts.Again(Asking);
                PromptResult<string> Typed = Prompts.Text(W.PathQuestion, true, Answer => TransferPackageFile.CheckDestination(Answer, Settings, out _, out _)?.Message);
                if (Typed.End == PromptEnd.EndOfInput || Typed.End == PromptEnd.Unavailable)
                {
                    return (Next.EndOfInput, string.Empty, false);
                }
                if (!Typed.IsAnswered)
                {
                    return (Next.Back, string.Empty, false);
                }
                if (TransferPackageFile.CheckDestination(Typed.Value, Settings, out string FullPath, out bool Exists) is TransferFileFailure Changed)
                {
                    //changed since the answer was judged
                    InteractiveTransfer.Result(Prompts, Changed.Message, MessageSeverity.Error);
                    continue;
                }
                if (!Exists)
                {
                    return (Next.Continue, FullPath, false);
                }
                InteractiveTransfer.Result(Prompts, TransferFileWording.Failure(TransferFileProblem.Exists).Message, MessageSeverity.Warning);
                PromptResult<bool> Replace = Prompts.Confirm(W.ReplaceQuestion, false);
                if (Replace.End == PromptEnd.EndOfInput || Replace.End == PromptEnd.Unavailable)
                {
                    return (Next.EndOfInput, string.Empty, false);
                }
                if (!Replace.IsAnswered)
                {
                    return (Next.Back, string.Empty, false);
                }
                if (Replace.Value)
                {
                    return (Next.Continue, FullPath, true);
                }
                Prompts.Say(W.TypeAnotherPath);
            }
        }

        // the passphrase, typed twice without echo; the core's rules (TransferPassphrase) judge the first, and two that differ
        // are said and both asked again, up to the prompts' number of attempts. Back: Esc, Ctrl+C, a terminal that can't hide
        // what is typed, or no usable answer
        private static (Next, SecretText?) AskPassphrase(InteractivePrompts Prompts)
        {
            //since D191: the passphrase asked again draws the screen again where the terminal can (nothing typed is shown),
            //never one more pair of questions below
            InteractivePrompts.ScreenPlace Asking = Prompts.Place();
            for (int Tries = 0; Tries < InteractivePrompts.DefaultAttempts; Tries++)
            {
                Prompts.Again(Asking);
                PromptResult<SecretText> First = Prompts.Secret(W.PassphraseQuestion);
                if (First.End == PromptEnd.EndOfInput)
                {
                    return (Next.EndOfInput, null);
                }
                if (!First.IsAnswered)
                {
                    return (Next.Back, null);
                }
                if (TransferPassphrase.Check(First.Value!.Reveal()) is TransferFailure Problem)
                {
                    InteractiveTransfer.Result(Prompts, Problem.Message, MessageSeverity.Error);
                    continue;
                }
                PromptResult<SecretText> Again = Prompts.Secret(W.PassphraseAgainQuestion);
                if (Again.End == PromptEnd.EndOfInput)
                {
                    return (Next.EndOfInput, null);
                }
                if (!Again.IsAnswered)
                {
                    return (Next.Back, null);
                }
                if (!string.Equals(First.Value.Reveal(), Again.Value!.Reveal(), StringComparison.Ordinal))
                {
                    InteractiveTransfer.Result(Prompts, F.PassphrasesDiffer, MessageSeverity.Error);
                    continue;
                }
                return (Next.Continue, First.Value);
            }
            Prompts.Say(InteractiveWording.TooManyAttempts);
            return (Next.Back, null);
        }
    }
}
