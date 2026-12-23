// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

namespace MudBlazor.Charts;

/// <summary>
/// A chart that can have another chart on top of it.
/// </summary>
internal interface IMudOverlayHost
{
    /// <summary>
    /// Called by the overlay each time its parameters have been set.
    /// </summary>
    void OnOverlayParametersSet();
}
