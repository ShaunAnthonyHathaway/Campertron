using CampertronLibrary.function.Base;
using System;
using System.Collections.Generic;

namespace CampertronLibrary.function.Forms
{
    // The settings file of a notification provider that only Output Notifications uses (Pushover.yaml since v0.7.1's PR 4,
    // D204; OpenClaw.yaml and Webhook.yaml since v0.7.2, D211; business-rules-settings §54, §57, §58): what every such form has, written once. Its
    // Enabled, which only the user turns on; its secrets, write-only in every interface (CredentialSettings): the form never
    // fills a saved one into a box, so no binding, page or terminal can show it, and it takes a new one or its removal. Their
    // files are never opened and their variables' values never read here, but by the test notification (D88:
    // TestNotificationForm, on the user's action only, with the saved file, never kept). A missing file is a new one: the form
    // shows the provider off, and nothing is written until the user changes a setting and saves. A search file under the
    // file's name stays a search (D203): the form then shows no setting and says why.
    public abstract class ProviderSettingsViewModel<T> : SettingsFileViewModel<T> where T : class, new()
    {
        private readonly string _Name;
        private readonly string _Called;
        private readonly List<CredentialSettings<T>> _Credentials = new List<CredentialSettings<T>>();
        private OutputType? _Output;
        private OutputType? _SavedOutput;

        // Name: the provider's ("Pushover"), before "notifications". Called: how a sentence calls it when that is another word
        // ("the webhook"). EnabledLabel and To: how its switch is called and where its notifications go
        private protected ProviderSettingsViewModel(ConfigEditSession<T> Session, NotificationProvider Provider, string Name, string EnabledLabel, string To, string? Called = null) : base(Session)
        {
            _Name = Name;
            _Called = Called ?? Name;
            Enabled = new BoolSettingField("enabled", EnabledLabel,
                "On: with Output Notifications, the monitoring sends each search's new openings to " + To + ". Off: it sends nothing to " + _Called + "; the other settings below are kept. No other Output uses " + _Called + ".");
            Add(Enabled);
            ShowGeneralCommand = new RelayCommand(() => ShowGeneral?.Invoke());
            Test = new TestNotificationForm(this, Provider, System.IO.Path.GetDirectoryName(FilePath) ?? string.Empty);
        }

        // one of its secrets; the form adds the two fields where it shows them
        private protected CredentialSettings AddCredential(string Noun, TextSettingField File, TextSettingField Plain, string Variable, Func<bool> VariableIsSet)
        {
            var Credential = new CredentialSettings<T>(this, Noun, File, Plain, Variable, VariableIsSet);
            _Credentials.Add(Credential);
            return Credential;
        }

        public BoolSettingField Enabled { get; }
        public override IReadOnlyList<CredentialSettings> Credentials => _Credentials;

        // the test notification (D86, D88): its words, whether it can be sent now, its result
        public TestNotificationForm Test { get; }
        public override TestNotificationForm? TestForm => Test;

        // a new file: nothing is on disk yet (the session's IsNew)
        public override bool IsNew => Session.IsNew;

        // a search file has the name (D203): nothing of it is shown or written here, and there is no setting to edit
        public override bool NameIsTaken => Session.State == ConfigEditState.ReadOnly && Session.StateReason == ConfigFiles.NameTakenMessage(FileName);

        // Settings > Campertron sets it to show General.yaml, where outputTo is chosen; this editor never changes outputTo
        internal Action? ShowGeneral { get; set; }
        public RelayCommand ShowGeneralCommand { get; }

        // what the provider does in the monitoring for the outputTo the General editor shows and the form's enabled
        public override string ModeText
        {
            get
            {
                bool On = Enabled.IsChecked;
                if (_Output == OutputType.Notifications)
                {
                    return On
                        ? "Output is Notifications: the monitoring sends " + _Name + " notifications while Enabled is on, with every other provider that is on."
                        : "Output is Notifications: the monitoring sends no " + _Name + " notification, because Enabled is off.";
                }
                if (_SavedOutput == OutputType.Notifications)
                {
                    return "Output is Notifications in the saved General.yaml: until you save another Output there, the monitoring "
                        + (On ? "sends " + _Name + " notifications." : "sends no " + _Name + " notification, because Enabled is off.");
                }
                return On ? char.ToUpperInvariant(_Called[0]) + NotificationsStatus.NotUsed(_Called, _Output).Substring(1) + " Choose it in General.yaml."
                    : "Output is " + (_Output?.ToString() ?? "not known") + ": " + _Called + " is used only by the monitoring, with Output Notifications while Enabled is on.";
            }
        }

        // fixed text: where the provider applies and when a change takes effect
        public override string ModeHelp => "Searches you run yourself (Results, and the classic console's Search) need no notification provider. The monitoring reads " + FileName
            + " once, when it starts: after you save, restart it or its container. This editor never changes Output; choose it in General.yaml.";

        // General.yaml's outputTo as the General editor shows it, and as General.yaml has it on disk (Saved). No Output needs
        // the provider, so only the words and the severity of a secret file's problem follow it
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
            Enabled.Fill(Session.Value(Enabled.Key) is true);
            foreach (CredentialSettings<T> Each in _Credentials)
            {
                Each.File.Fill(Session.Value(Each.File.Key) as string ?? string.Empty);
                //write-only: a box never holds a secret that is stored, only what the user types
                Each.Plain.Fill(string.Empty);
            }
        }

        protected override void OnRefreshed()
        {
            // D75: a secret file's problem is an error while the provider is on (shown or saved) and outputTo is Notifications
            // (shown or saved): the monitoring then reads it at its start
            bool InUse = (Enabled.IsChecked || Session.OriginalValue(Enabled.Key) is true) && (_Output == OutputType.Notifications || _SavedOutput == OutputType.Notifications);
            foreach (CredentialSettings<T> Each in _Credentials)
            {
                Each.Refresh(InUse);
            }
            this.RaisePropertyChanged(nameof(ModeText));
            this.RaisePropertyChanged(nameof(IsNew));
            this.RaisePropertyChanged(nameof(NameIsTaken));
            Test.Refresh();
        }

        // the switch, a secret and a text; a provider's other fields are its own form's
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
                //box, and no secret here has one); an emptied box keeps it (Remove takes it out)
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
            // the text as the file has it is no edit; an emptied box removes the key's line (never an empty source)
            if (Text.Text == (Session.OriginalValue(Field.Key) as string ?? string.Empty))
            {
                Session.Revert(Field.Key);
            }
            else
            {
                Session.Set(Field.Key, Text.Text.Length == 0 ? null : Text.Text);
            }
        }

        // an edit made by a secret's own action (its removal): everything shown follows it
        internal void Edited(Action Change)
        {
            StatusText = null;
            Change();
            Refresh();
        }
    }
}
