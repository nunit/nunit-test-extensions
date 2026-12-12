// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Engine;
using NUnit.Engine.Extensibility;
using NUnit.Extensibility;
using NUnit.Framework;

namespace NUnit.TestExtensions
{
    public class TestProjectLoaderTests
    {
        private string _directory = null!;

        [SetUp]
        public void CreateDirectory()
        {
            _directory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(_directory);
        }

        [TearDown]
        public void DeleteDirectory()
        {
            Directory.Delete(_directory, true);
        }

        [TestCase("tests.testproject", ExpectedResult = true)]
        [TestCase("TESTS.TESTPROJECT", ExpectedResult = true)]
        [TestCase("tests.nunit", ExpectedResult = false)]
        [TestCase("tests.dll", ExpectedResult = false)]
        [TestCase("testproject", ExpectedResult = false)]
        public bool CanLoadFromChecksTheExtension(string path) =>
            new TestProjectLoader().CanLoadFrom(path);

        [Test]
        public void LoadsConfigurationsInOrder()
        {
            var project = Load(
                "# A comment",
                "[Net462]",
                "net462/tests.dll",
                "",
                "[Net80]",
                "  net8.0/tests.dll  ",
                "net8.0/more-tests.dll");

            Assert.That(project.ConfigNames, Is.EqualTo(new[] { "Net462", "Net80" }));
            Assert.That(project.ActiveConfigName, Is.EqualTo("Net462"));
            Assert.That(Assemblies(project.GetTestPackage("Net462")), Is.EqualTo(new[] { InDirectory("net462/tests.dll") }));
            Assert.That(Assemblies(project.GetTestPackage("Net80")),
                Is.EqualTo(new[] { InDirectory("net8.0/tests.dll"), InDirectory("net8.0/more-tests.dll") }));
        }

        [Test]
        public void GetTestPackageWithoutAConfigurationUsesTheActiveOne()
        {
            var project = Load("[First]", "first.dll", "[Second]", "second.dll");

            Assert.That(Assemblies(project.GetTestPackage()), Is.EqualTo(new[] { InDirectory("first.dll") }));
        }

        [Test]
        public void AssembliesBeforeAnyConfigurationBelongToDefault()
        {
            var project = Load("tests.dll", "[Other]", "other.dll");

            Assert.That(project.ConfigNames, Is.EqualTo(new[] { "Default", "Other" }));
            Assert.That(Assemblies(project.GetTestPackage("Default")), Is.EqualTo(new[] { InDirectory("tests.dll") }));
        }

        [Test]
        public void RepeatedConfigurationAddsToTheFirst()
        {
            var project = Load("[A]", "one.dll", "[B]", "two.dll", "[A]", "three.dll");

            Assert.That(project.ConfigNames, Is.EqualTo(new[] { "A", "B" }));
            Assert.That(Assemblies(project.GetTestPackage("A")), Is.EqualTo(new[] { InDirectory("one.dll"), InDirectory("three.dll") }));
        }

        [Test]
        public void EmptyFileHasAnEmptyDefaultConfiguration()
        {
            var project = Load();

            Assert.That(project.ConfigNames, Is.EqualTo(new[] { "Default" }));
            Assert.That(project.GetTestPackage().SubPackages, Is.Empty);
        }

        [Test]
        public void ProjectPathIsTheFullPath()
        {
            var project = Load("tests.dll");

            Assert.That(project.ProjectPath, Is.EqualTo(InDirectory("tests.testproject")));
        }

        [Test]
        public void UnknownConfigurationThrows()
        {
            var project = Load("[A]", "one.dll");

            Assert.That(() => project.GetTestPackage("B"), Throws.ArgumentException);
        }

        [Test]
        public void LoadFromWritesALine()
        {
            string path = Write("tests.dll");
            var output = new StringWriter();
            TextWriter original = Console.Out;
            Console.SetOut(output);
            try
            {
                new TestProjectLoader().LoadFrom(path);
            }
            finally
            {
                Console.SetOut(original);
            }

            Assert.That(output.ToString().Trim(), Is.EqualTo("TestProjectLoader: load tests.testproject"));
        }

        [Test]
        public void IsAnExtensionForFileExtensionTestProject()
        {
            var type = typeof(TestProjectLoader);

            Assert.That(type.GetCustomAttribute<ExtensionAttribute>(), Is.Not.Null);
            var property = type.GetCustomAttributes<ExtensionPropertyAttribute>().Single();
            Assert.That(property.Name, Is.EqualTo("FileExtension"));
            Assert.That(property.Value, Is.EqualTo(".testproject"));
        }

        private IProject Load(params string[] lines) => TestProject.Load(Write(lines));

        private string Write(params string[] lines)
        {
            string path = InDirectory("tests.testproject");
            File.WriteAllLines(path, lines);
            return path;
        }

        private string InDirectory(string relativePath) =>
            Path.GetFullPath(Path.Combine(_directory, relativePath));

        private static string?[] Assemblies(TestPackage package) =>
            package.SubPackages.Select(p => p.FullName).ToArray();
    }
}
