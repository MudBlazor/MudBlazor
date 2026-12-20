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

    private BunitContext _ctx;
    private CookieConsentService _consentService;
    private GoogleAnalyticsService _analyticsService;
    private TaskCompletionSource _trackPageViewCalled;

    [SetUp]
    public void Setup()
    {
        _ctx = new BunitContext();
        _consentService = new CookieConsentService(_ctx.JSInterop.JSRuntime);
        _analyticsService = new GoogleAnalyticsService(_ctx.JSInterop.JSRuntime);
        _trackPageViewCalled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        _ctx.Services.AddSingleton<ICookieConsentService>(_consentService);
        _ctx.Services.AddSingleton<IGoogleAnalyticsService>(_analyticsService);

        _ctx.JSInterop.SetupVoid("mudBlazorDocs.setCookie", _ => true).SetVoidResult();
        _ctx.JSInterop.SetupVoid("mudBlazorDocs.initGoogleAnalytics", _ => true).SetVoidResult();
        _ctx.JSInterop.SetupVoid("mudBlazorDocs.trackPageView", _ =>
        {
            _trackPageViewCalled.TrySetResult();
            return true;
        }).SetVoidResult();
        _ctx.JSInterop.SetupVoid("mudBlazorDocs.revokeGoogleAnalytics").SetVoidResult();
    }

    [TearDown]
    public void TearDown() => _ctx.Dispose();

    [Test]
    public void DoesNotInitializeOrTrackWithoutConsent()
    {
        _ctx.JSInterop.Setup<string>("mudBlazorDocs.getCookie", CookieConsentService.CookieName).SetResult(null);

        _ctx.Render<GoogleAnalyticsTracker>(p => p.Add(x => x.MeasurementId, MeasurementId));

        var nav = _ctx.Services.GetRequiredService<NavigationManager>();
        nav.NavigateTo("/components/button");

        _ctx.JSInterop.VerifyNotInvoke("mudBlazorDocs.initGoogleAnalytics");
        _ctx.JSInterop.VerifyNotInvoke("mudBlazorDocs.trackPageView");
    }

    [Test]
    public void InitializesOnceAndTracksInitialPageWhenAlreadyConsented()
    {
        var encoded = Encode("""{"AcceptedRevision":1,"AllowedCategories":["necessary","google"],"AllowedServices":["necessary","google-analytics"]}""");
        _ctx.JSInterop.Setup<string>("mudBlazorDocs.getCookie", CookieConsentService.CookieName).SetResult(encoded);

        var nav = _ctx.Services.GetRequiredService<NavigationManager>();
        nav.NavigateTo("/components/alert");

        _ctx.Render<GoogleAnalyticsTracker>(p => p.Add(x => x.MeasurementId, MeasurementId));

        var initInvocations = _ctx.JSInterop.VerifyInvoke("mudBlazorDocs.initGoogleAnalytics", 1);
        initInvocations[0].Arguments.Should().Equal(MeasurementId);

        var trackInvocations = _ctx.JSInterop.VerifyInvoke("mudBlazorDocs.trackPageView", 1);
        trackInvocations[0].Arguments.Should().Equal("/components/alert");
    }

    [Test]
    public async Task TracksImmediatelyOnConsentGrantAndSubsequentNavigations()
    {
        _ctx.JSInterop.Setup<string>("mudBlazorDocs.getCookie", CookieConsentService.CookieName).SetResult(null);

        var cut = _ctx.Render<GoogleAnalyticsTracker>(p => p.Add(x => x.MeasurementId, MeasurementId));
        _ctx.JSInterop.VerifyNotInvoke("mudBlazorDocs.initGoogleAnalytics");

        await cut.InvokeAsync(() => _consentService.AcceptAllAsync());

        _ctx.JSInterop.VerifyInvoke("mudBlazorDocs.initGoogleAnalytics", 1)[0].Arguments.Should().Equal(MeasurementId);
        _ctx.JSInterop.VerifyInvoke("mudBlazorDocs.trackPageView", 1)[0].Arguments.Should().Equal("/");

        var nav = _ctx.Services.GetRequiredService<NavigationManager>();
        nav.NavigateTo("/components/button");
        nav.NavigateTo("/api/mudbutton");

        var trackInvocations = _ctx.JSInterop.VerifyInvoke("mudBlazorDocs.trackPageView", 3);
        trackInvocations[1].Arguments.Should().Equal("/components/button");
        trackInvocations[2].Arguments.Should().Equal("/api/mudbutton");
    }

    [Test]
    public async Task RevokingConsentStopsTrackingAndReacceptingResumes()
    {
        var encoded = Encode("""{"AcceptedRevision":1,"AllowedCategories":["necessary","google"],"AllowedServices":["necessary","google-analytics"]}""");
        _ctx.JSInterop.Setup<string>("mudBlazorDocs.getCookie", CookieConsentService.CookieName).SetResult(encoded);

        var cut = _ctx.Render<GoogleAnalyticsTracker>(p => p.Add(x => x.MeasurementId, MeasurementId));
        _ctx.JSInterop.VerifyInvoke("mudBlazorDocs.initGoogleAnalytics", 1);
        _ctx.JSInterop.VerifyInvoke("mudBlazorDocs.trackPageView", 1);

        await cut.InvokeAsync(() => _consentService.AcceptNecessaryOnlyAsync());
        _ctx.JSInterop.VerifyInvoke("mudBlazorDocs.revokeGoogleAnalytics", 1);

        var nav = _ctx.Services.GetRequiredService<NavigationManager>();
        nav.NavigateTo("/mud/cookie-policy");

        // No new page views while consent is revoked.
        _ctx.JSInterop.VerifyInvoke("mudBlazorDocs.trackPageView", 1);

        // Re-accepting re-enables tracking and records the current page.
        await cut.InvokeAsync(() => _consentService.AcceptAllAsync());
        _ctx.JSInterop.VerifyInvoke("mudBlazorDocs.initGoogleAnalytics", 2);

        var trackInvocations = _ctx.JSInterop.VerifyInvoke("mudBlazorDocs.trackPageView", 2);
        trackInvocations[1].Arguments.Should().Equal("/mud/cookie-policy");
    }

    [Test]
    public void DisposingTrackerStopsTrackingNavigations()
    {
        var encoded = Encode("""{"AcceptedRevision":1,"AllowedCategories":["necessary","google"],"AllowedServices":["necessary","google-analytics"]}""");
        _ctx.JSInterop.Setup<string>("mudBlazorDocs.getCookie", CookieConsentService.CookieName).SetResult(encoded);

        var cut = _ctx.Render<GoogleAnalyticsTracker>(p => p.Add(x => x.MeasurementId, MeasurementId));
        _ctx.JSInterop.VerifyInvoke("mudBlazorDocs.trackPageView", 1);

        cut.Instance.Dispose();

        var nav = _ctx.Services.GetRequiredService<NavigationManager>();
        nav.NavigateTo("/components/table");

        _ctx.JSInterop.VerifyInvoke("mudBlazorDocs.trackPageView", 1);
    }

    [Test]
    [CancelAfter(5000)]
    public async Task NavigationDuringPendingInitializationTracksDestinationOnce()
    {
        var encoded = Encode("""{"AcceptedRevision":1,"AllowedCategories":["necessary","google"],"AllowedServices":["necessary","google-analytics"]}""");
        _ctx.JSInterop.Setup<string>("mudBlazorDocs.getCookie", CookieConsentService.CookieName).SetResult(encoded);
        var plannedInit = _ctx.JSInterop.SetupVoid("mudBlazorDocs.initGoogleAnalytics", _ => true);

        var cut = _ctx.Render<GoogleAnalyticsTracker>(p => p.Add(x => x.MeasurementId, MeasurementId));
        _ctx.JSInterop.VerifyInvoke("mudBlazorDocs.initGoogleAnalytics", 1);
        _ctx.JSInterop.VerifyNotInvoke("mudBlazorDocs.trackPageView");

        // User navigates while initGoogleAnalytics is still pending.
        var nav = _ctx.Services.GetRequiredService<NavigationManager>();
        nav.NavigateTo("/components/button");
        _ctx.JSInterop.VerifyNotInvoke("mudBlazorDocs.trackPageView");

        // Once initialization completes, only the destination page view should be recorded (once).
        await cut.InvokeAsync(() => plannedInit.SetVoidResult());
        await _trackPageViewCalled.Task.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);
        await cut.InvokeAsync(() => Task.CompletedTask);

        var trackInvocations = _ctx.JSInterop.VerifyInvoke("mudBlazorDocs.trackPageView", 1);
        trackInvocations[0].Arguments.Should().Equal("/components/button");
    }

    [Test]
    public async Task RevokingConsentDuringPendingInitializationSuppressesInitialPageView()
    {
        var encoded = Encode("""{"AcceptedRevision":1,"AllowedCategories":["necessary","google"],"AllowedServices":["necessary","google-analytics"]}""");
        _ctx.JSInterop.Setup<string>("mudBlazorDocs.getCookie", CookieConsentService.CookieName).SetResult(encoded);
        var plannedInit = _ctx.JSInterop.SetupVoid("mudBlazorDocs.initGoogleAnalytics", _ => true);

        var cut = _ctx.Render<GoogleAnalyticsTracker>(p => p.Add(x => x.MeasurementId, MeasurementId));
        _ctx.JSInterop.VerifyInvoke("mudBlazorDocs.initGoogleAnalytics", 1);

        // User revokes consent before initGoogleAnalytics finishes.
        await cut.InvokeAsync(() => _consentService.AcceptNecessaryOnlyAsync());
        await cut.InvokeAsync(() => plannedInit.SetVoidResult());
        await cut.InvokeAsync(() => Task.CompletedTask);
        await cut.InvokeAsync(() => Task.CompletedTask);

        _ctx.JSInterop.VerifyInvoke("mudBlazorDocs.revokeGoogleAnalytics", 1);
        _ctx.JSInterop.VerifyNotInvoke("mudBlazorDocs.trackPageView");
    }

    private static string Encode(string json) => Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
}
