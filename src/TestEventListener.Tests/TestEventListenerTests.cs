// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Extensibility;
using NUnit.Framework;

namespace NUnit.TestExtensions
{
    public class TestEventListenerTests
    {
        [TestCase("<start-run count=\"3\" />",
            "TestEventListener: start-run")]
        [TestCase("<start-suite id=\"0-1\" name=\"Fixture\" fullname=\"NS.Fixture\" />",
            "TestEventListener: start-suite NS.Fixture")]
        [TestCase("<start-test id=\"0-2\" name=\"Passing\" fullname=\"NS.Fixture.Passing\" />",
            "TestEventListener: start-test NS.Fixture.Passing")]
        [TestCase("<test-case id=\"0-2\" name=\"Passing\" fullname=\"NS.Fixture.Passing\" result=\"Passed\" />",
            "TestEventListener: test-case NS.Fixture.Passing Passed")]
        [TestCase("<test-suite id=\"0-1\" name=\"Fixture\" fullname=\"NS.Fixture\" result=\"Failed\"><failure /></test-suite>",
            "TestEventListener: test-suite NS.Fixture Failed")]
        [TestCase("<test-output stream=\"Out\" testid=\"0-2\" testname=\"NS.Fixture.Passing\"><![CDATA[text]]></test-output>",
            "TestEventListener: test-output NS.Fixture.Passing")]
        [TestCase("<test-run id=\"2\" result=\"Failed\" />",
            "TestEventListener: test-run Failed")]
        [TestCase("not xml",
            "TestEventListener: (not XML)")]
        public void FormatsEvent(string report, string expected)
        {
            Assert.That(TestEventListener.FormatEvent(report), Is.EqualTo(expected));
        }

        [Test]
        public void WritesOneLinePerEvent()
        {
            var writer = new StringWriter();
            var listener = new TestEventListener(writer);

            listener.OnTestEvent("<start-run count=\"1\" />");
            listener.OnTestEvent("<test-run result=\"Passed\" />");

            Assert.That(Lines(writer), Is.EqualTo(new[] {
                "TestEventListener: start-run",
                "TestEventListener: test-run Passed" }));
        }

        [Test]
        public void WritesToConsoleByDefault()
        {
            var writer = new StringWriter();
            var saved = Console.Out;
            try
            {
                var listener = new TestEventListener();
                // Redirected after construction: the listener must still use it.
                Console.SetOut(writer);
                listener.OnTestEvent("<start-run count=\"1\" />");
            }
            finally
            {
                Console.SetOut(saved);
            }

            Assert.That(Lines(writer), Is.EqualTo(new[] { "TestEventListener: start-run" }));
        }

        [Test]
        public void KeepsLinesWholeWhenEventsArriveOnManyThreads()
        {
            var writer = new StringWriter();
            var listener = new TestEventListener(writer);

            Parallel.For(0, 200, i =>
                listener.OnTestEvent($"<start-test fullname=\"NS.Fixture.Test{i}\" />"));

            Assert.That(Lines(writer), Is.EquivalentTo(
                Enumerable.Range(0, 200).Select(i => $"TestEventListener: start-test NS.Fixture.Test{i}")));
        }

        [Test]
        public void IsAnExtensionDisabledByDefault()
        {
            var attr = typeof(TestEventListener).GetCustomAttribute<ExtensionAttribute>();

            Assert.That(attr, Is.Not.Null);
            Assert.That(attr!.Enabled, Is.False);
        }

        private static string[] Lines(StringWriter writer) =>
            writer.ToString().Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries);
    }
}
