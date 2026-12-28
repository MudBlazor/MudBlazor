// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using AwesomeAssertions;
using MudBlazor.Docs.Utilities;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Docs.Utilities;

#nullable enable
[TestFixture]
public class GitHubReleaseHtmlHelperTests
{
    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void PrepareHtml_ReturnsEmpty_ForNullOrWhitespace(string? input)
    {
        GitHubReleaseHtmlHelper.PrepareHtml(input).Should().BeEmpty();
    }

    [Test]
    public void PrepareHtml_AddsTargetBlankAndRelToLinks()
    {
        const string input = """
            <ul>
                <li>Fix by <a class="user-mention" href="https://github.com/user">@user</a> in <a class="issue-link" href="https://github.com/MudBlazor/MudBlazor/pull/123">#123</a></li>
            </ul>
            """;

        var html = GitHubReleaseHtmlHelper.PrepareHtml(input);

        html.Should().Contain("""<a target="_blank" rel="noopener noreferrer" class="user-mention" href="https://github.com/user">@user</a>""");
        html.Should().Contain("""<a target="_blank" rel="noopener noreferrer" class="issue-link" href="https://github.com/MudBlazor/MudBlazor/pull/123">#123</a>""");
    }

    [Test]
    public void PrepareHtml_PreservesExistingTargetAttribute()
    {
        const string input = """<a href="https://mudblazor.com" target="_self">MudBlazor</a>""";

        var html = GitHubReleaseHtmlHelper.PrepareHtml(input);

        html.Should().Be(input);
    }

    [Test]
    public void PrepareHtml_AddsFullChangelogClass()
    {
        const string input = """<p><strong>Full Changelog</strong>: <a class="commit-link" href="https://github.com/MudBlazor/MudBlazor/compare/v9.15.0...v9.16.0"><tt>v9.15.0...v9.16.0</tt></a></p>""";

        var html = GitHubReleaseHtmlHelper.PrepareHtml(input);

        html.Should().StartWith("""<p class="release-full-changelog"><strong>Full Changelog</strong>:""");
        html.Should().Contain("""target="_blank" rel="noopener noreferrer""");
    }

    [Test]
    public void PrepareHtml_PreservesAlertBlocksAndCodeBlocks()
    {
        const string input = """
            <div class="markdown-alert markdown-alert-note"><p class="markdown-alert-title">Note</p><p>Targets <code>net11.0</code>.</p></div>
            <pre><code>var x = 1;</code></pre>
            """;

        var html = GitHubReleaseHtmlHelper.PrepareHtml(input);

        html.Should().Be(input);
    }

    [Test]
    public void PrepareHtml_NestsHeadingsUnderReleaseTitleWithoutSkippingLevels()
    {
        const string input = """
            <h1 id="intro">Intro</h1><h3>Changes</h3><h6>Details</h6><h3>Fixes</h3><h1>Thanks</h1>
            """;

        GitHubReleaseHtmlHelper.PrepareHtml(input).Should().Be("""
            <h3 id="intro">Intro</h3><h4>Changes</h4><h5>Details</h5><h4>Fixes</h4><h3>Thanks</h3>
            """);
    }
}
