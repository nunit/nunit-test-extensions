// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.IO;
using NUnit.Engine.Extensibility;
using NUnit.Extensibility;

namespace NUnit.TestExtensions
{
    /// <summary>
    /// Loads <c>.testproject</c> files, so tests of a runner can tell that a
    /// project loader extension was installed and called, and that the runner
    /// ran the assemblies of the configuration it asked for. A project is a
    /// text file with one assembly path per line, relative to the project.
    /// A line <c>[name]</c> starts a configuration, blank lines and lines
    /// starting with <c>#</c> are ignored:
    /// <code>
    /// [Net462]
    /// net462/test-assembly.dll
    /// [Net80]
    /// net8.0/test-assembly.dll
    /// </code>
    /// Assemblies before the first <c>[name]</c> line, or in a file with none,
    /// belong to a configuration named <c>Default</c>. The first configuration
    /// is the active one. Loading a project writes a line to the console:
    /// <c>TestProjectLoader: load example.testproject</c>.
    /// </summary>
    [Extension(ExtensibilityVersion = "4.0.0",
        Description = "Loads .testproject files, for testing runners")]
    [ExtensionProperty("FileExtension", FileExtension)]
    public class TestProjectLoader : IProjectLoader
    {
        public const string FileExtension = ".testproject";
        public const string Prefix = "TestProjectLoader:";

        public bool CanLoadFrom(string path) =>
            string.Equals(Path.GetExtension(path), FileExtension, StringComparison.OrdinalIgnoreCase);

        public IProject LoadFrom(string path)
        {
            var project = TestProject.Load(path);
            Console.WriteLine($"{Prefix} load {Path.GetFileName(path)}");
            return project;
        }
    }
}
