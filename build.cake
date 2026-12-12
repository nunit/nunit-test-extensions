#tool nuget:?package=NUnit.ConsoleRunner&version=4.0.0-beta.5

// Load the recipe
#load nuget:?package=NUnit.Cake.Recipe&version=2.0.0-beta.6
// Comment out above line and uncomment below for local tests of recipe changes
//#load ../NUnit.Cake.Recipe/recipe/*.cake

static readonly ExtensionSpecifier[] AGENTS = [
    new("NUnit.Extension.Net462PluggableAgent", "nunit-extension-net462-pluggable-agent", "4.1.2"),
    new("NUnit.Extension.Net80PluggableAgent", "nunit-extension-net80-pluggable-agent", "4.1.3") ];

// The standard console runs every package test. The .NET console (NUnit4DotNetRunner)
// is left out until nunit/NUnit.Cake.Recipe#142 is fixed.
static readonly IPackageTestRunner[] StandardRunners = [
    new NUnitConsoleRunner("NUnit.ConsoleRunner", "4.0.0-beta.5") { Dependencies = AGENTS } ];

BuildSettings.Initialize(
    Context,
    "NUnit Test Extensions",
    "nunit-test-extensions",
    solutionFile: "nunit-test-extensions.sln",
    unitTestRunner: new NUnitLiteRunner(),
    unitTests: "**/*.tests.exe");

// Every package test runs test-assembly.dll, from src/test-assembly, whose
// three tests pass, fail and are ignored.
static ExpectedResult TestAssemblyResult(string runtime) => new ExpectedResult("Failed")
{
    Total = 3, Passed = 1, Failed = 1, Warnings = 0, Inconclusive = 0, Skipped = 1,
    Assemblies = [ new ExpectedAssemblyResult("test-assembly.dll", runtime) ]
};

const string FIXTURE = "NUnit.TestExtensions.TestData.Fixture";

//////////////////////////////////////////////////////////////////////
// TEST EVENT LISTENER
//////////////////////////////////////////////////////////////////////

const string ENABLE_LISTENER = "--enable NUnit.TestExtensions.TestEventListener";

static OutputCheck[] ListenerOutput => [
    Contains("TestEventListener: start-run", exactly: 1),
    Contains($"TestEventListener: start-test {FIXTURE}.Passing", exactly: 1),
    Contains($"TestEventListener: test-case {FIXTURE}.Passing Passed", exactly: 1),
    Contains($"TestEventListener: test-case {FIXTURE}.Failing Failed", exactly: 1),
    Contains($"TestEventListener: test-case {FIXTURE}.Ignored Skipped", exactly: 1),
    Contains($"TestEventListener: test-suite {FIXTURE} Failed", exactly: 1),
    Contains("TestEventListener: test-run Failed", exactly: 1) ];

PackageTest[] ListenerTests = [
    new PackageTest(1, "TestEventListener_Net462")
    {
        Description = "Listener writes a line for each event of a .NET Framework 4.6.2 run",
        Arguments = $"net462/test-assembly.dll {ENABLE_LISTENER}",
        ExpectedResult = TestAssemblyResult(".NETFramework,Version=v4.6.2"),
        ExpectedOutput = ListenerOutput
    },
    new PackageTest(1, "TestEventListener_Net80")
    {
        Description = "Listener writes a line for each event of a .NET 8.0 run",
        Arguments = $"net8.0/test-assembly.dll {ENABLE_LISTENER}",
        ExpectedResult = TestAssemblyResult(".NETCoreApp,Version=v8.0"),
        ExpectedOutput = ListenerOutput
    },
    new PackageTest(1, "TestEventListener_Disabled")
    {
        Description = "Listener is installed but writes nothing unless enabled",
        Arguments = "net462/test-assembly.dll",
        ExpectedResult = TestAssemblyResult(".NETFramework,Version=v4.6.2"),
        ExpectedOutput = [ DoesNotContain("TestEventListener:") ]
    },
    new PackageTest(1, "TestEventListener_ListExtensions")
    {
        Description = "List Extensions shows the listener",
        Arguments = "--list-extensions",
        ExpectedOutput = [ Contains("nunit-test-event-listener.dll", exactly: 1) ]
    } ];

BuildSettings.Packages.Add(
    new NuGetPackage(
        "NUnit.Extension.TestEventListener",
        source: "nuget/NUnit.Extension.TestEventListener.nuspec",
        checks: [
            HasFiles("LICENSE.txt", "nunit_256.png"),
            HasDirectory("tools/net462").WithFile("nunit-test-event-listener.dll"),
            HasDirectory("tools/netstandard2.0").WithFile("nunit-test-event-listener.dll") ],
        tests: ListenerTests,
        testRunners: StandardRunners));

BuildSettings.Packages.Add(
    new ChocolateyPackage(
        "nunit-extension-test-event-listener",
        source: "choco/nunit-extension-test-event-listener.nuspec",
        checks: [
            HasDirectory("tools").WithFiles("LICENSE.txt", "VERIFICATION.txt"),
            HasDirectory("tools/net462").WithFile("nunit-test-event-listener.dll"),
            HasDirectory("tools/netstandard2.0").WithFile("nunit-test-event-listener.dll") ],
        tests: ListenerTests,
        testRunners: StandardRunners));

//////////////////////////////////////////////////////////////////////
// EXECUTION
//////////////////////////////////////////////////////////////////////

Build.Run();
