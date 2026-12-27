using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.JSInterop;
using MudBlazor.Extensions;
using MudBlazor.Utilities;

namespace MudBlazor
{

    // Note: the MudTable code is split. Everything depending on the type parameter T of MudTable<T> is here in MudTable<T>

    /// <summary>
    /// A sortable, filterable table with multiselection, pagination, responsive layout, and child rows.
    /// </summary>
    /// <typeparam name="T">The type of item displayed in this table.</typeparam>
    public partial class MudTable<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] T> : MudTableBase, IDisposable
    {
        [Inject]
        private IJSRuntime JSRuntime { get; set; } = null!;
        [Inject]
        private IScrollManager ScrollManager { get; set; } = null!;

        private readonly string _tableId = Identifier.Create("mudtable_");
        private T? _selectedItem;
        private IEnumerable<T>? _items;
        private IEnumerable<T>? _preEditSort;
        private IEqualityComparer<T>? _comparer;
        private TableGroupDefinition<T>? _groupBy;
        private bool _currentRenderFilteredItemsCached;
        private CancellationTokenSource? _cancellationTokenSrc;
        private int _virtualProviderGeneration;
        private TableData<T> _serverData = new() { TotalItems = 0, Items = [] };

        [MemberNotNullWhen(true, nameof(_preEditSort))]
        private bool HasPreEditSort => _preEditSort is not null;

        internal override bool HasServerData => ServerData is not null || VirtualizeServerData is not null;

        internal MudVirtualize<IndexBag<T>>? _mudVirtualize;

        /// <summary>
        /// The items provider passed to the virtualized row container when <see cref="VirtualizeServerData"/> is set.
        /// </summary>
        internal ItemsProviderDelegate<IndexBag<T>>? VirtualItemsProvider { get; private set; }

        /// <summary>
        /// Determines if the table is currently operating with active virtualization.
        /// Virtualization is considered active if Virtualize is true and a Height is specified.
        /// </summary>
        protected bool IsVirtualized => Virtualize && !string.IsNullOrEmpty(Height);

        protected string TableClassname =>
            new CssBuilder("mud-table-root")
                .AddClass(TableClass)
                .Build();

        /// <summary>
        /// The columns for each row in this table.
        /// </summary>
        /// <remarks>
        /// Use <see cref="MudTd"/> to define columns, and <c>context</c> to access item properties for each column.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Table.Rows)]
        public RenderFragment<T>? RowTemplate { get; set; }

        /// <summary>
        /// The optional nested content underneath each row.
        /// </summary>
        /// <remarks>
        /// Use <see cref="MudTr"/> and <see cref="MudTd"/> to define the child content, and <c>context</c> to access item properties.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Table.Rows)]
        public RenderFragment<T>? ChildRowContent { get; set; }

        /// <summary>
        /// The columns for each row when a row is being edited.
        /// </summary>
        /// <remarks>
        /// Use <see cref="MudTd"/> to define columns, and <c>context</c> to access item properties for each column. Typically looks similar to rows in <see cref="RowTemplate"/> but with edit components.
        /// </remarks>        
        [Parameter]
        [Category(CategoryTypes.Table.Editing)]
        public RenderFragment<T>? RowEditingTemplate { get; set; }

        /// <summary>
        /// The function which determines if a row can be edited.
        /// </summary>
        /// <remarks>
        /// Make the function return <c>true</c> to allow editing, and <c>false</c> to prevent it. When no value is set, all rows are considered editable.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Table.Editing)]
        public Func<T, bool>? RowEditableFunc { get; set; }

        /// <summary>
        /// The function which determines if a row is disabled.
        /// A disabled row ignores mouse events and uses <c>--mud-palette-text-disabled</c> as color.
        /// </summary>
        /// <remarks>
        /// Make the function return <c>true</c> to diable the corresponding row. When no value is set, all rows are considered enabled.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Table.Behavior)]
        public Func<T, bool>? RowDisabledFunc { get; set; }

        /// <summary>
        /// The class to use for disabled rows.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>mud-table-row-disabled</c>
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Table.Appearance)]
        public string DisabledRowClass { get; set; } = "mud-table-row-disabled";

        private bool IsRowDisabled(T item)
        {
            return RowDisabledFunc != null && RowDisabledFunc(item);
        }

        private bool IsItemEditable(T item)
        {
            if (!Editable)
            {
                return false;
            }

            if (RowEditableFunc == null)
            {
                return true;
            }

            return RowEditableFunc(item);
        }

        #region Code for column based approach
        /// <summary>
        /// The columns for each row in this table.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.Table.Behavior)]
        public RenderFragment<T?>? Columns { get; set; }

        // Workaround because "where T : new()" didn't work with Blazor components
        // T must have a default constructor, otherwise we cannot show headers when Items collection
        // is empty
        protected T? Def
        {
            get
            {
                T? t1 = default;
                if (t1 == null)
                {
                    return Activator.CreateInstance<T>();
                }

                return default;
            }
        }

        protected override void OnParametersSet()
        {
            base.OnParametersSet();
            if (VirtualizeServerData != null && Items != null)
            {
                throw new InvalidOperationException(
                    $"{GetType()} can only accept one item source from its parameters. " +
                    $"Do not supply both '{nameof(Items)}' and '{nameof(VirtualizeServerData)}'.");
            }

            if (VirtualizeServerData != null && ServerData != null)
            {
                throw new InvalidOperationException(
                    $"{GetType()} can only accept one item source from its parameters. " +
                    $"Do not supply both '{nameof(VirtualizeServerData)}' and '{nameof(ServerData)}'.");
            }

            VirtualItemsProviderSync();
        }

        protected override void OnInitialized()
        {
            // Parameters are already set here; validate again in OnParametersSet for later parameter changes.
            if (VirtualizeServerData != null && Items != null)
            {
                throw new InvalidOperationException(
                    $"{GetType()} can only accept one item source from its parameters. " +
                    $"Do not supply both '{nameof(Items)}' and '{nameof(VirtualizeServerData)}'.");
            }

            if (VirtualizeServerData != null && ServerData != null)
            {
                throw new InvalidOperationException(
                    $"{GetType()} can only accept one item source from its parameters. " +
                    $"Do not supply both '{nameof(VirtualizeServerData)}' and '{nameof(ServerData)}'.");
            }

            VirtualItemsProviderInitialize();
            if (HasServerData)
            {
                Loading = true;
            }
        }
        #endregion

        /// <summary>
        /// The content shown when there are no rows to display.
        /// </summary>
        /// <remarks>
        /// No <see cref="MudTr"/> or <see cref="MudTd"/> is necessary.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Table.Data)]
        public RenderFragment? NoRecordsContent { get; set; }

        /// <summary>
        /// The content shown while <c>Loading</c> is <c>true</c> and the table has no rows.
        /// </summary>
        /// <remarks>
        /// Rendered as a single table row containing one cell that spans the table width.
        /// Use this for simple messages or placeholders (for example "Loading…").<br/>
        /// This content is displayed in addition to the table's loading animation.<br/>
        /// For multi-row or multi-column loading layouts, use <see cref="LoadingContentBody"/> instead.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Table.Data)]
        public RenderFragment? LoadingContent { get; set; }

        /// <summary>
        /// The content shown while <c>Loading</c> is <c>true</c> and the table has no rows.
        /// </summary>
        /// <remarks>
        /// Rendered directly into the table body at the top.
        /// You must supply valid table row/cell markup (for example <c>&lt;MudTr&gt;</c> and <c>&lt;MudTd&gt;</c>).
        /// If you place plain text or non-table markup here most browsers will ignore it.
        /// Use this when you need to produce arbitrary rows and columns while the table is loading.<br/>
        /// This content is displayed in addition to the table's loading animation.<br/>
        /// For a single row column loading layout or text, use <see cref="LoadingContent"/> instead.<br/>
        /// This value is optional, and will override <see cref="LoadingContent"/> if not <c>null</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Table.Data)]
        public RenderFragment? LoadingContentBody { get; set; }

        /// <summary>
        /// Shows a horizontal scroll bar if the content exceeds the maximum width.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.  Typically <c>true</c> for tables with more columns than can fit on the screen.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Table.Behavior)]
        public bool HorizontalScrollbar { get; set; }

        internal string GetHorizontalScrollbarStyle() => HorizontalScrollbar ? ";display: block; overflow-x: auto;" : string.Empty;

        /// <summary>
        /// The data to display.
        /// </summary>
        /// <remarks>
        /// When set, <see cref="ServerData"/> and <see cref="VirtualizeServerData"/> should not be set.  Use those properties to get data from a back end.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Table.Data)]
        public IEnumerable<T>? Items
        {
            get => _items;
            set
            {
                if (ReferenceEquals(_items, value))
                {
                    return;
                }

                _items = value;
                if (Context?.PagerStateHasChanged != null)
                {
                    InvokeAsync(Context.PagerStateHasChanged);
                }
            }
        }

        /// <summary>
        /// The function which determines whether an item should be displayed.
        /// </summary>
        /// <remarks>
        /// Typically used to implement custom filtering.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Table.Filtering)]
        public Func<T, bool>? Filter { get; set; }

        /// <summary>
        /// Occurs when a row has been clicked.
        /// </summary>
        [Parameter]
        public EventCallback<TableRowClickEventArgs<T>> OnRowClick { get; set; }

        internal override async Task FireRowClickEventAsync(MouseEventArgs args, MudTr mudTr, object? item)
        {
            var typedItem = default(T);
            try
            {
                typedItem = (T?)item;
            }
            catch (Exception)
            {
                /*ignore*/
            }

            await OnRowClick.InvokeAsync(new TableRowClickEventArgs<T>(args, mudTr, typedItem));
        }

        /// <summary>
        /// Occurs when the pointer hovers over a row.
        /// </summary>
        [Parameter]
        public EventCallback<TableRowHoverEventArgs<T>> OnRowMouseEnter { get; set; }

        internal override bool HasRowMouseEnterEventHandler => OnRowMouseEnter.HasDelegate;

        internal override async Task FireRowMouseEnterEventAsync(PointerEventArgs args, MudTr mudTr, object? item)
        {
            var typedItem = default(T);
            try
            {
                typedItem = (T?)item;
            }
            catch (Exception)
            {
                /*ignore*/
            }

            await OnRowMouseEnter.InvokeAsync(new TableRowHoverEventArgs<T>(args, mudTr, typedItem));
        }

        /// <summary>
        /// Occurs when the pointer is no longer hovering over a row.
        /// </summary>
        [Parameter]
        public EventCallback<TableRowHoverEventArgs<T>> OnRowMouseLeave { get; set; }

        internal override bool HasRowMouseLeaveEventHandler => OnRowMouseLeave.HasDelegate;

        internal override async Task FireRowMouseLeaveEventAsync(PointerEventArgs args, MudTr mudTr, object? item)
        {
            var typedItem = default(T);
            try
            {
                typedItem = (T?)item;
            }
            catch (Exception)
            {
                /*ignore*/
            }

            await OnRowMouseLeave.InvokeAsync(new TableRowHoverEventArgs<T>(args, mudTr, typedItem));
        }

        /// <summary>
        /// The function which returns CSS classes for a row.
        /// </summary>
        /// <remarks>
        /// The current item and row index are provided to the function.  Multiple classes must be separated by spaces.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Table.Rows)]
        public Func<T, int, string>? RowClassFunc { get; set; }

        /// <summary>
        /// The function which returns CSS styles for a row.
        /// </summary>
        /// <remarks>
        /// The current item and row index are provided to the function.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Table.Rows)]
        public Func<T, int, string>? RowStyleFunc { get; set; }

        /// <summary>
        /// The function which returns the URL a row links to.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>.
        /// When the function returns a URL, the first cell of the row renders a link that covers the whole row, so the browser handles navigation, opening in a new tab (Ctrl/Cmd+click or middle click) and copying the link.
        /// The link is named after the first cell's content.
        /// Return <c>null</c> to keep a row unlinked.
        /// <see cref="OnRowClick"/> is still raised when a linked row is clicked.
        /// Use <see cref="RowTarget"/> to control where the URL is opened.
        /// No link is rendered for disabled rows, the row being edited, or when a row click already edits or selects the row (<see cref="RowEditingTemplate"/> with <see cref="TableEditTrigger.RowClick"/>, or <see cref="MudTableBase.MultiSelection"/> with <see cref="MudTableBase.SelectOnRowClick"/>).
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Table.Rows)]
        public Func<T, string?>? RowHref { get; set; }

        /// <summary>
        /// The target to open row URLs in when <see cref="RowHref"/> is set.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>, which opens the URL in the current tab.
        /// <c>_blank</c> adds <c>rel="noopener"</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Table.Rows)]
        public string? RowTarget { get; set; }

        internal override bool HasRowLinks => RowHref is not null;

        internal override string? GetRowHref(object? item) => RowHref is not null && item is T typedItem ? RowHref(typedItem) : null;

        internal override string? RowLinkTarget => RowTarget;

        /// <summary>
        /// The currently selected item when <c>MultiSelection</c> is <c>false</c>.
        /// </summary>
        /// <remarks>
        /// When the selected item changes, the <see cref="SelectedItemChanged"/> event occurs.  When <c>MultiSelection</c> is <c>true</c>, use the <see cref="SelectedItems"/> property.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Table.Selecting)]
        public T? SelectedItem
        {
            get => _selectedItem;
            set
            {
                if (_comparer != null && _comparer.Equals(SelectedItem, value))
                {
                    return;
                }

                if (EqualityComparer<T>.Default.Equals(SelectedItem, value))
                {
                    return;
                }

                _selectedItem = value;
                SelectedItemChanged.InvokeAsync(value);
            }
        }

        /// <summary>
        /// Occurs when <see cref="SelectedItem"/> has changed.
        /// </summary>
        /// <remarks>
        /// Occurs when <c>MultiSelection</c> is <c>false</c>, otherwise <see cref="SelectedItemsChanged"/> occurs.
        /// </remarks>
        [Parameter]
        public EventCallback<T> SelectedItemChanged { get; set; }

        /// <summary>
        /// The currently selected item when <c>MultiSelection</c> is <c>true</c>.
        /// </summary>
        /// <remarks>
        /// When the selected items change, the <see cref="SelectedItemsChanged"/> event occurs.  When <c>MultiSelection</c> is <c>false</c>, use the <see cref="SelectedItem"/> property.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Table.Selecting)]
        public HashSet<T>? SelectedItems
        {
            get
            {
                if (!MultiSelection)
                {
                    return _selectedItem is null
                        ? new HashSet<T>([], _comparer)
                        : new HashSet<T>([_selectedItem], _comparer);
                }

                return Context.Selection;
            }
            set
            {
                if (value == Context.Selection)
                {
                    return;
                }

                if (value == null)
                {
                    if (Context.Selection.Count == 0)
                    {
                        return;
                    }

                    Context.Selection = new HashSet<T>(_comparer);
                }
                else
                {
                    Context.Selection = value;
                }

                SelectedItemsChanged.InvokeAsync(Context.Selection);
                InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// Checks if the row is selected.
        /// Uses a hash set lookup when the selection comparer matches the table comparer.
        /// Otherwise, uses the table comparer to check each selected item.
        /// </summary>
        protected bool IsCheckedRow(T item) =>
            _comparer is null || ReferenceEquals(Context.Selection.Comparer, _comparer)
                ? Context.Selection.Contains(item)
                : Context.Selection.Any(x => _comparer.Equals(x, item));

        /// <summary>
        /// The comparer used to determine selected items.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public IEqualityComparer<T>? Comparer
        {
            get => _comparer;
            set
            {
                if (ReferenceEquals(value, _comparer))
                {
                    return;
                }

                _comparer = value;

                // Apply comparer and (selected values are refreshed in the Context.Comparer setter)
                Context.Comparer = _comparer;
            }
        }

        /// <summary>
        /// Occurs when <see cref="SelectedItems"/> has changed.
        /// </summary>
        /// <remarks>
        /// Occurs when <c>MultiSelection</c> is <c>true</c>, otherwise <see cref="SelectedItemChanged"/> occurs.
        /// </remarks>
        [Parameter]
        public EventCallback<HashSet<T>> SelectedItemsChanged { get; set; }

        /// <summary>
        /// Defines how rows are grouped together.
        /// </summary>
        /// <remarks>
        /// Groups can be defined in multiple levels.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Table.Grouping)]
        public TableGroupDefinition<T>? GroupBy
        {
            get => _groupBy;
            set
            {
                _groupBy = value;
                _groupBy?.Context = Context;
            }
        }

        /// <summary>
        /// The custom CSS classes to apply to the table.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.Table.Appearance)]
        public string? TableClass { get; set; }

        /// <summary>
        /// The content for the header of each group when <see cref="GroupBy"/> is set.
        /// </summary>
        /// <remarks>
        /// Use <see cref="MudTd"/> to define the cells in the group header.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Table.Grouping)]
        public RenderFragment<TableGroupData<object, T>>? GroupHeaderTemplate { get; set; }

        /// <summary>
        /// The custom CSS classes to apply to each group header row.
        /// </summary>
        /// <remarks>
        /// Multiple classes must be separated by spaces.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Table.Grouping)]
        public string? GroupHeaderClass { get; set; }

        /// <summary>
        /// The custom CSS styles to apply to each group header row.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.Table.Grouping)]
        public string? GroupHeaderStyle { get; set; }

        /// <summary>
        /// The custom CSS classes to apply to each group footer row.
        /// </summary>
        /// <remarks>
        /// Multiple classes must be separated by spaces.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Table.Grouping)]
        public string? GroupFooterClass { get; set; }

        /// <summary>
        /// The custom CSS styles to apply to each group footer row.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.Table.Grouping)]
        public string? GroupFooterStyle { get; set; }

        /// <summary>
        /// The content for the footer of each group when <see cref="GroupBy"/> is set.
        /// </summary>
        /// <remarks>
        /// Use <see cref="MudTd"/> to define the cells in the group footer.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Table.Grouping)]
        public RenderFragment<TableGroupData<object, T>>? GroupFooterTemplate { get; set; }

        /// <summary>
        /// For unit testing the filtering cache mechanism.
        /// </summary>
        internal uint FilteringRunCount { get; private set; } = 0;

        /// <summary>
        /// The table items after filters are applied.
        /// </summary>
        /// <remarks>
        /// When <see cref="ServerData"/> is set, the latest items are returned.  When <see cref="Filter"/> is set, filtered items are returned.
        /// </remarks>
        public IEnumerable<T> FilteredItems
        {
            get
            {
                if (_currentRenderFilteredItemsCached)
                {
                    return _preEditSort ?? [];
                }

                if (Editing && HasPreEditSort)
                {
                    return _preEditSort;
                }

                if (HasServerData)
                {
                    _preEditSort = _serverData.Items?.ToList();
                }
                else if (Filter == null)
                {
                    _preEditSort = Context.Sort(Items)?.ToList();
                }
                else
                {
                    _preEditSort = Context.Sort(Items?.Where(Filter))?.ToList();
                }

                _currentRenderFilteredItemsCached = true;
                unchecked
                {
                    FilteringRunCount++;
                }

                return _preEditSort ?? [];
            }
        }

        /// <summary>
        /// Renders the built-in loading progress bar.
        /// </summary>
        /// <remarks>
        /// Custom loading content (<see cref="LoadingContent"/> or <see cref="LoadingContentBody"/>) replaces the progress bar when it is displayed, which is when the current page has no items.
        /// When items are still present, for example during a refresh, the progress bar is shown instead.
        /// </remarks>
        private bool ShowLoadingProgress =>
            Loading && (CurrentPageItems.Any() || (LoadingContent is null && LoadingContentBody is null));

        protected IEnumerable<T> CurrentPageItems
        {
            get
            {
                if (PagerContent == null)
                {
                    return FilteredItems; // we have no pagination
                }

                if (!HasServerData)
                {
                    var filteredItemCount = GetFilteredItemsCount();
                    var lastPageNo = filteredItemCount == 0
                        ? 0
                        : (filteredItemCount / RowsPerPage);
                    if (filteredItemCount > 0 && filteredItemCount % RowsPerPage == 0)
                    {
                        lastPageNo -= 1;
                    }
                    SetCurrentPage(lastPageNo < CurrentPage ? lastPageNo : CurrentPage);
                }

                return GetItemsOfPage(CurrentPage, RowsPerPage);
            }
        }

        protected IEnumerable<T> GetItemsOfPage(int n, int pageSize)
        {
            if (n < 0 || pageSize <= 0)
            {
                return [];
            }

            if (HasServerData)
            {
                return _serverData.Items ?? [];
            }

            return FilteredItems.Skip(n * pageSize).Take(pageSize);
        }

        /// <inheritdoc/>
        protected override int NumPages => HasServerData
            ? (int)Math.Ceiling(_serverData.TotalItems / (double)RowsPerPage)
            : (int)Math.Ceiling(FilteredItems.Count() / (double)RowsPerPage);

        /// <summary>
        /// Gets the number of filtered items.
        /// </summary>
        /// <returns>When <see cref="ServerData"/> is set, the total number of items, otherwise the number of <see cref="FilteredItems"/>.</returns>
        public override int GetFilteredItemsCount()
        {
            return HasServerData
                ? _serverData.TotalItems
                : FilteredItems.Count();
        }

        /// <summary>
        /// Sets the <see cref="SelectedItem"/>.
        /// </summary>
        /// <param name="item">The new value to set.</param>
        public override void SetSelectedItem(object? item)
        {
            SelectedItem = item.As<T>();
        }

        /// <summary>
        /// Sets the item to edit.
        /// </summary>
        /// <param name="item">The item to edit.</param>
        public override void SetEditingItem(object? item)
        {
            if (!ReferenceEquals(_editingItem, item))
            {
                _editingItem = item;
                if (item is null)
                {
                    _currentRenderFilteredItemsCached = false;
                }
                else if (HasPreEditSort && !IsInPreEditSort(_preEditSort, item))
                {
                    // A row added since the last render is missing from the order frozen for editing, so rebuild it once to show that row (#3279).
                    _preEditSort = null;
                    _currentRenderFilteredItemsCached = false;
                }
            }
        }

        private static bool IsInPreEditSort(IEnumerable<T> preEditSort, object item)
        {
            // A new row can equal a saved one until it gets a key, such as an Id of 0, so reference types match by instance.
            if (!typeof(T).IsValueType)
            {
                foreach (var candidate in preEditSort)
                {
                    if (ReferenceEquals(candidate, item))
                    {
                        return true;
                    }
                }

                return false;
            }

            // Value-type rows match by Equals, as the row picked to render in edit mode does, so a custom Comparer does not apply.
            if (item is T typedItem)
            {
                foreach (var candidate in preEditSort)
                {
                    if (EqualityComparer<T>.Default.Equals(candidate, typedItem))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Gets the position of an item within <see cref="FilteredItems"/>, or <c>-1</c> when it is not present.
        /// </summary>
        /// <remarks>
        /// Equivalent to <c>FilteredItems.ToList().IndexOf(item)</c> without copying the filtered list, which the row markup would otherwise do once per rendered row.
        /// </remarks>
        internal int GetFilteredItemIndex(T item)
        {
            var filteredItems = FilteredItems;
            if (filteredItems is IList<T> list)
            {
                return list.IndexOf(item);
            }

            var index = 0;
            foreach (var candidate in filteredItems)
            {
                if (EqualityComparer<T>.Default.Equals(candidate, item))
                {
                    return index;
                }

                index++;
            }

            return -1;
        }

        /// <summary>
        /// Gets whether <see cref="Items"/> contains the specified item.
        /// </summary>
        /// <param name="item">The item to find.</param>
        /// <returns>When <c>true</c>, the item was found, otherwise <c>false</c>.</returns>
        public override bool ContainsItem(object? item)
        {
            var t = item.As<T>();
            if (t is null)
            {
                return false;
            }

            return Items?.Contains(t) ?? false;
        }

        /// <summary>
        /// Raises the <see cref="SelectedItemsChanged"/> event.
        /// </summary>
        public override void UpdateSelection() => SelectedItemsChanged.InvokeAsync(SelectedItems);

        /// <summary>
        /// Gets the current state of the table.
        /// </summary>
        public override TableContext TableContext
        {
            get
            {
                Context.Table = this;
                Context.TableStateHasChanged = StateHasChanged;
                return Context;
            }
        }

        /// <summary>
        /// Gets the current state of the table.
        /// </summary>
        public TableContext<T> Context { get; } = new();

        private void OnRowCheckboxChanged(bool checkedState, T item)
        {
            if (checkedState)
            {
                Context.Selection.Add(item);
            }
            else
            {
                Context.Selection.Remove(item);
            }

            Context.UpdateRowCheckBoxes();

            if (SelectedItemsChanged.HasDelegate)
            {
                SelectedItemsChanged.InvokeAsync(SelectedItems);
            }
        }

        internal override void OnHeaderCheckboxClicked(bool checkedState)
        {
            if (checkedState)
            {
                foreach (var item in FilteredItems)
                {
                    Context.Selection.Add(item);
                }
            }
            else
            {
                Context.Selection.Clear();
            }

            Context.UpdateRowCheckBoxes();

            if (SelectedItemsChanged.HasDelegate)
            {
                SelectedItemsChanged.InvokeAsync(SelectedItems);
            }

            // The toolbar and row classes can depend on the selection.
            // Render last, because a row that renders with an outdated checkbox raises SelectedItemsChanged.
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Gets the sorted and paginated data for the table.
        /// </summary>
        /// <remarks>
        /// Use the provided <see cref="TableState"/> to request items for a specific page index, page size, sort column, and sort order.<br />  
        /// Return a <see cref="TableData{T}"/> which contains the requested page of items and the total number of items (excluding pagination).<br />
        /// Forward the <see cref="CancellationToken"/> to methods which support it such as <c>HttpClient</c> and <c>DbContext</c> to cancel ongoing requests.<br />  
        /// When this parameter is set, <see cref="Items"/> and <see cref="Filter"/> should not be set.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Table.Data)]
        public Func<TableState, CancellationToken, Task<TableData<T>>>? ServerData { get; set; }

        /// <summary>
        /// Gets the sorted data for the virtualized table from a back end, one window of rows at a time.
        /// </summary>
        /// <remarks>
        /// Use the provided <see cref="TableStateVirtualize"/> to request items for a specific start index, count, sort column, and sort order.<br />
        /// Return a <see cref="TableData{T}"/> which contains the requested window of items and the total number of items.<br />
        /// Forward the <see cref="CancellationToken"/> to methods which support it such as <c>HttpClient</c> and <c>DbContext</c> to cancel ongoing requests.<br />
        /// Set <see cref="MudTableBase.Virtualize"/> to <c>true</c> and <see cref="MudTableBase.Height"/> so only the rows in view are rendered and fetched as the user scrolls.<br />
        /// When this parameter is set, <see cref="Items"/>, <see cref="ServerData"/>, <see cref="Filter"/>, and <see cref="GroupBy"/> should not be set.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Table.Data)]
        public Func<TableStateVirtualize, CancellationToken, Task<TableData<T>>>? VirtualizeServerData { get; set; }

        private void VirtualItemsProviderSync()
        {
            if (VirtualizeServerData == null)
            {
                VirtualItemsProviderDetach();
                return;
            }

            VirtualItemsProviderInitialize();
        }

        private void VirtualItemsProviderDetach()
        {
            if (VirtualItemsProvider == null)
            {
                return;
            }

            // The item source changed away from VirtualizeServerData, so the provider and its rows must not linger.
            VirtualItemsProvider = null;
            _virtualProviderGeneration++;
            _serverData = new() { TotalItems = 0, Items = [] };
            _currentRenderFilteredItemsCached = false;
            Loading = ServerData != null;
            CancelToken();
        }

        private void VirtualItemsProviderInitialize()
        {
            if (VirtualItemsProvider != null || VirtualizeServerData == null)
            {
                return;
            }

            // A fresh provider has no rows yet, so the table is loading until its first fetch returns.
            // Without this, switching back from Items leaves TotalItems at 0, the virtualized container
            // never mounts, and no request is ever made.
            Loading = true;
            var generation = ++_virtualProviderGeneration;
            var lastRequest = 0;
            var storedRequest = 0;

            VirtualItemsProvider = async request =>
            {
                var func = VirtualizeServerData;
                if (func == null)
                {
                    return new ItemsProviderResult<IndexBag<T>>([], 0);
                }

                var currentRequest = ++lastRequest;
                var label = Context.CurrentSortLabel;
                var state = new TableStateVirtualize
                {
                    StartIndex = request.StartIndex,
                    Count = request.Count,
                    SortDirection = Context.SortDirection,
                    SortLabel = label?.SortLabel
                };

                var serverData = await func(state, request.CancellationToken);

                // A cancelled request, or one from a provider that has since been detached, must not
                // replace the current rows or end the loading state even if the callback ignored its token.
                // Requests can also finish out of order, so an older request must not replace a newer one's rows.
                if (!request.CancellationToken.IsCancellationRequested && generation == _virtualProviderGeneration)
                {
                    if (currentRequest > storedRequest)
                    {
                        _serverData = serverData;
                        storedRequest = currentRequest;
                    }

                    _currentRenderFilteredItemsCached = false;
                    if (Loading)
                    {
                        Loading = false;
                        await InvokeAsync(StateHasChanged);
                    }
                }

                return new ItemsProviderResult<IndexBag<T>>(
                    (serverData.Items ?? []).Select((item, index) => new IndexBag<T>(request.StartIndex + index, item)),
                    serverData.TotalItems);
            };
        }

        private CancellationToken CancelToken()
        {
            // Swap in a fresh source before cancelling so the next load never observes the cancelled one.
            // Cancelling can resume a superseded load whose caller starts another load and replaces this source, so its token is read first.
            var next = new CancellationTokenSource();
            var token = next.Token;
            var previous = _cancellationTokenSrc;
            _cancellationTokenSrc = next;
            try
            {
                previous?.Cancel();
            }
            catch
            {
                /*ignored*/
            }
            finally
            {
                previous?.Dispose();
            }

            return token;
        }

        // Virtualized rows render as siblings, so the position in the key keeps keys unique when items compare equal.
        private static List<IndexBag<T>>? ToIndexBags(IEnumerable<T>? source)
            => source?.Select((item, index) => new IndexBag<T>(index, item)).ToList();

        internal override async Task InvokeServerLoadFunc()
        {
            if (!HasServerData)
            {
                return;
            }

            if (VirtualizeServerData != null)
            {
                VirtualItemsProviderInitialize();
                if (_mudVirtualize != null)
                {
                    var refreshToken = CancelToken();
                    await _mudVirtualize.RefreshDataAsync();

                    // A cancelled refresh is owned by its replacement, which ends the loading state when it succeeds.
                    // Render either way once the refresh lands, so a reload without a parent render
                    // still replaces the visible rows with the refreshed ones.
                    if (!refreshToken.IsCancellationRequested && VirtualizeServerData != null)
                    {
                        Loading = false;
                        await InvokeAsync(StateHasChanged);
                    }
                }
                else
                {
                    Loading = true;
                    await InvokeAsync(StateHasChanged);
                    var virtualLabel = Context.CurrentSortLabel;
                    var virtualState = new TableStateVirtualize
                    {
                        StartIndex = 0,
                        Count = 1,
                        SortDirection = Context.SortDirection,
                        SortLabel = virtualLabel?.SortLabel
                    };
                    var virtualToken = CancelToken();
                    TableData<T> virtualData;
                    try
                    {
                        virtualData = await VirtualizeServerData(virtualState, virtualToken);
                    }
                    catch (Exception) when (virtualToken.IsCancellationRequested)
                    {
                        return;
                    }

                    if (virtualToken.IsCancellationRequested || VirtualizeServerData == null)
                    {
                        return;
                    }

                    _serverData = virtualData;
                    _currentRenderFilteredItemsCached = false;
                    Loading = false;
                    await InvokeAsync(StateHasChanged);
                    Context?.PagerStateHasChanged?.Invoke();
                }

                return;
            }

            Loading = true;
            await InvokeAsync(StateHasChanged);
            var label = Context.CurrentSortLabel;

            var state = new TableState
            {
                Page = CurrentPage,
                PageSize = RowsPerPage,
                SortDirection = Context.SortDirection,
                SortLabel = label?.SortLabel
            };

            // Cancel any prior request
            var token = CancelToken();

            // Get data via the ServerData function
            TableData<T> serverData;
            try
            {
                serverData = await ServerData!(state, token);
            }
            catch (Exception) when (token.IsCancellationRequested)
            {
                // A newer load cancelled this one, and it owns the data and the loading state.
                // The outcome no longer matters, including a cancellation that the caller's API wrapped in its own exception type.
                return;
            }

            // Loads can finish out of order, so data from a load that a newer one replaced is stale (#13943).
            if (token.IsCancellationRequested)
            {
                return;
            }

            _serverData = serverData;

            if (CurrentPage * RowsPerPage >= _serverData.TotalItems)
            {
                SetCurrentPage(0);

                // The reset started a load for the first page, so that load ends the loading state and updates the pager.
                if (token.IsCancellationRequested)
                {
                    return;
                }
            }

            Loading = false;
            await InvokeAsync(StateHasChanged);
            Context?.PagerStateHasChanged?.Invoke();
        }

        /// <inheritdoc/>
        protected override void OnAfterRender(bool firstRender)
        {
            base.OnAfterRender(firstRender);
            Context.RefreshSortAfterRemoval();
            if (!firstRender)
            {
                Context?.PagerStateHasChanged?.Invoke();
            }
        }

        /// <inheritdoc/>
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender);
            if (firstRender)
            {
                await InvokeServerLoadFunc();
            }

            TableContext.UpdateRowCheckBoxes(updateGroups: false);
        }

        /// <summary>
        /// Reloads this table's data via the <see cref="ServerData"/> function.
        /// </summary>
        /// <remarks>
        /// Use this method to reload this table's results when <see cref="ServerData"/> is set.
        /// </remarks>
        public Task ReloadServerData()
        {
            return InvokeServerLoadFunc();
        }

        internal override bool Editable => RowEditingTemplate != null || Columns != null;

        //GROUPING:
        private IEnumerable<IGrouping<object, T>> GroupItemsPage => GetItemsOfGroup(GroupBy, CurrentPageItems);

        internal IEnumerable<IGrouping<object, T>> GetItemsOfGroup(TableGroupDefinition<T>? parent, IEnumerable<T>? sourceList)
        {
            if (parent is null || sourceList is null)
            {
                return new List<IGrouping<object, T>>();
            }

            if (parent.Selector is not null)
            {
                return sourceList.GroupBy(parent.Selector).ToList();
            }

            return new List<IGrouping<object, T>>();
        }

        internal void OnGroupHeaderCheckboxClicked(bool checkedState, IEnumerable<T> items)
        {
            if (checkedState)
            {
                foreach (var item in items)
                {
                    Context.Selection.Add(item);
                }
            }
            else
            {
                foreach (var item in items)
                {
                    Context.Selection.Remove(item);
                }
            }

            Context.UpdateRowCheckBoxes();

            if (SelectedItemsChanged.HasDelegate)
            {
                SelectedItemsChanged.InvokeAsync(SelectedItems);
            }

            // Render last, as in OnHeaderCheckboxClicked.
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Expands all groups within this table.
        /// </summary>
        public void ExpandAllGroups()
        {
            ToggleExpandGroups(expand: true);
        }

        /// <summary>
        /// Collapses all groups within this table.
        /// </summary>
        public void CollapseAllGroups()
        {
            ToggleExpandGroups(expand: false);
        }

        private void ToggleExpandGroups(bool expand)
        {
            if (_groupBy is not null)
            {
                _groupBy.IsInitiallyExpanded = expand;
                Context?.GroupRows
                    .Where(gr => gr.GroupDefinition == _groupBy)
                    .ToList()
                    .ForEach(gr => gr.Expanded = _groupBy.IsInitiallyExpanded);
            }
        }

        private string ClearFilterCache()
        {
            _currentRenderFilteredItemsCached = false;
            return "";
        }

        /// <summary>
        /// Releases resources used by this table.
        /// </summary>
        public void Dispose()
        {
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            try
            {
                _cancellationTokenSrc?.Cancel();
            }
            catch
            {
                /*ignored*/
            }

            _cancellationTokenSrc?.Dispose();
        }

        /// <summary>
        /// Scrolls the table to bring the specified item into view.
        /// </summary>
        /// <param name="item">The item to scroll to.</param>
        public async Task ScrollToItemAsync(T item)
        {
            var items = FilteredItems.ToList();
            var itemIndex = items.IndexOf(item);

            if (itemIndex >= 0)
            {
                if (IsVirtualized)
                {
                    var targetItemId = $"{_tableId}_row_{itemIndex}";
                    await ScrollManager.ScrollToVirtualizedItemAsync(_tableId, itemIndex, ItemSize, targetItemId, ScrollBehavior.Smooth);
                }
                else
                {
                    var targetItemId = $"{_tableId}_row_{itemIndex}";
                    await ScrollManager.ScrollIntoViewAsync($"#{targetItemId}", ScrollBehavior.Smooth);
                }
            }
        }

        /// <summary>
        /// Scrolls to the specified item and sets focus to a specific cell within its row.
        /// </summary>
        /// <param name="item">The item whose row should be focused.</param>
        /// <param name="cellIndex">The index of the cell to focus within the row.</param>
        public async Task FocusCellAsync(T item, int cellIndex)
        {
            var items = FilteredItems.ToList();
            var itemIndex = items.IndexOf(item);

            if (itemIndex >= 0)
            {
                var targetItemId = $"{_tableId}_row_{itemIndex}";

                if (IsVirtualized)
                {
                    await ScrollManager.ScrollToVirtualizedItemAsync(_tableId, itemIndex, ItemSize, targetItemId);
                }
                else
                {
                    await ScrollManager.ScrollIntoViewAsync($"#{targetItemId}", ScrollBehavior.Auto);
                }

                await JSRuntime.InvokeVoidAsyncIgnoreDisconnected("mudTableCell.focusCell", targetItemId, cellIndex);
                await JSRuntime.InvokeVoidAsyncIgnoreDisconnected("mudTableCell.selectCell", targetItemId, cellIndex);
            }
        }
    }
}
