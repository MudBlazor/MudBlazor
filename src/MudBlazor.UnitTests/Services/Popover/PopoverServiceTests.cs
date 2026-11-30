// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using AwesomeAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;
using Moq;
using MudBlazor.Interop;
using MudBlazor.UnitTests.Services.Popover.Mocks;
using MudBlazor.Utilities.Background.Batch;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Services.Popover;

#nullable enable
[TestFixture]
public class PopoverServiceTests
{
    private static PopoverService CreateService(IJSRuntime jsRuntime, PopoverOptions? options = null, FakeTimeProvider? timeProvider = null)
    {
        timeProvider ??= new FakeTimeProvider();

        return options is null
            ? new PopoverService(NullLogger<PopoverService>.Instance, jsRuntime, timeProvider)
            : new PopoverService(NullLogger<PopoverService>.Instance, jsRuntime, timeProvider, new OptionsWrapper<PopoverOptions>(options));
    }

    private static PopoverServiceMock CreateMockService(IJSRuntime jsRuntime, PopoverServiceMock.IPopoverTimerMock popoverTimer, FakeTimeProvider? timeProvider = null)
    {
        timeProvider ??= new FakeTimeProvider();

        return new PopoverServiceMock(NullLogger<PopoverService>.Instance, jsRuntime, timeProvider, popoverTimer);
    }

    [Test]
    public void ActivePopovers_ShouldBeEmpty_AtInitialization()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var service = CreateService(jsRuntimeMock);

        // Assert
        service.ActivePopovers.Should().BeEmpty();
    }

    [Test]
    public void IsInitialized_ShouldBeFalse_AtInitialization()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var service = CreateService(jsRuntimeMock);

        // Assert
        service.IsInitialized.Should().BeFalse();
    }

    [Test]
    public async Task IsInitialized_ShouldNotConnectAutomaticallyAfterCreatePopover()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var popover = new PopoverMock();
        var options = new PopoverOptions { CheckForPopoverProvider = false };
        var service = CreateService(jsRuntimeMock, options);

        // Assert
        service.IsInitialized.Should().BeFalse();

        // Act
        await service.CreatePopoverAsync(popover);

        // Assert
        service.IsInitialized.Should().BeFalse();
    }

    [Test]
    public async Task IsInitialized_ShouldConnectAutomaticallyAfterDestroyPopover()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var popover = new PopoverMock();
        var service = CreateService(jsRuntimeMock);

        // Assert
        service.IsInitialized.Should().BeFalse();

        // Act
        await service.DestroyPopoverAsync(popover);

        // Assert
        service.IsInitialized.Should().BeTrue();
    }

    [Test]
    public async Task IsInitialized_ShouldConnectAutomaticallyAfterUpdatePopover()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var popover = new PopoverMock();
        var service = CreateService(jsRuntimeMock);

        // Assert
        service.IsInitialized.Should().BeFalse();

        // Act
        await service.UpdatePopoverAsync(popover);

        // Assert
        service.IsInitialized.Should().BeTrue();
    }

    [Test]
    public async Task IsInitialized_ShouldNotConnectAutomaticallyAfterCountProviders()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var service = CreateService(jsRuntimeMock);

        // Assert
        service.IsInitialized.Should().BeFalse();

        // Act
        await service.GetProviderCountAsync();

        // Assert
        service.IsInitialized.Should().BeFalse();
    }

    [Test]
    [TestCase(true)]
    [TestCase(false)]
    public async Task CreatePopoverAsync_CheckForPopoverProvider(bool checkForPopoverProvider)
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var loggerMock = new Mock<ILogger<PopoverService>>();
        var popover = new PopoverMock();
        var options = new PopoverOptions { CheckForPopoverProvider = checkForPopoverProvider };
        var service = new PopoverService(loggerMock.Object, jsRuntimeMock, new FakeTimeProvider(), new OptionsWrapper<PopoverOptions>(options));

        // Act
        // No MudPopoverProvider is subscribed (ObserversCount == 0).
        // This must never throw: throwing from the popover's OnInitializedAsync tears down the circuit mid-render and surfaces as a cryptic ObjectDisposedException on the other components (#11887).
        // With the check on, it logs an error instead.
        var create = () => service.CreatePopoverAsync(popover);

        // Assert
        await create.Should().NotThrowAsync();
        service.ActivePopovers.Should().ContainSingle(x => x.Id == popover.Id);
        loggerMock.VerifyLogging(PopoverService.MissingProviderMessage, LogLevel.Error, Times.Exactly(checkForPopoverProvider ? 1 : 0));
    }

    [Test]
    public async Task CreatePopoverAsync_LogsMissingProviderOnlyOnce()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var loggerMock = new Mock<ILogger<PopoverService>>();
        var options = new PopoverOptions { CheckForPopoverProvider = true };
        var service = new PopoverService(loggerMock.Object, jsRuntimeMock, new FakeTimeProvider(), new OptionsWrapper<PopoverOptions>(options));

        // Act
        // Several popovers are created without a provider (e.g. multiple pickers on a page).
        // The actionable error must be logged only once so the log is not flooded with the same message.
        await service.CreatePopoverAsync(new PopoverMock());
        await service.CreatePopoverAsync(new PopoverMock());

        // Assert
        service.ActivePopovers.Should().HaveCount(2);
        loggerMock.VerifyLogging(PopoverService.MissingProviderMessage, LogLevel.Error, Times.Once());
    }

    [Test]
    public void Unsubscribe_ShouldThrowWheNullObserver()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var service = CreateService(jsRuntimeMock);

        // Act
        var unsubscribe = () => service.Unsubscribe(null!);

        // Assert
        unsubscribe.Should().Throw<ArgumentNullException>();
    }

    [Test]
    public void Subscribe_ShouldThrowWheNullObserver()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var service = CreateService(jsRuntimeMock);

        // Act
        var subscribe = () => service.Subscribe(null!);

        // Assert
        subscribe.Should().Throw<ArgumentNullException>();
    }

    [Test]
    public async Task CreatePopoverAsync_ShouldThrowWheNullPopover()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var service = CreateService(jsRuntimeMock);

        // Act
        var createPopover = () => service.CreatePopoverAsync(null!);

        // Assert
        await createPopover.Should().ThrowAsync<ArgumentNullException>();
    }

    [Test]
    public async Task CreatePopoverAsync_ShouldAddStateAndNotifyObservers()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var popover = new PopoverMock();
        var service = CreateService(jsRuntimeMock);
        var observer = new PopoverObserverMock();
        service.Subscribe(observer);

        // Act
        await service.CreatePopoverAsync(popover);

        // Assert
        var activePopovers = service.ActivePopovers.Select(x => x.Id).ToList();
        observer.PopoverNotifications.Count.Should().Be(1);
        observer.PopoverNotifications.Should().Contain(popover.Id);
        activePopovers.Should().Contain(popover.Id);
    }

    [Test]
    public async Task CreatePopoverAsync_ShouldUseInjectedTimeProviderForActivationDate()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var timeProvider = new FakeTimeProvider();
        timeProvider.SetUtcNow(new DateTime(2024, 4, 5, 6, 7, 8, DateTimeKind.Utc));
        var popover = new PopoverMock { Open = true };
        var options = new PopoverOptions { CheckForPopoverProvider = false };
        var service = CreateService(jsRuntimeMock, options, timeProvider);

        // Act
        await service.CreatePopoverAsync(popover);

        // Assert
        service.ActivePopovers.Single().ActivationDate.Should().Be(timeProvider.GetLocalNow().DateTime);
    }

    [Test]
    public async Task CreatePopoverAsync_ShouldNotAddDuplicateWhenCalledTwiceWithSameId()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var popover = new PopoverMock();
        var options = new PopoverOptions { CheckForPopoverProvider = false };
        var service = CreateService(jsRuntimeMock, options);

        // Act
        await service.CreatePopoverAsync(popover);
        await service.CreatePopoverAsync(popover);

        // Assert
        service.ActivePopovers.Should().ContainSingle().Which.Id.Should().Be(popover.Id);
    }

    [Test]
    public async Task UpdatePopoverAsync_ShouldThrowWheNullPopover()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var service = CreateService(jsRuntimeMock);

        // Act
        var updatePopover = () => service.UpdatePopoverAsync(null!);

        // Assert
        await updatePopover.Should().ThrowAsync<ArgumentNullException>();
    }

    [Test]
    public async Task UpdatePopoverAsync_ShouldNotUpdateWhenNotCreated()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var popover = new PopoverMock();
        var service = CreateService(jsRuntimeMock);
        var observer = new PopoverObserverMock();
        service.Subscribe(observer);

        // Act
        var result = await service.UpdatePopoverAsync(popover);

        // Assert
        result.Should().BeFalse();
        observer.PopoverNotifications.Should().BeEmpty();
    }

    [Test]
    public async Task UpdatePopoverAsync_ShouldUpdateState()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var popover = new PopoverMock();
        var service = CreateService(jsRuntimeMock);
        var observer = new PopoverObserverMock();
        service.Subscribe(observer);

        // Act
        await service.CreatePopoverAsync(popover);

        RenderFragment newRenderFragment = _ => { };
        popover.ChildContent = newRenderFragment;
        popover.Open = true;
        popover.PopoverClass = "popoverClass";
        popover.PopoverStyles = "popoverStyle";
        popover.Tag = "my-tag";
        popover.UserAttributes = new Dictionary<string, object?>
        {
            { "key1", "value1" },
            { "key2", false }
        };

        var updatedState = service.ActivePopovers.FirstOrDefault(x => x.Id == popover.Id);

        //Assert before update
        updatedState.Should().NotBeNull();
        updatedState!.ShowContent.Should().BeFalse();
        updatedState.Class.Should().BeEmpty();
        updatedState.Style.Should().BeEmpty();
        updatedState.Tag.Should().BeNull();
        updatedState.UserAttributes.Should().BeEmpty();
        updatedState.Fragment.Should().BeNull();

        //Act
        var isUpdated = await service.UpdatePopoverAsync(popover);

        // Assert after update
        isUpdated.Should().BeTrue();
        updatedState.ShowContent.Should().Be(popover.Open);
        updatedState.Class.Should().Be(popover.PopoverClass);
        updatedState.Style.Should().Be(popover.PopoverStyles);
        updatedState.Tag.Should().Be(popover.Tag);
        updatedState.UserAttributes.Should().BeSameAs(popover.UserAttributes);
        updatedState.Fragment.Should().Be(newRenderFragment);

        //Assert
        //two notifications from CreatePopoverAsync and UpdatePopoverAsync
        observer.PopoverNotifications.Count.Should().Be(2);
        observer.PopoverNotifications.Should().Contain(popover.Id);
    }

    [Test]
    public async Task UpdatePopoverAsync_ShouldNotUpdateStateWhenDestroyed()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var popover = new PopoverMock();
        var service = CreateService(jsRuntimeMock);
        var observer = new PopoverObserverMock();
        service.Subscribe(observer);

        // Act
        await service.CreatePopoverAsync(popover);
        //Get reference before destroyed
        var updatedState = service.ActivePopovers.FirstOrDefault(x => x.Id == popover.Id);
        var isDestroyed = await service.DestroyPopoverAsync(popover);
        popover.Open = true;
        popover.PopoverClass = "popoverClass";
        popover.PopoverStyles = "popoverStyle";
        popover.Tag = "my-tag";
        popover.UserAttributes = new Dictionary<string, object?>
        {
            { "key1", "value1" },
            { "key2", false }
        };

        var isUpdated = await service.UpdatePopoverAsync(popover);

        // Assert
        updatedState.Should().NotBeNull();
        isDestroyed.Should().BeTrue();
        isUpdated.Should().BeFalse();
        updatedState!.ShowContent.Should().BeFalse();
        updatedState.Class.Should().BeEmpty();
        updatedState.Style.Should().BeEmpty();
        updatedState.Tag.Should().BeNull();
        updatedState.UserAttributes.Should().BeEmpty();
        //two notifications from CreatePopoverAsync and DestroyPopover, UpdatePopoverAsync shouldn't fire notification since destroyed
        observer.PopoverNotifications.Count.Should().Be(2);
        observer.PopoverNotifications.Should().Contain(popover.Id);
    }

    [Test]
    public async Task UpdatePopoverAsync_ShouldNotUpdateStateWhenDetached()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var popover = new PopoverMock();
        var service = CreateService(jsRuntimeMock);
        var observer = new PopoverObserverMock();
        service.Subscribe(observer);

        // Act
        await service.CreatePopoverAsync(popover);
        //Get reference before destroyed
        var updatedState = service.ActivePopovers.FirstOrDefault(x => x.Id == popover.Id);
        if (updatedState is MudPopoverHolder internalHolder)
        {
            internalHolder.IsDetached = true;
        }

        var isUpdated = await service.UpdatePopoverAsync(popover);

        // Assert
        isUpdated.Should().BeFalse();
    }

    [Test]
    public async Task DestroyPopoverAsync_ShouldThrowWheNullPopover()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var service = CreateService(jsRuntimeMock);

        // Act
        var destroyPopover = () => service.DestroyPopoverAsync(null!);

        // Assert
        await destroyPopover.Should().ThrowAsync<ArgumentNullException>();
    }

    [Test]
    public async Task DestroyPopoverAsync_ShouldNotDestroyWhenNotCreated()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var popover = new PopoverMock();
        var service = CreateService(jsRuntimeMock);
        var observer = new PopoverObserverMock();
        service.Subscribe(observer);

        // Act
        var result = await service.DestroyPopoverAsync(popover);

        // Assert
        result.Should().BeFalse();
        observer.PopoverNotifications.Should().BeEmpty();
    }

    [Test]
    public async Task DestroyPopoverAsync_ShouldRemoveStateAndNotifyObservers()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var popover = new PopoverMock();
        var service = CreateService(jsRuntimeMock);
        var observer = new PopoverObserverMock();
        service.Subscribe(observer);

        // Act
        await service.CreatePopoverAsync(popover);
        var isDestroyed = await service.DestroyPopoverAsync(popover);

        // Assert
        isDestroyed.Should().BeTrue();
        service.ActivePopovers.Should().BeEmpty();
        //two notifications from CreatePopoverAsync and DestroyPopover
        observer.PopoverNotifications.Count.Should().Be(2);
        observer.PopoverNotifications.Should().Contain(popover.Id);
    }

    [Test]
    public async Task DestroyPopoverAsync_ShouldQueueForDisconnect()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var popoverOne = new PopoverMock();
        var popoverTwo = new PopoverMock();
        var popoverThree = new PopoverMock();
        var options = new PopoverOptions { CheckForPopoverProvider = false };
        var service = CreateService(jsRuntimeMock, options);

        // Act
        await service.CreatePopoverAsync(popoverOne);
        await service.CreatePopoverAsync(popoverTwo);
        await service.CreatePopoverAsync(popoverThree);
        var isDestroyedOne = await service.DestroyPopoverAsync(popoverOne);
        var isDestroyedTwo = await service.DestroyPopoverAsync(popoverTwo);
        var isDestroyedThree = await service.DestroyPopoverAsync(popoverThree);

        // Assert
        service.QueueCount.Should().Be(3);
        isDestroyedOne.Should().BeTrue();
        isDestroyedTwo.Should().BeTrue();
        isDestroyedThree.Should().BeTrue();
    }

    [Test]
    public async Task CreatePopoverAsync_UpdatePopoverAsync_DestroyPopoverAsync_ShouldNotifyContainerWithCorrespondingOperation()
    {
        //Arrange
        var containerNotificationList = new List<PopoverHolderContainer>();
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var popover = new PopoverMock();
        var service = CreateService(jsRuntimeMock);
        var observerMock = new Mock<IPopoverObserver>();
        service.Subscribe(observerMock.Object);

        observerMock
            .Setup(h => h.PopoverCollectionUpdatedNotificationAsync(
                It.IsAny<PopoverHolderContainer>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask)
            .Callback<PopoverHolderContainer, CancellationToken>((container, _) => containerNotificationList.Add(container));

        // Act
        await service.CreatePopoverAsync(popover);
        await service.UpdatePopoverAsync(popover);
        await service.DestroyPopoverAsync(popover);

        // Assert
        var firstNotification = containerNotificationList.ElementAt(0);
        var secondNotification = containerNotificationList.ElementAt(1);
        var thirdNotification = containerNotificationList.ElementAt(2);
        containerNotificationList.Count.Should().Be(3);
        firstNotification.Operation.Should().Be(PopoverHolderOperation.Create);
        secondNotification.Operation.Should().Be(PopoverHolderOperation.Update);
        thirdNotification.Operation.Should().Be(PopoverHolderOperation.Remove);
    }

    [Test]
    public async Task MudPopoverState_ShouldIsConnected()
    {
        // Arrange
        var jsRuntimeMock = new Mock<IJSRuntime>();
        jsRuntimeMock.Setup(x => x.InvokeAsync<bool>("mudPopover.connect", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .ReturnsAsync(true);
        var popover = new PopoverMock();
        var options = new PopoverOptions { CheckForPopoverProvider = false };
        var service = CreateService(jsRuntimeMock.Object, options);

        // Act
        await service.CreatePopoverAsync(popover);
        var updatedState = service.ActivePopovers.FirstOrDefault(x => x.Id == popover.Id);

        //Assert
        updatedState.Should().NotBeNull();
        updatedState!.IsConnected.Should().BeFalse();
        updatedState.IsDetached.Should().BeFalse();

        // Act
        var isUpdated = await service.UpdatePopoverAsync(popover);

        //Assert
        isUpdated.Should().BeTrue();
        updatedState.IsConnected.Should().BeTrue();
        updatedState.IsDetached.Should().BeFalse();
    }

    /// <summary>
    /// The next update retries a connection when JavaScript could not find the rendered nodes (#14273).
    /// </summary>
    [Test]
    public async Task UpdatePopover_RetriesMissingBrowserRegistration()
    {
        var jsRuntimeMock = new Mock<IJSRuntime>();
        jsRuntimeMock.SetupSequence(x => x.InvokeAsync<bool>("mudPopover.connect", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .ReturnsAsync(false)
            .ReturnsAsync(true);
        await using var service = CreateService(jsRuntimeMock.Object, new PopoverOptions { CheckForPopoverProvider = false });
        var popover = new PopoverMock();
        await service.CreatePopoverAsync(popover);
        var holder = service.ActivePopovers.Single();

        await service.UpdatePopoverAsync(popover);
        holder.IsConnected.Should().BeFalse();

        await service.UpdatePopoverAsync(popover);
        holder.IsConnected.Should().BeTrue();
    }

    /// <summary>
    /// A popover destroyed during reconnection discards any browser registration returned after its removal (#14273).
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    [CancelAfter(5000)]
    public async Task ReconnectPopover_CleansUpLateBrowserRegistration(bool browserConnected)
    {
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var connectStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var connectResult = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var jsRuntime = new Mock<IJSRuntime>();
        jsRuntime.Setup(x => x.InvokeAsync<bool>("mudPopover.connect", It.IsAny<CancellationToken>(), It.IsAny<object[]>()))
            .Callback(() => connectStarted.TrySetResult())
            .Returns(new ValueTask<bool>(connectResult.Task));

        await using var service = CreateService(jsRuntime.Object, new PopoverOptions { CheckForPopoverProvider = false });
        var popover = new PopoverMock();
        await service.CreatePopoverAsync(popover);
        var holder = (MudPopoverHolder)service.ActivePopovers.Single();

        var reconnect = service.ReconnectPopoverAsync(holder);
        await connectStarted.Task.WaitAsync(cancellationToken);
        (await service.DestroyPopoverAsync(popover).WaitAsync(cancellationToken)).Should().BeTrue();
        connectResult.SetResult(browserConnected);
        await reconnect.WaitAsync(cancellationToken);

        holder.IsDetached.Should().BeTrue();
        holder.IsConnected.Should().BeFalse();
        service.ActivePopovers.Should().BeEmpty();
        jsRuntime.Verify(x => x.InvokeAsync<IJSVoidResult>("mudPopover.disconnect", It.IsAny<CancellationToken>(),
            It.Is<object[]>(args => args.Length == 2 && args[0] is string && (Guid)args[1] == popover.Id)),
            browserConnected ? Times.Once() : Times.Never());
    }

    /// <summary>
    /// Reconnecting a holder from an earlier provider snapshot skips JavaScript once the popover or service is gone (#14273).
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task ReconnectPopover_SkipsDestroyedPopoversAndDisposedServices(bool disposeService)
    {
        var jsRuntime = new Mock<IJSRuntime>();
        await using var service = CreateService(jsRuntime.Object, new PopoverOptions { CheckForPopoverProvider = false });
        var popover = new PopoverMock();
        await service.CreatePopoverAsync(popover);
        var holder = (MudPopoverHolder)service.ActivePopovers.Single();

        if (disposeService)
        {
            await service.DisposeAsync();
        }
        else
        {
            (await service.DestroyPopoverAsync(popover)).Should().BeTrue();
        }

        await service.ReconnectPopoverAsync(holder);

        holder.IsConnected.Should().BeFalse();
        jsRuntime.Verify(x => x.InvokeAsync<bool>("mudPopover.connect", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Never);
    }

    [Test]
    public async Task MudPopoverState_ShouldIsDetached()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var popover = new PopoverMock();
        var options = new PopoverOptions { CheckForPopoverProvider = false };
        var service = CreateService(jsRuntimeMock, options);

        // Act
        await service.CreatePopoverAsync(popover);
        var updatedState = service.ActivePopovers.FirstOrDefault(x => x.Id == popover.Id);

        //Assert
        updatedState.Should().NotBeNull();
        updatedState!.IsConnected.Should().BeFalse();
        updatedState.IsDetached.Should().BeFalse();

        // Act
        var isDestroyed = await service.DestroyPopoverAsync(popover);

        //Assert
        isDestroyed.Should().BeTrue();
        updatedState.IsConnected.Should().BeFalse();
        updatedState.IsDetached.Should().BeTrue();
    }

    [Test]
    [CancelAfter(5000)]
    public async Task CreatePopoverAsync_UpdatePopoverAsync_DestroyPopoverAsync_ShouldInvokeJS()
    {
        // Arrange
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var popover = new PopoverMock();
        var popoverTimerMock = new Mock<PopoverServiceMock.IPopoverTimerMock>();
        var batchCompletion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var timeProvider = new FakeTimeProvider();
        var service = CreateMockService(jsRuntimeMock.Object, popoverTimerMock.Object, timeProvider);
        var observer = new PopoverObserverMock();
        service.Subscribe(observer);

        popoverTimerMock
            .Setup(h => h.OnBatchTimerElapsedAfterAsync(
                It.IsAny<IReadOnlyCollection<MudPopoverHolder>>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask)
            .Callback(() => batchCompletion.TrySetResult());

        jsRuntimeMock.Setup(x => x.InvokeAsync<IJSVoidResult>("mudPopover.initialize", It.IsAny<CancellationToken>(),
                It.Is<object[]>(y => y.Length == 4 && y[0] is string)))
            .ReturnsAsync(Mock.Of<IJSVoidResult>())
            .Verifiable();

        jsRuntimeMock.Setup(x => x.InvokeAsync<bool>("mudPopover.connect", It.IsAny<CancellationToken>(),
                It.Is<object[]>(y => y.Length == 2 && y[0] is string && (Guid)y[1] == popover.Id)))
            .ReturnsAsync(true)
            .Verifiable();

        jsRuntimeMock.Setup(x => x.InvokeAsync<IJSVoidResult>("mudPopover.disconnect", It.IsAny<CancellationToken>(),
                It.Is<object[]>(y => y.Length == 2 && y[0] is string && (Guid)y[1] == popover.Id)))
            .Returns(new ValueTask<IJSVoidResult>())
            .Verifiable();

        // Act
        await service.CreatePopoverAsync(popover);
        popover.ChildContent = _ => { };
        popover.PopoverClass = "my-new-extra-class";
        popover.PopoverStyles = "my-new-extra-style:2px";
        popover.Open = true;
        await service.UpdatePopoverAsync(popover);
        await service.DestroyPopoverAsync(popover);
        timeProvider.Advance(service.PopoverOptions.QueueDelay);
        await batchCompletion.Task;

        // Assert
        jsRuntimeMock.Verify();
        jsRuntimeMock.VerifyNoOtherCalls();
    }

    [Test]
    [CancelAfter(5000)]
    public async Task DisposeAsync_ShouldCancelDetachRange()
    {
        // Arrange
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var popoverTimerMock = new Mock<PopoverServiceMock.IPopoverTimerMock>();
        var beforeBatchCompletion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var afterBatchCompletion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var timeProvider = new FakeTimeProvider();
        var service = CreateMockService(jsRuntimeMock.Object, popoverTimerMock.Object, timeProvider);
        var observer = new PopoverObserverMock();
        var popovers = new[] { new PopoverMock(), new PopoverMock(), new PopoverMock(), new PopoverMock() };
        service.Subscribe(observer);

        popoverTimerMock
            .Setup(h => h.OnBatchTimerElapsedBeforeAsync(
                It.IsAny<IReadOnlyCollection<MudPopoverHolder>>(),
                It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                // Call dispose immediately before the DetachRangeAsync about to fire.
                beforeBatchCompletion.TrySetResult();
                await service.DisposeAsync();
            });

        popoverTimerMock
            .Setup(h => h.OnBatchTimerElapsedAfterAsync(
                It.IsAny<IReadOnlyCollection<MudPopoverHolder>>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask)
            .Callback(() => afterBatchCompletion.TrySetResult());

        // Act
        foreach (var popover in popovers)
        {
            await service.CreatePopoverAsync(popover);
        }

        foreach (var popover in popovers)
        {
            // Necessary to make them connect to check if "mudPopover.disconnect" was invoked otherwise will be skipped.
            await service.UpdatePopoverAsync(popover);
        }

        foreach (var popover in popovers)
        {
            await service.DestroyPopoverAsync(popover);
        }

        timeProvider.Advance(service.PopoverOptions.QueueDelay);
        await beforeBatchCompletion.Task;
        await afterBatchCompletion.Task;

        // Assert
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudPopover.disconnect", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Never);
    }

    [Test]
    public async Task DisposeAsync_ShouldClearActivePopovers()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var service = CreateService(jsRuntimeMock);
        var observer = new PopoverObserverMock();
        service.Subscribe(observer);

        await service.CreatePopoverAsync(new PopoverMock());
        await service.CreatePopoverAsync(new PopoverMock());

        // Act
        await service.DisposeAsync();

        // Assert
        service.QueueCount.Should().Be(0);
        service.ActivePopovers.Should().BeEmpty();
    }

    [Test]
    public async Task DisposeAsync_ShouldClearAllObservers()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var service = CreateService(jsRuntimeMock);
        var popover = new PopoverMock();
        service.Subscribe(new PopoverObserverMock());
        service.Subscribe(new PopoverObserverMock());
        service.Subscribe(new PopoverObserverMock());
        service.Subscribe(new PopoverObserverMock());
        service.Subscribe(new PopoverObserverMock());
        var beforeObserversCount = service.ObserversCount;

        // Act
        await service.CreatePopoverAsync(popover);
        await service.DisposeAsync();
        var afterObserversCount = service.ObserversCount;

        // Assert
        beforeObserversCount.Should().Be(5);
        afterObserversCount.Should().Be(0);
    }

    [Test]
    public async Task DisposeAsync_WhenNeverInitialized_ShouldNotCallJsDispose()
    {
        // A scoped service is disposed by the DI scope at the end of a prerender request, before a
        // circuit exists. With no JS initialization there is nothing to tear down, so DisposeAsync
        // must not call JS - otherwise it throws a first-chance InvalidOperationException. See #12574.
        // Arrange
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var service = CreateService(jsRuntimeMock.Object);

        // Act
        await service.DisposeAsync();

        // Assert
        service.IsInitialized.Should().BeFalse();
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudPopover.dispose", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Never);
    }

    [Test]
    public async Task DisposeAsync_WhenInitialized_ShouldCallJsDispose()
    {
        // Arrange
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var service = CreateService(jsRuntimeMock.Object);
        await service.UpdatePopoverAsync(new PopoverMock());

        // Act
        await service.DisposeAsync();

        // Assert
        service.IsInitialized.Should().BeTrue();
        jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudPopover.dispose", It.IsAny<CancellationToken>(), It.IsAny<object[]>()), Times.Once);
    }

    [Test]
    public async Task DisposeAsync_ShouldNotAcceptObservers()
    {
        // Arrange
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var service = CreateService(jsRuntimeMock);

        // Act
        await service.DisposeAsync();
        service.Subscribe(new PopoverObserverMock());

        // Assert
        service.ObserversCount.Should().Be(0);
    }
    [Test]
    public async Task DisposeAsync_ShouldNotCreateOrUpdateWhenDisposed()
    {
        // Arrange
        var popoverOperations = new List<PopoverHolderOperation>();
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var service = CreateService(jsRuntimeMock);
        var popover = new PopoverMock();
        var observerMock = new Mock<IPopoverObserver>();
        service.Subscribe(observerMock.Object);

        observerMock
            .Setup(h => h.PopoverCollectionUpdatedNotificationAsync(
                It.IsAny<PopoverHolderContainer>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask)
            .Callback<PopoverHolderContainer, CancellationToken>((container, token) =>
            {
                popoverOperations.Add(container.Operation);
            });

        // Act
        await service.DisposeAsync();
        await service.CreatePopoverAsync(popover);
        await service.UpdatePopoverAsync(popover);

        // Assert
        popoverOperations.Should().BeEquivalentTo(new[] { PopoverHolderOperation.Remove });
    }

    [Test]
    public async Task DisposeAsync_PopoverCollectionUpdatedNotificationAsync_IsCancellationRequested()
    {
        //Arrange
        var isCancellationRequested = false;
        var jsRuntimeMock = Mock.Of<IJSRuntime>();
        var popover = new PopoverMock();
        var service = CreateService(jsRuntimeMock);
        var observerMock = new Mock<IPopoverObserver>();
        service.Subscribe(observerMock.Object);

        observerMock
            .Setup(h => h.PopoverCollectionUpdatedNotificationAsync(
                It.IsAny<PopoverHolderContainer>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask)
            .Callback<PopoverHolderContainer, CancellationToken>((container, token) =>
            {
                isCancellationRequested = token.IsCancellationRequested;
            });

        // Act
        await service.CreatePopoverAsync(popover);

        // Assert
        isCancellationRequested.Should().BeFalse();

        // Act
        await service.DisposeAsync();

        // Assert
        isCancellationRequested.Should().BeTrue();
    }
}
