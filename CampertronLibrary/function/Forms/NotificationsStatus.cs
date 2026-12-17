using CampertronLibrary.function.Base;
using System;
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
            ConfigValidation.MonitoringStartErrors(Folder, OutputType.Notifications, Now).Count == 0 && ConfigValidation.MissingPushoverCredentials(Folder, Now).Count == 0
            && !SecretFileMessages.ForMonitoring(Folder, OutputType.Notifications).Any(S => S.IsProblem)
            && ConfigValidation.MonitoringSearchErrors(Folder, OutputType.Notifications).Count == 0;

        // a Pushover.yaml that is on: its settings, its credentials' sources and their files by their metadata
        internal static bool PushoverReady(string Folder, DateTime Now) =>
            ConfigValidation.MonitoringStartErrors(Folder, OutputType.Notifications, Now).All(D => D.FileName != ConfigFiles.PushoverFileName) && ConfigValidation.MissingPushoverCredentials(Folder, Now).Count == 0
            && !SecretFileMessages.ForMonitoring(Folder, OutputType.Notifications).Any(S => S.IsProblem && S.Text.StartsWith(ConfigFiles.PushoverFileName + ":", StringComparison.Ordinal));
    }
}
