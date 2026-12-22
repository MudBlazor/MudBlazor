// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

#nullable enable

using System.Text.RegularExpressions;
using AwesomeAssertions;
using MudBlazor.Docs.Models;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Docs.Utilities;

[TestFixture]
public partial class DocsInternalLinksTests
{
    private static readonly string[] IgnoredPrefixes =
    [
        "http://",
        "https://",
        "mailto:",
        "tel:",
        "javascript:",
        "images/",
        "_content/",
        "sample-data/"
    ];

    /// <summary>
    /// Ensures every static internal link across docs pages resolves to an existing <c>@page</c> route or documented API type.
    /// </summary>
    [Test]
    public void InternalLinks_ShouldResolveToExistingRoutes()
    {
        var index = BuildDocsRouteIndex();
        var broken = new List<string>();

        foreach (var page in index.Pages)
        {
            foreach (var rawHref in ExtractHrefs(page.Content))
            {
                if (!TryParseInternalTarget(rawHref, page.PrimaryRoute, out var route, out _))
                {
                    continue;
                }

                if (!index.IsValidRoute(route, out var reason))
                {
                    broken.Add($"{page.RelativePath}: '{rawHref}' -> {reason}");
                }
            }
        }

        broken.Should().BeEmpty("all internal docs links should resolve to a registered @page route or documented API type");
    }

    /// <summary>
    /// Ensures every internal link with a <c>#fragment</c> resolves to a matching <see cref="MudBlazor.Docs.Components.SectionHeader"/>
    /// or element <c>id</c> on the target page.
    /// </summary>
    [Test]
    public void InternalFragmentLinks_ShouldResolveToExistingAnchors()
    {
        var index = BuildDocsRouteIndex();
        var broken = new List<string>();

        foreach (var page in index.Pages)
        {
            foreach (var rawHref in ExtractHrefs(page.Content))
            {
                if (!TryParseInternalTarget(rawHref, page.PrimaryRoute, out var route, out var fragment) || string.IsNullOrEmpty(fragment))
                {
                    continue;
                }

                if (!index.RouteAnchors.TryGetValue(route, out var anchors))
                {
                    // Dynamic routes (such as /api/{TypeName}) do not declare static SectionHeaders in Pages.
                    continue;
                }

                if (!anchors.Contains(fragment))
                {
                    broken.Add($"{page.RelativePath}: '{rawHref}' -> fragment '#{fragment}' not found on '/{route}'");
                }
            }
        }

        broken.Should().BeEmpty("all internal #fragment links should match a section anchor or element id on the target page");
    }

    /// <summary>
    /// Ensures every <c>DocsExploreCard</c> on the Explore overview page links to an existing docs route.
    /// </summary>
    [Test]
    public void DocsExploreCards_ShouldResolveToExistingRoutes()
    {
        var index = BuildDocsRouteIndex();
        var broken = new List<string>();

        foreach (var page in index.Pages)
        {
            foreach (Match match in ExploreCardRegex().Matches(page.Content))
            {
                var attrs = match.Groups[1].Value;
                var linkMatch = LinkAttributeRegex().Match(attrs);
                var titleMatch = TitleAttributeRegex().Match(attrs);

                string target;
                if (linkMatch.Success)
                {
                    target = linkMatch.Groups[1].Value;
                }
                else if (titleMatch.Success)
                {
                    target = $"/components/{titleMatch.Groups[1].Value.Replace(" ", string.Empty).ToLowerInvariant()}";
                }
                else
                {
                    continue;
                }

                if (TryParseInternalTarget(target, page.PrimaryRoute, out var route, out _) && !index.IsValidRoute(route, out var reason))
                {
                    broken.Add($"{page.RelativePath}: DocsExploreCard '{titleMatch.Groups[1].Value}' ('{target}') -> {reason}");
                }
            }
        }

        broken.Should().BeEmpty("all DocsExploreCard items should resolve to existing docs routes");
    }

    [TestCase("browserviewportservice", true)]
    [TestCase("BrowserViewportService", false)]
    [TestCase("CustomId", true)]
    [TestCase("customid", false)]
    [TestCase("metadata", false)]
    [TestCase("hidden", false)]
    [TestCase("removed", false)]
    public void FragmentMatching_UsesExactRenderedIds(string target, bool expected)
    {
        const string Content = """
            @page "/features/services"
            <SectionHeader Title="@nameof(BrowserViewportService)" />
            <div id="CustomId" data-id="metadata"></div>
            @* <SectionHeader Title="Hidden" /> *@
            <!-- <div id="removed"></div> -->
            """;

        var index = BuildDocsRouteIndex([("Services.razor", Content)]);
        TryParseInternalTarget($"/Features/Services#{target}", string.Empty, out var route, out var fragment).Should().BeTrue();

        index.RouteAnchors[route].Contains(fragment!).Should().Be(expected);
    }

    private static DocsRouteIndex BuildDocsRouteIndex()
    {
        var pagesRoot = LocateDocsPagesDirectory();
        return BuildDocsRouteIndex(Directory.EnumerateFiles(pagesRoot, "*.razor", SearchOption.AllDirectories)
            .Select(path => (Path.GetRelativePath(pagesRoot, path).Replace('\\', '/'), File.ReadAllText(path))));
    }

    private static DocsRouteIndex BuildDocsRouteIndex(IEnumerable<(string RelativePath, string Content)> files)
    {
        var staticRoutes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var routeAnchors = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        var pages = new List<DocsPageInfo>();

        foreach (var (relativePath, source) in files)
        {
            var content = CommentRegex().Replace(source, string.Empty);
            var routes = ExtractPageRoutes(content);
            var anchors = ExtractAnchors(content);

            foreach (var route in routes)
            {
                if (!route.Contains('{'))
                {
                    staticRoutes.Add(route);
                    if (!routeAnchors.TryGetValue(route, out var anchorSet))
                    {
                        anchorSet = new HashSet<string>(StringComparer.Ordinal);
                        routeAnchors[route] = anchorSet;
                    }

                    anchorSet.UnionWith(anchors);
                }
            }

            if (IsExampleOrTemplateFile(relativePath))
            {
                continue;
            }

            pages.Add(new DocsPageInfo(relativePath, routes.FirstOrDefault() ?? string.Empty, content));
        }

        staticRoutes.Should().NotBeEmpty("Docs Pages directory should contain @page routes");
        return new DocsRouteIndex(staticRoutes, routeAnchors, pages);
    }

    private static string LocateDocsPagesDirectory()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current != null)
        {
            var candidate = Path.Combine(current.FullName, "src", "MudBlazor.Docs", "Pages");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException($"Could not locate 'src/MudBlazor.Docs/Pages' starting from '{AppContext.BaseDirectory}'.");
    }

    private static bool IsExampleOrTemplateFile(string relativePath)
    {
        return relativePath.Contains("/Examples/", StringComparison.OrdinalIgnoreCase)
            || relativePath.EndsWith("TemplatePage.razor", StringComparison.OrdinalIgnoreCase)
            || relativePath.Contains("ComponentName", StringComparison.OrdinalIgnoreCase);
    }

    private static List<string> ExtractPageRoutes(string content)
    {
        var routes = new List<string>();
        foreach (Match match in PageDirectiveRegex().Matches(content))
        {
            routes.Add(NormalizeRoute(match.Groups[1].Value));
        }

        return routes;
    }

    private static HashSet<string> ExtractAnchors(string content)
    {
        var anchors = new HashSet<string>(StringComparer.Ordinal);
        var sectionTitleStack = new Stack<string?>();

        foreach (Match match in SectionTokenRegex().Matches(content))
        {
            var token = match.Value;
            if (token.StartsWith("</DocsPageSection", StringComparison.Ordinal))
            {
                if (sectionTitleStack.Count > 0)
                {
                    sectionTitleStack.Pop();
                }

                continue;
            }

            if (token.StartsWith("<DocsPageSection", StringComparison.Ordinal))
            {
                if (!token.EndsWith("/>", StringComparison.Ordinal))
                {
                    sectionTitleStack.Push(null);
                }

                continue;
            }

            // <SectionHeader ...>
            var titleMatch = TitleAttributeRegex().Match(token);
            if (!titleMatch.Success)
            {
                continue;
            }

            var resolvedTitle = ResolveTitleValue(titleMatch.Groups[1].Value);
            if (string.IsNullOrWhiteSpace(resolvedTitle))
            {
                continue;
            }

            string? parentTitle = null;
            if (sectionTitleStack.Count > 0)
            {
                // Pop the current section frame temporarily so we inspect its enclosing DocsPageSection parent.
                var current = sectionTitleStack.Pop();
                foreach (var ancestorTitle in sectionTitleStack)
                {
                    if (!string.IsNullOrEmpty(ancestorTitle))
                    {
                        parentTitle = ancestorTitle;
                        break;
                    }
                }

                sectionTitleStack.Push(current ?? resolvedTitle);
            }

            var id = (string.IsNullOrEmpty(parentTitle) ? resolvedTitle : $"{parentTitle}-{resolvedTitle}")
                .Replace(" ", "-")
                .ToLowerInvariant();
            anchors.Add(id);
        }

        foreach (Match match in HtmlIdRegex().Matches(content))
        {
            var id = match.Groups[1].Value.Trim();
            if (!string.IsNullOrEmpty(id) && !id.StartsWith('@'))
            {
                anchors.Add(id);
            }
        }

        if (DocsPageHeaderComponentRegex().IsMatch(content))
        {
            anchors.Add("api");
        }

        return anchors;
    }

    private static string? ResolveTitleValue(string rawTitle)
    {
        var trimmed = rawTitle.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        var nameofMatch = NameofExpressionRegex().Match(trimmed);
        if (nameofMatch.Success)
        {
            var expr = nameofMatch.Groups[1].Value.Trim();
            var lastDot = expr.LastIndexOf('.');
            return lastDot >= 0 ? expr[(lastDot + 1)..] : expr;
        }

        return trimmed.StartsWith('@') ? null : trimmed;
    }

    private static IEnumerable<string> ExtractHrefs(string content)
    {
        foreach (Match match in HrefAttributeRegex().Matches(content))
        {
            yield return match.Groups[1].Value;
        }
    }

    private static bool TryParseInternalTarget(string rawHref, string currentRoute, out string route, out string? fragment)
    {
        route = string.Empty;
        fragment = null;

        var trimmed = rawHref.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed == "#" || trimmed.StartsWith('@'))
        {
            return false;
        }

        foreach (var prefix in IgnoredPrefixes)
        {
            if (trimmed.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        var hashIndex = trimmed.IndexOf('#');
        var pathPart = hashIndex >= 0 ? trimmed[..hashIndex] : trimmed;
        if (hashIndex >= 0 && hashIndex + 1 < trimmed.Length)
        {
            fragment = Uri.UnescapeDataString(trimmed[(hashIndex + 1)..]);
        }

        var queryIndex = pathPart.IndexOf('?');
        if (queryIndex >= 0)
        {
            pathPart = pathPart[..queryIndex];
        }

        if (string.IsNullOrEmpty(pathPart))
        {
            if (string.IsNullOrEmpty(currentRoute))
            {
                return false;
            }

            route = currentRoute;
            return true;
        }

        var normalized = NormalizeRoute(pathPart);
        foreach (var prefix in IgnoredPrefixes)
        {
            if (normalized.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        route = normalized;
        return true;
    }

    private static string NormalizeRoute(string rawRoute)
    {
        return rawRoute.Trim().Trim('/').ToLowerInvariant();
    }

    private sealed record DocsPageInfo(string RelativePath, string PrimaryRoute, string Content);

    private sealed class DocsRouteIndex(
        HashSet<string> staticRoutes,
        Dictionary<string, HashSet<string>> routeAnchors,
        List<DocsPageInfo> pages)
    {
        public Dictionary<string, HashSet<string>> RouteAnchors { get; } = routeAnchors;

        public List<DocsPageInfo> Pages { get; } = pages;

        public bool IsValidRoute(string route, out string reason)
        {
            if (staticRoutes.Contains(route))
            {
                reason = string.Empty;
                return true;
            }

            if (route.StartsWith("api/", StringComparison.OrdinalIgnoreCase))
            {
                var typeSegment = Uri.UnescapeDataString(route["api/".Length..]);
                if (!typeSegment.Contains('/') && ApiDocumentation.GetType(typeSegment) != null)
                {
                    reason = string.Empty;
                    return true;
                }

                reason = $"API type '{typeSegment}' was not found in ApiDocumentation";
                return false;
            }

            if (route.StartsWith("mud/announcements/", StringComparison.OrdinalIgnoreCase)
                && !route["mud/announcements/".Length..].Contains('/'))
            {
                reason = string.Empty;
                return true;
            }

            reason = $"route '/{route}' does not match any @page directive";
            return false;
        }
    }

    [GeneratedRegex(@"@\*.*?\*@|<!--.*?-->", RegexOptions.Singleline)]
    private static partial Regex CommentRegex();

    [GeneratedRegex(@"@page\s+""([^""]+)""")]
    private static partial Regex PageDirectiveRegex();

    [GeneratedRegex(@"</DocsPageSection\s*>|<DocsPageSection\b[^>]*>|<SectionHeader\b[^>]*>", RegexOptions.Singleline)]
    private static partial Regex SectionTokenRegex();

    [GeneratedRegex(@"\bTitle\s*=\s*""([^""]+)""")]
    private static partial Regex TitleAttributeRegex();

    [GeneratedRegex(@"\bLink\s*=\s*""([^""]+)""")]
    private static partial Regex LinkAttributeRegex();

    [GeneratedRegex(@"^@(?:\(\s*)?nameof\(\s*([^)]+?)\s*\)(?:\s*\))?$")]
    private static partial Regex NameofExpressionRegex();

    [GeneratedRegex(@"\sid\s*=\s*""([^""]+)""")]
    private static partial Regex HtmlIdRegex();

    [GeneratedRegex(@"\sHref\s*=\s*""([^""]+)""", RegexOptions.IgnoreCase)]
    private static partial Regex HrefAttributeRegex();

    [GeneratedRegex(@"<DocsExploreCard\b([^>]*)>", RegexOptions.Singleline)]
    private static partial Regex ExploreCardRegex();

    [GeneratedRegex(@"<DocsPageHeader\b[^>]*\bComponent\s*=", RegexOptions.Singleline)]
    private static partial Regex DocsPageHeaderComponentRegex();
}
