namespace CampertronLibrary.function.Base
{
    // What a form says when a settings or search file could not be read or written (open question #65, D162).
    //
    // The safe writer's own sentences (ConfigFileReplace.Own) name the file and the problem, never a path or a value: they
    // are passed on as they are. An error the operating system raised while the writer worked is the runtime's own text
    // ("Access to the path '/…/General.yaml.<32 hex digits>.tmp' is denied.", "No space left on device : '/…'"): it names the
    // file's whole path, a linked file's target outside the settings folder and the temporary file's name included, which
    // no form shows (the web UI's pages show no path, exception text or server text, business-rules-settings §31). It is
    // said in fixed words by its kind, with the file's name only; the kinds are few and stay as they are. Nothing here
    // reads a file, a setting or the environment.
    internal static class SettingsFileError
    {
        internal enum Kind
        {
            AccessDenied,
            NotFound,
            PathTooLong,
            NoSpace,
            InUse,
            Other
        }

        // Windows: ERROR_SHARING_VIOLATION, ERROR_LOCK_VIOLATION; ERROR_HANDLE_DISK_FULL, ERROR_DISK_FULL, ERROR_DISK_QUOTA_EXCEEDED
        private static readonly int[] WindowsInUse = { 32, 33 };
        private static readonly int[] WindowsNoSpace = { 39, 112, 1295 };
        // Linux and macOS: ENOSPC (28 on both); EDQUOT (122 on Linux, 69 on macOS)
        private const int NoSpaceErrno = 28;
        private const int LinuxQuotaErrno = 122;
        private const int MacQuotaErrno = 69;

        internal static string InWords(Exception Error, string FileName) =>
            ConfigFileReplace.IsOwnWords(Error) ? Error.Message : Words(Classify(Error, OperatingSystem.IsWindows(), OperatingSystem.IsMacOS()), FileName);

        // The kind of an operating system's error, from the exception's type and, for a plain IOException, the system's
        // error number (.NET keeps it in HResult: on Windows the Win32 code in the low 16 bits of 0x8007xxxx, elsewhere
        // the errno itself). Never from the message, whose text is the runtime's.
        internal static Kind Classify(Exception Error, bool Windows, bool MacOS)
        {
            switch (Error)
            {
                case UnauthorizedAccessException:
                    return Kind.AccessDenied;
                case FileNotFoundException:
                case DirectoryNotFoundException:
                case DriveNotFoundException:
                    return Kind.NotFound;
                case PathTooLongException:
                    return Kind.PathTooLong;
                case IOException:
                    int Code = Error.HResult;
                    if (Windows)
                    {
                        if ((Code & unchecked((int)0xFFFF0000)) != unchecked((int)0x80070000))
                        {
                            return Kind.Other;
                        }
                        int Win32 = Code & 0xFFFF;
                        return Array.IndexOf(WindowsNoSpace, Win32) >= 0 ? Kind.NoSpace : Array.IndexOf(WindowsInUse, Win32) >= 0 ? Kind.InUse : Kind.Other;
                    }
                    return Code == NoSpaceErrno || Code == (MacOS ? MacQuotaErrno : LinuxQuotaErrno) ? Kind.NoSpace : Kind.Other;
                default:
                    return Kind.Other;
            }
        }

        // One fixed sentence for each kind: the file's name, never its folder, a path, a number or the system's text
        internal static string Words(Kind What, string FileName) => What switch
        {
            Kind.AccessDenied => $"The operating system did not allow Campertron to read or write {FileName}. Check the permissions of the file and of its folder.",
            Kind.NotFound => $"{FileName} or its folder could not be found.",
            Kind.PathTooLong => $"The path of {FileName} is too long for the operating system.",
            Kind.NoSpace => $"There is not enough free space, or the disk quota is used up, where {FileName} is kept.",
            Kind.InUse => $"{FileName} is in use by another program. Try again when that program has finished.",
            _ => $"The operating system reported a problem while Campertron read or wrote {FileName} (for example a read-only or disconnected folder)."
        };
    }
}
