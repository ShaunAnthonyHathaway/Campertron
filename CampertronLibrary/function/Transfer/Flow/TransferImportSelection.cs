using CampertronLibrary.function.Transfer.Apply;

namespace CampertronLibrary.function.Transfer.Flow
{
    // What of a package an import takes (v0.4.0's phase 17, D136; D134's defaults): one model for every adapter, from the
    // package as the reader read it, handed to the core as TransferImportChoices, which builds the candidate and the preview.
    //  - At first every entry and every carried secret is chosen (D132: a carried secret is imported unless a rule refuses it).
    //  - Any settings or search file may be left out; leaving a settings file out leaves out the secrets that belong to it, and
    //    such a secret can't be chosen again until its file is (a secret never goes without its settings).
    //  - A search file the package does not hold is never named here, so an import never deletes one.
    //  - Every change of the choices needs a new preview (the adapter builds it again from Choices(); the core's revision binds
    //    the choices, so a preview of other choices is never applied).
    // Nothing here reads or writes a file.
    internal sealed class TransferImportSelection
    {
        private readonly TransferPackage Package;
        private readonly HashSet<string> LeftOut = new(StringComparer.Ordinal);
        private readonly HashSet<TransferSecretKind> SecretsLeftOut = new();

        internal TransferImportSelection(TransferPackage Package)
        {
            this.Package = Package ?? throw new ArgumentNullException(nameof(Package));
        }

        // the settings files the package holds, in its order
        internal IReadOnlyList<TransferEntryKind> Files => Package.Entries.Where(E => E.Kind is TransferEntryKind.General or TransferEntryKind.Email or TransferEntryKind.Ntfy).Select(E => E.Kind).ToList();
        // the search files the package holds, in its order
        internal IReadOnlyList<string> Searches => Package.Entries.Where(E => E.Kind == TransferEntryKind.Search).Select(E => E.Name).ToList();
        // the secrets the package carries, by kind only
        internal IReadOnlyList<TransferSecretKind> Secrets => Package.Entries.Where(E => E.IsSecret).Select(E => TransferFormat.SecretOf(E.Kind)).ToList();

        internal static string FileName(TransferEntryKind Kind) => TransferFormat.FixedName(Kind)!;

        internal bool IsChosen(TransferEntryKind File) => !LeftOut.Contains(FileName(File));
        internal bool IsChosen(string Search) => !LeftOut.Contains(Search);
        internal bool IsChosen(TransferSecretKind Secret) => !SecretsLeftOut.Contains(Secret) && IsChosen(TransferFormat.OwnerOf(Secret));

        internal int SearchesChosenCount => Searches.Count(IsChosen);
        internal int FilesChosenCount => Files.Count(IsChosen) + SearchesChosenCount;
        internal int SecretsChosenCount => Secrets.Count(IsChosen);

        internal void Choose(TransferEntryKind File, bool Chosen)
        {
            if (!Files.Contains(File))
            {
                return;
            }
            if (Chosen)
            {
                LeftOut.Remove(FileName(File));
                return;
            }
            LeftOut.Add(FileName(File));
            //its secrets go with it
            foreach (TransferSecretKind Secret in Secrets.Where(S => TransferFormat.OwnerOf(S) == File))
            {
                SecretsLeftOut.Add(Secret);
            }
        }

        internal void Choose(string Search, bool Chosen)
        {
            if (!Searches.Contains(Search, StringComparer.Ordinal))
            {
                return;
            }
            if (Chosen)
            {
                LeftOut.Remove(Search);
            }
            else
            {
                LeftOut.Add(Search);
            }
        }

        internal void ChooseAllSearches(bool Chosen)
        {
            foreach (string Search in Searches)
            {
                Choose(Search, Chosen);
            }
        }

        // null when the secret can be chosen now, else why not (its settings file is left out)
        internal string? SecretNote(TransferSecretKind Secret) => IsChosen(TransferFormat.OwnerOf(Secret)) ? null : TransferFlowWording.ImportSecretNeedsItsFile(Secret);

        // a secret chosen or left out; choosing one whose file is left out changes nothing and gives the note
        internal string? Choose(TransferSecretKind Secret, bool Chosen)
        {
            if (!Secrets.Contains(Secret))
            {
                return null;
            }
            if (!Chosen)
            {
                SecretsLeftOut.Add(Secret);
                return null;
            }
            if (SecretNote(Secret) is string Note)
            {
                return Note;
            }
            SecretsLeftOut.Remove(Secret);
            return null;
        }

        // the core's choices: the files left out by name, the secrets left out (also those whose file is left out)
        internal TransferImportChoices Choices() => new TransferImportChoices
        {
            LeftOut = LeftOut.OrderBy(N => N, StringComparer.Ordinal).ToList(),
            SecretsLeftOut = Secrets.Where(S => !IsChosen(S)).ToList()
        };

        public override string ToString() => $"TransferImportSelection: {FilesChosenCount} files, {SecretsChosenCount} secrets";
    }
}
