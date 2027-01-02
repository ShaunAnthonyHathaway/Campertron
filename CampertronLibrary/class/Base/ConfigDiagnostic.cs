//The diagnostics of Campertron's settings files (CampertronLibrary.function.Base.ConfigValidation, decision D41). They
//are independent of any presentation: a console, a log or a later GUI shows them as it likes. A diagnostic names the file
//(its name only, never its folder), the key and the list item it is about and the position, with a message built from
//fixed text, key names and numbers only: never a value of the file and never the message of an exception, so nothing of
//Email.yaml (the SMTP server, the user name, the password, the addresses) can reach one. The codes are stable and
//documented (business-rules.md §15).

internal enum ConfigFileKind
{
    General,
    Email,
    Search,
    //Ntfy.yaml (D67)
    Ntfy,
    //Web.yaml (D92): the web UI's own settings; never a search file
    Web,
    //Pushover.yaml (v0.7.1's PR 3): Pushover's settings, or a search an earlier version accepted under that name
    //(ConfigFiles.KindOf)
    Pushover,
    //OpenClaw.yaml (v0.7.2's PR 3): OpenClaw's settings, or likewise a search of that name
    OpenClaw,
    //Webhook.yaml (v0.7.2's PR 5): the webhook's settings, or likewise a search of that name
    Webhook
}

internal enum ConfigSeverity
{
    //a fact worth showing, nothing to fix (a disabled search, the test-only output type)
    Info,
    //Campertron uses the file, but probably not as intended
    Warning,
    //Campertron refuses the file (or, for Email.yaml in Email output, refuses to start the Email loop)
    Error
}

internal enum ConfigCode
{
    //the file as a whole
    FileMissing,
    FileTooLarge,
    TooManyEvents,
    TooDeep,
    TooManyAliases,
    NotUtf8,
    InvalidUtf8,
    Empty,
    Malformed,
    MultipleDocuments,
    NotAMapping,
    DuplicateKey,
    UnknownKey,
    //a value the loader can't read into its setting
    InvalidChoice,
    InvalidNumber,
    InvalidBoolean,
    InvalidDate,
    NotAList,
    NotAScalar,
    NotLoadable,
    //General.yaml
    TestOutput,
    RefreshIntervalInvalid,
    RefreshEveryStart,
    LastRefreshMissing,
    LastRefreshInFuture,
    //Email.yaml
    SmtpServerMissing,
    SmtpPortOutOfRange,
    SenderMissing,
    SenderInvalid,
    RecipientsMissing,
    RecipientInvalid,
    CredentialsMissing,
    //D71: an empty item of sendToAddressList (the GUI never writes one), and an address repeated in a later item (a warning)
    RecipientEmpty,
    RecipientDuplicate,
    //the SMTP password's source (D66): smtpPasswordFile written but empty, or not an absolute path; written and usable (a
    //fact); and smtpPassword set although smtpPasswordFile makes it unused
    PasswordFilePathEmpty,
    PasswordFilePathNotAbsolute,
    PasswordFileSet,
    PasswordNotUsed,
    //Ntfy.yaml (D67): ntfy off; the server, the topic, the tags, the timeout and the token file's form. A missing value is an
    //error while ntfy is enabled (or required), a warning otherwise; since D71 a value written but invalid is an error even
    //while ntfy is off. NtfyServerNotHttps is always a warning, NtfyDisabled and NtfyTokenFileSet are facts
    NtfyDisabled,
    NtfyServerMissing,
    NtfyServerInvalid,
    NtfyServerNotHttps,
    NtfyTopicMissing,
    NtfyTopicInvalid,
    NtfyTagInvalid,
    NtfyTagsTooLong,
    NtfyTimeoutOutOfRange,
    NtfyTokenFilePathEmpty,
    NtfyTokenFilePathNotAbsolute,
    NtfyTokenFileSet,
    //D71: an empty item of tags (the GUI never writes one)
    NtfyTagEmpty,
    //Pushover.yaml (v0.7.1's PR 3); Key says which credential. Pushover off, a credential this file does not give (a warning:
    //its environment variable may), one that is not in Pushover's form, its file's path, and one its file makes unused
    PushoverDisabled,
    PushoverCredentialMissing,
    PushoverCredentialInvalid,
    PushoverCredentialFilePathEmpty,
    PushoverCredentialFilePathNotAbsolute,
    PushoverCredentialFileSet,
    PushoverCredentialNotUsed,
    //Pushover.yaml is a search file, so Pushover can't be set up (ConfigFiles.KindOf)
    //outputTo: Notifications without a provider that is turned on
    NoProviderEnabled,
    //OpenClaw.yaml (v0.7.2's PR 3): OpenClaw off; the server, the hooks' path, the agent and the time limit. A missing server is an
    //error while OpenClaw is on, a warning otherwise; a value written but invalid always is an error
    OpenClawDisabled,
    OpenClawServerMissing,
    OpenClawServerInvalid,
    OpenClawServerNotHttps,
    OpenClawHooksPathInvalid,
    OpenClawAgentInvalid,
    OpenClawTimeoutOutOfRange,
    //the time limit is shorter than OpenClaw may need to accept a notification
    OpenClawTimeoutShort,
    //Webhook.yaml (v0.7.2's PR 5): the webhook off; its address and the time limit, judged as OpenClaw.yaml's are
    WebhookDisabled,
    WebhookUrlMissing,
    WebhookUrlInvalid,
    WebhookUrlNotHttps,
    WebhookTimeoutOutOfRange,
    //a bearer token's setting (BearerTokens): none in the file (a warning: its environment variable may give it), one a header can't
    //carry, its file's path, and one its file makes unused
    BearerTokenMissing,
    BearerTokenInvalid,
    BearerTokenFilePathEmpty,
    BearerTokenFilePathNotAbsolute,
    BearerTokenFileSet,
    BearerTokenNotUsed,
    //Web.yaml (D92): an item of allowedHosts that is empty or no host name or IP address, and an item of trustedProxies
    //that is empty or no IP address or network (address/prefix length)
    WebHostEmpty,
    WebHostInvalid,
    WebProxyEmpty,
    WebProxyInvalid,
    //a search file
    SearchDisabled,
    DisplayNameMissing,
    CampgroundIdMissing,
    CampgroundIdNotNumeric,
    TotalHumansMissing,
    SearchValueNegative,
    SearchValueZero,
    SearchWindowOutOfRange,
    SearchBeyondTwelveMonths,
    SearchDatesMissing,
    SearchDatesTooFew,
    SearchDatesExtra,
    DateInvalid,
    DateNotIso,
    DatesEqual,
    DatesReversed,
    DateInPast,
    NoWeekdays,
    ConsecutiveDaysBelowOne,
    ListItemNull,
    ListItemEmpty,
    //filterMatching is not written Exact or Contains (empty, a number, padded, a combination) or appears twice (D51)
    FilterMatchingInvalid,
    //the settings folder
    NoSearchFiles,
    NoEnabledSearch,
    //the unattended monitoring's start (D73, ConfigValidation.MonitoringSearchErrors): no search to check (D64), or a search
    //file it refuses
    MonitoringNoSearch,
    MonitoringSearchRefused
}

internal sealed class ConfigDiagnostic
{
    internal ConfigDiagnostic(ConfigCode Code, ConfigSeverity Severity, ConfigFileKind FileKind, string FileName, string? Key, int? Index, int Line, int Column, string Message)
    {
        this.Code = Code;
        this.Severity = Severity;
        this.FileKind = FileKind;
        this.FileName = FileName;
        this.Key = Key;
        this.Index = Index;
        this.Line = Line;
        this.Column = Column;
        this.Message = Message;
    }
    internal ConfigCode Code { get; }
    internal ConfigSeverity Severity { get; }
    internal ConfigFileKind FileKind { get; }
    //the file's name, without its folder
    internal string FileName { get; }
    //the top-level key (camelCase, as written in the file), if the diagnostic is about one
    internal string? Key { get; }
    //the 0-based item of a list setting, if the diagnostic is about one
    internal int? Index { get; }
    //1-based; 0 when the diagnostic has no position
    internal int Line { get; }
    internal int Column { get; }
    //fixed text, key names and numbers only
    internal string Message { get; }
    public override string ToString() =>
        $"{Severity} {Code} {FileName}" + (Key != null ? " " + Key + (Index != null ? $"[{Index}]" : "") : "") +
        (Line > 0 ? $" (line {Line}, column {Column})" : "") + ": " + Message;
}
