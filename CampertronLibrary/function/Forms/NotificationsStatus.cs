using CampertronLibrary.function.Base;
using System;
using System.IO;
using System.Linq;

namespace CampertronLibrary.function.Forms
{
    // Whether the monitoring's start would accept the saved files for outputTo: Notifications (v0.7.1's PR 4, D204,
    // business-rules-settings §54), by the start's own checks, as GuidedSetupStatus answers it for the guided setup's two
    // methods, which Notifications is not (D202). Files only, through the bounded loader: no secret file is opened, and of a
    // credential's variable only whether it is set where this runs.
    internal static class NotificationsStatus
    {
        // every provider that is on (at least one), their secret files by their metadata, and a search to check
        internal static bool Accepts(string Folder, DateTime Now) =>
            ConfigValidation.MonitoringStartErrors(Folder, OutputType.Notifications, Now).Count == 0 && PushoverHasItsCredentials(Folder, Now)
            && !SecretFileMessages.ForMonitoring(Folder, OutputType.Notifications).Any(S => S.IsProblem)
            && ConfigValidation.MonitoringSearchErrors(Folder, OutputType.Notifications).Count == 0;

        // a Pushover.yaml that is on: its settings, its credentials' sources and their files by their metadata
        internal static bool PushoverReady(string Folder, DateTime Now) =>
            ConfigValidation.MonitoringStartErrors(Folder, OutputType.Notifications, Now).All(D => D.FileName != ConfigFiles.PushoverFileName) && PushoverHasItsCredentials(Folder, Now)
            && !SecretFileMessages.ForMonitoring(Folder, OutputType.Notifications).Any(S => S.IsProblem && S.Text.StartsWith(ConfigFiles.PushoverFileName + ":", StringComparison.Ordinal));

        // a Pushover.yaml that is on names something for each credential: its file, its variable where this runs or the text in
        // the file. The validation only warns of a missing one, since a variable of another computer may give it; the start
        // here would refuse
        private static bool PushoverHasItsCredentials(string Folder, DateTime Now)
        {
            string FilePath = Path.Join(Folder, ConfigFiles.PushoverFileName);
            if (!File.Exists(FilePath) || ConfigFiles.PushoverNameIsTaken(Folder))
            {
                return true;
            }
            ConfigValidation.ValidateFile(FilePath, Now, OutputType.Notifications, out object? Saved);
            return Saved is not PushoverConfig { Enabled: true } Pushover || PushoverCredentials.All.All(Credential =>
                PushoverCredentials.SelectedSource(Pushover, Credential) != PushoverCredentialSource.PushoverYaml || !string.IsNullOrEmpty(PushoverCredentials.Plain(Pushover, Credential)));
        }
    }
}
