// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor.Utilities;

namespace MudBlazor;


/// <summary>
/// A tab as part of a <see cref="MudTabs"/> or <see cref="MudDynamicTabs"/> component.
/// </summary>
public partial class MudTabPanel : MudComponentBase
{
    private bool _disposed;
    private bool _alreadyRendered;

    internal string Classname =>
        new CssBuilder("mud-tab-panel")
            .AddClass("mud-tab-panel-hidden", !Visible)
            .AddClass(Class)
            .Build();

    internal string PanelClassname =>
        new CssBuilder("mud-tab-panel")
            .AddClass("mud-tab-panel-active", Parent?.ActivePanel == this)
            .AddClass("mud-tab-panel-hidden", !Visible)
            .AddClass(PanelClass)
            .Build();

    [CascadingParameter]
    private MudTabs? Parent { get; set; }

    /// <summary>
    /// The reference to the underlying panel element.
    /// </summary>
    public ElementReference PanelRef;

    /// <summary>
    /// The title of this tab panel.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>. Only applies when <see cref="TabContent"/> is not set.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Tabs.Behavior)]
    public string? Text { get; set; }

    /// <summary>
    /// The icon for this tab.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Tabs.Behavior)]
    public string? Icon { get; set; }

    /// <summary>
    /// The color of this tab's icon.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Color.Default" />. When set, overrides the <see cref="MudTabs.IconColor" /> property.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Tabs.Behavior)]
    public Color IconColor { get; set; }

    /// <summary>
    /// Prevents the user from interacting with this panel.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>false</c>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Tabs.Behavior)]
    public bool Disabled { get; set; }

    /// <summary>
    /// Shows the tab.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>true</c>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.FormComponent.Behavior)]
    public bool Visible { get; set; } = true;

    /// <summary>
    /// For dynamic tabs, shows a "Close" icon for this tab.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>true</c>. Only applies within a <see cref="MudDynamicTabs"/> component.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Tabs.Behavior)]
    public bool ShowCloseIcon { get; set; } = true;

    /// <summary>
    /// The badge shown for this tab.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>. Typically a string such as <c>"3"</c> or <c>"live"</c>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Tabs.Behavior)]
    public object? BadgeData { get; set; }

    /// <summary>
    /// The maximum number allowed in the badge.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>99</c>. Applies when <see cref="BadgeData"/> is an <c>int</c>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Tabs.Behavior)]
    public int BadgeMax { get; set; } = 99;

    /// <summary>
    /// Optional icon to be shown in the badge instead of text.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.Tabs.Behavior)]
    public string? BadgeIcon { get; set; }

    /// <summary>
    /// Shows a dot instead of text or icon for the badge.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>false</c>. When <c>true</c>, a dot instead of <see cref="BadgeData"/> is displayed.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Tabs.Behavior)]
    public bool BadgeDot { get; set; }

    /// <summary>
    /// The color of the badge.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="Color.Primary"/>. Applies when <see cref="BadgeData"/> is set.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Tabs.Appearance)]
    public Color BadgeColor { get; set; } = Color.Primary;

    /// <summary>
    /// The unique ID for this panel.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>. Should be unique across tabs.<br />
    /// Useful for activating tabs manually via the <c>ActivatePanel</c> method of the <see cref="MudTabs"/> and 
    /// <see cref="MudDynamicTabs"/> components.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Tabs.Behavior)]
    public object? ID { get; set; }

    /// <summary>
    /// Occurs when this tab is clicked.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.Tabs.Behavior)]
    public EventCallback<MouseEventArgs> OnClick { get; set; }

    /// <summary>
    /// Gets or sets the callback that is invoked when a mouse down event occurs.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.Tabs.Behavior)]
    public EventCallback<MouseEventArgs> OnMouseDown { get; set; }

    /// <summary>
    /// Gets or sets the callback that is invoked when a context menu event occurs.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.Tabs.Behavior)]
    public EventCallback<MouseEventArgs> OnContextMenu { get; set; }

    /// <summary>
    /// The content within this tab.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.Tabs.Behavior)]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// The content within this tab's title.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>. Typically used to display more than just text in the title.<br />
    /// For basic text, use the <see cref="Text"/> parameter.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Tabs.Behavior)]
    public RenderFragment? TabContent { get; set; }

    /// <summary>
    /// The content enclosing this tab.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>. Typically used to wrap the entire tab content in other content, such 
    /// as a <see cref="MudTooltip"/>, which wraps the content they refer to.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Tabs.Behavior)]
    public RenderFragment<RenderFragment>? TabWrapperContent { get; set; }

    /// <summary>
    /// The HTML attributes applied to this tab's header, such as <c>data-testid</c> or <c>aria-label</c>.
    /// </summary>
    /// <remarks>
    /// Defaults to an empty dictionary.
    /// Attributes that <see cref="MudTabs"/> generates for the header, such as <c>id</c>, <c>role</c> and <c>tabindex</c>, take precedence.
    /// <see cref="MudComponentBase.UserAttributes"/> applies to the panel content instead.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Tabs.Behavior)]
    public Dictionary<string, object?> TabHeaderAttributes { get; set; } = new Dictionary<string, object?>();

    /// <summary>
    /// The tooltip displayed for this tab.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>.  Only applies when <see cref="TabContent"/> is not set.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Tabs.Behavior)]
    public string? ToolTip { get; set; }

    /// <summary>
    /// Value to use when ordering tabs lexicographically, in place of <see cref="MudTabPanel.Text" />.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Tabs.Appearance)]
    public string? SortKey { get; set; }

    /// <summary>
    /// The CSS classes applied to the panel. The <c>Class</c> property applies to the tab button only.
    /// </summary>
    /// <remarks>
    /// Defaults to <c>null</c>. Multiple classes must be separated by spaces.
    /// </remarks>
    [Parameter]
    [Category(CategoryTypes.Tabs.Appearance)]
    public string? PanelClass { get; set; }

    /// <summary>
    /// What the tab header showed when the tabs last rendered it (set by <see cref="MudTabs"/> while rendering the header).
    /// </summary>
    internal TabHeaderState? RenderedHeader { get; set; }

    /// <summary>
    /// How often this panel received parameters.
    /// </summary>
    internal int ParameterVersion { get; private set; }

    /// <summary>
    /// The <see cref="ParameterVersion"/> the header was last rendered with (set by <see cref="MudTabs"/> while rendering the header).
    /// </summary>
    internal int RenderedParameterVersion { get; set; }

    /// <summary>
    /// The parameters of this panel that the tabs show in its header.
    /// </summary>
    internal TabHeaderState HeaderState => new(Text, Icon, IconColor, ToolTip, Disabled, Visible, ShowCloseIcon, BadgeData, BadgeIcon, BadgeDot, BadgeColor, BadgeMax, Class, Style,
        TabContent, TabWrapperContent, TabHeaderAttributes, OnMouseDown, OnContextMenu);

    /// <summary>
    /// Whether the header the tabs last rendered may show outdated values of this panel.
    /// </summary>
    internal bool HeaderIsStale => RenderedHeader is { } rendered
        && (((TabContent is not null || TabWrapperContent is not null) && RenderedParameterVersion != ParameterVersion) || !rendered.Equals(HeaderState));

    /// <inheritdoc/>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        ParameterVersion++;
    }

    /// <inheritdoc/>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (Parent == null)
            return;

        if (firstRender)
        {
            await Parent.SetPanelRefAsync(PanelRef);
        }
        else if (HeaderIsStale)
        {
            // The tabs render the headers before the panel content.
            // A panel inside another component (a wrapper around MudTabPanel) receives its parameters only after the headers were rendered, so its header shows the previous values: render it again.
            // A header fragment can show other data while it stays equal (a Razor fragment has the same target and method on every render), so a panel with one asks whenever it received parameters after its header was rendered.
            // It does not ask otherwise: on Blazor Server each panel's after-render runs outside a render batch, so asking on every render would render the tabs once per panel.
            // That render does not rebuild the panel content, so it does not render this panel again.
            await Parent.RenderHeadersAsync();
        }
    }

    /// <summary>
    /// The values of a panel shown in its tab header.
    /// </summary>
    /// <remarks>
    /// <see cref="Visible"/> hides the header through <see cref="Classname"/>, and <see cref="ShowCloseIcon"/> is read by the close button of <see cref="MudDynamicTabs"/>.
    /// The fragments are compared so that a header notices one being set or removed.
    /// The mouse callbacks are compared because the header element binds them, and <see cref="OnContextMenu"/> also decides whether the browser menu is suppressed.
    /// </remarks>
    internal readonly record struct TabHeaderState(string? Text, string? Icon, Color IconColor, string? ToolTip, bool Disabled, bool Visible, bool ShowCloseIcon,
        object? BadgeData, string? BadgeIcon, bool BadgeDot, Color BadgeColor, int BadgeMax, string? Class, string? Style,
        RenderFragment? TabContent, RenderFragment<RenderFragment>? TabWrapperContent, Dictionary<string, object?> TabHeaderAttributes,
        EventCallback<MouseEventArgs> OnMouseDown, EventCallback<MouseEventArgs> OnContextMenu);

    /// <inheritdoc/>
    protected override async Task OnInitializedAsync()
    {
        // NOTE: we must not throw here because we need the component to be able to live for the API docs to be able to infer default values
        //if (Parent == null)
        //    throw new ArgumentNullException(nameof(Parent), "TabPanel must exist within a Tabs component");
        await base.OnInitializedAsync();

        if (Parent != null)
            await Parent.AddPanelAsync(this);
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        if (_disposed) { return; }

        _disposed = true;
        if (Parent is not null)
            await Parent.RemovePanel(this);
    }
}
