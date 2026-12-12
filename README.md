# nunit-test-extensions

Simple extensions used for testing NUnit.Extensibility itself and packages that make use of it, such as the NUnit console runner and engine. They do nothing useful in a real test run: each one does something small and predictable that a test can check.

Each extension has its own NuGet package, named `NUnit.Extension.Test*`, and its own Chocolatey package, named `nunit-extension-test-*`. They target .NET Framework 4.6.2 and .NET Standard 2.0, and are built against NUnit.Engine.Api 4.

| Extension | Extension point | Packages |
|---|---|---|
| Test Event Listener | `ITestEventListener` | `NUnit.Extension.TestEventListener`, `nunit-extension-test-event-listener` |
| Test Result Writer | `IResultWriter` | `NUnit.Extension.TestResultWriter`, `nunit-extension-test-result-writer` |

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

## Building

The build uses [NUnit.Cake.Recipe](https://github.com/nunit/NUnit.Cake.Recipe). `build.ps1 --target=Package` builds, runs the unit tests, then builds each package, checks its contents and runs its package tests with the NUnit console runner. Building the Chocolatey packages needs `choco.exe`.
