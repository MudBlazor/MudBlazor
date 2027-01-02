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
public sealed class ApiMemberTableTests : BunitTest
{
    public override void Setup()
    {
        base.Setup();
        Context.SetRendererInfo(new RendererInfo("WebAssembly", isInteractive: true));
    }

    /// <summary>
    /// Toolbar filter and grouping controls are disabled during static prerendering.
    /// </summary>
    [Test]
    public void ToolbarControls_AreDisabled_WhenStaticPrerendering()
    {
        Context.SetRendererInfo(new RendererInfo("Static", isInteractive: false));
        var mudAlert = ApiDocumentation.GetType("MudBlazor.MudAlert");
        using var comp = Context.Render<ApiMemberTable>(parameters => parameters
            .Add(x => x.Type, mudAlert)
            .Add(x => x.Mode, ApiMemberTableMode.Properties));

        comp.Find("input[placeholder='Search members']").HasAttribute("disabled").Should().BeTrue();
        comp.Find(".docs-content-api-table-toolbar-configuration-container input[type='checkbox']").HasAttribute("disabled").Should().BeTrue();
        comp.Find(".docs-content-api-grouping").ClassList.Should().Contain("mud-disabled");
    }

    /// <summary>
    /// Renders the empty-state message for a missing type.
    /// </summary>
    [Test]
    public void ApiMemberTable_RenderMissingType()
    {
        using var comp = Context.Render<ApiMemberTable>(parameters => parameters.Add(x => x.Type, null));

        comp.Markup.Should().Contain("<div class=\"mud-alert-message\">No members match the current filters.</div>", "There should be a message saying no members are found");
    }

    /// <summary>
    /// Renders the empty-state message in <see cref="ApiMemberTableMode.None"/>.
    /// </summary>
    [Test]
    public void ApiMemberTable_RenderNoneMode()
    {
        var mudAlert = ApiDocumentation.GetType("MudBlazor.MudAlert");
        using var comp = Context.Render<ApiMemberTable>(parameters => parameters
            .Add(x => x.Type, mudAlert)
            .Add(x => x.Mode, ApiMemberTableMode.None));

        comp.Markup.Should().Contain("<div class=\"mud-alert-message\">No members match the current filters.</div>", "There should be a message saying no members are found");
    }

    /// <summary>
    /// Renders <see cref="ApiMemberTableMode.Properties"/> with protected properties shown.
    /// </summary>
    [Test]
    public void ApiMemberTable_RenderProperties_WithProtected()
    {
        // Get a type with protected properties
        var mudAlert = ApiDocumentation.GetType("MudBlazor.MudAlert");
        using var comp = Context.Render<ApiMemberTable>(parameters => parameters
            .Add(x => x.Type, mudAlert)
            .Add(x => x.Mode, ApiMemberTableMode.Properties)
            .Add(x => x.ShowProtected, true));

        comp.Markup.Should().NotContain("<div class=\"mud-alert-message\">No members match the current filters.</div>", "There should NOT be a message saying no members are found");

        comp.Markup.Should().Contain("<span class=\"mud-typography mud-typography-body1\">Show Protected</span>", "There should be a switch for protected properties");

        comp.FindAll("td#Classname").Should().ContainSingle("The \"Classname\" protected property should be visible");
    }

    /// <summary>
    /// Renders <see cref="ApiMemberTableMode.Properties"/> with protected properties hidden.
    /// </summary>
    [Test]
    public void ApiMemberTable_RenderProperties_WithoutProtected()
    {
        // Get a type without protected properties
        var mudAlert = ApiDocumentation.GetType("MudBlazor.MudAlert");
        using var comp = Context.Render<ApiMemberTable>(parameters => parameters
            .Add(x => x.Type, mudAlert)
            .Add(x => x.Mode, ApiMemberTableMode.Properties)
            .Add(x => x.ShowProtected, false));

        comp.Markup.Should().NotContain("<div class=\"mud-alert-message\">No members match the current filters.</div>", "There should NOT be a message saying no members are found");

        comp.Markup.Should().Contain("<span class=\"mud-typography mud-typography-body1\">Show Protected</span>", "There should be a switch for protected properties");

        comp.FindAll("td#Classname").Should().BeEmpty("The \"Classname\" protected property should NOT be visible");
    }

    /// <summary>
    /// Renders <see cref="ApiMemberTableMode.Methods"/> with protected methods shown.
    /// </summary>
    [Test]
    public void ApiMemberTable_RenderMethods_WithProtected()
    {
        // Get a type without protected methods
        var mudAutocomplete = ApiDocumentation.GetType("MudBlazor.MudAutocomplete`1");
        using var comp = Context.Render<ApiMemberTable>(parameters => parameters
            .Add(x => x.Type, mudAutocomplete)
            .Add(x => x.Mode, ApiMemberTableMode.Methods)
            .Add(x => x.ShowProtected, true));

        comp.Markup.Should().NotContain("<div class=\"mud-alert-message\">No members match the current filters.</div>", "There should NOT be a message saying no members are found");

        comp.Markup.Should().Contain("<span class=\"mud-typography mud-typography-body1\">Show Protected</span>", "There should be a switch for protected properties");

        comp.FindAll("td#BeginValidateAsync").Should().ContainSingle("The \"BeginValidateAsync\" protected method should be visible");
    }

    /// <summary>
    /// Renders <see cref="ApiMemberTableMode.Methods"/> with protected methods hidden.
    /// </summary>
    [Test]
    public void ApiMemberTable_RenderMethods_WithoutProtected()
    {
        // Get a type without protected methods
        var mudAutocomplete = ApiDocumentation.GetType("MudBlazor.MudAutocomplete`1");
        using var comp = Context.Render<ApiMemberTable>(parameters => parameters
            .Add(x => x.Type, mudAutocomplete)
            .Add(x => x.Mode, ApiMemberTableMode.Methods)
            .Add(x => x.ShowProtected, false));

        comp.Markup.Should().NotContain("<div class=\"mud-alert-message\">No members match the current filters.</div>", "There should NOT be a message saying no members are found");

        comp.Markup.Should().Contain("<span class=\"mud-typography mud-typography-body1\">Show Protected</span>", "There should be a switch for protected properties");

        comp.FindAll("td#BeginValidateAsync").Should().BeEmpty("The \"BeginValidateAsync\" protected method should NOT be visible");
    }

    /// <summary>
    /// Renders <see cref="ApiMemberTableMode.Fields"/> with protected fields shown.
    /// </summary>
    [Test]
    public void ApiMemberTable_RenderFields_WithProtected()
    {
        // Get a type with protected fields
        var mudBaseDatePicker = ApiDocumentation.GetType("MudBlazor.MudBaseDatePicker");
        using var comp = Context.Render<ApiMemberTable>(parameters => parameters
            .Add(x => x.Type, mudBaseDatePicker)
            .Add(x => x.Mode, ApiMemberTableMode.Fields)
            .Add(x => x.ShowProtected, true));

        comp.Markup.Should().NotContain("<div class=\"mud-alert-message\">No members match the current filters.</div>", "There should NOT be a message saying no members are found");

        comp.Markup.Should().Contain("<span class=\"mud-typography mud-typography-body1\">Show Protected</span>", "There should be a switch for protected properties");

        comp.FindAll("td#CurrentView").Should().ContainSingle("The \"CurrentView\" protected field should be visible");
    }

    /// <summary>
    /// Renders <see cref="ApiMemberTableMode.Fields"/> with protected fields hidden.
    /// </summary>
    [Test]
    public void ApiMemberTable_RenderFields_WithoutProtected()
    {
        // Get a type without protected fields
        var mudBaseDatePicker = ApiDocumentation.GetType("MudBlazor.MudBaseDatePicker");
        using var comp = Context.Render<ApiMemberTable>(parameters => parameters
            .Add(x => x.Type, mudBaseDatePicker)
            .Add(x => x.Mode, ApiMemberTableMode.Fields)
            .Add(x => x.ShowProtected, false));

        comp.Markup.Should().Contain("<div class=\"mud-alert-message\">No members match the current filters.</div>", "There should be a message saying no members are found  (since the protected field was the ONLY field)");

        comp.Markup.Should().Contain("<span class=\"mud-typography mud-typography-body1\">Show Protected</span>", "There should be a switch for protected properties");

        comp.FindAll("td#CurrentView").Should().BeEmpty("The \"CurrentView\" protected field should NOT be visible");
    }

    /// <summary>
    /// Renders <see cref="ApiMemberTableMode.Events"/> for a type with events.
    /// </summary>
    /// <remarks>
    /// At the time of writing this test, there are no protected events in the entire MudBlazor library.
    /// </remarks>
    [Test]
    public void ApiMemberTable_RenderEvents()
    {
        // Get a type with events
        var mudDataGrid = ApiDocumentation.GetType("MudBlazor.MudDataGrid`1");
        using var comp = Context.Render<ApiMemberTable>(parameters => parameters
            .Add(x => x.Type, mudDataGrid)
            .Add(x => x.Mode, ApiMemberTableMode.Events));

        comp.Markup.Should().NotContain("<div class=\"mud-alert-message\">No members match the current filters.</div>", "There should NOT be a message saying no members are found");
    }

    /// <summary>
    /// Renders <see cref="ApiMemberTableMode.Globals"/> for a type with globals.
    /// </summary>
    /// <remarks>
    /// At the time of writing this test, there are globals for <see cref="MudMenu"/>.
    /// </remarks>
    [Test]
    public void ApiMemberTable_RenderGlobals_WhenExisting()
    {
        // Get a type with globals
        var mudMenu = ApiDocumentation.GetType("MudBlazor.MudMenu");
        using var comp = Context.Render<ApiMemberTable>(parameters => parameters
            .Add(x => x.Type, mudMenu)
            .Add(x => x.Mode, ApiMemberTableMode.Globals));

        comp.Markup.Should().NotContain("<div class=\"mud-alert-message\">No members match the current filters.</div>", "There should NOT be a message saying no members are found");
    }

    /// <summary>
    /// Renders the empty state in <see cref="ApiMemberTableMode.Globals"/> when no globals exist.
    /// </summary>
    /// <remarks>
    /// At the time of writing this test, there are NO globals for <see cref="MudAlert"/>.
    /// </remarks>
    [Test]
    public void ApiMemberTable_RenderGlobals_WhenNotExisting()
    {
        // Get a type with no globals
        var mudAlert = ApiDocumentation.GetType("MudBlazor.MudAlert");
        using var comp = Context.Render<ApiMemberTable>(parameters => parameters
            .Add(x => x.Type, mudAlert)
            .Add(x => x.Mode, ApiMemberTableMode.Globals));

        comp.Markup.Should().Contain("<div class=\"mud-alert-message\">No members match the current filters.</div>", "There should be a message saying no members are found");
    }
}
