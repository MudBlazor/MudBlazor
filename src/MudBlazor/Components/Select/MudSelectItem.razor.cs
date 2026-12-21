using Microsoft.AspNetCore.Components;
using MudBlazor.State;
using MudBlazor.Utilities;

namespace MudBlazor
{
    /// <summary>
    /// A selectable option displayed within a <see cref="MudSelect{T}"/> component.
    /// </summary>
    /// <typeparam name="T">The type of value linked to this item.  Must be the same type as the parent <see cref="MudSelect{T}"/>.</typeparam>
    /// <seealso cref="MudSelect{T}"/>
    public partial class MudSelectItem<T> : MudComponentBase, IDisposable
    {
        private MudSelectContext<T>? _context;
        private MudSelectContext<T>? _shadowContext;
        private IDisposable? _selectionSubscription;
        private Func<Task>? _onClickEventHandler;

        private Func<Task> OnClickEventHandler =>
            _onClickEventHandler ??= this.AsNonRenderingEventHandler(OnClickHandleAsync);

        private string GetCssClasses() => new CssBuilder()
            .AddClass(Class)
            .Build();

        internal string ItemId { get; } = Identifier.Create();

        /// <summary>
        /// Builds fallback accessibility attributes for the rendered option element.
        /// </summary>
        /// <remarks>
        /// Option semantics come from this item's selection state rather than the popup's temporary active item.
        /// </remarks>
        private Dictionary<string, object?> GetUserAttributes()
        {
            var attributes = new Dictionary<string, object?>(UserAttributes, StringComparer.OrdinalIgnoreCase);
            attributes.TryAdd("aria-selected", Selected ? "true" : "false");

            if (Disabled)
            {
                attributes.TryAdd("aria-disabled", "true");
            }

            return attributes;
        }

        public MudSelectItem()
        {
            using var registerScope = CreateRegisterScope();
            registerScope.RegisterParameter<IMudSelect?>(nameof(IMudSelect))
                .WithParameter(() => IMudSelect)
                .WithChangeHandler(OnMudSelectChanged);
            registerScope.RegisterParameter<IMudShadowSelect?>(nameof(IMudShadowSelect))
                .WithParameter(() => IMudShadowSelect)
                .WithChangeHandler(OnMudShadowSelectChanged);
            registerScope.RegisterParameter<T?>(nameof(Value))
                .WithParameter(() => Value)
                .WithChangeHandler(OnValueChanged)
                .WithComparer(() => (_context ?? _shadowContext)?.Comparer ?? EqualityComparer<T?>.Default);
        }

        /// <summary>
        /// The <see cref="MudSelect{T}"/> hosting this item.
        /// </summary>
        /// <remarks>
        /// This cascading parameter is used to obtain the context for registration.
        /// When this parameter changes, OnMudSelectChanged is invoked to handle
        /// registration and unregistration with the appropriate parent.
        /// </remarks>
        [CascadingParameter]
        internal IMudSelect? IMudSelect { get; set; }

        /// <summary>
        /// The shadow select used for items that only provide RenderFragments.
        /// </summary>
        /// <remarks>
        /// Shadow items (HideContent=true) are registered in a separate lookup
        /// for value-to-RenderFragment resolution when the dropdown is closed.
        /// </remarks>
        [CascadingParameter]
        internal IMudShadowSelect? IMudShadowSelect { get; set; }

        /// <summary>
        /// Select items with HideContent==true are only there to register their RenderFragment with the select but
        /// won't render and have no other purpose!
        /// </summary>
        [CascadingParameter(Name = "HideContent")]
        internal bool HideContent { get; set; }

        /// <summary>
        /// Gets the parent MudSelect component.
        /// </summary>
        internal MudSelect<T>? MudSelect => (MudSelect<T>?)IMudSelect;

        /// <summary>
        /// The custom value associated with this item.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public T? Value { get; set; }

        /// <summary>
        /// Prevents the user from interacting with this item.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.General.Behavior)]
        public bool Disabled { get; set; }

        /// <summary>
        /// The custom content within this item.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.General.Behavior)]
        public RenderFragment? ChildContent { get; set; }

        /// <summary>
        /// Whether multi-selection is enabled in the parent <see cref="MudSelect{T}"/>.
        /// </summary>
        protected bool MultiSelection => _context?.MultiSelection == true;

        /// <summary>
        /// Whether this item is selected.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This state is updated by observing the parent's selection via the context.
        /// Items subscribe to selection changes and update this state accordingly.
        /// </para>
        /// </remarks>
        internal bool Selected { get; set; }

        /// <summary>
        /// The icon to display whether this item is selected.
        /// </summary>
        /// <remarks>
        /// When <see cref="Selected"/> is <c>true</c>, the parent's <see cref="MudSelect{T}.CheckedIcon"/> is returned.  Otherwise, its <see cref="MudSelect{T}.UncheckedIcon"/>.
        /// </remarks>
        protected string? CheckBoxIcon
        {
            get
            {
                if (_context is not { MultiSelection: true } context)
                    return null;
                return Selected ? context.CheckedIcon : context.UncheckedIcon;
            }
        }

        protected string DisplayString
        {
            get
            {
                // Use the parent's ConvertValueToString which delegates to ConvertSet (handles ToStringFunc)
                return MudSelect?.ConvertValueToString(Value) ?? $"{Value}";
            }
        }

        /// <summary>
        /// Handles changes to the IMudShadowSelect cascading parameter.
        /// </summary>
        /// <remarks>
        /// This is invoked when the shadow select parent changes (e.g., when moving between different selects).
        /// It unregisters from the old parent and registers with the new one.
        /// </remarks>
        private void OnMudShadowSelectChanged(ParameterChangedEventArgs<IMudShadowSelect?> args)
        {
            if (args.LastValue?.SelectContext is MudSelectContext<T> oldContext)
            {
                oldContext.UnregisterShadowItem(this);
            }

            if (args.Value?.SelectContext is MudSelectContext<T> newContext)
            {
                _shadowContext = newContext;
                _shadowContext.RegisterShadowItem(this);
            }
        }

        /// <summary>
        /// Handles changes to the IMudSelect cascading parameter.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This is invoked when the select parent changes (e.g., when moving between different selects).
        /// It handles the complete lifecycle:
        /// </para>
        /// <list type="number">
        /// <item><description>Unsubscribes from the old parent's selection changes</description></item>
        /// <item><description>Unregisters from the old parent's context</description></item>
        /// <item><description>Registers with the new parent's context</description></item>
        /// <item><description>Subscribes to the new parent's selection changes</description></item>
        /// <item><description>Updates the initial Selected state</description></item>
        /// </list>
        /// </remarks>
        private void OnMudSelectChanged(ParameterChangedEventArgs<IMudSelect?> args)
        {
            if (args.LastValue?.SelectContext is MudSelectContext<T> oldContext)
            {
                _selectionSubscription?.Dispose();
                _selectionSubscription = null;
                oldContext.UnregisterItem(this);
            }

            if (args.Value?.SelectContext is MudSelectContext<T> newContext)
            {
                _context = newContext;

                // Register as a visible item (adds to _items, _valueLookup, and _shadowLookup)
                var isSelected = _context.RegisterItem(this);
                Selected = isSelected;

                _selectionSubscription = _context.SubscribeToSelectionChanges(OnSelectionChangedAsync);
            }
        }

        /// <summary>
        /// Handles selection changes from the parent select.
        /// </summary>
        /// <remarks>
        /// This callback is invoked when the parent's SelectedValues changes.
        /// It updates the local Selected state and triggers a re-render if needed.
        /// This replaces the OnUpdateSelectionStateFromOutside method.
        /// </remarks>
        private Task OnSelectionChangedAsync(IReadOnlyCollection<T?> selectedValues)
        {
            var oldSelected = Selected;
            Selected = selectedValues.Contains(Value);

            if (oldSelected != Selected)
            {
                // Avoid await InvokeAsync(StateHasChanged) due to a MAUI dispatcher bug:
                // https://github.com/MudBlazor/MudBlazor/issues/13009
                // This issue does not occur on other platforms (e.g., WASM, WinForms Hybrid, etc).
                StateHasChanged();
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// Handles changes to the <see cref="Value"/> parameter.
        /// </summary>
        /// <remarks>
        /// When the parent swaps the underlying data collection while Blazor reuses the same component instances
        /// (e.g. a keyless <c>@foreach</c> binding new items to existing <see cref="MudSelectItem{T}"/> positions),
        /// the value-keyed lookups in <see cref="MudSelectContext{T}"/> must be updated to avoid stale keys.
        /// </remarks>
        private void OnValueChanged(ParameterChangedEventArgs<T?> args)
        {
            _context?.OnItemValueChanged(this, args.LastValue, args.Value);
            _shadowContext?.OnShadowItemValueChanged(this, args.LastValue, args.Value);

            if (_context is not null)
            {
                //Update selected value when updated without new item creation
                Selected = _context.IsItemSelected(this);
            }
        }

        /// <summary>
        /// Handles click events on the item.
        /// </summary>
        private async Task OnClickHandleAsync()
        {
            if (MudSelect is not null)
            {
                await MudSelect.SelectOption(Value);
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Releases resources used by this component.
        /// </summary>
        protected virtual void Dispose(bool disposing)
        {
            if (!disposing)
            {
                return;
            }

            var selection = _selectionSubscription;
            var context = _context;
            var shadow = _shadowContext;

            _selectionSubscription = null;
            _context = null;
            _shadowContext = null;

            selection?.Dispose();
            context?.UnregisterItem(this);
            shadow?.UnregisterShadowItem(this);
        }
    }
}
