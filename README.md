# nunit-test-extensions

Simple extensions used for testing NUnit.Extensibility itself and packages that make use of it, such as the NUnit console runner and engine. They do nothing useful in a real test run: each one does something small and predictable that a test can check.

Each extension has its own NuGet package, named `NUnit.Extension.Test*`, and its own Chocolatey package, named `nunit-extension-test-*`. They target .NET Framework 4.6.2 and .NET Standard 2.0, and are built against NUnit.Engine.Api 4.

The packages are published only to the [NUnit MyGet feed](https://www.myget.org/gallery/nunit), never to nuget.org or chocolatey.org: they exist for the package tests of nunit-console and the engine, and on a public feed they would look like real extensions. nunit-console uses a fixed version, pinned on MyGet so it isn't deleted.

| Extension | Extension point | Packages |
|---|---|---|
| Test Event Listener | `ITestEventListener` | `NUnit.Extension.TestEventListener`, `nunit-extension-test-event-listener` |
| Test Result Writer | `IResultWriter` | `NUnit.Extension.TestResultWriter`, `nunit-extension-test-result-writer` |
| Test Project Loader | `IProjectLoader` | `NUnit.Extension.TestProjectLoader`, `nunit-extension-test-project-loader` |
| Test Service | `IService` | `NUnit.Extension.TestService`, `nunit-extension-test-service` |

## Test Event Listener

Writes one line to the console for each test event: a prefix, the event's element name, then the test's full name and its result, when the event has them.

```
TestEventListener: start-test NUnit.TestExtensions.TestData.Fixture.Passing
TestEventListener: test-case NUnit.TestExtensions.TestData.Fixture.Passing Passed
```

It is disabled by default, so installing it changes nothing. Enable it for a run with

```
nunit4-console mytests.dll --enable NUnit.TestExtensions.TestEventListener
```

## Test Result Writer

Writes a small, fixed-format text summary of the run: a header line, a line for the run with its result and counts, then a line for each test case with its full name and result, in the order they appear in the result.

```
TestResultWriter
test-run Failed total=3 passed=1 failed=1 warnings=0 inconclusive=0 skipped=1
test-case NUnit.TestExtensions.TestData.Fixture.Passing Passed
```

The file is UTF-8 without a byte order mark. Ask for it with

```
nunit4-console mytests.dll --result=TestSummary.txt;format=test
```

## Test Project Loader

Loads `.testproject` files: a text file with one assembly path per line, relative to the project. A line `[name]` starts a configuration, and blank lines and lines starting with `#` are ignored.

```
[Net462]
net462/mytests.dll
[Net80]
net8.0/mytests.dll
```

Assemblies before the first `[name]` line, or in a file with none, belong to a configuration named `Default`. The first configuration is the active one. Loading a project writes a line to the console:

```
TestProjectLoader: load mytests.testproject
```

Run a project, and pick a configuration other than the active one, with

```
nunit4-console mytests.testproject --config=Net80
```

## Test Service

An engine service that only records being started and stopped, writing a line to the console each time:

```
TestService: start
TestService: stop
```

The engine declares the `/NUnit/Engine/Services` extension point but doesn't start service extensions yet, so for now a test can only check that the service is installed, for instance with `--list-extensions`. It is a placeholder for when services become replaceable.

## Building

The build uses [NUnit.Cake.Recipe](https://github.com/nunit/NUnit.Cake.Recipe). `build.ps1 --target=Package` builds, runs the unit tests, then builds each package, checks its contents and runs its package tests with the NUnit console runner. Building the Chocolatey packages needs `choco.exe`.
