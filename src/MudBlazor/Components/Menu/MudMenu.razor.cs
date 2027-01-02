// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using MudBlazor.Services;
using MudBlazor.State;
using MudBlazor.Utilities;

namespace MudBlazor
{
    /// <summary>
    /// Displays a list of options that users can select from. Make menus easy to open, close, and select. Menus can open from a variety of components.
    /// </summary>
    /// <seealso cref="MudMenuItem" />
    public partial class MudMenu : MudComponentBase, IDisposable
    {
        private readonly ParameterState<bool> _openState;
        private Action<MouseEventArgs>? _suppressContextMenuHandler;
        private readonly List<MudMenu> _subMenus = [];
        private (double Top, double Left) _openPosition;
        private bool _isPointerOver;
        private bool _isTransient;
        private bool _lastInteractionWasKeyboard;
        private CancellationTokenSource? _hoverCts;
        private CancellationTokenSource? _leaveCts;
        private int _focusedIndex = -1;
        private bool _disposed;
        private object? _pendingItemAction;
        private List<string>? _pendingItemWrapperIds;
        private bool _keyInterceptorSubscribed;
        private MudButton? _buttonActivator;
        private MudMenuItem? _menuItemActivator;
        private MudIconButton? _iconButtonActivator;
        private ElementReference _menuWrapperRef;
        private ElementReference _customActivatorRef;
        private readonly List<object> _menuItems = [];
        private readonly HashSet<object> _registeredItems = [];
        private readonly string _elementId = Identifier.Create("menu");
        private readonly string _listId = Identifier.Create("menu-list");
        private DateTimeOffset _lastKeyboardActivation = DateTimeOffset.MinValue;
        private readonly MenuContext _menuContext;

        [Inject]
        private IJSRuntime JsRuntime { get; set; } = null!;

        [Inject]
        private IKeyInterceptorService KeyInterceptorService { get; set; } = null!;

        [Inject]
        private IPopoverService PopoverService { get; set; } = null!;

        [Inject]
        private TimeProvider TimeProvider { get; set; } = null!;

        public MudMenu()
        {
            _menuContext = new MenuContext(this);
            using var registerScope = CreateRegisterScope();
            _openState = registerScope.RegisterParameter<bool>(nameof(Open))
                .WithParameter(() => Open)
                .WithEventCallback(() => OpenChanged)
                .WithChangeHandler(OnOpenChanged);
        }

        /// <summary>
        /// The CSS class for the root menu container.
        /// </summary>
        protected string Classname =>
            new CssBuilder("mud-menu")
                .AddClass("mud-menu-button-hidden", GetActivatorHidden())
                .AddClass(Class)
                .Build();

        /// <summary>
        /// The CSS class for the menu's popover container.
        /// </summary>
        protected string PopoverClassname =>
            new CssBuilder()
                .AddClass(PopoverClass)
                .AddClass("mud-popover-nested", ParentMenu is not null)
                .AddClass("mud-popover-position-override", PositionAtCursor)
                .AddClass("mud-menu-action-hidden", IsItemClickPending)
                .Build();

        private bool IsItemClickPending => _pendingItemAction is not null || ParentMenu?.IsItemClickPending == true;
        private bool IsExpanded => _openState.Value && !IsItemClickPending;

        /// <summary>
        /// The CSS class for the list containing menu items.
        /// </summary>
        protected string ListClassname =>
            new CssBuilder("mud-menu-list")
                .AddClass(ListClass)
                .Build();

        /// <summary>
        /// The CSS class for the activator element (button or custom content).
        /// </summary>
        protected string ActivatorClassname =>
            new CssBuilder("mud-menu-activator")
                .AddClass("mud-disabled", Disabled)
                .Build();

        /// <summary>
        /// Inline data attributes for positioning the menu at the cursor's location.
        /// </summary>
        private Dictionary<string, object> PositionAttributes => new()
        {
            { "data-pc-x", _openPosition.Left.ToString(CultureInfo.InvariantCulture) },
            { "data-pc-y", _openPosition.Top.ToString(CultureInfo.InvariantCulture) },
        };

        /// <summary>
        /// The text shown for this menu.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.Menu.Behavior)]
        public string? Label { get; set; }

        /// <summary>
        /// The <c>aria-label</c> for the menu button when <see cref="ActivatorContent"/> is not set.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Menu.Behavior)]
        public string? AriaLabel { get; set; }

        /// <summary>
        /// The CSS classes applied to items in this menu.
        /// </summary>
        /// <remarks>
        /// Multiple classes must be separated by spaces.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Menu.PopupAppearance)]
        public string? ListClass { get; set; }

        /// <summary>
        /// The CSS classes applied to the popover for this menu.
        /// </summary>
        /// <remarks>
        /// Multiple classes must be separated by spaces.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Menu.PopupAppearance)]
        public string? PopoverClass { get; set; }

        /// <summary>
        /// The icon displayed for this menu.
        /// </summary>
        /// <remarks>
        /// When set, this menu will display a <see cref="MudIconButton" />.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Menu.Behavior)]
        public string? Icon { get; set; }

        /// <summary>
        /// The color of the <see cref="StartIcon"/> and <see cref="EndIcon"/> icons.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Color.Inherit"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Menu.Appearance)]
        public Color IconColor { get; set; } = Color.Inherit;

        /// <summary>
        /// The icon displayed before the text when <see cref="Icon"/> is not set. Also used for nested <see cref="MudMenu"/>.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Menu.Behavior)]
        public string? StartIcon { get; set; }

        /// <summary>
        /// The icon displayed after the text when <see cref="Icon"/> is not set.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Menu.Behavior)]
        public string? EndIcon { get; set; }

        /// <summary>
        /// The color of this menu's button when <see cref="Icon"/> is not set, or the color of the <see cref="MudIconButton" /> when <see cref="Icon"/> is set.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Color.Default"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Menu.Appearance)]
        public Color Color { get; set; } = Color.Default;

        /// <summary>
        /// The size of this menu's button when <see cref="Icon"/> is not set, or the size of the <see cref="MudIconButton" /> when <see cref="Icon"/> is set.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Size.Medium"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Menu.Appearance)]
        public Size Size { get; set; } = Size.Medium;

        /// <summary>
        /// The display variant to use.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Variant.Text"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Menu.Appearance)]
        public Variant Variant { get; set; } = Variant.Text;

        /// <summary>
        /// Applies compact vertical padding to all menu items.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Menu.PopupAppearance)]
        public bool Dense { get; set; }

        /// <summary>
        /// Expands this menu to the same width as its parent.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Menu.PopupAppearance)]
        public bool FullWidth { get; set; }

        /// <summary>
        /// Sets the maximum allowed height for this menu, when open.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Menu.PopupAppearance)]
        public int? MaxHeight { get; set; }

        /// <summary>
        /// Opens this menu at the cursor's location instead of the button's location.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.  Typically used for larger-sized activators.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Menu.PopupBehavior)]
        public bool PositionAtCursor { get; set; }

        /// <summary>
        /// Overrides the default button with custom content that receives a <see cref="MenuContext"/>.
        /// </summary>
        /// <remarks>
        /// <para>The context provides methods to control the menu: <see cref="MenuContext.OpenAsync"/>,
        /// <see cref="MenuContext.CloseAsync"/>, <see cref="MenuContext.ToggleAsync"/>, and
        /// <see cref="MenuContext.CloseAllAsync"/>.</para>
        /// <para>For hover activation, set <see cref="ActivationEvent"/> to <see cref="MouseEvent.MouseOver"/>
        /// and allow the menu to handle pointer enter and leave events.</para>
        /// <para>Example usage:</para>
        /// <code>
        /// &lt;MudMenu&gt;
        ///     &lt;ActivatorContent&gt;
        ///         &lt;MudButton OnClick="@context.ToggleAsync"&gt;Open Menu&lt;/MudButton&gt;
        ///     &lt;/ActivatorContent&gt;
        ///     &lt;ChildContent&gt;
        ///         &lt;MudMenuItem&gt;Item 1&lt;/MudMenuItem&gt;
        ///     &lt;/ChildContent&gt;
        /// &lt;/MudMenu&gt;
        /// </code>
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Menu.Behavior)]
        public RenderFragment<MenuContext>? ActivatorContent { get; set; }

        /// <summary>
        /// The mouse event which opens the menu.
        /// </summary>
        /// <remarks>
        /// <para>Defaults to <see cref="MouseEvent.LeftClick"/>.</para>
        /// <para>Default activators are wired automatically. When using <see cref="ActivatorContent"/>,
        /// click and context menu activators should call the provided <see cref="MenuContext"/>.
        /// Hover activation is handled by the menu's built-in pointer handlers.</para>
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Menu.Behavior)]
        public MouseEvent ActivationEvent { get; set; } = MouseEvent.LeftClick;

        /// <summary>
        /// The origin point for the menu's anchor. If set, overrides Nested Menus, and PositionatCursor Anchor points.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>.
        /// </remarks>
        [Category(CategoryTypes.Popover.Behavior)]
        [Parameter]
        public Origin? AnchorOrigin { get; set; }

        /// <summary>
        /// Sets the direction the menu will open from the anchor.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Origin.TopLeft"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Menu.PopupAppearance)]
        public Origin TransformOrigin { get; set; } = Origin.TopLeft;

        /// <summary>
        /// Displays the dropdown popover in a fixed position, even while scrolling.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Category(CategoryTypes.Popover.Behavior)]
        [Parameter]
        public bool PopoverFixed { get; set; }

        /// <summary>
        /// Determines the width of the Popover dropdown in relation the parent container.
        /// </summary>
        /// <remarks>
        /// <para>Defaults to <see cref="DropdownWidth.Ignore" />. </para>
        /// <para>When <see cref="DropdownWidth.Relative" />, restricts the max-width of the component to the width of the parent container</para>
        /// <para>When <see cref="DropdownWidth.Adaptive" />, restricts the min-width of the component to the width of the parent container</para>
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Popover.Appearance)]
        public DropdownWidth RelativeWidth { get; set; } = DropdownWidth.Ignore;

        /// <summary>
        /// Prevents the page from scrolling while this menu is open.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Menu.PopupAppearance)]
        public bool LockScroll { get; set; }

        /// <summary>
        /// Prevents the user from interacting with this menu.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Menu.Behavior)]
        public bool Disabled { get; set; }

        /// <summary>
        /// Shows a ripple animation when the user clicks the activator button.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>true</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Menu.Appearance)]
        public bool Ripple { get; set; } = true;

        /// <summary>
        /// Displays a drop shadow under the activator button.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>true</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Menu.Appearance)]
        public bool DropShadow { get; set; } = true;

        /// <summary>
        /// Prevents interaction with background elements while this menu is open.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="PopoverOptions.ModalOverlay" />.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Menu.PopupBehavior)]
        public bool? Modal { get; set; }

        /// <summary>
        /// Gets the resolved modal overlay value, using the global default from <see cref="PopoverOptions"/> if not explicitly set.
        /// </summary>
        /// <remarks>
        /// TODO: Once .NET 8 support is dropped, consider using constructor injection (available in .NET 9+) to set defaults directly.
        /// </remarks>
        protected bool GetModal() => Modal ?? PopoverService.PopoverOptions.ModalOverlay;

        /// <summary>
        /// The id of the popup list while it is rendered, so the activator only references an element that exists.
        /// </summary>
        private string? GetAriaControls() => _openState.Value ? _listId : null;

        // WebKit focuses a clicked button only if it has a tabindex, and the open menu gets its first key from the focused button.
        // A disabled button can't be focused, so focus traps must not find a tabindex on it.
        private string? GetActivatorTabIndex() => Disabled || ParentDisabled ? null : "0";

        /// <summary>
        /// Gets the transition duration for the popover, using dense menus to disable animations.
        /// </summary>
        protected double GetTransitionDuration() => GetDense() ? 0 : PopoverService.PopoverOptions.Duration.TotalMilliseconds;

        /// <summary>
        /// The <see cref="MudMenuItem" /> components within this menu.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.Menu.PopupBehavior)]
        public RenderFragment? ChildContent { get; set; }

        /// <summary>
        /// Whether this menu is open and the menu items are visible.
        /// </summary>
        /// <remarks>
        /// When this property changes, <see cref="OpenChanged"/> occurs.
        /// </remarks>
        [Parameter, ParameterState]
        [Category(CategoryTypes.Menu.PopupBehavior)]
        public bool Open { get; set; }

        /// <summary>
        /// Occurs when <see cref="Open"/> has changed.
        /// </summary>
        [Parameter]
        public EventCallback<bool> OpenChanged { get; set; }

        [CascadingParameter]
        protected MudMenu? ParentMenu { get; set; }

        /// <summary>
        /// Enables right-to-left layout, which mirrors the arrow keys that open and close submenus.
        /// </summary>
        [CascadingParameter(Name = "RightToLeft")]
        public bool RightToLeft { get; set; }

        [CascadingParameter(Name = "ParentDisabled")]
        private bool ParentDisabled { get; set; }

        protected bool GetActivatorHidden() => ActivatorContent is null && string.IsNullOrWhiteSpace(Label) && string.IsNullOrWhiteSpace(Icon);

        /// <summary>
        /// Walk recursively up the menu hierarchy to determine if any parent menu is dense.
        /// </summary>
        internal bool GetDense() => Dense || ParentMenu?.GetDense() == true;

        /// <summary>
        /// Walk up to the root menu, whose place in the page decides the layout direction.
        /// </summary>
        /// <remarks>
        /// Nested menus render through the popover provider, which can sit outside the RightToLeft cascade.
        /// </remarks>
        internal bool GetRightToLeft() => ParentMenu?.GetRightToLeft() ?? RightToLeft;

        /// <summary>
        /// Determines the positioning origin for the menu popover.
        /// </summary>
        /// <remarks>
        /// This establishes where the menu will appear relative to its activator or the cursor.
        /// </remarks>
        protected Origin GetAnchorOrigin()
        {
            if (AnchorOrigin is not null)
            {
                // Use the defined anchor origin if set.
                return AnchorOrigin.Value;
            }

            if (ParentMenu is not null)
            {
                // Sub-menus typically open to the right of their parent.
                return Origin.TopRight;
            }
            else if (PositionAtCursor)
            {
                return Origin.TopLeft;
            }

            // Default behavior for a top-level menu is to open below its activator.
            return Origin.BottomLeft;
        }

        /// <summary>
        /// Registers a child menu with this menu, allowing for hierarchical menu management.
        /// This is crucial for controlling the open/close state of nested menus.
        /// </summary>
        /// <param name="child">The child <see cref="MudMenu"/> to register.</param>
        protected void RegisterChild(MudMenu child)
        {
            _subMenus.Add(child);
        }

        /// <summary>
        /// Unregisters a child menu from this menu.
        /// This is called when a child menu is disposed or removed, maintaining accurate tracking of nested menus.
        /// </summary>
        /// <param name="child">The child <see cref="MudMenu"/> to unregister.</param>
        protected void UnregisterChild(MudMenu child)
        {
            _subMenus.Remove(child);
        }

        protected override void OnInitialized()
        {
            base.OnInitialized();

            // If this menu is a sub-menu, register it with its parent.
            ParentMenu?.RegisterChild(this);

            if (ParentMenu != null)
            {
                ParentMenu.RegisterItem(this); // Pass the MudMenu directly
            }
        }

        protected Task OnOpenChanged(ParameterChangedEventArgs<bool> args)
        {
            return args.Value ?
                OpenMenuAsync(EventArgs.Empty) :
                CloseMenuAsync();
        }

        /// <summary>
        /// Closes this menu and any descendants if it's a nested menu.
        /// </summary>
        /// <remarks>
        /// It ensures that all nested menus are also closed when a parent menu is closed.
        /// </remarks>
        public async Task CloseMenuAsync()
        {
            // Discard any pending pointer actions so the menu doesn't re-open or try to close twice.
            CancelPendingActions();

            // Recursively close all child menus.
            var openChildren = _subMenus.Where(m => m._openState.Value).ToArray();
            foreach (var child in openChildren)
            {
                await child.CloseMenuAsync();
            }

            // Now close this menu itself.
            _focusedIndex = -1;
            _lastInteractionWasKeyboard = false;
            _menuItems.Clear();
            _registeredItems.Clear();
            await Task.Yield();

            if (_keyInterceptorSubscribed)
            {
                _keyInterceptorSubscribed = false;
                try
                {
                    await KeyInterceptorService.UnsubscribeAsync(_elementId);
                }
                catch (JSException)
                {
                    // Element already gone, safe to ignore.
                }
            }

            await _openState.SetValueAsync(false);
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Closes all menus in the hierarchy, starting from the top-most parent.
        /// </summary>
        /// <remarks>
        /// This is useful for dismissing all open menus with a single action, such as clicking outside the menu area.
        /// </remarks>
        public async Task CloseAllMenusAsync()
        {
            var top = GetRootMenu();

            // Close the top-most menu, which will cascade down to close all its children.
            await top.CloseMenuAsync();

            // Return focus to the menu
            await top.FocusActivatorAsync();
        }

        internal MudMenu GetRootMenu() => ParentMenu?.GetRootMenu() ?? this;

        internal object? BeginItemClick()
        {
            if (_pendingItemAction is not null)
                return null;

            _pendingItemAction = new object();
            return _pendingItemAction;
        }

        internal async ValueTask HideItemClickPopoversAsync(object action, bool fromKeyboard)
        {
            if (fromKeyboard)
            {
                // Moving focus during Enter can send the activator a synthetic click from the same key.
                _lastKeyboardActivation = TimeProvider.GetUtcNow();
                await FocusActivatorAsync();
            }

            if (_pendingItemAction != action || _disposed)
                return;

            RenderItemClickVisibility();
            var wrapperIds = new List<string>();
            CollectOpenMenuIds(wrapperIds);

            _pendingItemWrapperIds = wrapperIds;
            // Apply visibility before the callback can call window.print().
            // In WebAssembly, synchronous interop keeps the pointer's browser activation.
            await SetMenuActionHiddenAsync(wrapperIds, true);
        }

        private async ValueTask SetMenuActionHiddenAsync(List<string> wrapperIds, bool hidden)
        {
            try
            {
                if (JsRuntime is IJSInProcessRuntime inProcess)
                    inProcess.InvokeVoid("mudPopover.setMenuActionHidden", wrapperIds, hidden);
                else
                    await JsRuntime.InvokeVoidAsync("mudPopover.setMenuActionHidden", wrapperIds, hidden);
            }
            catch (JSException)
            {
                // Rendering still updates the menu when the browser interop is unavailable.
            }
        }

        private void CollectOpenMenuIds(List<string> ids)
        {
            if (!_openState.Value)
                return;

            ids.Add(_elementId);
            foreach (var child in _subMenus)
                child.CollectOpenMenuIds(ids);
        }

        internal async Task CompleteItemClickAsync(object action)
        {
            if (_pendingItemAction == action && !_disposed)
                await CloseAllMenusAsync();
        }

        internal async Task EndItemClickAsync(object action)
        {
            if (_pendingItemAction != action)
                return;

            var wrapperIds = _pendingItemWrapperIds;
            _pendingItemWrapperIds = null;
            _pendingItemAction = null;
            if (!_disposed && _openState.Value)
                RenderItemClickVisibility();

            if (wrapperIds is not null && !_disposed)
                await SetMenuActionHiddenAsync(wrapperIds, false);
        }

        private void RenderItemClickVisibility()
        {
            CancelPendingActions();
            foreach (var child in _subMenus.Where(menu => menu._openState.Value).ToArray())
                child.RenderItemClickVisibility();

            StateHasChanged();
        }

        /// <summary>
        /// Opens the menu or updates its state if it's already open.
        /// </summary>
        /// <param name="args">
        /// <para>The event arguments for the activation event; <see cref="MouseEventArgs"/> or <see cref="TouchEventArgs"/>.</para>
        /// <para>When <see cref="PositionAtCursor"/> is <c>true</c>, the menu will be positioned at these coordinates.</para>
        /// </param>
        /// <param name="transient">If <c>true</c>, the menu will close automatically when the pointer leaves its bounds.</param>
        /// <remarks>
        /// Parents are not automatically opened when a child is opened.
        /// </remarks>
        public async Task OpenMenuAsync(EventArgs args, bool transient = false)
        {
            if (Disabled)
            {
                return;
            }

            // Prevent conflicting actions.
            CancelPendingActions();

            _isTransient = transient;

            // Set the menu position to the cursor if the event has coordinates.
            if (args is MouseEventArgs mouseEventArgs)
            {
                _openPosition = (mouseEventArgs.PageY, mouseEventArgs.PageX);
            }

            // Officially open the menu.
            await _openState.SetValueAsync(true);
            await InvokeAsync(StateHasChanged);

            // Wait for rendering to finish so the element with the ID is in the DOM
            await Task.Yield();

            // The menu can close or be removed while waiting for the render.
            if (_disposed || !_openState.Value)
            {
                return;
            }

            _keyInterceptorSubscribed = true;
            await SubscribeToMenuKeyInterceptorAsync();
        }

        /// <summary>
        /// Closes sibling menus before opening as a "mouse over" menu.
        /// It prevents multiple sub-menus at the same level from being open simultaneously when hovering.
        /// </summary>
        /// <remarks>
        /// This is called in place of <see cref="OpenMenuAsync"/> if the menu activator is implicitly rendered for the submenu.
        /// </remarks>
        protected async Task OpenSubMenuAsync(EventArgs args)
        {
            // Close siblings (and self) first.
            if (ParentMenu is not null)
            {
                var openSiblings = ParentMenu._subMenus.Where(m => m._openState.Value).ToArray();
                foreach (var sibling in openSiblings)
                {
                    await sibling.CloseMenuAsync();
                }
            }

            // Open transiently so it will close when the pointer leaves its bounds.
            await OpenMenuAsync(args, true);
        }

        // Only wire oncontextmenu when right-click actually activates this menu.
        // The no-op lambda this replaces was still a live delegate, so every menu registered a real DOM listener that did nothing, which on Blazor Server turns every right-click inside a menu into a wasted network round-trip.
        // With ActivatorContent the activator opens the menu, but the root still prevents the browser context menu, and before .NET 10 Blazor only honors that while a contextmenu listener is registered on the page.
        private EventCallback<MouseEventArgs> ContextMenuCallback => ActivationEvent switch
        {
            MouseEvent.RightClick when ActivatorContent is null => EventCallback.Factory.Create<MouseEventArgs>(this, ToggleMenuAsync),
            MouseEvent.RightClick => EventCallback.Factory.Create<MouseEventArgs>(this, _suppressContextMenuHandler ??= this.AsNonRenderingEventHandler<MouseEventArgs>(static _ => { })),
            _ => default
        };

        /// <summary>
        /// Toggles the menu's open or closed state.
        /// </summary>
        /// <param name="args">
        /// <para>The event arguments for the activation event; <see cref="MouseEventArgs"/> or <see cref="TouchEventArgs"/>.</para>
        /// <para>When <see cref="PositionAtCursor"/> is <c>true</c>, the menu will be positioned at these coordinates.</para>
        /// </param>
        public Task ToggleMenuAsync(EventArgs args)
        {
            if (Disabled)
            {
                return Task.CompletedTask;
            }

            if (args is MouseEventArgs mouseEventArgs)
            {
                // Determine if the click matches the expected activation event.
                // This indicates it's a synthetic click following Enter/Space
                var timeSinceKeyboard = TimeProvider.GetUtcNow() - _lastKeyboardActivation;
                if (mouseEventArgs.Detail == 0 && timeSinceKeyboard.TotalMilliseconds < 50)
                {
                    return Task.CompletedTask;
                }

                var leftClick = ActivationEvent == MouseEvent.LeftClick && mouseEventArgs.Button == 0;
                var rightClick = ActivationEvent == MouseEvent.RightClick && (mouseEventArgs.Button is -1 or 2); // oncontextmenu = -1, right click = 2.

                // Ignore invalid click types if we're using a click-based activation event.
                if (!leftClick && !rightClick && ActivationEvent != MouseEvent.MouseOver)
                {
                    return Task.CompletedTask;
                }
            }

            if (_pendingItemAction is { } action)
            {
                _focusedIndex = -1;
                return EndItemClickAsync(action);
            }

            // Toggle the menu's state; close if open, open if closed.
            return _openState.Value
                ? CloseMenuAsync()
                : OpenMenuAsync(args);
        }

        /// <summary>
        /// Determines if the menu should respond to hover events.
        /// </summary>
        /// <remarks>
        /// This prevents hover-related actions on devices that don't support traditional hovering (e.g., touchscreens).
        /// </remarks>
        private bool IsHoverable(PointerEventArgs args)
        {
            // If hover isn't explicitly enabled (or implicitly by being a submenu) there's no work to be done.
            if (ActivationEvent != MouseEvent.MouseOver && ParentMenu is null)
            {
                return false;
            }

            // The click event will conflict with this one on devices that can't hover so we'll return so we only handle one.
            if (args.PointerType is "touch" or "pen")
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Handles the pointer entering either the activator or the menu list.
        /// </summary>
        /// <remarks>
        /// This initiates a hover delay before opening the menu to provide a more forgiving user experience.
        /// </remarks>
        private async Task PointerEnterAsync(PointerEventArgs args)
        {
            _isPointerOver = true;
            _lastInteractionWasKeyboard = false;

            // Prevent conflicting actions.
            CancelPendingActions();

            if (IsItemClickPending || !IsHoverable(args))
            {
                return;
            }

            if (MudGlobal.MenuDefaults.HoverDelay > 0)
            {
                _hoverCts = new();

                try
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(MudGlobal.MenuDefaults.HoverDelay), TimeProvider, _hoverCts.Token);
                }
                catch (TaskCanceledException)
                {
                    // Hover action was canceled, meaning another action (like moving the pointer away) occurred.
                    return;
                }
            }

            if (!_openState.Value)
            {
                await OpenSubMenuAsync(args);
            }
        }

        /// <summary>
        /// Handles the pointer leaving either the activator or the menu list.
        /// </summary>
        /// <remarks>
        /// This introduces a delay before closing the menu to allow smooth transitions between nested menus.
        /// </remarks>
        private async Task PointerLeaveAsync(PointerEventArgs args)
        {
            _isPointerOver = false;

            // Prevent conflicting actions.
            CancelPendingActions();

            // Only close if the menu is transient (e.g. hover-activated) and is hoverable.
            if (IsItemClickPending || !_isTransient || !IsHoverable(args))
            {
                return;
            }

            // Add a delay if one is configured.
            if (MudGlobal.MenuDefaults.HoverDelay > 0)
            {
                _leaveCts = new();

                try
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(MudGlobal.MenuDefaults.HoverDelay), TimeProvider, _leaveCts.Token);
                }
                catch (TaskCanceledException)
                {
                    // Leave action was canceled, meaning the pointer re-entered the menu area.
                    return;
                }
            }

            // Close the menu only if the pointer is no longer over this menu or any of its sub-menus.
            if (!HasPointerOver(this))
            {
                await CloseMenuAsync();
            }
        }

        /// <summary>
        /// Recursively checks if the pointer is currently over this menu or any of its sub-menus.
        /// </summary>
        /// <remarks>
        /// This is crucial for determining when to close hover-activated menus.
        /// </remarks>
        protected bool HasPointerOver(MudMenu menu)
        {
            if (menu._isPointerOver)
                return true;

            // Recursively check all child submenus.
            return menu._subMenus.Any(HasPointerOver);
        }

        /// <summary>
        /// Cancels any pending hover or leave actions.
        /// </summary>
        /// <remarks>
        /// This is called when a new menu action is initiated, preventing conflicting or stale operations.
        /// </remarks>
        private void CancelPendingActions()
        {
            // ReSharper disable MethodHasAsyncOverload
            // Cancels any ongoing hover-to-open or leave-to-close delays.
            _leaveCts?.Cancel();
            _hoverCts?.Cancel();
            // ReSharper restore MethodHasAsyncOverload
        }

        /// <summary>
        /// Disposes managed and unmanaged resources.
        /// </summary>
        /// <param name="disposing">Indicates if managed resources should be disposed.</param>
        protected virtual void Dispose(bool disposing)
        {
            // Idempotent: a second Dispose() (e.g. user code disposing a @ref before the
            // renderer tears the component down) must not re-run cleanup such as Cancel() on
            // an already-disposed CancellationTokenSource.
            if (_disposed)
                return;

            // Set before cleanup so any in-flight async callback (e.g. the fire-and-forget
            // focus calls in TrackKeyboardInteraction, or a queued OnAfterRenderAsync)
            // short-circuits instead of running JS interop against the detached DOM. See #12184.
            _disposed = true;

            if (disposing)
            {
                _hoverCts?.Cancel();
                _hoverCts?.Dispose();

                _leaveCts?.Cancel();
                _leaveCts?.Dispose();

                ParentMenu?.UnregisterChild(this);

                // A menu removed while open, such as by navigating away, never runs CloseMenuAsync.
                if (_keyInterceptorSubscribed)
                {
                    _ = KeyInterceptorService.UnsubscribeAsync(_elementId);
                }
            }
        }

        /// <summary>
        /// Releases resources used by the component.
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Handles keyboard navigation and interaction logic within the menu. including arrow keys,
        /// enter/space to select or open submenus, tab to close and move focus, and escape to close.
        /// </summary>
        private async Task HandleKeyDownAsync(KeyboardEventArgs e)
        {
            if (IsItemClickPending)
                return;

            if (e.Key == "ArrowDown" || e.Key == "ArrowUp" || e.Key == "ArrowRight" || e.Key == "ArrowLeft")
            {
                await HandleNavigationKeyAsync(e);
            }
            else if (e.Key == "Enter" || e.Key == " ")
            {
                await HandleActivationKeyAsync(e);
            }
            else if (e.Key == "Tab" || e.Key == "Escape")
            {
                await HandleDismissalKeyAsync(e);
            }
        }

        /// <summary>
        /// Handles keyboard navigation and interaction logic within the menu for arrow keys.
        /// </summary>
        private async Task HandleNavigationKeyAsync(KeyboardEventArgs e)
        {
            var items = _menuItems.Where(x => x is MudMenuItem).ToList();
            if (items.Count == 0)
                return;

            switch (e.Key)
            {
                case "ArrowDown":
                    await MoveFocusAsync(1, items.Count);
                    break;

                case "ArrowUp":
                    await MoveFocusAsync(-1, items.Count);
                    break;

                case "ArrowRight" or "ArrowLeft":
                    // Submenus open toward the inline end, which is the left side in right-to-left layouts.
                    var towardSubmenu = GetRightToLeft() ? "ArrowLeft" : "ArrowRight";
                    await (e.Key == towardSubmenu ? HandleArrowRightAsync() : HandleArrowLeftAsync());
                    break;
            }
        }

        /// <summary>
        /// Moves focus up or down in the menu.
        /// </summary>
        private Task MoveFocusAsync(int direction, int itemCount)
        {
            _focusedIndex = (_focusedIndex + direction + itemCount) % itemCount;

            return FocusItemAsync(_focusedIndex);
        }

        /// <summary>
        /// Handles the ArrowRight key (ArrowLeft in right-to-left layouts) - opens submenu or invokes click.
        /// </summary>
        private async Task HandleArrowRightAsync()
        {
            if (_focusedIndex >= 0 && _focusedIndex < _menuItems.Count)
            {
                var currentItem = _menuItems[_focusedIndex];

                switch (currentItem)
                {
                    case MudMenuItem menuItem:
                        var submenu = FindSubmenuForItem(menuItem);
                        if (submenu != null)
                        {
                            await submenu.OpenSubMenuAsync(EventArgs.Empty);
                        }
                        else if (!menuItem.GetDisabled())
                        {
                            await menuItem.OnClick.InvokeAsync(new MouseEventArgs());
                        }
                        break;

                    case MudMenu menu:
                        await menu.OpenSubMenuAsync(EventArgs.Empty);
                        break;
                }
            }
        }

        /// <summary>
        /// Handles the ArrowLeft key (ArrowRight in right-to-left layouts) - closes current submenu or all menus.
        /// </summary>
        private async Task HandleArrowLeftAsync()
        {
            // Exit to parent menu if this is a submenu
            if (ParentMenu != null)
            {
                await CloseMenuAsync();

                // Return focus to the parent menu
                if (ParentMenu._focusedIndex >= 0 && ParentMenu._focusedIndex < ParentMenu._menuItems.Count)
                {
                    await ParentMenu.FocusItemAsync(ParentMenu._focusedIndex);
                }
            }
            else
            {
                // Close the menu if there are no further menu items on the arrow left
                await CloseAllMenusAsync();
            }
        }

        /// <summary>
        /// Handles keyboard navigation and interaction logic within the menu and submenu for enter/space
        /// </summary>
        private async Task HandleActivationKeyAsync(KeyboardEventArgs e)
        {
            if (_menuItems.Count == 0)
                return;

            if (!_lastInteractionWasKeyboard)
            {
                await OpenMenuAsync(e);
            }

            if (_focusedIndex >= 0 && _focusedIndex < _menuItems.Count)
            {
                var currentItem = _menuItems[_focusedIndex];

                // Handle different item types
                switch (currentItem)
                {
                    case MudMenuItem menuItem:
                        // If this item has a submenu, open it instead of invoking click
                        var submenu = FindSubmenuForItem(menuItem);
                        if (submenu != null)
                        {
                            submenu._lastKeyboardActivation = TimeProvider.GetUtcNow();
                            submenu._lastInteractionWasKeyboard = true;
                            await submenu.OpenSubMenuAsync(EventArgs.Empty);
                        }
                        else
                        {
                            await menuItem.OnKeyboardActivationAsync();
                            _lastInteractionWasKeyboard = false;
                        }
                        break;

                    case MudMenu menu:
                        // For MudMenu items, always open the submenu
                        menu._lastKeyboardActivation = TimeProvider.GetUtcNow();
                        menu._lastInteractionWasKeyboard = true;
                        await menu.OpenSubMenuAsync(EventArgs.Empty);
                        break;
                }
            }
        }

        /// <summary>
        /// Handles keyboard navigation and interaction logic within the menu for tab to close and move focus, and escape to close.
        /// </summary>
        private async Task HandleDismissalKeyAsync(KeyboardEventArgs e)
        {
            if (_menuItems.Count == 0)
                return;

            if (e.Key == "Tab")
            {
                await CloseAllMenusAsync();
            }
            else if (e.Key == "Escape")
            {
                // Close current menu or all menus if at top level
                if (ParentMenu != null)
                {
                    await CloseMenuAsync();
                    if (ParentMenu._focusedIndex >= 0 && ParentMenu._focusedIndex < ParentMenu._menuItems.Count)
                    {
                        await ParentMenu.FocusItemAsync(ParentMenu._focusedIndex);
                    }
                }
                else
                {
                    await CloseAllMenusAsync();
                }
            }
        }

        /// <summary>
        /// Runs after component rendering. If the menu is open and no item is focused,
        /// it automatically focuses the first enabled item in the list.
        /// </summary>
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender);

            // The component may have been torn down (e.g. navigation) before this async
            // callback runs; don't touch the DOM if so. See issue #12184.
            if (_disposed)
                return;

            if (IsExpanded && _focusedIndex == -1)
            {
                // Focus the container first. This makes the menu "listen" for keys.
                // The element can be detached between this render and the focus interop call
                // (rapid open/close, navigation), which throws "Unable to focus an invalid
                // element" on WebView hosts. Guard it like FocusActivatorAsync does. See #12184.
                if (_menuWrapperRef.Context is not null)
                {
                    try
                    {
                        await _menuWrapperRef.FocusAsync(preventScroll: true);
                    }
                    catch (JSException)
                    {
                        // Element already gone from the DOM, safe to ignore.
                    }
                }

                // Check if opened with keyboard and focus the first item.
                // The popover has not been placed yet, so letting the browser scroll to the item would jump the page.
                if (_lastInteractionWasKeyboard && _menuItems.Count > 0)
                {
                    // An arrow key may have moved to an item while the container was being focused.
                    if (_focusedIndex == -1)
                    {
                        _focusedIndex = 0;
                    }

                    await FocusItemAsync(_focusedIndex, preventScroll: true);
                }
            }
        }

        /// <summary>
        /// Registers a new menu item or submenu with the current menu.
        /// Ensures the item is only added once
        /// </summary>
        internal void RegisterItem(object item)
        {
            if (_registeredItems.Add(item))
            {
                _menuItems.Add(item);
            }
        }

        /// <summary>
        /// Sets focus to the menu item at the specified index, if the index is valid.
        /// </summary>
        /// <param name="index">The index of the item to focus.</param>
        /// <param name="preventScroll">Keeps the browser from scrolling the item into view.</param>
        internal async Task FocusItemAsync(int index, bool preventScroll = false)
        {
            // Reached from every keyboard navigation path, including the fire-and-forget calls
            // in TrackKeyboardInteraction. Don't touch the DOM after disposal. See issue #12184.
            if (_disposed)
                return;

            if (index >= 0 && index < _menuItems.Count)
            {
                var item = _menuItems[index];

                // Retrieves the cref ElementRef associated with a menu item or submenu to allow focus control.
                ElementReference elementRef = item switch
                {
                    MudMenuItem menuItem => menuItem.ElementReference,
                    MudMenu menu => menu._menuItemActivator?.ElementReference ?? default,
                    _ => default
                };

                if (elementRef.Context is not null)
                {
                    try
                    {
                        await elementRef.FocusAsync(preventScroll);
                    }
                    catch (JSException)
                    {
                        // Element already gone from the DOM (closed/navigated mid-focus), safe to ignore.
                    }
                }
            }
        }

        /// <summary>
        /// Subscribes to keyboard events for this menu using the <see cref="KeyInterceptorService"/>,
        /// preventing default browser scrolling behaviour for certain keys.
        /// </summary>
        private Task SubscribeToMenuKeyInterceptorAsync()
        {
            // Subscribe key interceptor to prevent default scrolling
            var options = new KeyInterceptorOptions(
                "mud-list",
                [
                    // prevent scrolling page
                    new("ArrowDown", preventDown: "key+none"),
                    new("ArrowUp", preventDown: "key+none"),
                ]);
            return KeyInterceptorService.SubscribeAsync(_elementId, options, keyDown: HandleKeyDownAsync);
        }

        /// <summary>
        /// Focuses the activator element that opened this menu. This could be a button,
        /// icon button, or another menu item depending on the context.
        /// </summary>
        private async Task FocusActivatorAsync()
        {
            try
            {
                if (ParentMenu is null)
                {
                    if (_buttonActivator is not null)
                    {
                        await _buttonActivator.FocusAsync();
                    }
                    else if (_iconButtonActivator is not null)
                    {
                        await _iconButtonActivator.FocusAsync();
                    }
                    else if (_customActivatorRef.Context is not null)
                    {
                        await _customActivatorRef.FocusAsync();
                    }
                }
                else
                {
                    if (_menuItemActivator is not null)
                    {
                        await _menuItemActivator.ElementReference.FocusAsync();
                    }
                }
            }
            catch (JSException)
            {
                // No focus added - menu closed without focusing, as the element is likely gone from the DOM.
            }
        }

        /// <summary>
        /// Finds the submenu associated with a given menu item by checking the _subMenus collection.
        /// </summary>
        private MudMenu? FindSubmenuForItem(MudMenuItem menuItem)
        {
            return _subMenus.FirstOrDefault(submenu => submenu._menuItemActivator == menuItem);
        }

        /// <summary>
        /// Track whether the menu is selected or not and move to the correct position on Arrow Up/Down
        /// </summary>
        /// <param name="e"></param>
        private Task TrackKeyboardInteraction(KeyboardEventArgs e)
        {
            // Escape would unmount the hidden item before its action completes.
            if (IsItemClickPending)
                return Task.CompletedTask;

            switch (e.Key)
            {
                // The activator sits outside the popover, so its keys never reach HandleKeyDownAsync.
                // Without this, Escape after opening with the mouse would leave the menu open.
                case "Escape" when ParentMenu is null && _openState.Value:
                    return CloseMenuAsync();

                case "Enter" or " " or "ArrowDown" or "ArrowUp" or "ArrowRight" or "ArrowLeft":
                    break;

                // Other keys, such as modifiers or Tab, aren't a request to move into the menu.
                // Counting them would make the next render pull focus off the activator.
                default:
                    return Task.CompletedTask;
            }

            _lastInteractionWasKeyboard = true;

            if (_openState.Value && _focusedIndex == -1 && _menuItems.Count > 0)
            {
                if (e.Key == "ArrowDown")
                {
                    _focusedIndex = 0;
                    _ = InvokeAsync(() => FocusItemAsync(_focusedIndex));
                }
                else if (e.Key == "ArrowUp")
                {
                    // A submenu's activator item registers too, after the other items, so count only the submenu itself.
                    // A submenu without an activator item can't be focused.
                    var activators = _menuItems.OfType<MudMenu>().Select(x => x._menuItemActivator).ToList<object?>();
                    _focusedIndex = _menuItems.FindLastIndex(x => x is MudMenu menu ? menu._menuItemActivator is not null : !activators.Contains(x));
                    _ = InvokeAsync(() => FocusItemAsync(_focusedIndex));
                }
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// Handle activator keydown when activator content is added to the menu/submenus. 
        /// </summary>
        /// <param name="e"></param>
        private async Task HandleActivatorKeydown(KeyboardEventArgs e)
        {
            if (e.Key == "Enter" || e.Key == " ")
            {
                _lastInteractionWasKeyboard = true;
                _lastKeyboardActivation = TimeProvider.GetUtcNow();

                await ToggleMenuAsync(e);
            }
        }
    }
}
