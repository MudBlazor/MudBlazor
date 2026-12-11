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
using MudBlazor.Docs.Services.Notifications;
using MudBlazor.UnitTests.Mocks;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Docs.Documentation;

/// <summary>
/// Tests canonical URLs, API route generation, and plain-text meta descriptions in docs headers.
/// </summary>
[TestFixture]
public sealed class CanonicalUrlAndMetaDescriptionTests : BunitTest
{
    /// <summary>
    /// Verifies that every documented type produces a collision-safe API URL that round-trips back to the same type.
    /// </summary>
    [Test]
    public void DocumentedType_ApiUrl_RoundTripsEveryDocumentedType()
    {
        ApiDocumentation.GetType("MudBlazor.MudDataGrid`1").ApiUrl.Should().Be("/api/muddatagrid");
        ApiDocumentation.GetType("MudBlazor.MudAlert").ApiUrl.Should().Be("/api/mudalert");
        ApiDocumentation.GetType("MudBlazor.DialogParameters").ApiUrl.Should().Be("/api/dialogparameters");
        ApiDocumentation.GetType("MudBlazor.DialogParameters`1").ApiUrl.Should().Be("/api/dialogparameters`1");
        ApiDocumentation.GetType("MudBlazor.Snackbar").ApiUrl.Should().Be("/api/Snackbar");
        ApiDocumentation.GetType("MudBlazor.Position").ApiUrl.Should().Be("/api/Position");

        foreach (var type in ApiDocumentation.Types.Values)
        {
            type.ApiUrl.Should().StartWith("/api/");

            var slug = type.ApiUrl["/api/".Length..];
            ApiDocumentation.GetType(slug).Should().BeSameAs(type);

            if (ReferenceEquals(ApiDocumentation.GetType(slug.ToLowerInvariant()), type))
            {
                type.ApiUrl.Should().Be(type.ApiUrl.ToLowerInvariant());
            }
        }
    }

    /// <summary>
    /// Verifies that canonical links normalize API aliases, route aliases, query strings, fragments, and trailing slashes.
    /// </summary>
    [TestCase("api/MudDataGrid`1?x=1#top", true, "MudDataGrid`1", "https://mudblazor.com/api/muddatagrid")]
    [TestCase("components/HeatMap?foo=1", false, null, "https://mudblazor.com/components/heatmapchart")]
    [TestCase("features/spacing", false, null, "https://mudblazor.com/utilities/spacing")]
    [TestCase("docs", false, null, "https://mudblazor.com/docs/overview")]
    [TestCase("components/snackbar/", false, null, "https://mudblazor.com/components/snackbar")]
    [TestCase("mud/announcements/Announcement_v9_GA", false, null, "https://mudblazor.com/mud/announcements/announcement_v9_ga")]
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

    /// <summary>
    /// Verifies that meta descriptions strip XML doc tags while rendered header subtitles keep interactive API links.
    /// </summary>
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

    /// <summary>
    /// Verifies that component page headers link generic child types to their clean API URLs without backtick arity suffixes.
    /// </summary>
    [Test]
    public void DocsPageHeader_ComponentChildTypes_UseCleanApiUrlsWithoutBackticks()
    {
        RegisterDocsPageServices();

        var comp = Context.Render<DocsPage>(page => page.AddChildContent<DocsPageHeader>(parameters => parameters
            .Add(x => x.Title, "DataGrid")
            .Add(x => x.Component, "MudDataGrid")));

        var apiLinks = comp.FindAll(".docs-page-apilinks a")
            .Select(element => element.GetAttribute("href"))
            .ToList();

        apiLinks.Should().Contain("/api/muddatagrid");
        apiLinks.Should().Contain("/api/column");
        apiLinks.Should().Contain("/api/muddatagridpager");
        apiLinks.Should().OnlyContain(href => !href.Contains('`'));
    }

    /// <summary>
    /// Verifies that every preloaded announcement resolves by its lowercase canonical URL slug as well as its original ID.
    /// </summary>
    [Test]
    public async Task InMemoryNotificationService_GetMessageById_MatchesLowercaseCanonicalSlug()
    {
        var notificationService = new InMemoryNotificationService(new Mock<IBrowserStorage>().Object);
        notificationService.Preload();

        var notifications = await notificationService.GetNotifications();
        notifications.Should().NotBeEmpty();

        foreach (var message in notifications.Keys)
        {
            (await notificationService.GetMessageById(message.Id)).Should().BeSameAs(message);
            (await notificationService.GetMessageById(message.Id.ToLowerInvariant())).Should().BeSameAs(message);
        }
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
