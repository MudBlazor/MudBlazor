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

        // Release titles are h2. Keep GitHub's sections nested beneath each title.
        var parents = new Stack<char>();
        var level = 2;
        return HeadingRegex().Replace(html, match =>
        {
            if (match.Value[1] != '/')
            {
                var sourceLevel = match.Value[^1];
                while (parents.TryPeek(out var parent) && parent >= sourceLevel)
                {
                    parents.Pop();
                }

                parents.Push(sourceLevel);
                level = Math.Min(2 + parents.Count, 6);
            }

            return match.Value[..^1] + level;
        });
    }

    [GeneratedRegex(@"</?h[1-6](?=[\s>])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HeadingRegex();

    [GeneratedRegex(@"<a\b(?![^>]*\btarget\s*=)([^>]*)>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ExternalLinkRegex();

    [GeneratedRegex(@"<p>\s*<strong>Full Changelog</strong>\s*:", RegexOptions.CultureInvariant)]
    private static partial Regex FullChangelogParagraphRegex();
}
