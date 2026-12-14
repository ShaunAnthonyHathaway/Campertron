namespace CampertronLibrary.function.Forms
{
    // A host's monitoring controller, lent to the web UI that host runs in its own process (v0.7.0's PR B, D195 M3;
    // CampertronWeb's WebInterfaceHost). One monitoring for the application, shown and controlled by both interfaces: the
    // controller stays its owner's (the desktop GUI's DesktopMonitoring), which alone starts it with itself (it never
    // does, D115), shuts it down and makes its words; the web UI that borrows it never starts it with its own start, never
    // shuts it down with its own stop and says its states in its own words (MonitoringControlStart.LinesFor). Opaque
    // outside Campertron's own projects: the embedding application hands it on and reads nothing of it.
    // Since v0.7.0's PR C (D197) it also lends the owner's five minutes after a block (Hold), so the application has one hold: a
    // check of the monitoring, or a search of either interface, that recreation.gov blocked holds the searches of both, and
    // HoldBegun tells the owner when a search of the web UI began it (without a hold, as PR B's tests lend it, the web UI keeps one
    // of its own)
    public sealed class BorrowedMonitoring
    {
        internal MonitoringController Controller { get; }
        internal BlockHold? Hold { get; }
        // on the thread of the web UI's search that recreation.gov blocked; it must only post to the owner's UI thread
        internal Action? HoldBegun { get; }

        internal BorrowedMonitoring(MonitoringController Controller, BlockHold? Hold = null, Action? HoldBegun = null)
        {
            this.Controller = Controller ?? throw new ArgumentNullException(nameof(Controller));
            this.Hold = Hold;
            this.HoldBegun = HoldBegun;
        }
    }
}
