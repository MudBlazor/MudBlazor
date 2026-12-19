// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Text.RegularExpressions;

namespace MudBlazor.Docs.Utilities;

#nullable enable
public static partial class GitHubReleaseHtmlHelper
{
    public static string PrepareHtml(string? bodyHtml)
    {
        if (string.IsNullOrWhiteSpace(bodyHtml))
        {
            return string.Empty;
        }

        var html = ExternalLinkRegex().Replace(bodyHtml, "<a target=\"_blank\" rel=\"noopener noreferrer\"$1>");
        html = FullChangelogParagraphRegex().Replace(html, "<p class=\"release-full-changelog\"><strong>Full Changelog</strong>:");

        return html;
    }

    [GeneratedRegex(@"<a(?![^>]*\btarget\s*=)([^>]*)>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ExternalLinkRegex();

    [GeneratedRegex(@"<p>\s*<strong>Full Changelog</strong>\s*:", RegexOptions.CultureInvariant)]
    private static partial Regex FullChangelogParagraphRegex();
}
