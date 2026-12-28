// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using MudBlazor.Docs.Components;
using MudBlazor.Docs.Models;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Docs.Documentation;

/// <summary>
/// Tests for the <see cref="ApiMemberTable"/> component.
/// </summary>
[TestFixture]
public sealed class ApiSeeAlsoLinksTests : BunitTest
{
    public override void Setup()
    {
        base.Setup();
        Context.SetRendererInfo(new RendererInfo("WebAssembly", isInteractive: true));
    }

    /// <summary>
    /// Renders <see cref="ApiMemberTableMode.SeeAlso"/> when see-also links exist.
    /// </summary>
    /// <remarks>
    /// At the time of writing this test, there are see-also links for <see cref="MudButton"/>.
    /// </remarks>
    [Test]
    public void ApiSeeAlsoLinks_RenderSeeAlso_WhenExisting()
    {
        // Get a type with see-also links
        var mudButton = ApiDocumentation.GetType("MudBlazor.MudButton");
        using var comp = Context.Render<ApiSeeAlsoLinks>(parameters => parameters.Add(x => x.Type, mudButton));

        comp.Markup.Should().Contain("<a href=\"/api/MudButtonGroup\"", "There should be a see-also link to MudButtonGroup");

        comp.Markup.Should().Contain("class=\"mud-typography mud-link mud-primary-text mud-link-underline-hover mud-typography-caption docs-link docs-code docs-code-primary\">MudButtonGroup</a>", "There should be a see-also link to MudButtonGroup");

        comp.Markup.Should().NotContain("<div class=\"mud-alert-message\">No see-also links match the current filters.</div>", "There should NOT be a message saying no members are found");
    }

    /// <summary>
    /// Renders the empty state in <see cref="ApiMemberTableMode.SeeAlso"/> when no see-also links exist.
    /// </summary>
    /// <remarks>
    /// At the time of writing this test, there are no see-also links for <see cref="MudAlert"/>.
    /// </remarks>
    [Test]
    public void ApiSeeAlsoLinks_RenderSeeAlso_WhenNotExisting()
    {
        // Get a type with no see-also links
        var mudAlert = ApiDocumentation.GetType("MudBlazor.MudAlert");
        using var comp = Context.Render<ApiSeeAlsoLinks>(parameters => parameters.Add(x => x.Type, mudAlert));

        comp.Markup.Should().NotContain("<div class=\"mud-alert-message\">No see-also links match the current filters.</div>", "the current assertion expects no empty-state message");
    }
}
