using System.Net;
using System.Reflection;
using CampertronLibrary.function.Transfer.Files;
using CampertronLibrary.function.Transfer.Flow;
using CampertronWeb.Pages;
using static CampertronWebTests.SystemPageTests;

namespace CampertronWebTests
{
    // Export and Import's security in the web UI (D139): its own rate limits per client and for all clients, in the fixed words of a
    // refusal; and the page as an adapter of the shared transfer core (its IL): every step the core's, no rule, file, cryptography,
    // YAML, lock, backup, secret, monitoring, search or refresh of its own
    public partial class TransferPageTests
    {
        private static readonly TimeSpan Window = TimeSpan.FromSeconds(8);

        // Every POST to the transfer page counts (any handler), per client: the next one in the window is the fixed refusal (429,
        // Retry-After) whatever the session; another page is not limited with them; the next window takes them again
        [Test]
        public async Task TheTransferPagesPosts_AreLimitedPerClient_WhateverTheSession_InTheFixedWords()
        {
            Assert.That((new WebHostSettings().TransferActionsPerClient, new WebHostSettings().PassphraseChecksPerClient, new WebHostSettings().PassphraseChecksInAll),
                Is.EqualTo((CampertronWebHost.TransferActionsPerClient, CampertronWebHost.PassphraseChecksPerClient, CampertronWebHost.PassphraseChecksInAll)), "the real numbers by default");
            Assert.That((CampertronWebHost.TransferActionsPerClient, CampertronWebHost.PassphraseChecksPerClient, CampertronWebHost.PassphraseChecksInAll), Is.EqualTo((20, 5, 30)));
            await using SystemHost S = await SystemHost.Start(More: Settings => Settings.RateWindow = Window);
            using Browser First = await S.Host.SignedIn();
            using Browser Second = await S.Host.SignedIn();
            await First.Get(Address);
            for (int i = 0; i < CampertronWebHost.TransferActionsPerClient; i++)
            {
                Browser Either = i % 2 == 0 ? First : Second;
                await Either.Get(Address);
                WebPage Posted = await Either.Post(Address + "?handler=" + (i % 3 == 0 ? "cancel" : i % 3 == 1 ? "choose" : "made-up"), ("state", "x"));
                Assert.That(Posted.Status, Is.Not.EqualTo(HttpStatusCode.TooManyRequests), "action " + (i + 1));
            }
            await Second.Get(Address);
            WebPage Limited = await Second.Post(Address + "?handler=export", ("state", StateOf(await Second.Get(Address), "export")));
            Assert.That(Limited.Status, Is.EqualTo(HttpStatusCode.TooManyRequests), "two sessions of one client share its limit");
            Assert.That(Limited.Header("Retry-After"), Is.EqualTo("8"));
            Assert.That(Limited.Text(), Does.Contain("Campertron received too many requests from this address."));
            AssertNoPathOrRawContent(S, "the refusal", Limited.Body);
            Assert.That(OnlyWorkspaces(S).All(W => W.Transfer.Stage == WebTransferStage.Start), Is.True, "nothing began");
            Assert.That((await First.Get("/settings/general")).Status, Is.EqualTo(HttpStatusCode.OK), "another page is not limited with them");
            Assert.That((await First.Post("/settings/system?handler=theme", ("theme", "dark"))).Status, Is.EqualTo(HttpStatusCode.Redirect), "nor another page's POST");
            await Task.Delay(Window + TimeSpan.FromMilliseconds(400));
            Assert.That((await First.Post(Address + "?handler=export", ("state", StateOf(await First.Get(Address), "export")))).Status, Is.EqualTo(HttpStatusCode.Redirect), "a new window");
        }

        // A passphrase's check and a package made each derive a key: a client's sixth in the window is refused, a wrong passphrase and
        // a right one alike (nothing says which); all clients together are held to their own number, so many addresses can't keep the
        // computer deriving keys either; a refusal names no package and no passphrase
        [Test]
        public async Task PassphraseChecks_AreLimitedPerClientAndForAll_AndARefusalSaysNothingOfThePackage()
        {
            await using SystemHost S = await SystemHost.Start(WebYaml: "allowedHosts:\n- campertron.example.com\ntrustedProxies:\n- 127.0.0.1\n", More: Settings => Settings.RateWindow = Window);
            using Browser Owner = S.Host.Browser();
            Owner.Headers["X-Forwarded-Host"] = "campertron.example.com";
            Owner.Headers["X-Forwarded-For"] = "203.0.113.1";
            Owner.Origin = "http://campertron.example.com";
            await Owner.Get("/signin");
            Assert.That((await Owner.Post("/signin", ("Password", WebTestHost.Password))).Location, Is.EqualTo("/"));
            byte[] Bytes = Made(true, General());
            await Act(Owner, "import");
            await Upload(Owner, Bytes);
            for (int i = 0; i < CampertronWebHost.PassphraseChecksPerClient; i++)
            {
                WebPage Wrong = await Act(Owner, "unlock", ("passphrase", WrongPassphrase + i));
                Assert.That(Notice(Wrong), Does.Contain(CampertronLibrary.function.Transfer.TransferWording.Package(CampertronLibrary.function.Transfer.TransferProblem.WrongPassphraseOrChanged).Message), "attempt " + (i + 1));
            }
            WebPage Page = await Owner.Get(Address);
            WebPage Limited = await Owner.Post(Address + "?handler=unlock", ("state", StateOf(Page, "unlock")), ("passphrase", Passphrase));
            Assert.That(Limited.Status, Is.EqualTo(HttpStatusCode.TooManyRequests), "the right passphrase is not even tried");
            AssertNoCanary("the refusal", Everything(Limited));
            Assert.That(FormOf(await Owner.Get(Address), "unlock"), Is.Not.Null, "still the passphrase's step: nothing was tried");
            Assert.That(Limited.Body, Does.Not.Contain("passphrase is wrong"), "a refusal says nothing of the package");

            //all clients together: other addresses, each within its own number, until all of them reach theirs (the downloads count too)
            int Accepted = CampertronWebHost.PassphraseChecksPerClient;
            int Client = 2;
            WebPage? Refused = null;
            while (Refused == null && Client < 20)
            {
                using Browser Other = S.Host.Browser();
                Other.Headers["X-Forwarded-Host"] = "campertron.example.com";
                Other.Headers["X-Forwarded-For"] = "203.0.113." + Client++;
                Other.Origin = "http://campertron.example.com";
                for (int i = 0; i < CampertronWebHost.PassphraseChecksPerClient && Refused == null; i++)
                {
                    WebPage Posted = await Other.Post(Address + "?handler=" + (i % 2 == 0 ? "unlock" : "download"), ("state", "x"));
                    if (Posted.Status == HttpStatusCode.TooManyRequests)
                    {
                        Refused = Posted;
                    }
                    else
                    {
                        Accepted++;
                    }
                }
            }
            Assert.That(Refused, Is.Not.Null);
            Assert.That(Accepted, Is.EqualTo(CampertronWebHost.PassphraseChecksInAll), "all clients' number, then the refusal for a client within its own");
        }

        internal static List<WebSettingsWorkspaces.Workspace> OnlyWorkspaces(SystemHost S) =>
            ((Dictionary<string, WebSettingsWorkspaces.Workspace>)typeof(WebSettingsWorkspaces).GetField("_Spaces", BindingFlags.Instance | BindingFlags.NonPublic)!
                .GetValue(S.Host.Service<WebSettingsWorkspaces>())!).Values.ToList();

        // ---- the adapter ----

        // the web UI's transfer types, and the page's generated view
        private static Type[] AdapterTypes()
        {
            Assembly Web = typeof(TransferModel).Assembly;
            Type View = Web.GetTypes().Single(T => T.Name.EndsWith("Pages_Transfer", StringComparison.Ordinal));
            //since phase 23 (D154) Beam's web adapter too: the web UI's one activity and what its pages show of it
            return new[] { typeof(TransferModel), typeof(WebTransfer), typeof(WebTransferSession), typeof(WebTransferResult), typeof(WebTransferUpload), typeof(WebTransferWording), View,
                Web.GetType("CampertronWeb.WebTransferUploads", true)!, typeof(WebBeam), typeof(WebBeamEnd), typeof(WebBeamShown), typeof(WebBeamFieldErrors) };
        }

        // The web UI's page is an adapter of the shared transfer core: it reaches every step through the core (the offer, the choices,
        // the package made in memory, the bounded read, the reader, the passphrase's rules, the selection, the preview and its parts, the
        // apply, the shared name), and owns no rule: no file, cryptography, JSON, YAML, settings writer, secret source, environment
        // variable, lock, backup, protection, monitoring control, search, refresh, test notification, console or desktop type; its own
        // words name no allow-list, kind, limit, cipher, file or the console's place; since D154 Beam only through its flow (WebBeam scanned
        // with the page); the system page's card reaches nothing of it
        [Test]
        public void TheWebPage_IsAnAdapterOfTheSharedCore_AndOwnsNoTransferRule()
        {
            Type[] Adapter = AdapterTypes();
            List<(Assembly? Assembly, string Member)> Called = IlReferences.ReferencedMembers(Adapter).ToList();
            List<string> Members = Called.Select(C => C.Member).Distinct().ToList();
            foreach (string Uses in new[]
            {
                "CampertronLibrary.function.Transfer.TransferExport::Offer",
                "CampertronLibrary.function.Transfer.Flow.TransferExportChoices::Selection",
                "CampertronLibrary.function.Transfer.Flow.TransferExportFlow::Package",
                "CampertronLibrary.function.Transfer.TransferPackageReader::ReadBoundedAsync",
                "CampertronLibrary.function.Transfer.TransferPackageReader::Open",
                "CampertronLibrary.function.Transfer.TransferPackageReader::Unlock",
                "CampertronLibrary.function.Transfer.TransferPassphrase::Check",
                "CampertronLibrary.function.Transfer.Flow.TransferImportSelection::Choices",
                "CampertronLibrary.function.Transfer.Apply.TransferImport::Preview",
                "CampertronLibrary.function.Transfer.Flow.TransferPreviewParts::Of",
                "CampertronLibrary.function.Transfer.Apply.TransferApply::Apply",
                "CampertronLibrary.function.Transfer.Files.TransferPackageFile::SuggestedFileName",
            })
            {
                Assert.That(Members, Does.Contain(Uses));
            }
            string[] Owns = { "System.IO.File::", "System.IO.FileStream", "System.IO.FileInfo", "System.IO.Directory::", "System.IO.Path::GetTempFileName", "System.IO.StreamWriter",
                "System.Security.Cryptography.", "System.Text.Json.", "CampertronLibrary.function.Base.YamlDocument", "CampertronLibrary.function.Base.ConfigFileReplace",
                "CampertronLibrary.function.Base.SecretFile", "CampertronLibrary.function.Base.SmtpPassword", "CampertronLibrary.function.Base.NtfyToken", "System.Environment::GetEnvironmentVariable",
                "CampertronLibrary.function.Transfer.TransferPackageWriter", "CampertronLibrary.function.Transfer.TransferCrypto", "CampertronLibrary.function.Transfer.TransferFormat",
                "CampertronLibrary.function.Transfer.TransferExport::Build", "CampertronLibrary.function.Transfer.Apply.TransferApplyLock", "CampertronLibrary.function.Transfer.Apply.TransferBackupSet",
                "CampertronLibrary.function.Transfer.Apply.TransferProtection", "CampertronLibrary.function.Transfer.Apply.TransferApply::Step",
                "CampertronLibrary.function.Transfer.Files.TransferPackageFile::Write", "CampertronLibrary.function.Transfer.Files.TransferPackageFile::Read",
                "CampertronLibrary.function.Transfer.Files.TransferPackageFile::CheckDestination", "CampertronLibrary.function.Transfer.Files.TransferPackageFile::CheckSource",
                "CampertronLibrary.function.Transfer.Flow.TransferExportFlow::Export", "CampertronLibrary.function.Forms.MonitoringController::Act",
                "CampertronLibrary.function.Forms.MonitoringController::StartWithHost", "CampertronLibrary.function.Forms.MonitoringController::PauseForRefresh",
                "CampertronLibrary.function.Forms.MonitoringController::ResumeAfterRefresh", "CampertronLibrary.function.Forms.MonitoringController::Shutdown", "CampertronLibrary.function.RecDotOrg",
                "CampertronLibrary.function.Base.TestNotification", "CampertronLibrary.function.Interactive", "CampertronWeb.WebRefresh::Begin", "CampertronWeb.WebResultsRuns::",
                "CampertronWeb.WebTestSend", "Microsoft.AspNetCore.Http.IFormFile", "Microsoft.AspNetCore.Http.FormCollection::get_Files",
                "Microsoft.AspNetCore.Http.HttpRequest::ReadFormAsync", "Microsoft.AspNetCore.Http.Features.FormOptions" };
            Assert.That(Members.Where(M => Owns.Any(M.StartsWith)), Is.Empty, "a rule, write, secret, framework file buffer or operation of its own");
            Assert.That(Called.Select(C => C.Assembly?.GetName().Name).Distinct(), Has.None.EqualTo("CampertronGUI").And.None.EqualTo("CampertronConsole"), "no other UI's code");
            //since phase 23 (D154) Beam's web adapter: its own few types (the web UI's one activity, its end, what a page shows, a field's
            //problems) and the page's handlers, nothing else of Beam (BeamPageTests reads their IL)
            Assert.That(typeof(TransferModel).Assembly.GetTypes().Where(T => T.Name.Contains("Beam", StringComparison.OrdinalIgnoreCase) && !T.IsNested).Select(T => T.Name),
                Is.EquivalentTo(new[] { "WebBeam", "WebBeamKind", "WebBeamEnd", "WebBeamShown", "WebBeamFieldErrors", "WebBeamProbe" }), "Beam's web adapter only");
            //its own words: the literals of its code that are not the core's or the form layer's word constants (the C# compiler copies
            //those into it); no allow-list, kind, file, key, limit, cipher, the console's place or the suggested name's copy
            var Shared = typeof(TransferFlowWording).Assembly.GetTypes()
                .Where(T => (T.Namespace ?? string.Empty).StartsWith("CampertronLibrary.function.Transfer", StringComparison.Ordinal) || T.Namespace == "CampertronLibrary.function.Forms")
                .SelectMany(T => T.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                .Where(F => F.IsLiteral && F.FieldType == typeof(string)).Select(F => (string)F.GetRawConstantValue()!).ToHashSet(StringComparer.Ordinal);
            List<string> Own = Literals(Adapter).Where(L => !Shared.Contains(L)).ToList();
            Assert.That(Own.Count, Is.GreaterThan(30), "the scan sees the page's words");
            foreach (string Rule in new[] { "General.yaml", "Email.yaml", "Ntfy.yaml", "Web.yaml", "Camp.History", "smtpPassword", "tokenFile", "topic:", "ntfyTopic", "secret-smtp", "secret-ntfy", "pbkdf2", "aes-",
                "600000", "600,000", "1048576", "1,048,576", "65536", ".bak", "Campertron.transfer", "Results menu", "outputTo:", "Campertron settings.json", "campertronSettingsPackage" })
            {
                Assert.That(Own.Where(L => L.Contains(Rule, StringComparison.OrdinalIgnoreCase) && !L.StartsWith("    //", StringComparison.Ordinal)), Is.Empty, Rule);
            }
            //made, shown and attached, the page and the system page's card read nothing: no GET and no system page reaches a core step
            foreach (MethodInfo Get in new[] { typeof(TransferModel).GetMethod("OnGetAsync")!, typeof(SystemModel).GetMethod("OnGetAsync")! })
            {
                Assert.That(StateMachineMembers(Get).Where(M => M.StartsWith("CampertronLibrary.function.Transfer", StringComparison.Ordinal)), Is.Empty, Get.DeclaringType!.Name);
            }
            Type SystemView = typeof(TransferModel).Assembly.GetTypes().Single(T => T.Name.EndsWith("Pages_System", StringComparison.Ordinal));
            Assert.That(IlReferences.ReferencedMembers(typeof(SystemModel), SystemView).Select(C => C.Member).Where(M => M.StartsWith("CampertronLibrary.function.Transfer", StringComparison.Ordinal)), Is.Empty,
                "the card reads nothing of the transfer");
            //the download's name is the shared one
            Assert.That(TransferModel.SuggestedName, Is.EqualTo(TransferPackageFile.SuggestedFileName));
        }

        // the members a method's state machine (an async method's MoveNext) refers to
        private static List<string> StateMachineMembers(MethodInfo Method)
        {
            var Out = IlReferences.ReferencedMembers(Method);
            Type? Machine = Method.GetCustomAttribute<System.Runtime.CompilerServices.AsyncStateMachineAttribute>()?.StateMachineType;
            if (Machine != null)
            {
                Out.AddRange(IlReferences.ReferencedMembers(Machine.GetMethod("MoveNext", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!));
            }
            return Out;
        }

        // the string literals of the types' code and their nested (compiler-generated) types'
        private static List<string> Literals(IEnumerable<Type> Types)
        {
            var Out = new List<string>();
            var All = new List<Type>();
            void Add(Type T)
            {
                All.Add(T);
                foreach (Type Nested in T.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
                {
                    Add(Nested);
                }
            }
            foreach (Type T in Types)
            {
                Add(T);
            }
            const BindingFlags Declared = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (MethodBase Method in All.SelectMany(T => T.GetMethods(Declared).Cast<MethodBase>().Concat(T.GetConstructors(Declared))))
            {
                Out.AddRange(IlReferences.StringLiterals(Method));
            }
            return Out;
        }
    }
}
