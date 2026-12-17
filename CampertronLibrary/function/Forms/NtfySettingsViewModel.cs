using CampertronLibrary.function.Base;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CampertronLibrary.function.Forms
{
    // Ntfy.yaml in Settings > Campertron (decision D69, business-rules §17 and §28): whether ntfy is on, the server, the
    // topic, the access token's file, the priority, the tags and the timeout of the unattended monitoring's ntfy
    // notifications. A missing Ntfy.yaml is a new file: the form shows the defaults (ntfy off) and nothing is written until
    // the user changes a setting and saves, which creates it. The topic is shown only in its own box here and in the
    // preview of a save; no message, status or notice holds it. The access token is never read: tokenFile is only a path,
    // the token file is never opened and CAMPERTRON_NTFY_TOKEN is never read, but by the test notification (D86, D88:
    // TestNotificationForm, on the user's action only, with the saved file, never kept). Nothing else here connects to a
    // server or publishes. Since v0.3.0's PR 5 a random topic can be generated (NtfyTopic): an unsaved edit of Topic.
    public sealed class NtfySettingsViewModel : SettingsFileViewModel<NtfyConfig>
    {
        private const string TagsKey = "tags";
        private const string TokenFileKey = "tokenFile";
        private OutputType? _Output;
        private OutputType? _SavedOutput;

        private static readonly SettingChoice[] OfferedPriorities =
        {
            new SettingChoice(NtfyPriority.Min, "Min: no sound or vibration"),
            new SettingChoice(NtfyPriority.Low, "Low: no sound, shown in the list"),
            new SettingChoice(NtfyPriority.Default, "Default: the phone's usual notification"),
            new SettingChoice(NtfyPriority.High, "High: more noticeable"),
            new SettingChoice(NtfyPriority.Max, "Max: as noticeable as possible"),
        };

        internal NtfySettingsViewModel(ConfigEditSession<NtfyConfig> Session) : base(Session)
        {
            Enabled = new BoolSettingField("enabled", "_Enabled: send new openings with ntfy",
                "On: the monitoring sends each search's new openings to your ntfy topic (with Output Ntfy, or alongside the emails with Output Email). Off: it sends nothing to ntfy; the other settings below are kept.");
            Server = new TextSettingField("server", "Ser_ver",
                "The ntfy server's address only: https://ntfy.sh or your own server, such as https://ntfy.example.net:8443, without a path, topic, user name or password. Use https: with http the topic, the token and every message cross the network unencrypted.");
            Topic = new TextSettingField("topic", "_Topic",
                "The topic Campertron publishes to and you subscribe to in the ntfy app: letters, digits, - and _, up to 64 characters. On a server without access control the topic works like a password: anyone who knows it can read your notifications, so choose a long random one. It is shown only here, never in a message, the current configuration or a log.");
            TokenFile = new TextSettingField(TokenFileKey, "Access token f_ile (optional)",
                "The full path of a file that holds only an ntfy access token, such as /run/secrets/ntfy_token, for a server or topic that needs one. The monitoring reads the file when it starts; this window reads the token only to send a test notification when you ask for one, never shows it, and Ntfy.yaml never holds the token. Without a token file the monitoring uses the environment variable CAMPERTRON_NTFY_TOKEN if it is set where it runs (set it there), else no token.");
            Priority = new ChoiceSettingField("priority", "_Priority", "How noticeable the notification is on your phone or desktop.");
            Tags = new ListSettingField(TagsKey, "T_ags (optional)",
                "ntfy tags, each 1 to 64 letters, digits, _, + or -. A tag that is an emoji short code, such as tent, shows as that emoji. Without the tags setting Campertron sends tent.",
                "tag", "An ntfy tag, such as tent.", "One tag per row. Empty rows are ignored.");
            TimeoutSeconds = new TextSettingField("timeoutSeconds", "Ti_meout (seconds)", "How long one notification may take, from 1 to 120 seconds; 30 when it is not set.");
            Add(Enabled);
            Add(Server);
            Add(Topic);
            Add(TokenFile);
            Add(Priority);
            Add(Tags);
            Add(TimeoutSeconds);
            RemoveTokenFileCommand = new RelayCommand(RemoveTokenFile, () => CanRemoveTokenFile);
            ShowGeneralCommand = new RelayCommand(() => ShowGeneral?.Invoke());
            GenerateTopicCommand = new RelayCommand(GenerateTopic, () => CanGenerateTopic);
            Test = new TestNotificationForm(this, NotificationProvider.Ntfy, System.IO.Path.GetDirectoryName(FilePath) ?? string.Empty);
            Load();
        }

        // the test notification (D86, D88): its words, whether it can be sent now, its result
        public TestNotificationForm Test { get; }
        public override TestNotificationForm? TestForm => Test;

        // ---- the random topic (D86) ----

        public string GenerateTopicLabel => "Generate a random topic";
        public string GenerateTopicHelp => "Puts a new random topic in Topic: campertron- and 26 random letters and digits (about 134 bits), from this computer's cryptographic random number generator. No server is asked, so nothing says whether a server has the topic already. On a server without access control anyone who knows the topic can read its notifications; an access token, where the server uses one, protects them better. The topic is an unsaved change: Save writes it, Revert brings back the previous topic. After you save a new topic, subscribe to it in the ntfy app. The access token is not changed.";
        public const string TopicGenerated = "A new random topic is in Topic. Save to keep it, or Revert to bring back the previous topic; after saving, subscribe to the new topic in the ntfy app.";
        public bool CanGenerateTopic => IsEditable && Topic.IsEditable;
        public RelayCommand GenerateTopicCommand { get; }

        // puts a new random topic into Topic, as if the user typed it: an unsaved change (Save writes it, Revert restores the
        // previous one); nothing is written and no server is asked
        public void GenerateTopic()
        {
            if (!CanGenerateTopic)
            {
                return;
            }
            Topic.Text = NtfyTopic.New();
            StatusText = TopicGenerated;
            StatusIsError = false;
        }

        public override string Title => "ntfy settings";
        public override string PreviewNote => "Lines starting with - are replaced by the lines starting with +. Nothing else in the file changes, and no other file is written.";
        public BoolSettingField Enabled { get; }
        public TextSettingField Server { get; }
        public TextSettingField Topic { get; }
        public TextSettingField TokenFile { get; }
        public ChoiceSettingField Priority { get; }
        public ListSettingField Tags { get; }
        public TextSettingField TimeoutSeconds { get; }
        public RelayCommand AddTagCommand => Tags.AddCommand;

        // a new Ntfy.yaml: nothing is on disk yet (the session's IsNew)
        public bool IsNew => Session.IsNew;

        // tokenFile is written in the file (also empty): it can be removed, so the monitoring uses CAMPERTRON_NTFY_TOKEN or
        // no token instead
        public bool CanRemoveTokenFile => IsEditable && TokenFile.IsEditable && Session.InFile(TokenFileKey) && !Session.IsRemoved(TokenFileKey);
        public RelayCommand RemoveTokenFileCommand { get; }

        // Settings > Campertron sets it to show General.yaml, where outputTo is chosen; this editor never changes outputTo
        internal Action? ShowGeneral { get; set; }
        public RelayCommand ShowGeneralCommand { get; }

        // what ntfy does in the unattended monitoring for the outputTo the General editor shows and the form's enabled
        public string ModeText
        {
            get
            {
                bool On = Enabled.IsChecked;
                if (_Output != OutputType.Ntfy && _SavedOutput == OutputType.Ntfy)
                {
                    return "Output is Ntfy in the saved General.yaml, which needs ntfy until you save another Output there, so its problems block saving.";
                }
                return _Output switch
                {
                    OutputType.Ntfy => On
                        ? "Output is Ntfy: the monitoring sends new openings with ntfy only. ntfy is required, so its problems block saving."
                        : "Output is Ntfy, which needs ntfy: turn Enabled on, or choose another Output in General.yaml. ntfy is required, so its problems block saving.",
                    OutputType.Email => On
                        ? "Output is Email: the monitoring sends emails and, while Enabled is on, ntfy notifications too."
                        : "Output is Email: the monitoring sends emails only, because Enabled is off.",
                    OutputType.Notifications => On
                        ? "Output is Notifications: the monitoring sends ntfy notifications while Enabled is on, with every other provider that is on."
                        : "Output is Notifications: the monitoring sends no ntfy notification, because Enabled is off.",
                    _ => "Output is " + (_Output?.ToString() ?? "not known") + ": nothing is sent. ntfy is used only by the monitoring, with Output Ntfy (ntfy only), Email (email, and ntfy while Enabled is on) or Notifications (every provider that is on).",
                };
            }
        }

        // fixed text: where ntfy applies and when a change takes effect
        public string ModeHelp => "Searches you run yourself (Results, and the classic console's Search) need no notification provider. The monitoring reads Ntfy.yaml once, when it starts: after you save, restart it or its container. This editor never changes Output; choose it in General.yaml.";

        // General.yaml's outputTo as the General editor shows it, and as General.yaml has it on disk (Saved). With Ntfy in
        // either, ntfy is required (D71), so a save here never leaves a Ntfy.yaml that the saved or the shown outputTo: Ntfy
        // would refuse
        internal void SetOutput(OutputType? Output, OutputType? Saved)
        {
            _Output = Output;
            _SavedOutput = Saved;
            bool Required = Output == OutputType.Ntfy || Saved == OutputType.Ntfy;
            if (Session.NtfyRequired != Required)
            {
                Session.NtfyRequired = Required;
                Refresh();
            }
            this.RaisePropertyChanged(nameof(ModeText));
        }

        protected override void Fill()
        {
            Enabled.Fill(Session.Value("enabled") is true);
            Server.Fill(Session.Value("server") as string ?? string.Empty);
            Topic.Fill(Session.Value("topic") as string ?? string.Empty);
            TokenFile.Fill(Session.Value(TokenFileKey) as string ?? string.Empty);
            NtfyPriority? Current = Session.Value("priority") as NtfyPriority?;
            List<SettingChoice> Choices = OfferedPriorities.ToList();
            SettingChoice? Selected = Choices.FirstOrDefault(C => Current != null && C.Value.Equals(Current.Value));
            if (Current != null && Selected == null)
            {
                // a number that is no ntfy priority: kept as the file has it until the user chooses one
                Selected = new SettingChoice(Current.Value, "Not a valid choice (kept as the file has it)");
                Choices.Add(Selected);
            }
            Priority.Fill(Choices, Selected);
            FillList(Tags);
            TimeoutSeconds.Fill(Session.Value("timeoutSeconds") is int Seconds ? Seconds.ToString(CultureInfo.InvariantCulture) : string.Empty);
            this.RaisePropertyChanged(nameof(ModeText));
            this.RaisePropertyChanged(nameof(IsNew));
        }

        public void AddTag()
        {
            Tags.AddRow();
        }

        // removes tokenFile's line from Ntfy.yaml (an edit, saved with Save)
        public void RemoveTokenFile()
        {
            if (!CanRemoveTokenFile)
            {
                return;
            }
            StatusText = null;
            TokenFile.InputError = null;
            Session.Remove(TokenFileKey);
            TokenFile.Fill(string.Empty);
            Refresh();
        }

        protected override void OnRefreshed()
        {
            // D75: the token file's metadata (never its contents), an error while ntfy is on (shown or saved) and outputTo is
            // Email or Ntfy (shown or saved): the monitoring then reads the token at its start
            if (!Session.IsRemoved(TokenFileKey))
            {
                bool On = Enabled.IsChecked || Session.OriginalValue("enabled") is true;
                bool Monitoring = OutputTypes.IsMonitoring(_Output) || OutputTypes.IsMonitoring(_SavedOutput);
                SecretFileMessages.Show(TokenFile, Session.Value(TokenFileKey) as string, "token", On && Monitoring);
            }
            this.RaisePropertyChanged(nameof(CanRemoveTokenFile));
            this.RaisePropertyChanged(nameof(IsNew));
            RemoveTokenFileCommand.Refresh();
            this.RaisePropertyChanged(nameof(CanGenerateTopic));
            GenerateTopicCommand?.Refresh();
            Test?.Refresh();
        }

        protected override void Apply(SettingField Field)
        {
            if (Session.State != ConfigEditState.Editable || Session.Conflict != null)
            {
                return;
            }
            switch (Field.Key)
            {
                case "enabled":
                    Session.Set("enabled", Enabled.IsChecked);
                    this.RaisePropertyChanged(nameof(ModeText));
                    return;
                case "priority":
                    if (Priority.Selected != null)
                    {
                        Session.Set("priority", (NtfyPriority)Priority.Selected.Value);
                    }
                    return;
                case "timeoutSeconds":
                    // the supported range is enforced here too (D69): the validation alone reports it only as a warning
                    // while ntfy is off, and the GUI never writes a timeout the monitoring would refuse once it is on
                    if (int.TryParse(TimeoutSeconds.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int Seconds)
                        && Seconds >= NtfyEndpoint.MinTimeoutSeconds && Seconds <= NtfyEndpoint.MaxTimeoutSeconds)
                    {
                        TimeoutSeconds.InputError = null;
                        Session.Set("timeoutSeconds", Seconds);
                    }
                    else
                    {
                        TimeoutSeconds.InputError = $"Enter a whole number of seconds from {NtfyEndpoint.MinTimeoutSeconds} to {NtfyEndpoint.MaxTimeoutSeconds}, such as 30.";
                        Session.Revert("timeoutSeconds");
                    }
                    return;
            }
            if (Field is not TextSettingField Text)
            {
                return;
            }
            // an empty box is the file's empty or missing value; anything else is the text as entered. An emptied
            // tokenFile removes its line (never an empty token source)
            string Shown = Session.OriginalValue(Field.Key) as string ?? string.Empty;
            if (Text.Text == Shown)
            {
                Session.Revert(Field.Key);
            }
            else if (Field.Key == TokenFileKey && Text.Text.Length == 0)
            {
                Session.Set(TokenFileKey, null);
            }
            else
            {
                Session.Set(Field.Key, Text.Text);
            }
        }
    }
}
