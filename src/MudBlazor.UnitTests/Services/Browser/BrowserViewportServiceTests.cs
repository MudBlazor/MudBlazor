// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Diagnostics;
using AwesomeAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;
using Moq;
using MudBlazor.Extensions;
using MudBlazor.Services;
using MudBlazor.UnitTests.Services.Browser.Mocks;
using MudBlazor.UnitTests.TestData;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Services.Browser;

#nullable enable
[TestFixture]
public class BrowserViewportServiceTests
{
    [Test]
    public async Task SubscribeAsync_WithObserver_NoFireImmediately()
    {
        // Arrange
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observer = new BrowserViewportObserverMock();

        // Act
        await service.SubscribeAsync(observer, fireImmediately: false);

        // Assert
        observer.Notifications.Count.Should().Be(0);
        service.ObserversCount.Should().Be(1);
        jsRuntimeMock.Verify(x => x.InvokeAsync<BrowserWindowSize>("mudResizeListener.getBrowserWindowSize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Never);
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
    }

    [Test]
    public async Task SubscribeAsync_WithAction_NoFireImmediately()
    {
        // Arrange
        var observerId = Guid.NewGuid();
        var lambdaInvokedCount = 0;
        var jsRuntimeMock = new Mock<IJSRuntime>();
        void Lambda(BrowserViewportEventArgs args) => lambdaInvokedCount++;
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);

        // Act
        await service.SubscribeAsync(observerId, Lambda, fireImmediately: false);

        // Assert
        lambdaInvokedCount.Should().Be(0);
        service.ObserversCount.Should().Be(1);
        jsRuntimeMock.Verify(x => x.InvokeAsync<BrowserWindowSize>("mudResizeListener.getBrowserWindowSize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Never);
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
    }

    [Test]
    public async Task SubscribeAsync_WithFunc_NoFireImmediately()
    {
        // Arrange
        var observerId = Guid.NewGuid();
        var observerNotifications = new List<BrowserViewportEventArgs>();
        var jsRuntimeMock = new Mock<IJSRuntime>();

        Task LambdaAsync(BrowserViewportEventArgs args)
        {
            observerNotifications.Add(args);

            return Task.CompletedTask;
        }

        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);

        // Act
        await service.SubscribeAsync(observerId, LambdaAsync, fireImmediately: false);

        // Assert
        observerNotifications.Count.Should().Be(0);
        service.ObserversCount.Should().Be(1);
        jsRuntimeMock.Verify(x => x.InvokeAsync<BrowserWindowSize>("mudResizeListener.getBrowserWindowSize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Never);
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
    }

    [Test]
    public async Task SubscribeAsync_WithObserver_FireImmediately()
    {
        // Arrange
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observer = new BrowserViewportObserverMock();

        // Act
        await service.SubscribeAsync(observer, fireImmediately: true);

        // Assert
        var firstNotification = observer.Notifications[0];
        firstNotification.IsImmediate.Should().BeTrue();
        observer.Notifications.Count.Should().Be(1);
        service.ObserversCount.Should().Be(1);
        jsRuntimeMock.Verify(x => x.InvokeAsync<BrowserWindowSize>("mudResizeListener.getBrowserWindowSize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Exactly(2));
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
    }

    [Test]
    public async Task SubscribeAsync_WithAction_FireImmediately()
    {
        // Arrange
        var observerId = Guid.NewGuid();
        var observerNotifications = new List<BrowserViewportEventArgs>();
        var jsRuntimeMock = new Mock<IJSRuntime>();
        void Lambda(BrowserViewportEventArgs args) => observerNotifications.Add(args);
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);

        // Act
        await service.SubscribeAsync(observerId, Lambda, fireImmediately: true);

        // Assert
        var firstNotification = observerNotifications[0];
        firstNotification.IsImmediate.Should().BeTrue();
        observerNotifications.Count.Should().Be(1);
        service.ObserversCount.Should().Be(1);
        jsRuntimeMock.Verify(x => x.InvokeAsync<BrowserWindowSize>("mudResizeListener.getBrowserWindowSize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Exactly(2));
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
    }

    [Test]
    public async Task SubscribeAsync_WithFunc_FireImmediately()
    {
        // Arrange
        var observerId = Guid.NewGuid();
        var observerNotifications = new List<BrowserViewportEventArgs>();
        var jsRuntimeMock = new Mock<IJSRuntime>();

        Task LambdaAsync(BrowserViewportEventArgs args)
        {
            observerNotifications.Add(args);

            return Task.CompletedTask;
        }

        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);

        // Act
        await service.SubscribeAsync(observerId, LambdaAsync, fireImmediately: true);

        // Assert
        var firstNotification = observerNotifications[0];
        firstNotification.IsImmediate.Should().BeTrue();
        observerNotifications.Count.Should().Be(1);
        service.ObserversCount.Should().Be(1);
        jsRuntimeMock.Verify(x => x.InvokeAsync<BrowserWindowSize>("mudResizeListener.getBrowserWindowSize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Exactly(2));
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
    }

    [Test]
    public async Task SubscribeAsync_ReSubscribeWithSameObserverIdentifier()
    {
        // Arrange
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observer = new BrowserViewportObserverMock();

        // Act
        await service.SubscribeAsync(observer, fireImmediately: true);
        await service.SubscribeAsync(observer, fireImmediately: true);
        await service.SubscribeAsync(observer, fireImmediately: true);

        // Assert
        var firstNotification = observer.Notifications[0];
        firstNotification.IsImmediate.Should().BeTrue();
        observer.Notifications.Count.Should().Be(1);
        service.ObserversCount.Should().Be(1);
        jsRuntimeMock.Verify(x => x.InvokeAsync<BrowserWindowSize>("mudResizeListener.getBrowserWindowSize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Exactly(2));
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
    }

    [Test]
    public async Task SubscribeAsync_ReSubscribeWithSameObserverIdentifierButDifferentOptions()
    {
        // Note: After the first subscription, passing other options or modifying the reference will have no effect. This scenario is not supported in our codebase and in JavaScript, as documented in the Subscribe method.
        // The BrowserViewportSubscription subscription will use the first set of options passed, which may be mutated after the GetDefaultOrUserDefinedBreakpointDefinition method (if necessary for user-defined breakpoints).
        // The original reference will remain untouched.
        // This test is "quirky", but it is essential to document and test it since it is easy to introduce errors when working with references.

        // Arrange
        var observerId = Guid.NewGuid();
        var observerNotifications = new List<BrowserViewportEventArgs>();
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var globalOptions = new ResizeOptions
        {
            BreakpointDefinitions = new Dictionary<Breakpoint, int>
            {
                { Breakpoint.Xs, 0 },
                { Breakpoint.Sm, 576 },
                { Breakpoint.Md, 768 },
                { Breakpoint.Lg, 992 },
                { Breakpoint.Xl, 1200 },
                { Breakpoint.Xxl, 1400 }
            }
        };
        var options1 = new ResizeOptions { ReportRate = 1, EnableLogging = true };
        var options2 = new ResizeOptions { ReportRate = 2, SuppressInitEvent = false };
        var options3 = new ResizeOptions { ReportRate = 3, NotifyOnBreakpointOnly = false };
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object, new OptionsWrapper<ResizeOptions>(globalOptions));
        void Lambda(BrowserViewportEventArgs args) => observerNotifications.Add(args);

        // Act
        await service.SubscribeAsync(observerId, Lambda, options: options1, fireImmediately: true);
        await service.SubscribeAsync(observerId, Lambda, options: options2, fireImmediately: true);
        await service.SubscribeAsync(observerId, Lambda, options: options3, fireImmediately: true);

        // Assert
        var firstNotification = observerNotifications[0];
        firstNotification.IsImmediate.Should().BeTrue();
        var options1Mutated = options1.Clone();
        // This is the "real" options that goes inside "mudResizeListenerFactory.listenForResize"
        options1Mutated.BreakpointDefinitions = BreakpointGlobalOptions.GetDefaultOrUserDefinedBreakpointDefinition(options1Mutated, globalOptions);
        // BrowserViewportSubscription holds this information on what was the real options that were passed to the "mudResizeListenerFactory.listenForResize"
        var innerObserverOptions = service.GetInternalSubscription(observerId)?.Options;
        observerNotifications.Count.Should().Be(1);
        service.ObserversCount.Should().Be(1);
        innerObserverOptions.Should().Be(options1Mutated);
        jsRuntimeMock.Verify(x => x.InvokeAsync<BrowserWindowSize>("mudResizeListener.getBrowserWindowSize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Exactly(2));
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
    }

    [Test]
    public void GetDefaultOrUserDefinedBreakpointDefinition_Priority()
    {
        // Arrange
        var globalOptions = new ResizeOptions
        {
            BreakpointDefinitions = new Dictionary<Breakpoint, int>
            {
                { Breakpoint.Xs, 0 },
                { Breakpoint.Sm, 576 },
                { Breakpoint.Md, 768 },
                { Breakpoint.Lg, 992 },
                { Breakpoint.Xl, 1200 },
                { Breakpoint.Xxl, 1400 }
            }
        };
        var componentOptions = new ResizeOptions
        {
            BreakpointDefinitions = new Dictionary<Breakpoint, int>
            {
                { Breakpoint.Xs, 0 },
                { Breakpoint.Sm, 1576 },
                { Breakpoint.Md, 1768 },
                { Breakpoint.Lg, 1992 },
                { Breakpoint.Xl, 2200 },
                { Breakpoint.Xxl, 2400 }
            }
        };

        // Act
        var componentOptionsDominate = BreakpointGlobalOptions.GetDefaultOrUserDefinedBreakpointDefinition(componentOptions, globalOptions);
        var globalOptionsDominate = BreakpointGlobalOptions.GetDefaultOrUserDefinedBreakpointDefinition(new ResizeOptions(), globalOptions);
        var defaultOptionsDominate = BreakpointGlobalOptions.GetDefaultOrUserDefinedBreakpointDefinition(new ResizeOptions());

        // Assert
        componentOptionsDominate.Should().BeEquivalentTo(componentOptions.BreakpointDefinitions);
        globalOptionsDominate.Should().BeEquivalentTo(globalOptions.BreakpointDefinitions);
        defaultOptionsDominate.Should().BeEquivalentTo(BreakpointGlobalOptions.DefaultBreakpointDefinitions);
    }

    [Test]
    public async Task SubscribeAsync_NoServiceAndObserverOptionsMutation()
    {
        // Arrange
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var mainOptions = new ResizeOptions();
        var mainOptionsClone = mainOptions.Clone();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object, new OptionsWrapper<ResizeOptions>(mainOptions));
        var observerOptions1 = new ResizeOptions { ReportRate = 1 };
        var observerOptions1Clone = observerOptions1.Clone();
        ResizeOptions? observerOptions2 = null;
        var observer1 = new BrowserViewportObserverMock(observerOptions1);
        var observer2 = new BrowserViewportObserverMock(observerOptions2);

        // Act
        await service.SubscribeAsync(observer1, fireImmediately: false);
        await service.SubscribeAsync(observer2, fireImmediately: false);

        // Assert
        // If this fails properties mutated, this shouldn't happen
        mainOptions.Should().Be(mainOptionsClone);
        mainOptions.Should().NotBeSameAs(mainOptionsClone);
        observerOptions2.Should().BeNull();
        observer2.ResizeOptions.Should().BeNull();
        // The object reference should stay same, otherwise means the instance was replaced
        observer2.ResizeOptions.Should().BeSameAs(observerOptions2);
        // If this fails properties mutated, this shouldn't happen
        observerOptions1.Should().Be(observerOptions1Clone);
    }

    [Test]
    public async Task SubscribeAsync_DifferentObserversWithSameOptions_ShouldHaveOneJSListener()
    {
        // Arrange
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observerOptions = new ResizeOptions();
        var observer1 = new BrowserViewportObserverMock(observerOptions);
        var observer2 = new BrowserViewportObserverMock(observerOptions);

        // Act
        await service.SubscribeAsync(observer1, fireImmediately: false);
        await service.SubscribeAsync(observer2, fireImmediately: false);

        // Assert
        service.ObserversCount.Should().Be(2);
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
    }

    [Test]
    public async Task SubscribeAsync_DifferentObserversWithDifferentOptions_ShouldHaveMultipleJSListener()
    {
        // Arrange
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observerOptions1 = new ResizeOptions { ReportRate = 1, EnableLogging = true };
        var observerOptions2 = new ResizeOptions { ReportRate = 2, SuppressInitEvent = false };
        var observer1 = new BrowserViewportObserverMock(observerOptions1);
        var observer2 = new BrowserViewportObserverMock(observerOptions2);

        // Act
        await service.SubscribeAsync(observer1, fireImmediately: false);
        await service.SubscribeAsync(observer2, fireImmediately: false);

        // Assert
        service.ObserversCount.Should().Be(2);
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Exactly(2));
    }

    [Test]
    public async Task SubscribeAsync_RaiseOnResized_FireImmediately()
    {
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observer = new BrowserViewportObserverMock();

        // Act
        await service.SubscribeAsync(observer, fireImmediately: true);
        var subscription = service.GetInternalSubscription(observer);
        Debug.Assert(subscription is not null, nameof(subscription) + " != null");
        await service.RaiseOnResized(new BrowserWindowSize { Width = 600, Height = 400 }, Breakpoint.Sm, subscription.JavaScriptListenerId);
        await service.RaiseOnResized(new BrowserWindowSize { Width = 960, Height = 720 }, Breakpoint.Md, subscription.JavaScriptListenerId);
        await service.RaiseOnResized(new BrowserWindowSize { Width = 1280, Height = 1024 }, Breakpoint.Sm, subscription.JavaScriptListenerId);

        // Assert
        observer.Notifications[0].IsImmediate.Should().BeTrue();
        observer.Notifications[1].IsImmediate.Should().BeFalse();
        observer.Notifications[2].IsImmediate.Should().BeFalse();
        observer.Notifications[3].IsImmediate.Should().BeFalse();
        observer.Notifications.Count.Should().Be(4);
    }

    [Test]
    public async Task RaiseOnResized_NotifyObservers_SameJavaScriptListener()
    {
        // Arrange
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observer1 = new BrowserViewportObserverMock();
        var observer2 = new BrowserViewportObserverMock();
        await service.SubscribeAsync(observer1, fireImmediately: false);
        await service.SubscribeAsync(observer2, fireImmediately: false);
        var subscription1 = service.GetInternalSubscription(observer1);
        var subscription2 = service.GetInternalSubscription(observer2);
        Debug.Assert(subscription1 is not null, nameof(subscription1) + " != null");
        Debug.Assert(subscription2 is not null, nameof(subscription2) + " != null");

        // Act
        // Assuming they both have same JavaScriptListenerId they both should get notification
        await service.RaiseOnResized(new BrowserWindowSize { Width = 600, Height = 400 }, Breakpoint.Sm, subscription1.JavaScriptListenerId);
        await service.RaiseOnResized(new BrowserWindowSize { Width = 960, Height = 720 }, Breakpoint.Md, subscription1.JavaScriptListenerId);
        await service.RaiseOnResized(new BrowserWindowSize { Width = 1280, Height = 1024 }, Breakpoint.Sm, subscription1.JavaScriptListenerId);

        // Assert
        observer1.Notifications[0].IsImmediate.Should().BeFalse();
        observer1.Notifications[1].IsImmediate.Should().BeFalse();
        observer1.Notifications[2].IsImmediate.Should().BeFalse();
        observer2.Notifications[0].IsImmediate.Should().BeFalse();
        observer2.Notifications[1].IsImmediate.Should().BeFalse();
        observer2.Notifications[2].IsImmediate.Should().BeFalse();
        subscription2.JavaScriptListenerId.Should().Be(subscription1.JavaScriptListenerId);
        observer1.Notifications.Count.Should().Be(3);
        observer2.Notifications.Count.Should().Be(3);
    }

    [Test]
    public async Task RaiseOnResized_NotifyObservers_DifferentJavaScriptListener()
    {
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var option1 = new ResizeOptions { ReportRate = 1, EnableLogging = true };
        var option2 = new ResizeOptions { ReportRate = 2, NotifyOnBreakpointOnly = false };
        var observer1 = new BrowserViewportObserverMock(option1);
        var observer2 = new BrowserViewportObserverMock(option2);
        await service.SubscribeAsync(observer1, fireImmediately: false);
        await service.SubscribeAsync(observer2, fireImmediately: false);
        var subscription1 = service.GetInternalSubscription(observer1);
        var subscription2 = service.GetInternalSubscription(observer2);
        Debug.Assert(subscription1 is not null, nameof(subscription1) + " != null");
        Debug.Assert(subscription2 is not null, nameof(subscription2) + " != null");

        // Act
        // Assuming they both have different JavaScriptListenerId meaning only observer1 should get notifications
        await service.RaiseOnResized(new BrowserWindowSize { Width = 600, Height = 400 }, Breakpoint.Sm, subscription1.JavaScriptListenerId);
        await service.RaiseOnResized(new BrowserWindowSize { Width = 960, Height = 720 }, Breakpoint.Md, subscription1.JavaScriptListenerId);
        await service.RaiseOnResized(new BrowserWindowSize { Width = 1280, Height = 1024 }, Breakpoint.Sm, subscription1.JavaScriptListenerId);

        // Assert
        observer1.Notifications[0].IsImmediate.Should().BeFalse();
        observer1.Notifications[1].IsImmediate.Should().BeFalse();
        observer1.Notifications[2].IsImmediate.Should().BeFalse();
        subscription2.JavaScriptListenerId.Should().NotBe(subscription1.JavaScriptListenerId);
        observer1.Notifications.Count.Should().Be(3);
        observer2.Notifications.Count.Should().Be(0);
    }

    [Test]
    public async Task UnsubscribeAsync_UnsubscribeObserver()
    {
        // Arrange
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observer = new BrowserViewportObserverMock();
        await service.SubscribeAsync(observer, fireImmediately: false);

        // Act
        await service.UnsubscribeAsync(observer);

        // Assert
        service.ObserversCount.Should().Be(0);
    }

    [Test]
    public async Task UnsubscribeAsync_DifferentObserversWithSameOptions_CancelLastJSListener()
    {
        // Arrange
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observerOptions = new ResizeOptions();
        var observer1 = new BrowserViewportObserverMock(observerOptions);
        var observer2 = new BrowserViewportObserverMock(observerOptions);
        await service.SubscribeAsync(observer1, fireImmediately: false);
        await service.SubscribeAsync(observer2, fireImmediately: false);

        // Act
        await service.UnsubscribeAsync(observer1);
        await service.UnsubscribeAsync(observer2);

        // Assert
        service.ObserversCount.Should().Be(0);
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.cancelListener", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
    }

    [Test]
    public async Task UnsubscribeAsync_DifferentObserversWithDifferentOptions_CancelMultipleJSListener()
    {
        // Arrange
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observerOptions1 = new ResizeOptions { ReportRate = 1, EnableLogging = true };
        var observerOptions2 = new ResizeOptions { ReportRate = 2, SuppressInitEvent = false };
        var observer1 = new BrowserViewportObserverMock(observerOptions1);
        var observer2 = new BrowserViewportObserverMock(observerOptions2);
        await service.SubscribeAsync(observer1, fireImmediately: false);
        await service.SubscribeAsync(observer2, fireImmediately: false);

        // Act
        await service.UnsubscribeAsync(observer1);
        await service.UnsubscribeAsync(observer2);

        // Assert
        service.ObserversCount.Should().Be(0);
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.cancelListener", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Exactly(2));
    }

    [Test]
    [TestCase(2560, 1440, Breakpoint.Xxl)]
    [TestCase(1920, 1080, Breakpoint.Xl)]
    [TestCase(1280, 1024, Breakpoint.Lg)]
    [TestCase(960, 720, Breakpoint.Md)]
    [TestCase(600, 400, Breakpoint.Sm)]
    [TestCase(0, 0, Breakpoint.Xs)]
    public async Task GetCurrentBreakpointAsync_WithWindowSize_ReturnsBreakpoint(int width, int height, Breakpoint expectedBreakpoint)
    {
        // Arrange
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        jsRuntimeMock
            .Setup(x => x.InvokeAsync<BrowserWindowSize>("mudResizeListener.getBrowserWindowSize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .ReturnsAsync(new BrowserWindowSize { Width = width, Height = height });

        // Act
        var result = await service.GetCurrentBreakpointAsync();

        // Assert
        result.Should().Be(expectedBreakpoint);
    }

    [Test]
    [TestCaseSource(typeof(BreakpointWithinReferenceSizeTestCase), nameof(BreakpointWithinReferenceSizeTestCase.AllCombinations))]
    public async Task IsBreakpointWithinReferenceSizeAsync_ReturnsExpectedResult_AllCombinations(Breakpoint breakpoint, Breakpoint referenceBreakpoint, bool expectedResult)
    {
        // Arrange
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);

        // Act
        var result = await service.IsBreakpointWithinReferenceSizeAsync(breakpoint, referenceBreakpoint);

        // Assert
        result.Should().Be(expectedResult);
    }

    [Test]
    [TestCase(Breakpoint.None, false)]
    [TestCase(Breakpoint.Always, true)]
    [TestCase(Breakpoint.Xs, false)]
    [TestCase(Breakpoint.Sm, true)]
    [TestCase(Breakpoint.Md, false)]
    [TestCase(Breakpoint.Lg, false)]
    [TestCase(Breakpoint.Xl, false)]
    [TestCase(Breakpoint.Xxl, false)]
    public async Task IsBreakpointWithinWindowSizeAsync_ReturnsExpectedResult(Breakpoint breakpoint, bool expectedResult)
    {
        // Arrange
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        jsRuntimeMock
            .Setup(x => x.InvokeAsync<BrowserWindowSize>("mudResizeListener.getBrowserWindowSize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .ReturnsAsync(new BrowserWindowSize
            {
                // This will return Sm size
                Width = 600,
                Height = 400
            });

        // Act
        var result = await service.IsBreakpointWithinWindowSizeAsync(breakpoint);

        // Assert
        result.Should().Be(expectedResult);
    }

    [Test]
    public async Task IsMediaQueryMatchAsync_MatchesMediaQuery()
    {
        // Arrange
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        jsRuntimeMock
            .Setup(x => x.InvokeAsync<bool>("mudResizeListener.matchMedia", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .ReturnsAsync((string _, CancellationToken _, object[] args) =>
            {
                var mediaQuery = args[0] as string;

                return string.Equals(mediaQuery, "(max-width: 700px)", StringComparison.OrdinalIgnoreCase);
            });

        // Act
        var result1 = await service.IsMediaQueryMatchAsync("(max-width: 700px)");
        var result2 = await service.IsMediaQueryMatchAsync("random");

        // Assert
        result1.Should().BeTrue();
        result2.Should().BeFalse();
    }

    [Test]
    public async Task DisposeAsync_ShouldCancelOneListenerWhenSameOptions()
    {
        // Arrange
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var options1 = new ResizeOptions();
        var options2 = new ResizeOptions();
        // should use default which is same as new ResizeOptions()
        ResizeOptions? options3 = null;

        await service.SubscribeAsync(new BrowserViewportObserverMock(new ResizeOptions()));
        await service.SubscribeAsync(new BrowserViewportObserverMock(options1));
        await service.SubscribeAsync(new BrowserViewportObserverMock(options2));
        await service.SubscribeAsync(new BrowserViewportObserverMock(options3));

        // Act
        await service.DisposeAsync();

        // Assert
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.dispose", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
    }

    [Test]
    public async Task DisposeAsync_ShouldCancelMultipleListenersWithDifferentOptions()
    {
        // Arrange
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var options1 = new ResizeOptions { ReportRate = 500, EnableLogging = true };
        var options2 = new ResizeOptions { ReportRate = 50, SuppressInitEvent = false };
        ResizeOptions? options3 = null;

        await service.SubscribeAsync(new BrowserViewportObserverMock(options1));
        await service.SubscribeAsync(new BrowserViewportObserverMock(options2));
        await service.SubscribeAsync(new BrowserViewportObserverMock(options3));

        // Act
        await service.DisposeAsync();

        // Assert
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.dispose", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
    }

    [Test]
    public async Task DisposeAsync_ShouldClearAllObservers()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock);

        await service.SubscribeAsync(new BrowserViewportObserverMock());
        await service.SubscribeAsync(new BrowserViewportObserverMock());
        await service.SubscribeAsync(new BrowserViewportObserverMock());
        await service.SubscribeAsync(new BrowserViewportObserverMock());
        await service.SubscribeAsync(new BrowserViewportObserverMock());
        var beforeObserversCount = service.ObserversCount;

        // Act
        await service.DisposeAsync();
        var afterObserversCount = service.ObserversCount;

        // Assert
        beforeObserversCount.Should().Be(5);
        afterObserversCount.Should().Be(0);
    }

    [Test]
    public async Task DisposeAsync_SubscribeShouldBeIgnored()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock);
        var observer = new BrowserViewportObserverMock();

        // Act
        await service.DisposeAsync();
        await service.SubscribeAsync(observer);

        // Asset
        observer.Notifications.Count.Should().Be(0);
        service.ObserversCount.Should().Be(0);
    }

    [Test]
    public async Task DisposeAsync_WhenNeverSubscribed_ShouldNotCallJsDispose()
    {
        // A scoped service is disposed by the DI scope at the end of a prerender request, before a
        // circuit exists. With no subscription there is no JS listener to tear down, so DisposeAsync
        // must not call JS - otherwise it throws a first-chance InvalidOperationException. See #12574.
        // Arrange
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);

        // Act
        await service.DisposeAsync();

        // Assert
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.dispose", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Never);
    }

    /// <summary>
    /// Subscribing while the last observer with matching options is unsubscribing creates a new JavaScript listener instead of reusing the cancelled one.
    /// </summary>
    [Test]
    [CancelAfter(5000)]
    public async Task UnsubscribeAndSubscribe_ConcurrentlyWithSameOptions_CreatesNewJsListener()
    {
        var ct = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var cancelStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancelRelease = new TaskCompletionSource<IJSVoidResult>(TaskCreationOptions.RunContinuationsAsynchronously);

        jsRuntimeMock
            .Setup(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.cancelListener", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .Returns(() =>
            {
                cancelStarted.TrySetResult();
                return new ValueTask<IJSVoidResult>(cancelRelease.Task);
            });

        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observer1 = new BrowserViewportObserverMock();
        var observer2 = new BrowserViewportObserverMock();

        await service.SubscribeAsync(observer1, fireImmediately: false);
        var firstListenerId = service.GetInternalSubscription(observer1)!.JavaScriptListenerId;

        var unsubscribeTask = service.UnsubscribeAsync(observer1);
        await cancelStarted.Task.WaitAsync(ct);
        unsubscribeTask.IsCompleted.Should().BeFalse();

        var subscribeTask = service.SubscribeAsync(observer2, fireImmediately: false);
        cancelRelease.SetResult(Mock.Of<IJSVoidResult>());

        await Task.WhenAll(unsubscribeTask, subscribeTask).WaitAsync(ct);

        var secondSubscription = service.GetInternalSubscription(observer2);
        service.ObserversCount.Should().Be(1);
        secondSubscription.Should().NotBeNull();
        secondSubscription!.JavaScriptListenerId.Should().NotBe(firstListenerId);
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Exactly(2));
    }

    /// <summary>
    /// Concurrent subscriptions with identical options share a single JavaScript listener instead of registering duplicates.
    /// </summary>
    [Test]
    [CancelAfter(5000)]
    public async Task Subscribe_ConcurrentlyWithSameOptions_CreatesSingleJsListener()
    {
        var ct = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var listenStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var listenRelease = new TaskCompletionSource<IJSVoidResult>(TaskCreationOptions.RunContinuationsAsynchronously);

        jsRuntimeMock
            .Setup(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .Returns(() =>
            {
                listenStarted.TrySetResult();
                return new ValueTask<IJSVoidResult>(listenRelease.Task);
            });

        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observer1 = new BrowserViewportObserverMock();
        var observer2 = new BrowserViewportObserverMock();

        var firstSubscribe = service.SubscribeAsync(observer1, fireImmediately: false);
        await listenStarted.Task.WaitAsync(ct);

        var secondSubscribe = service.SubscribeAsync(observer2, fireImmediately: false);
        secondSubscribe.IsCompleted.Should().BeFalse();
        listenRelease.SetResult(Mock.Of<IJSVoidResult>());

        await Task.WhenAll(firstSubscribe, secondSubscribe).WaitAsync(ct);

        var subscription1 = service.GetInternalSubscription(observer1);
        var subscription2 = service.GetInternalSubscription(observer2);
        service.ObserversCount.Should().Be(2);
        subscription1.Should().NotBeNull();
        subscription2.Should().NotBeNull();
        subscription2!.JavaScriptListenerId.Should().Be(subscription1!.JavaScriptListenerId);
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
    }

    /// <summary>
    /// Disposing the service while a subscription is awaiting JavaScript does not leak the observer.
    /// </summary>
    [Test]
    [CancelAfter(5000)]
    public async Task Subscribe_WhenDisposedWhileListenForResizeInFlight_DoesNotLeakObserver()
    {
        var ct = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var listenStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        jsRuntimeMock
            .Setup(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .Returns((string _, CancellationToken token, object[] _) =>
            {
                var tcs = new TaskCompletionSource<IJSVoidResult>(TaskCreationOptions.RunContinuationsAsynchronously);
                token.Register(() => tcs.TrySetCanceled(token));
                listenStarted.TrySetResult();
                return new ValueTask<IJSVoidResult>(tcs.Task);
            });

        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observer = new BrowserViewportObserverMock();

        var subscribeTask = service.SubscribeAsync(observer, fireImmediately: false);
        await listenStarted.Task.WaitAsync(ct);

        await service.DisposeAsync();
        await subscribeTask.WaitAsync(ct);

        service.ObserversCount.Should().Be(0);
        service.GetInternalSubscription(observer).Should().BeNull();
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.dispose", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
    }

    /// <summary>
    /// Unsubscribing re-entrantly from an immediate subscribe notification completes without deadlocking.
    /// </summary>
    [Test]
    [CancelAfter(5000)]
    public async Task Subscribe_FireImmediately_ReentrantUnsubscribeDoesNotDeadlock()
    {
        var ct = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observerId = Guid.NewGuid();
        var callbackInvoked = false;

        await service.SubscribeAsync(observerId, async _ =>
        {
            callbackInvoked = true;
            await service.UnsubscribeAsync(observerId);
        }, fireImmediately: true).WaitAsync(ct);

        callbackInvoked.Should().BeTrue();
        service.ObserversCount.Should().Be(0);
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.cancelListener", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
    }

    /// <summary>
    /// Unsubscribing while an immediate subscribe notification is fetching browser size suppresses the stale notification.
    /// </summary>
    [Test]
    [CancelAfter(5000)]
    public async Task Subscribe_FireImmediately_WhenUnsubscribedDuringWindowSizeFetch_DoesNotNotify()
    {
        var ct = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var fetchStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var fetchRelease = new TaskCompletionSource<BrowserWindowSize>(TaskCreationOptions.RunContinuationsAsynchronously);

        jsRuntimeMock
            .Setup(x => x.InvokeAsync<BrowserWindowSize>("mudResizeListener.getBrowserWindowSize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .Returns(() =>
            {
                fetchStarted.TrySetResult();
                return new ValueTask<BrowserWindowSize>(fetchRelease.Task);
            });

        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observer = new BrowserViewportObserverMock();

        var subscribeTask = service.SubscribeAsync(observer, fireImmediately: true);
        await fetchStarted.Task.WaitAsync(ct);

        await service.UnsubscribeAsync(observer);
        fetchRelease.SetResult(new BrowserWindowSize { Width = 1024, Height = 768 });

        await subscribeTask.WaitAsync(ct);

        service.ObserversCount.Should().Be(0);
        observer.Notifications.Should().BeEmpty();
    }

    /// <summary>
    /// An immediate notification reports the breakpoint of the current window size after a resize that nothing was listening for.
    /// </summary>
    [Test]
    public async Task Subscribe_FireImmediately_AfterResizeWithoutObservers_ReportsCurrentBreakpoint()
    {
        var windowSize = new BrowserWindowSize { Width = 1300, Height = 800 };
        var jsRuntimeMock = new Mock<IJSRuntime>();
        jsRuntimeMock
            .Setup(x => x.InvokeAsync<BrowserWindowSize>("mudResizeListener.getBrowserWindowSize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .Returns(() => new ValueTask<BrowserWindowSize>(windowSize));
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var firstObserver = new BrowserViewportObserverMock();
        var secondObserver = new BrowserViewportObserverMock();

        await service.SubscribeAsync(firstObserver, fireImmediately: true);
        await service.UnsubscribeAsync(firstObserver);
        windowSize = new BrowserWindowSize { Width = 400, Height = 800 };
        await service.SubscribeAsync(secondObserver, fireImmediately: true);

        firstObserver.Notifications.Should().ContainSingle().Which.Breakpoint.Should().Be(Breakpoint.Lg);
        secondObserver.Notifications.Should().ContainSingle().Which.Breakpoint.Should().Be(Breakpoint.Xs);
        (await service.GetCurrentBreakpointAsync()).Should().Be(Breakpoint.Xs);
        jsRuntimeMock.Verify(x => x.InvokeAsync<BrowserWindowSize>("mudResizeListener.getBrowserWindowSize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Exactly(2));
    }

    /// <summary>
    /// A resize event that arrives while an immediate notification is fetching the window size is not replaced by the fetched size.
    /// </summary>
    [Test]
    [CancelAfter(5000)]
    public async Task Subscribe_FireImmediately_WhenResizedDuringWindowSizeFetch_KeepsResizedBreakpoint()
    {
        var ct = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var fetchRelease = new TaskCompletionSource<BrowserWindowSize>(TaskCreationOptions.RunContinuationsAsynchronously);
        jsRuntimeMock
            .Setup(x => x.InvokeAsync<BrowserWindowSize>("mudResizeListener.getBrowserWindowSize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .Returns(() => new ValueTask<BrowserWindowSize>(fetchRelease.Task));
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observer = new BrowserViewportObserverMock();

        var subscribeTask = service.SubscribeAsync(observer, fireImmediately: true);
        await service.RaiseOnResized(new BrowserWindowSize { Width = 400, Height = 800 }, Breakpoint.Xs, service.GetInternalSubscription(observer)!.JavaScriptListenerId);
        fetchRelease.SetResult(new BrowserWindowSize { Width = 1300, Height = 800 });
        await subscribeTask.WaitAsync(ct);

        observer.Notifications.Select(x => x.Breakpoint).Should().Equal(Breakpoint.Xs, Breakpoint.Xs);
    }

    /// <summary>
    /// Concurrent subscriptions for the same observer identifier register once and still cancel the JavaScript listener when unsubscribed.
    /// </summary>
    [Test]
    [CancelAfter(5000)]
    public async Task Subscribe_ConcurrentlyWithSameObserverId_RegistersOnceAndReleasesListenerOnUnsubscribe()
    {
        var ct = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var listenStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var listenRelease = new TaskCompletionSource<IJSVoidResult>(TaskCreationOptions.RunContinuationsAsynchronously);

        jsRuntimeMock
            .Setup(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .Returns(() =>
            {
                listenStarted.TrySetResult();
                return new ValueTask<IJSVoidResult>(listenRelease.Task);
            });

        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observer = new BrowserViewportObserverMock();

        var firstSubscribe = service.SubscribeAsync(observer, fireImmediately: false);
        await listenStarted.Task.WaitAsync(ct);

        var secondSubscribe = service.SubscribeAsync(observer, fireImmediately: false);
        listenRelease.SetResult(Mock.Of<IJSVoidResult>());

        await Task.WhenAll(firstSubscribe, secondSubscribe).WaitAsync(ct);

        service.ObserversCount.Should().Be(1);
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);

        await service.UnsubscribeAsync(observer);

        service.ObserversCount.Should().Be(0);
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.cancelListener", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
    }

    /// <summary>
    /// Many concurrent observers with identical options share a single JavaScript listener and cancel it once when all unsubscribe.
    /// </summary>
    [Test]
    [CancelAfter(5000)]
    public async Task SubscribeAndUnsubscribe_ManyConcurrentObserversWithSameOptions_ShareSingleListener()
    {
        var ct = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var listenStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var listenRelease = new TaskCompletionSource<IJSVoidResult>(TaskCreationOptions.RunContinuationsAsynchronously);

        jsRuntimeMock
            .Setup(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .Returns(() =>
            {
                listenStarted.TrySetResult();
                return new ValueTask<IJSVoidResult>(listenRelease.Task);
            });

        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observers = Enumerable.Range(0, 50).Select(_ => new BrowserViewportObserverMock()).ToArray();

        var firstSubscribe = service.SubscribeAsync(observers[0], fireImmediately: false);
        await listenStarted.Task.WaitAsync(ct);

        var remainingSubscribes = observers.Skip(1).Select(o => service.SubscribeAsync(o, fireImmediately: false)).ToArray();
        listenRelease.SetResult(Mock.Of<IJSVoidResult>());

        await Task.WhenAll(remainingSubscribes.Prepend(firstSubscribe)).WaitAsync(ct);

        var sharedListenerId = service.GetInternalSubscription(observers[0])!.JavaScriptListenerId;
        service.ObserversCount.Should().Be(observers.Length);
        observers.Select(o => service.GetInternalSubscription(o)!.JavaScriptListenerId).Should().AllBeEquivalentTo(sharedListenerId);
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);

        await Task.WhenAll(observers.Select(o => service.UnsubscribeAsync(o))).WaitAsync(ct);

        service.ObserversCount.Should().Be(0);
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.cancelListener", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
    }

    /// <summary>
    /// Calling DisposeAsync more than once and unsubscribing after disposal or for unknown observers are safe no-ops.
    /// </summary>
    [Test]
    public async Task DisposeAsync_CalledTwiceAndUnsubscribeEdgeCases_AreNoOps()
    {
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observer = new BrowserViewportObserverMock();

        await service.UnsubscribeAsync(Guid.NewGuid());
        await service.SubscribeAsync(observer, fireImmediately: false);

        await service.DisposeAsync();
        await service.DisposeAsync();
        await service.UnsubscribeAsync(observer);

        service.ObserversCount.Should().Be(0);
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.dispose", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.cancelListener", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Never);
    }

    /// <summary>
    /// Leaving before JavaScript replies cleans up the late registration without cancelling the next page's listener (#14692).
    /// </summary>
    [Test]
    [CancelAfter(5000)]
    public async Task Unsubscribe_WhileListenForResizeInFlight_CancelsOnlyOldListener()
    {
        var ct = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var listenRelease = new TaskCompletionSource<IJSVoidResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var nextListenRelease = new TaskCompletionSource<IJSVoidResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancelled = new TaskCompletionSource<Guid>(TaskCreationOptions.RunContinuationsAsynchronously);

        jsRuntimeMock
            .SetupSequence(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .Returns(new ValueTask<IJSVoidResult>(listenRelease.Task))
            .Returns(new ValueTask<IJSVoidResult>(nextListenRelease.Task));

        jsRuntimeMock
            .Setup(x => x.InvokeAsync<BrowserWindowSize>("mudResizeListener.getBrowserWindowSize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .ReturnsAsync(new BrowserWindowSize { Width = 1300 });

        jsRuntimeMock
            .Setup(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.cancelListener", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .Callback((string _, CancellationToken _, object[] args) => cancelled.SetResult((Guid)args[0]));

        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observer = new BrowserViewportObserverMock();
        var nextObserver = new BrowserViewportObserverMock();

        var subscribeTask = service.SubscribeAsync(observer, fireImmediately: true);
        var oldId = service.GetInternalSubscription(observer)!.JavaScriptListenerId;
        await service.UnsubscribeAsync(observer).WaitAsync(ct);
        service.GetInternalSubscription(observer).Should().BeNull();

        var nextSubscribe = service.SubscribeAsync(nextObserver, fireImmediately: true);
        var newId = service.GetInternalSubscription(nextObserver)!.JavaScriptListenerId;
        newId.Should().NotBe(oldId);
        await service.RaiseOnResized(new BrowserWindowSize { Width = 400 }, Breakpoint.Xs, oldId);
        nextListenRelease.SetResult(Mock.Of<IJSVoidResult>());
        await nextSubscribe.WaitAsync(ct);
        cancelled.Task.IsCompleted.Should().BeFalse();

        listenRelease.SetResult(Mock.Of<IJSVoidResult>());
        await subscribeTask.WaitAsync(ct);
        (await cancelled.Task.WaitAsync(ct)).Should().Be(oldId);

        nextObserver.Notifications.Should().ContainSingle().Which.Breakpoint.Should().Be(Breakpoint.Lg);
        await service.RaiseOnResized(new BrowserWindowSize { Width = 600 }, Breakpoint.Sm, oldId);
        (await service.GetCurrentBreakpointAsync()).Should().Be(Breakpoint.Lg);
        await service.RaiseOnResized(new BrowserWindowSize { Width = 400 }, Breakpoint.Xs, newId);
        service.ObserversCount.Should().Be(1);
        observer.Notifications.Should().BeEmpty();
        nextObserver.Notifications.Select(x => x.Breakpoint).Should().Equal(Breakpoint.Lg, Breakpoint.Xs);
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Exactly(2));
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.cancelListener", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
    }

    /// <summary>
    /// When listenForResize throws, the failed listener is evicted so subsequent subscriptions with the same options succeed without cancelling an unstarted listener.
    /// </summary>
    [Test]
    [CancelAfter(5000)]
    public async Task Subscribe_WhenListenForResizeThrows_EvictsFailedListenerAndAllowsRetry()
    {
        var ct = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var firstListenStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstListenFail = new TaskCompletionSource<IJSVoidResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var callCount = 0;

        jsRuntimeMock
            .Setup(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .Returns(() =>
            {
                if (Interlocked.Increment(ref callCount) == 1)
                {
                    firstListenStarted.TrySetResult();
                    return new ValueTask<IJSVoidResult>(firstListenFail.Task);
                }

                return new ValueTask<IJSVoidResult>(Mock.Of<IJSVoidResult>());
            });

        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observer1 = new BrowserViewportObserverMock();
        var observer2 = new BrowserViewportObserverMock();
        var observer3 = new BrowserViewportObserverMock();

        var firstSubscribe = service.SubscribeAsync(observer1, fireImmediately: false);
        await firstListenStarted.Task.WaitAsync(ct);

        var secondSubscribe = service.SubscribeAsync(observer2, fireImmediately: false);
        firstListenFail.SetException(new InvalidOperationException("JS interop failed"));

        var firstAction = () => firstSubscribe.WaitAsync(ct);
        var secondAction = () => secondSubscribe.WaitAsync(ct);
        await firstAction.Should().ThrowAsync<InvalidOperationException>();
        await secondAction.Should().ThrowAsync<InvalidOperationException>();

        service.ObserversCount.Should().Be(0);
        service.GetInternalSubscription(observer1).Should().BeNull();
        service.GetInternalSubscription(observer2).Should().BeNull();
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.cancelListener", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Never);

        await service.SubscribeAsync(observer3, fireImmediately: false).WaitAsync(ct);

        service.ObserversCount.Should().Be(1);
        service.GetInternalSubscription(observer3).Should().NotBeNull();
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Exactly(2));
    }

    /// <summary>
    /// Re-subscribing an observer that was previously removed as defunct restores it and honors fireImmediately.
    /// </summary>
    [Test]
    public async Task Subscribe_WhenPreviouslyRemovedAsDefunct_RestoresObserverAndFiresImmediately()
    {
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observerId = Guid.NewGuid();
        var notifications = new List<BrowserViewportEventArgs>();

        await service.SubscribeAsync(observerId, _ => throw new InvalidOperationException("Defunct observer"), fireImmediately: false);
        var subscription = service.GetInternalSubscription(observerId)!;

        await service.RaiseOnResized(new BrowserWindowSize { Width = 800, Height = 600 }, Breakpoint.Sm, subscription.JavaScriptListenerId);
        service.ObserversCount.Should().Be(0);

        await service.SubscribeAsync(observerId, args => notifications.Add(args), fireImmediately: true);

        service.ObserversCount.Should().Be(1);
        notifications.Count.Should().Be(1);
        notifications[0].IsImmediate.Should().BeTrue();
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
    }

    /// <summary>
    /// Unsubscribing while duplicate concurrent subscriptions for the same observer are awaiting listenForResize leaves no observer registered.
    /// </summary>
    [Test]
    [CancelAfter(5000)]
    public async Task Unsubscribe_WhileDuplicateSubscribeForSameObserverInFlight_LeavesNoObserver()
    {
        var ct = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var listenStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var listenRelease = new TaskCompletionSource<IJSVoidResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        jsRuntimeMock
            .Setup(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.cancelListener", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .Callback(() => cancelled.SetResult());

        jsRuntimeMock
            .Setup(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .Returns(() =>
            {
                listenStarted.TrySetResult();
                return new ValueTask<IJSVoidResult>(listenRelease.Task);
            });

        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observer = new BrowserViewportObserverMock();

        var firstSubscribe = service.SubscribeAsync(observer, fireImmediately: true);
        await listenStarted.Task.WaitAsync(ct);

        var secondSubscribe = service.SubscribeAsync(observer, fireImmediately: true);
        var unsubscribeTask = service.UnsubscribeAsync(observer);
        listenRelease.SetResult(Mock.Of<IJSVoidResult>());

        await Task.WhenAll(firstSubscribe, secondSubscribe, unsubscribeTask, cancelled.Task).WaitAsync(ct);

        service.ObserversCount.Should().Be(0);
        service.GetInternalSubscription(observer).Should().BeNull();
        observer.Notifications.Should().BeEmpty();
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.cancelListener", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
    }

    /// <summary>
    /// Exceptions thrown from JS interop during concurrent disposal are ignored cleanly for both subscribe and unsubscribe.
    /// </summary>
    [Test]
    [CancelAfter(5000)]
    public async Task DisposeAsync_WhenJsInteropThrowsDuringSubscribeOrUnsubscribe_CompletesCleanly()
    {
        var ct = NUnit.Framework.TestContext.CurrentContext.CancellationToken;

        // Subscribe path: listenForResize throws OperationCanceledException while service is disposing.
        var listenJsMock = new Mock<IJSRuntime>();
        var listenStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var listenTcs = new TaskCompletionSource<IJSVoidResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        listenJsMock
            .Setup(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .Returns(() =>
            {
                listenStarted.TrySetResult();
                return new ValueTask<IJSVoidResult>(listenTcs.Task);
            });

        var service1 = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, listenJsMock.Object);
        var subscribeTask = service1.SubscribeAsync(new BrowserViewportObserverMock(), fireImmediately: false);
        await listenStarted.Task.WaitAsync(ct);

        await service1.DisposeAsync();
        listenTcs.SetException(new OperationCanceledException("Service disposed"));
        await subscribeTask.WaitAsync(ct);
        service1.ObserversCount.Should().Be(0);

        // Unsubscribe path: cancelListener throws OperationCanceledException while service is disposing.
        var cancelJsMock = new Mock<IJSRuntime>();
        var cancelStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancelTcs = new TaskCompletionSource<IJSVoidResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        cancelJsMock
            .Setup(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.cancelListener", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .Returns(() =>
            {
                cancelStarted.TrySetResult();
                return new ValueTask<IJSVoidResult>(cancelTcs.Task);
            });

        var service2 = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, cancelJsMock.Object);
        var observer2 = new BrowserViewportObserverMock();
        await service2.SubscribeAsync(observer2, fireImmediately: false);

        var unsubscribeTask = service2.UnsubscribeAsync(observer2);
        await cancelStarted.Task.WaitAsync(ct);

        await service2.DisposeAsync();
        cancelTcs.SetException(new OperationCanceledException("Service disposed"));
        await unsubscribeTask.WaitAsync(ct);
        service2.ObserversCount.Should().Be(0);
    }

    /// <summary>
    /// Subscribing, unsubscribing, and subscribing again while another observer's listenForResize for the same options is in flight keeps the newer subscription active.
    /// </summary>
    [Test]
    [CancelAfter(5000)]
    public async Task Subscribe_UnsubscribeAndResubscribe_WhileSharedListenerInFlight_KeepsNewerSubscriptionActive()
    {
        var ct = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var listenStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var listenRelease = new TaskCompletionSource<IJSVoidResult>(TaskCreationOptions.RunContinuationsAsynchronously);

        jsRuntimeMock
            .Setup(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .Returns(() =>
            {
                listenStarted.TrySetResult();
                return new ValueTask<IJSVoidResult>(listenRelease.Task);
            });

        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observer1 = new BrowserViewportObserverMock();
        var observer2 = new BrowserViewportObserverMock();

        Task firstObserverSubscribe;
        Task staleSubscribe;
        Task newerSubscribe;

        var previousContext = SynchronizationContext.Current;
        var lifoContext = new LifoSynchronizationContext();
        SynchronizationContext.SetSynchronizationContext(lifoContext);
        try
        {
            firstObserverSubscribe = service.SubscribeAsync(observer1, fireImmediately: false);
            listenStarted.Task.IsCompleted.Should().BeTrue();

            staleSubscribe = service.SubscribeAsync(observer2, fireImmediately: false);
            var unsubscribeTask = service.UnsubscribeAsync(observer2);
            unsubscribeTask.IsCompleted.Should().BeTrue();

            newerSubscribe = service.SubscribeAsync(observer2, fireImmediately: false);

            listenRelease.SetResult(Mock.Of<IJSVoidResult>());
            lifoContext.Drain();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previousContext);
        }

        firstObserverSubscribe.IsCompleted.Should().BeTrue();
        staleSubscribe.IsCompleted.Should().BeTrue();
        newerSubscribe.IsCompleted.Should().BeTrue();

        await Task.WhenAll(firstObserverSubscribe, staleSubscribe, newerSubscribe).WaitAsync(ct);

        var listenerId = service.GetInternalSubscription(observer1)!.JavaScriptListenerId;
        service.ObserversCount.Should().Be(2);
        service.GetInternalSubscription(observer2)!.JavaScriptListenerId.Should().Be(listenerId);

        await service.RaiseOnResized(new BrowserWindowSize { Width = 1280, Height = 720 }, Breakpoint.Md, listenerId);

        observer1.Notifications.Should().ContainSingle();
        observer2.Notifications.Should().ContainSingle();
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.cancelListener", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Never);
    }

    /// <summary>
    /// A stale refresh subscription waiting on an in-flight shared listener does not remove a newer subscription of the same observer on that listener.
    /// </summary>
    [Test]
    [CancelAfter(5000)]
    public async Task Subscribe_StaleRefreshWhileObserverResubscribesOnSharedListener_KeepsNewerSubscriptionActive()
    {
        var ct = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var listenStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var listenRelease = new TaskCompletionSource<IJSVoidResult>(TaskCreationOptions.RunContinuationsAsynchronously);

        jsRuntimeMock
            .Setup(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .Returns(() =>
            {
                listenStarted.TrySetResult();
                return new ValueTask<IJSVoidResult>(listenRelease.Task);
            });

        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observer1 = new BrowserViewportObserverMock();
        var observer2 = new BrowserViewportObserverMock();

        Task firstObserverSubscribe;
        Task staleSubscribe;
        Task staleRefreshSubscribe;
        Task newerSubscribe;

        var previousContext = SynchronizationContext.Current;
        var lifoContext = new LifoSynchronizationContext();
        SynchronizationContext.SetSynchronizationContext(lifoContext);
        try
        {
            firstObserverSubscribe = service.SubscribeAsync(observer1, fireImmediately: false);
            listenStarted.Task.IsCompleted.Should().BeTrue();

            staleSubscribe = service.SubscribeAsync(observer2, fireImmediately: false);
            staleRefreshSubscribe = service.SubscribeAsync(observer2, fireImmediately: false);
            var unsubscribeTask = service.UnsubscribeAsync(observer2);
            unsubscribeTask.IsCompleted.Should().BeTrue();

            newerSubscribe = service.SubscribeAsync(observer2, fireImmediately: false);

            listenRelease.SetResult(Mock.Of<IJSVoidResult>());
            lifoContext.Drain();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previousContext);
        }

        firstObserverSubscribe.IsCompleted.Should().BeTrue();
        staleSubscribe.IsCompleted.Should().BeTrue();
        staleRefreshSubscribe.IsCompleted.Should().BeTrue();
        newerSubscribe.IsCompleted.Should().BeTrue();

        await Task.WhenAll(firstObserverSubscribe, staleSubscribe, staleRefreshSubscribe, newerSubscribe).WaitAsync(ct);

        var listenerId = service.GetInternalSubscription(observer1)!.JavaScriptListenerId;
        service.ObserversCount.Should().Be(2);
        service.GetInternalSubscription(observer2)!.JavaScriptListenerId.Should().Be(listenerId);

        await service.RaiseOnResized(new BrowserWindowSize { Width = 1280, Height = 720 }, Breakpoint.Md, listenerId);

        observer1.Notifications.Should().ContainSingle();
        observer2.Notifications.Should().ContainSingle();
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.cancelListener", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Never);
    }

    /// <summary>
    /// Removing a defunct observer whose notification failed after the same observer unsubscribed and resubscribed on a shared listener does not drop the newer subscription.
    /// </summary>
    [Test]
    [CancelAfter(5000)]
    public async Task RaiseOnResized_WhenOldCallbackFailsAfterResubscribeOnSharedListener_KeepsNewerSubscriptionActive()
    {
        var ct = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observer1 = new BrowserViewportObserverMock();
        var observer2Id = Guid.NewGuid();
        var notificationStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var failNotification = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var newerNotifications = new List<BrowserViewportEventArgs>();

        await service.SubscribeAsync(observer1, fireImmediately: false).WaitAsync(ct);
        await service.SubscribeAsync(observer2Id, _ =>
        {
            notificationStarted.TrySetResult();
            return failNotification.Task;
        }, fireImmediately: false).WaitAsync(ct);

        var listenerId = service.GetInternalSubscription(observer1)!.JavaScriptListenerId;
        service.GetInternalSubscription(observer2Id)!.JavaScriptListenerId.Should().Be(listenerId);

        var raiseTask = service.RaiseOnResized(new BrowserWindowSize { Width = 1024, Height = 768 }, Breakpoint.Md, listenerId);
        await notificationStarted.Task.WaitAsync(ct);

        await service.UnsubscribeAsync(observer2Id).WaitAsync(ct);
        await service.SubscribeAsync(observer2Id, args => newerNotifications.Add(args), fireImmediately: false).WaitAsync(ct);
        service.GetInternalSubscription(observer2Id)!.JavaScriptListenerId.Should().Be(listenerId);

        failNotification.SetException(new InvalidOperationException("Old observer callback failed"));
        await raiseTask.WaitAsync(ct);

        service.ObserversCount.Should().Be(2);
        newerNotifications.Clear();

        await service.RaiseOnResized(new BrowserWindowSize { Width = 1280, Height = 720 }, Breakpoint.Lg, listenerId).WaitAsync(ct);

        newerNotifications.Should().ContainSingle().Which.Breakpoint.Should().Be(Breakpoint.Lg);
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.cancelListener", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Never);
    }

    /// <summary>
    /// Unsubscribing while listenForResize is in flight resumes on the captured synchronization context before cancelling the JavaScript listener.
    /// </summary>
    [Test]
    [CancelAfter(5000)]
    public async Task Unsubscribe_WhileListenForResizeInFlight_CancelsListenerOnCapturedSynchronizationContext()
    {
        var ct = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var listenStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var listenRelease = new TaskCompletionSource<IJSVoidResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var unsubscribeContext = new CapturingSynchronizationContext();
        var cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        SynchronizationContext? cancelSynchronizationContext = null;
        var postCountAtCancel = 0;

        jsRuntimeMock
            .Setup(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .Returns(() =>
            {
                listenStarted.TrySetResult();
                return new ValueTask<IJSVoidResult>(listenRelease.Task);
            });

        jsRuntimeMock
            .Setup(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.cancelListener", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .Returns(() =>
            {
                cancelSynchronizationContext = SynchronizationContext.Current;
                postCountAtCancel = unsubscribeContext.PostCount;
                cancelled.SetResult();
                return new ValueTask<IJSVoidResult>(Mock.Of<IJSVoidResult>());
            });

        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observer = new BrowserViewportObserverMock();
        var previousContext = SynchronizationContext.Current;

        Task subscribeTask;
        SynchronizationContext.SetSynchronizationContext(null);
        try
        {
            subscribeTask = service.SubscribeAsync(observer, fireImmediately: false);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previousContext);
        }

        await listenStarted.Task.WaitAsync(ct);

        Task unsubscribeTask;
        SynchronizationContext.SetSynchronizationContext(unsubscribeContext);
        try
        {
            unsubscribeTask = service.UnsubscribeAsync(observer);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previousContext);
        }

        unsubscribeTask.IsCompletedSuccessfully.Should().BeTrue();
        listenRelease.SetResult(Mock.Of<IJSVoidResult>());

        await Task.WhenAll(subscribeTask, unsubscribeTask, cancelled.Task).WaitAsync(ct);

        cancelSynchronizationContext.Should().BeSameAs(unsubscribeContext);
        postCountAtCancel.Should().BeGreaterThan(0);
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.cancelListener", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
    }

    /// <summary>
    /// Subscribing two observers with equal ResizeOptions whose breakpoints were added in different orders shares a single JavaScript listener.
    /// </summary>
    [Test]
    public async Task Subscribe_WithEqualOptionsInDifferentBreakpointOrder_SharesSingleJsListener()
    {
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var service = new BrowserViewportService(NullLogger<BrowserViewportService>.Instance, jsRuntimeMock.Object);
        var observer1 = new BrowserViewportObserverMock(new ResizeOptions
        {
            BreakpointDefinitions = new Dictionary<Breakpoint, int>
            {
                [Breakpoint.Sm] = 600,
                [Breakpoint.Md] = 960,
                [Breakpoint.Lg] = 1280,
            }
        });
        var observer2 = new BrowserViewportObserverMock(new ResizeOptions
        {
            BreakpointDefinitions = new Dictionary<Breakpoint, int>
            {
                [Breakpoint.Lg] = 1280,
                [Breakpoint.Md] = 960,
                [Breakpoint.Sm] = 600,
            }
        });

        await service.SubscribeAsync(observer1, fireImmediately: false);
        await service.SubscribeAsync(observer2, fireImmediately: false);

        var subscription1 = service.GetInternalSubscription(observer1);
        var subscription2 = service.GetInternalSubscription(observer2);
        service.ObserversCount.Should().Be(2);
        subscription1.Should().NotBeNull();
        subscription2.Should().NotBeNull();
        subscription2!.JavaScriptListenerId.Should().Be(subscription1!.JavaScriptListenerId);
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.listenForResize", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);

        await service.UnsubscribeAsync(observer1);
        await service.UnsubscribeAsync(observer2);

        service.ObserversCount.Should().Be(0);
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudResizeListenerFactory.cancelListener", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
    }

    private sealed class CapturingSynchronizationContext : SynchronizationContext
    {
        private int _postCount;

        public int PostCount => Volatile.Read(ref _postCount);

        public override void Post(SendOrPostCallback d, object? state)
        {
            Interlocked.Increment(ref _postCount);
            var previous = Current;
            SetSynchronizationContext(this);
            try
            {
                d(state);
            }
            finally
            {
                SetSynchronizationContext(previous);
            }
        }
    }

    private sealed class LifoSynchronizationContext : SynchronizationContext
    {
        private readonly Stack<(SendOrPostCallback Callback, object? State)> _workItems = new();

        public override void Post(SendOrPostCallback d, object? state) => _workItems.Push((d, state));

        public void Drain()
        {
            while (_workItems.Count > 0)
            {
                var (callback, state) = _workItems.Pop();
                callback(state);
            }
        }
    }
}
