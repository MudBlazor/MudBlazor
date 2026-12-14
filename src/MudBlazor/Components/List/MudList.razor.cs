using Microsoft.AspNetCore.Components;
using MudBlazor.Extensions;
using MudBlazor.Interfaces;
using MudBlazor.State;
using MudBlazor.Utilities;

namespace MudBlazor
{

    /// <summary>
    /// A scrollable list for displaying text, avatars, and icons. Use lists to help users find a specific item and act on it.
    /// </summary>
    /// <remarks>
    /// This component contains an optional <see cref="MudListSubheader"/> and one or more <see cref="MudListItem{T}"/>.
    /// </remarks>
    /// <typeparam name="T">The type of item being listed.</typeparam>
    /// <seealso cref="MudListItem{T}"/>
    /// <seealso cref="MudListSubheader"/>
    public partial class MudList<T> : MudComponentBase, IDisposable
    {
        public MudList()
        {
            TopLevelList = this;
            using var registerScope = CreateRegisterScope();
            _selectedValueState = registerScope.RegisterParameter<T?>(nameof(SelectedValue))
                .WithParameter(() => SelectedValue)
                .WithEventCallback(() => SelectedValueChanged)
                .WithChangeHandler(OnSelectedValueParameterChangedAsync)
                .WithComparer(() => Comparer);
            _selectedValuesState = registerScope.RegisterParameter<IReadOnlyCollection<T>?>(nameof(SelectedValues))
                .WithParameter(() => SelectedValues)
                .WithEventCallback(() => SelectedValuesChanged)
                .WithChangeHandler(OnSelectedValuesChangedAsync)
                .WithComparer(() => Comparer, x => new CollectionComparer<T>(x));
            registerScope.RegisterParameter<IEqualityComparer<T?>>(nameof(Comparer))
                .WithParameter(() => Comparer)
                .WithChangeHandler(OnComparerChangedAsync);
            registerScope.RegisterParameter<SelectionMode>(nameof(SelectionMode))
                .WithParameter(() => SelectionMode)
                .WithChangeHandler(UpdateSelection);
            registerScope.RegisterParameter<bool>(nameof(Dense))
                .WithParameter(() => Dense)
                .WithChangeHandler(Update);
            registerScope.RegisterParameter<bool>(nameof(Disabled))
                .WithParameter(() => Disabled)
                .WithChangeHandler(Update);
            registerScope.RegisterParameter<bool>(nameof(ReadOnly))
                .WithParameter(() => ReadOnly)
                .WithChangeHandler(Update);
            registerScope.RegisterParameter<bool>(nameof(Gutters))
                .WithParameter(() => Gutters)
                .WithChangeHandler(Update);
        }

        private readonly ParameterState<T?> _selectedValueState;
        private readonly ParameterState<IReadOnlyCollection<T>?> _selectedValuesState;

        private readonly List<MudListItem<T>> _items = [];
        private readonly HashSet<MudList<T>> _childLists = new();
        private HashSet<MudListItem<T>>? _parentItems;
        private HashSet<T> _selection = new();
        private MudListItem<T>? _activeItem;
        private bool _hasSingleSelection;
        private bool _disposed;
        internal MudList<T> TopLevelList { get; private set; }

        /// <summary>
        /// Whether this list uses tree semantics because a top-level item owns a nested list.
        /// </summary>
        /// <remarks>
        /// An option allows no <c>aria-expanded</c> and a listbox allows no nested listbox, so expandable items need the tree pattern (#13981).
        /// </remarks>
        internal bool IsTree => TopLevelList._parentItems?.Count > 0;

        /// <summary>
        /// Whether a single selection actually exists, as opposed to <see cref="SelectedValue"/> merely sitting at its default.
        /// </summary>
        /// <remarks>
        /// <c>default(T)</c> is <c>null</c> for reference types but a real value for value types, so an unsupplied <see cref="SelectedValue"/> would otherwise select whichever item happens to equal it, such as an enum's <c>0</c> member (#13358).
        /// Read from the top-level list because nested lists never receive <see cref="SelectedValue"/> themselves.
        /// </remarks>
        private bool HasSingleSelection => TopLevelList._hasSingleSelection;

        /// <inheritdoc />
        public override Task SetParametersAsync(ParameterView parameters)
        {
            // Distinguishes "SelectedValue was never supplied" from "SelectedValue was supplied and happens to be default(T)".
            if (parameters.TryGetValue<T?>(nameof(SelectedValue), out _))
            {
                _hasSingleSelection = true;
            }

            return base.SetParametersAsync(parameters);
        }

        protected string Classname =>
            new CssBuilder("mud-list")
                .AddClass("mud-list-padding", Padding)
                .AddClass(Class)
                .Build();

        [CascadingParameter]
        protected MudList<T>? ParentList { get; set; }

        /// <summary>
        /// The color of the selected list item.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Color.Primary"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.List.Appearance)]
        public Color Color { get; set; } = Color.Primary;

        /// <summary>
        /// The color of checkboxes when <see cref="SelectionMode"/> is <see cref="SelectionMode.MultiSelection"/>.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Color.Default"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Selecting)]
        public Color CheckBoxColor { get; set; } = Color.Default;

        /// <summary>
        /// The content within this list.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public RenderFragment? ChildContent { get; set; }

        /// <summary>
        /// Prevents list items from being selected.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.List.Selecting)]
        public bool ReadOnly { get; set; }

        /// <summary>
        /// Applies vertical padding to this list.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.List.Appearance)]
        public bool Padding { get; set; }

        /// <summary>
        /// Uses less vertical space for list items.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.List.Appearance)]
        public bool Dense { get; set; }

        /// <summary>
        /// Applies left and right padding to all list items.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>true</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.List.Appearance)]
        public bool Gutters { get; set; } = true;

        /// <summary>
        /// Prevents any list item from being clicked.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public bool Disabled { get; set; }

        /// <summary>
        /// Controls how list items are selected.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="SelectionMode.SingleSelection"/>.<br />
        /// Use <see cref="SelectionMode.SingleSelection"/> to select one list item at a time.<br />
        /// Use <see cref="SelectionMode.MultiSelection"/> to allow selecting multiple list items.<br />
        /// Use <see cref="SelectionMode.ToggleSelection"/> to toggle selections on and off when clicked.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Selecting)]
        public SelectionMode SelectionMode { get; set; } = SelectionMode.SingleSelection;

        /// <summary>
        /// The currently selected value.
        /// </summary>
        /// <remarks>
        /// This value is updated when <see cref="SelectionMode"/> is <see cref="SelectionMode.SingleSelection"/>.
        /// </remarks>
        [Parameter, ParameterState]
        [Category(CategoryTypes.List.Selecting)]
        public T? SelectedValue { get; set; }

        /// <summary>
        /// Occurs when <see cref="SelectedValue"/> has changed.
        /// </summary>
        /// <remarks>
        /// This event occurs when <see cref="SelectionMode"/> is <see cref="SelectionMode.SingleSelection"/>.
        /// </remarks>
        [Parameter]
        public EventCallback<T?> SelectedValueChanged { get; set; }

        /// <summary>
        /// The currently selected values.
        /// </summary>
        /// <remarks>
        /// This value is updated when <see cref="SelectionMode"/> is <see cref="SelectionMode.MultiSelection"/>.
        /// </remarks>
        [Parameter, ParameterState]
        [Category(CategoryTypes.List.Selecting)]
        public IReadOnlyCollection<T>? SelectedValues { get; set; }

        /// <summary>
        /// Occurs when <see cref="SelectedValues"/> has changed.
        /// </summary>
        /// <remarks>
        /// This event occurs when <see cref="SelectionMode"/> is <see cref="SelectionMode.MultiSelection"/>.
        /// </remarks>
        [Parameter]
        public EventCallback<IReadOnlyCollection<T>?> SelectedValuesChanged { get; set; }

        /// <summary>
        /// The comparer used to see if two list items are equal.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="EqualityComparer{T}.Default"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Selecting)]
        public IEqualityComparer<T?> Comparer { get; set; } = EqualityComparer<T?>.Default;

        /// <summary>
        /// The icon to use for checked checkboxes when <see cref="SelectionMode"/> is <see cref="SelectionMode.MultiSelection"/>.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Icons.Material.Filled.CheckBox"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Selecting)]
        public string CheckedIcon { get; set; } = Icons.Material.Filled.CheckBox;

        /// <summary>
        /// The icon to use for unchecked checkboxes when <see cref="SelectionMode"/> is <see cref="SelectionMode.MultiSelection"/>.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Icons.Material.Filled.CheckBoxOutlineBlank"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Selecting)]
        public string UncheckedIcon { get; set; } = Icons.Material.Filled.CheckBoxOutlineBlank;

        protected override void OnInitialized()
        {
            base.OnInitialized();
            if (ParentList is not null)
            {
                TopLevelList = ParentList.TopLevelList;
                ParentList.Register(this);
            }
        }

        protected override void OnAfterRender(bool firstRender)
        {
            base.OnAfterRender(firstRender);
            if (firstRender && TopLevelList == this)
            {
                if (SelectionMode == SelectionMode.MultiSelection)
                {
                    UpdateSelectedItems(_selection);
                }
                else
                {
                    UpdateSelectedItem(_selectedValueState);
                }

                if (EnsureActiveItem() is not null)
                {
                    StateHasChanged();
                }
            }
        }

        internal void Update()
        {
            StateHasChanged();
            foreach (var item in _items)
                ((IMudStateHasChanged)item).StateHasChanged();
            foreach (var list in _childLists)
                list.Update();
        }

        /// <summary>
        /// Called when the SelectedValue parameter was changed outside the component
        /// </summary>
        private Task OnSelectedValueParameterChangedAsync(ParameterChangedEventArgs<T?> args)
        {
            return SetSelectedValueAsync(args.Value);
        }

        /// <summary>
        /// Called when the SelectedValues parameter was changed outside the component
        /// </summary>
        private void OnSelectedValuesChangedAsync(ParameterChangedEventArgs<IReadOnlyCollection<T>?> arg)
        {
            SetSelectedValues(arg.Value ?? Array.Empty<T>());
        }

        private void SetSelectedValues(IReadOnlyCollection<T> values)
        {
            _selection = new HashSet<T>(values, Comparer);
            UpdateSelectedItems(_selection);
        }

        private async Task OnComparerChangedAsync(ParameterChangedEventArgs<IEqualityComparer<T?>> args)
        {
            if (SelectionMode == SelectionMode.MultiSelection)
            {
                SetSelectedValues(new HashSet<T>(_selection, args.Value));
                await _selectedValuesState.SetValueAsync(_selection.ToList()); // note: ToList is essential here!
                return;
            }
            // single and toggle-selection
            UpdateSelectedItem(_selectedValueState);
        }

        internal async Task RegisterAsync(MudListItem<T> item)
        {
            // Items register once, from OnInitializedAsync, so checking for a duplicate would only make mounting n items cost n².
            _items.Add(item);
            if (TopLevelList.SelectionMode == SelectionMode.MultiSelection && item.GetValue() is { } value && TopLevelList._selection.Contains(value))
            {
                item.SetSelected(true);
            }

            if (HasSingleSelection && _selectedValueState.Value is not null && Equals(item.GetValue(), _selectedValueState.Value))
            {
                item.SetSelected(true);
                SetActiveItem(item);
                await _selectedValueState.SetValueAsync(item.GetValue());
                return;
            }

            if (_activeItem is null && item.IsEnabled())
            {
                _activeItem = item;
            }
        }

        internal void Unregister(MudListItem<T> item)
        {
            if (!_items.Remove(item))
            {
                return;
            }

            SetOwnsNestedList(item, false);

            if (ReferenceEquals(_activeItem, item))
            {
                _activeItem = null;
                var next = EnsureActiveItem();
                if (TopLevelList == this && !_disposed)
                {
                    // Removing an item doesn't render the others, so the one that takes over the Tab stop has to render itself.
                    ((IMudStateHasChanged?)next)?.StateHasChanged();
                }
            }
        }

        /// <summary>
        /// Records whether a top-level item owns a nested list, which decides <see cref="IsTree"/>.
        /// </summary>
        /// <remarks>
        /// Items report this from <c>OnParametersSet</c>, so a <see cref="MudListItem{T}.NestedList"/> that appears or goes away later is tracked too.
        /// </remarks>
        internal void SetOwnsNestedList(MudListItem<T> item, bool ownsNestedList)
        {
            if (TopLevelList != this)
            {
                return;
            }

            var wasTree = IsTree;
            if (ownsNestedList)
            {
                _parentItems ??= [];
                _parentItems.Add(item);
            }
            else
            {
                _parentItems?.Remove(item);
            }

            if (wasTree != IsTree && !_disposed)
            {
                // The container and any items that already rendered still carry the old roles.
                Update();
            }
        }

        internal void Register(MudList<T> child)
        {
            _childLists.Add(child);
        }

        internal void Unregister(MudList<T> child)
        {
            _childLists.Remove(child);
        }

        internal bool GetDisabled() => Disabled || (ParentList?.Disabled ?? false);

        internal bool GetReadOnly() => ReadOnly || (ParentList?.ReadOnly ?? false);

        internal async Task SetSelectedValueAsync(T? value)
        {
            var hadSelection = TopLevelList._hasSingleSelection;
            var valueUnchanged = Comparer.Equals(_selectedValueState.Value, value);

            // Selecting from within the list establishes a selection even when SelectedValue was never supplied.
            TopLevelList._hasSingleSelection = true;
            await _selectedValueState.SetValueAsync(value);

            // Going from nothing selected to selected is a change even when the value itself did not move, which is what happens when the chosen item equals default(T).
            // The parameter state suppresses its callback on an unchanged value, so raise it here or an event-only consumer would never hear about the selection it can now see.
            if (!hadSelection && valueUnchanged)
            {
                await SelectedValueChanged.InvokeAsync(value);
            }

            // Find and update selected item based on value
            UpdateSelectedItem(value);
        }

        internal async Task SelectValueAsync(T? value)
        {
            if (SelectionMode != SelectionMode.MultiSelection)
            {
                return;
            }
            // #13232: a null value can't be tracked in SelectedValues; fail loudly instead of silently ignoring the click.
            if (value is null)
            {
                throw new InvalidOperationException($"{nameof(MudListItem<T>)} requires {nameof(MudListItem<T>.Value)} to be set for multi-selection.");
            }
            _selection.Add(value);
            UpdateSelectedItems(_selection);
            await _selectedValuesState.SetValueAsync(_selection.ToList()); // note: ToList is essential here!
        }

        internal async Task DeselectValueAsync(T? value)
        {
            if (SelectionMode != SelectionMode.MultiSelection || value is null)
            {
                return;
            }
            _selection.Remove(value);
            UpdateSelectedItems(_selection);
            await _selectedValuesState.SetValueAsync(_selection.ToList()); // note: ToList is essential here!
        }

        internal void UpdateSelection()
        {
            StateHasChanged();
            if (SelectionMode == SelectionMode.MultiSelection)
            {
                UpdateSelectedItems(new HashSet<T>(TopLevelList.GetState<IReadOnlyCollection<T>?>(nameof(TopLevelList.SelectedValues)) ?? Array.Empty<T>(), Comparer));
            }
            else
            {
                UpdateSelectedItem(TopLevelList.GetState<T?>(nameof(TopLevelList.SelectedValue)));
            }
            foreach (var childList in _childLists.ToArray())
                childList.UpdateSelection();
        }

        /// <summary>
        /// Updates items and child lists with the current single selection
        /// </summary>
        private void UpdateSelectedItem(T? value)
        {
            MudListItem<T>? selectedItem = null;
            var hasSelection = HasSingleSelection;
            foreach (var item in _items.ToArray())
            {
                var selected = hasSelection && value is not null && Comparer.Equals(value, item.GetValue());
                item.SetSelected(selected);
                if (selected)
                {
                    selectedItem = item;
                }
            }
            foreach (var childList in _childLists.ToArray())
            {
                childList.UpdateSelectedItem(value);
            }

            if (selectedItem is not null)
            {
                SetActiveItem(selectedItem);
                return;
            }

            EnsureActiveItem();
        }

        /// <summary>
        /// Updates items and child lists with the current multi selection
        /// </summary>
        internal void UpdateSelectedItems(HashSet<T> selection)
        {
            foreach (var listItem in _items.ToArray())
            {
                var itemValue = listItem.GetValue();
                var selected = itemValue is not null && selection.Contains(itemValue);
                listItem.SetSelected(selected);
            }
            foreach (var childList in _childLists.ToArray())
            {
                childList.SetSelectedValues(selection);
            }

            EnsureActiveItem();
        }

        internal bool IsInteractive() => !GetReadOnly();

        internal bool IsTabbable(MudListItem<T> item)
        {
            if (TopLevelList != this)
            {
                return TopLevelList.IsTabbable(item);
            }

            if (!IsInteractive() || !item.IsEnabled())
            {
                return false;
            }

            return ReferenceEquals(EnsureActiveItem(), item);
        }

        internal void SetActiveItem(MudListItem<T> item)
        {
            // Only an enabled item of the outermost list can hold the Tab stop, so any other item leaves it where it is.
            // An item that is disabled only because the whole list is disabled is still recorded, for when the list is enabled again.
            if (TopLevelList != this || item.Disabled || ReferenceEquals(_activeItem, item))
            {
                return;
            }

            var previous = _activeItem;
            _activeItem = item;
            ((IMudStateHasChanged?)previous)?.StateHasChanged();
            ((IMudStateHasChanged)item).StateHasChanged();
        }

        internal async Task FocusAdjacentItemAsync(MudListItem<T> currentItem, int direction)
        {
            var currentIndex = _items.IndexOf(currentItem);
            if (currentIndex >= 0 && currentItem.IsEnabled())
            {
                for (var index = currentIndex + direction; index >= 0 && index < _items.Count; index += direction)
                {
                    if (_items[index].IsEnabled())
                    {
                        await _items[index].FocusAsync();
                        return;
                    }
                }

                await currentItem.FocusAsync();
                return;
            }

            var boundaryIndex = direction > 0 ? 0 : _items.Count - 1;
            for (; boundaryIndex >= 0 && boundaryIndex < _items.Count; boundaryIndex += direction)
            {
                if (_items[boundaryIndex].IsEnabled())
                {
                    await _items[boundaryIndex].FocusAsync();
                    return;
                }
            }
        }

        internal async Task FocusBoundaryItemAsync(bool first)
        {
            var item = first ? _items.Find(x => x.IsEnabled()) : _items.FindLast(x => x.IsEnabled());
            if (item is not null)
            {
                await item.FocusAsync();
            }
        }

        private MudListItem<T>? EnsureActiveItem()
        {
            if (TopLevelList != this)
            {
                return TopLevelList.EnsureActiveItem();
            }

            // While the whole list is disabled, no item is tabbable, but the recorded one is kept for when the list is enabled again.
            if (_activeItem is { Disabled: false } && _items.Contains(_activeItem))
            {
                return _activeItem;
            }

            _activeItem = _items.FirstOrDefault(x => x.IsEnabled());
            return _activeItem;
        }

        /// <summary>
        /// Builds fallback accessibility attributes for the list container.
        /// </summary>
        /// <remarks>
        /// <see cref="MudList{T}"/> derives its container semantics from its selection behavior and nesting.
        /// </remarks>
        private Dictionary<string, object?> GetUserAttributes()
        {
            var attributes = new Dictionary<string, object?>(UserAttributes, StringComparer.OrdinalIgnoreCase);
            attributes.TryAdd("role", GetRole());

            // A nested group can't carry aria-multiselectable, so only the outermost container does.
            if (!GetReadOnly() && ParentList is null && SelectionMode == SelectionMode.MultiSelection)
            {
                attributes.TryAdd("aria-multiselectable", "true");
            }

            return attributes;
        }

        private string GetRole()
        {
            if (GetReadOnly())
            {
                return "list";
            }

            if (ParentList is not null)
            {
                return "group";
            }

            return IsTree ? "tree" : "listbox";
        }

        /// <summary>
        /// Releases resources used by this component.
        /// </summary>
        public void Dispose()
        {
            _disposed = true;
            ParentList?.Unregister(this);
        }
    }
}
