using System.Runtime.InteropServices;
using CampertronLibrary.function.Transfer.Beam.SelfTest;

namespace CampertronLibrary.function.Transfer.SelfTest
{
    // CampertronConsole --beam-selftest: the release smoke tests' entry to Beam's self-test (BeamSelfTest; Beam's native
    // validation, TD-73), so that the shipped archives and images run Beam protocol 1 and its loopback TCP on every release
    // target. It is internal release validation, not a Beam command: no help line names it, and it takes nothing: no address,
    // port, code, package, path, settings folder or secret, by argument or environment. Like --transfer-selftest it is only the
    // whole command line, reads and creates no settings, data or file and starts nothing that outlives it: the self-test binds
    // only explicit loopback addresses on ports the system chooses, with synthetic packages and random codes, and closes
    // everything before it returns.
    // Its lines are fixed facts, never a value: the runtime the process runs on (its identifier and architecture), the
    // operating system's architecture, the protocol's version, each check's name with ok, failed or (for IPv6 loopback only)
    // unavailable, and the result. An exception the self-test does not expect gives only its type's name and the result failed.
    // Whether a run was native, compatibility or emulated execution is the release workflow's to say. The exit code is 0 only
    // when every check passed.
    public static class BeamSelfTestCommand
    {
        public const string Argument = "--beam-selftest";

        // true only for exactly one argument, --beam-selftest; any other command line keeps the console's start
        public static bool IsRequest(string[]? Args) => Args != null && Args.Length == 1 && Args[0] == Argument;

        public static int Run(TextWriter Out)
        {
            var Lines = new List<string>();
            bool Passed;
            try
            {
                BeamSelfTest.Report Report = BeamSelfTest.Run();
                List<string> ReportLines = Report.Lines.ToList();
                Lines.Add(ReportLines[0]);
                Lines.Add("beam-selftest os-architecture=" + RuntimeInformation.OSArchitecture);
                Lines.Add("beam-selftest protocol=1");
                Lines.AddRange(ReportLines.Skip(1));
                Passed = Report.Passed;
            }
            catch (Exception ex)
            {
                Lines.Clear();
                Lines.Add("beam-selftest runtime=" + RuntimeInformation.RuntimeIdentifier + " " + RuntimeInformation.ProcessArchitecture);
                Lines.Add("beam-selftest os-architecture=" + RuntimeInformation.OSArchitecture);
                Lines.Add("beam-selftest unexpected-error=" + ex.GetType().FullName);
                Lines.Add("beam-selftest result=failed");
                Passed = false;
            }
            foreach (string Line in Lines)
            {
                Out.WriteLine(Line);
            }
            Out.Flush();
            return Passed ? 0 : 1;
        }
    }
}
