using System.Security.Cryptography;

namespace CampertronLibrary.function.Transfer.Files
{
    // why a settings package's file can't be read or written where the user named it (v0.4.0's phase 17, D136)
    internal enum TransferFileProblem
    {
        PathEmpty,
        PathInvalid,
        NamesAFolder,
        FolderMissing,
        InSettingsFolder,
        NotARegularFile,
        Exists,
        Missing,
        NotWritten,
        NotVerified,
        // the package's own refusal of the bytes (too large, unreadable, not a package): its TransferWording sentence
        Package
    }

    // A refusal of a package file's path or of its read or write: its kind and one fixed sentence. The sentence names nothing:
    // no path, no file name, no value and never the system's message (v0.4.0-settings-transfer.md §Logging and redaction)
    internal sealed class TransferFileFailure
    {
        internal TransferFileFailure(TransferFileProblem Problem, string Message)
        {
            this.Problem = Problem;
            this.Message = Message;
        }
        internal TransferFileProblem Problem { get; }
        internal string Message { get; }
        public override string ToString() => Problem + ": " + Message;
    }

    // The fixed sentences of a package file's path, read and write, shared by every adapter that reads or writes a package at
    // a path (the interactive console's typed path; v0.4.0's phase 17, D136)
    internal static class TransferFileWording
    {
        internal static TransferFileFailure Failure(TransferFileProblem Problem) => new TransferFileFailure(Problem, Problem switch
        {
            TransferFileProblem.PathEmpty => "Type the path of the settings package's file.",
            TransferFileProblem.PathInvalid => "That path can't be used: it holds characters a path can't have.",
            TransferFileProblem.NamesAFolder => "That path names a folder, not a file.",
            TransferFileProblem.FolderMissing => "The folder of that path does not exist, and Campertron creates no folder for a settings package.",
            TransferFileProblem.InSettingsFolder => "A settings package is never written into the settings folder or a folder inside it: choose a place outside it, such as another folder or a USB drive.",
            TransferFileProblem.NotARegularFile => "That path names something that is not a regular file (a link, for example), so Campertron does not write over it.",
            TransferFileProblem.Exists => "A file already exists at that path.",
            TransferFileProblem.Missing => "There is no file at that path.",
            TransferFileProblem.NotWritten => "The settings package could not be written there (the folder may not be writable, or the disk may be full); nothing was written.",
            TransferFileProblem.NotVerified => "The settings package did not read back exactly as it was made, so it was not kept; nothing was written.",
            _ => throw new ArgumentException("A package's own refusal has its own sentence.", nameof(Problem))
        });

        internal static TransferFileFailure Package(TransferFailure Refused) => new TransferFileFailure(TransferFileProblem.Package, Refused.Message);
    }

    // A settings package's file at a path the user typed (v0.4.0's phase 17, D136; v0.4.0-settings-transfer.md §Console adapter,
    // §Cross-platform paths): the one place a package's bytes reach a disk or come from one, so no adapter opens, creates, moves
    // or deletes a package's file itself. The package's own namespace still writes nothing (ER-46); this one writes a package's
    // file only, never a settings, search or secret file, a backup or a lock, and never inside the settings folder.
    //  - A path is the user's, made full by .NET's own rule (Path.GetFullPath: a relative path is the current folder's); no "~"
    //    or variable is expanded, and a path with a control character is refused. Its folder must exist: none is created.
    //  - Writing: never into the settings folder or a folder inside it, also through a link (each path is compared as typed and
    //    with its links resolved, ignoring case where the platform's names do); never over a link, a folder or anything that is
    //    not a regular file; over an existing file only when the caller says the user confirmed it (Replace), else refused. The
    //    bytes go to a new temporary file of Campertron's beside it, created for its owner only (0600 on Linux and macOS, at its
    //    creation; Windows gives it the folder's own rules), flushed to disk and read back, and the caller's check of the bytes
    //    read (Verify: the shared reader's) must accept them before the file takes the name, by a rename: a reader never sees a
    //    part of a package, and a failure leaves the name as it was. The file is then read again and must hold exactly the bytes.
    //    A temporary file is removed whenever it was not moved into place.
    //  - Reading: a file of 1 byte to the package limit, judged by its length before it is opened (a folder, an empty file, a
    //    device or a pipe, which report no length, are never opened), then read through the reader's own bounded read.
    // Every refusal is TransferFileWording's: no path, no name, no system message.
    internal static class TransferPackageFile
    {
        // The suggested name of a settings package's file (v0.4.0's phase 19, D139; settled by D138 for the desktop GUI's save
        // dialog): the one place it is written, so every host that suggests a name suggests this one (the desktop GUI's save
        // dialog, the web UI's download). A suggestion only: a package is recognized by its content, never by its name or
        // extension, and a package of any name is read by the same rules. A field, not a constant, so that no adapter's code
        // holds a copy of the text
        internal static readonly string SuggestedFileName = "Campertron settings.json";

        internal const string TemporaryPrefix = ".campertron-package-";
        internal const string TemporarySuffix = ".tmp";
        private const UnixFileMode OwnerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        private const int MaxLinkHops = 40;

        // the steps of a write, for the tests' failure injection; does nothing in production
        internal static Action<string> Step = Name => { };

        private static StringComparison NameComparison => OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        // ---- paths ----

        // a typed path made full, or its refusal
        private static string? Full(string? Typed, out TransferFileFailure? Failure)
        {
            Failure = null;
            if (string.IsNullOrWhiteSpace(Typed))
            {
                Failure = TransferFileWording.Failure(TransferFileProblem.PathEmpty);
                return null;
            }
            if (Typed.Any(char.IsControl))
            {
                Failure = TransferFileWording.Failure(TransferFileProblem.PathInvalid);
                return null;
            }
            try
            {
                string FullPath = Path.GetFullPath(Typed);
                if (Path.EndsInDirectorySeparator(Typed) || Path.EndsInDirectorySeparator(FullPath) || Path.GetFileName(FullPath) is "" or "." or "..")
                {
                    Failure = TransferFileWording.Failure(TransferFileProblem.NamesAFolder);
                    return null;
                }
                return FullPath;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException || ex is System.Security.SecurityException)
            {
                Failure = TransferFileWording.Failure(TransferFileProblem.PathInvalid);
                return null;
            }
        }

        // Where a package may be written: the full path, whether a regular file is there now (the caller asks before it is
        // replaced), or the refusal. SettingsFolder: the settings folder the package's files come from, never written into
        internal static TransferFileFailure? CheckDestination(string? Typed, string SettingsFolder, out string FullPath, out bool Exists)
        {
            ArgumentNullException.ThrowIfNull(SettingsFolder);
            FullPath = string.Empty;
            Exists = false;
            string? Path_ = Full(Typed, out TransferFileFailure? Failure);
            if (Path_ == null)
            {
                return Failure;
            }
            Failure = Destination(Path_, SettingsFolder, out Exists);
            if (Failure == null)
            {
                FullPath = Path_;
            }
            return Failure;
        }

        private static TransferFileFailure? Destination(string FullPath, string SettingsFolder, out bool Exists)
        {
            Exists = false;
            try
            {
                string? Folder = Path.GetDirectoryName(FullPath);
                if (Folder == null)
                {
                    return TransferFileWording.Failure(TransferFileProblem.NamesAFolder);
                }
                if (!Directory.Exists(Folder))
                {
                    return TransferFileWording.Failure(TransferFileProblem.FolderMissing);
                }
                if (IsInside(Folder, SettingsFolder))
                {
                    return TransferFileWording.Failure(TransferFileProblem.InSettingsFolder);
                }
                if (Directory.Exists(FullPath))
                {
                    return TransferFileWording.Failure(TransferFileProblem.NamesAFolder);
                }
                var Info = new FileInfo(FullPath);
                if (Info.LinkTarget != null)
                {
                    return TransferFileWording.Failure(TransferFileProblem.NotARegularFile);
                }
                if (Info.Exists && (Info.Attributes & (FileAttributes.Device | FileAttributes.ReparsePoint | FileAttributes.Directory)) != 0)
                {
                    return TransferFileWording.Failure(TransferFileProblem.NotARegularFile);
                }
                Exists = Info.Exists;
                return null;
            }
            catch (Exception ex) when (IsFileSystemFailure(ex))
            {
                return TransferFileWording.Failure(TransferFileProblem.PathInvalid);
            }
        }

        // Where a package is read from: the full path of a file that is there, or the refusal
        internal static TransferFileFailure? CheckSource(string? Typed, out string FullPath)
        {
            FullPath = string.Empty;
            string? Path_ = Full(Typed, out TransferFileFailure? Failure);
            if (Path_ == null)
            {
                return Failure;
            }
            try
            {
                if (Directory.Exists(Path_))
                {
                    return TransferFileWording.Failure(TransferFileProblem.NamesAFolder);
                }
                if (!File.Exists(Path_))
                {
                    return TransferFileWording.Failure(TransferFileProblem.Missing);
                }
            }
            catch (Exception ex) when (IsFileSystemFailure(ex))
            {
                return TransferFileWording.Failure(TransferFileProblem.PathInvalid);
            }
            FullPath = Path_;
            return null;
        }

        // whether Folder is Settings or a folder inside it, as typed and with the links of both resolved
        internal static bool IsInside(string Folder, string Settings)
        {
            string A = Trimmed(Path.GetFullPath(Folder));
            string B = Trimmed(Path.GetFullPath(Settings));
            if (Within(A, B))
            {
                return true;
            }
            int Hops = 0;
            return Within(Resolved(A, ref Hops), Resolved(B, ref Hops));
        }

        private static string Trimmed(string FullPath) => Path.TrimEndingDirectorySeparator(FullPath);

        private static bool Within(string Child, string Parent)
        {
            if (string.Equals(Child, Parent, NameComparison))
            {
                return true;
            }
            string Prefix = Parent.EndsWith(Path.DirectorySeparatorChar) ? Parent : Parent + Path.DirectorySeparatorChar;
            return Child.StartsWith(Prefix, NameComparison);
        }

        // a full path with every link among its parts resolved (as far as MaxLinkHops goes; a part that does not exist ends it)
        private static string Resolved(string FullPath, ref int Hops)
        {
            string Root = Path.GetPathRoot(FullPath) ?? string.Empty;
            string[] Parts = FullPath.Substring(Root.Length).Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries);
            string Current = Root;
            for (int At = 0; At < Parts.Length; At++)
            {
                string Next = Path.Join(Current, Parts[At]);
                FileSystemInfo Info = Directory.Exists(Next) ? new DirectoryInfo(Next) : new FileInfo(Next);
                if (!Info.Exists && Info.LinkTarget == null)
                {
                    //nothing more to resolve: the rest as it is
                    return Trimmed(Path.Join(new[] { Next }.Concat(Parts.Skip(At + 1)).ToArray()));
                }
                if (Info.LinkTarget != null && Hops < MaxLinkHops)
                {
                    Hops++;
                    FileSystemInfo? Target = Info.ResolveLinkTarget(returnFinalTarget: true);
                    if (Target != null)
                    {
                        Next = Resolved(Trimmed(Path.GetFullPath(Target.FullName)), ref Hops);
                    }
                }
                Current = Next;
            }
            return Trimmed(Current);
        }

        // ---- writing ----

        // The bytes as the package's file at FullPath (checked again here as CheckDestination checks it), through a new
        // owner-only temporary file beside it that Verify must accept, read back, before it takes the name; Replace: an
        // existing regular file there may be replaced (the user confirmed it), else an existing name refuses. Null when the
        // file holds exactly the bytes
        internal static TransferFileFailure? Write(string FullPath, byte[] Bytes, bool Replace, string SettingsFolder, Func<byte[], bool> Verify)
        {
            ArgumentNullException.ThrowIfNull(FullPath);
            ArgumentNullException.ThrowIfNull(Bytes);
            ArgumentNullException.ThrowIfNull(Verify);
            if (!Path.IsPathFullyQualified(FullPath))
            {
                return TransferFileWording.Failure(TransferFileProblem.PathInvalid);
            }
            if (Destination(FullPath, SettingsFolder, out bool Exists) is TransferFileFailure Refused)
            {
                return Refused;
            }
            if (Exists && !Replace)
            {
                return TransferFileWording.Failure(TransferFileProblem.Exists);
            }
            string Temporary = Path.Join(Path.GetDirectoryName(FullPath)!, TemporaryPrefix + RandomNumberGenerator.GetHexString(16, lowercase: true) + TemporarySuffix);
            bool Created = false;
            bool Moved = false;
            try
            {
                Step("create");
                var Options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
                if (!OperatingSystem.IsWindows())
                {
                    Options.UnixCreateMode = OwnerOnly;
                }
                using (var Stream = new FileStream(Temporary, Options))
                {
                    Created = true;
                    if (!OperatingSystem.IsWindows())
                    {
                        //exactly 0600, whatever the umask took from it
                        File.SetUnixFileMode(Stream.SafeFileHandle, OwnerOnly);
                    }
                    Step("write");
                    Stream.Write(Bytes);
                    Stream.Flush(flushToDisk: true);
                }
                Step("verify");
                byte[] Back = File.ReadAllBytes(Temporary);
                if (!Back.AsSpan().SequenceEqual(Bytes) || !Verify(Back))
                {
                    return TransferFileWording.Failure(TransferFileProblem.NotVerified);
                }
                // the name as it is now: a file that appeared since the check, or a link, refuses as before
                if (Destination(FullPath, SettingsFolder, out bool ExistsNow) is TransferFileFailure Changed)
                {
                    return Changed;
                }
                if (ExistsNow && !Replace)
                {
                    return TransferFileWording.Failure(TransferFileProblem.Exists);
                }
                Step("move");
                File.Move(Temporary, FullPath, overwrite: Replace);
                Moved = true;
                Step("read-back");
                byte[] Placed = File.ReadAllBytes(FullPath);
                if (!SHA256.HashData(Placed).AsSpan().SequenceEqual(SHA256.HashData(Bytes)))
                {
                    return TransferFileWording.Failure(TransferFileProblem.NotVerified);
                }
                return null;
            }
            catch (IOException) when (!Moved && !Replace && Created && File.Exists(FullPath))
            {
                //the name was taken between the check and the move (File.Move refuses an existing name)
                return TransferFileWording.Failure(TransferFileProblem.Exists);
            }
            catch (Exception ex) when (IsFileSystemFailure(ex))
            {
                return TransferFileWording.Failure(TransferFileProblem.NotWritten);
            }
            finally
            {
                if (Created && !Moved)
                {
                    try
                    {
                        File.Delete(Temporary);
                    }
                    catch (Exception ex) when (IsFileSystemFailure(ex))
                    {
                        //it stays, under its own name (".campertron-package-….tmp"), owner-only
                    }
                }
            }
        }

        // ---- reading ----

        // The bytes of the package's file at FullPath, at most the package limit: its length is judged before it is opened
        // (none: an empty file, a device or a pipe; above the limit: too large), then the reader's bounded read. Null and the
        // refusal otherwise
        internal static byte[]? Read(string FullPath, out TransferFileFailure? Failure)
        {
            ArgumentNullException.ThrowIfNull(FullPath);
            Failure = null;
            try
            {
                if (Directory.Exists(FullPath))
                {
                    Failure = TransferFileWording.Failure(TransferFileProblem.NamesAFolder);
                    return null;
                }
                var Info = new FileInfo(FullPath);
                if (!Info.Exists)
                {
                    Failure = TransferFileWording.Failure(TransferFileProblem.Missing);
                    return null;
                }
                if (Info.Length == 0)
                {
                    Failure = TransferFileWording.Package(TransferWording.Package(TransferProblem.NotAPackage));
                    return null;
                }
                if (Info.Length > TransferFormat.MaxPackageBytes)
                {
                    Failure = TransferFileWording.Package(TransferWording.Package(TransferProblem.TooLarge));
                    return null;
                }
                using var Stream = new FileStream(FullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                byte[]? Bytes = TransferPackageReader.ReadBounded(Stream, out TransferFailure? Refused);
                if (Bytes == null)
                {
                    Failure = TransferFileWording.Package(Refused!);
                }
                return Bytes;
            }
            catch (Exception ex) when (IsFileSystemFailure(ex))
            {
                Failure = TransferFileWording.Package(TransferWording.Package(TransferProblem.Unreadable));
                return null;
            }
        }

        private static bool IsFileSystemFailure(Exception ex) =>
            ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException || ex is ArgumentException || ex is System.Security.SecurityException;
    }
}
