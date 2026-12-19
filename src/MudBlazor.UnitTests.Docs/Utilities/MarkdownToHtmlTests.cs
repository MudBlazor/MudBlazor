// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using AwesomeAssertions;
using MudBlazor.Docs.Utilities;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Docs.Utilities;

[TestFixture]
public sealed class MarkdownToHtmlTests
{
    /// <summary>
    /// Raw HTML tags in GitHub release notes (such as unescaped &lt;Title&gt; or generic &lt;T&gt;) are escaped so they cannot corrupt prerendered HTML or disappear from rendered text.
    /// </summary>
    [Test]
    public void ReleaseMarkdown_EscapesRawHtmlTags()
    {
        var html = MarkdownToHtml.Parse(
            "## Bug Fixes\n- Icons: Remove any <Title> tags on generation by @QianMoXi in https://github.com/MudBlazor/MudBlazor/pull/1234\n- MudSelect<T>: Fix selection",
            renderMode: MarkdownToHtml.RenderMode.ReleasePageRender);

        html.Should().Contain("&lt;Title&gt;");
        html.Should().Contain("&lt;T&gt;");
        html.Should().NotContain("<Title>");
        html.Should().Contain("#1234");
        html.Should().Contain("@QianMoXi");
    }
}
