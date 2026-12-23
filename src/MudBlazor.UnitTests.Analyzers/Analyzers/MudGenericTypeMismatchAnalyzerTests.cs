// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections.Immutable;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using MudBlazor.Analyzers.TestComponents;
using MudBlazor.UnitTests.Analyzers.Internal;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Analyzers;

extern alias MudBlazorAnalyzer;
using MismatchAnalyzer = MudBlazorAnalyzer::MudBlazor.Analyzers.MudGenericTypeMismatchAnalyzer;

#nullable enable
[TestFixture]
public class MudGenericTypeMismatchAnalyzerTests
{
    private const string FixtureClassName = "MudBlazor.Analyzers.TestComponents.GenericTypeMismatch";
    private const string GenericWrapperClassName = "MudBlazor.Analyzers.TestComponents.GenericSelectWrapper<TItem>";

    private static AnalyzerOptions Options { get; set; } = null!;
    private static Compilation Compilation { get; set; } = null!;
    private static IReadOnlyList<Diagnostic> AllDiagnostics { get; set; } = null!;
    private static IReadOnlyList<Diagnostic> FixtureDiagnostics { get; set; } = null!;

    [OneTimeSetUp]
    public static async Task OneTimeSetup()
    {
        using var projectCompilation = await ProjectCompilation.CreateAsync(Util.ProjectPath());
        Compilation = projectCompilation.Compilation;

        var analyzer = new MismatchAnalyzer();
        Options = TestAnalyzerOptions.Create(
            MudBlazorAnalyzer::MudBlazor.Analyzers.AllowedAttributePattern.LowerCase,
            projectCompilation.AdditionalTexts);

        var diagnostics = await projectCompilation.GetDiagnosticsAsync(
            ImmutableArray.Create<DiagnosticAnalyzer>(analyzer),
            Options);

        diagnostics.Should().NotContain(d => d.Id == "AD0001");
        AllDiagnostics =
        [
            .. diagnostics.Where(d =>
                d.Id == MismatchAnalyzer.DiagnosticId)
        ];

        FixtureDiagnostics =
        [
            .. AllDiagnostics.Where(d =>
                d.Properties.TryGetValue(MismatchAnalyzer.ClassNamePropertyKey, out var name)
                && string.Equals(name, FixtureClassName, StringComparison.Ordinal))
        ];
    }

    [Test]
    public void ReportsParentChildGenericMismatchesAndIgnoresMatches()
    {
        var expected = new (int Line, string Parent, string Child, string ParentType, string ChildType, string ChildIsGeneric)[]
        {
            (5, "MudSelect", "MudSelectItem", "int?", "int", "true"),
            (11, "MudSelect", "MudSelectItem", "int?", "int", "true"),
            (16, "MudSelect", "IntSelectItem", "int?", "int", "false"),
            (25, "MudRadioGroup", "MudRadio", "int?", "int", "true"),
            (33, "MudChipSet", "MudChip", "int?", "int", "true"),
            (39, "MudList", "MudListItem", "string", "int", "true"),
            (51, "MudToggleGroup", "MudToggleItem", "int?", "int", "true"),
            (57, "MudTreeView", "MudTreeViewItem", "int?", "int", "true"),
            (64, "MudDropContainer", "MudDropZone", "string", "int", "true"),
            (72, "MudDataGrid", "TemplateColumn", "RowItem", "OtherRowItem", "true"),
            (106, "MudSelect", "MudSelectItem", "int?", "int", "true"),
            (128, "MudRadioGroup", "MudRadio", "int?", "int", "true")
        };

        var actual = FixtureDiagnostics
            .Select(d =>
            {
                var lineSpan = d.Location.GetMappedLineSpan();
                Path.GetFileName(lineSpan.Path).Should().Be("GenericTypeMismatch.razor", d.GetMessage());
                d.Location.IsInSource.Should().BeTrue();
                d.GetMessage().Should().NotContain("Set T=", "derived non-generic components have no T parameter");
                return (
                    Line: lineSpan.StartLinePosition.Line + 1,
                    Parent: d.Properties[MismatchAnalyzer.ParentComponentPropertyKey]!,
                    Child: d.Properties[MismatchAnalyzer.ChildComponentPropertyKey]!,
                    ParentType: d.Properties[MismatchAnalyzer.ParentTypePropertyKey]!,
                    ChildType: d.Properties[MismatchAnalyzer.ChildTypePropertyKey]!,
                    ChildIsGeneric: d.Properties[MismatchAnalyzer.ChildIsGenericPropertyKey]!);
            })
            .OrderBy(x => x.Line)
            .ToList();

        actual.Should().Equal(expected);
    }

    [Test]
    public void IgnoresUnresolvedGenericWrapperTypeParameters()
    {
        var wrapperDiagnostics = AllDiagnostics
            .Where(d =>
                d.Properties.TryGetValue(MismatchAnalyzer.ClassNamePropertyKey, out var name)
                && string.Equals(name, GenericWrapperClassName, StringComparison.Ordinal))
            .ToList();

        wrapperDiagnostics.Should().BeEmpty();
    }

    [Test]
    public void MapsInferredChildToItsValueExpression()
    {
        var diagnostic = FixtureDiagnostics.Single(d => d.Location.GetMappedLineSpan().StartLinePosition.Line == 10);
        var span = diagnostic.Location.GetMappedLineSpan();
        span.StartLinePosition.Should().Be(new LinePosition(10, 26));
        span.EndLinePosition.Should().Be(new LinePosition(10, 27));
        diagnostic.DefaultSeverity.Should().Be(DiagnosticSeverity.Warning);
        diagnostic.GetMessage().Should().Be("'MudSelectItem' uses 'int', but its enclosing 'MudSelect' uses 'int?'. Use the same type for both components.");
    }

    [Test]
    public async Task ReportsSuppressedMismatchOnlyInsidePragma()
    {
        var options = new CompilationWithAnalyzersOptions(Options, onAnalyzerException: null,
            concurrentAnalysis: true, logAnalyzerExecutionTime: false, reportSuppressedDiagnostics: true);
        var diagnostics = await Compilation.WithAnalyzers([new MismatchAnalyzer()], options)
            .GetAnalyzerDiagnosticsAsync(CancellationToken.None);

        var suppressed = diagnostics.Where(d => d.Id == MismatchAnalyzer.DiagnosticId && d.IsSuppressed).ToList();
        suppressed.Should().ContainSingle();
        var span = suppressed.Single().Location.GetMappedLineSpan();
        Path.GetFileName(span.Path).Should().Be("GenericTypeMismatch.razor");
        (span.StartLinePosition.Line + 1).Should().Be(98);
    }

    [Test]
    public async Task SupportsGlobalConfigSuppression()
    {
        using var projectCompilation = await ProjectCompilation.CreateAsync(Util.ProjectPath());
        var project = projectCompilation.Project;
        var config = SourceText.From("is_global = true\n\ndotnet_diagnostic.MUD0004.severity = none\n");
        var configured = project.AddAnalyzerConfigDocument(".globalconfig", config,
            filePath: Path.Combine(Path.GetDirectoryName(project.FilePath!)!, ".globalconfig")).Project;
        var compilation = await configured.GetCompilationAsync();
        var diagnostics = await compilation!.WithAnalyzers([new MismatchAnalyzer()], configured.AnalyzerOptions)
            .GetAnalyzerDiagnosticsAsync(CancellationToken.None);
        diagnostics.Should().BeEmpty();
    }

    [Test]
    public void SupportsCompilationLevelSuppression()
    {
        var suppressedOptions = Compilation.Options.WithSpecificDiagnosticOptions(
            Compilation.Options.SpecificDiagnosticOptions.SetItem(
                MismatchAnalyzer.DiagnosticId,
                ReportDiagnostic.Suppress));

        var effective = CompilationWithAnalyzers.GetEffectiveDiagnostics(AllDiagnostics, Compilation.WithOptions(suppressedOptions));
        effective.Should().BeEmpty();
    }
}
#nullable restore
