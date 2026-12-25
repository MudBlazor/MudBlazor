using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MudBlazor.Docs.Extensions;
using MudBlazor.Docs.Models;
using MudBlazor.Docs.Services;
using MudBlazor.Docs.Services.Notifications;
using MudBlazor.Docs.Utilities;
using MudBlazor.Examples.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();
builder.Services.AddHttpContextAccessor();

// Serve example datasets and bundled docs JSON in-process during prerendering to avoid loopback HTTP calls.
builder.Services.AddScoped(sp =>
{
    var request = sp.GetRequiredService<IHttpContextAccessor>().HttpContext!.Request;
    var address = new Uri($"{request.Scheme}://{request.Host}{request.PathBase}/");
    var handler = new PrerenderDataHandler(
        address,
        sp.GetRequiredService<IPeriodicTableService>(),
        sp.GetRequiredService<IWebHostEnvironment>());
    return new HttpClient(handler) { BaseAddress = address };
});
builder.Services.AddScoped<IDocsNotFoundNotifier, HttpContextNotFoundNotifier>();
builder.Services.TryAddDocsViewServices();
// Prerender every section before returning the HTML document.
builder.Services.AddScoped<IRenderQueueService>(_ => new RenderQueueService { Capacity = int.MaxValue });

builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.MimeTypes = ["text/html"];
});
builder.Services.AddOutputCache(options => options.AddPolicy("Docs", policy => policy
    .With(context => !context.HttpContext.Request.QueryString.HasValue)
    .Expire(TimeSpan.FromMinutes(10))));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.MapStaticAssets().ShortCircuit();
app.UseRouting();

app.UseResponseCompression();
app.UseOutputCache();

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

    // Warm up the documentation
    ApiDocumentation.GetType("MudAlert");
}

app.Run();

internal sealed class HttpContextNotFoundNotifier(IHttpContextAccessor httpContextAccessor) : IDocsNotFoundNotifier
{
    public void NotifyNotFound()
    {
        var context = httpContextAccessor.HttpContext;
        if (context is not null && !context.Response.HasStarted)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
        }
    }
}

internal sealed class PrerenderDataHandler(
    Uri address,
    IPeriodicTableService elements,
    IWebHostEnvironment environment) : DelegatingHandler(new HttpClientHandler())
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Method == HttpMethod.Get && request.RequestUri is { } uri && address.IsBaseOf(uri))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var relative = address.MakeRelativeUri(uri).ToString();
            switch (relative)
            {
                case "webapi/periodictable":
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(await elements.GetElements()) };
                case "webapi/company":
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(CompanyData.GetRecords()) };
                case "_content/MudBlazor.Docs/CommunityExtensions.json":
                    var file = environment.WebRootFileProvider.GetFileInfo(relative);
                    if (file.Exists)
                    {
                        return new HttpResponseMessage(HttpStatusCode.OK)
                        {
                            Content = new StreamContent(file.CreateReadStream())
                            {
                                Headers = { ContentType = new MediaTypeHeaderValue("application/json") }
                            }
                        };
                    }
                    break;
            }
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
