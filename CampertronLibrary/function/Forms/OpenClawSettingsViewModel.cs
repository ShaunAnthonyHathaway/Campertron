using CampertronLibrary.function.Base;
using System.Globalization;

namespace CampertronLibrary.function.Forms
{
    // OpenClaw.yaml in Settings > Campertron (v0.7.2, D211, D213; business-rules-settings §57), beside what every provider's
    // form has (ProviderSettingsViewModel): the gateway's address, which of OpenClaw's two hooks gets the notifications, the
    // agent, the hooks' path and the time limit. The hook token is write-only. The monitoring and the test use the file as it is
    // saved (§56).
    public sealed class OpenClawSettingsViewModel : ProviderSettingsViewModel<OpenClawConfig>
    {
        private static readonly SettingChoice[] OfferedModes =
        {
            new SettingChoice(OpenClawMode.Agent, "Agent: start an agent run with the openings, and ask it to tell you"),
            new SettingChoice(OpenClawMode.Wake, "Wake: put a short note into the agent's main session"),
        };

        internal OpenClawSettingsViewModel(ConfigEditSession<OpenClawConfig> Session)
            : base(Session, NotificationProvider.OpenClaw, "OpenClaw", "_Enabled: send new openings to OpenClaw", "your OpenClaw gateway")
        {
            Server = new TextSettingField("server", "Ser_ver",
                "The address of your OpenClaw gateway only: http or https, its name or number and its port, such as http://127.0.0.1:18789, without a path, user name or password. In a container, 127.0.0.1 is the container itself: enter the address of the computer that runs OpenClaw. With http to another computer, the token and every message cross the network unencrypted.");
            Mode = new ChoiceSettingField("mode", "_What OpenClaw does",
                "With Agent the message has every opening that fits, and a retry after a failed send starts no second run. With Wake it is at most 1,024 characters, without the campground's and the sites' names.");
            BearerTokenNames Names = OpenClawPublisher.TokenNames;
            HookToken = AddCredential(Names.Noun,
                new TextSettingField(BearerTokens.FileKey, "Hook token f_ile (recommended)",
                    "The full path of a file that holds only the hook token, such as /run/secrets/openclaw_token (a Docker secret) or a file only you can read. Campertron reads it when the monitoring starts and for a test notification you ask for, and never shows what it holds. Clear the box to stop using a file."),
                new TextSettingField(BearerTokens.Key, "Hook _token (plain text)",
                    Names.Where + " It is stored as plain text in OpenClaw.yaml and used only when no hook token file is set and " + Names.Variable + " is not set.", IsSecret: true),
                Names.Variable, () => BearerTokens.VariableIsSet(Names));
            AgentId = new TextSettingField("agentId", "A_gent (optional)",
                "The ID of the OpenClaw agent that gets the notifications. Leave it empty for OpenClaw's default agent. OpenClaw must allow that agent for hooks.");
            HooksPath = new TextSettingField("hooksPath", "Hooks _path (optional)",
                "Only if you changed hooks.path in OpenClaw's configuration: the same path. Leave it empty for " + OpenClawEndpoint.DefaultHooksPath + ".");
            TimeoutSeconds = new TextSettingField("timeoutSeconds", "Ti_meout (seconds)",
                "How long one notification may take, from 1 to 120 seconds; 30 when it is not set. OpenClaw may need 15 seconds to accept an agent run.");
            Add(Server);
            Add(Mode);
            Add(HookToken.File);
            Add(HookToken.Plain);
            Add(AgentId);
            Add(HooksPath);
            Add(TimeoutSeconds);
            Load();
        }

        public override string Title => "OpenClaw settings";
        public override string PreviewNote => "Lines starting with - are replaced by the lines starting with +. Nothing else in the file changes, and no other file is written. The hook token is never shown.";
        public TextSettingField Server { get; }
        public ChoiceSettingField Mode { get; }
        public CredentialSettings HookToken { get; }
        public TextSettingField AgentId { get; }
        public TextSettingField HooksPath { get; }
        public TextSettingField TimeoutSeconds { get; }

        public override string SourcesHeading => "Where the monitoring gets the hook token";
        public override string Sources =>
            "The monitoring takes the hook token from the first of these that is set up, and never falls back to the next one when it can't be used:\n" +
            "1. Its file, recommended: the token stays out of OpenClaw.yaml.\n" +
            "2. The environment variable " + OpenClawPublisher.EnvironmentVariable + ", set where the monitoring runs; it can't be set here. Whoever can inspect that process, its service manager or its container (for example with docker inspect) may see it.\n" +
            "3. The plain text stored in OpenClaw.yaml.\n" +
            "Campertron reads it when the monitoring starts and to send a test notification when you ask for one, and never shows it.";

        protected override void Fill()
        {
            base.Fill();
            Server.Fill(Session.Value(Server.Key) as string ?? string.Empty);
            FillChoice(Mode, OfferedModes, Session.Value(Mode.Key));
            AgentId.Fill(Session.Value(AgentId.Key) as string ?? string.Empty);
            HooksPath.Fill(Session.Value(HooksPath.Key) as string ?? string.Empty);
            TimeoutSeconds.Fill(Session.Value(TimeoutSeconds.Key) is int Seconds ? Seconds.ToString(CultureInfo.InvariantCulture) : string.Empty);
        }

        protected override void Apply(SettingField Field)
        {
            if (Session.State != ConfigEditState.Editable || Session.Conflict != null)
            {
                return;
            }
            if (ReferenceEquals(Field, Mode))
            {
                if (Mode.Selected != null)
                {
                    Session.Set(Mode.Key, (OpenClawMode)Mode.Selected.Value);
                }
            }
            else if (ReferenceEquals(Field, TimeoutSeconds))
            {
                ApplySeconds(TimeoutSeconds, OpenClawEndpoint.MinTimeoutSeconds, OpenClawEndpoint.MaxTimeoutSeconds);
            }
            else
            {
                base.Apply(Field);
            }
        }
    }
}
