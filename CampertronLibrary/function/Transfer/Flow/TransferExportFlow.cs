using CampertronLibrary.function.Transfer.Files;

namespace CampertronLibrary.function.Transfer.Flow
{
    // what an export to a file did: written and verified, or its one fixed sentence
    internal sealed class TransferExportOutcome
    {
        internal TransferExportOutcome(bool Written, string Message, int Files, int Secrets, bool Encrypted)
        {
            this.Written = Written;
            this.Message = Message;
            this.Files = Files;
            this.Secrets = Secrets;
            this.Encrypted = Encrypted;
        }
        internal bool Written { get; }
        internal string Message { get; }
        internal int Files { get; }
        internal int Secrets { get; }
        internal bool Encrypted { get; }
        public override string ToString() => (Written ? "written: " : "not written: ") + Message;
    }

    // what an export for a download made (v0.4.0's phase 19, D139): the package's bytes, verified, and its outcome; or no bytes and
    // the outcome's one fixed sentence
    internal sealed class TransferExportPackage
    {
        internal TransferExportPackage(byte[]? Bytes, TransferExportOutcome Outcome)
        {
            this.Bytes = Bytes;
            this.Outcome = Outcome;
        }
        internal byte[]? Bytes { get; }
        internal TransferExportOutcome Outcome { get; }
        public override string ToString() => Outcome.ToString();
    }

    // An export to a package file (v0.4.0's phase 17, D136; v0.4.0-settings-transfer.md §Console adapter): the core's package of
    // the choices (TransferExport.Build: the saved folder read again now, each chosen file once, each chosen secret once, the
    // encrypted envelope with a secret), written through TransferPackageFile (a new owner-only temporary file, read back, only
    // then given the name), and verified by the shared reader before it takes the name: the bytes read back exactly the bytes
    // made, the reader accepts them (with the passphrase for an encrypted package) and their entries are exactly the choices'
    // kinds and names. Nothing in the settings folder is written; the passphrase and the secrets are not kept.
    internal static class TransferExportFlow
    {
        internal static TransferExportOutcome Export(string ConfigFolder, TransferExportSelection Selection, string? Passphrase, string FullPath, bool Replace, string? ExportedBy = null)
        {
            ArgumentNullException.ThrowIfNull(ConfigFolder);
            ArgumentNullException.ThrowIfNull(Selection);
            ArgumentNullException.ThrowIfNull(FullPath);
            TransferExportResult Built = TransferExport.Build(ConfigFolder, Selection, Passphrase, ExportedBy);
            if (!Built.Succeeded)
            {
                return new TransferExportOutcome(false, Built.Failure!.Message, 0, 0, false);
            }
            byte[] Made = Built.Package!;
            IReadOnlyList<(TransferEntryKind Kind, string Name)> Expected = TransferExportChoices.Entries(Selection);
            TransferFileFailure? Failure = TransferPackageFile.Write(FullPath, Made, Replace, ConfigFolder, Bytes => Verified(Bytes, Made, Built.Encrypted, Passphrase, Expected));
            if (Failure != null)
            {
                return new TransferExportOutcome(false, Failure.Message, 0, 0, false);
            }
            int Secrets = Expected.Count(E => TransferFormat.IsSecret(E.Kind));
            int Files = Expected.Count - Secrets;
            return new TransferExportOutcome(true, TransferFlowWording.Exported(Files, Built.Encrypted, Secrets, Built.FormatVersion), Files, Secrets, Built.Encrypted);
        }

        // An export for a download (v0.4.0's phase 19, D139; v0.4.0-settings-transfer.md §Web adapter): the same package of the
        // choices as Export makes (TransferExport.Build: the saved folder read again now, each chosen file once, each chosen secret
        // once, the encrypted envelope with a secret), verified by the same check before it is given out (the shared reader accepts
        // the bytes, with the passphrase for an encrypted package, and their entries are exactly the choices' kinds and names), but
        // kept in memory only: no file is written anywhere, in the settings folder or elsewhere. The caller hands the bytes to the
        // user (the web UI's download) and keeps no copy; the passphrase and the secrets are not kept here
        internal static TransferExportPackage Package(string ConfigFolder, TransferExportSelection Selection, string? Passphrase, string? ExportedBy = null)
        {
            ArgumentNullException.ThrowIfNull(ConfigFolder);
            ArgumentNullException.ThrowIfNull(Selection);
            TransferExportResult Built = TransferExport.Build(ConfigFolder, Selection, Passphrase, ExportedBy);
            if (!Built.Succeeded)
            {
                return new TransferExportPackage(null, new TransferExportOutcome(false, Built.Failure!.Message, 0, 0, false));
            }
            byte[] Made = Built.Package!;
            IReadOnlyList<(TransferEntryKind Kind, string Name)> Expected = TransferExportChoices.Entries(Selection);
            if (!Verified(Made, Made, Built.Encrypted, Passphrase, Expected))
            {
                return new TransferExportPackage(null, new TransferExportOutcome(false, TransferFileWording.Failure(TransferFileProblem.NotVerified).Message, 0, 0, false));
            }
            int Secrets = Expected.Count(E => TransferFormat.IsSecret(E.Kind));
            int Files = Expected.Count - Secrets;
            return new TransferExportPackage(Made, new TransferExportOutcome(true, TransferFlowWording.Made(Files, Built.Encrypted, Secrets, Built.FormatVersion), Files, Secrets, Built.Encrypted));
        }

        // the bytes read back are the package made, the shared reader reads them (an encrypted one with the passphrase), and
        // they hold exactly the expected entries, by kind and name, in the writer's order
        internal static bool Verified(byte[] Bytes, byte[] Made, bool Encrypted, string? Passphrase, IReadOnlyList<(TransferEntryKind Kind, string Name)> Expected)
        {
            if (!Bytes.AsSpan().SequenceEqual(Made))
            {
                return false;
            }
            TransferReadResult Opened = TransferPackageReader.Open(Bytes);
            TransferPackage? Read = Opened.Package;
            if (Read == null && Opened.Locked != null && Encrypted && Passphrase != null)
            {
                Read = TransferPackageReader.Unlock(Opened.Locked, Passphrase).Package;
            }
            return Read != null && Read.Encrypted == Encrypted
                && Read.Entries.Select(E => (E.Kind, E.Name)).SequenceEqual(Expected);
        }
    }
}
