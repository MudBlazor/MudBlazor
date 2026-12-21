// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections.Immutable;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using MudBlazor.Analyzers.TestComponents;
using MudBlazor.UnitTests.Analyzers.Internal;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Analyzers;

extern alias MudBlazorAnalyzer;

#nullable enable
[TestFixture]
public class MudItemTextWithoutValueAnalyzerTests
{
    private const string FixtureClassName = "MudBlazor.Analyzers.TestComponents.ItemTextWithoutValue";
    private const string GenericWrapperClassName = "MudBlazor.Analyzers.TestComponents.GenericSelectableItemWrapper<TItem>";

    private static IReadOnlyList<Diagnostic> AllDiagnostics { get; set; } = null!;
    private static IReadOnlyList<Diagnostic> FixtureDiagnostics { get; set; } = null!;

    [OneTimeSetUp]
    public static async Task OneTimeSetup()
    {
        using var projectCompilation = await ProjectCompilation.CreateAsync(Util.ProjectPath());

        var analyzer = new MudBlazorAnalyzer::MudBlazor.Analyzers.MudItemTextWithoutValueAnalyzer();
        var options = TestAnalyzerOptions.Create(
            MudBlazorAnalyzer::MudBlazor.Analyzers.AllowedAttributePattern.LowerCase,
            projectCompilation.AdditionalTexts);

        var diagnostics = await projectCompilation.GetDiagnosticsAsync(
            ImmutableArray.Create<DiagnosticAnalyzer>(analyzer),
            options);

        AllDiagnostics =
        [
            .. diagnostics.Where(d =>
                d.Id == MudBlazorAnalyzer::MudBlazor.Analyzers.MudItemTextWithoutValueAnalyzer.DiagnosticId)
        ];

        FixtureDiagnostics =
        [
            .. AllDiagnostics.Where(d =>
                d.Properties.TryGetValue(MudBlazorAnalyzer::MudBlazor.Analyzers.MudItemTextWithoutValueAnalyzer.ClassNamePropertyKey, out var name)
                && string.Equals(name, FixtureClassName, StringComparison.Ordinal))
        ];
    }

    [Test]
    public void ReportsExactSelectableItemUsages_AndIgnoresDisplayOnlyAndValidPatterns()
    {
        var expected = new (string Component, string TypeArg)[]
        {
            ("MudListItem", "int"),
            ("MudListItem", "int"),
            ("MudListItem", "int"),
            ("MudListItem", "int"),
            ("MudListItem", "int"),
            ("MudListItem", "int"),
            ("MudListItem", "int"),
            ("MudListItem", "int"),
            ("MudListItem", "object"),
            ("MudChip", "Color"),
            ("MudChip", "Color"),
            ("MudToggleItem", "int"),
            ("MudToggleItem", "string"),
            ("MudToggleItem", "string?"),
            ("MudToggleItem", "object?"),
            ("MudTreeViewItem", "int"),
            ("MudTreeViewItem", "int"),
            ("MudTreeViewItem", "int"),
        };

        var actual = FixtureDiagnostics
            .Select(d =>
            {
                var lineSpan = d.Location.GetMappedLineSpan();
                Path.GetFileName(lineSpan.Path).Should().Be("ItemTextWithoutValue.razor");
                return (
                    Component: d.Properties[MudBlazorAnalyzer::MudBlazor.Analyzers.MudItemTextWithoutValueAnalyzer.ComponentNamePropertyKey]!,
                    TypeArg: d.Properties[MudBlazorAnalyzer::MudBlazor.Analyzers.MudItemTextWithoutValueAnalyzer.TypeArgumentPropertyKey]!);
            })
            .ToList();

        actual.Should().BeEquivalentTo(expected);
        FixtureDiagnostics.Select(d => d.AdditionalLocations[0].GetLineSpan()).Should().OnlyHaveUniqueItems(
            "each offending item invocation should report at most one MUD0004 diagnostic");
    }

    [Test]
    public void ReportsDynamicTextLocationsOnExactRazorLines()
    {
        var lines = FixtureDiagnostics
            .Select(d => d.Location.GetMappedLineSpan().StartLinePosition.Line + 1)
            .ToList();

        lines.Should().Contain(12, "foreach item with @label should map to its exact Razor line");
        lines.Should().Contain(48, "ItemTemplate item with @context.Text should map to its exact Razor line");
    }

    [Test]
    public void ReportsSelectableItemsInGenericWrapperComponent()
    {
        var wrapperDiagnostics = AllDiagnostics
            .Where(d =>
                d.Properties.TryGetValue(MudBlazorAnalyzer::MudBlazor.Analyzers.MudItemTextWithoutValueAnalyzer.ClassNamePropertyKey, out var name)
                && string.Equals(name, GenericWrapperClassName, StringComparison.Ordinal))
            .ToList();

        wrapperDiagnostics.Should().HaveCount(2);
        var entries = wrapperDiagnostics
            .Select(d => (
                File: Path.GetFileName(d.Location.GetMappedLineSpan().Path),
                Component: d.Properties[MudBlazorAnalyzer::MudBlazor.Analyzers.MudItemTextWithoutValueAnalyzer.ComponentNamePropertyKey]!,
                TypeArg: d.Properties[MudBlazorAnalyzer::MudBlazor.Analyzers.MudItemTextWithoutValueAnalyzer.TypeArgumentPropertyKey]!))
            .ToList();

        entries.Should().BeEquivalentTo(new[]
        {
            ("GenericSelectableItemWrapper.razor", "MudListItem", "TItem"),
            ("GenericSelectableItemWrapper.razor", "MudToggleItem", "TItem")
        });
    }

    [Test]
    public void ToggleItemDiagnosticsExplainNoStringFallback()
    {
        var toggleDiagnostics = FixtureDiagnostics
            .Where(d => d.Properties[MudBlazorAnalyzer::MudBlazor.Analyzers.MudItemTextWithoutValueAnalyzer.ComponentNamePropertyKey] == "MudToggleItem")
            .ToList();

        toggleDiagnostics.Should().HaveCount(4);
        foreach (var diagnostic in toggleDiagnostics)
        {
            diagnostic.DefaultSeverity.Should().Be(DiagnosticSeverity.Warning);
            diagnostic.GetMessage().Should().Contain("does not fall back to 'Text'");
        }

        var nonToggleDiagnostics = FixtureDiagnostics
            .Where(d => d.Properties[MudBlazorAnalyzer::MudBlazor.Analyzers.MudItemTextWithoutValueAnalyzer.ComponentNamePropertyKey] != "MudToggleItem")
            .ToList();

        nonToggleDiagnostics.Should().HaveCount(14);
        foreach (var diagnostic in nonToggleDiagnostics)
        {
            diagnostic.DefaultSeverity.Should().Be(DiagnosticSeverity.Warning);
            diagnostic.GetMessage().Should().Contain("when 'T' is 'string'");
        }
    }

    [Test]
    public async Task ReportsNullableStringToggleItem_AndIgnoresNullableStringListItem()
    {
        const string source = """
            #nullable enable
            using Microsoft.AspNetCore.Components;
            using Microsoft.AspNetCore.Components.Rendering;
            using MudBlazor;

            namespace Consumer
            {
                public class NullableStringHost : ComponentBase
                {
                    protected override void BuildRenderTree(RenderTreeBuilder __builder)
                    {
                        __builder.OpenComponent<MudList<string?>>(0);
                        __builder.AddComponentParameter(1, "SelectedValue", (string?)null);
                        __builder.AddAttribute(2, "ChildContent", (RenderFragment)((RenderTreeBuilder __builder2) =>
                        {
                            __builder2.OpenComponent<MudListItem<string?>>(3);
                            __builder2.AddComponentParameter(4, "Text", "Nullable String List Item");
                            __builder2.CloseComponent();
                        }));
                        __builder.CloseComponent();

                        __builder.OpenComponent<MudToggleGroup<string?>>(5);
                        __builder.AddComponentParameter(6, "Value", (string?)null);
                        __builder.AddAttribute(7, "ChildContent", (RenderFragment)((RenderTreeBuilder __builder3) =>
                        {
                            __builder3.OpenComponent<MudToggleItem<string?>>(8);
                            __builder3.AddComponentParameter(9, "Text", "Nullable String Toggle Item");
                            __builder3.CloseComponent();
                        }));
                        __builder.CloseComponent();
                    }
                }
            }
            """;

        var compilation = AnalyzerCompilationFactory.CreateCompilation(source, "NullableStringHost.razor.g.cs");
        compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();

        var analyzer = new MudBlazorAnalyzer::MudBlazor.Analyzers.MudItemTextWithoutValueAnalyzer();
        var options = TestAnalyzerOptions.Create(MudBlazorAnalyzer::MudBlazor.Analyzers.AllowedAttributePattern.LowerCase, []);
        var diagnostics = await compilation.WithAnalyzers([analyzer], options).GetAnalyzerDiagnosticsAsync(CancellationToken.None);

        var mud0004 = diagnostics
            .Where(d => d.Id == MudBlazorAnalyzer::MudBlazor.Analyzers.MudItemTextWithoutValueAnalyzer.DiagnosticId)
            .ToList();

        mud0004.Should().ContainSingle("MudListItem<string?> falls back to Text, while MudToggleItem<string?> does not");
        mud0004[0].Properties[MudBlazorAnalyzer::MudBlazor.Analyzers.MudItemTextWithoutValueAnalyzer.ComponentNamePropertyKey].Should().Be("MudToggleItem");
        mud0004[0].Properties[MudBlazorAnalyzer::MudBlazor.Analyzers.MudItemTextWithoutValueAnalyzer.TypeArgumentPropertyKey].Should().Be("string?");
    }
}
