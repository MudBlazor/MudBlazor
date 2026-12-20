// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using MudBlazor.Docs.Models;
using MudBlazor.Docs.Models.Context;

namespace MudBlazor.Docs.Services
{
#nullable enable
    public class GitHubApiClient : IDisposable
    {
        private readonly HttpClient _http;
        private readonly JsonSerializerOptions _jsonSerializerOptions;

        public GitHubApiClient() : this(new HttpClient())
        {
        }

        internal GitHubApiClient(HttpClient http)
        {
            _http = http;
            _http.BaseAddress = new Uri("https://api.github.com/");
            _http.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Linux; Android 6.0; Nexus 5 Build/MRA58N) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/91.0.4472.106 Mobile Safari/537.36");
            _jsonSerializerOptions = new JsonSerializerOptions
            {
                TypeInfoResolver = JsonTypeInfoResolver.Combine(GithubApiJsonSerializerContext.Default)
            };
        }

        // Keep the last successful response if GitHub temporarily throttles the docs host.
        private volatile GithubContributors[] _lastContributors = [];

        // Don't block the initial HTML response on GitHub. Hydration retries missing data.
        private static CancellationTokenSource? PrerenderTimeout(bool interactive, CancellationToken cancellationToken = default)
        {
            if (interactive)
            {
                return null;
            }

            var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(3));
            return cts;
        }

        public async Task<GithubContributors[]> GetContributorsAsync(bool interactive)
        {
            try
            {
                using var timeout = PrerenderTimeout(interactive);
                var result = await _http.GetFromJsonAsync<GithubContributors[]>("repos/MudBlazor/MudBlazor/contributors?per_page=100", _jsonSerializerOptions, timeout?.Token ?? default);
                if (result is { Length: > 0 })
                {
                    _lastContributors = result;
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
            }

            return _lastContributors;
        }

        internal async Task<(GitHubReleases[] Releases, bool HasMore)> GetReleasesAsync(int page, CancellationToken cancellationToken, bool interactive = true)
        {
            using var timeout = PrerenderTimeout(interactive, cancellationToken);
            var token = timeout?.Token ?? cancellationToken;
            using var request = new HttpRequestMessage(HttpMethod.Get, $"repos/MudBlazor/MudBlazor/releases?per_page=10&page={page}");
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github.html+json"));

            using var response = await _http.SendAsync(request, token);
            response.EnsureSuccessStatusCode();

            var releases = await response.Content.ReadFromJsonAsync<GitHubReleases[]>(_jsonSerializerOptions, token)
                ?? throw new JsonException("Missing GitHub releases.");
            var hasMore = response.Headers.TryGetValues("Link", out var links)
                && links.Any(link => link.Contains("rel=\"next\"", StringComparison.OrdinalIgnoreCase));
            return (releases, hasMore);
        }

        public async Task<GitHubRepository?> GetRepositoryAsync(string owner, string repo)
        {
            try
            {
                var result = await _http.GetFromJsonAsync<GitHubRepository>($"repos/{owner}/{repo}", _jsonSerializerOptions);
                return result;
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
                return null;
            }
        }

        public async Task<int> GetContributorsCountAsync(string owner, string repo)
        {
            try
            {
                var result = await _http.GetAsync($"repos/{owner}/{repo}/contributors?per_page=1&anon=true");
                var value = result.Headers.GetValues("Link").FirstOrDefault();
                value = value?.Substring(value.LastIndexOf("page=", StringComparison.Ordinal) + 5);
                value = value?.Substring(0, value.LastIndexOf(">;", StringComparison.Ordinal));

                return value is not null ? int.Parse(value) : 0;
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
                return 0;
            }
        }

        public void Dispose()
        {
            _http.Dispose();
        }
    }
}
