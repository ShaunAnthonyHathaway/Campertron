using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Xml.Linq;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronWeb.Pages;
using static CampertronWebTests.TransferPageTests;
using SystemHost = CampertronWebTests.SystemPageTests.SystemHost;

namespace CampertronWebTests
{
    // Receive settings by Beam… in Campertron's container (v0.6.1, D188; ER-38, ER-49 to ER-51; business-rules-settings §51): the web
    // UI told that it runs in the container (WebHostSettings.ContainerMode, Load.InContainer's word) shows the flow's container
    // receive and nothing of the native one. What a person is asked for, shown and given to copy is the advertised address and host
    // port; where the container's listener is bound is never on a page.
    // A container's receiver binds a wildcard, so no test here starts one on this computer's network (ER-51): every test holds the
    // container's port on both loopback addresses while it runs (the shield), so that a start, right or wrong, is refused by the
    // system; the tests that really listen run only in an isolated network namespace, as the Local-network cases do
    // (CAMPERTRON_BEAM_LAN_TEST; maintainer-procedures.md §Beam's network tests in a namespace), and are ignored everywhere else.
    [NonParallelizable]
    public class BeamContainerPageTests
    {
        private const int ContainerPort = 8791;
        // the container's own networks, as a test gives them: a bridge's and one more; an address inside them is "the container's"
        private static readonly IReadOnlyList<(IPAddress, int)> Attached = new List<(IPAddress, int)> { (IPAddress.Parse("172.17.0.0"), 16), (IPAddress.Parse("fd00:c0de::"), 64) };
        private const string InsideAttached = "172.17.0.9";
        private const string HostAddress = "192.168.1.20";
        private static readonly string[] NativeWords = { "This computer only", "Local network", "this computer only", "Who may send" };
        private static readonly string[] BoundWords = { "0.0.0.0", "[::]", "eth0", "172.17.0.7", "wildcard" };

        private TransferPageTests Seams = null!;
        private HangScope Hang = null!;
        private readonly List<Socket> Shield = new List<Socket>();
        private int AddressListReads;

        [SetUp]
        public void SetUp()
        {
            Hang = new HangScope();
            Seams = new TransferPageTests();
            Seams.SetUp();
            AddressListReads = 0;
            if (NamespaceAddress() == null)
            {
                //outside the isolated namespace: nothing can bind a wildcard on the container's port while a test runs
                foreach (IPAddress Address in new[] { IPAddress.Loopback, IPAddress.IPv6Loopback })
                {
                    var Holder = new Socket(Address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                    try
                    {
                        if (Address.AddressFamily == AddressFamily.InterNetworkV6)
                        {
                            Holder.DualMode = false;
                        }
                        Holder.Bind(new IPEndPoint(Address, ContainerPort));
                        Holder.Listen(1);
                        Shield.Add(Holder);
                    }
                    catch (SocketException)
                    {
                        Holder.Dispose();
                    }
                }
            }
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Socket Holder in Shield)
            {
                Holder.Dispose();
            }
            Shield.Clear();
            Hang.TearDown(() => Seams.TearDown());
        }

        // ---- the scene ----

        // The address of the isolated namespace's one other interface, as BeamPageTests' Local-network case reads it; null
        // everywhere else. Refused before anything binds unless the namespace is exactly loopback and that interface, no gateway
        private static IPAddress? NamespaceAddress()
        {
            string? Named = Environment.GetEnvironmentVariable("CAMPERTRON_BEAM_LAN_TEST");
            if (string.IsNullOrEmpty(Named) || !OperatingSystem.IsLinux())
            {
                return null;
            }
            NetworkInterface[] Interfaces = NetworkInterface.GetAllNetworkInterfaces();
            NetworkInterface[] Others = Interfaces.Where(I => I.NetworkInterfaceType != NetworkInterfaceType.Loopback).ToArray();
            Assert.That(Others, Has.Length.EqualTo(1), "refused: the namespace has interfaces other than loopback and the test's");
            Assert.That(Interfaces.SelectMany(I => I.GetIPProperties().GatewayAddresses), Is.Empty, "refused: the namespace has a gateway");
            IPAddress Address = IPAddress.Parse(Named);
            Assert.That(Others[0].GetIPProperties().UnicastAddresses.Any(U => U.Address.Equals(Address)), Is.True, "refused: the address is not the namespace's own");
            return Address;
        }

        private static void OnlyInTheNamespace()
        {
            if (NamespaceAddress() == null)
            {
                Assert.Ignore("runs only in an isolated network namespace (CAMPERTRON_BEAM_LAN_TEST): a container's receiver binds a wildcard, and no test does that on a computer's real network");
            }
        }

        // a web UI told that it runs in Campertron's container: the container's networks as the test gives them (Readable false: they
        // can't be read), and an address list that stands for the container's own interface, which nothing of the container's
        // receive may read or show
        private Task<(SystemHost S, Browser Owner)> Container(bool Readable = true, TimeProvider? Time = null, string WebYaml = WebText, IReadOnlyList<(IPAddress, int)>? Subnets = null) =>
            BeamPageTests.Scene(Time: Time, WebYaml: WebYaml, More: Settings =>
            {
                Settings.ContainerMode = true;
                Settings.BeamAddressList = () =>
                {
                    Interlocked.Increment(ref AddressListReads);
                    return new List<(IPAddress, string)> { (IPAddress.Parse("172.17.0.7"), "eth0") };
                };
                Settings.BeamSubnetList = () => Readable ? Subnets ?? Attached : null;
            });

        private static XElement Field(WebPage Page, string Id) => Page.Xml().Descendants().Single(E => (string?)E.Attribute("id") == Id);
        private static string? Value(WebPage Page, string Id) => (string?)Field(Page, Id).Attribute("value");
        private static bool Shows(WebPage Page, string Id) => Page.Xml().Descendants().Any(E => (string?)E.Attribute("id") == Id);
        private static bool Listens(WebPage Page) => FormOf(Page, "beamstop") != null;

        private static void AssertNothingNativeOrBound(WebPage Page, string What)
        {
            foreach (string Word in NativeWords.Concat(BoundWords))
            {
                Assert.That(Page.Text(), Does.Not.Contain(Word), What + ": " + Word);
            }
            Assert.That(Page.Xml().Descendants("select"), Is.Empty, What + ": no list of addresses");
            Assert.That(Page.Xml().Descendants("input").Where(I => (string?)I.Attribute("type") == "radio"), Is.Empty, What + ": no scope");
            Assert.That(Shows(Page, "scope-this") || Shows(Page, "scope-network") || Shows(Page, "container-note"), Is.False, What);
        }

        // the browser as it is sent to another address of the web UI (a Host header and the Origin that goes with it)
        private static void SentTo(Browser Owner, string HostHeader)
        {
            Owner.Headers["Host"] = HostHeader;
            Owner.Origin = "http://" + HostHeader;
        }

        // ---- the form ----

        [Test]
        public async Task InAContainer_ReceiveAsksOnlyForWhatTheSenderTypes_ExplainsThePublishedPort_AndShowsNothingOfTheNativeForm()
        {
            var (S, Owner) = await Container();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            WebPage Setup = await Act(Owner, "beamreceive");
            Assert.That(Focused(Setup), Is.EqualTo("step-heading"));
            XElement Form = FormOf(Setup, "beamstart")!;
            Assert.That(Form.Descendants("input").Select(I => (string?)I.Attribute("name")), Is.EqualTo(new[] { "__RequestVerificationToken", "state", "address", "port" }), "the two fields only");
            Assert.That((Value(Setup, "beam-receive-address"), (string?)Field(Setup, "beam-receive-address").Attribute("type")), Is.EqualTo(("", "text")), "no address proposed from a loopback request");
            Assert.That(Value(Setup, "beam-receive-port"), Is.EqualTo("8791"), "8791 to start with");
            Assert.That(Form.Descendants("label").Select(L => ((string?)L.Attribute("for"), L.Value.Trim())), Is.EqualTo(new[]
            {
                ("beam-receive-address", BeamFlowWording.ContainerAddressField), ("beam-receive-port", BeamFlowWording.ContainerPortField),
            }));
            Assert.That((string?)Field(Setup, "beam-receive-address").Attribute("aria-describedby"), Is.EqualTo("beam-receive-address-help"));
            Assert.That((string?)Field(Setup, "beam-receive-port").Attribute("aria-describedby"), Is.EqualTo("beam-receive-port-help"));
            Assert.That(Said(Setup, "beam-receive-address-help"), Is.EqualTo(BeamFlowWording.ContainerAddressHelp));
            Assert.That(Said(Setup, "beam-receive-port-help"), Is.EqualTo(BeamFlowWording.ContainerPortHelp));
            Assert.That(Said(Setup, "container-listens"), Is.EqualTo(BeamFlowWording.ContainerListens));
            Assert.That(Said(Setup, "container-sender"), Is.EqualTo(BeamFlowWording.ContainerSenderConnects));
            Assert.That(Said(Setup, "container-network"), Is.EqualTo(BeamFlowWording.ContainerTrustedNetwork));
            Assert.That(Said(Setup, "beam-start-help"), Is.EqualTo(BeamFlowWording.StartReceiverHelp));
            Assert.That(Setup.Text(), Does.Contain(BeamFlowWording.ReceiveExplanation), "the receive's own explanation stays");
            Assert.That(Shows(Setup, "beam-address-warning") || Shows(Setup, "beam-accept-address"), Is.False, "no warning before an address is judged");
            AssertNothingNativeOrBound(Setup, "the container's form");
            Assert.That(AddressListReads, Is.Zero, "no interface of the container is read for the form");
            Assert.That(Listens(Setup), Is.False);
        }

        [Test]
        public async Task OnANativeHost_ReceiveIsTheNativeForm_Unchanged()
        {
            var (S, Owner) = await BeamPageTests.Scene(Addresses: new List<(IPAddress, string)> { (IPAddress.Parse("192.168.1.7"), "lan0") },
                More: Settings => Settings.BeamSubnetList = () => throw new InvalidOperationException("a native web UI never reads a container's networks"));
            await using SystemHost _ = S;
            using Browser __ = Owner;
            SentTo(Owner, HostAddress + ":8790");
            WebPage Setup = await Act(Owner, "beamreceive");
            XElement Form = FormOf(Setup, "beamstart")!;
            Assert.That(Form.Descendants().Where(E => E.Name.LocalName is "input" or "select").Select(E => ((string?)E.Attribute("id"), (string?)E.Attribute("name"), (string?)E.Attribute("type"))), Is.EqualTo(new[]
            {
                ((string?)null, "__RequestVerificationToken", "hidden"), (null, "state", "hidden"), ("scope-this", "scope", "radio"), ("scope-network", "scope", "radio"),
                ("beam-receive-address", "address", (string?)null), ("beam-receive-port", "port", "text"),
            }), "the native form's controls, in their order");
            Assert.That(Field(Setup, "beam-receive-address").Name.LocalName, Is.EqualTo("select"));
            Assert.That(Field(Setup, "beam-receive-address").Elements("option").Select(O => O.Value.Trim()), Is.EqualTo(new[] { WebTransferWording.NoAddressChosen, "192.168.1.7 (lan0)" }));
            Assert.That((string?)Field(Setup, "scope-this").Attribute("checked"), Is.EqualTo("checked"));
            Assert.That(Value(Setup, "beam-receive-port"), Is.EqualTo("8791"));
            foreach (string Id in new[] { "container-listens", "container-sender", "container-network", "container-note", "beam-accept-address", "beam-address-warning" })
            {
                Assert.That(Shows(Setup, Id), Is.False, Id);
            }
            Assert.That(Setup.Text(), Does.Not.Contain("container").And.Not.Contain("host port").And.Not.Contain(HostAddress), "nothing of a container's receive, and no request's address");
            Assert.That(Setup.Text(), Does.Contain(BeamFlowWording.ReceiveExplanation).And.Contain(WebTransferWording.ProxyNote));
            //a native web UI starts a native receiver: this computer only, on the port chosen
            int Port = BeamPageTests.FreePort();
            WebPage Listening = await BeamPageTests.Listen(Owner, Port);
            Assert.That(Said(Listening, "beam-where"), Is.EqualTo("Address (this computer only): 127.0.0.1 or ::1"));
            Assert.That(Said(Listening, "beam-port-shown"), Is.EqualTo(BeamFlowWording.Port(Port)));
            Assert.That(Shows(Listening, "container-sender") || Shows(Listening, "beam-address-warning"), Is.False);
            Assert.That(BeamPageTests.Free(Port), Is.False, "it listens on the chosen port");
            await Act(Owner, "beamstop");
            Assert.That(BeamPageTests.Free(Port), Is.True);
        }

        // ---- the address proposed from the owner's own request ----

        [TestCase("192.168.1.20:8790", "192.168.1.20")]
        [TestCase("192.168.1.20", "192.168.1.20")]
        [TestCase("10.1.2.3:8790", "10.1.2.3")]
        [TestCase("172.30.5.6:18790", "172.30.5.6")]
        [TestCase("[fd12:3456:789a::5]:8790", "fd12:3456:789a::5")]
        [TestCase("localhost:8790", "")]
        [TestCase("campbox.home.example:8790", "")]
        [TestCase("127.0.0.1:8790", "")]
        [TestCase("[::1]:8790", "")]
        [TestCase("203.0.113.9:8790", "")]
        [TestCase("8.8.8.8:8790", "")]
        [TestCase("[2001:4860:4860::8888]:8790", "")]
        [TestCase("169.254.10.20:8790", "")]
        [TestCase("[fe80::1]:8790", "")]
        [TestCase("172.17.0.7:8790", "")]
        [TestCase("172.17.255.254:8790", "")]
        [TestCase("[fd00:c0de::7]:8790", "")]
        [TestCase("0.0.0.0:8790", "")]
        public async Task TheAddressField_StartsWithTheRequestsHost_OnlyWhenItIsAPrivateAddressOutsideTheContainersNetworks(string HostHeader, string Expected)
        {
            var (S, Owner) = await Container(WebYaml: "passwordProtection: true\nallowedHosts:\n- campbox.home.example\n");
            await using SystemHost _ = S;
            using Browser __ = Owner;
            SentTo(Owner, HostHeader);
            WebPage Setup = await Act(Owner, "beamreceive");
            Assert.That(Value(Setup, "beam-receive-address"), Is.EqualTo(Expected));
            Assert.That(Value(Setup, "beam-receive-port"), Is.EqualTo("8791"), "the request's port proposes nothing");
            if (Expected.Length == 0)
            {
                string Host = HostHeader.Contains(']') ? HostHeader.Substring(1, HostHeader.IndexOf(']') - 1) : HostHeader.Split(':')[0];
                Assert.That(Setup.Text(), Does.Not.Contain(Host), "what was not offered is not shown");
                Assert.That(Shows(Setup, "beam-address-warning") || Shows(Setup, "beam-receive-address-error"), Is.False, "and nothing is said about it");
            }
            AssertNothingNativeOrBound(Setup, HostHeader);
            Assert.That(AddressListReads, Is.Zero);
            Assert.That(S.Host.Lines.Where(L => L.Contains(HostAddress, StringComparison.Ordinal)), Is.Empty, "no console line names it");
        }

        [Test]
        public async Task TheAddressField_StaysEmpty_WhenTheContainersNetworksCantBeRead()
        {
            var (S, Owner) = await Container(Readable: false);
            await using SystemHost _ = S;
            using Browser __ = Owner;
            SentTo(Owner, HostAddress + ":8790");
            WebPage Setup = await Act(Owner, "beamreceive");
            Assert.That(Value(Setup, "beam-receive-address"), Is.EqualTo(""));
            Assert.That(Setup.Text(), Does.Not.Contain(HostAddress));
            Assert.That(Shows(Setup, "beam-address-warning"), Is.False, "nothing is said until a person types an address");
        }

        // a trusted proxy's forwarded Host is the request's Host once the forwarded-headers step applied it; anyone else's is not read
        [TestCase(true, "192.168.1.20", "192.168.1.20")]
        [TestCase(true, "192.168.1.20:8443", "192.168.1.20")]
        [TestCase(true, "campertron.example.com", "")]
        [TestCase(true, "203.0.113.9", "")]
        [TestCase(true, "172.17.0.7", "")]
        [TestCase(false, "192.168.1.20", "")]
        [TestCase(false, "campertron.example.com", "")]
        public async Task AForwardedHost_ProposesTheAddress_OnlyFromATrustedProxy_AndOnlyAsAnAddress(bool Trusted, string Forwarded, string Expected)
        {
            var (S, Owner) = await Container(WebYaml: "passwordProtection: true\nallowedHosts:\n- campertron.example.com\n" + (Trusted ? "trustedProxies:\n- 127.0.0.1\n" : ""));
            await using SystemHost _ = S;
            using Browser __ = Owner;
            Owner.Headers["X-Forwarded-Host"] = Forwarded;
            Owner.Headers["X-Forwarded-For"] = "192.168.1.99";
            if (Trusted)
            {
                Owner.Origin = "http://" + Forwarded;
            }
            WebPage Setup = await Act(Owner, "beamreceive");
            Assert.That(Value(Setup, "beam-receive-address"), Is.EqualTo(Expected));
            if (Expected.Length == 0)
            {
                Assert.That(Setup.Text(), Does.Not.Contain(Forwarded.Split(':')[0]));
            }
            Assert.That(Setup.Text(), Does.Not.Contain("192.168.1.99"), "the browser's own address proposes nothing");
        }

        [Test]
        public async Task AnUntrustedForwardedHost_NeverReplacesTheRequestsOwnHost()
        {
            var (S, Owner) = await Container();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            SentTo(Owner, "10.1.2.3:8790");
            Owner.Headers["X-Forwarded-Host"] = HostAddress;
            Owner.Headers["Forwarded"] = "host=" + HostAddress;
            Owner.Headers["X-Original-Host"] = HostAddress;
            WebPage Setup = await Act(Owner, "beamreceive");
            Assert.That(Value(Setup, "beam-receive-address"), Is.EqualTo("10.1.2.3"));
            Assert.That(Setup.Text(), Does.Not.Contain(HostAddress));
        }

        [Test]
        public async Task TheRequestChecks_StayBeforeTheContainersReceive_AndARefusedRequestProposesAndStartsNothing()
        {
            var (S, Owner) = await Container();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            using Browser Visitor = S.Host.Browser();
            SentTo(Visitor, HostAddress + ":8790");
            foreach (string Action in new[] { "beamreceive", "beamstart" })
            {
                WebPage Anonymous = await Visitor.Post(Address + "?handler=" + Action, ("state", "x"), ("address", HostAddress), ("port", "8791"), (TransferModel.AcceptAddressField, TransferModel.ConfirmValue));
                Assert.That((Anonymous.Status, Anonymous.Location?.StartsWith("/signin", StringComparison.Ordinal)), Is.EqualTo((HttpStatusCode.Redirect, true)), Action + ": the sign-in first");
            }
            WebPage Start = await Owner.Get(Address);
            string State = StateOf(Start, "beamreceive");
            string Token = Owner.Token!;
            Owner.Token = null;
            Assert.That((await Owner.Post(Address + "?handler=beamreceive", ("state", State))).Status, Is.EqualTo(HttpStatusCode.BadRequest), "no form token");
            Owner.Token = Token;
            Owner.Headers["Host"] = HostAddress + ":8790";
            Owner.Origin = "http://evil.example";
            Assert.That((await Owner.Post(Address + "?handler=beamreceive", ("state", State))).Status, Is.EqualTo(HttpStatusCode.Forbidden), "another site's Origin");
            Owner.Origin = S.Host.Root.GetLeftPart(UriPartial.Authority);
            Assert.That((await Owner.Post(Address + "?handler=beamreceive", ("state", State))).Status, Is.EqualTo(HttpStatusCode.Forbidden), "an Origin that is not the Host's");
            Owner.Headers["Host"] = "evil.example";
            Owner.Origin = "http://evil.example";
            Assert.That((await Owner.Post(Address + "?handler=beamreceive", ("state", State))).Status, Is.EqualTo(HttpStatusCode.BadRequest), "a Host that is not this computer's");
            Owner.Headers.Remove("Host");
            Owner.Origin = S.Host.Root.GetLeftPart(UriPartial.Authority);
            Assert.That(S.Host.Service<WebBeam>().Made, Is.False, "nothing of Beam was made by a refused request");
            Assert.That(FormOf(await Owner.Get(Address), "beamstart"), Is.Null, "the step did not move");
            Assert.That(AddressListReads, Is.Zero);

            //a GET proposes nothing and starts nothing
            SentTo(Owner, HostAddress + ":8790");
            WebPage Looked = await Owner.Get(Address + "?handler=beamreceive");
            Assert.That(FormOf(await Owner.Get(Address), "beamstart"), Is.Null, "a GET is not the action: " + Looked.Status);
            Assert.That(S.Host.Service<WebBeam>().Made, Is.False);
        }

        // ---- the address a person types ----

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("nas.home.example")]
        [TestCase("localhost")]
        [TestCase("tower")]
        [TestCase("0.0.0.0")]
        [TestCase("::")]
        [TestCase("224.0.0.251")]
        [TestCase("255.255.255.255")]
        [TestCase("fe80::1")]
        [TestCase("::ffff:192.168.1.20")]
        [TestCase("192.168.1.20:8791")]
        [TestCase("http://192.168.1.20")]
        [TestCase("192.168.1")]
        [TestCase("203.0.113.9")]
        public async Task AnAddressThatCantBeTyped_IsSaidAtItsField_KeepsWhatWasTyped_AndStartsNothing(string Typed)
        {
            var (S, Owner) = await Container();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            await Act(Owner, "beamreceive");
            WebPage Refused = await Act(Owner, "beamstart", ("address", Typed), ("port", "18791"), (TransferModel.AcceptAddressField, TransferModel.ConfirmValue));
            Assert.That(Said(Refused, "beam-receive-address-error"), Is.EqualTo("Error: " + BeamFlowWording.ContainerAddressInvalid));
            Assert.That(Focused(Refused), Is.EqualTo("beam-receive-address"), "the focus returns to the address");
            XElement Input = Field(Refused, "beam-receive-address");
            Assert.That(((string?)Input.Attribute("aria-invalid"), (string?)Input.Attribute("aria-describedby"), (string?)Input.Attribute("value")),
                Is.EqualTo(("true", "beam-receive-address-help beam-receive-address-error", Typed)));
            Assert.That(Value(Refused, "beam-receive-port"), Is.EqualTo("18791"), "the port typed stays");
            Assert.That(Shows(Refused, "beam-receive-port-error") || Shows(Refused, "beam-address-warning") || Shows(Refused, "page-notice"), Is.False, "one concise message, at the field");
            Assert.That(Listens(Refused) || S.Host.Service<WebBeam>().OnElsewhere("no session"), Is.False, "nothing was started");
            AssertNothingNativeOrBound(Refused, Typed);
        }

        [TestCase(true, InsideAttached)]
        [TestCase(true, "fd00:c0de::9")]
        [TestCase(false, HostAddress)]
        [TestCase(false, "8.8.8.8")]
        public async Task AnAddressAcceptedOnlyWithAWarning_ShowsTheFixedWarning_AndStartsNothingWithoutItsDeliberateCheckBox(bool Readable, string Typed)
        {
            var (S, Owner) = await Container(Readable);
            await using SystemHost _ = S;
            using Browser __ = Owner;
            string Warning = Readable ? BeamFlowWording.ContainerSubnetWarning : BeamFlowWording.ContainerAddressNotChecked;
            await Act(Owner, "beamreceive");
            //the check box sent before the warning was ever shown is no deliberate step
            WebPage Warned = await Act(Owner, "beamstart", ("address", " " + Typed + " "), ("port", "18791"), (TransferModel.AcceptAddressField, TransferModel.ConfirmValue));
            Assert.That(Said(Warned, "beam-address-warning"), Is.EqualTo("Warning: " + Warning));
            XElement Box = Field(Warned, "beam-accept-address");
            Assert.That(((string?)Box.Attribute("type"), (string?)Box.Attribute("checked"), (string?)Box.Attribute("aria-describedby")), Is.EqualTo(("checkbox", (string?)null, "beam-address-warning")), "unchecked by default");
            Assert.That(Warned.Xml().Descendants("label").Single(L => (string?)L.Attribute("for") == "beam-accept-address").Value.Trim(), Is.EqualTo(BeamFlowWording.ContainerUseAddressLabel));
            Assert.That(Focused(Warned), Is.EqualTo("beam-accept-address"));
            Assert.That((string?)Field(Warned, "beam-receive-address").Attribute("aria-describedby"), Is.EqualTo("beam-receive-address-help beam-address-warning"));
            Assert.That((string?)Field(Warned, "beam-receive-address").Attribute("aria-invalid"), Is.Null, "a warning, not an error of the field");
            Assert.That(Shows(Warned, "page-notice") || Shows(Warned, "beam-receive-address-error"), Is.False);
            Assert.That(Warned.Text(), Does.Not.Contain("recommended").And.Not.Contain("Recommended"), "never presented as recommended");
            Assert.That(Listens(Warned), Is.False, "nothing started");

            //again without the check box: said, and still nothing
            WebPage NotConfirmed = await Act(Owner, "beamstart", ("address", Typed), ("port", "18791"));
            Assert.That(Notice(NotConfirmed), Is.EqualTo("Error: " + BeamFlowWording.ContainerAddressNotAccepted));
            Assert.That(Said(NotConfirmed, "beam-address-warning"), Is.EqualTo("Warning: " + Warning), "the warning stays");
            Assert.That(Listens(NotConfirmed), Is.False);

            //another address with the check box of the first: its own warning first, when it has one; an address without one clears it
            string Other = Readable ? "172.17.0.10" : "192.168.1.21";
            WebPage OtherWarned = await Act(Owner, "beamstart", ("address", Other), ("port", "18791"), (TransferModel.AcceptAddressField, TransferModel.ConfirmValue));
            Assert.That(Said(OtherWarned, "beam-address-warning"), Is.EqualTo("Warning: " + Warning), "the other address's own warning");
            Assert.That(Shows(OtherWarned, "page-notice"), Is.False, "shown for the first time, not yet refused");
            Assert.That(Listens(OtherWarned), Is.False, "a check box sent with another address accepts nothing");
            if (Readable)
            {
                WebPage Cleared = await Act(Owner, "beamstart", ("address", HostAddress), ("port", "80"));
                Assert.That(Shows(Cleared, "beam-address-warning") || Shows(Cleared, "beam-accept-address"), Is.False, "an address without a warning shows none");
                Assert.That(Said(Cleared, "beam-receive-port-error"), Is.EqualTo("Error: " + BeamFlowWording.ContainerPortInvalid));
            }
            Assert.That(S.Host.Service<WebBeam>().OnElsewhere("no session"), Is.False);
            AssertNothingNativeOrBound(OtherWarned, Typed);
            Assert.That(AddressListReads, Is.Zero);
        }

        // ---- the host port a person types ----

        [TestCase("")]
        [TestCase("1023")]
        [TestCase("65536")]
        [TestCase("0")]
        [TestCase("80")]
        [TestCase("-8791")]
        [TestCase("8791.0")]
        [TestCase("8791x")]
        [TestCase("eight")]
        [TestCase("99999999999999999999")]
        public async Task AHostPortOutOfRange_IsSaidAtItsField_KeepsWhatWasTyped_AndStartsNothing(string Typed)
        {
            var (S, Owner) = await Container();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            await Act(Owner, "beamreceive");
            WebPage Refused = await Act(Owner, "beamstart", ("address", HostAddress), ("port", Typed));
            Assert.That(Said(Refused, "beam-receive-port-error"), Is.EqualTo("Error: " + BeamFlowWording.ContainerPortInvalid));
            Assert.That(Focused(Refused), Is.EqualTo("beam-receive-port"), "the focus returns to the port");
            XElement Input = Field(Refused, "beam-receive-port");
            Assert.That(((string?)Input.Attribute("aria-invalid"), (string?)Input.Attribute("aria-describedby"), (string?)Input.Attribute("value")),
                Is.EqualTo(("true", "beam-receive-port-help beam-receive-port-error", Typed)));
            Assert.That(Value(Refused, "beam-receive-address"), Is.EqualTo(HostAddress), "the address typed stays");
            Assert.That(Shows(Refused, "beam-receive-address-error") || Shows(Refused, "page-notice"), Is.False);
            Assert.That(Listens(Refused) || S.Host.Service<WebBeam>().OnElsewhere("no session"), Is.False, "nothing was started");
        }

        [Test]
        public async Task BothFieldsWrong_AreBothSaid_AndTheFocusGoesToTheFirst()
        {
            var (S, Owner) = await Container();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            await Act(Owner, "beamreceive");
            WebPage Refused = await Act(Owner, "beamstart", ("address", "nas.home.example"), ("port", "1023"));
            Assert.That(Said(Refused, "beam-receive-address-error"), Is.EqualTo("Error: " + BeamFlowWording.ContainerAddressInvalid));
            Assert.That(Said(Refused, "beam-receive-port-error"), Is.EqualTo("Error: " + BeamFlowWording.ContainerPortInvalid));
            Assert.That(Focused(Refused), Is.EqualTo("beam-receive-address"));
        }

        // The start itself, where nothing may listen (the shield holds the container's port on loopback): every accepted pair of
        // fields reaches the flow's container receive, which binds the container's own port whatever host port was typed, so the
        // system refuses it and the page says so in the flow's fixed words; the host port typed is never bound
        [TestCase(HostAddress, "1024")]
        [TestCase(HostAddress, "65535")]
        [TestCase(HostAddress, "18791")]
        [TestCase("8.8.8.8", "8791")]
        [TestCase("127.0.0.1", "8791")]
        public async Task AnAcceptedStart_BindsTheContainersOwnPort_NeverTheHostPortTyped(string Typed, string HostPort)
        {
            if (NamespaceAddress() != null)
            {
                Assert.Ignore("the shield's case: outside the isolated namespace only");
            }
            Assume.That(Shield, Is.Not.Empty, "the container's port is held by this test");
            var (S, Owner) = await Container();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            int Port = int.Parse(HostPort, System.Globalization.CultureInfo.InvariantCulture);
            bool WasFree = BeamPageTests.Free(Port);
            await Act(Owner, "beamreceive");
            WebPage Refused = await Act(Owner, "beamstart", ("address", Typed), ("port", HostPort));
            Assert.That(Notice(Refused), Is.EqualTo("Error: " + BeamFlowWording.ContainerRefusal(CampertronLibrary.function.Transfer.Beam.BeamProblem.PortInUse)), "the container's port, held here, was the one it asked for");
            Assert.That(Shows(Refused, "beam-receive-port-error") || Shows(Refused, "beam-receive-address-error"), Is.False, "not a problem of what was typed");
            Assert.That((Value(Refused, "beam-receive-address"), Value(Refused, "beam-receive-port")), Is.EqualTo((Typed, HostPort)), "what was typed stays");
            Assert.That(Listens(Refused) || S.Host.Service<WebBeam>().OnElsewhere("no session"), Is.False);
            if (Port != ContainerPort)
            {
                Assert.That(BeamPageTests.Free(Port), Is.EqualTo(WasFree), "the host port typed was never bound");
            }
            AssertNothingNativeOrBound(Refused, Typed);
            //the native start is not the container's: its fields are refused there
            WebPage Native = await Act(Owner, "beamstart", ("scope", TransferModel.ScopeThisComputer), ("port", HostPort));
            Assert.That(Listens(Native), Is.False, "a native scope's fields start nothing in a container");
        }

        // ---- a real container receiver, in an isolated network namespace only ----

        [Test]
        public async Task InTheNamespace_TheReceiverListensOnTheContainersPort_ShowsAndCopiesOnlyTheAdvertisedEndpoint_AndOneTransferArrivesForTheLocalConfirmation()
        {
            OnlyInTheNamespace();
            IPAddress Own = NamespaceAddress()!;
            var (S, Owner) = await Container(Subnets: new List<(IPAddress, int)> { (Own, 24) });
            await using SystemHost _ = S;
            using Browser __ = Owner;
            string Peer = BeamPageTests.PeerFolder(false);
            try
            {
                Dictionary<string, string> Before = Contents(S.Folder);
                await Act(Owner, "beamreceive");
                Assert.That(BeamPageTests.CanBind(IPAddress.Any, ContainerPort), Is.True, "nothing listens before Start");
                WebPage Listening = await Act(Owner, "beamstart", ("address", HostAddress), ("port", "23456"));
                Assert.That(Focused(Listening), Is.EqualTo("status"));
                string Code = BeamPageTests.CodeOf(Listening);
                Assert.That(Said(Listening, "beam-where"), Is.EqualTo("Address: " + HostAddress), "the advertised address alone");
                Assert.That(Said(Listening, "beam-port-shown"), Is.EqualTo(BeamFlowWording.Port(23456)), "the advertised host port");
                Assert.That((string?)Field(Listening, "beam-copy-address").Attribute("data-copy-text"), Is.EqualTo(HostAddress), "Copy copies the advertised address");
                Assert.That((string?)Field(Listening, "beam-copy-port").Attribute("data-copy-text"), Is.EqualTo("23456"), "and the advertised host port");
                Assert.That(Said(Listening, "container-sender"), Is.EqualTo(BeamFlowWording.ContainerSenderConnects));
                Assert.That(Said(Listening, "container-network"), Is.EqualTo(BeamFlowWording.ContainerTrustedNetwork));
                Assert.That(Shows(Listening, "beam-address-warning"), Is.False);
                AssertNothingNativeOrBound(Listening, "the listening page");
                Assert.That(Listening.Body, Does.Not.Contain("8791").And.Not.Contain(Own.ToString()).And.Not.Contain("127.0.0.1"), "neither the bound port nor an address of the container");
                Assert.That(BeamPageTests.CanBind(IPAddress.Any, ContainerPort), Is.False, "it listens on the container's port");
                Assert.That(BeamPageTests.CanBind(IPAddress.Any, 23456), Is.True, "and never on the host port typed");
                //the script's answer and a reload show the same, nothing more
                WebPage Again = await Owner.Get(Address);
                Assert.That((Said(Again, "beam-where"), Said(Again, "beam-port-shown")), Is.EqualTo(("Address: " + HostAddress, BeamFlowWording.Port(23456))));
                WebPage Progress = await Owner.Get(Address + "?handler=progress");
                Assert.That(Progress.Body, Does.Not.Contain(Own.ToString()).And.Not.Contain("0.0.0.0").And.Not.Contain(Code));

                //the sender reaches the container's port through the namespace's own interface, as a published port would lead it
                BeamSendOutcome Sent = await BeamPageTests.PeerSend(Peer, ContainerPort, Code, Own.ToString());
                Assert.That(Sent.Delivered, Is.True, string.Join(" ", Sent.Words));
                WebPage Arrived = await BeamPageTests.Settled(Owner, S);
                Assert.That(Said(Arrived, "came-by-beam"), Is.EqualTo(BeamFlowWording.CameByBeam));
                Assert.That(FormOf(Arrived, "select"), Is.Not.Null, "the import's own choices");
                Assert.That(Arrived.Body, Does.Not.Contain(Code));
                Assert.That(BeamPageTests.CanBind(IPAddress.Any, ContainerPort) && BeamPageTests.CanBind(IPAddress.IPv6Any, ContainerPort), Is.True, "the port closed at the pairing: one transfer");
                Assert.That(Contents(S.Folder), Is.EqualTo(Before), "nothing written by a delivery");
                WebPage Preview = await Act(Owner, "select", Checked(Arrived, "select").Append(("action", "show")).ToArray());
                Assert.That(Field(Preview, "confirm-apply").Attribute("checked"), Is.Null, "unchecked by default");
                WebPage NotConfirmed = await Act(Owner, "apply");
                Assert.That(Notice(NotConfirmed), Does.Contain(WebTransferWording.ApplyNotConfirmed));
                Assert.That(Contents(S.Folder), Is.EqualTo(Before), "nothing without the confirmation");
                WebPage Applied = await Act(Owner, "apply", ("confirm", TransferModel.ConfirmValue));
                Assert.That(Said(Applied, "result"), Does.StartWith("Info: "), Applied.Body);
                Assert.That(File.Exists(S.In("Beamed.yaml")), Is.True, "applied after the confirmation");
                Assert.That(AddressListReads, Is.Zero);
                Assert.That(S.Host.Lines.Where(L => L.Contains(Code, StringComparison.Ordinal) || L.Contains(HostAddress, StringComparison.Ordinal)), Is.Empty, "no console line with the code or the address");
            }
            finally
            {
                Directory.Delete(Peer, true);
            }
        }

        [Test]
        public async Task InTheNamespace_AWarnedAddress_ListensOnlyAfterItsCheckBox_AndTheWarningStaysOnTheListeningPage()
        {
            OnlyInTheNamespace();
            IPAddress Own = NamespaceAddress()!;
            var (S, Owner) = await Container(Subnets: new List<(IPAddress, int)> { (Own, 24) });
            await using SystemHost _ = S;
            using Browser __ = Owner;
            string Inside = new IPAddress(Own.GetAddressBytes().Take(3).Append((byte)77).ToArray()).ToString();
            await Act(Owner, "beamreceive");
            WebPage Warned = await Act(Owner, "beamstart", ("address", Inside), ("port", "8791"));
            Assert.That(Said(Warned, "beam-address-warning"), Is.EqualTo("Warning: " + BeamFlowWording.ContainerSubnetWarning));
            Assert.That(BeamPageTests.CanBind(IPAddress.Any, ContainerPort), Is.True, "nothing listens before the deliberate step");
            WebPage Listening = await Act(Owner, "beamstart", ("address", Inside), ("port", "8791"), (TransferModel.AcceptAddressField, TransferModel.ConfirmValue));
            Assert.That(Listens(Listening), Is.True, Listening.Body);
            Assert.That(Said(Listening, "beam-where"), Is.EqualTo("Address: " + Inside));
            Assert.That(Said(Listening, "beam-address-warning"), Is.EqualTo("Warning: " + BeamFlowWording.ContainerSubnetWarning), "the warning goes with the address it was accepted with");
            Assert.That(BeamPageTests.CanBind(IPAddress.Any, ContainerPort), Is.False);
            WebPage Stopped = await Act(Owner, "beamstop");
            Assert.That(Listens(Stopped), Is.False);
            Assert.That(BeamPageTests.CanBind(IPAddress.Any, ContainerPort) && BeamPageTests.CanBind(IPAddress.IPv6Any, ContainerPort), Is.True, "Stop the receiver closes the listener");
        }

        [Test]
        public async Task InTheNamespace_TheTenMinutesEndTheReceiver_AndASecondReceiverFindsThePortFreeAgain()
        {
            OnlyInTheNamespace();
            var Clock = new BeamTestClock();
            var (S, Owner) = await Container(Time: Clock);
            await using SystemHost _ = S;
            using Browser __ = Owner;
            await Act(Owner, "beamreceive");
            WebPage Listening = await Act(Owner, "beamstart", ("address", HostAddress), ("port", "8791"));
            string Code = BeamPageTests.CodeOf(Listening);
            Assert.That(Said(Listening, "beam-time-left"), Is.EqualTo(BeamFlowWording.TimeLeft(TimeSpan.FromMinutes(10))));
            Clock.Advance(TimeSpan.FromMinutes(10) + TimeSpan.FromSeconds(1));
            WebPage Ended = await BeamPageTests.Settled(Owner, S);
            Assert.That(Said(Ended, "status"), Is.EqualTo("Info: The receiver stopped by itself after 10 minutes without a sender. Start it again for a new pairing code. Nothing was changed."));
            Assert.That(Ended.Body, Does.Not.Contain(Code));
            Assert.That(BeamPageTests.CanBind(IPAddress.Any, ContainerPort) && BeamPageTests.CanBind(IPAddress.IPv6Any, ContainerPort), Is.True, "no listener stays after the ten minutes");
            //again: a new receiver, a new code
            if (FormOf(Ended, "beamreceive") == null)
            {
                await Act(Owner, "cancel");
            }
            await Act(Owner, "beamreceive");
            WebPage Second = await Act(Owner, "beamstart", ("address", HostAddress), ("port", "8791"));
            Assert.That(BeamPageTests.CodeOf(Second), Is.Not.EqualTo(Code));
            await Act(Owner, "beamstop");
            Assert.That(BeamPageTests.CanBind(IPAddress.Any, ContainerPort), Is.True);
        }
    }
}
