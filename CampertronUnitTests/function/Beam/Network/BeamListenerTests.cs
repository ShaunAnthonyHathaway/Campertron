using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using CampertronLibrary.function.Transfer.Beam;
using CampertronLibrary.function.Transfer.Beam.Network;
using static CampertronUnitTests.function.Beam.BeamTesting;

namespace CampertronUnitTests.function.Beam.Network
{
    // A receiver start's binding and lifecycle (v0.4.0's phase 21b; v0.4.0-beam.md §Listening and binding, §Receiver lifecycle):
    // only the addresses it is given, on one port, never a wildcard; the port refused when it is in use, never another taken;
    // every allowed move and no other; Start, Stop and disposal in each state; nothing bound, open or running after its end.
    // Loopback only.
    public class BeamListenerTests
    {
        private static BeamReceiptCode Received(ReadOnlyMemory<byte> P, ReadOnlySpan<char> K) => BeamReceiptCode.Received;

        [Test]
        public async Task IPv4Loopback_ListensThere_AndOnlyThere_OnThePortItReports()
        {
            //::1 held on the listener's port by the test: a refusal there is the system's, never another process's listener (D155)
            (Rx R, BeamNet.Held Others) = BeamNet.StartedWithTheOthersHeld(new[] { BeamNet.V4 }, BeamNet.HasIPv6Loopback() ? new[] { BeamNet.V6 } : Array.Empty<IPAddress>());
            await using Rx R_ = R;
            using BeamNet.Held Others_ = Others;
            BeamListenerStatus S = R.Status;
            Assert.That(S.State, Is.EqualTo(BeamListenerState.Listening));
            Assert.That(S.Endpoints, Has.Count.EqualTo(1));
            Assert.That(S.Endpoints[0].Address, Is.EqualTo(IPAddress.Loopback));
            Assert.That(S.Port, Is.EqualTo(S.Endpoints[0].Port).And.GreaterThan(0));
            Assert.That(S.Listens && S.CodeLive, Is.True);
            Assert.That(S.Scope, Is.EqualTo(BeamScope.ThisComputer));
            Assert.That(S.ExpiresAt, Is.EqualTo(R.Time.GetUtcNow() + TimeSpan.FromMinutes(10)));
            Assert.That(S.TimeLeft(R.Time.GetUtcNow()), Is.EqualTo(TimeSpan.FromMinutes(10)));
            Assert.That(S.Connections + S.FailedProofs, Is.EqualTo(0));
            Assert.That(S.FailedProofsLeft, Is.EqualTo(5));
            // it answers there, and the port can't be bound again
            using Socket Client = await BeamNet.Connect(R.Endpoint);
            Assert.That(BeamNet.CanBind(R.Endpoint), Is.False);
            if (BeamNet.HasIPv6Loopback())
            {
                // the other family is not taken through it
                Assert.That(await BeamNet.Refuses(new IPEndPoint(IPAddress.IPv6Loopback, S.Port)), Is.True);
            }
        }

        [Test]
        public async Task IPv6Loopback_ListensThere_AndNeverTakesIPv4ThroughIt()
        {
            BeamNet.RequireIPv6();
            //127.0.0.1 held on the listener's port by the test: a refusal there is the system's, never another process's listener (D155)
            (Rx R, BeamNet.Held Others) = BeamNet.StartedWithTheOthersHeld(new[] { BeamNet.V6 }, new[] { BeamNet.V4 });
            await using Rx R_ = R;
            using BeamNet.Held Others_ = Others;
            Assert.That(R.Status.Endpoints.Single().Address, Is.EqualTo(IPAddress.IPv6Loopback));
            using Socket Client = await BeamNet.Connect(R.Endpoint);
            Assert.That(await BeamNet.Refuses(new IPEndPoint(IPAddress.Loopback, R.Status.Port)), Is.True);
        }

        [Test]
        public async Task ThisComputerOnly_BindsBothLoopbackAddresses_OnOnePort_ThroughTheActivity()
        {
            BeamNet.RequireIPv6();
            int Port = BeamNet.FreePortOfBoth();
            using var Activity = new BeamActivity();
            var Time = new ManualTime();
            (BeamListener? L, BeamProblem Problem) = Activity.StartReceiver(new BeamReceiverSettings { Port = Port }, Received, new BeamListenerOptions { Time = Time });
            if (Problem == BeamProblem.PortInUse)
            {
                Assert.Inconclusive("another program took the port between the check and the start");
            }
            Assert.That(Problem, Is.EqualTo(BeamProblem.None));
            BeamListenerStatus S = L!.Status();
            Assert.That(S.Endpoints.Select(E => E.Address), Is.EqualTo(new[] { IPAddress.Loopback, IPAddress.IPv6Loopback }));
            Assert.That(S.Endpoints.All(E => E.Port == Port), Is.True);
            foreach (IPEndPoint E in S.Endpoints)
            {
                LoopbackOnly.Check(E);
                using Socket Client = await BeamNet.Connect(E);
            }
            await L.StopAsync().WaitAsync(Guard);
            Assert.That(BeamNet.CanBind(new IPEndPoint(IPAddress.Loopback, Port)) && BeamNet.CanBind(new IPEndPoint(IPAddress.IPv6Loopback, Port)), Is.True);
        }

        [Test]
        public async Task TheRecommendedPort_OrAnotherOne_IsUsedAsChosen_AndNeverAnotherInstead()
        {
            foreach (int Port in new[] { BeamNetwork.RecommendedPort, BeamNet.FreePort(BeamNet.V4) })
            {
                if (!BeamNet.CanBind(new IPEndPoint(BeamNet.V4, Port)))
                {
                    // the port is taken on this computer: the start must say so, never move elsewhere
                    await using Rx Busy = new Rx(Port: Port);
                    Assert.That(Busy.Listener.Start(), Is.EqualTo(BeamProblem.PortInUse));
                    continue;
                }
                await using Rx R = new Rx(Port: Port).Started();
                Assert.That(R.Status.Port, Is.EqualTo(Port));
                Assert.That(R.Status.Endpoints.Single().Port, Is.EqualTo(Port));
            }
        }

        [TestCase(-1)]
        [TestCase(1)]
        [TestCase(80)]
        [TestCase(1023)]
        [TestCase(65536)]
        public void AnInvalidPort_IsRefused_BeforeAnySocket(int Port)
        {
            Assert.Throws<ArgumentException>(() => new BeamListener(BeamScope.ThisComputer, new[] { BeamNet.V4 }, Port, Received));
            using var Activity = new BeamActivity();
            (BeamListener? L, BeamProblem Problem) = Activity.StartReceiver(new BeamReceiverSettings { Port = Port }, Received);
            Assert.That(L, Is.Null);
            Assert.That(Problem, Is.EqualTo(BeamProblem.PortInvalid));
            Assert.That(Activity.Busy, Is.False);
        }

        [Test]
        public void PortZero_IsRefused_ForAPersonsStart_AndOnlyTheTestsConstructionAsksTheSystemForOne()
        {
            using var Activity = new BeamActivity();
            (BeamListener? L, BeamProblem Problem) = Activity.StartReceiver(new BeamReceiverSettings { Port = 0 }, Received);
            Assert.That(L, Is.Null);
            Assert.That(Problem, Is.EqualTo(BeamProblem.PortInvalid));
        }

        [Test]
        public async Task APortInUse_RefusesTheStart_AndNothingStaysBound_NoOtherPortOrFamilyIsTaken()
        {
            using var Holder = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            Holder.Bind(new IPEndPoint(BeamNet.V4, 0));
            Holder.Listen(1);
            int Port = ((IPEndPoint)Holder.LocalEndPoint!).Port;
            await using Rx R = new Rx(Port: Port);
            Assert.That(R.Listener.Start(), Is.EqualTo(BeamProblem.PortInUse));
            BeamListenerStatus S = await R.Ended();
            Assert.That(S.State, Is.EqualTo(BeamListenerState.Failed));
            Assert.That(S.Result!.Problem, Is.EqualTo(BeamProblem.PortInUse));
            Assert.That(S.Result.Message, Is.EqualTo("That port is already in use on this computer. Choose another port."));
            Assert.That(S.Listens || S.CodeLive, Is.False);
            Assert.That(R.Listener.CopyShownCode(), Is.Null);
            Assert.That(R.Listener.TasksRunning, Is.EqualTo(0));

            // "This computer only" with the IPv6 port held: the IPv4 socket it bound first is closed again, nothing falls back
            if (BeamNet.HasIPv6Loopback())
            {
                using var Holder6 = new Socket(AddressFamily.InterNetworkV6, SocketType.Stream, ProtocolType.Tcp) { DualMode = false };
                Holder6.Bind(new IPEndPoint(BeamNet.V6, 0));
                Holder6.Listen(1);
                int Port6 = ((IPEndPoint)Holder6.LocalEndPoint!).Port;
                if (BeamNet.CanBind(new IPEndPoint(BeamNet.V4, Port6)))
                {
                    await using Rx Both = new Rx(new[] { BeamNet.V4, BeamNet.V6 }, Port6);
                    Assert.That(Both.Listener.Start(), Is.EqualTo(BeamProblem.PortInUse));
                    Assert.That((await Both.Ended()).Endpoints, Has.Count.LessThanOrEqualTo(1));
                    Assert.That(BeamNet.CanBind(new IPEndPoint(BeamNet.V4, Port6)), Is.True, "the IPv4 socket was closed");
                }
            }
        }

        [Test]
        public async Task TwoReceivers_OnOneAddressAndPort_TheSecondIsRefused_TheFirstGoesOn()
        {
            await using Rx First = new Rx().Started();
            await using Rx Second = new Rx(Port: First.Status.Port);
            Assert.That(Second.Listener.Start(), Is.EqualTo(BeamProblem.PortInUse));
            Assert.That(First.Status.State, Is.EqualTo(BeamListenerState.Listening));
            using Socket Client = await BeamNet.Connect(First.Endpoint);
            await First.Until(S => S.Connections == 1, "the first's connection");
        }

        // another process: python3 on Linux and macOS, Windows PowerShell on Windows (as the monitoring lock's test has it)
        private static ProcessStartInfo? OtherProcess(string Python, string PowerShell, params string[] Arguments)
        {
            if (OperatingSystem.IsWindows())
            {
                string Shell = Path.Join(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");
                if (!File.Exists(Shell))
                {
                    return null;
                }
                return new ProcessStartInfo(Shell, new[] { "-NoProfile", "-NonInteractive", "-Command", PowerShell + " " + string.Join(" ", Arguments) })
                    { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true };
            }
            string? Found = new[] { "/usr/bin/python3", "/usr/local/bin/python3", "/bin/python3", "/opt/homebrew/bin/python3" }.FirstOrDefault(File.Exists);
            if (Found == null)
            {
                return null;
            }
            return new ProcessStartInfo(Found, new[] { "-I", "-c", Python }.Concat(Arguments)) { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true };
        }

        [Test]
        public async Task AnotherProcess_HoldingThePort_RefusesTheStart_AndCantTakeOursEither()
        {
            // another process binds a loopback port and holds it until its input ends
            const string HoldPython = "import socket,sys\ns=socket.socket()\ns.bind(('127.0.0.1',0))\ns.listen(1)\nprint(s.getsockname()[1],flush=True)\nsys.stdin.read()\n";
            const string HoldShell = "$l=[System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback,0); $l.Start(); [Console]::Out.WriteLine($l.LocalEndpoint.Port); [Console]::Out.Flush(); [void][Console]::In.ReadToEnd(); $l.Stop()";
            ProcessStartInfo? Hold = OtherProcess(HoldPython, HoldShell);
            if (Hold == null)
            {
                if (string.Equals(Environment.GetEnvironmentVariable("GITHUB_ACTIONS"), "true", StringComparison.OrdinalIgnoreCase))
                {
                    Assert.Fail("no other process (python3 or Windows PowerShell) on a CI runner");
                }
                Assert.Ignore("another process needs python3 (Linux and macOS) or Windows PowerShell");
            }
            using (Process Holder = Process.Start(Hold!)!)
            {
                try
                {
                    int Port = int.Parse((await Holder.StandardOutput.ReadLineAsync().WaitAsync(Guard))!.Trim());
                    await using Rx R = new Rx(Port: Port);
                    Assert.That(R.Listener.Start(), Is.EqualTo(BeamProblem.PortInUse));
                }
                finally
                {
                    Holder.StandardInput.Close();
                    await Holder.WaitForExitAsync().WaitAsync(Guard);
                }
            }
            // and the other way: ours holds the port, another process can't bind it
            await using Rx Ours = new Rx().Started();
            const string TryPython = "import socket,sys\ns=socket.socket()\ntry:\n s.bind(('127.0.0.1',int(sys.argv[1])))\n print('bound')\nexcept OSError:\n print('in use')\n";
            const string TryShell = "$l=[System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback,[int]$args[0]); try { $l.Start(); 'bound'; $l.Stop() } catch { 'in use' }";
            ProcessStartInfo Other = OtherProcess(TryPython, OperatingSystem.IsWindows() ? "& {" + TryShell + "}" : TryShell, Ours.Status.Port.ToString())!;
            using Process Tried = Process.Start(Other)!;
            Tried.StandardInput.Close();
            string Said = (await Tried.StandardOutput.ReadToEndAsync().WaitAsync(Guard)).Trim();
            await Tried.WaitForExitAsync().WaitAsync(Guard);
            Assert.That(Said, Is.EqualTo("in use"));
        }

        [Test]
        public async Task AnAddressThisComputerDoesNotHave_IsRefused_AsUnavailable()
        {
            // a "Local network" address the tests' list says is this computer's, but which the system does not have: the bind is
            // the last word (no packet is sent: binding an address that is not assigned fails at once)
            var NotHere = IPAddress.Parse("10.98.76.54");
            if (BeamAddresses.LocalNetwork().Any(A => A.Address.Equals(NotHere)))
            {
                Assert.Inconclusive("this computer has the test's address");
            }
            using var Activity = new BeamActivity();
            (BeamListener? L, BeamProblem Problem) = Activity.StartReceiver(new BeamReceiverSettings { Scope = BeamScope.LocalNetwork, Address = NotHere, Port = 9000 }, Received,
                new BeamListenerOptions { LocalAddresses = () => new[] { new BeamLocalAddress(NotHere, "test0") } });
            Assert.That(Problem, Is.EqualTo(BeamProblem.AddressUnavailable));
            Assert.That((await L!.Completion.WaitAsync(Guard)).State, Is.EqualTo(BeamListenerState.Failed));
            // and one the system's own list does not hold is refused before any socket
            (L, Problem) = Activity.StartReceiver(new BeamReceiverSettings { Scope = BeamScope.LocalNetwork, Address = NotHere, Port = 9000 }, Received);
            Assert.That(L, Is.Null);
            Assert.That(Problem, Is.EqualTo(BeamProblem.AddressUnavailable));
        }

        [Test]
        public void AWildcardMulticastOrBroadcastAddress_IsNeverBound_WhoeverAsks()
        {
            foreach (IPAddress Wrong in new[] { IPAddress.Any, IPAddress.IPv6Any, IPAddress.Broadcast, IPAddress.Parse("224.0.0.251"), IPAddress.Parse("ff02::fb"),
                IPAddress.Parse("::ffff:127.0.0.1"), IPAddress.Parse("fe80::1"), IPAddress.Parse("0.0.0.1") })
            {
                Assert.Throws<ArgumentException>(() => new BeamListener(BeamScope.LocalNetwork, new[] { Wrong }, 0, Received), Wrong.ToString());
                Assert.Throws<ArgumentException>(() => new BeamListener(BeamScope.ThisComputer, new[] { BeamNet.V4, Wrong }, 0, Received), Wrong.ToString());
            }
            Assert.Throws<ArgumentException>(() => new BeamListener(BeamScope.ThisComputer, Array.Empty<IPAddress>(), 0, Received));
            Assert.Throws<ArgumentException>(() => new BeamListener(BeamScope.ThisComputer, new[] { BeamNet.V4, BeamNet.V4, BeamNet.V4 }, 0, Received));
            using var Activity = new BeamActivity();
            foreach (IPAddress Wrong in new[] { IPAddress.Any, IPAddress.IPv6Any })
            {
                (BeamListener? L, BeamProblem Problem) = Activity.StartReceiver(new BeamReceiverSettings { Scope = BeamScope.LocalNetwork, Address = Wrong }, Received,
                    new BeamListenerOptions { LocalAddresses = () => new[] { new BeamLocalAddress(Wrong, "any") } });
                Assert.That(L, Is.Null);
                Assert.That(Problem, Is.EqualTo(BeamProblem.AddressInvalid));
            }
        }

        // Release dry run #190 (D155): a port the system picks free on 127.0.0.2 can be another process's on 127.0.0.1, which the
        // parallel suites' hosts use on any port: that listener answers a check of 127.0.0.1, as Beam's would. A port the test holds
        // on 127.0.0.1 can't be listened on by anyone else, so a connection there is refused by the system
        [Test]
        public async Task AnotherProcessesListener_AnswersOnTheOtherAddress_ButNeverOnAPortTheTestHolds()
        {
            var Chosen = IPAddress.Parse("127.0.0.2");
            if (!BeamNet.CanBind(new IPEndPoint(Chosen, 0)))
            {
                Assert.Ignore("this computer has no 127.0.0.2");
            }
            await using (Rx Unheld = new Rx(new[] { Chosen }, Scope: BeamScope.LocalNetwork).Started())
            {
                int Port = Unheld.Status.Port;
                using var Another = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                Another.Bind(new IPEndPoint(IPAddress.Loopback, Port));
                Another.Listen();
                Assert.That(await BeamNet.Refuses(new IPEndPoint(IPAddress.Loopback, Port)), Is.False, "another listener on 127.0.0.1 answers on the same port");
                Assert.That(Unheld.Status.Connections, Is.Zero, "and it is not Beam's: the listener counted no connection");
            }
            (Rx R, BeamNet.Held Others) = BeamNet.StartedWithTheOthersHeld(new[] { Chosen }, new[] { BeamNet.V4 }, BeamScope.LocalNetwork);
            using BeamNet.Held Others_ = Others;
            await using (R)
            {
                int Port = R.Status.Port;
                using var Another = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                Assert.That(() => Another.Bind(new IPEndPoint(IPAddress.Loopback, Port)), Throws.InstanceOf<SocketException>(), "the held port is nobody else's");
                Assert.That(await BeamNet.Refuses(new IPEndPoint(IPAddress.Loopback, Port)), Is.True, "refused by the system");
            }
        }

        [Test]
        public async Task OneChosenAddress_IsTheOnlyOneBound_NotTheRestOfItsNetwork()
        {
            // 127.0.0.2 stands for a chosen address of the local network (Linux and Windows route all of 127.0.0.0/8 to loopback)
            var Chosen = IPAddress.Parse("127.0.0.2");
            if (!BeamNet.CanBind(new IPEndPoint(Chosen, 0)))
            {
                Assert.Ignore("this computer has no 127.0.0.2 (macOS configures 127.0.0.1 only)");
            }
            //127.0.0.1 and ::1 held on the listener's port by the test: their refusal is the system's, never another process's
            //listener, which the parallel suites' hosts can be on any port of 127.0.0.1 (Release dry run #190, D155)
            (Rx R, BeamNet.Held Others) = BeamNet.StartedWithTheOthersHeld(new[] { Chosen },
                BeamNet.HasIPv6Loopback() ? new[] { BeamNet.V4, BeamNet.V6 } : new[] { BeamNet.V4 }, BeamScope.LocalNetwork);
            using BeamNet.Held Others_ = Others;
            await using (R)
            {
                BeamListenerStatus S = R.Status;
                Assert.That(S.Scope, Is.EqualTo(BeamScope.LocalNetwork));
                Assert.That(S.Endpoints.Single().Address, Is.EqualTo(Chosen));
                using Socket Client = await BeamNet.Connect(new IPEndPoint(Chosen, S.Port));
                Assert.That(await BeamNet.Refuses(new IPEndPoint(IPAddress.Loopback, S.Port)), Is.True, "127.0.0.1 is not bound");
                if (BeamNet.HasIPv6Loopback())
                {
                    Assert.That(await BeamNet.Refuses(new IPEndPoint(IPAddress.IPv6Loopback, S.Port)), Is.True, "::1 is not bound");
                }
            }
        }

        [Test]
        public async Task Stop_ReleasesThePort_RefusesLaterConnections_AndANewStartBindsItAgain()
        {
            int Port;
            IPEndPoint At;
            await using (Rx R = new Rx().Started())
            {
                Port = R.Status.Port;
                At = R.Endpoint;
                // a connection that came and went, so the port has a closed connection too
                using (Socket Client = await BeamNet.Connect(At))
                {
                    await R.Until(S => S.State == BeamListenerState.Pairing, "a session");
                }
                await R.Until(S => S.State == BeamListenerState.Listening && S.Connections == 1, "the session's end");
                Task<BeamListenerStatus> Stopping = R.Listener.StopAsync();
                // the port is released before Stop returns, even before the end is published
                Assert.That(await BeamNet.Refuses(At), Is.True);
                BeamListenerStatus End = await Stopping.WaitAsync(Guard);
                Assert.That(End.State, Is.EqualTo(BeamListenerState.Cancelled));
                Assert.That(End.Result!.Message, Is.EqualTo("Stopped. Nothing was changed."));
                Assert.That(End.Listens || End.Accepting || End.CodeLive, Is.False);
                Assert.That(R.Listener.TasksRunning, Is.EqualTo(0));
            }
            // a new start on the same port, at once
            await using Rx Again = new Rx(Port: Port).Started();
            Assert.That(Again.Status.Port, Is.EqualTo(Port));
            using Socket Second = await BeamNet.Connect(At);
        }

        [Test]
        public async Task StartTwice_StopTwice_StartAfterDisposal_AndDisposalOfAnUnstartedOne()
        {
            Rx R = new Rx().Started();
            char[] Code = R.Listener.CopyShownCode()!;
            Assert.That(R.Listener.Start(), Is.EqualTo(BeamProblem.ActivityRunning), "a second start changes nothing");
            Assert.That(R.Listener.CopyShownCode(), Is.EqualTo(Code));
            Task<BeamListenerStatus> One = R.Listener.StopAsync();
            Task<BeamListenerStatus> Two = R.Listener.StopAsync();
            Assert.That(await One.WaitAsync(Guard), Is.SameAs(await Two.WaitAsync(Guard)));
            Assert.That(R.Listener.Start(), Is.EqualTo(BeamProblem.ActivityRunning), "an ended start never starts again");
            await R.DisposeAsync();
            Assert.That(R.Status.State, Is.EqualTo(BeamListenerState.Disposed));
            Assert.That(R.Status.Result!.Outcome, Is.EqualTo(BeamOutcome.Cancelled), "the end stays the one decided first");
            Assert.Throws<ObjectDisposedException>(() => R.Listener.Start());
            R.Listener.Dispose();

            // never started: disposal ends it with nothing bound
            var Unstarted = new BeamListener(BeamScope.ThisComputer, new[] { BeamNet.V4 }, 0, Received);
            await Unstarted.DisposeAsync();
            Assert.That(Unstarted.Status().State, Is.EqualTo(BeamListenerState.Disposed));
            Assert.That(Unstarted.Status().Endpoints, Is.Empty);
            Assert.Throws<ObjectDisposedException>(() => Unstarted.Start());
        }

        [Test]
        public void TheStates_AllowEveryMoveOfTheDesign_AndNoOther()
        {
            var Allowed = new HashSet<(BeamListenerState, BeamListenerState)>
            {
                (BeamListenerState.Off, BeamListenerState.Starting), (BeamListenerState.Off, BeamListenerState.Stopping),
                (BeamListenerState.Starting, BeamListenerState.Listening), (BeamListenerState.Starting, BeamListenerState.Stopping),
                (BeamListenerState.Listening, BeamListenerState.Pairing), (BeamListenerState.Listening, BeamListenerState.Stopping),
                (BeamListenerState.Pairing, BeamListenerState.Listening), (BeamListenerState.Pairing, BeamListenerState.Receiving), (BeamListenerState.Pairing, BeamListenerState.Stopping),
                (BeamListenerState.Receiving, BeamListenerState.Validating), (BeamListenerState.Receiving, BeamListenerState.Stopping),
                (BeamListenerState.Validating, BeamListenerState.Stopping)
            };
            foreach (BeamListenerState End in new[] { BeamListenerState.Completed, BeamListenerState.Refused, BeamListenerState.Failed, BeamListenerState.Cancelled, BeamListenerState.Expired })
            {
                Allowed.Add((BeamListenerState.Stopping, End));
                Allowed.Add((End, BeamListenerState.Disposed));
            }
            foreach (BeamListenerState From in Enum.GetValues<BeamListenerState>())
            {
                foreach (BeamListenerState To in Enum.GetValues<BeamListenerState>())
                {
                    Assert.That(BeamListenerStates.Allowed(From, To), Is.EqualTo(Allowed.Contains((From, To))), From + " to " + To);
                }
            }
            // no way back to listening after a pairing, and an end never follows anything but Stopping
            Assert.That(BeamListenerStates.Allowed(BeamListenerState.Receiving, BeamListenerState.Listening), Is.False);
            Assert.That(BeamListenerStates.Allowed(BeamListenerState.Listening, BeamListenerState.Completed), Is.False);
            // the sender's too
            foreach (BeamSendState From in Enum.GetValues<BeamSendState>())
            {
                foreach (BeamSendState To in Enum.GetValues<BeamSendState>())
                {
                    bool Expected = (From, To) is (BeamSendState.Created, BeamSendState.Connecting) or (BeamSendState.Created, BeamSendState.Disposed) or (BeamSendState.Connecting, BeamSendState.Exchanging)
                        || (From == BeamSendState.Connecting && BeamSendStates.IsEnd(To) && To != BeamSendState.Completed)
                        || (From == BeamSendState.Exchanging && BeamSendStates.IsEnd(To))
                        || (BeamSendStates.IsEnd(From) && To == BeamSendState.Disposed);
                    Assert.That(BeamSendStates.Allowed(From, To), Is.EqualTo(Expected), From + " to " + To);
                }
            }
        }

        // a stop or disposal while accepting, pairing and receiving: the connection is closed, nothing is delivered, the port is
        // released, no task is left, and the end is the stop's
        [TestCase("accepting", false)]
        [TestCase("pairing", false)]
        [TestCase("receiving", false)]
        [TestCase("accepting", true)]
        [TestCase("pairing", true)]
        [TestCase("receiving", true)]
        public async Task AStopOrDisposal_InEachState_ClosesEverything_AndKeepsItsEnd(string When, bool Dispose)
        {
            Rx R = new Rx().Started();
            IPEndPoint At = R.Endpoint;
            Socket? Client = null;
            RawPeer? Peer = null;
            if (When == "accepting")
            {
                await R.Until(S => S.Accepting, "an accept");
            }
            else
            {
                Client = await BeamNet.Connect(At);
                var Connection = new BeamTcpConnection(Client);
                Peer = new RawPeer();
                if (When == "pairing")
                {
                    await RawPeer.Write(Connection, BeamMessageType.Hello, new BeamHello(new ushort[] { 1 }, Peer.Nonce, Peer.KeyPair.PublicKey).Write());
                    await RawPeer.Read(Connection);
                    await R.UntilState(BeamListenerState.Pairing);
                }
                else
                {
                    await Peer.HandshakeAsSender(Connection, R.Code.Replace("-", ""));
                    await R.UntilState(BeamListenerState.Receiving);
                    Assert.That(R.Status.Listens || R.Status.CodeLive, Is.False, "the pairing closed the port and used the code up");
                }
            }
            if (Dispose)
            {
                R.Listener.Dispose();
                Assert.That(await BeamNet.Refuses(At), Is.True, "the port is released at once");
            }
            else
            {
                Task<BeamListenerStatus> Stop = R.Listener.StopAsync();
                Assert.That(await BeamNet.Refuses(At), Is.True, "the port is released at once");
                await Stop.WaitAsync(Guard);
            }
            BeamListenerStatus End = await R.Ended();
            Assert.That(End.State, Is.EqualTo(Dispose ? BeamListenerState.Disposed : BeamListenerState.Cancelled));
            Assert.That(End.Result!.Outcome, Is.EqualTo(BeamOutcome.Cancelled));
            Assert.That(R.Listener.TasksRunning, Is.EqualTo(0));
            Assert.That(R.Time.ActiveTimers, Is.EqualTo(0), "no timer of the start or its session is left");
            Assert.That(R.Listener.TakeDelivered(), Is.Null);
            Assert.That(R.Listener.CopyShownCode(), Is.Null);
            Assert.That(R.Judgments, Is.EqualTo(0));
            if (Client != null)
            {
                // the peer reads the end of its connection
                await BeamNet.ReadToEnd(Client);
                Client.Dispose();
            }
            Peer?.Dispose();
            await R.DisposeAsync();
        }

        [Test]
        public async Task AListeningSocketTheSystemTakesAway_EndsTheStart_AsAFailure_WithNothingLeft()
        {
            await using Rx R = new Rx().Started();
            IPEndPoint At = R.Endpoint;
            await R.Until(S => S.Accepting, "an accept");
            // the socket closed from outside the listener's own end (as a system might take it away)
            var Sockets = (List<Socket>)typeof(BeamListener).GetField("Listeners", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(R.Listener)!;
            Sockets[0].Dispose();
            BeamListenerStatus End = await R.Ended();
            Assert.That(End.State, Is.EqualTo(BeamListenerState.Failed));
            Assert.That(End.Result!.Problem, Is.EqualTo(BeamProblem.ListenerFailed));
            Assert.That(End.Result.Message, Is.EqualTo("The receiver could not go on listening. Nothing was changed."));
            Assert.That(R.Listener.TasksRunning, Is.EqualTo(0));
            Assert.That(R.Listener.CopyShownCode(), Is.Null);
            Assert.That(await BeamNet.Refuses(At), Is.True);
        }

        [Test]
        public async Task TheEnd_IsPublishedOnlyAfterEverythingEnded_AndNeverChangesAfterwards()
        {
            Rx R = new Rx().Started();
            using Socket Client = await BeamNet.Connect(R.Endpoint);
            await R.UntilState(BeamListenerState.Pairing);
            BeamListenerStatus End = await R.Listener.StopAsync().WaitAsync(Guard);
            Assert.That(End.State, Is.EqualTo(BeamListenerState.Cancelled));
            Assert.That(R.Listener.TasksRunning, Is.EqualTo(0), "no task of the start ran when its end was published");
            // a late failure (the expiry's timer, a stop, a session's end) changes nothing
            R.Time.Advance(TimeSpan.FromMinutes(11));
            await R.Listener.StopAsync().WaitAsync(Guard);
            Assert.That(R.Status.State, Is.EqualTo(BeamListenerState.Cancelled));
            Assert.That(R.Status.Result!.Problem, Is.EqualTo(BeamProblem.Cancelled));
            Assert.That(R.Time.ActiveTimers, Is.EqualTo(0), "no timer is left");
            await R.DisposeAsync();
        }

        [Test]
        public async Task TheStatus_AndItsText_HoldNoCode_KeyOrPeerAddress()
        {
            await using Rx R = new Rx().Started();
            string Code = R.Code;
            using Socket Client = await BeamNet.Connect(R.Endpoint);
            await R.UntilState(BeamListenerState.Pairing);
            BeamListenerStatus S = R.Status;
            string Text = S.ToString() + string.Join(",", typeof(BeamListenerStatus).GetProperties(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Select(P => P.GetValue(S) is System.Collections.IEnumerable E and not string ? string.Join(";", E.Cast<object>()) : P.GetValue(S)?.ToString()));
            Assert.That(Text, Does.Not.Contain(Code).And.Not.Contain(Code.Replace("-", "")));
            // the peer's own port appears nowhere
            Assert.That(Text, Does.Not.Contain(Client.LocalEndPoint!.ToString()));
            Assert.That(Code, Does.Match("^[A-Z2-9]{4}-[A-Z2-9]{4}-[A-Z2-9]{4}$"));
        }
    }
}
