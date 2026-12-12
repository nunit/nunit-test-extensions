// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using System.Reflection;
using NUnitLite;

namespace NUnit.TestExtensions
{
    public static class Program
    {
        public static int Main(string[] args) =>
            new TextRunner(typeof(Program).GetTypeInfo().Assembly).Execute(args);
    }
}
