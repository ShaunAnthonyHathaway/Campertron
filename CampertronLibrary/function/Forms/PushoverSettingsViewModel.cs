using CampertronLibrary.function.Base;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CampertronLibrary.function.Forms
{
    // Pushover.yaml in Settings > Campertron (v0.7.1's PR 4, D204, business-rules-settings §54): whether Pushover is on and
    // where its two credentials come from. A missing Pushover.yaml is a new file: the form shows Pushover off and nothing is
    // written until the user changes a setting and saves. Both credentials are write-only in every interface: the form never
    // fills a saved one into a box, so no binding, page or terminal can show it; it says only whether one is stored
    // (PushoverCredentialSettings.State) and takes a new one or its removal. Their files are never opened and their variables
    // never read here, but by the test notification (D88: TestNotificationForm, on the user's action only, with the saved
    // file, never kept). A search file under this name stays a search (D203): the form then shows no setting and says why.
    public sealed class PushoverSettingsViewModel : SettingsFileViewModel<PushoverConfig>
    {
        private OutputType? _Output;
        private OutputType? _SavedOutput;

        internal PushoverSettingsViewModel(ConfigEditSession<PushoverConfig> Session) : base(Session)
        {
            Enabled = new BoolSettingField("enabled", "_Enabled: send new openings with Pushover",
                "On: with Output Notifications, the monitoring sends each search's new openings to your Pushover devices. Off: it sends nothing to Pushover; the other settings below are kept. No other Output uses Pushover.");
            AppToken = new PushoverCredentialSettings(this, PushoverCredential.AppToken, "Application token f_ile (recommended)", "Application _token (plain text)", "/run/secrets/pushover_token",
                "The API token of the application you registered at Pushover (pushover.net), 30 letters and digits. Campertron brings none of its own: each user registers their own application there.");
            UserKey = new PushoverCredentialSettings(this, PushoverCredential.UserKey, "User key fi_le (recommended)", "User _key (plain text)", "/run/secrets/pushover_user",
                "Your user key, which Pushover shows on its dashboard when you are signed in, or the key of a group, 30 letters and digits.");
            Add(Enabled);
            foreach (PushoverCredentialSettings Each in Credentials)
            {
                Add(Each.File);
                Add(Each.Plain);
            }
            ShowGeneralCommand = new RelayCommand(() => ShowGeneral?.Invoke());
            Test = new TestNotificationForm(this, NotificationProvider.Pushover, System.IO.Path.GetDirectoryName(FilePath) ?? string.Empty);
            Load();
        }

        public override string Title => "Pushover settings";
        public override string PreviewNote => "Lines starting with - are replaced by the lines starting with +. Nothing else in the file changes, and no other file is written. The application token and the user key are never shown.";
        public BoolSettingField Enabled { get; }
        public PushoverCredentialSettings AppToken { get; }
        public PushoverCredentialSettings UserKey { get; }
        public IReadOnlyList<PushoverCredentialSettings> Credentials => new[] { AppToken, UserKey };

        // the credential a field or a key belongs to (its file's or its plain text's), or null
        internal PushoverCredentialSettings? CredentialOf(string Key) => Credentials.FirstOrDefault(Each => Each.File.Key == Key || Each.Plain.Key == Key);

        // the test notification (D86, D88): its words, whether it can be sent now, its result
        public TestNotificationForm Test { get; }
        public override TestNotificationForm? TestForm => Test;

        // a new Pushover.yaml: nothing is on disk yet (the session's IsNew)
        public bool IsNew => Session.IsNew;

        // a search file has the name (D203): nothing of it is shown or written here, and there is no setting to edit
        public bool NameIsTaken => Session.State == ConfigEditState.ReadOnly && Session.StateReason == ConfigFiles.NameTakenMessage(ConfigFiles.PushoverFileName);

        // Settings > Campertron sets it to show General.yaml, where outputTo is chosen; this editor never changes outputTo
        internal Action? ShowGeneral { get; set; }
        public RelayCommand ShowGeneralCommand { get; }

        // where the monitoring takes each credential from (PushoverCredentials' order)
        public string Sources =>
            "The monitoring takes the application token and the user key each from the first of these that is set up for it, and never falls back to the next one when it can't be used:\n" +
            "1. Its file, recommended: the value stays out of Pushover.yaml.\n" +
            "2. Its environment variable, " + PushoverCredentials.AppTokenVariable + " or " + PushoverCredentials.UserKeyVariable + ", set where the monitoring runs; it can't be set here. Whoever can inspect that process, its service manager or its container (for example with docker inspect) may see it.\n" +
            "3. The plain text stored in Pushover.yaml.\n" +
            "Campertron reads them when the monitoring starts and to send a test notification when you ask for one, and never shows them.";

        // a Pushover that is on while the chosen Output never uses it: the one sentence its own form and the General form say
        internal static string NotUsed(OutputType? Output) =>
            "Pushover is on, but Output " + (Output?.ToString() ?? "(not known)") + " does not use it: only Output Notifications sends with Pushover.";

        // what Pushover does in the monitoring for the outputTo the General editor shows and the form's enabled
        public string ModeText
        {
            get
            {
                bool On = Enabled.IsChecked;
                if (_Output == OutputType.Notifications)
                {
                    return On
                        ? "Output is Notifications: the monitoring sends Pushover notifications while Enabled is on, with every other provider that is on."
                        : "Output is Notifications: the monitoring sends no Pushover notification, because Enabled is off.";
                }
                if (_SavedOutput == OutputType.Notifications)
                {
                    return "Output is Notifications in the saved General.yaml: until you save another Output there, the monitoring "
                        + (On ? "sends Pushover notifications." : "sends no Pushover notification, because Enabled is off.");
                }
                return On ? NotUsed(_Output) + " Choose it in General.yaml."
                    : "Output is " + (_Output?.ToString() ?? "not known") + ": Pushover is used only by the monitoring, with Output Notifications while Enabled is on.";
            }
        }

        // fixed text: where Pushover applies and when a change takes effect
        public string ModeHelp => "Searches you run yourself (Results, and the classic console's Search) need no notification provider. The monitoring reads Pushover.yaml once, when it starts: after you save, restart it or its container. This editor never changes Output; choose it in General.yaml.";

        // General.yaml's outputTo as the General editor shows it, and as General.yaml has it on disk (Saved). No Output needs
        // Pushover, so only the words and the severity of a credential file's problem follow it
        internal void SetOutput(OutputType? Output, OutputType? Saved)
        {
            if (_Output == Output && _SavedOutput == Saved)
            {
                return;
            }
            _Output = Output;
            _SavedOutput = Saved;
            Refresh();
        }

        protected override void Fill()
        {
            Enabled.Fill(Session.Value("enabled") is true);
            foreach (PushoverCredentialSettings Each in Credentials)
            {
                Each.File.Fill(Session.Value(Each.File.Key) as string ?? string.Empty);
                //write-only: a box never holds a credential that is stored, only what the user types
                Each.Plain.Fill(string.Empty);
            }
        }

        protected override void OnRefreshed()
        {
            // D75: each credential file's metadata (never its contents), an error while Pushover is on (shown or saved) and
            // outputTo is Notifications (shown or saved): the monitoring then reads it at its start
            bool InUse = (Enabled.IsChecked || Session.OriginalValue("enabled") is true) && (_Output == OutputType.Notifications || _SavedOutput == OutputType.Notifications);
            foreach (PushoverCredentialSettings Each in Credentials)
            {
                Each.Refresh(InUse);
            }
            this.RaisePropertyChanged(nameof(ModeText));
            this.RaisePropertyChanged(nameof(IsNew));
            this.RaisePropertyChanged(nameof(NameIsTaken));
            Test.Refresh();
        }

        protected override void Apply(SettingField Field)
        {
            if (Session.State != ConfigEditState.Editable || Session.Conflict != null)
            {
                return;
            }
            if (ReferenceEquals(Field, Enabled))
            {
                Session.Set(Field.Key, Enabled.IsChecked);
                return;
            }
            if (Field is not TextSettingField Text)
            {
                return;
            }
            if (Text.IsSecret)
            {
                //what is typed replaces the stored one, without the spaces a copy can bring (no one sees them in a masked
                //box, and no credential has one); an emptied box keeps it (Remove takes it out)
                string Typed = Text.Text.Trim();
                if (Typed.Length == 0)
                {
                    Session.Revert(Field.Key);
                }
                else
                {
                    Session.Set(Field.Key, Typed);
                }
                return;
            }
            // the path as the file has it is no edit; an emptied box removes the key's line (never an empty source)
            if (Text.Text == (Session.OriginalValue(Field.Key) as string ?? string.Empty))
            {
                Session.Revert(Field.Key);
            }
            else
            {
                Session.Set(Field.Key, Text.Text.Length == 0 ? null : Text.Text);
            }
        }

        // an edit made by a credential's own action (its removal): everything shown follows it
        internal void Edited(Action Change)
        {
            StatusText = null;
            Change();
            Refresh();
        }
    }

    // One of Pushover's two credentials in its form (D204): the file that holds it, the plain text in Pushover.yaml
    // (write-only), what is stored or will be, and the removal of each. No value, length or path in any word of it
    public sealed class PushoverCredentialSettings : FormObject
    {
        private readonly PushoverSettingsViewModel _Form;
        private readonly string _Noun;

        internal PushoverCredentialSettings(PushoverSettingsViewModel Form, PushoverCredential Credential, string FileLabel, string PlainLabel, string FileExample, string What)
        {
            _Form = Form;
            _Noun = PushoverCredentials.Noun(Credential);
            this.Credential = Credential;
            File = new TextSettingField(PushoverCredentials.FileKey(Credential), FileLabel,
                "The full path of a file that holds only the " + _Noun + ", such as " + FileExample + " (a Docker secret) or a file only you can read. Campertron reads it when the monitoring starts and for a test notification you ask for, and never shows what it holds. Clear the box to stop using a file.");
            Plain = new TextSettingField(PushoverCredentials.Key(Credential), PlainLabel,
                What + " It is stored as plain text in Pushover.yaml and used only when no " + _Noun + " file is set and " + PushoverCredentials.Variable(Credential) + " is not set.", IsSecret: true);
            RemoveFileCommand = new RelayCommand(RemoveFile, () => CanRemoveFile);
            RemoveCommand = new RelayCommand(Remove, () => CanRemove);
        }

        internal PushoverCredential Credential { get; }
        // "application token" or "user key"
        public string Noun => _Noun;
        public TextSettingField File { get; }
        public TextSettingField Plain { get; }

        // whether Pushover.yaml stores the credential, or what a save will do with it: never the value or its length
        public string State
        {
            get
            {
                if (!_Form.Session.IsChanged(Plain.Key))
                {
                    return IsText(_Form.Session.OriginalValue(Plain.Key)) ? "The " + _Noun + " is stored in Pushover.yaml. It is never shown here."
                        : "No " + _Noun + " is stored in Pushover.yaml.";
                }
                return IsText(_Form.Session.Value(Plain.Key))
                    ? "A new " + _Noun + " was entered: Save writes it into Pushover.yaml. It is never shown here."
                    : "The " + _Noun + " will be removed from Pushover.yaml when you save.";
            }
        }

        public string ReplaceHelp => "To replace it, enter the new " + _Noun + "; an empty box keeps what is stored.";
        public string RemoveLabel => "Remove the " + _Noun;
        public string RemoveFileLabel => "Stop using the " + _Noun + " file";

        // the stored or entered credential can be taken out of Pushover.yaml
        public bool CanRemove => _Form.IsEditable && Plain.IsEditable && IsText(_Form.Session.Value(Plain.Key));
        public RelayCommand RemoveCommand { get; }

        // its file's key is written (also empty): it can be taken out, so the monitoring uses the next source
        public bool CanRemoveFile => _Form.IsEditable && File.IsEditable && _Form.Session.InFile(File.Key) && !_Form.Session.IsRemoved(File.Key);
        public RelayCommand RemoveFileCommand { get; }

        // takes the credential out of Pushover.yaml (an edit, saved with Save); its file, the variable and the other one stay
        public void Remove()
        {
            if (CanRemove)
            {
                _Form.Edited(() =>
                {
                    Plain.Fill(string.Empty);
                    _Form.Session.Set(Plain.Key, null);
                });
            }
        }

        // takes the file's line out of Pushover.yaml (an edit, saved with Save); the file itself is never touched
        public void RemoveFile()
        {
            if (CanRemoveFile)
            {
                _Form.Edited(() =>
                {
                    _Form.Session.Remove(File.Key);
                    File.Fill(string.Empty);
                });
            }
        }

        internal void Refresh(bool InUse)
        {
            if (!_Form.Session.IsRemoved(File.Key))
            {
                SecretFileMessages.Show(File, _Form.Session.Value(File.Key) as string, _Noun, InUse);
            }
            this.RaisePropertyChanged(nameof(State));
            this.RaisePropertyChanged(nameof(CanRemove));
            this.RaisePropertyChanged(nameof(CanRemoveFile));
            RemoveCommand.Refresh();
            RemoveFileCommand.Refresh();
        }

        private static bool IsText(object? Value) => Value is string Text && Text.Length > 0;
    }
}
