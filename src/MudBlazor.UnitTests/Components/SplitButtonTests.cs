using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;
using MudBlazor.Resources;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components;

[TestFixture]
public class SplitButtonTests : BunitTest
{
    /// <summary>
    /// A split button with no parameters renders a filled group with a primary button and a named arrow that opens a menu.
    /// </summary>
    [Test]
    public void DefaultRendering()
    {
        var comp = Context.Render<MudSplitButton>(parameters => parameters.Add(p => p.Label, "Save"));

        var root = comp.Find(".mud-split-button");
        root.GetAttribute("role").Should().Be("group");
        root.ClassList.Should().Contain(["mud-button-group-root", "mud-button-group-horizontal", "mud-button-group-override-styles", "mud-button-group-filled", "mud-button-group-filled-default", "mud-button-group-filled-size-medium"]);
        root.ClassList.Should().NotContain(["mud-button-group-rtl", "mud-button-group-disable-elevation", "mud-width-full"]);

        comp.Find(".mud-split-button-primary").TextContent.Trim().Should().Be("Save");

        var toggle = comp.Find(".mud-split-button-menu button");
        toggle.GetAttribute("aria-label").Should().Be("More options for Save");
        toggle.GetAttribute("aria-haspopup").Should().Be("menu");
        toggle.GetAttribute("aria-expanded").Should().Be("false");
        comp.FindComponent<MudIconButton>().Instance.Icon.Should().Be(Icons.Material.Filled.ArrowDropDown);
    }

    /// <summary>
    /// Clicking the primary button raises OnClick and leaves the menu closed.
    /// </summary>
    [Test]
    public async Task PrimaryClickRaisesOnClickWithoutOpeningMenu()
    {
        var clicks = 0;
        var comp = Context.Render<MudSplitButton>(parameters => parameters
            .Add(p => p.Label, "Save")
            .Add(p => p.OnClick, () => clicks++));

        await comp.Find(".mud-split-button-primary").ClickAsync();

        clicks.Should().Be(1);
        comp.Find(".mud-split-button-menu button").GetAttribute("aria-expanded").Should().Be("false");
    }

    /// <summary>
    /// Clicking the arrow opens the menu, and choosing an item runs only that item's action and closes the menu.
    /// </summary>
    [Test]
    public async Task ArrowOpensMenuAndItemRunsItsOwnAction()
    {
        var primaryClicks = 0;
        var itemClicks = 0;
        var provider = Context.Render<MudPopoverProvider>();
        var comp = Context.Render<MudSplitButton>(parameters => parameters
            .Add(p => p.Label, "Save")
            .Add(p => p.OnClick, () => primaryClicks++)
            .Add<MudMenuItem>(p => p.ChildContent, item => item
                .Add(i => i.Label, "Save as")
                .Add(i => i.OnClick, () => itemClicks++)));

        await comp.Find(".mud-split-button-menu button").ClickAsync();

        comp.Find(".mud-split-button-menu button").GetAttribute("aria-expanded").Should().Be("true");
        provider.Find(".mud-popover-open").ClassList.Should().Contain(["mud-popover-anchor-bottom-right", "mud-popover-top-right"]);

        await provider.Find(".mud-menu-item").ClickAsync();

        itemClicks.Should().Be(1);
        primaryClicks.Should().Be(0);
        comp.Find(".mud-split-button-primary").TextContent.Trim().Should().Be("Save");
        await comp.WaitForAssertionAsync(() => provider.FindAll(".mud-popover-open").Should().BeEmpty());
    }

    /// <summary>
    /// Disabled disables both the primary button and the arrow.
    /// </summary>
    [Test]
    public void DisabledDisablesBothButtons()
    {
        var comp = Context.Render<MudSplitButton>(parameters => parameters
            .Add(p => p.Label, "Save")
            .Add(p => p.Disabled, true));

        comp.Find(".mud-split-button-primary").HasAttribute("disabled").Should().BeTrue();
        comp.Find(".mud-split-button-menu button").HasAttribute("disabled").Should().BeTrue();
    }

    /// <summary>
    /// Appearance parameters set the button group classes the stylesheet uses for both buttons.
    /// </summary>
    [Test]
    public void AppearanceParametersSetClasses()
    {
        var comp = Context.Render<MudSplitButton>(parameters => parameters
            .Add(p => p.Variant, Variant.Outlined)
            .Add(p => p.Color, Color.Primary)
            .Add(p => p.Size, Size.Small)
            .Add(p => p.DropShadow, false)
            .Add(p => p.FullWidth, true)
            .Add(p => p.StartIcon, Icons.Material.Filled.Save)
            .Add(p => p.ToggleIcon, Icons.Material.Filled.ExpandMore));

        comp.Find(".mud-split-button").ClassList.Should().Contain(["mud-button-group-outlined", "mud-button-group-outlined-primary", "mud-button-group-outlined-size-small", "mud-button-group-disable-elevation", "mud-width-full"]);
        comp.FindComponent<MudButton>().Instance.StartIcon.Should().Be(Icons.Material.Filled.Save);
        comp.FindComponent<MudIconButton>().Instance.Icon.Should().Be(Icons.Material.Filled.ExpandMore);
    }

    /// <summary>
    /// A right-to-left layout flips the segments and opens the menu from the arrow's start edge.
    /// </summary>
    [Test]
    public async Task RightToLeftFlipsSegmentsAndMenu()
    {
        var provider = Context.Render<MudPopoverProvider>();
        var comp = Context.Render<CascadingValue<bool>>(parameters => parameters
            .Add(p => p.Name, "RightToLeft")
            .Add(p => p.Value, true)
            .AddChildContent<MudSplitButton>(split => split
                .Add(p => p.Label, "Save")
                .Add<MudMenuItem>(p => p.ChildContent, item => item.Add(i => i.Label, "Save as"))));

        comp.Find(".mud-split-button").ClassList.Should().Contain("mud-button-group-rtl");

        await comp.Find(".mud-split-button-menu button").ClickAsync();

        provider.Find(".mud-popover-open").ClassList.Should().Contain(["mud-popover-anchor-bottom-left", "mud-popover-top-left"]);
    }

    /// <summary>
    /// Without a label, the arrow falls back to a generic accessible name.
    /// </summary>
    [Test]
    public void ToggleAriaLabelFallsBackWithoutLabel()
    {
        var comp = Context.Render<MudSplitButton>(parameters => parameters.Add(p => p.StartIcon, Icons.Material.Filled.Save));

        comp.Find(".mud-split-button-menu button").GetAttribute("aria-label").Should().Be("More options");
    }

    /// <summary>
    /// The arrow's localized default name follows the label until ToggleAriaLabel overrides it.
    /// </summary>
    [Test]
    public async Task ToggleAriaLabelOverridesLocalizedDefault()
    {
        var interceptor = new Mock<ILocalizationInterceptor>();
        interceptor.Setup(x => x.Handle(LanguageResource.MudSplitButton_ToggleMenuFor, It.IsAny<object[]>()))
            .Returns((string key, object[] args) => new LocalizedString(key, $"Plus d’options pour {args[0]}"));
        Context.Services.AddSingleton(new InternalMudLocalizer(interceptor.Object));
        var comp = Context.Render<MudSplitButton>(parameters => parameters.Add(p => p.Label, "Enregistrer"));

        comp.Find(".mud-split-button-menu button").GetAttribute("aria-label").Should().Be("Plus d’options pour Enregistrer");

        await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.ToggleAriaLabel, "Choisir le format"));

        comp.Find(".mud-split-button-menu button").GetAttribute("aria-label").Should().Be("Choisir le format");
    }

    /// <summary>
    /// A caller's class, style, and attributes reach the group element.
    /// </summary>
    [Test]
    public void ForwardsClassStyleAndAttributes()
    {
        var comp = Context.Render<MudSplitButton>(parameters => parameters
            .Add(p => p.Class, "my-split")
            .Add(p => p.Style, "margin:4px")
            .AddUnmatched("aria-label", "Save actions"));

        var root = comp.Find(".mud-split-button");
        root.ClassList.Should().Contain("my-split");
        root.GetAttribute("style").Should().Be("margin:4px");
        root.GetAttribute("aria-label").Should().Be("Save actions");
    }
}
