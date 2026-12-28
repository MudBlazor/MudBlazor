using System;
using System.Text;
using System.Threading.Tasks;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Docs.Components;
using MudBlazor.Docs.Services;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Docs.Services;

[TestFixture]
public class GoogleAnalyticsTrackerTests
{
    private const string MeasurementId = "G-PRYNCB61NV";
    private const string SetConsent = "mudBlazorDocs.setGoogleAnalyticsConsent";

    private BunitContext _ctx;
    private CookieConsentService _consentService;

    [SetUp]
    public void Setup()
    {
        _ctx = new BunitContext();
        _consentService = new CookieConsentService(_ctx.JSInterop.JSRuntime);
        _ctx.Services.AddSingleton<ICookieConsentService>(_consentService);
        _ctx.Services.AddSingleton<IGoogleAnalyticsService>(new GoogleAnalyticsService(_ctx.JSInterop.JSRuntime));

        _ctx.JSInterop.SetupVoid("mudBlazorDocs.setCookie", _ => true).SetVoidResult();
        _ctx.JSInterop.SetupVoid(SetConsent, MeasurementId, false).SetVoidResult();
    }

    [TearDown]
    public void TearDown() => _ctx.Dispose();

    [Test]
    public async Task DoesNotInitializeWithoutConsent()
    {
        var cut = RenderTracker();

        await cut.InvokeAsync(_consentService.AcceptNecessaryOnlyAsync);
        await cut.InvokeAsync(() => _ctx.Services.GetRequiredService<NavigationManager>().NavigateTo("/components/button"));

        _ctx.JSInterop.VerifyNotInvoke(SetConsent);
    }

    [Test]
    public void InitializesOnceWhenAlreadyConsented()
    {
        RenderTracker(accepted: true);

        _ctx.JSInterop.VerifyInvoke(SetConsent, 1)[0].Arguments.Should().Equal(MeasurementId, true);
    }

    [Test]
    public async Task LeavesNavigationToEnhancedMeasurement()
    {
        var cut = RenderTracker();
        await cut.InvokeAsync(_consentService.AcceptAllAsync);
        var nav = _ctx.Services.GetRequiredService<NavigationManager>();

        await cut.InvokeAsync(() => nav.NavigateTo("/components/button"));
        await cut.InvokeAsync(() => nav.NavigateTo("/api/mudbutton"));

        _ctx.JSInterop.VerifyInvoke(SetConsent, 1)[0].Arguments.Should().Equal(MeasurementId, true);
        _ctx.JSInterop.VerifyNotInvoke("mudBlazorDocs.trackPageView");
    }

    [Test]
    public async Task OnlyConsentChangesRestartTracking()
    {
        var cut = RenderTracker(accepted: true);

        await cut.InvokeAsync(_consentService.ShowPrompt);
        await cut.InvokeAsync(_consentService.AcceptAllAsync);
        _ctx.JSInterop.VerifyInvoke(SetConsent, 1);

        await cut.InvokeAsync(_consentService.AcceptNecessaryOnlyAsync);
        await cut.InvokeAsync(_consentService.ShowPrompt);
        await cut.InvokeAsync(_consentService.AcceptNecessaryOnlyAsync);
        _ctx.JSInterop.VerifyInvoke(SetConsent, 2)[1].Arguments.Should().Equal(MeasurementId, false);

        await cut.InvokeAsync(_consentService.AcceptAllAsync);
        _ctx.JSInterop.VerifyInvoke(SetConsent, 3)[2].Arguments.Should().Equal(MeasurementId, true);
    }

    [Test]
    public async Task DisposingTrackerStopsListeningForConsentChanges()
    {
        var cut = RenderTracker();
        await cut.InvokeAsync(cut.Instance.Dispose);

        await cut.InvokeAsync(_consentService.AcceptAllAsync);

        _ctx.JSInterop.VerifyNotInvoke(SetConsent);
    }

    [Test]
    public async Task RevokingConsentDoesNotWaitForInitialization()
    {
        var pending = _ctx.JSInterop.SetupVoid(SetConsent, MeasurementId, true);
        var cut = RenderTracker(deferGrant: true);

        await cut.InvokeAsync(_consentService.AcceptAllAsync);
        await cut.InvokeAsync(_consentService.AcceptNecessaryOnlyAsync);

        _ctx.JSInterop.VerifyInvoke(SetConsent, 2)[1].Arguments.Should().Equal(MeasurementId, false);
        await cut.InvokeAsync(() => pending.SetVoidResult());
        _ctx.JSInterop.VerifyInvoke(SetConsent, 2);
    }

    private IRenderedComponent<GoogleAnalyticsTracker> RenderTracker(bool accepted = false, bool deferGrant = false)
    {
        if (!deferGrant)
        {
            _ctx.JSInterop.SetupVoid(SetConsent, MeasurementId, true).SetVoidResult();
        }

        var cookie = accepted
            ? Convert.ToBase64String(Encoding.UTF8.GetBytes("""{"AcceptedRevision":1,"AllowedCategories":["necessary","google"]}"""))
            : null;
        _ctx.JSInterop.Setup<string>("mudBlazorDocs.getCookie", CookieConsentService.CookieName).SetResult(cookie);
        return _ctx.Render<GoogleAnalyticsTracker>(p => p.Add(x => x.MeasurementId, MeasurementId));
    }
}
