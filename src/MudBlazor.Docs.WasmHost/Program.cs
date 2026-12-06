using System;
using System.Net.Http;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MudBlazor.Docs.Extensions;
using MudBlazor.Docs.Models;
using MudBlazor.Docs.Services;
using MudBlazor.Docs.Services.Notifications;
using MudBlazor.Docs.Utilities;
using MudBlazor.Docs.WasmHost.Prerender;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();
builder.Services.AddHttpContextAccessor();

//adding client specific service for prerendering. This service are not used by the WASM app, but for prerending it. Thefore they are different
builder.Services.AddScoped(sp =>
{
    var context = sp.GetRequiredService<IHttpContextAccessor>().HttpContext;
    var client = new HttpClient { BaseAddress = new Uri($"{context?.Request.Scheme}://{context?.Request.Host}{context?.Request.PathBase}") };

    return client;
});
builder.Services.TryAddDocsViewServices();
//set the capacity max so that content is not queue. Again this is for prerending to serve the entire page back to crawler
builder.Services.AddScoped<IRenderQueueService>(s => new RenderQueueService { Capacity = int.MaxValue });

builder.Services.AddSingleton<ICrawlerIdentifier>(new FileBasedCrawlerIdentifier("CrawlerInfo.json"));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseBlazorFrameworkFiles();
app.UseStaticFiles();
app.UseRouting();

app.UsePrerenderMiddleware();

var sitemapXml = new Lazy<string>(() =>
{
    using var scope = app.Services.CreateScope();
    return SitemapGenerator.Generate(scope.ServiceProvider.GetRequiredService<IMenuService>());
});

string[] crawlerMetadataMethods = [HttpMethods.Get, HttpMethods.Head];
app.MapMethods("/sitemap.xml", crawlerMetadataMethods, () => Results.Text(sitemapXml.Value, "application/xml", Encoding.UTF8));
app.MapMethods("/robots.txt", crawlerMetadataMethods, (HttpContext context) =>
{
    var isProductionHost = string.Equals(context.Request.Host.Host, "mudblazor.com", StringComparison.OrdinalIgnoreCase);
    var content = isProductionHost
        ? "User-agent: *\nAllow: /\n\nSitemap: https://mudblazor.com/sitemap.xml\n"
        : "User-agent: *\nDisallow: /\n";
    return Results.Text(content, "text/plain", Encoding.UTF8);
});

app.MapRazorPages();
app.MapControllers();

app.MapFallbackToPage("/_Host");

using (var scope = app.Services.CreateScope())
{
    var notificationService = scope.ServiceProvider.GetService<INotificationService>();
    if (notificationService is InMemoryNotificationService inMemoryService)
    {
        inMemoryService.Preload();
    }

    var crawlerIdentifier = scope.ServiceProvider.GetRequiredService<ICrawlerIdentifier>();
    await crawlerIdentifier.Initialize();

    // Warm up the documentation
    ApiDocumentation.GetType("MudAlert");
}

app.Run();
