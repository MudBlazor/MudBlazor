using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor.Utilities;

namespace MudBlazor
{
    /// <summary>
    /// A choice displayed as part of a list within a <see cref="MudMenu"/> component.
    /// </summary>
    /// <seealso cref="MudMenu" />
    public partial class MudMenuItem : MudComponentBase
    {
        private readonly Action<ElementReference> _captureElementReference;

        public MudMenuItem()
        {
            _captureElementReference = reference => ElementReference = reference;
        }

        [Inject]
        protected NavigationManager UriHelper { get; set; } = null!;

        [Inject]
        protected IJsApiService JsApiService { get; set; } = null!;

        protected string Classname =>
            new CssBuilder("mud-menu-item")
                .AddClass("mud-disabled", GetDisabled())
                .AddClass("mud-ripple", !GetDisabled())
                .AddClass("mud-list-item-clickable", !GetDisabled())
                .AddClass("mud-menu-item-dense", GetDense())
                .AddClass(Class)
                .Build();

        /// <summary>
        /// The <see cref="MudMenu"/> which contains this item.
        /// </summary>
        [CascadingParameter]
        public MudMenu? ParentMenu { get; set; }

        /// <summary>
        /// The text shown on this menu item if <see cref="ChildContent"/> is not set.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.Menu.Behavior)]
        public string? Label { get; set; }

        /// <summary>
        /// The content within this menu item.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.Menu.Behavior)]
        public RenderFragment? ChildContent { get; set; }

        /// <summary>
        /// Prevents the user from interacting with this item.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.Menu.Behavior)]
        public bool Disabled { get; set; }

        /// <summary>
        /// The URL to navigate to when this menu item is clicked.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>. When clicked, the browser will navigate to this URL.  Use the <see cref="Target"/> property to target a specific tab.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Menu.ClickAction)]
        public string? Href { get; set; }

        /// <summary>
        /// The browser tab/window opened when a click occurs and <see cref="Href"/> is set.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>. This property allows navigation to open a new tab/window or to reuse a specific tab.  Possible values are <c>_blank</c>, <c>_self</c>, <c>_parent</c>, <c>_top</c>, <c>noopener</c>, or the name of an <c>iframe</c> element.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Button.ClickAction)]
        public string? Target { get; set; }

        /// <summary>
        /// Performs a full page load during navigation.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>. When <c>true</c>, client-side routing is bypassed and the browser is forced to load the new page from the server.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Menu.ClickAction)]
        public bool ForceLoad { get; set; }

        /// <summary>
        /// The icon displayed at the start of this menu item.  The size depends on whether or not the menu is using the dense variant.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public string? Icon { get; set; }

        /// <summary>
        /// The color of the icon when <see cref="Icon"/> is set.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Color.Inherit"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.List.Appearance)]
        public Color IconColor { get; set; } = Color.Inherit;

        /// <summary>
        /// Closes the menu when this item is clicked.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>true</c>.  When <c>false</c>, the menu will remain open after this item is clicked.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Menu.ClickAction)]
        public bool AutoClose { get; set; } = true;

        /// <summary>
        /// Occurs when this menu item is clicked.
        /// </summary>
        [Parameter]
        public EventCallback<MouseEventArgs> OnClick { get; set; }

        /// <summary>
        /// Hides the submenu arrow if the item is being populated from the activator content. 
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.Menu.Behavior)]
        public bool HideSubMenuArrow { get; set; }

        public ElementReference ElementReference { get; private set; }

        protected string GetHtmlTag() => string.IsNullOrEmpty(Href) ? "div" : "a";

        /// <summary>
        /// Opens the row element with its attributes; the Razor file renders the content and closes it.
        /// </summary>
        /// <remarks>
        /// The tag is chosen at runtime, so the element is opened by name rather than written as markup.
        /// class and style come before the splat so a class or style supplied through <see cref="MudComponentBase.UserAttributes"/> still wins, which is the precedence the MudElement boundary gave them.
        /// </remarks>
        private void OpenRow(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, GetHtmlTag());
            builder.AddAttribute(1, "class", Classname);
            builder.AddAttribute(2, "style", Style);
            builder.AddAttribute(3, "href", Href);
            builder.AddAttribute(4, "target", Target);
            builder.AddAttribute(5, "role", "menuitem");
            builder.AddMultipleAttributes(6, UserAttributesOrNull!);
            builder.AddAttribute(7, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, OnClickHandlerAsync));
            builder.AddAttribute(8, "tabindex", GetDisabled() ? "-1" : "0");
            builder.AddAttribute(9, "aria-disabled", GetDisabled() ? "true" : "false");
            builder.AddEventStopPropagationAttribute(10, "onclick", true);
            builder.AddEventPreventDefaultAttribute(11, "onclick", GetDisabled());
            builder.AddElementReferenceCapture(12, _captureElementReference);
        }

        protected internal bool GetDisabled() => Disabled || ParentMenu?.Disabled == true;

        protected bool GetDense() => ParentMenu?.GetDense() == true;

        protected Typo GetTypo() => GetDense() ? Typo.body2 : Typo.body1;

        private string TextClassname => GetDense() ? "mud-typography mud-typography-body2 mud-menu-item-text" : "mud-typography mud-typography-body1 mud-menu-item-text";

        /// <summary>
        /// Enables right-to-left layout.
        /// </summary>
        [CascadingParameter(Name = "RightToLeft")]
        public bool RightToLeft { get; set; }

        // Items render through the popover provider, which can sit outside the RightToLeft cascade, so the menu's direction wins.
        private bool GetRightToLeft() => ParentMenu?.GetRightToLeft() ?? RightToLeft;

        /// <summary>
        /// The menu item is acting as the activator for a sub menu.
        /// </summary>
        protected bool ActivatesSubMenu => Class?.Contains("mud-menu-sub-menu-activator") == true;

        protected internal Task OnClickHandlerAsync(MouseEventArgs ev) => ActivateAsync(ev, fromKeyboard: false);

        internal Task OnKeyboardActivationAsync() => ActivateAsync(new MouseEventArgs(), fromKeyboard: true);

        private async Task ActivateAsync(MouseEventArgs ev, bool fromKeyboard)
        {
            if (GetDisabled())
            {
                return;
            }

            var pendingMenu = AutoClose && OnClick.HasDelegate ? ParentMenu?.GetRootMenu() : null;
            var action = pendingMenu?.BeginItemClick();
            if (pendingMenu is not null && action is null)
                return;

            try
            {
                if (pendingMenu is not null && action is not null)
                    await pendingMenu.HideItemClickPopoversAsync(action, fromKeyboard);

                if (OnClick.HasDelegate)
                {
                    // Let the activation key finish before an action moves focus into a new dialog.
                    // Run pointer callbacks directly to preserve user activation for browser APIs.
                    if (pendingMenu is not null && fromKeyboard)
                        await Task.Yield();

                    await OnClick.InvokeAsync(ev);
                }

                // Manual navigation is only required when the target is empty and a forced reload is necessary; all other scenarios are managed by the HTML anchor.
                if (ForceLoad && !string.IsNullOrEmpty(Href) && string.IsNullOrEmpty(Target))
                {
                    UriHelper.NavigateTo(Href, forceLoad: ForceLoad);
                }

                if (pendingMenu is not null && action is not null)
                {
                    await pendingMenu.CompleteItemClickAsync(action);
                }
                else if (AutoClose && ParentMenu is not null)
                {
                    await ParentMenu.CloseAllMenusAsync();
                }
            }
            finally
            {
                if (pendingMenu is not null && action is not null)
                    await pendingMenu.EndItemClickAsync(action);
            }
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();
            ParentMenu?.RegisterItem(this);
        }
    }
}
