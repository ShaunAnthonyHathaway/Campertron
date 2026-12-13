using System.Globalization;
using Avalonia;
using Avalonia.Headless;
using Campertron;
using Campertron.ViewModels;
using CampertronWeb;
using ReactiveUI.Avalonia.Reactive;

namespace CampertronGUITests
{
    // This test assembly's own entry point (v0.7.0's PR C, D197): the test host never calls it (it loads the assembly and runs the
    // tests); WebInterfaceSigtermTests runs the assembly as a process of its own with the probe's argument. That process is the desktop
    // GUI as Program.Main runs it (Program.Run: the classic desktop lifetime, then the web interface's and the monitoring's stops and the
    // other waits), on the headless platform instead of a display, with the folders the test prepared (never a user's: the test gives
    // XDG_DATA_HOME too), the automatic restart and a browser forbidden. Once its startup is ready it starts its web interface on the
    // port given and says "RUNNING <port>" on standard output; nothing else is printed but its end.
    public static class SigtermProbe
    {
        internal const string Argument = "--web-interface-sigterm-probe";

        public static int Main(string[] Args)
        {
            if (Args.Length == 3 && Args[0] == Argument && int.TryParse(Args[2], NumberStyles.None, CultureInfo.InvariantCulture, out int Port))
            {
                return Run(Args[1], Port);
            }
            Console.Error.WriteLine("This is a test assembly: its tests run in a test host.");
            return 2;
        }

        private static int Run(string Root, int Port)
        {
            AutomaticRestart.StartForbidden = true;
            DesktopWebHost.LaunchForbidden = true;
            string Config = Path.Join(Root, "CampertronConfig");
            string Cache = Path.Join(Root, "CampertronCache");
            App.MainViewModelFactory = () =>
            {
                var ViewModel = new MainWindowViewModel(() => new CampertronInternalConfig { ConfigPath = Config, CachePath = Cache }, null, null,
                    WebSeams: new DesktopWebHostSeams { OpenBrowser = _ => Task.FromResult(true) });
                ViewModel.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(MainWindowViewModel.State) && ViewModel.State == StartupState.Ready)
                    {
                        StartWebInterface(ViewModel, Port);
                    }
                };
                return ViewModel;
            };
            AppBuilder Builder = AppBuilder.Configure<App>()
                .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = true })
                .UseReactiveUI(_ => { });
            int Code = Program.Run(Builder, Array.Empty<string>());
            Console.WriteLine("ENDED " + Code.ToString(CultureInfo.InvariantCulture));
            return Code;
        }

        private static void StartWebInterface(MainWindowViewModel ViewModel, int Port)
        {
            WebInterfaceViewModel Card = ViewModel.SystemSettings.WebInterface!;
            bool Said = false;
            Card.PropertyChanged += (_, e) =>
            {
                if (Said || e.PropertyName != nameof(WebInterfaceViewModel.State) || !(Card.State is WebInterfaceState.Running or WebInterfaceState.Failed))
                {
                    return;
                }
                Said = true;
                Console.WriteLine(Card.State == WebInterfaceState.Running ? "RUNNING " + Port.ToString(CultureInfo.InvariantCulture) : "FAILED");
                Console.Out.Flush();
            };
            Card.PortText = Port.ToString(CultureInfo.InvariantCulture);
            Card.Start();
        }
    }
}
