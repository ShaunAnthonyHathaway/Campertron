using Avalonia.Data.Converters;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;

namespace Campertron
{
    // Whether CAMPERTRON_EMAIL_PASSWORD, CAMPERTRON_NTFY_TOKEN, Pushover's two variables, OpenClaw's and the webhook's are set where the
    // desktop GUI runs, as their files' editors say it (v0.6.0's PR 3, D182; PS-04, TD-78; v0.7.1's PR 4, D204; v0.7.2, D213; business-rules-gui §17): the shared SecretVariableWording's line with the desktop GUI's own name, Yes or No. Read
    // when an editor is built (a process's environment does not change under it), through SmtpPassword.VariableIsSet,
    // NtfyToken.VariableIsSet and CredentialSettings.VariableIsSet only: the value is compared with nothing and never kept,
    // shown, copied, logged or written, and nothing here sets, changes or reveals a variable.
    public static class DesktopSecretVariables
    {
        public static string EmailState => SecretVariableWording.Line(SecretVariableWording.EmailLabel(SecretVariableWording.Desktop), SmtpPassword.VariableIsSet());
        public static string NtfyState => SecretVariableWording.Line(SecretVariableWording.NtfyLabel(SecretVariableWording.Desktop), NtfyToken.VariableIsSet());
        // a provider's secret, in its editor: its line and its note
        public static FuncValueConverter<CredentialSettings, string> State { get; } = new(Credential =>
            Credential == null ? string.Empty : SecretVariableWording.Line(SecretVariableWording.CredentialLabel(Credential, SecretVariableWording.Desktop), Credential.VariableIsSet));
        public static FuncValueConverter<CredentialSettings, string> Note { get; } = new(Credential => Credential == null ? string.Empty : SecretVariableWording.CredentialNote(Credential));
    }
}
