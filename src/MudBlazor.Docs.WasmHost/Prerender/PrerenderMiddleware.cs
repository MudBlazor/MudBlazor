// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Frozen;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using MudBlazor.Docs.Models;
using MudBlazor.Docs.Shared;

namespace MudBlazor.Docs.WasmHost.Prerender;

/// <summary>
/// Serves every page prerendered, so visitors read content while the WebAssembly runtime downloads and crawlers get the full page.
/// </summary>
public class PrerenderMiddleware
{
    private static readonly LimitedConcurrentDictionary<string, byte[]> _responseCache = new(1_000);
    private static readonly FrozenSet<string> _staticRoutes = typeof(MainLayout).Assembly.GetExportedTypes()
        .SelectMany(type => type.GetCustomAttributes<RouteAttribute>())
        .Select(route => route.Template.ToLowerInvariant())
        .Where(template => !template.Contains('{'))
        .ToFrozenSet(StringComparer.Ordinal);

    private readonly RequestDelegate _next;

    public PrerenderMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task Invoke(HttpContext context)
    {
        var request = context.Request;
        var path = request.Path.ToString().ToLowerInvariant();

        // A missing file falls through to the fallback page, and rendering the whole app for it would waste server time.
        if (!HttpMethods.IsGet(request.Method) || path.Contains("webapi") || Path.HasExtension(path))
        {
            await _next(context);
            return;
        }

        // A query string can change what a page renders, so those requests are rendered every time.
        var cacheable = !request.QueryString.HasValue && IsDocsPage(path);

        if (cacheable && _responseCache.TryGetValue(path, out var cached))
        {
            context.Response.StatusCode = StatusCodes.Status200OK;
            context.Response.ContentType = "text/html; charset=utf-8";
            await context.Response.BodyWriter.WriteAsync(cached);
            return;
        }

        context.Request.Headers.Append("UsePrerender", "true");

        if (!cacheable)
        {
            await _next(context);
            return;
        }

        var originalBodyStream = context.Response.Body;
        using var responseBody = new MemoryStream();
        context.Response.Body = responseBody;

        try
        {
            await _next(context);
        }
        finally
        {
            context.Response.Body = originalBodyStream;
        }

        responseBody.Seek(0, SeekOrigin.Begin);
        await responseBody.CopyToAsync(originalBodyStream);

        if (context.Response.StatusCode == StatusCodes.Status200OK)
        {
            _responseCache.TryAdd(path, responseBody.ToArray());
        }
    }

    // Only pages the docs actually have are cached, so the cache is bounded by the size of the site rather than by the URLs people request.
    private static bool IsDocsPage(string path)
    {
        if (_staticRoutes.Contains(path))
        {
            return true;
        }

        const string ApiPrefix = "/api/";
        return path.StartsWith(ApiPrefix, StringComparison.Ordinal)
            && path.IndexOf('/', ApiPrefix.Length) < 0
            && ApiDocumentation.GetType(path[ApiPrefix.Length..]) is not null;
    }
}
