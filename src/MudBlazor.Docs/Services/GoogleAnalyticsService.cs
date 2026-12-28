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
    /// Starts or stops analytics collection for <paramref name="measurementId"/>.
    /// </summary>
    ValueTask SetConsentAsync(string measurementId, bool allowed);
}

/// <inheritdoc cref="IGoogleAnalyticsService"/>
public sealed class GoogleAnalyticsService(IJSRuntime jsRuntime) : IGoogleAnalyticsService
{
    /// <inheritdoc />
    public async ValueTask SetConsentAsync(string measurementId, bool allowed)
    {
        try
        {
            await jsRuntime.InvokeVoidAsync("mudBlazorDocs.setGoogleAnalyticsConsent", measurementId, allowed);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or TaskCanceledException)
        {
            // Ignore failures when analytics is blocked by privacy extensions or the circuit disconnects.
        }
    }
}
