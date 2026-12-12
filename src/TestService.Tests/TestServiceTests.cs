// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using System.IO;
using System.Reflection;
using NUnit.Engine;
using NUnit.Extensibility;
using NUnit.Framework;

namespace NUnit.TestExtensions
{
    public class TestServiceTests
    {
        [Test]
        public void IsStoppedUntilStarted()
        {
            Assert.That(new TestService().Status, Is.EqualTo(ServiceStatus.Stopped));
        }

        [Test]
        public void StartAndStopChangeTheStatusAndWriteALine()
        {
            var service = new TestService();
            var output = new StringWriter();
            TextWriter original = Console.Out;
            Console.SetOut(output);
            try
            {
                service.StartService();
                Assert.That(service.Status, Is.EqualTo(ServiceStatus.Started));

                service.StopService();
                Assert.That(service.Status, Is.EqualTo(ServiceStatus.Stopped));
            }
            finally
            {
                Console.SetOut(original);
            }

            Assert.That(output.ToString().Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries),
                Is.EqualTo(new[] { "TestService: start", "TestService: stop" }));
        }

        [Test]
        public void IsAnEnabledExtension()
        {
            var attribute = typeof(TestService).GetCustomAttribute<ExtensionAttribute>();

            Assert.That(attribute, Is.Not.Null);
            Assert.That(attribute!.Enabled, Is.True);
        }
    }
}
