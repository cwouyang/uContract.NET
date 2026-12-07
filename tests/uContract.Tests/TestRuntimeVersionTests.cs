using System.Globalization;
using System.Runtime.Versioning;

namespace uContract.Tests;

// Several tests are gated on the runtime version. If a test assembly ran on a runtime of another major version than the
// framework it was built for (for example net8.0 rolled forward to the .NET 10 runtime), the gated tests would run
// against the wrong runtime and the step would still pass. This test fails in that case.
//
// The expected major comes from the assembly's own TargetFrameworkAttribute, not from AppContext.TargetFrameworkName:
// under dotnet test the latter reports the test host's framework, not the test assembly's.
public class TestRuntimeVersionTests
{
    private const string FrameworkNamePrefix = ".NETCoreApp,Version=v";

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

        if (frameworkName is null || !frameworkName.StartsWith(FrameworkNamePrefix, StringComparison.Ordinal))
        {
            return null;
        }

        string version = frameworkName[FrameworkNamePrefix.Length..];
        string major = version.Split('.')[0];
        return int.TryParse(major, NumberStyles.None, CultureInfo.InvariantCulture, out int result) ? result : null;
    }
}
