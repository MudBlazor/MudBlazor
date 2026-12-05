using System;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Microsoft.JSInterop;
using Moq;
using MudBlazor.UnitTests.Services.Popover.Mocks;
using MudBlazor.UnitTests.TestComponents.Popover;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components
{
    [TestFixture]
    public class PopoverTests : BunitTest
    {
        [Test]
        public void PopoverOptions_Defaults()
        {
            var options = new PopoverOptions();

            options.OverflowPadding.Should().Be(24);
            options.ContainerClass.Should().Be("mud-popover-provider");
            options.FlipMargin.Should().Be(0);
            options.ThrowOnDuplicateProvider.Should().Be(true);
            options.Delay.Should().Be(TimeSpan.Zero);
            options.Duration.Should().Be(TimeSpan.FromMilliseconds(251));
        }

        //[Test]
        //[Obsolete]
        //public async Task MudPopoverHandler_DetachAndUpdateFragmentConcurrent_UpdateFragmentDoesNotRunInTheSameTimeAsDetach()
        //{
        //    var connectTcs = new TaskCompletionSource<IJSVoidResult>();

        //    var mock = new Mock<IJSRuntime>();
        //    var handler = new MudPopoverHandler((tree) => { }, mock.Object, () => { });

        //    mock.Setup(x => x.InvokeAsync<IJSVoidResult>("mudPopover.connect", It.IsAny<CancellationToken>(), It.Is<object[]>(y => y.Length == 1 && (Guid)y[0] == handler.Id)))
        //        .ReturnsAsync(Mock.Of<IJSVoidResult>())
        //        .Verifiable();

        //    mock.Setup(x => x.InvokeAsync<IJSVoidResult>("mudPopover.disconnect", It.IsAny<CancellationToken>(), It.Is<object[]>(y => y.Length == 1 && (Guid)y[0] == handler.Id)))
        //        .Returns(new ValueTask<IJSVoidResult>(connectTcs.Task))
        //        .Verifiable();

        //    var comp = Context.Render<MudBadge>(p =>
        //    {
        //        p.Add(x => x.UserAttributes, new Dictionary<string, object> { { "myprop1", "myValue1" } });
        //        p.Add(x => x.Tag, "my tag");

        //    });

        //    RenderFragment newRenderFragement = (tree) => { };
        //    await handler.Initialize();

        //    _ = handler.Detach();
        //    var task2 = handler.UpdateFragmentAsync(newRenderFragement, comp.Instance, "my-new-extra-class", "my-new-extra-style:2px", true);

        //    var completedTask = await Task.WhenAny(Task.Delay(50), task2);

        //    completedTask.Should().NotBe(task2);

        //    mock.Verify();
        //    mock.VerifyNoOtherCalls();
        //}

        //[Test]
        //[Obsolete]
        //public async Task MudPopoverHandler_DetachAndUpdateFragmentConcurrent_UpdateFragmentAsyncShouldRunAfterDetach()
        //{
        //    var connectTcs = new TaskCompletionSource<IJSVoidResult>();

        //    var mock = new Mock<IJSRuntime>();
        //    var handler = new MudPopoverHandler(_ => { }, mock.Object, () => { });

        //    mock.Setup(x => x.InvokeAsync<IJSVoidResult>("mudPopover.connect", It.IsAny<CancellationToken>(), It.Is<object[]>(y => y.Length == 1 && (Guid)y[0] == handler.Id)))
        //        .ReturnsAsync(Mock.Of<IJSVoidResult>())
        //        .Verifiable();

        //    mock.Setup(x => x.InvokeAsync<IJSVoidResult>("mudPopover.disconnect", It.IsAny<CancellationToken>(), It.Is<object[]>(y => y.Length == 1 && (Guid)y[0] == handler.Id)))
        //        .Returns(new ValueTask<IJSVoidResult>(connectTcs.Task))
        //        .Verifiable();

        //    var comp = Context.Render<MudBadge>(p =>
        //    {
        //        p.Add(x => x.UserAttributes, new Dictionary<string, object> { { "myprop1", "myValue1" } });
        //        p.Add(x => x.Tag, "my tag");

        //    });

        //    RenderFragment newRenderFragement = (tree) => { };
        //    await handler.Initialize();

        //    var task1 = handler.Detach();
        //    var task2 = handler.UpdateFragmentAsync(newRenderFragement, comp.Instance, "my-new-extra-class", "my-new-extra-style:2px", true);
        //    connectTcs.SetResult(Mock.Of<IJSVoidResult>());

        //    await Task.WhenAll(task1, task2);

        //    mock.Verify();
        //    mock.VerifyNoOtherCalls();
        //}

        [Test]
        public void MudPopover_DefaultValues()
        {
            var popover = new MudPopover();

            popover.MaxHeight.Should().BeNull();
            popover.Paper.Should().BeTrue();
            popover.DropShadow.Should().BeTrue();
            popover.Elevation.Should().Be(8);
            popover.Square.Should().BeFalse();
            popover.Open.Should().BeFalse();
            popover.Fixed.Should().BeFalse();
            popover.AnchorOrigin.Should().Be(Origin.TopLeft);
            popover.TransformOrigin.Should().Be(Origin.TopLeft);
            popover.RelativeWidth.Should().Be(DropdownWidth.Ignore);
            popover.OverflowBehavior.Should().BeNull();
            popover.Duration.Should().BeNull();
        }

        [Test]
        public void MudPopover_DefaultStyles_UsePopoverOptions()
        {
            var comp = Context.Render<PopoverPropertyTest>();

            var popoverElement = comp.Find(".test-popover-content").ParentElement;
            var style = popoverElement.GetAttribute("style");

            style.Should().Contain("transition-duration:251ms");
            style.Should().Contain("transition-delay:0ms");
        }

        [Test]
        public async Task MudPopover_OpenAndClose()
        {
            var comp = Context.Render<PopoverTest>();

            //popup is close, so only the popover-content should be there
            var provider = comp.Find(".mud-popover-provider");
            provider.Children.Should().ContainSingle();

            var popoverNode = comp.Find(".popoverparent").Children[1];
            popoverNode.Id.Should().StartWith("popover-");

            var handlerId = Guid.Parse(popoverNode.Id.Substring(8));
            handlerId.Should().NotBe(Guid.Empty);

            provider.Children.Should().ContainSingle();
            provider.FirstElementChild.Id.Should().Be($"popovercontent-{handlerId}");
            provider.FirstElementChild.Children.Should().BeEmpty();

            //open the popover, content should be visible
            await comp.Instance.Open();

            provider.FirstElementChild.Children.Should().ContainSingle();
            provider.FirstElementChild.Children[0].TextContent.Should().Be("Popover content");

            //close the popover, not content should be visible again
            await comp.Instance.Close();
            provider.FirstElementChild.Children.Should().BeEmpty();
        }

        [Test]
        public void MudPopover_Property_MaxHeight()
        {
            var comp = Context.Render<PopoverPropertyTest>(p => p.Add(x => x.MaxHeight, 100));

            var popoverElement = comp.Find(".test-popover-content").ParentElement;

            popoverElement.GetAttribute("style").Split(';', StringSplitOptions.RemoveEmptyEntries).Should().Contain(new[] { "max-height:100px", "my-custom-style:3px" });
        }

        [Test]
        public void MudPopover_Property_TransitionDuration()
        {
            var comp = Context.Render<PopoverPropertyTest>(p => p.Add(x => x.Duration, 100));

            var popoverElement = comp.Find(".test-popover-content").ParentElement;

            popoverElement.GetAttribute("style").Split(';', StringSplitOptions.RemoveEmptyEntries).Should().Contain(new[] { "transition-duration:100ms" });
        }

        [Test]
        public void MudPopover_Property_Fixed()
        {
            var comp = Context.Render<PopoverPropertyTest>(p => p.Add(
                x => x.Fixed, true));

            var popoverElement = comp.Find(".test-popover-content").ParentElement;

            popoverElement.ClassList.Should().Contain(new[] { "mud-popover-open", "mud-popover-fixed", "my-custom-class" });
        }

        [Test]
        public void MudPopover_Property_RelativeWidth()
        {
            var comp = Context.Render<PopoverPropertyTest>(p => p.Add(
                x => x.RelativeWidth, true));

            var popoverElement = comp.Find(".test-popover-content").ParentElement;

            popoverElement.ClassList.Should().Contain(new[] { "mud-popover-open", "mud-popover-relative-width", "my-custom-class" });
        }

        [Test]
        public void MudPopover_Property_Paper()
        {
            var comp = Context.Render<PopoverPropertyTest>(p => p.Add(
                x => x.Paper, true));

            var popoverElement = comp.Find(".test-popover-content").ParentElement;

            popoverElement.ClassList.Should().Contain(new[] { "mud-popover-open", "mud-paper", "mud-elevation-8", "my-custom-class" });
        }

        [Test]
        public void MudPopover_Property_PaperAndSqaure()
        {
            var comp = Context.Render<PopoverPropertyTest>(p =>
            {
                p.Add(x => x.Paper, true);
                p.Add(x => x.Square, true);

            });

            var popoverElement = comp.Find(".test-popover-content").ParentElement;

            popoverElement.ClassList.Should().Contain(new[] { "mud-popover-open", "mud-paper-square", "mud-elevation-8", "my-custom-class" });
        }

        [Test]
        public void Popover_ResponsiveLayoutShiftViewer_RendersFixedWidthSelect()
        {
            var comp = Context.Render<PopoverResponsiveLayoutShiftTest>();

            comp.Find(".popover-layout-shift-host").Should().NotBeNull();
            comp.Find("button").TextContent.Should().Contain("Toggle Rail");
            comp.Find("div.mud-input-control").Should().NotBeNull();
            comp.Markup.Should().Contain("width: 280px");
        }

        [Test]
        public void MudPopover_Property_Elevation()
        {
            var comp = Context.Render<PopoverPropertyTest>(p =>
            {
                p.Add(x => x.Paper, true);
                p.Add(x => x.Elevation, 10);

            });

            var popoverElement = comp.Find(".test-popover-content").ParentElement;
            popoverElement.ClassList.Should().Contain(new[] { "mud-popover-open", "mud-paper", "mud-elevation-10", "my-custom-class" });
        }

        [Test]
        [TestCase(Origin.BottomCenter, "bottom-center")]
        [TestCase(Origin.BottomLeft, "bottom-left")]
        [TestCase(Origin.BottomRight, "bottom-right")]
        [TestCase(Origin.CenterCenter, "center-center")]
        [TestCase(Origin.CenterLeft, "center-left")]
        [TestCase(Origin.CenterRight, "center-right")]
        [TestCase(Origin.TopCenter, "top-center")]
        [TestCase(Origin.TopLeft, "top-left")]
        [TestCase(Origin.TopRight, "top-right")]
        public void MudPopover_Property_TransformOrigin(Origin transformOrigin, string expectedClass)
        {
            var comp = Context.Render<PopoverPropertyTest>(p => p.Add(
                x => x.TransformOrigin, transformOrigin));

            var popoverElement = comp.Find(".test-popover-content").ParentElement;

            popoverElement.ClassList.Should().Contain(new[] { "mud-popover-open", $"mud-popover-{expectedClass}", "my-custom-class" });
        }

        [Test]
        [TestCase(Origin.BottomCenter, "bottom-center")]
        [TestCase(Origin.BottomLeft, "bottom-left")]
        [TestCase(Origin.BottomRight, "bottom-right")]
        [TestCase(Origin.CenterCenter, "center-center")]
        [TestCase(Origin.CenterLeft, "center-left")]
        [TestCase(Origin.CenterRight, "center-right")]
        [TestCase(Origin.TopCenter, "top-center")]
        [TestCase(Origin.TopLeft, "top-left")]
        [TestCase(Origin.TopRight, "top-right")]
        public void MudPopover_Property_AnchorOrigin(Origin anchorOrigin, string expectedClass)
        {
            var comp = Context.Render<PopoverPropertyTest>(p => p.Add(
                x => x.AnchorOrigin, anchorOrigin));

            var popoverElement = comp.Find(".test-popover-content").ParentElement;

            popoverElement.ClassList.Should().Contain(new[] { "mud-popover-open", $"mud-popover-anchor-{expectedClass}", "my-custom-class" });
        }

        [Test]
        [TestCase(OverflowBehavior.FlipNever, "flip-never")]
        [TestCase(OverflowBehavior.FlipOnOpen, "flip-onopen")]
        [TestCase(OverflowBehavior.FlipAlways, "flip-always")]
        public void MudPopover_Property_OverflowBehavior(OverflowBehavior overflowBehavior, string expectedClass)
        {
            var comp = Context.Render<PopoverPropertyTest>(p => p.Add(
                x => x.OverflowBehavior, overflowBehavior));

            var popoverElement = comp.Find(".test-popover-content").ParentElement;

            popoverElement.ClassList.Should().Contain(new[] { "mud-popover-open", $"mud-popover-overflow-{expectedClass}", "my-custom-class" });
        }

        [Test]
        public void MudPopover_Property_DropShadow_False_NoElevation()
        {
            var comp = Context.Render<PopoverPropertyTest>(p => p.Add(
                x => x.DropShadow, false));

            var popoverElement = comp.Find(".test-popover-content").ParentElement;

            popoverElement.ClassList.Should().NotContainMatch("mud-elevation-*");
        }

        [Test]
        public async Task MudPopover_WithDynamicContent()
        {
            var comp = Context.Render<PopoverComplexContent>();

            var dynamicContentElement = comp.Find(".dynamic-content");
            dynamicContentElement.ChildNodes.Should().BeEmpty();

            await comp.Instance.AddRow();

            dynamicContentElement.ChildNodes.Should().ContainSingle();
            dynamicContentElement.ChildNodes[0].TextContent.Should().Be("Popover content 0");

            await comp.Instance.AddRow();
            dynamicContentElement.ChildNodes.Should().HaveCount(2);
            dynamicContentElement.ChildNodes[0].TextContent.Should().Be("Popover content 0");
            dynamicContentElement.ChildNodes[1].TextContent.Should().Be("Popover content 1");

            await comp.Instance.AddRow();
            dynamicContentElement.ChildNodes.Should().HaveCount(3);
            dynamicContentElement.ChildNodes[0].TextContent.Should().Be("Popover content 0");
            dynamicContentElement.ChildNodes[1].TextContent.Should().Be("Popover content 1");
            dynamicContentElement.ChildNodes[2].TextContent.Should().Be("Popover content 2");
        }

        [Test]
        public void MudPopoverProvider_DefaultValue()
        {
            var provider = new MudPopoverProvider();
            provider.Enabled.Should().BeTrue();
        }

        [Test]
        public async Task MudPopoverProvider_RenderElementsBasedOnEnableState()
        {
            var comp = Context.Render<PopoverProviderTest>(p => p.Add(x => x.ProviderEnabled, true));
            comp.Find("#my-content").TextContent.Should().Be("Popover content");

            for (var i = 0; i < 3; i++)
            {
                await comp.SetParametersAndRenderAsync(p => p.Add(x => x.ProviderEnabled, false));
                Assert.Throws<ElementNotFoundException>(() => comp.Find("#my-content"));

                await comp.SetParametersAndRenderAsync(p => p.Add(x => x.ProviderEnabled, true));
                comp.Find("#my-content").TextContent.Should().Be("Popover content");
            }
        }

        [Test]
        public void MudPopoverProvider_NoRenderWhenEnabledIsFalse()
        {
            var comp = Context.Render<PopoverProviderTest>(p => p.Add(x => x.ProviderEnabled, false));
            Assert.Throws<ElementNotFoundException>(() => comp.Find("#my-content"));
        }

        /// <summary>
        /// Restoring a provider reconnects the surviving popover in its scope and skips a popover destroyed during the gap (#14273).
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public async Task MudPopoverProvider_ReconnectsSurvivingPopovers(bool removeProvider)
        {
            Context.JSInterop.Setup<bool>("mudPopover.connect", _ => true).SetResult(true);
            var comp = Context.Render<PopoverProviderTest>(p => p.Add(x => x.ShowSecondPopover, true));
            var contentId = comp.Find("#my-content").ParentElement!.Id;
            var scope = comp.Find(".mud-popover-provider").GetAttribute("data-mud-popover-provider-id");

            if (removeProvider)
            {
                await comp.SetParametersAndRenderAsync(p => p.Add(x => x.ShowProvider, false));
            }
            else
            {
                await comp.SetParametersAndRenderAsync(p => p.Add(x => x.ProviderEnabled, false));
            }

            comp.FindAll("#my-content").Should().BeEmpty();
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.ShowSecondPopover, false));
            var previousCalls = Context.JSInterop.Invocations["mudPopover.connect"].Count;

            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.ShowProvider, true).Add(x => x.ProviderEnabled, true));

            comp.Find("#my-content").ParentElement!.Id.Should().Be(contentId);
            comp.Markup.Should().NotContain("Second popover");
            var reconnect = Context.JSInterop.Invocations["mudPopover.connect"].Skip(previousCalls).Should().ContainSingle().Subject;
            reconnect.Arguments.Should().Equal(scope, Guid.Parse(contentId["popovercontent-".Length..]));
        }

        /// <summary>
        /// Restoring a provider connects a popover created while the provider was gone (#14273).
        /// </summary>
        [Test]
        public async Task MudPopoverProvider_ConnectsPopoverCreatedWithoutProvider()
        {
            var providerShown = true;
            Context.JSInterop.Setup<bool>("mudPopover.connect", _ => providerShown).SetResult(true);
            Context.JSInterop.Setup<bool>("mudPopover.connect", _ => !providerShown).SetResult(false);
            var comp = Context.Render<PopoverProviderTest>();

            providerShown = false;
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.ShowProvider, false));
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.ShowSecondPopover, true));
            var holders = Context.Services.GetRequiredService<IPopoverService>().ActivePopovers.ToArray();
            holders.Should().HaveCount(2);
            holders.Should().ContainSingle(x => !x.IsConnected);

            providerShown = true;
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.ShowProvider, true));

            holders.Should().OnlyContain(x => x.IsConnected);
        }

        /// <summary>
        /// A provider does not reconnect popovers that mount with it, even when its duplicate check yields first (#14273).
        /// </summary>
        [Test]
        public async Task MudPopoverProvider_DoesNotReconnectPopoversMountedWithIt()
        {
            var providerCount = Context.JSInterop.Setup<int>("mudpopoverHelper.countProviders", _ => true);
            Context.JSInterop.Setup<bool>("mudPopover.connect", _ => true).SetResult(true);

            // Layout order: the provider renders before the popovers of the same batch.
            var comp = Context.Render(builder =>
            {
                builder.OpenComponent<MudPopoverProvider>(0);
                builder.CloseComponent();
                builder.OpenComponent<MudPopover>(1);
                builder.AddAttribute(2, nameof(MudPopover.Open), true);
                builder.CloseComponent();
                builder.OpenComponent<MudPopover>(3);
                builder.CloseComponent();
            });
            Context.JSInterop.Invocations["mudPopover.connect"].Should().HaveCount(2);

            await comp.InvokeAsync(() => providerCount.SetResult(1));
            // The provider resumes on the dispatcher, so this second call runs after its reconnect pass.
            await comp.InvokeAsync(() => { });

            Context.JSInterop.Invocations["mudPopover.connect"].Should().HaveCount(2);
        }

        /// <summary>
        /// A provider identifies the scoped popover service in both its markup and duplicate-provider check.
        /// </summary>
        [Test]
        public void MudPopoverProvider_UsesScopedProviderId()
        {
            Context.JSInterop.Setup<int>("mudpopoverHelper.countProviders", _ => true).SetResult(1);

            var comp = Context.Render<MudPopoverProvider>();
            var providerId = comp.Find(".mud-popover-provider").GetAttribute("data-mud-popover-provider-id");
            var invocation = Context.JSInterop.Invocations.Single(x => x.Identifier == "mudpopoverHelper.countProviders");

            providerId.Should().NotBeNullOrWhiteSpace();
            invocation.Arguments.Should().ContainSingle().Which.Should().Be(providerId);
        }

        //[TestCase(false)] always blocks duplicate provider with latest change
        [TestCase(true)]
        public async Task MudPopoverProvider_ThrowOnDuplicate(bool throwOnDuplicateProvider)
        {
            var options = new PopoverOptions
            {
                ThrowOnDuplicateProvider = throwOnDuplicateProvider
            };

            Context.Services.Configure<PopoverOptions>(x => x.ThrowOnDuplicateProvider = throwOnDuplicateProvider);
            Context.JSInterop.Setup<int>("mudpopoverHelper.countProviders", _ => true).SetResult(throwOnDuplicateProvider ? 2 : 1);

            if (throwOnDuplicateProvider)
            {
                var ex = Assert.Throws<InvalidOperationException>(() => Context.Render<PopoverDuplicationTest>());
                ex.Message.Should().StartWith("Duplicate MudPopoverProvider detected");
            }
            else
            {
                var comp = Context.Render<PopoverDuplicationTest>();
                await comp.Instance.Open();
                await comp.Instance.Close();
            }
        }

        /// <summary>
        /// A popover that is disposed before its first render, such as a tooltip in a row that the next render batch replaces, is still removed from an initialized popover service.
        /// </summary>
        [Test]
        public async Task MudPopover_DisposedBeforeFirstRender_IsRemovedFromInitializedService()
        {
            var service = new PopoverService(NullLogger<PopoverService>.Instance, Mock.Of<IJSRuntime>(), new FakeTimeProvider());
            // Another popover has rendered, so the service is initialized.
            await service.UpdatePopoverAsync(new PopoverMock());
            var popover = new UnrenderedPopover(service);
            await service.CreatePopoverAsync(popover);

            await popover.DisposeAsync();

            service.IsInitialized.Should().BeTrue();
            service.ActivePopovers.Should().BeEmpty();
        }

        /// <summary>
        /// In an interactive renderer, a popover that the render batch creating it removes again is destroyed, also before any popover initialized the service.
        /// </summary>
        [Test]
        public void MudPopover_RemovedInItsFirstBatch_IsDestroyedWhenInteractive()
        {
            Context.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
            var service = Context.Services.GetRequiredService<IPopoverService>();

            var comp = Context.Render<PopoverRemovedInFirstBatchTest>();

            comp.Markup.Should().BeEmpty("the popover must be gone before the batch ends");
            comp.WaitForAssertion(() => service.ActivePopovers.Should().BeEmpty());
        }

        /// <summary>
        /// While prerendering, disposing a popover that never rendered does not initialize the popover service, so it makes no JS calls.
        /// </summary>
        [Test]
        public void MudPopover_RemovedInItsFirstBatch_MakesNoJSCallsWhenPrerendering()
        {
            Context.SetRendererInfo(new RendererInfo("Static", isInteractive: false));
            var service = Context.Services.GetRequiredService<IPopoverService>();

            var comp = Context.Render<PopoverRemovedInFirstBatchTest>();

            comp.Markup.Should().BeEmpty("the popover must be gone before the batch ends");
            service.IsInitialized.Should().BeFalse();
            Context.JSInterop.Invocations.Should().BeEmpty();
        }

        /// <summary>
        /// A <see cref="MudPopover"/> as the renderer creates it but before its first render, with the service injected directly.
        /// </summary>
        private sealed class UnrenderedPopover : MudPopover
        {
            public UnrenderedPopover(IPopoverService popoverService) => PopoverService = popoverService;
        }
    }
}
