// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using MudBlazor.Docs.Services;

#nullable enable

namespace MudBlazor.Docs.Components;

/// <summary>
/// Enables Google Analytics only while the visitor allows analytics cookies.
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
    private ICookieConsentService ConsentService { get; set; } = null!;

    [Inject]
    private IGoogleAnalyticsService AnalyticsService { get; set; } = null!;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender || _disposed)
        {
            return;
        }

        await ConsentService.InitializeAsync();
        if (!_disposed)
        {
            ConsentService.StateChanged += OnConsentStateChanged;
            await SyncConsentStateAsync();
        }
    }

    private void OnConsentStateChanged()
    {
        _ = InvokeAsync(SyncConsentStateAsync);
    }

    private async Task SyncConsentStateAsync()
    {
        if (_disposed || string.IsNullOrWhiteSpace(MeasurementId))
        {
            return;
        }

        var isAllowed = ConsentService.IsCategoryAllowed(CookieConsentService.GoogleCategory);
        if (_isTrackingActive == isAllowed)
        {
            return;
        }

        _isTrackingActive = isAllowed;
        await AnalyticsService.SetConsentAsync(MeasurementId, isAllowed);
    }

    public void Dispose()
    {
        _disposed = true;
        ConsentService.StateChanged -= OnConsentStateChanged;
    }
}
