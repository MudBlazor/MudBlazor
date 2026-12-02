// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace MudBlazor.Docs.Services
{
    public interface IDocsJsApiService
    {
        /// <summary>
        /// Return the inner text of the HTML element referenced by given id
        /// </summary>
        ValueTask<string> GetInnerTextByIdAsync(string id);

        /// <summary>
        /// Runs <paramref name="callback"/> once, when <paramref name="element"/> comes within a viewport height of the visible area.
        /// </summary>
        /// <returns>Stops observing when disposed.</returns>
        ValueTask<IAsyncDisposable> ObserveNearViewportAsync(ElementReference element, Func<Task> callback);
    }

    public class DocsJsApiService : IDocsJsApiService
    {
        private readonly IJSRuntime _jsRuntime;

        public DocsJsApiService(IJSRuntime jsRuntime)
        {
            _jsRuntime = jsRuntime;
        }

        /// <inheritdoc cref="IDocsJsApiService"/>
        public ValueTask<string> GetInnerTextByIdAsync(string id)
        {
            return _jsRuntime.InvokeAsync<string>($"mudBlazorDocs.getInnerTextById", id);
        }

        /// <inheritdoc cref="IDocsJsApiService"/>
        public async ValueTask<IAsyncDisposable> ObserveNearViewportAsync(ElementReference element, Func<Task> callback)
        {
            var observation = new NearViewportObservation(_jsRuntime, element, callback);
            try
            {
                await _jsRuntime.InvokeVoidAsync("mudBlazorDocs.observeNearViewport", element, observation.Reference);
            }
            catch
            {
                observation.Reference.Dispose();
                throw;
            }

            return observation;
        }
    }

    internal sealed class NearViewportObservation : IAsyncDisposable
    {
        private readonly IJSRuntime _jsRuntime;
        private readonly ElementReference _element;
        private readonly Func<Task> _callback;

        public NearViewportObservation(IJSRuntime jsRuntime, ElementReference element, Func<Task> callback)
        {
            _jsRuntime = jsRuntime;
            _element = element;
            _callback = callback;
            Reference = DotNetObjectReference.Create(this);
        }

        public DotNetObjectReference<NearViewportObservation> Reference { get; }

        [JSInvokable]
        public Task OnNearViewport() => _callback();

        public async ValueTask DisposeAsync()
        {
            try
            {
                await _jsRuntime.InvokeVoidAsync("mudBlazorDocs.unobserveNearViewport", _element);
            }
            catch (JSDisconnectedException)
            {
                // The circuit is gone, and the observer with it.
            }

            Reference.Dispose();
        }
    }
}
