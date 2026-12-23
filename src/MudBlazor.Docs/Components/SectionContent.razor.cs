// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using MudBlazor.Docs.Extensions;
using MudBlazor.Docs.Models;
using MudBlazor.Docs.Services;
using MudBlazor.Utilities;

namespace MudBlazor.Docs.Components;

public partial class SectionContent
{
    [Inject] protected IJsApiService JsApiService { get; set; }
    [Inject] protected IDocsJsApiService DocsJsApiService { get; set; }
    [Inject] protected ISnackbar SnackbarService { get; set; }

    protected string Classname =>
        new CssBuilder("docs-section-content")
            .AddClass($"outlined", Outlined && ChildContent != null)
            .AddClass($"darken", DarkenBackground)
            .AddClass("show-code", _hasCode && _showCode)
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
            .Build();

    protected string SourceClassname =>
        new CssBuilder("docs-section-source")
            .AddClass($"outlined", Outlined && ChildContent != null)
            .AddClass("show-code", _hasCode && _showCode)
            .Build();

    private readonly string _snippetId = Identifier.Create();

    /// <summary>
    /// Maximum number of displayed lines for a rendered example to expand its source code by default
    /// when <see cref="ShowCode"/> is not explicitly specified.
    /// </summary>
    internal const int AutoCollapseLineThreshold = 15;

    [Parameter] public string Class { get; set; }
    [Parameter] public bool DarkenBackground { get; set; }
    [Parameter] public bool Outlined { get; set; } = true;
    [Parameter] public bool? ShowCode { get; set; }
    [Parameter] public bool Block { get; set; }
    [Parameter] public bool FullWidth { get; set; }
    [Parameter] public string Code { get; set; }
    [Parameter] public string HighLight { get; set; }
    [Parameter] public IReadOnlyList<CodeFile> Codes { get; set; }
    [Parameter] public RenderFragment ChildContent { get; set; }
    [Parameter] public bool IsApiSection { get; set; }

    private bool _hasCode;
    private bool _showCode;
    private bool _showCodeInitialized;
    private bool? _previousShowCode;
    private bool _hasShownCode;
    private string _activeCode;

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

        if (ShowCode.HasValue)
        {
            if (!_showCodeInitialized || _previousShowCode != ShowCode)
            {
                _showCode = ShowCode.Value;
            }
        }
        else if (!_showCodeInitialized)
        {
            _showCode = ShouldExpandByDefault();
        }

        _previousShowCode = ShowCode;
        _showCodeInitialized = true;
        _hasShownCode |= _hasCode && _showCode;
    }

    private bool ShouldExpandByDefault()
    {
        if (!_hasCode)
        {
            return false;
        }

        if (ChildContent == null)
        {
            return true;
        }

        var snippet = Snippets.GetCode(_activeCode);
        if (snippet == null)
        {
            return true;
        }

        return CountLines(snippet) <= AutoCollapseLineThreshold;
    }

    internal static int CountLines(string code)
    {
        var span = code.AsSpan().Trim();
        if (span.IsEmpty)
        {
            return 0;
        }

        var lines = 1;
        foreach (var ch in span)
        {
            if (ch == '\n')
            {
                lines++;
            }
        }

        return lines;
    }

    public void OnShowCode()
    {
        _showCode = !_showCode;
        // Keep the code in the panel so its collapse transition can finish.
        _hasShownCode |= _showCode;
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

    // Maps each example to its embedded code resource, such as "ButtonFilledExample" to "MudBlazor.Docs.Pages.Components.Button.Code.ButtonFilledExampleCode.html".
    // Listing and searching the assembly's resource names on every render cost each example a scan of several hundred names.
    private static readonly Lazy<Dictionary<string, string>> CodeResourceNames = new(() =>
    {
        const string Suffix = "Code.html";
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var name in typeof(SectionContent).Assembly.GetManifestResourceNames())
        {
            if (!name.EndsWith(Suffix, StringComparison.Ordinal))
            {
                continue;
            }

            var withoutSuffix = name[..^Suffix.Length];
            names.TryAdd(withoutSuffix[(withoutSuffix.LastIndexOf('.') + 1)..], name);
        }

        return names;
    });

    // The highlighted code of the active file, read once instead of on every render.
    private (string Code, string HighLight) _codeHtmlSource;
    private string _codeHtml;

    private RenderFragment CodeComponent(string code) => builder =>
    {
        if (_codeHtml is null || _codeHtmlSource != (code, HighLight))
        {
            _codeHtml = ReadCodeHtml(code);
            _codeHtmlSource = (code, HighLight);
        }

        if (_codeHtml.Length > 0)
        {
            builder.AddMarkupContent(0, _codeHtml);
        }
    };

    private string ReadCodeHtml(string code)
    {
        try
        {
            if (code is null || !CodeResourceNames.Value.TryGetValue(code, out var key))
            {
                return string.Empty;
            }

            using var stream = typeof(SectionContent).Assembly.GetManifestResourceStream(key);
            using var reader = new StreamReader(stream);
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

            return read;
        }
        catch (Exception)
        {
            // todo: log this
            return string.Empty;
        }
    }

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
