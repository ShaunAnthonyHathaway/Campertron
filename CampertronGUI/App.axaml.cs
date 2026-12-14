using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Campertron.ViewModels;
using Campertron.Views;
using System;
using System.Threading.Tasks;

namespace Campertron
{
    public partial class App : Application
    {
        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);
        }

        // The main window's view model, which owns the startup preparation (R8).
        internal MainWindowViewModel? MainViewModel { get; private set; }

        // Settings > System (decision D50): the theme this application started with and the store it is saved in.
        internal SystemSettingsViewModel? SystemSettings { get; private set; }

        // The handoff of the automatic restart that started this process (decision D62), claimed and validated by
        // Program.Main before the application was built; null for every ordinary start.
        internal static RestartHandoff? Arrival { get; set; }

        // Tests only (v0.7.0's PR C, the GUI tests' SIGTERM probe, which runs Program.Run in a process of its own on the headless
        // platform): the main window's view model with the probe's folders and seams. Null in every ordinary start
        internal static Func<MainWindowViewModel>? MainViewModelFactory { get; set; }

        public override void OnFrameworkInitializationCompleted()
        {
            // The saved theme applies before the window is created, so the first frame already has it (System when there
            // is none or it can't be used). It is the GUI's own preference: no settings file is read for it.
            PrepareTheme(ThemePreferenceStore.ForCurrentUser());
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                MainViewModel = MainViewModelFactory?.Invoke() ?? new MainWindowViewModel { Arrival = Arrival };
                var Window = new MainWindow
                {
                    DataContext = MainViewModel,
                };
                // D62: a restarted process's window takes the old one's place and size before it is shown
                if (Arrival?.Window is RestartWindow Stored)
                {
                    Window.ApplyRestartPlacement(Stored);
                }
                desktop.MainWindow = Window;
            }

            base.OnFrameworkInitializationCompleted();
        }

        // Reads the theme preference from the store, applies it to this application (System: Avalonia's Default variant,
        // which follows the operating system) and keeps the System tab's view model. Tests pass a store of their own.
        internal SystemSettingsViewModel PrepareTheme(ThemePreferenceStore Store)
        {
            ThemeLoad Loaded = Store.Load();
            AppTheme.Apply(this, Loaded.Choice);
            SystemSettings = SystemSettingsViewModel.ForApplication(this, Store, Loaded);
            return SystemSettings;
        }

        // After the window has closed: lets a preparation that was still running (Load.GetConfig: extraction, repair or
        // refresh, none of which can be interrupted) finish before the process exits. The task never faults.
        internal void WaitForPendingPreparation()
        {
            MainViewModel?.PendingPreparation.Wait();
        }

        // How long the process waits, after the window has closed, for a search the close canceled (GS2). Cancellation is
        // observed well within a second; the search's thread is a background thread, so the process ends after this
        // wait even if the search has not.
        internal static readonly TimeSpan SearchShutdownWait = TimeSpan.FromSeconds(10);

        // After the window has closed: lets a canceled search stop at its next checkpoint (for example between two
        // campsites of a campground's details, so no cache file is left looking complete) within a bounded time. The UI
        // thread is not involved: the search posts its end to the dispatcher and never waits for it.
        // After the window has closed (V011-1, decision D61): waits for a refresh of the campground data until it has stopped
        // at a checkpoint (the close canceled it) or, past the cache step, finished its installation, check and timestamp;
        // a refresh is never ended in the middle of its installation. No time limit is imposed: from a checkpoint the wait is
        // the current step's own (a ZIP entry, a RIDB file, the import's transaction), and after it the installation's (its
        // busy timeout is 30 seconds). The UI thread is not involved. Returns the result when the window did not show it
        // (the refresh ended after the close), otherwise null. The task never faults.
        internal RidbRefreshResult? WaitForPendingRefresh()
        {
            MainWindowViewModel? Main = MainViewModel;
            if (Main == null)
            {
                return null;
            }
            RidbRefreshResult? Result = Main.PendingRefresh.GetAwaiter().GetResult();
            CampgroundDataViewModel? Card = Main.SystemSettings.CampgroundData;
            return Result == null || (Card != null && Card.WasShown(Result)) ? null : Result;
        }

        // A refresh that ended after the window closed and did not succeed, in one line on standard error (the window can't
        // show it any more): the card's own words, no path or exception message. A cancel by the close is not reported.
        internal static void ReportRefreshAfterClose(RidbRefreshResult? Result, System.IO.TextWriter Error)
        {
            if (Result == null || Result.Succeeded || Result.Outcome == RidbRefreshOutcome.Canceled)
            {
                return;
            }
            Error.WriteLine("Campertron: the campground data refresh did not finish after the window closed: " + CampgroundDataViewModel.Describe(Result).Text);
        }

        // How long the process waits, after the window has closed, for the web interface's stop (v0.7.0's PR C, D195 M5) before it says on
        // standard error what it waits for: the hosted web UI's own bounds (Kestrel's five seconds, a transfer's ten) and a margin
        internal static readonly TimeSpan WebShutdownNotice = TimeSpan.FromSeconds(20);

        // After the window has closed (v0.7.0's PR C, D195 M5, D197): the web interface the application hosts is stopped (the window's close
        // began it, MainWindowViewModel.Detach; begun here when it was not) and waited for, before the monitoring's stop: within its own
        // bounds, except that a refresh of the campground data that is installing, or an import being applied, finishes first (ER-05,
        // ER-47), so past WebShutdownNotice the wait goes on and one line on standard error says why. Nothing of it listens after. The UI
        // thread is not involved. True when it stopped within WebShutdownNotice
        internal bool StopWebInterface(System.IO.TextWriter Error) => StopWebInterface(MainViewModel?.WebHost, WebShutdownNotice, Error);

        internal static bool StopWebInterface(DesktopWebHost? Web, TimeSpan Notice, System.IO.TextWriter Error)
        {
            if (Web == null)
            {
                return true;
            }
            Task Stop = Web.BeginShutdown();
            if (Stop.Wait(Notice))
            {
                return true;
            }
            Error.WriteLine(DesktopWebWording.StillStoppingLine);
            Stop.Wait();
            return false;
        }

        // How long the process waits, after the window has closed, for the monitoring's stop (v0.4.0's phase 4): the
        // controller's own bound (MonitoringController.StopWait: a check that is searching ends at its next step, one that is
        // sending finishes its notifications first) and a margin. The monitoring's thread is a background thread, so nothing of
        // it outlives the process.
        internal static readonly TimeSpan MonitoringShutdownWait = CampertronLibrary.function.Forms.MonitoringController.StopWait + TimeSpan.FromSeconds(5);

        // After the window has closed (v0.4.0's phase 4, D115): the application's monitoring is stopped (the window's close
        // began it, MainWindowViewModel.Detach; begun here when it was not) and waited for within MonitoringShutdownWait. The
        // UI thread is not involved. True when it has stopped in time.
        internal bool StopMonitoring(TimeSpan Timeout)
        {
            DesktopMonitoring? Monitoring = MainViewModel?.Monitoring;
            if (Monitoring == null)
            {
                return true;
            }
            return Monitoring.BeginShutdown().Wait(Timeout);
        }

        // After the window has closed (v0.4.0's phase 18, D138): waits for a step of Settings > System's Export and Import that
        // still runs, above all a package's write or an import's apply, which can't be cancelled and end written and read back,
        // or applied or rolled back (v0.4.0-settings-transfer.md §Cancellation boundary); its other steps (a read, a passphrase's
        // check, a preview) write nothing and end in a moment. No time limit: the step's own operations are bounded. The UI thread
        // is not involved. The task never faults.
        internal void WaitForPendingTransfer()
        {
            MainViewModel?.PendingTransfer.Wait();
        }

        internal bool WaitForPendingSearch(TimeSpan Timeout)
        {
            Task? Search = MainViewModel?.PendingSearch;
            if (Search == null)
            {
                return true;
            }
            try
            {
                return Search.Wait(Timeout);
            }
            catch (AggregateException)
            {
                return true;
            }
        }
    }
}
