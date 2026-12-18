using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components;

#nullable enable
[TestFixture]
public class InputTests : BunitTest
{
    [Test]
    public async Task ReadOnlyShouldNotHaveClearButton()
    {
        var comp = Context.Render<MudInput<string>>(p => p
            .Add(x => x.Text, "some value")
            .Add(x => x.Clearable, true)
            .Add(x => x.ReadOnly, false));

        comp.FindAll(".mud-input-clear-button").Count.Should().Be(1);

        await comp.SetParametersAndRenderAsync(p => p.Add(x => x.ReadOnly, true)); //no clear button when readonly
        comp.FindAll(".mud-input-clear-button").Count.Should().Be(0);
    }

    [TestCase(InputSizing.Auto, "mud-input-sizing-auto")]
    [TestCase(InputSizing.Fixed, "mud-input-sizing-fixed")]
    public void InputSizingHasClass(InputSizing sizing, string expectedClass)
    {
        var comp = Context.Render<MudInput<string>>(parameters => parameters
            .Add(p => p.Sizing, sizing));

        comp.Find("div.mud-input").ClassList.Should().Contain(expectedClass);
    }

    [Test]
    public void RangeInputDefaultAriaLabels()
    {
        var comp = Context.Render<MudRangeInput<string>>();
        var inputs = comp.FindAll("input");

        inputs[0].Attributes.GetNamedItem("aria-label")?.Value.Should().Be("Start");
        inputs[1].Attributes.GetNamedItem("aria-label")?.Value.Should().Be("End");
    }

    [Test]
    public void RangeInputCustomAriaLabels()
    {
        const string startAriaLabel = "From";
        const string endAriaLabel = "To";
        var comp = Context.Render<MudRangeInput<string>>(parameters => parameters
            .Add(x => x.StartInputAriaLabel, startAriaLabel)
            .Add(x => x.EndInputAriaLabel, endAriaLabel));
        var inputs = comp.FindAll("input");

        inputs[0].Attributes.GetNamedItem("aria-label")?.Value.Should().Be(startAriaLabel);
        inputs[1].Attributes.GetNamedItem("aria-label")?.Value.Should().Be(endAriaLabel);
    }

    /// <summary>
    /// With spin buttons and an end adornment, the clear button takes the same edge margin as any other input (#12884).
    /// </summary>
    [Test]
    public void ClearButtonWithSpinButtonsAndEndAdornmentUsesEdgeMargin()
    {
        var comp = Context.Render<MudInput<string>>(parameters => parameters
            .Add(x => x.Value, "Some value")
            .Add(x => x.Clearable, true)
            .Add(x => x.HideSpinButtons, false)
            .Add(x => x.Adornment, Adornment.End)
            .Add(x => x.AdornmentIcon, Icons.Material.Filled.Search));

        var classes = comp.Find(".mud-input-clear-button").ClassList;

        classes.Should().Contain("mud-icon-button-edge-end");
        classes.Should().NotContain("me-n1");
    }

    /// <summary>
    /// The range input's clear button takes MudInput's margins for each adornment position, with no inline z-index of its own (#12884).
    /// </summary>
    [TestCase(Adornment.End, "mud-icon-button-edge-end")]
    [TestCase(Adornment.Start, "mud-icon-button-edge-margin-end")]
    [TestCase(Adornment.None, "mud-icon-button-edge-margin-end")]
    public void RangeInputClearButtonMatchesInputMargins(Adornment adornment, string expectedClass)
    {
        var comp = Context.Render<MudRangeInput<string>>(parameters => parameters
            .Add(x => x.Value, new Range<string>("start", "end"))
            .Add(x => x.Clearable, true)
            .Add(x => x.Adornment, adornment)
            .Add(x => x.AdornmentIcon, Icons.Material.Filled.DateRange));

        var button = comp.Find(".mud-input-clear-button");

        button.ClassList.Should().Contain(expectedClass);
        button.GetAttribute("style").Should().BeNullOrEmpty();
    }

    [TestCase(true)]
    [TestCase(false)]
    public void FullWidthShouldSetClass(bool fullWidth)
    {
        var comp = Context.Render<MudInput<string>>(parameters => parameters
            .Add(p => p.FullWidth, fullWidth));

        if (fullWidth)
        {
            comp.Find("div.mud-input").ClassList.Should().Contain("mud-input-full-width");
        }
        else
        {
            comp.Find("div.mud-input").ClassList.Should().NotContain("mud-input-full-width");
        }
    }

    [Test]
    public async Task MudInputIsClearingShouldRespectMouseState()
    {
        var comp = Context.Render<MudInput<string>>(parameters => parameters
            .Add(x => x.Clearable, true)
            .Add(x => x.Value, "Some value")
        );

        var button = comp.Find("div.mud-input .mud-input-clear-button");
        button.Should().NotBeNull();
        await button.MouseDownAsync();
        comp.Instance.IsClearing.Should().BeTrue();
        await button.ClickAsync();
        comp.Instance.IsClearing.Should().BeFalse();

        comp = Context.Render<MudInput<string>>(parameters => parameters
            .Add(x => x.Clearable, true)
            .Add(x => x.Value, "Some value")
        );

        button = comp.Find("div.mud-input .mud-input-clear-button");

        await button.MouseDownAsync();
        comp.Instance.IsClearing.Should().BeTrue();
        await button.MouseLeaveAsync();
        comp.Instance.IsClearing.Should().BeFalse();
    }

    /// <summary>
    /// IsClearing must reset when the pressed clear button disappears, because neither its click nor its mouseleave follows.
    /// </summary>
    [Test]
    public async Task MudInputIsClearingShouldResetWhenPressedClearButtonDisappears()
    {
        var comp = Context.Render<MudInput<string>>(parameters => parameters
            .Add(x => x.Clearable, true)
            .Add(x => x.Value, "Some value")
        );

        await comp.Find("div.mud-input .mud-input-clear-button").MouseDownAsync();
        comp.Instance.IsClearing.Should().BeTrue();

        await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Value, null));
        comp.Instance.IsClearing.Should().BeFalse();
    }

    /// <summary>
    /// The clear button must stop its own mousedown, because the components that host it, such as MudSelect and the pickers, open on that event.
    /// </summary>
    [Test]
    public void MudInputClearButtonShouldStopMouseDownPropagation()
    {
        var comp = Context.Render<MudInput<string>>(parameters => parameters
            .Add(x => x.Clearable, true)
            .Add(x => x.Value, "Some value")
        );

        var button = comp.Find("div.mud-input .mud-input-clear-button");

        button.HasAttribute("blazor:onmousedown:stopPropagation").Should().BeTrue();
    }

    /// <summary>
    /// IsClearing must reset even when the OnClearButtonClick handler throws, so later interactions are not suppressed.
    /// </summary>
    [Test]
    public async Task MudInputIsClearingShouldResetWhenClearHandlerThrows()
    {
        var comp = Context.Render<MudInput<string>>(parameters => parameters
            .Add(x => x.Clearable, true)
            .Add(x => x.Value, "Some value")
            .Add(x => x.OnClearButtonClick, new EventCallback<MouseEventArgs>(null, (Action)(() => throw new InvalidOperationException("boom"))))
        );

        var button = comp.Find("div.mud-input .mud-input-clear-button");
        await button.MouseDownAsync();
        comp.Instance.IsClearing.Should().BeTrue();

        await comp.Invoking(c => button.ClickAsync(new MouseEventArgs()))
            .Should().ThrowAsync<InvalidOperationException>();

        comp.Instance.IsClearing.Should().BeFalse();
    }

    /// <summary>
    /// A caller-supplied aria-required should reach both halves of the range, while required still follows the parameter.
    /// </summary>
    [Test]
    public void RangeInputLetsUserAttributesOverrideAriaRequired()
    {
        var comp = Context.Render<MudRangeInput<string>>(parameters => parameters
            .Add(p => p.UserAttributes!, new Dictionary<string, object> { { "aria-required", "true" } }));

        var inputs = comp.FindAll("input");
        inputs.Should().HaveCount(2);

        foreach (var input in inputs)
        {
            input.GetAttribute("aria-required").Should().Be("true");
            input.HasAttribute("required").Should().BeFalse();
        }
    }

    /// <summary>
    /// The per-input aria-label and id stay component-owned so the two halves keep distinct names and identifiers.
    /// </summary>
    [Test]
    public void RangeInputKeepsPerInputAriaLabelAndId()
    {
        var comp = Context.Render<MudRangeInput<string>>(parameters => parameters
            .Add(p => p.UserAttributes!, new Dictionary<string, object> { { "aria-required", "true" } }));

        var inputs = comp.FindAll("input");

        inputs[0].GetAttribute("aria-label").Should().Be("Start");
        inputs[1].GetAttribute("aria-label").Should().Be("End");
        inputs[0].GetAttribute("id").Should().EndWith("-start");
        inputs[1].GetAttribute("id").Should().EndWith("-end");
    }
}
