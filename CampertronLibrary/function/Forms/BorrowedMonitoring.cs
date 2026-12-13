namespace CampertronLibrary.function.Forms
{
    // A host's monitoring controller, lent to the web UI that host runs in its own process (v0.7.0's PR B, D195 M3;
    // CampertronWeb's WebInterfaceHost). One monitoring for the application, shown and controlled by both interfaces: the
    // controller stays its owner's (the desktop GUI's DesktopMonitoring), which alone starts it with itself (it never
    // does, D115), shuts it down and makes its words; the web UI that borrows it never starts it with its own start, never
    // shuts it down with its own stop and says its states in its own words (MonitoringControlStart.LinesFor). Opaque
    // outside Campertron's own projects: the embedding application hands it on and reads nothing of it.
    public sealed class BorrowedMonitoring
    {
        internal MonitoringController Controller { get; }

        internal BorrowedMonitoring(MonitoringController Controller)
        {
            this.Controller = Controller ?? throw new ArgumentNullException(nameof(Controller));
        }
    }
}
