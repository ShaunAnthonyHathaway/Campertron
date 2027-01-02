namespace CampertronLibrary.function.Base
{
    // Where the token of a provider that sends "Authorization: Bearer <token>" comes from (v0.7.2's PR 3, D211,
    // business-rules-settings §56), written once for every such provider (its settings: BearerTokenConfig), in the SMTP
    // password's order (D66):
    //   1. File: tokenFile is written (any value, even none): that file's content (SecretFile, the one contract of every secret
    //      file);
    //   2. Environment: the provider's variable is set (even to nothing): its value;
    //   3. Settings: token in the settings file.
    // A provider whose token is optional (the webhook, v0.7.2's PR 5) sends without one only when none of the three is set up.
    // The first source that is configured is the source: one that can't be used is a typed problem of its own, never a reason to
    // use the next one or to send without the token. It is read only by the monitoring's start (or a test the user asks for,
    // ER-39), once. A token is printable ASCII without spaces, as it goes into a header. No message holds the token, a path, a
    // variable's value or a value of the settings file. ntfy's token (NtfyToken) is older and has its own rules: it is optional
    // and never in Ntfy.yaml.
    internal enum BearerTokenSource
    {
        File,
        Environment,
        Settings
    }

    internal enum BearerTokenProblem
    {
        // no source gives it
        Missing,
        // its file can't be used (BearerTokenResult.FileProblem says why)
        FileUnusable,
        EnvironmentEmpty,
        // the source gives something a header can't carry
        Invalid
    }

    // the names a provider's token has in its words: its settings file, its variable, what it is called ("hook token"), the
    // provider, and where the user finds it. Optional: without any source there is no token, and that is no problem
    internal sealed record BearerTokenNames(string FileName, string Variable, string Noun, string Provider, string Where, bool Optional = false)
    {
        // "OpenClaw hook token", "webhook token"
        internal string Whole => Noun.StartsWith(Provider, StringComparison.Ordinal) ? Noun : Provider + " " + Noun;
    }

    // the token of one resolution: its source and either the value or the problem; for an optional token that no source gives,
    // neither. ToString never shows the value
    internal sealed class BearerTokenResult
    {
        private BearerTokenResult(BearerTokenNames Names, BearerTokenSource Source, string? Value, BearerTokenProblem? Problem, SecretFileProblem? FileProblem)
        {
            this.Names = Names;
            this.Source = Source;
            this.Value = Value;
            this.Problem = Problem;
            this.FileProblem = FileProblem;
        }
        internal static BearerTokenResult Found(BearerTokenNames Names, BearerTokenSource Source, string Value) => new BearerTokenResult(Names, Source, Value, null, null);
        internal static BearerTokenResult None(BearerTokenNames Names) => new BearerTokenResult(Names, BearerTokenSource.Settings, null, null, null);
        internal static BearerTokenResult Failed(BearerTokenNames Names, BearerTokenSource Source, BearerTokenProblem Problem, SecretFileProblem? FileProblem = null) =>
            new BearerTokenResult(Names, Source, null, Problem, FileProblem);
        internal BearerTokenNames Names { get; }
        internal BearerTokenSource Source { get; }
        internal string? Value { get; }
        internal BearerTokenProblem? Problem { get; }
        internal SecretFileProblem? FileProblem { get; }
        internal bool Succeeded => Problem == null;
        public override string ToString() => $"{Names.Whole} {Source}: " + (Succeeded ? Value == null ? "none" : "found" : Problem + (FileProblem != null ? " " + FileProblem : string.Empty));
    }

    // a token that can't be used, when a send needs it; its message is BearerTokens.Describe's first line: fixed text, no value
    internal sealed class BearerTokenException : Exception
    {
        internal BearerTokenException(BearerTokenResult Result) : base(BearerTokens.Describe(Result)[0])
        {
            this.Result = Result;
        }
        internal BearerTokenResult Result { get; }
    }

    internal static class BearerTokens
    {
        internal const string FileKey = "tokenFile";
        internal const string Key = "token";

        // the process's environment; replaceable so tests can set and unset the variables without changing the process
        internal static Func<string, string?> GetEnvironment { get; set; } = Environment.GetEnvironmentVariable;

        // it goes into an HTTP header: printable ASCII without spaces (no control character, no line break)
        internal static bool IsValid(string? Value) => !string.IsNullOrEmpty(Value) && Value.All(C => C >= '!' && C <= '~');

        // which source applies, by precedence, without reading the file or the variable's value
        internal static BearerTokenSource SelectedSource(BearerTokenConfig Config)
        {
            if (Config.TokenFileWritten)
            {
                return BearerTokenSource.File;
            }
            return VariableIsSet(Config.TokenNames) ? BearerTokenSource.Environment : BearerTokenSource.Settings;
        }

        // whether the variable is set in this process, even to nothing, as yes or no only (ER-53)
        internal static bool VariableIsSet(BearerTokenNames Names) => GetEnvironment(Names.Variable) is not null;

        // the token from the source that applies, or that source's problem; never another source then
        internal static BearerTokenResult Resolve(BearerTokenConfig Config)
        {
            BearerTokenNames Names = Config.TokenNames;
            BearerTokenSource Source = SelectedSource(Config);
            string? Value;
            if (Source == BearerTokenSource.File)
            {
                if (SecretFile.Read(Config.TokenFile, out Value) is SecretFileProblem Unusable)
                {
                    return BearerTokenResult.Failed(Names, Source, BearerTokenProblem.FileUnusable, Unusable);
                }
            }
            else
            {
                Value = Source == BearerTokenSource.Environment ? GetEnvironment(Names.Variable) : Config.Token;
                if (string.IsNullOrEmpty(Value))
                {
                    if (Names.Optional && Source == BearerTokenSource.Settings)
                    {
                        return BearerTokenResult.None(Names);
                    }
                    return BearerTokenResult.Failed(Names, Source, Source == BearerTokenSource.Environment ? BearerTokenProblem.EnvironmentEmpty : BearerTokenProblem.Missing);
                }
            }
            return IsValid(Value) ? BearerTokenResult.Found(Names, Source, Value!) : BearerTokenResult.Failed(Names, Source, BearerTokenProblem.Invalid);
        }

        // the start of the monitoring or of a test: resolves the token once and keeps it for every send of these settings. A
        // problem is returned for the caller to say; nothing is kept then
        internal static BearerTokenResult ResolveOnce(BearerTokenConfig Config)
        {
            if (Config.ResolvedToken is BearerTokenResult Known)
            {
                return Known;
            }
            BearerTokenResult Result = Resolve(Config);
            if (Result.Succeeded)
            {
                Config.ResolvedToken = Result;
            }
            return Result;
        }

        // the token a send needs: the start's, or resolved now (once); null only for an optional one that no source gives. Throws
        // BearerTokenException, naming no value
        internal static string? ForSending(BearerTokenConfig Config)
        {
            BearerTokenResult Result = ResolveOnce(Config);
            return Result.Succeeded ? Result.Value : throw new BearerTokenException(Result);
        }

        // the values a failure's report hides: the resolved token and the one written in the settings file (nothing is read from
        // a file or the environment here)
        internal static IReadOnlyList<string> KnownSecrets(BearerTokenConfig? Config) =>
            new[] { Config?.ResolvedToken?.Value, Config?.Token }.Where(Value => !string.IsNullOrEmpty(Value)).Select(Value => Value!).Distinct().ToList();

        // forgets it, once nothing sends with these settings any more
        internal static void Drop(BearerTokenConfig? Config)
        {
            if (Config != null)
            {
                Config.ResolvedToken = null;
                Config.Token = null;
            }
        }

        // ---- the words ----

        // what to tell the operator: the problem (written after "Error: "), what to do, and the precedence. Key and variable
        // names only
        internal static List<string> Describe(BearerTokenResult Result)
        {
            BearerTokenNames Names = Result.Names;
            string TheFile = "the file that " + FileKey + " in " + Names.FileName + " names";
            string SaveText = "Save the " + Names.Noun + " alone in the file, as UTF-8 text without a byte-order mark (one line break at its end is allowed).";
            (string Problem, string Fix) = (Result.Problem, Result.FileProblem) switch
            {
                (BearerTokenProblem.Missing, _) => ("there is none.",
                    "Name a file that holds it in " + FileKey + " in " + Names.FileName + ", or set " + Names.Variable + ", or write it in " + Key + ". " + Names.Where),
                (BearerTokenProblem.EnvironmentEmpty, _) => (Names.Variable + " is set but empty.",
                    "Set it to the " + Names.Noun + ", or remove it to use " + Key + " in " + Names.FileName + "."),
                (BearerTokenProblem.Invalid, _) => (Result.Source switch
                {
                    BearerTokenSource.File => "what " + TheFile + " holds",
                    BearerTokenSource.Environment => "the value of " + Names.Variable,
                    _ => Key + " in " + Names.FileName
                } + " has a space, a line break or a character that is not printable ASCII, which a token sent in a header can't have.",
                    "Copy it again, whole and without anything else. " + Names.Where),
                (_, SecretFileProblem.PathEmpty) => (FileKey + " in " + Names.FileName + " is empty.",
                    "Write the absolute path of the file that holds it, or remove " + FileKey + "."),
                (_, SecretFileProblem.PathNotAbsolute) => (FileKey + " in " + Names.FileName + " is not an absolute path.",
                    "Write the file's full path: Campertron never reads it relative to another folder."),
                (_, SecretFileProblem.Missing) => (TheFile + " does not exist, or a folder on its path can't be read.",
                    "Create the file, or mount it into the container (a read-only bind mount or a Compose secret), or correct " + FileKey + "."),
                (_, SecretFileProblem.IsFolder) => (TheFile + " is a folder, not a file.", "Name the file itself in " + FileKey + "."),
                (_, SecretFileProblem.NotReadable) => (TheFile + " can't be read (its permissions do not allow it, or another program holds it).",
                    "Let the user that runs Campertron read it (in the container image, the user app, uid 1654), and preferably no one else."),
                (_, SecretFileProblem.Empty) => (TheFile + " is empty, or is not a regular file.", SaveText),
                (_, SecretFileProblem.TooLarge) => (TheFile + " is larger than " + SecretFile.MaxFileBytes.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " bytes.",
                    "Check that " + FileKey + " names the right file. " + SaveText),
                (_, SecretFileProblem.HasByteOrderMark) => (TheFile + " starts with a byte-order mark.", SaveText),
                (_, SecretFileProblem.NotUtf8) => (TheFile + " is not UTF-8 text.", SaveText),
                (_, SecretFileProblem.HasNul) => (TheFile + " holds a NUL character (it may be UTF-16 text).", SaveText),
                (_, SecretFileProblem.OnlyLineBreak) => (TheFile + " holds only a line break.", SaveText),
                (_, SecretFileProblem.HasLineBreak) => (TheFile + " holds more than one line: only one line break at its end is removed.", SaveText),
                _ => ("it is available.", string.Empty)
            };
            return new List<string>
            {
                "the " + Names.Whole + " can't be used: " + Problem,
                Fix,
                "Campertron never uses another source" + (Names.Optional ? ", and never sends without the token," : string.Empty) + " when the one configured can't be used (the order is " + FileKey + ", then " + Names.Variable + ", then " + Key + ")."
            };
        }
    }
}
