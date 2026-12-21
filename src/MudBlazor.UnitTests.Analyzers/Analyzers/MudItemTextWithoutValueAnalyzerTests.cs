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
    private const string SuppressionFixtureClassName = "MudBlazor.Analyzers.TestComponents.ItemTextWithoutValueSuppression";

    private static Compilation Compilation { get; set; } = null!;
    private static AnalyzerOptions Options { get; set; } = null!;
    private static IReadOnlyList<Diagnostic> AllDiagnostics { get; set; } = null!;
    private static IReadOnlyList<Diagnostic> FixtureDiagnostics { get; set; } = null!;

    [OneTimeSetUp]
    public static async Task OneTimeSetup()
    {
        using var projectCompilation = await ProjectCompilation.CreateAsync(Util.ProjectPath());
        Compilation = projectCompilation.Compilation;

        var analyzer = new MudBlazorAnalyzer::MudBlazor.Analyzers.MudItemTextWithoutValueAnalyzer();
        Options = TestAnalyzerOptions.Create(
            MudBlazorAnalyzer::MudBlazor.Analyzers.AllowedAttributePattern.LowerCase,
            projectCompilation.AdditionalTexts);

        var diagnostics = await projectCompilation.GetDiagnosticsAsync(
            ImmutableArray.Create<DiagnosticAnalyzer>(analyzer),
            Options);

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
                d.Location.IsInSource.Should().BeTrue("source locations are required for pragma suppression and compiler deduplication");
                return (
                    Component: d.Properties[MudBlazorAnalyzer::MudBlazor.Analyzers.MudItemTextWithoutValueAnalyzer.ComponentNamePropertyKey]!,
                    TypeArg: d.Properties[MudBlazorAnalyzer::MudBlazor.Analyzers.MudItemTextWithoutValueAnalyzer.TypeArgumentPropertyKey]!);
            })
            .ToList();

        actual.Should().BeEquivalentTo(expected);
        FixtureDiagnostics.Select(d => d.Location).Should().OnlyHaveUniqueItems(
            "each offending item invocation must have a distinct primary diagnostic location so the compiler does not deduplicate literal-only items");
        FixtureDiagnostics.Select(d => d.AdditionalLocations[0].GetLineSpan()).Should().OnlyHaveUniqueItems(
            "each offending item invocation should report at most one MUD0004 diagnostic");
    }

    [Test]
    public void ReportsDynamicTextLocationsOnExactRazorLines()
    {
        var mappedRazorLines = FixtureDiagnostics
            .Select(d => d.Location.GetMappedLineSpan())
            .Where(span => string.Equals(Path.GetFileName(span.Path), "ItemTextWithoutValue.razor", StringComparison.Ordinal))
            .Select(span => span.StartLinePosition.Line + 1)
            .ToList();

        mappedRazorLines.Should().Contain(12, "foreach item with @label should map to its exact Razor line");
        mappedRazorLines.Should().Contain(48, "ItemTemplate item with @context.Text should map to its exact Razor line");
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
        wrapperDiagnostics.Select(d => d.Location).Should().OnlyHaveUniqueItems();
        var entries = wrapperDiagnostics
            .Select(d => (
                IsInSource: d.Location.IsInSource,
                Component: d.Properties[MudBlazorAnalyzer::MudBlazor.Analyzers.MudItemTextWithoutValueAnalyzer.ComponentNamePropertyKey]!,
                TypeArg: d.Properties[MudBlazorAnalyzer::MudBlazor.Analyzers.MudItemTextWithoutValueAnalyzer.TypeArgumentPropertyKey]!))
            .ToList();

        entries.Should().BeEquivalentTo(new[]
        {
            (true, "MudListItem", "TItem"),
            (true, "MudToggleItem", "TItem")
        });
    }

    [Test]
    public async Task SupportsPragmaSuppressionAndDistinctLiteralOnlyDiagnostics()
    {
        var activeInDefaultRun = AllDiagnostics
            .Where(d =>
                d.Properties.TryGetValue(MudBlazorAnalyzer::MudBlazor.Analyzers.MudItemTextWithoutValueAnalyzer.ClassNamePropertyKey, out var name)
                && string.Equals(name, SuppressionFixtureClassName, StringComparison.Ordinal))
            .ToList();

        activeInDefaultRun.Should().HaveCount(4, "items inside #pragma warning disable MUD0004 should be suppressed while the 3 literal-only and 1 dynamic items after restore remain active");
        activeInDefaultRun.Select(d => d.Location).Should().OnlyHaveUniqueItems("consecutive literal-only items must not collapse to a single location");

        var mappedActive = activeInDefaultRun
            .Where(d => string.Equals(Path.GetFileName(d.Location.GetMappedLineSpan().Path), "ItemTextWithoutValueSuppression.razor", StringComparison.Ordinal))
            .ToList();
        mappedActive.Should().Contain(d => d.Location.GetMappedLineSpan().StartLinePosition.Line + 1 == 16);

        var analyzer = new MudBlazorAnalyzer::MudBlazor.Analyzers.MudItemTextWithoutValueAnalyzer();
        var reportSuppressedOptions = new CompilationWithAnalyzersOptions(
            Options,
            onAnalyzerException: null,
            concurrentAnalysis: true,
            logAnalyzerExecutionTime: false,
            reportSuppressedDiagnostics: true);

        var withSuppressed = await Compilation
            .WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(analyzer), reportSuppressedOptions)
            .GetAnalyzerDiagnosticsAsync(CancellationToken.None);

        var suppressionFixtureAll = withSuppressed
            .Where(d =>
                d.Id == MudBlazorAnalyzer::MudBlazor.Analyzers.MudItemTextWithoutValueAnalyzer.DiagnosticId
                && d.Properties.TryGetValue(MudBlazorAnalyzer::MudBlazor.Analyzers.MudItemTextWithoutValueAnalyzer.ClassNamePropertyKey, out var name)
                && string.Equals(name, SuppressionFixtureClassName, StringComparison.Ordinal))
            .ToList();

        suppressionFixtureAll.Should().HaveCount(6);
        suppressionFixtureAll.Where(d => d.IsSuppressed).Should().HaveCount(2, "both literal-only and dynamic items inside #pragma warning disable should be marked suppressed");
    }

    [Test]
    public void SupportsCompilationLevelSuppression()
    {
        var suppressedOptions = Compilation.Options.WithSpecificDiagnosticOptions(
            Compilation.Options.SpecificDiagnosticOptions.SetItem(
                MudBlazorAnalyzer::MudBlazor.Analyzers.MudItemTextWithoutValueAnalyzer.DiagnosticId,
                ReportDiagnostic.Suppress));

        var suppressedCompilation = Compilation.WithOptions(suppressedOptions);
        var effective = CompilationWithAnalyzers.GetEffectiveDiagnostics(AllDiagnostics, suppressedCompilation);

        effective.Should().BeEmpty();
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
