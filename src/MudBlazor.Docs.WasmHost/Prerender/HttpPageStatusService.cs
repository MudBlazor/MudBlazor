// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Microsoft.AspNetCore.Http;
using MudBlazor.Docs.Services;

namespace MudBlazor.Docs.WasmHost.Prerender;

#nullable enable

internal sealed class HttpPageStatusService(IHttpContextAccessor httpContextAccessor) : IPageStatusService
{
    public void SetNotFound()
    {
        var response = httpContextAccessor.HttpContext?.Response;
        if (response is { HasStarted: false })
        {
            response.StatusCode = StatusCodes.Status404NotFound;
        }
    }
}
