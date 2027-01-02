using System.Net.Mail;
using System.Reflection;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;

namespace CampertronLibrary.function.Base
{
    // a settings file Campertron refuses because of what the validation found (D41). Its message is the errors' messages,
    // which hold key names and numbers only, never a value of the file
    internal sealed class ConfigValidationException : Exception
    {
        internal ConfigValidationException(string Message, IReadOnlyList<ConfigDiagnostic> Diagnostics) : base(Message)
        {
            this.Diagnostics = Diagnostics;
        }
        internal IReadOnlyList<ConfigDiagnostic> Diagnostics { get; }
    }

    // Validation of Campertron's settings files (CM3, decision D41; business-rules.md §15). It reads a file exactly as the
    // loaders do (Yaml.ReadSettingsText and Yaml.ScanSettings: the same limits; Yaml.SettingsDeserializer on the same
    // events: the same naming, enums and unknown-key rejection, D20), so an Error about the YAML means the loader refuses
    // the file too, and then checks what the loaded settings mean. Diagnostics name the file, key, list item and position,
    // never a value (ConfigDiagnostic). Severity: Error, Campertron refuses the file (or, for Email.yaml with outputTo:
    // Email, refuses to start the Email loop); Warning, it uses the file but probably not as intended; Info, a fact.
    //
    // At run time the loaders refuse, through ThrowIfRefused, only what would otherwise take a dangerous path (a search
    // window that runs toward DateTime.MaxValue, a filter item that stops the search, an undefined numeric choice, a
    // refresh interval that stops the start or refreshes on every start); errors the loaders already refused before D41
    // (YAML errors, too few or unreadable dates, equal dates) keep their own messages. Warnings are not printed at run
    // time; they are for a caller that shows settings (the later GUI). Nothing here opens a network connection, sends,
    // writes or deletes a file.
    internal static class ConfigValidation
    {
        // the errors the run-time loaders refuse through this validation
        private static readonly HashSet<ConfigCode> RefusedByCheck = new()
        {
            ConfigCode.InvalidChoice,
            ConfigCode.RefreshIntervalInvalid,
            ConfigCode.SearchValueNegative,
            ConfigCode.SearchWindowOutOfRange,
            ConfigCode.ListItemNull,
            ConfigCode.FilterMatchingInvalid
        };

        // the filter lists whose empty (null) item stops a search (FilterData calls Contains on it)
        private static readonly string[] ItemNullStops = { "includeEquipment", "excludeEquipment", "includeAttributes", "excludeAttributes", "includeCampsiteType", "excludeCampsiteType" };

        // what the validation says of a search whose consecutiveDays is missing or below 1, for every output
        internal const string ConsecutiveDaysBelowOneMessage = "consecutiveDays is missing or below 1: the search uses 1 and shows single nights.";

        // a search's filterMatching (D51) and the names it may be written as (in any case, as every Campertron choice)
        internal const string FilterMatchingKey = "filterMatching";
        private static readonly string[] FilterMatchingNames = Enum.GetNames<FilterMatchMode>();
        private const string FilterMatchingMessage = "filterMatching must be Exact or Contains; a search file without filterMatching uses Contains.";

        // ---- run time ----

        // throws, for a loader, if the diagnostics hold an error it refuses through this validation
        internal static void ThrowIfRefused(IEnumerable<ConfigDiagnostic> Diagnostics)
        {
            List<ConfigDiagnostic> Refused = Diagnostics.Where(D => D.Severity == ConfigSeverity.Error && RefusedByCheck.Contains(D.Code)).ToList();
            if (Refused.Count > 0)
            {
                throw new ConfigValidationException(string.Join(" ", Refused.Select(D => D.Message)), Refused);
            }
        }

        // before the Email loop searches anything (Load.RunConsoleSearch): Email.yaml must hold what sending needs. Throws
        // ConfigValidationException naming the settings, never their values. No connection is made and nothing is sent
        internal static void ThrowIfEmailOutputRefused(EmailConfig? Email)
        {
            List<ConfigDiagnostic> Errors = CheckEmail(Email, true, ConfigFiles.EmailFileName, null).Where(D => D.Severity == ConfigSeverity.Error).ToList();
            if (Errors.Count > 0)
            {
                throw new ConfigValidationException("the Email output can't start: " + string.Join(" ", Errors.Select(D => D.Message)), Errors);
            }
        }

        // D86/D88: what a test email refuses in Email.yaml as it is saved: exactly what email mode's start refuses
        // (ThrowIfEmailOutputRefused's errors), whatever outputTo is. No connection is made here
        internal static List<ConfigDiagnostic> TestEmailErrors(EmailConfig? Email) =>
            CheckEmail(Email, true, ConfigFiles.EmailFileName, null).Where(D => D.Severity == ConfigSeverity.Error).ToList();

        // D86/D88: what a test notification refuses in Ntfy.yaml as it is saved: what the monitoring's start refuses with ntfy
        // required (ThrowIfNtfyOutputRefused's errors: the server, the topic, the tags, the timeout and tokenFile's form), but
        // not enabled: false, so the settings can be tested before ntfy is turned on. No connection is made here
        internal static List<ConfigDiagnostic> TestNtfyErrors(NtfyConfig? Ntfy) =>
            CheckNtfy(Ntfy, true, ConfigFiles.NtfyFileName, null).Where(D => D.Severity == ConfigSeverity.Error && D.Code != ConfigCode.NtfyDisabled).ToList();

        private const string NtfyMissingMessage = "The file does not exist, and outputTo: Ntfy needs it with enabled: true, the server and the topic.";

        // before the unattended monitoring searches anything (Load.RunConsoleSearch, D67): Ntfy.yaml must be usable when ntfy is
        // enabled, or when outputTo: Ntfy requires it (Required). Throws ConfigValidationException naming the settings, never
        // their values (never the topic). No connection is made and nothing is published
        internal static void ThrowIfNtfyOutputRefused(NtfyConfig? Ntfy, bool Required, bool FileExists = true)
        {
            if (!FileExists && Required)
            {
                //outputTo: Ntfy without Ntfy.yaml: said as the folder's validation says it, not as an empty file
                ConfigDiagnostic Missing = Make(ConfigCode.FileMissing, ConfigSeverity.Error, ConfigFileKind.Ntfy, ConfigFiles.NtfyFileName, null, null, null,
                    NtfyMissingMessage);
                throw new ConfigValidationException("the ntfy output can't start: " + Missing.Message, new[] { Missing });
            }
            List<ConfigDiagnostic> Errors = NtfyStartErrors(Ntfy, Required);
            if (Errors.Count > 0)
            {
                throw new ConfigValidationException("the ntfy output can't start: " + string.Join(" ", Errors.Select(D => D.Message)), Errors);
            }
        }

        // what the monitoring's start refuses in Ntfy.yaml's settings: nothing while ntfy is off and not required (it is not
        // used then, so a value written but invalid, an error since D71, is not the start's concern), else CheckNtfy's errors
        private static List<ConfigDiagnostic> NtfyStartErrors(NtfyConfig? Ntfy, bool Required) =>
            Ntfy != null && !Ntfy.Enabled && !Required
                ? new List<ConfigDiagnostic>()
                : CheckNtfy(Ntfy, Required, ConfigFiles.NtfyFileName, null).Where(D => D.Severity == ConfigSeverity.Error).ToList();

        // before the monitoring searches anything, with Pushover on (v0.7.1's PR 3): Pushover.yaml must hold no value that
        // can't be used. Throws ConfigValidationException naming the settings, never their values. A credential that no
        // source gives is the start's next check (Load.PushoverCredentialStartProblem), for its variable may give it. No
        // connection is made
        internal static void ThrowIfPushoverOutputRefused(PushoverConfig? Pushover)
        {
            List<ConfigDiagnostic> Errors = PushoverErrors(Pushover);
            if (Errors.Count > 0)
            {
                throw new ConfigValidationException("the Pushover output can't start: " + string.Join(" ", Errors.Select(D => D.Message)), Errors);
            }
        }

        // what the start, and a test of the saved file (ER-39), refuse in Pushover.yaml's settings. A test needs no
        // enabled: true
        internal static List<ConfigDiagnostic> PushoverErrors(PushoverConfig? Pushover) =>
            CheckPushover(Pushover, ConfigFiles.PushoverFileName, null).Where(D => D.Severity == ConfigSeverity.Error).ToList();

        // the same for OpenClaw (v0.7.2's PR 3); a token that no source gives is Load.OpenClawTokenStartProblem's
        internal static void ThrowIfOpenClawOutputRefused(OpenClawConfig? OpenClaw)
        {
            List<ConfigDiagnostic> Errors = OpenClawErrors(OpenClaw, true);
            if (Errors.Count > 0)
            {
                throw new ConfigValidationException("the OpenClaw output can't start: " + string.Join(" ", Errors.Select(D => D.Message)), Errors);
            }
        }

        // what the start refuses in OpenClaw.yaml's settings; what a test of the saved file (ER-39) does, with Needed: the values
        // a send can't do without, whether enabled is on or off
        internal static List<ConfigDiagnostic> OpenClawErrors(OpenClawConfig? OpenClaw, bool Needed) =>
            CheckOpenClaw(OpenClaw, ConfigFiles.OpenClawFileName, null, Needed).Where(D => D.Severity == ConfigSeverity.Error).ToList();

        // the same for the webhook (v0.7.2's PR 5); a configured token that can't be used is Load.WebhookTokenStartProblem's
        internal static void ThrowIfWebhookOutputRefused(WebhookConfig? Webhook)
        {
            List<ConfigDiagnostic> Errors = WebhookErrors(Webhook, true);
            if (Errors.Count > 0)
            {
                throw new ConfigValidationException("the webhook output can't start: " + string.Join(" ", Errors.Select(D => D.Message)), Errors);
            }
        }

        // as OpenClawErrors
        internal static List<ConfigDiagnostic> WebhookErrors(WebhookConfig? Webhook, bool Needed) =>
            CheckWebhook(Webhook, ConfigFiles.WebhookFileName, null, Needed).Where(D => D.Severity == ConfigSeverity.Error).ToList();

        // outputTo: Notifications with nothing turned on
        internal const string NoProviderMessage = "outputTo: Notifications sends with every provider that is turned on, and none is.";
        internal const string NoProviderFix = "Set enabled: true in Email.yaml, Ntfy.yaml, Pushover.yaml, OpenClaw.yaml or Webhook.yaml for each one you want, or choose outputTo: Email or Ntfy.";

        // D71: what the unattended monitoring's start would refuse in the settings folder's Email.yaml and Ntfy.yaml for this
        // outputTo, with the files read as the loaders read them: for outputTo: Email, Email.yaml's errors as email mode's start
        // judges them (ThrowIfEmailOutputRefused); for outputTo: Email or Ntfy, Ntfy.yaml's as ThrowIfNtfyOutputRefused judges
        // them (a missing Ntfy.yaml only for outputTo: Ntfy). Since v0.7.1's PR 3, for outputTo: Notifications, the same
        // of each provider's file that turns it on, Pushover.yaml's, OpenClaw.yaml's and Webhook.yaml's too, or that none does. Nothing for another outputTo.
        // The GUI checks it before it saves such an outputTo. The SMTP password and ntfy's token are not resolved (their
        // files and variables are read only by the monitoring's start), and the search files are not looked at (D64's
        // check). Since D134 (v0.4.0's phase 16b) a Candidate gives Email.yaml's and Ntfy.yaml's text, or that the file is
        // absent, instead of the folder's (the settings transfer's candidate, judged before anything is written): the same
        // checks and words; without one, the folder
        internal static List<ConfigDiagnostic> MonitoringStartErrors(string ConfigPath, OutputType? Output, DateTime Now, ConfigCandidate? Candidate = null)
        {
            var Out = new List<ConfigDiagnostic>();
            if (!OutputTypes.IsMonitoring(Output))
            {
                return Out;
            }
            if (Output == OutputType.Notifications)
            {
                return NotificationsStartErrors(ConfigPath, Now, Candidate);
            }
            if (Output == OutputType.Email)
            {
                Out.AddRange(ValidateFile(ConfigPath, ConfigFiles.EmailFileName, Candidate, Now, OutputType.Email, out _).Where(D => D.Severity == ConfigSeverity.Error));
            }
            bool Required = Output == OutputType.Ntfy;
            if (!(Candidate?.Exists(ConfigPath, ConfigFiles.NtfyFileName) ?? File.Exists(Path.Join(ConfigPath, ConfigFiles.NtfyFileName))))
            {
                if (Required)
                {
                    Out.Add(Make(ConfigCode.FileMissing, ConfigSeverity.Error, ConfigFileKind.Ntfy, ConfigFiles.NtfyFileName, null, null, null,
                        NtfyMissingMessage));
                }
                return Out;
            }
            List<ConfigDiagnostic> Found = ValidateFile(ConfigPath, ConfigFiles.NtfyFileName, Candidate, Now, Output, out object? Settings);
            if (Settings is NtfyConfig N && !N.Enabled && !Required)
            {
                return Out;
            }
            Out.AddRange(Found.Where(D => D.Severity == ConfigSeverity.Error));
            return Out;
        }

        // the same for outputTo: Notifications: a provider's file counts while it turns the provider on, and one that can't be
        // loaded always does, for nothing says that it is off (the start stops on it). A missing file is off
        private static List<ConfigDiagnostic> NotificationsStartErrors(string ConfigPath, DateTime Now, ConfigCandidate? Candidate)
        {
            var Out = new List<ConfigDiagnostic>();
            bool AnyOn = false;
            foreach (string FileName in new[] { ConfigFiles.EmailFileName, ConfigFiles.NtfyFileName, ConfigFiles.PushoverFileName, ConfigFiles.OpenClawFileName, ConfigFiles.WebhookFileName })
            {
                if (!(Candidate?.Exists(ConfigPath, FileName) ?? File.Exists(Path.Join(ConfigPath, FileName)))
                    || ConfigFiles.NameIsTaken(ConfigPath, FileName))
                {
                    continue;
                }
                List<ConfigDiagnostic> Found = ValidateFile(ConfigPath, FileName, Candidate, Now, OutputType.Notifications, out object? Settings);
                bool? On = Settings switch { EmailConfig E => E.Enabled, NtfyConfig N => N.Enabled, PushoverConfig P => P.Enabled, OpenClawConfig O => O.Enabled, WebhookConfig W => W.Enabled, _ => null };
                if (On != false)
                {
                    Out.AddRange(Found.Where(D => D.Severity == ConfigSeverity.Error));
                }
                AnyOn |= On == true;
            }
            if (!AnyOn && Out.Count == 0)
            {
                Out.Add(NoProvider(ConfigPath));
            }
            return Out;
        }

        // every provider's secret that is missing where this runs: what the two below find (the webhook needs no token)
        internal static List<ConfigDiagnostic> MissingProviderSecrets(string ConfigPath, DateTime Now, ConfigCandidate? Candidate = null) =>
            MissingPushoverCredentials(ConfigPath, Now, Candidate).Concat(MissingOpenClawToken(ConfigPath, Now, Candidate)).ToList();

        // the same for an OpenClaw.yaml that is on and its hook token (v0.7.2's PR 3)
        private static List<ConfigDiagnostic> MissingOpenClawToken(string ConfigPath, DateTime Now, ConfigCandidate? Candidate)
        {
            if (!(Candidate?.Exists(ConfigPath, ConfigFiles.OpenClawFileName) ?? File.Exists(Path.Join(ConfigPath, ConfigFiles.OpenClawFileName)))
                || ConfigFiles.NameIsTaken(ConfigPath, ConfigFiles.OpenClawFileName) || BearerTokens.VariableIsSet(OpenClawPublisher.TokenNames))
            {
                return new List<ConfigDiagnostic>();
            }
            List<ConfigDiagnostic> Found = ValidateFile(ConfigPath, ConfigFiles.OpenClawFileName, Candidate, Now, OutputType.Notifications, out object? Settings);
            return Settings is not OpenClawConfig { Enabled: true } ? new List<ConfigDiagnostic>() : Found.Where(D => D.Code == ConfigCode.BearerTokenMissing).ToList();
        }

        // The credentials that a Pushover.yaml that is on (the folder's, or a Candidate's) gives no source for where this runs: no
        // file, no variable set here (yes or no only, ER-53) and no text in it, with the validation's own warning of each. The
        // validation only warns, since a variable of another computer may give it; the start here would refuse (v0.7.1's PR 4,
        // D204; since PR 5 also what an import asks before it takes Output Notifications)
        internal static List<ConfigDiagnostic> MissingPushoverCredentials(string ConfigPath, DateTime Now, ConfigCandidate? Candidate = null)
        {
            if (!(Candidate?.Exists(ConfigPath, ConfigFiles.PushoverFileName) ?? File.Exists(Path.Join(ConfigPath, ConfigFiles.PushoverFileName))) || ConfigFiles.NameIsTaken(ConfigPath, ConfigFiles.PushoverFileName))
            {
                return new List<ConfigDiagnostic>();
            }
            List<ConfigDiagnostic> Found = ValidateFile(ConfigPath, ConfigFiles.PushoverFileName, Candidate, Now, OutputType.Notifications, out object? Settings);
            return Settings is not PushoverConfig { Enabled: true } ? new List<ConfigDiagnostic>()
                : Found.Where(D => D.Code == ConfigCode.PushoverCredentialMissing && !PushoverCredentials.All.Any(C => PushoverCredentials.Key(C) == D.Key && PushoverCredentials.VariableIsSet(C))).ToList();
        }

        private static ConfigDiagnostic NoProvider(string ConfigPath) =>
            Make(ConfigCode.NoProviderEnabled, ConfigSeverity.Error, ConfigFileKind.General, ConfigFiles.GeneralFileName, "outputTo", null, null,
                string.Join(" ", ConfigFiles.TakenNames(ConfigPath).Prepend(NoProviderFix).Prepend(NoProviderMessage)));

        // D73: what the unattended monitoring's start would refuse in the settings folder's search files, for this outputTo
        // (nothing for another one), by the start's own check: the search files read as it reads them and D64's rule
        // (Load.LoadMonitoringSearches; no warning is written and nothing is created). Either no search to check
        // (MonitoringNoSearch: no search file, none Enabled (autoRun), or none of the enabled ones with a campgroundID) or a
        // search file the start stops on (MonitoringSearchRefused: it can't be read or loaded, or an enabled search has a
        // value the start refuses), named by its file name only. EditedText gives a search file's unsaved text (the GUI's
        // Searches tab asks what a save would leave). The messages are fixed text: never a value, a path or an exception's
        // message
        // Place names where the host's user creates and edits the search files (SearchPlace: the desktop GUI's and the web UI's
        // Searches tab by default, the interactive console's Searches menu, PT1): only these words differ, never the check.
        // Since D134 a Candidate gives the search files a start would read and their texts (the settings transfer's candidate,
        // search files that do not exist yet included), judged by the same start's reading and rule
        internal static List<ConfigDiagnostic> MonitoringSearchErrors(string ConfigPath, OutputType? Output, Func<string, string?>? EditedText = null, SearchPlace? Place = null,
            ConfigCandidate? Candidate = null)
        {
            SearchPlace Where = Place ?? SearchPlace.Tab;
            var Out = new List<ConfigDiagnostic>();
            if (!OutputTypes.IsMonitoring(Output))
            {
                return Out;
            }
            CampertronLibrary.function.RecDotOrg.data.Load.EmailStartProblem? Problem;
            try
            {
                CampertronLibrary.function.RecDotOrg.data.Load.LoadMonitoringSearches(ConfigPath, null, EditedText, out _, out Problem, Candidate);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                string? File = ex.Data.Contains(ConsoleUi.FileKey) ? ex.Data[ConsoleUi.FileKey] as string : null;
                string Name = string.IsNullOrEmpty(File) ? ConfigFiles.SearchPattern : Path.GetFileName(File);
                Out.Add(Make(ConfigCode.MonitoringSearchRefused, ConfigSeverity.Error, ConfigFileKind.Search, Name, null, null, null,
                    string.IsNullOrEmpty(File)
                        ? "A search file can't be used, and the monitoring stops at its start with that file's error. Fix it in " + Where.Searches + " and save it first."
                        : "The search file " + Name + " can't be used, and the monitoring stops at its start with that file's error. Open it in " + Where.Searches + ", fix it and save it first."));
                return Out;
            }
            if (Problem != null)
            {
                Out.Add(Make(ConfigCode.MonitoringNoSearch, ConfigSeverity.Error, ConfigFileKind.Search, ConfigFiles.SearchPattern, null, null, null, NoSearchMessage(Problem.Value, Where)));
            }
            return Out;
        }

        // a secret file the unattended monitoring's start would read: the settings file that names it, its setting, its path
        // and what it holds ("password", "token", or for Pushover "application token" or "user key",
        // for OpenClaw "hook token", for the webhook "webhook token")
        internal readonly record struct MonitoringSecretFile(string SettingsFile, string Key, string FilePath, string Kind);

        // The secret files the unattended monitoring's start would read for this outputTo (nothing for another one), as the
        // settings folder's Email.yaml and Ntfy.yaml are saved, by the start's own rules: for outputTo: Email, Email.yaml's
        // smtpPasswordFile (the password's first source, D66, never a fallback); for outputTo: Email or Ntfy, Ntfy.yaml's
        // tokenFile while ntfy is enabled (D67); since v0.7.1's PR 3, for outputTo: Notifications, those of each provider that
        // is on, Pushover's two too. Nothing for a file that is missing or can't be loaded, a key not written or
        // empty, or a path that is not fully qualified (MonitoringStartErrors has those). Only the settings files are read
        // here, as the loader reads them: never a secret file or an environment variable. The GUI judges each file's
        // metadata at General.yaml's outputTo (SecretFileCheck, D75; the fix after v0.2.0 step 3's local test, §BU)
        internal static List<MonitoringSecretFile> MonitoringSecretFiles(string ConfigPath, OutputType? Output, DateTime Now)
        {
            var Out = new List<MonitoringSecretFile>();
            if (!OutputTypes.IsMonitoring(Output))
            {
                return Out;
            }
            static bool Named(string? FilePath) => !string.IsNullOrWhiteSpace(FilePath) && Path.IsPathFullyQualified(FilePath);
            string EmailPath = Path.Join(ConfigPath, ConfigFiles.EmailFileName);
            if (Output != OutputType.Ntfy && File.Exists(EmailPath))
            {
                ValidateFile(EmailPath, Now, Output, out object? Settings);
                if (Settings is EmailConfig E && (Output == OutputType.Email || E.Enabled) && Named(E.SmtpPasswordFile))
                {
                    Out.Add(new MonitoringSecretFile(ConfigFiles.EmailFileName, "smtpPasswordFile", E.SmtpPasswordFile!, "password"));
                }
            }
            string NtfyPath = Path.Join(ConfigPath, ConfigFiles.NtfyFileName);
            if (File.Exists(NtfyPath))
            {
                ValidateFile(NtfyPath, Now, Output, out object? Settings);
                if (Settings is NtfyConfig N && N.Enabled && Named(N.TokenFile))
                {
                    Out.Add(new MonitoringSecretFile(ConfigFiles.NtfyFileName, "tokenFile", N.TokenFile!, "token"));
                }
            }
            string PushoverPath = Path.Join(ConfigPath, ConfigFiles.PushoverFileName);
            if (Output == OutputType.Notifications && File.Exists(PushoverPath))
            {
                ValidateFile(PushoverPath, Now, Output, out object? Settings);
                if (Settings is PushoverConfig P && P.Enabled)
                {
                    Out.AddRange(PushoverCredentials.All.Where(C => Named(PushoverCredentials.FilePath(P, C)))
                        .Select(C => new MonitoringSecretFile(ConfigFiles.PushoverFileName, PushoverCredentials.FileKey(C), PushoverCredentials.FilePath(P, C)!, PushoverCredentials.Noun(C))));
                }
            }
            string OpenClawPath = Path.Join(ConfigPath, ConfigFiles.OpenClawFileName);
            if (Output == OutputType.Notifications && File.Exists(OpenClawPath))
            {
                ValidateFile(OpenClawPath, Now, Output, out object? Settings);
                if (Settings is OpenClawConfig O && O.Enabled && Named(O.TokenFile))
                {
                    Out.Add(new MonitoringSecretFile(ConfigFiles.OpenClawFileName, BearerTokens.FileKey, O.TokenFile!, O.TokenNames.Noun));
                }
            }
            string WebhookPath = Path.Join(ConfigPath, ConfigFiles.WebhookFileName);
            if (Output == OutputType.Notifications && File.Exists(WebhookPath))
            {
                ValidateFile(WebhookPath, Now, Output, out object? Settings);
                if (Settings is WebhookConfig W && W.Enabled && Named(W.TokenFile))
                {
                    Out.Add(new MonitoringSecretFile(ConfigFiles.WebhookFileName, BearerTokens.FileKey, W.TokenFile!, W.TokenNames.Noun));
                }
            }
            return Out;
        }

        // the words of MonitoringNoSearch: the maintainer's sentence first, then why and what to do where the host's user edits
        // the search files (the Searches tab by default; the interactive console's Searches menu and New search file, PT1)
        internal const string NeedsEnabledSearch = "Campertron needs at least one enabled search before it can monitor. Enable or create a search first.";
        internal static string NoSearchMessage(CampertronLibrary.function.RecDotOrg.data.Load.EmailStartProblem Problem, SearchPlace? Place = null)
        {
            SearchPlace Where = Place ?? SearchPlace.Tab;
            return NeedsEnabledSearch + " " + Problem switch
            {
                CampertronLibrary.function.RecDotOrg.data.Load.EmailStartProblem.NoneEnabled =>
                    "No search is Enabled (autoRun): in " + Where.Searches + ", check Enabled (autoRun) for a search with a campground and save it.",
                CampertronLibrary.function.RecDotOrg.data.Load.EmailStartProblem.NoCampground =>
                    "No Enabled (autoRun) search has a campground, so none would be checked: in " + Where.Searches + ", choose a campground for an enabled search and save it.",
                _ => "There is no search file: in " + Where.Searches + ", create one with " + Where.NewSearch + ", choose its campground, check Enabled (autoRun) and save it.",
            };
        }

        // ---- a text ----

        internal static List<ConfigDiagnostic> ValidateGeneral(string Text, DateTime Now, string FileName = ConfigFiles.GeneralFileName) =>
            ValidateText(Text, ConfigFileKind.General, FileName, Now, null, out _);

        internal static List<ConfigDiagnostic> ValidateEmail(string Text, bool EmailOutput, string FileName = ConfigFiles.EmailFileName) =>
            ValidateText(Text, ConfigFileKind.Email, FileName, DateTime.Now, EmailOutput ? OutputType.Email : null, out _);

        // Ntfy.yaml (D67): Required when outputTo: Ntfy, so ntfy must be enabled and usable
        internal static List<ConfigDiagnostic> ValidateNtfy(string Text, bool Required, string FileName = ConfigFiles.NtfyFileName) =>
            ValidateText(Text, ConfigFileKind.Ntfy, FileName, DateTime.Now, Required ? OutputType.Ntfy : null, out _);

        // Pushover.yaml (v0.7.1's PR 3): its settings, whatever else the text may be (ConfigFiles.KindOf decides that)
        internal static List<ConfigDiagnostic> ValidatePushover(string Text, string FileName = ConfigFiles.PushoverFileName) =>
            ValidateText(Text, ConfigFileKind.Pushover, FileName, DateTime.Now, null, out _);

        // OpenClaw.yaml (v0.7.2's PR 3): likewise
        internal static List<ConfigDiagnostic> ValidateOpenClaw(string Text, string FileName = ConfigFiles.OpenClawFileName) =>
            ValidateText(Text, ConfigFileKind.OpenClaw, FileName, DateTime.Now, null, out _);

        // Webhook.yaml (v0.7.2's PR 5): likewise
        internal static List<ConfigDiagnostic> ValidateWebhook(string Text, string FileName = ConfigFiles.WebhookFileName) =>
            ValidateText(Text, ConfigFileKind.Webhook, FileName, DateTime.Now, null, out _);

        // Web.yaml (D92): the web UI's own settings
        internal static List<ConfigDiagnostic> ValidateWeb(string Text, string FileName = ConfigFiles.WebFileName) =>
            ValidateText(Text, ConfigFileKind.Web, FileName, DateTime.Now, null, out _);

        // Place names where the host's user runs saved searches on request, in SearchDisabled's words (D137): the desktop GUI's
        // and the web UI's Results tab by default, the interactive console's Results menu; only the words differ
        internal static List<ConfigDiagnostic> ValidateSearch(string Text, string FileName, DateTime Now, OutputType? Output = null, SearchPlace? Place = null) =>
            ValidateText(Text, ConfigFileKind.Search, FileName, Now, Output, out _, Place);

        private static List<ConfigDiagnostic> ValidateText(string Text, ConfigFileKind Kind, string FileName, DateTime Now, OutputType? Output, out object? Settings,
            SearchPlace? Place = null)
        {
            var Out = new List<ConfigDiagnostic>();
            Settings = null;
            switch (Kind)
            {
                case ConfigFileKind.General:
                    {
                        GeneralConfig? G = Analyze<GeneralConfig>(Text, Kind, FileName, Out, out Layout Where, out bool Empty);
                        if (Empty)
                        {
                            Out.Add(Make(ConfigCode.Empty, ConfigSeverity.Error, Kind, FileName, null, null, null, "The file has no settings: it is empty or contains only comments."));
                        }
                        if (G != null)
                        {
                            Out.AddRange(CheckGeneral(G, FileName, Now, Where));
                            Settings = G;
                        }
                        break;
                    }
                case ConfigFileKind.Ntfy:
                    {
                        NtfyConfig? N = Analyze<NtfyConfig>(Text, Kind, FileName, Out, out Layout Where, out bool Empty);
                        if (N != null || Empty)
                        {
                            Out.AddRange(CheckNtfy(N, Output == OutputType.Ntfy, FileName, Where));
                            Settings = N;
                        }
                        break;
                    }
                case ConfigFileKind.Pushover:
                    {
                        PushoverConfig? P = Analyze<PushoverConfig>(Text, Kind, FileName, Out, out Layout Where, out bool Empty);
                        if (P != null || Empty)
                        {
                            Out.AddRange(CheckPushover(P, FileName, Where));
                            Settings = P;
                        }
                        break;
                    }
                case ConfigFileKind.OpenClaw:
                    {
                        OpenClawConfig? O = Analyze<OpenClawConfig>(Text, Kind, FileName, Out, out Layout Where, out bool Empty);
                        if (O != null || Empty)
                        {
                            Out.AddRange(CheckOpenClaw(O, FileName, Where, O?.Enabled == true));
                            Settings = O;
                        }
                        break;
                    }
                case ConfigFileKind.Webhook:
                    {
                        WebhookConfig? H = Analyze<WebhookConfig>(Text, Kind, FileName, Out, out Layout Where, out bool Empty);
                        if (H != null || Empty)
                        {
                            Out.AddRange(CheckWebhook(H, FileName, Where, H?.Enabled == true));
                            Settings = H;
                        }
                        break;
                    }
                case ConfigFileKind.Web:
                    {
                        //an empty Web.yaml is the defaults (D81): nothing in it is required
                        WebConfig? W = Analyze<WebConfig>(Text, Kind, FileName, Out, out Layout Where, out bool Empty);
                        if (W != null || Empty)
                        {
                            Out.AddRange(CheckWeb(W, FileName, Where));
                            Settings = W ?? new WebConfig();
                        }
                        break;
                    }
                case ConfigFileKind.Email:
                    {
                        bool EmailOutput = Output == OutputType.Email;
                        EmailConfig? E = Analyze<EmailConfig>(Text, Kind, FileName, Out, out Layout Where, out bool Empty);
                        if (E != null || Empty)
                        {
                            Out.AddRange(CheckEmail(E, EmailOutput, FileName, Where));
                            Settings = E;
                        }
                        break;
                    }
                default:
                    {
                        CampertronConfig? C = Analyze<CampertronConfig>(Text, Kind, FileName, Out, out Layout Where, out bool Empty);
                        if (Empty)
                        {
                            Out.Add(Make(ConfigCode.Empty, ConfigSeverity.Error, Kind, FileName, null, null, null, "The file has no settings: it is empty or contains only comments."));
                        }
                        if (C != null)
                        {
                            Out.AddRange(CheckSearch(C, FileName, Now, Output, Where, Place));
                            Settings = C;
                        }
                        //filterMatching as written (D51), unless the loader already refused it
                        if (!Out.Any(D => D.Key == FilterMatchingKey && D.Severity == ConfigSeverity.Error))
                        {
                            Out.AddRange(FilterMatchingProblems(Where, FileName));
                        }
                        break;
                    }
            }
            return Out;
        }

        // ---- files and the settings folder ----

        // a settings file, read as the loaders read it; its kind comes from its name and, for Pushover.yaml, OpenClaw.yaml and Webhook.yaml, its content
        // (ConfigFiles.KindOf)
        internal static List<ConfigDiagnostic> ValidateFile(string FilePath, DateTime Now, OutputType? Output = null) =>
            ValidateFile(FilePath, Now, Output, out _);

        // the same, with the settings as the loader read them (null when they could not be loaded); internal since v0.3.0's PR 10
        // (D100): the guided setup's status reads General.yaml's outputTo through it, never creating a file
        internal static List<ConfigDiagnostic> ValidateFile(string FilePath, DateTime Now, OutputType? Output, out object? Settings)
        {
            Settings = null;
            string Name = Path.GetFileName(FilePath);
            ConfigFileKind Kind = ConfigFiles.KindOf(FilePath);
            Yaml.SettingsText Read;
            try
            {
                Read = Yaml.ReadSettingsText(FilePath);
            }
            catch (Yaml.SettingsLimitException Limit)
            {
                return new List<ConfigDiagnostic> { Make(Limit.Code, ConfigSeverity.Error, Kind, Name, null, null, null, Limit.Message) };
            }
            catch (Exception ex) when (ex is FileNotFoundException || ex is DirectoryNotFoundException)
            {
                return new List<ConfigDiagnostic> { Make(ConfigCode.FileMissing, ConfigSeverity.Error, Kind, Name, null, null, null, "The file does not exist.") };
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                //the exception's message is left out: it names nothing a user can act on beyond this
                return new List<ConfigDiagnostic> { Make(ConfigCode.NotLoadable, ConfigSeverity.Error, Kind, Name, null, null, null, "The file can't be read (it may be open in another program or not readable).") };
            }
            var Out = new List<ConfigDiagnostic>();
            string Consequence = Kind == ConfigFileKind.General
                ? "Campertron reads it, but can't update its refresh timestamp or edit it, which needs UTF-8."
                : "Campertron reads it, but can't edit it, which needs UTF-8.";
            if (!Read.Utf8)
            {
                Out.Add(Make(ConfigCode.NotUtf8, ConfigSeverity.Warning, Kind, Name, null, null, null, "The file is UTF-16 or UTF-32 text. " + Consequence));
            }
            else if (!Read.ValidUtf8)
            {
                Out.Add(Make(ConfigCode.InvalidUtf8, ConfigSeverity.Warning, Kind, Name, null, null, null, "The file has bytes that are not valid UTF-8, which are read as the replacement character. " + Consequence));
            }
            Out.AddRange(ValidateText(Read.Text, Kind, Name, Now, Output, out Settings));
            return Out;
        }

        // D134: a settings file of a folder as a Candidate holds it (its text through the same text validation, or the
        // folder's "does not exist" when the candidate holds it as absent), else the folder's file (ValidateFile)
        private static List<ConfigDiagnostic> ValidateFile(string ConfigPath, string FileName, ConfigCandidate? Candidate, DateTime Now, OutputType? Output, out object? Settings)
        {
            if (Candidate == null || !Candidate.Holds(FileName))
            {
                return ValidateFile(Path.Join(ConfigPath, FileName), Now, Output, out Settings);
            }
            Settings = null;
            string? Text = Candidate.Text(FileName);
            if (Text == null)
            {
                return new List<ConfigDiagnostic> { Make(ConfigCode.FileMissing, ConfigSeverity.Error, ConfigFiles.Classify(FileName), FileName, null, null, null, "The file does not exist.") };
            }
            return ValidateText(Text, ConfigFiles.Classify(FileName), FileName, Now, Output, out Settings);
        }

        // Ntfy.yaml of a settings folder (D67): null when the file does not exist (ntfy is off), else its diagnostics for the
        // given outputTo (outputTo: Ntfy requires ntfy). Read as the loader reads it; never the token file, never a value
        internal static List<ConfigDiagnostic>? ValidateNtfyFile(string ConfigPath, DateTime Now, OutputType? Output)
        {
            string NtfyPath = Path.Join(ConfigPath, ConfigFiles.NtfyFileName);
            return File.Exists(NtfyPath) ? ValidateFile(NtfyPath, Now, Output) : null;
        }

        // every settings file of a settings folder, as the console would use them: General.yaml (its outputTo decides how
        // Email.yaml is judged), Email.yaml and each search file, and whether any search file is enabled and usable (with
        // none, email mode stops at its start with an error since D64, open question #40)
        internal static List<ConfigDiagnostic> ValidateFolder(string ConfigPath, DateTime Now)
        {
            var Out = new List<ConfigDiagnostic>();
            string GeneralPath = Path.Join(ConfigPath, ConfigFiles.GeneralFileName);
            OutputType? Output = null;
            if (File.Exists(GeneralPath))
            {
                Out.AddRange(ValidateFile(GeneralPath, Now, null, out object? General));
                Output = (General as GeneralConfig)?.OutputTo;
            }
            else
            {
                Out.Add(Make(ConfigCode.FileMissing, ConfigSeverity.Info, ConfigFileKind.General, ConfigFiles.GeneralFileName, null, null, null,
                    "The file does not exist; Campertron creates it with its default settings at its next start."));
            }
            string EmailPath = Path.Join(ConfigPath, ConfigFiles.EmailFileName);
            if (File.Exists(EmailPath))
            {
                Out.AddRange(ValidateFile(EmailPath, Now, Output));
            }
            else
            {
                Out.Add(Output == OutputType.Email
                    ? Make(ConfigCode.FileMissing, ConfigSeverity.Error, ConfigFileKind.Email, ConfigFiles.EmailFileName, null, null, null,
                        "The file does not exist; Campertron creates an empty one at its next start, and the Email output needs it filled in.")
                    : Make(ConfigCode.FileMissing, ConfigSeverity.Info, ConfigFileKind.Email, ConfigFiles.EmailFileName, null, null, null,
                        "The file does not exist; Campertron creates an empty one at its next start."));
            }
            //Ntfy.yaml is optional: without it ntfy is off, which only outputTo: Ntfy can't do without (D67)
            string NtfyPath = Path.Join(ConfigPath, ConfigFiles.NtfyFileName);
            if (File.Exists(NtfyPath))
            {
                Out.AddRange(ValidateFile(NtfyPath, Now, Output));
            }
            else if (Output == OutputType.Ntfy)
            {
                Out.Add(Make(ConfigCode.FileMissing, ConfigSeverity.Error, ConfigFileKind.Ntfy, ConfigFiles.NtfyFileName, null, null, null,
                    NtfyMissingMessage));
            }
            //Pushover.yaml, OpenClaw.yaml and Webhook.yaml likewise: without its file a provider is off; a search under that name is judged as
            //one below
            foreach (string Name in new[] { ConfigFiles.PushoverFileName, ConfigFiles.OpenClawFileName, ConfigFiles.WebhookFileName })
            {
                string ProviderPath = Path.Join(ConfigPath, Name);
                if (File.Exists(ProviderPath) && !ConfigFiles.NameIsTaken(ConfigPath, Name))
                {
                    Out.AddRange(ValidateFile(ProviderPath, Now, Output));
                }
            }
            if (Output == OutputType.Notifications && MonitoringStartErrors(ConfigPath, Output, Now).FirstOrDefault(D => D.Code == ConfigCode.NoProviderEnabled) is ConfigDiagnostic Nobody)
            {
                Out.Add(Nobody);
            }
            List<string> Searches = ConfigFiles.SearchFiles(ConfigPath);
            bool AnyEnabled = false;
            foreach (string SearchPath in Searches)
            {
                List<ConfigDiagnostic> Found = ValidateFile(SearchPath, Now, Output, out object? Search);
                Out.AddRange(Found);
                AnyEnabled |= EnabledAndUsable(Search, Found);
            }
            ConfigDiagnostic? Folder = SearchFolderDiagnostic(Searches.Count, AnyEnabled, Output);
            if (Folder != null)
            {
                Out.Add(Folder);
            }
            return Out;
        }

        // whether a search file is enabled and usable, as ValidateFolder counts it: autoRun: true and no error, so the
        // console's Search and email mode run it (CM6: the GUI's Searches tab counts the files on disk the same way). The
        // setting alone is autoRun; this is the setting and the validation together (V011-3 renamed it from RunsAtStart:
        // nothing runs a search because Campertron starts)
        internal static bool IsEnabledAndUsable(string FilePath, DateTime Now, OutputType? Output)
        {
            List<ConfigDiagnostic> Found = ValidateFile(FilePath, Now, Output, out object? Search);
            return EnabledAndUsable(Search, Found);
        }

        private static bool EnabledAndUsable(object? Search, List<ConfigDiagnostic> Found) =>
            Search is CampertronConfig C && C.AutoRun && Found.All(D => D.Severity != ConfigSeverity.Error);

        // What the settings folder's search files mean for the console's Search and email mode (ValidateFolder; the GUI's
        // Searches tab shows the same, CM6): no search file (the console's Search creates and runs its example the next
        // time it is chosen; email mode stops at its start with an error since D65) or no usable enabled one (the console searches nothing; email mode stops at its start with an error
        // since D64, open question #40), else null. AnyEnabled: a search file with autoRun: true whose validation found no
        // error. The words follow V011-3 (D63): a search that is not enabled still runs when it is chosen in the GUI's
        // Results tab. Place names where (D137): the desktop GUI's and the web UI's Results tab by default, the interactive
        // console's Results menu; only the words differ, never the decision
        internal static ConfigDiagnostic? SearchFolderDiagnostic(int SearchFiles, bool AnyEnabled, OutputType? Output, SearchPlace? Place = null)
        {
            SearchPlace Where = Place ?? SearchPlace.Tab;
            if (SearchFiles == 0)
            {
                return Make(ConfigCode.NoSearchFiles, ConfigSeverity.Info, ConfigFileKind.Search, ConfigFiles.SearchPattern, null, null, null,
                    "There is no search file; the classic console's Search creates and runs its example search the next time it is chosen, and the monitoring stops with an error until there is an enabled search.");
            }
            if (!AnyEnabled)
            {
                return Make(ConfigCode.NoEnabledSearch, ConfigSeverity.Warning, ConfigFileKind.Search, ConfigFiles.SearchPattern, null, null, null,
                    (OutputTypes.IsMonitoring(Output)
                        ? "No usable search file is Enabled (autoRun), so the monitoring stops with an error instead of checking, until a search is enabled and the monitoring is started again."
                        : "No usable search file is Enabled (autoRun), so the classic console's Search runs nothing.")
                    + " The " + Where.Results + " still runs a search that is not enabled when you select it.");
            }
            return null;
        }

        // ---- the YAML: the loader's verdict, with positions ----

        // where the top-level keys and the items of their lists are, for the diagnostics' positions, and the value of every
        // occurrence of a key (a duplicate key has several)
        private sealed class Layout
        {
            internal readonly Dictionary<string, (int Line, int Column)> Keys = new(StringComparer.Ordinal);
            internal readonly Dictionary<(string Key, int Index), (int Line, int Column)> Items = new();
            internal readonly Dictionary<string, List<ParsingEvent>> Values = new(StringComparer.Ordinal);
        }

        private sealed class Property
        {
            internal string? Key;
            internal int KeyAt;
            internal int ValueAt;
            internal int End;
        }

        // the settings of a text as the loader reads them (null if it can't, or if the text has none: Empty), with a
        // diagnostic for each limit, YAML or key the loader refuses, and duplicate keys (which the loader accepts: the
        // last wins)
        private static T? Analyze<T>(string Text, ConfigFileKind Kind, string FileName, List<ConfigDiagnostic> Out, out Layout Where, out bool Empty) where T : class
        {
            Where = new Layout();
            Empty = false;
            List<ParsingEvent> Events;
            try
            {
                Events = Yaml.ScanSettings(Text);
            }
            catch (Yaml.SettingsLimitException Limit)
            {
                Out.Add(Make(Limit.Code, ConfigSeverity.Error, Kind, FileName, null, null, null, Limit.Message, Limit.Line, Limit.Column));
                return null;
            }
            catch (YamlException Ex)
            {
                //the parser's message can quote the file: only the position is kept
                Out.Add(Make(ConfigCode.Malformed, ConfigSeverity.Error, Kind, FileName, null, null, null, "The file is not valid YAML.", (int)Ex.Start.Line, (int)Ex.Start.Column));
                return null;
            }
            List<int> Documents = Events.Select((E, I) => (E, I)).Where(P => P.E is DocumentStart).Select(P => P.I).ToList();
            if (Documents.Count > 1)
            {
                ParsingEvent Second = Events[Documents[1]];
                Out.Add(Make(ConfigCode.MultipleDocuments, ConfigSeverity.Error, Kind, FileName, null, null, null,
                    "The file holds more than one YAML document; Campertron reads exactly one.", (int)Second.Start.Line, (int)Second.Start.Column));
                return null;
            }
            ParsingEvent? Root = Documents.Count == 1 ? Events[Documents[0] + 1] : null;
            if (Root == null || Root is Scalar Null && IsNull(Null))
            {
                Empty = true;
                return null;
            }
            if (Root is not MappingStart)
            {
                Out.Add(Make(ConfigCode.NotAMapping, ConfigSeverity.Error, Kind, FileName, null, null, null,
                    "The file does not hold settings as key: value lines.", (int)Root.Start.Line, (int)Root.Start.Column));
                return null;
            }
            int RootAt = Documents[0] + 1;
            List<Property> Properties = ReadProperties(Events, RootAt, Where, Kind, FileName, Out);
            try
            {
                //the loader's own verdict: its deserializer on the same events
                T? Loaded = Yaml.SettingsDeserializer().Deserialize<T>(new YamlDocument.EventList(Events));
                AliasesToCollections(Events, Properties, Kind, FileName, Out);
                return Loaded;
            }
            catch (YamlException Whole)
            {
                IReadOnlyDictionary<string, PropertyInfo> Known = YamlDocument.ModelKeys(typeof(T));
                int Found = 0;
                //each property alone, to report every one the loader refuses; an alias may refer to another property, so a
                //document with aliases gets only the loader's first error
                if (!Events.Any(E => E is AnchorAlias))
                {
                    foreach (Property P in Properties)
                    {
                        var Alone = new List<ParsingEvent>();
                        Alone.AddRange(Events.Take(RootAt + 1));
                        Alone.AddRange(Events.Skip(P.KeyAt).Take(P.End - P.KeyAt));
                        int RootEnd = SkipNode(Events, RootAt);
                        Alone.AddRange(Events.Skip(RootEnd - 1));
                        try
                        {
                            Yaml.SettingsDeserializer().Deserialize<T>(new YamlDocument.EventList(Alone));
                        }
                        catch (YamlException One)
                        {
                            Out.Add(KeyProblem(P, Events, Known, One, Kind, FileName, Where));
                            Found++;
                        }
                    }
                }
                if (Found == 0)
                {
                    Out.Add(Make(ConfigCode.NotLoadable, ConfigSeverity.Error, Kind, FileName, null, null, null,
                        "Campertron's settings loader can't read the file.", (int)Whole.Start.Line, (int)Whole.Start.Column));
                }
                return null;
            }
        }

        // YamlDotNet reads an alias to a list or mapping, used where a text is expected (a setting's value or a list item),
        // as the text "(Collection)" without an error: the alias limit bounds it, nothing is expanded, but the setting
        // does not hold what the file seems to say
        private static void AliasesToCollections(List<ParsingEvent> Events, List<Property> Properties, ConfigFileKind Kind, string FileName, List<ConfigDiagnostic> Out)
        {
            var Collections = new HashSet<string>(StringComparer.Ordinal);
            foreach (ParsingEvent Event in Events)
            {
                if (Event is NodeEvent Node && !Node.Anchor.IsEmpty && Event is MappingStart or SequenceStart)
                {
                    Collections.Add(Node.Anchor.Value);
                }
            }
            if (Collections.Count == 0)
            {
                return;
            }
            bool ToCollection(ParsingEvent E) => E is AnchorAlias A && Collections.Contains(A.Value.Value);
            foreach (Property P in Properties.Where(P => P.Key != null))
            {
                bool Unnamed = Kind is ConfigFileKind.Email or ConfigFileKind.Pushover or ConfigFileKind.OpenClaw or ConfigFileKind.Webhook;
                string Key = Unnamed ? "a setting" : P.Key!;
                if (ToCollection(Events[P.ValueAt]))
                {
                    Out.Add(Make(ConfigCode.NotAScalar, ConfigSeverity.Warning, Kind, FileName, Unnamed ? null : P.Key, null, null,
                        Key + " refers to a list or mapping, which Campertron reads as the text (Collection).", (int)Events[P.ValueAt].Start.Line, (int)Events[P.ValueAt].Start.Column));
                }
                else if (Events[P.ValueAt] is SequenceStart)
                {
                    int Item = P.ValueAt + 1;
                    for (int Index = 0; Events[Item] is not SequenceEnd; Index++)
                    {
                        if (ToCollection(Events[Item]))
                        {
                            Out.Add(Make(ConfigCode.NotAScalar, ConfigSeverity.Warning, Kind, FileName, Unnamed ? null : P.Key, Index, null,
                                $"{Key} item {Index + 1} refers to a list or mapping, which Campertron reads as the text (Collection).", (int)Events[Item].Start.Line, (int)Events[Item].Start.Column));
                        }
                        Item = SkipNode(Events, Item);
                    }
                }
            }
        }

        private static bool IsNull(Scalar S) =>
            S.Style == ScalarStyle.Plain && (S.Value.Length == 0 || S.Value is "~" or "null" or "Null" or "NULL");

        // the top-level properties of the root mapping at RootAt, their positions, and duplicate keys
        private static List<Property> ReadProperties(List<ParsingEvent> Events, int RootAt, Layout Where, ConfigFileKind Kind, string FileName, List<ConfigDiagnostic> Out)
        {
            var Properties = new List<Property>();
            var Seen = new HashSet<string>(StringComparer.Ordinal);
            int At = RootAt + 1;
            while (Events[At] is not MappingEnd)
            {
                ParsingEvent KeyEvent = Events[At];
                int ValueAt = SkipNode(Events, At);
                int End = SkipNode(Events, ValueAt);
                string? Key = KeyEvent is Scalar K ? K.Value : null;
                Properties.Add(new Property { Key = Key, KeyAt = At, ValueAt = ValueAt, End = End });
                if (Key != null)
                {
                    if (!Seen.Add(Key))
                    {
                        bool Unnamed = Kind is ConfigFileKind.Email or ConfigFileKind.Pushover or ConfigFileKind.OpenClaw or ConfigFileKind.Webhook;
                        Out.Add(Make(ConfigCode.DuplicateKey, ConfigSeverity.Warning, Kind, FileName, Unnamed ? null : Key, null, null,
                            (Unnamed ? "A key" : Key) + " appears more than once; Campertron uses the last one, and its editor refuses to change the file.",
                            (int)KeyEvent.Start.Line, (int)KeyEvent.Start.Column));
                    }
                    Where.Keys[Key] = ((int)KeyEvent.Start.Line, (int)KeyEvent.Start.Column);
                    if (!Where.Values.TryGetValue(Key, out List<ParsingEvent>? Occurrences))
                    {
                        Where.Values[Key] = Occurrences = new List<ParsingEvent>();
                    }
                    Occurrences.Add(Events[ValueAt]);
                    if (Events[ValueAt] is SequenceStart)
                    {
                        int Item = ValueAt + 1;
                        int Index = 0;
                        while (Events[Item] is not SequenceEnd)
                        {
                            Where.Items[(Key, Index++)] = ((int)Events[Item].Start.Line, (int)Events[Item].Start.Column);
                            Item = SkipNode(Events, Item);
                        }
                    }
                }
                At = End;
            }
            return Properties;
        }

        // the index after the node that starts at At
        private static int SkipNode(List<ParsingEvent> Events, int At)
        {
            if (Events[At] is not (MappingStart or SequenceStart))
            {
                return At + 1;
            }
            int Depth = 0;
            do
            {
                if (Events[At] is MappingStart or SequenceStart)
                {
                    Depth++;
                }
                else if (Events[At] is MappingEnd or SequenceEnd)
                {
                    Depth--;
                }
                At++;
            }
            while (Depth > 0);
            return At;
        }

        // what the loader refuses in one property, from its setting's type and the shape of its value; never the value or
        // the exception's message
        private static ConfigDiagnostic KeyProblem(Property P, List<ParsingEvent> Events, IReadOnlyDictionary<string, PropertyInfo> Known, YamlException One,
            ConfigFileKind Kind, string FileName, Layout Where)
        {
            int Line = (int)One.Start.Line;
            int Column = (int)One.Start.Column;
            if (P.Key == null)
            {
                return Make(ConfigCode.NotLoadable, ConfigSeverity.Error, Kind, FileName, null, null, null, "A key is not a plain name.", Line, Column);
            }
            if (!Known.TryGetValue(P.Key, out PropertyInfo? Setting))
            {
                //an unknown key of Email.yaml, Ntfy.yaml, Pushover.yaml, OpenClaw.yaml or Webhook.yaml is not named: it could be a mistyped
                //value (a password, a topic, a token, an address)
                return Kind is ConfigFileKind.Email or ConfigFileKind.Ntfy or ConfigFileKind.Pushover or ConfigFileKind.OpenClaw or ConfigFileKind.Webhook
                    ? Make(ConfigCode.UnknownKey, ConfigSeverity.Error, Kind, FileName, null, null, null,
                        "The file has a key Campertron does not know; Campertron can't use the file until the key is removed or corrected.", Where.Keys.GetValueOrDefault(P.Key).Line, Where.Keys.GetValueOrDefault(P.Key).Column)
                    : Make(ConfigCode.UnknownKey, ConfigSeverity.Error, Kind, FileName, P.Key, null, null,
                        P.Key + " is not a setting Campertron knows; Campertron can't use the file until the key is removed or corrected.", Where.Keys.GetValueOrDefault(P.Key).Line, Where.Keys.GetValueOrDefault(P.Key).Column);
            }
            Type Type = Nullable.GetUnderlyingType(Setting.PropertyType) ?? Setting.PropertyType;
            ParsingEvent Value = Events[P.ValueAt];
            bool Collection = Value is MappingStart or SequenceStart;
            if (Type == typeof(List<string>))
            {
                if (Value is not SequenceStart)
                {
                    return Make(ConfigCode.NotAList, ConfigSeverity.Error, Kind, FileName, P.Key, null, null, P.Key + " must be a list.", Line, Column);
                }
                int? Index = Where.Items.Where(I => I.Key.Key == P.Key && (I.Value.Line < Line || I.Value.Line == Line && I.Value.Column <= Column))
                    .Select(I => (int?)I.Key.Index).DefaultIfEmpty(null).Max();
                return Make(ConfigCode.NotAScalar, ConfigSeverity.Error, Kind, FileName, P.Key, Index, null, "An item of " + P.Key + " is not a single value.", Line, Column);
            }
            if (Collection)
            {
                return Make(ConfigCode.NotAScalar, ConfigSeverity.Error, Kind, FileName, P.Key, null, null, P.Key + " must be a single value, not a list or a mapping.", Line, Column);
            }
            if (Type.IsEnum)
            {
                return Make(ConfigCode.InvalidChoice, ConfigSeverity.Error, Kind, FileName, P.Key, null, null, P.Key + " must be one of " + Choices(Type) + ".", Line, Column);
            }
            if (Type == typeof(bool))
            {
                return Make(ConfigCode.InvalidBoolean, ConfigSeverity.Error, Kind, FileName, P.Key, null, null, P.Key + " must be true or false.", Line, Column);
            }
            if (Type == typeof(int))
            {
                return Make(ConfigCode.InvalidNumber, ConfigSeverity.Error, Kind, FileName, P.Key, null, null, P.Key + $" must be a whole number from {int.MinValue} to {int.MaxValue}.", Line, Column);
            }
            if (Type == typeof(double))
            {
                return Make(ConfigCode.InvalidNumber, ConfigSeverity.Error, Kind, FileName, P.Key, null, null, P.Key + " must be a number.", Line, Column);
            }
            if (Type == typeof(DateTime))
            {
                return Make(ConfigCode.InvalidDate, ConfigSeverity.Error, Kind, FileName, P.Key, null, null, P.Key + " must be a date and time, such as 2026-01-31T00:00:00Z.", Line, Column);
            }
            return Make(ConfigCode.NotLoadable, ConfigSeverity.Error, Kind, FileName, P.Key, null, null, "Campertron's settings loader can't read " + P.Key + ".", Line, Column);
        }

        // the names a user writes (UnitTest is for Campertron's tests)
        private static string Choices(Type Enum_)
        {
            List<string> Names = Enum.GetNames(Enum_).Where(N => N != nameof(OutputType.UnitTest)).ToList();
            return Names.Count < 2 ? string.Join("", Names) : string.Join(", ", Names.Take(Names.Count - 1)) + " or " + Names[^1];
        }

        // ---- what the settings mean ----

        internal static List<ConfigDiagnostic> CheckGeneral(GeneralConfig G, string FileName, DateTime Now) => CheckGeneral(G, FileName, Now, null);

        private static List<ConfigDiagnostic> CheckGeneral(GeneralConfig G, string FileName, DateTime Now, Layout? Where)
        {
            var Out = new List<ConfigDiagnostic>();
            void Add(ConfigCode Code, ConfigSeverity Severity, string Key, string Message) =>
                Out.Add(Make(Code, Severity, ConfigFileKind.General, FileName, Key, null, Where, Message));
            if (!Enum.IsDefined(G.OutputTo))
            {
                Add(ConfigCode.InvalidChoice, ConfigSeverity.Error, "outputTo", "outputTo must be one of " + Choices(typeof(OutputType)) + ".");
            }
            else if (G.OutputTo == OutputType.UnitTest)
            {
                Add(ConfigCode.TestOutput, ConfigSeverity.Info, "outputTo", "outputTo: UnitTest is for Campertron's tests: a start with it shows and searches nothing.");
            }
            //the automatic refresh compares UtcNow.AddDays(-refreshRidbDataDayInterval) with lastRidbDataRefresh (Load.DbExistsCheck)
            DateTime UtcNow = Now.ToUniversalTime();
            double Interval = G.RefreshRidbDataDayInterval;
            if (!double.IsFinite(Interval) || !CanAdd(() => UtcNow.AddDays(-Interval)))
            {
                Add(ConfigCode.RefreshIntervalInvalid, G.AutoRefresh ? ConfigSeverity.Error : ConfigSeverity.Warning, "refreshRidbDataDayInterval", G.AutoRefresh
                    ? "refreshRidbDataDayInterval must be a number of days Campertron can count back from today; with autoRefresh: true this one would stop the start or refresh the campground data on every start."
                    : "refreshRidbDataDayInterval is not a usable number of days (it is not used while autoRefresh is false).");
            }
            else if (G.AutoRefresh && Interval <= 0)
            {
                Add(ConfigCode.RefreshEveryStart, ConfigSeverity.Warning, "refreshRidbDataDayInterval",
                    "refreshRidbDataDayInterval is 0 or less: with autoRefresh: true Campertron downloads and rebuilds the campground data on every start.");
            }
            if (G.AutoRefresh && G.LastRidbDataRefresh == null)
            {
                Add(ConfigCode.LastRefreshMissing, ConfigSeverity.Warning, "lastRidbDataRefresh",
                    "lastRidbDataRefresh is missing: with autoRefresh: true the campground data is never refreshed automatically.");
            }
            else if (G.AutoRefresh && G.LastRidbDataRefresh > UtcNow)
            {
                Add(ConfigCode.LastRefreshInFuture, ConfigSeverity.Warning, "lastRidbDataRefresh",
                    "lastRidbDataRefresh is in the future: the automatic refresh waits until the interval after it has passed.");
            }
            return Out;
        }

        internal static List<ConfigDiagnostic> CheckEmail(EmailConfig? E, bool EmailOutput, string FileName) => CheckEmail(E, EmailOutput, FileName, null);

        // what sending needs (CampsiteConfig.SendWithSmtp, CreateResultsEmail). A missing value (an empty server, sender or
        // recipient, port 0, no recipient) is an error with outputTo: Email, or with enabled: true (v0.7.1's PR 3, as for
        // ntfy), and a warning otherwise (Needed); since D71 a value
        // that is written but invalid (a port outside 1 to 65535, a sender or recipient that is no address, an unusable
        // smtpPasswordFile) is an error in every output, so an editor never saves one that a later outputTo: Email would
        // refuse. Addresses are parsed as sending parses them (MailAddress for the sender, MailAddressCollection.Add, which
        // takes a comma-separated list, for each recipient entry). No connection, no sign-in, no email
        private static List<ConfigDiagnostic> CheckEmail(EmailConfig? E, bool EmailOutput, string FileName, Layout? Where)
        {
            var Out = new List<ConfigDiagnostic>();
            ConfigSeverity Needed = EmailOutput || E?.Enabled == true ? ConfigSeverity.Error : ConfigSeverity.Warning;
            const ConfigSeverity Invalid = ConfigSeverity.Error;
            void Add(ConfigCode Code, ConfigSeverity Severity, string? Key, int? Index, string Message) =>
                Out.Add(Make(Code, Severity, ConfigFileKind.Email, FileName, Key, Index, Where, Message));
            if (E == null)
            {
                Add(ConfigCode.Empty, Needed, null, null, EmailOutput
                    ? "The file has no settings, and the Email output needs the SMTP server, port and addresses."
                    : "The file has no settings: it is empty or contains only comments (it is needed only for outputTo: Email).");
                return Out;
            }
            if (string.IsNullOrWhiteSpace(E.SmtpServer))
            {
                Add(ConfigCode.SmtpServerMissing, Needed, "smtpServer", null, "smtpServer is empty.");
            }
            if (E.SmtpPort < 1 || E.SmtpPort > 65535)
            {
                Add(ConfigCode.SmtpPortOutOfRange, E.SmtpPort == 0 ? Needed : Invalid, "smtpPort", null, "smtpPort is not between 1 and 65535.");
            }
            if (string.IsNullOrWhiteSpace(E.SendFromAddress))
            {
                Add(ConfigCode.SenderMissing, Needed, "sendFromAddress", null, "sendFromAddress is empty.");
            }
            else if (!MailAddress.TryCreate(E.SendFromAddress, out _))
            {
                Add(ConfigCode.SenderInvalid, Invalid, "sendFromAddress", null, "sendFromAddress is not a valid email address.");
            }
            // D71: an empty item is missing (sending can't use it; the GUI never writes one), an item that is no address is
            // invalid, and an address that an earlier item already has is a warning; without a non-empty item there is no
            // recipient at all
            List<string?> Recipients = E.SendToAddressList?.Select(R => (string?)R).ToList() ?? new List<string?>();
            if (Recipients.All(string.IsNullOrWhiteSpace))
            {
                Add(ConfigCode.RecipientsMissing, Needed, "sendToAddressList", null, "sendToAddressList has no address: add at least one recipient.");
            }
            var FirstItem = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < Recipients.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(Recipients[i]))
                {
                    Add(ConfigCode.RecipientEmpty, Needed, "sendToAddressList", i, $"sendToAddressList item {i + 1} is empty.");
                }
                else if (RecipientAddresses(Recipients[i]) is not List<string> Addresses)
                {
                    Add(ConfigCode.RecipientInvalid, Invalid, "sendToAddressList", i, $"sendToAddressList item {i + 1} is not a valid email address.");
                }
                else
                {
                    int? Repeats = null;
                    foreach (string Address in Addresses)
                    {
                        if (FirstItem.TryGetValue(Address, out int First))
                        {
                            Repeats ??= First;
                        }
                        else
                        {
                            FirstItem[Address] = i;
                        }
                    }
                    if (Repeats is int Earlier)
                    {
                        Add(ConfigCode.RecipientDuplicate, ConfigSeverity.Warning, "sendToAddressList", i, Earlier == i
                            ? $"sendToAddressList item {i + 1} has the same address twice."
                            : $"sendToAddressList item {i + 1} repeats an address of item {Earlier + 1}.");
                    }
                }
            }
            // the password's source (D66, SmtpPassword): smtpPasswordFile, when written, is the source, so its path must be
            // usable and smtpPassword is not used; the file itself is read only by email mode, when it starts (never here: the
            // GUI and the validation of a folder never open it). CAMPERTRON_EMAIL_PASSWORD belongs to the process that runs
            // email mode, so the validation of a file does not look at it
            if (E.SmtpPasswordFileWritten)
            {
                if (PasswordFilePathProblem(E.SmtpPasswordFile) is (ConfigCode Code, string Message))
                {
                    Add(Code, Invalid, SmtpPassword.FileKey, null, Message);
                }
                else
                {
                    Add(ConfigCode.PasswordFileSet, ConfigSeverity.Info, SmtpPassword.FileKey, null,
                        "The monitoring reads the SMTP password from the file named by smtpPasswordFile when it starts; smtpPassword is not used.");
                }
                if (!string.IsNullOrEmpty(E.SmtpPassword))
                {
                    Add(ConfigCode.PasswordNotUsed, ConfigSeverity.Warning, SmtpPassword.EmailYamlKey, null,
                        "smtpPassword is not used, because smtpPasswordFile is set: clear smtpPassword, so the password is not also kept in Email.yaml as plain text.");
                }
            }
            if (string.IsNullOrWhiteSpace(E.SmtpUsername) || (!E.SmtpPasswordFileWritten && string.IsNullOrEmpty(E.SmtpPassword)))
            {
                Add(ConfigCode.CredentialsMissing, ConfigSeverity.Warning, string.IsNullOrWhiteSpace(E.SmtpUsername) ? "smtpUsername" : "smtpPassword", null,
                    "smtpUsername or the password is empty (Email.yaml has neither smtpPasswordFile nor a smtpPassword): unless " + SmtpPassword.EnvironmentVariable +
                    " is set where the monitoring runs, Campertron then signs in without them, which most SMTP servers refuse.");
            }
            return Out;
        }

        internal static List<ConfigDiagnostic> CheckNtfy(NtfyConfig? N, bool Required, string FileName) => CheckNtfy(N, Required, FileName, null);

        internal static List<ConfigDiagnostic> CheckPushover(PushoverConfig? P, string FileName) => CheckPushover(P, FileName, null);

        // Pushover.yaml (v0.7.1's PR 3, business-rules-settings §53): the form of its values, each by its own rule and whether
        // Pushover is on or off (D71). A credential the file does not give is only a warning, since its environment
        // variable may where the monitoring runs; the start, which knows the variable, refuses without it
        // (PushoverCredentials). No connection, no credential's file opened, no variable read, and no message with a value
        private static List<ConfigDiagnostic> CheckPushover(PushoverConfig? P, string FileName, Layout? Where)
        {
            var Out = new List<ConfigDiagnostic>();
            void Add(ConfigCode Code, ConfigSeverity Severity, string? Key, string Message) =>
                Out.Add(Make(Code, Severity, ConfigFileKind.Pushover, FileName, Key, null, Where, Message));
            if (P == null)
            {
                Add(ConfigCode.Empty, ConfigSeverity.Warning, null, "The file has no settings: it is empty or contains only comments, so Pushover is off.");
                return Out;
            }
            if (!P.Enabled)
            {
                Add(ConfigCode.PushoverDisabled, ConfigSeverity.Info, "enabled", "enabled is false: Campertron sends nothing to Pushover.");
            }
            foreach (PushoverCredential Credential in PushoverCredentials.All)
            {
                string Key = PushoverCredentials.Key(Credential);
                string FileKey = PushoverCredentials.FileKey(Credential);
                string Noun = PushoverCredentials.Noun(Credential);
                string? Plain = PushoverCredentials.Plain(P, Credential);
                bool FileWritten = PushoverCredentials.FileWritten(P, Credential);
                if (!string.IsNullOrEmpty(Plain) && !PushoverCredentials.IsValid(Plain))
                {
                    Add(ConfigCode.PushoverCredentialInvalid, ConfigSeverity.Error, Key, Key + $" must be {PushoverCredentials.Length} letters and digits, as Pushover shows it.");
                }
                if (!FileWritten)
                {
                    if (string.IsNullOrEmpty(Plain))
                    {
                        Add(ConfigCode.PushoverCredentialMissing, ConfigSeverity.Warning, Key,
                            "Pushover.yaml has neither " + Key + " nor " + FileKey + ": unless " + PushoverCredentials.Variable(Credential) + " is set where the monitoring runs, Pushover has no " + Noun + " and can't be used.");
                    }
                    continue;
                }
                string? FilePath = PushoverCredentials.FilePath(P, Credential);
                if (string.IsNullOrWhiteSpace(FilePath))
                {
                    Add(ConfigCode.PushoverCredentialFilePathEmpty, ConfigSeverity.Error, FileKey,
                        FileKey + " is empty: write the absolute path of the file that holds the " + Noun + ", or remove " + FileKey + ".");
                }
                else if (!Path.IsPathFullyQualified(FilePath))
                {
                    Add(ConfigCode.PushoverCredentialFilePathNotAbsolute, ConfigSeverity.Error, FileKey,
                        FileKey + " is not an absolute path: Campertron reads the file only by its full path, never relative to another folder.");
                }
                else
                {
                    Add(ConfigCode.PushoverCredentialFileSet, ConfigSeverity.Info, FileKey,
                        "The monitoring reads the " + Noun + " from the file named by " + FileKey + " when it starts; " + Key + " is not used.");
                }
                if (!string.IsNullOrEmpty(Plain))
                {
                    Add(ConfigCode.PushoverCredentialNotUsed, ConfigSeverity.Warning, Key,
                        Key + " is not used, because " + FileKey + " is set: clear " + Key + ", so it is not also kept in Pushover.yaml as plain text.");
                }
            }
            return Out;
        }

        // OpenClaw.yaml (v0.7.2's PR 3, business-rules-settings §56): the form of its values, each by its own rule and whether
        // OpenClaw is on or off (D71); Needed: a missing server is an error. No connection, no token's file opened, no variable
        // read, and no message with a value
        private static List<ConfigDiagnostic> CheckOpenClaw(OpenClawConfig? O, string FileName, Layout? Where, bool Needed)
        {
            var Out = new List<ConfigDiagnostic>();
            void Add(ConfigCode Code, ConfigSeverity Severity, string? Key, string Message) =>
                Out.Add(Make(Code, Severity, ConfigFileKind.OpenClaw, FileName, Key, null, Where, Message));
            if (O == null)
            {
                Add(ConfigCode.Empty, ConfigSeverity.Warning, null, "The file has no settings: it is empty or contains only comments, so OpenClaw is off.");
                return Out;
            }
            if (!O.Enabled)
            {
                Add(ConfigCode.OpenClawDisabled, ConfigSeverity.Info, "enabled", "enabled is false: Campertron sends nothing to OpenClaw.");
            }
            if (string.IsNullOrWhiteSpace(O.Server))
            {
                Add(ConfigCode.OpenClawServerMissing, Needed ? ConfigSeverity.Error : ConfigSeverity.Warning, "server",
                    "server is empty: write the address of OpenClaw's gateway, such as http://127.0.0.1:18789.");
            }
            else if (!NtfyEndpoint.TryServer(O.Server, out Uri? Root))
            {
                Add(ConfigCode.OpenClawServerInvalid, ConfigSeverity.Error, "server",
                    "server must be the address of OpenClaw's gateway only, such as http://127.0.0.1:18789: http or https, a host and an optional port, without a user name, password, path, query or fragment. The hooks' path goes in hooksPath.");
            }
            else if (!NtfyEndpoint.IsHttps(Root!))
            {
                Add(ConfigCode.OpenClawServerNotHttps, ConfigSeverity.Warning, "server",
                    "server uses http: the hook token and every notification travel unencrypted; use https unless the gateway is on this computer or on a network you trust.");
            }
            if (!OpenClawEndpoint.IsValidHooksPath(O.EffectiveHooksPath))
            {
                Add(ConfigCode.OpenClawHooksPathInvalid, ConfigSeverity.Error, "hooksPath",
                    "hooksPath must be OpenClaw's hooks.path, such as /hooks: it starts with / and is more than that, without a query, a fragment, a space, // or .. in it.");
            }
            if (!Enum.IsDefined(O.Mode))
            {
                Add(ConfigCode.InvalidChoice, ConfigSeverity.Error, "mode", "mode must be one of " + Choices(typeof(OpenClawMode)) + ".");
            }
            if (!string.IsNullOrEmpty(O.AgentId) && !OpenClawEndpoint.IsValidAgentId(O.AgentId))
            {
                Add(ConfigCode.OpenClawAgentInvalid, ConfigSeverity.Error, "agentId", $"agentId must be one line of at most {OpenClawEndpoint.MaxAgentIdChars} characters without spaces.");
            }
            if (O.TimeoutSeconds < OpenClawEndpoint.MinTimeoutSeconds || O.TimeoutSeconds > OpenClawEndpoint.MaxTimeoutSeconds)
            {
                Add(ConfigCode.OpenClawTimeoutOutOfRange, ConfigSeverity.Error, "timeoutSeconds",
                    $"timeoutSeconds must be from {OpenClawEndpoint.MinTimeoutSeconds} to {OpenClawEndpoint.MaxTimeoutSeconds}: how long one notification may take.");
            }
            else if (O.TimeoutSeconds < OpenClawEndpoint.ShortTimeoutSeconds)
            {
                Add(ConfigCode.OpenClawTimeoutShort, ConfigSeverity.Warning, "timeoutSeconds",
                    $"timeoutSeconds is below {OpenClawEndpoint.ShortTimeoutSeconds}: OpenClaw can take 15 seconds to accept a notification, and one it accepts after Campertron stopped waiting is sent again.");
            }
            CheckBearerToken(O, Add);
            return Out;
        }

        // Webhook.yaml (v0.7.2's PR 5, business-rules-settings §58): as OpenClaw.yaml's. Its address is a secret (many receivers
        // put their key in it), so no message says any part of it
        private static List<ConfigDiagnostic> CheckWebhook(WebhookConfig? W, string FileName, Layout? Where, bool Needed)
        {
            var Out = new List<ConfigDiagnostic>();
            void Add(ConfigCode Code, ConfigSeverity Severity, string? Key, string Message) =>
                Out.Add(Make(Code, Severity, ConfigFileKind.Webhook, FileName, Key, null, Where, Message));
            if (W == null)
            {
                Add(ConfigCode.Empty, ConfigSeverity.Warning, null, "The file has no settings: it is empty or contains only comments, so the webhook is off.");
                return Out;
            }
            if (!W.Enabled)
            {
                Add(ConfigCode.WebhookDisabled, ConfigSeverity.Info, "enabled", "enabled is false: Campertron sends nothing to the webhook.");
            }
            if (string.IsNullOrWhiteSpace(W.Url))
            {
                Add(ConfigCode.WebhookUrlMissing, Needed ? ConfigSeverity.Error : ConfigSeverity.Warning, "url",
                    "url is empty: write the whole address of the webhook, as the program that receives it gives it.");
            }
            else if (!WebhookEndpoint.TryAddress(W.Url, out Uri? Address))
            {
                Add(ConfigCode.WebhookUrlInvalid, ConfigSeverity.Error, "url",
                    "url must be the webhook's whole address, starting with https:// or http://: a host, and if it has them a port, a path and a query, without a space, a backslash, a # part, or a user name and password.");
            }
            else if (!WebhookEndpoint.IsHttps(Address!))
            {
                Add(ConfigCode.WebhookUrlNotHttps, ConfigSeverity.Warning, "url",
                    "url uses http: the address, the token and every notification travel unencrypted; use https unless the receiver is on this computer or on a network you trust.");
            }
            if (W.TimeoutSeconds < WebhookEndpoint.MinTimeoutSeconds || W.TimeoutSeconds > WebhookEndpoint.MaxTimeoutSeconds)
            {
                Add(ConfigCode.WebhookTimeoutOutOfRange, ConfigSeverity.Error, "timeoutSeconds",
                    $"timeoutSeconds must be from {WebhookEndpoint.MinTimeoutSeconds} to {WebhookEndpoint.MaxTimeoutSeconds}: how long one notification may take.");
            }
            CheckBearerToken(W, Add);
            return Out;
        }

        // a bearer token's settings (BearerTokens), for every provider that has one
        private static void CheckBearerToken(BearerTokenConfig Config, Action<ConfigCode, ConfigSeverity, string?, string> Add)
        {
            const string Key = BearerTokens.Key, FileKey = BearerTokens.FileKey;
            BearerTokenNames Names = Config.TokenNames;
            if (!string.IsNullOrEmpty(Config.Token) && !BearerTokens.IsValid(Config.Token))
            {
                Add(ConfigCode.BearerTokenInvalid, ConfigSeverity.Error, Key, Key + " has a space, a line break or a character that is not printable ASCII, which a token sent in a header can't have.");
            }
            if (!Config.TokenFileWritten)
            {
                if (string.IsNullOrEmpty(Config.Token) && !Names.Optional)
                {
                    Add(ConfigCode.BearerTokenMissing, ConfigSeverity.Warning, Key,
                        Names.FileName + " has neither " + Key + " nor " + FileKey + ": unless " + Names.Variable + " is set where the monitoring runs, " + Names.Provider + " has no " + Names.Noun + " and can't be used.");
                }
                return;
            }
            if (string.IsNullOrWhiteSpace(Config.TokenFile))
            {
                Add(ConfigCode.BearerTokenFilePathEmpty, ConfigSeverity.Error, FileKey,
                    FileKey + " is empty: write the absolute path of the file that holds the " + Names.Noun + ", or remove " + FileKey + ".");
            }
            else if (!Path.IsPathFullyQualified(Config.TokenFile))
            {
                Add(ConfigCode.BearerTokenFilePathNotAbsolute, ConfigSeverity.Error, FileKey,
                    FileKey + " is not an absolute path: Campertron reads the file only by its full path, never relative to another folder.");
            }
            else
            {
                Add(ConfigCode.BearerTokenFileSet, ConfigSeverity.Info, FileKey,
                    "The monitoring reads the " + Names.Noun + " from the file named by " + FileKey + " when it starts; " + Key + " is not used.");
            }
            if (!string.IsNullOrEmpty(Config.Token))
            {
                Add(ConfigCode.BearerTokenNotUsed, ConfigSeverity.Warning, Key,
                    Key + " is not used, because " + FileKey + " is set: clear " + Key + ", so it is not also kept in " + Names.FileName + " as plain text.");
            }
        }

        internal static List<ConfigDiagnostic> CheckWeb(WebConfig? W, string FileName) => CheckWeb(W, FileName, null);

        // Web.yaml (D92, business-rules-settings §31): the form of its two lists; the two switches are read by the loader.
        // An item of allowedHosts must be a host name (no port, scheme or wildcard; an IP address needs no entry, every
        // address is accepted), an item of trustedProxies an IP address or a network. Each is an error: a name or a proxy
        // that is silently left out would lock a user out or leave a proxy's headers unread. Nothing here says that the
        // password is off while the network is on: that is asked once, at the save (D81, WebAccessRule), and never again
        private static List<ConfigDiagnostic> CheckWeb(WebConfig? W, string FileName, Layout? Where)
        {
            var Out = new List<ConfigDiagnostic>();
            if (W == null)
            {
                return Out;
            }
            void Add(ConfigCode Code, string Key, int Index, string Message)
            {
                Out.Add(Make(Code, ConfigSeverity.Error, ConfigFileKind.Web, FileName, Key, Index, Where, Message));
            }
            for (int i = 0; W.AllowedHosts != null && i < W.AllowedHosts.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(W.AllowedHosts[i]))
                {
                    Add(ConfigCode.WebHostEmpty, "allowedHosts", i, $"allowedHosts item {i + 1} is empty.");
                }
                else if (!WebAccess.WebHosts.IsHostName(W.AllowedHosts[i]))
                {
                    Add(ConfigCode.WebHostInvalid, "allowedHosts", i,
                        $"allowedHosts item {i + 1} must be a host name such as campertron.example.com: no port, no http://, no wildcard. An IP address needs no entry.");
                }
            }
            for (int i = 0; W.TrustedProxies != null && i < W.TrustedProxies.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(W.TrustedProxies[i]))
                {
                    Add(ConfigCode.WebProxyEmpty, "trustedProxies", i, $"trustedProxies item {i + 1} is empty.");
                }
                else if (!WebAccess.WebHosts.TryProxy(W.TrustedProxies[i], out _))
                {
                    Add(ConfigCode.WebProxyInvalid, "trustedProxies", i,
                        $"trustedProxies item {i + 1} must be an IP address such as 172.18.0.2, or a network such as 172.18.0.0/16 (the network's own address and its prefix length).");
                }
            }
            return Out;
        }

        // Ntfy.yaml (D67, business-rules §28): what publishing needs. A missing value (an empty server, topic or tag) is an
        // error while ntfy is enabled (or Required, outputTo: Ntfy) and a warning otherwise; since D71 a value that is written
        // but invalid is an error even while ntfy is off, so an editor never saves one that turning ntfy on would meet (the
        // monitoring's start looks at Ntfy.yaml only when ntfy is on or required: ThrowIfNtfyOutputRefused). Only the form of
        // the values: no connection, no publish, the token file never opened and CAMPERTRON_NTFY_TOKEN never read. No message
        // holds a value: never the server, the topic or a path
        private static List<ConfigDiagnostic> CheckNtfy(NtfyConfig? N, bool Required, string FileName, Layout? Where)
        {
            var Out = new List<ConfigDiagnostic>();
            void Add(ConfigCode Code, ConfigSeverity Severity, string? Key, int? Index, string Message) =>
                Out.Add(Make(Code, Severity, ConfigFileKind.Ntfy, FileName, Key, Index, Where, Message));
            if (N == null)
            {
                Add(ConfigCode.Empty, Required ? ConfigSeverity.Error : ConfigSeverity.Warning, null, null, Required
                    ? "The file has no settings, and outputTo: Ntfy needs enabled: true, the server and the topic."
                    : "The file has no settings: it is empty or contains only comments, so ntfy is off.");
                return Out;
            }
            ConfigSeverity Needed = N.Enabled || Required ? ConfigSeverity.Error : ConfigSeverity.Warning;
            const ConfigSeverity Invalid = ConfigSeverity.Error;
            if (!N.Enabled)
            {
                Add(ConfigCode.NtfyDisabled, Required ? ConfigSeverity.Error : ConfigSeverity.Info, "enabled", null, Required
                    ? "enabled is false, and outputTo: Ntfy needs ntfy: set enabled: true, or choose another outputTo."
                    : "enabled is false: Campertron publishes nothing to ntfy.");
            }
            if (string.IsNullOrWhiteSpace(N.Server))
            {
                Add(ConfigCode.NtfyServerMissing, Needed, "server", null, "server is empty: write the ntfy server's address, such as https://ntfy.sh.");
            }
            else if (!NtfyEndpoint.TryServer(N.Server, out Uri? Root))
            {
                Add(ConfigCode.NtfyServerInvalid, Invalid, "server", null,
                    "server must be the ntfy server's address only, such as https://ntfy.sh: http or https, a host and an optional port, without a user name, password, path, topic, query or fragment.");
            }
            else if (!NtfyEndpoint.IsHttps(Root!))
            {
                Add(ConfigCode.NtfyServerNotHttps, ConfigSeverity.Warning, "server", null,
                    "server uses http: the topic, the access token and every message travel unencrypted; use https unless the server is on a network you trust.");
            }
            if (string.IsNullOrWhiteSpace(N.Topic))
            {
                Add(ConfigCode.NtfyTopicMissing, Needed, "topic", null, "topic is empty: write the topic Campertron publishes to.");
            }
            else if (!NtfyEndpoint.IsValidTopic(N.Topic))
            {
                Add(ConfigCode.NtfyTopicInvalid, Invalid, "topic", null, "topic may hold only letters, digits, - and _, up to 64 characters (ntfy's rule).");
            }
            if (N.Tags != null)
            {
                for (int i = 0; i < N.Tags.Count; i++)
                {
                    if (string.IsNullOrWhiteSpace(N.Tags[i]))
                    {
                        Add(ConfigCode.NtfyTagEmpty, Needed, "tags", i, $"tags item {i + 1} is empty.");
                    }
                    else if (!NtfyEndpoint.IsValidTag(N.Tags[i]))
                    {
                        Add(ConfigCode.NtfyTagInvalid, Invalid, "tags", i, $"tags item {i + 1} must be 1 to 64 letters, digits, _, + or - (an emoji short code such as tent, or a word).");
                    }
                }
                if (N.Tags.All(NtfyEndpoint.IsValidTag) && NtfyEndpoint.TagsBytes(N.Tags) > NtfyEndpoint.MaxTagsBytes)
                {
                    Add(ConfigCode.NtfyTagsTooLong, Invalid, "tags", null, $"tags are longer than ntfy's {NtfyEndpoint.MaxTagsBytes} bytes for all tags together.");
                }
            }
            if (!Enum.IsDefined(N.Priority))
            {
                Add(ConfigCode.InvalidChoice, Needed, "priority", null, "priority must be one of " + Choices(typeof(NtfyPriority)) + ", or a number from 1 to 5.");
            }
            if (N.TimeoutSeconds < NtfyEndpoint.MinTimeoutSeconds || N.TimeoutSeconds > NtfyEndpoint.MaxTimeoutSeconds)
            {
                Add(ConfigCode.NtfyTimeoutOutOfRange, Invalid, "timeoutSeconds", null,
                    $"timeoutSeconds must be from {NtfyEndpoint.MinTimeoutSeconds} to {NtfyEndpoint.MaxTimeoutSeconds}: how long one publish may take.");
            }
            if (N.TokenFileWritten)
            {
                if (string.IsNullOrWhiteSpace(N.TokenFile))
                {
                    Add(ConfigCode.NtfyTokenFilePathEmpty, Invalid, NtfyToken.FileKey, null,
                        "tokenFile is empty: write the absolute path of the file that holds the ntfy access token, or remove tokenFile.");
                }
                else if (!Path.IsPathFullyQualified(N.TokenFile))
                {
                    Add(ConfigCode.NtfyTokenFilePathNotAbsolute, Invalid, NtfyToken.FileKey, null,
                        "tokenFile is not an absolute path: Campertron reads the token file only by its full path, never relative to another folder.");
                }
                else
                {
                    Add(ConfigCode.NtfyTokenFileSet, ConfigSeverity.Info, NtfyToken.FileKey, null,
                        "The monitoring reads ntfy's access token from the file named by tokenFile when it starts.");
                }
            }
            return Out;
        }

        // the addresses of one recipient entry as sending parses it (MailAddressCollection.Add, a comma-separated list), or
        // null when it is empty or holds something that is no address
        internal static List<string>? RecipientAddresses(string? Entry)
        {
            if (string.IsNullOrWhiteSpace(Entry))
            {
                return null;
            }
            try
            {
                var Parsed = new MailAddressCollection();
                Parsed.Add(Entry);
                return Parsed.Select(A => A.Address).ToList();
            }
            catch (FormatException)
            {
                return null;
            }
        }

        internal static List<ConfigDiagnostic> CheckSearch(CampertronConfig C, string FileName, DateTime Now, OutputType? Output = null) =>
            CheckSearch(C, FileName, Now, Output, null);

        // A search file's text as the loader reads it, for what its settings alone can't show (D51): filterMatching written
        // as anything but Exact or Contains, or more than once. YamlDotNet reads an empty filterMatching as none (Contains), a
        // number as the choice with that number, " Exact " as Exact and "Exact, Contains" as their combination; each is a
        // guess, so the file is refused (FilterMatchingInvalid, an Error, refused at start for an enabled search). The
        // search loader calls it with the text it loaded; the text validation (ValidateSearch) includes it
        internal static List<ConfigDiagnostic> CheckSearchText(string Text, string FileName)
        {
            List<ParsingEvent> Events;
            try
            {
                Events = Yaml.ScanSettings(Text);
            }
            catch (Exception ex) when (ex is YamlException || ex is Yaml.SettingsLimitException)
            {
                //the loader reports the text itself
                return new List<ConfigDiagnostic>();
            }
            int Root = Events.FindIndex(E => E is DocumentStart) + 1;
            if (Root <= 0 || Root >= Events.Count || Events[Root] is not MappingStart)
            {
                return new List<ConfigDiagnostic>();
            }
            var Where = new Layout();
            ReadProperties(Events, Root, Where, ConfigFileKind.Search, FileName, new List<ConfigDiagnostic>());
            return FilterMatchingProblems(Where, FileName);
        }

        // filterMatching (D51) must be written once, as Exact or Contains in any case (plain or quoted); anything else,
        // an empty value included, is an Error whatever autoRun says, like a value the loader can't read. Missing is fine
        // (Contains). Positions only, never the value
        private static List<ConfigDiagnostic> FilterMatchingProblems(Layout Where, string FileName)
        {
            var Out = new List<ConfigDiagnostic>();
            if (!Where.Values.TryGetValue(FilterMatchingKey, out List<ParsingEvent>? Values))
            {
                return Out;
            }
            if (Values.Count > 1)
            {
                Out.Add(Make(ConfigCode.FilterMatchingInvalid, ConfigSeverity.Error, ConfigFileKind.Search, FileName, FilterMatchingKey, null, null,
                    "filterMatching appears more than once; write it once, as Exact or Contains.", (int)Values[1].Start.Line, (int)Values[1].Start.Column));
            }
            foreach (ParsingEvent Value in Values)
            {
                bool Named = Value is Scalar S && !IsNull(S) && FilterMatchingNames.Contains(S.Value, StringComparer.OrdinalIgnoreCase);
                if (!Named)
                {
                    Out.Add(Make(ConfigCode.FilterMatchingInvalid, ConfigSeverity.Error, ConfigFileKind.Search, FileName, FilterMatchingKey, null, null,
                        FilterMatchingMessage, (int)Value.Start.Line, (int)Value.Start.Column));
                    break;
                }
            }
            return Out;
        }

        // a search as GenerateSearchDates and FilterData use it (business-rules §1 to §4). A problem that would stop or
        // derail an enabled search is an error; in a search that is not enabled (the console never runs it; the Results tab
        // checks it as an enabled search when it is chosen, CampsiteSearch.LoadEntry) the same problem is a warning. Place:
        // where the host's user runs it on request, in SearchDisabled's words (D137; the Results tab by default)
        private static List<ConfigDiagnostic> CheckSearch(CampertronConfig C, string FileName, DateTime Now, OutputType? Output, Layout? Where, SearchPlace? Place = null)
        {
            var Out = new List<ConfigDiagnostic>();
            ConfigSeverity Stops = C.AutoRun ? ConfigSeverity.Error : ConfigSeverity.Warning;
            void Add(ConfigCode Code, ConfigSeverity Severity, string? Key, int? Index, string Message) =>
                Out.Add(Make(Code, Severity, ConfigFileKind.Search, FileName, Key, Index, Where, Message));
            if (!C.AutoRun)
            {
                Add(ConfigCode.SearchDisabled, ConfigSeverity.Info, "autoRun", null, "Not enabled: the monitoring and the classic console's Search skip this search. "
                    + "The " + (Place ?? SearchPlace.Tab).Results + " runs it only when you select it, and checks it there as an enabled search, so some warnings shown here are errors there.");
            }
            if (string.IsNullOrWhiteSpace(C.DisplayName))
            {
                Add(ConfigCode.DisplayNameMissing, ConfigSeverity.Warning, "displayName", null, "displayName is empty: the search's results have no name.");
            }
            if (string.IsNullOrWhiteSpace(C.CampgroundID))
            {
                Add(ConfigCode.CampgroundIdMissing, ConfigSeverity.Warning, "campgroundID", null, "campgroundID is empty: the search is skipped.");
            }
            else if (!C.CampgroundID.Trim().All(char.IsAsciiDigit))
            {
                //whether the ID is a campground of the campground data is checked when the search runs (its scope lines)
                Add(ConfigCode.CampgroundIdNotNumeric, ConfigSeverity.Warning, "campgroundID", null, "campgroundID is not a number, and campground IDs are numbers: the search finds nothing.");
            }
            if (C.TotalHumans == null || C.TotalHumans <= 0)
            {
                Add(ConfigCode.TotalHumansMissing, ConfigSeverity.Warning, "totalHumans", null, "totalHumans is not a positive number: the search finds no campsite.");
            }
            if (!(C.ShowMonday || C.ShowTuesday || C.ShowWednesday || C.ShowThursday || C.ShowFriday || C.ShowSaturday || C.ShowSunday))
            {
                Add(ConfigCode.NoWeekdays, ConfigSeverity.Warning, null, null, "No day of the week is enabled (showMonday to showSunday): the search finds nothing.");
            }
            //settings without their text (a caller's own settings): a filterMatching that is no choice; the text's spelling is
            //checked by FilterMatchingProblems
            if (Where == null && C.FilterMatching is FilterMatchMode Matching && !Enum.IsDefined(Matching))
            {
                Add(ConfigCode.FilterMatchingInvalid, ConfigSeverity.Error, FilterMatchingKey, null, FilterMatchingMessage);
            }
            if (C.ConsecutiveDays < 1)
            {
                //the search runs with 1 (CampertronConfig.EffectiveConsecutiveDays; v0.5.0's PR 3, V050-D6), whatever outputTo
                //is: the file keeps its value, and this says what the search does with it
                Add(ConfigCode.ConsecutiveDaysBelowOne, ConfigSeverity.Warning, "consecutiveDays", null, ConsecutiveDaysBelowOneMessage);
            }
            foreach ((string Key, List<string>? Items) in new (string, List<string>?)[]
            {
                ("includeEquipment", C.IncludeEquipment), ("excludeEquipment", C.ExcludeEquipment), ("includeSites", C.IncludeSites), ("excludeSites", C.ExcludeSites),
                ("includeAttributes", C.IncludeAttributes), ("excludeAttributes", C.ExcludeAttributes), ("includeCampsiteType", C.IncludeCampsiteType), ("excludeCampsiteType", C.ExcludeCampsiteType)
            })
            {
                for (int i = 0; Items != null && i < Items.Count; i++)
                {
                    if (Items[i] == null)
                    {
                        bool Stop = ItemNullStops.Contains(Key);
                        Add(ConfigCode.ListItemNull, Stop ? Stops : ConfigSeverity.Warning, Key, i, Stop
                            ? $"{Key} item {i + 1} is empty, which stops the search when a campsite is checked."
                            : $"{Key} item {i + 1} is empty and matches no campsite.");
                    }
                    else if (string.IsNullOrWhiteSpace(Items[i]))
                    {
                        Add(ConfigCode.ListItemEmpty, ConfigSeverity.Warning, Key, i, $"{Key} item {i + 1} is blank, which matches every or no campsite rather than one value.");
                    }
                }
            }
            CheckDates(C, Now, Stops, Add);
            return Out;
        }

        // the dates GenerateSearchDates produces (business-rules §2), without generating them
        private static void CheckDates(CampertronConfig C, DateTime Now, ConfigSeverity Stops, Action<ConfigCode, ConfigSeverity, string?, int?, string> Add)
        {
            List<string>? Dates = C.SearchValueDates;
            DateTime? Last = null;
            switch (C.SearchBy)
            {
                case SearchTypes.DaysOut:
                case SearchTypes.MonthsOut:
                    {
                        string Unit = C.SearchBy == SearchTypes.DaysOut ? "days" : "months";
                        if (C.SearchValue < 0)
                        {
                            Add(ConfigCode.SearchValueNegative, Stops, "searchValue", null,
                                $"searchValue is negative: searchBy {C.SearchBy} needs a number of {Unit} from today, and a negative one makes the search's dates run toward the end of the calendar.");
                            return;
                        }
                        DateTime End = default;
                        if (!CanAdd(() => End = C.SearchBy == SearchTypes.DaysOut ? Now.AddDays(C.SearchValue) : Now.AddMonths(C.SearchValue)))
                        {
                            Add(ConfigCode.SearchWindowOutOfRange, Stops, "searchValue", null, $"searchValue is too large: the search would end after the last date of the calendar.");
                            return;
                        }
                        if (C.SearchValue == 0)
                        {
                            Add(ConfigCode.SearchValueZero, ConfigSeverity.Warning, "searchValue", null, "searchValue is 0: the search looks at today only, and today is never matched.");
                        }
                        Last = End;
                        break;
                    }
                case SearchTypes.Until:
                    {
                        if (Dates == null)
                        {
                            Add(ConfigCode.SearchDatesMissing, ConfigSeverity.Warning, "searchValueDates", null, "searchValueDates is missing: searchBy Until has no end date, so the search has no dates.");
                            return;
                        }
                        if (Dates.Count == 0)
                        {
                            Add(ConfigCode.SearchDatesTooFew, Stops, "searchValueDates", null, "searchValueDates has no date: searchBy Until needs its end date.");
                            return;
                        }
                        if (Dates.Count > 1)
                        {
                            Add(ConfigCode.SearchDatesExtra, ConfigSeverity.Warning, "searchValueDates", 1, "searchValueDates has more than one date: searchBy Until uses only the first.");
                        }
                        if (Dates[0] == null)
                        {
                            Add(ConfigCode.SearchDatesMissing, ConfigSeverity.Warning, "searchValueDates", 0, "searchValueDates item 1 is empty: the search has no dates.");
                            return;
                        }
                        DateTime? Until = ReadDate(Dates, 0, Stops, Add);
                        if (Until == null)
                        {
                            return;
                        }
                        if (Until <= Now)
                        {
                            Add(ConfigCode.DateInPast, ConfigSeverity.Warning, "searchValueDates", 0, "searchValueDates item 1 has passed: the search looks at today only, and today is never matched.");
                            return;
                        }
                        Last = Until;
                        break;
                    }
                case SearchTypes.StartEndDate:
                    {
                        if (Dates == null)
                        {
                            Add(ConfigCode.SearchDatesMissing, ConfigSeverity.Warning, "searchValueDates", null, "searchValueDates is missing: searchBy StartEndDate has no dates, so the search has none.");
                            return;
                        }
                        //GenerateSearchDates reads items 1 and 2; fewer stop the search, unless the first is empty
                        if (Dates.Count == 0 || Dates.Count == 1 && Dates[0] != null)
                        {
                            Add(ConfigCode.SearchDatesTooFew, Stops, "searchValueDates", null, "searchValueDates needs two dates for searchBy StartEndDate: the start and the end.");
                            return;
                        }
                        if (Dates.Count > 2)
                        {
                            Add(ConfigCode.SearchDatesExtra, ConfigSeverity.Warning, "searchValueDates", 2, "searchValueDates has more than two dates: searchBy StartEndDate uses only the first two.");
                        }
                        if (Dates[0] == null || Dates[1] == null)
                        {
                            Add(ConfigCode.SearchDatesMissing, ConfigSeverity.Warning, "searchValueDates", Dates[0] == null ? 0 : 1, "A date of searchValueDates is empty: the search has no dates.");
                            return;
                        }
                        DateTime? Start = ReadDate(Dates, 0, Stops, Add);
                        DateTime? EndDate = ReadDate(Dates, 1, Stops, Add);
                        if (Start == null || EndDate == null)
                        {
                            return;
                        }
                        if (Start == EndDate)
                        {
                            Add(ConfigCode.DatesEqual, Stops, "searchValueDates", 1, "The start and end dates of searchValueDates are the same; searchBy StartEndDate needs two different dates.");
                            return;
                        }
                        if (Start > EndDate)
                        {
                            Add(ConfigCode.DatesReversed, ConfigSeverity.Warning, "searchValueDates", 1, "The start date of searchValueDates is after the end date: the search has no dates.");
                            return;
                        }
                        if (EndDate.Value.Date < Now.Date)
                        {
                            Add(ConfigCode.DateInPast, ConfigSeverity.Warning, "searchValueDates", 1, "The dates of searchValueDates have passed: the search finds nothing.");
                            return;
                        }
                        Last = EndDate;
                        break;
                    }
                case SearchTypes.SpecificDates:
                    {
                        if (Dates == null)
                        {
                            Add(ConfigCode.SearchDatesMissing, ConfigSeverity.Warning, "searchValueDates", null, "searchValueDates is missing: the search has no dates.");
                            return;
                        }
                        if (Dates.Count == 0)
                        {
                            Add(ConfigCode.SearchDatesMissing, ConfigSeverity.Warning, "searchValueDates", null, "searchValueDates is empty: the search looks at today only, and today is never matched.");
                            return;
                        }
                        //an unreadable date is ignored (with a warning when the search is loaded), so it never stops the search
                        for (int i = 0; i < Dates.Count; i++)
                        {
                            DateTime? Date = ReadDate(Dates, i, ConfigSeverity.Warning, Add);
                            if (Date != null && (Last == null || Date > Last))
                            {
                                Last = Date;
                            }
                        }
                        break;
                    }
                default:
                    Add(ConfigCode.InvalidChoice, Stops, "searchBy", null, "searchBy must be one of " + Choices(typeof(SearchTypes)) + ".");
                    return;
            }
            //GetMonthsOut stops at 12 months and warns when the search is loaded
            if (Last != null && (Last.Value.Year - Now.Year) * 12 + Last.Value.Month - Now.Month >= 12)
            {
                Add(ConfigCode.SearchBeyondTwelveMonths, ConfigSeverity.Warning, C.SearchBy is SearchTypes.DaysOut or SearchTypes.MonthsOut ? "searchValue" : "searchValueDates", null,
                    "The search reaches 12 months or more ahead: its results are limited to 12 months out.");
            }
        }

        // a date of searchValueDates as GenerateSearchDates reads it (SearchDateText, the one reader of both; v0.5.0's PR 3,
        // V050-D7): exactly yyyy-MM-dd says nothing, a text that only begins that way a warning that it is not written
        // exactly so, and any other text the warning that its reading depends on the computer's culture
        private static DateTime? ReadDate(List<string> Dates, int Index, ConfigSeverity Unreadable, Action<ConfigCode, ConfigSeverity, string?, int?, string> Add)
        {
            string? Text = Dates[Index];
            if (Text == null)
            {
                Add(ConfigCode.DateInvalid, Unreadable, "searchValueDates", Index, $"searchValueDates item {Index + 1} is empty.");
                return null;
            }
            DateTime Date;
            SearchDateReading Reading;
            try
            {
                Date = SearchDateText.Read(Text, out Reading);
            }
            catch (FormatException)
            {
                Add(ConfigCode.DateInvalid, Unreadable, "searchValueDates", Index, $"searchValueDates item {Index + 1} is not a date.");
                return null;
            }
            if (Reading == SearchDateReading.Culture)
            {
                Add(ConfigCode.DateNotIso, ConfigSeverity.Warning, "searchValueDates", Index,
                    $"searchValueDates item {Index + 1} is not written as yyyy-MM-dd: it is read with this computer's date format, which another computer may read differently.");
            }
            else if (Reading == SearchDateReading.YearFirst)
            {
                Add(ConfigCode.DateNotIso, ConfigSeverity.Warning, "searchValueDates", Index,
                    $"searchValueDates item {Index + 1} is not written exactly as yyyy-MM-dd: it is read as year, month and day in that order, and a time of day in it is not used.");
            }
            return Date;
        }

        private static bool CanAdd(Action Add)
        {
            try
            {
                Add();
                return true;
            }
            catch (ArgumentOutOfRangeException)
            {
                return false;
            }
        }

        private static ConfigDiagnostic Make(ConfigCode Code, ConfigSeverity Severity, ConfigFileKind Kind, string FileName, string? Key, int? Index, Layout? Where, string Message,
            int Line = 0, int Column = 0)
        {
            if (Line == 0 && Where != null && Key != null)
            {
                (Line, Column) = Index != null && Where.Items.TryGetValue((Key, Index.Value), out var Item) ? Item : Where.Keys.GetValueOrDefault(Key);
            }
            return new ConfigDiagnostic(Code, Severity, Kind, FileName, Key, Index, Line, Column, Message);
        }

        // smtpPasswordFile's path as the validation judges it (D66): null for a usable path, else the problem's code and
        // words. Only the text is looked at: the file is never opened or checked here. The GUI's SMTP password file field
        // (D70) refuses such a path with the same words before it reaches the editing session, in every output
        internal static (ConfigCode Code, string Message)? PasswordFilePathProblem(string? PasswordFile)
        {
            if (string.IsNullOrWhiteSpace(PasswordFile))
            {
                return (ConfigCode.PasswordFilePathEmpty,
                    "smtpPasswordFile is empty: write the absolute path of the file that holds the SMTP password, or remove smtpPasswordFile.");
            }
            if (!Path.IsPathFullyQualified(PasswordFile))
            {
                return (ConfigCode.PasswordFilePathNotAbsolute,
                    "smtpPasswordFile is not an absolute path: Campertron reads the password file only by its full path, never relative to another folder.");
            }
            return null;
        }
    }

    // Where a host's user creates and edits the search files, in the host's own words (PT1, v0.4.0's phase 13): the desktop
    // GUI and the web UI have a Searches tab with New search, the interactive console a Searches menu with New search file.
    // Since D137 also where the user runs saved searches on request (Results, without an article: it starts the validation's
    // sentences): the desktop GUI's and the web UI's Results tab (the web UI's pages say once that it is their Results page),
    // the interactive console's Results menu. Only the words differ: never a check, a decision, a code or a severity
    // (MonitoringSearchErrors; SearchDisabled's and NoEnabledSearch's sentences; the Searches form's folder notice)
    internal sealed record SearchPlace(string Searches, string NewSearch, string Results)
    {
        internal static readonly SearchPlace Tab = new("the Searches tab", "New search", "Results tab");
        internal static readonly SearchPlace Menu = new("the Searches menu", "New search file", "Results menu");
    }
}
