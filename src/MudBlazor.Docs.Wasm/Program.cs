using System;
using System.Net.Http;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using MudBlazor.Docs.Extensions;
using MudBlazor.Docs.Models;
using MudBlazor.Docs.Services;
using MudBlazor.Docs.Services.Notifications;
using MudBlazor.Docs.Wasm;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

// Standalone index.html provides #app; the hosted app supplies prerendered component markers.
var js = (IJSInProcessRuntime)builder.Services.BuildServiceProvider().GetRequiredService<IJSRuntime>();
var isStandalone = js.Invoke<bool>("hasStandaloneDocsRoot");
if (isStandalone)
{
    builder.RootComponents.Add<App>("#app");
    builder.RootComponents.Add<HeadOutlet>("head::after");
}

builder.Services.AddScoped(_ =>
{
    var address = new Uri(builder.HostEnvironment.BaseAddress);
    return new HttpClient(new ExampleDataHandler(address, new HttpClientHandler())) { BaseAddress = address };
});
builder.Services.TryAddDocsViewServices();

var build = builder.Build();

var notificationService = build.Services.GetService<INotificationService>();
if (notificationService is InMemoryNotificationService inMemoryService)
{
    inMemoryService.Preload();
}

if (!isStandalone && build.Services.GetService<IRenderQueueService>() is RenderQueueService renderQueue)
{
    // Render every section synchronously during initial hydration so the replacement DOM matches
    // the full prerendered height atomically without clamping scroll position.
    renderQueue.BeginInitialHydration();
    var navigation = build.Services.GetRequiredService<NavigationManager>();
    EventHandler<LocationChangedEventArgs> onFirstNavigation = null!;
    onFirstNavigation = (_, _) =>
    {
        renderQueue.CompleteInitialHydration();
        navigation.LocationChanged -= onFirstNavigation;
    };
    navigation.LocationChanged += onFirstNavigation;
}

// Match the prerendered palette before the first interactive render.
var layout = build.Services.GetRequiredService<LayoutService>();
layout.UpdateDarkModeState(js.Invoke<bool>("mudThemeProvider.isDarkMode"));
await layout.ApplyUserPreferencesAsync();
// Warm up the type documentation, which is what most of the site reads.
// Member documentation is built a type at a time by whichever page asks for it, so there is nothing to warm up here.
ApiDocumentation.GetType("MudAlert");

await build.RunAsync();
