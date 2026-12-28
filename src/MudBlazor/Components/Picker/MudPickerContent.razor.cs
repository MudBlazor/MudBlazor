// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Microsoft.AspNetCore.Components;
using MudBlazor.Utilities;

namespace MudBlazor;

/// <summary>
/// The content within a <see cref="MudPicker{T}"/>.
/// </summary>
/// <seealso cref="MudPicker{T}" />
/// <seealso cref="MudPickerToolbar" />
public partial class MudPickerContent : MudComponentBase
{
    protected string Classname =>
        new CssBuilder("mud-picker-content")
            .AddClass(Class)
            .Build();

    /// <summary>
    /// The content to display.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.Picker.Behavior)]
    public RenderFragment? ChildContent { get; set; }

    // Popup content renders under MudPopoverProvider, which can sit outside the RightToLeft cascade the picker sees.
    // Read here, the cascade matches the direction the content is drawn in.
    [CascadingParameter(Name = "RightToLeft")]
    internal bool RightToLeft { get; set; }
}
