using CampertronLibrary.function.Base;

namespace CampertronLibrary.function.Forms
{
    // Whether CAMPERTRON_EMAIL_PASSWORD, CAMPERTRON_NTFY_TOKEN and, since v0.7.1's PR 4 (D204), Pushover's two variables and, since v0.7.2, OpenClaw's and the webhook's are
    // set where the program runs: the words of the interactive console, the desktop GUI and the web UI (v0.6.0's PR 3, D182;
    // PS-04, TD-78). One owner: each interface says the same line but for how it names itself (Console, Desktop, Web), Yes
    // or No, and the same note under it. Only whether a variable is set is ever said (SmtpPassword.VariableIsSet,
    // NtfyToken.VariableIsSet, CredentialSettings.VariableIsSet: the value is compared with nothing and never kept or
    // returned): no value is shown, copied, logged or written, and nothing here sets, changes or reveals one. Constants and
    // pure functions only (no static state that changes, ER-37).
    public static class SecretVariableWording
    {
        // how each interface names the program whose environment it reads
        public const string Console = "this console";
        public const string Desktop = "this desktop app";
        public const string Web = "this web UI";

        public const string Yes = "Yes";
        public const string No = "No";
        public const string EmailNote = "Only whether it is set is shown, never its value. The monitoring uses it when no password file is set, before the plain-text password.";
        public const string NtfyNote = "Only whether it is set is shown, never its value. The monitoring uses it when no token file is set.";

        public static string EmailLabel(string Program) => SmtpPassword.EnvironmentVariable + " set where " + Program + " runs";
        public static string NtfyLabel(string Program) => NtfyToken.EnvironmentVariable + " set where " + Program + " runs";
        // a provider's secret (Pushover's two; OpenClaw's hook token and the webhook's token since v0.7.2, D211)
        internal static string CredentialLabel(CredentialSettings Credential, string Program) => Credential.Variable + " set where " + Program + " runs";
        internal static string CredentialNote(CredentialSettings Credential) => "Only whether it is set is shown, never its value. The monitoring uses it when no "
            + Credential.Noun + " file is set, before the plain-text " + Credential.Noun + ".";
        public static string Answer(bool IsSet) => IsSet ? Yes : No;

        // the fact as one line, as the desktop GUI shows it ("… set where this desktop app runs: Yes") and as the
        // interactive console begins its line; the web UI writes the label and the answer as a term and its description
        public static string Line(string Label, bool IsSet) => Label + ": " + Answer(IsSet);
    }
}
