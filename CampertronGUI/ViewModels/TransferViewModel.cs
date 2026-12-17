using Avalonia.Threading;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronLibrary.function.Transfer.Files;
using CampertronLibrary.function.Transfer.Flow;
using ReactiveUI.Reactive;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using F = CampertronLibrary.function.Transfer.Flow.TransferFlowWording;
using W = Campertron.DesktopTransferWording;

namespace Campertron.ViewModels
{
    // This process's facts an import's apply asks for before its lock (TransferApplyHost), and an export's start: an unsaved
    // change in Settings > Campertron or the Searches tab (the guided setup edits those same forms), a refresh of the campground
    // data that runs or restarts Campertron, and the application's monitoring while it starts (a running, stopped or held one is
    // no reason). MainWindowViewModel gives the window's own; tests give theirs.
    internal sealed class TransferHostFacts
    {
        internal Func<bool> HasUnsavedChanges { get; init; } = () => false;
        internal Func<bool> IsRefreshing { get; init; } = () => false;
        internal Func<bool> IsMonitoringStarting { get; init; } = () => false;
    }

    // What the card's steps use (tests only change them): a moment at the start of a step on its own thread (the tests hold it
    // there) and how its end reaches the UI thread (null: the dispatcher of the UI thread that began it, captured there)
    internal sealed class TransferSeams
    {
        internal Action<string> Begin { get; init; } = Name => { };
        internal Action<Action>? Post { get; init; }
        // since v0.4.0's phase 22b (D151): this card's Beam (its one activity, the clock and this computer's addresses), made at its
        // first use; null: the system's
        internal Func<BeamApplication>? NewBeam { get; init; }
    }

    // what a file dialog gave: a file on this computer (its full path), nothing (cancelled), no dialog at all, or a file that is
    // not on this computer (no local path)
    internal enum TransferPickKind
    {
        Chosen,
        Cancelled,
        Unavailable,
        NotLocal
    }

    internal readonly record struct TransferPick(TransferPickKind Kind, string? FullPath = null)
    {
        public override string ToString() => Kind.ToString();
    }

    // the step the card shows
    public enum TransferStage
    {
        Start,
        ExportChoices,
        ExportReview,
        ExportResult,
        ImportPassphrase,
        ImportChoices,
        ImportPreview,
        ImportResult,
        // since v0.4.0's phase 22b (D151): Beam's send and receive (TransferViewModel.Beam.cs); what arrives goes on through the
        // import's own stages
        BeamSendChoices,
        BeamSendTarget,
        BeamSending,
        BeamSendResult,
        BeamReceiveSetup,
        BeamListening,
        BeamReceiveResult
    }

    // One check box of an export's or an import's choices: a settings file, a search file or a secret, as the shared choices
    // (TransferExportChoices, TransferImportSelection) say it is; checking it hands the choice to them, which decide. A disabled
    // secret keeps the core's note
    public sealed class TransferChoice : ViewModelBase
    {
        private readonly Func<bool> _Get;
        private readonly Func<bool, string?> _Set;
        private readonly Func<bool> _Enabled;
        private readonly Func<string?> _Note;
        private readonly Action<string?> _Changed;

        internal TransferChoice(string Label, string AccessibleName, bool IsSecret, Func<bool> Get, Func<bool, string?> Set, Func<bool> Enabled, Func<string?> Note, Action<string?> Changed)
        {
            this.Label = Label;
            this.AccessibleName = AccessibleName;
            this.IsSecret = IsSecret;
            _Get = Get;
            _Set = Set;
            _Enabled = Enabled;
            _Note = Note;
            _Changed = Changed;
        }

        // a settings or search file's name (it passed the name rules) or a secret's words: never a value
        public string Label { get; }
        public string AccessibleName { get; }
        public bool IsSecret { get; }
        public bool IsChecked
        {
            get => _Get();
            set
            {
                if (value == _Get())
                {
                    return;
                }
                _Changed(_Set(value));
            }
        }
        public bool IsEnabled => _Enabled();
        // why it can't be chosen now, in the core's words, or null
        public string? Note => _Note();
        public bool HasNote => Note != null;
        public string HelpText => Note ?? Label;

        internal void Refresh()
        {
            this.RaisePropertyChanged(nameof(IsChecked));
            this.RaisePropertyChanged(nameof(IsEnabled));
            this.RaisePropertyChanged(nameof(Note));
            this.RaisePropertyChanged(nameof(HasNote));
            this.RaisePropertyChanged(nameof(HelpText));
        }

        public override string ToString() => "TransferChoice " + Label;
    }

    // a part of an import's preview: its heading and the core's sentences, in the core's order; Severity Warning or Error for
    // the warnings and the refusals (each shown in its SeverityBlock), else none
    public sealed class TransferPreviewPart
    {
        internal TransferPreviewPart(string Heading, IReadOnlyList<string> Lines, string? Severity)
        {
            this.Heading = Heading;
            this.Lines = Lines;
            this.Severity = Severity;
        }
        public string Heading { get; }
        public IReadOnlyList<string> Lines { get; }
        public string? Severity { get; }
        public bool IsMessage => Severity != null;
        public bool IsText => Severity == null;
        // the lines as the view shows them, each with the part's severity
        public IReadOnlyList<TransferPreviewLine> Items => Lines.Select(Line => new TransferPreviewLine(Line, Severity ?? MessageSeverity.Info)).ToList();
        public override string ToString() => Heading + ": " + Lines.Count;
    }

    // one sentence of a preview's part, with the part's severity (a warning's or a refusal's SeverityBlock)
    public sealed class TransferPreviewLine
    {
        internal TransferPreviewLine(string Text, string Severity)
        {
            this.Text = Text;
            this.Severity = Severity;
        }
        public string Text { get; }
        public string Severity { get; }
        public override string ToString() => "TransferPreviewLine";
    }

    // Settings > System > Export and Import (v0.4.0's phase 18, D138; business-rules-gui §46; v0.4.0-settings-transfer.md §Desktop
    // GUI adapter): the desktop GUI's adapter of the shared transfer core, and nothing more. It shows the core's offer, choices,
    // preview and results and hands the core the user's answers; every rule is the core's: what a package may hold and why a
    // secret can't be chosen (TransferExport.Offer, TransferExportChoices), the package's file (TransferPackageFile: where it may
    // be written, a read within the limit), the package, its encryption and the passphrase's rules (TransferExportFlow,
    // TransferPackageReader, TransferPassphrase), what of a package is taken (TransferImportSelection), the candidate, the outputTo
    // gate, the preview and its revision (TransferImport.Preview), and the apply with its lock, backup set, secret files, order,
    // read-back and rollback (TransferApply.Apply). No allow-list, cryptography, YAML, validation, writer, secret file, backup,
    // lock or rollback of its own, and no word a step of both other UIs shows (those are the core's; the window's own words are
    // DesktopTransferWording's).
    //  - Showing the card reads, writes, starts and stops nothing: no secret, package, backup or lock. A file dialog opens only on
    //    the user's Export settings…, Choose where to save… or Import settings….
    //  - Export: only what is saved, refused while an editor holds an unsaved change (asked again before the write); the core's
    //    choices (every file, every offered search, no secret), the save dialog (its own question about an existing file is off:
    //    the core's check finds one, and the user replaces it only by checking Replace), the passphrase twice in password boxes
    //    when a secret is chosen, the review, and Write, which nothing presses for the user (no default button).
    //  - Import: the open dialog, the core's bounded read, the passphrase for an encrypted package (a wrong one and a changed
    //    package one sentence), the core's selection (every entry and secret at first), its preview, Apply the import… and its
    //    question, Don't apply the first choice; the apply of the preview shown, once.
    //  - The write of a package and an import's apply run on a thread of their own and can't be cancelled once begun; the window's
    //    close waits for them (MainWindowViewModel.HoldsClose, then Program.Main) and a refresh is not started meanwhile. Nothing
    //    starts, stops or restarts the monitoring, runs a search, refreshes the data or sends a test.
    //  - Cancel (or Escape) ends the workflow before a write and keeps nothing: no choice, package, preview or passphrase.
    // Used on the UI thread; its steps' ends come back to it.
    public sealed partial class TransferViewModel : ViewModelBase
    {
        private readonly TransferHostFacts _Facts;
        private readonly TransferSeams _Seams;
        private bool _Detached;
        private long _StepId;
        private string? _StepName;
        private Task _Pending = Task.CompletedTask;
        private bool _Picking;

        // export
        private TransferExportChoices? _Choices;
        private string? _Destination;
        // import
        private TransferPackage? _Package;
        private TransferLockedPackage? _Locked;
        private TransferImportSelection? _Selection;
        private TransferPreview? _Preview;

        internal TransferViewModel(string ConfigPath, TransferHostFacts? Facts = null, TransferSeams? Seams = null)
        {
            this.ConfigPath = ConfigPath;
            _Facts = Facts ?? new TransferHostFacts();
            _Seams = Seams ?? new TransferSeams();
            ExportCommand = new RelayCommand(BeginExport, () => IsStart && CanAct);
            ImportCommand = new RelayCommand(BeginImport, () => IsStart && CanAct);
            CancelCommand = new RelayCommand(Cancel, () => !IsStart && CanAct);
            DoneCommand = new RelayCommand(Cancel, () => (IsExportResult || IsImportResult || IsBeamSendResult || IsBeamReceiveResult) && CanAct);
            IncludeAllSearchesCommand = new RelayCommand(() => ChooseAllSearches(true), () => (IsExportChoices || IsImportChoices || IsBeamSendChoices) && CanAct);
            LeaveAllSearchesOutCommand = new RelayCommand(() => ChooseAllSearches(false), () => (IsExportChoices || IsImportChoices || IsBeamSendChoices) && CanAct);
            ChooseFileCommand = new RelayCommand(ChooseFile, () => (IsExportChoices || IsExportReview) && CanAct);
            WriteCommand = new RelayCommand(Write, () => IsExportReview && CanAct && (!DestinationExists || ReplaceConfirmed));
            BackToChoicesCommand = new RelayCommand(BackToChoices, () => (IsExportReview || IsExportResult) && CanAct);
            UnlockCommand = new RelayCommand(Unlock, () => IsImportPassphrase && CanAct);
            ShowPreviewCommand = new RelayCommand(ShowPreview, () => IsImportChoices && CanAct);
            ApplyCommand = new RelayCommand(AskToApply, () => IsImportPreview && CanAct && CanApply && !IsConfirmingApply);
            ApplyNowCommand = new RelayCommand(ApplyNow, () => IsImportPreview && CanAct && CanApply && IsConfirmingApply);
            DontApplyCommand = new RelayCommand(DontApply, () => IsConfirmingApply);
            ChangeChoicesCommand = new RelayCommand(ChangeChoices, () => IsImportPreview && CanAct);
            ShowPreviewAgainCommand = new RelayCommand(ShowPreview, () => IsImportResult && CanShowPreviewAgain && CanAct);
            // since v0.4.0's phase 22b (D151): Beam's send and receive
            InitBeamCommands();
        }

        // the core's words the view binds (x:Static needs public constants; the words stay TransferFlowWording's)
        public const string ExportExplanation = F.ExportExplanation;
        public const string NeverExported = F.NeverExported;
        public const string SecretsExplanation = F.SecretsExplanation;
        public const string EncryptedPackage = F.EncryptedPackage;
        public const string ImportExplanation = F.ImportExplanation;
        public const string EncryptedImport = F.Encrypted;

        // the settings folder Load.GetConfig prepared (never shown)
        internal string ConfigPath { get; }

        // the platform's file dialogs, set by the view (TopLevel.StorageProvider); null: none (the dialog is not available)
        internal Func<Task<TransferPick>>? PickSave { get; set; }
        internal Func<Task<TransferPick>>? PickOpen { get; set; }
        // the save dialog's suggested name: the transfer core's, shared by every host that suggests one (D139); a suggestion only
        internal static string SuggestedFileName => TransferPackageFile.SuggestedFileName;

        // an import was applied (the window then reads what Settings > System shows again)
        internal event Action? Applied;
        // an import's apply began or ended (a refresh of the campground data is not started meanwhile)
        internal event Action? ApplyingChanged;

        public RelayCommand ExportCommand { get; }
        public RelayCommand ImportCommand { get; }
        public RelayCommand CancelCommand { get; }
        public RelayCommand DoneCommand { get; }
        public RelayCommand IncludeAllSearchesCommand { get; }
        public RelayCommand LeaveAllSearchesOutCommand { get; }
        public RelayCommand ChooseFileCommand { get; }
        public RelayCommand WriteCommand { get; }
        public RelayCommand BackToChoicesCommand { get; }
        public RelayCommand UnlockCommand { get; }
        public RelayCommand ShowPreviewCommand { get; }
        public RelayCommand ApplyCommand { get; }
        public RelayCommand ApplyNowCommand { get; }
        public RelayCommand DontApplyCommand { get; }
        public RelayCommand ChangeChoicesCommand { get; }
        public RelayCommand ShowPreviewAgainCommand { get; }

        // ---- the stage ----

        private TransferStage _Stage = TransferStage.Start;
        public TransferStage Stage
        {
            get => _Stage;
            private set
            {
                if (_Stage == value)
                {
                    return;
                }
                this.RaiseAndSetIfChanged(ref _Stage, value);
                this.RaisePropertyChanged(nameof(IsStart));
                this.RaisePropertyChanged(nameof(IsExportChoices));
                this.RaisePropertyChanged(nameof(IsExportReview));
                this.RaisePropertyChanged(nameof(IsExportResult));
                this.RaisePropertyChanged(nameof(IsImportPassphrase));
                this.RaisePropertyChanged(nameof(IsImportChoices));
                this.RaisePropertyChanged(nameof(IsImportPreview));
                this.RaisePropertyChanged(nameof(IsImportResult));
                this.RaisePropertyChanged(nameof(IsChoosing));
                this.RaisePropertyChanged(nameof(StepHeading));
                RaiseBeamStages();
                RefreshCommands();
            }
        }
        public bool IsStart => Stage == TransferStage.Start;
        public bool IsExportChoices => Stage == TransferStage.ExportChoices;
        public bool IsExportReview => Stage == TransferStage.ExportReview;
        public bool IsExportResult => Stage == TransferStage.ExportResult;
        public bool IsImportPassphrase => Stage == TransferStage.ImportPassphrase;
        public bool IsImportChoices => Stage == TransferStage.ImportChoices;
        public bool IsImportPreview => Stage == TransferStage.ImportPreview;
        public bool IsImportResult => Stage == TransferStage.ImportResult;
        // the choices' check boxes are shown (export's or import's)
        public bool IsChoosing => IsExportChoices || IsImportChoices || IsBeamSendChoices;

        // the step's heading (the view gives it the focus when a step opens)
        public string StepHeading => Stage switch
        {
            TransferStage.ExportChoices => W.ExportHeading,
            TransferStage.ExportReview => W.ReviewHeading,
            TransferStage.ExportResult => W.ExportHeading,
            TransferStage.ImportPreview => W.PreviewHeading,
            TransferStage.Start => W.Heading,
            TransferStage.BeamSendChoices or TransferStage.BeamSendTarget or TransferStage.BeamSending or TransferStage.BeamSendResult => BeamFlowWording.SendTitle,
            TransferStage.BeamReceiveSetup or TransferStage.BeamListening or TransferStage.BeamReceiveResult => BeamFlowWording.ReceiveTitle,
            _ => W.ImportHeading
        };

        // ---- a step that runs a moment ----

        private bool _IsBusy;
        // a step runs on its thread: the card's actions wait for it
        public bool IsBusy
        {
            get => _IsBusy;
            private set
            {
                this.RaiseAndSetIfChanged(ref _IsBusy, value);
                RefreshCommands();
            }
        }
        private bool CanAct => !IsBusy && !_Picking && !_Detached;

        private string? _BusyText;
        // what runs, in words (a polite live region)
        public string? BusyText
        {
            get => _BusyText;
            private set => this.RaiseAndSetIfChanged(ref _BusyText, value);
        }

        private string? _StillText;
        // after a close the step held: it can't be cancelled now and ends in a moment
        public string? StillText
        {
            get => _StillText;
            private set
            {
                this.RaiseAndSetIfChanged(ref _StillText, value);
                this.RaisePropertyChanged(nameof(HasStillText));
            }
        }
        public bool HasStillText => StillText != null;

        // the step that runs writes (a package's file or an import's apply): it can't be cancelled, and the window's close waits
        internal bool IsWriting => IsBusy && _StepName is "export" or "apply";
        // an import's apply runs (a refresh of the campground data is not started meanwhile)
        internal bool IsApplying => IsBusy && _StepName == "apply";

        // the latest step: Program.Main waits for it after the window closed; it never faults
        internal Task PendingStep => _Pending;
        internal bool IsDetached => _Detached;

        // The window's close by the user while a step writes: held back (the step can't be cancelled and takes a moment), and the
        // card says so; Program.Main waits for it in any case
        internal bool HoldsClose()
        {
            if (!IsWriting)
            {
                return false;
            }
            StillText = _StepName == "apply" ? F.StillApplying : F.StillWriting;
            return true;
        }

        // The window closed: a step's end changes nothing more, and nothing of the workflow is kept
        internal void Detach()
        {
            _Detached = true;
            Passphrase = string.Empty;
            PassphraseAgain = string.Empty;
            ImportPassphrase = string.Empty;
            // since v0.4.0's phase 22b (D151): the window's end stops a receiver or a send and discards what arrived
            EndBeam();
            RefreshCommands();
        }

        // Runs Work on a thread of its own (it can't be cancelled once begun) and its end, Done, on the UI thread, unless the
        // window closed meanwhile or the workflow moved on. Writes: the window's close waits for it
        private void RunStep<T>(string Name, string Text, Func<T> Work, Action<T> Done)
        {
            Action<Action> Post = _Seams.Post ?? UiPost();
            long Id = ++_StepId;
            _StepName = Name;
            StillText = null;
            BusyText = Text;
            IsBusy = true;
            if (Name == "apply")
            {
                ApplyingChanged?.Invoke();
            }
            Action<string> Begin = _Seams.Begin;
            Task<T> Job = Task.Factory.StartNew(() =>
            {
                Begin(Name);
                return Work();
            }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            _Pending = Job.ContinueWith(_ => { }, TaskScheduler.Default);
            Job.ContinueWith(Ended => Post(() =>
            {
                if (_Detached || Id != _StepId)
                {
                    return;
                }
                bool WasApply = _StepName == "apply";
                _StepName = null;
                BusyText = null;
                StillText = null;
                IsBusy = false;
                if (WasApply)
                {
                    ApplyingChanged?.Invoke();
                }
                if (Ended.IsFaulted || Ended.IsCanceled)
                {
                    Unexpected(Ended.Exception?.GetBaseException());
                    return;
                }
                Done(Ended.Result);
            }), TaskScheduler.Default);
        }

        // the dispatcher of the UI thread that began the step (captured here, on it: never asked for on a worker thread)
        private static Action<Action> UiPost()
        {
            Dispatcher Ui = Dispatcher.UIThread;
            return Job => Ui.Post(Job);
        }

        // a step that ended with an exception the core does not expect: its kind only, never its message
        private void Unexpected(Exception? Error)
        {
            SetResult(null, W.Unexpected(Error?.GetType().Name ?? "unknown"), MessageSeverity.Error, Array.Empty<string>(), Array.Empty<string>());
            Stage = Stage is TransferStage.ExportChoices or TransferStage.ExportReview ? TransferStage.ExportResult
                : Stage is TransferStage.BeamSendChoices or TransferStage.BeamSendTarget or TransferStage.BeamSending ? TransferStage.BeamSendResult
                : Stage is TransferStage.BeamReceiveSetup or TransferStage.BeamListening ? TransferStage.BeamReceiveResult : TransferStage.ImportResult;
        }

        // ---- the card's own notice, a step's problem and a result ----

        private string? _Notice;
        private string _NoticeSeverity = MessageSeverity.Info;
        // what the card said at its start (a refusal, a dialog that is not available, a package that can't be read)
        public string? Notice
        {
            get => _Notice;
            private set
            {
                this.RaiseAndSetIfChanged(ref _Notice, value);
                this.RaisePropertyChanged(nameof(HasNotice));
            }
        }
        public bool HasNotice => Notice != null;
        public string NoticeSeverity
        {
            get => _NoticeSeverity;
            private set => this.RaiseAndSetIfChanged(ref _NoticeSeverity, value);
        }

        private void Say(string Text, string Severity)
        {
            NoticeSeverity = Severity;
            Notice = Visible(Text);
        }

        private string? _Problem;
        private string _ProblemSeverity = MessageSeverity.Error;
        // why the step can't go on as it is, in the core's words (or the window's for a file dialog), or null
        public string? Problem
        {
            get => _Problem;
            private set
            {
                this.RaiseAndSetIfChanged(ref _Problem, value);
                this.RaisePropertyChanged(nameof(HasProblem));
            }
        }
        public bool HasProblem => Problem != null;
        public string ProblemSeverity
        {
            get => _ProblemSeverity;
            private set => this.RaiseAndSetIfChanged(ref _ProblemSeverity, value);
        }

        private void SetProblem(string? Text, string Severity = MessageSeverity.Error)
        {
            ProblemSeverity = Severity;
            Problem = Text == null ? null : Visible(Text);
        }

        private string? _ResultHeading;
        private string? _ResultText;
        private string _ResultSeverity = MessageSeverity.Info;
        private IReadOnlyList<string> _ResultWarnings = Array.Empty<string>();
        private IReadOnlyList<string> _ResultNotes = Array.Empty<string>();
        // a manual recovery's heading (F.ManualRecovery), else null
        public string? ResultHeading
        {
            get => _ResultHeading;
            private set
            {
                this.RaiseAndSetIfChanged(ref _ResultHeading, value);
                this.RaisePropertyChanged(nameof(IsManualRecovery));
            }
        }
        public bool IsManualRecovery => ResultHeading != null;
        public string? ResultText
        {
            get => _ResultText;
            private set
            {
                this.RaiseAndSetIfChanged(ref _ResultText, value);
                this.RaisePropertyChanged(nameof(ShowsCancel));
            }
        }
        // Cancel is offered until a result is shown, but not while a Beam receiver listens (its own Stop is there)
        public bool ShowsCancel => ResultText == null && !IsBeamListening;
        public string ResultSeverity
        {
            get => _ResultSeverity;
            private set => this.RaiseAndSetIfChanged(ref _ResultSeverity, value);
        }
        // a successful apply's warnings (an earlier secret file left), each its own Warning
        public IReadOnlyList<string> ResultWarnings
        {
            get => _ResultWarnings;
            private set
            {
                this.RaiseAndSetIfChanged(ref _ResultWarnings, value);
                this.RaisePropertyChanged(nameof(HasResultWarnings));
            }
        }
        public bool HasResultWarnings => ResultWarnings.Count > 0;
        // what reads the files when, after a successful apply
        public IReadOnlyList<string> ResultNotes
        {
            get => _ResultNotes;
            private set
            {
                this.RaiseAndSetIfChanged(ref _ResultNotes, value);
                this.RaisePropertyChanged(nameof(HasResultNotes));
            }
        }
        public bool HasResultNotes => ResultNotes.Count > 0;

        private bool _CanShowPreviewAgain;
        // a refused apply (nothing written): a new preview of the same choices can be built
        public bool CanShowPreviewAgain
        {
            get => _CanShowPreviewAgain;
            private set => this.RaiseAndSetIfChanged(ref _CanShowPreviewAgain, value);
        }

        private bool _ExportFailed;
        // an export that wrote nothing: its choices can be shown again
        public bool ExportFailed
        {
            get => _ExportFailed;
            private set => this.RaiseAndSetIfChanged(ref _ExportFailed, value);
        }

        private void SetResult(string? Heading, string Text, string Severity, IReadOnlyList<string> Warnings, IReadOnlyList<string> Notes)
        {
            ResultHeading = Heading;
            ResultSeverity = Severity;
            ResultText = Visible(Text);
            ResultWarnings = Warnings.Select(Visible).ToList();
            ResultNotes = Notes.Select(Visible).ToList();
        }

        // ---- the choices (export's and import's) ----

        public ObservableCollection<TransferChoice> Files { get; } = new();
        public ObservableCollection<TransferChoice> Searches { get; } = new();
        public ObservableCollection<TransferChoice> Secrets { get; } = new();
        public bool HasFiles => Files.Count > 0;
        public bool HasSearches => Searches.Count > 0;
        public bool HasSecrets => Secrets.Count > 0;

        // the listed search files whose names the name rules refuse: never offered, each said by name (control characters shown
        // as replacement characters)
        private IReadOnlyList<string> _NotOffered = Array.Empty<string>();
        public IReadOnlyList<string> NotOffered
        {
            get => _NotOffered;
            private set
            {
                this.RaiseAndSetIfChanged(ref _NotOffered, value);
                this.RaisePropertyChanged(nameof(HasNotOffered));
            }
        }
        public bool HasNotOffered => NotOffered.Count > 0;

        private void ChoicesChanged(string? Refused)
        {
            foreach (TransferChoice Choice in Files.Concat(Searches).Concat(Secrets))
            {
                Choice.Refresh();
            }
            SetProblem(Refused, MessageSeverity.Info);
            RaiseExportFacts();
            RefreshCommands();
        }

        private void ChooseAllSearches(bool Chosen)
        {
            if (_Choices != null && (IsExportChoices || IsBeamSendChoices))
            {
                _Choices.ChooseAllSearches(Chosen);
            }
            else if (_Selection != null && IsImportChoices)
            {
                _Selection.ChooseAllSearches(Chosen);
            }
            ChoicesChanged(null);
        }

        private static string SecretLabel(TransferSecretKind Secret)
        {
            string Words = TransferWording.SecretWords(Secret);
            return char.ToUpperInvariant(Words[0]) + Words.Substring(1);
        }

        private void FillChoices(IEnumerable<TransferChoice> NewFiles, IEnumerable<TransferChoice> NewSearches, IEnumerable<TransferChoice> NewSecrets)
        {
            Files.Clear();
            Searches.Clear();
            Secrets.Clear();
            foreach (TransferChoice C in NewFiles)
            {
                Files.Add(C);
            }
            foreach (TransferChoice C in NewSearches)
            {
                Searches.Add(C);
            }
            foreach (TransferChoice C in NewSecrets)
            {
                Secrets.Add(C);
            }
            this.RaisePropertyChanged(nameof(HasFiles));
            this.RaisePropertyChanged(nameof(HasSearches));
            this.RaisePropertyChanged(nameof(HasSecrets));
        }

        // ---- export ----

        // Export settings…: refused while an editor holds an unsaved change; else what the saved folder offers, read now (no
        // secret and no value of a file is read for it), and the shared choices
        public void BeginExport()
        {
            if (!IsStart || !CanAct)
            {
                return;
            }
            Notice = null;
            if (_Facts.HasUnsavedChanges())
            {
                Say(F.ExportUnsaved, MessageSeverity.Error);
                return;
            }
            TransferExportChoices Choices = new TransferExportChoices(TransferExport.Offer(ConfigPath));
            if (!Choices.HasAnything)
            {
                Say(F.NothingToExport, MessageSeverity.Info);
                return;
            }
            _Choices = Choices;
            NotOffered = Choices.SearchesNotOffered.Select(Name => F.SearchNotOffered(Visible(Name))).ToList();
            FillChoices(
                Choices.Files.Select(Kind => new TransferChoice(TransferExportChoices.FileName(Kind), TransferExportChoices.FileName(Kind), false,
                    () => Choices.IsChosen(Kind), Chosen => { Choices.Choose(Kind, Chosen); return null; }, () => true, () => null, ChoicesChanged)),
                Choices.Searches.Select(Name => new TransferChoice(Visible(Name), Visible(Name), false,
                    () => Choices.IsChosen(Name), Chosen => { Choices.Choose(Name, Chosen); return null; }, () => true, () => null, ChoicesChanged)),
                Choices.SecretsListed.Select(Secret => new TransferChoice(SecretLabel(Secret), W.SecretName(SecretLabel(Secret)), true,
                    () => Choices.IsChosen(Secret), Chosen => Choices.Choose(Secret, Chosen)?.Message,
                    () => Choices.IsChosen(Secret) || Choices.SecretNote(Secret) == null,
                    () => Choices.IsChosen(Secret) ? null : Choices.SecretNote(Secret)?.Message, ChoicesChanged)));
            SetProblem(null);
            Stage = TransferStage.ExportChoices;
            RaiseExportFacts();
        }

        // a chosen secret makes the package encrypted, with the passphrase
        public bool IsEncrypted => _Choices?.Encrypted ?? false;
        // what the package will be, in the core's words: encrypted with the passphrase, or readable by whoever has the file
        public string PackageKindText => IsEncrypted ? F.EncryptedPackage : F.PlainPackage;
        // what these choices need at the receiver, an export's or a Beam send's (v0.7.1's PR 5), or null
        public string? NeedsNewerText => _Choices?.NeedsNewer;
        public bool HasNeedsNewer => NeedsNewerText != null;
        // the choices' own problem (nothing chosen), or null
        public string? ChoicesProblem => _Choices?.Problem?.Message;
        public bool HasChoicesProblem => ChoicesProblem != null;
        // what the package will hold: the files by name, the secrets by their words
        public IReadOnlyList<string> ReviewNames => _Choices == null ? Array.Empty<string>()
            : _Choices.Files.Where(_Choices.IsChosen).Select(TransferExportChoices.FileName).Concat(_Choices.Searches.Where(_Choices.IsChosen).Select(Visible)).ToList();
        public IReadOnlyList<string> ReviewSecrets => _Choices == null ? Array.Empty<string>()
            : _Choices.SecretsListed.Where(_Choices.IsChosen).Select(SecretLabel).ToList();
        public bool HasReviewSecrets => ReviewSecrets.Count > 0;

        private void RaiseExportFacts()
        {
            this.RaisePropertyChanged(nameof(IsEncrypted));
            this.RaisePropertyChanged(nameof(PackageKindText));
            this.RaisePropertyChanged(nameof(NeedsNewerText));
            this.RaisePropertyChanged(nameof(HasNeedsNewer));
            this.RaisePropertyChanged(nameof(ChoicesProblem));
            this.RaisePropertyChanged(nameof(HasChoicesProblem));
            this.RaisePropertyChanged(nameof(ReviewNames));
            this.RaisePropertyChanged(nameof(ReviewSecrets));
            this.RaisePropertyChanged(nameof(HasReviewSecrets));
        }

        // Choose where to save…: the choices' problem first; then the save dialog; its file is judged by the core
        // (TransferPackageFile.CheckDestination: never in the settings folder, never over a link or a folder; an existing file
        // is replaced only by checking Replace). A cancelled dialog changes nothing
        public async void ChooseFile()
        {
            if (!(IsExportChoices || IsExportReview) || !CanAct || _Choices == null)
            {
                return;
            }
            if (_Choices.Problem is TransferFailure Nothing)
            {
                SetProblem(Nothing.Message);
                return;
            }
            TransferPick Picked = await Pick(PickSave);
            if (_Detached || !(IsExportChoices || IsExportReview) || _Choices == null)
            {
                return;
            }
            switch (Picked.Kind)
            {
                case TransferPickKind.Cancelled:
                    return;
                case TransferPickKind.Unavailable:
                    SetProblem(W.PickerUnavailable);
                    return;
                case TransferPickKind.NotLocal:
                    SetProblem(W.NotLocal);
                    return;
            }
            if (TransferPackageFile.CheckDestination(Picked.FullPath, ConfigPath, out string FullPath, out bool Exists) is TransferFileFailure Refused)
            {
                SetProblem(Refused.Message);
                return;
            }
            UseDestination(FullPath, Exists);
            SetProblem(null);
            Passphrase = string.Empty;
            PassphraseAgain = string.Empty;
            Stage = TransferStage.ExportReview;
            RaiseExportFacts();
        }

        private void UseDestination(string FullPath, bool Exists)
        {
            _Destination = FullPath;
            DestinationExists = Exists;
            ReplaceConfirmed = false;
            this.RaisePropertyChanged(nameof(DestinationText));
        }

        // where it will be written: the file's name only (it is this computer's, the user's choice)
        public string DestinationText => _Destination == null ? string.Empty : W.WillWriteTo(Visible(Path.GetFileName(_Destination)));

        private bool _DestinationExists;
        // a file is there now: it is replaced only by checking Replace (No by default)
        public bool DestinationExists
        {
            get => _DestinationExists;
            private set
            {
                this.RaiseAndSetIfChanged(ref _DestinationExists, value);
                this.RaisePropertyChanged(nameof(ShowsReplaceNeeded));
                WriteCommand.Refresh();
            }
        }
        public string ExistsText => TransferFileWording.Failure(TransferFileProblem.Exists).Message;

        private bool _ReplaceConfirmed;
        public bool ReplaceConfirmed
        {
            get => _ReplaceConfirmed;
            set
            {
                this.RaiseAndSetIfChanged(ref _ReplaceConfirmed, value);
                this.RaisePropertyChanged(nameof(ShowsReplaceNeeded));
                WriteCommand.Refresh();
            }
        }
        // why Write is not available: the existing file is not to be replaced yet
        public bool ShowsReplaceNeeded => DestinationExists && !ReplaceConfirmed;

        // the passphrase and its repetition, typed into password boxes; never shown, kept only until the write begins, cleared at
        // every end of the workflow
        private string _Passphrase = string.Empty;
        private string _PassphraseAgain = string.Empty;
        public string Passphrase
        {
            get => _Passphrase;
            set => this.RaiseAndSetIfChanged(ref _Passphrase, value ?? string.Empty);
        }
        public string PassphraseAgain
        {
            get => _PassphraseAgain;
            set => this.RaiseAndSetIfChanged(ref _PassphraseAgain, value ?? string.Empty);
        }

        // Write the settings package: an editor's unsaved change refuses still; the passphrase's rules (the core's) and its
        // repetition; the file judged again (it may have appeared or changed since the dialog); then the core's export to it
        // (TransferExportFlow: the saved folder read again now, each chosen secret read once, the package made, written to a new
        // owner-only temporary file beside it, read back and verified by the shared reader before it takes the name), on a thread
        // of its own. Nothing in the settings folder is written
        public void Write()
        {
            if (!IsExportReview || !CanAct || _Choices == null || _Destination == null || (DestinationExists && !ReplaceConfirmed))
            {
                return;
            }
            if (_Facts.HasUnsavedChanges())
            {
                SetProblem(F.ExportUnsaved);
                return;
            }
            string? Typed = null;
            if (_Choices.Encrypted)
            {
                string First = Passphrase;
                string Again = PassphraseAgain;
                if (TransferPassphrase.Check(First) is TransferFailure Weak)
                {
                    Passphrase = string.Empty;
                    PassphraseAgain = string.Empty;
                    SetProblem(Weak.Message);
                    return;
                }
                if (!string.Equals(First, Again, StringComparison.Ordinal))
                {
                    Passphrase = string.Empty;
                    PassphraseAgain = string.Empty;
                    SetProblem(F.PassphrasesDiffer);
                    return;
                }
                Typed = First;
            }
            if (TransferPackageFile.CheckDestination(_Destination, ConfigPath, out string FullPath, out bool Exists) is TransferFileFailure Changed)
            {
                SetProblem(Changed.Message);
                return;
            }
            if (Exists && !DestinationExists)
            {
                //a file appeared since the dialog: replaced only by checking Replace
                UseDestination(FullPath, true);
                SetProblem(ExistsText, MessageSeverity.Warning);
                return;
            }
            bool Replace = Exists && ReplaceConfirmed;
            Passphrase = string.Empty;
            PassphraseAgain = string.Empty;
            SetProblem(null);
            TransferExportSelection Selection = _Choices.Selection();
            string Folder = ConfigPath;
            RunStep("export", _Choices.Encrypted ? F.WritingEncrypted : F.Writing,
                () => TransferExportFlow.Export(Folder, Selection, Typed, FullPath, Replace), Exported);
        }

        private void Exported(TransferExportOutcome Outcome)
        {
            ExportFailed = !Outcome.Written;
            SetResult(null, Outcome.Message, Outcome.Written ? MessageSeverity.Info : MessageSeverity.Error, Array.Empty<string>(), Array.Empty<string>());
            Stage = TransferStage.ExportResult;
        }

        // Back to the choices (from the review, or after an export that wrote nothing): nothing is written
        public void BackToChoices()
        {
            if (!(IsExportReview || IsExportResult) || !CanAct || _Choices == null)
            {
                return;
            }
            Passphrase = string.Empty;
            PassphraseAgain = string.Empty;
            SetProblem(null);
            ExportFailed = false;
            Stage = TransferStage.ExportChoices;
            ChoicesChanged(null);
        }

        // ---- import ----

        // Import settings…: the open dialog, then the core's bounded read of the chosen file and the shared reader, on a thread of
        // its own. A cancelled dialog changes nothing
        public async void BeginImport()
        {
            if (!IsStart || !CanAct)
            {
                return;
            }
            Notice = null;
            TransferPick Picked = await Pick(PickOpen);
            if (_Detached || !IsStart)
            {
                return;
            }
            switch (Picked.Kind)
            {
                case TransferPickKind.Cancelled:
                    return;
                case TransferPickKind.Unavailable:
                    Say(W.PickerUnavailable, MessageSeverity.Error);
                    return;
                case TransferPickKind.NotLocal:
                    Say(W.NotLocal, MessageSeverity.Error);
                    return;
            }
            string Chosen = Picked.FullPath!;
            RunStep("read", W.Reading, () => Read(Chosen), Opened);
        }

        // the package's file within the limit, and the shared reader's answer
        private static (TransferFileFailure? Failure, TransferReadResult? Read) Read(string Chosen)
        {
            if (TransferPackageFile.CheckSource(Chosen, out string FullPath) is TransferFileFailure Refused)
            {
                return (Refused, null);
            }
            byte[]? Bytes = TransferPackageFile.Read(FullPath, out TransferFileFailure? Unread);
            return Bytes == null ? (Unread, null) : (null, TransferPackageReader.Open(Bytes));
        }

        private void Opened((TransferFileFailure? Failure, TransferReadResult? Read) Answer)
        {
            if (Answer.Failure != null)
            {
                Say(Answer.Failure.Message, MessageSeverity.Error);
                return;
            }
            TransferReadResult Read = Answer.Read!;
            if (Read.Package != null)
            {
                ChooseImport(Read.Package);
                return;
            }
            if (Read.Locked == null)
            {
                Say(Read.Failure!.Message, MessageSeverity.Error);
                return;
            }
            _Locked = Read.Locked;
            ImportPassphrase = string.Empty;
            SetProblem(null);
            Stage = TransferStage.ImportPassphrase;
        }

        private string _ImportPassphrase = string.Empty;
        // an encrypted package's passphrase, typed into a password box; never shown, cleared when it is checked
        public string ImportPassphrase
        {
            get => _ImportPassphrase;
            set => this.RaiseAndSetIfChanged(ref _ImportPassphrase, value ?? string.Empty);
        }

        // Open the package: one derivation of the passphrase typed and the package's decryption (the core's: a wrong passphrase and
        // a changed package are one sentence), on a thread of its own
        public void Unlock()
        {
            if (!IsImportPassphrase || !CanAct || _Locked == null)
            {
                return;
            }
            string Typed = ImportPassphrase;
            ImportPassphrase = string.Empty;
            SetProblem(null);
            TransferLockedPackage Locked = _Locked;
            RunStep("unlock", F.Unlocking, () => TransferPackageReader.Unlock(Locked, Typed), Unlocked);
        }

        private void Unlocked(TransferReadResult Read)
        {
            if (Read.Package != null)
            {
                _Locked = null;
                ChooseImport(Read.Package);
                return;
            }
            SetProblem(Read.Failure!.Message);
        }

        // the package's facts and the shared selection: every entry and every carried secret at first
        private void ChooseImport(TransferPackage Package)
        {
            _Package = Package;
            TransferImportSelection Selection = new TransferImportSelection(Package);
            _Selection = Selection;
            PackageText = Visible(TransferImportWording.PackageWords(Package));
            this.RaisePropertyChanged(nameof(CameByBeam));
            HoldsText = F.Holds(Selection.Files.Count, Selection.Searches.Count, Selection.Secrets.Count);
            NotOffered = Array.Empty<string>();
            FillChoices(
                Selection.Files.Select(Kind => new TransferChoice(TransferImportSelection.FileName(Kind), TransferImportSelection.FileName(Kind), false,
                    () => Selection.IsChosen(Kind), Chosen => { Selection.Choose(Kind, Chosen); return null; }, () => true, () => null, ChoicesChanged)),
                Selection.Searches.Select(Name => new TransferChoice(Visible(Name), Visible(Name), false,
                    () => Selection.IsChosen(Name), Chosen => { Selection.Choose(Name, Chosen); return null; }, () => true, () => null, ChoicesChanged)),
                Selection.Secrets.Select(Secret => new TransferChoice(SecretLabel(Secret), W.SecretName(SecretLabel(Secret)), true,
                    () => Selection.IsChosen(Secret), Chosen => Selection.Choose(Secret, Chosen),
                    () => Selection.IsChosen(Secret) || Selection.SecretNote(Secret) == null,
                    () => Selection.IsChosen(Secret) ? null : Selection.SecretNote(Secret), ChoicesChanged)));
            SetProblem(null);
            Stage = TransferStage.ImportChoices;
        }

        private string? _PackageText;
        private string? _HoldsText;
        // the package's version and form, in the core's words
        public string? PackageText
        {
            get => _PackageText;
            private set => this.RaiseAndSetIfChanged(ref _PackageText, value);
        }
        // how many files and secrets it holds
        public string? HoldsText
        {
            get => _HoldsText;
            private set => this.RaiseAndSetIfChanged(ref _HoldsText, value);
        }

        // Show what the import would change (and Show the preview again): the core's candidate and preview, from the saved folder
        // as it is now and these choices, on a thread of its own; nothing is written
        public void ShowPreview()
        {
            if (!(IsImportChoices || (IsImportResult && CanShowPreviewAgain)) || !CanAct || _Package == null || _Selection == null)
            {
                return;
            }
            // since v0.4.0's phase 22b (D151): what arrived by Beam, unused for 15 minutes, is gone
            if (!ReceivedStillUsable())
            {
                return;
            }
            TransferPackage Package = _Package;
            TransferImportChoices Choices = _Selection.Choices();
            string Folder = ConfigPath;
            SetProblem(null);
            RunStep("preview", W.BuildingPreview, () => TransferImport.Preview(Folder, Package, Choices, SearchPlace.Tab), Previewed);
        }

        private void Previewed(TransferPreview Preview)
        {
            _Preview = Preview;
            var Parts = new List<TransferPreviewPart>
            {
                new TransferPreviewPart(W.PackageHeading, new[] { Preview.PackageWords }, null),
                new TransferPreviewPart(W.FilesPart, Preview.Files.Select(File => File.Words)
                    .Concat(Preview.Preserved.Count > 0 || Preview.Files.Any(File => File.IsSearch) ? new[] { TransferImportWording.OthersNotTouched } : Array.Empty<string>()).ToList(), null),
                new TransferPreviewPart(W.KeptPart, Preview.Kept.Select(Kept => TransferImportWording.Kept(Kept.File, Kept.Key)).ToList(), null),
                new TransferPreviewPart(W.SecretsPart, Preview.Secrets.SelectMany(Secret => Secret.Words).ToList(), null),
                new TransferPreviewPart(W.OutputToPart, Preview.OutputTo.Words, null),
                new TransferPreviewPart(W.WarningsPart, Preview.Warnings.Concat(Preview.Findings.Select(TransferImportWording.Validation)).ToList(), MessageSeverity.Warning),
                new TransferPreviewPart(W.RefusalsPart, Preview.Refusals.Select(Refusal => Refusal.Message).ToList(), MessageSeverity.Error),
                new TransferPreviewPart(W.BackupPart, new[] { Preview.BackupWords }, null),
                new TransferPreviewPart(W.AfterPart, Preview.RestartWords, null)
            };
            PreviewParts.Clear();
            foreach (TransferPreviewPart Part in Parts.Where(Part => Part.Lines.Count > 0))
            {
                PreviewParts.Add(new TransferPreviewPart(Part.Heading, Part.Lines.Select(Visible).ToList(), Part.Severity));
            }
            IsConfirmingApply = false;
            this.RaisePropertyChanged(nameof(CanApply));
            this.RaisePropertyChanged(nameof(ShowsCantApply));
            CanShowPreviewAgain = false;
            Stage = TransferStage.ImportPreview;
            RefreshCommands();
        }

        // the preview's parts that have a sentence, in the core's order
        public ObservableCollection<TransferPreviewPart> PreviewParts { get; } = new();
        // the core says the preview can be applied
        public bool CanApply => _Preview?.CanApply ?? false;
        public bool ShowsCantApply => IsImportPreview && _Preview != null && !_Preview.CanApply;

        private bool _IsConfirmingApply;
        // the question before the apply is shown (Don't apply is its first choice)
        public bool IsConfirmingApply
        {
            get => _IsConfirmingApply;
            private set
            {
                this.RaiseAndSetIfChanged(ref _IsConfirmingApply, value);
                RefreshCommands();
            }
        }

        // Apply the import…: the question, nothing else
        public void AskToApply()
        {
            if (!IsImportPreview || !CanAct || !CanApply)
            {
                return;
            }
            IsConfirmingApply = true;
        }

        // Don't apply (or Escape): the question closes, nothing is written
        public void DontApply()
        {
            IsConfirmingApply = false;
        }

        // Apply now: the preview shown, once (the card keeps it no longer), with this process's facts as they are now (the core
        // refuses, before its lock and with nothing written, an unsaved change, a refresh and the monitoring's start), through the
        // core's apply on a thread of its own: it can't be cancelled, and ends applied or rolled back
        public void ApplyNow()
        {
            if (!IsImportPreview || !CanAct || !IsConfirmingApply || _Preview == null)
            {
                return;
            }
            if (!ReceivedStillUsable())
            {
                return;
            }
            TransferPreview Preview = _Preview;
            _Preview = null;
            IsConfirmingApply = false;
            bool Unsaved = _Facts.HasUnsavedChanges();
            bool Refreshing = _Facts.IsRefreshing();
            var Host = new TransferApplyHost(() => Unsaved, () => Refreshing, _Facts.IsMonitoringStarting);
            RunStep("apply", F.Applying, () => TransferApply.Apply(Preview, Preview.Revision, Host), AppliedResult);
        }

        // the core's result of the last apply (tests)
        internal TransferApplyResult? LastApply { get; private set; }

        private void AppliedResult(TransferApplyResult Result)
        {
            LastApply = Result;
            switch (Result.Outcome)
            {
                case TransferApplyOutcome.Applied:
                    SetResult(null, Result.Message, MessageSeverity.Info, Result.Warnings, Result.RestartWords);
                    break;
                case TransferApplyOutcome.FailedNotRestored:
                    SetResult(F.ManualRecovery, Result.Message, MessageSeverity.Error, Array.Empty<string>(), Array.Empty<string>());
                    break;
                default:
                    SetResult(null, Result.Message, MessageSeverity.Error, Array.Empty<string>(), Array.Empty<string>());
                    break;
            }
            //a refused apply wrote nothing: a new preview of the same choices may be applied
            CanShowPreviewAgain = Result.Outcome == TransferApplyOutcome.Refused;
            // since v0.4.0's phase 22b (D151): what arrived by Beam is discarded once it was applied or the apply failed
            if (Result.Outcome != TransferApplyOutcome.Refused)
            {
                StopBeamTimer();
                _Received?.Discard();
                _Received = null;
            }
            PreviewParts.Clear();
            Stage = TransferStage.ImportResult;
            if (Result.Applied)
            {
                Applied?.Invoke();
            }
        }

        // Change what is imported: the choices again; the next preview is built again
        public void ChangeChoices()
        {
            if (!IsImportPreview || !CanAct || _Selection == null)
            {
                return;
            }
            _Preview = null;
            PreviewParts.Clear();
            IsConfirmingApply = false;
            Stage = TransferStage.ImportChoices;
            ChoicesChanged(null);
        }

        // ---- the end of the workflow ----

        // Cancel (Escape) and Done: the card's start again; nothing of the workflow is kept (choices, package, preview, passphrase)
        public void Cancel()
        {
            if (!CanAct)
            {
                return;
            }
            // since v0.4.0's phase 22b (D151): Cancel stops a send or a receiver first; their end is shown, then Done
            if (CancelBeamFirst())
            {
                return;
            }
            DiscardBeam();
            _Choices = null;
            _Destination = null;
            _Package = null;
            _Locked = null;
            _Selection = null;
            _Preview = null;
            Passphrase = string.Empty;
            PassphraseAgain = string.Empty;
            ImportPassphrase = string.Empty;
            FillChoices(Array.Empty<TransferChoice>(), Array.Empty<TransferChoice>(), Array.Empty<TransferChoice>());
            PreviewParts.Clear();
            NotOffered = Array.Empty<string>();
            PackageText = null;
            HoldsText = null;
            DestinationExists = false;
            ReplaceConfirmed = false;
            IsConfirmingApply = false;
            CanShowPreviewAgain = false;
            ExportFailed = false;
            SetProblem(null);
            SetResult(null, string.Empty, MessageSeverity.Info, Array.Empty<string>(), Array.Empty<string>());
            ResultText = null;
            Notice = null;
            Stage = TransferStage.Start;
            RaiseExportFacts();
            this.RaisePropertyChanged(nameof(DestinationText));
            this.RaisePropertyChanged(nameof(CanApply));
            this.RaisePropertyChanged(nameof(ShowsCantApply));
        }

        // ---- helpers ----

        // a file dialog of the view's, once at a time; none: not available
        private async Task<TransferPick> Pick(Func<Task<TransferPick>>? Dialog)
        {
            if (Dialog == null)
            {
                return new TransferPick(TransferPickKind.Unavailable);
            }
            _Picking = true;
            RefreshCommands();
            try
            {
                TransferPick Picked = await Dialog();
                return Picked.Kind == TransferPickKind.Chosen && string.IsNullOrEmpty(Picked.FullPath) ? new TransferPick(TransferPickKind.NotLocal) : Picked;
            }
            finally
            {
                _Picking = false;
                RefreshCommands();
            }
        }

        // a text as the card shows it: every control character replaced (a name another program wrote may hold one)
        internal static string Visible(string Text) => new string(Text.Select(C => char.IsControl(C) ? '�' : C).ToArray());

        private void RefreshCommands()
        {
            ExportCommand.Refresh();
            ImportCommand.Refresh();
            CancelCommand.Refresh();
            DoneCommand.Refresh();
            IncludeAllSearchesCommand.Refresh();
            LeaveAllSearchesOutCommand.Refresh();
            ChooseFileCommand.Refresh();
            WriteCommand.Refresh();
            BackToChoicesCommand.Refresh();
            UnlockCommand.Refresh();
            ShowPreviewCommand.Refresh();
            ApplyCommand.Refresh();
            ApplyNowCommand.Refresh();
            DontApplyCommand.Refresh();
            ChangeChoicesCommand.Refresh();
            ShowPreviewAgainCommand.Refresh();
            RefreshBeamCommands();
            this.RaisePropertyChanged(nameof(ShowsCantApply));
        }

        public override string ToString() => "TransferViewModel " + Stage + (IsBusy ? " (busy)" : string.Empty);
    }
}
