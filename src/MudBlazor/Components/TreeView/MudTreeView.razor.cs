using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using MudBlazor.Extensions;
using MudBlazor.State;
using MudBlazor.Utilities;

namespace MudBlazor
{
    /// <summary>
    /// An extensively customizable tree view component for displaying hierarchical data, featuring item selection, lazy-loading, and templating support.
    /// </summary>
    /// <typeparam name="T">The type of item to display.</typeparam>
    /// <seealso cref="MudTreeViewItem{T}"/>
    /// <seealso cref="MudTreeViewItemToggleButton"/>
    public partial class MudTreeView<T> : MudComponentBase, IDisposable
    {
        private const float DefaultItemSize = 40f;
        private const float DefaultDenseItemSize = 26f;

        public MudTreeView()
        {
            MudTreeRoot = this;
            using var registerScope = CreateRegisterScope();
            _selectedValueState = registerScope.RegisterParameter<T?>(nameof(SelectedValue))
                .WithParameter(() => SelectedValue)
                .WithEventCallback(() => SelectedValueChanged)
                .WithChangeHandler(OnSelectedValueChangedAsync)
                .WithComparer(() => Comparer);
            _selectedValuesState = registerScope.RegisterParameter<IReadOnlyCollection<T>?>(nameof(SelectedValues))
                .WithParameter(() => SelectedValues)
                .WithEventCallback(() => SelectedValuesChanged)
                .WithChangeHandler(OnSelectedValuesChangedAsync)
                .WithComparer(() => Comparer, comparer => new CollectionComparer<T>(comparer));
            registerScope.RegisterParameter<IEqualityComparer<T?>>(nameof(Comparer))
                .WithParameter(() => Comparer)
                .WithChangeHandler(OnComparerChangedAsync);
            registerScope.RegisterParameter<SelectionMode>(nameof(SelectionMode))
                .WithParameter(() => SelectionMode)
                .WithChangeHandler(OnParameterChangedAsync);
            registerScope.RegisterParameter<bool>(nameof(TriState))
                .WithParameter(() => TriState)
                .WithChangeHandler(OnParameterChangedAsync);
            registerScope.RegisterParameter<bool>(nameof(Disabled))
                .WithParameter(() => Disabled)
                .WithChangeHandler(OnParameterChangedAsync);
            registerScope.RegisterParameter<bool>(nameof(ReadOnly))
                .WithParameter(() => ReadOnly)
                .WithChangeHandler(OnParameterChangedAsync);
            registerScope.RegisterParameter<bool>(nameof(ExpandOnClick))
                .WithParameter(() => ExpandOnClick)
                .WithChangeHandler(OnParameterChangedAsync);
            registerScope.RegisterParameter<bool>(nameof(ExpandOnDoubleClick))
                .WithParameter(() => ExpandOnDoubleClick)
                .WithChangeHandler(OnParameterChangedAsync);
            registerScope.RegisterParameter<bool>(nameof(Ripple))
                .WithParameter(() => Ripple)
                .WithChangeHandler(OnParameterChangedAsync);
            registerScope.RegisterParameter<string>(nameof(CheckedIcon))
                .WithParameter(() => CheckedIcon)
                .WithChangeHandler(OnParameterChangedAsync);
            registerScope.RegisterParameter<string>(nameof(UncheckedIcon))
                .WithParameter(() => UncheckedIcon)
                .WithChangeHandler(OnParameterChangedAsync);
            registerScope.RegisterParameter<string>(nameof(IndeterminateIcon))
                .WithParameter(() => IndeterminateIcon)
                .WithChangeHandler(OnParameterChangedAsync);
            _selection = new();
        }

        private readonly ParameterState<T?> _selectedValueState;
        private readonly ParameterState<IReadOnlyCollection<T>?> _selectedValuesState;

        private HashSet<T> _selection;
        // Whether _selection is the collection last published through SelectedValues, which the application can hold on to.
        private bool _selectionPublished;
        private readonly HashSet<MudTreeViewItem<T>> _childItems = new();
        // Only a virtualized tree projects its rows, so a standard tree and every nested tree never create one.
        private TreeViewProjection<T>? _projection;
        // ServerData load state belongs to the backing node object, not the rendered component instance.
        // When the parent replaces Items with new node objects, the old entries can disappear with them.
        // Items route their state to the root tree, so nested trees never create one.
        private TreeViewServerLoadState<T>? _serverLoadState;
#if NET9_0_OR_GREATER
        // Mirrors the splatting workaround in MudVirtualize, because Virtualize only has MaxItemCount on .NET 9 and later (#12701).
        private Dictionary<string, object?>? _virtualizeAttributes;
#endif
        // Decided at the first render, because adding or removing the cascade later would recreate every item below it.
        private bool? _resetsItemContext;
        private bool _isFirstRender = true;
        private bool _isDisposed;
        private bool _hasLoggedInvalidVirtualizeConfiguration;
        private bool _hasLoggedConflictingExpansionPermission;
        private bool _projectionDirty = true;
        private bool _projectSelectionFromTree = true;
        private bool _reconcileSelection;
        private IReadOnlyCollection<ITreeItemData<T>>? _projectedItems;
        private IEqualityComparer<T?>? _projectedComparer;
        internal bool MultiSelection => SelectionMode == SelectionMode.MultiSelection;
        private bool ToggleSelection => SelectionMode == SelectionMode.ToggleSelection;

        protected string Classname =>
            new CssBuilder("mud-treeview")
                .AddClass("mud-treeview-dense", Dense)
                .AddClass("mud-treeview-hover", !Disabled && Hover && (!ReadOnly || ExpandOnClick))
                .AddClass($"mud-treeview-selected-{Color.ToStringFast(true)}")
                .AddClass($"mud-treeview-checked-{CheckBoxColor.ToStringFast(true)}")
                .AddClass(Class)
                .Build();

        protected string Stylename =>
            new StyleBuilder()
                .AddStyle($"width", Width, !string.IsNullOrWhiteSpace(Width))
                .AddStyle($"height", Height, !string.IsNullOrWhiteSpace(Height))
                .AddStyle($"max-height", MaxHeight, !string.IsNullOrWhiteSpace(MaxHeight))
                .AddStyle("--mud-treeview-item-height", $"{GetEffectiveItemSize().ToString(CultureInfo.InvariantCulture)}px", IsVirtualized)
                .AddStyle(Style)
                .Build();

        [CascadingParameter]
        private MudTreeView<T> MudTreeRoot { get; set; }

        /// <summary>
        /// The color of the selected item.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Color.Primary"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Selecting)]
        public Color Color { get; set; } = Color.Primary;

        /// <summary>
        /// The color of checkboxes.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Color.Default"/>. Only applies when <see cref="SelectionMode"/> is <see cref="SelectionMode.MultiSelection" />.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Selecting)]
        public Color CheckBoxColor { get; set; }

        /// <summary>
        /// Controls how many items can be selected at one time.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="SelectionMode.SingleSelection"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Selecting)]
        public SelectionMode SelectionMode { get; set; } = SelectionMode.SingleSelection;

        /// <summary>
        /// Uses checkboxes which support an undetermined state.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>true</c>. Only applies when <see cref="SelectionMode"/> is <see cref="SelectionMode.MultiSelection"/>. When set,
        /// an item's checkbox will be in the "undetermined" state if child items have a mix of checked and unchecked states.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Selecting)]
        public bool TriState { get; set; } = true;

        /// <summary>
        /// Automatically checks an item if all children are selected.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>true</c>. Only applies when <see cref="SelectionMode"/> is <see cref="SelectionMode.MultiSelection"/>.
        /// Items will also be deselected if any children are deselected.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Selecting)]
        public bool AutoSelectParent { get; set; } = true;

        /// <summary>
        /// Expands an item with children if it is clicked anywhere (not just the expand/collapse buttons).
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.ClickAction)]
        public bool ExpandOnClick { get; set; }

        /// <summary>
        /// Expands an item with children if it is double-clicked anywhere (not just the expand/collapse buttons).
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.ClickAction)]
        public bool ExpandOnDoubleClick { get; set; }

        /// <summary>
        /// Automatically expands items to show selected children.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Selecting)]
        public bool AutoExpand { get; set; }

        /// <summary>
        /// Shows an effect when items are hovered over.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Appearance)]
        public bool Hover { get; set; }

        /// <summary>
        /// Uses compact vertical padding.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Appearance)]
        public bool Dense { get; set; }

        /// <summary>
        /// Renders only visible items instead of all items.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.  Only works when <see cref="Height"/> or <see cref="MaxHeight"/> is set, and <see cref="Items"/> and <see cref="ItemTemplate"/> are used.  This feature can improve performance for large data sets.
        /// The item template must bind <see cref="MudTreeViewItem{T}.Expanded"/> and <see cref="MudTreeViewItem{T}.Selected"/> to the backing item, and child items must come from <see cref="TreeItemData{T}.Children"/>.
        /// Items which are not rendered follow <see cref="ITreeItemData{T}.Expandable"/>, so bind <see cref="MudTreeViewItem{T}.CanExpand"/> to it when customizing expansion permissions.
        /// All virtualized rows have the same fixed height, controlled by <see cref="ItemSize"/>. Labels are truncated, and custom content must fit within the configured height for accurate scrolling.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Behavior)]
        public bool Virtualize { get; set; }

        /// <summary>
        /// The number of additional items rendered outside the visible region when <see cref="Virtualize"/> is <c>true</c>.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>3</c>.  This value can reduce the amount of rendering during scrolling, but higher values can affect performance.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Behavior)]
        public int OverscanCount { get; set; } = 3;

        /// <summary>
        /// The height of each item, in pixels, when <see cref="Virtualize"/> is <c>true</c>.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>0</c>, which uses <c>40</c>, or <c>26</c> when <see cref="Dense"/> is <c>true</c>.
        /// Sets both the rendered row height and the virtualizer's item size. Custom content must fit within this height; increase it for taller content.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Behavior)]
        public float ItemSize { get; set; }

        /// <summary>
        /// The maximum number of items rendered when <see cref="Virtualize"/> is <c>true</c>.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="int.MaxValue"/>.  Only applies on .NET 9 and later.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Behavior)]
        public int MaxItemCount { get; set; } = int.MaxValue;

        /// <summary>
        /// Sets a fixed height.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>. Can be a CSS value such as <c>500px</c> or <c>30%</c>. When set, items can be scrolled vertically. Otherwise, the height will grow automatically.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Appearance)]
        public string? Height { get; set; }

        /// <summary>
        /// Sets a maximum height.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>. Can be a CSS value such as <c>500px</c> or <c>30%</c>. When set, items can be scrolled vertically. Otherwise, the height will grow automatically.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Appearance)]
        public string? MaxHeight { get; set; }

        /// <summary>
        /// Sets a fixed width.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>. Can be a CSS value such as <c>500px</c> or <c>30%</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Appearance)]
        public string? Width { get; set; }

        /// <summary>
        /// Prevents the user from interacting with any items.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Behavior)]
        public bool Disabled { get; set; }

        /// <summary>
        /// Determines whether items are displayed.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>. The function provides an item and should return <c>true</c> to display the item, or <c>false</c> to hide it.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Behavior)]
        public Func<ITreeItemData<T>, Task<bool>>? FilterFunc { get; set; }

        /// <summary>
        /// Shows all children of an item that matches the <see cref="FilterFunc"/>, even when they don't match.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// Only the path to a match is expanded, so the other children are shown collapsed.
        /// A change takes effect the next time <see cref="FilterAsync"/> runs.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Behavior)]
        public bool FilterIncludesChildren { get; set; }

        /// <summary>
        /// Shows a ripple effect when an item is clicked.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>true</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Appearance)]
        public bool Ripple { get; set; } = true;

        /// <summary>
        /// The items being displayed.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.TreeView.Data)]
        public IReadOnlyCollection<ITreeItemData<T>>? Items { get; set; } = Array.Empty<ITreeItemData<T>>();

        /// <summary>
        /// The currently selected value.
        /// </summary>
        /// <remarks>
        /// Applies when <see cref="SelectionMode"/> is <see cref="SelectionMode.SingleSelection"/>.
        /// </remarks>
        [Parameter, ParameterState]
        [Category(CategoryTypes.TreeView.Selecting)]
        public T? SelectedValue { get; set; }

        /// <summary>
        /// Occurs when <see cref="SelectedValue"/> has changed.
        /// </summary>
        [Parameter]
        public EventCallback<T?> SelectedValueChanged { get; set; }

        /// <summary>
        /// The currently selected values.
        /// </summary>
        /// <remarks>
        /// Applies when <see cref="SelectionMode"/> is <see cref="SelectionMode.MultiSelection"/> or <see cref="SelectionMode.ToggleSelection"/>.
        /// </remarks>
        [Parameter, ParameterState]
        [Category(CategoryTypes.TreeView.Selecting)]
        public IReadOnlyCollection<T>? SelectedValues { get; set; }

        /// <summary>
        /// Occurs when <see cref="SelectedValues"/> has changed.
        /// </summary>
        [Parameter]
        public EventCallback<IReadOnlyCollection<T>?> SelectedValuesChanged { get; set; }

        /// <summary>
        /// The content within this component.
        /// </summary>
        /// <remarks>
        /// Applies when <see cref="ItemTemplate"/> and <see cref="Items"/> are both not set.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Data)]
        public RenderFragment? ChildContent { get; set; }

        /// <summary>
        /// The template for rendering each item.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.TreeView.Data)]
        public RenderFragment<ITreeItemData<T>>? ItemTemplate { get; set; }

        /// <summary>
        /// The comparer used to check if two items are equal.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.TreeView.Selecting)]
        public IEqualityComparer<T?> Comparer { get; set; } = EqualityComparer<T?>.Default;

        /// <summary>
        /// The function for asynchronously loading items.
        /// </summary>
        /// <remarks>
        /// When set, the function will be called to load the children of a parent item.
        /// When the parent node is <c>null</c>, top-level items should be returned.
        /// When items come from <see cref="Items"/> and <see cref="ItemTemplate"/>, the loaded children are also written to the parent's <see cref="TreeItemData{T}.Children"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Data)]
        public Func<T?, Task<IReadOnlyCollection<TreeItemData<T>>>>? ServerData { get; set; }

        /// <summary>
        /// Prevents selections from being changed.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>. When <c>true</c>, selections cannot be changed, but the current
        /// selections will continue to be displayed.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.List.Selecting)]
        public bool ReadOnly { get; set; }

        /// <summary>
        /// The icon displayed for checked items.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Icons.Material.Filled.CheckBox"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Selecting)]
        public string CheckedIcon { get; set; } = Icons.Material.Filled.CheckBox;

        /// <summary>
        /// The icon displayed for unchecked items.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Icons.Material.Filled.CheckBoxOutlineBlank"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Selecting)]
        public string UncheckedIcon { get; set; } = Icons.Material.Filled.CheckBoxOutlineBlank;

        /// <summary>
        /// The icon displayed for indeterminate items.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Icons.Material.Filled.IndeterminateCheckBox"/>. Only applies when <see cref="TriState"/> is <c>true</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.TreeView.Selecting)]
        public string IndeterminateIcon { get; set; } = Icons.Material.Filled.IndeterminateCheckBox;

        /// <inheritdoc />
        protected override void OnParametersSet()
        {
            base.OnParametersSet();

            if (MudTreeRoot == this)
            {
                if (!IsVirtualized)
                {
                    // A standard tree changes the backing items and the selection through its item components, so both have to be projected again when the tree is virtualized again.
                    _projectionDirty = true;
                    _projectSelectionFromTree = true;
                }
                else if (_projectionDirty
                    || !ReferenceEquals(Items, _projectedItems)
                    || !ReferenceEquals(Comparer, _projectedComparer)
                    || Projection.HasChanged(Items))
                {
                    // The application changes the backing items in place, so a parent render compares them with the projection.
                    // Rebuilding costs far more than comparing, so a parent render with unchanged items keeps the current projection.
                    _projectionDirty = true;
                    _reconcileSelection = true;
                }
            }

            if (Virtualize && !IsVirtualized && !_hasLoggedInvalidVirtualizeConfiguration)
            {
                if (MudTreeRoot == this)
                {
                    Logger.LogWarning(
                        "{Component} requires {Items}, {ItemTemplate}, and either {Height} or {MaxHeight} when {Virtualize} is true. Falling back to standard rendering.",
                        nameof(MudTreeView<T>),
                        nameof(Items),
                        nameof(ItemTemplate),
                        nameof(Height),
                        nameof(MaxHeight),
                        nameof(Virtualize));
                }
                else
                {
                    Logger.LogWarning(
                        "{Component} ignores {Virtualize} on a tree nested inside another tree, because a nested tree shares the root tree's state.",
                        nameof(MudTreeView<T>),
                        nameof(Virtualize));
                }

                _hasLoggedInvalidVirtualizeConfiguration = true;
            }
        }

        /// <inheritdoc />
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (MudTreeRoot == this)
            {
                if (firstRender)
                {
                    _isFirstRender = false;
                }

                var reconcileSelection = _reconcileSelection;
                _reconcileSelection = false;
                var shouldRefresh = false;
                if (reconcileSelection && IsVirtualized)
                {
                    var result = await ReconcileVirtualizedSelectionAsync();
                    if (result.Changed)
                    {
                        // The reconciliation already applied the selection to the projection and the backing items, so only the rows have to catch up.
                        await UpdateItemsAsync(synchronizeVirtualized: false);
                    }

                    // Auto-expansion follows selection transitions only, so that a branch the user collapsed stays collapsed when the tree merely re-renders.
                    // The reconciliation reports what it selected, because the selection can change again while the rows are updated.
                    if (!firstRender)
                    {
                        shouldRefresh = ExpandAncestors(result.AddedValues);
                    }
                }

                if (firstRender && AutoExpand)
                {
                    shouldRefresh = ExpandAncestors(GetSelection()) || shouldRefresh;
                }

                if (firstRender && !IsVirtualized)
                {
                    await UpdateItemsAsync();
                }

                if (shouldRefresh)
                {
                    RefreshProjection();
                }
            }

            await base.OnAfterRenderAsync(firstRender);
        }

        /// <summary>
        /// Filters all items based on the <see cref="FilterFunc"/> function.
        /// </summary>
        /// <returns>A task representing the asynchronous operation.</returns>
        public async Task FilterAsync()
        {
            if (Items is null)
            {
                return;
            }

            if (IsVirtualized)
            {
                var changed = FilterFunc is null
                    ? TreeViewHierarchy<T>.ResetFilter(Items)
                    : await TreeViewHierarchy<T>.FilterAsync(Items, FilterFunc, FilterIncludesChildren);
                if (changed)
                {
                    RefreshProjection();
                }
                return;
            }

            if (FilterFunc is null)
            {
                ResetFilter(Items);
                return;
            }

            await TraverseFilterAsync(Items);
        }

        /// <summary>
        /// The internal filter logic that traverses the tree recursively and applies the <see cref="FilterFunc"/> to every item to set the <see cref="MudTreeViewItem{T}.Visible"/> property
        /// </summary>
        /// <param name="items">The hierarchical tree structure to traverse</param>
        /// <param name="ancestorMatches">Whether an ancestor matches and <see cref="FilterIncludesChildren"/> is set, so the items are shown.</param>
        /// <returns>A task to represent the asynchronous operation.</returns>
        private async Task TraverseFilterAsync(IEnumerable<ITreeItemData<T>> items, bool ancestorMatches = false)
        {
            foreach (var item in items)
            {
                var matches = FilterIncludesChildren && await FilterFunc!(item);
                if (item.HasChildren)
                {
                    /* Recursively traverse the tree. Since HasChildren performs the null check on the children we can use the null-forgiving operator here.
                     * Same goes for the FilterFunc which is checked for null in the public Filter function that invokes this function.
                     */
                    await TraverseFilterAsync(item.Children, ancestorMatches || matches);
                }

                // Without FilterIncludesChildren the filter runs after the children, so it sees their new visibility
                if (!FilterIncludesChildren)
                {
                    matches = await FilterFunc!(item);
                }

                // Only the path to a match is expanded.
                // An item shown only because an ancestor matches stays collapsed.
                item.Expanded = matches || (item.HasChildren && item.Children.Any(c => c.Expanded));

                item.Visible = item.Expanded || ancestorMatches;
            }
        }

        /// <summary>
        /// Resets the filter, so that all <see cref="MudTreeViewItem{T}.Visible"/> are set to true and the entire tree is visible.
        /// </summary>
        /// <param name="items">The items to reset</param>
        private static void ResetFilter(IEnumerable<ITreeItemData<T>> items)
        {
            foreach (var item in items)
            {
                if (item.HasChildren)
                {
                    ResetFilter(item.Children);
                }

                item.Visible = true;
            }
        }

        /// <summary>
        /// Expands all items and their children.
        /// </summary>
        public async Task ExpandAllAsync()
        {
            if (IsVirtualized)
            {
                if (TreeViewHierarchy<T>.ExpandAll(Items))
                {
                    RefreshProjection();
                }
                return;
            }

            foreach (var item in _childItems)
            {
                await item.ExpandAllAsync();
            }
        }

        /// <summary>
        /// Collapses all items and their children.
        /// </summary>
        public async Task CollapseAllAsync()
        {
            if (IsVirtualized)
            {
                if (TreeViewHierarchy<T>.CollapseAll(Items))
                {
                    RefreshProjection();
                }
                return;
            }

            foreach (var item in _childItems)
            {
                await item.CollapseAllAsync();
            }
        }

        /// <summary>
        /// SingleSelection or ToggleSelection: SelectedValue was updated via binding
        /// </summary>
        private Task OnSelectedValueChangedAsync(ParameterChangedEventArgs<T?> args)
        {
            // on first render the children are not yet initialized, so ignore this update
            if (_isFirstRender)
            {
                return Task.CompletedTask;
            }
            return SetSelectedValueAsync(args.Value);
        }

        /// <summary>
        /// MultiSelection: SelectedValues was updated via binding
        /// </summary>
        private Task OnSelectedValuesChangedAsync(ParameterChangedEventArgs<IReadOnlyCollection<T>?> args)
        {
            if (_isFirstRender)
            {
                // on first render the children are not yet initialized, so just initialize the selection
                _selection = args.Value is not null ? new HashSet<T>(args.Value!, Comparer) : new HashSet<T>(Comparer);
                return Task.CompletedTask;
            }
            return SetSelectedValuesAsync(args.Value ?? Array.Empty<T>());
        }

        private Task OnComparerChangedAsync(ParameterChangedEventArgs<IEqualityComparer<T?>> args)
        {
            if (_isFirstRender)
            {
                return Task.CompletedTask;
            }
            return UpdateItemsAsync();
        }

        private Task OnParameterChangedAsync()
        {
            if (_isFirstRender)
            {
                return Task.CompletedTask;
            }
            // Items read these from the root through a fixed cascade, so walking the tree is the only thing that pushes the new value down to them.
            return UpdateItemsAsync(forceRender: true);
        }

        [MemberNotNullWhen(true, nameof(ItemTemplate), nameof(Items))]
        // A nested tree shares the root tree's state and routes every refresh to it, so only the root tree can virtualize.
        internal bool IsVirtualized =>
            Virtualize
            && MudTreeRoot == this
            && ItemTemplate is not null
            && Items is not null
            && (!string.IsNullOrWhiteSpace(Height) || !string.IsNullOrWhiteSpace(MaxHeight));

        internal bool IsDisposed => _isDisposed;

        private TreeViewProjection<T> Projection => _projection ??= new();

        /// <summary>
        /// The attributes splatted onto the virtualizer, which carry <see cref="MaxItemCount"/> on .NET 9 and later.
        /// </summary>
        private Dictionary<string, object?>? GetVirtualizeAttributes()
        {
#if NET9_0_OR_GREATER
            _virtualizeAttributes ??= new();
            _virtualizeAttributes[nameof(MaxItemCount)] = MaxItemCount;
            return _virtualizeAttributes;
#else
            return null;
#endif
        }

        /// <summary>
        /// Rebuilds the flattened rows and the selection projection when the backing data changed since the last build.
        /// </summary>
        /// <remarks>
        /// Rebuilding is deferred until the rows are needed, so that several changes made during one operation are projected once.
        /// </remarks>
        private void EnsureProjection()
        {
            if (_projectionDirty)
            {
                // A selection change can be under way, in which case the tree's selection is already new while the backing items still hold the old one.
                // Projecting what was last applied lets the change be applied as a difference, which is what clears the old selection from items which are not rendered.
                // What was last applied also holds values whose item left the hierarchy, so the item is selected again when it returns.
                Projection.Rebuild(Items, _projectSelectionFromTree ? GetSelection() : Projection.SelectedValues, Comparer);
                _projectSelectionFromTree = false;
                _projectedItems = Items;
                _projectedComparer = Comparer;
                _projectionDirty = false;
            }
        }

        /// <summary>
        /// Logs once that a row's <see cref="MudTreeViewItem{T}.CanExpand"/> disagrees with its backing <see cref="ITreeItemData{T}.Expandable"/>.
        /// </summary>
        internal void LogConflictingExpansionPermission()
        {
            if (_hasLoggedConflictingExpansionPermission)
            {
                return;
            }

            _hasLoggedConflictingExpansionPermission = true;
            Logger.LogWarning(
                "{Component} has a virtualized item whose {CanExpand} is false while the backing item's {Expandable} is true. Its row cannot be expanded, but tree-wide expansion and items which are not rendered still treat it as expandable. Bind the parameter to the backing property so both agree.",
                nameof(MudTreeView<T>),
                nameof(MudTreeViewItem<T>.CanExpand),
                nameof(ITreeItemData<T>.Expandable));
        }

        /// <summary>
        /// Returns the flattened visible rows rendered by the virtualized tree.
        /// </summary>
        private ReadOnlyCollection<TreeViewItemContext<T>> GetRows()
        {
            EnsureProjection();
            return Projection.Rows;
        }

        /// <summary>
        /// Applies an item's expansion change to the projection, splicing only the rows below the toggled row when the projection is current.
        /// </summary>
        /// <param name="row">The row context of the toggled item, which is null when the item is not rendered by the virtualizer.</param>
        /// <param name="expanded">The expansion state the item moved to.</param>
        internal void ToggleProjection(TreeViewItemContext<T>? row, bool expanded)
        {
            // Splicing keeps the other rows, so toggling a folder costs the rows below it instead of re-projecting the whole hierarchy.
            if (row is not null && !_projectionDirty && Projection.TrySpliceExpansion(row.RowKey, expanded))
            {
                StateHasChanged();
                return;
            }

            RefreshProjection();
        }

        /// <summary>
        /// Marks the projection stale and re-renders the tree.
        /// </summary>
        /// <param name="alwaysRender">Whether the tree re-renders even when it is not virtualized.</param>
        internal void RefreshProjection(bool alwaysRender = false)
        {
            if (_isDisposed)
            {
                return;
            }

            _projectionDirty = true;
            // Every virtualized render reconciles the backing Selected flags, because the application can change them together with any refresh such as expanding all.
            // A standard tree keeps its selection in the item components and must not have it rewritten from the data.
            _reconcileSelection |= IsVirtualized;
            if (IsVirtualized || alwaysRender)
            {
                StateHasChanged();
            }
        }

        private float GetEffectiveItemSize()
        {
            if (ItemSize > 0)
            {
                return ItemSize;
            }

            return Dense ? DefaultDenseItemSize : DefaultItemSize;
        }

        internal TreeViewServerLoadEntry GetServerLoadEntry(ITreeItemData<T> item) => (_serverLoadState ??= new()).GetEntry(item);

        internal TreeViewServerLoadEntry? FindServerLoadEntry(ITreeItemData<T> item) => _serverLoadState?.FindEntry(item);

        /// <summary>
        /// Whether this tree hides the row context of the virtualized row it is rendered in.
        /// </summary>
        /// <remarks>
        /// Only a virtualized tree renders rows, and a tree inside one of its rows is nested in it, so other trees have no row context to hide.
        /// </remarks>
        private bool ResetsItemContext() => _resetsItemContext ??= MudTreeRoot is not null && MudTreeRoot != this && MudTreeRoot.IsVirtualized;

        internal async Task OnItemClickAsync(MudTreeViewItem<T> clickedItem)
        {
            if (ReadOnly)
            {
                return;
            }
            if (MultiSelection)
            {
                if (IsVirtualized && clickedItem.CurrentItemContext is { } clickedRow)
                {
                    EnsureProjection();
                    var row = Projection.FindRow(clickedRow.RowKey) ?? clickedRow;
                    // The selection can be the collection last published through SelectedValues, so the toggle then works on a copy.
                    // Copying on every click would cost time proportional to the selection, which can hold every value in the tree.
                    if (_selectionPublished)
                    {
                        _selection = new HashSet<T>(_selection, Comparer);
                        _selectionPublished = false;
                    }

                    var newlySelected = Projection.ToggleSubtreeSelection(row, _selection, AutoSelectParent);
                    var shouldRefresh = ExpandAncestors(newlySelected);
                    await _selectedValuesState.SetValueAsync(_selection.ToList()); // note: .ToList() is essential here!
                    await UpdateItemsAsync(synchronizeVirtualized: false);
                    if (shouldRefresh)
                    {
                        RefreshProjection();
                    }
                    return;
                }

                var items = clickedItem.GetChildItemsRecursive();
                items.Add(clickedItem!);
                // Items without a value can never be selected, so counting them would keep allSelected false and the selection could never be cleared.
                items.RemoveAll(x => x.GetValue() is null);
                var allSelected = items.All(x => x.GetState<bool>(nameof(MudTreeViewItem<T>.Selected)));
                // toggle selection of the clickedItem and its children
                foreach (var item in items)
                {
                    if (allSelected)
                    {
                        _selection.Remove(item.GetValue()!);
                    }
                    else
                    {
                        _selection.Add(item.GetValue()!);
                    }
                }
                if (AutoSelectParent)
                {
                    UpdateParentItem(clickedItem.Parent);
                }
                await _selectedValuesState.SetValueAsync(_selection.ToList()); // note: .ToList() is essential here!
                await UpdateItemsAsync();
                return;
            }
            var selected = clickedItem.IsSelected();
            if (ToggleSelection)
            {
                await SetSelectedValueAsync(selected ? default : clickedItem.GetValue()); // <-- toggle selected value
            }
            else if (!selected)
            {
                // SingleSelection
                await SetSelectedValueAsync(clickedItem.GetValue());
            }
        }

        /// <summary>
        /// This changes the parent item's state based on the selection state of its children in multi-selection mode
        /// But only if the items are clicked, not when the selection is modified via SelectedValues
        /// </summary>
        private void UpdateParentItem(MudTreeViewItem<T>? parentItem)
        {
            while (parentItem is not null)
            {
                var parentValue = parentItem.GetValue();
                if (parentValue is not null)
                {
                    var parentSelected = parentItem.ChildItems.Select(x => x.GetValue()).Where(x => x is not null).All(x => _selection.Contains(x!));
                    if (parentSelected)
                    {
                        _selection.Add(parentValue);
                    }
                    else
                    {
                        _selection.Remove(parentValue);
                    }
                }
                parentItem = parentItem.Parent;
            }
        }

        internal async Task AddChildAsync(MudTreeViewItem<T> item)
        {
            _childItems.Add(item);
            var value = item.GetValue();
            if (item.CurrentItemContext is not null)
            {
                // A virtualized row renders its selection from the projection, and its backing Selected flag is reconciled after the render.
                // Writing the tree's selection into the data here would overwrite a change made outside the tree, so a mismatch only requests a reconciling render.
                // Scrolling mounts rows without a parent render, so this is where a change made to an item while it was not rendered is noticed.
                // A pending reconciliation reads every backing item after this render, so requesting another would only project the hierarchy twice.
                if (!_reconcileSelection && value is not null && item.CurrentItemData is not null && item.CurrentItemData.Selected != IsInSelection(value))
                {
                    RefreshProjection();
                }

                return;
            }

            // this is to ensure that setting Selected="true" on the item will update the single/multiselection.
            // Note: Setting Selected="false" has no effect however because it would cancel the initialization of the SelectedValue or SelectedValues !
            if (value is not null && item.GetState<bool>(nameof(MudTreeViewItem<T>.Selected)))
            {
                await SelectAsync(value);
            }
            await item.UpdateSelectionStateAsync(GetSelection());
        }

        internal void RemoveChild(MudTreeViewItem<T> item)
        {
            _childItems.Remove(item);
        }

        internal async Task SelectAsync(T value)
        {
            if (MultiSelection)
            {
                _selection.Add(value);
                if (!_isFirstRender)
                {
                    var shouldRefresh = SetVirtualizedSelection(value, true);
                    await _selectedValuesState.SetValueAsync(_selection.ToList()); // note: .ToList() is essential here!
                    await UpdateItemsAsync(synchronizeVirtualized: false);
                    if (shouldRefresh)
                    {
                        RefreshProjection();
                    }
                }
                return;
            }
            // single and toggle selection
            await _selectedValueState.SetValueAsync(value);
            if (!_isFirstRender)
            {
                var shouldRefresh = IsVirtualized && ApplyVirtualizedSelection([value]);
                await UpdateItemsAsync(synchronizeVirtualized: false);
                if (shouldRefresh)
                {
                    RefreshProjection();
                }
            }
        }

        internal async Task UnselectAsync(T value)
        {
            if (_isFirstRender || !MultiSelection)
            {
                return;
            }
            _selection.Remove(value);
            SetVirtualizedSelection(value, false);
            await _selectedValuesState.SetValueAsync(_selection.ToList()); // note: .ToList() is essential here!
            if (IsVirtualized)
            {
                await UpdateItemsAsync(synchronizeVirtualized: false);
            }
        }

        /// <summary>
        /// Applies a single value's selection change to the projection of a virtualized tree.
        /// </summary>
        /// <returns>Whether <see cref="AutoExpand"/> expanded an ancestor, which requires re-projecting the rows.</returns>
        private bool SetVirtualizedSelection(T value, bool selected)
        {
            if (!IsVirtualized)
            {
                return false;
            }

            EnsureProjection();
            var becameSelected = selected && !Projection.IsSelected(value);
            Projection.SetSelected(value, selected);
            return becameSelected && ExpandAncestors([value]);
        }

        /// <summary>
        /// Changes the selection of a virtualized tree's projection to the specified values.
        /// </summary>
        /// <remarks>
        /// The projection keeps its own record of what it selected, because a parameter change handler already sees the new selected value.
        /// </remarks>
        /// <returns>Whether <see cref="AutoExpand"/> expanded an ancestor, which requires re-projecting the rows.</returns>
        private bool ApplyVirtualizedSelection(IReadOnlyCollection<T> selection)
        {
            EnsureProjection();
            return ExpandAncestors(Projection.ApplySelection(selection));
        }

        ///  <summary>
        ///  Sets the selected value of the tree view in Single- and ToggleSelection mode.
        ///  If the value is found, the corresponding item is selected;
        ///  otherwise, selected value is set default.
        ///  If the selected item is valid it sets the corresponding tree item to selected.
        ///  </summary>
        ///  <param name="value">The value to be set as the selected value.</param>
        internal async Task SetSelectedValueAsync(T? value)
        {
            if (IsVirtualized)
            {
                EnsureProjection();
            }

            var isValid = value is not null && (IsVirtualized ? Projection.Represents(value) : GetSelectableValues().Contains(value));
            var newValue = isValid ? value : default;

            // note: if there is no item that corresponds to the value, the value is reset to default!
            await _selectedValueState.SetValueAsync(newValue);
            var shouldRefresh = IsVirtualized && ApplyVirtualizedSelection(newValue is null ? [] : [newValue]);
            await UpdateItemsAsync(synchronizeVirtualized: false);
            if (shouldRefresh)
            {
                RefreshProjection();
            }
        }

        ///  <summary>
        ///  Sets the selected values of the tree view in MultiSelection mode.
        /// Discard any values which are not represented by child values.
        ///  </summary>
        private async Task SetSelectedValuesAsync(IReadOnlyCollection<T> newValues)
        {
            if (IsVirtualized)
            {
                EnsureProjection();
            }

            var newSelection = IsVirtualized
                ? new HashSet<T>(newValues.Where(Projection.Represents), Comparer)
                : new HashSet<T>(newValues.Where(GetSelectableValues().Contains), Comparer);
            if (_selection.SetEquals(newSelection))
            {
                return;
            }

            _selection = newSelection;
            _selectionPublished = true;
            var shouldRefresh = IsVirtualized && ApplyVirtualizedSelection(newSelection);
            await _selectedValuesState.SetValueAsync(newSelection);
            await UpdateItemsAsync(synchronizeVirtualized: false);
            if (shouldRefresh)
            {
                RefreshProjection();
            }
        }

        /// <summary>
        /// Let the items update their selection state visualization and state according to
        /// the selection in the tree view
        /// </summary>
        /// <param name="synchronizeVirtualized">Whether the backing items of a virtualized tree are synchronized with the selection first.</param>
        /// <param name="forceRender">Renders every item regardless of whether its state changed.</param>
        private async Task UpdateItemsAsync(bool synchronizeVirtualized = true, bool forceRender = false)
        {
            // The rows only read the selection, so a virtualized multi-selection, which can hold every value in the tree, is passed without a copy.
            var selection = IsVirtualized && MultiSelection ? _selection : GetSelection();
            if (IsVirtualized && synchronizeVirtualized)
            {
                // A change such as a new selection mode can affect every item, so the whole hierarchy is synchronized and re-projected.
                Projection.SynchronizeSelection(Items, selection, Comparer);
                _projectionDirty = true;
                _projectSelectionFromTree = true;
            }

            // Rows mount and dispose while the walk awaits item callbacks, so it runs over a snapshot of the registered items.
            foreach (var item in _childItems.ToArray())
            {
                await item.UpdateSelectionStateAsync(selection, forceRender);
            }

            if (!IsVirtualized)
            {
                RefreshProjection();
            }
            else if (!_isDisposed)
            {
                // The rows hold their selection state, so a selection change renders without re-projecting the hierarchy.
                StateHasChanged();
            }
        }

        /// <summary>
        /// Applies backing <see cref="ITreeItemData{T}.Selected"/> changes made outside the tree to the selected values.
        /// </summary>
        /// <returns>The reconciled selection and whether the selected values or the backing items changed.</returns>
        private async Task<TreeViewSelectionResult<T>> ReconcileVirtualizedSelectionAsync()
        {
            EnsureProjection();
            var result = Projection.ReconcileSelection(
                MultiSelection,
                _selectedValueState.Value,
                _selection);
            if (MultiSelection)
            {
                if (result.SelectionChanged)
                {
                    _selection = new HashSet<T>(result.SelectedValues, Comparer);
                    _selectionPublished = false;
                    await _selectedValuesState.SetValueAsync(_selection.ToList());
                }
            }
            else if (result.SelectionChanged)
            {
                await _selectedValueState.SetValueAsync(result.SelectedValue);
            }

            return result;
        }

        private bool IsInSelection(T value) => MultiSelection ? _selection.Contains(value) : Comparer.Equals(_selectedValueState.Value, value);

        private HashSet<T> GetSelection()
        {
            HashSet<T> selection;
            if (MultiSelection)
            {
                selection = new HashSet<T>(_selection, Comparer);
            }
            else
            {
                selection = new HashSet<T>(Comparer);
                if (_selectedValueState.Value != null)
                {
                    selection.Add(_selectedValueState.Value);
                }
            }
            return selection;
        }

        private HashSet<T> GetSelectableValues()
        {
            if (ItemTemplate is not null && Items is not null)
            {
                return GetItemValuesRecursive(Items);
            }

            return GetChildValuesRecursive();
        }

        // TODO: speed this up with caching
        private HashSet<T> GetItemValuesRecursive(IEnumerable<ITreeItemData<T>> items, HashSet<T>? values = null)
        {
            values ??= new HashSet<T>(Comparer);

            foreach (var item in items)
            {
                var value = TreeViewHierarchy<T>.GetItemValue(item);
                if (value is not null)
                {
                    values.Add(value);
                }

                if (item.Children is not null && item.Children.Count > 0)
                {
                    GetItemValuesRecursive(item.Children, values);
                }
            }

            return values;
        }

        // TODO: speed this up with caching
        private HashSet<T> GetChildValuesRecursive(IEnumerable<MudTreeViewItem<T>>? children = null, HashSet<T>? values = null)
        {
            values ??= new HashSet<T>(Comparer);
            children ??= _childItems;

            foreach (var item in children)
            {
                var value = item.GetValue();
                if (value is not null)
                {
                    values.Add(value);
                }

                if (item.ChildItems.Count > 0)
                {
                    GetChildValuesRecursive(item.ChildItems, values);
                }
            }

            return values;
        }

        /// <summary>
        /// Expands the ancestors of newly selected values in a virtualized tree when <see cref="AutoExpand"/> is set.
        /// </summary>
        /// <remarks>
        /// Only newly selected values are passed in, matching a standard tree which expands an item when one of its descendants becomes selected.
        /// </remarks>
        /// <returns>Whether any expansion changed.</returns>
        private bool ExpandAncestors(IEnumerable<T> newlySelectedValues)
        {
            if (!IsVirtualized || !AutoExpand)
            {
                return false;
            }

            EnsureProjection();
            return Projection.ExpandAncestors(newlySelectedValues);
        }

        /// <summary>
        /// Marks this component as disposed so that a <see cref="ServerData"/> load which completes afterwards is discarded.
        /// </summary>
        public void Dispose()
        {
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Releases resources used by this tree.
        /// </summary>
        /// <param name="disposing">When <c>true</c>, managed resources should be released.</param>
        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                _isDisposed = true;
            }
        }
    }
}
