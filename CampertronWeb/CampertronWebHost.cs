using System.Net;
using System.Security.Claims;
using System.Threading.RateLimiting;
using CampertronLibrary.function.WebAccess;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace CampertronWeb
{
    // The web UI's host (decisions D80, D81 and D92; business-rules-settings §31; engineering rule ER-38): Kestrel and Razor
    // Pages, built by hand on an empty builder (WebApplication.CreateEmptyBuilder), so that nothing reaches it that this
    // class does not put there:
    //  - no configuration from appsettings files, environment variables (ASPNETCORE_URLS, ASPNETCORE_ENVIRONMENT, the
    //    container image's ASPNETCORE_HTTP_PORTS) or the command line: where it listens is WebHostSettings' alone;
    //  - no logging provider: ASP.NET Core writes nothing to the console (D81); the web UI's lines are WebConsoleLines';
    //  - no developer exception page, no static files, no HTTPS redirection, no HSTS, no CORS.
    // ASP.NET Core's own services need its service container; the web UI's classes are registered there as single
    // instances of one host, with no static state, so several hosts run in one process (the tests do).
    public static class CampertronWebHost
    {
        internal const string Scheme = CookieAuthenticationDefaults.AuthenticationScheme;
        internal const string SessionClaim = "campertron.session";
        internal const string CredentialsPolicy = "credentials";
        // the most POSTs with a password or a setup code a client may send in a rate window (a minute), and all clients
        // together; the most requests of any kind a client may send in it
        internal const int CredentialsPerClient = 5;
        internal const int CredentialsInAll = 30;
        internal const int RequestsPerClient = 240;
        // the most test notifications a client may ask for in a rate window (v0.3.0's PR 5: each one reads a secret and sends
        // an email or an ntfy message); one at a time in the web UI (WebSettingsWorkspaces)
        internal const int TestsPerClient = 5;
        // the most search files a client may ask to create in a rate window (v0.3.0's PR 6: New search and Save As each
        // write a new file in the settings folder)
        internal const int FilesPerClient = 20;
        // the most searches a client may ask to start in a rate window (v0.3.0's PR 7: each run asks recreation.gov for its
        // months); one at a time in the web UI and five minutes after a block in any case (WebResultsRuns)
        internal const int RunsPerClient = 10;
        // the most monitoring actions a client may send in a rate window (v0.3.0's PR 8: Start, Stop and Restart of the web
        // UI's monitoring); one at a time in the web UI in any case (WebMonitoring)
        internal const int MonitoringActionsPerClient = 10;
        // the most actions a client may send to the system page in a rate window (v0.3.0's PR 9: Start refresh, each a
        // download of about 570 MB, and Cancel, as the monitoring page's); one refresh at a time in the web UI in any case
        // (WebRefresh)
        internal const int RefreshActionsPerClient = 10;
        // the most theme choices a client may send in a rate window (D110: the system page's "?handler=theme", which only
        // sets this browser's theme cookie); not counted with the refresh's actions
        internal const int ThemeChoicesPerClient = 30;
        // Export and Import (v0.4.0's phase 19, D139): the most POSTs a client may send to the transfer page in a rate window (any
        // handler: an export begun, a choice, a download, an upload, a passphrase, a preview, an apply, a cancel); and, of them, the
        // most that may make a key derivation of 600,000 iterations (a passphrase's check, a package made for a download), of a
        // client and of all clients together, so that no one can keep the computer deriving keys. One step at a time in the web UI
        // in any case (WebTransfer)
        internal const int TransferActionsPerClient = 20;
        internal const int PassphraseChecksPerClient = 5;
        internal const int PassphraseChecksInAll = 30;
        // the largest request body (later pages' forms are far smaller) and the limits of a form (the searches page takes more
        // entries, SearchesModel.MaxFormValues, and the same other limits). One request alone may be larger: the transfer page's
        // upload of a settings package (D139, WebTransferUploads.UploadRequestBytes), which ASP.NET Core's form reader never reads
        internal const long MaxRequestBytes = 1024 * 1024;
        internal const int MaxFormValues = 256;
        internal const int MaxFormKeyLength = 256;
        internal const int MaxFormValueLength = 64 * 1024;
        internal const string HealthPath = "/healthz";
        // the guided setup's pages (v0.3.0's PR 10, D100): its test and its New search count with the settings pages' tests
        // and the searches pages' new files
        internal const string GuidedSetupPath = "/guided-setup";
        internal const string HealthText = "ok";

        // the names of the session cookie and the forms' cookie: with the settings folder's own short name
        // (WebKeyRepository.InstanceId), because a browser keeps cookies by host name alone, not by port, and two web UIs on
        // one computer would otherwise replace each other's
        internal static string SessionCookie(string Instance) => "campertron-session-" + Instance;
        internal static string FormCookie(string Instance) => "campertron-form-" + Instance;

        // Builds the web UI. Settings.SettingsFolder's Web.keys must be prepared (WebKeyRepository.Prepare)
        public static WebApplication Build(WebHostSettings Settings)
        {
            WebApplicationBuilder Builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions
            {
                ApplicationName = typeof(CampertronWebHost).Assembly.GetName().Name,
                EnvironmentName = Environments.Production,
                ContentRootPath = AppContext.BaseDirectory
            });
            Builder.WebHost.UseKestrelCore().ConfigureKestrel(Options =>
            {
                Options.AddServerHeader = false;
                Options.Limits.MaxRequestBodySize = MaxRequestBytes;
                Options.Limits.MaxRequestHeadersTotalSize = 16 * 1024;
                Options.Limits.MaxRequestHeaderCount = 64;
                Options.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(15);
                Options.Limits.MaxConcurrentConnections = 256;
                void Http1(ListenOptions Listen) => Listen.Protocols = HttpProtocols.Http1;
                if (Settings.ListenLocalhost)
                {
                    Options.ListenLocalhost(Settings.Port, Http1);
                }
                else if (Settings.Listen != null)
                {
                    Options.Listen(Settings.Listen, Settings.Port, Http1);
                }
                else
                {
                    Options.ListenAnyIP(Settings.Port, Http1);
                }
            });
            IServiceCollection Services = Builder.Services;
            Services.Configure<HostOptions>(Options => Options.ShutdownTimeout = TimeSpan.FromSeconds(5));
            Services.Configure<ConsoleLifetimeOptions>(Options => Options.SuppressStatusMessages = true);
            //the empty builder registers the console's lifetime (ConsoleLifetime: the process's Ctrl+C, SIGINT, SIGQUIT and SIGTERM, and
            //its exit, stop the web UI). Web mode keeps it. A web UI an application hosts in its own process (v0.7.0's PR B) takes none
            //of the process's signals: the application alone stops it (WebHostedLifetime)
            if (Settings.Hosted != null)
            {
                Services.RemoveAll<IHostLifetime>();
                Services.AddSingleton<IHostLifetime, WebHostedLifetime>();
            }

            var Lines = new WebConsoleLines(Settings);
            var Passwords = new WebPasswordFile(Settings.SettingsFolder);
            var Sessions = new WebSessions(Settings.UtcNow);
            var Setup = new WebSetupCode(Settings.UtcNow);
            var Keys = new WebKeyRepository(Settings.SettingsFolder);
            string Instance = Keys.InstanceId();
            Services.AddSingleton(Settings);
            Services.AddSingleton(Lines);
            Services.AddSingleton(Passwords);
            Services.AddSingleton(Sessions);
            Services.AddSingleton(Setup);
            //the web UI's theme (D110): each browser's own choice, in its own cookie; nothing of it is kept here
            Services.AddSingleton(new WebTheme(Instance));
            var CampgroundData = new WebCampgroundData(Settings);
            Services.AddSingleton(CampgroundData);
            //the campgrounds pages' reads (v0.3.0's PR 9, D99): the library's lookup queries, read-only
            Services.AddSingleton(new WebCampgrounds(Settings));
            //the results page's one run at a time in this web UI (v0.3.0's PR 7, D97)
            //a hosted web UI's hold after a block is its application's, lent with the monitoring (v0.7.0's PR C, D197): one hold for both
            //interfaces' searches and the monitoring
            var Runs = Settings.Hosted?.Hold is CampertronLibrary.function.Forms.BlockHold Shared ? new WebResultsRuns(Shared, Settings.Hosted.HoldBegun) : new WebResultsRuns(Settings.Results.Time);
            Services.AddSingleton(Runs);
            var Workspaces = new WebSettingsWorkspaces(Settings, Sessions, CampgroundData, Runs);
            Services.AddSingleton(Workspaces);
            //the web UI's unattended monitoring (v0.3.0's PR 8, D83, D98): the library's MonitoringService, the web UI's own
            var Monitoring = new WebMonitoring(Settings, CampgroundData, Runs);
            Services.AddSingleton(Monitoring);
            //the web UI's refresh of the campground data (v0.3.0's PR 9, D99): the library's RidbRefreshService, the web UI's
            //own, with the results page's gate and the monitoring's pause
            var Refresh = new WebRefresh(Settings, Runs, Monitoring);
            Services.AddSingleton(Refresh);
            //the web UI's Export and Import (v0.4.0's phase 19, D139): one step at a time for all sessions, an apply held apart from a
            //refresh, and waited for when web mode stops; every rule is the transfer core's
            var Transfer = new WebTransfer(Refresh, Settings.Diagnostics);
            Services.AddSingleton(Transfer);
            //the web UI's Beam (v0.4.0's phase 23, D154): its one receiver or send, owned by the session that started it, one busy state
            //with Export and Import; made at a person's first start, never here. A session's end stops its receiver or send
            var Beam = new WebBeam(Settings, Transfer);
            Services.AddSingleton(Beam);
            Workspaces.SessionEnded += Beam.EndFor;

            //the keys of the session cookie and the antiforgery tokens: in the settings folder, owner-only (WebKeyRepository)
            Services.AddDataProtection().SetApplicationName("Campertron");
            Services.Configure<KeyManagementOptions>(Options => Options.XmlRepository = Keys);

            Services.AddAuthentication(Scheme).AddCookie(Scheme, Options =>
            {
                Options.Cookie.Name = SessionCookie(Instance);
                Options.Cookie.HttpOnly = true;
                Options.Cookie.SameSite = SameSiteMode.Strict;
                //Secure when the request is HTTPS, which it is only behind a trusted reverse proxy that says so
                Options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                Options.Cookie.IsEssential = true;
                Options.Cookie.Path = "/";
                //the ticket lives as long as a session can; the session's own end is WebSessions' (idle time, sign-out)
                Options.ExpireTimeSpan = WebSessions.AbsoluteLifetime;
                Options.SlidingExpiration = false;
                Options.LoginPath = "/signin";
                Options.AccessDeniedPath = "/signin";
                Options.ReturnUrlParameter = "returnUrl";
                Options.Events = new CookieAuthenticationEvents
                {
                    OnValidatePrincipal = async Context =>
                    {
                        string? Id = Context.Principal?.FindFirstValue(SessionClaim);
                        //a live page's script only looks: its requests never renew the session's idle time (D109)
                        bool Alive = WebLive.IsObservation(Context.Request) ? Sessions.Check(Id, Passwords.Fingerprint()) : Sessions.Use(Id, Passwords.Fingerprint());
                        if (!Settings.Access.PasswordProtection || !Alive)
                        {
                            Context.RejectPrincipal();
                            await Context.HttpContext.SignOutAsync(Scheme);
                        }
                    },
                    //a relative address, built here: to the setup while no password is set, else to the sign-in with the
                    //page that was asked for (a GET only; a path of this web UI, checked again by the sign-in)
                    OnRedirectToLogin = Context =>
                    {
                        HttpRequest Request = Context.Request;
                        string Target = Passwords.State() == WebPasswordState.Missing ? "/setup" : "/signin";
                        if (Target == "/signin" && HttpMethods.IsGet(Request.Method) && Request.Path != "/")
                        {
                            Target += QueryString.Create("returnUrl", Request.Path + Request.QueryString);
                        }
                        Context.Response.Redirect(Target);
                        return Task.CompletedTask;
                    },
                    OnRedirectToAccessDenied = Context =>
                    {
                        Context.Response.Redirect("/signin");
                        return Task.CompletedTask;
                    }
                };
            });
            //every page, and every address that is not named otherwise, needs the owner: a signed-in session, or no
            //password protection at all (Web.yaml). The sign-in, the setup, the stylesheet, the icon and the health answer
            //say so themselves (AllowAnonymous)
            Services.AddSingleton<IAuthorizationHandler, OwnerHandler>();
            Services.AddAuthorization(Options =>
            {
                AuthorizationPolicy Owner = new AuthorizationPolicyBuilder(Scheme).AddRequirements(new OwnerRequirement()).Build();
                Options.DefaultPolicy = Owner;
                Options.FallbackPolicy = Owner;
            });
            Services.AddAntiforgery(Options =>
            {
                Options.Cookie.Name = FormCookie(Instance);
                Options.Cookie.HttpOnly = true;
                Options.Cookie.SameSite = SameSiteMode.Strict;
                Options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                Options.Cookie.IsEssential = true;
                Options.Cookie.Path = "/";
                Options.SuppressXFrameOptionsHeader = true;
            });
            Services.Configure<FormOptions>(Options =>
            {
                Options.ValueCountLimit = MaxFormValues;
                Options.KeyLengthLimit = MaxFormKeyLength;
                Options.ValueLengthLimit = MaxFormValueLength;
                Options.BufferBodyLengthLimit = MaxRequestBytes;
                Options.MultipartBodyLengthLimit = MaxRequestBytes;
            });
            Services.Configure<RouteOptions>(Options => Options.LowercaseUrls = true);
            //Razor Pages posts are checked for their antiforgery token by default; no page turns that off. A page answers
            //only through one of its own handlers (WebPageRules)
            Services.AddRazorPages(Options => Options.Conventions.ConfigureFilter(new WebPageRules())).AddApplicationPart(typeof(CampertronWebHost).Assembly);

            Services.AddRateLimiter(Options =>
            {
                Options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                Options.OnRejected = (Rejected, Token) =>
                {
                    Rejected.HttpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(Settings.RateWindow.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    return ValueTask.CompletedTask;
                };
                //every request of a client; and every POST with a password or a setup code of all clients together, so that
                //many addresses can't keep the computer hashing passwords. The health answer is not counted: a container's
                //health check must not fail because a browser was busy
                Options.GlobalLimiter = PartitionedRateLimiter.CreateChained(
                    PartitionedRateLimiter.Create<HttpContext, string>(Context => Context.Request.Path == HealthPath
                        ? RateLimitPartition.GetNoLimiter("health")
                        : Fixed(WebSecurity.ClientKey(Context), RequestsPerClient, Settings)),
                    PartitionedRateLimiter.Create<HttpContext, string>(Context => IsCredentialsPost(Context)
                        ? Fixed("credentials", CredentialsInAll, Settings)
                        : RateLimitPartition.GetNoLimiter("other")),
                    //a client's test notifications (the settings pages' "?handler=test")
                    PartitionedRateLimiter.Create<HttpContext, string>(Context => IsTestPost(Context)
                        ? Fixed("test " + WebSecurity.ClientKey(Context), TestsPerClient, Settings)
                        : RateLimitPartition.GetNoLimiter("other")),
                    //a client's new search files (the searches pages' "?handler=create" and "?handler=saveas")
                    PartitionedRateLimiter.Create<HttpContext, string>(Context => IsFilePost(Context)
                        ? Fixed("file " + WebSecurity.ClientKey(Context), FilesPerClient, Settings)
                        : RateLimitPartition.GetNoLimiter("other")),
                    //a client's searches started (the results page's "?handler=start")
                    PartitionedRateLimiter.Create<HttpContext, string>(Context => IsRunPost(Context)
                        ? Fixed("run " + WebSecurity.ClientKey(Context), RunsPerClient, Settings)
                        : RateLimitPartition.GetNoLimiter("other")),
                    //a client's monitoring actions (the monitoring page's POSTs)
                    PartitionedRateLimiter.Create<HttpContext, string>(Context => IsMonitoringPost(Context)
                        ? Fixed("monitoring " + WebSecurity.ClientKey(Context), MonitoringActionsPerClient, Settings)
                        : RateLimitPartition.GetNoLimiter("other")),
                    //a client's refresh actions (the system page's POSTs but the theme's)
                    PartitionedRateLimiter.Create<HttpContext, string>(Context => IsRefreshPost(Context)
                        ? Fixed("refresh " + WebSecurity.ClientKey(Context), RefreshActionsPerClient, Settings)
                        : RateLimitPartition.GetNoLimiter("other")),
                    //a client's theme choices (the system page's "?handler=theme", D110)
                    PartitionedRateLimiter.Create<HttpContext, string>(Context => IsThemePost(Context)
                        ? Fixed("theme " + WebSecurity.ClientKey(Context), ThemeChoicesPerClient, Settings)
                        : RateLimitPartition.GetNoLimiter("other")),
                    //a client's Export and Import actions (D139: every POST to the transfer page, whatever its handler)
                    PartitionedRateLimiter.Create<HttpContext, string>(Context => WebTransferUploads.IsTransferPost(Context)
                        ? Fixed("transfer " + WebSecurity.ClientKey(Context), Settings.TransferActionsPerClient, Settings)
                        : RateLimitPartition.GetNoLimiter("other")),
                    //a client's passphrases and packages made (D139: each a key derivation), and all clients' together
                    PartitionedRateLimiter.Create<HttpContext, string>(Context => IsTransferPassphrasePost(Context)
                        ? Fixed("passphrase " + WebSecurity.ClientKey(Context), Settings.PassphraseChecksPerClient, Settings)
                        : RateLimitPartition.GetNoLimiter("other")),
                    PartitionedRateLimiter.Create<HttpContext, string>(Context => IsTransferPassphrasePost(Context)
                        ? Fixed("passphrases", Settings.PassphraseChecksInAll, Settings)
                        : RateLimitPartition.GetNoLimiter("other")));
                //the pages that take a password or a setup code: a client's POSTs to them
                Options.AddPolicy(CredentialsPolicy, Context => HttpMethods.IsPost(Context.Request.Method)
                    ? Fixed(WebSecurity.ClientKey(Context), CredentialsPerClient, Settings)
                    : RateLimitPartition.GetNoLimiter("read"));
            });

            List<System.Net.IPNetwork> Proxies = TrustedProxies(Settings.Access);
            WebApplication App = Builder.Build();
            //when the web UI stops, in this order: a refresh that can still stop is canceled (so a monitoring it pauses is not
            //started again), a search of the results page that still runs is canceled and waited for a bounded time, the
            //monitoring is stopped as the host's token stops it and waited for a bounded time, and the refresh is waited for
            //until it stopped at its checkpoint or finished its installation (WebRefresh.Shutdown). One registration, so the
            //order is this one
            //Since D139 no export or import step begins once web mode stops, and an apply that runs is waited for to its end (it
            //ends applied or rolled back, never abandoned), last. Since D154 a Beam receiver or send is stopped first, right after no
            //step may begin (its port closed, what arrived discarded), never waited for beyond its own end. Since v0.7.0's PR B a
            //monitoring this web UI borrowed (WebMonitoring.Owned false) is its application's: never stopped here
            App.Lifetime.ApplicationStopping.Register(() =>
            {
                Settings.Diagnostics?.Invoke(WebDiagnosticPoint.HostStoppingBegan, -1);
                Transfer.BeginShutdown();
                Beam.Shutdown();
                Refresh.BeginShutdown();
                Runs.Stop();
                if (Monitoring.Owned)
                {
                    Monitoring.Controller.Shutdown();
                }
                Refresh.Shutdown();
                Transfer.Shutdown();
                Settings.Diagnostics?.Invoke(WebDiagnosticPoint.HostStoppingEnded, -1);
            });
            App.Use(WebSecurity.Failures(Lines));
            App.Use(WebSecurity.Methods());
            if (Proxies.Count > 0)
            {
                //forwarded headers only from Web.yaml's trustedProxies (D81): the framework's own defaults, which trust this
                //computer's loopback addresses, are removed, so nothing is trusted that the file does not list. One proxy
                //(ForwardLimit 1): the address, the scheme and the host name as it says the browser sent them
                var Forwarded = new ForwardedHeadersOptions
                {
                    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost,
                    ForwardLimit = 1
                };
                Forwarded.KnownProxies.Clear();
                Forwarded.KnownIPNetworks.Clear();
                foreach (System.Net.IPNetwork Proxy in Proxies)
                {
                    Forwarded.KnownIPNetworks.Add(Proxy);
                }
                App.UseForwardedHeaders(Forwarded);
            }
            App.Use(WebSecurity.Hosts(Settings));
            App.Use(WebSecurity.Origins());
            App.UseRouting();
            App.UseRateLimiter();
            //an address that names its handler other than once, as one short word, is refused after the rate limits counted it (each
            //by the handler a page would run, WebHandlers) and before the sign-in, so no page runs a handler chosen from several (TD-71)
            App.Use(WebSecurity.Handlers());
            App.UseAuthentication();
            App.UseAuthorization();
            //the transfer page's upload (D139): its larger limit and its body read in memory, after the sign-in and before any page
            //or the antiforgery check reads it; any other multipart body to the transfer page refused unread
            App.Use(WebTransferUploads.Middleware());
            App.MapRazorPages();
            App.MapMethods("/assets/{name}", new[] { HttpMethods.Get, HttpMethods.Head }, WebAssets.Serve).AllowAnonymous();
            //the icon at the address browsers ask for by themselves (since v0.3.0's PR 11, D89): the same embedded file, no
            //sign-in (the sign-in page shows it too), the request checks, the rate limit and the headers as for any request
            App.MapMethods(WebAssets.FaviconPath, new[] { HttpMethods.Get, HttpMethods.Head }, WebAssets.ServeFavicon).AllowAnonymous();
            //the live pages' script (D108, D109): a literal address, which routing prefers to "/assets/{name}", and no
            //AllowAnonymous, so it needs the owner as every page does
            App.MapMethods(WebAssets.LiveScriptRoute, new[] { HttpMethods.Get, HttpMethods.Head }, WebAssets.ServeLiveScript);
            //the health answer (D85): whether the web UI answers, and nothing else. No sign-in (a container's health check
            //has no password) and no rate limit; the Host check and the headers apply as to every request
            App.MapMethods(HealthPath, new[] { HttpMethods.Get, HttpMethods.Head }, async Context =>
            {
                Context.Response.ContentType = "text/plain; charset=utf-8";
                if (!HttpMethods.IsHead(Context.Request.Method))
                {
                    await Context.Response.WriteAsync(HealthText, Context.RequestAborted);
                }
            }).AllowAnonymous();
            if (Settings.MapFailingPage)
            {
                App.MapGet("/test/fail", (HttpContext Context) => throw new InvalidOperationException("secret detail of a test failure, /a/path/that/must/not/show"));
            }
            return App;
        }

        private static FixedWindowRateLimiterOptions Window(int Permits, WebHostSettings Settings) => new FixedWindowRateLimiterOptions
        {
            PermitLimit = Permits,
            Window = Settings.RateWindow,
            QueueLimit = 0,
            AutoReplenishment = true
        };

        // Every limit of the web UI: a fixed window without a queue, whose permits are taken only by a request's first try (PT3's
        // F-05). ASP.NET Core's rate-limiting middleware tries a refused request a second time by its waiting path (AcquireAsync).
        // With no queue anywhere that second try can never wait for a permit; it could only take permits again from the limits
        // before the one that refused (the transfer page's 20 and a client's 240 counted a key derivation's refusal twice). So the
        // second try takes nothing and is refused at once: each request is counted once in each limit it meets, a refused one too
        private static RateLimitPartition<string> Fixed(string Key, int Permits, WebHostSettings Settings) =>
            RateLimitPartition.Get(Key, _ => new OneTry(new FixedWindowRateLimiter(Window(Permits, Settings))));

        internal sealed class OneTry : RateLimiter
        {
            private readonly RateLimiter Inner;

            internal OneTry(RateLimiter Inner)
            {
                this.Inner = Inner;
            }

            public override TimeSpan? IdleDuration => Inner.IdleDuration;
            public override RateLimiterStatistics? GetStatistics() => Inner.GetStatistics();
            protected override RateLimitLease AttemptAcquireCore(int PermitCount) => Inner.AttemptAcquire(PermitCount);
            // the waiting path: no queue, so nothing to wait for and nothing taken
            protected override ValueTask<RateLimitLease> AcquireAsyncCore(int PermitCount, CancellationToken Cancel) => ValueTask.FromResult<RateLimitLease>(new Refused());

            protected override void Dispose(bool Disposing)
            {
                if (Disposing)
                {
                    Inner.Dispose();
                }
                base.Dispose(Disposing);
            }

            protected override ValueTask DisposeAsyncCore() => Inner.DisposeAsync();

            private sealed class Refused : RateLimitLease
            {
                public override bool IsAcquired => false;
                public override IEnumerable<string> MetadataNames => Array.Empty<string>();
                public override bool TryGetMetadata(string MetadataName, out object? Metadata)
                {
                    Metadata = null;
                    return false;
                }
            }
        }

        // Each handler-specific limit counts by the handler the page runs (WebHandlers.Is: the address's first "handler", compared
        // as Razor Pages compares it), never by the query's whole text, which for a repeated name is both names (TD-71); an address
        // that names its handler twice is refused right after the limits counted it (WebSecurity.Handlers), so it runs nothing

        // a POST that asks for a test notification: the settings page's test handler (and the guided setup's, D100)
        internal static bool IsTestPost(HttpContext Context) =>
            HttpMethods.IsPost(Context.Request.Method) && (Context.Request.Path.StartsWithSegments("/settings") || Context.Request.Path.StartsWithSegments(GuidedSetupPath))
            && WebHandlers.Is(Context.Request, "test");

        // a POST that asks to create a search file: the searches pages' New search and Save As, and the guided setup's New
        // search (D100) (Razor Pages takes a handler's
        // name from the address only, so a "handler" field in the form's body can't avoid this limit)
        internal static bool IsFilePost(HttpContext Context) =>
            HttpMethods.IsPost(Context.Request.Method) && (Context.Request.Path.StartsWithSegments("/searches") || Context.Request.Path.StartsWithSegments(GuidedSetupPath))
            && (WebHandlers.Is(Context.Request, "create") || WebHandlers.Is(Context.Request, "saveas"));

        // a POST that asks to start a search: the results page's Start (its handler's name from the address only, as above)
        internal static bool IsRunPost(HttpContext Context) =>
            HttpMethods.IsPost(Context.Request.Method) && Context.Request.Path.StartsWithSegments("/results")
            && WebHandlers.Is(Context.Request, "start");

        // a POST to the monitoring page (Start, Stop, Restart; any handler name, so none avoids this limit)
        internal static bool IsMonitoringPost(HttpContext Context) =>
            HttpMethods.IsPost(Context.Request.Method) && Context.Request.Path.StartsWithSegments("/monitoring");

        // a POST to the system page (Start refresh, Cancel; any handler name but the theme's, so no refresh action avoids this
        // limit: Razor Pages takes a handler's name from the address alone, and a POST named theme runs only the theme's
        // handler, which sets this browser's theme cookie and nothing else)
        internal static bool IsRefreshPost(HttpContext Context) =>
            HttpMethods.IsPost(Context.Request.Method) && Context.Request.Path.StartsWithSegments("/settings/system") && !IsThemeHandler(Context);

        // a POST that chooses this browser's theme (D110): the system page's "?handler=theme"
        internal static bool IsThemePost(HttpContext Context) =>
            HttpMethods.IsPost(Context.Request.Method) && Context.Request.Path.StartsWithSegments("/settings/system") && IsThemeHandler(Context);

        // a POST to the transfer page that may derive a key (D139): a passphrase's check ("?handler=unlock") and a package made for
        // a download ("?handler=download"), by the handler Razor Pages runs (the first of the address). Since D154 also Beam's two
        // actions that lead to key derivations of 600,000 iterations: a receiver's start ("?handler=beamstart": the receiver derives
        // one for each proof it checks, at most six for a start) and a send ("?handler=beamsendnow": the send derives its own), so no
        // one can keep the computer deriving keys by starting receivers or sends again and again
        internal static bool IsTransferPassphrasePost(HttpContext Context) =>
            WebTransferUploads.IsTransferPost(Context) && (WebTransferUploads.IsHandler(Context, "unlock") || WebTransferUploads.IsHandler(Context, "download")
                || WebTransferUploads.IsHandler(Context, "beamstart") || WebTransferUploads.IsHandler(Context, "beamsendnow"));

        private static bool IsThemeHandler(HttpContext Context) => WebHandlers.Is(Context.Request, "theme");

        internal static bool IsCredentialsPost(HttpContext Context) =>
            HttpMethods.IsPost(Context.Request.Method)
            && (Context.Request.Path.StartsWithSegments("/signin") || Context.Request.Path.StartsWithSegments("/setup") || Context.Request.Path.StartsWithSegments("/account"));

        // Web.yaml's trustedProxies as networks; an item that is none was refused before the web UI started (WebMode)
        internal static List<System.Net.IPNetwork> TrustedProxies(WebConfig Access)
        {
            var Networks = new List<System.Net.IPNetwork>();
            foreach (string Item in Access.TrustedProxies ?? new List<string>())
            {
                if (WebHosts.TryProxy(Item, out System.Net.IPNetwork Network))
                {
                    Networks.Add(Network);
                }
            }
            return Networks;
        }

        // where the started web UI listens
        internal static List<IPEndPoint> EndPoints(WebApplication App)
        {
            var Found = new List<IPEndPoint>();
            foreach (string Address in App.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()?.Addresses ?? Array.Empty<string>())
            {
                if (!Uri.TryCreate(Address, UriKind.Absolute, out Uri? Parsed))
                {
                    continue;
                }
                //Kestrel names a localhost binding (both loopback addresses) by that word
                if (string.Equals(Parsed.Host, "localhost", StringComparison.OrdinalIgnoreCase))
                {
                    Found.Add(new IPEndPoint(IPAddress.Loopback, Parsed.Port));
                }
                else if (IPAddress.TryParse(Parsed.Host.Trim('[', ']'), out IPAddress? Ip))
                {
                    Found.Add(new IPEndPoint(Ip, Parsed.Port));
                }
            }
            return Found;
        }

        // signs a browser in: a new session, and the cookie that carries its identifier
        internal static Task SignIn(HttpContext Context, WebSessions Sessions, WebPasswordFile Passwords)
        {
            string Id = Sessions.Create(Passwords.Fingerprint());
            var Identity = new ClaimsIdentity(new[] { new Claim(SessionClaim, Id) }, Scheme);
            return Context.SignInAsync(Scheme, new ClaimsPrincipal(Identity), new AuthenticationProperties { IsPersistent = false });
        }

        // signs a browser out: its session ends here, and its cookie is removed
        internal static Task SignOut(HttpContext Context, WebSessions Sessions)
        {
            Sessions.Remove(Context.User.FindFirstValue(SessionClaim));
            return Context.SignOutAsync(Scheme);
        }
    }

    // the owner of this Campertron: who may use the web UI
    internal sealed class OwnerRequirement : IAuthorizationRequirement
    {
    }

    // without password protection everyone who reaches the web UI is its owner (Web.yaml's passwordProtection: false,
    // D81); with it, only a signed-in session is
    internal sealed class OwnerHandler : AuthorizationHandler<OwnerRequirement>
    {
        private readonly WebHostSettings _Settings;

        public OwnerHandler(WebHostSettings Settings)
        {
            _Settings = Settings;
        }

        protected override Task HandleRequirementAsync(AuthorizationHandlerContext Context, OwnerRequirement Requirement)
        {
            if (!_Settings.Access.PasswordProtection || Context.User.Identity?.IsAuthenticated == true)
            {
                Context.Succeed(Requirement);
            }
            return Task.CompletedTask;
        }
    }
}
