using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Campertron;
using Campertron.ViewModels;
using Campertron.Views;
using CampertronLibrary.function.WebAccess;
using CampertronWeb;
using static CampertronGUITests.GuiTestHelpers;

namespace CampertronGUITests
{
    // Where the desktop GUI's web interface listens, for one start (v0.7.0's PR D; D195 M4; D198; business-rules-gui §52): This
    // computer only by default and at every start's beginning, or the local network at one address of this computer that the user
    // chose; D81's confirmation at each such start while the password is off; nothing saved. The list of this computer's addresses
    // is the test's (Web.Local): 127.0.0.2, another loopback address, stands for an address of the local network, so the web
    // interface really listens there and nothing goes beyond loopback (ER-51); fd77::1, which this computer doesn't have, stands for
    // an address that went away. The system's own list and a real address of a network: WebAddressesTests and the web suite's
    // namespace case
    public partial class WebInterfaceTests
    {
        internal static readonly IPAddress Chosen = IPAddress.Parse("127.0.0.2");
        internal static readonly IPAddress Away = IPAddress.Parse("fd77::1");

        private void TwoAddresses() => Web.Local = () => new[] { new WebLocalAddress(Chosen, "test0"), new WebLocalAddress(Away, "test1") };

        // Local network, then the address with this text
        private static void ChooseAddress(WebInterfaceViewModel Card, IPAddress Address)
        {
            Card.LocalNetwork = true;
            Card.SelectedAddress = Card.Addresses.Single(A => A.Address.Equals(Address));
        }

        // nothing listens at this address and port
        private static bool ClosedAt(IPAddress Address, int Port) => BeamPorts.CanBind(Address, Port);

        private static string At(IPAddress Address, int Port) => "http://" + Address + ":" + Port.ToString(CultureInfo.InvariantCulture) + "/";

        [AvaloniaTest]
        public void ThisComputerOnly_BeginsEveryCard_NoAddressIsReadUntilTheLocalNetworkIsChosen_AndWebYamlNeverDecides()
        {
            TwoAddresses();
            File.WriteAllText(Path.Join(Folders.Config, "Web.yaml"), "networkListening: true\n");
            var (Window, _, Card) = Open();
            Assert.That((Card.ThisComputerOnly, Card.LocalNetwork, Card.Addresses.Count, Web.LocalReads), Is.EqualTo((true, false, 0, 0)));
            Assert.That((InCard<RadioButton>(Window, "WebThisComputerRadio").IsChecked, InCard<RadioButton>(Window, "WebLocalNetworkRadio").IsChecked), Is.EqualTo(((bool?)true, (bool?)false)));
            Assert.That(InCard<StackPanel>(Window, "WebInterfaceNetworkPanel").IsEffectivelyVisible, Is.False);
            int Port = StartOn(Window, Card);
            Assert.That((Web.Options.Single().Address, Web.Options.Single().NoPasswordConfirmed, Card.OnNetwork), Is.EqualTo(((IPAddress?)null, false, false)));
            Assert.That(Card.StateText, Is.EqualTo(DesktopWebWording.RunningText(At(IPAddress.Loopback, Port))));
            Assert.That(Web.Hosts.Single().EndPoints.Select(E => E.Address), Has.All.Matches<IPAddress>(IPAddress.IsLoopback), "networkListening: true, and this computer only");
            Assert.That(Web.LocalReads, Is.EqualTo(0), "no address was read");
            Press(Card.StopCommand);
            Stopped(Card);
        }

        [AvaloniaTest]
        public void TheLocalNetwork_ChosenDeliberately_ListensOnTheOneChosenAddressOnly_OpensItOnceAfterReadiness_AndTheNextStartIsOnThisComputerOnly()
        {
            TwoAddresses();
            var (Window, ViewModel, Card) = Open();
            Card.LocalNetwork = true;
            Settle(Window);
            Assert.That((Card.ThisComputerOnly, Card.LocalNetwork, Web.LocalReads), Is.EqualTo((false, true, 1)));
            Assert.That(Card.Addresses.Select(A => A.Text), Is.EqualTo(new[] { "127.0.0.2 (test0)", "fd77::1 (test1)" }));
            Assert.That(Card.SelectedAddress, Is.Null, "no address is chosen for the user");
            Assert.That(InCard<StackPanel>(Window, "WebInterfaceNetworkPanel").IsEffectivelyVisible, Is.True);
            Assert.That(InCard<TextBlock>(Window, "WebInterfaceNetworkNote").Text, Is.EqualTo(DesktopWebWording.NetworkNote));

            //Start without an address: said, nothing started
            Card.PortText = BeamPorts.Free().ToString(CultureInfo.InvariantCulture);
            Press(Card.StartCommand);
            Settle(Window);
            Assert.That((Card.AddressError, Card.State, Card.Host.Starts), Is.EqualTo((DesktopWebWording.ChooseAddress, WebInterfaceState.Stopped, 0)));

            Card.SelectedAddress = Card.Addresses[0];
            Assert.That(Card.AddressError, Is.Null, "a choice clears it");
            int Port = int.Parse(Card.PortText, CultureInfo.InvariantCulture);
            Press(Card.StartCommand);
            Ended(Card);
            Settle(Window);
            Assert.That(Card.State, Is.EqualTo(WebInterfaceState.Running), Card.ProblemText);
            WebInterfaceOptions Options = Web.Options.Single();
            Assert.That((Options.Address, Options.Port, Options.NoPasswordConfirmed), Is.EqualTo(((IPAddress?)Chosen, Port, false)));
            Assert.That(Options.Monitoring.Controller, Is.SameAs(ViewModel.Monitoring!.Lent.Controller), "the application's monitoring, lent as on this computer only");
            Assert.That(Web.Hosts.Single().EndPoints, Is.EqualTo(new[] { new IPEndPoint(Chosen, Port) }), "the one chosen address");
            Assert.That(ClosedAt(IPAddress.Loopback, Port), Is.True, "not 127.0.0.1");
            Assert.That(!Socket.OSSupportsIPv6 || ClosedAt(IPAddress.IPv6Loopback, Port), Is.True, "not ::1");
            string Address = At(Chosen, Port);
            Assert.That((Card.AddressText, Card.OnNetwork, Card.StateText), Is.EqualTo((Address, true, DesktopWebWording.RunningOnNetworkText(Address))));
            WaitUntil(() => Web.Opened.Count == 1, () => "the browser");
            Assert.That(Web.Opened.Single(), Is.EqualTo((new Uri(Address), true, true)), "the chosen address, once, after it answered there, from the UI thread");
            var Copied = new List<string>();
            Card.CopyText = Text => { Copied.Add(Text); return Task.FromResult(true); };
            Press(Card.CopyAddressCommand);
            WaitUntil(() => Card.CopyStatus != null, () => "copied");
            Assert.That(Copied.Single(), Is.EqualTo(Address));
            // while it runs nothing of the choice can change
            Assert.That((Card.CanEditPort, Card.CanChooseAddress, InCard<RadioButton>(Window, "WebThisComputerRadio").IsEnabled), Is.EqualTo((false, false, false)));
            Card.ThisComputerOnly = true;
            Assert.That(Card.LocalNetwork, Is.True);

            Press(Card.StopCommand);
            Stopped(Card);
            Settle(Window);
            Assert.That(ClosedAt(Chosen, Port), Is.True, "the stop closed it");
            Assert.That((Card.ThisComputerOnly, Card.LocalNetwork, Card.SelectedAddress, Card.Addresses.Count), Is.EqualTo((true, false, (WebAddressChoice?)null, 0)),
                "the choice was for that start: the next one begins on this computer only");
            StartOn(Window, Card, Port);
            Assert.That(Web.Options[1].Address, Is.Null);
            Assert.That(Web.Opened.Select(O => O.Address.AbsoluteUri), Is.EqualTo(new[] { Address, At(IPAddress.Loopback, Port) }));
            Press(Card.StopCommand);
            Stopped(Card);
        }

        // the address is checked at Start: one this computer no longer has is said, the list read again, and nothing starts, on no
        // other address; one the card's check let through and the start's own check refused is the start's fixed words
        [AvaloniaTest]
        public void AnAddressThisComputerNoLongerHas_IsSaidAtStart_TheListReadAgain_AndNothingStartsOrFallsBack()
        {
            TwoAddresses();
            var (Window, _, Card) = Open();
            ChooseAddress(Card, Chosen);
            Web.Has = _ => false;
            Web.Local = () => new[] { new WebLocalAddress(Away, "test1") };
            Press(Card.StartCommand);
            Settle(Window);
            Assert.That((Card.AddressError, Card.State, Card.Host.Starts, Web.Options.Count), Is.EqualTo((DesktopWebWording.AddressNoLonger, WebInterfaceState.Stopped, 0, 0)));
            Assert.That((Card.Addresses.Select(A => A.Text).Single(), Card.SelectedAddress, Web.LocalReads), Is.EqualTo(("fd77::1 (test1)", (WebAddressChoice?)null, 2)));
            Assert.That(Card.LocalNetwork, Is.True, "still the user's choice, unchanged: never this computer only by itself");

            // the card's check says yes, the start's own says no (the system's: this computer doesn't have fd77::1)
            Web.Has = _ => true;
            Card.SelectedAddress = Card.Addresses.Single();
            Press(Card.StartCommand);
            Ended(Card);
            Settle(Window);
            Assert.That(Card.State, Is.EqualTo(WebInterfaceState.Failed));
            Assert.That(Card.ProblemText, Is.EqualTo("The web interface can't start: this computer doesn't have the address it was given now. Its network connection may have changed or "
                + "ended. Choose an address this computer has, or this computer only. No other address was tried. The web interface was not started."));
            Assert.That(Card.ProblemText, Does.Not.Contain("fd77"));
            Assert.That((Web.Options.Single().Address, Web.Hosts.Single().EndPoints.Count), Is.EqualTo(((IPAddress?)Away, 0)), "no other address tried");
            Assert.That(Card.ThisComputerOnly, Is.True, "the start ended: the next begins on this computer only");
        }

        [AvaloniaTest]
        public void NoAddressOnTheLocalNetwork_IsSaid_StartStartsNothing_AndRefreshTheListReadsAgain()
        {
            var (Window, _, Card) = Open();
            Card.LocalNetwork = true;
            Settle(Window);
            Assert.That((Card.HasNoAddresses, InCard<TextBlock>(Window, "WebNoAddressesText").IsEffectivelyVisible), Is.EqualTo((true, true)));
            Press(Card.StartCommand);
            Assert.That((Card.AddressError, Card.Host.Starts), Is.EqualTo((DesktopWebWording.NoAddresses, 0)));
            TwoAddresses();
            Press(Card.RefreshAddressesCommand);
            Settle(Window);
            Assert.That((Card.HasNoAddresses, Card.AddressError, Card.Addresses.Count, Web.LocalReads), Is.EqualTo((false, (string?)null, 2, 2)));
            Card.SelectedAddress = Card.Addresses[0];
            Web.Local = () => new[] { new WebLocalAddress(Chosen, "test0") };
            Press(Card.RefreshAddressesCommand);
            Assert.That(Card.SelectedAddress?.Address, Is.EqualTo(Chosen), "a chosen address the computer still has stays chosen");
            Card.ThisComputerOnly = true;
            Assert.That((Card.Addresses.Count, Card.SelectedAddress, Card.HasNoAddresses, Card.RefreshAddressesCommand.CanExecute(null)),
                Is.EqualTo((0, (WebAddressChoice?)null, false, false)));
        }

        // D81's confirmation, at each start on the local network while the password is off; never on this computer only, never with
        // the password on; a change of what was asked about takes the question back
        [AvaloniaTest]
        public void WithThePasswordOff_EachStartOnTheLocalNetwork_AsksD81sConfirmationFirst_AndNothingStartsUntilItIsGiven()
        {
            TwoAddresses();
            File.WriteAllText(Path.Join(Folders.Config, "Web.yaml"), "passwordProtection: false\n");
            var (Window, _, Card) = Open();
            int Port = BeamPorts.Free();
            Card.PortText = Port.ToString(CultureInfo.InvariantCulture);
            ChooseAddress(Card, Chosen);
            Press(Card.StartCommand);
            Settle(Window);
            Assert.That((Card.IsConfirmingNoPassword, Card.State, Card.Host.Starts), Is.EqualTo((true, WebInterfaceState.Stopped, 0)));
            Assert.That(InCard<Border>(Window, "WebNoPasswordConfirmation").IsEffectivelyVisible, Is.True);
            Assert.That(InCard<TextBlock>(Window, "WebNoPasswordText").Text, Is.EqualTo(WebAccessRule.Warning), "the existing approved warning");
            Assert.That(Focused(Window), Is.SameAs(InCard<Button>(Window, "CancelNoPasswordButton")), "the focus on Don't start");
            Assert.That(ClosedAt(Chosen, Port), Is.True);

            Press(Card.CancelNoPasswordCommand);
            Settle(Window);
            Assert.That((Card.IsConfirmingNoPassword, Card.Host.Starts), Is.EqualTo((false, 0)));
            Assert.That(Focused(Window), Is.SameAs(InCard<Button>(Window, "StartWebInterfaceButton")), "back to Start");

            //a change of the port, the address or the choice takes the question back; Escape is Don't start
            foreach (Action Change in new Action[]
            {
                () => Card.PortText = (Port + 1).ToString(CultureInfo.InvariantCulture),
                () => Card.SelectedAddress = Card.Addresses[1],
                () => Card.ThisComputerOnly = true,
                () => Window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null)
            })
            {
                Card.PortText = Port.ToString(CultureInfo.InvariantCulture);
                ChooseAddress(Card, Chosen);
                Press(Card.StartCommand);
                Settle(Window);
                Assert.That(Card.IsConfirmingNoPassword, Is.True);
                Change();
                Settle(Window);
                Assert.That((Card.IsConfirmingNoPassword, Card.Host.Starts), Is.EqualTo((false, 0)));
            }

            Card.PortText = Port.ToString(CultureInfo.InvariantCulture);
            ChooseAddress(Card, Chosen);
            Press(Card.StartCommand);
            Press(Card.ConfirmNoPasswordCommand);
            Ended(Card);
            Settle(Window);
            Assert.That(Card.State, Is.EqualTo(WebInterfaceState.Running), Card.ProblemText);
            Assert.That((Web.Options.Single().Address, Web.Options.Single().NoPasswordConfirmed), Is.EqualTo(((IPAddress?)Chosen, true)));
            Press(Card.StopCommand);
            Stopped(Card);

            //the next start on the local network is asked again: no earlier answer is kept
            ChooseAddress(Card, Chosen);
            Press(Card.StartCommand);
            Settle(Window);
            Assert.That((Card.IsConfirmingNoPassword, Card.Host.Starts), Is.EqualTo((true, 1)));
            Press(Card.CancelNoPasswordCommand);

            //this computer only with the password off: as before (D81), nothing asked
            Card.ThisComputerOnly = true;
            StartOn(Window, Card, Port);
            Assert.That((Web.Options[1].Address, Web.Options[1].NoPasswordConfirmed), Is.EqualTo(((IPAddress?)null, false)));
            Press(Card.StopCommand);
            Stopped(Card);

            //the password on: nothing asked on the local network either
            File.WriteAllText(Path.Join(Folders.Config, "Web.yaml"), "passwordProtection: true\n");
            ChooseAddress(Card, Chosen);
            Press(Card.StartCommand);
            Ended(Card);
            Settle(Window);
            Assert.That((Card.IsConfirmingNoPassword, Card.State, Web.Options[2].NoPasswordConfirmed), Is.EqualTo((false, WebInterfaceState.Running, false)));
            Press(Card.StopCommand);
            Stopped(Card);
        }

        // nothing of the choice is written anywhere, and a new window begins on this computer only
        [AvaloniaTest]
        public void NothingOfTheChoiceIsSaved_TheFilesAreUnchanged_AndANewWindowBeginsOnThisComputerOnly()
        {
            TwoAddresses();
            var (Window, _, Card) = Open();
            int Port = StartOn(Window, Card);
            Press(Card.StopCommand);
            Stopped(Card);
            Dictionary<string, string> Before = Snapshot(Folders.Root);
            ChooseAddress(Card, Chosen);
            Card.PortText = BeamPorts.Free().ToString(CultureInfo.InvariantCulture);
            Press(Card.StartCommand);
            Ended(Card);
            Press(Card.StopCommand);
            Stopped(Card);
            Settle(Window);
            Assert.That(Snapshot(Folders.Root), Is.EquivalentTo(Before), "no file written or changed: no setting, preference or address kept");
            Window.Close();
            Settle(Window);
            // the window's own end may write its preferences (its place): never the choice or the address
            Assert.That(Snapshot(Folders.Root).Keys.Where(F => File.ReadAllText(F).Contains("127.0.0.2", StringComparison.Ordinal) || File.ReadAllText(F).Contains("test0", StringComparison.Ordinal)),
                Is.Empty);
            var (Again, _, Next) = Open();
            Assert.That((Next.ThisComputerOnly, Next.LocalNetwork, Next.SelectedAddress, Next.PortText), Is.EqualTo((true, false, (WebAddressChoice?)null, "8790")));
            Again.Close();
            _ = Port;
        }

        // every file under the test's data root, with its content's hash
        private static Dictionary<string, string> Snapshot(string Root) =>
            Directory.GetFiles(Root, "*", SearchOption.AllDirectories).Where(F => !F.Contains(Path.DirectorySeparatorChar + "Web.keys" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
                .ToDictionary(F => F, F => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(F))));

        // while it runs on the local network the card's own look (its timer, no watcher) says when this computer no longer has the
        // address; nothing stops or moves the web interface, and on this computer only nothing is looked at
        [AvaloniaTest]
        public void WhileItRunsOnTheLocalNetwork_TheCardsLookSays_WhenThisComputerNoLongerHasTheAddress_AndNothingStopsOrMovesIt()
        {
            TwoAddresses();
            var (Window, _, Card) = Open();
            int Port = StartOn(Window, Card);
            int Asked = Web.HasAsked;
            Timers.Tick();
            Settle(Window);
            Assert.That(Web.HasAsked, Is.EqualTo(Asked), "on this computer only nothing is looked at");
            Press(Card.StopCommand);
            Stopped(Card);

            ChooseAddress(Card, Chosen);
            Card.PortText = Port.ToString(CultureInfo.InvariantCulture);
            Press(Card.StartCommand);
            Ended(Card);
            Settle(Window);
            string Address = At(Chosen, Port);
            AnnouncedText State = InCard<AnnouncedText>(Window, "WebInterfaceStateText");
            int Announced = State.Announced;
            Web.Has = _ => false;
            Timers.Tick();
            WaitUntil(() => { Settle(Window); return Card.StateText == DesktopWebWording.AddressGoneText(Address); }, () => Card.StateText);
            Assert.That((Card.State, Card.Announcement, Card.AddressText), Is.EqualTo((WebInterfaceState.Running, "RunningAddressGone", Address)));
            Assert.That(State.Announced, Is.EqualTo(Announced + 1), "said to a screen reader");
            Assert.That(ClosedAt(Chosen, Port), Is.False, "it still listens there: nothing stopped or moved it");
            Assert.That(Web.Options, Has.Count.EqualTo(2), "no other start, on no other address");
            Web.Has = _ => true;
            Timers.Tick();
            WaitUntil(() => { Settle(Window); return Card.StateText == DesktopWebWording.RunningOnNetworkText(Address); }, () => Card.StateText);
            Assert.That(Card.Announcement, Is.EqualTo(WebInterfaceState.Running.ToString()));
            Press(Card.StopCommand);
            Stopped(Card);
            Assert.That((Card.StateText, ClosedAt(Chosen, Port)), Is.EqualTo((DesktopWebWording.StoppedText, true)));
        }

        [AvaloniaTest]
        public void APortInUseAtTheChosenAddress_FailsInFixedWords_NoOtherPortOrAddressIsTried_AndTheChoiceEndsWithThatStart()
        {
            TwoAddresses();
            var (Window, _, Card) = Open();
            using var Taken = new TcpListener(Chosen, 0);
            Taken.Start();
            int Port = ((IPEndPoint)Taken.LocalEndpoint).Port;
            Card.PortText = Port.ToString(CultureInfo.InvariantCulture);
            ChooseAddress(Card, Chosen);
            Press(Card.StartCommand);
            Ended(Card);
            Settle(Window);
            Assert.That(Card.State, Is.EqualTo(WebInterfaceState.Failed));
            Assert.That(Card.ProblemText, Is.EqualTo("The web interface can't start: it can't listen on port " + Port.ToString(CultureInfo.InvariantCulture) + " at the address it was given. "
                + "Another program may be using the port, or this computer may have no such address. Choose another port. The web interface was not started."));
            Assert.That((Web.Options.Single().Address, Web.Options.Single().Port), Is.EqualTo(((IPAddress?)Chosen, Port)), "no other port or address tried");
            Assert.That(ClosedAt(IPAddress.Loopback, Port), Is.True);
            Assert.That(Card.ThisComputerOnly, Is.True, "the choice ended with that start");
        }

        [AvaloniaTest]
        public void ABrowserThatCantBeOpened_OnTheLocalNetwork_IsAWarningWithTheChosenAddress_AndTheWebInterfaceRuns()
        {
            TwoAddresses();
            Web.Launch = _ => false;
            var (Window, _, Card) = Open();
            int Port = BeamPorts.Free();
            Card.PortText = Port.ToString(CultureInfo.InvariantCulture);
            ChooseAddress(Card, Chosen);
            Press(Card.StartCommand);
            Ended(Card);
            WaitUntil(() => Card.HasBrowserWarning, () => "the warning");
            Assert.That(Card.BrowserWarning, Is.EqualTo(DesktopWebWording.BrowserFailed(At(Chosen, Port))));
            Assert.That((Card.State, Answers(new Uri(At(Chosen, Port)))), Is.EqualTo((WebInterfaceState.Running, true)));
            Press(Card.StopCommand);
            Stopped(Card);
        }

        // starts one after another, each with its own choice, and the application's close stopping one on the local network
        [AvaloniaTest]
        public void RepeatedStarts_EachTakeTheirOwnChoice_AndTheCloseStopsOneOnTheLocalNetwork()
        {
            TwoAddresses();
            var (Window, ViewModel, Card) = Open();
            int Port = BeamPorts.Free();
            foreach (IPAddress? Where in new IPAddress?[] { Chosen, null, Chosen })
            {
                Card.PortText = Port.ToString(CultureInfo.InvariantCulture);
                if (Where != null)
                {
                    ChooseAddress(Card, Where);
                }
                Press(Card.StartCommand);
                Ended(Card);
                Settle(Window);
                Assert.That(Card.State, Is.EqualTo(WebInterfaceState.Running), Card.ProblemText);
                Assert.That(Card.OnNetwork, Is.EqualTo(Where != null));
                Press(Card.StopCommand);
                Stopped(Card);
            }
            Assert.That(Web.Options.Select(O => O.Address), Is.EqualTo(new IPAddress?[] { Chosen, null, Chosen }));
            Assert.That(Web.Options.Select(O => O.Monitoring.Controller).Distinct().Single(), Is.SameAs(ViewModel.Monitoring!.Lent.Controller), "one monitoring, lent to each");
            ChooseAddress(Card, Chosen);
            Press(Card.StartCommand);
            Ended(Card);
            Window.Close();
            WaitUntil(() => ViewModel.PendingWebStop?.IsCompleted == true, () => "stopped by the close");
            Assert.That((ClosedAt(Chosen, Port), Card.Host.Start(Port, Chosen)), Is.EqualTo((true, false)));
        }

        // ---- the layout, the keyboard and the accessibility tree ----

        [AvaloniaTest]
        public void AtTheMinimumWidthAndWide_InLightAndDark_TheChoiceTheListAndTheQuestion_AreInsideTheCard()
        {
            foreach (ThemeVariant Theme in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                foreach (double Width in new[] { 720.0, 1400.0 })
                {
                    Web.Local = () => new[] { new WebLocalAddress(Chosen, "test0"), new WebLocalAddress(IPAddress.Parse("fd77:1234:5678:9abc:def0:1234:5678:9abc"), "a connection with a long name") };
                    File.WriteAllText(Path.Join(Folders.Config, "Web.yaml"), "passwordProtection: false\n");
                    var (Window, _, Card) = Open();
                    Application.Current!.RequestedThemeVariant = Theme;
                    Window.Width = Width;
                    Settle(Window);
                    AssertInsideCard(Window, "WebInterfaceListeningLabel", "WebThisComputerRadio", "WebLocalNetworkRadio");
                    Card.LocalNetwork = true;
                    Settle(Window);
                    AssertInsideCard(Window, "WebInterfaceNetworkNote", "WebInterfaceAddressBox", "RefreshWebAddressesButton");
                    Press(Card.StartCommand);
                    Settle(Window);
                    AssertInsideCard(Window, "WebAddressErrorText");
                    Card.SelectedAddress = Card.Addresses[0];
                    Press(Card.StartCommand);
                    Settle(Window);
                    AssertInsideCard(Window, "WebNoPasswordHeading", "WebNoPasswordText", "WebNoPasswordNote", "ConfirmNoPasswordButton", "CancelNoPasswordButton");
                    Window.Close();
                    Web = new WebRecord();
                }
            }
            Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
        }

        [AvaloniaTest]
        public void TheChoicesNamesAndHelp_AreAScreenReaders_AndTheKeyboardChoosesTheLocalNetworkAndAnAddress()
        {
            TwoAddresses();
            var (Window, _, Card) = Open();
            RadioButton Local = InCard<RadioButton>(Window, "WebLocalNetworkRadio");
            RadioButton ThisComputer = InCard<RadioButton>(Window, "WebThisComputerRadio");
            Assert.That((AutomationProperties.GetName(ThisComputer), AutomationProperties.GetHelpText(ThisComputer)), Is.EqualTo((DesktopWebWording.ThisComputerLabel, DesktopWebWording.ThisComputerHelp)));
            Assert.That((AutomationProperties.GetName(Local), AutomationProperties.GetHelpText(Local)), Is.EqualTo((DesktopWebWording.LocalNetworkLabel, DesktopWebWording.LocalNetworkHelp)));
            Assert.That(ThisComputer.GroupName, Is.EqualTo(Local.GroupName));
            Local.Focus();
            Window.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, null);
            Window.KeyRelease(Key.Space, RawInputModifiers.None, PhysicalKey.Space, null);
            Settle(Window);
            Assert.That((Card.LocalNetwork, Local.IsChecked, ThisComputer.IsChecked), Is.EqualTo((true, (bool?)true, (bool?)false)), "Space chooses the local network");
            ComboBox Box = InCard<ComboBox>(Window, "WebInterfaceAddressBox");
            Assert.That((AutomationProperties.GetName(Box), AutomationProperties.GetHelpText(Box)), Is.EqualTo((DesktopWebWording.NetworkAddressLabel, DesktopWebWording.NetworkAddressHelp)));
            Assert.That(CardView(Window).GetVisualDescendants().OfType<Label>().Any(L => ReferenceEquals(L.Target, Box)), Is.True, "the label names the list");
            Window.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
            Settle(Window);
            Assert.That(Focused(Window), Is.SameAs(Box), "Tab from the local network reaches the list");
            Window.KeyPress(Key.Down, RawInputModifiers.None, PhysicalKey.ArrowDown, null);
            Settle(Window);
            Assert.That(Card.SelectedAddress?.Address, Is.EqualTo(Chosen), "the arrow key chooses an address");
            Assert.That(AutomationProperties.GetHelpText(InCard<Button>(Window, "RefreshWebAddressesButton")), Is.EqualTo(DesktopWebWording.RefreshAddressesHelp));
            List<string> Tree = AccessibilityTree(Window);
            Assert.That(Tree, Has.Some.Contains(DesktopWebWording.NetworkNote));
        }
    }
}
