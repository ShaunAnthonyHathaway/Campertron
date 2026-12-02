using System.Net;
using static CampertronWebTests.TransferPageTests;
using SystemHost = CampertronWebTests.SystemPageTests.SystemHost;

namespace CampertronWebTests
{
    // PT3's F-05 (business-rules-settings §51; ER-38): a request is counted once in each limit it meets, a refused one too. Before
    // the correction a POST that a later limit refused (the key derivations' five a minute from a client) was counted twice in each
    // limit before it (the transfer page's 20 a minute from a client, a client's 240 requests): ASP.NET Core's rate-limiting
    // middleware tries a refused request a second time by its waiting path, and with no queue anywhere that second try could
    // only take permits again from the limits that had them. Every limit is a fixed window without a queue, so the second try now
    // takes nothing (CampertronWebHost.OneTry). The limits' numbers are the real ones; their window is long enough for each
    // test's requests. The limits are met before the sign-in (ER-38's order), so the browsers here need none: each test's client
    // is its own address (a trusted proxy's X-Forwarded-For), so its counts start from nothing
    public partial class BeamPageTests
    {
        private const string ProxiedWeb = "passwordProtection: true\nallowedHosts:\n- campertron.example.com\ntrustedProxies:\n- 127.0.0.1\n";
        private static readonly TimeSpan LongWindow = TimeSpan.FromSeconds(90);

        private static Task<SystemHost> RateHost() => SystemHost.Start(WebYaml: ProxiedWeb, More: Settings =>
        {
            Settings.RateWindow = LongWindow;
            Settings.TransferActionsPerClient = CampertronWebHost.TransferActionsPerClient;
            Settings.PassphraseChecksPerClient = CampertronWebHost.PassphraseChecksPerClient;
            Settings.PassphraseChecksInAll = CampertronWebHost.PassphraseChecksInAll;
        });

        // a browser of one client (its address), as a trusted proxy forwards it; signed in nowhere
        private static Browser Client(SystemHost S, int Client)
        {
            Browser B = S.Host.Browser();
            B.Headers["X-Forwarded-Host"] = "campertron.example.com";
            B.Headers["X-Forwarded-For"] = "203.0.113." + Client.ToString(System.Globalization.CultureInfo.InvariantCulture);
            B.Origin = "http://campertron.example.com";
            return B;
        }

        private static Task<WebPage> Post(Browser B, string Handler) => B.Post(Address + "?handler=" + Handler, ("state", "stale"));

        // the transfer page's POSTs of this client until the first refusal: how many there were in all, the refused one included
        private static async Task<int> TransferPostsUntilRefused(Browser B, int Already)
        {
            for (int Count = Already + 1; Count <= 60; Count++)
            {
                if ((await Post(B, "cancel")).Status == HttpStatusCode.TooManyRequests)
                {
                    return Count;
                }
            }
            return -1;
        }

        // Starts: 5 (none refused), 6 (the sixth refused by the key derivations' limit), 8 (three refused). Whatever the
        // refusals, the transfer page's 21st POST is its first refusal: each POST, refused or not, counted once there
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(8)]
        public async Task AKeyDerivationRefusal_CountsOnceInTheTransferPagesTwenty_AndRunsNothing(int Starts)
        {
            await using SystemHost S = await RateHost();
            using Browser B = Client(S, 10);
            int Refused = 0;
            for (int i = 0; i < Starts; i++)
            {
                WebPage Started = await Post(B, "beamstart");
                bool Over = i >= CampertronWebHost.PassphraseChecksPerClient;
                Assert.That(Started.Status == HttpStatusCode.TooManyRequests, Is.EqualTo(Over), "start " + (i + 1));
                Refused += Over ? 1 : 0;
            }
            Assert.That(Refused, Is.EqualTo(Math.Max(0, Starts - CampertronWebHost.PassphraseChecksPerClient)));
            Assert.That(await TransferPostsUntilRefused(B, Starts), Is.EqualTo(CampertronWebHost.TransferActionsPerClient + 1),
                "the 21st transfer POST is the first refused, with " + Refused + " key-derivation refusal(s) among them");
            Assert.That(S.Host.Service<WebBeam>().Made, Is.False, "no receiver was started");
        }

        // the same with an address that names its handler twice (TD-71): refused (400) right after the limits counted it, once in
        // each; a plain start after five of them is the key derivations' sixth; the transfer page's 21st POST its first refusal
        [TestCase("?handler=beamstart&handler=beamstart")]
        [TestCase("?handler=beamstart&handler=cancel")]
        public async Task ARepeatedHandler_IsRefused_AndCountedOnceInEachLimit(string Query)
        {
            await using SystemHost S = await RateHost();
            using Browser B = Client(S, 11);
            for (int i = 0; i < CampertronWebHost.PassphraseChecksPerClient; i++)
            {
                Assert.That((await B.Post(Address + Query, ("state", "stale"))).Status, Is.EqualTo(HttpStatusCode.BadRequest), "attempt " + (i + 1));
            }
            Assert.That((await Post(B, "beamstart")).Status, Is.EqualTo(HttpStatusCode.TooManyRequests), "the key derivations' sixth");
            Assert.That(await TransferPostsUntilRefused(B, CampertronWebHost.PassphraseChecksPerClient + 1), Is.EqualTo(CampertronWebHost.TransferActionsPerClient + 1));
            Assert.That(S.Host.Service<WebBeam>().Made, Is.False);
        }

        // a client's requests (240 a minute) count each request once, one that a later limit refused too: seven starts (the last two
        // refused by the key derivations' limit), the transfer page's POSTs up to its first refusal (its 21st) and five more it
        // refuses, then reads until the first refusal of the requests' own limit, which is the 241st request
        [Test]
        public async Task ARefusedRequest_CountsOnceInTheClientsRequests()
        {
            await using SystemHost S = await RateHost();
            using Browser B = Client(S, 12);
            int Starts = CampertronWebHost.PassphraseChecksPerClient + 2;
            for (int i = 0; i < Starts; i++)
            {
                Assert.That((await Post(B, "beamstart")).Status == HttpStatusCode.TooManyRequests, Is.EqualTo(i >= CampertronWebHost.PassphraseChecksPerClient), "start " + (i + 1));
            }
            int Sent = await TransferPostsUntilRefused(B, Starts);
            Assert.That(Sent, Is.EqualTo(CampertronWebHost.TransferActionsPerClient + 1));
            for (int i = 0; i < 5; i++)
            {
                Assert.That((await Post(B, "cancel")).Status, Is.EqualTo(HttpStatusCode.TooManyRequests), "the page's limit holds");
                Sent++;
            }
            int First = -1;
            for (int Request = Sent + 1; Request <= CampertronWebHost.RequestsPerClient + 20; Request++)
            {
                if ((await B.Get("/signin")).Status == HttpStatusCode.TooManyRequests)
                {
                    First = Request;
                    break;
                }
            }
            Assert.That(First, Is.EqualTo(CampertronWebHost.RequestsPerClient + 1), "the 241st request is the first the client's own limit refuses");
        }

        // another client is a limit of its own: the first client's refusals take nothing of it; and the key derivations of all
        // clients (30) count each client's accepted ones once, never a refused one
        [Test]
        public async Task AnotherClient_HasItsOwnLimits_AndAllClientsTogetherCountEachAcceptedDerivationOnce()
        {
            await using SystemHost S = await RateHost();
            using (Browser A = Client(S, 20))
            {
                for (int i = 0; i < CampertronWebHost.PassphraseChecksPerClient + 3; i++)
                {
                    await Post(A, "beamstart");
                }
                Assert.That(await TransferPostsUntilRefused(A, CampertronWebHost.PassphraseChecksPerClient + 3), Is.EqualTo(CampertronWebHost.TransferActionsPerClient + 1));
            }
            using (Browser Other = Client(S, 21))
            {
                Assert.That(await TransferPostsUntilRefused(Other, 0), Is.EqualTo(CampertronWebHost.TransferActionsPerClient + 1), "another client: 20 of its own");
            }
            //all clients: the first client's five, then five each of five more clients; the next client's first start is refused
            int Accepted = CampertronWebHost.PassphraseChecksPerClient;
            for (int Next = 22; Accepted < CampertronWebHost.PassphraseChecksInAll; Next++)
            {
                using Browser C = Client(S, Next);
                for (int i = 0; i < CampertronWebHost.PassphraseChecksPerClient; i++)
                {
                    Assert.That((await Post(C, "beamstart")).Status, Is.Not.EqualTo(HttpStatusCode.TooManyRequests), "client " + Next + ", start " + (i + 1) + " (" + (Accepted + 1) + " in all)");
                    Accepted++;
                }
            }
            using Browser Last = Client(S, 40);
            Assert.That((await Post(Last, "beamstart")).Status, Is.EqualTo(HttpStatusCode.TooManyRequests), "all clients' thirty reached");
        }

        // a refused request runs nothing: five starts counted (refused by their stale step), then a start with its page's own token,
        // a port and a scope, refused by the key derivations' limit: nothing listens and the step is as it was
        [Test]
        public async Task AStartTheLimitRefuses_RunsNothing_EvenWithItsPagesOwnToken()
        {
            var (S, Owner) = await Scene(More: Settings =>
            {
                Settings.RateWindow = LongWindow;
                Settings.PassphraseChecksPerClient = CampertronWebHost.PassphraseChecksPerClient;
                Settings.TransferActionsPerClient = CampertronWebHost.TransferActionsPerClient;
            });
            await using SystemHost _ = S;
            using Browser __ = Owner;
            int Port = FreePort();
            WebPage Setup = await Act(Owner, "beamreceive");
            for (int i = 0; i < CampertronWebHost.PassphraseChecksPerClient; i++)
            {
                Assert.That((await Post(Owner, "beamstart")).Status, Is.EqualTo(HttpStatusCode.Redirect), "counted, refused by its step");
            }
            WebPage Limited = await Owner.Post(Address + "?handler=beamstart", ("state", StateOf(Setup, "beamstart")), ("port", Port.ToString(System.Globalization.CultureInfo.InvariantCulture)), ("scope", "this"));
            Assert.That(Limited.Status, Is.EqualTo(HttpStatusCode.TooManyRequests));
            Assert.That(Free(Port), Is.True, "nothing listens");
            Assert.That(S.Host.Service<WebBeam>().Busy, Is.False, "no receiver is on");
            Assert.That(FormOf(await Owner.Get(Address), "beamstart"), Is.Not.Null, "the step is as it was");
        }

        // many at once: ten starts of one client together, then its other POSTs: exactly five starts pass the key derivations'
        // limit, and the transfer page's 21st POST is its first refusal, however the ten were interleaved
        [Test]
        public async Task ManyAtOnce_EachIsCountedOnce()
        {
            await using SystemHost S = await RateHost();
            var Browsers = Enumerable.Range(0, 10).Select(_ => Client(S, 30)).ToList();
            try
            {
                WebPage[] Pages = await Task.WhenAll(Browsers.Select(B => Post(B, "beamstart")));
                Assert.That(Pages.Count(P => P.Status != HttpStatusCode.TooManyRequests), Is.EqualTo(CampertronWebHost.PassphraseChecksPerClient));
                Assert.That(await TransferPostsUntilRefused(Browsers[0], 10), Is.EqualTo(CampertronWebHost.TransferActionsPerClient + 1));
            }
            finally
            {
                Browsers.ForEach(B => B.Dispose());
            }
        }
    }
}
