using System.Security.Claims;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronLibrary.function.Transfer.Files;
using CampertronLibrary.function.Transfer.Flow;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Net.Http.Headers;

namespace CampertronWeb.Pages
{
    // Export and Import in the web UI (v0.4.0's phase 19, D139; business-rules-settings §47; v0.4.0-settings-transfer.md §Web
    // adapter): the shared transfer core's web adapter, as the interactive console's and the desktop GUI's are, at
    // /settings/transfer, which the system page's card leads to (Settings > System, as in the desktop GUI). Every rule is the core's:
    // what a package may hold and why a secret can't be chosen (TransferExport.Offer, TransferExportChoices), the package, its
    // encryption, its verification and the passphrase's rules (TransferExportFlow.Package, TransferPassphrase, TransferPackageReader),
    // what of a package is taken (TransferImportSelection), the candidate, the outputTo gate, the preview and its revision
    // (TransferImport.Preview), and the apply with its lock, backup set, secret files, order, read-back and rollback
    // (TransferApply.Apply). This page holds no allow-list, cryptography, YAML edit, validation, writer, secret file, backup, lock or
    // rollback, and no word a step of the other UIs shows.
    //  - A GET only shows the session's step: it reads, writes, makes, starts and stops nothing (no secret, package, upload, lock or
    //    backup). Every action is a POST with the antiforgery token (Razor Pages' own check, ER-38) and the step's token the page
    //    showed ("state"), then a redirect to the page, so a reload sends nothing again; a page that is out of date does nothing.
    //    Every POST to the page is limited per client (CampertronWebHost.TransferActionsPerClient), a passphrase's check and a
    //    package made also together for all clients (PassphraseChecksPerClient, PassphraseChecksInAll).
    //  - The session's step and its choices, an uploaded package and its preview are in the workspace's memory only
    //    (WebTransferSession): never in the address, a cookie or on the disk; gone after 15 minutes unused, at the session's end and
    //    at a restart. A passphrase is a password field sent in the one POST that uses it, never written back into a page, kept or
    //    shown.
    //  - One step at a time in the web UI (WebTransfer): a second one, of any session, is refused in fixed words.
    //  - Export: refused while the session's settings or search forms hold an unsaved change; the core's choices from the saved
    //    folder; the review; the passphrase twice with a secret; a confirmation (unchecked by default); then the core's package,
    //    made in memory, verified, and answered as a download (attachment, no-store, the shared suggested name); nothing is kept.
    //  - Import: one file uploaded (WebTransferUploads: in memory, the core's bounded read); the passphrase of an encrypted one; the
    //    core's selection; the preview; a confirmation (unchecked by default); the core's apply of the preview shown, once, with
    //    this session's facts. An apply ends applied or rolled back: a browser that goes away or a web mode that stops waits for it.
    public sealed class TransferModel : PageModel
    {
        internal const string Address = "/settings/transfer";
        internal const string ConfirmValue = "yes";

        private readonly WebHostSettings _Settings;
        private readonly IHostApplicationLifetime _Lifetime;

        public TransferModel(WebHostSettings Settings, IHostApplicationLifetime Lifetime)
        {
            _Settings = Settings;
            _Lifetime = Lifetime;
        }

        private WebSettingsWorkspaces _Workspaces => HttpContext.RequestServices.GetRequiredService<WebSettingsWorkspaces>();
        private WebTransfer _Transfer => HttpContext.RequestServices.GetRequiredService<WebTransfer>();
        private WebMonitoring _Monitoring => HttpContext.RequestServices.GetRequiredService<WebMonitoring>();

        internal WebTransferSession Session { get; private set; } = null!;
        public string? FocusId { get; private set; }
        internal string? Notice { get; private set; }
        internal string NoticeSeverity { get; private set; } = MessageSeverity.Error;
        internal bool ExpiredNow { get; private set; }

        // the suggested name of the download (the core's, D139)
        internal static string SuggestedName => TransferPackageFile.SuggestedFileName;

        // ---- showing ----

        public async Task<IActionResult> OnGetAsync()
        {
            WebSettingsWorkspaces.Workspace Space = await Open();
            (FocusId, Notice, string? Severity) = Session.TakeAfter();
            NoticeSeverity = Severity ?? MessageSeverity.Error;
            if (ExpiredNow)
            {
                Notice = WebTransferWording.Expired;
                NoticeSeverity = MessageSeverity.Warning;
                FocusId = "page-notice";
            }
            FocusId ??= HeadingId(Session.Stage);
            return Page();
        }

        internal static string HeadingId(WebTransferStage Stage) => Stage switch
        {
            WebTransferStage.Start => "transfer-heading",
            WebTransferStage.ImportResult => "result",
            WebTransferStage.ExportDone => "result",
            _ => "step-heading"
        };

        // ---- export ----

        // Export settings…: the saved folder's offer (no secret read) in the core's choices; refused with an unsaved change
        public async Task<IActionResult> OnPostExportAsync()
        {
            WebSettingsWorkspaces.Workspace Space = await Open();
            if (!Session.AtRest || !Session.IsCurrent(Request.Form["state"]))
            {
                return Stale();
            }
            if (Space.HasUnsavedChanges)
            {
                return Done(null, TransferFlowWording.ExportUnsaved);
            }
            var Choices = new TransferExportChoices(TransferExport.Offer(_Settings.SettingsFolder));
            if (!Choices.HasAnything)
            {
                return Done(null, TransferFlowWording.NothingToExport);
            }
            Session.BeginExport(Choices);
            return Done("step-heading");
        }

        // the export's choices as the page sent them (every check box it showed), then Continue, Include every search file or
        // Leave every search file out
        public async Task<IActionResult> OnPostChooseAsync()
        {
            WebSettingsWorkspaces.Workspace Space = await Open();
            TransferExportChoices? Choices = Session.Choices;
            if (Session.Stage != WebTransferStage.ExportChoices || Choices == null || !Session.IsCurrent(Request.Form["state"]))
            {
                return Stale();
            }
            HashSet<string> Files = Values("file");
            HashSet<string> Searches = Values("search");
            HashSet<string> Secrets = Values("secret");
            foreach (TransferEntryKind Kind in Choices.Files)
            {
                Choices.Choose(Kind, Files.Contains(TransferExportChoices.FileName(Kind)));
            }
            foreach (string Name in Choices.Searches)
            {
                Choices.Choose(Name, Searches.Contains(Name));
            }
            string? Note = null;
            foreach (TransferSecretKind Secret in TransferExportChoices.Secrets)
            {
                Note ??= Choices.Choose(Secret, Secrets.Contains(Secret.ToString()))?.Message;
            }
            string? Action = Request.Form["action"];
            if (Action is "all" or "none")
            {
                Choices.ChooseAllSearches(Action == "all");
                Session.ToExportStage(WebTransferStage.ExportChoices);
                return Done("searches-heading");
            }
            if (Note != null)
            {
                Session.ToExportStage(WebTransferStage.ExportChoices);
                return Done(null, Note);
            }
            if (Choices.Problem is TransferFailure Nothing)
            {
                Session.ToExportStage(WebTransferStage.ExportChoices);
                return Done(null, Nothing.Message);
            }
            Session.ToExportStage(WebTransferStage.ExportReview);
            return Done("step-heading");
        }

        // Back to the choices: nothing is made
        public async Task<IActionResult> OnPostBackAsync()
        {
            WebSettingsWorkspaces.Workspace Space = await Open();
            if (!Session.IsCurrent(Request.Form["state"]))
            {
                return Stale();
            }
            switch (Session.Stage)
            {
                case WebTransferStage.ExportReview when Session.Choices != null:
                    Session.ToExportStage(WebTransferStage.ExportChoices);
                    return Done("step-heading");
                case WebTransferStage.ImportPreview when Session.Selection != null:
                    Session.BackToImportChoices(Now);
                    return Done("step-heading");
                default:
                    return Stale();
            }
        }

        // Download the settings package: the confirmation, the passphrase's rules and the two passphrases the same, then the core's
        // package of the choices (the saved folder read again, each chosen secret read once), made in memory and verified, answered
        // as a download; nothing is kept. An unsaved change refuses it again here
        public async Task<IActionResult> OnPostDownloadAsync()
        {
            WebSettingsWorkspaces.Workspace Space = await Open();
            TransferExportChoices? Choices = Session.Choices;
            if (Session.Stage != WebTransferStage.ExportReview || Choices == null || !Session.IsCurrent(Request.Form["state"]))
            {
                return Stale();
            }
            if (Space.HasUnsavedChanges)
            {
                return Done(null, TransferFlowWording.ExportUnsaved);
            }
            if (!string.Equals(Request.Form["confirm"], ConfirmValue, StringComparison.Ordinal))
            {
                return Done(null, WebTransferWording.DownloadNotConfirmed);
            }
            string? Passphrase = null;
            if (Choices.Encrypted)
            {
                string First = Request.Form["passphrase"].ToString();
                string Again = Request.Form["passphraseAgain"].ToString();
                if (TransferPassphrase.Check(First) is TransferFailure Weak)
                {
                    return Done(null, Weak.Message);
                }
                if (!string.Equals(First, Again, StringComparison.Ordinal))
                {
                    return Done(null, TransferFlowWording.PassphrasesDiffer);
                }
                Passphrase = First;
            }
            if (_Transfer.TryBegin(WebTransferStepKind.Export) is not WebTransfer.Step Step)
            {
                return Done(null, _Transfer.IsShuttingDown ? WebTransferWording.ShuttingDown : WebTransferWording.Busy);
            }
            TransferExportPackage Made;
            try
            {
                TransferExportSelection Selection = Choices.Selection();
                string Folder = _Settings.SettingsFolder;
                string? Typed = Passphrase;
                Made = await Task.Run(() => TransferExportFlow.Package(Folder, Selection, Typed));
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return Done(null, WebTransferWording.Unexpected(ex.GetType().Name));
            }
            finally
            {
                Passphrase = null;
                _Transfer.End(Step);
            }
            if (Made.Bytes == null)
            {
                return Done(null, Made.Outcome.Message);
            }
            Session.Exported(Made.Outcome.Message);
            return Package(Made.Bytes);
        }

        // the package as a download: an attachment of a type no browser shows, with the shared suggested name, never kept by a
        // browser or a proxy (no-store; no validator, no range): the bytes are the core's, written once into the response
        private FileContentResult Package(byte[] Bytes)
        {
            Response.Headers.CacheControl = "no-store";
            Response.Headers.Pragma = "no-cache";
            Response.Headers.Expires = "0";
            return new FileContentResult(Bytes, "application/octet-stream")
            {
                FileDownloadName = SuggestedName,
                EnableRangeProcessing = false
            };
        }

        // ---- import ----

        // Import settings…: the upload's step; nothing is read yet
        public async Task<IActionResult> OnPostImportAsync()
        {
            await Open();
            if (!Session.AtRest || !Session.IsCurrent(Request.Form["state"]))
            {
                return Stale();
            }
            Session.BeginImport();
            return Done("step-heading");
        }

        // Read the settings package: the one file's bytes as the core's bounded read gave them (WebTransferUploads), opened by the
        // core's reader: a plain one read, an encrypted one waiting for its passphrase, or the core's refusal
        public async Task<IActionResult> OnPostUploadAsync()
        {
            await Open();
            if (Session.Stage != WebTransferStage.ImportUpload || !Session.IsCurrent(Request.Form["state"]))
            {
                return Stale();
            }
            WebTransferUpload? Upload = HttpContext.Features.Get<WebTransferUpload>();
            if (Upload == null || Upload.Problem == WebUploadProblem.NoFile)
            {
                return Done("upload-file", WebTransferWording.NoFile);
            }
            if (Upload.Bytes == null)
            {
                return Done("upload-file", Upload.Refused!.Message);
            }
            if (_Transfer.TryBegin(WebTransferStepKind.Read) is not WebTransfer.Step Step)
            {
                return Done(null, _Transfer.IsShuttingDown ? WebTransferWording.ShuttingDown : WebTransferWording.Busy);
            }
            TransferReadResult Opened;
            try
            {
                byte[] Bytes = Upload.Bytes;
                Opened = await Task.Run(() => TransferPackageReader.Open(Bytes));
            }
            finally
            {
                _Transfer.End(Step);
            }
            if (HttpContext.RequestAborted.IsCancellationRequested)
            {
                //the browser went away before the package was read: nothing of it is kept
                return new EmptyResult();
            }
            if (Opened.Package != null)
            {
                Session.Read(Opened.Package, Now);
                return Done("step-heading");
            }
            if (Opened.Locked != null)
            {
                Session.NeedsPassphrase(Opened.Locked, Now);
                return Done("step-heading");
            }
            return Done("upload-file", Opened.Failure!.Message);
        }

        // Open the package: one derivation of the passphrase typed and the package's decryption (the core's: a wrong passphrase and a
        // changed package are one sentence)
        public async Task<IActionResult> OnPostUnlockAsync()
        {
            await Open();
            TransferLockedPackage? Locked = Session.Locked;
            if (Session.Stage != WebTransferStage.ImportPassphrase || Locked == null || !Session.IsCurrent(Request.Form["state"]))
            {
                return Stale();
            }
            if (_Transfer.TryBegin(WebTransferStepKind.Unlock) is not WebTransfer.Step Step)
            {
                return Done(null, _Transfer.IsShuttingDown ? WebTransferWording.ShuttingDown : WebTransferWording.Busy);
            }
            TransferReadResult Read;
            try
            {
                string Typed = Request.Form["passphrase"].ToString();
                Read = await Task.Run(() => TransferPackageReader.Unlock(Locked, Typed));
            }
            finally
            {
                _Transfer.End(Step);
            }
            if (HttpContext.RequestAborted.IsCancellationRequested)
            {
                return new EmptyResult();
            }
            if (Read.Package == null)
            {
                return Done("passphrase", Read.Failure!.Message);
            }
            Session.Read(Read.Package, Now);
            return Done("step-heading");
        }

        // Show what the import would change: the choices as the page sent them (every check box it showed) in the core's selection,
        // then, for Show, the core's candidate and preview from the saved folder as it is now; nothing is written. Include every
        // search file and Leave every search file out stay on the choices
        public async Task<IActionResult> OnPostSelectAsync()
        {
            await Open();
            TransferImportSelection? Selection = Session.Selection;
            TransferPackage? Package = Session.Package;
            if (Session.Stage != WebTransferStage.ImportChoices || Selection == null || Package == null || !Session.IsCurrent(Request.Form["state"]))
            {
                return Stale();
            }
            HashSet<string> Files = Values("file");
            HashSet<string> Searches = Values("search");
            HashSet<string> Secrets = Values("secret");
            foreach (TransferEntryKind Kind in Selection.Files)
            {
                Selection.Choose(Kind, Files.Contains(TransferImportSelection.FileName(Kind)));
            }
            foreach (string Name in Selection.Searches)
            {
                Selection.Choose(Name, Searches.Contains(Name));
            }
            string? Note = null;
            foreach (TransferSecretKind Secret in Selection.Secrets)
            {
                Note ??= Selection.Choose(Secret, Secrets.Contains(Secret.ToString()));
            }
            string? Action = Request.Form["action"];
            if (Action is "all" or "none")
            {
                Selection.ChooseAllSearches(Action == "all");
                Session.BackToImportChoices(Now);
                return Done("searches-heading");
            }
            if (Note != null)
            {
                Session.BackToImportChoices(Now);
                return Done(null, Note);
            }
            return await BuildPreview(Package, Selection);
        }

        // Show the preview again (after a refused apply): a new preview of the same choices
        public async Task<IActionResult> OnPostAgainAsync()
        {
            await Open();
            TransferImportSelection? Selection = Session.Selection;
            TransferPackage? Package = Session.Package;
            if (Session.Stage != WebTransferStage.ImportResult || Session.Result?.CanPreviewAgain != true || Selection == null || Package == null
                || !Session.IsCurrent(Request.Form["state"]))
            {
                return Stale();
            }
            return await BuildPreview(Package, Selection);
        }

        private async Task<IActionResult> BuildPreview(TransferPackage Package, TransferImportSelection Selection)
        {
            if (_Transfer.TryBegin(WebTransferStepKind.Preview) is not WebTransfer.Step Step)
            {
                return Done(null, _Transfer.IsShuttingDown ? WebTransferWording.ShuttingDown : WebTransferWording.Busy);
            }
            TransferPreview Preview;
            try
            {
                TransferImportChoices Choices = Selection.Choices();
                string Folder = _Settings.SettingsFolder;
                Preview = await Task.Run(() => TransferImport.Preview(Folder, Package, Choices, SearchPlace.Tab));
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return Done(null, WebTransferWording.Unexpected(ex.GetType().Name));
            }
            finally
            {
                _Transfer.End(Step);
            }
            if (HttpContext.RequestAborted.IsCancellationRequested)
            {
                //the browser went away before the preview was shown: it is not kept
                return new EmptyResult();
            }
            Session.Previewed(Preview, Now);
            return Done("step-heading");
        }

        // Apply now: the confirmation, then the preview shown, once (the session keeps it no longer), with this session's facts as
        // they are now (an unsaved change in its forms, a refresh that runs, the monitoring while it starts; the core refuses before
        // its lock, with nothing written); a running, stopped or held monitoring and a manual search are no reason. From the core's
        // lock on it can't be cancelled: a browser that goes away, a sign-out or web mode's stop wait for its end
        public async Task<IActionResult> OnPostApplyAsync()
        {
            WebSettingsWorkspaces.Workspace Space = await Open();
            if (Session.Stage != WebTransferStage.ImportPreview || Session.Preview == null || !Session.IsCurrent(Request.Form["state"]))
            {
                return Stale();
            }
            if (!string.Equals(Request.Form["confirm"], ConfirmValue, StringComparison.Ordinal))
            {
                return Done("confirm-apply", WebTransferWording.ApplyNotConfirmed);
            }
            if (_Transfer.TryBegin(WebTransferStepKind.Apply) is not WebTransfer.Step Step)
            {
                return Done(null, _Transfer.IsShuttingDown ? WebTransferWording.ShuttingDown : WebTransferWording.Busy);
            }
            TransferApplyResult Result;
            try
            {
                TransferPreview? Preview = Session.TakePreview();
                if (Preview == null)
                {
                    return Stale();
                }
                MonitoringController Controller = _Monitoring.Controller;
                Func<bool> Unsaved = () => Space.HasUnsavedChanges;
                Func<bool> Starting = () => Controller.View().Busy is MonitoringControlBusy.Starting or MonitoringControlBusy.Restarting;
                using var Cancel = CancellationTokenSource.CreateLinkedTokenSource(HttpContext.RequestAborted, _Lifetime.ApplicationStopping);
                CancellationToken Token = Cancel.Token;
                //on a thread of its own, waited for to its end whatever happens to the request (never with its cancellation)
                Result = await Task.Run(() => _Transfer.Apply(Preview, Unsaved, Starting, Token), CancellationToken.None);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                Session.Applied(new WebTransferResult(null, WebTransferWording.Unexpected(ex.GetType().Name), MessageSeverity.Error, Array.Empty<string>(), Array.Empty<string>(), false), Now);
                return Done("result");
            }
            finally
            {
                _Transfer.End(Step);
            }
            Session.Applied(Result.Outcome switch
            {
                TransferApplyOutcome.Applied => new WebTransferResult(null, Result.Message, MessageSeverity.Info, Result.Warnings, Result.RestartWords, false),
                TransferApplyOutcome.FailedNotRestored => new WebTransferResult(TransferFlowWording.ManualRecovery, Result.Message, MessageSeverity.Error, Array.Empty<string>(), Array.Empty<string>(), false),
                TransferApplyOutcome.Refused => new WebTransferResult(null, Result.Message, MessageSeverity.Error, Array.Empty<string>(), Array.Empty<string>(), true),
                _ => new WebTransferResult(null, Result.Message, MessageSeverity.Error, Array.Empty<string>(), Array.Empty<string>(), false)
            }, Now);
            //the session's forms read the files again when their pages are shown, as after a change on disk
            return Done("result");
        }

        // ---- the end ----

        // Cancel and Done: the start again; nothing of the workflow is kept (choices, package, preview)
        public async Task<IActionResult> OnPostCancelAsync()
        {
            await Open();
            if (!Session.IsCurrent(Request.Form["state"]))
            {
                return Stale();
            }
            Session.End();
            return Done("transfer-heading");
        }

        // ---- helpers ----

        private DateTime Now => _Settings.UtcNow();

        // the values of a field as the page sent them (each check box's value), ordinal
        private HashSet<string> Values(string Name) => Request.Form[Name].Where(Value => Value != null).Select(Value => Value!).ToHashSet(StringComparer.Ordinal);

        // after an action: what the page shows once (its focus and a message), then the page again
        private IActionResult Done(string? Focus, string? Message = null, string? Severity = null)
        {
            Session.Acted(Message != null ? "page-notice" : Focus, Message, Message != null ? Severity ?? MessageSeverity.Error : null);
            return LocalRedirect(Address);
        }

        // a page that is out of date did nothing (or the session's uploaded package was kept too long and is gone)
        private IActionResult Stale()
        {
            Session.Acted("page-notice", ExpiredNow ? WebTransferWording.Expired : WebTransferWording.Stale, MessageSeverity.Warning);
            return LocalRedirect(Address);
        }

        // a text as the page shows it: every control character replaced (a name another program wrote, or the exporting version a
        // package says, may hold one)
        internal static string Visible(string Text) => new string(Text.Select(C => char.IsControl(C) ? '�' : C).ToArray());

        internal static string SecretLabel(TransferSecretKind Secret)
        {
            string Words = TransferWording.SecretWords(Secret);
            return char.ToUpperInvariant(Words[0]) + Words.Substring(1);
        }

        // the workspace of the session (or of the web UI without password protection) with its lock held until the response is
        // written, and its export or import with an uploaded package that was kept too long discarded
        private async Task<WebSettingsWorkspaces.Workspace> Open()
        {
            string Key = _Settings.Access.PasswordProtection
                ? User.FindFirstValue(CampertronWebHost.SessionClaim) ?? throw new InvalidOperationException("A signed-in request has no session.")
                : WebSettingsWorkspaces.OpenKey;
            WebSettingsWorkspaces.Workspace Space = _Workspaces.For(Key);
            await Space.Lock.WaitAsync(HttpContext.RequestAborted);
            HttpContext.Response.RegisterForDispose(new Release(Space.Lock));
            Session = Space.Transfer;
            ExpiredNow = Session.Expire(Now);
            return Space;
        }

        private sealed class Release : IDisposable
        {
            private SemaphoreSlim? _Lock;
            internal Release(SemaphoreSlim Lock) => _Lock = Lock;
            public void Dispose() => Interlocked.Exchange(ref _Lock, null)?.Release();
        }
    }
}
