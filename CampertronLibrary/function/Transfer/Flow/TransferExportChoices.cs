using CampertronLibrary.function.Base;

namespace CampertronLibrary.function.Transfer.Flow
{
    // The choices of an export (v0.4.0's phase 17, D136; v0.4.0-settings-transfer.md §Allow-list, §Secret opt-in): one model for
    // every adapter, built from what the saved settings folder offers (TransferExport.Offer, which reads no secret) and judged by
    // the core's own rules, so an adapter only shows it and hands it the user's choices.
    //  - At first every settings file the folder has and every search file it offers is chosen; every secret is left out, and
    //    a secret is chosen only by its own choice (no choice chooses them together).
    //  - A secret can be chosen only while the offer gives it no note (TransferExportOffer.SecretNote: its file chosen, a value or
    //    file configured, not only an environment variable, a usable file); a disabled one keeps its note, in the core's words.
    //  - Leaving a settings file out leaves its secrets out too: a secret never goes without its file.
    //  - At least one settings or search file must be chosen; else the core's own sentence says so.
    // Nothing here reads a file, a secret or an environment variable: the offer was made before, and the package is built only
    // by TransferExport.Build from Selection().
    internal sealed class TransferExportChoices
    {
        private readonly TransferExportOffer Offer;
        private readonly HashSet<TransferEntryKind> FilesChosen = new();
        private readonly HashSet<string> SearchesChosen = new(StringComparer.Ordinal);
        private readonly HashSet<TransferSecretKind> SecretsChosen = new();

        internal TransferExportChoices(TransferExportOffer Offer)
        {
            this.Offer = Offer ?? throw new ArgumentNullException(nameof(Offer));
            foreach (TransferEntryKind Kind in SettingsKinds.Where(Offer.Has))
            {
                FilesChosen.Add(Kind);
            }
            foreach (string Name in Offer.Searches)
            {
                SearchesChosen.Add(Name);
            }
        }

        internal static IReadOnlyList<TransferEntryKind> SettingsKinds => TransferFormat.SettingsKinds;

        // the settings files the folder has, in the package's order
        internal IReadOnlyList<TransferEntryKind> Files => SettingsKinds.Where(Offer.Has).ToList();
        // the search files offered, in the folder's order (ConfigFiles.SortedSearchFileNames)
        internal IReadOnlyList<string> Searches => Offer.Searches;
        // the listed search files whose names the name rules refuse: never offered, said by name
        internal IReadOnlyList<string> SearchesNotOffered => Offer.SearchesNotOffered;
        internal static IReadOnlyList<TransferSecretKind> Secrets { get; } = Enum.GetValues<TransferSecretKind>();
        // the secrets an interface lists: those of a provider newer than format 1 only where the folder has its settings, so a
        // folder without them shows what it always showed
        internal IReadOnlyList<TransferSecretKind> SecretsListed =>
            Secrets.Where(Secret => TransferFormat.VersionOf(TransferFormat.OwnerOf(Secret)) == TransferFormat.Version || Offer.Has(TransferFormat.OwnerOf(Secret))).ToList();

        internal bool HasAnything => Files.Count > 0 || Searches.Count > 0;

        internal static string FileName(TransferEntryKind Kind) => TransferFormat.FixedName(Kind)!;

        internal bool IsChosen(TransferEntryKind File) => FilesChosen.Contains(File);
        internal bool IsChosen(string Search) => SearchesChosen.Contains(Search);
        internal bool IsChosen(TransferSecretKind Secret) => SecretsChosen.Contains(Secret);

        internal int SearchesChosenCount => SearchesChosen.Count;
        internal int FilesChosenCount => FilesChosen.Count + SearchesChosen.Count;
        internal int SecretsChosenCount => SecretsChosen.Count;
        internal bool Encrypted => SecretsChosen.Count > 0;

        internal void Choose(TransferEntryKind File, bool Chosen)
        {
            if (!Offer.Has(File))
            {
                return;
            }
            if (Chosen)
            {
                FilesChosen.Add(File);
                return;
            }
            FilesChosen.Remove(File);
            //a secret never goes without its file
            SecretsChosen.RemoveWhere(Secret => TransferFormat.OwnerOf(Secret) == File);
        }

        internal void Choose(string Search, bool Chosen)
        {
            if (!Offer.Searches.Contains(Search, StringComparer.Ordinal))
            {
                return;
            }
            if (Chosen)
            {
                SearchesChosen.Add(Search);
            }
            else
            {
                SearchesChosen.Remove(Search);
            }
        }

        internal void ChooseAllSearches(bool Chosen)
        {
            foreach (string Search in Offer.Searches)
            {
                Choose(Search, Chosen);
            }
        }

        // null when the secret can be chosen now, else its note in the core's words
        internal TransferFailure? SecretNote(TransferSecretKind Secret) => Offer.SecretNote(Secret, Selection());

        // a secret chosen or left out; choosing one that has a note changes nothing and gives the note
        internal TransferFailure? Choose(TransferSecretKind Secret, bool Chosen)
        {
            if (!Chosen)
            {
                SecretsChosen.Remove(Secret);
                return null;
            }
            if (SecretNote(Secret) is TransferFailure Note)
            {
                return Note;
            }
            SecretsChosen.Add(Secret);
            return null;
        }

        // what to say before an export or a send of these choices that only a newer Campertron reads (format 2 or 3), else null
        internal string? NeedsNewer => Offer.NeedsNewer(Selection()) is (int Format, { Count: > 0 } Why) ? TransferFlowWording.NeedsNewer(Format, Why) : null;

        // why the export can't go on with these choices (nothing chosen), else null
        internal TransferFailure? Problem => FilesChosenCount == 0 ? TransferWording.Export(TransferProblem.ExportNothingChosen) : null;

        // the core's selection of these choices
        internal TransferExportSelection Selection() => new TransferExportSelection
        {
            General = FilesChosen.Contains(TransferEntryKind.General),
            Email = FilesChosen.Contains(TransferEntryKind.Email),
            Ntfy = FilesChosen.Contains(TransferEntryKind.Ntfy),
            Pushover = FilesChosen.Contains(TransferEntryKind.Pushover),
            OpenClaw = FilesChosen.Contains(TransferEntryKind.OpenClaw),
            Webhook = FilesChosen.Contains(TransferEntryKind.Webhook),
            Searches = Offer.Searches.Where(SearchesChosen.Contains).ToList(),
            SmtpPassword = SecretsChosen.Contains(TransferSecretKind.SmtpPassword),
            NtfyToken = SecretsChosen.Contains(TransferSecretKind.NtfyToken),
            NtfyTopic = SecretsChosen.Contains(TransferSecretKind.NtfyTopic),
            PushoverToken = SecretsChosen.Contains(TransferSecretKind.PushoverToken),
            PushoverUser = SecretsChosen.Contains(TransferSecretKind.PushoverUser),
            OpenClawToken = SecretsChosen.Contains(TransferSecretKind.OpenClawToken),
            WebhookUrl = SecretsChosen.Contains(TransferSecretKind.WebhookUrl),
            WebhookToken = SecretsChosen.Contains(TransferSecretKind.WebhookToken)
        };

        // the entries a package of these choices holds, by kind and name, in the writer's order (the read-back compares them)
        internal static IReadOnlyList<(TransferEntryKind Kind, string Name)> Entries(TransferExportSelection Selection)
        {
            var Out = new List<(TransferEntryKind, string)>();
            foreach (TransferEntryKind Kind in SettingsKinds.Where(Selection.ChoseFile))
            {
                Out.Add((Kind, FileName(Kind)));
            }
            Out.AddRange(Selection.Searches.OrderBy(N => N, StringComparer.OrdinalIgnoreCase).ThenBy(N => N, StringComparer.Ordinal).Select(N => (TransferEntryKind.Search, N)));
            foreach (TransferSecretKind Secret in Selection.Secrets)
            {
                TransferEntryKind Kind = TransferFormat.EntryKindOf(Secret);
                Out.Add((Kind, TransferFormat.FixedName(Kind)!));
            }
            return Out;
        }

        public override string ToString() => $"TransferExportChoices: {FilesChosenCount} files, {SecretsChosenCount} secrets";
    }
}
