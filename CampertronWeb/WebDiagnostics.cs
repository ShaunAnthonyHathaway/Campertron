namespace CampertronWeb
{
    // A test's view of the web UI's transfer and Beam lifecycle (CI run 461's investigation, D155): fixed points reported as they
    // pass (WebHostSettings.Diagnostics) and probes of what holds what now, which never wait for a lock. Nothing of a value: no
    // code, key, package, path, setting, session or exception. Web mode sets no Diagnostics, so the points cost a null check
    // there and change nothing; the probes are read by the tests only.
    internal enum WebDiagnosticPoint
    {
        StepTaken,
        StepReleased,
        ApplyBegan,
        ApplyEnded,
        TransferShutdownBegan,
        TransferShutdownEnded,
        BeamActivityStarted,
        BeamActivityEnded,
        // a page looked at its session's activity, which was on, and is not written yet (TD-97)
        BeamSeenOn,
        BeamFlowDisposed,
        BeamShutdownBegan,
        BeamShutdownEnded,
        HostStoppingBegan,
        HostStoppingEnded
    }

    // the transfer step's state now; LockFree false: its lock was held at that moment, and nothing else was read
    internal readonly record struct WebTransferProbe(bool LockFree, WebTransferStepKind? Held, bool ShuttingDown);

    // the Beam activity's state now; LockFree false: its lock was held at that moment, and nothing else was read
    internal readonly record struct WebBeamProbe(bool LockFree, bool Made, WebBeamKind? Kind, bool Finished, bool Abandoned, TaskStatus? Completion,
        int EndsUntaken, bool ShuttingDown);
}
