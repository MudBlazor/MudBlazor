// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Net;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor.Docs.Pages.Mud.Project;
using MudBlazor.Docs.Services;
using MudBlazor.UnitTests.Mocks;
using NUnit.Framework;
using RichardSzalay.MockHttp;

namespace MudBlazor.UnitTests.Docs.Components;

[TestFixture]
public sealed class ReleasesTests : BunitTest
{
    private const string ReleasesUrl = "https://api.github.com/repos/MudBlazor/MudBlazor/releases?per_page=10&page=";
    private const string LoadButton = ".docs-page-content button[aria-disabled]";
    private const string Focus = "mudBlazorDocs.focusRelease";

    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public void Pager_IsDisabledUntilInteractive(bool isInteractive, bool failed)
    {
        using var http = new MockHttpMessageHandler();
        http.Expect(ReleasesUrl + "1").Respond(_ => new HttpResponseMessage(failed ? HttpStatusCode.Forbidden : HttpStatusCode.OK)
        {
            Headers = { { "Link", "<https://example.org/next>; rel=\"next\"" } },
            Content = new StringContent("""[{"id":1,"tag_name":"v1"}]""")
        });

        var comp = RenderReleases(http, isInteractive);
        comp.WaitForAssertion(() => comp.Find(LoadButton).TextContent.Trim().Should().Be(failed ? "Try again" : "Show more releases"));
        var pager = comp.Find(LoadButton);
        pager.HasAttribute("disabled").Should().Be(!isInteractive);
        pager.GetAttribute("aria-disabled").Should().Be(isInteractive ? "false" : "true");
    }

    [Test]
    public async Task ShowMore_PreservesCardsAndRetriesFailedPageWithoutDuplicates()
    {
        using var http = new MockHttpMessageHandler();
        http.Expect(ReleasesUrl + "1").WithHeaders("Accept", "application/vnd.github.html+json")
            .Respond(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Headers = { { "Link", "<https://example.org/untrusted>; rel=\"next\", <https://example.org/end>; rel=\"last\"" } },
                Content = new StringContent("""
                    [{"id":3,"draft":true},{"id":2,"tag_name":"v2","body_html":"<h2>Features</h2>"}]
                    """)
            });
        http.Expect(ReleasesUrl + "2").Respond(HttpStatusCode.Forbidden);
        http.Expect(ReleasesUrl + "2").Respond("application/json", """
            [{"id":2,"tag_name":"v2"},{"id":1,"tag_name":"v1","body_html":"<p>First release</p>"}]
            """);

        var comp = RenderReleases(http);
        comp.WaitForAssertion(() => comp.Find(".docs-github-release-body h3").TextContent.Should().Be("Features"));
        comp.FindAll(".docs-sticky-info h2").Should().ContainSingle();
        Context.JSInterop.Invocations[Focus].Should().BeEmpty();

        await comp.Find(LoadButton).ParentElement!.FocusInAsync(new FocusEventArgs());
        await comp.Find(LoadButton).ClickAsync();
        comp.Find(".docs-sticky-info h2").TextContent.Trim().Should().Be("v2");
        comp.Find(LoadButton).TextContent.Trim().Should().Be("Try again");
        comp.Find(".mud-alert a").GetAttribute("href").Should().Be("https://github.com/MudBlazor/MudBlazor/releases");
        Context.JSInterop.Invocations[Focus].Should().BeEmpty();

        await comp.Find(LoadButton).ClickAsync();
        comp.FindAll(".docs-sticky-info h2").Select(h => h.TextContent.Trim()).Should().Equal("v2", "v1");
        comp.FindAll(".docs-github-release-body").Last().TextContent.Trim().Should().Be("First release");
        comp.FindAll(".mud-alert").Should().BeEmpty();
        comp.FindAll(LoadButton).Should().BeEmpty();
        Context.JSInterop.Invocations[Focus].Should().ContainSingle();
        http.VerifyNoOutstandingExpectation();
    }

    [TestCase(true)]
    [TestCase(false)]
    [CancelAfter(10000)]
    public async Task PendingPage_OnlyMovesFocusWhenTheButtonStillHasFocus(bool leaveButton)
    {
        using var http = new MockHttpMessageHandler();
        var cancellation = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
        var response = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        http.Expect(ReleasesUrl + "1").Respond(HttpStatusCode.Forbidden);
        http.Expect(ReleasesUrl + "1").Respond(() => response.Task.WaitAsync(cancellation));

        var comp = RenderReleases(http);
        comp.WaitForAssertion(() => comp.Find(LoadButton).TextContent.Trim().Should().Be("Try again"));
        await comp.Find(LoadButton).ParentElement!.FocusInAsync(new FocusEventArgs());
        var loading = comp.Find(LoadButton).ClickAsync();
        comp.WaitForAssertion(() => comp.Find(LoadButton).GetAttribute("aria-disabled").Should().Be("true"));
        await comp.Find(LoadButton).ClickAsync();
        if (leaveButton)
        {
            await comp.Find(LoadButton).ParentElement!.FocusOutAsync(new FocusEventArgs());
        }

        response.SetResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""[{"id":1,"tag_name":"v1"}]""")
        });
        await loading.WaitAsync(cancellation);

        comp.Find(".docs-sticky-info h2").TextContent.Trim().Should().Be("v1");
        Context.JSInterop.Invocations[Focus].Should().HaveCount(leaveButton ? 0 : 1);
        http.VerifyNoOutstandingExpectation();
    }

    [Test]
    public async Task InvalidFirstPage_AllowsRetryFromTheBeginning()
    {
        using var http = new MockHttpMessageHandler();
        http.Expect(ReleasesUrl + "1").Respond("application/json", "null");
        http.Expect(ReleasesUrl + "1").Respond("application/json", """[{"id":1,"tag_name":"v1"}]""");

        var comp = RenderReleases(http);
        comp.WaitForAssertion(() => comp.Find(LoadButton).TextContent.Trim().Should().Be("Try again"));
        await comp.Find(LoadButton).ClickAsync();

        comp.Find(".docs-sticky-info h2").TextContent.Trim().Should().Be("v1");
        Context.JSInterop.Invocations[Focus].Should().BeEmpty();
        comp.FindAll(LoadButton).Should().BeEmpty();
        http.VerifyNoOutstandingExpectation();
    }

    private IRenderedComponent<Releases> RenderReleases(MockHttpMessageHandler http, bool isInteractive = true)
    {
        var menuService = new MenuService();
        Context.Services.AddSingleton<IMenuService>(menuService);
        Context.Services.AddSingleton<IApiLinkService>(new ApiLinkService(menuService));
        Context.Services.AddSingleton<IRenderQueueService>(new RenderQueueService());
        Context.Services.AddSingleton<IDocsNavigationService>(new Mock<IDocsNavigationService>().Object);
        Context.Services.AddSingleton<IDocsJsApiService, MockDocsJsApiService>();
        Context.Services.AddSingleton<IAdBlockDetectionService, MockAdBlockDetectionService>();
        Context.AddBunitPersistentComponentState();
        Context.Services.AddSingleton(_ => new GitHubApiClient(http.ToHttpClient()));
        Context.SetRendererInfo(new RendererInfo(isInteractive ? "WebAssembly" : "Static", isInteractive));
        return Context.Render<Releases>();
    }
}
