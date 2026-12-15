using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;
using Moq;
using MudBlazor.Services;
using MudBlazor.UnitTests.TestComponents.Hidden;
using NUnit.Framework;

#nullable enable
namespace MudBlazor.UnitTests.Components
{
    [TestFixture]
    public class HiddenTests : BunitTest
    {
        [Test]
        [TestCase(false, false, false)]
        [TestCase(false, true, true)]
        [TestCase(true, false, true)]
        [TestCase(true, true, false)]
        public void Content_Visible(bool mediaResult, bool invert, bool isHidden)
        {
            BrowserWindowSize GetBrowserSize()
            {
                return mediaResult
                    ? new BrowserWindowSize { Height = 720, Width = 1280 } //Lg
                    : new BrowserWindowSize { Height = 1080, Width = 1920 }; //Xl
            }

            var jsRuntimeMock = new Mock<IJSRuntime>();
            var browserViewportService = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);

            jsRuntimeMock
                .Setup(expression => expression.InvokeAsync<BrowserWindowSize>("mudResizeListener.getBrowserWindowSize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
                .ReturnsAsync(GetBrowserSize())
                .Verifiable();

            Context.Services.AddSingleton<IBrowserViewportService>(browserViewportService);

            var comp = Context.Render<SimpleMudHiddenTest>(parameterBuilder =>
            {
                parameterBuilder.Add(parameter => parameter.Breakpoint, Breakpoint.Lg);
                parameterBuilder.Add(parameter => parameter.Invert, invert);
            });

            if (isHidden)
            {
                Assert.Throws<ElementNotFoundException>(() => comp.Find("p"));
            }
            else
            {
                comp.Find("p").TextContent.Should().Be("MudHidden content");
            }

            jsRuntimeMock.Verify();
        }

        [Test]
        public async Task SizeChanged()
        {
            BrowserWindowSize GetBrowserSize()
            {
                return new BrowserWindowSize { Height = 1080, Width = 1920 }; //Xl
            }
            var jsRuntimeMock = new Mock<IJSRuntime>();
            var browserViewportService = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);

            jsRuntimeMock
                .Setup(expression => expression.InvokeAsync<BrowserWindowSize>("mudResizeListener.getBrowserWindowSize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
                .ReturnsAsync(GetBrowserSize())
                .Verifiable();

            Context.Services.AddSingleton<IBrowserViewportService>(browserViewportService);

            var component = Context.Render<SimpleMudHiddenTest>(parameterBuilder =>
            {
                parameterBuilder.Add(parameter => parameter.Breakpoint, Breakpoint.Lg);
                parameterBuilder.Add(parameter => parameter.Invert, false);
            });
            var mudHiddenComponent = component.FindComponent<MudHidden>();

            component.Find("p").TextContent.Should().Be("MudHidden content");
            var subscription = browserViewportService.GetInternalSubscription(mudHiddenComponent.Instance)!;

            await component.InvokeAsync(async () => await browserViewportService.RaiseOnResized(new BrowserWindowSize { Height = 720, Width = 1280 }, Breakpoint.Lg, subscription.JavaScriptListenerId));

            Assert.Throws<ElementNotFoundException>(() => component.Find("p"));

            await component.InvokeAsync(async () => await browserViewportService.RaiseOnResized(new BrowserWindowSize { Height = 1080, Width = 1920 }, Breakpoint.Xl, subscription.JavaScriptListenerId));
            component.Find("p").TextContent.Should().Be("MudHidden content");

            component.Instance.HiddenChangedHistory.Should().HaveCount(3).And.BeEquivalentTo(new[] { false, true, false });

            jsRuntimeMock.Verify();
        }

        [Test]
        public async Task InvertChangedAfterInitializing()
        {
            BrowserWindowSize GetBrowserSize()
            {
                return new BrowserWindowSize { Height = 640, Width = 960 }; //Md
            }
            var jsRuntimeMock = new Mock<IJSRuntime>();
            var browserViewportService = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);

            jsRuntimeMock
                .Setup(expression => expression.InvokeAsync<BrowserWindowSize>("mudResizeListener.getBrowserWindowSize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
                .ReturnsAsync(GetBrowserSize())
                .Verifiable();

            Context.Services.AddSingleton<IBrowserViewportService>(browserViewportService);

            var comp = Context.Render<SimpleMudHiddenTest>(p =>
            {
                p.Add(x => x.Breakpoint, Breakpoint.Lg);
                p.Add(x => x.Invert, false);
            });

            comp.Find("p").TextContent.Should().Be("MudHidden content");

            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Invert, true));

            Assert.Throws<ElementNotFoundException>(() => comp.Find("p"));

            jsRuntimeMock.Verify();
        }

        [Test]
        public async Task ReferenceBreakpointChangedAfterInitializing()
        {
            BrowserWindowSize GetBrowserSize()
            {
                return new BrowserWindowSize { Height = 640, Width = 960 }; //Md
            }

            var jsRuntimeMock = new Mock<IJSRuntime>();
            var browserViewportService = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);

            jsRuntimeMock
                .Setup(expression => expression.InvokeAsync<BrowserWindowSize>("mudResizeListener.getBrowserWindowSize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
                .ReturnsAsync(GetBrowserSize())
                .Verifiable();

            Context.Services.AddSingleton<IBrowserViewportService>(browserViewportService);

            var component = Context.Render<SimpleMudHiddenTest>(parameterBuilder =>
            {
                parameterBuilder.Add(parameter => parameter.Breakpoint, Breakpoint.Lg);
                parameterBuilder.Add(parameter => parameter.Invert, false);
            });

            component.Find("p").TextContent.Should().Be("MudHidden content");

            await component.SetParametersAndRenderAsync(parameter => parameter.Add(x => x.Breakpoint, Breakpoint.Md));

            Assert.Throws<ElementNotFoundException>(() => component.Find("p"));

            jsRuntimeMock.Verify();
        }

        [Test]
        public async Task SizeChangedToNone()
        {
            BrowserWindowSize GetBrowserSize()
            {
                return new BrowserWindowSize { Height = 640, Width = 960 }; //Md
            }

            var jsRuntimeMock = new Mock<IJSRuntime>();
            var browserViewportService = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);

            jsRuntimeMock
                .Setup(expression => expression.InvokeAsync<BrowserWindowSize>("mudResizeListener.getBrowserWindowSize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
                .ReturnsAsync(GetBrowserSize())
                .Verifiable();

            Context.Services.AddSingleton<IBrowserViewportService>(browserViewportService);

            var component = Context.Render<SimpleMudHiddenTest>(parameterBuilder =>
            {
                parameterBuilder.Add(parameter => parameter.Breakpoint, Breakpoint.Lg);
                parameterBuilder.Add(parameter => parameter.Invert, false);
            });

            component.Find("p").TextContent.Should().Be("MudHidden content");

            await component.InvokeAsync(async () => await browserViewportService.RaiseOnResized(new BrowserWindowSize(), Breakpoint.None, Guid.Empty));
            component.Find("p").TextContent.Should().Be("MudHidden content");

            component.Instance.HiddenChangedHistory.Should().ContainSingle().And.BeEquivalentTo(new[] { false });

            jsRuntimeMock.Verify();
        }

        [Test]
        public void WithinMudBreakpointProvider()
        {
            var jsRuntimeMock = new Mock<IJSRuntime>();
            var browserViewportService = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);

            Context.Services.AddSingleton<IBrowserViewportService>(browserViewportService);

            var component = Context.Render<BreakpointProviderWithMudHiddenTest>(parameterBuilder =>
            {
                parameterBuilder.Add(parameter => parameter.Breakpoint, Breakpoint.Lg);
            });

            var items = component.FindAll("p");

            items.Should().HaveCount(4);

            for (var i = 0; i < 4; i++)
            {
                var item = items[i];
                item.TextContent.Should().Be($"MudHidden content {i + 1}");
            }

            jsRuntimeMock.Verify();
        }

        [Test]
        public async Task WithinMudBreakpointProvider_UpdateBreakpointValue()
        {
            BrowserWindowSize GetBrowserSize()
            {
                return new BrowserWindowSize { Height = 640, Width = 960 }; //Md
            }
            var jsRuntimeMock = new Mock<IJSRuntime>();
            var browserViewportService = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);

            jsRuntimeMock
                .Setup(expression => expression.InvokeAsync<BrowserWindowSize>("mudResizeListener.getBrowserWindowSize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
                .ReturnsAsync(GetBrowserSize())
                .Verifiable();
            jsRuntimeMock
                .Setup(expression => expression.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
                .ReturnsAsync(Mock.Of<IJSVoidResult>())
                .Verifiable();

            Context.Services.AddSingleton<IBrowserViewportService>(browserViewportService);

            var component = Context.Render<BreakpointProviderWithMudHiddenTest>(parameterBuilder =>
            {
                parameterBuilder.Add(parameter => parameter.Breakpoint, Breakpoint.Lg);
            });

            var items = component.FindAll("p");

            items.Should().HaveCount(4);

            for (var i = 0; i < 4; i++)
            {
                var item = items[i];
                item.TextContent.Should().Be($"MudHidden content {i + 1}");
            }

            var mudBreakpointProviderComponent = component.FindComponent<MudBreakpointProvider>();
            var subscription = browserViewportService.GetInternalSubscription(mudBreakpointProviderComponent.Instance)!;

            await component.InvokeAsync(async () => await browserViewportService.RaiseOnResized(new BrowserWindowSize { Height = 720, Width = 1280 }, Breakpoint.Lg, subscription.JavaScriptListenerId));
            items = component.FindAll("p");
            items.Should().BeEmpty();

            await component.InvokeAsync(async () => await browserViewportService.RaiseOnResized(new BrowserWindowSize { Height = 400, Width = 600 }, Breakpoint.Sm, subscription.JavaScriptListenerId));
            items = component.FindAll("p");

            items.Should().HaveCount(4);

            for (var i = 0; i < 4; i++)
            {
                var item = items[i];
                item.TextContent.Should().Be($"MudHidden content {i + 1}");
            }

            component.Instance.BreakpointChangedHistory.Should().HaveCount(3).And.BeEquivalentTo(new[] { Breakpoint.Md, Breakpoint.Lg, Breakpoint.Sm });

            jsRuntimeMock.Verify();
        }

        /// <summary>
        /// Two MudBreakpointProviders that mount together, each with an async OnBreakpointChanged handler, both keep receiving breakpoint changes.
        /// </summary>
        [Test]
        public async Task TwoBreakpointProviders_MountedTogetherWithAsyncHandlers_BothKeepReceivingBreakpoints()
        {
            var jsRuntimeMock = new Mock<IJSRuntime>();
            var listenRelease = new TaskCompletionSource<IJSVoidResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            var listenerIds = new List<Guid>();

            // Holding listenForResize open, as real JS interop does, makes both providers subscribe before either listener exists.
            jsRuntimeMock
                .Setup(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
                .Returns((string _, CancellationToken _, object[] args) =>
                {
                    listenerIds.Add((Guid)args[2]);
                    return new ValueTask<IJSVoidResult>(listenRelease.Task);
                });
            jsRuntimeMock
                .Setup(x => x.InvokeAsync<BrowserWindowSize>("mudResizeListener.getBrowserWindowSize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
                .ReturnsAsync(new BrowserWindowSize { Width = 400, Height = 800 });

            var browserViewportService = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
            Context.Services.AddSingleton<IBrowserViewportService>(browserViewportService);

            var component = Context.Render<TwoAsyncBreakpointProvidersHost>();
            listenRelease.SetResult(Mock.Of<IJSVoidResult>());

            component.WaitForAssertion(() =>
            {
                component.Instance.FirstLog.Should().Equal(Breakpoint.Xs);
                component.Instance.SecondLog.Should().Equal(Breakpoint.Xs);
            });

            foreach (var (breakpoint, width) in new[] { (Breakpoint.Md, 1000), (Breakpoint.Lg, 1400) })
            {
                foreach (var listenerId in listenerIds.Distinct().ToArray())
                {
                    await component.InvokeAsync(() => browserViewportService.RaiseOnResized(new BrowserWindowSize { Width = width, Height = 800 }, breakpoint, listenerId));
                }
            }

            component.WaitForAssertion(() =>
            {
                component.Instance.FirstLog.Should().Equal(Breakpoint.Xs, Breakpoint.Md, Breakpoint.Lg);
                component.Instance.SecondLog.Should().Equal(Breakpoint.Xs, Breakpoint.Md, Breakpoint.Lg);
            });
            browserViewportService.ObserversCount.Should().Be(2);
        }

        /// <summary>
        /// Renders two MudBreakpointProviders whose OnBreakpointChanged handlers yield, such as handlers that persist the breakpoint.
        /// </summary>
        private sealed class TwoAsyncBreakpointProvidersHost : ComponentBase
        {
            public List<Breakpoint> FirstLog { get; } = [];

            public List<Breakpoint> SecondLog { get; } = [];

            protected override void BuildRenderTree(RenderTreeBuilder builder)
            {
                builder.OpenComponent<MudBreakpointProvider>(0);
                builder.AddComponentParameter(1, nameof(MudBreakpointProvider.OnBreakpointChanged), EventCallback.Factory.Create<Breakpoint>(this, breakpoint => LogAsync(FirstLog, breakpoint)));
                builder.CloseComponent();
                builder.OpenComponent<MudBreakpointProvider>(2);
                builder.AddComponentParameter(3, nameof(MudBreakpointProvider.OnBreakpointChanged), EventCallback.Factory.Create<Breakpoint>(this, breakpoint => LogAsync(SecondLog, breakpoint)));
                builder.CloseComponent();
            }

            private static async Task LogAsync(List<Breakpoint> log, Breakpoint breakpoint)
            {
                log.Add(breakpoint);
                await Task.Yield();
            }
        }
    }
}
