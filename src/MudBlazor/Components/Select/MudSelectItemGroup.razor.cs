// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Microsoft.AspNetCore.Components;
using MudBlazor.Utilities;

namespace MudBlazor;

/// <summary>
/// A group of related options, displayed under a header within a <see cref="MudSelect{T}"/> component.
/// </summary>
/// <seealso cref="MudSelect{T}"/>
/// <seealso cref="MudSelectItem{T}"/>
public partial class MudSelectItemGroup : MudComponentBase
{
    private string? _headerId;

    protected string Classname =>
        new CssBuilder("mud-select-item-group")
            .AddClass(Class)
            .Build();

    /// <summary>
    /// The ID that names the group after its header, or <c>null</c> when there is no header to refer to.
    /// </summary>
    private string? HeaderId
    {
        get
        {
            if (string.IsNullOrEmpty(Text))
            {
                return null;
            }

            return _headerId ??= Identifier.Create("select-item-group");
        }
    }

    /// <summary>
    /// Whether the select is only collecting its options, so the group must not display anything.
    /// </summary>
    /// <remarks>
    /// <see cref="MudSelect{T}"/> renders its content a second time outside the drop-down, which would otherwise show the header on the page.
    /// </remarks>
    [CascadingParameter(Name = "HideContent")]
    internal bool HideContent { get; set; }

    /// <summary>
    /// The header displayed above the options in this group.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.General.Appearance)]
    public string? Text { get; set; }

    /// <summary>
    /// The <see cref="MudSelectItem{T}"/> options in this group.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.General.Behavior)]
    public RenderFragment? ChildContent { get; set; }
}
