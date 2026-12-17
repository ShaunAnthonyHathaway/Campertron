using System.Security.Claims;
using CampertronLibrary.function.Base;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronLibrary.function.Transfer.Beam.Flow;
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
    // Since v0.4.0's phase 23 (D154; business-rules-settings §51) Beam too, the shared flow's web adapter (Beam/Flow), as the console's
    // and the desktop GUI's are: Send settings by Beam… and Receive settings by Beam…, the receiver or the send the web UI's one
    // (WebBeam), owned by this session. Every rule is the flow's and the core's: the address, the port and the code (BeamFlowRules), the
    // states, limits and sentences, the Export's choices and package, and what arrives read by the shared reader and handed to this
    // page's own import steps, exactly as an uploaded package that was read: the same preview, its one-use revision, the confirmation
    // (unchecked by default) and the core's apply with this session's facts. No socket, protocol, package, reader or apply of its own.
    //  - Send: the Export's choices; the receiver's address (an IP address, never a name) and port; the review with the summary, the
    //    code in a password field and a confirmation, in the one POST that sends (the code is never kept, shown or written back); the
    //    send's steps as they go (the live page); its receipt, which says delivery only.
    //  - Receive: This computer only (checked) or Local network and one of this computer's own addresses (read when Receive settings by
    //    Beam… is chosen, matched by its exact text: never a request's address, header or forwarded value); the port (the flow's recommended one to start
    //    with); Start the receiver. While it listens: where, the port, the code (on this session's page only, kept out of the
    //    accessibility tree; read to assistive technology only after Spell the pairing code; copied only by Copy, where the browser
    //    gives the page a clipboard), the time left, the failed attempts, Stop the receiver. Its end, or what arrived, follows.
    //  - A GET only shows the step: once the activity ended, the page takes its end into the session's steps (what arrived into the
    //    import's); the live page's answer (?handler=progress) only looks and takes nothing. Every action is a POST with the step's
    //    token; Start the receiver and Send now count also with the key derivations (each leads to key derivations of 600,000
    //    iterations: a receiver's for each proof it checks, a send's own).
    // Since v0.6.1 (D188; ER-38, ER-50; business-rules-settings §51) Receive in Campertron's container is the flow's container
    // receive, and the page shows nothing of the native one: no scope, no list of addresses, no address of the container.
    //  - Two fields: the address the sender types and the host port the sender types (the flow's default one to start with). The address field's
    //    first text is proposed only from this owner's own POST of Receive settings by Beam…, after every request check (method,
    //    Host, Origin, the rate limits, the sign-in, the antiforgery token): the request's Host as the checks left it (a trusted
    //    proxy's forwarded Host only as the forwarded-headers step applied it; no header is read here), handed as a text to the
    //    flow's rule, which offers it only when it is a private-use IP address outside the container's own networks. A name,
    //    localhost and every other address leave the field empty; nothing is resolved, and what was refused is not shown.
    //  - Start the receiver: both fields judged by the flow's rules (their words at the field, the focus on the first problem,
    //    the typed texts kept); an address the rules accept only with a warning starts nothing until its check box, unchecked by
    //    default, is sent with that same address. The receiver listens inside the container on the fixed port: neither field,
    //    and no request, chooses where.
    //  - While it listens the page shows, and Copy copies, only what the flow's view gives: the advertised address and host port.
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
        private WebBeam _Beam => HttpContext.RequestServices.GetRequiredService<WebBeam>();

        // the session's key (the workspace's): the owner of the receiver or the send this page starts
        internal string Owner { get; private set; } = string.Empty;
        // Beam (D154): what the page shows of the session's receiver or send while it is on, the code while it is live (this
        // session's page only), the fields' problems shown once, another session's activity, and what the page tells its script
        internal WebBeamShown? Beam { get; private set; }
        internal string? Code { get; private set; }
        internal WebBeamFieldErrors? FieldErrors { get; private set; }
        internal bool BeamElsewhere { get; private set; }
        internal WebLiveView? Live { get; private set; }
        // Campertron runs in its container (D188): the page's Receive is the container's, the web UI's Beam's own word
        internal bool ContainerMode => _Beam.InContainer;
        // why a Send destination's kind can't be chosen here (D189: This computer in the container), or null
        internal string? DestinationUnavailable(BeamDestinationKind Kind) => _Beam.DestinationUnavailable(Kind);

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
            WebSettingsWorkspaces.Workspace Space = await Open(WithCode: true);
            (FocusId, Notice, string? Severity) = Session.TakeAfter();
            NoticeSeverity = Severity ?? MessageSeverity.Error;
            if (ExpiredNow)
            {
                Notice = ExpiredWords;
                NoticeSeverity = MessageSeverity.Warning;
                FocusId = "page-notice";
            }
            FieldErrors = Session.TakeFieldErrors();
            ShowBeam(Space);
            FocusId ??= HeadingId(Session.Stage);
            return Page();
        }

        // the page for its script (D109): as a GET shows it; an observation, which never renews the session's idle time
        public Task<IActionResult> OnGetViewAsync() => OnGetAsync();

        // the page's automatic progress (D109) while the session's receiver listens or its send runs: the state of the activity the
        // page shows (key: WebBeam's), as JSON; it only looks (and takes no end into the session's steps)
        public async Task<IActionResult> OnGetProgressAsync(string? key)
        {
            WebSettingsWorkspaces.Workspace Space = await Open(TakeEnd: false);
            return Content(_Beam.Observe(Owner, key, Space.Observe()).Json(), WebLive.ContentType);
        }

        internal static string HeadingId(WebTransferStage Stage) => Stage switch
        {
            WebTransferStage.Start => "transfer-heading",
            WebTransferStage.ImportResult => "result",
            WebTransferStage.ExportDone => "result",
            WebTransferStage.BeamListening or WebTransferStage.BeamSending or WebTransferStage.BeamSendResult or WebTransferStage.BeamReceiveResult => "status",
            _ => "step-heading"
        };

        private string ExpiredWords => Session.ExpiredCameByBeam ? BeamFlowWording.PackageExpired : WebTransferWording.Expired;

        // The live line of the session's receiver or send while it is on, as Open's one look found it (TakeBeamEnd): never a second
        // look, between which it could end. Every page of a step that goes on has it, also when its flow shows its end and that end
        // is not recorded yet: the page's script then finds the end (TD-97)
        private void ShowBeam(WebSettingsWorkspaces.Workspace Space)
        {
            BeamElsewhere = _Beam.OnElsewhere(Owner);
            if (Beam != null)
            {
                Live = new WebLiveView(Beam.Key, WebBeam.LiveState(Beam), WebBeam.LiveRank(Beam), Space.Observation, WebBeam.LiveView(Beam),
                    WebLive.Milliseconds(_Settings.LiveInterval), WebLive.Milliseconds(_Settings.LiveTimeout), WebTransferWording.Live);
            }
        }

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
            WebTransferStage At = Session.Stage;
            if (At is not (WebTransferStage.ExportChoices or WebTransferStage.BeamSendChoices) || Choices == null || !Session.IsCurrent(Request.Form["state"]))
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
            foreach (TransferSecretKind Secret in Choices.SecretsListed)
            {
                Note ??= Choices.Choose(Secret, Secrets.Contains(Secret.ToString()))?.Message;
            }
            string? Action = Request.Form["action"];
            if (Action is "all" or "none")
            {
                Choices.ChooseAllSearches(Action == "all");
                Session.ToExportStage(At);
                return Done("searches-heading");
            }
            if (Note != null)
            {
                Session.ToExportStage(At);
                return Done(null, Note);
            }
            if (Choices.Problem is TransferFailure Nothing)
            {
                Session.ToExportStage(At);
                return Done(null, Nothing.Message);
            }
            //Beam's send goes on to where the receiving Campertron is (D154, D189), the export to its review
            Session.ToExportStage(At == WebTransferStage.BeamSendChoices ? WebTransferStage.BeamSendDestination : WebTransferStage.ExportReview);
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
                case WebTransferStage.BeamSendDestination when Session.Choices != null:
                    Session.ToBeamStage(WebTransferStage.BeamSendChoices);
                    return Done("step-heading");
                case WebTransferStage.BeamSendTarget when Session.Choices != null:
                    Session.ToBeamStage(WebTransferStage.BeamSendDestination);
                    return Done("step-heading");
                case WebTransferStage.BeamSendReview when Session.Choices != null:
                    Session.ToBeamStage(WebTransferStage.BeamSendTarget);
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
                return Done(null, BusyWords);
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
                return Done(null, BusyWords);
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
                return Done(null, BusyWords);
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
            if (BeamPackageGone())
            {
                return Done(null, BeamFlowWording.PackageExpired, MessageSeverity.Warning);
            }
            if (_Transfer.TryBegin(WebTransferStepKind.Preview) is not WebTransfer.Step Step)
            {
                return Done(null, BusyWords);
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
            if (BeamPackageGone())
            {
                return Done(null, BeamFlowWording.PackageExpired, MessageSeverity.Warning);
            }
            if (_Transfer.TryBegin(WebTransferStepKind.Apply) is not WebTransfer.Step Step)
            {
                return Done(null, BusyWords);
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

        // ---- Beam (v0.4.0's phase 23, D154) ----

        internal const string ScopeField = "scope";
        internal const string ScopeThisComputer = "this";
        internal const string ScopeLocalNetwork = "network";
        // Send's destination (D189): the question's field and its two values, in the shared order
        internal const string DestinationField = "destination";
        internal const string DestinationThisComputer = "this";
        internal const string DestinationAnotherComputer = "another";
        // a container's receive (D188): the check box that goes with an address accepted only with a warning
        internal const string AcceptAddressField = "acceptAddress";
        private static string DefaultHostPort => BeamContainerRules.DefaultHostPort.ToString(System.Globalization.CultureInfo.InvariantCulture);
        // the longest address or port text a page keeps to show it again in its field (an IP address is far shorter)
        internal const int MaxTypedLength = 64;
        private static string RecommendedPort => BeamFlowRules.RecommendedPort.ToString(System.Globalization.CultureInfo.InvariantCulture);

        // Send settings by Beam…: refused while the session's forms hold an unsaved change; else the saved folder's offer (no secret
        // read) in the Export's own choices
        public async Task<IActionResult> OnPostBeamSendAsync()
        {
            WebSettingsWorkspaces.Workspace Space = await Open();
            if (!Session.AtRest || !Session.IsCurrent(Request.Form["state"]))
            {
                return Stale();
            }
            if (_Beam.Busy)
            {
                return Done(null, BusyWords);
            }
            if (Space.HasUnsavedChanges)
            {
                return Done(null, BeamFlowWording.SendUnsaved);
            }
            var Choices = new TransferExportChoices(TransferExport.Offer(_Settings.SettingsFolder));
            if (!Choices.HasAnything)
            {
                return Done(null, BeamFlowWording.NothingToSend, MessageSeverity.Info);
            }
            Session.BeginBeamSend(Choices, RecommendedPort);
            return Done("step-heading");
        }

        // Continue from where the receiving Campertron is (D189): This computer or Another computer, judged by the shared rules
        // (none chosen, or This computer where this web UI can't offer it, is said at the question, the focus on its first choice
        // that can be taken); then what that choice needs. Nothing is looked for: this computer's own addresses are never read
        public async Task<IActionResult> OnPostBeamDestinationAsync()
        {
            await Open();
            if (Session.Stage != WebTransferStage.BeamSendDestination || Session.Choices == null || !Session.IsCurrent(Request.Form["state"]))
            {
                return Stale();
            }
            BeamDestinationKind? Kind = BeamSendDestinations.Parse(Request.Form[DestinationField], DestinationThisComputer, DestinationAnotherComputer);
            string? Problem = Kind == null ? BeamFlowWording.DestinationNotChosen : _Beam.DestinationUnavailable(Kind.Value);
            if (Problem != null)
            {
                Session.FieldErrors(new WebBeamFieldErrors { Destination = Problem });
                Session.ToBeamStage(WebTransferStage.BeamSendDestination);
                return Done(FirstDestinationId);
            }
            Session.Chosen(Kind);
            Session.ToBeamStage(WebTransferStage.BeamSendTarget);
            return Done("step-heading");
        }

        // the first choice of the destination's question that can be taken here: the focus of its problem
        private string FirstDestinationId => _Beam.DestinationUnavailable(BeamDestinationKind.ThisComputer) == null ? "beam-destination-this" : "beam-destination-another";

        // Continue to the review: what the destination needs (for Another computer the address the receiving Campertron shows, for
        // either its port), judged by the shared rules (their words at the field, the first field with a problem given the focus);
        // then the review. This computer's page sends no address: the one typed for Another computer stays for Back
        public async Task<IActionResult> OnPostBeamTargetAsync()
        {
            await Open();
            if (Session.Stage != WebTransferStage.BeamSendTarget || Session.Choices == null || !Session.IsCurrent(Request.Form["state"]))
            {
                return Stale();
            }
            BeamDestinationKind? Kind = Session.Destination;
            bool Another = Kind == BeamDestinationKind.AnotherComputer;
            string Address = Another ? Typed("address") : Session.BeamAddress;
            string PortText = Typed("port");
            Session.Typed(Address, PortText);
            (BeamSendDestination? Destination, BeamDestinationProblems Problems) = _Beam.CheckDestination(Kind, Another ? Address : null, PortText);
            if (Destination == null)
            {
                if (Problems.Kind != null)
                {
                    Session.FieldErrors(new WebBeamFieldErrors { Destination = Problems.Kind });
                    Session.ToBeamStage(WebTransferStage.BeamSendDestination);
                    return Done(FirstDestinationId);
                }
                var Errors = new WebBeamFieldErrors { Address = Problems.Address, Port = Problems.Port };
                Session.FieldErrors(Errors);
                Session.ToBeamStage(WebTransferStage.BeamSendTarget);
                return Done(Errors.Address != null ? "beam-address" : "beam-port");
            }
            Session.ToBeamStage(WebTransferStage.BeamSendReview);
            return Done("step-heading");
        }

        // the destination the session holds, judged again by the shared rules (null: it no longer passes)
        private BeamSendDestination? HeldDestination()
        {
            BeamDestinationKind? Kind = Session.Destination;
            return _Beam.CheckDestination(Kind, Kind == BeamDestinationKind.AnotherComputer ? Session.BeamAddress : null, Session.BeamPort).Destination;
        }

        // Send now: the confirmation, the code (judged by the shared rules, never written back), the session's unsaved changes once
        // more; then the flow's send of the Export's package of these choices, the code given to the send and kept nowhere here
        public async Task<IActionResult> OnPostBeamSendNowAsync()
        {
            WebSettingsWorkspaces.Workspace Space = await Open();
            TransferExportChoices? Choices = Session.Choices;
            if (Session.Stage != WebTransferStage.BeamSendReview || Choices == null || !Session.IsCurrent(Request.Form["state"]))
            {
                return Stale();
            }
            if (Space.HasUnsavedChanges)
            {
                return Done(null, BeamFlowWording.SendUnsaved);
            }
            if (!string.Equals(Request.Form["confirm"], ConfirmValue, StringComparison.Ordinal))
            {
                return Done(null, WebTransferWording.SendNotConfirmed);
            }
            if (HeldDestination() is not BeamSendDestination Destination)
            {
                Session.ToBeamStage(Session.Destination == null ? WebTransferStage.BeamSendDestination : WebTransferStage.BeamSendTarget);
                return Done("step-heading");
            }
            string Code = Request.Form["code"].ToString();
            if (BeamFlowRules.CheckCode(Code) is string Wrong)
            {
                Session.FieldErrors(new WebBeamFieldErrors { Code = Wrong });
                Session.ToBeamStage(WebTransferStage.BeamSendReview);
                return Done("beam-code");
            }
            (string? Key, string? Refusal) = _Beam.StartSend(Owner, Choices.Selection(), Destination, Code);
            Code = string.Empty;
            if (Key == null)
            {
                return Done(null, Refusal);
            }
            Session.Sending(Key);
            return Done("status");
        }

        // Stop the send: it stops now and its end is shown (a send that already ended shows its end)
        public async Task<IActionResult> OnPostBeamCancelAsync()
        {
            await Open();
            if (Session.Stage == WebTransferStage.BeamSendResult)
            {
                return Done("status");
            }
            if (Session.Stage != WebTransferStage.BeamSending || !Session.IsCurrent(Request.Form["state"]))
            {
                return Stale();
            }
            await _Beam.Stop(Owner, Session.BeamKey);
            TakeBeamEnd();
            return Done("status");
        }

        // Receive settings by Beam…: the receiver's choices, This computer only checked, the recommended port; this computer's own
        // addresses read now for Local network. Nothing listens yet
        public async Task<IActionResult> OnPostBeamReceiveAsync()
        {
            await Open();
            if (!Session.AtRest || !Session.IsCurrent(Request.Form["state"]))
            {
                return Stale();
            }
            if (_Beam.Busy)
            {
                return Done(null, BusyWords);
            }
            if (_Beam.InContainer)
            {
                //in Campertron's container (D188): no address of the container is read; the address field starts with this
                //request's own host when the flow's rule offers it, else empty
                Session.BeginContainerReceive(_Beam.HostCandidate(RequestHostAddress()).Host, DefaultHostPort);
                return Done("step-heading");
            }
            Session.BeginBeamReceive(_Beam.LocalNetworkAddresses(), RecommendedPort);
            return Done("step-heading");
        }

        // The host this request was sent to, without its port and an IPv6 address's brackets, as a text for the flow's rule: the
        // request's Host as the request checks left it (after the Host check, and after a trusted proxy's forwarded headers were
        // applied by the forwarded-headers step, which alone reads them). A name stays a name, which the rule refuses; nothing is
        // resolved. It proposes the address field's first text and is never where anything listens
        private string? RequestHostAddress()
        {
            string? Host = CampertronLibrary.function.WebAccess.WebHosts.HostOnly(Request.Host.Value);
            return Host != null && Host.Length > 2 && Host[0] == '[' && Host[^1] == ']' ? Host.Substring(1, Host.Length - 2) : Host;
        }

        // Start the receiver in Campertron's container (D188): the address and the host port the sender types, each judged by the
        // flow's rules; an address accepted only with a warning needs its check box, sent with that same address; then the flow's
        // container receive, owned by this session. Neither field chooses where it listens
        private IActionResult StartContainerReceiver()
        {
            string AddressText = Typed("address");
            string PortText = Typed("port");
            Session.ReceiveChosen(false, AddressText, PortText);
            BeamAdvertisedHost Host = _Beam.CheckAdvertisedHost(AddressText.Trim());
            string? PortProblem = BeamContainerRules.CheckHostPort(PortText, out int HostPort);
            if (!Host.Usable || PortProblem != null)
            {
                Session.Warned(null);
                Session.FieldErrors(new WebBeamFieldErrors { ReceiveAddress = Host.Usable ? null : Host.Words, ReceivePort = PortProblem });
                Session.ToBeamStage(WebTransferStage.BeamReceiveSetup);
                return Done(Host.Usable ? "beam-receive-port" : "beam-receive-address");
            }
            if (Host.Warns)
            {
                bool Accepted = string.Equals(Request.Form[AcceptAddressField], ConfirmValue, StringComparison.Ordinal)
                    && string.Equals(Session.WarnedAddress, Host.Text, StringComparison.Ordinal);
                if (!Accepted)
                {
                    //the warning with its check box; when the page already showed it for this address, the refusal too
                    bool Shown = string.Equals(Session.WarnedAddress, Host.Text, StringComparison.Ordinal);
                    Session.Warned(Host.Text, Host.Words);
                    Session.ToBeamStage(WebTransferStage.BeamReceiveSetup);
                    return Shown ? Done("beam-accept-address", BeamFlowWording.ContainerAddressNotAccepted) : Done("beam-accept-address");
                }
            }
            else
            {
                //another address, accepted as it is: an earlier address's warning is gone
                Session.Warned(null);
            }
            (string? Key, string? Refusal) = _Beam.StartContainerReceiver(Owner, Host.Text, HostPort);
            if (Key == null)
            {
                //another activity, web mode's stop, or the container's own listener (its port in use inside the container):
                //none is a field's problem
                Session.ToBeamStage(WebTransferStage.BeamReceiveSetup);
                return Done(null, Refusal);
            }
            Session.Listening(Key);
            return Done("status");
        }

        // Start the receiver: the scope (anything but Local network is This computer only), for Local network one of the addresses
        // the page showed (by its exact text, never another), the port by the shared rules; then the flow's receiver, owned by this
        // session; it listens until a sender delivers, 10 minutes pass, Stop, or this session or web mode ends
        public async Task<IActionResult> OnPostBeamStartAsync()
        {
            await Open();
            if (Session.Stage != WebTransferStage.BeamReceiveSetup || !Session.IsCurrent(Request.Form["state"]))
            {
                return Stale();
            }
            if (_Beam.InContainer)
            {
                return StartContainerReceiver();
            }
            bool LocalNetwork = string.Equals(Request.Form[ScopeField], ScopeLocalNetwork, StringComparison.Ordinal);
            string AddressText = Typed("address");
            string PortText = Typed("port");
            Session.ReceiveChosen(LocalNetwork, AddressText, PortText);
            BeamReceiveAddress? Address = LocalNetwork ? Session.LocalAddresses.FirstOrDefault(A => string.Equals(A.Text, AddressText, StringComparison.Ordinal)) : null;
            var Errors = new WebBeamFieldErrors
            {
                ReceiveAddress = LocalNetwork && Address == null ? (Session.LocalAddresses.Count == 0 ? BeamFlowWording.NoLocalAddress : WebTransferWording.ReceiveAddressNone) : null,
                ReceivePort = BeamFlowRules.CheckPort(PortText, false, out int Port)
            };
            if (Errors.Any)
            {
                Session.FieldErrors(Errors);
                Session.ToBeamStage(WebTransferStage.BeamReceiveSetup);
                return Done(Errors.ReceiveAddress != null ? (Session.LocalAddresses.Count == 0 ? "scope-network" : "beam-receive-address") : "beam-receive-port");
            }
            (string? Key, string? Refusal) = _Beam.StartReceiver(Owner, LocalNetwork, Address, Port);
            if (Key == null)
            {
                if (Refusal is WebTransferWording.BeamElsewhere or WebTransferWording.BeamOwnOn or WebTransferWording.ShuttingDown or WebTransferWording.Busy)
                {
                    return Done(null, Refusal);
                }
                //the flow's refusal (the port in use, an address that is not this computer's now): said at the port, as the desktop
                //GUI says it, the place it most often concerns
                Session.FieldErrors(new WebBeamFieldErrors { ReceivePort = Refusal });
                Session.ToBeamStage(WebTransferStage.BeamReceiveSetup);
                return Done("beam-receive-port");
            }
            Session.Listening(Key);
            return Done("status");
        }

        // Stop the receiver: its port closes now and its end is shown (a receiver that already ended shows its end, or what arrived)
        public async Task<IActionResult> OnPostBeamStopAsync()
        {
            await Open();
            if (Session.Stage is WebTransferStage.BeamReceiveResult or WebTransferStage.ImportChoices && Session.IsCurrent(Request.Form["state"]) == false)
            {
                return Done("status");
            }
            if (Session.Stage != WebTransferStage.BeamListening || !Session.IsCurrent(Request.Form["state"]))
            {
                return Stale();
            }
            await _Beam.Stop(Owner, Session.BeamKey);
            TakeBeamEnd();
            return Done("status");
        }

        // Spell the pairing code: the page shows it once more, character by character, and gives it the focus (never a live region);
        // only while the code is live
        public async Task<IActionResult> OnPostBeamSpellAsync()
        {
            await Open();
            if (Session.Stage != WebTransferStage.BeamListening || !Session.IsCurrent(Request.Form["state"]))
            {
                return Stale();
            }
            Session.Spell();
            return Done("beam-code-spelled");
        }

        // a field's text as the page sent it, kept only to show it again in its field: bounded, never a word of a message
        private string Typed(string Name)
        {
            string Text = Request.Form[Name].ToString();
            return Text.Length > MaxTypedLength ? Text.Substring(0, MaxTypedLength) : Text;
        }

        // ---- the end ----

        // Cancel and Done: the start again; nothing of the workflow is kept (choices, package, preview). A receiver that listens or a
        // send that runs is stopped first
        public async Task<IActionResult> OnPostCancelAsync()
        {
            await Open();
            if (!Session.IsCurrent(Request.Form["state"]))
            {
                return Stale();
            }
            if (Session.Stage is WebTransferStage.BeamListening or WebTransferStage.BeamSending)
            {
                await _Beam.Stop(Owner, Session.BeamKey);
                _Beam.TakeEnd(Owner, Session.BeamKey)?.Received?.Discard();
            }
            Session.End();
            return Done("transfer-heading");
        }

        // ---- helpers ----

        // what arrived by Beam is used once more (a preview, an apply), unless it was not used for 15 minutes: then it is discarded,
        // with the workflow, and the page says so (D154; the flow's own limit, as the desktop GUI's)
        private bool BeamPackageGone()
        {
            if (Session.Received is not BeamReceivedPackage Received || Received.Use() != null)
            {
                return false;
            }
            Session.End();
            return true;
        }

        // why a step can't begin now: web mode stops, a Beam receiver or send is on (this session's or another's), or another step
        private string BusyWords => _Transfer.IsShuttingDown ? WebTransferWording.ShuttingDown
            : _Transfer.IsBeaming ? (_Beam.OnElsewhere(Owner) ? WebTransferWording.BeamElsewhere : WebTransferWording.BeamOwnOn)
            : WebTransferWording.Busy;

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
            Session.Acted("page-notice", ExpiredNow ? ExpiredWords : WebTransferWording.Stale, MessageSeverity.Warning);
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
        private async Task<WebSettingsWorkspaces.Workspace> Open(bool TakeEnd = true, bool WithCode = false)
        {
            string Key = _Settings.Access.PasswordProtection
                ? User.FindFirstValue(CampertronWebHost.SessionClaim) ?? throw new InvalidOperationException("A signed-in request has no session.")
                : WebSettingsWorkspaces.OpenKey;
            WebSettingsWorkspaces.Workspace Space = _Workspaces.For(Key);
            await Space.Lock.WaitAsync(HttpContext.RequestAborted);
            HttpContext.Response.RegisterForDispose(new Release(Space.Lock));
            Owner = Key;
            Session = Space.Transfer;
            ExpiredNow = Session.Expire(Now);
            if (TakeEnd)
            {
                TakeBeamEnd(WithCode);
            }
            return Space;
        }

        // Once the session's receiver or send ended, its end goes into the session's steps, once: what arrived into the import's
        // choices (exactly as an uploaded package that was read), else the end's words. An activity that is gone without an end
        // (web mode's stop, the session's own end) is a stop. While it is on, what the page shows of it (Beam and, for a page that
        // shows it, Code) is this same look's
        private void TakeBeamEnd(bool WithCode = false)
        {
            WebTransferStage Stage = Session.Stage;
            if (Stage is not (WebTransferStage.BeamListening or WebTransferStage.BeamSending))
            {
                return;
            }
            string? Key = Session.BeamKey;
            WebTransferStage ResultStage = Stage == WebTransferStage.BeamListening ? WebTransferStage.BeamReceiveResult : WebTransferStage.BeamSendResult;
            (Beam, Code, WebBeamEnd? Ended) = _Beam.Settle(Owner, Key, WithCode);
            if (Beam != null)
            {
                _Settings.Diagnostics?.Invoke(WebDiagnosticPoint.BeamSeenOn, (int)Beam.Kind);
                return;
            }
            if (Ended is WebBeamEnd End)
            {
                TransferPackage? Package = End.Received?.Use();
                if (End.Received != null && Package != null)
                {
                    Session.Arrived(End.Received, Package, End.Result, Now);
                    Session.Acted("status");
                    return;
                }
                End.Received?.Discard();
                Session.BeamEnded(ResultStage, End.Received != null
                    ? new WebTransferResult(null, BeamFlowWording.PackageExpired, MessageSeverity.Warning, Array.Empty<string>(), Array.Empty<string>(), false)
                    : End.Result);
                Session.Acted("status");
                return;
            }
            //gone without an end to take (the session's or web mode's end discarded it): a stop
            Session.BeamEnded(ResultStage, new WebTransferResult(null,
                Stage == WebTransferStage.BeamListening ? BeamFlowWording.ReceiveState(BeamReceiveState.Stopped) : BeamFlowWording.SendStep(BeamSendStep.Stopped),
                MessageSeverity.Info, Array.Empty<string>(), Array.Empty<string>(), false));
            Session.Acted("status");
        }

        private sealed class Release : IDisposable
        {
            private SemaphoreSlim? _Lock;
            internal Release(SemaphoreSlim Lock) => _Lock = Lock;
            public void Dispose() => Interlocked.Exchange(ref _Lock, null)?.Release();
        }
    }
}
