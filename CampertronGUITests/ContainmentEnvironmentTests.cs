namespace CampertronGUITests
{
    // TD-76 (D153): the GUI suite's test process is a child of the build and test commands, and inside
    // .github/test-network/run-contained.sh (CAMPERTRON_TEST_CONTAINED=1) it inherits Avalonia's build telemetry opt-out, .NET's
    // telemetry opt-out and the SDK's periodic vulnerability check and workload-update check off, exactly as the containment
    // sets them (the literal values: "true", not "1", for the SDK's). Where CI requires the containment (CAMPERTRON_REQUIRE_CONTAINMENT=1) a run
    // outside it fails here; elsewhere it says so.
    public class ContainmentEnvironmentTests
    {
        [Test]
        public void InsideTheContainment_TheGuiSuiteInheritsTheOptOuts()
        {
            if (Environment.GetEnvironmentVariable("CAMPERTRON_TEST_CONTAINED") != "1")
            {
                if (Environment.GetEnvironmentVariable("CAMPERTRON_REQUIRE_CONTAINMENT") == "1")
                {
                    Assert.Fail("CI requires the containment (CAMPERTRON_REQUIRE_CONTAINMENT=1), and this run is outside .github/test-network/run-contained.sh (TD-75).");
                }
                Assert.Ignore("Not run inside .github/test-network/run-contained.sh: the local procedure's containment sets the opt-outs (TD-76).");
            }
            Assert.That(Environment.GetEnvironmentVariable("AVALONIA_TELEMETRY_OPTOUT"), Is.EqualTo("1"));
            Assert.That(Environment.GetEnvironmentVariable("DOTNET_CLI_TELEMETRY_OPTOUT"), Is.EqualTo("1"));
            Assert.That(Environment.GetEnvironmentVariable("DOTNET_SDK_VULNERABILITY_CHECK_DISABLE"), Is.EqualTo("true"));
            Assert.That(Environment.GetEnvironmentVariable("DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE"), Is.EqualTo("true"));
        }
    }
}
