using System;
using System.Net.Http;
using Microsoft.AspNetCore.Components;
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

// We use javascript to extract the data-prerender attribute which we created in the _Host.cshtml razor page.
// There is no other easy way to pass data into the wasm entry point since (args) is always null.
// Reference https://github.com/dotnet/aspnetcore/issues/24461
// We have to do this because the following code should only run when not prerendering.
var js = (IJSInProcessRuntime)builder.Services.BuildServiceProvider().GetRequiredService<IJSRuntime>();
var preRender = js.Invoke<string>("getPreRender");
if (preRender != "True")
{
    builder.RootComponents.Add<App>("#app");
    builder.RootComponents.Add<HeadOutlet>("head::after");
}

builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.TryAddDocsViewServices();

// Blazor replaces the prerendered markup on its first render, so a section still waiting in the render queue would vanish until its turn.
// The first page renders in one pass, and later navigations go back to rendering sections progressively.
RenderQueueService? prerenderedPageQueue = null;
if (preRender == "True")
{
    prerenderedPageQueue = new RenderQueueService { Capacity = int.MaxValue };
    builder.Services.AddSingleton<IRenderQueueService>(prerenderedPageQueue);
}

var build = builder.Build();

if (prerenderedPageQueue is not null)
{
    var navigationManager = build.Services.GetRequiredService<NavigationManager>();
    navigationManager.LocationChanged += (_, _) => prerenderedPageQueue.Capacity = RenderQueueService.DefaultCapacity;
}

var notificationService = build.Services.GetService<INotificationService>();
if (notificationService is InMemoryNotificationService inMemoryService)
{
    inMemoryService.Preload();
}
// Warm up the type documentation, which is what most of the site reads.
// Member documentation is built a type at a time by whichever page asks for it, so there is nothing to warm up here.
ApiDocumentation.GetType("MudAlert");

await build.RunAsync();
