// Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

using NUnit.Framework;

namespace NUnit.TestExtensions.TestData
{
    // The package tests check the results of these tests by name: change them together.
    public class Fixture
    {
        [Test]
        public void Passing() { }

        [Test]
        public void Failing() => Assert.Fail("Expected failure");

        [Test, Ignore("Expected ignore")]
        public void Ignored() { }
    }
}
