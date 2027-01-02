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
    /// <summary>
    /// A JavaScript blur after typing fires once even if the fallback reports the loss of focus twice.
    /// </summary>
    [Test]
    public async Task FallbackBlur_OnlyReportsActiveInputOnce()
    {
        var events = new List<string?>();
        var comp = Context.Render<MudInput<string>>(p => p
            .Add(x => x.Immediate, true)
            .Add(x => x.OnBlur, args => events.Add(args.Type)));
        await comp.Find("input").InputAsync("Paris");
        await comp.InvokeAsync(comp.Instance.CallOnBlurredAsync);
        await comp.InvokeAsync(comp.Instance.CallOnBlurredAsync);
        events.Should().Equal("jsBlur.OnBlur");
    }

    /// <summary>
    /// A hidden range displays its custom summary and keeps both form values until editing resumes.
    /// </summary>
    [Test]
    public async Task HiddenRange_PreservesValuesWhenReopened()
    {
        var comp = Context.Render<MudRangeInput<string>>(p => p
            .Add(x => x.InputType, InputType.Hidden)
            .Add(x => x.Adornment, Adornment.Start)
            .Add(x => x.AdornmentText, "Route")
            .Add(x => x.Value, new Range<string>("Paris", "Lyon"))
            .Add(x => x.Clearable, true)
            .Add(x => x.Disabled, true)
            .AddChildContent("Paris to Lyon"));

        comp.Find(".mud-input-adornment").TextContent.Trim().Should().Be("Route");
        comp.Find("div.mud-input-slot").TextContent.Trim().Should().Be("Paris to Lyon");
        comp.FindAll("input[type=hidden]").Should().HaveCount(2);
        comp.FindAll(".mud-input-clear-button").Should().BeEmpty();

        await comp.SetParametersAndRenderAsync(p => p.Add(x => x.InputType, InputType.Text).Add(x => x.Disabled, false));
        comp.FindAll("input").Select(input => input.GetAttribute("value")).Should().Equal("Paris", "Lyon");
        comp.FindAll(".mud-input-clear-button").Should().ContainSingle();
    }

    /// <summary>
    /// Repeating unchanged endpoint values does not publish duplicate range changes.
    /// </summary>
    [Test]
    public async Task RangeChanges_IgnoreUnchangedEndpoints()
    {
        var changes = 0;
        var comp = Context.Render<MudRangeInput<string>>(p => p.Add(x => x.ValueChanged, _ => changes++));
        await comp.FindAll("input")[0].ChangeAsync("Paris");
        await comp.FindAll("input")[1].ChangeAsync("Lyon");
        var count = changes;
        count.Should().BePositive();
        await comp.FindAll("input")[0].ChangeAsync("Paris");
        await comp.FindAll("input")[1].ChangeAsync("Lyon");

        changes.Should().Be(count);
        comp.Instance.TextStart.Should().Be("Paris");
        comp.Instance.TextEnd.Should().Be("Lyon");
    }

    /// <summary>
    /// Selection and blur are forwarded to the input displaying the value.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task TextCommandsTargetTheRenderedInput(bool autocomplete)
    {
        IRenderedComponent<MudBaseInput<string>> comp = autocomplete
            ? Context.Render<MudAutocomplete<string>>(p => p.Add(x => x.Value, "Madrid"))
            : Context.Render<MudSelect<string>>(p => p.Add(x => x.Value, "Madrid"));
        var input = comp.FindComponent<MudInput<string>>().Instance.ElementReference;

        await comp.InvokeAsync(async () =>
        {
            await comp.Instance.SelectAsync();
            await comp.Instance.SelectRangeAsync(1, 4);
            await comp.Instance.BlurAsync();
        });

        Context.JSInterop.Invocations["mudElementRef.select"].Last().Arguments.Should().Equal(input);
        Context.JSInterop.Invocations["mudElementRef.selectRange"].Last().Arguments.Should().Equal(input, 1, 4);
        Context.JSInterop.Invocations["mudElementRef.blur"].Last().Arguments.Should().Equal(input);
    }

    /// <summary>
    /// A live textarea remeasures on style changes, updates sizing limits and stops observing in fixed mode.
    /// </summary>
    [Test]
    public async Task AutoSizing_UpdatesAndDisconnectsOnParameterChanges()
    {
        var comp = Context.Render<MudInput<string>>(p => p.Add(x => x.Lines, 2));
        await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Sizing, InputSizing.Auto));
        comp.Find("textarea").GetAttribute("rows").Should().Be("2");

        await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Class, "large-print"));
        await comp.SetParametersAndRenderAsync(p => p.Add(x => x.MaxLines, 6).Add(x => x.Lines, 3));
        comp.Find("textarea").GetAttribute("rows").Should().Be("3");
        Context.JSInterop.Invocations["mudInputSizing.updateParams"].Single().Arguments[1].Should().Be(6);

        await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Sizing, InputSizing.Fixed));
        await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Value, "Updated"));
        Context.JSInterop.Invocations.Select(x => x.Identifier).Where(x => x.StartsWith("mudInputSizing.", StringComparison.Ordinal))
            .Should().Equal("mudInputSizing.init", "mudInputSizing.adjustHeight", "mudInputSizing.updateParams", "mudInputSizing.destroy");
    }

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
