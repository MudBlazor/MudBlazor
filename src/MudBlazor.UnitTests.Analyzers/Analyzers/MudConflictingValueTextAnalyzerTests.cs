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
public class MudConflictingValueTextAnalyzerTests
{
    private const string FixtureClassName = "MudBlazor.Analyzers.TestComponents.ConflictingValueText";
    private const string GenericWrapperClassName = "MudBlazor.Analyzers.TestComponents.GenericTextFieldWrapper<TItem>";

    private static IReadOnlyList<Diagnostic> AllDiagnostics { get; set; } = null!;
    private static IReadOnlyList<Diagnostic> FixtureDiagnostics { get; set; } = null!;

    [OneTimeSetUp]
    public static async Task OneTimeSetup()
    {
        using var projectCompilation = await ProjectCompilation.CreateAsync(Util.ProjectPath());

        var analyzer = new MudBlazorAnalyzer::MudBlazor.Analyzers.MudConflictingValueTextAnalyzer();
        var options = TestAnalyzerOptions.Create(
            MudBlazorAnalyzer::MudBlazor.Analyzers.AllowedAttributePattern.LowerCase,
            projectCompilation.AdditionalTexts);

        var diagnostics = await projectCompilation.GetDiagnosticsAsync(
            ImmutableArray.Create<DiagnosticAnalyzer>(analyzer),
            options);

        AllDiagnostics =
        [
            .. diagnostics.Where(d =>
                d.Id == MudBlazorAnalyzer::MudBlazor.Analyzers.MudConflictingValueTextAnalyzer.DiagnosticId)
        ];

        FixtureDiagnostics =
        [
            .. AllDiagnostics.Where(d =>
                d.Properties.TryGetValue(MudBlazorAnalyzer::MudBlazor.Analyzers.MudConflictingValueTextAnalyzer.ClassNamePropertyKey, out var name)
                && string.Equals(name, FixtureClassName, StringComparison.Ordinal))
        ];
    }

    [Test]
    public void ReportsExactConflictingUsages_WithMappedRazorLocations_AndIgnoresValidPatterns()
    {
        var expected = new (int Line, string Component, string Parameter)[]
        {
            (4, "MudTextField", "Value"),
            (5, "MudTextField", "Value"),
            (6, "MudTextField", "Value"),
            (7, "MudTextField", "Value"),
            (8, "MudTextField", "Value"),
            (9, "MudTextField", "Value"),
            (11, "MudTextField", "Value"),
            (13, "MudNumericField", "Value"),
            (14, "MudSelect", "Value"),
            (17, "MudSelect", "SelectedValues"),
            (20, "MudSelect", "Value"),
            (23, "MudAutocomplete", "Value"),
            (24, "MudRangeInput", "Value"),
            (25, "DerivedMudTextField", "Value"),
            (26, "MudDatePicker", "Date"),
            (27, "MudDateRangePicker", "DateRange"),
            (28, "MudTimePicker", "Time"),
            (29, "MudColorPicker", "Value"),
            (30, "CustomValuePicker", "Value"),
        };

        var actual = FixtureDiagnostics
            .Select(d =>
            {
                var lineSpan = d.Location.GetMappedLineSpan();
                Path.GetFileName(lineSpan.Path).Should().Be("ConflictingValueText.razor");
                return (
                    Line: lineSpan.StartLinePosition.Line + 1,
                    Component: d.Properties[MudBlazorAnalyzer::MudBlazor.Analyzers.MudConflictingValueTextAnalyzer.ComponentNamePropertyKey]!,
                    Parameter: d.Properties[MudBlazorAnalyzer::MudBlazor.Analyzers.MudConflictingValueTextAnalyzer.ConflictingParameterPropertyKey]!);
            })
            .OrderBy(x => x.Line)
            .ToList();

        actual.Should().Equal(expected);
        actual.Select(x => x.Line).Should().OnlyHaveUniqueItems("each conflicting component invocation should report at most one MUD0003 diagnostic");
    }

    [Test]
    public void ReportsConflictingUsageInGenericWrapperComponent()
    {
        var wrapperDiagnostics = AllDiagnostics
            .Where(d =>
                d.Properties.TryGetValue(MudBlazorAnalyzer::MudBlazor.Analyzers.MudConflictingValueTextAnalyzer.ClassNamePropertyKey, out var name)
                && string.Equals(name, GenericWrapperClassName, StringComparison.Ordinal))
            .ToList();

        wrapperDiagnostics.Should().ContainSingle();
        var lineSpan = wrapperDiagnostics[0].Location.GetMappedLineSpan();
        Path.GetFileName(lineSpan.Path).Should().Be("GenericTextFieldWrapper.razor");
        (lineSpan.StartLinePosition.Line + 1).Should().Be(3);
    }

    [Test]
    public void AllDiagnosticsHaveWarningSeverityAndActionableMessage()
    {
        foreach (var diagnostic in AllDiagnostics)
        {
            diagnostic.DefaultSeverity.Should().Be(DiagnosticSeverity.Warning);
            diagnostic.GetMessage().Should().Contain("Do not set 'Text' together with");
            diagnostic.GetMessage().Should().Contain("single source of truth");
        }
    }
}
