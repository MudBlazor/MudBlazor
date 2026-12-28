// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using AwesomeAssertions;
using MudBlazor.Docs.Components;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Docs.Components;

/// <summary>
/// Verifies that the footer identifies the source used to build the docs (#8430).
/// </summary>
[TestFixture]
public sealed class DocsPageFooterTests
{
    [Test]
    public void ReadsCommitFromInformationalVersion()
    {
        const string commit = "d5090e43105525ca7c15cd81ba81616cd144c59c";
        DocsPage.GetCommit($"1.0.0+{commit}").Should().Be(commit);
    }

    [TestCase(null)]
    [TestCase("1.0.0")]
    [TestCase("1.0.0+local")]
    [TestCase("1.0.0+xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx")]
    public void ReturnsNullWithoutACommit(string version)
    {
        DocsPage.GetCommit(version).Should().BeNull();
    }
}
