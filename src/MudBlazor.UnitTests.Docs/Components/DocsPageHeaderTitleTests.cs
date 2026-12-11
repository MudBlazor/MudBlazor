// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor.Docs.Components;
using MudBlazor.Docs.Services;
using MudBlazor.UnitTests.Mocks;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Docs.Components;

[TestFixture]
public sealed class DocsPageHeaderTitleTests : BunitTest
{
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

    [Test]
    public void GeneralDocsPage_PreservesPlainTitleFormat()
    {
        RegisterDocsPageServices();

        var headOutlet = Context.Render<HeadOutlet>();
        Context.Render<DocsPage>(page => page.AddChildContent<DocsPageHeader>(parameters => parameters
            .Add(x => x.Title, "Installation")));

        headOutlet.Find("meta[property='og:title']").GetAttribute("content").Should().Be("Installation - MudBlazor");
    }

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
