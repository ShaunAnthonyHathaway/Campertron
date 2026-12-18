namespace CampertronUnitTests.function.Base
{
    // The Windows CI job's proof that its filter applied (ci.yml, windows-settings-files; record §IE). No entry of the job's
    // filter selects this class (windows-test-summary.py checks it), so it runs there only when the filter did not apply and
    // the whole assembly ran: NUnit's adapter does so above its AssemblySelectLimit and still reports only the selected tests
    // (CI #632, record §HY). The job names a file in CAMPERTRON_OUTSIDE_SELECTION_MARK; the first test writes it, and the job's
    // summary fails when it exists. Anywhere else the variable is not set and the test does nothing.
    [TestFixture]
    public class OutsideTheWindowsSelectionTests
    {
        internal const string MarkVariable = "CAMPERTRON_OUTSIDE_SELECTION_MARK";
        internal const string MarkText = "A test outside the Windows job's selection ran: the filter did not apply.\n";

        [Test]
        public void WhenItRuns_ItLeavesTheMarkTheWindowsJobNames_AndElsewhereNothing()
        {
            LeaveTheMark(Environment.GetEnvironmentVariable(MarkVariable));
        }

        // the mark itself, without the process's variable: written where named, nothing where none is
        [Test]
        public void TheMark_IsWrittenWhereItIsNamed_AndNowhereWhenNoneIs()
        {
            string Folder = Path.Join(Path.GetTempPath(), "CampertronOutsideMark-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Folder);
            try
            {
                string Mark = Path.Join(Folder, "outside-selection.mark");
                LeaveTheMark(null);
                LeaveTheMark("");
                Assert.That(Directory.GetFileSystemEntries(Folder), Is.Empty);
                LeaveTheMark(Mark);
                Assert.That(File.ReadAllText(Mark), Is.EqualTo(MarkText));
                Assert.That(Directory.GetFileSystemEntries(Folder), Is.EqualTo(new[] { Mark }));
            }
            finally
            {
                Directory.Delete(Folder, true);
            }
        }

        private static void LeaveTheMark(string? Mark)
        {
            if (string.IsNullOrEmpty(Mark))
            {
                return;
            }
            File.WriteAllText(Mark, MarkText);
        }
    }
}
