namespace CampertronLibrary.function.Base
{
    // Where Pushover's two credentials come from (v0.7.1's PR 3, D202, business-rules-settings §53): the API token of the
    // user's own Pushover application and their user (or group) key. Both are required, so each follows the SMTP password's
    // rule (D66, SmtpPassword), in this order of precedence:
    //   1. File: Pushover.yaml's appTokenFile or userKeyFile is written (any value, even none): that file's content
    //      (SecretFile, the one contract of every secret file);
    //   2. Environment: CAMPERTRON_PUSHOVER_TOKEN or CAMPERTRON_PUSHOVER_USER is set (even to nothing): its value;
    //   3. PushoverYaml: Pushover.yaml's appToken or userKey.
    // A source that is configured but can't be used is a typed problem of that source, never a reason to use the next one, and
    // one credential never stands in for the other. They are read only by the monitoring's start (or a test the user asks
    // for, ER-39), once. Both have Pushover's documented form, 30 letters and digits, and are told apart only by Pushover. No
    // message holds a credential, a path, a variable's value or a value of Pushover.yaml. Campertron brings no token of its
    // own: Pushover wants every user of a distributed program to register their own application.
    internal enum PushoverCredential
    {
        AppToken,
        UserKey
    }

    internal enum PushoverCredentialSource
    {
        File,
        Environment,
        PushoverYaml
    }

    internal enum PushoverCredentialProblem
    {
        // no source gives it
        Missing,
        // its file can't be used (PushoverCredentialResult.FileProblem says why)
        FileUnusable,
        EnvironmentEmpty,
        // the source gives something that is not in Pushover's form
        Invalid
    }

    // one credential of one resolution: its source and either the value or the problem. ToString never shows the value
    internal sealed class PushoverCredentialResult
    {
        private PushoverCredentialResult(PushoverCredential Credential, PushoverCredentialSource Source, string? Value, PushoverCredentialProblem? Problem, SecretFileProblem? FileProblem)
        {
            this.Credential = Credential;
            this.Source = Source;
            this.Value = Value;
            this.Problem = Problem;
            this.FileProblem = FileProblem;
        }
        internal static PushoverCredentialResult Found(PushoverCredential Credential, PushoverCredentialSource Source, string Value) =>
            new PushoverCredentialResult(Credential, Source, Value, null, null);
        internal static PushoverCredentialResult Failed(PushoverCredential Credential, PushoverCredentialSource Source, PushoverCredentialProblem Problem, SecretFileProblem? FileProblem = null) =>
            new PushoverCredentialResult(Credential, Source, null, Problem, FileProblem);
        internal PushoverCredential Credential { get; }
        internal PushoverCredentialSource Source { get; }
        internal string? Value { get; }
        internal PushoverCredentialProblem? Problem { get; }
        internal SecretFileProblem? FileProblem { get; }
        internal bool Succeeded => Problem == null;
        public override string ToString() => $"Pushover {Credential} {Source}: " + (Succeeded ? "found" : Problem + (FileProblem != null ? " " + FileProblem : string.Empty));
    }

    // a credential that can't be used, when a send needs it; its message is PushoverCredentials.Describe's first line: fixed
    // text, no value
    internal sealed class PushoverCredentialException : Exception
    {
        internal PushoverCredentialException(PushoverCredentialResult Result) : base(PushoverCredentials.Describe(Result)[0])
        {
            this.Result = Result;
        }
        internal PushoverCredentialResult Result { get; }
    }

    internal static class PushoverCredentials
    {
        internal const string AppTokenVariable = "CAMPERTRON_PUSHOVER_TOKEN";
        internal const string UserKeyVariable = "CAMPERTRON_PUSHOVER_USER";
        // https://pushover.net/api: the application's token, and user and group keys alike
        internal const int Length = 30;
        internal static readonly IReadOnlyList<PushoverCredential> All = new[] { PushoverCredential.AppToken, PushoverCredential.UserKey };

        // the process's environment; replaceable so tests can set and unset the variables without changing the process
        internal static Func<string, string?> GetEnvironment { get; set; } = Environment.GetEnvironmentVariable;

        internal static string Variable(PushoverCredential Credential) => Credential == PushoverCredential.AppToken ? AppTokenVariable : UserKeyVariable;
        // the credential's keys in Pushover.yaml: the plain text and its file
        internal static string Key(PushoverCredential Credential) => Credential == PushoverCredential.AppToken ? "appToken" : "userKey";
        internal static string FileKey(PushoverCredential Credential) => Key(Credential) + "File";
        // its name in a sentence, with and without Pushover's
        internal static string Words(PushoverCredential Credential) => "the Pushover " + Noun(Credential);
        internal static string Noun(PushoverCredential Credential) => Credential == PushoverCredential.AppToken ? "application token" : "user key";

        internal static string? Plain(PushoverConfig Pushover, PushoverCredential Credential) => Credential == PushoverCredential.AppToken ? Pushover.AppToken : Pushover.UserKey;
        internal static string? FilePath(PushoverConfig Pushover, PushoverCredential Credential) => Credential == PushoverCredential.AppToken ? Pushover.AppTokenFile : Pushover.UserKeyFile;
        internal static bool FileWritten(PushoverConfig Pushover, PushoverCredential Credential) =>
            Credential == PushoverCredential.AppToken ? Pushover.AppTokenFileWritten : Pushover.UserKeyFileWritten;

        // Pushover's form of both: 30 letters and digits (ASCII), upper and lower case told apart
        internal static bool IsValid(string? Value) => Value?.Length == Length && Value.All(char.IsAsciiLetterOrDigit);

        // which source applies, by precedence, without reading the file or the variable's value
        internal static PushoverCredentialSource SelectedSource(PushoverConfig Pushover, PushoverCredential Credential)
        {
            if (FileWritten(Pushover, Credential))
            {
                return PushoverCredentialSource.File;
            }
            return VariableIsSet(Credential) ? PushoverCredentialSource.Environment : PushoverCredentialSource.PushoverYaml;
        }

        // whether the credential's variable is set in this process, even to nothing, as yes or no only (ER-53)
        internal static bool VariableIsSet(PushoverCredential Credential) => GetEnvironment(Variable(Credential)) is not null;

        // the credential from the source that applies, or that source's problem; never another source then
        internal static PushoverCredentialResult Resolve(PushoverConfig Pushover, PushoverCredential Credential)
        {
            PushoverCredentialSource Source = SelectedSource(Pushover, Credential);
            string? Value;
            if (Source == PushoverCredentialSource.File)
            {
                if (SecretFile.Read(FilePath(Pushover, Credential), out Value) is SecretFileProblem Unusable)
                {
                    return PushoverCredentialResult.Failed(Credential, Source, PushoverCredentialProblem.FileUnusable, Unusable);
                }
            }
            else
            {
                Value = Source == PushoverCredentialSource.Environment ? GetEnvironment(Variable(Credential)) : Plain(Pushover, Credential);
                if (string.IsNullOrEmpty(Value))
                {
                    return PushoverCredentialResult.Failed(Credential, Source,
                        Source == PushoverCredentialSource.Environment ? PushoverCredentialProblem.EnvironmentEmpty : PushoverCredentialProblem.Missing);
                }
            }
            return IsValid(Value)
                ? PushoverCredentialResult.Found(Credential, Source, Value!)
                : PushoverCredentialResult.Failed(Credential, Source, PushoverCredentialProblem.Invalid);
        }

        // the start of the monitoring or of a test: resolves a credential once and keeps it for every send of these settings. A
        // problem is returned for the caller to say; nothing is kept then
        internal static PushoverCredentialResult ResolveOnce(PushoverConfig Pushover, PushoverCredential Credential)
        {
            if (Resolved(Pushover, Credential) is PushoverCredentialResult Known)
            {
                return Known;
            }
            PushoverCredentialResult Result = Resolve(Pushover, Credential);
            if (Result.Succeeded)
            {
                if (Credential == PushoverCredential.AppToken)
                {
                    Pushover.ResolvedAppToken = Result;
                }
                else
                {
                    Pushover.ResolvedUserKey = Result;
                }
            }
            return Result;
        }

        // the first credential that can't be used, or null when both can: both resolved once and kept
        internal static PushoverCredentialResult? Problem(PushoverConfig Pushover) =>
            All.Select(Credential => ResolveOnce(Pushover, Credential)).FirstOrDefault(Result => !Result.Succeeded);

        // a credential a send needs: the start's, or resolved now (once). Throws PushoverCredentialException, naming no value
        internal static string ForSending(PushoverConfig Pushover, PushoverCredential Credential)
        {
            PushoverCredentialResult Result = ResolveOnce(Pushover, Credential);
            return Result.Succeeded ? Result.Value! : throw new PushoverCredentialException(Result);
        }

        private static PushoverCredentialResult? Resolved(PushoverConfig Pushover, PushoverCredential Credential) =>
            Credential == PushoverCredential.AppToken ? Pushover.ResolvedAppToken : Pushover.ResolvedUserKey;

        // the values a failure's report hides: the resolved credentials and those written in Pushover.yaml (nothing is read
        // from a file or the environment here)
        internal static IReadOnlyList<string> KnownSecrets(PushoverConfig? Pushover) => Pushover == null
            ? Array.Empty<string>()
            : All.SelectMany(Credential => new[] { Resolved(Pushover, Credential)?.Value, Plain(Pushover, Credential) })
                .Where(Value => !string.IsNullOrEmpty(Value)).Select(Value => Value!).Distinct().ToList();

        // forgets both, once nothing sends with these settings any more
        internal static void Drop(PushoverConfig? Pushover)
        {
            if (Pushover != null)
            {
                Pushover.ResolvedAppToken = null;
                Pushover.ResolvedUserKey = null;
                Pushover.AppToken = null;
                Pushover.UserKey = null;
            }
        }

        // ---- the words ----

        // what to tell the operator: the problem (written after "Error: "), what to do, and the precedence. Key and variable
        // names only
        internal static List<string> Describe(PushoverCredentialResult Result)
        {
            string Key = PushoverCredentials.Key(Result.Credential);
            string FileKey = PushoverCredentials.FileKey(Result.Credential);
            string Variable = PushoverCredentials.Variable(Result.Credential);
            string Noun = PushoverCredentials.Noun(Result.Credential);
            string TheFile = "the file that " + FileKey + " in " + ConfigFiles.PushoverFileName + " names";
            string SaveText = "Save the " + Noun + " alone in the file, as UTF-8 text without a byte-order mark (one line break at its end is allowed).";
            string Form = Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + " letters and digits";
            string Where = Result.Credential == PushoverCredential.AppToken
                ? "Pushover shows it where you registered your application there."
                : "Pushover shows it on its dashboard when you are signed in.";
            (string Problem, string Fix) = (Result.Problem, Result.FileProblem) switch
            {
                (PushoverCredentialProblem.Missing, _) => ("there is none.",
                    "Write it in " + Key + " in " + ConfigFiles.PushoverFileName + ", or name a file that holds it in " + FileKey + ", or set " + Variable + ". " + Where),
                (PushoverCredentialProblem.EnvironmentEmpty, _) => (Variable + " is set but empty.",
                    "Set it to the " + Noun + ", or remove it to use " + Key + " in " + ConfigFiles.PushoverFileName + "."),
                (PushoverCredentialProblem.Invalid, _) => (Result.Source switch
                {
                    PushoverCredentialSource.File => "what " + TheFile + " holds",
                    PushoverCredentialSource.Environment => "the value of " + Variable,
                    _ => Key + " in " + ConfigFiles.PushoverFileName
                } + " is not " + Form + ", as Pushover's are.", "Copy it again, whole and without anything else. " + Where),
                (_, SecretFileProblem.PathEmpty) => (FileKey + " in " + ConfigFiles.PushoverFileName + " is empty.",
                    "Write the absolute path of the file that holds it, or remove " + FileKey + "."),
                (_, SecretFileProblem.PathNotAbsolute) => (FileKey + " in " + ConfigFiles.PushoverFileName + " is not an absolute path.",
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
                Words(Result.Credential) + " can't be used: " + Problem,
                Fix,
                "Campertron never uses another source when the one configured can't be used (the order is " + FileKey + ", then " + Variable + ", then " + Key + ")."
            };
        }
    }
}
