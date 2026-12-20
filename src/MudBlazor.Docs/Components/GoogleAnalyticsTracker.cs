// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using MudBlazor.Docs.Services;

#nullable enable

namespace MudBlazor.Docs.Components;

/// <summary>
/// Tracks Blazor router navigations in Google Analytics once the visitor grants cookie consent.
/// </summary>
public sealed class GoogleAnalyticsTracker : ComponentBase, IDisposable
{
    private bool _disposed;
    private bool _isTrackingActive;

    /// <summary>
    /// The Google Analytics 4 measurement identifier (for example, <c>G-XXXXXXXXXX</c>).
    /// </summary>
    [Parameter, EditorRequired]
    public string MeasurementId { get; set; } = string.Empty;

    [Inject]
    private NavigationManager NavigationManager { get; set; } = null!;

    [Inject]
    private ICookieConsentService ConsentService { get; set; } = null!;

    [Inject]
    private IGoogleAnalyticsService AnalyticsService { get; set; } = null!;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender || _disposed)
        {
            return;
        }

        ConsentService.StateChanged += OnConsentStateChanged;
        NavigationManager.LocationChanged += OnLocationChanged;

        await ConsentService.InitializeAsync();
        await SyncConsentStateAsync();
    }

    private void OnConsentStateChanged()
    {
        if (_disposed)
        {
            return;
        }

        _ = InvokeAsync(SyncConsentStateAsync);
    }

    private void OnLocationChanged(object? sender, LocationChangedEventArgs e)
    {
        if (_disposed || !_isTrackingActive)
        {
            return;
        }

        _ = InvokeAsync(() => TrackLocationAsync(e.Location));
    }

    private async Task SyncConsentStateAsync()
    {
        if (_disposed || string.IsNullOrWhiteSpace(MeasurementId))
        {
            return;
        }

        var isAllowed = ConsentService.IsCategoryAllowed(CookieConsentService.GoogleCategory);
        if (isAllowed && !_isTrackingActive)
        {
            _isTrackingActive = true;
            await AnalyticsService.InitializeAsync(MeasurementId);
            if (_disposed || !_isTrackingActive)
            {
                return;
            }

            await AnalyticsService.TrackPageViewAsync(GetRelativePath(NavigationManager.Uri));
        }
        else if (!isAllowed && _isTrackingActive)
        {
            _isTrackingActive = false;
            await AnalyticsService.RevokeAsync();
        }
    }

    private async Task TrackLocationAsync(string uri)
    {
        if (_disposed || !_isTrackingActive)
        {
            return;
        }

        await AnalyticsService.TrackPageViewAsync(GetRelativePath(uri));
    }

    private string GetRelativePath(string uri)
    {
        var relativePath = NavigationManager.ToBaseRelativePath(uri);
        return relativePath.StartsWith('/') ? relativePath : "/" + relativePath;
    }

    public void Dispose()
    {
        _disposed = true;
        ConsentService.StateChanged -= OnConsentStateChanged;
        NavigationManager.LocationChanged -= OnLocationChanged;
    }
}
