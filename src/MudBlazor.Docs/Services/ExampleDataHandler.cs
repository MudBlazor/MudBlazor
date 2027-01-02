// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Net;
using System.Net.Http.Headers;

namespace MudBlazor.Docs.Services;

#nullable enable

/// <summary>
/// Reuses the fixed periodic table dataset within one docs client and coalesces concurrent startup fetches.
/// </summary>
public sealed class ExampleDataHandler(Uri baseAddress, HttpMessageHandler innerHandler) : DelegatingHandler(innerHandler)
{
    private readonly Uri _elements = new(baseAddress, "webapi/periodictable");
    private Task<byte[]?>? _inflight;
    private byte[]? _data;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Method != HttpMethod.Get || request.RequestUri != _elements)
        {
            return await base.SendAsync(request, cancellationToken);
        }

        if (_data is { } cached)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return CreateJsonResponse(request, cached);
        }

        var inflight = _inflight;
        if (inflight is null)
        {
            var tcs = new TaskCompletionSource<byte[]?>(TaskCreationOptions.RunContinuationsAsynchronously);
            _inflight = tcs.Task;
            try
            {
                var response = await base.SendAsync(request, cancellationToken);
                if (response.StatusCode == HttpStatusCode.OK)
                {
                    var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
                    _data = bytes;
                    tcs.TrySetResult(bytes);
                    return CreateJsonResponse(request, bytes);
                }

                tcs.TrySetResult(null);
                return response;
            }
            catch (Exception ex)
            {
                tcs.TrySetException(ex);
                throw;
            }
            finally
            {
                _inflight = null;
            }
        }

        var coalesced = await inflight.WaitAsync(cancellationToken);
        if (coalesced is not null)
        {
            return CreateJsonResponse(request, coalesced);
        }

        return await base.SendAsync(request, cancellationToken);
    }

    private static HttpResponseMessage CreateJsonResponse(HttpRequestMessage request, byte[] bytes) =>
        new(HttpStatusCode.OK)
        {
            RequestMessage = request,
            Content = new ByteArrayContent(bytes)
            {
                Headers = { ContentType = new MediaTypeHeaderValue("application/json") }
            }
        };
}
