// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Engine;
using NUnit.Engine.Extensibility;

namespace NUnit.TestExtensions
{
    /// <summary>A project read from a <c>.testproject</c> file. See <see cref="TestProjectLoader"/>.</summary>
    public class TestProject : IProject
    {
        public const string DefaultConfigName = "Default";

        // Configurations in the order they first appear, each with its assemblies.
        private readonly List<KeyValuePair<string, List<string>>> _configs = new List<KeyValuePair<string, List<string>>>();

        private TestProject(string projectPath)
        {
            ProjectPath = projectPath;
        }

        public string ProjectPath { get; }

        public string ActiveConfigName => _configs[0].Key;

        public IList<string> ConfigNames => _configs.Select(c => c.Key).ToList();

        public TestPackage GetTestPackage() => GetTestPackage(ActiveConfigName);

        public TestPackage GetTestPackage(string configName)
        {
            var config = _configs.FirstOrDefault(c => c.Key == configName);
            if (config.Value == null)
                throw new ArgumentException($"Configuration {configName} is not in {ProjectPath}", nameof(configName));

            return new TestPackage(config.Value);
        }

        public static TestProject Load(string path)
        {
            string projectPath = Path.GetFullPath(path);
            string baseDirectory = Path.GetDirectoryName(projectPath)!;
            var project = new TestProject(projectPath);

            List<string>? assemblies = null;
            foreach (string rawLine in File.ReadAllLines(projectPath))
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith("#"))
                    continue;

                if (line.StartsWith("[") && line.EndsWith("]"))
                    assemblies = project.Config(line.Substring(1, line.Length - 2).Trim());
                else
                    (assemblies ??= project.Config(DefaultConfigName))
                        .Add(Path.GetFullPath(Path.Combine(baseDirectory, line)));
            }

            if (project._configs.Count == 0)
                project.Config(DefaultConfigName);

            return project;
        }

        // The assemblies of a configuration, added if it isn't there yet.
        private List<string> Config(string name)
        {
            foreach (var config in _configs)
                if (config.Key == name)
                    return config.Value;

            var assemblies = new List<string>();
            _configs.Add(new KeyValuePair<string, List<string>>(name, assemblies));
            return assemblies;
        }
    }
}
