using System.Diagnostics;

namespace CampertronWebTests
{
    // The one way the web suite starts a browser (TD-75, §EU): Chrome with the hardened switches below, a fresh profile, home,
    // configuration, cache and data in the instance's own folder, no proxy (an inherited HTTP_PROXY, HTTPS_PROXY, ALL_PROXY,
    // auto_proxy or system setting is ignored and removed), every host name unresolvable but the loopback address the tests use,
    // and Chrome's own NetLog in that folder, which ChromeNetLog reads when the instance ends (the guard). Each switch is here
    // for an observed or documented reason, recorded in validation record §EU; nothing weakens the page's security: no web
    // security, same-origin or certificate check is turned off, DevTools listens on loopback only (Chrome's default for
    // --remote-debugging-port), and since D153 Chrome keeps its own sandbox (its renderers in namespaces of their own under
    // seccomp, inside the containment too; BrowserGuardTests checks them). BrowserLaunchBoundaryTests keeps every browser
    // process of the suite on this path.
    internal static class ChromeLaunch
    {
        // the switches every instance gets, in this order, each once
        internal static readonly string[] Hardening =
        {
            "--headless=new", "--disable-gpu", "--disable-dev-shm-usage", "--no-first-run", "--no-default-browser-check",
            "--disable-background-networking", "--disable-component-update", "--disable-sync", "--disable-extensions", "--disable-default-apps",
            "--disable-breakpad", "--disable-crash-reporter", "--disable-domain-reliability", "--disable-client-side-phishing-detection",
            // since TD-75: NetworkTimeServiceQuerying (clients2.google.com/time) and AimServerRequestOnStartupEnabled (www.google.com/async/folae),
            // each observed in Chrome 155's NetLog and gone with it
            "--disable-features=Translate,MediaRouter,OptimizationHints,DialMediaRouteProvider,AutofillServerCommunication,CertificateTransparencyComponentUpdater,"
                + "NetworkTimeServiceQuerying,AimServerRequestOnStartupEnabled",
            "--metrics-recording-only", "--mute-audio", "--password-store=basic", "--use-mock-keychain",
            // since TD-75: an inherited proxy reached past the resolver rule below (the proxy resolves the name); none is used
            "--no-proxy-server",
            "--host-resolver-rules=MAP * ~NOTFOUND , EXCLUDE 127.0.0.1",
            "--remote-debugging-port=0"
        };

        // switches the suite never gives a browser (BrowserLaunchBoundaryTests: only this file names them): what would weaken the
        // pages' security or the browser's sandbox (D153), reach DevTools from beyond loopback, or route around the resolver rule
        internal static readonly string[] Forbidden =
        {
            "--no-sandbox", "--disable-setuid-sandbox", "--disable-seccomp-filter-sandbox", "--disable-namespace-sandbox", "--disable-web-security", "--ignore-certificate-errors", "--allow-running-insecure-content", "--disable-site-isolation-trials",
            "--allow-insecure-localhost", "--remote-debugging-address", "--remote-allow-origins", "--proxy-server", "--proxy-pac-url",
            "--proxy-auto-detect", "--proxy-bypass-list", "--enable-features", "--user-agent"
        };

        // the profile's preferences written before its first start (since TD-75): Safe Browsing's network service off, observed
        // fetching its keys from www.gstatic.com (the tests' pages are the suite's own, on loopback), and the spell checker off,
        // observed downloading its dictionary from redirector.gvt1.com in the browser tests; since D153 the navigation error
        // pages' web service off, whose DNS probe after a name error asks google.com of Google's public DNS (8.8.8.8, 8.8.4.4)
        // directly, around the resolver rule, wherever the system's DNS configuration is one Chrome reads (Ubuntu's; CI run 454)
        internal const string Preferences = "{\"safebrowsing\":{\"enabled\":false},\"browser\":{\"enable_spellchecking\":false},\"alternate_error_pages\":{\"enabled\":false}}";

        // what an inherited environment may say about a proxy, removed from the browser's own
        internal static readonly string[] ProxyVariables =
            { "HTTP_PROXY", "HTTPS_PROXY", "ALL_PROXY", "NO_PROXY", "http_proxy", "https_proxy", "all_proxy", "no_proxy", "auto_proxy", "AUTO_PROXY" };

        internal static string Profile(string Folder) => Path.Join(Folder, "profile");

        // each start of an instance writes its own log (a restarted instance keeps its folder, not its log)
        internal static string NetLog(string Folder, int Start) => Path.Join(Folder, "netlog-" + Start.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".json");

        // the browser's start: the executable, the hardened switches, the instance's own folder and what the caller adds (its
        // window's size, its first page: about:blank or a loopback address only)
        internal static ProcessStartInfo Info(string Executable, string Folder, int Start, params string[] Extra)
        {
            foreach (string Added in Extra)
            {
                if (!Added.StartsWith("--window-size=", StringComparison.Ordinal) && Added != "about:blank")
                {
                    throw new ArgumentException("A browser starts with its window's size and about:blank only.", nameof(Extra));
                }
            }
            Directory.CreateDirectory(Folder);
            string Defaults = Path.Join(Profile(Folder), "Default");
            Directory.CreateDirectory(Defaults);
            string Prefs = Path.Join(Defaults, "Preferences");
            if (!File.Exists(Prefs))
            {
                File.WriteAllText(Prefs, Preferences);
            }
            var Info = new ProcessStartInfo(Executable) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (string Argument in Hardening.Append("--user-data-dir=" + Profile(Folder)).Append("--log-net-log=" + NetLog(Folder, Start)).Concat(Extra))
            {
                Info.ArgumentList.Add(Argument);
            }
            // its home, configuration (the distribution's wrapper reads chrome-flags.conf there), cache and data are its own
            foreach ((string Name, string Sub) in new[] { ("HOME", "home"), ("XDG_CONFIG_HOME", "config"), ("XDG_CACHE_HOME", "cache"), ("XDG_DATA_HOME", "data") })
            {
                string Path_ = Path.Join(Folder, Sub);
                Directory.CreateDirectory(Path_);
                Info.Environment[Name] = Path_;
            }
            foreach (string Name in ProxyVariables)
            {
                Info.Environment.Remove(Name);
            }
            return Info;
        }

        // the browser's own version line ("Google Chrome 155.0.8059.39"), read once, for the evidence
        internal static string Version(string Executable)
        {
            var Info = new ProcessStartInfo(Executable) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
            Info.ArgumentList.Add("--version");
            string Home = Path.Join(Path.GetTempPath(), "CampertronChromeVersion-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Home);
            try
            {
                foreach (string Name in new[] { "HOME", "XDG_CONFIG_HOME", "XDG_CACHE_HOME", "XDG_DATA_HOME" })
                {
                    Info.Environment[Name] = Home;
                }
                foreach (string Name in ProxyVariables)
                {
                    Info.Environment.Remove(Name);
                }
                using Process Asked = Process.Start(Info)!;
                string Line = Asked.StandardOutput.ReadToEnd().Trim();
                Asked.WaitForExit(10000);
                return Line;
            }
            finally
            {
                Directory.Delete(Home, true);
            }
        }
    }
}
