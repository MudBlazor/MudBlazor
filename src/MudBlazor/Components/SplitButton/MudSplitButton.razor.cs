using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor.Resources;
using MudBlazor.Utilities;

namespace MudBlazor;

/// <summary>
/// A button with a primary action and an adjacent arrow that opens a menu of related actions.
/// </summary>
/// <remarks>
/// Use <see cref="MudMenuItem"/> components in <see cref="ChildContent"/> for the menu.
/// Choosing a menu item runs that item's action and leaves the primary action unchanged.
/// </remarks>
/// <seealso cref="MudButton" />
/// <seealso cref="MudButtonGroup" />
/// <seealso cref="MudMenu" />
public partial class MudSplitButton : MudComponentBase
{
    // Reuses the button group classes so the segments share its borders, dividers and color variants.
    private string Classname => new CssBuilder("mud-split-button")
        .AddClass("mud-button-group-root")
        .AddClass("mud-button-group-override-styles")
        .AddClass($"mud-button-group-{Variant.ToStringFast(true)}")
        .AddClass($"mud-button-group-{Variant.ToStringFast(true)}-{Color.ToStringFast(true)}")
        .AddClass($"mud-button-group-{Variant.ToStringFast(true)}-size-{Size.ToStringFast(true)}")
        .AddClass("mud-button-group-horizontal")
        .AddClass("mud-button-group-disable-elevation", !DropShadow)
        .AddClass("mud-button-group-rtl", RightToLeft)
        .AddClass("mud-width-full", FullWidth)
        .AddClass(Class)
        .Build();

    [Inject]
    private InternalMudLocalizer Localizer { get; set; } = null!;

    /// <summary>
    /// Displays the buttons right-to-left and opens the menu toward the end of the button.
    /// </summary>
    [CascadingParameter(Name = "RightToLeft")]
    public bool RightToLeft { get; set; }

    /// <summary>
    /// The text of the primary button.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.SplitButton.Behavior)]
    public string? Label { get; set; }

    /// <summary>
    /// The icon displayed before the <see cref="Label"/>.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.SplitButton.Appearance)]
    public string? StartIcon { get; set; }

    /// <summary>
    /// Occurs when the primary button is clicked.
    /// </summary>
    /// <remarks>
    /// Clicking the arrow opens the menu and doesn't raise this event.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.SplitButton.Behavior)]
    public EventCallback<MouseEventArgs> OnClick { get; set; }

    /// <summary>
    /// The menu items shown when the arrow is clicked.
    /// </summary>
    /// <remarks>
    /// Typically <see cref="MudMenuItem"/> components, which can be separated with a <see cref="MudDivider"/> or nested in a <see cref="MudMenu"/>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.SplitButton.Behavior)]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// The icon of the arrow button that opens the menu.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Icons.Material.Filled.ArrowDropDown"/>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.SplitButton.Appearance)]
    public string ToggleIcon { get; set; } = Icons.Material.Filled.ArrowDropDown;

    /// <summary>
    /// The accessible name of the arrow button that opens the menu.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>, which uses the localized <c>More options for {Label}</c>, or <c>More options</c> without a <see cref="Label"/>.
    /// Set it when the label alone doesn't describe the menu, such as when the menu changes what the primary button does.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.SplitButton.Behavior)]
    public string? ToggleAriaLabel { get; set; }

    /// <summary>
    /// The color of both buttons.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Color.Default"/>. Theme colors are supported.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.SplitButton.Appearance)]
    public Color Color { get; set; } = Color.Default;

    /// <summary>
    /// The display variant of both buttons.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Variant.Filled"/>. Other supported values are <see cref="Variant.Outlined"/> and <see cref="Variant.Text"/>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.SplitButton.Appearance)]
    public Variant Variant { get; set; } = Variant.Filled;

    /// <summary>
    /// The size of both buttons.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Size.Medium"/>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.SplitButton.Appearance)]
    public Size Size { get; set; } = Size.Medium;

    /// <summary>
    /// Prevents the user from using the primary button or opening the menu.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>false</c>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.SplitButton.Behavior)]
    public bool Disabled { get; set; }

    /// <summary>
    /// Displays a shadow when <see cref="Variant"/> is <see cref="Variant.Filled"/>.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>true</c>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.SplitButton.Appearance)]
    public bool DropShadow { get; set; } = true;

    /// <summary>
    /// Stretches the primary button so the split button fills the available width.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>false</c>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.SplitButton.Appearance)]
    public bool FullWidth { get; set; }

    /// <summary>
    /// Shows a ripple effect when either button is clicked.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>true</c>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.SplitButton.Appearance)]
    public bool Ripple { get; set; } = true;

    // A name tied to the label keeps several split buttons on one page distinguishable to screen readers.
    private string GetToggleAriaLabel()
    {
        if (ToggleAriaLabel is not null)
        {
            return ToggleAriaLabel;
        }

        return string.IsNullOrWhiteSpace(Label)
            ? Localizer[LanguageResource.MudSplitButton_ToggleMenu]
            : Localizer[LanguageResource.MudSplitButton_ToggleMenuFor, Label];
    }
}
