using System.IO.Compression;
using System.Text;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor.Docs.Components;
using MudBlazor.Docs.Examples;
using MudBlazor.Docs.Models;
using MudBlazor.Docs.Services;
using MudBlazor.UnitTests.Mocks;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Docs.Components;

[TestFixture]
public class SectionContentTests : BunitTest
{
    /// <summary>
    /// Shell controls (tabs, Run, Show/Hide code, Copy) are disabled during static prerendering while keeping the code panel visible and example previews untouched.
    /// </summary>
    [Test]
    public void Controls_AreDisabled_WhenStaticPrerendering()
    {
        Context.Services.AddSingleton(new Mock<IJsApiService>().Object);
        Context.Services.AddSingleton<IDocsJsApiService, MockDocsJsApiService>();
        Context.SetRendererInfo(new RendererInfo("Static", isInteractive: false));

        var comp = Context.Render<SectionContent>(parameters => parameters
            .Add(x => x.Codes, [new CodeFile("Borders", nameof(BorderStyleExample)), new CodeFile("Buttons", nameof(ButtonFilledExample))])
            .Add(x => x.ShowCode, true)
            .Add(x => x.ChildContent, (RenderFragment)(builder =>
            {
                builder.OpenElement(0, "button");
                builder.AddAttribute(1, "class", "demo-preview-button");
                builder.AddContent(2, "Primary");
                builder.CloseElement();
            })));

        comp.FindAll("button").First(x => x.TextContent.Trim() == "Borders").HasAttribute("disabled").Should().BeTrue();
        comp.FindAll("button").First(x => x.TextContent.Trim() == "Buttons").HasAttribute("disabled").Should().BeTrue();
        comp.FindAll("button").First(x => x.TextContent.Trim() == "Run").HasAttribute("disabled").Should().BeTrue();
        comp.FindAll("button").First(x => x.TextContent.Trim() == "Hide code").HasAttribute("disabled").Should().BeTrue();
        comp.Find("button.copy-code-button").HasAttribute("disabled").Should().BeTrue();
        comp.FindAll("fieldset[disabled]").Should().BeEmpty();
        comp.Find("button.demo-preview-button").HasAttribute("disabled").Should().BeFalse();
        comp.Find(".docs-section-source-container").InnerHtml.Should().NotBeEmpty();
    }
    /// <summary>
    /// The TryMudBlazor snippet of an example using the Company model also carries the model, so the playground can compile it.
    /// </summary>
    [TestCase(nameof(DataGridGroupingMultiLevelExample))]
    [TestCase(nameof(DataGridGroupingCustomizationExample))]
    public async Task RunOnTryMudBlazor_IncludesCompanyModel(string example)
    {
        var url = await RunOnTryMudBlazorAsync(example);
        NUnit.Framework.TestContext.Out.WriteLine($"{example} TryMudBlazor URL length: {url.Length}");

        var files = DecodeSnippetFiles(url);

        files.Keys.Should().BeEquivalentTo("__Main.razor", "Company.cs");
        files["Company.cs"].Should().Contain("namespace MudBlazor.Examples.Data.Models").And.Contain("public class Company");
    }

    /// <summary>
    /// The code panel shows the active file's embedded code with its highlights, and switching files shows the other file.
    /// </summary>
    [Test]
    public async Task CodePanel_ShowsEmbeddedCodeOfActiveFile()
    {
        Context.Services.AddSingleton(new Mock<IJsApiService>().Object);
        Context.Services.AddSingleton<IDocsJsApiService, MockDocsJsApiService>();
        Context.SetRendererInfo(new RendererInfo("WebAssembly", isInteractive: true));
        var comp = Context.Render<SectionContent>(parameters => parameters
            .Add(x => x.Codes, [new CodeFile("Borders", nameof(BorderStyleExample)), new CodeFile("Buttons", nameof(ButtonFilledExample))])
            .Add(x => x.HighLight, "border-solid,border-dashed")
            .Add(x => x.ChildContent, (RenderFragment)(builder => builder.AddContent(0, "Example"))));

        comp.Find(".docs-section-source-container").InnerHtml.Should().Be(ReadCodeBySearchingResources(nameof(BorderStyleExample), "border-solid,border-dashed"));
        comp.Find(".docs-section-source-container").InnerHtml.Should().Contain("<mark>border-dashed</mark>");

        await comp.FindAll("button").First(x => x.TextContent.Trim() == "Buttons").ClickAsync();

        comp.Find(".docs-section-source-container").InnerHtml.Should().Be(ReadCodeBySearchingResources(nameof(ButtonFilledExample), "border-solid,border-dashed"));
    }

    /// <summary>
    /// Reads an example's code the way SectionContent did before it cached the lookup, by searching every resource name.
    /// </summary>
    private static string ReadCodeBySearchingResources(string code, string highLight)
    {
        var assembly = typeof(SectionContent).Assembly;
        var key = assembly.GetManifestResourceNames().First(x => x.Contains($".{code}Code.html"));
        using var reader = new StreamReader(assembly.GetManifestResourceStream(key)!);
        var read = reader.ReadToEnd().Replace("\t", "    ");
        foreach (var value in highLight.Split(","))
        {
            read = System.Text.RegularExpressions.Regex.Replace(read, $"{value}(?=\\s|\")", "<mark>$&</mark>");
        }

        // Compare with the markup as the DOM parses it, which drops the newline after <pre>.
        return new AngleSharp.Html.Parser.HtmlParser().ParseDocument($"<div>{read}</div>").Body!.FirstElementChild!.InnerHtml;
    }

    /// <summary>
    /// Prerendered pages include the source even when the example starts collapsed.
    /// </summary>
    [Test]
    public void CollapsedCodePanel_PrerendersSource()
    {
        Context.Services.AddSingleton(new Mock<IJsApiService>().Object);
        Context.Services.AddSingleton<IDocsJsApiService, MockDocsJsApiService>();
        Context.SetRendererInfo(new RendererInfo("Static", isInteractive: false));
        var comp = Context.Render<SectionContent>(parameters => parameters
            .Add(x => x.Code, nameof(ButtonFilledExample))
            .Add(x => x.ShowCode, false)
            .Add(x => x.ChildContent, (RenderFragment)(builder => builder.AddContent(0, "Example"))));

        comp.Find(".docs-section-source-container").TextContent.Should().Contain("MudButton");
        comp.Find(".docs-section-source").ClassList.Should().NotContain("show-code");
    }

    /// <summary>
    /// Interactive examples defer rendering the source until the reader opens it.
    /// </summary>
    [Test]
    public async Task CollapsedCodePanel_RendersCodeOnFirstOpen()
    {
        Context.Services.AddSingleton(new Mock<IJsApiService>().Object);
        Context.Services.AddSingleton<IDocsJsApiService, MockDocsJsApiService>();
        Context.SetRendererInfo(new RendererInfo("WebAssembly", isInteractive: true));
        var comp = Context.Render<SectionContent>(parameters => parameters
            .Add(x => x.Code, nameof(ButtonFilledExample))
            .Add(x => x.ShowCode, false)
            .Add(x => x.ChildContent, (RenderFragment)(builder => builder.AddContent(0, "Example"))));

        comp.Find(".docs-section-source-container").TextContent.Should().BeEmpty();

        await comp.FindAll("button").Single(x => x.TextContent.Trim() == "Show code").ClickAsync();

        comp.Find(".docs-section-source-container").TextContent.Should().Contain("MudButton");
        comp.Find("[aria-label='Copy code to clipboard']").Should().NotBeNull();
    }

    /// <summary>
    /// Rendered examples longer than <see cref="SectionContent.AutoCollapseLineThreshold"/> lines start collapsed
    /// when <see cref="SectionContent.ShowCode"/> is not set explicitly.
    /// </summary>
    [Test]
    public void LongExample_AutoCollapsesWhenShowCodeOmitted()
    {
        Context.Services.AddSingleton(new Mock<IJsApiService>().Object);
        Context.Services.AddSingleton<IDocsJsApiService, MockDocsJsApiService>();
        Context.SetRendererInfo(new RendererInfo("WebAssembly", isInteractive: true));
        var comp = Context.Render<SectionContent>(parameters => parameters
            .Add(x => x.Code, nameof(DataGridGroupingMultiLevelExample))
            .Add(x => x.ChildContent, (RenderFragment)(builder => builder.AddContent(0, "Example"))));

        comp.Find(".docs-section-source").ClassList.Should().NotContain("show-code");
        comp.Find(".docs-section-source-container").TextContent.Should().BeEmpty();
    }

    /// <summary>
    /// Short rendered examples start expanded when <see cref="SectionContent.ShowCode"/> is not set explicitly.
    /// </summary>
    [Test]
    public void ShortExample_ExpandsByDefaultWhenShowCodeOmitted()
    {
        Context.Services.AddSingleton(new Mock<IJsApiService>().Object);
        Context.Services.AddSingleton<IDocsJsApiService, MockDocsJsApiService>();
        Context.SetRendererInfo(new RendererInfo("WebAssembly", isInteractive: true));
        var comp = Context.Render<SectionContent>(parameters => parameters
            .Add(x => x.Code, nameof(ButtonFilledExample))
            .Add(x => x.ChildContent, (RenderFragment)(builder => builder.AddContent(0, "Example"))));

        comp.Find(".docs-section-source").ClassList.Should().Contain("show-code");
        comp.Find(".docs-section-source-container").TextContent.Should().Contain("MudButton");
    }

    /// <summary>
    /// Setting <see cref="SectionContent.ShowCode"/> explicitly to <c>true</c> overrides auto-collapse on long examples.
    /// </summary>
    [Test]
    public void LongExample_ExplicitShowCodeTrue_StaysExpanded()
    {
        Context.Services.AddSingleton(new Mock<IJsApiService>().Object);
        Context.Services.AddSingleton<IDocsJsApiService, MockDocsJsApiService>();
        Context.SetRendererInfo(new RendererInfo("WebAssembly", isInteractive: true));
        var comp = Context.Render<SectionContent>(parameters => parameters
            .Add(x => x.Code, nameof(DataGridGroupingMultiLevelExample))
            .Add(x => x.ShowCode, true)
            .Add(x => x.ChildContent, (RenderFragment)(builder => builder.AddContent(0, "Example"))));

        comp.Find(".docs-section-source").ClassList.Should().Contain("show-code");
        comp.Find(".docs-section-source-container").TextContent.Should().NotBeEmpty();
    }

    /// <summary>
    /// Code-only snippets without rendered <see cref="SectionContent.ChildContent"/> always start expanded regardless of length.
    /// </summary>
    [Test]
    public void LongCodeOnlySnippet_StaysExpandedWhenShowCodeOmitted()
    {
        Context.Services.AddSingleton(new Mock<IJsApiService>().Object);
        Context.Services.AddSingleton<IDocsJsApiService, MockDocsJsApiService>();
        Context.SetRendererInfo(new RendererInfo("WebAssembly", isInteractive: true));
        var comp = Context.Render<SectionContent>(parameters => parameters
            .Add(x => x.Code, nameof(DataGridGroupingMultiLevelExample)));

        comp.Find(".docs-section-source").ClassList.Should().Contain("show-code");
        comp.Find(".docs-section-source-container").TextContent.Should().NotBeEmpty();
    }

    private async Task<string> RunOnTryMudBlazorAsync(string code)
    {
        string url = null;
        var jsApiService = new Mock<IJsApiService>();
        jsApiService.Setup(x => x.OpenInNewTabAsync(It.IsAny<string>()))
            .Callback<string>(x => url = x)
            .Returns(ValueTask.CompletedTask);
        Context.Services.AddSingleton(jsApiService.Object);
        Context.Services.AddSingleton<IDocsJsApiService, MockDocsJsApiService>();
        Context.SetRendererInfo(new RendererInfo("WebAssembly", isInteractive: true));

        var comp = Context.Render<SectionContent>(parameters => parameters
            .Add(x => x.Code, code)
            .Add(x => x.ChildContent, (RenderFragment)(builder => builder.AddContent(0, "Example"))));
        await comp.FindAll("button").First(x => x.TextContent.Trim() == "Run").ClickAsync();

        url.Should().StartWith("https://try.mudblazor.com/snippet/");
        return url;
    }

    private static Dictionary<string, string> DecodeSnippetFiles(string url)
    {
        var bytes = WebEncoders.Base64UrlDecode(url[(url.LastIndexOf('/') + 1)..]);
        using var compressed = new MemoryStream(bytes);
        using var decompressor = new DeflateStream(compressed, CompressionMode.Decompress);
        using var reader = new StreamReader(decompressor, Encoding.UTF8);
        var parts = reader.ReadToEnd().Split((char)31);

        return Enumerable.Range(0, parts.Length / 2).ToDictionary(i => parts[i * 2], i => parts[(i * 2) + 1]);
    }
}
