using CampertronLibrary.function.Base;
using System;
using System.ComponentModel;
using System.IO;
using System.Threading.Tasks;

namespace CampertronLibrary.function.Forms
{
    // The Settings tab (CM5, decision D43): editors for General.yaml, Email.yaml, since D69 Ntfy.yaml, since v0.3.0's
    // PR 5 Web.yaml and, since v0.7.1's PR 4 (D204), Pushover.yaml and, since v0.7.2 (D213, D214), OpenClaw.yaml and Webhook.yaml in the settings folder Load.GetConfig uses
    // (created only after the startup succeeded, like the lookup tabs). Search files are not edited here (CM6), and nothing here searches, connects, sends or publishes, but for the
    // test email and the test notification the user asks for (D86, D88). The providers' checks and words follow the
    // outputTo the General editor shows; no editor changes another file. The web UI uses the same form (one for each
    // browser session), so both UIs edit the same files with the same rules and words (the Full UI rule, D84).
    public sealed class SettingsViewModel : FormObject
    {
        // which file the tab shows
        private enum Shown
        {
            General,
            Email,
            Ntfy,
            Pushover,
            OpenClaw,
            Webhook,
            Web,
        }

        private Shown _Selected = Shown.General;
        private string? _FolderStatus;

        public SettingsViewModel(string ConfigPath) : this(ConfigPath, null, null, null)
        {
        }

        // Host: the thread the test email and the test notification end on (the desktop GUI's GuiHost.Avalonia); the web UI
        // gives none and runs a test itself. ListensOnNetwork: whether the web UI that shows the form listens beyond this
        // computer because of its --listen (Web.yaml's confirmation, WebAccessRule); null in the desktop GUI
        public SettingsViewModel(string ConfigPath, FormHost Host) : this(ConfigPath, null, Host, null)
        {
        }

        internal SettingsViewModel(string ConfigPath, Func<DateTime>? Now) : this(ConfigPath, Now, null, null)
        {
        }

        internal SettingsViewModel(string ConfigPath, Func<DateTime>? Now, FormHost? Host, bool? ListensOnNetwork)
        {
            this.ConfigPath = ConfigPath;
            General = new GeneralSettingsViewModel(new ConfigEditSession<GeneralConfig>(ConfigPath, Now));
            Email = new EmailSettingsViewModel(new ConfigEditSession<EmailConfig>(ConfigPath, Now));
            Ntfy = new NtfySettingsViewModel(new ConfigEditSession<NtfyConfig>(ConfigPath, Now));
            Pushover = new PushoverSettingsViewModel(new ConfigEditSession<PushoverConfig>(ConfigPath, Now));
            OpenClaw = new OpenClawSettingsViewModel(new ConfigEditSession<OpenClawConfig>(ConfigPath, Now));
            Webhook = new WebhookSettingsViewModel(new ConfigEditSession<WebhookConfig>(ConfigPath, Now));
            Web = new WebSettingsViewModel(new ConfigEditSession<WebConfig>(ConfigPath, Now)) { ListensOnNetwork = ListensOnNetwork };
            Email.Test.Host = Host;
            Ntfy.Test.Host = Host;
            Pushover.Test.Host = Host;
            OpenClaw.Test.Host = Host;
            Webhook.Test.Host = Host;
            FollowOutput();
            Ntfy.ShowGeneral = () => IsGeneralSelected = true;
            Pushover.ShowGeneral = () => IsGeneralSelected = true;
            OpenClaw.ShowGeneral = () => IsGeneralSelected = true;
            Webhook.ShowGeneral = () => IsGeneralSelected = true;
            General.PropertyChanged += General_PropertyChanged;
            Email.PropertyChanged += Other_PropertyChanged;
            Ntfy.PropertyChanged += Other_PropertyChanged;
            Pushover.PropertyChanged += Other_PropertyChanged;
            OpenClaw.PropertyChanged += Other_PropertyChanged;
            Webhook.PropertyChanged += Other_PropertyChanged;
            OpenFolderCommand = new RelayCommand(() => _ = OpenFolder());
        }

        public string ConfigPath { get; }
        public GeneralSettingsViewModel General { get; }
        public EmailSettingsViewModel Email { get; }
        public NtfySettingsViewModel Ntfy { get; }
        public PushoverSettingsViewModel Pushover { get; }
        public OpenClawSettingsViewModel OpenClaw { get; }
        public WebhookSettingsViewModel Webhook { get; }
        public WebSettingsViewModel Web { get; }

        // which file the tab shows (a row of radio buttons): a radio button that is unchecked sets false, which changes nothing
        public bool IsGeneralSelected
        {
            get => _Selected == Shown.General;
            set
            {
                if (value)
                {
                    Select(Shown.General);
                }
            }
        }
        public bool IsEmailSelected
        {
            get => _Selected == Shown.Email;
            set
            {
                if (value)
                {
                    Select(Shown.Email);
                }
            }
        }
        public bool IsNtfySelected
        {
            get => _Selected == Shown.Ntfy;
            set
            {
                if (value)
                {
                    Select(Shown.Ntfy);
                }
            }
        }
        public bool IsPushoverSelected
        {
            get => _Selected == Shown.Pushover;
            set
            {
                if (value)
                {
                    Select(Shown.Pushover);
                }
            }
        }
        public bool IsOpenClawSelected
        {
            get => _Selected == Shown.OpenClaw;
            set
            {
                if (value)
                {
                    Select(Shown.OpenClaw);
                }
            }
        }
        public bool IsWebhookSelected
        {
            get => _Selected == Shown.Webhook;
            set
            {
                if (value)
                {
                    Select(Shown.Webhook);
                }
            }
        }
        public bool IsWebSelected
        {
            get => _Selected == Shown.Web;
            set
            {
                if (value)
                {
                    Select(Shown.Web);
                }
            }
        }

        private void Select(Shown File)
        {
            if (_Selected == File)
            {
                return;
            }
            _Selected = File;
            this.RaisePropertyChanged(nameof(IsGeneralSelected));
            this.RaisePropertyChanged(nameof(IsEmailSelected));
            this.RaisePropertyChanged(nameof(IsNtfySelected));
            this.RaisePropertyChanged(nameof(IsPushoverSelected));
            this.RaisePropertyChanged(nameof(IsOpenClawSelected));
            this.RaisePropertyChanged(nameof(IsWebhookSelected));
            this.RaisePropertyChanged(nameof(IsWebSelected));
            Email.HidePassword();
        }

        // opens the settings folder in the platform's file manager (the view sets it to Avalonia's launcher; tests replace
        // it). It gets the settings folder as a directory to show, never a command line.
        public Func<DirectoryInfo, Task<bool>>? FolderLauncher { get; set; }
        public RelayCommand OpenFolderCommand { get; }
        public string? FolderStatus
        {
            get => _FolderStatus;
            private set
            {
                this.RaiseAndSetIfChanged(ref _FolderStatus, value);
                this.RaisePropertyChanged(nameof(HasFolderStatus));
            }
        }
        public bool HasFolderStatus => FolderStatus != null;

        public async Task OpenFolder()
        {
            FolderStatus = null;
            bool Opened = false;
            try
            {
                Opened = FolderLauncher != null && Directory.Exists(ConfigPath) && await FolderLauncher(new DirectoryInfo(ConfigPath));
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException || ex is NotSupportedException
                || ex is System.ComponentModel.Win32Exception)
            {
                Opened = false;
            }
            if (!Opened)
            {
                FolderStatus = "Campertron couldn't open the settings folder. It is " + ConfigPath;
            }
        }

        // when the tab is shown or the window is activated: each editor looks at its file on disk
        public void CheckForExternalChanges()
        {
            General.CheckForExternalChanges();
            Email.CheckForExternalChanges();
            Ntfy.CheckForExternalChanges();
            Pushover.CheckForExternalChanges();
            OpenClaw.CheckForExternalChanges();
            Webhook.CheckForExternalChanges();
            Web.CheckForExternalChanges();
            General.RefreshMonitoringCheck();
        }

        // leaving the tab or the window: the password is masked again
        public void HideSecrets()
        {
            Email.HidePassword();
        }

        // whether any of the editors holds unsaved changes (an automatic restart waits for them, D62)
        public bool HasUnsavedChanges => General.IsDirty || Email.IsDirty || Ntfy.IsDirty || Pushover.IsDirty || OpenClaw.IsDirty || Webhook.IsDirty || Web.IsDirty;

        private void General_PropertyChanged(object? Sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(GeneralSettingsViewModel.IsEmailOutput))
            {
                FollowOutput();
            }
        }

        // the providers' checks and words follow outputTo as the General form shows it and as General.yaml has it on disk
        // (D71: a save there is judged by both, so neither the saved nor the shown outputTo meets a file it would refuse)
        private void FollowOutput()
        {
            OutputType? Saved = General.SavedOutputToValue;
            Email.SetOutput(General.OutputToValue, Saved);
            Ntfy.SetOutput(General.OutputToValue, Saved);
            Pushover.SetOutput(General.OutputToValue, Saved);
            OpenClaw.SetOutput(General.OutputToValue, Saved);
            Webhook.SetOutput(General.OutputToValue, Saved);
        }

        // a save, reload or conflict resolution of a provider's file: the General form checks its outputTo against them again
        // (D71) and its read-only lines about the providers read their files again
        private void Other_PropertyChanged(object? Sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(SettingsFileViewModel.StatusText))
            {
                General.RefreshMonitoringCheck();
            }
        }
    }
}
