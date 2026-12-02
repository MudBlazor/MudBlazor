using Microsoft.AspNetCore.Components;
using MudBlazor.Docs.Services;

namespace MudBlazor.UnitTests.Mocks;

public class MockDocsJsApiService : IDocsJsApiService
{
    public ValueTask<string> GetInnerTextByIdAsync(string id) => ValueTask.FromResult("inner text");

    /// <summary>
    /// Reports every element as near the viewport straight away, so pages render their examples as they would after scrolling.
    /// </summary>
    public async ValueTask<IAsyncDisposable> ObserveNearViewportAsync(ElementReference element, Func<Task> callback)
    {
        await callback();
        return new NoopAsyncDisposable();
    }

    private sealed class NoopAsyncDisposable : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
