// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Docs.Services;

namespace MudBlazor.Docs.Components;

#nullable enable

/// <summary>
/// Reports an HTTP 404 Not Found status when rendered during server-side prerendering.
/// </summary>
public sealed class NotFoundStatus : ComponentBase
{
    [Inject]
    private IServiceProvider Services { get; set; } = default!;

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        Services.GetService<IPageStatusService>()?.SetNotFound();
    }
}
