// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor.Docs.Extensions;
using MudBlazor.Docs.Models;
using MudBlazor.Docs.Services;
using MudBlazor.Utilities;

namespace MudBlazor.Docs.Components;

public partial class SectionContent : IAsyncDisposable
{
    [Inject] protected IJsApiService JsApiService { get; set; }
    [Inject] protected IDocsJsApiService DocsJsApiService { get; set; }
    [Inject] protected ISnackbar SnackbarService { get; set; }
    [Inject] protected IRenderQueueService RenderQueue { get; set; }

    protected string Classname =>
        new CssBuilder("docs-section-content")
            .AddClass($"outlined", Outlined && ChildContent != null)
            .AddClass($"darken", DarkenBackground)
            .AddClass("show-code", _hasCode && ShowCode)
            .AddClass(Class)
            .Build();
    protected string ToolbarClassname =>
        new CssBuilder("docs-section-content-toolbar")
            .AddClass($"outlined", Outlined && ChildContent != null)
            .AddClass("darken", ChildContent == null && Codes != null)
            .Build();

    protected string InnerClassname =>
        new CssBuilder("docs-section-content-inner")
            .AddClass($"relative d-flex flex-grow-1 flex-wrap justify-center align-center", !Block)
            .AddClass($"d-block mx-auto", Block)
            .AddClass($"mud-width-full", Block && FullWidth)
            .AddClass("pa-8", !_hasCode && !IsApiSection)
            .AddClass("px-8 pb-8 pt-2", _hasCode && !IsApiSection)
            .AddClass("pa-2", IsApiSection)
            .AddClass("docs-section-content-deferred", !_childContentRendered)
            .Build();

    protected string SourceClassname =>
        new CssBuilder("docs-section-source")
            .AddClass($"outlined", Outlined && ChildContent != null)
            .AddClass("show-code", _hasCode && ShowCode)
            .Build();

    private readonly string _snippetId = Identifier.Create();

    [Parameter] public string Class { get; set; }
    [Parameter] public bool DarkenBackground { get; set; }
    [Parameter] public bool Outlined { get; set; } = true;
    [Parameter] public bool ShowCode { get; set; } = true;
    [Parameter] public bool Block { get; set; }
    [Parameter] public bool FullWidth { get; set; }
    [Parameter] public string Code { get; set; }
    [Parameter] public string HighLight { get; set; }
    [Parameter] public IReadOnlyList<CodeFile> Codes { get; set; }
    [Parameter] public RenderFragment ChildContent { get; set; }
    [Parameter] public bool IsApiSection { get; set; }

    private bool _hasCode;
    private string _activeCode;
    private ElementReference _innerElement;
    private bool _childContentRendered;
    private IAsyncDisposable _nearViewportObservation;
    private bool _disposed;

    protected override void OnInitialized()
    {
        // Live examples are most of a docs page's render cost, so each one waits until the reader scrolls near it.
        // API tables stay eager so the browser's find-in-page sees every member.
        _childContentRendered = IsApiSection || !RenderQueue.DeferOffscreenContent;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender && !_childContentRendered && ChildContent != null)
        {
            try
            {
                var observation = await DocsJsApiService.ObserveNearViewportAsync(_innerElement, RenderChildContentAsync);
                if (_disposed)
                {
                    // The reader left the page while the observer was being set up.
                    await observation.DisposeAsync();
                }
                else
                {
                    _nearViewportObservation = observation;
                }
            }
            catch (JSException)
            {
                await RenderChildContentAsync();
            }
        }
    }

    private Task RenderChildContentAsync()
    {
        _childContentRendered = true;
        return InvokeAsync(StateHasChanged);
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        if (_nearViewportObservation != null)
        {
            await _nearViewportObservation.DisposeAsync();
        }
    }

    protected override void OnParametersSet()
    {
        if (Codes != null)
        {
            _hasCode = true;
            _activeCode = Codes.FirstOrDefault()?.Code;
        }
        else if (!string.IsNullOrWhiteSpace(Code))
        {
            _hasCode = true;
            _activeCode = Code;
        }
    }

    public void OnShowCode()
    {
        ShowCode = !ShowCode;
    }

    public void SetActiveCode(string value)
    {
        _activeCode = value;
    }

    private string GetActiveCode(string value)
    {
        return value == _activeCode
            ? "file-button active"
            : "file-button";
    }

    private async Task CopyTextToClipboard()
    {
        var code = Snippets.GetCode(Code);
        code ??= await DocsJsApiService.GetInnerTextByIdAsync(_snippetId);
        await JsApiService.CopyToClipboardAsync(code ?? $"Snippet '{Code}' not found!");
        SnackbarService.Add("Copied to clipboard");
    }

    private RenderFragment CodeComponent(string code) => builder =>
    {
        try
        {
            var key = typeof(SectionContent).Assembly.GetManifestResourceNames().FirstOrDefault(x => x.Contains($".{code}Code.html"));
            using (var stream = typeof(SectionContent).Assembly.GetManifestResourceStream(key))
            using (var reader = new StreamReader(stream))
            {
                var read = reader.ReadToEnd();

                // Ensure the code uses spaces for indentation regardless of the formatting within the source code.
                read = read.Replace("\t", "    ");

                if (!string.IsNullOrEmpty(HighLight))
                {
                    if (HighLight.Contains(','))
                    {
                        var highlights = HighLight.Split(",");

                        foreach (var value in highlights)
                        {
                            read = Regex.Replace(read, $"{value}(?=\\s|\")", $"<mark>$&</mark>");
                        }
                    }
                    else
                    {
                        read = Regex.Replace(read, $"{HighLight}(?=\\s|\")", $"<mark>$&</mark>");
                    }
                }

                builder.AddMarkupContent(0, read);
            }
        }
        catch (Exception)
        {
            // todo: log this
        }
    };

    protected virtual async Task RunOnTryMudBlazorAsync()
    {
        string firstFile;
        if (Codes == null)
        {
            firstFile = Code;
        }
        else
        {
            firstFile = Codes.FirstOrDefault()?.Code ?? Code;
        }

        if (string.IsNullOrWhiteSpace(firstFile))
        {
            return;
        }

        // We use a separator that won't be in code so we can send 2 files later
        var codeFiles = "__Main.razor" + (char)31 + Snippets.GetCode(firstFile);

        // Add dialogs for dialog examples
        if (firstFile.StartsWith("Dialog"))
        {
            var regex = ShowDialogRegularExpression();
            var dialogCodeName = regex.Match(codeFiles).Groups["dialogname"].Value;
            if (dialogCodeName != string.Empty)
            {
                var dialogCodeFile = dialogCodeName + ".razor" + (char)31 + Snippets.GetCode(dialogCodeName);
                codeFiles = codeFiles + (char)31 + dialogCodeFile;
            }
        }

        // Data models
        if (codeFiles.Contains("MudBlazor.Examples.Data.Models"))
        {
            if (ElementRegularExpression().IsMatch(codeFiles))
            {
                var elementCodeFile = "Element.cs" + (char)31 + Snippets.GetCode("Element");
                codeFiles = codeFiles + (char)31 + elementCodeFile;
            }

            if (ServerRegularExpression().IsMatch(codeFiles))
            {
                var serverCodeFile = "Server.cs" + (char)31 + Snippets.GetCode("Server");
                codeFiles = codeFiles + (char)31 + serverCodeFile;
            }

            if (CompanyRegularExpression().IsMatch(codeFiles))
            {
                var companyCodeFile = "Company.cs" + (char)31 + Snippets.GetCode("Company");
                codeFiles = codeFiles + (char)31 + companyCodeFile;
            }
        }

        var codeFileEncoded = codeFiles.ToCompressedEncodedUrl();
        // var tryMudBlazorLocation = "https://localhost:5001/";
        const string TryMudBlazorLocation = "https://try.mudblazor.com/";
        var url = $"{TryMudBlazorLocation}snippet/{codeFileEncoded}";
        await JsApiService.OpenInNewTabAsync(url);
    }

    [GeneratedRegex(@"Show(?:Async)?<(?<dialogname>Dialog.*?_Dialog)>")]
    private static partial Regex ShowDialogRegularExpression();

    [GeneratedRegex(@"\bElement\b")]
    private static partial Regex ElementRegularExpression();

    [GeneratedRegex(@"\bServer\b")]
    private static partial Regex ServerRegularExpression();

    [GeneratedRegex(@"\bCompany\b")]
    private static partial Regex CompanyRegularExpression();
}
