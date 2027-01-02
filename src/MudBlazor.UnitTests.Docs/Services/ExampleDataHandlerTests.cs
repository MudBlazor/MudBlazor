// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using MudBlazor.Docs.Services;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Docs.Services;

[TestFixture]
public class ExampleDataHandlerTests
{
    [Test]
    public async Task ReusesPeriodicTableResponseForRepeatedGets()
    {
        var calls = 0;
        using var inner = new StubHandler(_ =>
        {
            calls++;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""[{"name":"Hydrogen"}]""", System.Text.Encoding.UTF8, "application/json")
            };
        });
        using var client = new HttpClient(new ExampleDataHandler(new Uri("https://mudblazor.com/"), inner))
        {
            BaseAddress = new Uri("https://mudblazor.com/")
        };

        var first = await client.GetStringAsync("webapi/periodictable");
        var second = await client.GetStringAsync("webapi/periodictable");

        calls.Should().Be(1);
        first.Should().Be("""[{"name":"Hydrogen"}]""");
        second.Should().Be(first);
    }

    [Test]
    public async Task PassesThroughOtherEndpointsWithoutCaching()
    {
        var calls = 0;
        using var inner = new StubHandler(_ =>
        {
            calls++;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent($"call-{calls}")
            };
        });
        using var client = new HttpClient(new ExampleDataHandler(new Uri("https://mudblazor.com/"), inner))
        {
            BaseAddress = new Uri("https://mudblazor.com/")
        };

        var first = await client.GetStringAsync("webapi/company");
        var second = await client.GetStringAsync("webapi/company");

        calls.Should().Be(2);
        first.Should().Be("call-1");
        second.Should().Be("call-2");
    }

    [Test]
    public async Task DoesNotCacheNonSuccessPeriodicTableResponses()
    {
        var calls = 0;
        using var inner = new StubHandler(_ =>
        {
            calls++;
            return calls == 1
                ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
                : new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("""[{"name":"Helium"}]""", System.Text.Encoding.UTF8, "application/json")
                };
        });
        using var client = new HttpClient(new ExampleDataHandler(new Uri("https://mudblazor.com/"), inner))
        {
            BaseAddress = new Uri("https://mudblazor.com/")
        };

        var failed = await client.GetAsync("webapi/periodictable");
        var recovered = await client.GetStringAsync("webapi/periodictable");

        failed.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        recovered.Should().Be("""[{"name":"Helium"}]""");
        calls.Should().Be(2);
    }

    [Test]
    public async Task CoalescesConcurrentPeriodicTableGets()
    {
        var calls = 0;
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var inner = new AsyncStubHandler(async _ =>
        {
            Interlocked.Increment(ref calls);
            await gate.Task;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""[{"name":"Lithium"}]""", System.Text.Encoding.UTF8, "application/json")
            };
        });
        using var client = new HttpClient(new ExampleDataHandler(new Uri("https://mudblazor.com/"), inner))
        {
            BaseAddress = new Uri("https://mudblazor.com/")
        };

        var tasks = Enumerable.Range(0, 4).Select(_ => client.GetStringAsync("webapi/periodictable")).ToArray();
        gate.SetResult();
        var results = await Task.WhenAll(tasks);

        calls.Should().Be(1);
        results.Should().AllBe("""[{"name":"Lithium"}]""");
    }

    private sealed class AsyncStubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => responder(request);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(responder(request));
    }
}
