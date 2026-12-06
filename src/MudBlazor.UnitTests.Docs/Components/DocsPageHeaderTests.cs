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
using NUnit.Framework;

namespace MudBlazor.UnitTests.Docs.Components;

[TestFixture]
public class DocsPageHeaderTests : BunitTest
{
    [Test]
    public void HeadContent_RendersMetadataAndStripsQueryAndFragmentFromCanonicalAndOgUrl()
    {
        Context.Services.AddSingleton(new Mock<IMenuService>().Object);
        var navigationManager = Context.Services.GetRequiredService<NavigationManager>();
        navigationManager.NavigateTo("components/button?force-prerender=true#variants");

        var headOutlet = Context.Render<HeadOutlet>();
        Context.Render<DocsPageHeader>(parameters => parameters
            .Add(x => x.Title, "Button")
            .Add(x => x.SubTitle, "Material Design buttons for Blazor"));

        headOutlet.Find("meta[name='description']").GetAttribute("content").Should().Be("Material Design buttons for Blazor");
        headOutlet.Find("meta[property='og:title']").GetAttribute("content").Should().Be("Button - MudBlazor");
        headOutlet.Find("meta[property='og:url']").GetAttribute("content").Should().Be("https://mudblazor.com/components/button");
        headOutlet.Find("meta[property='og:description']").GetAttribute("content").Should().Be("Material Design buttons for Blazor");
        headOutlet.Find("meta[name='twitter:title']").GetAttribute("content").Should().Be("Button - MudBlazor");
        headOutlet.Find("meta[name='twitter:description']").GetAttribute("content").Should().Be("Material Design buttons for Blazor");
        headOutlet.Find("link[rel='canonical']").GetAttribute("href").Should().Be("https://mudblazor.com/components/button");
        headOutlet.FindAll("meta[name='keywords']").Should().BeEmpty();
    }

    [Test]
    public void HeadContent_UsesDefaultDescriptionWhenSubTitleIsMissing()
    {
        Context.Services.AddSingleton(new Mock<IMenuService>().Object);
        var navigationManager = Context.Services.GetRequiredService<NavigationManager>();
        navigationManager.NavigateTo("docs/overview");

        var headOutlet = Context.Render<HeadOutlet>();
        Context.Render<DocsPageHeader>(parameters => parameters
            .Add(x => x.Title, "Overview"));

        headOutlet.Find("meta[name='description']").GetAttribute("content").Should().Contain("Material Design");
        headOutlet.Find("meta[property='og:description']").GetAttribute("content").Should().Contain("Material Design");
        headOutlet.Find("meta[name='twitter:description']").GetAttribute("content").Should().Contain("Material Design");
        headOutlet.Find("meta[property='og:url']").GetAttribute("content").Should().Be("https://mudblazor.com/docs/overview");
    }
}
