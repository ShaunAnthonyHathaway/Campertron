using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.RazorPages.Infrastructure;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace CampertronWebTests
{
    // The handler a request names (TD-71; business-rules-settings §31; ER-38): one identity, the handler Razor Pages runs, for every
    // limit that depends on it; an address that names it other than once, as one short word of letters, refused. Razor Pages itself
    // is the oracle: its own page descriptors and its own handler selector decide which handler a request runs, and every limit
    // must count exactly that one. Every handler of every page is listed here with the limits that count it, so a new handler (or
    // a page whose route names a handler) fails these tests until it is classified.
    public class WebHandlerTests
    {
        // ---- the identity ----

        [TestCase("", false)]
        [TestCase("?handler=test", false)]
        [TestCase("?handler=TEST", false)]
        [TestCase("?HANDLER=test", false)]
        [TestCase("?handler=%74est", false)]
        [TestCase("?%68andler=test", false)]
        [TestCase("?handler=made", false)]
        [TestCase("?handler=test&run=7", false)]
        [TestCase("?handlers=test", false)]
        [TestCase("?xhandler=test&handlerx=start", false)]
        [TestCase("?returnUrl=%2Fsettings%2Femail%3Fhandler%3Dtest%26handler%3Dx", false)]
        [TestCase("?handler=abcdefghijklmnopqrstuvwxyzABCDEF", false)]
        [TestCase("?handler=test&handler=test", true)]
        [TestCase("?handler=test&handler=start", true)]
        [TestCase("?handler=test&handler=", true)]
        [TestCase("?handler=&handler=test", true)]
        [TestCase("?handler=", true)]
        [TestCase("?handler", true)]
        [TestCase("?handler=&handler=", true)]
        [TestCase("?handler=&handler=start&handler=x", true)]
        [TestCase("?handler=Test&HANDLER=test", true)]
        [TestCase("?handler=test&%68andler=test", true)]
        [TestCase("?handler=%74est&handler=test", true)]
        [TestCase("?handler=te+st", true)]
        [TestCase("?handler=te%20st", true)]
        [TestCase("?handler=test%00", true)]
        [TestCase("?handler=test%2Cstart", true)]
        [TestCase("?handler=test;handler=start", true)]
        [TestCase("?handler=made-up", true)]
        [TestCase("?handler=step2", true)]
        [TestCase("?handler=%ZZ", true)]
        [TestCase("?handler=%C3%28", true)]
        [TestCase("?handler=te%C5%BFt", true)]
        [TestCase("?handler=%EF%BC%B4est", true)]
        [TestCase("?handler=abcdefghijklmnopqrstuvwxyzABCDEFG", true)]
        public void AnAddressThatNamesItsHandlerOtherThanOnce_AsOneShortWordOfLetters_IsRefused(string Query, bool Refused)
        {
            Assert.That(WebHandlers.IsRefused(Request("POST", "/settings/email", Query)), Is.EqualTo(Refused));
            Assert.That(WebHandlers.IsRefused(Request("GET", "/results", Query)), Is.EqualTo(Refused), "a GET's address the same");
        }

        [Test]
        public void ManyValuesOrAVeryLongOne_AreRefused_AndTheIdentityIsTheFirstValue()
        {
            Assert.That(WebHandlers.MaxLength, Is.EqualTo(32));
            Assert.That(WebHandlers.IsRefused(Request("POST", "/results", "?" + string.Join("&", Enumerable.Repeat("handler=start", 200)))), Is.True, "two hundred of the same");
            Assert.That(WebHandlers.IsRefused(Request("POST", "/results", "?handler=" + new string('s', 70_000))), Is.True, "far beyond the bound");
            Assert.That(WebHandlers.Name(Request("POST", "/results", "?handler=start&handler=cancel")), Is.EqualTo("start"), "Razor Pages runs the first");
            Assert.That(WebHandlers.Name(Request("POST", "/results", "?handler=&handler=start")), Is.EqualTo(string.Empty), "an empty first: the page's own handler");
            Assert.That(WebHandlers.Name(Request("POST", "/results", "?handlers=start")), Is.Null);
            Assert.That(WebHandlers.Is(Request("POST", "/results", "?handler=sTaRt"), "start"), Is.True, "without regard to case, as Razor Pages compares");
            Assert.That(WebHandlers.Is(Request("POST", "/results", "?handler=%73tart"), "start"), Is.True, "read decoded, as Razor Pages reads it");
            Assert.That(WebHandlers.Is(Request("POST", "/results", "?handler=start&handler=start"), "start"), Is.True, "counted as the handler that would run, then refused");
            Assert.That(WebHandlers.Is(Request("POST", "/results", "?handler=x&handler=start"), "start"), Is.False, "the first runs, not the second");
        }

        // The limits count by the handler that runs whatever else the address says, for each of TD-71's four and the transfer
        // page's: the repeated, conflicting, cased and encoded forms count as the handler Razor Pages would run (the first name),
        // and a form whose first name is another runs that one, which these limits don't count
        [TestCase("/settings/email", "test", "test")]
        [TestCase("/guided-setup/email/notifications", "test", "test")]
        [TestCase("/searches", "create", "file")]
        [TestCase("/searches/Alpha.yaml", "saveas", "file")]
        [TestCase("/guided-setup/email/search", "create", "file")]
        [TestCase("/results", "start", "run")]
        [TestCase("/settings/system", "theme", "theme")]
        [TestCase("/settings/transfer", "unlock", "transfer passphrase")]
        [TestCase("/settings/transfer", "download", "transfer passphrase")]
        [TestCase("/settings/transfer", "beamstart", "transfer passphrase")]
        [TestCase("/settings/transfer", "beamsendnow", "transfer passphrase")]
        public void EachHandlersLimit_CountsTheHandlerThatRuns_InEveryFormOfTheAddress(string Path_, string Handler, string Limit)
        {
            string Upper = Handler.ToUpperInvariant();
            string Encoded = "%" + ((int)Handler[0]).ToString("X2", System.Globalization.CultureInfo.InvariantCulture) + Handler.Substring(1);
            foreach (string Query in new[] { "?handler=" + Handler, "?handler=" + Upper, "?HANDLER=" + Handler, "?handler=" + Encoded, "?handler=" + Handler + "&handler=" + Handler,
                "?handler=" + Handler + "&handler=x", "?handler=" + Handler + "&handler=", "?handler=" + Handler + "&HANDLER=" + Upper, "?handler=" + Encoded + "&handler=" + Handler })
            {
                Assert.That(Limits("POST", Path_, Query), Does.Contain(Limit), Query);
            }
            foreach (string Query in new[] { "?handler=x&handler=" + Handler, "?handler=&handler=" + Handler, "", "?handlers=" + Handler, "?xhandler=" + Handler })
            {
                Assert.That(Limits("POST", Path_, Query), Is.EqualTo(Limits("POST", Path_, "?handler=x")), "the page's own handler runs: " + Query);
            }
            Assert.That(Limits("GET", Path_, "?handler=" + Handler), Is.Empty, "a GET is never counted with an action");
        }

        // ---- Razor Pages as the oracle ----

        // For every page, every method and every form of an address: a limit counts a handler exactly when Razor Pages' own selector
        // runs it (the framework's page descriptors and IPageHandlerMethodSelector, the code the pages run through)
        [Test]
        public async Task TheHandlerTheLimitsCount_IsTheOneRazorPagesRuns_ForEveryPageAndEveryFormOfTheAddress()
        {
            await using WebTestHost Host = await WebTestHost.Start(WithPassword: true);
            IPageHandlerMethodSelector Selector = Host.App.Services.GetRequiredService<IPageHandlerMethodSelector>();
            List<CompiledPageActionDescriptor> Pages = await CompiledPages(Host);
            Assert.That(Pages, Has.Count.EqualTo(13));
            int Checked = 0;
            foreach (CompiledPageActionDescriptor Page in Pages)
            {
                foreach (string Method in new[] { "GET", "HEAD", "POST" })
                {
                    List<string> Names = Page.HandlerMethods.Where(H => H.Name != null).Select(H => H.Name!).Distinct().ToList();
                    var Queries = new List<string> { "", "?handler=", "?handler", "?handler=&handler=", "?handler=nothere", "?handlers=x", "?handler=te%C5%BFt", "?handler=%C5%BF", "?handler=%C4%B1" };
                    foreach (string Name in Names.Concat(new[] { "zz" }))
                    {
                        string Lower = Name.ToLowerInvariant();
                        string Other = Names.FirstOrDefault(N => !string.Equals(N, Name, StringComparison.OrdinalIgnoreCase))?.ToLowerInvariant() ?? "other";
                        Queries.AddRange(new[] { "?handler=" + Lower, "?handler=" + Name.ToUpperInvariant(), "?HANDLER=" + Name, "?handler=" + Lower + "&handler=" + Lower,
                            "?handler=" + Lower + "&handler=" + Other, "?handler=" + Other + "&handler=" + Lower, "?handler=&handler=" + Lower, "?handler=" + Lower + "&handler=",
                            "?handler=" + Lower + "&HANDLER=" + Other, "?%68andler=" + Lower, "?handler=" + Lower + "%00", "?handler=" + Lower + "+" });
                    }
                    foreach (string Query in Queries)
                    {
                        HttpRequest Asked = Request(Method, "/" + Page.AttributeRouteInfo!.Template, Query);
                        var Context = new PageContext(new ActionContext(Asked.HttpContext, new RouteData(), Page)) { ActionDescriptor = Page };
                        HandlerMethodDescriptor? Ran = Selector.Select(Context);
                        foreach (HandlerMethodDescriptor Handler in Page.HandlerMethods.Where(H => H.Name != null))
                        {
                            bool Runs = ReferenceEquals(Ran, Handler);
                            //a HEAD runs a GET's handler (Razor Pages' own fallback)
                            bool Counted = WebHandlers.Is(Asked, Handler.Name!) && string.Equals(Handler.HttpMethod, Method == "HEAD" ? "GET" : Method, StringComparison.OrdinalIgnoreCase);
                            Assert.That(Counted, Is.EqualTo(Runs), Page.ViewEnginePath + " " + Method + " " + Query + ": " + Handler.HttpMethod + " " + Handler.Name);
                            Checked++;
                        }
                    }
                }
            }
            Assert.That(Checked, Is.GreaterThan(2000));
        }

        // ---- the inventory: every handler of every page, classified ----

        // the limits that count a request besides every request's own (240 a client): the host's own predicates and the page's
        // endpoint policy (the password pages' per-client limit)
        internal static string Limits(string Method, string Path_, string Query, CompiledPageActionDescriptor? Page = null)
        {
            HttpContext Context = Request(Method, Path_, Query).HttpContext;
            var Found = new List<string>();
            if (CampertronWebHost.IsCredentialsPost(Context)) Found.Add("credentials");
            if (Page?.ModelTypeInfo?.GetCustomAttributes(typeof(EnableRateLimitingAttribute), true).OfType<EnableRateLimitingAttribute>().Any(A => A.PolicyName == CampertronWebHost.CredentialsPolicy) == true
                && HttpMethods.IsPost(Method))
            {
                Found.Add("credentials-client");
            }
            if (CampertronWebHost.IsTestPost(Context)) Found.Add("test");
            if (CampertronWebHost.IsFilePost(Context)) Found.Add("file");
            if (CampertronWebHost.IsRunPost(Context)) Found.Add("run");
            if (CampertronWebHost.IsMonitoringPost(Context)) Found.Add("monitoring");
            if (CampertronWebHost.IsRefreshPost(Context)) Found.Add("refresh");
            if (CampertronWebHost.IsThemePost(Context)) Found.Add("theme");
            if (WebTransferUploads.IsTransferPost(Context)) Found.Add("transfer");
            if (CampertronWebHost.IsTransferPassphrasePost(Context)) Found.Add("passphrase");
            return string.Join(" ", Found);
        }

        // Every handler of the web UI: its page's route, its method, its name ("" the page's own) and the limits that count it ("" no
        // limit but every request's 240 a client, for a GET because it only reads, for a POST by the design of its page). A handler
        // this list lacks fails the test: classify it here, with its limit, before it ships (TD-71)
        private static readonly (string Route, string Method, string Handler, string Limits)[] Inventory =
        {
            ("", "GET", "", ""),
            ("account/password", "GET", "", ""),
            ("account/password", "POST", "", "credentials credentials-client"),
            ("campgrounds/{view?}", "GET", "", ""),
            ("guided-setup/{method?}/{step?}/{file?}", "GET", "", ""),
            ("guided-setup/{method?}/{step?}/{file?}", "POST", "", ""),
            ("guided-setup/{method?}/{step?}/{file?}", "POST", "Test", "test"),
            ("guided-setup/{method?}/{step?}/{file?}", "POST", "Create", "file"),
            ("guided-setup/{method?}/{step?}/{file?}", "POST", "TurnOn", ""),
            ("monitoring", "GET", "", ""),
            ("monitoring", "GET", "View", ""),
            ("monitoring", "GET", "Progress", ""),
            ("monitoring", "POST", "Start", "monitoring"),
            ("monitoring", "POST", "Stop", "monitoring"),
            ("monitoring", "POST", "Restart", "monitoring"),
            ("results", "GET", "", ""),
            ("results", "GET", "View", ""),
            ("results", "GET", "Progress", ""),
            ("results", "POST", "", ""),
            ("results", "POST", "Start", "run"),
            ("results", "POST", "Cancel", ""),
            ("searches/{file?}", "GET", "", ""),
            ("searches/{file?}", "POST", "", ""),
            ("searches/{file?}", "POST", "Create", "file"),
            ("searches/{file?}", "POST", "SaveAs", "file"),
            ("settings/{file?}", "GET", "", ""),
            ("settings/{file?}", "POST", "", ""),
            ("settings/{file?}", "POST", "Test", "test"),
            ("settings/system", "GET", "", ""),
            ("settings/system", "GET", "View", ""),
            ("settings/system", "GET", "Progress", ""),
            ("settings/system", "POST", "Theme", "theme"),
            ("settings/system", "POST", "Start", "refresh"),
            ("settings/system", "POST", "Cancel", "refresh"),
            ("settings/transfer", "GET", "", ""),
            ("settings/transfer", "GET", "View", ""),
            ("settings/transfer", "GET", "Progress", ""),
            ("settings/transfer", "POST", "Export", "transfer"),
            ("settings/transfer", "POST", "Choose", "transfer"),
            ("settings/transfer", "POST", "Back", "transfer"),
            ("settings/transfer", "POST", "Download", "transfer passphrase"),
            ("settings/transfer", "POST", "Import", "transfer"),
            ("settings/transfer", "POST", "Upload", "transfer"),
            ("settings/transfer", "POST", "Unlock", "transfer passphrase"),
            ("settings/transfer", "POST", "Select", "transfer"),
            ("settings/transfer", "POST", "Again", "transfer"),
            ("settings/transfer", "POST", "Apply", "transfer"),
            ("settings/transfer", "POST", "Cancel", "transfer"),
            // Beam (D154): every POST with the page's own limit; a receiver's start and a send also with the key derivations'
            ("settings/transfer", "POST", "BeamSend", "transfer"),
            ("settings/transfer", "POST", "BeamDestination", "transfer"),
            ("settings/transfer", "POST", "BeamTarget", "transfer"),
            ("settings/transfer", "POST", "BeamSendNow", "transfer passphrase"),
            ("settings/transfer", "POST", "BeamCancel", "transfer"),
            ("settings/transfer", "POST", "BeamReceive", "transfer"),
            ("settings/transfer", "POST", "BeamStart", "transfer passphrase"),
            ("settings/transfer", "POST", "BeamStop", "transfer"),
            ("settings/transfer", "POST", "BeamSpell", "transfer"),
            ("setup", "GET", "", ""),
            ("setup", "POST", "", "credentials credentials-client"),
            ("setup", "POST", "NewCode", "credentials credentials-client"),
            ("signin", "GET", "", ""),
            ("signin", "POST", "", "credentials credentials-client"),
            ("signout", "GET", "", ""),
            ("signout", "POST", "", "")
        };

        // a name the page does not have runs the page's own POST handler (or none, which WebPageRules refuses): counted as that one,
        // or by the page's own limit of every POST; never with a laxer one
        private static readonly Dictionary<string, string> UnknownName = new()
        {
            [""] = "",
            ["account/password"] = "credentials credentials-client",
            ["campgrounds/{view?}"] = "",
            ["guided-setup/{method?}/{step?}/{file?}"] = "",
            ["monitoring"] = "monitoring",
            ["results"] = "",
            ["searches/{file?}"] = "",
            ["settings/{file?}"] = "",
            ["settings/system"] = "refresh",
            ["settings/transfer"] = "transfer",
            ["setup"] = "credentials credentials-client",
            ["signin"] = "credentials credentials-client",
            ["signout"] = ""
        };

        // an address of each page's route
        private static string Sample(string Route) => "/" + Route.Replace("{view?}", "park").Replace("{method?}/{step?}/{file?}", "email/notifications").Replace("{file?}", Route.StartsWith("searches", StringComparison.Ordinal) ? "Alpha.yaml" : "email");

        [Test]
        public async Task EveryHandlerOfEveryPage_IsClassifiedWithItsLimits_AndNoPagesRouteNamesAHandler()
        {
            await using WebTestHost Host = await WebTestHost.Start(WithPassword: true);
            List<CompiledPageActionDescriptor> Pages = await CompiledPages(Host);
            var Found = new List<(string, string, string)>();
            foreach (CompiledPageActionDescriptor Page in Pages)
            {
                string Route = Page.AttributeRouteInfo!.Template!.TrimStart('/');
                Assert.That(Route, Does.Not.Contain("handler").IgnoreCase, "a route with a handler part would name the handler past the address's query: " + Route);
                Assert.That(Page.RouteValues.Keys, Has.None.EqualTo("handler").IgnoreCase);
                foreach (HandlerMethodDescriptor Handler in Page.HandlerMethods)
                {
                    string Name = Handler.Name ?? string.Empty;
                    string Method = Handler.HttpMethod.ToUpperInvariant();
                    Found.Add((Route, Method, Name));
                    Assert.That(Name.Length <= WebHandlers.MaxLength && Name.All(char.IsAsciiLetter), Is.True, "every handler's name is one short word of letters, which no check refuses: " + Name);
                    List<string> Listed = Inventory.Where(E => E.Route == Route && E.Method == Method && E.Handler == Name).Select(E => E.Limits).ToList();
                    Assert.That(Listed, Has.Count.EqualTo(1), "a handler the inventory lacks: classify " + Method + " /" + Route + " " + Name + " with its limit (TD-71)");
                    string Query = Name.Length == 0 ? "" : "?handler=" + Name.ToLowerInvariant();
                    Assert.That(Limits(Method, Sample(Route), Query, Page), Is.EqualTo(Listed[0]), Method + " /" + Route + " " + Name);
                    Assert.That(WebHandlers.IsRefused(Request(Method, Sample(Route), Query)), Is.False, "the page's own address is never refused");
                    if (Name.Length > 0)
                    {
                        Assert.That(Limits(Method, Sample(Route), "?handler=" + Name + "&handler=" + Name, Page), Is.EqualTo(Listed[0]), "a repeated name counts as the one");
                    }
                }
                if (Page.HandlerMethods.Any(H => string.Equals(H.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase)))
                {
                    Assert.That(Limits("POST", Sample(Route), "?handler=nothere", Page), Is.EqualTo(UnknownName[Route]), "an unknown name on /" + Route);
                }
            }
            Assert.That(Found, Is.EquivalentTo(Inventory.Select(E => (E.Route, E.Method, E.Handler))), "the inventory names exactly the web UI's handlers");
            Assert.That(Found.Where(F => F.Item2 != "GET" && F.Item2 != "POST"), Is.Empty, "the web UI answers GET, HEAD and POST only (WebSecurity.Methods)");
        }

        // The limits read a handler only through the one identity: no source of the web UI reads the query's "handler" itself but
        // WebHandlers and the live pages' observation (WebLive.IsObservation: any of its handlers, stricter, never laxer)
        [Test]
        public void NoCodeReadsTheHandlerFromTheQuery_ButTheOneIdentityAndTheLivePagesObservation()
        {
            string Root = TestContext.CurrentContext.TestDirectory;
            while (!File.Exists(Path.Join(Root, "Campertron.sln")))
            {
                Root = Path.GetDirectoryName(Root) ?? throw new AssertionException("the repository was not found above the test folder");
            }
            var Readers = new List<string>();
            foreach (string File_ in Directory.EnumerateFiles(Path.Join(Root, "CampertronWeb"), "*.cs", SearchOption.AllDirectories))
            {
                string Relative = Path.GetRelativePath(Root, File_).Replace('\\', '/');
                if (Relative.Contains("/bin/") || Relative.Contains("/obj/"))
                {
                    continue;
                }
                //the code without its comments: a word in quotes, the query's "handler", is read only where it is used
                string Code = string.Join("\n", File.ReadAllLines(File_).Select(Line => Line.TrimStart().StartsWith("//", StringComparison.Ordinal) ? string.Empty : Line));
                if (Regex.IsMatch(Code, "\"handler\"", RegexOptions.IgnoreCase))
                {
                    Readers.Add(Relative);
                }
            }
            Assert.That(Readers, Is.EquivalentTo(new[] { "CampertronWeb/WebHandlers.cs", "CampertronWeb/WebLive.cs" }));
        }

        // ---- helpers ----

        internal static HttpRequest Request(string Method, string Path_, string Query)
        {
            var Context = new DefaultHttpContext();
            Context.Request.Method = Method;
            Context.Request.Path = Path_;
            Context.Request.QueryString = new QueryString(Query);
            return Context.Request;
        }

        // the web UI's pages as Razor Pages compiled them: their routes, their handlers and their models
        internal static async Task<List<CompiledPageActionDescriptor>> CompiledPages(WebTestHost Host)
        {
            IActionDescriptorCollectionProvider Provider = Host.App.Services.GetRequiredService<IActionDescriptorCollectionProvider>();
            PageLoader Loader = Host.App.Services.GetRequiredService<PageLoader>();
            var Pages = new List<CompiledPageActionDescriptor>();
            foreach (PageActionDescriptor Page in Provider.ActionDescriptors.Items.OfType<PageActionDescriptor>())
            {
                Pages.Add(Page as CompiledPageActionDescriptor ?? await Loader.LoadAsync(Page, EndpointMetadataCollection.Empty));
            }
            return Pages;
        }
    }
}
