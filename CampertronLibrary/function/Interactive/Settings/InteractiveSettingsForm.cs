using System.Globalization;
using System.Text;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using W = CampertronLibrary.function.Interactive.Settings.InteractiveSettingsWording;

namespace CampertronLibrary.function.Interactive.Settings
{
    // how a screen below the main menu ended: back to the screen above it, or the end of the input (the console ends)
    public enum ScreenEnd
    {
        Back,
        EndOfInput
    }

    // A host's own way through a form (since v0.4.0's phase 12, D128: the interactive console's guided setup, which hosts the
    // Notifications and Searches forms in its steps, as both other UIs host their editors there): the choice that stands
    // where Save is, offered whenever the form can be edited, and what it does; the host's ways out, in the place of the
    // form's Back, each after the form's own leave question; the way out Esc and Ctrl+C at the form's choices take; the
    // fields the host shows (null: every field); and what the host says after the form's state. It holds no rule and no word
    // of its own: the host gives both. Taken: the way out that left the form (null: the host's choice left it, the form's
    // file left the list, or the input ended)
    internal sealed class FormHostChoices
    {
        internal required string ContinueLabel { get; init; }
        // the host's choice: null stays at the form, Back leaves it (the host went on), EndOfInput ends the console
        internal required Func<ScreenEnd?> Continue { get; init; }
        internal required IReadOnlyList<string> Exits { get; init; }
        internal required int CancelExit { get; init; }
        internal Func<SettingField, bool>? Shows { get; init; }
        internal Action? AfterState { get; init; }
        internal int? Taken { get; set; }
        // since D130 (PT1): the host's screen, which the form is shown on (a guided setup step shows its form below its
        // heading, on its own screen); null: the form is a screen of its own
        internal InteractiveScreen? Screen { get; init; }
    }

    // The interactive console's host of one shared settings form (v0.4.0's phase 7, D122, and phase 7a, D123;
    // business-rules §43): a SettingsFileViewModel of the shared form layer (ER-37), shown at a terminal line by line and
    // driven through the form's own fields and commands, as the desktop GUI's bindings and the web UI's WebSettingsForm
    // drive it. The form is the authority: it parses what is typed, judges it, composes every word it shows, says whether
    // Save is offered and saves through its editing session (the safe writer, the backup without a replaced secret, the
    // external-change check, D40, D43, D111, D112). Nothing here parses, validates, reads or writes a settings file, and
    // no word of the form is written again here: this class only shows the form's state, asks the console's questions
    // (InteractivePrompts) and hands each answer to the field as if it were typed there.
    //
    // Phase 7 hosts Email.yaml's and Ntfy.yaml's forms (Notifications), phase 7a General.yaml's and Web.yaml's (Settings);
    // what only one form has is in its own branch, as WebSettingsForm and the web UI's pages have it: the plain-text
    // password, the password file, the topic, the token file and the test (Email, Ntfy); outputTo's ntfy line and the
    // refresh's explanation (General; its check of outputTo against the other files, D71, is the form's own refresh, which
    // every look at its file on disk runs); the file's explanation, the command line's precedence and the one confirmation
    // of a save without a password on the network (Web, D81). Every other choice, question, save, revert, reload, conflict
    // and leave is the same for every form. The form lives on the console's one thread: every field, command and the test
    // run there, so the form needs no FormHost (the test is sent the way the web UI sends it, TryBegin, Send and End, and
    // the console waits for it; a Ctrl+C meanwhile is ConsoleUi's, as at every moment no answer is read, and ends the
    // process with nothing written). General.yaml's and Web.yaml's forms post nothing from another thread either.
    //
    // Since v0.7.1's PR 4 (D204) Pushover.yaml's form too (Notifications): its two credentials are write-only, typed without
    // being shown and said only as stored or not, each with the form's own removal. Since
    // v0.7.2 (D213, D214) OpenClaw.yaml's and Webhook.yaml's, by the same members every provider's form has (SettingsFileViewModel).
    //
    // Since phase 8 (D124) a search file's form is hosted here too: InteractiveSearchForm (the Searches namespace) adds what
    // only a search's form has (its campground picker, its days of the week, its filters, Save As, its look at the folder)
    // through the hooks below, whose defaults are what the settings forms always had, so their screens stay byte for byte.
    // Since phase 12 (D128) a host may give a form its own way through it (FormHostChoices: the console's guided setup, whose
    // Save and continue stands where Save is and whose Back and Leave stand where the form's Back is); without one, every
    // screen is as before.
    //
    // What the console adds, and only here: a value that a file holds is shown with its control characters replaced, so no
    // file can write a terminal's escape sequence; the topic and the webhook's address are shown only on request (each works
    // like a password, and a terminal is easily seen: SettingsFileViewModel.OnRequest); an action that writes, sends or discards asks once, No by default; leaving with unsaved
    // changes asks, and leaving keeps nothing that was not saved. Esc or Ctrl+C cancels the question being answered and
    // the form's choices come again; at the form's choices they leave the form (with the question when it holds changes);
    // the end of the input ends it at once, with nothing saved.
    internal class InteractiveSettingsForm
    {
        private protected enum Step
        {
            Stay,
            Back,
            EndOfInput
        }

        private protected sealed record Choice(string Label, Func<Step> Run);

        private const string PasswordFileKey = "smtpPasswordFile";
        private const string PasswordKey = "smtpPassword";
        private const string TopicKey = "topic";
        private const string TokenFileKey = "tokenFile";
        private const string OutputToKey = "outputTo";
        private const string AutoRefreshKey = "autoRefresh";

        private protected readonly InteractivePrompts Prompts;
        private protected readonly SettingsFileViewModel Form;
        private readonly string BackLabel;
        private readonly Func<DateTime> Clock;
        private readonly Func<bool> EmailVariableSet;
        private readonly Func<bool> NtfyVariableSet;
        // since phase 12 (D128): a host's own way through the form (null: the form's own Save and Back, as before)
        private protected readonly FormHostChoices? Host;

        private protected InteractiveSettingsForm(InteractivePrompts Prompts, SettingsFileViewModel Form, string BackLabel, Func<DateTime> Clock, Func<bool> EmailVariableSet, Func<bool> NtfyVariableSet,
            FormHostChoices? Host = null)
        {
            this.Prompts = Prompts;
            this.Form = Form;
            this.BackLabel = BackLabel;
            this.Clock = Clock;
            this.EmailVariableSet = EmailVariableSet;
            this.NtfyVariableSet = NtfyVariableSet;
            this.Host = Host;
        }

        private EmailSettingsViewModel? Email => Form as EmailSettingsViewModel;
        private NtfySettingsViewModel? Ntfy => Form as NtfySettingsViewModel;
        private GeneralSettingsViewModel? General => Form as GeneralSettingsViewModel;
        private WebSettingsViewModel? Web => Form as WebSettingsViewModel;
        private TestNotificationForm? Test => Form.TestForm;

        // The form until the user leaves it or the input ends. BackLabel: the choice that leaves it for its menu. Clock: the
        // time a test's result says. The variables: whether CAMPERTRON_EMAIL_PASSWORD and CAMPERTRON_NTFY_TOKEN are set in
        // this process, yes or no only (D82). Host: since phase 12 (D128), a host's own way through the form
        internal static ScreenEnd Run(InteractivePrompts Prompts, SettingsFileViewModel Form, string BackLabel, Func<DateTime> Clock, Func<bool> EmailVariableSet, Func<bool> NtfyVariableSet,
            FormHostChoices? Host = null)
        {
            return new InteractiveSettingsForm(Prompts, Form, BackLabel, Clock, EmailVariableSet, NtfyVariableSet, Host).Loop();
        }

        // the form's screen while it is shown (since D158: a search form's screens of choices draw it again, Redraw)
        private protected InteractiveScreen? FormScreen;

        private protected ScreenEnd Loop()
        {
            //since D130 (PT1): the form is a screen of its own: started on a cleared screen on arrival and when the user comes
            //back to it; a round after one of its own actions goes on below, so what the action said stays readable
            InteractiveScreen Here = Host?.Screen ?? Prompts.Screen();
            FormScreen = Here;
            Here.Show();
            ShowIntroduction();
            while (true)
            {
                Here.Show();
                //every time the choices come, the file on disk is looked at: a clean form follows it, an edited one opens a
                //conflict (the session's own rule; never an overwrite). The form then refreshes itself, so General.yaml's
                //outputTo is judged again by the other files as they are saved now (D71, D73)
                if (!LookAtDisk())
                {
                    return ScreenEnd.Back;
                }
                ShowState();
                List<Choice> Choices = BuildChoices();
                //since D166: the first choice marked (a field to change, Create, Reload: each asks before it changes anything), but not
                //while the file changed on disk: the first choice then resolves the conflict at once (Apply my changes, Use the version
                //on disk), which a stray Enter must never do
                PromptResult<int> Picked = Prompts.Choose(Safe(Form.FileName), Choices.Select(C => C.Label).ToList(), Form.HasConflict ? ChoiceStart.NothingMarked : ChoiceStart.FirstMarked);
                Step Next = Picked.End switch
                {
                    PromptEnd.Answered => Choices[Picked.Value].Run(),
                    PromptEnd.Cancelled or PromptEnd.Interrupted => Host != null ? LeaveBy(Host.CancelExit) : Leave(),
                    _ => Step.EndOfInput
                };
                if (Next == Step.Back)
                {
                    return ScreenEnd.Back;
                }
                if (Next == Step.EndOfInput)
                {
                    return ScreenEnd.EndOfInput;
                }
            }
        }

        // the file on disk looked at (the session's own rule, through the form): true while the form is still there to show
        private protected virtual bool LookAtDisk()
        {
            Form.CheckForExternalChanges();
            return true;
        }

        // a text of the form as this screen shows it: a settings form's words as they are; a search form's can hold a value of
        // its file (its name, its file name), which it makes safe for a terminal (InteractiveSearchForm)
        private protected virtual string Safe(string Text) => Text;

        // ---- what the form shows ----

        private protected virtual void ShowIntroduction()
        {
            Prompts.Heading(Form.Title + " (" + Form.FileName + ")");
            if (Form.ModeHelp is string Applies)
            {
                Prompts.Say(Applies);
            }
            foreach (CredentialSettings Each in Form.Credentials)
            {
                Prompts.Say(SecretVariableWording.Line(SecretVariableWording.CredentialLabel(Each, SecretVariableWording.Console), Each.VariableIsSet) + ". " + SecretVariableWording.CredentialNote(Each));
            }
            if (Email != null)
            {
                //since D182 (PS-04, TD-78) in the words every interface shares (SecretVariableWording): yes or no, never a value
                Prompts.Say(SecretVariableWording.Line(SecretVariableWording.EmailLabel(SecretVariableWording.Console), EmailVariableSet()) + ". " + SecretVariableWording.EmailNote);
            }
            if (Ntfy != null)
            {
                Prompts.Say(SecretVariableWording.Line(SecretVariableWording.NtfyLabel(SecretVariableWording.Console), NtfyVariableSet()) + ". " + SecretVariableWording.NtfyNote);
            }
            if (General != null)
            {
                Prompts.Say(W.GeneralApplies);
            }
            if (Web != null)
            {
                Prompts.Say(Web.Explanation);
                Prompts.Say(Web.Precedence);
            }
        }

        private void ShowState()
        {
            Prompts.Heading(Safe(Form.Title));
            if (Email != null)
            {
                Prompts.Say(Email.OutputExplanation);
            }
            if (Form.ModeText is string Does)
            {
                Prompts.Say(Does);
            }
            if (Form.HasStateText)
            {
                Prompts.Say(Safe(MessageSeverity.AccessibleText(Form.StateText, MessageSeverity.Warning)));
            }
            if (Form.HasConflict)
            {
                Prompts.Say(Safe(W.Conflict(Form.FileName) + ": " + MessageSeverity.AccessibleText(Form.ConflictText, MessageSeverity.Warning)));
            }
            foreach (NoticeItem Notice in Form.FileNotices)
            {
                Prompts.Say(Safe(Notice.Text));
            }
            ShowAfterNotices();
            ShowFields();
            if (Form.IsDirty && Form.PreviewSummary.Length > 0)
            {
                Prompts.Say(Form.PreviewSummary);
            }
            if (Form.HasStatus)
            {
                Prompts.Say(Safe(StatusText()));
            }
            if (Test is TestNotificationForm Sending)
            {
                if (Sending.HasResult)
                {
                    Prompts.Say(Sending.Heading + ": " + Sending.ResultText);
                }
                else if (Sending.HasUnavailableReason)
                {
                    Prompts.Say(Sending.Heading + ": " + Sending.UnavailableReason);
                }
            }
            Host?.AfterState?.Invoke();
        }

        // whether the host shows a field (every field without a host, or when the host shows them all)
        private protected bool HostShows(SettingField Field) => Host?.Shows == null || Host.Shows(Field);

        // what a form says after its notices, before its fields (a search's warning about the monitoring, D73)
        private protected virtual void ShowAfterNotices()
        {
        }

        // the fields, each with its value and its messages (a search form groups its days and its filters)
        private protected virtual void ShowFields()
        {
            //a search file under a provider's name has no setting to show: the form's state says why
            if (!Form.IsMissing && !Form.NameIsTaken)
            {
                foreach (SettingField Field in Form.FieldList.Where(HostShows))
                {
                    ShowField(Field);
                }
            }
        }

        // the last action's result, in the form's words, with its severity's word
        private protected string StatusText()
        {
            string Severity = MessageSeverity.Effective(Form.StatusIsError ? MessageSeverity.Error : null, Form.StatusText, Form.StatusIsError);
            return MessageSeverity.AccessibleText(Form.StatusText, Severity);
        }

        private protected void ShowField(SettingField Field)
        {
            Prompts.Say("  " + Field.AccessibleName + ": " + ValueOf(Field) + (Field.IsChanged ? W.Changed : string.Empty), "    ");
            if (Field.HasMessage)
            {
                Prompts.Say("    " + Field.MessageText, "      ");
            }
            if (Field.HasLockReason)
            {
                Prompts.Say("    " + Field.LockReason, "      ");
            }
            if (Field is ListSettingField List)
            {
                ShowRows(List, "    ");
            }
            //what General.yaml's form says at a field, as both other UIs show it there
            if (General != null && Field.Key == OutputToKey)
            {
                Prompts.Say("    " + MessageSeverity.AccessibleText(General.NtfyStatus, General.NtfyStatusSeverity), "      ");
                foreach (NoticeItem Line in General.ProviderLines)
                {
                    Prompts.Say("    " + Line.Text, "      ");
                }
            }
            if (General != null && Field.Key == AutoRefreshKey)
            {
                Prompts.Say("    " + General.RefreshExplanation, "      ");
            }
        }

        private void ShowRows(ListSettingField List, string Indent)
        {
            foreach (ListRow Row in List.Rows)
            {
                Prompts.Say(Indent + Row.Number.ToString(CultureInfo.InvariantCulture) + ". " + RowValue(Row), Indent + "   ");
                if (Row.HasMessage)
                {
                    Prompts.Say(Indent + "   " + Row.MessageText, Indent + "     ");
                }
            }
        }

        // a field's value as the console shows it: the form's own words for the plain-text password and a provider's secrets
        // (never the value, D82, D204), the topic only on request, a file's value with its control characters replaced
        private protected string ValueOf(SettingField Field)
        {
            switch (Field)
            {
                case TextSettingField Secret when Secret.IsSecret:
                    return Email?.PasswordState ?? Form.CredentialOf(Field.Key)?.State ?? W.Empty;
                case TextSettingField Asked when ReferenceEquals(Asked, Form.OnRequest):
                    return Asked.Text.Length == 0 ? W.Empty : W.Hidden(Form.OnRequestNoun);
                case TextSettingField Text:
                    return Shown(Text.Text);
                case BoolSettingField Switch:
                    return Switch.IsChecked ? W.On : W.Off;
                case ChoiceSettingField Choice:
                    return Choice.Selected == null ? W.Empty : Visible(Choice.Selected.Label);
                case ListSettingField List:
                    return List.HasNoRows ? List.EmptyText : W.Items(List.Rows.Count);
                default:
                    return W.Empty;
            }
        }

        private static string RowValue(ListRow Row) => Row.Placeholder ?? Shown(Row.Text);

        private static string Shown(string Text) => Text.Length == 0 ? W.Empty : Visible(Text);

        // a value as a terminal may show it: every control character (an escape, a line break, a bell) replaced, so a value
        // of a file is shown as one line and can never move the cursor, clear the screen or change the terminal
        internal static string Visible(string Text)
        {
            var Out = new StringBuilder(Text.Length);
            foreach (char C in Text)
            {
                Out.Append(char.IsControl(C) ? '\uFFFD' : C);
            }
            return Out.ToString();
        }

        // a text of the form that has its own line breaks (Email.yaml's password sources): each line said on its own
        private void SayLines(string Text)
        {
            foreach (string Line in Text.Split('\n'))
            {
                Prompts.Say(Line);
            }
        }

        // ---- the form's choices ----

        private List<Choice> BuildChoices()
        {
            var Choices = new List<Choice>();
            if (Form.IsMissing)
            {
                Choices.Add(new Choice(Form.CreateLabel, Create));
            }
            else if (Form.HasConflict)
            {
                if (Form.CanApplyMine)
                {
                    Choices.Add(new Choice(Form.ApplyMineLabel, () => Command(Form.ApplyMineCommand)));
                }
                if (Form.CanRecreate)
                {
                    Choices.Add(new Choice(W.Recreate, Recreate));
                }
                Choices.Add(new Choice(W.UseTheirs, UseTheirs));
            }
            else if (!Form.IsEditable)
            {
                //a file that can't be read or written: only its reload (it may have been fixed meanwhile)
                Choices.Add(new Choice(W.Reload, () => { Form.ReloadUnlessChanged(); return Step.Stay; }));
            }
            else
            {
                AddFieldChoices(Choices);
                if (Form.HasPreview)
                {
                    Choices.Add(new Choice(W.ShowChanges, ShowChanges));
                }
                if (Host != null)
                {
                    //the host's choice stands where Save is (it saves, if at all, through the form's own Save)
                    Choices.Add(new Choice(Host.ContinueLabel, Continue));
                }
                else if (Form.IsDirty)
                {
                    Choices.Add(new Choice(W.Save, Save));
                }
                if (Form.IsDirty || HasInputErrors)
                {
                    Choices.Add(new Choice(W.Revert, Revert));
                }
                if (!Form.IsDirty)
                {
                    Choices.Add(new Choice(W.Reload, () => { Form.ReloadUnlessChanged(); return Step.Stay; }));
                }
                if (Test is TestNotificationForm Sending && Sending.CanSend)
                {
                    Choices.Add(new Choice(Sending.ButtonLabel, () => SendTest(Sending)));
                }
                AddFormChoices(Choices);
            }
            if (Host != null)
            {
                for (int i = 0; i < Host.Exits.Count; i++)
                {
                    int Exit = i;
                    Choices.Add(new Choice(Host.Exits[i], () => LeaveBy(Exit)));
                }
            }
            else
            {
                Choices.Add(new Choice(BackLabel, Leave));
            }
            return Choices;
        }

        // a Change choice for each field the form lets the user edit, with the form's actions at it (a search form groups
        // its days and its filters)
        private protected virtual void AddFieldChoices(List<Choice> Choices)
        {
            foreach (SettingField Field in Form.FieldList.Where(HostShows))
            {
                if (Field.IsEditable)
                {
                    Choices.Add(new Choice(W.Change(Field.AccessibleName), () => Edit(Field)));
                }
                AddFieldActions(Choices, Field);
            }
        }

        // the form's own actions after Save, Revert, Reload and the test (a search form's Save As)
        private protected virtual void AddFormChoices(List<Choice> Choices)
        {
        }

        // the actions the form offers at one of its fields (the web UI's buttons beside a box)
        private void AddFieldActions(List<Choice> Choices, SettingField Field)
        {
            if (Email != null && Field.Key == PasswordFileKey && Email.CanRemovePasswordFile)
            {
                Choices.Add(new Choice(W.RemovePasswordFile, () => Command(Email.RemovePasswordFileCommand)));
            }
            if (Email != null && Field.Key == PasswordKey && Email.CanRemovePassword)
            {
                Choices.Add(new Choice(W.RemovePassword, () => Command(Email.RemovePasswordCommand)));
            }
            if (Ntfy != null && Field.Key == TopicKey)
            {
                if (Ntfy.CanGenerateTopic)
                {
                    Choices.Add(new Choice(Ntfy.GenerateTopicLabel, GenerateTopic));
                }
            }
            if (ReferenceEquals(Field, Form.OnRequest) && Form.OnRequest!.Text.Length > 0)
            {
                Choices.Add(new Choice(W.ShowIt(Form.OnRequestNoun), ShowIt));
            }
            if (Ntfy != null && Field.Key == TokenFileKey && Ntfy.CanRemoveTokenFile)
            {
                Choices.Add(new Choice(W.RemoveTokenFile, () => Command(Ntfy.RemoveTokenFileCommand)));
            }
            if (Form.CredentialOf(Field.Key) is CredentialSettings Own)
            {
                if (ReferenceEquals(Field, Own.File) && Own.CanRemoveFile)
                {
                    Choices.Add(new Choice(Own.RemoveFileLabel, () => Command(Own.RemoveFileCommand)));
                }
                if (ReferenceEquals(Field, Own.Plain) && Own.CanRemove)
                {
                    Choices.Add(new Choice(Own.RemoveLabel, () => Command(Own.RemoveCommand)));
                }
            }
        }

        // a field's own input error (a port that is not a number, a timeout out of range) that never reached the session
        private bool HasInputErrors => Form.FieldList.OfType<TextSettingField>().Any(F => F.InputError != null);

        private protected static Step Command(RelayCommand Command)
        {
            Command.Execute(null);
            return Step.Stay;
        }

        // a question ended without an answer: the end of the input ends the form, a cancel says so and the choices come again
        private protected Step Unanswered<T>(PromptResult<T> Result)
        {
            if (Result.End == PromptEnd.EndOfInput)
            {
                return Step.EndOfInput;
            }
            if (Result.IsCancelled)
            {
                Prompts.Say(InteractiveWording.Cancelled);
            }
            return Step.Stay;
        }

        // yes or no, No by default: true only for yes; Ended is set when the input ended
        private protected bool Confirmed(string Question, out Step Ended)
        {
            PromptResult<bool> Answer = Prompts.Confirm(Question, false);
            Ended = Answer.IsAnswered ? Step.Stay : Unanswered(Answer);
            return Answer.IsAnswered && Answer.Value;
        }

        // ---- editing a field ----

        private protected Step Edit(SettingField Field)
        {
            Prompts.Heading(Field.AccessibleName);
            Prompts.Say(Field.Hint);
            if (Field.HasMessage)
            {
                Prompts.Say(Field.MessageText);
            }
            return Field switch
            {
                TextSettingField Secret when Secret.IsSecret => EditSecret(Secret),
                TextSettingField Text => EditText(Text),
                BoolSettingField Switch => EditSwitch(Switch),
                ChoiceSettingField Choice => EditChoice(Choice),
                ListSettingField List => EditList(List),
                _ => Step.Stay
            };
        }

        // Since D181 and D182 (PS-08) a field's text goes to the shared form exactly as typed, spaces included, in a settings
        // form as in a search form (phase 8): the console removes nothing, as the desktop GUI's boxes and the web UI's fields
        // remove nothing. The shared form judges the spaces itself: it reads a number without them, refuses a padded ntfy
        // server or topic, and keeps them where they belong to the value (a user name, a file's path).
        // A list's entry too (the shared list keeps an entry without the spaces around it, in every interface); the search
        // form's lists are asked as before (RowTextAsTyped), since D181 decides only the settings forms' answers
        private protected virtual bool RowTextAsTyped => true;
        private Step EditText(TextSettingField Field)
        {
            if (Email != null && Field.Key == PasswordFileKey)
            {
                SayLines(Email.PasswordSources);
            }
            if (Form.CredentialOf(Field.Key) != null)
            {
                SayLines(Form.Sources!);
            }
            Prompts.Say(W.Now(ReferenceEquals(Field, Form.OnRequest) && Field.Text.Length > 0 ? W.Hidden(Form.OnRequestNoun) : Shown(Field.Text)));
            Prompts.Say(W.TextHow);
            PromptResult<string> Answer = Prompts.Text(W.NewValue, false, Trim: false);
            if (!Answer.IsAnswered)
            {
                return Unanswered(Answer);
            }
            Field.Text = Answer.Value!;
            return Step.Stay;
        }

        // the plain-text password, or one of a provider's secrets: typed without being shown and never written back
        // (InteractivePrompts.Secret); the form gets it as if it were typed into its box, and says only what Save will do with
        // it (PasswordState, CredentialSettings.State)
        private Step EditSecret(TextSettingField Field)
        {
            CredentialSettings? Own = Form.CredentialOf(Field.Key);
            if (Own != null)
            {
                SayLines(Form.Sources!);
                Prompts.Say(Own.State);
            }
            if (Email != null)
            {
                SayLines(Email.PasswordSources);
                Prompts.Say(Email.PasswordState);
            }
            Prompts.Say(Own == null ? W.SecretHow : W.CredentialHow(Own.Noun));
            PromptResult<SecretText> Answer = Prompts.Secret(Own == null ? W.NewPassword : W.NewCredential(Own.Noun));
            if (!Answer.IsAnswered)
            {
                return Unanswered(Answer);
            }
            Field.Text = Answer.Value!.Reveal();
            return Step.Stay;
        }

        private Step EditSwitch(BoolSettingField Field)
        {
            PromptResult<bool> Answer = Prompts.Confirm(W.TurnOn(Field.AccessibleName), Field.IsChecked);
            if (!Answer.IsAnswered)
            {
                return Unanswered(Answer);
            }
            Field.IsChecked = Answer.Value;
            return Step.Stay;
        }

        private Step EditChoice(ChoiceSettingField Field)
        {
            Prompts.Say(W.Now(Field.Selected == null ? W.Empty : Visible(Field.Selected.Label)));
            Prompts.Say(W.ChoiceHow);
            //a setting's value: the first one is no default, and Enter alone would change the value at once, so nothing is marked (D166)
            PromptResult<int> Answer = Prompts.Choose(Field.AccessibleName, Field.Choices.Select(C => Visible(C.Label)).ToList(), ChoiceStart.NothingMarked);
            if (!Answer.IsAnswered)
            {
                return Unanswered(Answer);
            }
            Field.Selected = Field.Choices[Answer.Value];
            return Step.Stay;
        }

        // A list (Email.yaml's recipients, Ntfy.yaml's tags): its rows and the form's own row commands (add, change, remove,
        // move), each change handed to the form as the GUI's rows hand it (D71: an empty row is never written)
        private Step EditList(ListSettingField List)
        {
            while (true)
            {
                //since D191: each round of the list starts the form's screen again (drawn again where the terminal can, with what
                //the last change said still on it), never one more copy of the rows and their choices below
                FormScreen?.Show();
                Prompts.Say(List.RowsHelp);
                if (List.HasNoRows)
                {
                    Prompts.Say("    " + List.EmptyText);
                }
                ShowRows(List, "    ");
                if (List.HasMessage)
                {
                    Prompts.Say(List.MessageText);
                }
                var Choices = new List<Choice> { new Choice(List.AddLabel, () => AddRow(List)) };
                if (List.Rows.Count > 0)
                {
                    Choices.Add(new Choice(W.ChangeItem(List.ItemName), () => OnRow(List, Row => ChangeRow(List, Row), ChoiceStart.FirstMarked)));
                    Choices.Add(new Choice(W.RemoveItem(List.ItemName), () => OnRow(List, Row => Command(Row.RemoveCommand!), ChoiceStart.NothingMarked)));
                }
                if (List.Rows.Count > 1)
                {
                    Choices.Add(new Choice(W.MoveUp(List.ItemName), () => OnRow(List, Row => Command(Row.UpCommand!), ChoiceStart.NothingMarked)));
                    Choices.Add(new Choice(W.MoveDown(List.ItemName), () => OnRow(List, Row => Command(Row.DownCommand!), ChoiceStart.NothingMarked)));
                }
                Choices.Add(new Choice(W.Done, () => Step.Back));
                PromptResult<int> Picked = Prompts.Choose(List.AccessibleName, Choices.Select(C => C.Label).ToList(), ChoiceStart.FirstMarked);
                if (Picked.End == PromptEnd.EndOfInput || Picked.End == PromptEnd.Unavailable)
                {
                    return Step.EndOfInput;
                }
                if (!Picked.IsAnswered)
                {
                    //Esc or Ctrl+C: back to the form's choices, with the list as it is now (nothing is saved)
                    return Step.Stay;
                }
                Step Next = Choices[Picked.Value].Run();
                if (Next == Step.EndOfInput)
                {
                    return Step.EndOfInput;
                }
                if (Next == Step.Back)
                {
                    return Step.Stay;
                }
            }
        }

        private Step AddRow(ListSettingField List)
        {
            Prompts.Say(W.RowHow);
            PromptResult<string> Answer = Prompts.Text(char.ToUpperInvariant(List.ItemName[0]) + List.ItemName.Substring(1), false, Trim: !RowTextAsTyped);
            if (!Answer.IsAnswered)
            {
                return Unanswered(Answer);
            }
            //nothing typed, or only spaces: no row is added (an empty row is never written)
            if (Answer.Value!.Trim().Length == 0)
            {
                Prompts.Say(W.NothingDone);
                return Step.Stay;
            }
            List.AddRow();
            List.Rows[List.Rows.Count - 1].Text = Answer.Value;
            return Step.Stay;
        }

        private Step ChangeRow(ListSettingField List, ListRow Row)
        {
            Prompts.Say(W.Now(RowValue(Row)));
            Prompts.Say(W.RowHow);
            PromptResult<string> Answer = Prompts.Text(Row.AccessibleName, false, Trim: !RowTextAsTyped);
            if (!Answer.IsAnswered)
            {
                return Unanswered(Answer);
            }
            Row.Text = Answer.Value!;
            return Step.Stay;
        }

        // which row: chosen by its number among the rows as they are shown. Start (D166): the first row marked for a change (a
        // question follows), nothing marked for a removal or a move, which Enter alone would make at once
        private Step OnRow(ListSettingField List, Func<ListRow, Step> Then, ChoiceStart Start)
        {
            List<ListRow> Rows = List.Rows.ToList();
            PromptResult<int> Picked = Prompts.Choose(W.WhichItem(List.ItemName), Rows.Select(R => R.AccessibleName + ": " + RowValue(R)).ToList(), Start);
            if (!Picked.IsAnswered)
            {
                return Unanswered(Picked);
            }
            return Then(Rows[Picked.Value]);
        }

        // ---- the form's actions ----

        private Step Create()
        {
            if (!Confirmed(W.CreateQuestion(Safe(Form.FileName)), out Step Ended))
            {
                return Ended;
            }
            Form.CreateCommand.Execute(null);
            return Step.Stay;
        }

        private Step Recreate()
        {
            if (!Confirmed(W.RecreateQuestion(Safe(Form.FileName)), out Step Ended))
            {
                return Ended;
            }
            Form.RecreateCommand.Execute(null);
            return Step.Stay;
        }

        private Step UseTheirs()
        {
            if (!Confirmed(W.UseTheirsQuestion(Safe(Form.FileName)), out Step Ended))
            {
                return Ended;
            }
            Form.UseTheirsCommand.Execute(null);
            return Step.Stay;
        }

        // the lines Save would write, as the form's preview has them (the plain-text password masked by the session); for
        // Ntfy.yaml and Webhook.yaml only after the question, because they can hold the topic or the address
        private Step ShowChanges()
        {
            if (Form.OnRequest != null && !Confirmed(W.ShowChangesQuestion(Form.OnRequestNoun), out Step Ended))
            {
                return Ended;
            }
            Prompts.Heading(Safe(Form.PreviewHeading));
            Prompts.Say(Form.PreviewSummary);
            foreach (PreviewLineItem Line in Form.PreviewLines)
            {
                Prompts.Say("  " + Visible(Line.Display), "    ");
            }
            Prompts.Say(Form.PreviewNote);
            return Step.Stay;
        }

        // Save, through the form's own Save (its checks again, the session's safe write and backup): No by default. A form
        // that can't save says why in its own words, and the user stays at the form
        private Step Save()
        {
            if (!Confirmed(W.SaveQuestion(Safe(Form.FileName)), out Step Ended))
            {
                return Ended == Step.EndOfInput ? Ended : Said(W.Kept);
            }
            Form.Save();
            return Web is WebSettingsViewModel Access && Access.HasConfirmation ? ConfirmSave(Access) : Step.Stay;
        }

        // Web.yaml's one confirmation (D81, WebAccessRule through the form): a save that leaves the password off while the
        // web UI listens on the network wrote nothing and asks, at once, with the form's heading, warning and two choices.
        // Only its first choice saves; the second, Esc, Ctrl+C or five unusable answers keep the changes and write nothing
        private Step ConfirmSave(WebSettingsViewModel Access)
        {
            Prompts.Heading(Access.ConfirmationHeading);
            Prompts.Say(MessageSeverity.AccessibleText(Access.ConfirmationText, MessageSeverity.Warning));
            //the first choice saves with the password off while the web UI listens on the network: never marked (D166)
            PromptResult<int> Picked = Prompts.Choose(Form.FileName, new[] { Access.ConfirmLabel, Access.CancelConfirmationLabel }, ChoiceStart.NothingMarked);
            if (Picked.End == PromptEnd.EndOfInput || Picked.End == PromptEnd.Unavailable)
            {
                return Step.EndOfInput;
            }
            if (Picked.IsAnswered && Picked.Value == 0)
            {
                Access.ConfirmSave();
                return Step.Stay;
            }
            if (!Picked.IsAnswered)
            {
                Prompts.Say(InteractiveWording.Cancelled);
            }
            Access.CancelConfirmation();
            return Step.Stay;
        }

        private Step Revert()
        {
            if (!Confirmed(W.RevertQuestion(Safe(Form.FileName)), out Step Ended))
            {
                return Ended == Step.EndOfInput ? Ended : Said(W.Kept);
            }
            Form.Revert();
            return Step.Stay;
        }

        private protected Step Said(string Text)
        {
            Prompts.Say(Text);
            return Step.Stay;
        }

        // a random topic in Topic, from the form (NtfyTopic): an unsaved change, never shown unless asked for
        private Step GenerateTopic()
        {
            Prompts.Heading(Ntfy!.GenerateTopicLabel);
            Prompts.Say(Ntfy.GenerateTopicHelp);
            Ntfy.GenerateTopicCommand.Execute(null);
            return Step.Stay;
        }

        // the topic, or the webhook's address
        private Step ShowIt()
        {
            if (!Confirmed(W.ShowItQuestion(Form.OnRequestNoun), out Step Ended))
            {
                return Ended;
            }
            Prompts.Say("  " + Form.OnRequest!.AccessibleName + ": " + Shown(Form.OnRequest.Text), "    ");
            return Step.Stay;
        }

        // The test email or test notification (D86, D88; ER-39): the form's words, its own rules for when it can be sent (the
        // saved file, no unsaved change), then the library's TestNotification through the form, which reads the secret only
        // for this one send and gives fixed words. It writes nothing, never touches Camp.History, the lock or a monitoring
        private Step SendTest(TestNotificationForm Sending)
        {
            Prompts.Heading(Sending.Heading);
            Prompts.Say(Sending.Explanation);
            if (!Confirmed(W.SendQuestion, out Step Ended))
            {
                return Ended == Step.EndOfInput ? Ended : Said(W.NotSent);
            }
            if (!Sending.TryBegin())
            {
                Prompts.Say(Sending.UnavailableReason ?? W.NotSent);
                return Step.Stay;
            }
            Prompts.Say(Sending.BusyText);
            Sending.End(Sending.Send(Clock, CancellationToken.None));
            return Step.Stay;
        }

        // the host's choice (it stays, leaves the form having gone on, or ends the console)
        private Step Continue() => Host!.Continue() switch
        {
            null => Step.Stay,
            ScreenEnd.EndOfInput => Step.EndOfInput,
            _ => Step.Back
        };

        // one of the host's ways out: the form's own leave (the question when it holds changes), then the way it took
        private Step LeaveBy(int Exit)
        {
            Step Next = Leave();
            if (Next == Step.Back)
            {
                Host!.Taken = Exit;
            }
            return Next;
        }

        // leaving the form: nothing that was not saved is kept, so unsaved changes are asked about first
        private Step Leave()
        {
            if (!Form.IsDirty)
            {
                return Step.Back;
            }
            PromptResult<bool> Answer = Prompts.Confirm(W.LeaveQuestion(Safe(Form.FileName)), false);
            if (Answer.End == PromptEnd.EndOfInput)
            {
                return Step.EndOfInput;
            }
            if (Answer.IsAnswered && Answer.Value)
            {
                return Step.Back;
            }
            Prompts.Say(W.Kept);
            return Step.Stay;
        }
    }
}
