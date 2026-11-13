// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;
using Moq;

namespace MudBlazor.UnitTests.Shared.Extensions;

internal static class BunitContextExtensions
{
    private static KeyInterceptorService GetKeyInterceptorService()
    {
        var jsRuntimeMock = new Mock<IJSRuntime>();
        var keyInterceptorService = new KeyInterceptorService(NullLogger<KeyInterceptorService>.Instance, jsRuntimeMock.Object);

        return keyInterceptorService;
    }

    public static KeyInterceptorService AddKeyInterceptorService(this BunitContext context)
    {
        var service = GetKeyInterceptorService();

        context.Services.AddScoped<IKeyInterceptorService>(_ => service);

        return service;
    }

    /// <summary>
    /// Registers a key interceptor service whose JS connect calls finish only when <paramref name="connect"/> does, so a test can act while a subscribe is in flight.
    /// </summary>
    public static KeyInterceptorService AddKeyInterceptorService(this BunitContext context, Task<IJSVoidResult> connect)
    {
        var jsRuntimeMock = new Mock<IJSRuntime>();
        jsRuntimeMock.Setup(x => x.InvokeAsync<IJSVoidResult>("mudKeyInterceptor.connect", It.IsAny<object[]>()))
            .Returns(() => new ValueTask<IJSVoidResult>(connect));
        var service = new KeyInterceptorService(NullLogger<KeyInterceptorService>.Instance, jsRuntimeMock.Object);

        context.Services.AddScoped<IKeyInterceptorService>(_ => service);

        return service;
    }
}
