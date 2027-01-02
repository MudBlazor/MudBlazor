// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using MudBlazor.Docs.Extensions;
using MudBlazor.Docs.Models;
using MudBlazor.Docs.Services;
using MudBlazor.Docs.Utilities;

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
    /// Excludes this page from search results.
    /// </summary>
    [Parameter]
    public bool NoIndex { get; set; }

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
    /// Plain text for search results when the introduction contains formatted content.
    /// </summary>
    [Parameter]
    public string MetaDescription { get; set; }

    private string PageDescription => MetaDescription ?? (IsApi && string.IsNullOrEmpty(ComputedSubTitle)
        ? $"Browse the MudBlazor API reference for {Title}, including its public members and related types."
        : ComputedSubTitle);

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
    private string GetTitle()
    {
        if (IsApi)
        {
            return $"{Title} API - MudBlazor";
        }

        if (DocumentedType != null && !Title.Contains("Blazor", StringComparison.OrdinalIgnoreCase))
        {
            return DocumentedType.IsComponent
                ? $"Blazor {Title} Component - MudBlazor"
                : $"Blazor {Title} - MudBlazor";
        }

        return $"{Title} - MudBlazor";
    }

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

    /// <summary>
    /// Gets the canonical URL for this page.
    /// </summary>
    /// <returns></returns>
    private string GetCanonicalUri()
    {
        if (IsApi && DocumentedType != null)
        {
            // A lowercase name can resolve to another type. The trailing slash keeps the host from treating a qualified name as a file.
            var apiRoute = SitemapGenerator.GetApiRoute(DocumentedType) ?? $"/api/{Uri.EscapeDataString(DocumentedType.Key)}/";
            return $"https://mudblazor.com{apiRoute}";
        }

        var relativePath = NavigationManager.ToBaseRelativePath(NavigationManager.Uri).Split('?', '#')[0].Trim('/');
        if (string.IsNullOrEmpty(relativePath))
        {
            return "https://mudblazor.com/";
        }

        // Announcement IDs are case-sensitive.
        const string Announcements = "mud/announcements/";
        if (relativePath.StartsWith(Announcements, StringComparison.OrdinalIgnoreCase))
        {
            return $"https://mudblazor.com/{Announcements}{relativePath[Announcements.Length..]}";
        }

        var normalizedPath = string.Join('/', relativePath
            .Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Select(segment => Uri.EscapeDataString(Uri.UnescapeDataString(segment).ToLowerInvariant())));

        return $"https://mudblazor.com/{normalizedPath}";
    }
}
