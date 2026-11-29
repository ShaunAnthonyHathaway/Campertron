using System.Net;
using System.Net.Mail;
using CampertronLibrary.function.Base;
using static CampertronWebTests.ResultsPageTests;
using static CampertronWebTests.SystemPageTests;

namespace CampertronWebTests
{
    // TD-71 on the real host: the four limits of one handler each (the settings pages' and the guided setup's test, the new search
    // files, the results page's Start, the theme) count every form of the handler's address, any case, encoded or repeated, as the
    // handler that would run, in one partition of the client's whatever its sessions; an address that names its handler twice, or
    // empty, or as anything but one short word of letters, is refused (400, the fixed page) after those limits counted it and before
    // the sign-in, so nothing runs: no test is sent and no secret read, no search file written, no search started, no theme chosen.
    // Nothing of such an address is shown or written to the console. The limits' numbers are the ones they were. The transfer page's
    // limits are TransferPageTests' (TransferPageHandlerTests.cs).
    public class HandlerRateLimitTests
    {
        private const string EmailText = "smtpServer: smtp.example.invalid\nsmtpPort: 587\nsmtpUsername: web-user\nsendToAddressList:\n- one@example.invalid\n" +
            "sendFromAddress: from@example.invalid\nsmtpPassword: cnry-handler-password-4471\n";
        // a value of an address that must never be shown or written: letters only, so only its place in the address refuses it
        private const string AddressCanary = "cnryHandlerAddressWord";
        private Action<EmailConfig, MailMessage> OriginalSend = null!;
        private Func<string, string?> OriginalSmtpEnvironment = null!;
        private readonly List<string?> SentWith = new();
        private int EnvironmentReads;

        [SetUp]
        public void Seams()
        {
            OriginalSend = CampsiteConfig.SendResultsEmail;
            OriginalSmtpEnvironment = SmtpPassword.GetEnvironment;
            SentWith.Clear();
            EnvironmentReads = 0;
            CampsiteConfig.SendResultsEmail = (Settings, Message) => { lock (SentWith) { SentWith.Add(CampsiteConfig.SmtpCredential(Settings).Password); } };
            SmtpPassword.GetEnvironment = Name => { Interlocked.Increment(ref EnvironmentReads); return null; };
        }

        [TearDown]
        public void RestoreSeams()
        {
            CampsiteConfig.SendResultsEmail = OriginalSend;
            SmtpPassword.GetEnvironment = OriginalSmtpEnvironment;
        }

        // the refused forms of a handler's address whose first name is another (the page's own handler would run): counted by none
        // of the handler's limits
        private static string[] RefusedElsewhere(string Handler) => new[]
        {
            "?handler=&handler=" + Handler, "?handler=x&handler=" + Handler, "?handler=", "?handler", "?handler=&handler=", "?handler=" + Handler + "%2C" + Handler,
            "?handler=" + Handler.Substring(0, 2) + "+" + Handler.Substring(2), "?handler=" + new string('a', WebHandlers.MaxLength + 1) + "&handler=" + Handler,
            "?handler=" + AddressCanary + "&handler=" + Handler
        };

        // the refused forms whose first name is the handler: counted as the handler that would run, then refused
        private static string[] RefusedCounted(string Handler) => new[]
        {
            "?handler=" + Handler + "&handler=" + Handler, "?handler=" + Handler.ToUpperInvariant() + "&HANDLER=" + Handler, "?handler=" + Handler + "&handler=" + AddressCanary
        };

        // the handler's own address in its other forms: case and encoding
        private static string[] Accepted(string Handler) => new[]
        {
            "?handler=" + Handler.ToUpperInvariant(), "?handler=%" + ((int)Handler[0]).ToString("X2", System.Globalization.CultureInfo.InvariantCulture) + Handler.Substring(1),
            "?HANDLER=" + char.ToUpperInvariant(Handler[0]) + Handler.Substring(1), "?handler=" + Handler
        };

        private static void AssertRefused(WebPage Page, WebTestHost Host, string What)
        {
            Assert.That(Page.Status, Is.EqualTo(HttpStatusCode.BadRequest), What);
            Assert.That(Page.Text(), Does.Contain(WebFixedPages.For(400).Text), What + ": the fixed page");
            Assert.That(Page.Body, Does.Not.Contain(AddressCanary).And.Not.Contain("handler=").And.Not.Contain(Host.Folder), What + ": nothing of the address");
            Assert.That(Page.SetCookies.Where(C => !C.Contains("expires=Thu, 01 Jan 1970", StringComparison.OrdinalIgnoreCase)), Is.Empty, What + ": no cookie set");
        }

        private static void AssertQuiet(WebTestHost Host)
        {
            lock (Host.Lines)
            {
                Assert.That(Host.Lines.Concat(Host.Warnings).Concat(Host.Errors), Has.None.Contains(AddressCanary).And.None.Contains("handler"), "the console says nothing of an address");
            }
        }

        // ---- the limits' numbers ----

        [Test]
        public void EveryLimitsNumber_IsTheOneItWas()
        {
            Assert.That((CampertronWebHost.RequestsPerClient, CampertronWebHost.CredentialsPerClient, CampertronWebHost.CredentialsInAll), Is.EqualTo((240, 5, 30)));
            Assert.That((CampertronWebHost.TestsPerClient, CampertronWebHost.FilesPerClient, CampertronWebHost.RunsPerClient, CampertronWebHost.ThemeChoicesPerClient), Is.EqualTo((5, 20, 10, 30)),
                "TD-71's four");
            Assert.That((CampertronWebHost.MonitoringActionsPerClient, CampertronWebHost.RefreshActionsPerClient), Is.EqualTo((10, 10)));
            Assert.That((CampertronWebHost.TransferActionsPerClient, CampertronWebHost.PassphraseChecksPerClient, CampertronWebHost.PassphraseChecksInAll), Is.EqualTo((20, 5, 30)));
            var Defaults = new WebHostSettings();
            Assert.That((Defaults.RateWindow, Defaults.TransferActionsPerClient, Defaults.PassphraseChecksPerClient, Defaults.PassphraseChecksInAll), Is.EqualTo((TimeSpan.FromMinutes(1), 20, 5, 30)));
            Assert.That((CampertronWebHost.MaxRequestBytes, WebTransferUploads.UploadRequestBytes), Is.EqualTo((1_048_576L, 1_114_112L)), "the global body limit and the upload's alone");
        }

        // ---- the four ----

        // The settings pages' test (D86, D88): five a minute from a client, its sessions together, whatever the form of the address;
        // a refused address sends nothing and reads no secret, even when its first name is test (then it counts as one)
        [Test]
        public async Task TestNotifications_CountEveryFormOfTheirAddress_AndARefusedOneSendsNothingAndReadsNoSecret()
        {
            await using WebTestHost Host = await SearchesPageTests.Start();
            File.WriteAllText(Path.Join(Host.Folder, "Email.yaml"), EmailText);
            using Browser First = await Host.SignedIn();
            using Browser Second = await Host.SignedIn();
            WebPage Page = await First.Get("/settings/email");
            await Second.Get("/settings/email");
            int Counted = 0;
            //(the page itself reads whether the password's variable is set, D82; a refused POST reads nothing)
            int Reads = EnvironmentReads;
            foreach (string Query in RefusedElsewhere("test"))
            {
                AssertRefused(await First.Post("/settings/email" + Query, SettingsForm.Fields(Page, null).ToArray()), Host, Query);
            }
            //two of the forms whose first name is test: each counts as a test, none is sent
            foreach (string Query in RefusedCounted("test").Take(2))
            {
                AssertRefused(await Second.Post("/settings/email" + Query, SettingsForm.Fields(Page, null).ToArray()), Host, Query);
                Counted++;
            }
            Assert.That((SentWith.Count, EnvironmentReads), Is.EqualTo((0, Reads)), "nothing sent, no source of the secret read");

            //the test's own address in its other forms (case, encoding, the key's case), from both sessions: each one sent
            string[] Forms = Accepted("test");
            int Sent = 0;
            for (int i = 0; Counted < CampertronWebHost.TestsPerClient; i++, Counted++)
            {
                Browser Either = i % 2 == 0 ? First : Second;
                WebPage Tested = await Either.Post("/settings/email" + Forms[i % Forms.Length], SettingsForm.Fields(await Either.Get("/settings/email"), null).ToArray());
                Assert.That(Tested.Status, Is.EqualTo(HttpStatusCode.OK), Forms[i % Forms.Length]);
                Assert.That(SentWith, Has.Count.EqualTo(++Sent), Forms[i % Forms.Length]);
            }
            Assert.That(Sent, Is.EqualTo(3), "the tests the limit had left");
            foreach (string Query in Forms.Concat(RefusedCounted("test")))
            {
                Assert.That((await Second.Post("/settings/email" + Query, SettingsForm.Fields(await Second.Get("/settings/email"), null).ToArray())).Status,
                    Is.EqualTo(HttpStatusCode.TooManyRequests), "one partition of the client: " + Query);
            }
            Assert.That(SentWith, Has.Count.EqualTo(3));
            Assert.That((await First.Post("/settings/email", SettingsForm.Fields(await First.Get("/settings/email"), "check").ToArray())).Status, Is.EqualTo(HttpStatusCode.OK), "editing is not limited with it");
            AssertQuiet(Host);
        }

        // New search and Save As (and the guided setup's New search): twenty a minute from a client in every form of their address;
        // a refused one writes no file
        [Test]
        public async Task NewSearchFiles_CountEveryFormOfTheirAddress_AndARefusedOneWritesNoFile()
        {
            await using WebTestHost Host = await SearchesPageTests.Start();
            File.WriteAllText(Path.Join(Host.Folder, "Alpha.yaml"), Search("First trip"));
            using Browser First = await Host.SignedIn();
            using Browser Second = await Host.SignedIn();
            await First.Get("/searches");
            List<string?> Before = Directory.GetFiles(Host.Folder).Select(Path.GetFileName).ToList();
            int Counted = 0;
            int Name = 0;
            foreach (string Query in RefusedElsewhere("create"))
            {
                AssertRefused(await First.Post("/searches" + Query, SearchForm.Fields(await First.Get("/searches"), "create", ("new.name", "Trip " + Name++)).ToArray()), Host, Query);
            }
            foreach (string Query in RefusedCounted("create"))
            {
                AssertRefused(await Second.Post("/searches" + Query, SearchForm.Fields(await Second.Get("/searches"), "create", ("new.name", "Trip " + Name++)).ToArray()), Host, Query);
                Counted++;
            }
            foreach (string Query in RefusedCounted("saveas"))
            {
                AssertRefused(await First.Post("/searches/Alpha.yaml" + Query, SearchForm.Fields(await First.Get("/searches/Alpha.yaml"), "saveas", ("saveas.name", "Trip " + Name++)).ToArray()), Host, Query);
                Counted++;
            }
            AssertRefused(await Second.Post("/guided-setup/email/search?handler=create&handler=create", ("revision", "0"), ("new.name", "Trip " + Name++)), Host, "the guided setup's New search");
            Counted++;
            Assert.That(Directory.GetFiles(Host.Folder).Select(Path.GetFileName), Is.EquivalentTo(Before), "no file written");

            string[] Forms = Accepted("create");
            int Created = 0;
            for (int i = 0; Counted < CampertronWebHost.FilesPerClient; i++, Counted++)
            {
                Browser Either = i % 2 == 0 ? First : Second;
                WebPage Result = await Either.Post("/searches" + Forms[i % Forms.Length], SearchForm.Fields(await Either.Get("/searches"), "create", ("new.name", "Made " + i)).ToArray());
                Assert.That(Result.Status, Is.EqualTo(HttpStatusCode.Redirect), Forms[i % Forms.Length]);
                Created++;
            }
            Assert.That(Directory.GetFiles(Host.Folder, "Made *.yaml"), Has.Length.EqualTo(Created));
            Assert.That((await Second.Post("/searches?handler=CREATE", SearchForm.Fields(await Second.Get("/searches"), "create", ("new.name", "Over")).ToArray())).Status, Is.EqualTo(HttpStatusCode.TooManyRequests));
            Assert.That((await First.Post("/searches/Alpha.yaml?handler=SaveAs", SearchForm.Fields(await First.Get("/searches/Alpha.yaml"), "saveas", ("saveas.name", "Over")).ToArray())).Status,
                Is.EqualTo(HttpStatusCode.TooManyRequests), "Save As with them");
            Assert.That(File.Exists(Path.Join(Host.Folder, "Over.yaml")), Is.False);
            Assert.That(Directory.GetFiles(Host.Folder, "Trip *.yaml"), Is.Empty);
            AssertQuiet(Host);
        }

        // The results page's Start: ten a minute from a client in every form of its address; a refused one starts nothing, also
        // from the page that is current (the same fields with the one handler start a run)
        [Test]
        public async Task ResultsStarts_CountEveryFormOfTheirAddress_AndARefusedOneStartsNothing()
        {
            int Runs = 0;
            await using ResultsHost R = await ResultsHost.Start(Run: (Plan, Progress, Token, Options) =>
            {
                Interlocked.Increment(ref Runs);
                return Returns()(Plan, Progress, Token, Options);
            });
            File.WriteAllText(R.In("Alpha.yaml"), Search("First trip"));
            using Browser First = await R.Host.SignedIn();
            using Browser Second = await R.Host.SignedIn();
            WebPage Page = await First.Get("/results");
            await Second.Get("/results");
            int Counted = 0;
            foreach (string Query in RefusedElsewhere("start"))
            {
                AssertRefused(await First.Post("/results" + Query, Fields(Page)), R.Host, Query);
            }
            foreach (string Query in RefusedCounted("start"))
            {
                AssertRefused(await First.Post("/results" + Query, Fields(Page)), R.Host, Query);
                Counted++;
            }
            Assert.That((Runs, R.Gov.Requests), Is.EqualTo((0, 0)), "nothing started");
            Assert.That(Element(await First.Get("/results"), "progress"), Is.Null);

            //the same page's fields with the one handler: a run
            WebPage Started = await First.Post("/results?handler=Start", Fields(await First.Get("/results")));
            Assert.That((Started.Status, Started.Location), Is.EqualTo((HttpStatusCode.Redirect, "/results")));
            Counted++;
            await Ended(First);
            Assert.That(Runs, Is.EqualTo(1));

            string[] Forms = Accepted("start");
            for (int i = 0; Counted < CampertronWebHost.RunsPerClient; i++, Counted++)
            {
                Browser Either = i % 2 == 0 ? Second : First;
                Assert.That((await Either.Post("/results" + Forms[i % Forms.Length], ("revision", "0"))).Status, Is.EqualTo(HttpStatusCode.Redirect), "an out-of-date page counts: " + Forms[i % Forms.Length]);
            }
            foreach (string Query in Forms.Concat(RefusedCounted("start")))
            {
                Assert.That((await Second.Post("/results" + Query, Fields(await Second.Get("/results")))).Status, Is.EqualTo(HttpStatusCode.TooManyRequests), Query);
            }
            Assert.That(Runs, Is.EqualTo(1));
            Assert.That((await First.Post("/results", ("revision", "0"), ("action", "clear"))).Status, Is.EqualTo(HttpStatusCode.Redirect), "the choice has no limit of its own");
            AssertQuiet(R.Host);
        }

        // The theme (D110): thirty a minute from a client in every form of its address, never with the refresh's ten; a refused one
        // sets no cookie. (Before TD-71's correction a repeated "theme" was counted with the refresh's actions.)
        [Test]
        public async Task ThemeChoices_CountEveryFormOfTheirAddress_NeverWithTheRefresh_AndARefusedOneSetsNoCookie()
        {
            var Monitoring = new MonitoringPageTests();
            Monitoring.SetUp();
            try
            {
                await using SystemHost S = await SystemHost.Start();
                using Browser First = await S.Host.SignedIn();
                using Browser Second = await S.Host.SignedIn();
                await First.Get(Address);
                await Second.Get(Address);
                string Cookie = S.Host.Service<WebTheme>().CookieName;
                int Counted = 0;
                //more refused forms whose first name is theme than the refresh has actions: none of them is a refresh's
                for (int i = 0; i < CampertronWebHost.RefreshActionsPerClient + 2; i++)
                {
                    string Query = RefusedCounted("theme")[i % 3];
                    AssertRefused(await (i % 2 == 0 ? First : Second).Post(Address + Query, ("theme", "dark")), S.Host, Query);
                    Counted++;
                }
                foreach (string Query in new[] { "?handler=&handler=theme", "?handler=x&handler=theme" })
                {
                    //the page's own POST would run, which the refresh's limit counts (every POST but the theme's)
                    AssertRefused(await First.Post(Address + Query, ("theme", "dark")), S.Host, Query);
                }
                Assert.That(First.Cookie(Cookie) ?? Second.Cookie(Cookie), Is.Null, "no theme chosen");
                await StartRefresh(Second);
                S.Fake.Await(S.Fake.Downloading, "the refresh's limit was left to the refresh");

                string[] Forms = Accepted("theme");
                for (int i = 0; Counted < CampertronWebHost.ThemeChoicesPerClient; i++, Counted++)
                {
                    Browser Either = i % 2 == 0 ? First : Second;
                    WebPage Chosen = await Either.Post(Address + Forms[i % Forms.Length], ("theme", i % 2 == 0 ? "dark" : "light"));
                    Assert.That(Chosen.Status, Is.EqualTo(HttpStatusCode.Redirect), Forms[i % Forms.Length]);
                    Assert.That(Chosen.SetCookies.Any(C => C.StartsWith(Cookie + "=", StringComparison.Ordinal)), Is.True);
                }
                foreach (string Query in Forms.Concat(RefusedCounted("theme")))
                {
                    WebPage Limited = await First.Post(Address + Query, ("theme", "light"));
                    Assert.That(Limited.Status, Is.EqualTo(HttpStatusCode.TooManyRequests), Query);
                    Assert.That(Limited.SetCookies.Any(C => C.StartsWith(Cookie + "=", StringComparison.Ordinal)), Is.False);
                }
                AssertQuiet(S.Host);
            }
            finally
            {
                Monitoring.TearDown();
            }
        }

        // ---- the sign-in, a GET, another key ----

        // A refused address refuses before the sign-in as for the owner: nothing runs, no session begins. A page's own address still
        // leads a browser that is not signed in to the sign-in; a GET of a live page's answer is refused in the same way; a key that
        // only resembles "handler" names no handler and runs the page's own
        [Test]
        public async Task ARefusedAddress_RunsNothingForAnyone_AGetsToo_AndAnotherKeyIsNoHandler()
        {
            await using WebTestHost Host = await SearchesPageTests.Start();
            File.WriteAllText(Path.Join(Host.Folder, "Email.yaml"), EmailText);
            using Browser Visitor = Host.Browser();
            await Visitor.Get("/signin");
            WebPage Asked = await Visitor.Post("/settings/email?handler=test", ("action", "save"));
            Assert.That((Asked.Status, Asked.Location), Is.EqualTo((HttpStatusCode.Redirect, "/signin")), "the one handler: to the sign-in");
            AssertRefused(await Visitor.Post("/settings/email?handler=test&handler=test", ("action", "save")), Host, "not signed in");
            AssertRefused(await Visitor.Post("/signin?handler=&handler=x", ("Password", WebTestHost.Password)), Host, "the sign-in's own page");
            Assert.That(Visitor.Cookie(Host.SessionCookie), Is.Null, "no session began");
            AssertRefused(await Visitor.Get("/results?handler=progress&handler=progress"), Host, "a GET");
            Assert.That(SentWith, Is.Empty);

            using Browser Owner = await Host.SignedIn();
            AssertRefused(await Owner.Get("/results?handler=view&handler=progress"), Host, "a live page's GET");
            AssertRefused(await Owner.Get("/settings/system?handler="), Host, "an empty name");
            WebPage Head = await Owner.Send(new HttpRequestMessage(HttpMethod.Head, "/results?handler=progress&handler=progress"));
            Assert.That((Head.Status, Head.Bytes.Length), Is.EqualTo((HttpStatusCode.BadRequest, 0)));
            Assert.That((await Owner.Get("/results?handler=view")).Status, Is.EqualTo(HttpStatusCode.OK), "the live page's own address");
            Assert.That((await Owner.Get("/healthz")).Status, Is.EqualTo(HttpStatusCode.OK));

            //the guided setup's test, refused; the one handler with a forged token: the antiforgery check still refuses it
            AssertRefused(await Owner.Post("/guided-setup/email/notifications?handler=test&handler=x", ("revision", "0")), Host, "the guided setup's test");
            WebPage Page = await Owner.Get("/settings/email");
            Assert.That((await Owner.Post("/settings/email?handler=test", SettingsForm.Fields(Page, null, ("__RequestVerificationToken", "forged")).ToArray())).Status, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(SentWith, Is.Empty);

            foreach (string Query in new[] { "?handlers=test", "?xhandler=test", "?returnUrl=%2Fsettings%2Femail%3Fhandler%3Dtest" })
            {
                WebPage Other = await Owner.Post("/settings/email" + Query, SettingsForm.Fields(Page, null).ToArray());
                Assert.That(Other.Status, Is.EqualTo(HttpStatusCode.OK), Query);
                Assert.That(SettingsForm.Element(Other, "test-result"), Is.Null, "no test's result: the page's own POST ran");
                Page = Other;
            }
            Assert.That(SentWith, Is.Empty);
            AssertQuiet(Host);
        }
    }
}
