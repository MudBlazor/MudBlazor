// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

namespace MudBlazor.Docs.Services;

#nullable enable

/// <summary>
/// Allows documentation pages to report HTTP status codes during server-side prerendering.
/// </summary>
public interface IPageStatusService
{
    /// <summary>
    /// Reports that the requested documentation page or resource was not found (HTTP 404).
    /// </summary>
    void SetNotFound();
}

/// <summary>
/// Default no-op implementation used when running in WebAssembly without an HTTP response.
/// </summary>
internal sealed class NoOpPageStatusService : IPageStatusService
{
    public void SetNotFound()
    {
    }
}
