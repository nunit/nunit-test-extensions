// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System;
using NUnit.Engine;
using NUnit.Extensibility;

namespace NUnit.TestExtensions
{
    /// <summary>
    /// An engine service that does nothing but record that it was started and
    /// stopped, writing a line to the console each time:
    /// <code>
    /// TestService: start
    /// TestService: stop
    /// </code>
    /// The engine declares the <c>/NUnit/Engine/Services</c> extension point
    /// but doesn't start service extensions yet, so for now tests can only
    /// check that it is installed. It is a placeholder for when services
    /// become replaceable.
    /// </summary>
    [Extension(ExtensibilityVersion = "4.0.0",
        Description = "An engine service that only records being started and stopped, for testing runners")]
    public class TestService : IService
    {
        public const string Prefix = "TestService:";

        public IServiceLocator ServiceContext { get; set; } = null!;

        public ServiceStatus Status { get; private set; } = ServiceStatus.Stopped;

        public void StartService()
        {
            Status = ServiceStatus.Started;
            Console.WriteLine($"{Prefix} start");
        }

        public void StopService()
        {
            Status = ServiceStatus.Stopped;
            Console.WriteLine($"{Prefix} stop");
        }
    }
}
