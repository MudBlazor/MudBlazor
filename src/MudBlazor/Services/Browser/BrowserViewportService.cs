// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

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
    private readonly ObserverManager<BrowserViewportSubscription, IBrowserViewportObserver> _observerManager;
    private readonly SemaphoreSlim _semaphore = new(1, 1);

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
        _observerManager = new ObserverManager<BrowserViewportSubscription, IBrowserViewportObserver>(logger);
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
                ), predicate: (subscription, _) => subscription.JavaScriptListenerId == javaScriptListenerId);
    }

    /// <inheritdoc />
    public async Task SubscribeAsync(IBrowserViewportObserver observer, bool fireImmediately = true)
    {
        ArgumentNullException.ThrowIfNull(observer);

        if (IsDisposed)
        {
            return;
        }

        // Always clone the ResizeOptions, regardless of the circumstances.
        // This is necessary because the options may originate from the "ResizeOptions" variable (IOptions<ResizeOptions>) - these are the user-defined options when adding this service in the DI container.
        // Only the user should be allowed to modify these settings, and the service should not directly modify the reference to prevent potential bugs.
        var optionsClone = (observer.ResizeOptions ?? ResizeOptions).Clone();
        // Safe to modify now
        optionsClone.BreakpointDefinitions = BreakpointGlobalOptions.GetDefaultOrUserDefinedBreakpointDefinition(optionsClone, ResizeOptions);

        BrowserViewportSubscription? subscription = null;
        var shouldNotifyImmediately = false;

        try
        {
            await _semaphore.WaitAsync(_cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        try
        {
            if (IsDisposed)
            {
                return;
            }

            subscription = await CreateJavaScriptListener(optionsClone, observer.Id);
            if (IsDisposed)
            {
                return;
            }

            if (!_observerManager.TryGetOrAddSubscription(subscription, observer, out _))
            {
                shouldNotifyImmediately = fireImmediately;
            }
        }
        finally
        {
            _semaphore.Release();
        }

        if (shouldNotifyImmediately && subscription is not null && !IsDisposed && _observerManager.IsSubscribed(subscription))
        {
            // Release the semaphore before notifying so callbacks that re-enter SubscribeAsync or UnsubscribeAsync cannot deadlock.
            // Not waiting for Browser Size to change and RaiseOnResized to fire and post event with current breakpoint and browser window size
            var latestWindowSize = await GetCurrentBrowserWindowSizeAsync();
            var latestBreakpoint = await GetCurrentBreakpointAsync();
            if (!IsDisposed && _observerManager.TryGetSubscription(subscription, out var activeObserver))
            {
                // Notify only current subscription
                await activeObserver.NotifyBrowserViewportChangeAsync(new BrowserViewportEventArgs(subscription.JavaScriptListenerId, latestWindowSize, latestBreakpoint, isImmediate: true));
            }
        }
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
        if (IsDisposed)
        {
            return;
        }

        try
        {
            await _semaphore.WaitAsync(_cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        try
        {
            if (IsDisposed)
            {
                return;
            }

            var subscription = GetInternalSubscription(observerId);
            if (subscription is null)
            {
                return;
            }

            _observerManager.Unsubscribe(subscription);

            var hasRemainingObservers = _observerManager
                .FindObserverIdentities((key, _) => key.JavaScriptListenerId == subscription.JavaScriptListenerId)
                .Any();

            if (!hasRemainingObservers)
            {
                // This is the last observer with such JavaScriptListenerId therefore we need to remove it on the JS side.
                await _resizeListenerInterop.CancelListener(subscription.JavaScriptListenerId, _cancellationToken);
            }
        }
        finally
        {
            _semaphore.Release();
        }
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
        _latestWindowSize ??= await _resizeListenerInterop.GetBrowserWindowSize(CancellationToken.None);

        if (_latestWindowSize == null)
            return Breakpoint.Xs;
        if (_latestWindowSize.Width >= breakpointDefinition[Breakpoint.Xxl])
            return Breakpoint.Xxl;
        if (_latestWindowSize.Width >= breakpointDefinition[Breakpoint.Xl])
            return Breakpoint.Xl;
        if (_latestWindowSize.Width >= breakpointDefinition[Breakpoint.Lg])
            return Breakpoint.Lg;
        if (_latestWindowSize.Width >= breakpointDefinition[Breakpoint.Md])
            return Breakpoint.Md;
        if (_latestWindowSize.Width >= breakpointDefinition[Breakpoint.Sm])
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

        await _semaphore.WaitAsync();
        try
        {
            _observerManager.Clear();

            // Only tear down the JS listener if one was ever created.
            // During prerendering the DI scope disposes this service before a circuit exists; skipping the call avoids a first-chance InvalidOperationException and cannot leak, since nothing was registered on the JS side.
            if (_dotNetReferenceLazy.IsValueCreated)
            {
                _dotNetReferenceLazy.Value.Dispose();

                // Do not send our CancellationTokenSource as it was cancelled.
                await _resizeListenerInterop.DisposeAsync(CancellationToken.None);
            }
        }
        finally
        {
            _semaphore.Release();
            _cancellationTokenSource.Dispose();
        }

        // Intentionally do not dispose _semaphore so concurrent waiters cannot observe ObjectDisposedException during teardown.
    }

    // ReSharper disable once UnusedMember.Global used in tests
    internal BrowserViewportSubscription? GetInternalSubscription(IBrowserViewportObserver observer) => GetInternalSubscription(observer.Id);

    internal BrowserViewportSubscription? GetInternalSubscription(Guid observerId)
    {
        var subscription = _observerManager
            .FindObserverIdentities((key, _) => key.ObserverId == observerId)
            .FirstOrDefault();

        return subscription;
    }

    private DotNetObjectReference<BrowserViewportService> CreateDotNetObjectReference() => DotNetObjectReference.Create(this);

    private async Task<BrowserViewportSubscription> CreateJavaScriptListener(ResizeOptions clonedOptions, Guid observerId)
    {
        // We check if we have an observer with equals options or same observer id
        var javaScriptListenerId = _observerManager
            .FindObserverIdentities((key, _) => clonedOptions.Equals(key.Options ?? clonedOptions) || key.ObserverId == observerId)
            .Select(x => x.JavaScriptListenerId)
            .FirstOrDefault();

        // This implementation serves as an optimization to avoid creating a new JavaScript "listener" each time a subscription occurs.
        // Instead, it checks if a listener with the corresponding ResizeOption already exists (which is why it implements IEquatable), and only creates a new listener if necessary.
        // In certain scenarios, you may have multiple observers monitoring changes (e.g., 10 observers), but only a single JavaScript listener on the other side.
        // Without this optimization, the number of observers and JavaScript listeners would be equal.
        if (javaScriptListenerId == Guid.Empty)
        {
            // Create new listener on JS side
            var dotNetReference = _dotNetReferenceLazy.Value;
            var jsListenerId = Guid.NewGuid();
            await _resizeListenerInterop.ListenForResize(dotNetReference, clonedOptions, jsListenerId, _cancellationToken);

            return new BrowserViewportSubscription(jsListenerId, observerId, clonedOptions);
        }

        // Reuse existing JS listener
        return new BrowserViewportSubscription(javaScriptListenerId, observerId, clonedOptions);
    }
}
