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

// Checks a file that a package test wrote, rather than the console output.
// It is used in ExpectedOutput, so the recipe runs it after the test, like the
// output checks. The file is found in the test's result directory, which the
// recipe passes to the console as --work.
public class FileContainsCheck : OutputCheck
{
    private readonly string _path;

    public FileContainsCheck(string path, string expectedText, int exactly) : base(expectedText, exactly: exactly)
    {
        _path = path;
    }

    public override bool Matches(string output)
    {
        if (!System.IO.File.Exists(_path))
        {
            Message = $"   Expected: file {_path} But it was not found";
            return false;
        }

        int found = System.IO.File.ReadAllLines(_path).Count(line => line == _expectedText);
        if (found == _exactly)
            return true;

        Message = $"   Expected: exactly {_exactly} line(s) \"{_expectedText}\" in {_path} But found {found}";
        return false;
    }
}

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
// TEST RESULT WRITER
//////////////////////////////////////////////////////////////////////

const string SUMMARY_FILE = "TestSummary.txt";
const string WRITE_SUMMARY = "--result=TestResult.xml --result=" + SUMMARY_FILE + ";format=test";

// The package tests write to a result directory of each package's own, so the
// file checks are made for each package.
static PackageTest[] ResultWriterTests(string resultDirectory)
{
    OutputCheck[] SummaryFile(string testName)
    {
        string path = $"{resultDirectory}{testName}/{SUMMARY_FILE}";
        return [
            new FileContainsCheck(path, "TestResultWriter", exactly: 1),
            new FileContainsCheck(path, "test-run Failed total=3 passed=1 failed=1 warnings=0 inconclusive=0 skipped=1", exactly: 1),
            new FileContainsCheck(path, $"test-case {FIXTURE}.Passing Passed", exactly: 1),
            new FileContainsCheck(path, $"test-case {FIXTURE}.Failing Failed", exactly: 1),
            new FileContainsCheck(path, $"test-case {FIXTURE}.Ignored Skipped", exactly: 1) ];
    }

    return [
        new PackageTest(1, "TestResultWriter_Net462")
        {
            Description = "Result writer writes the summary of a .NET Framework 4.6.2 run",
            Arguments = $"net462/test-assembly.dll {WRITE_SUMMARY}",
            ExpectedResult = TestAssemblyResult(".NETFramework,Version=v4.6.2"),
            ExpectedOutput = SummaryFile("TestResultWriter_Net462")
        },
        new PackageTest(1, "TestResultWriter_Net80")
        {
            Description = "Result writer writes the summary of a .NET 8.0 run",
            Arguments = $"net8.0/test-assembly.dll {WRITE_SUMMARY}",
            ExpectedResult = TestAssemblyResult(".NETCoreApp,Version=v8.0"),
            ExpectedOutput = SummaryFile("TestResultWriter_Net80")
        },
        new PackageTest(1, "TestResultWriter_ListExtensions")
        {
            Description = "List Extensions shows the result writer",
            Arguments = "--list-extensions",
            ExpectedOutput = [ Contains("nunit-test-result-writer.dll", exactly: 1) ]
        } ];
}

BuildSettings.Packages.Add(
    new NuGetPackage(
        "NUnit.Extension.TestResultWriter",
        source: "nuget/NUnit.Extension.TestResultWriter.nuspec",
        checks: [
            HasFiles("LICENSE.txt", "nunit_256.png"),
            HasDirectory("tools/net462").WithFile("nunit-test-result-writer.dll"),
            HasDirectory("tools/netstandard2.0").WithFile("nunit-test-result-writer.dll") ],
        tests: ResultWriterTests($"{BuildSettings.NuGetResultDirectory}NUnit.Extension.TestResultWriter/"),
        testRunners: StandardRunners));

BuildSettings.Packages.Add(
    new ChocolateyPackage(
        "nunit-extension-test-result-writer",
        source: "choco/nunit-extension-test-result-writer.nuspec",
        checks: [
            HasDirectory("tools").WithFiles("LICENSE.txt", "VERIFICATION.txt"),
            HasDirectory("tools/net462").WithFile("nunit-test-result-writer.dll"),
            HasDirectory("tools/netstandard2.0").WithFile("nunit-test-result-writer.dll") ],
        tests: ResultWriterTests($"{BuildSettings.ChocolateyResultDirectory}nunit-extension-test-result-writer/"),
        testRunners: StandardRunners));

//////////////////////////////////////////////////////////////////////
// TEST PROJECT LOADER
//////////////////////////////////////////////////////////////////////

// src/test-assembly/test-assembly.testproject, copied to the output directory.
// Its first configuration, Net462, is the active one.
const string TEST_PROJECT = "test-assembly.testproject";

PackageTest[] ProjectLoaderTests = [
    new PackageTest(1, "TestProjectLoader_ActiveConfig")
    {
        Description = "Project loader loads the project and the runner runs its active configuration",
        Arguments = TEST_PROJECT,
        ExpectedResult = TestAssemblyResult(".NETFramework,Version=v4.6.2"),
        ExpectedOutput = [ Contains($"TestProjectLoader: load {TEST_PROJECT}", exactly: 1) ]
    },
    new PackageTest(1, "TestProjectLoader_Config")
    {
        Description = "Project loader loads the project and the runner runs the configuration given with --config",
        Arguments = $"{TEST_PROJECT} --config=Net80",
        ExpectedResult = TestAssemblyResult(".NETCoreApp,Version=v8.0"),
        ExpectedOutput = [ Contains($"TestProjectLoader: load {TEST_PROJECT}", exactly: 1) ]
    },
    new PackageTest(1, "TestProjectLoader_ListExtensions")
    {
        Description = "List Extensions shows the project loader",
        Arguments = "--list-extensions",
        ExpectedOutput = [ Contains("nunit-test-project-loader.dll", exactly: 1) ]
    } ];

BuildSettings.Packages.Add(
    new NuGetPackage(
        "NUnit.Extension.TestProjectLoader",
        source: "nuget/NUnit.Extension.TestProjectLoader.nuspec",
        checks: [
            HasFiles("LICENSE.txt", "nunit_256.png"),
            HasDirectory("tools/net462").WithFile("nunit-test-project-loader.dll"),
            HasDirectory("tools/netstandard2.0").WithFile("nunit-test-project-loader.dll") ],
        tests: ProjectLoaderTests,
        testRunners: StandardRunners));

BuildSettings.Packages.Add(
    new ChocolateyPackage(
        "nunit-extension-test-project-loader",
        source: "choco/nunit-extension-test-project-loader.nuspec",
        checks: [
            HasDirectory("tools").WithFiles("LICENSE.txt", "VERIFICATION.txt"),
            HasDirectory("tools/net462").WithFile("nunit-test-project-loader.dll"),
            HasDirectory("tools/netstandard2.0").WithFile("nunit-test-project-loader.dll") ],
        tests: ProjectLoaderTests,
        testRunners: StandardRunners));

//////////////////////////////////////////////////////////////////////
// TEST SERVICE
//////////////////////////////////////////////////////////////////////

// The engine doesn't start service extensions yet (nunit/nunit-console#850),
// so the tests only check that the service is installed and doesn't get in
// the way of a run.
PackageTest[] ServiceTests = [
    new PackageTest(1, "TestService_Run")
    {
        Description = "A run with the service installed gives the usual result",
        Arguments = "net462/test-assembly.dll",
        ExpectedResult = TestAssemblyResult(".NETFramework,Version=v4.6.2")
    },
    new PackageTest(1, "TestService_ListExtensions")
    {
        Description = "List Extensions shows the service",
        Arguments = "--list-extensions",
        ExpectedOutput = [ Contains("nunit-test-service.dll", exactly: 1) ]
    } ];

BuildSettings.Packages.Add(
    new NuGetPackage(
        "NUnit.Extension.TestService",
        source: "nuget/NUnit.Extension.TestService.nuspec",
        checks: [
            HasFiles("LICENSE.txt", "nunit_256.png"),
            HasDirectory("tools/net462").WithFile("nunit-test-service.dll"),
            HasDirectory("tools/netstandard2.0").WithFile("nunit-test-service.dll") ],
        tests: ServiceTests,
        testRunners: StandardRunners));

BuildSettings.Packages.Add(
    new ChocolateyPackage(
        "nunit-extension-test-service",
        source: "choco/nunit-extension-test-service.nuspec",
        checks: [
            HasDirectory("tools").WithFiles("LICENSE.txt", "VERIFICATION.txt"),
            HasDirectory("tools/net462").WithFile("nunit-test-service.dll"),
            HasDirectory("tools/netstandard2.0").WithFile("nunit-test-service.dll") ],
        tests: ServiceTests,
        testRunners: StandardRunners));

//////////////////////////////////////////////////////////////////////
// EXECUTION
//////////////////////////////////////////////////////////////////////

Build.Run();
