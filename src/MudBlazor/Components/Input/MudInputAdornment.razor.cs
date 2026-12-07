// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor.Utilities;

namespace MudBlazor.Internal;

/// <summary>
/// An icon displayed within an input component.
/// </summary>
public partial class MudInputAdornment
{
    private readonly string _tooltipDescriptionId = $"mud-adornment-tooltip-{Guid.NewGuid():N}";
    private bool HasTooltip => !string.IsNullOrWhiteSpace(Tooltip);
    private bool HasAdornmentContent => !string.IsNullOrWhiteSpace(Icon) || !string.IsNullOrWhiteSpace(Text);
    private bool HasDistinctAccessibleName => !string.IsNullOrWhiteSpace(Text)
        ? !string.Equals(Text, Tooltip, StringComparison.Ordinal)
        : !string.IsNullOrWhiteSpace(AriaLabel) && !string.Equals(AriaLabel, Tooltip, StringComparison.Ordinal);
    private bool IsDisabledAction => Disabled && !string.IsNullOrWhiteSpace(Icon) && string.IsNullOrWhiteSpace(Text) && AdornmentClick.HasDelegate;
    private bool IsAction => !Disabled && !string.IsNullOrWhiteSpace(Icon) && string.IsNullOrWhiteSpace(Text) && AdornmentClick.HasDelegate;

    protected string Classname =>
        new CssBuilder("mud-input-adornment")
            .AddClass(Class)
            .AddClass("mud-input-adornment-tooltip", HasTooltip)
            .Build();

    /// <summary>
    /// The CSS classes for this adornment.
    /// </summary>
    /// <remarks>
    /// Multiple classes must be separate by spaces.
    /// </remarks>
    [Parameter]
    public string? Class { get; set; }

    /// <summary>
    /// The text for this adornment.
    /// </summary>
    [Parameter]
    public string? Text { get; set; }

    /// <summary>
    /// The icon for this adornment.
    /// </summary>
    [Parameter]
    public string? Icon { get; set; }

    /// <summary>
    /// Specifies the position of the adornment within the field.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Adornment.None"/>.
    /// </remarks>
    [Parameter]
    public Adornment Placement { get; set; }

    /// <summary>
    /// The size of the icon.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Size.Medium"/>.
    /// </remarks>
    [Parameter]
    public Size Size { get; set; } = Size.Medium;

    /// <summary>
    /// The color of the icon button.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Color.Default"/>.
    /// </remarks>
    [Parameter]
    public Color Color { get; set; } = Color.Default;

    /// <summary>
    /// The accessible name for this adornment.
    /// </summary>
    /// <remarks>
    /// More information on accessible names can be found <see href="https://developer.mozilla.org/docs/Glossary/Accessible_name">here</see>.
    /// </remarks>
    [Parameter]
    public string? AriaLabel { get; set; }

    /// <summary>
    /// The tooltip displayed for this adornment.
    /// </summary>
    [Parameter]
    public string? Tooltip { get; set; }

    /// <summary>
    /// Occurs when this adornment is clicked.
    /// </summary>
    [Parameter]
    public EventCallback<MouseEventArgs> AdornmentClick { get; set; }

    /// <summary>
    /// Disables the adornment button.
    /// </summary>
    [Parameter]
    public bool Disabled { get; set; }
}
