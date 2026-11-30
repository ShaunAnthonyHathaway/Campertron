using System.Collections.Concurrent;
using System.Net;

// The GUI suite never reaches the network either (TD-01's rule, the unit suite's NoLiveNetwork; since v0.4.0's phase 22b, D151,
// after TD-74: a test of phase 18 ran the interactive search with its production transport and asked recreation.gov). Every
// test answers recreation.gov and the notification services through a seam or a stand-in on the loopback address. This
// assembly-wide fixture enforces it: every HttpClient of the test process gets a proxy that lets only loopback addresses
// through and records anything else (sending it to a closed local port, so it fails at once); any record fails the run
// when the fixture ends.
[SetUpFixture]
public class NoLiveNetwork
{
    internal static readonly ConcurrentQueue<string> Reached = new ConcurrentQueue<string>();
    private IWebProxy? OriginalProxy;

    [OneTimeSetUp]
    public void Guard()
    {
        OriginalProxy = HttpClient.DefaultProxy;
        HttpClient.DefaultProxy = new LoopbackOnly();
    }

    [OneTimeTearDown]
    public void Check()
    {
        HttpClient.DefaultProxy = OriginalProxy!;
        Assert.That(Reached, Is.Empty, "a test reached for the network instead of a seam or a loopback stand-in: " + string.Join(", ", Reached));
    }

    private sealed class LoopbackOnly : IWebProxy
    {
        public ICredentials? Credentials { get; set; }
        // port 9 (discard) on the loopback address: nothing listens, so the request fails at once
        public Uri GetProxy(Uri Destination) => new Uri("http://127.0.0.1:9/");
        public bool IsBypassed(Uri Host)
        {
            if (Host.IsLoopback)
            {
                return true;
            }
            Reached.Enqueue(Host.ToString());
            return false;
        }
    }
}
