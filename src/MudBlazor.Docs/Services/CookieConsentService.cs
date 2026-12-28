// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.JSInterop;

#nullable enable

namespace MudBlazor.Docs.Services;

/// <summary>
/// Serialized cookie consent preferences stored in the browser cookie.
/// </summary>
public sealed class CookieConsentPreferences
{
    /// <summary>
    /// The consent policy revision accepted by the user.
    /// </summary>
    public int AcceptedRevision { get; set; }

    /// <summary>
    /// The consent category identifiers allowed by the user.
    /// </summary>
    public string[] AllowedCategories { get; set; } = [];

    /// <summary>
    /// The service identifiers allowed by the user.
    /// </summary>
    public string[] AllowedServices { get; set; } = [];
}

/// <summary>
/// Manages cookie consent preferences and prompt visibility for the docs site.
/// </summary>
/// <remarks>
/// Calls go through JS interop, so <see cref="InitializeAsync"/> must run only once a component is interactive (such as in <c>OnAfterRenderAsync</c>), never during prerendering.
/// </remarks>
public interface ICookieConsentService
{
    /// <summary>
    /// Whether the cookie consent prompt should currently be displayed.
    /// </summary>
    bool IsPromptVisible { get; }

    /// <summary>
    /// Raised whenever consent preferences or prompt visibility change.
    /// </summary>
    event Action? StateChanged;

    /// <summary>
    /// Reads stored consent preferences from the browser cookie and determines whether to show the prompt.
    /// </summary>
    Task InitializeAsync();

    /// <summary>
    /// Returns <c>true</c> if the specified consent category is currently allowed.
    /// </summary>
    bool IsCategoryAllowed(string category);

    /// <summary>
    /// Accepts all cookie categories, persists the preference, and hides the prompt.
    /// </summary>
    Task AcceptAllAsync();

    /// <summary>
    /// Accepts only strictly necessary cookies, persists the preference, and hides the prompt.
    /// </summary>
    Task AcceptNecessaryOnlyAsync();

    /// <summary>
    /// Displays the cookie consent prompt so the user can update their preferences.
    /// </summary>
    void ShowPrompt();
}

/// <inheritdoc cref="ICookieConsentService"/>
public sealed class CookieConsentService(IJSRuntime jsRuntime) : ICookieConsentService
{
    /// <summary>
    /// Browser cookie name used to persist consent preferences.
    /// Kept identical to the previous BytexDigital cookie name so returning visitors are not re-prompted.
    /// </summary>
    public const string CookieName = ".AspNet.CookieConsent";

    /// <summary>
    /// Relative URL of the cookie policy page.
    /// </summary>
    public const string PolicyUrl = "/mud/cookie-policy";

    /// <summary>
    /// Category identifier for strictly necessary cookies.
    /// </summary>
    public const string NecessaryCategory = "necessary";

    /// <summary>
    /// Category identifier for Google Analytics cookies.
    /// </summary>
    public const string GoogleCategory = "google";

    /// <summary>
    /// Service identifier for Google Analytics.
    /// </summary>
    public const string GoogleAnalyticsService = "google-analytics";

    /// <summary>
    /// Current consent policy revision. Incrementing this re-prompts users with older saved consent.
    /// </summary>
    public const int CurrentRevision = 1;

    /// <summary>
    /// Cookie lifetime in seconds (180 days, matching the previous BytexDigital default).
    /// </summary>
    public const int CookieMaxAgeSeconds = 180 * 24 * 60 * 60;

    private CookieConsentPreferences _preferences = new()
    {
        AllowedCategories = [NecessaryCategory],
        AllowedServices = [NecessaryCategory]
    };

    private Task? _initializeTask;
    private bool _hasExplicitChoice;
    private bool _promptExplicitlyShown;

    /// <inheritdoc />
    public bool IsPromptVisible { get; private set; }

    /// <inheritdoc />
    public event Action? StateChanged;

    /// <inheritdoc />
    public Task InitializeAsync()
    {
        return _initializeTask ??= InitializeCoreAsync();
    }

    /// <inheritdoc />
    public bool IsCategoryAllowed(string category)
    {
        if (string.Equals(category, NecessaryCategory, StringComparison.Ordinal))
        {
            return true;
        }

        return _preferences.AllowedCategories.Contains(category, StringComparer.Ordinal);
    }

    /// <inheritdoc />
    public Task AcceptAllAsync()
    {
        var preferences = new CookieConsentPreferences
        {
            AcceptedRevision = CurrentRevision,
            AllowedCategories = [NecessaryCategory, GoogleCategory],
            AllowedServices = [NecessaryCategory, GoogleAnalyticsService]
        };

        return SavePreferencesAsync(preferences);
    }

    /// <inheritdoc />
    public Task AcceptNecessaryOnlyAsync()
    {
        var preferences = new CookieConsentPreferences
        {
            AcceptedRevision = CurrentRevision,
            AllowedCategories = [NecessaryCategory],
            AllowedServices = [NecessaryCategory]
        };

        return SavePreferencesAsync(preferences);
    }

    /// <inheritdoc />
    public void ShowPrompt()
    {
        _promptExplicitlyShown = true;
        if (!IsPromptVisible)
        {
            IsPromptVisible = true;
            StateChanged?.Invoke();
        }
    }

    private async Task InitializeCoreAsync()
    {
        string? rawCookie;
        try
        {
            rawCookie = await jsRuntime.InvokeAsync<string?>("mudBlazorDocs.getCookie", CookieName);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or TaskCanceledException)
        {
            return;
        }

        if (_hasExplicitChoice)
        {
            return;
        }

        var parsed = TryParseCookie(rawCookie);
        if (parsed is not null && parsed.AcceptedRevision == CurrentRevision)
        {
            _preferences = parsed;
            IsPromptVisible = _promptExplicitlyShown;
        }
        else
        {
            IsPromptVisible = true;
        }

        StateChanged?.Invoke();
    }

    private async Task SavePreferencesAsync(CookieConsentPreferences preferences)
    {
        _hasExplicitChoice = true;
        _promptExplicitlyShown = false;
        _preferences = preferences;
        IsPromptVisible = false;
        _initializeTask = Task.CompletedTask;

        var encoded = EncodeCookie(preferences);
        try
        {
            await jsRuntime.InvokeVoidAsync("mudBlazorDocs.setCookie", CookieName, encoded, CookieMaxAgeSeconds);
        }
        catch (Exception ex) when (ex is JSException or JSDisconnectedException or TaskCanceledException)
        {
            // Cookie persistence failed or circuit disconnected; keep in-memory state for this session.
        }

        StateChanged?.Invoke();
    }

    internal static string EncodeCookie(CookieConsentPreferences preferences)
    {
        var json = JsonSerializer.Serialize(preferences);
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
    }

    internal static CookieConsentPreferences? TryParseCookie(string? rawCookie)
    {
        if (string.IsNullOrWhiteSpace(rawCookie))
        {
            return null;
        }

        try
        {
            var unescaped = Uri.UnescapeDataString(rawCookie);
            var trimmed = unescaped.TrimStart();
            var json = trimmed.StartsWith('{')
                ? trimmed
                : Encoding.UTF8.GetString(Convert.FromBase64String(unescaped));
            var preferences = JsonSerializer.Deserialize<CookieConsentPreferences>(json);
            if (preferences is null)
            {
                return null;
            }

            preferences.AllowedCategories ??= [];
            preferences.AllowedServices ??= [];
            return preferences;
        }
        catch (Exception ex) when (ex is FormatException or JsonException or UriFormatException)
        {
            return null;
        }
    }
}
