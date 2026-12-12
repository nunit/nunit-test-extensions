// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml;
using NUnit.Extensibility;
using NUnit.Framework;

namespace NUnit.TestExtensions
{
    public class TestResultWriterTests
    {
        private const string Result = @"
<test-run id='2' result='Failed' total='3' passed='1' failed='1' warnings='0' inconclusive='0' skipped='1'>
  <test-suite type='Assembly' fullname='test-assembly.dll' result='Failed'>
    <test-suite type='TestFixture' fullname='NS.Fixture' result='Failed'>
      <test-case fullname='NS.Fixture.Passing' result='Passed' />
      <test-case fullname='NS.Fixture.Failing' result='Failed'><failure /></test-case>
      <test-case fullname='NS.Fixture.Ignored' result='Skipped' label='Ignored' />
    </test-suite>
  </test-suite>
</test-run>";

        private static readonly string[] ExpectedLines =
        {
            "TestResultWriter",
            "test-run Failed total=3 passed=1 failed=1 warnings=0 inconclusive=0 skipped=1",
            "test-case NS.Fixture.Passing Passed",
            "test-case NS.Fixture.Failing Failed",
            "test-case NS.Fixture.Ignored Skipped"
        };

        [Test]
        public void WritesSummaryToWriter()
        {
            var writer = new StringWriter();

            new TestResultWriter().WriteResultFile(LoadResult(Result), writer);

            Assert.That(Lines(writer.ToString()), Is.EqualTo(ExpectedLines));
        }

        [Test]
        public void WritesSummaryToFile()
        {
            string path = Path.GetTempFileName();
            try
            {
                new TestResultWriter().WriteResultFile(LoadResult(Result), path);

                Assert.That(File.ReadAllLines(path), Is.EqualTo(ExpectedLines));
                Assert.That(File.ReadAllBytes(path)[0], Is.EqualTo((byte)'T'), "The file starts with a byte order mark");
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Test]
        public void WritesRunLineWithEmptyValuesWhenAttributesAreMissing()
        {
            var writer = new StringWriter();

            new TestResultWriter().WriteResultFile(LoadResult("<test-run />"), writer);

            Assert.That(Lines(writer.ToString()), Is.EqualTo(new[] {
                "TestResultWriter",
                "test-run  total= passed= failed= warnings= inconclusive= skipped=" }));
        }

        [Test]
        public void CheckWritabilityCreatesTheFile()
        {
            string path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                new TestResultWriter().CheckWritability(path);

                Assert.That(File.Exists(path));
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Test]
        public void CheckWritabilityThrowsWhenTheDirectoryDoesNotExist()
        {
            string path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName(), "out.txt");

            Assert.That(() => new TestResultWriter().CheckWritability(path), Throws.InstanceOf<IOException>());
        }

        [Test]
        public void IsAnExtensionForFormatTest()
        {
            var type = typeof(TestResultWriter);

            Assert.That(type.GetCustomAttribute<ExtensionAttribute>(), Is.Not.Null);
            var property = type.GetCustomAttributes<ExtensionPropertyAttribute>().Single();
            Assert.That(property.Name, Is.EqualTo("Format"));
            Assert.That(property.Value, Is.EqualTo("test"));
        }

        private static XmlNode LoadResult(string xml)
        {
            var doc = new XmlDocument();
            doc.LoadXml(xml);
            return doc.DocumentElement!;
        }

        private static string[] Lines(string text) =>
            text.Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries);
    }
}
