// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;
using MudBlazor.Extensions;
using MudBlazor.Interop;
using MudBlazor.Services;
using MudBlazor.Utilities.ObserverManager;

namespace MudBlazor;

/// <summary>
/// Tracks browser window size changes and resolves them to MudBlazor breakpoints.
/// </summary>
/// <remarks>
/// This service manages the JS listener lifecycle, caches the latest size, and notifies observers so components can respond to viewport changes without rolling their own interop.
/// </remarks>
internal sealed class BrowserViewportService : IBrowserViewportService
{
    private int _disposed;
    private readonly CancellationToken _cancellationToken;
    private readonly ResizeListenerInterop _resizeListenerInterop;
    private readonly CancellationTokenSource _cancellationTokenSource;
    private readonly Lazy<DotNetObjectReference<BrowserViewportService>> _dotNetReferenceLazy;
    private readonly ObserverManager<SubscriptionEntry, IBrowserViewportObserver> _observerManager;
    private readonly ConcurrentDictionary<ResizeOptions, JsListenerEntry> _listenersByOptions = new();
    private readonly ConcurrentDictionary<Guid, SubscriptionEntry> _subscriptionsByObserverId = new();

    private bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    private BrowserWindowSize? _latestWindowSize;
    // ReSharper disable once NotAccessedField.Local
    private Breakpoint _latestBreakpoint = Breakpoint.None;

    /// <inheritdoc />
    public ResizeOptions ResizeOptions { get; }

    /// <summary>
    /// Gets the number of observers.
    /// </summary>
    /// <remarks>
    /// This property is not exposed in the public API of the <see cref="IBrowserViewportService"/> interface and is intended for internal use only.
    /// </remarks>
    internal int ObserversCount => _observerManager.Count;

    [DynamicDependency(nameof(RaiseOnResized))]
    [DynamicDependency(DynamicallyAccessedMemberTypes.All, typeof(ResizeOptions))]
    public BrowserViewportService(ILogger<BrowserViewportService> logger, IJSRuntime jsRuntime, IOptions<ResizeOptions>? options = null)
    {
        ResizeOptions = options?.Value ?? new ResizeOptions();
        _cancellationTokenSource = new CancellationTokenSource();
        // Cache the token to avoid passing the CancellationTokenSource itself because it will throw once you access it after it's disposed
        _cancellationToken = _cancellationTokenSource.Token;
        _resizeListenerInterop = new ResizeListenerInterop(jsRuntime);
        _observerManager = new ObserverManager<SubscriptionEntry, IBrowserViewportObserver>(logger);
        _dotNetReferenceLazy = new Lazy<DotNetObjectReference<BrowserViewportService>>(CreateDotNetObjectReference);
    }

    /// <summary>
    /// Notifies observers when the browser size has changed and fires this method. 
    /// This method is invoked from the JavaScript code.
    /// </summary>
    /// <param name="browserWindowSize">The <see cref="BrowserWindowSize"/> representing the updated browser window size.</param>
    /// <param name="breakpoint">The <see cref="Breakpoint"/> representing the updated breakpoint.</param>
    /// <param name="javaScriptListenerId">The unique identifier of the JavaScript listener.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <remarks>
    /// This method is not exposed in the public API of the <see cref="IBrowserViewportService"/> interface and is intended to be used by JS and testing.
    /// </remarks>
    [JSInvokable]
    public Task RaiseOnResized(BrowserWindowSize browserWindowSize, Breakpoint breakpoint, Guid javaScriptListenerId)
    {
        // A listener awaiting cancellation can still report the previous page's size.
        if (!_listenersByOptions.Any(pair => pair.Value.Id == javaScriptListenerId))
        {
            return Task.CompletedTask;
        }

        _latestWindowSize = browserWindowSize;
        _latestBreakpoint = breakpoint;

        // Filters observers based on a predicate to notify only those that match the JavaScript listener ID.
        // Without this predicate, notifications from unrelated JavaScript listeners would be received, potentially causing duplicate or unwanted notifications for the observer.
        // This is due to the fact that BrowserViewportService instance is shared across all JavaScript listeners
        return _observerManager
            .NotifyAsync(observer => observer.NotifyBrowserViewportChangeAsync(
                    new BrowserViewportEventArgs(
                        javaScriptListenerId,
                        browserWindowSize,
                        breakpoint)
                ), predicate: (entry, _) => entry.Subscription.JavaScriptListenerId == javaScriptListenerId);
    }

    /// <inheritdoc />
    public async Task SubscribeAsync(IBrowserViewportObserver observer, bool fireImmediately = true)
    {
        ArgumentNullException.ThrowIfNull(observer);

        if (IsDisposed || await TryRefreshExistingSubscriptionAsync(observer, fireImmediately))
        {
            return;
        }

        // Always clone the ResizeOptions, regardless of the circumstances.
        // This is necessary because the options may originate from the "ResizeOptions" variable (IOptions<ResizeOptions>) - these are the user-defined options when adding this service in the DI container.
        // Only the user should be allowed to modify these settings, and the service should not directly modify the reference to prevent potential bugs.
        var optionsClone = (observer.ResizeOptions ?? ResizeOptions).Clone();
        // Safe to modify now
        optionsClone.BreakpointDefinitions = BreakpointGlobalOptions.GetDefaultOrUserDefinedBreakpointDefinition(optionsClone, ResizeOptions);

        if (_listenersByOptions.IsEmpty)
        {
            // Only resize events keep the cached size current, so it may be outdated if nothing was listening.
            _latestWindowSize = null;
        }

        var listener = AcquireListener(optionsClone, out var isCreator);
        var subscription = new BrowserViewportSubscription(listener.Id, observer.Id, optionsClone);
        var entry = new SubscriptionEntry(subscription, listener);

        if (!_subscriptionsByObserverId.TryAdd(observer.Id, entry))
        {
            try
            {
                await EnsureListenerStartedAsync(listener, isCreator);
            }
            finally
            {
                await ReleaseListenerAsync(listener);
            }

            await TryRefreshExistingSubscriptionAsync(observer, fireImmediately);
            return;
        }

        await CompleteNewSubscriptionAsync(observer, fireImmediately, entry, isCreator);
    }

    /// <inheritdoc />
    public Task SubscribeAsync(Guid observerId, Action<BrowserViewportEventArgs> lambda, ResizeOptions? options = null, bool fireImmediately = true)
    {
        ArgumentNullException.ThrowIfNull(lambda);

        return SubscribeAsync(new BrowserViewportLambdaObserver(observerId, lambda, options), fireImmediately);
    }

    /// <inheritdoc />
    public Task SubscribeAsync(Guid observerId, Func<BrowserViewportEventArgs, Task> lambda, ResizeOptions? options = null, bool fireImmediately = true)
    {
        ArgumentNullException.ThrowIfNull(lambda);

        return SubscribeAsync(new BrowserViewportLambdaTaskObserver(observerId, lambda, options), fireImmediately);
    }

    /// <inheritdoc />
    public Task UnsubscribeAsync(IBrowserViewportObserver observer)
    {
        ArgumentNullException.ThrowIfNull(observer);

        return UnsubscribeAsync(observer.Id);
    }

    /// <inheritdoc />
    public async Task UnsubscribeAsync(Guid observerId)
    {
        if (IsDisposed || !_subscriptionsByObserverId.TryRemove(observerId, out var entry))
        {
            return;
        }

        _observerManager.Unsubscribe(entry);
        await ReleaseListenerAsync(entry.Listener);
    }

    /// <inheritdoc />
    public async Task<bool> IsMediaQueryMatchAsync(string mediaQuery)
    {
        return await _resizeListenerInterop.MatchMedia(mediaQuery, CancellationToken.None);
    }

    /// <inheritdoc />
    public async Task<bool> IsBreakpointWithinWindowSizeAsync(Breakpoint breakpoint)
    {
        if (breakpoint == Breakpoint.None)
        {
            return false;
        }

        if (breakpoint == Breakpoint.Always)
        {
            return true;
        }

        var currentBreakpoint = await GetCurrentBreakpointAsync();

        return await IsBreakpointWithinReferenceSizeAsync(breakpoint, currentBreakpoint);
    }

    /// <inheritdoc />
    public Task<bool> IsBreakpointWithinReferenceSizeAsync(Breakpoint breakpoint, Breakpoint reference)
    {
        var isBreakpointMet = breakpoint switch
        {
            Breakpoint.None => false,
            Breakpoint.Always => true,
            Breakpoint.Xs => reference == Breakpoint.Xs,
            Breakpoint.Sm => reference == Breakpoint.Sm,
            Breakpoint.Md => reference == Breakpoint.Md,
            Breakpoint.Lg => reference == Breakpoint.Lg,
            Breakpoint.Xl => reference == Breakpoint.Xl,
            Breakpoint.Xxl => reference == Breakpoint.Xxl,
            // * and down
            Breakpoint.SmAndDown => reference <= Breakpoint.Sm,
            Breakpoint.MdAndDown => reference <= Breakpoint.Md,
            Breakpoint.LgAndDown => reference <= Breakpoint.Lg,
            Breakpoint.XlAndDown => reference <= Breakpoint.Xl,
            // * and up
            Breakpoint.SmAndUp => reference >= Breakpoint.Sm,
            Breakpoint.MdAndUp => reference >= Breakpoint.Md,
            Breakpoint.LgAndUp => reference >= Breakpoint.Lg,
            Breakpoint.XlAndUp => reference >= Breakpoint.Xl,
            _ => false
        };

        return Task.FromResult(isBreakpointMet);
    }

    /// <inheritdoc />
    public async Task<Breakpoint> GetCurrentBreakpointAsync()
    {
        var breakpointDefinition = BreakpointGlobalOptions.GetDefaultOrUserDefinedBreakpointDefinition(ResizeOptions);

        // Note: we don't need to get the size if we are listening for updates, so only if onResized==null, get the actual size
        // But there is potential problem, if there are no active observers, you are stuck will old cached value, it's not clear if such cases should be handled
        var windowSize = _latestWindowSize ??= await _resizeListenerInterop.GetBrowserWindowSize(CancellationToken.None);

        if (windowSize == null)
            return Breakpoint.Xs;
        if (windowSize.Width >= breakpointDefinition[Breakpoint.Xxl])
            return Breakpoint.Xxl;
        if (windowSize.Width >= breakpointDefinition[Breakpoint.Xl])
            return Breakpoint.Xl;
        if (windowSize.Width >= breakpointDefinition[Breakpoint.Lg])
            return Breakpoint.Lg;
        if (windowSize.Width >= breakpointDefinition[Breakpoint.Md])
            return Breakpoint.Md;
        if (windowSize.Width >= breakpointDefinition[Breakpoint.Sm])
            return Breakpoint.Sm;

        return Breakpoint.Xs;
    }

    /// <inheritdoc />
    public async Task<BrowserWindowSize> GetCurrentBrowserWindowSizeAsync()
    {
        return await _resizeListenerInterop.GetBrowserWindowSize(CancellationToken.None);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        await _cancellationTokenSource.CancelAsync();
        _subscriptionsByObserverId.Clear();
        _listenersByOptions.Clear();
        _observerManager.Clear();

        // Only tear down the JS listener if one was ever created.
        // During prerendering the DI scope disposes this service before a circuit exists; skipping the call avoids a first-chance InvalidOperationException and cannot leak, since nothing was registered on the JS side.
        if (_dotNetReferenceLazy.IsValueCreated)
        {
            _dotNetReferenceLazy.Value.Dispose();

            // Do not send our CancellationTokenSource as it was cancelled.
            await _resizeListenerInterop.DisposeAsync(CancellationToken.None);
        }

        _cancellationTokenSource.Dispose();
    }

    // ReSharper disable once UnusedMember.Global used in tests
    internal BrowserViewportSubscription? GetInternalSubscription(IBrowserViewportObserver observer) => GetInternalSubscription(observer.Id);

    internal BrowserViewportSubscription? GetInternalSubscription(Guid observerId) =>
        _subscriptionsByObserverId.TryGetValue(observerId, out var entry) ? entry.Subscription : null;

    private bool IsCurrentSubscription(Guid observerId, SubscriptionEntry expected) =>
        !IsDisposed && _subscriptionsByObserverId.TryGetValue(observerId, out var current) && ReferenceEquals(current, expected);

    private void CleanupIfDisposed(Guid observerId, SubscriptionEntry entry)
    {
        if (IsDisposed)
        {
            _subscriptionsByObserverId.TryRemove(new KeyValuePair<Guid, SubscriptionEntry>(observerId, entry));
            _listenersByOptions.TryRemove(new KeyValuePair<ResizeOptions, JsListenerEntry>(entry.Listener.Options, entry.Listener));
        }
    }

    private bool TryRegisterActiveObserver(IBrowserViewportObserver observer, SubscriptionEntry entry, out bool wasExisting)
    {
        // Skip registering if the service was disposed or the subscription was replaced while waiting.
        if (!IsCurrentSubscription(observer.Id, entry))
        {
            CleanupIfDisposed(observer.Id, entry);
            wasExisting = false;
            return false;
        }

        wasExisting = _observerManager.TryGetOrAddSubscription(entry, observer, out _);
        if (!IsCurrentSubscription(observer.Id, entry))
        {
            CleanupIfDisposed(observer.Id, entry);
            _observerManager.Unsubscribe(entry);
            return false;
        }

        return true;
    }

    private async Task<bool> TryRefreshExistingSubscriptionAsync(IBrowserViewportObserver observer, bool fireImmediately)
    {
        if (IsDisposed || !_subscriptionsByObserverId.TryGetValue(observer.Id, out var existingEntry))
        {
            return false;
        }

        await existingEntry.Listener.ListenCompletedTask;

        if (!TryRegisterActiveObserver(observer, existingEntry, out var wasExisting))
        {
            return true;
        }

        if (!wasExisting && fireImmediately)
        {
            await NotifyImmediateIfCurrentAsync(observer.Id, existingEntry);
        }

        return true;
    }

    private async Task CompleteNewSubscriptionAsync(IBrowserViewportObserver observer, bool fireImmediately, SubscriptionEntry entry, bool isCreator)
    {
        try
        {
            await EnsureListenerStartedAsync(entry.Listener, isCreator);
        }
        catch
        {
            if (_subscriptionsByObserverId.TryRemove(new KeyValuePair<Guid, SubscriptionEntry>(observer.Id, entry)))
            {
                await ReleaseListenerAsync(entry.Listener);
            }

            throw;
        }

        if (!TryRegisterActiveObserver(observer, entry, out var wasExisting))
        {
            return;
        }

        if (!wasExisting && fireImmediately)
        {
            await NotifyImmediateIfCurrentAsync(observer.Id, entry);
        }
    }

    private async Task NotifyImmediateIfCurrentAsync(Guid observerId, SubscriptionEntry entry)
    {
        // Not waiting for Browser Size to change and RaiseOnResized to fire and post event with current breakpoint and browser window size
        var latestWindowSize = await GetCurrentBrowserWindowSizeAsync();
        _latestWindowSize ??= latestWindowSize;
        var latestBreakpoint = await GetCurrentBreakpointAsync();
        if (IsCurrentSubscription(observerId, entry) && _observerManager.TryGetSubscription(entry, out var activeObserver))
        {
            // Notify only current subscription
            await activeObserver.NotifyBrowserViewportChangeAsync(new BrowserViewportEventArgs(entry.Subscription.JavaScriptListenerId, latestWindowSize, latestBreakpoint, isImmediate: true));
        }
    }

    private DotNetObjectReference<BrowserViewportService> CreateDotNetObjectReference() => DotNetObjectReference.Create(this);

    private JsListenerEntry AcquireListener(ResizeOptions clonedOptions, out bool isCreator)
    {
        // Share one JS listener per distinct ResizeOptions instance using lock-free reference counting.
        while (true)
        {
            if (_listenersByOptions.TryGetValue(clonedOptions, out var existing))
            {
                if (existing.TryAddRef())
                {
                    isCreator = false;
                    return existing;
                }

                _listenersByOptions.TryRemove(new KeyValuePair<ResizeOptions, JsListenerEntry>(clonedOptions, existing));
                continue;
            }

            var candidate = new JsListenerEntry(clonedOptions);
            if (_listenersByOptions.TryAdd(clonedOptions, candidate))
            {
                isCreator = true;
                return candidate;
            }
        }
    }

    private async Task EnsureListenerStartedAsync(JsListenerEntry listener, bool isCreator)
    {
        if (!isCreator)
        {
            await listener.ListenCompletedTask;
            return;
        }

        try
        {
            var dotNetReference = _dotNetReferenceLazy.Value;
            if (IsDisposed)
            {
                dotNetReference.Dispose();
                return;
            }

            await _resizeListenerInterop.ListenForResize(dotNetReference, listener.Options, listener.Id, _cancellationToken);
            if (!IsDisposed)
            {
                listener.MarkStarted();
            }
        }
        catch (Exception) when (IsDisposed)
        {
            // Disposal cancelled or tore down the JS runtime or reference while registering the listener.
        }
        catch (Exception ex)
        {
            _listenersByOptions.TryRemove(new KeyValuePair<ResizeOptions, JsListenerEntry>(listener.Options, listener));
            listener.MarkListenFailed(ex);
            throw;
        }
        finally
        {
            listener.MarkListenCompleted();
        }
    }

    private Task ReleaseListenerAsync(JsListenerEntry listener)
    {
        if (!listener.ReleaseRef())
        {
            return Task.CompletedTask;
        }

        _listenersByOptions.TryRemove(new KeyValuePair<ResizeOptions, JsListenerEntry>(listener.Options, listener));
        if (listener.ListenCompletedTask.IsCompleted)
        {
            return CancelListenerAsync(listener);
        }

        // Blazor Server disposes components before the service can cancel an unanswered registration.
        // Let the component finish disposing and clean up a late registration on this context.
        CancelListenerAsync(listener).CatchAndLog();
        return Task.CompletedTask;
    }

    private async Task CancelListenerAsync(JsListenerEntry listener)
    {
        await listener.ListenCompletedTask.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext);

        if (listener.IsStarted && !IsDisposed)
        {
            try
            {
                // This is the last observer with such JavaScriptListenerId therefore we need to remove it on the JS side.
                await _resizeListenerInterop.CancelListener(listener.Id, _cancellationToken);
            }
            catch (Exception) when (IsDisposed)
            {
                // Disposal cancelled or tore down the JS runtime while cancelling the listener.
            }
        }
    }

    private sealed class SubscriptionEntry(BrowserViewportSubscription subscription, JsListenerEntry listener)
    {
        public BrowserViewportSubscription Subscription { get; } = subscription;

        public JsListenerEntry Listener { get; } = listener;
    }

    private sealed class JsListenerEntry(ResizeOptions options)
    {
        private int _refCount = 1;
        private int _started;
        private readonly TaskCompletionSource _listenCompleted = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Guid Id { get; } = Guid.NewGuid();

        public ResizeOptions Options { get; } = options;

        public bool IsStarted => Volatile.Read(ref _started) != 0;

        public Task ListenCompletedTask => _listenCompleted.Task;

        public bool TryAddRef()
        {
            while (true)
            {
                var current = Volatile.Read(ref _refCount);
                if (current <= 0)
                {
                    return false;
                }

                if (Interlocked.CompareExchange(ref _refCount, current + 1, current) == current)
                {
                    return true;
                }
            }
        }

        public bool ReleaseRef() => Interlocked.Decrement(ref _refCount) == 0;

        public void MarkStarted() => Volatile.Write(ref _started, 1);

        public void MarkListenCompleted() => _listenCompleted.TrySetResult();

        public void MarkListenFailed(Exception exception)
        {
            _listenCompleted.TrySetException(exception);
            // Observe the faulted task so single-caller failures do not surface as unobserved task exceptions.
            _ = _listenCompleted.Task.Exception;
        }
    }
}
