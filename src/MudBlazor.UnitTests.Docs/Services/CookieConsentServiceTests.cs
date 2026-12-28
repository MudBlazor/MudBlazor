using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AwesomeAssertions;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Docs.Pages.Consent.Prompt;
using MudBlazor.Docs.Services;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Docs.Services;

[TestFixture]
public class CookieConsentServiceTests
{
    private BunitContext _ctx;
    private CookieConsentService _service;

    [SetUp]
    public void Setup()
    {
        _ctx = new BunitContext();
        _service = new CookieConsentService(_ctx.JSInterop.JSRuntime);
    }

    [TearDown]
    public void TearDown() => _ctx.Dispose();

    /// <summary>
    /// Reads preferences in the Base64 JSON format written by BytexDigital.Blazor.Components.CookieConsent.
    /// </summary>
    [Test]
    public async Task ReadsLegacyAcceptedCookieWithoutShowingPrompt()
    {
        var encoded = Encode("""{"AcceptedRevision":1,"AllowedCategories":["necessary","google"],"AllowedServices":["necessary","google-analytics"]}""");
        _ctx.JSInterop.Setup<string>("mudBlazorDocs.getCookie", CookieConsentService.CookieName).SetResult(encoded);

        await _service.InitializeAsync();

        _service.IsPromptVisible.Should().BeFalse();
        _service.IsCategoryAllowed(CookieConsentService.NecessaryCategory).Should().BeTrue();
        _service.IsCategoryAllowed(CookieConsentService.GoogleCategory).Should().BeTrue();
    }

    [Test]
    public async Task ReadsLegacyNecessaryOnlyCookieWithoutShowingPrompt()
    {
        var encoded = Encode("""{"AcceptedRevision":1,"AllowedCategories":["necessary"],"AllowedServices":["necessary"]}""");
        _ctx.JSInterop.Setup<string>("mudBlazorDocs.getCookie", CookieConsentService.CookieName).SetResult(encoded);

        await _service.InitializeAsync();

        _service.IsPromptVisible.Should().BeFalse();
        _service.IsCategoryAllowed(CookieConsentService.NecessaryCategory).Should().BeTrue();
        _service.IsCategoryAllowed(CookieConsentService.GoogleCategory).Should().BeFalse();
    }

    [Test]
    public async Task MissingCookieShowsPromptAndDisallowsOptionalCategories()
    {
        _ctx.JSInterop.Setup<string>("mudBlazorDocs.getCookie", CookieConsentService.CookieName).SetResult(null);

        await _service.InitializeAsync();

        _service.IsPromptVisible.Should().BeTrue();
        _service.IsCategoryAllowed(CookieConsentService.NecessaryCategory).Should().BeTrue();
        _service.IsCategoryAllowed(CookieConsentService.GoogleCategory).Should().BeFalse();
    }

    [TestCase("not-valid-base64!!!")]
    [TestCase("")]
    public async Task CorruptCookieShowsPromptInsteadOfThrowing(string rawCookie)
    {
        _ctx.JSInterop.Setup<string>("mudBlazorDocs.getCookie", CookieConsentService.CookieName).SetResult(rawCookie);

        await _service.InitializeAsync();

        _service.IsPromptVisible.Should().BeTrue();
        _service.IsCategoryAllowed(CookieConsentService.GoogleCategory).Should().BeFalse();
    }

    [Test]
    public async Task OutdatedRevisionShowsPrompt()
    {
        var encoded = Encode("""{"AcceptedRevision":0,"AllowedCategories":["necessary","google"],"AllowedServices":["necessary","google-analytics"]}""");
        _ctx.JSInterop.Setup<string>("mudBlazorDocs.getCookie", CookieConsentService.CookieName).SetResult(encoded);

        await _service.InitializeAsync();

        _service.IsPromptVisible.Should().BeTrue();
        _service.IsCategoryAllowed(CookieConsentService.GoogleCategory).Should().BeFalse();
    }

    [Test]
    public async Task AcceptAllPersistsCompatibleCookieAndHidesPrompt()
    {
        _ctx.JSInterop.Setup<string>("mudBlazorDocs.getCookie", CookieConsentService.CookieName).SetResult(null);
        _ctx.JSInterop.SetupVoid("mudBlazorDocs.setCookie", _ => true).SetVoidResult();
        await _service.InitializeAsync();

        var stateChangedCount = 0;
        _service.StateChanged += () => stateChangedCount++;

        await _service.AcceptAllAsync();

        _service.IsPromptVisible.Should().BeFalse();
        _service.IsCategoryAllowed(CookieConsentService.GoogleCategory).Should().BeTrue();
        stateChangedCount.Should().Be(1);

        var invocation = _ctx.JSInterop.VerifyInvoke("mudBlazorDocs.setCookie", 1)[0];
        invocation.Arguments[0].Should().Be(CookieConsentService.CookieName);
        invocation.Arguments[2].Should().Be(180 * 24 * 60 * 60);

        var decoded = CookieConsentService.TryParseCookie((string)invocation.Arguments[1]);
        decoded.Should().NotBeNull();
        decoded.AcceptedRevision.Should().Be(CookieConsentService.CurrentRevision);
        decoded.AllowedCategories.Should().Equal(CookieConsentService.NecessaryCategory, CookieConsentService.GoogleCategory);
        decoded.AllowedServices.Should().Equal(CookieConsentService.NecessaryCategory, CookieConsentService.GoogleAnalyticsService);
    }

    [Test]
    public async Task AcceptNecessaryOnlyRevokesOptionalCategoryAndHidesPrompt()
    {
        var encoded = Encode("""{"AcceptedRevision":1,"AllowedCategories":["necessary","google"],"AllowedServices":["necessary","google-analytics"]}""");
        _ctx.JSInterop.Setup<string>("mudBlazorDocs.getCookie", CookieConsentService.CookieName).SetResult(encoded);
        _ctx.JSInterop.SetupVoid("mudBlazorDocs.setCookie", _ => true).SetVoidResult();
        await _service.InitializeAsync();

        await _service.AcceptNecessaryOnlyAsync();

        _service.IsPromptVisible.Should().BeFalse();
        _service.IsCategoryAllowed(CookieConsentService.NecessaryCategory).Should().BeTrue();
        _service.IsCategoryAllowed(CookieConsentService.GoogleCategory).Should().BeFalse();

        var invocation = _ctx.JSInterop.VerifyInvoke("mudBlazorDocs.setCookie", 1)[0];
        var decoded = CookieConsentService.TryParseCookie((string)invocation.Arguments[1]);
        decoded.Should().NotBeNull();
        decoded.AllowedCategories.Should().Equal(CookieConsentService.NecessaryCategory);
        decoded.AllowedServices.Should().Equal(CookieConsentService.NecessaryCategory);
    }

    [Test]
    public async Task ShowPromptReopensPromptAfterConsentWasSaved()
    {
        var encoded = Encode("""{"AcceptedRevision":1,"AllowedCategories":["necessary","google"],"AllowedServices":["necessary","google-analytics"]}""");
        _ctx.JSInterop.Setup<string>("mudBlazorDocs.getCookie", CookieConsentService.CookieName).SetResult(encoded);
        await _service.InitializeAsync();
        _service.IsPromptVisible.Should().BeFalse();

        var stateChangedCount = 0;
        _service.StateChanged += () => stateChangedCount++;

        _service.ShowPrompt();

        _service.IsPromptVisible.Should().BeTrue();
        stateChangedCount.Should().Be(1);
    }

    [Test]
    public async Task InitializeAsyncReadsCookieOnlyOnce()
    {
        _ctx.JSInterop.Setup<string>("mudBlazorDocs.getCookie", CookieConsentService.CookieName).SetResult(null);

        await Task.WhenAll(_service.InitializeAsync(), _service.InitializeAsync());

        _ctx.JSInterop.VerifyInvoke("mudBlazorDocs.getCookie", 1);
    }

    [Test]
    public void PromptComponentShowsWhenCookieMissingAndHidesOnAccept()
    {
        _ctx.JSInterop.Setup<string>("mudBlazorDocs.getCookie", CookieConsentService.CookieName).SetResult(null);
        _ctx.JSInterop.SetupVoid("mudBlazorDocs.setCookie", _ => true).SetVoidResult();
        _ctx.Services.AddSingleton<ICookieConsentService>(_service);

        var cut = _ctx.Render<MudCookieConsentPrompt>();

        cut.FindAll(".mud-cc-container").Should().HaveCount(1);

        cut.FindAll("button").Single(b => b.TextContent.Trim() == "Accept").Click();

        cut.FindAll(".mud-cc-container").Should().BeEmpty();
        _service.IsCategoryAllowed(CookieConsentService.GoogleCategory).Should().BeTrue();
    }

    [Test]
    public async Task ReadsLegacyPlainJsonCookieWithoutShowingPrompt()
    {
        const string plainJson = """{"AcceptedRevision":1,"AllowedCategories":["necessary","google"],"AllowedServices":["necessary","google-analytics"]}""";
        _ctx.JSInterop.Setup<string>("mudBlazorDocs.getCookie", CookieConsentService.CookieName).SetResult(Uri.EscapeDataString(plainJson));

        await _service.InitializeAsync();

        _service.IsPromptVisible.Should().BeFalse();
        _service.IsCategoryAllowed(CookieConsentService.NecessaryCategory).Should().BeTrue();
        _service.IsCategoryAllowed(CookieConsentService.GoogleCategory).Should().BeTrue();
    }

    [Test]
    public async Task DelayedCookieReadDoesNotOverrideUserDecline()
    {
        var plannedCookieRead = _ctx.JSInterop.Setup<string>("mudBlazorDocs.getCookie", CookieConsentService.CookieName);
        _ctx.JSInterop.SetupVoid("mudBlazorDocs.setCookie", _ => true).SetVoidResult();

        var initTask = _service.InitializeAsync();

        // User declines while the initial cookie read is still in flight.
        _service.ShowPrompt();
        await _service.AcceptNecessaryOnlyAsync();

        var stateChangedAfterChoice = 0;
        _service.StateChanged += () => stateChangedAfterChoice++;

        // Stale read completes with a previously accepted cookie.
        var acceptedCookie = Encode("""{"AcceptedRevision":1,"AllowedCategories":["necessary","google"],"AllowedServices":["necessary","google-analytics"]}""");
        plannedCookieRead.SetResult(acceptedCookie);
        await initTask;

        _service.IsPromptVisible.Should().BeFalse();
        _service.IsCategoryAllowed(CookieConsentService.GoogleCategory).Should().BeFalse();
        stateChangedAfterChoice.Should().Be(0);
    }

    private static string Encode(string json) => Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
}
