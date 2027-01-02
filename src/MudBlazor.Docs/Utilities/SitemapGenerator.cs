// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Reflection;
using System.Text;
using System.Xml.Linq;
using Microsoft.AspNetCore.Components;
using MudBlazor.Docs.Models;
using MudBlazor.Docs.Services;

namespace MudBlazor.Docs.Utilities;

#nullable enable

/// <summary>
/// Generates a sitemap.xml document covering all public documentation and API routes.
/// </summary>
public static class SitemapGenerator
{
    private const string BaseUrl = "https://mudblazor.com";
    private static readonly XNamespace SitemapNamespace = "http://www.sitemaps.org/schemas/sitemap/0.9";

    public static string Generate(IMenuService menuService)
    {
        var urls = GetUrls(menuService);
        var urlSet = new XElement(
            SitemapNamespace + "urlset",
            urls.Select(url => new XElement(
                SitemapNamespace + "url",
                new XElement(SitemapNamespace + "loc", url))));

        var document = new XDocument(new XDeclaration("1.0", "utf-8", null), urlSet);
        using var writer = new Utf8StringWriter();
        document.Save(writer);
        return writer.ToString();
    }

    public static IReadOnlyList<string> GetUrls(IMenuService menuService)
    {
        var preferredRoutes = GetMenuRoutes(menuService);
        var routes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var type in typeof(Pages.Index).Assembly.GetTypes())
        {
            if (type.Namespace?.Contains(".Examples", StringComparison.Ordinal) == true
                || type.Name.EndsWith("Example", StringComparison.Ordinal))
            {
                continue;
            }

            if (string.Equals(type.Name, "TemplatePage", StringComparison.Ordinal)
                || string.Equals(type.Name, "ChartOptionsPage", StringComparison.Ordinal))
            {
                continue;
            }

            var pageRoutes = type.GetCustomAttributes<RouteAttribute>()
                .Select(attribute => NormalizeRoute(attribute.Template))
                .Where(route => !string.IsNullOrEmpty(route) && !route.Contains('{') && !route.StartsWith("/iframe/", StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (pageRoutes.Count == 0)
            {
                continue;
            }

            // Pick a single canonical route when a page declares multiple alias @page directives.
            var selectedRoute = pageRoutes.Count == 1
                ? pageRoutes[0]
                : pageRoutes.FirstOrDefault(preferredRoutes.Contains)
                  ?? pageRoutes.OrderByDescending(route => route.Length).ThenBy(route => route, StringComparer.OrdinalIgnoreCase).First();

            routes.Add(selectedRoute);
        }

        // Add API pages for all documented MudBlazor types that resolve cleanly via /api/{TypeName}.
        foreach (var documentedType in ApiDocumentation.Types.Values)
        {
            if (GetApiRoute(documentedType) is { } apiRoute)
            {
                routes.Add(apiRoute);
            }
        }

        return routes
            .OrderBy(route => route == "/" ? string.Empty : route, StringComparer.OrdinalIgnoreCase)
            .Select(route => route == "/" ? $"{BaseUrl}/" : $"{BaseUrl}{route}")
            .ToList();
    }

    /// <summary>
    /// Returns the canonical lowercase relative API route (for example, <c>/api/muddatagrid</c> or <c>/api/tablecontext%601</c>)
    /// for a documented type, or <c>null</c> if the type cannot be resolved via <see cref="ApiDocumentation.GetType(string)"/>.
    /// </summary>
    internal static string? GetApiRoute(DocumentedType documentedType)
    {
        var tickIndex = documentedType.Name.IndexOf('`');
        var cleanCandidate = (tickIndex >= 0 ? documentedType.Name[..tickIndex] : documentedType.Name).ToLowerInvariant();
        var rawCandidate = documentedType.Name.ToLowerInvariant();

        if (ApiDocumentation.GetType(cleanCandidate) == documentedType)
        {
            return $"/api/{Uri.EscapeDataString(cleanCandidate)}";
        }

        if (ApiDocumentation.GetType(rawCandidate) == documentedType)
        {
            return $"/api/{Uri.EscapeDataString(rawCandidate)}";
        }

        return null;
    }

    private static HashSet<string> GetMenuRoutes(IMenuService menuService)
    {
        var routes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void AddComponent(MudComponent component)
        {
            if (!string.IsNullOrWhiteSpace(component.Link))
            {
                routes.Add($"/components/{component.Link.TrimStart('/').ToLowerInvariant()}");
            }

            if (component.GroupComponents != null)
            {
                foreach (var child in component.GroupComponents)
                {
                    AddComponent(child);
                }
            }
        }

        foreach (var component in menuService.Components)
        {
            AddComponent(component);
        }

        foreach (var link in menuService.Features.Concat(menuService.Customization).Concat(menuService.Utilities))
        {
            if (!string.IsNullOrWhiteSpace(link.Href))
            {
                routes.Add($"/{link.Href.TrimStart('/').ToLowerInvariant()}");
            }
        }

        return routes;
    }

    private static string NormalizeRoute(string template)
    {
        if (string.IsNullOrWhiteSpace(template))
        {
            return string.Empty;
        }

        var trimmed = template.Trim();
        if (trimmed == "/")
        {
            return "/";
        }

        return "/" + trimmed.Trim('/').ToLowerInvariant();
    }

    private sealed class Utf8StringWriter : StringWriter
    {
        public override Encoding Encoding => Encoding.UTF8;
    }
}
