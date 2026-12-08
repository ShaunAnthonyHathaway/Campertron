using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;

namespace Campertron
{
    // Whether CAMPERTRON_EMAIL_PASSWORD and CAMPERTRON_NTFY_TOKEN are set where the desktop GUI runs, as its Email.yaml and
    // Ntfy.yaml editors say it (v0.6.0's PR 3, D182; PS-04, TD-78; business-rules-gui §17): the shared SecretVariableWording's
    // line with the desktop GUI's own name, Yes or No. Read when an editor is built (a process's environment does not
    // change under it), through SmtpPassword.VariableIsSet and NtfyToken.VariableIsSet only: the value is compared with
    // nothing and never kept, shown, copied, logged or written, and nothing here sets, changes or reveals a variable.
    public static class DesktopSecretVariables
    {
        public static string EmailState => SecretVariableWording.Line(SecretVariableWording.EmailLabel(SecretVariableWording.Desktop), SmtpPassword.VariableIsSet());
        public static string NtfyState => SecretVariableWording.Line(SecretVariableWording.NtfyLabel(SecretVariableWording.Desktop), NtfyToken.VariableIsSet());
    }
}
