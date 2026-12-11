// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using MudBlazor.Docs.Extensions;
using MudBlazor.Docs.Models;
using MudBlazor.Docs.Services;

namespace MudBlazor.Docs.Components;

/// <summary>
/// A title and description for a docs page.
/// </summary>
public sealed partial class DocsPageHeader
{
    /// <summary>
    /// The service for navigating to other pages.
    /// </summary>
    [Inject]
    public NavigationManager NavigationManager { get; set; }

    /// <summary>
    /// The service for building menus.
    /// </summary>
    [Inject]
    public IMenuService MenuService { get; set; }

    /// <summary>
    /// The name of the component associated with this page.
    /// </summary>
    /// <remarks>
    /// Should be the name of a component, such as <c>nameof(MudAlert)</c>.  When set, the
    /// <see cref="DocumentedType"/> property will contain all the documentation for this 
    /// component.
    /// </remarks>
    [Parameter]
    public string Component { get; set; }

    /// <summary>
    /// Whether this page shows API documentation.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>false</c>.
    /// </remarks>
    [Parameter]
    public bool IsApi { get; set; }

    /// <summary>
    /// The title of this page.
    /// </summary>
    [Parameter]
    public string Title { get; set; }

    /// <summary>
    /// The subtitle of this page.
    /// </summary>
    [Parameter]
    public string SubTitle { get; set; }
    private string ComputedSubTitle { get; set; }

    /// <summary>
    /// The description of this page.
    /// </summary>
    [Parameter]
    public RenderFragment Description { get; set; }

    /// <summary>
    /// The special headers, if any, for this page.
    /// </summary>
    [Parameter]
    public RenderFragment SpecialHeaderContent { get; set; }

    /// <summary>
    /// The documentation for this page's component.
    /// </summary>
    public DocumentedType DocumentedType { get; set; }

    /// <summary>
    /// The example page for this type.
    /// </summary>
    public MudComponent Example { get; set; }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        base.OnParametersSet();

        // Has the page changed?  Or is this the first render?
        if (Component != null && (DocumentedType == null || DocumentedType.Name != Component))
        {
            // Get the documentation for this component
            DocumentedType = ApiDocumentation.GetType(Component);
            // Look for an example page for this type
            Example = DocumentedType == null ? null : MenuService.GetExample(DocumentedType);
        }

        if (!string.IsNullOrWhiteSpace(SubTitle))
        {
            ComputedSubTitle = SubTitle;
        }
        else if (DocumentedType != null && !string.IsNullOrWhiteSpace(DocumentedType.Summary))
        {
            ComputedSubTitle = DocumentedType.Summary;
        }
        else
        {
            ComputedSubTitle = "";
        }
    }

    /// <summary>
    /// Gets the title for this page.
    /// </summary>
    private string GetTitle() => $"{Title} - MudBlazor";

    /// <summary>
    /// Gets the subtitle for this page.
    /// </summary>
    /// <returns></returns>
    private string GetSubTitle()
    {
        if (string.IsNullOrEmpty(ComputedSubTitle))
            return "";
        return ComputedSubTitle.TrimEnd('.') + ".";
    }

    /// <summary>
    /// Gets the keywords for this page.
    /// </summary>
    /// <returns></returns>
    private string GetKeywords()
    {
        var keywords = new HashSet<string>
        {
            Title,
            Component,
            Component?.Replace("Mud", ""),
            "mudblazor",
            "blazor",
            "component",
            "material design"
        };
        return string.Join(", ", keywords);
    }

    private static Dictionary<string, string> _aliasRoutes;

    private string GetMetaDescription()
    {
        if (!string.IsNullOrWhiteSpace(SubTitle))
        {
            return SubTitle.Trim();
        }

        return DocumentedType?.SummaryPlain?.Trim() ?? string.Empty;
    }

    /// <summary>
    /// Gets the canonical URL for this page.
    /// </summary>
    /// <returns></returns>
    private string GetCanonicalUri()
    {
        if (IsApi && DocumentedType != null)
        {
            return $"https://mudblazor.com{DocumentedType.ApiUrl}";
        }

        var relativePath = NavigationManager.ToBaseRelativePath(NavigationManager.Uri);
        var queryOrFragmentIndex = relativePath.IndexOfAny(['?', '#']);
        if (queryOrFragmentIndex >= 0)
        {
            relativePath = relativePath[..queryOrFragmentIndex];
        }

        var normalized = relativePath.Trim('/').ToLowerInvariant();
        if (string.IsNullOrEmpty(normalized))
        {
            return "https://mudblazor.com/";
        }

        var routePath = "/" + normalized;
        if (MenuService != null && GetAliasRoutes(MenuService).TryGetValue(routePath, out var canonicalRoute))
        {
            routePath = canonicalRoute;
        }

        return $"https://mudblazor.com{routePath}";
    }

    private static Dictionary<string, string> GetAliasRoutes(IMenuService menuService)
    {
        if (_aliasRoutes != null)
        {
            return _aliasRoutes;
        }

        var preferred = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void AddComponent(MudComponent component)
        {
            if (!string.IsNullOrWhiteSpace(component.Link))
            {
                preferred.Add($"/components/{component.Link.Trim('/').ToLowerInvariant()}");
            }

            if (component.GroupComponents != null)
            {
                foreach (var child in component.GroupComponents)
                {
                    AddComponent(child);
                }
            }
        }

        if (menuService.Components != null)
        {
            foreach (var component in menuService.Components)
            {
                AddComponent(component);
            }
        }

        foreach (var links in new[] { menuService.Features, menuService.Customization, menuService.Utilities })
        {
            if (links == null)
            {
                continue;
            }

            foreach (var link in links)
            {
                if (!string.IsNullOrWhiteSpace(link.Href))
                {
                    preferred.Add($"/{link.Href.Trim('/').ToLowerInvariant()}");
                }
            }
        }

        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var type in typeof(Pages.Index).Assembly.GetTypes())
        {
            if (type.Namespace?.Contains(".Examples", StringComparison.Ordinal) == true
                || type.Name.EndsWith("Example", StringComparison.Ordinal))
            {
                continue;
            }

            var routes = type.GetCustomAttributes(typeof(RouteAttribute), inherit: false)
                .Cast<RouteAttribute>()
                .Select(a => "/" + a.Template.Trim().Trim('/').ToLowerInvariant())
                .Where(r => r != "/" && !r.Contains('{'))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (routes.Count <= 1)
            {
                continue;
            }

            var canonical = routes.FirstOrDefault(preferred.Contains)
                ?? routes.OrderByDescending(r => r.Length).ThenBy(r => r, StringComparer.OrdinalIgnoreCase).First();

            foreach (var route in routes)
            {
                map[route] = canonical;
            }
        }

        _aliasRoutes = map;
        return map;
    }
}
