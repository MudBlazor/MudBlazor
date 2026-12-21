using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor.Utilities;

namespace MudBlazor;


/// <summary>
/// A clickable link which can navigate to a URL.
/// </summary>
public partial class MudLink : MudComponentBase
{
    private Func<MouseEventArgs, Task>? _onClickEventHandler;

    private Func<MouseEventArgs, Task> OnClickEventHandler =>
        _onClickEventHandler ??= this.AsNonRenderingEventHandler<MouseEventArgs>(OnClickHandler);

    protected string Classname =>
        new CssBuilder("mud-typography mud-link")
            .AddClass($"mud-{Color.ToStringFast(true)}-text")
            .AddClass($"mud-link-underline-{Underline.ToStringFast(true)}")
            .AddClass($"mud-typography-{Typo.ToStringFast(true)}", Typo != Typo.inherit)
            // When Href is empty, link's hover cursor is text "I beam" even when OnClick has a delegate.
            // To change this for more expected look change hover cursor to a pointer:
            .AddClass("cursor-pointer", Href == default && OnClick.HasDelegate && !Disabled)
            .AddClass("mud-link-disabled", Disabled)
            .AddClass(Class)
            .Build();

    protected string StartIconClassname =>
        new CssBuilder("mud-link-icon-start")
            .AddClass(IconClass)
            .Build();

    protected string EndIconClassname =>
        new CssBuilder("mud-link-icon-end")
            .AddClass(IconClass)
            .Build();

    private Dictionary<string, object?> Attributes
    {
        get
        {
            var attributes = new Dictionary<string, object?>();

            if (Disabled)
            {
                attributes["aria-disabled"] = "true";
            }
            else
            {
                attributes["href"] = Href;
                attributes["target"] = Target;
            }

            if (OnClick.HasDelegate)
            {
                attributes["role"] = "button";
            }

            // Apply user attributes last so they take precedence.
            foreach (var attribute in UserAttributes)
            {
                attributes[attribute.Key] = attribute.Value;
            }

            return attributes;
        }
    }

    /// <summary>
    /// The color of the link.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Color.Primary"/>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Link.Appearance)]
    public Color Color { get; set; } = Color.Primary;

    /// <summary>
    /// The icon displayed before the text.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Link.Appearance)]
    public string? StartIcon { get; set; }

    /// <summary>
    /// The icon displayed after the text.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Link.Appearance)]
    public string? EndIcon { get; set; }

    /// <summary>
    /// The CSS classes applied to the icons.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>.  You can use spaces to separate multiple classes.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Link.Appearance)]
    public string? IconClass { get; set; }

    /// <summary>
    /// The typography variant to use.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Typo.inherit"/>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Link.Appearance)]
    public Typo Typo { get; set; } = Typo.inherit;

    /// <summary>
    /// Applies an underline to the link.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Underline.Hover"/>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Link.Appearance)]
    public Underline Underline { get; set; } = Underline.Hover;

    /// <summary>
    /// The URL to navigate to upon click.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Link.Behavior)]
    public string? Href { get; set; }

    /// <summary>
    /// The browser frame to open this link when <see cref="Href"/> is specified.
    /// </summary>
    /// <remarks>
    /// Possible values include <c>_blank</c>, <c>_self</c>, <c>_parent</c>, <c>_top</c>, or a <i>frame name</i>. <br/>
    /// Defaults to <c>null</c>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Link.Behavior)]
    public string? Target { get; set; }

    /// <summary>
    /// Prevents user interaction with this link.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>false</c>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Link.Behavior)]
    public bool Disabled { get; set; }

    /// <summary>
    /// The content within this component.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.Link.Behavior)]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// Occurs when this link has been clicked.
    /// </summary>
    [Parameter]
    public EventCallback<MouseEventArgs> OnClick { get; set; }

    protected async Task OnClickHandler(MouseEventArgs ev)
    {
        if (Disabled)
        {
            return;
        }

        await OnClick.InvokeAsync(ev);
    }
}
