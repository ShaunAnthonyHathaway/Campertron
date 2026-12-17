using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;

namespace Campertron
{
    // Whether CAMPERTRON_EMAIL_PASSWORD, CAMPERTRON_NTFY_TOKEN and Pushover's two variables are set where the desktop GUI
    // runs, as its Email.yaml, Ntfy.yaml and Pushover.yaml editors say it (v0.6.0's PR 3, D182; PS-04, TD-78; v0.7.1's PR 4,
    // D204; business-rules-gui §17): the shared SecretVariableWording's line with the desktop GUI's own name, Yes or No. Read
    // when an editor is built (a process's environment does not change under it), through SmtpPassword.VariableIsSet,
    // NtfyToken.VariableIsSet and PushoverCredentials.VariableIsSet only: the value is compared with nothing and never kept,
    // shown, copied, logged or written, and nothing here sets, changes or reveals a variable.
    public static class DesktopSecretVariables
    {
        public static string EmailState => SecretVariableWording.Line(SecretVariableWording.EmailLabel(SecretVariableWording.Desktop), SmtpPassword.VariableIsSet());
        public static string NtfyState => SecretVariableWording.Line(SecretVariableWording.NtfyLabel(SecretVariableWording.Desktop), NtfyToken.VariableIsSet());
        public static string PushoverAppTokenState => PushoverState(PushoverCredential.AppToken);
        public static string PushoverUserKeyState => PushoverState(PushoverCredential.UserKey);
        public static string PushoverAppTokenNote => SecretVariableWording.PushoverNote(PushoverCredential.AppToken);
        public static string PushoverUserKeyNote => SecretVariableWording.PushoverNote(PushoverCredential.UserKey);
        private static string PushoverState(PushoverCredential Credential) =>
            SecretVariableWording.Line(SecretVariableWording.PushoverLabel(Credential, SecretVariableWording.Desktop), PushoverCredentials.VariableIsSet(Credential));
    }
}
