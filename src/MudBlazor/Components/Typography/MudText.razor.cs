using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using MudBlazor.Utilities;

namespace MudBlazor;


/// <summary>
/// A customizable piece of text.
/// </summary>
public partial class MudText : MudComponentBase
{
    protected string Classname =>
        new CssBuilder("mud-typography")
            .AddClass($"mud-typography-{Typo.ToStringFast(true)}")
            .AddClass($"mud-{Color.ToStringFast(true)}-text", Color != Color.Default && Color != Color.Inherit)
            .AddClass("mud-typography-gutterbottom", GutterBottom)
            .AddClass($"mud-typography-align-{ConvertAlign(Align).ToStringFast(true)}", Align != Align.Inherit)
            .AddClass("d-inline", Inline)
            .AddClass("mud-typography-nowrap", Truncate)
            .AddClass(Class)
            .Build();

    /// <summary>
    /// Whether text is displayed right-to-left.
    /// </summary>
    [CascadingParameter(Name = "RightToLeft")]
    public bool RightToLeft { get; set; }

    /// <summary>
    /// The theme style of the text.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Typo.body1"/>. Uses the theme HTML tag unless <see cref="HtmlTag"/> is set.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Text.Appearance)]
    public Typo Typo { get; set; } = Typo.body1;

    /// <summary>
    /// The horizontal alignment of this text.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Align.Inherit"/>. Controls which <c>text-align</c> will be used. Has no effect on inline displays.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Text.Appearance)]
    public Align Align { get; set; } = Align.Inherit;

    /// <summary>
    /// The color of this text.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Color.Inherit"/>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Text.Appearance)]
    public Color Color { get; set; } = Color.Inherit;

    /// <summary>
    /// Adds a bottom margin.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>false</c>.  Has no effect on inline displays.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Text.Appearance)]
    public bool GutterBottom { get; set; }

    /// <summary>
    /// Whether this text continues on the same line.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>false</c>.
    /// When <c>true</c>, the <c>d-inline</c> class is added so block elements such as headings and paragraphs stay on the same line.
    /// When <c>false</c>, the element keeps its default display, so typos rendered as <c>span</c> (such as <see cref="Typo.caption"/>) remain inline.
    /// Use <see cref="HtmlTag"/> to render those as a block element.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Text.Behavior)]
    public bool Inline { get; set; }

    /// <summary>
    /// The child content to display.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.Text.Behavior)]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// The HTML element used for this text.         that will be rendered (Example: <c>span</c>, <c>p</c>, <c>h1</c>).
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>, meaning the tag is automatically decided based on <see cref="Typo"/>.<br />
    /// A custom tag such as <c>span</c>, <c>p</c>, <c>h1</c> can be used to
    /// <see href="https://developer.mozilla.org/docs/Web/HTML/Element#text_content">
    /// specify the type of content for accessibility and SEO more accurately</see>.<br />
    /// The tag affects the display type and the applicability of properties like <see cref="Align"/> and <see cref="GutterBottom"/>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Text.Behavior)]
    public string? HtmlTag { get; set; }

    /// <summary>
    /// Truncates the text with an ellipsis if it overflows its container.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.Text.Behavior)]
    public bool Truncate { get; set; }

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, GetActualTag());
        builder.AddMultipleAttributes(1, UserAttributesOrNull!);
        builder.AddAttribute(2, "class", Classname);
        builder.AddAttribute(3, "style", Style);
        builder.AddContent(4, ChildContent);
        builder.CloseElement();
    }

    private string GetActualTag() => string.IsNullOrEmpty(HtmlTag) ? GetTagName(Typo) : HtmlTag;

    // Renders the element a MudText with only a typo, a class and text would render, for library components that repeat it per item.
    // It is a fragment so its hardcoded sequence numbers get their own region inside the caller's markup.
    internal static RenderFragment RenderText(Typo typo, string? className, string? text, string? elementId = null) => builder =>
    {
        builder.OpenElement(0, GetTagName(typo));
        builder.AddAttribute(1, "id", elementId);
        builder.AddAttribute(2, "class", new CssBuilder("mud-typography").AddClass($"mud-typography-{typo.ToStringFast(true)}").AddClass(className).Build());
        builder.AddContent(3, text);
        builder.CloseElement();
    };

    private static string GetTagName(Typo typo) => typo switch
    {
        Typo.h1 => "h1",
        Typo.h2 => "h2",
        Typo.h3 => "h3",
        Typo.h4 => "h4",
        Typo.h5 => "h5",
        Typo.h6 => "h6",
        Typo.subtitle1 => "p",
        Typo.subtitle2 => "p",
        Typo.body1 => "p",
        Typo.body2 => "p",
        _ => "span"
    };

    private Align ConvertAlign(Align align) => align switch
    {
        Align.Start => RightToLeft ? Align.Right : Align.Left,
        Align.End => RightToLeft ? Align.Left : Align.Right,
        _ => align
    };
}
