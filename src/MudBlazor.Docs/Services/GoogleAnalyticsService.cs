// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Threading.Tasks;
using Microsoft.JSInterop;

#nullable enable

namespace MudBlazor.Docs.Services;

/// <summary>
/// Wraps Google Analytics (<c>gtag.js</c>) JavaScript interop for the docs site.
/// </summary>
public interface IGoogleAnalyticsService
{
    /// <summary>
    /// Loads <c>gtag.js</c> (if not already loaded) and configures it for <paramref name="measurementId"/> with automatic initial page views disabled.
    /// </summary>
    ValueTask InitializeAsync(string measurementId);

    /// <summary>
    /// Records a virtual page view for <paramref name="pagePath"/>.
    /// </summary>
    ValueTask TrackPageViewAsync(string pagePath);

    /// <summary>
    /// Updates Google Analytics consent to denied so further analytics storage is suppressed.
    /// </summary>
    ValueTask RevokeAsync();
}

/// <inheritdoc cref="IGoogleAnalyticsService"/>
public sealed class GoogleAnalyticsService(IJSRuntime jsRuntime) : IGoogleAnalyticsService
{
    /// <inheritdoc />
    public async ValueTask InitializeAsync(string measurementId)
    {
        try
        {
            await jsRuntime.InvokeVoidAsync("mudBlazorDocs.initGoogleAnalytics", measurementId);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or TaskCanceledException)
        {
            // Ignore failures when analytics is blocked by privacy extensions or the circuit disconnects.
        }
    }

    /// <inheritdoc />
    public async ValueTask TrackPageViewAsync(string pagePath)
    {
        try
        {
            await jsRuntime.InvokeVoidAsync("mudBlazorDocs.trackPageView", pagePath);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or TaskCanceledException)
        {
            // Ignore failures when analytics is blocked by privacy extensions or the circuit disconnects.
        }
    }

    /// <inheritdoc />
    public async ValueTask RevokeAsync()
    {
        try
        {
            await jsRuntime.InvokeVoidAsync("mudBlazorDocs.revokeGoogleAnalytics");
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or TaskCanceledException)
        {
            // Ignore failures when analytics is blocked by privacy extensions or the circuit disconnects.
        }
    }
}
