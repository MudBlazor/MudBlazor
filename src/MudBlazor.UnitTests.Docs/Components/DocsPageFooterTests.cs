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
    [TestCase("v9.17.0")]
    [TestCase("v9.0.0-rc.1")]
    public void ReleaseLinksToTheExactTag(string tag)
    {
        var link = DocsPage.GetBuildLink(tag);

        link.Value.Text.Should().Be($"MudBlazor {tag}");
        link.Value.Href.Should().Be($"https://github.com/MudBlazor/MudBlazor/releases/tag/{tag}");
    }

    [Test]
    public void DevelopmentLinkUsesTheFullCommitWithAShortLabel()
    {
        var link = DocsPage.GetBuildLink("d5090e43105525ca7c15cd81ba81616cd144c59c");

        link.Value.Text.Should().Be("MudBlazor dev · d5090e4");
        link.Value.Href.Should().Be("https://github.com/MudBlazor/MudBlazor/commit/d5090e43105525ca7c15cd81ba81616cd144c59c");
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("1.0.0")]
    public void MissingSourceInformationOmitsTheLink(string build)
    {
        DocsPage.GetBuildLink(build).Should().BeNull();
    }
}
