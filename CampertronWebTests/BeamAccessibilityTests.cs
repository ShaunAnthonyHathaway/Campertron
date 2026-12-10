using System.Net;
using System.Net.Sockets;
using System.Xml.Linq;
using CampertronLibrary.function.Forms;
using CampertronLibrary.function.Transfer.Beam.Flow;
using CampertronWeb.Pages;
using static CampertronWebTests.TransferPageTests;
using SystemHost = CampertronWebTests.SystemPageTests.SystemHost;

namespace CampertronWebTests
{
    // Beam's steps in the web UI (D154) as markup, in every step a user meets: the start with its two Beam actions (and with another
    // session's Beam on); a send's choices, the receiver's fields (and with their problems), the review (plain, with secrets, with the
    // code's problem), the send going on, its delivered and its failed result; a receiver's choices (with addresses, with none, in a
    // container, with problems), the receiver listening (and with the code spelled), its end; what arrived in the import's choices and
    // preview; what arrived discarded after 15 minutes. Each is well-formed, named, labelled and usable with the keyboard alone and
    // without a script, every message says its severity in words, one element has the focus; the code is kept out of the accessibility
    // tree and out of every live region and status, a Copy button is hidden until the script finds a clipboard, and the spelled code
    // is where the focus goes, never live.
    public class BeamAccessibilityTests
    {
        private TransferPageTests Seams = null!;

        [SetUp]
        public void SetUp()
        {
            Seams = new TransferPageTests();
            Seams.SetUp();
        }

        [TearDown]
        public void TearDown() => Seams.TearDown();

        private static string? Attr(XElement Element, string Name) => (string?)Element.Attribute(Name);

        private static async Task<List<(string What, WebPage Page, string? Code)>> Pages()
        {
            var Found = new List<(string, WebPage, string?)>();
            var Clock = new BeamTestClock();
            var (S, Owner) = await BeamPageTests.Scene(Time: Clock, Addresses: new List<(IPAddress, string)> { (IPAddress.Parse("192.0.2.10"), "test0") });
            await using SystemHost _ = S;
            using Browser __ = Owner;
            string Peer = BeamPageTests.PeerFolder(false);
            try
            {
                Found.Add(("the start", await Owner.Get(Address), null));
                WebPage Choices = await Act(Owner, "beamsend");
                Found.Add(("a send's choices", Choices, null));
                WebPage Where = await Act(Owner, "choose", Checked(Choices, "choose").Append(("action", "continue")).ToArray());
                Found.Add(("the destination's question", Where, null));
                Found.Add(("the destination's question with its problem", await Act(Owner, "beamdestination"), null));
                Found.Add(("This computer's fields", await BeamPageTests.Destination(Owner, Where, TransferModel.DestinationThisComputer), null));
                Found.Add(("This computer's fields with their problem", await Act(Owner, "beamtarget", ("port", "80")), null));
                Found.Add(("This computer's review", await Act(Owner, "beamtarget", ("port", "8791")), null));
                await Act(Owner, "back");
                await Act(Owner, "back");
                WebPage Target = await BeamPageTests.Destination(Owner, Where, TransferModel.DestinationAnotherComputer);
                Found.Add(("the receiver's fields", Target, null));
                Found.Add(("the receiver's fields with their problems", await Act(Owner, "beamtarget", ("address", "camp.example"), ("port", "80")), null));
                Found.Add(("the review", await Act(Owner, "beamtarget", ("address", "127.0.0.1"), ("port", "8791")), null));
                Found.Add(("the review with the code's problem", await Act(Owner, "beamsendnow", ("code", "x"), ("confirm", TransferModel.ConfirmValue)), null));
                Found.Add(("the review not confirmed", await Act(Owner, "beamsendnow", ("code", "AAAA-BBBB-CCCC")), null));
                await Act(Owner, "back");
                await Act(Owner, "back");
                await Act(Owner, "back");
                WebPage Again = await Owner.Get(Address);
                await BeamPageTests.Destination(Owner, await Act(Owner, "choose", Checked(Again, "choose").Append(("secret", "SmtpPassword")).Append(("action", "continue")).ToArray()), TransferModel.DestinationAnotherComputer);
                Found.Add(("the review with a secret", await Act(Owner, "beamtarget", ("address", "::1"), ("port", "8791")), null));
                int Silent = BeamPageTests.FreePort();
                using (var Mute = new TcpListener(IPAddress.IPv6Loopback, Silent))
                {
                    Mute.Start();
                    await Act(Owner, "back");
                    await Act(Owner, "beamtarget", ("address", "::1"), ("port", Silent.ToString()));
                    Found.Add(("a send going on", await BeamPageTests.SendNow(Owner, "AAAA-BBBB-CCCC"), null));
                    Found.Add(("a stopped send", await Act(Owner, "beamcancel"), null));
                }
                await Act(Owner, "cancel");
                int Port = BeamPageTests.FreePort();
                using (BeamPageTests.PeerReceiver Receiver = BeamPageTests.PeerReceiver.Start(Port))
                {
                    await BeamPageTests.SendToReview(Owner, "127.0.0.1", Port);
                    await BeamPageTests.SendNow(Owner, Receiver.Code);
                    await Receiver.Arrived();
                    Found.Add(("a delivered send", await BeamPageTests.Settled(Owner, S), Receiver.Code));
                }
                await Act(Owner, "cancel");

                Found.Add(("a receiver's choices", await Act(Owner, "beamreceive"), null));
                Found.Add(("a receiver's choices with their problems", await Act(Owner, "beamstart", ("scope", "network"), ("address", ""), ("port", "80")), null));
                WebPage Listening = await BeamPageTests.Listen(Owner, Port);
                string Code = BeamPageTests.CodeOf(Listening);
                Found.Add(("a receiver listening", Listening, Code));
                using (Browser Other = await S.Host.SignedIn())
                {
                    Found.Add(("the start with another session's Beam on", await Other.Get(Address), Code));
                }
                Found.Add(("a receiver listening, the code spelled", await Act(Owner, "beamspell"), Code));
                using (var App = new BeamApplication(Clock))
                {
                    (BeamSendFlow? Flow, string? ___) = BeamSendFlow.Start(App, Peer, new CampertronLibrary.function.Transfer.Flow.TransferExportChoices(CampertronLibrary.function.Transfer.TransferExport.Offer(Peer)).Selection(), "127.0.0.1", Port, Code);
                    Assert.That((await Flow!.Completion.WaitAsync(BeamPageTests.Long)).Delivered, Is.True);
                    Flow.Dispose();
                }
                WebPage Arrived = await BeamPageTests.Settled(Owner, S);
                Found.Add(("what arrived, the import's choices", Arrived, Code));
                Found.Add(("what arrived, the preview", await Act(Owner, "select", Checked(Arrived, "select").Append(("action", "show")).ToArray()), Code));
                Clock.Advance(BeamReceivedPackage.UnusedLimit);
                Found.Add(("what arrived, discarded unused", await Owner.Get(Address), Code));
                await BeamPageTests.Listen(Owner, Port);
                Found.Add(("a receiver stopped", await Act(Owner, "beamstop"), null));
            }
            finally
            {
                Directory.Delete(Peer, true);
            }
            //a receiver's fields in Campertron's container (D188): as they start, with their problems, and with an address's warning.
            //Nothing listens: the first is no start, the others are refused or wait for their check box
            var (C, ContainerOwner) = await BeamPageTests.Scene(Addresses: new List<(IPAddress, string)>(), More: Settings =>
            {
                Settings.ContainerMode = true;
                Settings.BeamSubnetList = () => new List<(IPAddress, int)> { (IPAddress.Parse("172.17.0.0"), 16) };
            });
            await using SystemHost ____ = C;
            using Browser _____ = ContainerOwner;
            Found.Add(("a receiver's fields in a container", await Act(ContainerOwner, "beamreceive"), null));
            await Act(ContainerOwner, "cancel");
            WebPage ContainerChoices = await Act(ContainerOwner, "beamsend");
            Found.Add(("the destination's question in a container", await Act(ContainerOwner, "choose", Checked(ContainerChoices, "choose").Append(("action", "continue")).ToArray()), null));
            Found.Add(("the destination's question in a container, This computer refused", await Act(ContainerOwner, "beamdestination", (TransferModel.DestinationField, TransferModel.DestinationThisComputer)), null));
            await Act(ContainerOwner, "cancel");
            await Act(ContainerOwner, "beamreceive");
            Found.Add(("a receiver's fields in a container, with their problems", await Act(ContainerOwner, "beamstart", ("address", "tower"), ("port", "80")), null));
            Found.Add(("a receiver's fields in a container, with an address's warning", await Act(ContainerOwner, "beamstart", ("address", "172.17.0.9"), ("port", "8791")), null));
            foreach ((string What, WebPage Page, string? _) in Found)
            {
                AssertNoCanary(What, Page.Body);
                AssertNoPathOrRawContent(S, What, Page.Body);
            }
            return Found;
        }

        [Test]
        public async Task EveryBeamStep_IsWellFormed_Labelled_KeyboardUsable_SaysItsStateInWords_AndKeepsTheCodeOutOfTheAccessibilityTree()
        {
            List<(string What, WebPage Page, string? Code)> All = await Pages();
            Assert.That(All, Has.Count.EqualTo(30));
            foreach ((string What, WebPage Page, string? Code) in All)
            {
                Assert.That(Page.Status, Is.EqualTo(HttpStatusCode.OK), What);
                XElement Html = Page.Xml().Root!;
                List<XElement> Elements = Html.DescendantsAndSelf().ToList();
                XElement Main = Html.Descendants("main").Single();
                Assert.That(Main.Descendants("h1").Count(), Is.EqualTo(1), What);
                int Level = 1;
                foreach (XElement Head in Main.Descendants().Where(E => E.Name.LocalName.Length == 2 && E.Name.LocalName[0] == 'h' && char.IsDigit(E.Name.LocalName[1])))
                {
                    int This = Head.Name.LocalName[1] - '0';
                    Assert.That(This, Is.LessThanOrEqualTo(Level + 1), What + ": heading " + Head.Value);
                    Level = This;
                }
                List<string> Ids = Elements.Select(E => Attr(E, "id")).Where(Id => Id != null).Select(Id => Id!).ToList();
                Assert.That(Ids, Is.Unique, What);
                foreach (XElement E in Elements)
                {
                    foreach (string Pointer in new[] { "aria-describedby", "aria-labelledby", "for" })
                    {
                        foreach (string Id in (Attr(E, Pointer) ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries))
                        {
                            Assert.That(Ids, Does.Contain(Id), What + ": " + Pointer + " of " + E.Name);
                        }
                    }
                    Assert.That(E.Attribute("style"), Is.Null, What + ": nothing inline");
                    Assert.That(E.Attributes().Where(A => A.Name.LocalName.StartsWith("on", StringComparison.Ordinal)), Is.Empty, What + ": no inline script");
                    //a field with a problem says so and points to it
                    if (Attr(E, "aria-invalid") == "true")
                    {
                        Assert.That(Attr(E, "aria-describedby"), Does.Contain(Attr(E, "id") + "-error"), What + ": the problem of " + Attr(E, "id"));
                    }
                }
                Assert.That(Html.Descendants("script").Select(Sc => Attr(Sc, "src")), Has.All.StartsWith(WebAssets.LiveScriptRoute + "?v="), What + ": the web UI's one script, or none");
                List<XElement> Focus = Main.Descendants().Where(E => E.Attribute("autofocus") != null).ToList();
                Assert.That(Focus, Has.Count.LessThanOrEqualTo(1), What);
                foreach (XElement F in Focus)
                {
                    Assert.That(F.Name.LocalName is "input" or "button" or "select" || Attr(F, "tabindex") == "-1", Is.True, What + ": the focus can be taken by " + Attr(F, "id"));
                }
                foreach (XElement Input in Main.Descendants().Where(E => E.Name.LocalName is "input" or "select" && Attr(E, "type") != "hidden"))
                {
                    string Id = Attr(Input, "id")!;
                    Assert.That(Elements.Count(E => E.Name == "label" && Attr(E, "for") == Id && E.Value.Trim().Length > 0), Is.EqualTo(1), What + ": the label of " + Id);
                    if (Attr(Input, "type") == "password")
                    {
                        Assert.That((Attr(Input, "value"), Attr(Input, "autocomplete")), Is.EqualTo(((string?)null, "one-time-code")), What + ": the code typed, never filled in or remembered");
                    }
                    if (Attr(Input, "name") == "confirm")
                    {
                        Assert.That(Input.Attribute("checked"), Is.Null, What + ": unchecked by default");
                    }
                }
                foreach (XElement Button in Main.Descendants("button"))
                {
                    Assert.That(Button.Value.Trim(), Is.Not.Empty, What);
                    if (Attr(Button, "type") == "button")
                    {
                        //Copy: hidden until the script finds a clipboard, and a press copies only what it shows
                        Assert.That((Attr(Button, "hidden"), Attr(Button, "data-copy-text") != null), Is.EqualTo(("hidden", true)), What + ": " + Attr(Button, "id"));
                    }
                    else
                    {
                        Assert.That(Attr(Button, "type"), Is.EqualTo("submit"), What);
                    }
                }
                foreach (XElement Form in Main.Descendants("form").Where(F => (Attr(F, "action") ?? "").StartsWith(Address, StringComparison.Ordinal)))
                {
                    Assert.That((Attr(Form, "method"), Attr(Form, "enctype")), Is.EqualTo(("post", (string?)null)), What);
                    Assert.That(Form.Descendants("input").Count(I => Attr(I, "name") == "__RequestVerificationToken"), Is.EqualTo(1), What);
                    Assert.That(Form.Descendants("input").Count(I => Attr(I, "name") == "state" && Attr(I, "type") == "hidden"), Is.EqualTo(1), What);
                    Assert.That(Attr(Form, "action"), Does.Match(@"^/settings/transfer\?handler=[a-z]+$"), What);
                }
                foreach (XElement Message in Main.Descendants().Where(E => (Attr(E, "class") ?? "").Split(' ').Contains("message")))
                {
                    string Kind = Attr(Message, "class")!.Split(' ')[1];
                    string Words = Message.Elements("p").First().Value;
                    Assert.That(Words, Does.StartWith(Kind == "error" ? "Error: " : Kind == "warning" ? "Warning: " : "Info: "), What + ": " + Words);
                    if (Kind == "error")
                    {
                        Assert.That(Attr(Message, "role"), Is.EqualTo("alert"), What);
                    }
                }
                foreach (XElement Error in Main.Descendants().Where(E => (Attr(E, "class") ?? "") == "field-error"))
                {
                    Assert.That(Error.Value, Does.StartWith("Error: "), What);
                }
                //a live page: its announcement outside the part the script replaces, its line inside it
                XElement? Live = Elements.SingleOrDefault(E => Attr(E, "id") == "live");
                if (Live != null)
                {
                    XElement View = Elements.Single(E => Attr(E, "id") == "live-view");
                    XElement Announce = Elements.Single(E => Attr(E, "id") == "live-announce");
                    Assert.That((Attr(Announce, "role"), Attr(Announce, "aria-live")), Is.EqualTo(("status", "polite")), What);
                    Assert.That(View.Descendants().Contains(Live) && !View.Descendants().Contains(Announce), Is.True, What);
                    if (Code != null)
                    {
                        Assert.That(Attr(Live, "data-key")!.Contains(Code, StringComparison.Ordinal), Is.False, What);
                    }
                }
                //the code: on the owner's listening page only, out of the accessibility tree, in no live region, status or title
                if (Code != null)
                {
                    List<XElement> Holding = Main.Descendants().Where(E => E.Nodes().OfType<XText>().Any(T => T.Value.Contains(Code, StringComparison.Ordinal))).ToList();
                    bool Owns = What.StartsWith("a receiver listening", StringComparison.Ordinal);
                    Assert.That(Holding.Select(E => Attr(E, "id")), Is.EqualTo(Owns ? new[] { "beam-code" } : Array.Empty<string>()), What + ": the code's one place");
                    foreach (XElement Holder in Holding)
                    {
                        Assert.That(Attr(Holder, "aria-hidden"), Is.EqualTo("true"), What);
                        Assert.That(Holder.AncestorsAndSelf().Any(A => A.Attribute("aria-live") != null || Attr(A, "role") is "status" or "alert" || Attr(A, "id") == "status"), Is.False, What);
                    }
                    Assert.That(Html.Descendants("title").Single().Value, Does.Not.Contain(Code), What);
                    if (What.EndsWith("the code spelled", StringComparison.Ordinal))
                    {
                        XElement Spelled = Elements.Single(E => Attr(E, "id") == "beam-code-spelled");
                        Assert.That((Attr(Spelled, "tabindex"), Spelled.AncestorsAndSelf().Any(A => A.Attribute("aria-live") != null || Attr(A, "role") is "status" or "alert")), Is.EqualTo(("-1", false)), What);
                        Assert.That(Focus.Single(), Is.SameAs(Spelled), What + ": the focus goes to it");
                    }
                }
            }
            //where the focus goes after each step
            Assert.That(Focused(All.Single(P => P.What == "the receiver's fields with their problems").Page), Is.EqualTo("beam-address"));
            Assert.That(Focused(All.Single(P => P.What == "the destination's question with its problem").Page), Is.EqualTo("beam-destination-this"));
            Assert.That(Focused(All.Single(P => P.What == "This computer's fields with their problem").Page), Is.EqualTo("beam-port"));
            Assert.That(Focused(All.Single(P => P.What == "the destination's question in a container, This computer refused").Page), Is.EqualTo("beam-destination-another"));
            Assert.That(Focused(All.Single(P => P.What == "the review with the code's problem").Page), Is.EqualTo("beam-code"));
            Assert.That(Focused(All.Single(P => P.What == "a receiver listening").Page), Is.EqualTo("status"));
            Assert.That(Focused(All.Single(P => P.What == "what arrived, the import's choices").Page), Is.EqualTo("status"));
            Assert.That(Focused(All.Single(P => P.What == "what arrived, the preview").Page), Is.EqualTo("step-heading"));
            Assert.That(Focused(All.Single(P => P.What == "a receiver's choices with their problems").Page), Is.EqualTo("beam-receive-address"));
            Assert.That(Said(All.Single(P => P.What == "a receiver's fields in a container").Page, "container-listens"), Is.EqualTo(BeamFlowWording.ContainerListens));
            Assert.That(Focused(All.Single(P => P.What == "a receiver's fields in a container, with their problems").Page), Is.EqualTo("beam-receive-address"));
            WebPage Warned = All.Single(P => P.What == "a receiver's fields in a container, with an address's warning").Page;
            Assert.That(Focused(Warned), Is.EqualTo("beam-accept-address"));
            Assert.That(Said(Warned, "beam-address-warning"), Is.EqualTo("Warning: " + BeamFlowWording.ContainerSubnetWarning), "the warning in words, with its severity");
            Assert.That(Said(All.Single(P => P.What == "what arrived, discarded unused").Page, "page-notice"), Is.EqualTo("Warning: " + BeamFlowWording.PackageExpired));
        }
    }
}
