using System.Runtime.Versioning;

namespace uContract.Tests;

// Several tests are gated on the runtime version. If a test assembly ran on a runtime of another major version than the
// framework it was built for (for example net8.0 rolled forward to the .NET 10 runtime), the gated tests would run
// against the wrong runtime and the step would still pass. This test fails in that case.
//
// The expected major comes from the assembly's own TargetFrameworkAttribute, not from AppContext.TargetFrameworkName:
// under dotnet test the latter reports the test host's framework, not the test assembly's.
//
// No CI step exercises this guard any more. To see it fire, run
// `DOTNET_ROLL_FORWARD=LatestMajor dotnet test -f net8.0` on a machine with a newer runtime installed.
public class TestRuntimeVersionTests
{
    private const string DotNetCoreIdentifier = ".NETCoreApp";

    [Fact]
    public void TheSuite_WhenRunningOnARuntime_RunsOnTheMajorVersionItWasBuiltFor()
    {
        int? expected = BuiltForMajor(typeof(TestRuntimeVersionTests).Assembly);

        Assert.True(expected.HasValue, "The framework the test assembly was built for could not be determined.");
        Assert.Equal(expected.Value, Environment.Version.Major);
    }

    private static int? BuiltForMajor(System.Reflection.Assembly assembly)
    {
        string? frameworkName = assembly
            .GetCustomAttributes(typeof(TargetFrameworkAttribute), inherit: false)
            .Cast<TargetFrameworkAttribute>()
            .Select(attribute => attribute.FrameworkName)
            .FirstOrDefault();

        if (frameworkName is null)
        {
            return null;
        }

        try
        {
            var framework = new FrameworkName(frameworkName);
            return string.Equals(framework.Identifier, DotNetCoreIdentifier, StringComparison.Ordinal)
                ? framework.Version.Major
                : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
