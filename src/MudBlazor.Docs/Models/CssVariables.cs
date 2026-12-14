// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Generic;
using System.Text;

namespace MudBlazor.Docs.Models;

/// <summary>
/// A CSS variable the stylesheet defines, with its default value.
/// </summary>
/// <param name="Name">The variable name, such as <c>--mud-palette-primary</c>.</param>
/// <param name="Value">The default value.</param>
/// <param name="Note">The stylesheet comment that explains the variable, or <c>null</c>.</param>
public sealed record CssVariable(string Name, string Value, string Note)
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
}

/// <summary>
/// CSS variables listed under one heading.
/// </summary>
/// <param name="Name">The heading.</param>
/// <param name="Source">The stylesheet partial that declares the variables, relative to MudBlazor's styles directory.</param>
/// <param name="Variables">The variables in stylesheet order.</param>
public sealed record CssVariableGroup(string Name, string Source, IReadOnlyList<CssVariable> Variables);

/// <summary>
/// The CSS variables MudBlazor's stylesheet defines, generated from its source by MudBlazor.Docs.Compiler.
/// </summary>
public static partial class CssVariables
{
    /// <summary>
    /// Writes the groups as one <c>:root</c> rule that can be pasted into a stylesheet.
    /// </summary>
    public static string ToCss(IEnumerable<CssVariableGroup> groups)
    {
        var css = new StringBuilder(":root {\n");
        var first = true;
        foreach (var group in groups)
        {
            if (!first)
            {
                css.Append('\n');
            }

            first = false;
            css.Append("  /* ").Append(group.Name).Append(" */\n");
            foreach (var variable in group.Variables)
            {
                css.Append("  ").Append(variable.Name).Append(": ").Append(variable.Value).Append(";\n");
            }
        }

        return css.Append('}').ToString();
    }
}
