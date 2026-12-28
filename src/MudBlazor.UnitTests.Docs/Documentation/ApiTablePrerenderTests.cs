// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using AngleSharp.Html.Parser;
using AwesomeAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging.Abstractions;
using MudBlazor.Docs.Components;
using MudBlazor.Docs.Models;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Docs.Documentation;

[TestFixture]
public sealed class ApiTablePrerenderTests : BunitTest
{
    [Test]
    public async Task StaticRender_ShowsPublicProperties()
    {
        await using var renderer = new HtmlRenderer(Context.Services, NullLoggerFactory.Instance);
        var html = await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var result = await renderer.RenderComponentAsync<ApiMemberTable>(ParameterView.FromDictionary(new Dictionary<string, object>
            {
                [nameof(ApiMemberTable.Type)] = ApiDocumentation.GetType("MudBlazor.MudAlert"),
                [nameof(ApiMemberTable.Mode)] = ApiMemberTableMode.Properties,
            }));
            return result.ToHtmlString();
        });

        var document = new HtmlParser().ParseDocument(html);
        document.QuerySelector("td#Severity").Should().NotBeNull();
        document.QuerySelector("td#Classname").Should().BeNull();
    }

    [Test]
    public async Task StaticRender_ShowsFirstPageOfTypesInNameOrder()
    {
        await using var renderer = new HtmlRenderer(Context.Services, NullLoggerFactory.Instance);
        var html = await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var result = await renderer.RenderComponentAsync<ApiTypeTable>();
            return result.ToHtmlString();
        });

        var document = new HtmlParser().ParseDocument(html);
        var expected = ApiDocumentation.Types.Values.Select(type => type.Name).Order().Take(25);
        document.QuerySelectorAll("td[id]").Select(cell => cell.Id).Should().Equal(expected);
    }

    [Test]
    public async Task StaticRender_ShowsRelatedTypes()
    {
        await using var renderer = new HtmlRenderer(Context.Services, NullLoggerFactory.Instance);
        var html = await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var result = await renderer.RenderComponentAsync<ApiSeeAlsoLinks>(ParameterView.FromDictionary(new Dictionary<string, object>
            {
                [nameof(ApiSeeAlsoLinks.Type)] = ApiDocumentation.GetType("MudBlazor.MudButton"),
            }));
            return result.ToHtmlString();
        });

        var document = new HtmlParser().ParseDocument(html);
        document.QuerySelector("td a[href='/api/MudButtonGroup']").Should().NotBeNull();
    }
}
