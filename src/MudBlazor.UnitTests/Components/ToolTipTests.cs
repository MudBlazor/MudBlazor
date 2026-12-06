using System.Threading.Tasks;
using AngleSharp.Html.Dom;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor.Extensions;
using MudBlazor.UnitTests.TestComponents.Tooltip;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components
{
    [TestFixture]
    public class ToolTipTests : BunitTest
    {
        [Test]
        public void DefaultValue()
        {
            var toolTip = new MudTooltip();

            toolTip.Color.Should().Be(Color.Default);
            toolTip.Text.Should().BeEmpty();
            toolTip.Arrow.Should().BeFalse();
            toolTip.Duration.Should().Be(251);
            toolTip.Delay.Should().Be(0);
            toolTip.Placement.Should().Be(Placement.Bottom);
            toolTip.Inline.Should().BeTrue();
        }

        [Test]
        [TestCase(false)]
        [TestCase(true)]
        public async Task RenderContent(bool usingFocusout)
        {
            var comp = Context.Render<TooltipWithTextTest>(p => p.Add(
                x => x.TooltipTextContent, "my tooltip content text"
                ));

            var tooltipComp = comp.FindComponent<MudTooltip>().Instance;

            // content should always be visible
            var button = comp.Find("#sample-button");
            button.TextContent.Should().Be("My Button");

            button.ParentElement.ClassList.Should().Contain("mud-tooltip-root");

            //the button [0] and [1] the popover npde
            button.ParentElement.Children.Should().HaveCount(2);

            var popoverNode = button.ParentElement.Children[1];
            popoverNode.Id.Should().StartWith("popover-");

            var popoverContentNode = () => comp.Find($"#popovercontent-{popoverNode.Id.Substring(8)}");

            //no content for the popover node
            popoverContentNode().Children.Should().BeEmpty();

            //not visible by default
            tooltipComp.GetState(x => x.Visible).Should().BeFalse();

            //trigger pointerover
            await button.ParentElement.PointerEnterAsync(new PointerEventArgs());

            popoverContentNode().TextContent.Should().Be("my tooltip content text");
            popoverContentNode().ClassList.Should().Contain("d-flex");

            tooltipComp.GetState(x => x.Visible).Should().BeTrue();

            //trigger pointerleave
            if (!usingFocusout)
            {
                await button.ParentElement.PointerLeaveAsync(new PointerEventArgs());
            }
            else
            {
                button.ParentElement.FocusOut();
            }
            //no content should be visible
            popoverContentNode().Children.Should().BeEmpty();

            tooltipComp.GetState(x => x.Visible).Should().BeFalse();
        }

        [Test]
        public void NoPopoverIfThereIsNoContent()
        {
            var comp = Context.Render<TooltipWithTextTest>(p => p.Add(
                x => x.TooltipTextContent, null
                ));

            // content should always be visible
            var button = comp.Find("#sample-button");
            button.TextContent.Should().Be("My Button");

            button.ParentElement.ClassList.Should().Contain("mud-tooltip-root");

            //popover should be but not having a content
            button.ParentElement.Children.Should().ContainSingle();
        }

        [Test]
        [TestCase(false)]
        [TestCase(true)]
        public async Task RenderTooltipFragment(bool usingFocusout)
        {
            var comp = Context.Render<TooltipWithRenderFragmentContentTest>();

            // content should always be visible
            var button = comp.Find("#sample-button");
            button.TextContent.Should().Be("My Button");

            button.ParentElement.ClassList.Should().Contain("mud-tooltip-root");

            //the button [0] and [1] the popover node
            button.ParentElement.Children.Should().HaveCount(2);

            var popoverNode = button.ParentElement.Children[1];
            popoverNode.Id.Should().StartWith("popover-");

            var popoverContentNode = comp.Find($"#popovercontent-{popoverNode.Id.Substring(8)}");

            //no content for the popover node
            popoverContentNode.Children.Should().BeEmpty();

            //trigger pointerover
            await button.ParentElement.PointerEnterAsync(new PointerEventArgs());

            //content should be visible
            popoverContentNode.ClassList.Should().Contain("mud-tooltip");
            popoverContentNode.ClassList.Should().Contain("d-flex");

            comp.Find(".my-customer-paper").Children[0].TextContent.Should().Be("My content");

            //trigger pointerleave
            if (!usingFocusout)
            {
                await button.ParentElement.PointerLeaveAsync(new PointerEventArgs());
            }
            else
            {
                button.ParentElement.FocusOut();
            }
            //no content should be visible
            popoverContentNode.Children.Should().BeEmpty();
        }

        [Test]
        [TestCase(false, new[] { "mud-tooltip-root" })]
        [TestCase(true, new[] { "mud-tooltip-root", "mud-tooltip-inline" })]
        public void ContainerClass_PropertyRelations(bool inlineValue, string[] expectedClasses)
        {
            var comp = Context.Render<TooltipContainerPropertyTest>(p =>
            p.Add(x => x.Inline, inlineValue));

            comp.Nodes.Last().Should().BeAssignableTo<IHtmlElement>();

            var container = comp.Nodes.Last() as IHtmlElement;

            container.ClassList.Should().BeEquivalentTo(expectedClasses);
        }

        [Test]
        public async Task InnerClass_ChildContentWrapper()
        {
            var comp = Context.Render<TooltipPopoverClassPropertyTest>();

            var button = comp.Find("button");
            await button.ParentElement.PointerEnterAsync(new PointerEventArgs());

            var wrapperDivNode = comp.Find("#my-tooltip-content").ParentElement;

            wrapperDivNode.ClassList.Should().BeEquivalentTo(new[] { "d-block" });
        }

        [Test]
        [TestCase(false, new[] { "mud-tooltip" })]
        [TestCase(true, new[] { "mud-tooltip", "mud-tooltip-arrow" })]
        public async Task PopoverClass_PropertyArrow(bool arrowValue, string[] expectedClasses)
        {
            var comp = Context.Render<TooltipPopoverClassPropertyTest>(p =>
            p.Add(x => x.Arrow, arrowValue));

            var button = comp.Find("button");
            await button.ParentElement.PointerEnterAsync(new PointerEventArgs());

            var popoverContentNode = comp.Find("#my-tooltip-content").ParentElement.ParentElement;

            popoverContentNode.ClassList.Should().Contain(expectedClasses);
        }

        [Test]
        [TestCase(Color.Default, new[] { "mud-tooltip", "mud-tooltip-default" })]
        [TestCase(Color.Tertiary, new[] { "mud-tooltip", "mud-theme-tertiary" })]
        [TestCase(Color.Success, new[] { "mud-tooltip", "mud-theme-success" })]
        [TestCase(Color.Dark, new[] { "mud-tooltip", "mud-theme-dark" })]
        public async Task PopoverClass_PropertyColor(Color colorValue, string[] expectedClasses)
        {
            var comp = Context.Render<TooltipPopoverClassPropertyTest>(p =>
            p.Add(x => x.Color, colorValue));

            var button = comp.Find("button");
            await button.ParentElement.PointerEnterAsync(new PointerEventArgs());

            var popoverContentNode = comp.Find("#my-tooltip-content").ParentElement.ParentElement;

            popoverContentNode.ClassList.Should().Contain(expectedClasses);
        }

        [Test]
        [TestCase(Color.Default, false, new[] { "mud-tooltip", "mud-tooltip-default", })]
        [TestCase(Color.Default, true, new[] { "mud-tooltip", "mud-tooltip-default", "mud-tooltip-arrow" })]
        [TestCase(Color.Success, true, new[] { "mud-tooltip", "mud-theme-success", "mud-tooltip-arrow", "mud-border-success" })]
        [TestCase(Color.Success, false, new[] { "mud-tooltip", "mud-theme-success" })]
        public async Task PopoverClass_PropertyColorAndArrow(Color colorValue, bool arrowValue, string[] expectedClasses)
        {
            var comp = Context.Render<TooltipPopoverClassPropertyTest>(p =>
            {
                p.Add(x => x.Color, colorValue);
                p.Add(x => x.Arrow, arrowValue);
            });

            var button = comp.Find("button");
            await button.ParentElement.PointerEnterAsync(new PointerEventArgs());

            var popoverContentNode = comp.Find("#my-tooltip-content").ParentElement.ParentElement;

            popoverContentNode.ClassList.Should().Contain(expectedClasses);
        }

        [Test]
        [TestCase(Placement.Bottom, false, new[] { "mud-tooltip", "mud-tooltip-bottom-center", "mud-popover-anchor-bottom-center", "mud-popover-top-center" })]
        [TestCase(Placement.Bottom, true, new[] { "mud-tooltip", "mud-tooltip-bottom-center", "mud-popover-anchor-bottom-center", "mud-popover-top-center" })]
        [TestCase(Placement.Top, false, new[] { "mud-tooltip", "mud-tooltip-top-center", "mud-popover-anchor-top-center", "mud-popover-bottom-center" })]
        [TestCase(Placement.Top, true, new[] { "mud-tooltip", "mud-tooltip-top-center", "mud-popover-anchor-top-center", "mud-popover-bottom-center" })]
        [TestCase(Placement.Left, false, new[] { "mud-tooltip", "mud-tooltip-center-left", "mud-popover-anchor-center-left", "mud-popover-center-right" })]
        [TestCase(Placement.Left, true, new[] { "mud-tooltip", "mud-tooltip-center-left", "mud-popover-anchor-center-left", "mud-popover-center-right" })]
        [TestCase(Placement.Start, false, new[] { "mud-tooltip", "mud-tooltip-center-left", "mud-popover-anchor-center-left", "mud-popover-center-right" })]
        [TestCase(Placement.Start, true, new[] { "mud-tooltip", "mud-tooltip-center-right", "mud-popover-anchor-center-right", "mud-popover-center-left" })]
        [TestCase(Placement.Right, false, new[] { "mud-tooltip", "mud-tooltip-center-right", "mud-popover-anchor-center-right", "mud-popover-center-left" })]
        [TestCase(Placement.Right, true, new[] { "mud-tooltip", "mud-tooltip-center-right", "mud-popover-anchor-center-right", "mud-popover-center-left" })]
        [TestCase(Placement.End, false, new[] { "mud-tooltip", "mud-tooltip-center-right", "mud-popover-anchor-center-right", "mud-popover-center-left" })]
        [TestCase(Placement.End, true, new[] { "mud-tooltip", "mud-tooltip-center-left", "mud-popover-anchor-center-left", "mud-popover-center-right" })]

        public async Task PopoverClass_Placement(Placement placementValue, bool rtlValue, string[] expectedClasses)
        {
            var comp = Context.Render<TooltipPlacementPropertyTest>(p =>
            {
                p.Add(x => x.Placement, placementValue);
                p.Add(x => x.RightToLeft, rtlValue);
            });

            var button = comp.Find("button");
            await button.ParentElement.PointerEnterAsync(new PointerEventArgs());

            var popoverContentNode = comp.Find("#my-tooltip-content").ParentElement.ParentElement;

            popoverContentNode.ClassList.Should().Contain(expectedClasses);
        }

        [Test]
        public async Task Tooltip_On_Focus()
        {
            Context.JSInterop.Setup<bool>("mudElementRef.isFocusVisible").SetResult(true);
            var comp = Context.Render<TooltipPlacementPropertyTest>();

            var button = comp.Find("button");
            await button.ParentElement.FocusInAsync(new FocusEventArgs());

            var popoverContentNode = comp.Find("#my-tooltip-content").ParentElement;

            popoverContentNode.Should().NotBeNull();
        }

        /// <summary>
        /// Focus that is not keyboard-visible, such as a tab regaining focus or a dialog restoring it after a pointer action, does not open the tooltip (#13553).
        /// </summary>
        [Test]
        public async Task ShowOnFocus_ShouldNotOpen_WhenFocusIsNotFocusVisible()
        {
            Context.JSInterop.Setup<bool>("mudElementRef.isFocusVisible").SetResult(false);
            var comp = Context.Render<TooltipWithTextTest>(p => p.Add(x => x.TooltipTextContent, "tooltip text"));
            var tooltip = comp.FindComponent<MudTooltip>().Instance;

            await comp.Find(".mud-tooltip-root").FocusInAsync(new FocusEventArgs());

            tooltip.GetState(x => x.Visible).Should().BeFalse();
        }

        /// <summary>
        /// Keyboard-visible focus opens the tooltip after a single focus-visible check.
        /// </summary>
        [Test]
        public async Task ShowOnFocus_ShouldOpen_WhenFocusIsFocusVisible()
        {
            Context.JSInterop.Setup<bool>("mudElementRef.isFocusVisible").SetResult(true);
            var comp = Context.Render<TooltipWithTextTest>(p => p.Add(x => x.TooltipTextContent, "tooltip text"));
            var tooltip = comp.FindComponent<MudTooltip>().Instance;

            await comp.Find(".mud-tooltip-root").FocusInAsync(new FocusEventArgs());

            tooltip.GetState(x => x.Visible).Should().BeTrue();
            Context.JSInterop.VerifyInvoke("mudElementRef.isFocusVisible", 1);
        }

        /// <summary>
        /// Focus leaving before the focus-visible check completes keeps the tooltip closed.
        /// </summary>
        [Test]
        [CancelAfter(10000)]
        public async Task ShowOnFocus_ShouldNotReopen_WhenFocusLeftBeforeCheckCompleted()
        {
            var focusVisible = Context.JSInterop.Setup<bool>("mudElementRef.isFocusVisible");
            var comp = Context.Render<TooltipWithTextTest>(p => p.Add(x => x.TooltipTextContent, "tooltip text"));
            var tooltip = comp.FindComponent<MudTooltip>().Instance;

            var focusIn = comp.Find(".mud-tooltip-root").FocusInAsync(new FocusEventArgs());
            await comp.Find(".mud-tooltip-root").FocusOutAsync(new FocusEventArgs());
            focusVisible.SetResult(true);
            await focusIn.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);

            tooltip.GetState(x => x.Visible).Should().BeFalse();
        }

        /// <summary>
        /// Focus skips the focus-visible check when ShowOnFocus is disabled.
        /// </summary>
        [Test]
        public async Task ShowOnFocus_ShouldNotInvokeInterop_WhenShowOnFocusFalse()
        {
            var comp = Context.Render<MudTooltip>(p => p
                .Add(x => x.Text, "tooltip text")
                .Add(x => x.ShowOnFocus, false)
                .AddChildContent("<button>Button</button>"));

            await comp.Find(".mud-tooltip-root").FocusInAsync(new FocusEventArgs());

            comp.Instance.GetState(x => x.Visible).Should().BeFalse();
            Context.JSInterop.VerifyNotInvoke("mudElementRef.isFocusVisible");
        }

        /// <summary>
        /// Focus skips the focus-visible check when the tooltip is already visible.
        /// </summary>
        [Test]
        public async Task ShowOnFocus_ShouldNotInvokeInterop_WhenAlreadyVisible()
        {
            var comp = Context.Render<MudTooltip>(p => p
                .Add(x => x.Text, "tooltip text")
                .Add(x => x.Visible, true)
                .AddChildContent("<button>Button</button>"));

            await comp.Find(".mud-tooltip-root").FocusInAsync(new FocusEventArgs());

            comp.Instance.GetState(x => x.Visible).Should().BeTrue();
            Context.JSInterop.VerifyNotInvoke("mudElementRef.isFocusVisible");
        }

        /// <summary>
        /// Focus skips the focus-visible check when the tooltip is disabled or has nothing to show: the tooltip does not listen to focus then.
        /// </summary>
        [Test]
        [TestCase(true, "tooltip text")]
        [TestCase(false, "")]
        public async Task ShowOnFocus_ShouldNotInvokeInterop_WhenNothingToShow(bool disabled, string text)
        {
            var comp = Context.Render<MudTooltip>(p => p
                .Add(x => x.Text, text)
                .Add(x => x.Disabled, disabled)
                .AddChildContent("<button>Button</button>"));

            var focus = () => comp.Find(".mud-tooltip-root").FocusInAsync(new FocusEventArgs());

            await focus.Should().ThrowAsync<MissingEventHandlerException>();
            Context.JSInterop.VerifyNotInvoke("mudElementRef.isFocusVisible");
        }

        /// <summary>
        /// A tooltip with nothing to show does not listen to pointer and focus events, each of which would be a round trip on Blazor Server.
        /// </summary>
        /// <remarks>
        /// It listens once it has a text, and keeps listening while it is visible, so a tooltip that loses its text while open still closes.
        /// </remarks>
        [Test]
        public async Task Tooltip_ListensToPointerAndFocus_OnlyWithSomethingToShowOrWhileVisible()
        {
            var comp = Context.Render<MudTooltip>(p => p.AddChildContent("<button>Button</button>"));
            string[] events = ["blazor:onpointerenter", "blazor:onpointerleave", "blazor:onpointerup", "blazor:onfocusin", "blazor:onfocusout"];
            bool[] Listening() => [.. events.Select(name => comp.Find(".mud-tooltip-root").HasAttribute(name))];

            Listening().Should().AllBeEquivalentTo(false);

            comp.Render(p => p.Add(x => x.Text, "tooltip text"));
            Listening().Should().AllBeEquivalentTo(true);
            await comp.Find(".mud-tooltip-root").PointerEnterAsync(new PointerEventArgs());
            comp.Instance.GetState(x => x.Visible).Should().BeTrue();

            // The text goes while the tooltip is open: it still hears the pointer leave, and stops listening after that
            comp.Render(p => p.Add(x => x.Text, ""));
            Listening().Should().AllBeEquivalentTo(true);
            await comp.Find(".mud-tooltip-root").PointerLeaveAsync(new PointerEventArgs());
            comp.Instance.GetState(x => x.Visible).Should().BeFalse();
            Listening().Should().AllBeEquivalentTo(false);
        }

        /// <summary>
        /// A tooltip without a text still listens while VisibleChanged has a handler, which may load the text when the tooltip becomes visible.
        /// </summary>
        [Test]
        public async Task Tooltip_WithoutText_StillListens_WhenVisibleChangedHasAHandler()
        {
            var changes = new List<bool>();
            var comp = Context.Render<MudTooltip>(p => p
                .Add(x => x.VisibleChanged, (bool visible) => changes.Add(visible))
                .AddChildContent("<button>Button</button>"));

            await comp.Find(".mud-tooltip-root").PointerEnterAsync(new PointerEventArgs());

            changes.Should().Equal(true);
        }

        /// <summary>
        /// With ShowOnClick, the focus a pointer press gives the content does not open the tooltip ahead of pointer up, so the first click opens it.
        /// </summary>
        [Test]
        public async Task ShowOnClick_ShouldOpen_WhenPointerFocusPrecedesPointerUp()
        {
            Context.JSInterop.Setup<bool>("mudElementRef.isFocusVisible").SetResult(false);
            var comp = Context.Render<MudTooltip>(p => p
                .Add(x => x.Text, "tooltip text")
                .Add(x => x.ShowOnHover, false)
                .Add(x => x.ShowOnClick, true)
                .AddChildContent("<button>Button</button>"));

            await comp.Find(".mud-tooltip-root").FocusInAsync(new FocusEventArgs());
            await comp.Find(".mud-tooltip-root").PointerUpAsync(new PointerEventArgs());

            comp.Instance.GetState(x => x.Visible).Should().BeTrue();
        }

        [Test]
        public async Task Tooltip_On_Click()
        {
            // With something to show: a tooltip without text or content does not listen to the pointer
            var comp = Context.Render<TooltipClickTest>(parameters => parameters.Add(p => p.TooltipTextContent, "Tooltip text"));
            var tooltipComp = comp.FindComponent<MudTooltip>().Instance;
            tooltipComp.Visible.Should().BeFalse();
            var button = comp.Find("button");
            await button.ParentElement.PointerUpAsync(new PointerEventArgs());

            var popoverContentNode = comp.Find("#my-tooltip-content").ParentElement;
            tooltipComp.GetState(x => x.Visible).Should().BeTrue();
            popoverContentNode.Should().NotBeNull();
        }

        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public async Task Visible_ByDefault(bool usingFocusout)
        {
            var comp = Context.Render<TooltipVisiblePropTest>(p =>
            {
                p.Add(x => x.TooltipVisible, true);
            });
            var tooltipComp = comp.FindComponent<MudTooltip>().Instance;

            comp.Instance.TooltipVisible.Should().BeTrue();
            tooltipComp.Visible.Should().BeTrue(); //tooltip is visible by default in this case

            var button = comp.Find("button");

            if (!usingFocusout)
            {
                await button.ParentElement.PointerLeaveAsync(new PointerEventArgs());
            }
            else
            {
                button.ParentElement.FocusOut();
            }

            tooltipComp.Visible.Should().BeFalse();
            comp.Instance.TooltipVisible.Should().BeFalse();
        }

        [Test]
        public async Task Tooltip_Style_Respected()
        {
            var comp = Context.Render<TestComponents.Tooltip.TooltipStylingTest>();
            var tooltipComp = comp.FindComponent<MudTooltip>().Instance;
            var button = comp.Find("button");
            await button.ParentElement.PointerUpAsync(new PointerEventArgs());

            tooltipComp.Style.Should().Contain("background-color").And.Contain("orangered");
        }

        [Test]
        public void Tooltip_Disabled_Default_False()
        {
            var comp = Context.Render<TooltipDisabledPropertyTest>();
            var tooltipComp = comp.FindComponent<MudTooltip>().Instance;
            tooltipComp.Disabled.Should().BeFalse();
        }

        [Test]
        public async Task Tooltip_Disabled_Button_OnFocusIn_NoPopover()
        {
            Context.JSInterop.Setup<bool>("mudElementRef.isFocusVisible").SetResult(true);
            var comp = Context.Render<TooltipDisabledPropertyTest>(p =>
            {
                p.Add(x => x.TooltipDisabled, true);
            });

            // A disabled tooltip does not listen to focus at all
            var button = comp.Find("button");
            var focus = () => button.ParentElement.FocusInAsync(new FocusEventArgs());
            await focus.Should().ThrowAsync<MissingEventHandlerException>();
            comp.FindAll("div.mud-popover-open").Count.Should().Be(0);
        }

        [Test]
        public async Task Tooltip_Disabled_Button_OnPointerEnter_NoPopover()
        {
            var comp = Context.Render<TooltipDisabledPropertyTest>(p =>
            {
                p.Add(x => x.TooltipDisabled, true);
            });

            // A disabled tooltip does not listen to the pointer at all
            var button = comp.Find("button");
            var pointerEnter = () => button.ParentElement.PointerEnterAsync(new PointerEventArgs());
            await pointerEnter.Should().ThrowAsync<MissingEventHandlerException>();
            comp.FindAll("div.mud-popover-open").Count.Should().Be(0);
        }

        [Test]
        [TestCase(true)]
        [TestCase(false)]
        public async Task Tooltip_Handle_Pointer_Events(bool showOnHover)
        {
            var comp = Context.Render<MudTooltip>(parameters => parameters
                .Add(x => x.ShowOnHover, showOnHover)
                .Add(x => x.ShowOnClick, true)
                .Add(x => x.Text, "tooltip text")
            );

            var div = comp.Find(".mud-tooltip-root");
            div.Should().NotBeNull();

            var tooltip = comp.Instance;
            tooltip.Should().NotBeNull();

            await tooltip.HandlePointerEnterAsync();
            tooltip.GetState(x => x.Visible).Should().Be(showOnHover);

            if (showOnHover)
            {
                await tooltip.HandlePointerLeaveAsync();
                tooltip.GetState(x => x.Visible).Should().Be(!showOnHover);
            }

            await div.PointerEnterAsync(new PointerEventArgs());
            tooltip.GetState(x => x.Visible).Should().Be(showOnHover);

            if (showOnHover)
            {
                await div.PointerLeaveAsync(new PointerEventArgs());
                tooltip.GetState(x => x.Visible).Should().Be(!showOnHover);
            }
        }

        [Test]
        public async Task Tooltip_ShouldNotRerenderChildContent_WhenVisibleChangesInternally()
        {
            var complexData = new object();
            var comp = Context.Render<MudTooltip>(parameters => parameters
                .Add(p => p.Text, "Tooltip")
                .AddChildContent<ComplexComponent>(child => child.Add(c => c.Data, complexData))
            );

            var complexComp = comp.FindComponent<ComplexComponent>().Instance;
            var initialCount = complexComp.RenderCount;
            initialCount.Should().Be(1);

            // Simulate hover via bUnit's event trigger
            var div = comp.Find(".mud-tooltip-root");
            await div.PointerEnterAsync(new PointerEventArgs());

            // Verify that the tooltip is now visible
            comp.Instance.GetState(x => x.Visible).Should().BeTrue();

            // Check if ChildContent re-rendered
            complexComp.RenderCount.Should().Be(initialCount);
        }

        [Test]
        public async Task Tooltip_ShouldRerenderChildContent_WhenParentRerenders()
        {
            var complexData = new object();
            var comp = Context.Render<MudTooltip>(parameters => parameters
                .Add(p => p.Text, "Tooltip")
                .AddChildContent<ComplexComponent>(child => child.Add(c => c.Data, complexData))
            );

            var complexComp = comp.FindComponent<ComplexComponent>().Instance;
            var initialCount = complexComp.RenderCount;
            initialCount.Should().Be(1);

            // Simulate parent re-render by setting a parameter again
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.Text, "Updated Tooltip")
            );

            // Should re-render because it should behave as if not encapsulated
            complexComp.RenderCount.Should().Be(initialCount + 1);
        }

        private class ComplexComponent : ComponentBase
        {
            [Parameter]
            public object Data { get; set; }

            public int RenderCount { get; private set; }

            protected override void BuildRenderTree(RenderTreeBuilder builder)
            {
                base.BuildRenderTree(builder);
                RenderCount++;
                builder.AddContent(0, "Complex Component Content");
            }
        }
    }
}
