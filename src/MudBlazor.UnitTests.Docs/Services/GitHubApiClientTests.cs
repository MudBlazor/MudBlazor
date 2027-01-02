// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using MudBlazor.Docs.Services;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Docs.Services;

[TestFixture]
public class GitHubApiClientTests
{
    [TestCase(HttpStatusCode.TooManyRequests)]
    [TestCase(HttpStatusCode.ServiceUnavailable)]
    [TestCase(null)]
    public async Task ContributorsFailureDoesNotBreakRendering(HttpStatusCode? status)
    {
        using var client = new GitHubApiClient(new HttpClient(new FailingHandler(status)));

        var contributors = await client.GetContributorsAsync(interactive: false);

        contributors.Should().BeEmpty();
    }

    private sealed class FailingHandler(HttpStatusCode? status) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(status ?? throw new HttpRequestException()));
        }
    }
}
