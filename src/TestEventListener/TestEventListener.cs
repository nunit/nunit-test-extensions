// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.IO;
using System.Text;
using System.Xml;
using NUnit.Engine;
using NUnit.Extensibility;

namespace NUnit.TestExtensions
{
    /// <summary>
    /// Writes one line to the console for each test event, so tests of a runner
    /// can tell that a listener extension was installed, enabled and called.
    /// Each line is the prefix, the event's element name, then the test's full
    /// name and its result, when the event has them:
    /// <code>TestEventListener: test-case NUnit.TestExtensions.TestData.Fixture.Passing Passed</code>
    /// The extension is disabled by default. Enable it with
    /// <c>--enable NUnit.TestExtensions.TestEventListener</c>.
    /// </summary>
    [Extension(Enabled = false, ExtensibilityVersion = "4.0.0",
        Description = "Writes a line to the console for each test event, for testing runners")]
    public class TestEventListener : ITestEventListener
    {
        public const string Prefix = "TestEventListener:";

        private readonly TextWriter? _writer;
        private readonly object _lock = new object();

        public TestEventListener() { }

        // Used by the unit tests to capture the output.
        internal TestEventListener(TextWriter writer)
        {
            _writer = writer;
        }

        public void OnTestEvent(string report)
        {
            string line = FormatEvent(report);

            // Events may arrive from more than one thread. Console.Out is read
            // here rather than in the constructor, so redirection still applies.
            lock (_lock)
                (_writer ?? Console.Out).WriteLine(line);
        }

        internal static string FormatEvent(string report)
        {
            XmlElement? element;
            try
            {
                var doc = new XmlDocument();
                doc.LoadXml(report);
                element = doc.DocumentElement;
            }
            catch (XmlException)
            {
                element = null;
            }

            if (element is null)
                return $"{Prefix} (not XML)";

            var line = new StringBuilder(Prefix).Append(' ').Append(element.Name);

            // Test events carry the full name; output and message events carry testname.
            string name = element.GetAttribute("fullname");
            if (name.Length == 0)
                name = element.GetAttribute("testname");
            if (name.Length > 0)
                line.Append(' ').Append(name);

            string result = element.GetAttribute("result");
            if (result.Length > 0)
                line.Append(' ').Append(result);

            return line.ToString();
        }
    }
}
