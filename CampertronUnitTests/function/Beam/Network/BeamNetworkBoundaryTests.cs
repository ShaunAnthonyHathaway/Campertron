using System.Reflection;
using System.Text.RegularExpressions;
using CampertronLibrary.function.Transfer.Beam;
using CampertronLibrary.function.Transfer.Beam.Network;
using static CampertronUnitTests.function.Beam.BeamTesting;

namespace CampertronUnitTests.function.Beam.Network
{
    // What phase 21b's network layer is and is not (v0.4.0's phase 21b; v0.4.0-beam.md §Transport, §Listening and binding, §The
    // web UI, §Adversarial review): sockets only in its own five files; no name resolved, no wildcard, no address reuse, no
    // firewall, privilege, web host, reverse proxy, file, console, process, application or apply; no static state that changes;
    // the one product construction of a listener and of a send in the activity; no application uses it yet. Read from the
    // sources and the assembly.
    public class BeamNetworkBoundaryTests
    {
        private static string Read(string Name) => File.ReadAllText(NetworkSources().Single(F => Path.GetFileName(F) == Name));

        [Test]
        public void TheNetwork_HasItsFiveFiles_NoPublicType_AndNoStaticStateThatChanges()
        {
            Assert.That(NetworkSources().Select(Path.GetFileName).OrderBy(N => N, StringComparer.Ordinal), Is.EqualTo(new[]
            {
                "BeamActivity.cs", "BeamListener.cs", "BeamNetwork.cs", "BeamSend.cs", "BeamTcpConnection.cs"
            }));
            Type[] Types = typeof(BeamListener).Assembly.GetTypes().Where(T => T.Namespace == "CampertronLibrary.function.Transfer.Beam.Network").ToArray();
            Assert.That(Types.Select(T => T.Name), Does.Contain("BeamListener").And.Contain("BeamSend").And.Contain("BeamActivity").And.Contain("BeamTcpConnection"));
            Assert.That(Types.Where(T => T.IsPublic || T.IsNestedPublic).Select(T => T.Name), Is.Empty);
            var Mutable = Types.Where(T => !T.Name.StartsWith('<'))
                .SelectMany(T => T.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                .Where(F => !F.IsInitOnly && !F.IsLiteral && !F.Name.StartsWith('<'))
                .Select(F => F.DeclaringType!.Name + "." + F.Name);
            Assert.That(Mutable, Is.Empty);
        }

        [Test]
        public void SocketsAreNamed_OnlyInTheNetworksFiles()
        {
            foreach (string Source in CoreSources())
            {
                Assert.That(File.ReadAllText(Source), Does.Not.Contain("Socket").And.Not.Contain("System.Net"), Path.GetFileName(Source));
            }
            // the activity coordinates and names none
            Assert.That(NetworkSources().Where(F => File.ReadAllText(F).Contains("System.Net.Sockets")).Select(Path.GetFileName).OrderBy(N => N, StringComparer.Ordinal),
                Is.EqualTo(new[] { "BeamListener.cs", "BeamNetwork.cs", "BeamSend.cs", "BeamTcpConnection.cs" }));
        }

        // nothing resolves a name, reaches a web host or a proxy, changes a firewall, asks for privilege, opens a file, a console or a
        // process, reads the environment, reuses an address, sleeps, or touches the transfer's apply, the monitoring or an application
        [TestCase("Dns")]
        [TestCase("GetHostAddresses")]
        [TestCase("GetHostEntry")]
        [TestCase("HttpClient")]
        [TestCase("HttpListener")]
        [TestCase("AspNetCore")]
        [TestCase("Kestrel")]
        [TestCase("WebHost")]
        [TestCase("CampertronWeb")]
        [TestCase("WebAccess")]
        [TestCase("Proxy")]
        [TestCase("Forwarded")]
        [TestCase("netsh")]
        [TestCase("NetFw")]
        [TestCase("HNetCfg")]
        [TestCase("iptables")]
        [TestCase("nftables")]
        [TestCase("ufw")]
        [TestCase("firewall-cmd")]
        [TestCase("pfctl")]
        [TestCase("socketfilterfw")]
        [TestCase("sudo")]
        [TestCase("Elevat")]
        [TestCase("Process")]
        [TestCase("Environment.")]
        [TestCase("File.")]
        [TestCase("Directory.")]
        [TestCase("FileStream")]
        [TestCase("Path.")]
        [TestCase("Console")]
        [TestCase("ReuseAddress")]
        [TestCase("ReusePort")]
        [TestCase("ExclusiveAddressUse")]
        [TestCase("SetSocketOption")]
        [TestCase("IPAddress.Any")]
        [TestCase("IPv6Any")]
        [TestCase("Thread.Sleep")]
        [TestCase("Task.Delay")]
        [TestCase("DateTime.Now")]
        [TestCase("DateTime.UtcNow")]
        [TestCase("DateTimeOffset.Now")]
        [TestCase("DateTimeOffset.UtcNow")]
        [TestCase("Stopwatch")]
        [TestCase("new Random")]
        [TestCase("Random.Shared")]
        [TestCase("Json")]
        [TestCase("Serializ")]
        [TestCase("TransferApply")]
        [TestCase("TransferImport")]
        [TestCase("TransferExport")]
        [TestCase("TransferPackageReader")]
        [TestCase("ConfigFiles")]
        [TestCase("ConfigPath")]
        [TestCase("Monitoring")]
        [TestCase("Avalonia")]
        [TestCase("BeamDeterministic")]
        [TestCase("Multicast")]
        [TestCase("Broadcast")]
        public void TheNetworksSources_HoldNoWordOf_ANameAWebHostAFirewallAPrivilegeOrAFile(string Word)
        {
            foreach (string Source in NetworkSources())
            {
                // the code, not its comments (which say what is refused); the address rules refuse multicast (IsIPv6Multicast)
                string Text = Regex.Replace(File.ReadAllText(Source), @"//[^\n]*", "");
                if (Word == "Multicast")
                {
                    Text = Text.Replace("IsIPv6Multicast", "");
                }
                Assert.That(Text, Does.Not.Contain(Word).IgnoreCase, Path.GetFileName(Source));
            }
        }

        [Test]
        public void NoWordOfApplyingOrConfirming_AndNoUdpOrAnotherProtocol()
        {
            foreach (string Source in NetworkSources())
            {
                string Text = File.ReadAllText(Source);
                foreach (string Line in Text.Split('\n').Where(L => L.Contains("Apply", StringComparison.Ordinal) || L.Contains("Confirm", StringComparison.Ordinal)))
                {
                    Assert.Fail(Path.GetFileName(Source) + ": " + Line.Trim());
                }
                Assert.That(Text, Does.Not.Contain("ProtocolType.Udp").And.Not.Contain("SocketType.Dgram").And.Not.Contain("SocketType.Raw"));
                // every socket made is a TCP stream
                Assert.That(Regex.Matches(Text, @"new Socket\(").Count, Is.EqualTo(Regex.Matches(Text, @"SocketType\.Stream, ProtocolType\.Tcp\)").Count), Path.GetFileName(Source));
            }
        }

        [Test]
        public void TheActivity_IsTheOneProductPlace_ThatMakesAListenerOrASend_AfterThePersonsSettingsWereResolved()
        {
            string Root = RepositoryRoot();
            int Listeners = 0, Sends = 0, Limits = 0;
            foreach (string Project in new[] { "CampertronLibrary", "CampertronConsole", "CampertronGUI", "CampertronWeb" })
            {
                foreach (string Source in Directory.EnumerateFiles(Path.Join(Root, Project), "*.cs", SearchOption.AllDirectories))
                {
                    string Text = File.ReadAllText(Source);
                    int L = Text.Split("new BeamListener(").Length - 1;
                    int S = Text.Split("new BeamSend(").Length - 1;
                    if (L + S > 0)
                    {
                        // the activity, after the person's settings were resolved; and since Beam's native validation (TD-73) the release
                        // self-test, on explicit loopback only (BeamSelfTestTests)
                        Assert.That(Path.GetFileName(Source), Is.AnyOf("BeamActivity.cs", "BeamSelfTest.cs"));
                    }
                    Listeners += L;
                    Sends += S;
                    // a value given to the options (the send's own copy of them is no setting)
                    Limits += Regex.Matches(Text, @"TotalLimit\s*=(?![=\s]*Options\.TotalLimit)").Count;
                }
            }
            Assert.That((Listeners, Sends), Is.EqualTo((2, 2)));
            Assert.That(Limits, Is.EqualTo(0), "only the tests shorten a send's limit");
            string Activity = Read("BeamActivity.cs");
            Assert.That(Activity.IndexOf("BeamBinding.Resolve(", StringComparison.Ordinal), Is.LessThan(Activity.IndexOf("new BeamListener(", StringComparison.Ordinal)));
        }

        // Since phase 23 (D154) the web UI owns a receiver or a send of its own (WebBeam, a socket of its process beside Kestrel), and
        // still no address of its host is Beam's: no mapped address names it (the web suite's endpoint test lists them all), no web
        // source holds Beam's port (the shared flow's RecommendedPort is shown), and Beam is named only by the web adapter's files
        [Test]
        public void TheWebUIsHostAndImage_HaveNoBeamAddressOrPort()
        {
            string Root = RepositoryRoot();
            string[] Adapter =
            {
                "CampertronWeb/WebBeam.cs", "CampertronWeb/WebTransfer.cs", "CampertronWeb/WebTransferWording.cs", "CampertronWeb/WebHostSettings.cs", "CampertronWeb/WebDiagnostics.cs",
                "CampertronWeb/WebSettingsWorkspaces.cs", "CampertronWeb/CampertronWebHost.cs", "CampertronWeb/Pages/Transfer.cshtml", "CampertronWeb/Pages/Transfer.cshtml.cs",
                "CampertronWeb/Pages/System.cshtml", "CampertronWeb/Pages/System.cshtml.cs", "CampertronWeb/Assets/live.js", "CampertronWeb/Assets/site.css"
            };
            foreach (string Source in Directory.EnumerateFiles(Path.Join(Root, "CampertronWeb"), "*", SearchOption.AllDirectories)
                .Where(F => !F.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar) && !F.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)
                    && (F.EndsWith(".cs") || F.EndsWith(".cshtml") || F.EndsWith(".js") || F.EndsWith(".css"))))
            {
                string Relative = Path.GetRelativePath(Root, Source).Replace('\\', '/');
                string Text = File.ReadAllText(Source);
                Assert.That(Text, Does.Not.Contain("8791"), Relative + ": Beam's port is the flow's, never written here");
                if (!Adapter.Contains(Relative))
                {
                    Assert.That(Text, Does.Not.Contain("Beam"), Relative);
                }
                // no address the host maps is Beam's
                foreach (string Line in Text.Split('\n').Where(L => Regex.IsMatch(L, @"\.Map(Get|Post|Methods|Put|Delete|Patch|Group|Fallback)?\(")))
                {
                    Assert.That(Line, Does.Not.Contain("beam").IgnoreCase, Relative + ": a mapped address for Beam");
                }
            }
            // the image publishes the web UI's port only: Beam's is never published by Campertron
            string Dockerfile = File.ReadAllText(Path.Join(Root, "CampertronConsole", "Dockerfile"));
            Assert.That(Dockerfile, Does.Contain("EXPOSE 8790"));
            Assert.That(Dockerfile, Does.Not.Contain("8791"));
        }

        [Test]
        public void TheReceiversCode_IsGivenOnlyByItsCopy_WhileItIsLive_AndNoStatusFieldHoldsIt()
        {
            string[] Fields = typeof(BeamListenerStatus).GetProperties(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Select(P => P.Name).ToArray();
            Assert.That(Fields.Where(F => F.Contains("Code") && F != "CodeLive"), Is.Empty);
            Assert.That(typeof(BeamListenerStatus).GetProperty("CodeLive", BindingFlags.Instance | BindingFlags.NonPublic)!.PropertyType, Is.EqualTo(typeof(bool)));
            // a remote address is kept nowhere: no field of the status or the listener holds an end point of a peer
            Assert.That(Read("BeamListener.cs"), Does.Not.Contain("RemoteEndPoint"));
            Assert.That(Read("BeamSend.cs"), Does.Not.Contain("RemoteEndPoint"));
        }
    }
}
