// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using Moq;

namespace MudBlazor.UnitTests.Shared.Extensions;

internal static class BunitContextExtensions
{
    public static KeyInterceptorService AddKeyInterceptorService(this BunitContext context, IJSRuntime? jsRuntime = null)
    {
        var service = new KeyInterceptorService(NullLogger<KeyInterceptorService>.Instance, jsRuntime ?? Mock.Of<IJSRuntime>());
        context.Services.AddScoped<IKeyInterceptorService>(_ => service);
        return service;
    }
}
