// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Generic;

namespace MudBlazor.Docs.Models;

/// <summary>
/// A CSS variable the stylesheet defines, with its default value.
/// </summary>
/// <param name="Name">The variable name, such as <c>--mud-palette-primary</c>.</param>
/// <param name="Value">The default value.</param>
/// <param name="Note">The stylesheet comment that explains the variable, or <c>null</c>.</param>
/// <param name="Source">The stylesheet partial that declares the variable, relative to MudBlazor's styles directory.</param>
public sealed record CssVariable(string Name, string Value, string Note, string Source)
{
    /// <summary>
    /// Whether the value is a color that can be shown as a swatch.
    /// </summary>
    public bool IsColor =>
        Value.StartsWith('#')
        || Value.StartsWith("rgb(", StringComparison.OrdinalIgnoreCase)
        || Value.StartsWith("rgba(", StringComparison.OrdinalIgnoreCase)
        || Value.StartsWith("hsl(", StringComparison.OrdinalIgnoreCase)
        || Value.StartsWith("hsla(", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Whether MudThemeProvider sets this variable from the theme.
    /// </summary>
    public bool IsSetByTheme => Source == CssVariables.ThemeDefaultsSource;
}

/// <summary>
/// CSS variables listed under one heading.
/// </summary>
/// <param name="Name">The heading, unique among the groups.</param>
/// <param name="Variables">The variables in stylesheet order.</param>
public sealed record CssVariableGroup(string Name, IReadOnlyList<CssVariable> Variables);

/// <summary>
/// The CSS variables MudBlazor's stylesheet defines, generated from its source by MudBlazor.Docs.Compiler.
/// </summary>
public static partial class CssVariables
{
    /// <summary>
    /// The partial that holds a default for every variable MudThemeProvider emits, and nothing else.
    /// </summary>
    /// <remarks>
    /// ThemeProviderTests.StylesheetDefaults_ShouldMatchDefaultTheme keeps the partial and the provider's output equal.
    /// </remarks>
    public const string ThemeDefaultsSource = "core/_theme-defaults.scss";
}
