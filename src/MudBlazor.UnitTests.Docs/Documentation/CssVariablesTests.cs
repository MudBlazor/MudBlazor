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
public sealed partial class CssVariablesTests : BunitTest
{
    /// <summary>
    /// The generated list holds every variable the theme defaults partial declares, with the same values and order.
    /// </summary>
    [Test]
    public void Groups_HoldEveryThemeDefault()
    {
        var declared = ScanDeclarations(File.ReadAllText(Path.Join(Paths.StylesDirPath, CssVariables.ThemeDefaultsSource)))
            .Select(declaration => $"{declaration.Name}: {declaration.Value}")
            .ToArray();

        var listed = CssVariables.Groups
            .SelectMany(group => group.Variables)
            .Where(variable => variable.IsSetByTheme)
            .Select(variable => $"{variable.Name}: {variable.Value}")
            .ToArray();

        declared.Should().NotBeEmpty();
        listed.Should().Equal(declared);
    }

    /// <summary>
    /// Every literal declaration in a :where(:root) block of any partial is listed with a value it is declared with, found by a scan that doesn't use the generator's parser.
    /// </summary>
    [Test]
    public void Groups_ListEveryLiteralDeclaration()
    {
        var declared = Directory.EnumerateFiles(Paths.StylesDirPath, "*.scss", SearchOption.AllDirectories)
            .SelectMany(path => ScanDeclarations(File.ReadAllText(path)))
            .ToLookup(declaration => declaration.Name, declaration => declaration.Value);
        var listed = CssVariables.Groups.SelectMany(group => group.Variables).ToArray();

        listed.Select(variable => variable.Name).Should().OnlyHaveUniqueItems();
        listed.Select(variable => variable.Name).Should().BeEquivalentTo(declared.Select(values => values.Key));
        listed.Should().OnlyContain(variable => declared[variable.Name].Contains(variable.Value));
    }

    /// <summary>
    /// Group names are unique, because they become section ids and table captions, and the groups follow the order the stylesheet loads its partials in.
    /// </summary>
    [Test]
    public void Groups_HaveUniqueNamesInLoadOrder()
    {
        CssVariables.Groups.Select(group => group.Name).Should().OnlyHaveUniqueItems();
        // Add a group here when a partial with a new :where(:root) block is added.
        CssVariables.Groups.Select(group => group.Name)
            .Should().Equal("Palette", "Ripple", "Elevation", "Layout", "Typography", "Z-index", "Native HTML controls");
    }

    /// <summary>
    /// Comment headings start groups, a block without headings is named after its file, and other comments become notes.
    /// </summary>
    [Test]
    public void Parse_GroupsByHeadingOrFileName()
    {
        const string Scss = """
            // A comment about the file that mentions :where(:root) blocks.
            :where(:root) {
              // Palette
              --mud-palette-primary: rgba(89,74,226,1);
              --mud-elevation-1: 0px 2px 1px -1px rgba(0,0,0,0.2),0px 1px 1px 0px rgba(0,0,0,0.14);

              // Layout
              // Rounds the corners of most components.
              --mud-default-borderradius: 4px; // Also read by the shape tokens.

              // Easing

              // The curve most transitions use.
              --mud-motion-easing-standard: cubic-bezier(0.4, 0, 0.2, 1);

              // Dropped


              --mud-motion-easing-linear: linear;
            }

            .mud-button {
              --mud-ripple-color: red;
            }

            :where(:root, :host) {
              --mud-motion-duration-short1: 50ms;

              // Runs after a blank line stay in the group.
              --mud-motion-duration-short2: 100ms;
            }
            """;

        var groups = CssVariablesGenerator.Parse(Scss, "core/_motion-tokens.scss");

        groups.Select(group => group.Name).Should().Equal("Palette", "Layout", "Easing", "Motion tokens");
        groups.SelectMany(group => group.Variables).Should().OnlyContain(variable => variable.Source == "core/_motion-tokens.scss");
        groups[0].Variables.Select(variable => (variable.Name, variable.Value, variable.Note)).Should().Equal(
            ("--mud-palette-primary", "rgba(89,74,226,1)", null),
            ("--mud-elevation-1", "0px 2px 1px -1px rgba(0,0,0,0.2),0px 1px 1px 0px rgba(0,0,0,0.14)", null));
        groups[1].Variables.Select(variable => (variable.Name, variable.Value, variable.Note)).Should().Equal(
            ("--mud-default-borderradius", "4px", "Rounds the corners of most components. Also read by the shape tokens."));
        groups[2].Variables.Select(variable => (variable.Name, variable.Value, variable.Note)).Should().Equal(
            ("--mud-motion-easing-standard", "cubic-bezier(0.4, 0, 0.2, 1)", "The curve most transitions use."),
            ("--mud-motion-easing-linear", "linear", null));
        groups[3].Variables.Select(variable => (variable.Name, variable.Value, variable.Note)).Should().Equal(
            ("--mud-motion-duration-short1", "50ms", null),
            ("--mud-motion-duration-short2", "100ms", "Runs after a blank line stay in the group."));
    }

    /// <summary>
    /// Two blocks without headings in one file share the group named after the file.
    /// </summary>
    [Test]
    public void Parse_MergesBlocksOfOneFile()
    {
        var groups = CssVariablesGenerator.Parse(":where(:root) {\n  --mud-a: 1;\n}\n\n:where(:root, :host) {\n  --mud-b: 2;\n}\n", "core/_shape.scss");

        groups.Should().ContainSingle().Which.Name.Should().Be("Shape");
        groups[0].Variables.Select(variable => variable.Name).Should().Equal("--mud-a", "--mud-b");
    }

    /// <summary>
    /// The planned palette partial parses: its literal declarations are listed, and the ones its @each loop emits are skipped with one warning.
    /// </summary>
    [Test]
    public void Parse_SkipsSassDirectives()
    {
        const string Scss = """
            @use '../abstracts/variables' as *;

            // Hover, darken and lighten colors are derived from their base color with relative color syntax unless something sets them.
            // MudThemeProvider emits a darken or lighten color only when the theme sets it explicitly, and never a hover color.
            // :where() has no specificity, so any other declaration of these variables wins whatever the source order.
            // A variable resolves var() on the element that declares it, so a base color overridden below the root does not re-derive there.
            :where(:root, :host) {
              --mud-palette-hover-opacity: 0.06;

              @each $color in $mud-palette-colors {
                // The same HSL lightness shift as MudColor.ColorRgbDarken and ColorRgbLighten.
                // "/ 1" makes the result opaque, as the palette's Darken and Lighten properties are for a translucent base color.
                --mud-palette-#{$color}-darken: hsl(from var(--mud-palette-#{$color}) h s calc(l - 7.5) / 1);
                --mud-palette-#{$color}-lighten: hsl(from var(--mud-palette-#{$color}) h s calc(l + 7.5) / 1);
                --mud-palette-#{$color}-hover: rgb(from var(--mud-palette-#{$color}) r g b / var(--mud-palette-hover-opacity));
              }

              --mud-palette-action-default-hover: rgb(from var(--mud-palette-action-default) r g b / var(--mud-palette-hover-opacity));
            }
            """;
        var warnings = new List<string>();

        var groups = CssVariablesGenerator.Parse(Scss, "core/_palette.scss", @"C:\src\Styles\core\_palette.scss", warnings.Add);

        groups.Should().ContainSingle().Which.Name.Should().Be("Palette");
        groups[0].Variables.Select(variable => (variable.Name, variable.Value)).Should().Equal(
            ("--mud-palette-hover-opacity", "0.06"),
            ("--mud-palette-action-default-hover", "rgb(from var(--mud-palette-action-default) r g b / var(--mud-palette-hover-opacity))"));
        warnings.Should().ContainSingle().Which.Should().StartWith(@"C:\src\Styles\core\_palette.scss(13): warning MUDDOCS001: 3 line(s) ");
    }

    /// <summary>
    /// Across partials, groups come in the entry stylesheet's load order, same-named groups merge, and a variable declared twice keeps its first place with the last value.
    /// </summary>
    [Test]
    public void ParseDirectory_MergesPartialsInLoadOrder()
    {
        var directory = Path.Join(NUnit.Framework.TestContext.CurrentContext.WorkDirectory, $"css-variables-{Guid.NewGuid():N}");
        try
        {
            Directory.CreateDirectory(Path.Join(directory, "core"));
            File.WriteAllText(Path.Join(directory, "MudBlazor.scss"), "@use 'core/_base';\n@use 'core/palette';\n@use 'core/_theme-defaults';\n");
            File.WriteAllText(Path.Join(directory, "core", "_base.scss"), "html {\n  --mud-not-listed: 1;\n}\n");
            File.WriteAllText(Path.Join(directory, "core", "_palette.scss"), ":where(:root, :host) {\n  --mud-palette-hover-opacity: 0.06;\n  --mud-palette-action-default-hover: derived;\n}\n");
            File.WriteAllText(Path.Join(directory, "core", "_theme-defaults.scss"), ":where(:root) {\n  // Palette\n  --mud-palette-black: #000;\n  --mud-palette-action-default-hover: rgba(0,0,0,0.06);\n\n  // Layout\n  --mud-appbar-height: 64px;\n}\n");
            File.WriteAllText(Path.Join(directory, "core", "_a-unreferenced.scss"), ":where(:root) {\n  --mud-extra: 1;\n}\n");

            var groups = CssVariablesGenerator.ParseDirectory(directory);

            groups.Select(group => group.Name).Should().Equal("Palette", "Layout", "A unreferenced");
            groups[0].Variables.Select(variable => (variable.Name, variable.Value, variable.Source)).Should().Equal(
                ("--mud-palette-hover-opacity", "0.06", "core/_palette.scss"),
                ("--mud-palette-action-default-hover", "rgba(0,0,0,0.06)", "core/_theme-defaults.scss"),
                ("--mud-palette-black", "#000", "core/_theme-defaults.scss"));
            groups[2].Variables.Select(variable => variable.Source).Should().Equal("core/_a-unreferenced.scss");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// A literal line the generator can't list fails the build with the file and line, instead of leaving the list wrong.
    /// </summary>
    [TestCase("--mud-shadow: 0 0 1px red,")]
    [TestCase("color: red;")]
    [TestCase(".nested { color: red; }")]
    public void Parse_RejectsWhatItCannotList(string line)
    {
        var parse = () => CssVariablesGenerator.Parse($":where(:root) {{\n  {line}\n}}\n", "core/_tokens.scss");

        parse.Should().Throw<InvalidDataException>().WithMessage("core/_tokens.scss(2): error MUDDOCS002: *");
    }

    /// <summary>
    /// A :where(:root block in a shape the generator doesn't read fails the build, instead of leaving its variables out.
    /// </summary>
    [TestCase("  :where(:root) {")]
    [TestCase(":where(:root) { --mud-a: 1; }")]
    [TestCase(":host, :where(:root) {")]
    [TestCase(":where(:root .mud-button) {")]
    [TestCase(":where(:root[dir=rtl]) {")]
    public void Parse_RejectsUnsupportedBlockShape(string line)
    {
        var parse = () => CssVariablesGenerator.Parse($"// Tokens.\n{line}\n", "core/_tokens.scss");

        parse.Should().Throw<InvalidDataException>().WithMessage("core/_tokens.scss(2): error MUDDOCS002: *");
    }

    /// <summary>
    /// Values with quotes and backslashes survive the round trip through generated C#.
    /// </summary>
    [Test]
    public void Generate_EscapesValues()
    {
        var groups = CssVariablesGenerator.Parse(":where(:root) {\n  --mud-font: \"Segoe UI\", '\\201C';\n}\n", "core/_fonts.scss");

        CssVariablesGenerator.Generate(groups).Should().Contain("""new("--mud-font", "\"Segoe UI\", '\\201C'", null, "core/_fonts.scss"),""");
    }

    /// <summary>
    /// The table has a caption and column headers, shows each color as text beside a hidden swatch, keeps names and values left-to-right, and adds the note column only when a variable has a note.
    /// </summary>
    [Test]
    public void Table_ShowsHeadersValuesAndSwatches()
    {
        var group = new CssVariableGroup("Palette",
        [
            new("--mud-palette-primary", "rgba(89,74,226,1)", null, CssVariables.ThemeDefaultsSource),
            new("--mud-palette-primary-rgb", "89,74,226", null, CssVariables.ThemeDefaultsSource),
        ]);
        var comp = Context.Render<CssVariableTable>(parameters => parameters.Add(x => x.Group, group));

        comp.Find("caption").TextContent.Should().Be("Palette CSS variables and their default values");
        comp.FindAll("thead th").Select(th => (th.TextContent, th.GetAttribute("scope"))).Should().Equal(("Variable", "col"), ("Default", "col"));
        var rows = comp.FindAll("tbody tr");
        rows[0].Children.Select(td => td.TextContent.Trim()).Should().Equal("--mud-palette-primary", "rgba(89,74,226,1)");
        rows[0].QuerySelectorAll("[dir]").Select(element => (element.TextContent.Trim(), element.GetAttribute("dir")))
            .Should().Equal(("--mud-palette-primary", "ltr"), ("rgba(89,74,226,1)", "ltr"));
        rows[0].QuerySelectorAll(".docs-css-variable-value wbr[aria-hidden=true]").Should().HaveCount(3, "the value can wrap after each comma, and the breaks are not read as spaces");
        rows[0].QuerySelector(".docs-css-variable-swatch")!.GetAttribute("aria-hidden").Should().Be("true");
        rows[0].QuerySelector(".docs-css-variable-swatch > span")!.GetAttribute("style").Should().Be("background-color:rgba(89,74,226,1)");
        rows[1].QuerySelector(".docs-css-variable-swatch").Should().BeNull();

        var withNote = Context.Render<CssVariableTable>(parameters => parameters
            .Add(x => x.Group, new CssVariableGroup("Layout", [new("--mud-appbar-height", "64px", "The app bar's height.", CssVariables.ThemeDefaultsSource)])));

        withNote.FindAll("thead th").Select(th => th.TextContent).Should().Equal("Variable", "Default", "Note");
        withNote.FindAll("tbody td").Select(td => td.TextContent.Trim()).Should().Equal("--mud-appbar-height", "64px", "The app bar's height.");
    }

    /// <summary>
    /// Each row's button is named after its variable and copies that variable's name.
    /// </summary>
    [Test]
    public async Task Table_CopiesVariableName()
    {
        var copied = new List<string>();
        var jsApiService = new Mock<IJsApiService>();
        jsApiService.Setup(x => x.CopyToClipboardAsync(It.IsAny<string>()))
            .Callback<string>(copied.Add)
            .Returns(ValueTask.CompletedTask);
        Context.Services.AddSingleton(jsApiService.Object);
        var group = new CssVariableGroup("Layout",
        [
            new("--mud-appbar-height", "64px", null, CssVariables.ThemeDefaultsSource),
            new("--mud-drawer-width-left", "240px", null, CssVariables.ThemeDefaultsSource),
        ]);
        var comp = Context.Render<CssVariableTable>(parameters => parameters.Add(x => x.Group, group));

        comp.FindAll("tbody button").Select(button => button.GetAttribute("aria-label")).Should().Equal("Copy --mud-appbar-height", "Copy --mud-drawer-width-left");
        await comp.Find("button[aria-label='Copy --mud-drawer-width-left']").ClickAsync();

        copied.Should().Equal("--mud-drawer-width-left");
    }

    /// <summary>
    /// Finds the literal custom property declarations one level inside the :where(:root blocks of a partial, without the generator's parser.
    /// </summary>
    private static List<(string Name, string Value)> ScanDeclarations(string scss)
    {
        var declarations = new List<(string Name, string Value)>();
        var inBlock = false;
        foreach (var line in scss.Split('\n').Select(line => line.TrimEnd()))
        {
            if (line.TrimStart().StartsWith("//", StringComparison.Ordinal))
            {
                continue;
            }

            if (line.Contains(":where(:root", StringComparison.Ordinal))
            {
                inBlock = true;
            }
            else if (line == "}")
            {
                inBlock = false;
            }
            else if (inBlock && DeclarationRegularExpression().Match(line) is { Success: true } match && !line.Contains("#{", StringComparison.Ordinal))
            {
                declarations.Add((match.Groups[1].Value, match.Groups[2].Value));
            }
        }

        return declarations;
    }

    [GeneratedRegex(@"^  (--[\w-]+):\s*(.*?);\s*(?://.*)?$")]
    private static partial Regex DeclarationRegularExpression();
}
