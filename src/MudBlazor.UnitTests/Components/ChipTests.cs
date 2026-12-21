// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor.UnitTests.TestComponents.Chip;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components
{
    [TestFixture]
    public class ChipTests : BunitTest
    {
        [Test]
        public void Chip_ShouldRenderDivByDefault()
        {
            var comp = Context.Render<MudChip<string>>();

            var chip = comp.Find(".mud-chip");

            chip.TagName.Should().Be("DIV");

            chip.GetAttribute("tabindex").Should().Be("-1");
            chip.GetAttribute("href").Should().BeNull();
            chip.GetAttribute("target").Should().BeNull();
            chip.GetAttribute("type").Should().BeNull();
            chip.GetAttribute("rel").Should().BeNull();
        }

        [Test]
        public void Chip_PlainChips_ShouldNotSubscribeToKeyInterceptor()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();

            for (var i = 0; i < 20; i++)
            {
                Context.Render<MudChip<string>>();
            }

            keyInterceptorService.ObserversCount.Should().Be(0);
        }

        [Test]
        public void Chip_InteractiveChips_ShouldSubscribeToKeyInterceptor()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();

            Context.Render<MudChip<string>>(parameters => parameters
                .Add(p => p.OnClick, () => { }));
            Context.Render<MudChip<string>>(parameters => parameters
                .Add(p => p.OnClose, () => { }));

            keyInterceptorService.ObserversCount.Should().Be(2);
        }

        [Test]
        public async Task Chip_KeyInterceptorSubscription_ShouldFollowParameterTransitions()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var comp = Context.Render<MudChip<string>>();

            keyInterceptorService.ObserversCount.Should().Be(0);

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.OnClick, () => { }));
            keyInterceptorService.ObserversCount.Should().Be(1);

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.Disabled, true));
            keyInterceptorService.ObserversCount.Should().Be(0);

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.Disabled, false));
            keyInterceptorService.ObserversCount.Should().Be(1);
        }

        [Test]
        public async Task Chip_KeyboardInterceptor_ShouldInvokeClickAndClose()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var clicked = 0;
            var closed = 0;
            var clickable = Context.Render<MudChip<string>>(parameters => parameters
                .Add(p => p.OnClick, () => clicked++)
                .Add(p => p.OnClose, () => { }));
            var closable = Context.Render<MudChip<string>>(parameters => parameters
                .Add(p => p.OnClose, () => closed++));
            var clickableId = clickable.Find(".mud-chip-container").GetAttribute("id")!;
            var closableId = closable.Find(".mud-chip-container").GetAttribute("id")!;

            await clickable.InvokeAsync(() => keyInterceptorService.OnKeyDown(clickableId, new KeyboardEventArgs { Key = " " }));
            await closable.InvokeAsync(() => keyInterceptorService.OnKeyDown(closableId, new KeyboardEventArgs { Key = "Delete" }));
            await closable.InvokeAsync(() => keyInterceptorService.OnKeyDown(closableId, new KeyboardEventArgs { Key = "Backspace" }));

            clicked.Should().Be(1);
            closed.Should().Be(2);
        }

        [Test]
        [Combinatorial]
        public void Chip_ShouldRenderAnchorIfLinkSet(
            [Values("", "ASDF", "nofollow", "_blank")] string target,
            [Values(null, "noopener", "nofollow")] string rel)
        {

            var comp = Context.Render<MudChip<string>>(parameters => parameters
                .Add(p => p.Href, "https://example.com")
                .Add(p => p.Target, target)
                .Add(p => p.Rel, rel)
            );

            var chip = comp.Find(".mud-chip");

            chip.TagName.Should().Be("A");

            chip.GetAttribute("href").Should().Be("https://example.com");
            chip.GetAttribute("target").Should().Be(target);

            var expectedRel = rel ?? (target == "_blank" ? "noopener" : null);
            chip.GetAttribute("rel").Should().Be(expectedRel);
        }

        /// <summary>
        /// A chip with OnClick and no usable Href renders as a button.
        /// </summary>
        [Test]
        [Combinatorial]
        public void Chip_ShouldRenderButtonAndNotAnchorIfOnClickSet(
            [Values(null, "", " ")] string href,
            [Values(null, "", "ASDF", "_blank")] string target,
            [Values(null, "", "noopener", "nofollow")] string rel)
        {
            var comp = Context.Render<MudChip<string>>(parameters => parameters
                .Add(p => p.OnClick, () => { })
                .Add(p => p.Href, href)
                .Add(p => p.Target, target)
                .Add(p => p.Rel, rel)
            );

            var chip = comp.Find(".mud-chip");

            chip.TagName.Should().Be("BUTTON");

            chip.GetAttribute("tabindex").Should().Be("0");
            chip.GetAttribute("type").Should().Be("button");
            chip.GetAttribute("href").Should().BeNull();
            chip.GetAttribute("target").Should().BeNull();
            chip.GetAttribute("rel").Should().BeNull();
        }

        /// <summary>
        /// Href takes precedence over OnClick, so the chip renders as a link and the browser handles the click.
        /// </summary>
        [Test]
        public async Task Chip_HrefWithOnClick_ShouldRenderAnchorAndNotRaiseOnClick()
        {
            var clicked = false;
            var comp = Context.Render<MudChip<string>>(parameters => parameters
                .Add(p => p.Href, "https://example.com")
                .Add(p => p.OnClick, () => clicked = true));

            var chip = comp.Find(".mud-chip");
            chip.TagName.Should().Be("A");
            chip.GetAttribute("href").Should().Be("https://example.com");
            chip.HasAttribute("type").Should().BeFalse();
            var act = async () => await comp.Find(".mud-chip").ClickAsync();
            await act.Should().ThrowAsync<MissingEventHandlerException>();
            clicked.Should().BeFalse();
        }

        [Test]
        public void Chip_ShouldAllowUserDefinedAttributesToOverrideDefaults()
        {
            var userAttributes = new Dictionary<string, object>
            {
                { "tabindex", 5 },
                { "type", "submit" },
                { "data-test", "testValue" }
            };

            var comp = Context.Render<MudChip<string>>(parameters => parameters
                .Add(p => p.OnClick, () => { })
                .Add(p => p.UserAttributes, userAttributes)
            );

            var chip = comp.Find(".mud-chip");

            // User attributes should take precedence.
            chip.GetAttribute("tabindex").Should().Be("5");
            chip.GetAttribute("type").Should().Be("submit");
            chip.GetAttribute("data-test").Should().Be("testValue");
        }

        [Test]
        public void Chip_ShouldRenderAvatar()
        {
            var comp = Context.Render<ChipAvatarContentTest>();

            comp.Find("div.mud-chip").InnerHtml.Should().Contain("mud-avatar");
        }

        /// <summary>
        /// Clicks on the chip and tests if the OnClick event works
        /// </summary>
        [Test]
        public async Task Chip_OnClick()
        {
            var comp = Context.Render<ChipOnClickTest>();
            // print the generated html

            // chip should have mud-clickable and mud-ripple classes
            var chip = comp.Find("button.mud-chip");
            chip.ClassName.Should().Contain("mud-clickable");
            chip.ClassName.Should().Contain("mud-ripple");

            // click on chip
            await chip.ClickAsync();

            var expectedEvent = comp.Find("#chip-click-test-expected-value");
            expectedEvent.InnerHtml.Should().Be("OnClick");
        }

        /// <summary>
        /// Clicks on the close button and tests if the OnClose event works
        /// </summary>
        [Test]
        public async Task Chip_OnClose()
        {
            var comp = Context.Render<ChipOnClickTest>();
            // print the generated html

            // chip should have mud-clickable and mud-ripple classes
            var chip = comp.Find("button.mud-chip");
            chip.ClassName.Should().Contain("mud-clickable");
            chip.ClassName.Should().Contain("mud-ripple");

            // click on close button
            await comp.Find(".mud-chip-close-button").ClickAsync();

            var expectedEvent = comp.Find("#chip-click-test-expected-value");
            expectedEvent.InnerHtml.Should().Be("OnClose");
        }

        /// <summary>
        /// The close icon of a clickable chip is a hidden span, not a button nested in the chip's button, and clicking it does not click the chip (#12613).
        /// </summary>
        [Test]
        public async Task Chip_Clickable_CloseIconIsHiddenSpan()
        {
            var clicked = 0;
            var closed = 0;
            var comp = Context.Render<MudChip<string>>(parameters => parameters
                .Add(p => p.Text, "Apples")
                .Add(p => p.OnClick, () => clicked++)
                .Add(p => p.OnClose, () => closed++));

            var close = comp.Find(".mud-chip-close-button");
            close.TagName.Should().Be("SPAN");
            close.GetAttribute("aria-hidden").Should().Be("true");
            close.HasAttribute("tabindex").Should().BeFalse();

            await close.ClickAsync();

            closed.Should().Be(1);
            clicked.Should().Be(0);
        }

        /// <summary>
        /// Clicking the close icon of a disabled clickable chip does not close it, as the disabled close button did before #14343.
        /// </summary>
        [Test]
        public async Task Chip_Clickable_Disabled_CloseIconDoesNotClose()
        {
            var closed = 0;
            var comp = Context.Render<MudChip<string>>(parameters => parameters
                .Add(p => p.Text, "Apples")
                .Add(p => p.Disabled, true)
                .Add(p => p.OnClick, () => { })
                .Add(p => p.OnClose, () => closed++));

            await comp.Find(".mud-chip-close-button").ClickAsync();

            closed.Should().Be(0);
        }

        /// <summary>
        /// A read-only or disabled chip in a set keeps the button role, so its close icon is a hidden span as well (#12613).
        /// </summary>
        [TestCase(true, false)]
        [TestCase(false, true)]
        public void Chip_InactiveInChipSet_CloseIconIsHiddenSpan(bool readOnly, bool disabled)
        {
            var comp = Context.Render<MudChipSet<string>>(parameters => parameters
                .Add(p => p.AllClosable, true)
                .Add(p => p.ReadOnly, readOnly)
                .Add(p => p.Disabled, disabled)
                .AddChildContent<MudChip<string>>(chip => chip.Add(p => p.Text, "Apples")));

            comp.Find(".mud-chip").GetAttribute("role").Should().Be("button");
            var close = comp.Find(".mud-chip-close-button");
            close.TagName.Should().Be("SPAN");
            close.GetAttribute("aria-hidden").Should().Be("true");
        }

        /// <summary>
        /// Closing a chip in a set with its close icon leaves the selection of every chip unchanged (#12613).
        /// </summary>
        [Test]
        public async Task Chip_InChipSet_CloseIconKeepsSelection()
        {
            MudChip<string> closed = null;
            var comp = Context.Render<MudChipSet<string>>(parameters => parameters
                .Add(p => p.AllClosable, true)
                .Add(p => p.SelectionMode, SelectionMode.MultiSelection)
                .Add(p => p.OnClose, chip => closed = chip)
                .AddChildContent<MudChip<string>>(chip => chip.Add(p => p.Value, "Apples"))
                .AddChildContent<MudChip<string>>(chip => chip.Add(p => p.Value, "Bananas")));

            await comp.FindAll(".mud-chip")[1].ClickAsync();
            await comp.FindAll(".mud-chip-close-button")[0].ClickAsync();

            closed.Value.Should().Be("Apples");
            comp.FindAll(".mud-chip").Select(c => c.GetAttribute("aria-pressed")).Should().Equal("false", "true");
        }

        /// <summary>
        /// A plain chip has no button of its own, so its close icon stays a labelled button (#12613).
        /// </summary>
        [Test]
        public void Chip_Plain_CloseIconIsLabelledButton()
        {
            var comp = Context.Render<MudChip<string>>(parameters => parameters
                .Add(p => p.OnClose, () => { }));

            comp.Find("button.mud-chip-close-button").GetAttribute("aria-label").Should().Be("Close");
        }

        /// <summary>
        /// A disabled clickable chip keeps its button role and reports aria-disabled.
        /// </summary>
        [Test]
        public void Chip_Disabled_ShouldExposeAriaDisabled()
        {
            var comp = Context.Render<MudChip<string>>(parameters => parameters
                .Add(p => p.Disabled, true)
                .Add(p => p.OnClick, () => { }));

            var chip = comp.Find(".mud-chip");
            chip.TagName.Should().Be("DIV");
            chip.GetAttribute("role").Should().Be("button");
            chip.GetAttribute("aria-disabled").Should().Be("true");
            chip.HasAttribute("aria-pressed").Should().BeFalse();
        }

        /// <summary>
        /// A chip that is not clickable is a plain element with no button role or state.
        /// </summary>
        [Test]
        [TestCase(false)]
        [TestCase(true)]
        public void Chip_Plain_ShouldNotExposeToggleState(bool disabled)
        {
            var comp = Context.Render<MudChip<string>>(parameters => parameters.Add(p => p.Disabled, disabled));

            var chip = comp.Find(".mud-chip");
            chip.HasAttribute("role").Should().BeFalse();
            chip.HasAttribute("aria-disabled").Should().BeFalse();
            chip.HasAttribute("aria-pressed").Should().BeFalse();
        }

        /// <summary>
        /// A class or style supplied through UserAttributes keeps winning over the computed ones, as it did through the MudElement boundary.
        /// </summary>
        [Test]
        public void Chip_UserAttributes_OverrideComputedClassAndStyle()
        {
            var comp = Context.Render<MudChip<string>>(parameters => parameters
                .Add(x => x.Text, "Chip")
                .Add(x => x.Style, "color:blue")
                .Add(x => x.UserAttributes, new Dictionary<string, object>
                {
                    ["class"] = "user-class",
                    ["style"] = "color:red",
                }));

            var chip = comp.Find(".mud-chip-container > *");
            chip.GetAttribute("class").Should().Be("user-class");
            chip.GetAttribute("style").Should().Be("color:red");
        }

        /// <summary>
        /// A chip that is not a button has no click handler, so clicking it does not throw and does not raise OnClick.
        /// </summary>
        [Test]
        public async Task Chip_Disabled_HasNoClickHandler()
        {
            var clicked = false;
            var comp = Context.Render<MudChip<string>>(parameters => parameters
                .Add(x => x.Text, "Chip")
                .Add(x => x.Disabled, true)
                .Add(x => x.OnClick, () => clicked = true));

            var chip = comp.Find(".mud-chip");
            chip.GetAttribute("role").Should().Be("button");
            chip.GetAttribute("aria-disabled").Should().Be("true");
            var act = async () => await chip.ClickAsync();
            await act.Should().ThrowAsync<MissingEventHandlerException>();
            clicked.Should().BeFalse();
        }

        /// <summary>
        /// Mixed-case UserAttributes override generated chip attributes across button, anchor, and plain element transitions.
        /// </summary>
        [Test]
        public async Task Chip_UserAttributesMixedCaseOverridesAcrossTagTransitions()
        {
            var comp = Context.Render<MudChip<string>>(parameters => parameters
                .Add(x => x.Text, "Chip")
                .Add(x => x.OnClick, () => { })
                .Add(x => x.UserAttributes, new Dictionary<string, object>
                {
                    ["TABINDEX"] = "3",
                    ["TYPE"] = "submit",
                    ["ROLE"] = "custom-role"
                }));

            var chip = comp.Find(".mud-chip-container > *");
            chip.TagName.Should().Be("BUTTON");
            chip.GetAttribute("tabindex").Should().Be("3");
            chip.GetAttribute("type").Should().Be("submit");
            chip.GetAttribute("role").Should().Be("custom-role");

            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Href, "https://mudblazor.com"));

            chip = comp.Find(".mud-chip-container > *");
            chip.TagName.Should().Be("A");
            chip.GetAttribute("href").Should().Be("https://mudblazor.com");
            chip.GetAttribute("tabindex").Should().Be("3");
            chip.GetAttribute("role").Should().Be("custom-role");

            await comp.SetParametersAndRenderAsync(p => p
                .Add(x => x.Href, null)
                .Add(x => x.Disabled, true));

            chip = comp.Find(".mud-chip-container > *");
            chip.TagName.Should().Be("DIV");
            chip.GetAttribute("tabindex").Should().Be("3");
            chip.GetAttribute("role").Should().Be("custom-role");
            chip.GetAttribute("aria-disabled").Should().Be("true");
        }
    }
}
