using System.Xml.Linq;
using CampertronLibrary.function.Transfer;
using CampertronLibrary.function.Transfer.Apply;
using CampertronLibrary.function.Transfer.Flow;
using CampertronWeb.Pages;
using SystemHost = CampertronWebTests.SystemPageTests.SystemHost;
using static CampertronWebTests.TransferPageTests;

namespace CampertronWebTests
{
    // Export and Import's pages (D139) as markup, in every step a user meets: the system page's card at rest and with a workflow
    // waiting; the start; the export's choices (a secret only from a variable, a search file refused by name), with a notice; the
    // review, plain and encrypted, with a notice; the export's result; the upload, with a notice; the passphrase, with the one
    // sentence; the import's choices with a secret disabled; a preview with warnings that can be applied and one that can't; an applied
    // result with a warning; a manual recovery; an out-of-date page; an expired one. Each is well-formed, named, labelled and usable
    // with the keyboard alone and without a script: headings in order, every field labelled and described, a password never filled
    // in, every confirmation unchecked, every disabled choice saying why, every message saying its severity in words (an error an
    // alert), one element with the focus, nothing inline or from another site, and no secret, passphrase or path.
    public class TransferAccessibilityTests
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

        private static async Task<List<(string What, WebPage Page)>> Pages()
        {
            var Found = new List<(string, WebPage)>();
            var (S, Owner) = await Scene();
            await using SystemHost _ = S;
            using Browser __ = Owner;
            File.WriteAllText(S.In("bad!name.yaml"), "displayName: x\n");
            CampertronLibrary.function.Base.NtfyToken.GetEnvironment = Name => EnvCanary;
            Found.Add(("the system page's card", await Owner.Get("/settings/system")));
            Found.Add(("the start", await Owner.Get(Address)));
            WebPage Choices = await Act(Owner, "export");
            Found.Add(("the export's choices", Choices));
            Found.Add(("the export's choices with a notice", await Act(Owner, "choose", ("action", "continue"))));
            Found.Add(("the system page with a workflow waiting", await Owner.Get("/settings/system")));
            Found.Add(("the plain review", await Act(Owner, "choose", Checked(Choices, "choose").Append(("action", "continue")).ToArray())));
            await Act(Owner, "back");
            WebPage Encrypted = await Act(Owner, "choose", Checked(Choices, "choose").Append(("secret", "SmtpPassword")).Append(("action", "continue")).ToArray());
            Found.Add(("the encrypted review", Encrypted));
            await Download(Owner, true, Passphrase, WrongPassphrase);
            Found.Add(("the review with a notice", await Owner.Get(Address)));
            await Download(Owner, true, Passphrase, Passphrase);
            Found.Add(("the export's result", await Owner.Get(Address)));
            await Act(Owner, "cancel");

            Found.Add(("the upload", await Act(Owner, "import")));
            await Upload(Owner, null);
            Found.Add(("the upload with a notice", await Owner.Get(Address)));
            await Upload(Owner, Made(true, General(), Email(), SmtpSecret(), Search("Imported.yaml")));
            Found.Add(("the passphrase", await Owner.Get(Address)));
            Found.Add(("the passphrase with the one sentence", await Act(Owner, "unlock", ("passphrase", WrongPassphrase))));
            WebPage Selected = await Act(Owner, "unlock", ("passphrase", Passphrase));
            Found.Add(("the import's choices", Selected));
            Found.Add(("the import's choices with a secret disabled", await Act(Owner, "select", ("file", "General.yaml"), ("search", "Imported.yaml"), ("action", "all"))));
            File.Delete(S.In("Ntfy.yaml"));
            await Act(Owner, "cancel");
            await ImportToChoices(Owner, Made(false, General("outputTo: Email\nrefreshRidbDataDayInterval: 3\nautoRefresh: false\n"), (TransferEntryKind.Ntfy, "Ntfy.yaml", "enabled: true\nserver: https://ntfy.imported.invalid\n")));
            WebPage Warned = await Preview(Owner);
            Assert.That(Warned.Xml().Descendants("div").Any(D => Attr(D, "class") == "message warning"), Is.True, "a preview with warnings");
            Found.Add(("a preview with warnings", Warned));
            Found.Add(("an out-of-date page", await ActWith(Owner, "apply", "0000000000000000", ("confirm", TransferModel.ConfirmValue))));
            Found.Add(("an applied result", await Apply(Owner)));
            await Act(Owner, "cancel");
            await ImportToChoices(Owner, Made(false, General()));
            WebPage Nothing = await Act(Owner, "select", ("action", "show"));
            Found.Add(("a preview that can't be applied", Nothing));
            await Act(Owner, "cancel");
            TransferApply.Step = (Name, Path_) =>
            {
                if (Name == "commit" || Name == "rollback:General.yaml")
                {
                    throw new IOException("injected");
                }
            };
            await ImportToChoices(Owner, Made(false, General()));
            await Preview(Owner);
            Found.Add(("a manual recovery", await Apply(Owner)));
            TransferApply.Step = (Name, Path_) => { };
            await Act(Owner, "cancel");
            await ImportToChoices(Owner, Made(false, General()));
            S.Host.Now += WebTransferSession.HeldFor;
            Found.Add(("an expired package", await Owner.Get(Address)));
            foreach ((string What, WebPage Page) in Found)
            {
                AssertNoCanary(What, Page.Body);
                AssertNoPathOrRawContent(S, What, Page.Body);
            }
            return Found;
        }

        [Test]
        public async Task EveryStep_IsWellFormed_Labelled_KeyboardUsable_AndSaysItsStateInWords()
        {
            List<(string What, WebPage Page)> All = await Pages();
            Assert.That(All, Has.Count.EqualTo(21));
            foreach ((string What, WebPage Page) in All)
            {
                Assert.That(Page.Header("Content-Type"), Is.EqualTo("text/html; charset=utf-8"), What);
                XElement Html = Page.Xml().Root!;
                List<XElement> Elements = Html.DescendantsAndSelf().ToList();
                XElement Main = Html.Descendants("main").Single();
                Assert.That(Main.Descendants("h1").Count(), Is.EqualTo(1), What);
                Assert.That(Html.Descendants("title").Single().Value, Does.EndWith(" – Campertron"), What);
                int Level = 1;
                foreach (XElement Head in Main.Descendants().Where(E => E.Name.LocalName.Length == 2 && E.Name.LocalName[0] == 'h' && char.IsDigit(E.Name.LocalName[1])))
                {
                    int This = Head.Name.LocalName[1] - '0';
                    Assert.That(This, Is.LessThanOrEqualTo(Level + 1), What + ": heading " + Head.Value);
                    Assert.That(Head.Value.Trim(), Is.Not.Empty, What);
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
                }
                Assert.That(Html.Descendants("script").Where(Sc => Attr(Sc, "src") == null), Is.Empty, What);
                //one element has the focus when the page opens, and it can take it
                List<XElement> Focus = Main.Descendants().Where(E => E.Attribute("autofocus") != null).ToList();
                Assert.That(Focus, Has.Count.LessThanOrEqualTo(1), What);
                foreach (XElement F in Focus)
                {
                    Assert.That(F.Name.LocalName is "input" or "button" || Attr(F, "tabindex") == "-1", Is.True, What + ": the focus can be taken by " + Attr(F, "id"));
                }
                //every field: a visible label of its own and a name; a password never filled in and never remembered as a sign-in's;
                //every confirmation unchecked; a disabled choice says why; a secret is named as one
                foreach (XElement Input in Main.Descendants("input").Where(E => Attr(E, "type") != "hidden"))
                {
                    string Id = Attr(Input, "id")!;
                    Assert.That(Elements.Count(E => E.Name == "label" && Attr(E, "for") == Id && E.Value.Trim().Length > 0), Is.EqualTo(1), What + ": the label of " + Id);
                    Assert.That(Attr(Input, "name"), Is.Not.Null.And.Not.Empty, What);
                    switch (Attr(Input, "type"))
                    {
                        case "password":
                            Assert.That((Attr(Input, "value"), Attr(Input, "autocomplete")), Is.EqualTo(((string?)null, "new-password")), What + ": " + Id);
                            break;
                        case "checkbox" when Attr(Input, "name") == "confirm":
                            Assert.That(Input.Attribute("checked"), Is.Null, What + ": a confirmation is unchecked by default");
                            Assert.That(Attr(Input, "aria-describedby"), Is.Not.Null, What);
                            break;
                        case "checkbox" when Input.Attribute("disabled") != null:
                            string Why = Attr(Input, "aria-describedby")!;
                            Assert.That(Elements.Single(E => Attr(E, "id") == Why).Value.Trim(), Is.Not.Empty, What + ": a disabled choice says why");
                            break;
                        case "file":
                            Assert.That((Attr(Input, "accept"), Attr(Input, "multiple")), Is.EqualTo(((string?)null, (string?)null)), What + ": one file of any name");
                            break;
                    }
                    if (Attr(Input, "name") == "secret")
                    {
                        Assert.That(Elements.Single(E => E.Name == "label" && Attr(E, "for") == Id).Value, Does.StartWith(WebTransferWording.SecretPrefix), What);
                    }
                }
                //every button says what it does; every form posts to this web UI with its token and its step's token
                foreach (XElement Button in Main.Descendants("button"))
                {
                    Assert.That(Button.Value.Trim(), Is.Not.Empty, What);
                    Assert.That(Attr(Button, "type"), Is.EqualTo("submit"), What);
                }
                foreach (XElement Form in Main.Descendants("form").Where(F => (Attr(F, "action") ?? "").StartsWith(Address, StringComparison.Ordinal)))
                {
                    Assert.That(Attr(Form, "method"), Is.EqualTo("post"), What);
                    Assert.That(Form.Descendants("input").Count(I => Attr(I, "name") == "__RequestVerificationToken" && Attr(I, "type") == "hidden"), Is.EqualTo(1), What);
                    {
                        Assert.That(Form.Descendants("input").Count(I => Attr(I, "name") == "state" && Attr(I, "type") == "hidden"), Is.EqualTo(1), What);
                        Assert.That(Attr(Form, "action"), Does.Match(@"^/settings/transfer\?handler=[a-z]+$"), What);
                        Assert.That(Attr(Form, "enctype"), Is.EqualTo(Attr(Form, "action") == Address + "?handler=upload" ? "multipart/form-data" : null), What + ": only the upload is multipart");
                    }
                }
                //every message says its severity in words; an error is an alert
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
            }
            //the manual recovery: its heading first, in the Error block that has the focus
            XElement Recovery = All.Single(P => P.What == "a manual recovery").Page.Xml().Descendants().Single(E => Attr(E, "id") == "result");
            Assert.That((Attr(Recovery, "class"), Recovery.Elements().First().Name.LocalName, Recovery.Elements().First().Value, Recovery.Attribute("autofocus") != null),
                Is.EqualTo(("message error", "h3", TransferFlowWording.ManualRecovery, true)));
            //the long lists: a search list of more than eight is bounded and scrolls with the page's own style
            Assert.That(All.Single(P => P.What == "the export's choices").Page.Xml().Descendants("ul").Single(U => Attr(U, "id") == "search-choices").Attribute("class")!.Value, Is.EqualTo("options"));
        }
    }
}
