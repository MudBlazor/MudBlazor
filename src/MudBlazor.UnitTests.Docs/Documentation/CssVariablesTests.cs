// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Text.RegularExpressions;
using AwesomeAssertions;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor.Docs.Components;
using MudBlazor.Docs.Models;
using NUnit.Framework;
using CssVariablesGenerator = MudBlazor.Docs.Compiler.CssVariables;
using Paths = MudBlazor.Docs.Compiler.Paths;

namespace MudBlazor.UnitTests.Docs.Documentation;

/// <summary>
/// Tests for the CSS variable list the docs generate from the stylesheet source.
/// </summary>
[TestFixture]
public sealed class CssVariablesTests : BunitTest
{
    /// <summary>
    /// The generated list holds every variable the theme defaults partial declares, with the same values and order.
    /// </summary>
    [Test]
    public void Groups_HoldEveryThemeDefault()
    {
        const string Source = "core/_theme-defaults.scss";
        var scss = File.ReadAllText(Path.Join(Paths.StylesDirPath, Source));
        var declared = Regex.Matches(scss, @"^\s*(--[\w-]+):\s*(.*?);\s*$", RegexOptions.Multiline)
            .Select(match => $"{match.Groups[1].Value}: {match.Groups[2].Value}")
            .ToArray();

        var listed = CssVariables.Groups
            .Where(group => group.Source == Source)
            .SelectMany(group => group.Variables)
            .Select(variable => $"{variable.Name}: {variable.Value}")
            .ToArray();

        declared.Should().NotBeEmpty();
        listed.Should().Equal(declared);
        CssVariables.Groups.Where(group => group.Source == Source).Select(group => group.Name)
            .Should().StartWith(["Palette", "Ripple", "Elevation", "Layout", "Typography", "Z-index"]);
    }

    /// <summary>
    /// The generated list is what the generator produces from the stylesheet source now, and no variable is listed twice.
    /// </summary>
    [Test]
    public void Groups_MatchStylesheetSource()
    {
        var parsed = CssVariablesGenerator.ParseDirectory(Paths.StylesDirPath);

        CssVariables.Groups.SelectMany(group => group.Variables.Select(variable => (group.Name, group.Source, Variable: variable.Name, variable.Value, variable.Note)))
            .Should().Equal(parsed.SelectMany(group => group.Variables.Select(variable => (group.Name, group.Source, Variable: variable.Name, variable.Value, variable.Note))));
        CssVariables.Groups.SelectMany(group => group.Variables).Select(variable => variable.Name).Should().OnlyHaveUniqueItems();
    }

    /// <summary>
    /// Comment headings start groups, a block without headings is named after its file, and other comments become notes.
    /// </summary>
    [Test]
    public void Parse_GroupsByHeadingOrFileName()
    {
        const string Scss = """
            // A comment about the file.
            :where(:root) {
              // Palette
              --mud-palette-primary: rgba(89,74,226,1);
              --mud-elevation-1: 0px 2px 1px -1px rgba(0,0,0,0.2),0px 1px 1px 0px rgba(0,0,0,0.14);

              // Layout
              // Rounds the corners of most components.
              --mud-default-borderradius: 4px; // Also read by the shape tokens.
            }

            .mud-button {
              --mud-ripple-color: red;
            }

            :where(:root, :host) {
              --mud-motion-duration-short1: 50ms;

              // The curve most transitions use.
              --mud-motion-easing-standard: cubic-bezier(0.4, 0, 0.2, 1);
            }
            """;

        var groups = CssVariablesGenerator.Parse(Scss, "core/_motion-tokens.scss");

        groups.Select(group => group.Name).Should().Equal("Palette", "Layout", "Motion tokens");
        groups.Should().OnlyContain(group => group.Source == "core/_motion-tokens.scss");
        groups[0].Variables.Select(variable => (variable.Name, variable.Value, variable.Note)).Should().Equal(
            ("--mud-palette-primary", "rgba(89,74,226,1)", null),
            ("--mud-elevation-1", "0px 2px 1px -1px rgba(0,0,0,0.2),0px 1px 1px 0px rgba(0,0,0,0.14)", null));
        groups[1].Variables.Select(variable => (variable.Name, variable.Value, variable.Note)).Should().Equal(
            ("--mud-default-borderradius", "4px", "Rounds the corners of most components. Also read by the shape tokens."));
        groups[2].Variables.Select(variable => (variable.Name, variable.Value, variable.Note)).Should().Equal(
            ("--mud-motion-duration-short1", "50ms", null),
            ("--mud-motion-easing-standard", "cubic-bezier(0.4, 0, 0.2, 1)", "The curve most transitions use."));
    }

    /// <summary>
    /// A value the generator can't show literally fails the build instead of leaving the list wrong.
    /// </summary>
    [TestCase("--mud-size: $size;")]
    [TestCase("--mud-size: #{$size};")]
    [TestCase("--mud-shadow: 0 0 1px red,")]
    [TestCase(".nested { color: red; }")]
    public void Parse_RejectsWhatItCannotList(string line)
    {
        var parse = () => CssVariablesGenerator.Parse($":where(:root) {{\n  {line}\n}}\n", "core/_tokens.scss");

        parse.Should().Throw<InvalidDataException>().WithMessage("core/_tokens.scss(2):*");
    }

    /// <summary>
    /// Values with quotes and backslashes survive the round trip through generated C#.
    /// </summary>
    [Test]
    public void Generate_EscapesValues()
    {
        var groups = CssVariablesGenerator.Parse(":where(:root) {\n  --mud-font: \"Segoe UI\", '\\201C';\n}\n", "core/_fonts.scss");

        CssVariablesGenerator.Generate(groups).Should().Contain("""new("--mud-font", "\"Segoe UI\", '\\201C'", null),""");
    }

    /// <summary>
    /// The copy button puts a :root rule with every variable and value of its groups on the clipboard, and has an accessible name.
    /// </summary>
    [Test]
    public async Task CopyButton_CopiesRootRule()
    {
        string copied = null;
        var jsApiService = new Mock<IJsApiService>();
        jsApiService.Setup(x => x.CopyToClipboardAsync(It.IsAny<string>()))
            .Callback<string>(text => copied = text)
            .Returns(ValueTask.CompletedTask);
        Context.Services.AddSingleton(jsApiService.Object);
        CssVariableGroup[] groups =
        [
            new("Palette", "core/_theme-defaults.scss", [new("--mud-palette-primary", "rgba(89,74,226,1)", null), new("--mud-palette-white", "#fff", null)]),
            new("Layout", "core/_theme-defaults.scss", [new("--mud-appbar-height", "64px", "A note.")]),
        ];
        var comp = Context.Render<CssVariableCopyButton>(parameters => parameters
            .Add(x => x.Groups, groups)
            .Add(x => x.Text, "Copy")
            .Add(x => x.AriaLabel, "Copy the Palette variables"));

        comp.Find("button").GetAttribute("aria-label").Should().Be("Copy the Palette variables");
        await comp.Find("button").ClickAsync();

        copied.Should().Be(":root {\n  /* Palette */\n  --mud-palette-primary: rgba(89,74,226,1);\n  --mud-palette-white: #fff;\n\n  /* Layout */\n  --mud-appbar-height: 64px;\n}");
    }

    /// <summary>
    /// The table has a caption and column headers, shows each color as text beside a hidden swatch, and adds the note column only when a variable has a note.
    /// </summary>
    [Test]
    public void Table_ShowsHeadersValuesAndSwatches()
    {
        var group = new CssVariableGroup("Palette", "core/_theme-defaults.scss",
        [
            new("--mud-palette-primary", "rgba(89,74,226,1)", null),
            new("--mud-palette-primary-rgb", "89,74,226", null),
        ]);
        var comp = Context.Render<CssVariableTable>(parameters => parameters.Add(x => x.Group, group));

        comp.Find("caption").TextContent.Should().Be("Palette CSS variables and their default values");
        comp.FindAll("thead th").Select(th => (th.TextContent, th.GetAttribute("scope"))).Should().Equal(("Variable", "col"), ("Default", "col"));
        var rows = comp.FindAll("tbody tr");
        rows[0].Children.Select(td => td.TextContent.Trim()).Should().Equal("--mud-palette-primary", "rgba(89,74,226,1)");
        rows[0].QuerySelector(".docs-css-variable-swatch")!.GetAttribute("aria-hidden").Should().Be("true");
        rows[0].QuerySelector(".docs-css-variable-swatch")!.GetAttribute("style").Should().Be("background-color:rgba(89,74,226,1)");
        rows[1].QuerySelector(".docs-css-variable-swatch").Should().BeNull();

        var withNote = Context.Render<CssVariableTable>(parameters => parameters
            .Add(x => x.Group, new CssVariableGroup("Layout", "core/_theme-defaults.scss", [new("--mud-appbar-height", "64px", "The app bar's height.")])));

        withNote.FindAll("thead th").Select(th => th.TextContent).Should().Equal("Variable", "Default", "Note");
        withNote.FindAll("tbody td").Select(td => td.TextContent.Trim()).Should().Equal("--mud-appbar-height", "64px", "The app bar's height.");
    }
}
