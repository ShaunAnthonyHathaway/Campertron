using CampertronLibrary.function.Interactive.Campgrounds;
using CampertronLibrary.function.Transfer.Beam.Flow;

namespace CampertronLibrary.function.Interactive.Transfer
{
    // What the console's Export and Import uses (tests only change them): this console's own facts an apply asks for before its
    // lock (TransferApplyHost), how often the console looks at the keys while a step that can't be cancelled runs, the signals
    // that ask the process to stop meanwhile, and a moment at the start of such a step on its own thread (the tests hold it).
    //  - Unsaved changes: every editor of this console (Notifications, Settings, Searches, the guided setup's steps) is a screen
    //    the user leaves before the main menu shows again, and leaving one keeps nothing that was not saved (ER-45), so while
    //    Export and Import runs no editor of this process holds an unsaved change.
    //  - A refresh: this console's refresh of the campground data runs only inside Campgrounds, which the console waits for
    //    (InteractiveCampgroundRefresh), so none runs while Export and Import does.
    //  - The monitoring: this console's own (InteractiveSession.Monitoring), starting while its controller starts or restarts
    //    it (a start reads the settings files at that moment); a running, stopped or held monitoring is no reason.
    internal sealed class InteractiveTransferSeams
    {
        internal Func<bool> HasUnsavedChanges { get; init; } = () => false;
        internal Func<bool> IsRefreshing { get; init; } = () => false;
        internal Func<InteractiveSession, bool> IsMonitoringStarting { get; init; } = InteractiveTransfer.MonitoringStarting;
        internal TimeSpan PollInterval { get; init; } = TimeSpan.FromMilliseconds(100);
        internal Func<Action, IDisposable> WhenAskedToStop { get; init; } = InteractiveCampgroundRefresh.RegisterStopSignals;
        internal Action<string> Begin { get; init; } = Name => { };
        // since v0.4.0's phase 22 (D150): this console's Beam (its one activity, the clock and this computer's addresses), made at
        // its first use and disposed at the console's every end (InteractiveSession.EndBeam). Null, the console's own: since
        // v0.6.1 (D188) the session makes it and tells it whether Campertron runs in its container (InteractiveSession.BeamFor:
        // Load.InContainer's word, the one the folders follow); this adapter and Beam ask nothing themselves. A test gives its own
        internal Func<BeamApplication>? NewBeam { get; init; }
    }

    // A step of Export and Import that can't be cancelled once it began (v0.4.0's phase 17, D136; v0.4.0-settings-transfer.md
    // §Cancellation boundary): the package's encryption and write, a passphrase's check, an import's apply. It runs on a thread
    // of its own that the console always waits for, as the refresh and a search of Results run (ER-45), so nothing is left half
    // done by the console: while it runs the keys are read as they are typed (Ctrl+C a key, never ending the process) and Esc
    // or Ctrl+C is answered with the step's own sentence that it can't be cancelled now; the end of the input, a terminal that
    // is gone, and SIGTERM and SIGHUP are answered once it has ended (the console then ends). No question is asked and no
    // screen is cleared while it runs; its result is the caller's to say.
    internal static class InteractiveTransferOperation
    {
        internal static T Run<T>(InteractivePrompts Prompts, InteractiveTransferSeams Seams, string Name, string Running, string Still, Func<T> Work, out InteractiveStep After)
        {
            var Writer = new OperationLines(Prompts);
            int StopAsked = 0;
            bool InputEnded = false;
            Writer.Say(Running);
            Task<T> Step;
            using (Prompts.Terminal.ReadKeysAsTheyAreTyped())
            using (Seams.WhenAskedToStop(() => Interlocked.Exchange(ref StopAsked, 1)))
            {
                Step = Task.Factory.StartNew(() =>
                {
                    Seams.Begin(Name);
                    return Work();
                }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
                bool SaidStop = false;
                bool SaidStill = false;
                while (!Step.Wait(Seams.PollInterval))
                {
                    if (Volatile.Read(ref StopAsked) != 0 && !SaidStop)
                    {
                        SaidStop = true;
                        Writer.Say(InteractiveTransferWording.AskedToStopDuring);
                    }
                    while (!InputEnded && Prompts.Terminal.NextKeyTyped() is TerminalInputKind Key)
                    {
                        if (Key == TerminalInputKind.EndOfInput)
                        {
                            InputEnded = true;
                            Writer.Say(InteractiveTransferWording.InputEndedDuring);
                        }
                        else if ((Key == TerminalInputKind.Escape || Key == TerminalInputKind.Interrupt) && !SaidStill)
                        {
                            SaidStill = true;
                            Writer.Say(Still);
                        }
                    }
                }
            }
            After = InputEnded || Writer.TerminalGone ? InteractiveStep.EndOfInput : Volatile.Read(ref StopAsked) != 0 ? InteractiveStep.Stopped : InteractiveStep.Done;
            //the step's own exception, not a wrapper of it (the main menu says its kind)
            return Step.GetAwaiter().GetResult();
        }

        // lines while a step runs: a terminal that is gone (a write's IOException) is remembered, and nothing more is written to it
        private sealed class OperationLines
        {
            private readonly InteractivePrompts Prompts;
            internal OperationLines(InteractivePrompts Prompts) => this.Prompts = Prompts;
            internal bool TerminalGone { get; private set; }
            internal void Say(string Text)
            {
                if (TerminalGone)
                {
                    return;
                }
                try
                {
                    Prompts.Say(Text);
                }
                catch (IOException)
                {
                    TerminalGone = true;
                }
            }
        }
    }
}
