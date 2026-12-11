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
using MudBlazor.Docs.Models;
using MudBlazor.Docs.Services;
using MudBlazor.UnitTests.Mocks;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Docs.Documentation;

[TestFixture]
public sealed class CanonicalUrlAndMetaDescriptionTests : BunitTest
{
    [Test]
    public void DocumentedType_ApiUrl_IsLowercaseAndCollisionSafe()
    {
        ApiDocumentation.GetType("MudBlazor.MudDataGrid`1").ApiUrl.Should().Be("/api/muddatagrid");
        ApiDocumentation.GetType("MudBlazor.MudAlert").ApiUrl.Should().Be("/api/mudalert");
        ApiDocumentation.GetType("MudBlazor.DialogParameters").ApiUrl.Should().Be("/api/dialogparameters");
        ApiDocumentation.GetType("MudBlazor.DialogParameters`1").ApiUrl.Should().Be("/api/dialogparameters`1");

        foreach (var type in ApiDocumentation.Types.Values)
        {
            type.ApiUrl.Should().StartWith("/api/");
            type.ApiUrl.Should().Be(type.ApiUrl.ToLowerInvariant());
        }
    }

    [TestCase("api/MudDataGrid`1?x=1#top", true, "MudDataGrid`1", "https://mudblazor.com/api/muddatagrid")]
    [TestCase("components/HeatMap?foo=1", false, null, "https://mudblazor.com/components/heatmapchart")]
    [TestCase("features/spacing", false, null, "https://mudblazor.com/utilities/spacing")]
    [TestCase("docs", false, null, "https://mudblazor.com/docs/overview")]
    [TestCase("components/snackbar/", false, null, "https://mudblazor.com/components/snackbar")]
    public void DocsPageHeader_CanonicalUri_NormalizesApiAliasAndQueryVariants(string path, bool isApi, string component, string expectedCanonical)
    {
        RegisterDocsPageServices();
        var navigationManager = Context.Services.GetRequiredService<NavigationManager>();
        navigationManager.NavigateTo(path);

        var headOutlet = Context.Render<HeadOutlet>();
        Context.Render<DocsPage>(page => page.AddChildContent<DocsPageHeader>(parameters => parameters
            .Add(x => x.Title, "Test")
            .Add(x => x.IsApi, isApi)
            .Add(x => x.Component, component)));

        headOutlet.Find("link[rel='canonical']").GetAttribute("href").Should().Be(expectedCanonical);
    }

    [Test]
    public void DocsPageHeader_MetaDescriptions_StripXmlDocTagsWhileKeepingApiTextLinks()
    {
        RegisterDocsPageServices();

        var headOutlet = Context.Render<HeadOutlet>();
        var comp = Context.Render<DocsPage>(page => page.AddChildContent<DocsPageHeader>(parameters => parameters
            .Add(x => x.Title, "AlignItems")
            .Add(x => x.IsApi, true)
            .Add(x => x.Component, "AlignItems")));

        var expectedDescription = "The vertical alignment applied to items in a MudStack or MudDataGrid<T>.";

        headOutlet.Find("meta[name='description']").GetAttribute("content").Should().Be(expectedDescription);
        headOutlet.Find("meta[property='og:description']").GetAttribute("content").Should().Be(expectedDescription);
        headOutlet.Find("meta[name='twitter:description']").GetAttribute("content").Should().Be(expectedDescription);

        comp.Markup.Should().Contain("href=\"/api/mudstack\"");
        comp.Markup.Should().Contain("href=\"/api/muddatagrid\"");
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
