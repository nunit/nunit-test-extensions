// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System.IO;
using System.Text;
using System.Xml;
using NUnit.Engine.Extensibility;
using NUnit.Extensibility;

namespace NUnit.TestExtensions
{
    /// <summary>
    /// Writes a small, fixed-format text summary of a test run, so tests of a
    /// runner can tell that a result writer extension was installed and called,
    /// and check the file it wrote. Ask for it with <c>--result=out.txt;format=test</c>.
    /// The file has a header line, a line for the run, then a line for each
    /// test case, in the order they appear in the result:
    /// <code>
    /// TestResultWriter
    /// test-run Failed total=3 passed=1 failed=1 warnings=0 inconclusive=0 skipped=1
    /// test-case NUnit.TestExtensions.TestData.Fixture.Passing Passed
    /// </code>
    /// </summary>
    [Extension(ExtensibilityVersion = "4.0.0",
        Description = "Writes a fixed-format text summary of the results, for testing runners")]
    [ExtensionProperty("Format", Format)]
    public class TestResultWriter : IResultWriter
    {
        public const string Format = "test";
        public const string Header = "TestResultWriter";

        // No byte order mark, so the first line reads as the header in any tool.
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        private static readonly string[] Counters =
            { "total", "passed", "failed", "warnings", "inconclusive", "skipped" };

        public void CheckWritability(string outputPath)
        {
            using (new StreamWriter(outputPath, false, Utf8NoBom)) { }
        }

        public void WriteResultFile(XmlNode resultNode, string outputPath)
        {
            using (var writer = new StreamWriter(outputPath, false, Utf8NoBom))
                WriteResultFile(resultNode, writer);
        }

        public void WriteResultFile(XmlNode resultNode, TextWriter writer)
        {
            writer.WriteLine(Header);

            var run = new StringBuilder("test-run ").Append(Attribute(resultNode, "result"));
            foreach (string counter in Counters)
                run.Append(' ').Append(counter).Append('=').Append(Attribute(resultNode, counter));
            writer.WriteLine(run.ToString());

            var testCases = resultNode.SelectNodes("//test-case");
            if (testCases != null)
                foreach (XmlNode testCase in testCases)
                    writer.WriteLine($"test-case {Attribute(testCase, "fullname")} {Attribute(testCase, "result")}");
        }

        private static string Attribute(XmlNode node, string name) =>
            node.Attributes?[name]?.Value ?? string.Empty;
    }
}
