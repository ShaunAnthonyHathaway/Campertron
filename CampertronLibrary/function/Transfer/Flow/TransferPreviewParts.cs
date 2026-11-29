using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Transfer.Apply;

namespace CampertronLibrary.function.Transfer.Flow
{
    // the parts of an import's preview, in its order (TransferPreview.Lines)
    internal enum TransferPreviewPartKind
    {
        // the package: its version and form
        Package,
        // each file created, replaced, unchanged or left out, and that nothing else is touched
        Files,
        // the values kept from this computer, never shown
        Kept,
        // each carried secret: imported, its source's change, or why not
        Secrets,
        // the resulting outputTo and what it means
        OutputTo,
        // what stays incomplete and the validation's warnings and facts
        Warnings,
        // why the preview can't be applied
        Refusals,
        // what a backup is kept of
        Backup,
        // what reads the files when
        After
    }

    // one part of the preview: its kind, its sentences as the core gives them, and a severity where the part is one
    // (MessageSeverity: the warnings Warning, the refusals Error; else null)
    internal sealed class TransferPreviewSection
    {
        internal TransferPreviewSection(TransferPreviewPartKind Kind, IReadOnlyList<string> Lines, string? Severity)
        {
            this.Kind = Kind;
            this.Lines = Lines;
            this.Severity = Severity;
        }
        internal TransferPreviewPartKind Kind { get; }
        internal IReadOnlyList<string> Lines { get; }
        internal string? Severity { get; }
        public override string ToString() => Kind + ": " + Lines.Count;
    }

    // An import's preview by its parts (v0.4.0's phase 19, D139; v0.4.0-settings-transfer.md §Preview): the core's sentences, in
    // the core's order, each under its part, so that an adapter that shows the parts under headings of its own (the web UI's
    // page) shows exactly TransferPreview.Lines, part by part; a part without a sentence is left out. Nothing here builds,
    // judges or changes a preview, and its words are all the core's.
    internal static class TransferPreviewParts
    {
        internal static IReadOnlyList<TransferPreviewSection> Of(TransferPreview Preview)
        {
            ArgumentNullException.ThrowIfNull(Preview);
            var Parts = new List<TransferPreviewSection>
            {
                new TransferPreviewSection(TransferPreviewPartKind.Package, new[] { Preview.PackageWords }, null),
                new TransferPreviewSection(TransferPreviewPartKind.Files, Preview.Files.Select(File => File.Words)
                    .Concat(Preview.Preserved.Count > 0 || Preview.Files.Any(File => File.IsSearch) ? new[] { TransferImportWording.OthersNotTouched } : Array.Empty<string>()).ToList(), null),
                new TransferPreviewSection(TransferPreviewPartKind.Kept, Preview.Kept.Select(Kept => TransferImportWording.Kept(Kept.File, Kept.Key)).ToList(), null),
                new TransferPreviewSection(TransferPreviewPartKind.Secrets, Preview.Secrets.SelectMany(Secret => Secret.Words).ToList(), null),
                new TransferPreviewSection(TransferPreviewPartKind.OutputTo, Preview.OutputTo.Words, null),
                new TransferPreviewSection(TransferPreviewPartKind.Warnings, Preview.Warnings.Concat(Preview.Findings.Select(TransferImportWording.Validation)).ToList(), MessageSeverity.Warning),
                new TransferPreviewSection(TransferPreviewPartKind.Refusals, Preview.Refusals.Select(Refusal => Refusal.Message).ToList(), MessageSeverity.Error),
                new TransferPreviewSection(TransferPreviewPartKind.Backup, new[] { Preview.BackupWords }, null),
                new TransferPreviewSection(TransferPreviewPartKind.After, Preview.RestartWords, null)
            };
            return Parts.Where(Part => Part.Lines.Count > 0).ToList();
        }
    }
}
