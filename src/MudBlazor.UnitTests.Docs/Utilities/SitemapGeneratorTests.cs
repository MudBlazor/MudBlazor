// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Xml.Linq;
using AwesomeAssertions;
using MudBlazor.Docs.Models;
using MudBlazor.Docs.Services;
using MudBlazor.Docs.Utilities;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Docs.Utilities;

[TestFixture]
public class SitemapGeneratorTests
{
    [Test]
    public void Generate_ProducesValidSitemapXmlWithDocsAndApiRoutes()
    {
        var menuService = new MenuService();

        var xml = SitemapGenerator.Generate(menuService);
        var document = XDocument.Parse(xml);
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";

        document.Root.Should().NotBeNull();
        document.Root!.Name.Should().Be(ns + "urlset");

        var urls = document.Root.Elements(ns + "url")
            .Select(element => element.Element(ns + "loc")!.Value)
            .ToList();

        urls.Should().OnlyHaveUniqueItems();
        urls.Should().Contain("https://mudblazor.com/");
        urls.Should().Contain("https://mudblazor.com/getting-started/installation");
        urls.Should().Contain("https://mudblazor.com/components/button");
        urls.Should().Contain("https://mudblazor.com/components/datagrid");
        urls.Should().Contain("https://mudblazor.com/components/barchart");
        urls.Should().Contain("https://mudblazor.com/utilities/border-radius");
        urls.Should().Contain("https://mudblazor.com/api/mudbutton");
        urls.Should().Contain("https://mudblazor.com/api/muddatagrid");
        urls.Should().Contain("https://mudblazor.com/api/systemtextjsondeepclonestrategy");
        urls.Should().Contain("https://mudblazor.com/api/tablecontext");
        urls.Should().Contain("https://mudblazor.com/api/tablecontext%601");
    }

    [Test]
    public void GetUrls_ExcludesTemplatesExamplesIframesParametersAndLegacyAliases()
    {
        var menuService = new MenuService();

        var urls = SitemapGenerator.GetUrls(menuService);

        urls.Should().NotContain(url => url.Contains('{'));
        urls.Should().NotContain(url => url.Contains("/iframe/", StringComparison.OrdinalIgnoreCase));
        urls.Should().NotContain(url => url.Contains("/getting-started/wireframes/", StringComparison.OrdinalIgnoreCase));
        urls.Should().NotContain("https://mudblazor.com/components/componentname");
        urls.Should().NotContain("https://mudblazor.com/components/chart-essentials/chartoptions");
        urls.Should().NotContain("https://mudblazor.com/components/bar");
        urls.Should().NotContain("https://mudblazor.com/features/border-radius");
    }

    [Test]
    public void GetUrls_EveryApiRouteResolvesToDocumentedType()
    {
        const string ApiPrefix = "https://mudblazor.com/api/";
        var menuService = new MenuService();

        var apiUrls = SitemapGenerator.GetUrls(menuService)
            .Where(url => url.StartsWith(ApiPrefix, StringComparison.Ordinal))
            .ToList();

        apiUrls.Should().NotBeEmpty();

        var resolvedTypes = new HashSet<DocumentedType>();
        foreach (var apiUrl in apiUrls)
        {
            var typeSegment = Uri.UnescapeDataString(apiUrl[ApiPrefix.Length..]);
            var documentedType = ApiDocumentation.GetType(typeSegment);
            documentedType.Should().NotBeNull($"sitemap URL '{apiUrl}' must resolve to a documented type instead of rendering 404");
            resolvedTypes.Add(documentedType!).Should().BeTrue($"sitemap URL '{apiUrl}' should not duplicate another API URL's target type");
        }
    }
}
