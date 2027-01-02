// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor.Docs.Components;
using MudBlazor.Docs.Services;
using MudBlazor.UnitTests.Mocks;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Docs.Components;

/// <summary>
/// Tests page titles and heading markup rendered by <see cref="DocsPageHeader"/>.
/// </summary>
[TestFixture]
public sealed class DocsPageHeaderTitleTests : BunitTest
{
    /// <summary>
    /// Normalizes static routes while preserving case-sensitive announcement IDs.
    /// </summary>
    [TestCase("/Mud/Announcements/Announcement_v9_GA/?ref=docs#details", "https://mudblazor.com/mud/announcements/Announcement_v9_GA")]
    [TestCase("/components/button?utm_source=docs#loading", "https://mudblazor.com/components/button")]
    [TestCase("/Components/Button/", "https://mudblazor.com/components/button")]
    [TestCase("/", "https://mudblazor.com/")]
    public void CanonicalUrlNormalizesCasingTrailingSlashQueryAndFragment(string requestPath, string expectedCanonical)
    {
        RegisterDocsPageServices();
        Context.Services.GetRequiredService<NavigationManager>().NavigateTo(requestPath);
        var headOutlet = Context.Render<HeadOutlet>();

        Context.Render<DocsPage>(page => page.AddChildContent<DocsPageHeader>(parameters => parameters
            .Add(x => x.Title, "Button")));

        headOutlet.Find("link[rel='canonical']").GetAttribute("href").Should().Be(expectedCanonical);
        headOutlet.Find("meta[property='og:url']").GetAttribute("content").Should().Be(expectedCanonical);
    }

    /// <summary>
    /// Uses the sitemap route when it identifies the same type, otherwise keeps the qualified name.
    /// </summary>
    [TestCase("/api/Position", "Position", "https://mudblazor.com/api/MudBlazor.Position/")]
    [TestCase("/api/Snackbar", "Snackbar", "https://mudblazor.com/api/MudBlazor.Snackbar/")]
    [TestCase("/api/snackbar", "snackbar", "https://mudblazor.com/api/mudsnackbarprovider")]
    [TestCase("/api/MudDataGrid", "MudDataGrid", "https://mudblazor.com/api/muddatagrid")]
    [TestCase("/api/MudDataGrid%601", "MudDataGrid`1", "https://mudblazor.com/api/muddatagrid")]
    [TestCase("/api/MudDataGrid`1", "MudDataGrid`1", "https://mudblazor.com/api/muddatagrid")]
    [TestCase("/api/DialogParameters%601", "DialogParameters`1", "https://mudblazor.com/api/dialogparameters%601")]
    [TestCase("/api/DialogParameters`1", "DialogParameters`1", "https://mudblazor.com/api/dialogparameters%601")]
    [TestCase("/api/TableContext", "TableContext", "https://mudblazor.com/api/tablecontext")]
    [TestCase("/api/TableContext%601", "TableContext`1", "https://mudblazor.com/api/tablecontext%601")]
    public void ApiCanonicalUrlIdentifiesTheDocumentedType(string requestPath, string component, string expectedCanonical)
    {
        RegisterDocsPageServices();
        Context.Services.GetRequiredService<NavigationManager>().NavigateTo(requestPath);
        var headOutlet = Context.Render<HeadOutlet>();

        Context.Render<DocsPage>(page => page.AddChildContent<DocsPageHeader>(parameters => parameters
            .Add(x => x.Title, component)
            .Add(x => x.IsApi, true)
            .Add(x => x.Component, component)));

        headOutlet.Find("link[rel='canonical']").GetAttribute("href").Should().Be(expectedCanonical);
        headOutlet.Find("meta[property='og:url']").GetAttribute("content").Should().Be(expectedCanonical);
    }

    /// <summary>
    /// Verifies that component pages include Blazor and Component in the page title and render the header title as an h1 element.
    /// </summary>
    [Test]
    public void ComponentPage_IncludesBlazorAndComponentInTitleAndRendersH1()
    {
        RegisterDocsPageServices();

        var headOutlet = Context.Render<HeadOutlet>();
        var comp = Context.Render<DocsPage>(page => page.AddChildContent<DocsPageHeader>(parameters => parameters
            .Add(x => x.Title, "DataGrid")
            .Add(x => x.Component, "MudDataGrid`1")));

        headOutlet.Find("meta[property='og:title']").GetAttribute("content").Should().Be("Blazor DataGrid Component - MudBlazor");
        headOutlet.Find("meta[name='twitter:title']").GetAttribute("content").Should().Be("Blazor DataGrid Component - MudBlazor");
        comp.Find(".docs-page-header h1.mud-typography-h4").TextContent.Should().Be("DataGrid");
    }

    /// <summary>
    /// Verifies that non-component documented pages include Blazor in the title without appending Component.
    /// </summary>
    [Test]
    public void NonComponentDocumentedType_IncludesBlazorWithoutComponentSuffix()
    {
        RegisterDocsPageServices();

        var headOutlet = Context.Render<HeadOutlet>();
        Context.Render<DocsPage>(page => page.AddChildContent<DocsPageHeader>(parameters => parameters
            .Add(x => x.Title, "Snackbar")
            .Add(x => x.Component, "SnackbarService")));

        headOutlet.Find("meta[property='og:title']").GetAttribute("content").Should().Be("Blazor Snackbar - MudBlazor");
    }

    /// <summary>
    /// Verifies that API documentation pages append API to the rendered page title.
    /// </summary>
    [Test]
    public void ApiPage_AppendsApiSuffixToTitle()
    {
        RegisterDocsPageServices();

        var headOutlet = Context.Render<HeadOutlet>();
        Context.Render<DocsPage>(page => page.AddChildContent<DocsPageHeader>(parameters => parameters
            .Add(x => x.Title, "MudDataGrid<T> Component")
            .Add(x => x.IsApi, true)
            .Add(x => x.Component, "MudDataGrid`1")));

        headOutlet.Find("meta[property='og:title']").GetAttribute("content").Should().Be("MudDataGrid<T> Component API - MudBlazor");
    }

    /// <summary>
    /// Verifies that general documentation pages without an associated component keep the plain title format.
    /// </summary>
    [Test]
    public void GeneralDocsPage_PreservesPlainTitleFormat()
    {
        RegisterDocsPageServices();

        var headOutlet = Context.Render<HeadOutlet>();
        Context.Render<DocsPage>(page => page.AddChildContent<DocsPageHeader>(parameters => parameters
            .Add(x => x.Title, "Installation")));

        headOutlet.Find("meta[property='og:title']").GetAttribute("content").Should().Be("Installation - MudBlazor");
    }

    [TestCase(null, "h5")]
    [TestCase("h2", "h2")]
    public void SectionTitleKeepsTypographyAndAnchor(string tag, string expectedTag)
    {
        RegisterDocsPageServices();

        var page = Context.Render<DocsPage>(p => p.AddChildContent<DocsPageSection>(section =>
            section.AddChildContent<SectionHeader>(header => header
                .Add(x => x.Title, "Where to ask")
                .Add(x => x.TitleTag, tag))));

        page.Find($"#where-to-ask {expectedTag}.mud-typography-h5").TextContent.Trim().Should().Be("Where to ask");
    }

    [TestCase(false, int.MaxValue)]
    [TestCase(true, RenderQueueService.DefaultCapacity)]
    [TestCase(true, int.MaxValue)]
    public void NestedSectionAnchor_IncludesParentTitleOnFirstRender(bool isInteractive, int queueCapacity)
    {
        RegisterDocsPageServices();
        Context.Services.AddSingleton<IRenderQueueService>(new RenderQueueService { Capacity = queueCapacity });
        Context.SetRendererInfo(new RendererInfo(isInteractive ? "WebAssembly" : "Static", isInteractive));

        var page = Context.Render<DocsPage>(p => p.AddChildContent<DocsPageSection>(parent => parent
            .AddChildContent<SectionHeader>(header => header.Add(x => x.Title, "Customized Buttons"))
            .AddChildContent<DocsPageSection>(child => child
                .AddChildContent<SectionHeader>(header => header.Add(x => x.Title, "Loading Button")))));

        page.Find("#customized-buttons-loading-button").TextContent.Should().Contain("Loading Button");
    }

    [Test]
    public void MissingApiType_IsNotIndexedOrServedAsASuccessfulPage()
    {
        RegisterDocsPageServices();
        var notifier = new Mock<IDocsNotFoundNotifier>();
        Context.Services.AddSingleton(notifier.Object);
        Context.SetRendererInfo(new RendererInfo("Static", isInteractive: false));
        var head = Context.Render<HeadOutlet>();

        Context.Render<MudBlazor.Docs.Pages.Api.Api>(p => p.Add(x => x.TypeName, "MissingComponent"));

        notifier.Verify(x => x.NotifyNotFound(), Times.Once);
        head.Find("meta[name='robots']").GetAttribute("content").Should().Be("noindex");
    }

    /// <summary>
    /// Registers the services required to render <see cref="DocsPage"/> and <see cref="DocsPageHeader"/> in unit tests.
    /// </summary>
    private void RegisterDocsPageServices()
    {
        var menuService = new MenuService();
        Context.Services.AddSingleton<IMenuService>(menuService);
        Context.Services.AddSingleton<IApiLinkService>(new ApiLinkService(menuService));
        Context.Services.AddSingleton<IRenderQueueService>(new RenderQueueService());
        Context.Services.AddSingleton<IDocsNavigationService>(new Mock<IDocsNavigationService>().Object);
        Context.Services.AddSingleton<IDocsJsApiService, MockDocsJsApiService>();
        Context.Services.AddSingleton<IAdBlockDetectionService, MockAdBlockDetectionService>();
    }
}
