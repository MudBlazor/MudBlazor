// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections.Specialized;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.JSInterop;
using MudBlazor.Extensions;
using MudBlazor.State;
using MudBlazor.Utilities;
using MudBlazor.Utilities.Clone;

namespace MudBlazor
{
    /// <summary>
    /// Displays rows of data in a sortable, filterable grid with multiselection, pagination, inline editing, grouping, and aggregation.
    /// </summary>
    /// <remarks>
    /// Supports server-side sorting, filtering, and paging of large datasets, including through an <see cref="IQueryable{T}"/> source.
    /// </remarks>
    /// <typeparam name="T">The type of data represented by each row in this grid.</typeparam>
    /// <seealso cref="Column{T}" />
    /// <seealso cref="MudDataGridPager{T}" />
    /// <seealso cref="MudTable{T}" />
    [CascadingTypeParameter(nameof(T))]
    public partial class MudDataGrid<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T> : MudComponentBase, IDisposable
    {
        [Inject]
        private IJSRuntime JsRuntime { get; set; } = null!;

        private MudForm? _editForm;
        internal int? _rowsPerPage;
        private int _currentPage = 0;
        private bool _scrollToTopPending;
        internal bool _groupInitialExpanded = true;
        internal MudVirtualize<IndexBag<T>>? _mudVirtualize;
        private bool _isFirstRendered = false;
        private bool _filtersMenuVisible = false;
        private bool _columnsPanelVisible = false;
        private bool _pendingParameterDrivenColumnOrderNormalization;
        private int _columnOrderParameterGeneration;
        private readonly HashSet<Column<T>> _columnsWithInitialOrderPlacement = [];
        internal HashSet<T> _openHierarchies;
        private int _expandSingleRowRequest;
        private HashSet<T> _initialExpansions;
        private Func<T, bool>? _initialExpandedFunc = null;
        private Func<T, bool>? _buttonDisabledFunc = null;
        private EventCallback<DataGridHierarchyVisibilityToggledEventArgs<T>> _hierarchyColumnVisibilityToggled;
        private string _columnsPanelSearch = string.Empty;
        private MudDropContainer<Column<T>>? _dropContainer;
        private MudDropContainer<Column<T>>? _columnsPanelDropContainer;
        private readonly PropertyInfo[] _properties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        private CancellationTokenSource? _serverDataCancellationTokenSource;
        private INotifyCollectionChanged? _trackedCollection;
        private IEnumerable<T>? _currentRenderFilteredItemsCache = null;
        internal GroupDefinition<T>? _groupDefinition;
        internal Dictionary<GroupKey, bool> _groupExpansionsDict = [];
        private GridData<T> _serverData = new() { TotalItems = 0, Items = Array.Empty<T>() };
        private Func<IFilterDefinition<T>> _defaultFilterDefinitionFactory = () => new FilterDefinition<T>();
        private (double Top, double Left) _filtersMenuPosition = (0, 0);
        private (double Top, double Left) _columnsPanelPosition = (0, 0);
        private Guid? _filterDefinitionIdToFocus;

        private readonly ParameterState<T?> _selectedItemState;
        private readonly ParameterState<HashSet<T>?> _selectedItemsState;
        private readonly ParameterState<bool> _expandSingleRowState;
        private int _nextColumnRegistrationIndex;

        private const string PrePrefix = "__mud_dg_pre__:";
        private const string PostPrefix = "__mud_dg_post__:";

        /// <summary>
        /// Holds the editors of the row being edited, which are the only controls a commit validates.
        /// </summary>
        internal readonly DataGridInlineEditValidator _inlineEditValidator;

        /// <summary>
        /// Inline data attributes for positioning the menu at the cursor's location.
        /// </summary>
        internal Dictionary<string, object> FiltersPositionAttributes => new()
        {
            { "data-pc-x", _filtersMenuPosition.Left.ToString(CultureInfo.InvariantCulture) },
            { "data-pc-y", _filtersMenuPosition.Top.ToString(CultureInfo.InvariantCulture) }
        };

        internal Dictionary<string, object> ColumnsPanelPositionAttributes => new()
        {
            { "data-pc-x", _columnsPanelPosition.Left.ToString(CultureInfo.InvariantCulture) },
            { "data-pc-y", _columnsPanelPosition.Top.ToString(CultureInfo.InvariantCulture) }
        };

        public MudDataGrid()
        {
            _inlineEditValidator = new DataGridInlineEditValidator(() => Validator);
            Selection = new HashSet<T>(Comparer);
            SelectedItems = new HashSet<T>(Comparer);
            _openHierarchies = new HashSet<T>(Comparer);
            _initialExpansions = new HashSet<T>(Comparer);
            using var registerScope = CreateRegisterScope();
            registerScope.RegisterParameter<IEnumerable<T>?>(nameof(Items))
                .WithParameter(() => Items)
                .WithChangeHandler(OnItemsChangedAsync);

            _selectedItemState = registerScope.RegisterParameter<T?>(nameof(SelectedItem))
                .WithParameter(() => SelectedItem)
                .WithEventCallback(() => SelectedItemChanged)
                .WithChangeHandler(OnSelectedItemChangedAsync);

            _selectedItemsState = registerScope.RegisterParameter<HashSet<T>?>(nameof(SelectedItems))
                .WithParameter(() => SelectedItems)
                .WithEventCallback(() => SelectedItemsChanged)
                .WithChangeHandler(OnSelectedItemsChanged);

            _expandSingleRowState = registerScope.RegisterParameter<bool>(nameof(ExpandSingleRow))
                .WithParameter(() => ExpandSingleRow)
                .WithChangeHandler(OnExpandSingleRowChangedAsync);

            registerScope.RegisterParameter<IEqualityComparer<T>?>(nameof(Comparer))
                .WithParameter(() => Comparer)
                .WithChangeHandler(OnComparerChanged);
        }

        protected string Classname =>
            new CssBuilder("mud-table")
                .AddClass("mud-data-grid")
                .AddClass("mud-xs-table", Breakpoint == Breakpoint.Xs)
                .AddClass("mud-sm-table", Breakpoint == Breakpoint.Sm)
                .AddClass("mud-md-table", Breakpoint == Breakpoint.Md)
                .AddClass("mud-lg-table", Breakpoint == Breakpoint.Lg || Breakpoint == Breakpoint.Always)
                .AddClass("mud-xl-table", Breakpoint == Breakpoint.Xl || Breakpoint == Breakpoint.Always)
                .AddClass("mud-table-dense", Dense)
                .AddClass("mud-table-hover", Hover)
                .AddClass("mud-table-bordered", Bordered)
                .AddClass("mud-table-striped", Striped)
                .AddClass("mud-table-outlined", Outlined)
                .AddClass("mud-table-square", Square)
                .AddClass("mud-table-sticky-header", FixedHeader)
                .AddClass("mud-table-sticky-footer", FixedFooter)
                .AddClass($"mud-elevation-{Elevation}", !Outlined)
                .AddClass(Class)
                .Build();

        protected string Stylename =>
            new StyleBuilder()
                .AddStyle("overflow-x", "auto", when: HorizontalScrollbar || ColumnResizeMode == ResizeMode.Container)
                .AddStyle("position", "relative", when: HasStickyColumns)
                .AddStyle(Style)
                .Build();

        protected string TableStyle =>
            new StyleBuilder()
                .AddStyle("height", Height, !string.IsNullOrWhiteSpace(Height))
                .AddStyle("display", "block", when: HorizontalScrollbar)
                .Build();

        protected string TableRootStyle =>
            new StyleBuilder()
                .AddStyle("width", "max-content", when: HorizontalScrollbar || ColumnResizeMode == ResizeMode.Container)
                .AddStyle("min-width", "100%", when: HorizontalScrollbar || ColumnResizeMode == ResizeMode.Container)
                .Build();

        protected string TableClass =>
            new CssBuilder("mud-table-container")
                .AddClass("cursor-col-resize", when: IsResizing)
                .AddClass("overflow-visible-table", when: ColumnReorderMode == DataGridDragAndDropColumnReorderMode.Insert)
                .Build();

        protected string HeadClassname =>
            new CssBuilder("mud-table-head")
                .AddClass(HeaderClass)
                .AddClass("mud-table-dense", Dense)
                .Build();

        protected string FootClassname =>
            new CssBuilder("mud-table-foot")
                .AddClass(FooterClass).Build();

        protected string BodyClassname =>
            new CssBuilder("mud-table-body")
                .AddClass("mud-table-body-virtualized", Virtualize)
                .Build();

        protected string HeaderFooterStyle =>
            new StyleBuilder()
                .AddStyle("position", "sticky", when: HasStickyColumns)
                .AddStyle("left", "0px", when: HasStickyColumns)
                .Build();

        protected string ColumnsPanelClassname =>
            new CssBuilder()
                .AddClass("mud-data-grid-columns-panel")
                .AddClass("px-2")
                .AddClass("mud-popover-position-override")
                .AddClass("mud-data-grid-columns-panel-dense", when: Dense)
                .Build();

        private string GetInsertDropZoneClass(string positionClass) =>
            new CssBuilder("grid-dropzone")
                .AddClass(positionClass)
                .AddClass("grid-dropzone-active", when: _dropContainer?.TransactionInProgress() == true)
                .Build();

        protected override void OnParametersSet()
        {
            base.OnParametersSet();
            if (Items != null)
            {
                if (ServerData != null)
                {
                    throw new InvalidOperationException(
                        $"{GetType()} can only accept one item source from its parameters. " +
                        $"Do not supply both '{nameof(Items)}' and '{nameof(ServerData)}'.");
                }
                if (VirtualizeServerData != null)
                {
                    throw new InvalidOperationException(
                        $"{GetType()} can only accept one item source from its parameters. " +
                        $"Do not supply both '{nameof(Items)}' and '{nameof(VirtualizeServerData)}'.");
                }
                return;
            }

            if (VirtualizeServerData != null)
            {
                if (ServerData != null)
                {
                    throw new InvalidOperationException(
                        $"{GetType()} can only accept one item source from its parameters. " +
                        $"Do not supply both '{nameof(VirtualizeServerData)}' and '{nameof(ServerData)}'.");
                }
                if (QuickFilter != null)
                {
                    throw new InvalidOperationException(
                        $"Do not supply both '{nameof(VirtualizeServerData)}' and '{nameof(QuickFilter)}'.");
                }
                return;
            }

            if (ServerData != null && QuickFilter != null)
            {
                throw new InvalidOperationException(
                    $"Do not supply both '{nameof(ServerData)}' and '{nameof(QuickFilter)}'.");
            }
        }

        internal SortDirection GetColumnSortDirection(string? columnName)
        {
            if (columnName == null)
            {
                return SortDirection.None;
            }

            if (SortDefinitions.TryGetValue(columnName, out var sortDefinition))
            {
                return sortDefinition.Descending ? SortDirection.Descending : SortDirection.Ascending;
            }

            return SortDirection.None;
        }

        protected int numPages
        {
            get
            {
                if (HasServerData)
                    return (int)Math.Ceiling(_serverData.TotalItems / (double)RowsPerPage);

                return (int)Math.Ceiling(FilteredItems.Count() / (double)RowsPerPage);
            }
        }

        internal static bool RenderedColumnsItemsSelector(Column<T> item, string dropZone) => item?.PropertyName == dropZone;

        private static void Move<TItem>(List<TItem> list, int fromIndex, int toIndex, int positionModifier)
        {
            if (fromIndex == toIndex)
            {
                return;
            }

            var item = list[fromIndex];
            list.RemoveAt(fromIndex);

            if (fromIndex < toIndex)
            {
                toIndex--;
            }

            list.Insert(toIndex + positionModifier, item);
        }

        private static void Swap<TItem>(List<TItem> list, int indexA, int indexB)
        {
            (list[indexB], list[indexA]) = (list[indexA], list[indexB]);
        }

        private Task ItemUpdatedAsync(MudItemDropInfo<Column<T>> dropItem)
        {
            Debug.Assert(dropItem.Item is not null);

            var dragAndDropSource = RenderedColumns.SingleOrDefault(rc => rc.PropertyName == dropItem.Item?.PropertyName);
            var destinationPropertyName = dropItem.DropzoneIdentifier;
            if (ColumnReorderMode == DataGridDragAndDropColumnReorderMode.Insert)
            {
                if (dropItem.DropzoneIdentifier.StartsWith(PrePrefix, StringComparison.Ordinal))
                {
                    destinationPropertyName = dropItem.DropzoneIdentifier[PrePrefix.Length..];
                }
                else if (dropItem.DropzoneIdentifier.StartsWith(PostPrefix, StringComparison.Ordinal))
                {
                    destinationPropertyName = dropItem.DropzoneIdentifier[PostPrefix.Length..];
                }
            }

            var dragAndDropDestination = RenderedColumns.SingleOrDefault(rc => rc.PropertyName == destinationPropertyName);
            if (dragAndDropSource != null && dragAndDropDestination != null)
            {
                var dragAndDropSourceIndex = RenderedColumns.IndexOf(dragAndDropSource);
                var dragAndDropDestinationIndex = RenderedColumns.IndexOf(dragAndDropDestination);
                if (!CanMoveColumn(dragAndDropSource, dragAndDropDestinationIndex))
                {
                    return Task.CompletedTask;
                }

                dropItem.Item.Identifier = dropItem.DropzoneIdentifier;
                if (ColumnReorderMode == DataGridDragAndDropColumnReorderMode.Insert)
                {
                    var position = dropItem.DropzoneIdentifier.StartsWith(PostPrefix, StringComparison.Ordinal) ? 1 : 0;
                    Move(RenderedColumns, dragAndDropSourceIndex, dragAndDropDestinationIndex, position);
                }
                else
                {
                    Swap(RenderedColumns, dragAndDropSourceIndex, dragAndDropDestinationIndex);
                }

                Debug.Assert(dragAndDropSource.HeaderCell is not null);
                Debug.Assert(dragAndDropDestination.HeaderCell is not null);

                if (RenderedColumns.IndexOf(dragAndDropSource) == dragAndDropSourceIndex)
                {
                    return Task.CompletedTask;
                }

                return UpdateColumnOrderStateAsync(dragAndDropSource, dragAndDropSourceIndex);
            }
            return Task.CompletedTask;
        }

        /// <summary>
        /// The columns currently being displayed.
        /// </summary>
        public readonly List<Column<T>> RenderedColumns = new List<Column<T>>();

        // Full-width rows must not span past the header, because `table-layout: fixed` would divide the width across the extra columns.
        internal int VisibleColumnSpan => Math.Max(1, RenderedColumns.Where(column => !column.HiddenState.Value).Sum(column => column.HeaderColSpan));

        internal T? _editingItem;

        internal T? _editingSourceItem;

        internal T? _previousEditingItem;
        internal bool _isEditFormOpen;

        // Identifies the form save in progress.
        // Canceling the edit clears it.
        private object? _formSave;

        // Identifies the inline save in progress.
        // Canceling the edit or editing another row clears it, so that row can be saved in the meantime.
        private object? _inlineSave;

        // The inline save that was still being validated when the edit was canceled, so it must not save anything.
        private object? _canceledInlineSave;

        // converters
        private readonly IConverter<bool, bool?> _oppositeBoolConverter = Conversions.From(value => !value, (bool? value) => !value ?? true);

        #region Notify Children Delegates

        internal Action<Dictionary<string, SortDefinition<T>>, HashSet<string>?>? SortChangedEvent { get; set; }
        internal Action? StartedEditingItemEvent { get; set; }
        internal Action? EditingCanceledEvent { get; set; }

        /// <summary>
        /// Occurs when the pager state has changed.
        /// </summary>
        public Action? PagerStateHasChangedEvent { get; set; }

        #endregion

        #region EventCallbacks

        /// <summary>
        /// Occurs when the <see cref="SortDefinitions"/> have changed.
        /// </summary>
        /// <remarks>
        /// This callback is raised when the grid's sort state is updated.
        /// When <see cref="ServerData"/> or <see cref="VirtualizeServerData"/> is used,
        /// it is invoked before the data reload triggered by the new sort completes.
        /// </remarks>
        [Parameter]
        public EventCallback<Dictionary<string, SortDefinition<T>>> SortChanged { get; set; }

        /// <summary>
        /// Occurs when the <see cref="SelectedItem"/> has changed.
        /// </summary>
        /// <remarks>
        /// This typically occurs when a row has been clicked.
        /// </remarks>
        [Parameter]
        public EventCallback<T?> SelectedItemChanged { get; set; }

        /// <summary>
        /// Occurs when the <see cref="SelectedItems"/> have changed.
        /// </summary>
        /// <remarks>
        /// This typically occurs when one or more rows have been clicked when <see cref="MultiSelection"/> is <c>true</c>.
        /// </remarks>
        [Parameter]
        public EventCallback<HashSet<T>?> SelectedItemsChanged { get; set; }

        /// <summary>
        /// Occurs when a row has been clicked.
        /// </summary>
        [Parameter]
        public EventCallback<DataGridRowClickEventArgs<T>> RowClick { get; set; }

        /// <summary>
        /// Occurs when a row has been right-clicked.
        /// </summary>
        [Parameter]
        public EventCallback<DataGridRowClickEventArgs<T>> RowContextMenuClick { get; set; }

        /// <summary>
        /// Occurs when a cell has been clicked.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.DataGrid.Selecting)]
        public EventCallback<DataGridCellClickEventArgs<T>> CellClick { get; set; }

        /// <summary>
        /// Occurs when a cell has been right-clicked.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.DataGrid.Selecting)]
        public EventCallback<DataGridCellClickEventArgs<T>> CellContextMenuClick { get; set; }

        /// <summary>
        /// Occurs when edit mode begins for an item.
        /// </summary>
        /// <remarks>
        /// Use this event to react when editing starts. For form field changes, use <see cref="FormFieldChanged"/>.
        /// For save and cancel notifications, use <see cref="CommittedItemChanges"/>, <see cref="CommittedItemChanged"/>,
        /// or <see cref="CanceledEditingItem"/>.
        /// </remarks>
        [Parameter]
        public EventCallback<T> StartedEditingItem { get; set; }

        /// <summary>
        /// Occurs when editing of an item has been canceled.
        /// </summary>
        /// <remarks>
        /// This event is raised instead of <see cref="CommittedItemChanges"/> and <see cref="CommittedItemChanged"/>
        /// when the edit operation is canceled.
        /// A save that is already running when the edit is canceled still completes and raises <see cref="CommittedItemChanged"/>.
        /// In <see cref="DataGridEditMode.Form"/> mode, closing the edit dialog by clicking outside it or pressing Escape also cancels the edit.
        /// </remarks>
        [Parameter]
        public EventCallback<T> CanceledEditingItem { get; set; }

        /// <summary>
        /// Invoked when the user saves changes to an item, allowing validation, persistence, or other pre-commit work.
        /// </summary>
        /// <remarks>
        /// In <see cref="DataGridEditMode.Form"/>, this callback receives the edited copy before values are applied to
        /// the source item. Return <see cref="DataGridEditFormAction.Close"/> to continue or
        /// <see cref="DataGridEditFormAction.KeepOpen"/> to leave the form open for corrections.
        /// Use <see cref="CommittedItemChanged"/> to react after the source item has been updated.
        /// </remarks>
        [Parameter]
        public Func<T, Task<DataGridEditFormAction>>? CommittedItemChanges { get; set; }

        /// <summary>
        /// Occurs after committed changes have been applied to the underlying item.
        /// </summary>
        /// <remarks>
        /// Use this callback for post-commit logic. In <see cref="DataGridEditMode.Form"/>, it runs after
        /// <see cref="CommittedItemChanges"/> completes and after values are copied to the source item.
        /// In <see cref="DataGridEditMode.Cell"/>, it runs after <see cref="CommittedItemChanges"/> completes,
        /// with the already-updated item.
        /// </remarks>
        [Parameter]
        public EventCallback<T> CommittedItemChanged { get; set; }

        /// <summary>
        /// Occurs when a field changes in the edit dialog.
        /// </summary>
        /// <remarks>
        /// This event only occurs in <see cref="DataGridEditMode.Form"/> and fires for individual field changes before save.
        /// </remarks>
        [Parameter]
        public EventCallback<FormFieldChangedEventArgs> FormFieldChanged { get; set; }

        /// <summary>
        /// Occurs when a column is successfully reordered by the user.
        /// </summary>
        /// <remarks>
        /// This event is not raised when column order is restored through the <see cref="Column{T}.Order"/> parameter.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.DataGrid.Behavior)]
        public EventCallback<DataGridColumnOrderChangedEventArgs<T>> ColumnOrderChanged { get; set; }

        /// <summary>
        /// Occurs when hierarchy visibility toggled.
        /// </summary>
        [Parameter]
        public EventCallback<DataGridHierarchyVisibilityToggledEventArgs<T>> HierarchyVisibilityToggled { get; set; }

        /// <summary>
        /// Occurs when the active filters have changed.
        /// </summary>
        /// <remarks>
        /// This callback receives the current active filters after the change is applied.
        /// </remarks>
        [Parameter]
        public EventCallback<IReadOnlyCollection<IFilterDefinition<T>>> FilterChanged { get; set; }

        #endregion

        #region Parameters
        /// <summary>
        /// Attributes for the HTML table element, such as <c>aria-label</c> and <c>aria-labelledby</c>.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.DataGrid.Behavior)]
        public Dictionary<string, object?> TableAttributes { get; set; } = [];

        /// <summary>
        /// Allows columns to be reordered via the columns panel.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        public bool ColumnsPanelReordering { get; set; } = false;

        [CascadingParameter(Name = "RightToLeft")]
        private bool RightToLeft { get; set; }

        /// <summary>
        /// Allows columns to be reordered via drag-and-drop.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.  Can be overridden for individual columns via <see cref="Column{T}.DragAndDropEnabled"/>.
        /// </remarks>
        [Parameter]
        public bool DragDropColumnReordering { get; set; } = false;

        /// <summary>
        /// The icon displayed when hovering over a draggable column.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Icons.Material.Filled.DragIndicator"/>.  Use the <see cref="DragIndicatorSize"/> property to control this icon's size.
        /// </remarks>
        [Parameter]
        public string DragIndicatorIcon { get; set; } = Icons.Material.Filled.DragIndicator;

        /// <summary>
        /// The size of the icon displayed when hovering over a draggable column.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Size.Small"/>.  Use the <see cref="DragIndicatorIcon"/> property to control which icon is displayed.
        /// </remarks>
        [Parameter]
        public Size DragIndicatorSize { get; set; } = Size.Small;

        /// <summary>
        /// The CSS class applied to columns where a dragged column can be dropped.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>drop-allowed</c>.
        /// </remarks>
        [Parameter]
        public string DropAllowedClass { get; set; } = "drop-allowed";

        /// <summary>
        /// The CSS class applied to columns where a dragged column cannot be dropped.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>drop-not-allowed</c>.
        /// </remarks>
        [Parameter]
        public string DropNotAllowedClass { get; set; } = "drop-not-allowed";

        /// <summary>
        /// Shows drop locations for columns even when not currently dragging a column.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        public bool ApplyDropClassesOnDragStarted { get; set; } = false;

        /// <summary>
        /// Sorts data in the grid.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="SortMode.Multiple"/>.  Can be overridden for individual columns via <see cref="Column{T}.Sortable"/>.
        /// </remarks>
        [Parameter]
        public SortMode SortMode { get; set; } = SortMode.Multiple;

        /// <summary>
        /// The icon shown when a column is sortable.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Icons.Material.Filled.ArrowUpward"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.DataGrid.Appearance)]
        public string SortIcon { get; set; } = Icons.Material.Filled.ArrowUpward;

        /// <summary>
        /// Allows filtering of data in this grid.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.  Can be overridden for individual columns via <see cref="Column{T}.Filterable"/>.
        /// </remarks>
        [Parameter]
        public bool Filterable { get; set; } = false;

        /// <summary>
        /// Allows columns to be hidden.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.  Can be overridden for individual columns via <see cref="Column{T}.Hideable"/>.
        /// </remarks>
        [Parameter]
        public bool Hideable { get; set; } = false;

        /// <summary>
        /// Shows options for columns.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>true</c>.  Can be overridden for individual columns via <see cref="Column{T}.ShowColumnOptions"/>.
        /// </remarks>
        [Parameter]
        public bool ShowColumnOptions { get; set; } = true;

        /// <summary>
        /// The breakpoint at which the grid switches to mobile layout.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Breakpoint.Xs"/>.  Supported values are <c>None</c>, <c>Xs</c>, <c>Sm</c>, <c>Md</c>, <c>Lg</c> and <c>Xl</c>.
        /// </remarks>
        [Parameter]
        public Breakpoint Breakpoint { get; set; } = Breakpoint.Xs;

        /// <summary>
        /// The size of the drop shadow.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>1</c>.  A higher number creates a heavier drop shadow.  Use a value of <c>0</c> for no shadow.
        /// </remarks>
        [Parameter]
        public int Elevation { set; get; } = 1;

        /// <summary>
        /// Disables rounded corners.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        public bool Square { get; set; }

        /// <summary>
        /// Shows an outline around this grid.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        public bool Outlined { get; set; }

        /// <summary>
        /// Shows left and right borders for each column.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        public bool Bordered { get; set; }

        /// <summary>
        /// The content for any column groupings.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This property specifies a groupedColumns of one or more columns in a table for formatting.  For example:
        /// </para>
        /// <para>
        /// table
        ///     colgroup
        ///        col span="2" style="background-color:red"
        ///        col style="background-color:yellow"
        ///      colgroup
        ///      header
        ///      body
        /// table
        /// </para>
        /// </remarks>
        [Parameter]
        public RenderFragment? ColGroup { get; set; }

        /// <summary>
        /// Uses compact padding.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        public bool Dense { get; set; }

        /// <summary>
        /// Highlights rows when hovering over them.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        public bool Hover { get; set; }

        /// <summary>
        /// Shows alternating row styles.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        public bool Striped { get; set; }

        /// <summary>
        /// Fixes the header in place even as the grid is scrolled.
        /// </summary>
        /// <remarks>
        /// Set the <see cref="Height"/> property to make this grid scrollable.
        /// </remarks>
        [Parameter]
        public bool FixedHeader { get; set; }

        /// <summary>
        /// Fixes the footer in place even as the grid is scrolled.
        /// </summary>
        /// <remarks>
        /// Set the <see cref="Height"/> property to make this grid scrollable.
        /// </remarks>
        [Parameter]
        public bool FixedFooter { get; set; }

        /// <summary>
        /// Shows icons for each column filter.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>true</c>.  Can be overridden for individual columns via <see cref="Column{T}.ShowFilterIcon"/>.
        /// </remarks>
        [Parameter]
        public bool ShowFilterIcons { get; set; } = true;

        /// <summary>
        /// The empty filter icon shown on a column when <see cref="Filterable"/> is <c>true</c> and no filters are applied to this column.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.DataGrid.Appearance)]
        public string FilterIconEmpty { get; set; } = Icons.Material.Outlined.FilterAlt;

        /// <summary>
        /// The filled filter icon shown on a column when <see cref="Filterable"/> is <c>true</c> and filters are applied to this column.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.DataGrid.Appearance)]
        public string FilterIconFilled { get; set; } = Icons.Material.Filled.FilterAlt;

        /// <summary>
        /// The clear filter icon shown on a column when <see cref="Filterable"/> is <c>true</c> to remove filters applied to this column.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.DataGrid.Appearance)]
        public string FilterIconClear { get; set; } = Icons.Material.Filled.FilterAltOff;

        /// <summary>
        /// The icon used for column options menus in header cells.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Icons.Material.Filled.MoreVert"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.DataGrid.Appearance)]
        public string ColumnOptionsIcon { get; set; } = Icons.Material.Filled.MoreVert;

        /// <summary>
        /// The way that this grid filters data.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="DataGridFilterMode.Simple"/>.
        /// </remarks>
        [Parameter]
        public DataGridFilterMode FilterMode { get; set; }

        /// <summary>
        /// The case sensitivity setting for columns with <c>string</c> values.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="DataGridFilterCaseSensitivity.Default"/>.
        /// </remarks>
        [Parameter]
        public DataGridFilterCaseSensitivity FilterCaseSensitivity { get; set; }

        /// <summary>
        /// The template used to display each filter.
        /// </summary>
        [Parameter]
        public RenderFragment<MudDataGrid<T>>? FilterTemplate { get; set; }

        /// <summary>
        /// The filter definitions for all columns.
        /// </summary>
        /// <remarks>
        /// When using a <see cref="FilterMode"/> of <see cref="DataGridFilterMode.Simple"/>, this property is managed automatically.
        /// Unless <see cref="ServerData"/> or <see cref="VirtualizeServerData"/> is set, an item is shown only when it matches every definition.
        /// To match any of several values in one column, set a <see cref="FilterDefinition{T}.FilterFunction"/> that checks them all.
        /// </remarks>
        [Parameter]
        public List<IFilterDefinition<T>> FilterDefinitions { get; set; } = new List<IFilterDefinition<T>>();

        /// <summary>
        /// The sort definitions for all columns.
        /// </summary>
        /// <remarks>
        /// When using a <see cref="FilterMode"/> of <see cref="DataGridFilterMode.Simple"/>, this property is managed automatically.
        /// </remarks>
        [Parameter]
        public Dictionary<string, SortDefinition<T>> SortDefinitions { get; set; } = new Dictionary<string, SortDefinition<T>>();

        /// <summary>
        /// Renders only visible items instead of all items.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.  Only works when <see cref="Height"/> is set.  This feature can improve performance for large data sets.
        /// </remarks>
        [Parameter]
        public bool Virtualize { get; set; }

        /// <summary>
        /// A RenderFragment that will be used as a placeholder when the Virtualize component is asynchronously loading data.
        /// This placeholder is displayed for each item in the data source that is yet to be loaded. Useful for presenting a loading indicator
        /// in a data grid row while the actual data is being fetched from the server.
        /// </summary>
        [Parameter]
        public RenderFragment? RowLoadingContent { get; set; }

        /// <summary>
        /// The number of additional items rendered outside the visible region when <see cref="Virtualize"/> is <c>true</c>.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>3</c>.  This value can reduce the amount of rendering during scrolling, but higher values can affect performance.
        /// </remarks>
        [Parameter]
        public int OverscanCount { get; set; } = 3;

        /// <summary>
        /// The height of each row, in pixels, when <see cref="Virtualize"/> is <c>true</c>.
        /// </summary>
        [Parameter]
        public float ItemSize { get; set; } = 50f;

        /// <summary>
        /// The CSS class applied to each row.
        /// </summary>
        /// <remarks>
        /// Multiple classes must be separated by spaces.  Note that some CSS settings are overridden by other styles, such as those from <see cref="MudTd"/>.
        /// </remarks>
        [Parameter]
        public string? RowClass { get; set; }

        /// <summary>
        /// The CSS styles applied to each row.
        /// </summary>
        /// <remarks>
        /// Some CSS settings are overridden by other styles, such as those from <see cref="MudTd"/>.
        /// </remarks>
        [Parameter]
        public string? RowStyle { get; set; }

        /// <summary>
        /// The function which calculates CSS classes for each row.
        /// </summary>
        /// <remarks>
        /// The function passes the current item and row index as parameters.
        /// </remarks>
        [Parameter]
        public Func<T, int, string>? RowClassFunc { get; set; }

        /// <summary>
        /// The function which calculates CSS styles for each row.
        /// </summary>
        /// <remarks>
        /// The function passes the current item and row index as parameters.
        /// </remarks>
        [Parameter] public Func<T, int, string>? RowStyleFunc { get; set; }

        /// <summary>
        /// Allows selection of more than one row.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        public bool MultiSelection { get; set; }

        /// <summary>
        /// Selects or deselects a row when it is clicked.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>true</c>.  When <c>false</c>, rows are only selected through a <see cref="SelectColumn{T}"/> checkbox or in code.
        /// <see cref="RowClick"/> is raised either way, so a click can still be handled without changing <see cref="SelectedItem"/> or <see cref="SelectedItems"/>.
        /// </remarks>
        [Parameter]
        public bool SelectOnRowClick { get; set; } = true;

        /// <summary>
        /// Selects the row when focus enters an editor in cell edit mode.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>. Applies only to single selection with <see cref="SelectOnRowClick"/> enabled.
        /// Clicking an editable cell selects its row without toggling it off.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.DataGrid.Selecting)]
        public bool SelectOnCellEditFocus { get; set; }

        /// <summary>
        /// Allows the selection to be changed by the user.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>true</c>.  When <c>false</c>, <see cref="SelectedItem"/> and <see cref="SelectedItems"/> can still be set in code.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.DataGrid.Selecting)]
        public bool SelectionChangeable { get; set; } = true;

        /// <summary>
        /// Controls how cell values are edited.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>.  Only works when <see cref="ReadOnly"/> is <c>false</c>.
        /// </remarks>
        [Parameter]
        public DataGridEditMode? EditMode { get; set; }

        /// <summary>
        /// The behavior which begins editing a cell when <see cref="EditMode"/> is <see cref="DataGridEditMode.Form"/>.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="DataGridEditTrigger.Manual"/>.
        /// </remarks>
        [Parameter]
        public DataGridEditTrigger? EditTrigger { get; set; } = DataGridEditTrigger.Manual;

        /// <summary>
        /// Any options applied to the edit dialog when <see cref="EditMode"/> is <see cref="DataGridEditMode.Form"/>.
        /// </summary>
        [Parameter]
        public DialogOptions? EditDialogOptions { get; set; }

        /// <summary>
        /// The technique used to copy items for editing.
        /// </summary>
        /// <remarks>
        /// During edit mode, a copy of the item is edited, in order to allow an edit to be canceled.  This property controls how that copy is made.
        /// </remarks>
        [Parameter]
        public ICloneStrategy<T> CloneStrategy { get; set; } = SystemTextJsonDeepCloneStrategy<T>.Instance;

        /// <summary>
        /// The data for this grid when <see cref="ServerData"/> is not set.
        /// </summary>
        /// <remarks>
        /// One row will be displayed per item.  Use the <see cref="ServerData"/> function instead of this property to get data on demand.
        /// </remarks>
        [Parameter, ParameterState(ParameterUsage = ParameterUsageOptions.None)]
        public IEnumerable<T>? Items { get; set; }

        private void OnPagerStateChanged()
        {
            if (PagerStateHasChangedEvent is not null)
                InvokeAsync(PagerStateHasChangedEvent);
        }

        private void SetupGrouping()
        {
            if (Groupable)
                GroupItems();
        }

        private void SetupCollectionChangeTracking()
        {
            var collection = Items as INotifyCollectionChanged;
            if (ReferenceEquals(collection, _trackedCollection))
                return;

            // Only the current Items is tracked, so a replaced collection can't change this grid's selection or keep it alive.
            StopCollectionChangeTracking();
            _trackedCollection = collection;
            if (collection is not null)
                collection.CollectionChanged += OnItemsCollectionChanged;
        }

        private void StopCollectionChangeTracking()
        {
            if (_trackedCollection is not null)
                _trackedCollection.CollectionChanged -= OnItemsCollectionChanged;

            _trackedCollection = null;
        }

        private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            InvokeAsync(async () =>
            {
                _currentRenderFilteredItemsCache = null;

                if (Groupable)
                    GroupItems();

                // A move lists its item as both added and removed, but the item never left the collection.
                if (e.Action != NotifyCollectionChangedAction.Move)
                {
                    ApplyInitialExpansionForNewItems(e);
                    await CleanupRemovedItemsAsync(e);
                }

                StateHasChanged();
            });
        }

        private async Task CleanupRemovedItemsAsync(NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == NotifyCollectionChangedAction.Reset)
            {
                // For reset, check all items in selection against the current items
                await CleanupStaleSelectionsAsync();
                CleanupStaleHierarchyExpansions();
                return;
            }

            if (e.OldItems is null)
                return;

            // Build a set of removed items for efficient lookup
            var removedItems = new HashSet<T>(e.OldItems.Cast<T>(), Comparer);

            // Directly check removed items against selection (more efficient for small removals)
            var (selectionChanged, selectedItemChanged) = PruneSelectionFromRemovedItems(removedItems);

            // Handle SelectedItem reset if needed
            if (selectedItemChanged)
            {
                await _selectedItemState.SetValueAsync(default);
            }

            // Clean up hierarchy expansions for removed items
            PruneHierarchyExpansions(removedItems);

            if (selectionChanged)
            {
                await FireSelectionChangedEventsAsync();
            }
        }

        private async Task CleanupStaleSelectionsAsync(bool selectedItemsReplaced = false)
        {
            if (Selection.Count == 0 && _selectedItemState.Value is null)
                return;

            var currentItems = BuildCurrentItemsSet();
            var (selectionChanged, selectedItemChanged) = PruneSelectionAndSelectedItem(currentItems);

            if (selectionChanged && selectedItemsReplaced)
            {
                // The app passed a selection together with the new items, so publish that one.
                // What is left of the old one would overwrite it.
                Selection.Clear();

                // The union and intersection need the incoming comparer before OnComparerChanged runs.
                if (!ReferenceEquals(Selection.Comparer, currentItems.Comparer))
                {
                    Selection = new HashSet<T>(currentItems.Comparer);
                }

                Selection.UnionWith(_selectedItemsState.Value ?? []);
                Selection.IntersectWith(currentItems);
            }

            if (!selectionChanged && !selectedItemChanged)
                return;

            if (selectedItemChanged)
            {
                await _selectedItemState.SetValueAsync(default);
            }

            if (selectionChanged)
            {
                await FireSelectionChangedEventsAsync();
            }
        }

        private void CleanupStaleHierarchyExpansions()
        {
            if (_openHierarchies.Count == 0 && _initialExpansions.Count == 0)
                return;

            var currentItems = BuildCurrentItemsSet();
            PruneHierarchyExpansionsFromCurrentItems(currentItems);
        }

        /// <summary>
        /// Builds a HashSet of current items from the data source.
        /// </summary>
        private HashSet<T> BuildCurrentItemsSet()
        {
            return Items is not null ? new HashSet<T>(Items, Comparer) : new HashSet<T>(Comparer);
        }

        /// <summary>
        /// Removes items from Selection that are not present in currentItems.
        /// Returns a tuple indicating whether Selection changed and whether SelectedItem needs to be reset.
        /// </summary>
        private (bool SelectionChanged, bool SelectedItemChanged) PruneSelectionAndSelectedItem(HashSet<T> currentItems)
        {
            var selectionChanged = Selection.RemoveWhere(s => !currentItems.Contains(s)) > 0;

            // Check if SelectedItem needs to be reset
            var selectedItemChanged = _selectedItemState.Value is not null && !currentItems.Contains(_selectedItemState.Value);

            return (selectionChanged, selectedItemChanged);
        }

        /// <summary>
        /// Removes items from Selection that are present in removedItems.
        /// More efficient when a small number of items are removed from a large collection.
        /// </summary>
        private (bool SelectionChanged, bool SelectedItemChanged) PruneSelectionFromRemovedItems(HashSet<T> removedItems)
        {
            var selectionChanged = false;
            foreach (var item in removedItems)
            {
                if (Selection.Remove(item))
                {
                    selectionChanged = true;
                }
            }

            // Check if SelectedItem needs to be reset
            var selectedItemChanged = _selectedItemState.Value is not null && removedItems.Contains(_selectedItemState.Value);

            return (selectionChanged, selectedItemChanged);
        }

        /// <summary>
        /// Removes items from _openHierarchies and _initialExpansions that are present in the removedItems set.
        /// Used when specific items are removed from the collection.
        /// </summary>
        private void PruneHierarchyExpansions(HashSet<T> removedItems)
        {
            _openHierarchies.ExceptWith(removedItems);
            _initialExpansions.ExceptWith(removedItems);
        }

        /// <summary>
        /// Removes items from _openHierarchies and _initialExpansions that are not present in currentItems.
        /// Used when checking against the full current items set.
        /// </summary>
        private void PruneHierarchyExpansionsFromCurrentItems(HashSet<T> currentItems)
        {
            _openHierarchies.RemoveWhere(h => !currentItems.Contains(h));
            _initialExpansions.RemoveWhere(e => !currentItems.Contains(e));
        }

        /// <summary>
        /// Publishes the current selection so bound parameters and their change callbacks see it.
        /// </summary>
        private async Task FireSelectionChangedEventsAsync()
        {
            // Create new HashSet instance to ensure ParameterState's comparer detects changes
            await _selectedItemsState.SetValueAsync(new HashSet<T>(Selection, Comparer));
        }

        private void ApplyInitialExpansionForNewItems(NotifyCollectionChangedEventArgs e)
        {
            if (_initialExpandedFunc is null || e.NewItems is null)
                return;

            foreach (T item in e.NewItems)
            {
                if (_initialExpandedFunc.Invoke(item) && _initialExpansions.Add(item))
                {
                    _openHierarchies.Add(item);
                }
            }
        }

        private void ApplyInitialExpansionForItems(IEnumerable<T>? items)
        {
            if (_initialExpandedFunc is null || items is null)
                return;

            foreach (var item in items)
            {
                if (_initialExpandedFunc.Invoke(item) && _initialExpansions.Add(item))
                {
                    _openHierarchies.Add(item);
                }
            }
        }

        /// <summary>
        /// Shows a loading animation while querying data.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.  This property is <c>true</c> while the <see cref="ServerData"/> function is executing.
        /// </remarks>
        [Parameter]
        public bool Loading { get; set; }

        /// <summary>
        /// Shows a cancel button during inline editing when <see cref="EditMode"/> is <see cref="DataGridEditMode.Cell"/>.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>true</c>.
        /// </remarks>
        [Parameter]
        public bool CanCancelEdit { get; set; } = true;

        /// <summary>
        /// The color of the loading progress indicator while <see cref="Loading" /> is <c>true</c>.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Color.Info"/>.  Theme colors are supported.
        /// </remarks>
        [Parameter]
        public Color LoadingProgressColor { get; set; } = Color.Info;

        /// <summary>
        /// Any custom content to show in this grid's toolbar.
        /// </summary>
        [Parameter]
        public RenderFragment? ToolBarContent { get; set; }

        /// <summary>
        /// Allows the toolbar's content to wrap onto multiple lines.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>. See <see cref="MudToolBar.WrapContent"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.DataGrid.Appearance)]
        public bool ToolBarWrapContent { get; set; }

        /// <summary>
        /// Shows a horizontal scrollbar.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        public bool HorizontalScrollbar { get; set; }

        /// <summary>
        /// The column resizing behavior for this grid.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="ResizeMode.None"/>.  Other values include <see cref="ResizeMode.Column"/> and <see cref="ResizeMode.Container"/>.
        /// </remarks>
        [Parameter]
        public ResizeMode ColumnResizeMode { get; set; }

        /// <summary>
        /// The CSS classes applied to the grid header.
        /// </summary>
        /// <remarks>
        /// These classes are applied to the <c>thead</c> tag of the grid.  Multiple classes must be separated by spaces.
        /// </remarks>
        [Parameter]
        public string? HeaderClass { get; set; }

        /// <summary>
        /// The height of this grid.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>.  Values such as <c>30%</c> and <c>500px</c> are allowed.  When <c>null</c>, the grid will try to grow in height.  Must be set when <see cref="Virtualize"/> is <c>true</c>.
        /// </remarks>
        [Parameter]
        public string? Height { get; set; }

        /// <summary>
        /// The CSS classes applied to the grid footer.
        /// </summary>
        /// <remarks>
        /// These classes are applied to the <c>tfoot</c> tag of the grid.  Multiple classes must be separated by spaces.
        /// </remarks>
        [Parameter]
        public string? FooterClass { get; set; }

        /// <summary>
        /// The function which determines visibility of each item in this grid.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>.  This function is typically used to implement a custom search.
        /// </remarks>
        [Parameter]
        public Func<T, bool>? QuickFilter { get; set; } = null;

        /// <summary>
        /// Any custom content for this grid's header.
        /// </summary>
        [Parameter]
        public RenderFragment? Header { get; set; }

        /// <summary>
        /// Any custom content for this grid's columns.
        /// </summary>
        [Parameter]
        public RenderFragment? Columns { get; set; }

        /// <summary>
        /// The culture used to format numeric and date values.  Can be overridden by <see cref="Column{T}.Culture"/>.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>.  When no culture is set, cells use the current culture via .NET's default formatting behavior.
        /// Set this to <see cref="CultureInfo.InvariantCulture"/> when invariant numeric and date formatting is required.
        /// </remarks>
        [Parameter]
        public CultureInfo? Culture { get; set; }

        /// <summary>
        /// The content shown for each cell.
        /// </summary>
        [Parameter]
        public RenderFragment<CellContext<T>>? ChildRowContent { get; set; }

        /// <summary>
        /// The custom renderer function for child row content.
        /// </summary>
        /// <remarks>
        /// This provides an alternative to <see cref="ChildRowContent"/> with more control over the rendering.
        /// </remarks>
        [Parameter]
        public RenderFragment<CellContext<T>>? ChildRowRenderer { get; set; }

        /// <summary>
        /// The content shown when there are no rows to display.
        /// </summary>
        [Parameter]
        public RenderFragment? NoRecordsContent { get; set; }

        /// <summary>
        /// The content shown while <see cref="Loading"/> is <c>true</c>.
        /// </summary>
        [Parameter]
        public RenderFragment? LoadingContent { get; set; }

        /// <summary>
        /// The content shown for pagination.
        /// </summary>
        /// <remarks>
        /// A <see cref="MudTablePager"/> is typically added here to break up rows into multiple pages.
        /// </remarks>
        [Parameter]
        public RenderFragment? PagerContent { get; set; }

        /// <summary>
        /// The function which gets data for this grid.
        /// </summary>
        /// <remarks>
        /// The function accepts a <see cref="GridState{T}"/> with current sorting, filtering, and pagination parameters.  Then, return a <see cref="GridData{T}"/> with a page of values, and the total (unpaginated) items set in <see cref="GridData{T}.TotalItems"/>.  When set, the <see cref="Items"/> property cannot be set.
        /// </remarks>
        [Parameter]
        public Func<GridState<T>, CancellationToken, Task<GridData<T>>>? ServerData { get; set; }

        /// <summary>
        /// The function which gets data for this grid.
        /// </summary>
        /// <remarks>
        /// The function accepts a <see cref="GridStateVirtualize{T}"/> with current sorting, filtering, and pagination parameters.
        /// Then, return a <see cref="GridData{T}"/> with a list of values, and the total (unpaginated) items count in <see cref="GridData{T}.TotalItems"/>.
        /// This property is used when you need to display a list without a paginator,
        /// but with loading data from the server as the scroll position changes.
        /// </remarks>
        [Parameter]
        public Func<GridStateVirtualize<T>, CancellationToken, Task<GridData<T>>>? VirtualizeServerData { get; set; }

        /// <summary>
        /// The number of rows displayed for each page.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>10</c>.  Applies when the <see cref="PagerContent"/> section contains a <see cref="MudDataGridPager{T}"/>.  When this property changes, the <see cref="RowsPerPageChanged"/> event occurs.
        /// </remarks>
        [Parameter]
        public int RowsPerPage
        {
            get => _rowsPerPage ?? 10;
            set
            {
                if (_rowsPerPage == null)
                    InvokeAsync(() => SetRowsPerPageAsync(value));
            }
        }

        /// <summary>
        /// Occurs when the <see cref="RowsPerPage"/> has changed.
        /// </summary>
        [Parameter]
        public EventCallback<int> RowsPerPageChanged { get; set; }

        /// <summary>
        /// The zero-based index of the page being displayed.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>0</c>, the first page.  Applies when the <see cref="PagerContent"/> section contains a <see cref="MudDataGridPager{T}"/>.
        /// Can be bound (<c>@bind-CurrentPage</c>) to change the page from code.
        /// With <see cref="ServerData"/>, a change loads the new page.
        /// </remarks>
        [Parameter]
        public int CurrentPage
        {
            get => _currentPage;
            set
            {
                if (_currentPage == value)
                    return;
                _currentPage = value;
                InvokeAsync(StateHasChanged);
                CurrentPageChanged.InvokeAsync(_currentPage);

                if (_isFirstRendered)
                {
                    _scrollToTopPending = true;
                    InvokeAsync(InvokeServerLoadFunc);
                }
            }
        }

        /// <summary>
        /// Occurs when <see cref="CurrentPage"/> has changed.
        /// </summary>
        [Parameter]
        public EventCallback<int> CurrentPageChanged { get; set; }

        /// <summary>
        /// Scrolls the rows back to the top when another page is shown.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// Applies when the rows scroll inside this grid, for instance with a <see cref="Height"/>.
        /// The rows are scrolled when <see cref="CurrentPage"/> or <see cref="RowsPerPage"/> changes after the first render.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.DataGrid.Pagination)]
        public bool ScrollToTopOnPageChange { get; set; }

        /// <summary>
        /// Prevents values from being edited.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>true</c>.  When <c>false</c>, the edit behavior is controlled via <see cref="EditMode"/>.
        /// </remarks>
        [Parameter]
        public bool ReadOnly { get; set; } = true;

        /// <summary>
        /// The currently selected rows when <see cref="MultiSelection"/> is <c>true</c>.
        /// </summary>
        /// <remarks>
        /// This property can be bound (<c>@bind-SelectedItems</c>) to initially select rows.  Use <see cref="SelectedItem"/> when <see cref="MultiSelection"/> is <c>false</c>.
        /// To change the selection from code, assign a new set.  A change is detected by reference, so editing the bound set in place, such as calling <c>Clear()</c>, does not update the grid.
        /// </remarks>
        [Parameter, ParameterState]
        public HashSet<T>? SelectedItems { get; set; }

        /// <summary>
        /// The currently selected row when <see cref="MultiSelection"/> is <c>false</c>.
        /// </summary>
        /// <remarks>
        /// This property can be bound (<c>@bind-SelectedItem</c>) to initially select a row.  Use <see cref="SelectedItems"/> when <see cref="MultiSelection"/> is <c>true</c>.
        /// </remarks>
        [Parameter, ParameterState]
        public T? SelectedItem { get; set; }

        /// <summary>
        /// Allows grouping of columns in this grid.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.  When <c>true</c>, columns can be used to groupedColumns sets of items.  Can be overridden for individual columns via <see cref="Column{T}.Groupable"/>.
        /// </remarks>
        [Parameter]
        public bool Groupable
        {
            get { return _groupable; }
            set
            {
                if (_groupable != value)
                {
                    _groupable = value;

                    if (!_groupable)
                    {
                        _groupDefinition = null;
                        // do not need to RemoveGrouping here, if Groupable is set to false they won't show
                    }
                }
            }
        }

        private bool _groupable = false;

        /// <summary>
        /// Expands grouped columns by default. Overrides <see cref="Column{T}.GroupExpanded" />
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>. Applies when <see cref="Groupable"/> is <c>true</c>.
        /// </remarks>
        [Parameter]
        public bool GroupExpanded { get; set; }

        /// <summary>
        /// The CSS classes applied to column groups.
        /// </summary>
        /// <remarks>
        /// Applies when <see cref="Groupable"/> is <c>true</c>.  Multiple classes must be separated by spaces.
        /// </remarks>
        [Parameter]
        public string? GroupClass { get; set; }

        /// <summary>
        /// The CSS styles applied to column groups.
        /// </summary>
        /// <remarks>
        /// Applies when <see cref="Groupable"/> is <c>true</c>.
        /// </remarks>
        [Parameter]
        public string? GroupStyle { get; set; }

        /// <summary>
        /// The function which determines CSS classes for column groups.
        /// </summary>
        /// <remarks>
        /// Applies when <see cref="Groupable"/> is <c>true</c>.
        /// </remarks>
        [Parameter]
        public Func<GroupDefinition<T>, string>? GroupClassFunc { get; set; }

        /// <summary>
        /// The function which determines CSS styles for column groups.
        /// </summary>
        /// <remarks>
        /// Applies when <see cref="Groupable"/> is <c>true</c>.
        /// </remarks>
        [Parameter]
        public Func<GroupDefinition<T>, string>? GroupStyleFunc { get; set; }

        /// <summary>
        /// Shows the settings icon in the grid header.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.  When <c>true</c>, an icon will be displayed to control column visibility, collapse all columns, or expand all columns.
        /// </remarks>
        [Parameter]
        public bool ShowMenuIcon { get; set; } = false;

        /// <summary>
        /// Ensures the user can only expand one Hierarchy row at a time. This only has an effect if you are using a Hierarchy column.
        /// </summary>
        /// <remarks>Defaults to <c>false</c>.</remarks>
        [Parameter, ParameterState]
        public bool ExpandSingleRow { get; set; }

        /// <summary>
        /// The comparer used to determine row selection.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="EqualityComparer{T}.Default" />.
        /// This comparer decides whether a row is selected and whether an expanded hierarchy row is still the same row after the data is refreshed.
        /// Pass a stable instance: a change is detected by reference, so an inline <c>Comparer="@(new MyComparer())"</c> creates a fresh instance on every render and rebuilds the selection set every time.
        /// </remarks>
        [Parameter, ParameterState(ParameterUsage = ParameterUsageOptions.None)]
        public IEqualityComparer<T>? Comparer { get; set; } = EqualityComparer<T>.Default;

        /// <summary>
        /// The default template used to display column grouping for any column that is grouped.
        /// </summary>
        /// <remarks>Can be overridden by using the column level GroupTemplate, defaults to <c>null</c>.</remarks>
        [Parameter]
        public RenderFragment<GroupDefinition<T>>? GroupTemplate { get; set; }

        /// <summary>
        /// The behavior of the grid when the user reorders column headers via drag and drop.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>DataGridDragAndDropColumnReorderMode.Swap</c>.
        /// This mode applies to header drag-and-drop reordering. Reordering from the columns panel uses insert-by-index behavior.
        /// </remarks>
        [Parameter]
        public DataGridDragAndDropColumnReorderMode ColumnReorderMode { get; set; } = DataGridDragAndDropColumnReorderMode.Swap;

        #endregion

        /// <summary>
        /// Determines whether an unsorted state (<see cref="SortDirection.None"/>) is allowed when toggling sort directions.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>. When <c>false</c>, the sort direction toggles only between
        /// <see cref="SortDirection.Ascending"/> and <see cref="SortDirection.Descending"/>.
        /// When <c>true</c>, a third toggle state, <see cref="SortDirection.None"/>, is included.
        /// </remarks>
        [Parameter]
        public bool AllowUnsorted { get; set; } = false;

        #region Properties

        internal IEnumerable<T> CurrentPageItems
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
                    int lastPageNo;
                    if (filteredItemCount == 0)
                        lastPageNo = 0;
                    else
                        lastPageNo = (filteredItemCount / RowsPerPage) - (filteredItemCount % RowsPerPage == 0 ? 1 : 0);
                    CurrentPage = lastPageNo < CurrentPage ? lastPageNo : CurrentPage;
                }

                return GetItemsOfPage(CurrentPage, RowsPerPage);
            }
        }

        /// <summary>
        /// The currently selected items.
        /// </summary>
        public HashSet<T> Selection { get; set; }

        /// <summary>
        /// Indicates if a <see cref="MudDataGridPager{T}"/> is present.
        /// </summary>
        public bool HasPager { get; set; }

        /// <summary>
        /// The items returned by the <see cref="ServerData"/> function.
        /// </summary>
        public IEnumerable<T> ServerItems => _serverData.Items;

        /// <summary>
        /// Defines the ItemsProviderDelegate property, which is necessary for implementing the ServerData methodology with Virtualization.
        /// This property is used to populate items virtually from the server.
        /// </summary>
        internal ItemsProviderDelegate<IndexBag<T>>? VirtualItemsProvider { get; set; }

        /// <summary>
        /// For unit testing the filtering cache mechanism.
        /// </summary>
        internal uint FilteringRunCount { get; private set; }

        /// <summary>
        /// The items which remain after applying filters.
        /// </summary>
        public IEnumerable<T> FilteredItems
        {
            // TODO: When adding one FilterDefinition, this is called once for each RenderedColumn...
            get
            {
                if (_currentRenderFilteredItemsCache != null) return _currentRenderFilteredItemsCache;
                var items = HasServerData
                    ? _serverData.Items
                    : Items;

                items ??= Enumerable.Empty<T>();

                // Quick filtering
                if (QuickFilter != null)
                {
                    items = items.Where(QuickFilter);
                }

                // The server data functions receive the filter and sort definitions, so their items arrive already filtered and sorted.
                if (!HasServerData)
                {
                    foreach (var filterDefinition in FilterDefinitions)
                    {
                        var filterFunc = filterDefinition.GenerateFilterFunction(new FilterOptions
                        {
                            FilterCaseSensitivity = FilterCaseSensitivity
                        });
                        items = items.Where(filterFunc);
                    }

                    items = Sort(items);
                }

                _currentRenderFilteredItemsCache = items.ToList(); // To list to ensure evaluation only once per render
                unchecked { FilteringRunCount++; }
                GroupItems(noStateChange: true);
                return _currentRenderFilteredItemsCache;
            }
        }

        /// <summary>
        /// The validator which validates values in each row.
        /// </summary>
        /// <remarks>
        /// Use to bind validation and touched handling to outer form.
        /// </remarks>
        [Parameter]
        public Interfaces.IForm Validator { get; set; } = new DataGridRowValidator();

        /// <summary>
        /// Returns true if the grid successfully grouped any column
        /// </summary>
        public bool IsGrouped
        {
            get
            {
                return _groupDefinition != null;
            }
        }

        #endregion

        #region Computed Properties

        internal string GetGroupIcon(bool isExpanded, bool? rtl = null)
        {
            if (rtl == null)
                rtl = RightToLeft;
            if (isExpanded)
            {
                return Icons.Material.Filled.ExpandMore;
            }
            return rtl.Value ? Icons.Material.Filled.ChevronLeft : Icons.Material.Filled.ChevronRight;
        }

        internal bool HasFooter
        {
            get
            {
                return RenderedColumns.Any(IsFooterCellDisplayable);
            }
        }

        private bool HasStickyColumns
        {
            get
            {
                return RenderedColumns.Any(x => x.StickyLeft || x.StickyRight);
            }
        }

        internal bool HasHierarchyColumn
        {
            get
            {
                return RenderedColumns.Any(x => x.Tag?.ToString() == "hierarchy-column");
            }
        }

        /// <summary>
        /// This property is determined by checking if the <see cref="ServerData"/> or <see cref="VirtualizeServerData"/> property is not null.
        /// </summary>
        internal bool HasServerData => ServerData != null || VirtualizeServerData != null;

        #endregion

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                await InvokeServerLoadFunc();
                if (HasServerData)
                    StateHasChanged();
                _isFirstRendered = true;
            }
            else
            {
                PagerStateHasChangedEvent?.Invoke();

                // A server load renders the old rows as loading first, so the scroll waits for the render that shows the new page.
                if (_scrollToTopPending && !Loading)
                {
                    _scrollToTopPending = false;

                    // Only the vertical position is reset: the container also scrolls sideways when the columns are wider than the grid.
                    // Without Items or ServerData the container isn't rendered.
                    if (ScrollToTopOnPageChange && (Items != null || HasServerData))
                        await JsRuntime.InvokeVoidAsyncIgnoreErrors("mudScrollManager.resetScrollTop", _gridElement);
                }
            }

            if (_pendingParameterDrivenColumnOrderNormalization)
            {
                _pendingParameterDrivenColumnOrderNormalization = false;
                await NormalizeColumnOrderStateAsync(null, -1, ColumnOrderChangeOrigin.ParameterUpdate);
            }

            _columnsWithInitialOrderPlacement.Clear();
            await base.OnAfterRenderAsync(firstRender);
        }

        public override async Task SetParametersAsync(ParameterView parameters)
        {
            var sortModeBefore = SortMode;
            await base.SetParametersAsync(parameters);

            VirtualItemsProviderInitialize();
            if (_isFirstRendered && parameters.TryGetValue(nameof(SortMode), out SortMode sortMode) && sortMode != sortModeBefore)
                await ClearCurrentSortings();
        }

        private async Task OnItemsChangedAsync(ParameterChangedContext context)
        {
            // Always clean up stale selections when Items is reassigned.
            // For INotifyCollectionChanged (e.g., ObservableCollection), the event handler
            // additionally handles incremental changes (add/remove without reassigning).
            await CleanupStaleSelectionsAsync(selectedItemsReplaced: context.ParameterStates.TryGetValue(nameof(SelectedItems), out _));
            CleanupStaleHierarchyExpansions();

            OnPagerStateChanged();
            SetupGrouping();
            ApplyInitialExpansionForItems(Items);
            SetupCollectionChangeTracking();
        }

        private async Task OnSelectedItemChangedAsync(ParameterChangedEventArgs<T?> args)
        {
            if (args.Value is null)
            {
                // The app can assign other rows to SelectedItems in the same render, and the handler of that parameter selects them.
                var hasOtherSelectedItems = _selectedItemsState.Value is { Count: > 0 } selectedItems && !selectedItems.SetEquals(Selection);

                // With MultiSelection, SelectedItem is only the last clicked row, so clearing it leaves the selection alone.
                if (!MultiSelection && !args.IsChildOriginatedChange && Selection.Count > 0 && !hasOtherSelectedItems)
                {
                    Selection.Clear();
                    await FireSelectionChangedEventsAsync();
                }

                return;
            }

            // Deselecting or removing the selected row reports default, which for a value type is an item like 0 instead of null.
            if (args.IsChildOriginatedChange && EqualityComparer<T>.Default.Equals(args.Value, default))
            {
                return;
            }

            if (!MultiSelection)
            {
                Selection.Clear();
            }

            // A bound SelectedItem comes back after a click, when the row is already selected, so this must not toggle.
            Selection.Add(args.Value);

            // Create new HashSet instance to ensure ParameterState's comparer detects changes
            await _selectedItemsState.SetValueAsync(new HashSet<T>(Selection, Comparer));
        }

        private void OnSelectedItemsChanged(ParameterChangedEventArgs<HashSet<T>?> args)
        {
            // Make defensive copy to avoid shared references between parent and child
            if (args.Value == null)
            {
                Selection.Clear();
            }
            else
            {
                Selection.Clear();
                Selection.UnionWith(args.Value);
            }
        }

        private async Task OnComparerChanged(ParameterChangedEventArgs<IEqualityComparer<T>?> args)
        {
            // A HashSet keeps the comparer it was constructed with, so every item-keyed set has to be rebuilt to adopt the new one.
            // These are safe to reassign because CellContext captures them by reference but is constructed fresh inside the render fragment on every render.
            var previousSelectionCount = Selection.Count;
            Selection = new HashSet<T>(Selection, args.Value);
            _openHierarchies = new HashSet<T>(_openHierarchies, args.Value);
            _initialExpansions = new HashSet<T>(_initialExpansions, args.Value);

            // A coarser comparer collapses entries that were previously distinct, which silently drops rows from the selection.
            // Publish that, otherwise the bound SelectedItems keeps contents the grid can no longer hold.
            if (Selection.Count != previousSelectionCount)
            {
                await FireSelectionChangedEventsAsync();
            }
        }

        private async Task OnExpandSingleRowChangedAsync(ParameterChangedEventArgs<bool> args)
        {
            // If user changes the ExpandSingleRow parameter, clear all open hierarchies except the first
            if (_openHierarchies.Count > 0)
            {
                await TryCollapseOtherHierarchiesAsync(_openHierarchies.First());
                await InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// Check if a specific Footer cell is displayable
        /// </summary>
        /// <param name="column"></param>
        /// <returns><see langword="true"/> when the cell can be displayed</returns>
        private static bool IsFooterCellDisplayable(Column<T> column)
        {
            return !column.HiddenState.Value && (column.GetFooterTemplate() != null || column.AggregateDefinition != null);
        }

        protected IEnumerable<T> GetItemsOfPage(int page, int pageSize)
        {
            if (page < 0 || pageSize <= 0)
                return Array.Empty<T>();

            if (HasServerData)
            {
                return _serverData.Items;
            }

            return FilteredItems.Skip(page * pageSize).Take(pageSize);
        }

        internal async Task InvokeServerLoadFunc()
        {
            if (!HasServerData)
                return;

            if (VirtualizeServerData != null)
            {
                if (_mudVirtualize != null)
                {
                    // Cancel any prior request
                    CancelServerDataToken();
                    await _mudVirtualize.RefreshDataAsync();
                }
                else
                {
                    Loading = true;
                    StateHasChanged();

                    var state = new GridStateVirtualize<T>
                    {
                        StartIndex = 0,
                        Count = 1,
                        SortDefinitions = SortDefinitions.Values.OrderBy(sd => sd.Index).ToList(),
                        // Additional ToList() here to decouple clients from internal list avoiding runtime issues
                        FilterDefinitions = FilterDefinitions.ToList()
                    };

                    // Cancel any prior request
                    var token = CancelServerDataToken();

                    GridData<T> serverData;
                    try
                    {
                        serverData = await VirtualizeServerData(state, token);
                    }
                    catch (Exception) when (token.IsCancellationRequested)
                    {
                        // A newer load cancelled this one, and it owns the data and the loading state.
                        return;
                    }

                    // Loads can finish out of order, so data from a load that a newer one replaced is stale (#13943).
                    if (token.IsCancellationRequested)
                        return;

                    _serverData = serverData;
                    _currentRenderFilteredItemsCache = null;

                    Loading = false;
                }
            }
            else
            {
                Loading = true;
                StateHasChanged();

                var state = new GridState<T>
                {
                    Page = CurrentPage,
                    PageSize = RowsPerPage,
                    SortDefinitions = SortDefinitions.Values.OrderBy(sd => sd.Index).ToList(),
                    // Additional ToList() here to decouple clients from internal list avoiding runtime issues
                    FilterDefinitions = FilterDefinitions.ToList()
                };

                // Cancel any prior request
                var token = CancelServerDataToken();

                Debug.Assert(ServerData is not null);
                GridData<T> serverData;
                try
                {
                    serverData = await ServerData(state, token);
                }
                catch (Exception) when (token.IsCancellationRequested)
                {
                    // A newer load cancelled this one, and it owns the data and the loading state.
                    // Data sources often report the cancellation as their own exception type, so the type does not matter.
                    return;
                }

                // Loads can finish out of order, so data from a load that a newer one replaced is stale (#13943).
                if (token.IsCancellationRequested)
                    return;

                _serverData = serverData;
                _currentRenderFilteredItemsCache = null;

                if (CurrentPage * RowsPerPage >= _serverData.TotalItems)
                {
                    CurrentPage = 0;

                    // The reset started a load for the first page, so that load ends the loading state and updates the pager.
                    if (token.IsCancellationRequested)
                        return;
                }

                Loading = false;
                PagerStateHasChangedEvent?.Invoke();
            }
            // handle initial hierarchy expansion
            if (_initialExpandedFunc is not null)
            {
                foreach (var data in _serverData.Items)
                {
                    // ensure we only add it once if they were expanded initially
                    if (_initialExpandedFunc(data) && _initialExpansions.Add(data))
                    {
                        _openHierarchies.Add(data);
                    }
                }
            }

            // Group before rendering: with a pager, CurrentPageItems takes the server items directly instead of FilteredItems, which would group them.
            // Rendering first showed the rows ungrouped, and the next render rebuilt every row under its group.
            GroupItems();
            StateHasChanged();
        }

        /// <summary>
        /// Loads the rows for a sort or page that the user picked while the first load is still running, and does nothing after that load.
        /// </summary>
        /// <remarks>
        /// The sorting and paging methods don't load until the first load has finished, so that columns, pagers and apps can set up the grid without extra requests.
        /// Loading there could also block an app that restores its state before it answers the first request.
        /// </remarks>
        /// <param name="sortChanged">Raises <see cref="SortChanged"/>, which the sorting methods also skip during the first load.</param>
        internal async Task ReloadDuringFirstLoadAsync(bool sortChanged)
        {
            if (_isFirstRendered)
                return;

            if (sortChanged)
                await SortChanged.InvokeAsync(new Dictionary<string, SortDefinition<T>>(SortDefinitions));

            await InvokeServerLoadFunc();

            // These rows replace the first ones, so the grid is open even if the first request never ends.
            _isFirstRendered = true;
        }

        internal void AddColumn(Column<T> column)
        {
            column.RegistrationIndex = _nextColumnRegistrationIndex++;

            if (column.Tag?.ToString() == "hierarchy-column" && column is TemplateColumn<T> templateColumn)
            {
                _initialExpandedFunc = templateColumn.InitiallyExpandedFunc;
                _buttonDisabledFunc = templateColumn.ButtonDisabledFunc;
                _hierarchyColumnVisibilityToggled = templateColumn.HierarchyVisibilityToggled;
                // Apply expansion now if items or _serverData.Items is already set
                if (Items is not null)
                {
                    ApplyInitialExpansionForItems(Items);
                }
                else if (_serverData?.Items?.Any() == true)
                {
                    ApplyInitialExpansionForItems(_serverData.Items);
                }
            }

            RenderedColumns.Add(column);
            if (_isFirstRendered)
            {
                PlaceAddedColumn(column);
                AnchorRegistrationIndexToPlacement(column);
                if (column._orderState.Value is not null)
                {
                    _columnsWithInitialOrderPlacement.Add(column);
                }
            }
            else
            {
                ApplyColumnOrdering();
            }
        }

        internal CancellationToken CancelServerDataToken()
        {
            // Swap in a fresh source before cancelling so the next load never observes the cancelled one.
            // Cancelling can resume a superseded load whose caller starts another load and replaces this source, so its token is read first.
            var next = new CancellationTokenSource();
            var token = next.Token;
            var previous = _serverDataCancellationTokenSource;
            _serverDataCancellationTokenSource = next;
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

        internal void RemoveColumn(Column<T> column)
        {
            RenderedColumns.Remove(column);

            if (column.Tag?.ToString() == "hierarchy-column")
            {
                _hierarchyColumnVisibilityToggled = default;
                _initialExpandedFunc = null;
                _buttonDisabledFunc = null;
            }

            if (!_isFirstRendered)
            {
                ApplyColumnOrdering();
            }
        }

        internal IFilterDefinition<T> CreateFilterDefinitionInstance()
        {
            return _defaultFilterDefinitionFactory();
        }

        /// <summary>
        /// Creates a <see cref="FilterContext{T}"/> for a specific <see cref="IFilterDefinition{T}"/>,
        /// allowing each filter row to have its own independent context instance.
        /// </summary>
        /// <param name="column">The column associated with the filter.</param>
        /// <param name="filterDefinition">The filter definition for this context.</param>
        /// <returns>A new <see cref="FilterContext{T}"/> bound to the specified filter definition.</returns>
        internal FilterContext<T> CreateFilterContext(Column<T> column, IFilterDefinition<T> filterDefinition)
        {
            var context = new FilterContext<T>(this)
            {
                FilterDefinition = filterDefinition,
                HeaderCell = column.FilterContext.HeaderCell
            };
            context.SetActions(new FilterContext<T>.FilterActions
            {
                ApplyFilterAsync = ApplyFilterFromSimpleModeAsync,
                ApplyFiltersAsync = ApplyFiltersFromSimpleModeAsync,
                ClearFilterAsync = ClearFilterFromSimpleModeAsync,
                ClearFiltersAsync = ClearFiltersFromSimpleModeAsync,
                CloseFilterAsync = CloseFilterAsync
            });

            return context;
        }

        internal bool HasFilter(Column<T>? column)
        {
            if (column is null)
            {
                return false;
            }

            return FilterDefinitions.Any(x =>
                (ReferenceEquals(x.Column, column) || (column.PropertyName is not null && x.Column?.PropertyName == column.PropertyName)) &&
                IsFilterApplied(x));
        }

        private static bool IsFilterApplied(IFilterDefinition<T> filterDefinition)
        {
            return (filterDefinition is FilterDefinition<T> dataGridFilterDefinition && dataGridFilterDefinition.FilterFunction is not null) ||
                   filterDefinition.Value is not null ||
                   filterDefinition.Operator is FilterOperator.String.Empty or FilterOperator.String.NotEmpty or
                       FilterOperator.Number.Empty or FilterOperator.Number.NotEmpty or
                       FilterOperator.DateTime.Empty or FilterOperator.DateTime.NotEmpty;
        }

        private async Task ApplyFilterFromSimpleModeAsync(IFilterDefinition<T> filterDefinition)
        {
            if (FilterDefinitions.All(x => x.Id != filterDefinition.Id))
            {
                FilterDefinitions.Add(filterDefinition);
            }

            await InvokeServerLoadFunc();
            GroupItems();
            await NotifyFilterChangedAsync();

            if (!HasServerData)
            {
                StateHasChanged();
            }
        }

        private async Task ApplyFiltersFromSimpleModeAsync(IEnumerable<IFilterDefinition<T>> filterDefinitions)
        {
            var filterDefinitionsToApply = filterDefinitions.Where(x => FilterDefinitions.All(y => y.Id != x.Id)).ToArray();
            FilterDefinitions.AddRange(filterDefinitionsToApply);

            await InvokeServerLoadFunc();
            GroupItems();
            await NotifyFilterChangedAsync();

            if (!HasServerData)
            {
                StateHasChanged();
            }
        }

        private async Task ClearFilterFromSimpleModeAsync(IFilterDefinition<T> filterDefinition)
        {
            await RemoveFilterAsync(filterDefinition.Id);

            if (!HasServerData)
            {
                StateHasChanged();
            }
        }

        private async Task ClearFiltersFromSimpleModeAsync(IEnumerable<IFilterDefinition<T>> filterDefinitions)
        {
            FilterDefinitions.RemoveAll(x => filterDefinitions.Any(y => y.Id == x.Id));

            await InvokeServerLoadFunc();
            GroupItems();
            await NotifyFilterChangedAsync();

            if (!HasServerData)
            {
                StateHasChanged();
            }
        }

        /// <summary>
        /// Specifies the default <see cref="IFilterDefinition{T}"/> to be used by <see cref="AddFilter"/> and <see cref="Column{T}.FilterContext"/>.
        /// </summary>
        public void SetDefaultFilterDefinition<TFilterDefinition>() where TFilterDefinition : IFilterDefinition<T>, new()
        {
            SetDefaultFilterDefinition(() => new TFilterDefinition());
        }

        /// <summary>
        /// Specifies the default <see cref="IFilterDefinition{T}"/> to be used by <see cref="AddFilter"/> and <see cref="Column{T}.FilterContext"/>.
        /// </summary>
        /// <param name="factory">The factory function to create the default filter definition.</param>
        public void SetDefaultFilterDefinition(Func<IFilterDefinition<T>> factory)
        {
            _defaultFilterDefinitionFactory = factory;
        }

        /// <summary>
        /// Occurs when the "Add Filter" button is pressed.
        /// </summary>
        public void AddFilter()
        {
            AddFilterDefinition();
            StateHasChanged();
        }

        private void AddFilterDefinition()
        {
            var column = RenderedColumns.FirstOrDefault(x => x.filterable);
            var filterDefinition = CreateFilterDefinitionInstance();
            filterDefinition.Id = Guid.NewGuid();
            filterDefinition.Title = column?.Title;
            filterDefinition.Column = column;
            // A custom default filter definition can come with its own operator.
            filterDefinition.Operator ??= column?.GetFilterOperators(FieldType.Identify(column.PropertyType)).FirstOrDefault();
            FilterDefinitions.Add(filterDefinition);
            _filterDefinitionIdToFocus = filterDefinition.Id;
            _filtersMenuVisible = true;
        }

        internal Task ApplyFiltersAsync()
        {
            _filtersMenuVisible = false;
            return InvokeServerLoadFunc();
        }

        /// <summary>
        /// Closes the filter UI owned by this data grid.
        /// </summary>
        /// <remarks>
        /// This method closes the filter panel shown by <see cref="MudDataGrid{T}"/>, such as the panel used by <see cref="DataGridFilterMode.Simple"/>.
        /// Incomplete filters which still require a value are removed as part of closing the panel.
        /// </remarks>
        public Task CloseFilterAsync()
        {
            _filtersMenuVisible = false;
            CleanupIncompleteFilters();
            StateHasChanged();
            return Task.CompletedTask;
        }

        private Task OnFiltersPanelKeyDownAsync(KeyboardEventArgs args)
        {
            return args.Key == "Escape" ? CloseFilterAsync() : Task.CompletedTask;
        }

        /// <summary>
        /// Removes all filters from all columns.
        /// </summary>
        public async Task ClearFiltersAsync()
        {
            FilterDefinitions.ForEach(x => x.Value = null);
            FilterDefinitions.Clear();
            await InvokeServerLoadFunc();
            await NotifyFilterChangedAsync();
        }

        /// <summary>
        /// Adds the specified filter to the list of filters.
        /// </summary>
        /// <param name="definition">The filter to add.</param>
        public async Task AddFilterAsync(IFilterDefinition<T> definition)
        {
            if (FilterDefinitions.All(x => x.Id != definition.Id))
            {
                FilterDefinitions.Add(definition);
            }
            _filtersMenuVisible = true;
            await InvokeServerLoadFunc();
            await NotifyFilterChangedAsync();
            if (!HasServerData) StateHasChanged();
        }

        internal async Task RemoveFilterAsync(Guid? id)
        {
            var index = FilterDefinitions.FindIndex(x => x.Id == id);
            if (index == -1)
            {
                return;
            }

            FilterDefinitions[index].Value = null;
            FilterDefinitions.RemoveAt(index);
            await InvokeServerLoadFunc();
            GroupItems();
            await NotifyFilterChangedAsync();
        }

        internal Task NotifyFilterChangedAsync() => FilterChanged.InvokeAsync(FilterDefinitions.AsReadOnly());

        internal async Task SetSelectedItemAsync(bool value, T item)
        {
            Debug.Assert(item is not null);

            if (!SelectionChangeable)
                return;

            if (IsRowSelectionDisabled(item))
                return; // Do not change selection if the item is disabled

            if (value)
            {
                if (!MultiSelection)
                {
                    Selection.Clear();
                }

                Selection.Add(item);
                await _selectedItemState.SetValueAsync(item);
            }
            else
            {
                Selection.Remove(item);
                if (Comparer != null)
                {
                    if (Comparer.Equals(item, _selectedItemState.Value))
                    {
                        await _selectedItemState.SetValueAsync(default);
                    }
                }
                else
                {
                    if (item.Equals(_selectedItemState.Value))
                    {
                        await _selectedItemState.SetValueAsync(default);
                    }
                }
            }

            // Create new HashSet instance to ensure ParameterState's comparer detects changes
            await _selectedItemsState.SetValueAsync(new HashSet<T>(Selection, Comparer));

            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Toggles the selection of an item the same way a row click does.
        /// </summary>
        /// <param name="item">The item to select or deselect.</param>
        /// <remarks>
        /// Updates <see cref="SelectedItem"/> and <see cref="SelectedItems"/>.  Does nothing when <see cref="SelectOnRowClick"/> is <c>false</c>.
        /// </remarks>
        public Task SetSelectedItemAsync(T item)
        {
            if (!SelectOnRowClick)
            {
                return Task.CompletedTask;
            }

            var isSelected = Selection.Contains(item);
            return SetSelectedItemAsync(!isSelected, item);
        }

        internal async Task SetSelectAllAsync(bool value)
        {
            // nothing should happen if multiselection is false
            if (!MultiSelection)
                return;

            if (!SelectionChangeable)
                return;

            var selectableItems = GetSelectableItems();

            if (value)
            {
                Selection.UnionWith(selectableItems);
            }
            else
            {
                // Only remove the rows the checkbox controls so selections it cannot restore, such as disabled rows, survive.
                Selection.ExceptWith(selectableItems);
            }

            // Create new HashSet instance to ensure ParameterState's comparer detects changes
            await InvokeAsync(() => _selectedItemsState.SetValueAsync(new HashSet<T>(Selection, Comparer)));

            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Selects or clears every selectable row of a single group, leaving rows outside of the group untouched.
        /// </summary>
        /// <param name="value">When <c>true</c>, the group's rows are added to the selection; otherwise they are removed from it.</param>
        /// <param name="groupItems">The rows belonging to the group.</param>
        internal async Task SetGroupSelectAllAsync(bool value, IEnumerable<T> groupItems)
        {
            // nothing should happen if multiselection is false
            if (!MultiSelection)
                return;

            if (!SelectionChangeable)
                return;

            var selectableItems = GetSelectableItems(groupItems);

            if (value)
            {
                Selection.UnionWith(selectableItems);
            }
            else
            {
                Selection.ExceptWith(selectableItems);
            }

            // Create new HashSet instance to ensure ParameterState's comparer detects changes
            await InvokeAsync(() => _selectedItemsState.SetValueAsync(new HashSet<T>(Selection, Comparer)));

            await InvokeAsync(StateHasChanged);
        }

        private SelectColumn<T>? GetSelectColumn()
        {
            // Called once per rendered row, so avoid the LINQ iterator; RenderedColumns is a List and foreach uses its struct enumerator.
            foreach (var column in RenderedColumns)
            {
                if (column is SelectColumn<T> selectColumn)
                {
                    return selectColumn;
                }
            }

            return null;
        }

        /// <summary>
        /// The items which select-all would select, i.e. every displayed row whose selection is not disabled.
        /// </summary>
        internal IEnumerable<T> GetSelectableItems() => GetSelectableItems(HasServerData ? ServerItems : FilteredItems);

        /// <summary>
        /// The items of <paramref name="items"/> whose selection is not disabled.
        /// </summary>
        internal IEnumerable<T> GetSelectableItems(IEnumerable<T> items)
        {
            var selectColumn = GetSelectColumn();

            return items.Where(item => !IsRowSelectionDisabled(item, selectColumn));
        }

        /// <summary>
        /// The state of a select-all checkbox covering <paramref name="items"/>: <c>true</c> when every selectable row is selected, <c>false</c> when none of them is, otherwise <c>null</c>.
        /// </summary>
        /// <param name="items">The rows the checkbox covers, e.g. all displayed rows for the header checkbox or a group's rows for a group footer checkbox.</param>
        internal bool? GetSelectionState(IEnumerable<T> items)
        {
            // The checkbox covers every filtered row, not just the visible page, so walk the rows once and stop as soon as the answer cannot change.
            if (Selection.Count == 0)
            {
                return false;
            }

            var selectColumn = GetSelectColumn();
            var anySelected = false;
            var anyUnselected = false;

            foreach (var item in items)
            {
                if (IsRowSelectionDisabled(item, selectColumn))
                {
                    continue;
                }

                if (Selection.Contains(item))
                {
                    anySelected = true;
                }
                else
                {
                    anyUnselected = true;
                }

                if (anySelected && anyUnselected)
                {
                    return null;
                }
            }

            // No selectable row is selected, or every one of them is.
            return anySelected;
        }

        internal bool? GetRowSelectionState(T item)
        {
            var selectColumn = GetSelectColumn();
            if (selectColumn is null || IsRowSelectionDisabled(item, selectColumn))
            {
                return null;
            }

            return Selection.Contains(item);
        }

        private static bool IsRowSelectionDisabled(T item, SelectColumn<T>? selectColumn)
        {
            return selectColumn?.DisabledFunc?.Invoke(item) is true;
        }

        internal bool IsRowSelectionDisabled(T item)
        {
            return IsRowSelectionDisabled(item, GetSelectColumn());
        }

        internal IEnumerable<T> Sort(IEnumerable<T> items)
        {
            if (!items.Any())
                return items;

            if (null == SortDefinitions || 0 == SortDefinitions.Count)
                return items;

            IOrderedEnumerable<T>? orderedEnumerable = null;

            foreach (var sortDefinition in SortDefinitions.Values.Where(sd => sd.SortFunc != null).OrderBy(sd => sd.Index))
            {
                Debug.Assert(sortDefinition.SortFunc is not null);
                if (null == orderedEnumerable)
                    orderedEnumerable = sortDefinition.Descending ? items.OrderByDescending(item => sortDefinition.SortFunc(item), sortDefinition.Comparer)
                        : items.OrderBy(item => sortDefinition.SortFunc(item), sortDefinition.Comparer);
                else
                    orderedEnumerable = sortDefinition.Descending ? orderedEnumerable.ThenByDescending(item => sortDefinition.SortFunc(item), sortDefinition.Comparer)
                        : orderedEnumerable.ThenBy(item => sortDefinition.SortFunc(item), sortDefinition.Comparer);
            }

            return orderedEnumerable ?? items;
        }

        internal void ClearEditingItem()
        {
            _editingItem = default;
            _editingSourceItem = default;
            _formSave = null;
            _inlineSave = null;
        }

        /// <summary>
        /// This method notifies the consumer that changes to the data have been committed
        /// and what those changes are. This variation of the method is only used by the Cell
        /// when the EditMode is set to cell.
        /// </summary>
        /// <param name="item"></param>
        /// <returns></returns>
        internal async Task CommitItemChangesAsync(T item)
        {
            // Here, we need to validate at the cellular level...
            if (CommittedItemChanges != null)
                _ = await CommittedItemChanges(item); // ignore return value in cell edit mode

            await CommittedItemChanged.InvokeAsync(item);
        }

        /// <summary>
        /// This method notifies the consumer that changes to the data have been committed
        /// and what those changes are. This variation of the method is used when the EditMode
        /// is anything but Cell since the _editingItem is used.
        /// </summary>
        /// <returns></returns>
        internal async Task CommitItemChangesAsync()
        {
            Debug.Assert(_editForm is not null);

            // Canceling during validation and editing another row opens a new form, which this click didn't save.
            var editForm = _editForm;
            await editForm.ValidateAsync();
            if (_editForm != editForm || !editForm.IsValid)
            {
                return;
            }

            // The form stays open while saving, so clicking Save again would save the same edit twice.
            if (_formSave is not null || _editingItem is not { } editingItem || _editingSourceItem is not { } editingSourceItem)
            {
                return;
            }

            var save = _formSave = new object();
            try
            {
                if (CommittedItemChanges != null)
                {
                    var closeBehavior = await CommittedItemChanges(editingItem);

                    if (closeBehavior == DataGridEditFormAction.KeepOpen)
                        return;
                }

                // The changes are saved by now, so the row is updated even if the edit was canceled in the meantime.
                CopyProperties(editingItem, editingSourceItem);

                await CommittedItemChanged.InvokeAsync(editingSourceItem);

                if (_formSave == save)
                {
                    ClearEditingItem();
                    _isEditFormOpen = false;
                }
            }
            finally
            {
                if (_formSave == save)
                {
                    _formSave = null;
                }
            }
        }

        /// <summary>
        /// Checks if the specified item is currently being edited in inline mode.
        /// </summary>
        /// <param name="item">The item to check.</param>
        /// <returns><c>true</c> if the item is being edited; otherwise, <c>false</c>.</returns>
        public bool IsEditingItem(T item)
        {
            if (EditMode != DataGridEditMode.Inline || EqualityComparer<T?>.Default.Equals(_editingSourceItem, default))
                return false;

            var comparer = Comparer ?? EqualityComparer<T>.Default;

            // Check both the source item and the editing copy since the context may have either
            return comparer.Equals(_editingSourceItem, item) || (!EqualityComparer<T?>.Default.Equals(_editingItem, default) && comparer.Equals(_editingItem, item));
        }

        /// <summary>
        /// Gets the editing copy of the item if it's currently being edited in inline mode;
        /// otherwise, returns the original item.
        /// </summary>
        /// <param name="item">The source item to check.</param>
        /// <returns>The editing copy if the item is being edited; otherwise, the original item.</returns>
        internal T GetEditingItemOrSource(T item)
        {
            if (EditMode != DataGridEditMode.Inline || EqualityComparer<T?>.Default.Equals(_editingSourceItem, default))
                return item;

            var comparer = Comparer ?? EqualityComparer<T>.Default;

            // Check both the source item and the editing copy since the context may have either
            if (comparer.Equals(_editingSourceItem, item) || (!EqualityComparer<T?>.Default.Equals(_editingItem, default) && comparer.Equals(_editingItem, item)))
            {
                var editingItem = _editingItem;
                if (editingItem is not null)
                    return editingItem;
            }

            return item;
        }

        /// <summary>
        /// Commits inline edits, persists changes to the source item, and exits edit mode.
        /// </summary>
        /// <remarks>
        /// The row's editors are validated first, and the commit is abandoned when any of them reports an error.
        /// Use the <see cref="CommittedItemChanges"/> callback for validation the editors cannot express.
        /// Return <see cref="DataGridEditFormAction.KeepOpen"/> to prevent the commit and keep the row in edit mode.
        /// Calling this again while the row is being validated or saved does nothing.
        /// </remarks>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task CommitInlineEditAsync()
        {
            if (EditMode != DataGridEditMode.Inline || _editingItem is not { } editingItem || _editingSourceItem is not { } editingSourceItem)
                return;

            // The row stays open while saving, so clicking Save again would save the same edit twice.
            if (_inlineSave is not null)
                return;

            var save = _inlineSave = new object();
            try
            {
                // Mirror Form mode, which validates before copying anything back to the source item.
                // Errors is read instead of IsValid because that getter starts a second, unawaited validation pass which would clear the errors this one just collected.
                await _inlineEditValidator.ValidateAsync();
                if (_canceledInlineSave == save || _inlineEditValidator.Errors.Length > 0)
                    return;

                // Allow consumer to validate/persist
                if (CommittedItemChanges != null)
                {
                    var closeBehavior = await CommittedItemChanges(editingItem);

                    if (closeBehavior == DataGridEditFormAction.KeepOpen)
                        return;
                }

                // Copy values from editing copy back to source
                CopyProperties(editingItem, editingSourceItem);

                await CommittedItemChanged.InvokeAsync(editingSourceItem);

                // Another row can be edited while this one is being saved, and that edit has to stay open.
                // The callbacks can put the saved copy in the list, so editing the copy is still editing this row.
                var comparer = Comparer ?? EqualityComparer<T>.Default;
                if (_editingSourceItem is { } currentItem && (comparer.Equals(currentItem, editingSourceItem) || comparer.Equals(currentItem, editingItem)))
                {
                    ClearEditingItem();
                }
            }
            finally
            {
                if (_inlineSave == save)
                {
                    _inlineSave = null;
                }
            }
        }

        internal async Task OnRowClickedAsync(MouseEventArgs args, T item, int rowIndex)
        {
            await RowClick.InvokeAsync(new DataGridRowClickEventArgs<T>(args, item, rowIndex));
            await ActivateRowBehaviorsAsync(item);
        }

        internal Task OnContextMenuClickedAsync(MouseEventArgs args, T item, int rowIndex)
        {
            return RowContextMenuClick.InvokeAsync(new DataGridRowClickEventArgs<T>(args, item, rowIndex));
        }

        internal async Task OnCellClickedAsync(MouseEventArgs args, T item, int rowIndex, int columnIndex, Column<T> column)
        {
            // stopPropagation on the <td> prevents this click from bubbling to the <tr> handler
            // (OnRowClickedAsync), so we share the same row behaviors via ActivateRowBehaviorsAsync.
            // RowClick is intentionally not raised here; whether it should fire on a cell click
            // is an explicit API decision.
            await CellClick.InvokeAsync(new DataGridCellClickEventArgs<T>(args, item, rowIndex, columnIndex, column));
            await ActivateRowBehaviorsAsync(item);
        }

        /// <summary>
        /// Applies the row-level side effects that should occur on any click interaction with a row
        /// or one of its cells: edit activation (when configured) and selection update.
        /// Both <see cref="OnRowClickedAsync"/> and <see cref="OnCellClickedAsync"/> delegate here
        /// so that new row-click behaviors only need to be added in one place.
        /// </summary>
        private async Task ActivateRowBehaviorsAsync(T item, bool selectOnly = false)
        {
            if (EditTrigger == DataGridEditTrigger.OnRowClick)
            {
                // Starting the edit again would throw away what was typed, so a click inside the row being edited doesn't restart it.
                // Only the same instance counts, because equal items can be in different rows and a reloaded item can have new values.
                var isEditingRow = EditMode == DataGridEditMode.Inline && _editingItem is not null && ReferenceEquals(_editingSourceItem, item);

                if (EditMode == DataGridEditMode.Cell)
                    await BeginCellEditAsync(item);
                else if (!isEditingRow)
                    await SetEditingItemAsync(item);
            }

            if (selectOnly)
                await SelectCellEditRowAsync(item);
            else
                await SetSelectedItemAsync(item);
        }

        internal Task OnCellContextMenuClickedAsync(MouseEventArgs args, T item, int rowIndex, int columnIndex, Column<T> column)
        {
            return CellContextMenuClick.InvokeAsync(new DataGridCellClickEventArgs<T>(args, item, rowIndex, columnIndex, column));
        }

        // The lambdas live in their own methods because the compiler allocates a closure on entry to whichever method
        // declares one, even when the branch that needs it is never taken.
        private EventCallback<MouseEventArgs> GetCellClickCallback(T item, int rowIndex, int colIndex, Column<T> column, bool selectOnFocus)
            => selectOnFocus
                ? CreateCellEditClickCallback(item, rowIndex, colIndex, column)
                : CellClick.HasDelegate
                    ? CreateCellClickCallback(item, rowIndex, colIndex, column)
                    : default;

        private EventCallback<FocusEventArgs> CreateCellEditFocusCallback(T item)
            => EventCallback.Factory.Create<FocusEventArgs>(this, this.AsNonRenderingEventHandler<FocusEventArgs>(_ => SelectCellEditRowAsync(item)));

        private Task SelectCellEditRowAsync(T item)
            => Selection.Contains(item) ? Task.CompletedTask : SetSelectedItemAsync(true, item);

        private EventCallback<MouseEventArgs> CreateCellEditClickCallback(T item, int rowIndex, int colIndex, Column<T> column)
            => EventCallback.Factory.Create<MouseEventArgs>(this, async args =>
            {
                if (CellClick.HasDelegate)
                    await CellClick.InvokeAsync(new DataGridCellClickEventArgs<T>(args, item, rowIndex, colIndex, column));
                else
                    await RowClick.InvokeAsync(new DataGridRowClickEventArgs<T>(args, item, rowIndex));

                await ActivateRowBehaviorsAsync(item, selectOnly: true);
            });

        private EventCallback<MouseEventArgs> CreateCellClickCallback(T item, int rowIndex, int colIndex, Column<T> column)
            => EventCallback.Factory.Create<MouseEventArgs>(this, args => OnCellClickedAsync(args, item, rowIndex, colIndex, column));

        private EventCallback<MouseEventArgs> GetCellContextMenuClickCallback(T item, int rowIndex, int colIndex, Column<T> column)
            => CellContextMenuClick.HasDelegate
                ? CreateCellContextMenuClickCallback(item, rowIndex, colIndex, column)
                : default;

        private EventCallback<MouseEventArgs> CreateCellContextMenuClickCallback(T item, int rowIndex, int colIndex, Column<T> column)
            => EventCallback.Factory.Create<MouseEventArgs>(this, args => OnCellContextMenuClickedAsync(args, item, rowIndex, colIndex, column));

        /// <summary>
        /// Gets the total count of filtered items in the data grid.
        /// </summary>
        /// <returns>
        /// The number of items remaining after applying filters.  When <see cref="ServerData"/> is in use, the <see cref="GridData{T}.TotalItems"/> value is returned.
        /// </returns>
        public int GetFilteredItemsCount()
        {
            if (HasServerData)
                return _serverData.TotalItems;
            return FilteredItems.Count();
        }

        /// <summary>
        /// Navigates to a page when this grid has a <see cref="MudDataGridPager{T}"/>.
        /// </summary>
        /// <param name="page">The page to navigate to.</param>
        public void NavigateTo(Page page)
        {
            CurrentPage = page switch
            {
                Page.First => 0,
                Page.Last => Math.Max(0, numPages - 1),
                Page.Next => Math.Min(numPages - 1, CurrentPage + 1),
                Page.Previous => Math.Max(0, CurrentPage - 1),
                _ => CurrentPage
            };

            GroupItems();
        }

        /// <summary>
        /// Sets the <see cref="RowsPerPage"/> when this grid contains a <see cref="MudDataGridPager{T}"/>.
        /// </summary>
        /// <param name="size">The new page size.</param>
        public Task SetRowsPerPageAsync(int size) => SetRowsPerPageAsync(size, true);

        /// <summary>
        /// Sets the <see cref="RowsPerPage"/> when this grid contains a <see cref="MudDataGridPager{T}"/>.
        /// </summary>
        /// <param name="size">The new page size.</param>
        /// <param name="resetPage">When <c>true</c>, resets <see cref="CurrentPage"/> to 0.</param>
        public async Task SetRowsPerPageAsync(int size, bool resetPage)
        {
            if (_rowsPerPage == size)
                return;

            _rowsPerPage = size;

            if (resetPage)
            {
                var currentPageHasChanged = _currentPage != 0;
                _currentPage = 0;
                if (currentPageHasChanged)
                    await CurrentPageChanged.InvokeAsync(_currentPage);
            }

            await RowsPerPageChanged.InvokeAsync(_rowsPerPage.Value);

            if (_isFirstRendered)
                _scrollToTopPending = true;

            StateHasChanged();

            if (_isFirstRendered)
                await InvokeAsync(InvokeServerLoadFunc);
        }

        /// <summary>
        /// Replaces the sorting behavior for a field.
        /// </summary>
        /// <param name="field">The field to sort.</param>
        /// <param name="direction">The direction to sort results.</param>
        /// <param name="sortFunc">The function which sorts results.</param>
        /// <param name="comparer">The comparer used for custom comparisons.</param>
        public async Task SetSortAsync(string field, SortDirection direction, Func<T, object?> sortFunc, IComparer<object?>? comparer = null)
        {
            var removedSortDefinitions = new HashSet<string>(SortDefinitions.Keys);
            SortDefinitions.Clear();

            var newDefinition = new SortDefinition<T>(field, direction == SortDirection.Descending, 0, sortFunc, comparer);
            SortDefinitions[field] = newDefinition;

            // In case sort is just updated make sure to not mark the field as removed
            removedSortDefinitions.Remove(field);

            await InvokeSortUpdates(SortDefinitions, removedSortDefinitions);
        }

        /// <summary>
        /// Adds or replaces a sort behavior depending on the <see cref="SortMode"/>.
        /// </summary>
        /// <param name="field">The field to sort.</param>
        /// <param name="direction">The direction to sort results.</param>
        /// <param name="sortFunc">The function which sorts results.</param>
        /// <param name="comparer">The comparer used for custom comparisons.</param>
        /// <remarks>
        /// When the <see cref="SortMode"/> is <see cref="SortMode.Single"/>, this method replaces the sort column.  Otherwise, this sort is appended to any existing sort column.
        /// </remarks>
        public async Task ExtendSortAsync(string field, SortDirection direction, Func<T, object?> sortFunc, IComparer<object?>? comparer = null)
        {
            // If SortMode is not multiple, use the default set approach and don't extend.
            if (SortMode != SortMode.Multiple)
            {
                await SetSortAsync(field, direction, sortFunc, comparer);
                return;
            }

            // in case it already exists, just update the current entry
            if (SortDefinitions.TryGetValue(field, out var sortDefinition))
                SortDefinitions[field] = sortDefinition with { Descending = direction == SortDirection.Descending, SortFunc = sortFunc, Comparer = comparer };
            else
            {
                var newDefinition = new SortDefinition<T>(field, direction == SortDirection.Descending, SortDefinitions.Count, sortFunc, comparer);
                SortDefinitions[field] = newDefinition;
            }

            await InvokeSortUpdates(SortDefinitions, null);
        }

        /// <summary>
        /// Removes a sort behavior from the list of sort behaviors.
        /// </summary>
        /// <param name="field">The name of the field to remove.</param>
        public async Task RemoveSortAsync(string? field)
        {
            if (!string.IsNullOrWhiteSpace(field) && SortDefinitions.TryGetValue(field, out var definition))
            {
                SortDefinitions.Remove(field);
                foreach (var defToUpdate in SortDefinitions.Where(kvp => kvp.Value.Index > definition.Index).ToList())
                    SortDefinitions[defToUpdate.Key] = defToUpdate.Value with { Index = defToUpdate.Value.Index - 1 };

                await InvokeSortUpdates(SortDefinitions, new HashSet<string>() { field });
            }
        }

        /// <summary>
        /// Clears all current sort definitions.
        /// </summary>
        private async Task ClearCurrentSortings()
        {
            var removedSortDefinitions = new HashSet<string>(SortDefinitions.Keys);
            SortDefinitions.Clear();
            await InvokeSortUpdates(SortDefinitions, removedSortDefinitions);
        }

        private async Task InvokeSortUpdates(Dictionary<string, SortDefinition<T>> activeSortDefinitions, HashSet<string>? removedSortDefinitions)
        {
            SortChangedEvent?.Invoke(activeSortDefinitions, removedSortDefinitions);
            if (_isFirstRendered)
            {
                await SortChanged.InvokeAsync(new Dictionary<string, SortDefinition<T>>(activeSortDefinitions));
                await InvokeServerLoadFunc();
            }

            // The header cells set the initial sort when the first render has already read the items, so it needs another render too.
            if (!HasServerData)
                StateHasChanged();
        }

        private void VirtualItemsProviderInitialize()
        {
            if (VirtualItemsProvider != null || VirtualizeServerData == null)
            {
                return;
            }

            var lastRequest = 0;
            var storedRequest = 0;

            VirtualItemsProvider = async request =>
            {
                var currentRequest = ++lastRequest;
                var stateFunc = (int startIndex, int count) => new GridStateVirtualize<T>
                {
                    StartIndex = startIndex,
                    Count = count,
                    SortDefinitions = SortDefinitions.Values.OrderBy(sd => sd.Index).ToList(),
                    // Additional ToList() here to decouple clients from internal list avoiding runtime issues
                    FilterDefinitions = FilterDefinitions.ToList()
                };

                var serverData = await VirtualizeServerData(
                    stateFunc(request.StartIndex, request.Count),
                    request.CancellationToken
                );

                // Requests can finish out of order, so an older request must not replace the rows of a newer one (#13943).
                // Virtualize cancels the grid's first request, but the total, grouping and initial expansion still use its rows when it finishes first.
                if (currentRequest > storedRequest)
                {
                    _serverData = serverData;
                    storedRequest = currentRequest;
                }

                //do not reset cache, the current chunk load has been cancelled, we wait for the final load
                if (!request.CancellationToken.IsCancellationRequested)
                {
                    _currentRenderFilteredItemsCache = null;
                }

                return new ItemsProviderResult<IndexBag<T>>(
                    serverData.Items.Select((item, index) => new IndexBag<T>(request.StartIndex + index, item)),
                    serverData.TotalItems);
            };
        }

        /// <summary>
        /// Starts editing for the specified item.
        /// </summary>
        /// <param name="item">The item to edit.</param>
        public async Task SetEditingItemAsync(T item)
        {
            if (ReadOnly) return;

            _editingSourceItem = item;
            _inlineSave = null;
            EditingCanceledEvent?.Invoke();
            _previousEditingItem = _editingItem;

            // In cell edit mode changes are written directly to the source item, so there is no working copy to clone and no edit form to open; only StartedEditingItem is raised.
            if (EditMode == DataGridEditMode.Cell)
            {
                _editingItem = default;
                StartedEditingItemEvent?.Invoke();
                await StartedEditingItem.InvokeAsync(item);
                return;
            }

            _editingItem = CloneItemForEditing(item);
            StartedEditingItemEvent?.Invoke();
            await StartedEditingItem.InvokeAsync(_editingItem);

            // Only open the dialog form for Form mode, not for Inline mode
            if (EditMode == DataGridEditMode.Form)
            {
                _isEditFormOpen = true;
            }
        }

        private T? CloneItemForEditing(T item)
        {
            var clone = CloneStrategy.CloneObject(item);
            if (CloneStrategy is SystemTextJsonDeepCloneStrategy<T> && clone is not null)
            {
                // Box value types once so PropertyInfo.SetValue mutates the returned copy rather than a discarded temporary box.
                object boxedClone = clone;
                var constructorParameters = GetJsonConstructorParameters();

                // System.Text.Json omits properties with non-public accessors (without [JsonInclude]) and [JsonIgnore] properties when their condition matches.
                // Restore those omitted properties onto the working clone so read-only columns render them during editing and committing does not overwrite them with defaults (#6327).
                foreach (var property in _properties)
                {
                    if (!IsCopyableProperty(property))
                        continue;

                    object? value;
                    try
                    {
                        if (!TryGetOmittedSystemTextJsonValue(property, item, constructorParameters, out value))
                            continue;
                    }
                    catch (TargetInvocationException)
                    {
                        // A getter that throws, such as an EF Core lazy-loading navigation after its DbContext is disposed, keeps the clone's value as it did before #6327 was fixed.
                        continue;
                    }

                    property.SetValue(boxedClone, value);
                }

                return (T)boxedClone;
            }

            return clone;
        }

        private void CopyProperties(T source, T target)
        {
            foreach (var property in _properties)
            {
                if (IsCopyableProperty(property))
                {
                    property.SetValue(target, property.GetValue(source));
                }
            }
        }

        private static bool IsCopyableProperty(PropertyInfo property)
            => property.CanRead && property.CanWrite && property.GetIndexParameters().Length == 0;

        private static bool TryGetOmittedSystemTextJsonValue(PropertyInfo property, T item, ParameterInfo[] constructorParameters, out object? value)
        {
            // Check [JsonIgnore] with inherit: false to match System.Text.Json (an override without [JsonIgnore] is serialized).
            var ignoreCondition = property.GetCustomAttribute<JsonIgnoreAttribute>(inherit: false)?.Condition;
            if (ignoreCondition == JsonIgnoreCondition.Always)
            {
                value = property.GetValue(item);
                return true;
            }

            // IsCopyableProperty guarantees both GetMethod and SetMethod are non-null.
            // System.Text.Json also reads a property whose setter is not public through a constructor parameter with the same name and type.
            var isSetBySystemTextJson = property.SetMethod!.IsPublic
                || constructorParameters.Any(p => string.Equals(p.Name, property.Name, StringComparison.OrdinalIgnoreCase) && p.ParameterType == property.PropertyType);
            if ((!property.GetMethod!.IsPublic || !isSetBySystemTextJson) && !property.IsDefined(typeof(JsonIncludeAttribute), inherit: false))
            {
                value = property.GetValue(item);
                return true;
            }

            if (ignoreCondition is JsonIgnoreCondition conditionalIgnore and (JsonIgnoreCondition.WhenWritingNull or JsonIgnoreCondition.WhenWritingDefault))
            {
                value = property.GetValue(item);
                if (value is null || (conditionalIgnore == JsonIgnoreCondition.WhenWritingDefault && IsDefaultValueType(property.PropertyType, value)))
                {
                    return true;
                }
            }

            value = null;
            return false;
        }

        // Picks the constructor the way System.Text.Json does: [JsonConstructor], else a public parameterless one, else the only public one.
        [UnconditionalSuppressMessage("Trimming", "IL2090", Justification = "Only used with SystemTextJsonDeepCloneStrategy<T>, which needs the same constructors to deserialize T and is not trim safe.")]
        private static ParameterInfo[] GetJsonConstructorParameters()
        {
            var constructors = typeof(T).GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            var constructor = constructors.FirstOrDefault(c => c.IsDefined(typeof(JsonConstructorAttribute), inherit: false));

            // Structs without [JsonConstructor] are created with their default constructor.
            if (constructor is null && !typeof(T).IsValueType)
            {
                var publicConstructors = constructors.Where(c => c.IsPublic).ToArray();
                constructor = publicConstructors.FirstOrDefault(c => c.GetParameters().Length == 0)
                    ?? (publicConstructors.Length == 1 ? publicConstructors[0] : null);
            }

            return constructor?.GetParameters() ?? [];
        }

        private static bool IsDefaultValueType(Type propertyType, object value)
            => propertyType.IsValueType && Equals(value, Array.CreateInstance(propertyType, 1).GetValue(0));

        /// <summary>
        /// Raises <see cref="StartedEditingItem"/> when cell editing begins for an item, without re-raising it for subsequent cell changes on the same item.
        /// </summary>
        /// <param name="item">The item whose cell is being edited.</param>
        internal async Task BeginCellEditAsync(T item)
        {
            // Cell edits are written directly to the item, so a working copy left from another edit mode is out of date.
            _editingItem = default;

            // Use the grid's Comparer (same identity used for selection) so a custom comparer can distinguish otherwise-equal rows, e.g. records.
            // The first edit always starts since nothing is being edited yet.
            var comparer = Comparer ?? EqualityComparer<T>.Default;
            if (_editingSourceItem is not null && comparer.Equals(_editingSourceItem, item))
                return;

            await SetEditingItemAsync(item);
        }

        /// <summary>
        /// Cancels the current editing of an item.
        /// </summary>
        public async Task CancelEditingItemAsync()
        {
            _canceledInlineSave = _inlineSave;
            EditingCanceledEvent?.Invoke();
            await CanceledEditingItem.InvokeAsync(_editingItem);
            ClearEditingItem();
            _isEditFormOpen = false;
        }

        private Task OnEditFormVisibleChangedAsync(bool visible)
        {
            // Save and Cancel close the form before the dialog reports it, so a close reported while the form is still open came from the backdrop or Escape.
            if (!visible && _isEditFormOpen)
            {
                return CancelEditingItemAsync();
            }

            _isEditFormOpen = visible;
            return Task.CompletedTask;
        }

        /// <summary>
        /// Opens or closes the filter panel.
        /// </summary>
        public void ToggleFiltersMenu()
        {
            _filtersMenuVisible = !_filtersMenuVisible;
            StateHasChanged();
        }

        /// <summary>
        /// Reloads grid data by calling the <see cref="ServerData"/> function.
        /// </summary>
        public Task ReloadServerData()
        {
            return InvokeServerLoadFunc();
        }

        /// <summary>
        /// Opens the filter panel.
        /// </summary>
        public void OpenFilters()
        {
            OpenFilters(FilterDefinitions.FirstOrDefault()?.Id);
        }

        internal void OpenFilters(Guid? filterDefinitionIdToFocus)
        {
            _filterDefinitionIdToFocus = filterDefinitionIdToFocus;
            _filtersMenuVisible = true;
            StateHasChanged();
        }

        private void OnFiltersPanelClosed() => CleanupIncompleteFilters();

        internal void CleanupIncompleteFilters() => FilterDefinitions.RemoveAll(p => p.Value == null && ValueRequired(p));
        internal void SetFiltersMenuPosition(double top, double left)
        {
            _filtersMenuPosition = (top, left);
        }

        private static bool ValueRequired(IFilterDefinition<T> filterDefinition) => filterDefinition.Operator is not
            FilterOperator.String.Empty and not FilterOperator.String.NotEmpty and not
            FilterOperator.Number.Empty and not FilterOperator.Number.NotEmpty and not
            FilterOperator.DateTime.Empty and not FilterOperator.DateTime.NotEmpty;

        internal async Task HideAllColumnsAsync()
        {
            foreach (var column in RenderedColumns)
            {
                if (column.hideable)
                    await column.HideAsync();
            }
            DropContainerHasChanged();
        }

        internal async Task ShowAllColumnsAsync()
        {
            foreach (var column in RenderedColumns)
            {
                if (column.hideable)
                    await column.ShowAsync();
            }
            DropContainerHasChanged();
        }

        /// <summary>
        /// Shows a panel that lets you show, hide, filter, groupedColumns, sort and re-arrange columns.
        /// </summary>
        public void ShowColumnsPanel(MouseEventArgs? args = null)
        {
            OpenColumnsPanel(args);
            StateHasChanged();
        }

        private void OpenColumnsPanel(MouseEventArgs? args)
        {
            if (args != null)
            {
                _columnsPanelPosition = (args.PageY, args.PageX);
            }
            _columnsPanelVisible = true;
        }

        /// <summary>
        /// Hides the columns panel.
        /// </summary>
        public void HideColumnsPanel()
        {
            _columnsPanelVisible = false;
            StateHasChanged();
        }

        /// <summary>
        /// Hides the columns panel only when it is open.
        /// </summary>
        /// <remarks>
        /// A column filter menu lives in its header cell, so opening one renders that cell and needs a grid render only to close an open columns panel.
        /// </remarks>
        internal void HideColumnsPanelIfVisible()
        {
            if (_columnsPanelVisible)
            {
                HideColumnsPanel();
            }
        }

        /// <summary>
        /// Updates the order of a column after drag-and-drop in the columns panel.
        /// </summary>
        /// <param name="dropItem">The dropped column information.</param>
        private Task ColumnOrderUpdated(MudItemDropInfo<Column<T>> dropItem)
        {
            Debug.Assert(dropItem.Item is not null);
            var previousIndex = RenderedColumns.IndexOf(dropItem.Item);
            if (!CanMoveColumn(dropItem.Item, dropItem.IndexInZone))
            {
                // The drop zone has already reordered its cached indices before invoking this callback.
                _columnsPanelDropContainer?.Refresh();
                return Task.CompletedTask;
            }

            RenderedColumns.Remove(dropItem.Item);
            RenderedColumns.Insert(dropItem.IndexInZone, dropItem.Item);
            if (RenderedColumns.IndexOf(dropItem.Item) == previousIndex)
            {
                return Task.CompletedTask;
            }

            return UpdateColumnOrderStateAsync(dropItem.Item, previousIndex);
        }

        /// <summary>
        /// Moves the specified column one position up in the rendered columns order.
        /// </summary>
        /// <param name="column">The column to move.</param>
        private Task ColumnUp(Column<T> column)
        {
            var index = RenderedColumns.IndexOf(column);
            if (CanMoveColumn(column, index - 1))
            {
                RenderedColumns.RemoveAt(index);
                RenderedColumns.Insert(index - 1, column);
                return UpdateColumnOrderStateAsync(column, index);
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// Moves the specified column one position down in the rendered columns order.
        /// </summary>
        /// <param name="column">The column to move.</param>
        private Task ColumnDown(Column<T> column)
        {
            var index = RenderedColumns.IndexOf(column);
            if (CanMoveColumn(column, index + 1))
            {
                RenderedColumns.RemoveAt(index);
                RenderedColumns.Insert(index + 1, column);
                return UpdateColumnOrderStateAsync(column, index);
            }

            return Task.CompletedTask;
        }

        // Hierarchy columns are pinned; reject their movement or a pinned destination before normalizing bound values.
        private bool CanMoveColumn(Column<T> column, int destinationIndex)
        {
            var sourceIndex = RenderedColumns.IndexOf(column);
            return sourceIndex >= 0 && destinationIndex >= 0 && destinationIndex < RenderedColumns.Count
                && sourceIndex != destinationIndex
                && !IsHierarchyColumn(column) && !IsHierarchyColumn(RenderedColumns[destinationIndex]);
        }

        internal Task OnColumnOrderParameterChangedAsync(Column<T> column, ParameterChangedEventArgs<int?> args)
        {
            if (!RenderedColumns.Contains(column) || args.IsChildOriginatedChange)
            {
                return Task.CompletedTask;
            }

            // Ignore only the initial assignment already used to place a new column, not later parent updates in this render.
            if (_columnsWithInitialOrderPlacement.Remove(column) && args.Value == column._orderState.InitialValue)
            {
                return Task.CompletedTask;
            }

            // Advancing the generation lets an in-flight user write-back detect that this parent update supersedes it.
            _columnOrderParameterGeneration++;
            _pendingParameterDrivenColumnOrderNormalization = true;
            return Task.CompletedTask;
        }

        internal void DropContainerHasChanged()
        {
            _dropContainer?.Refresh();
            _columnsPanelDropContainer?.Refresh();
        }

        private bool ApplyColumnOrdering()
        {
            if (RenderedColumns.Count <= 1)
            {
                return false;
            }

            var hierarchyColumns = RenderedColumns
                .Where(IsHierarchyColumn)
                .OrderBy(x => x.RegistrationIndex);
            var defaultSelectColumns = RenderedColumns
                .Where(IsDefaultSelectColumn)
                .OrderBy(x => x.RegistrationIndex);
            var reorderableColumns = RenderedColumns
                .Where(x => !IsHierarchyColumn(x) && !IsDefaultSelectColumn(x))
                .ToList();
            var orderedColumns = hierarchyColumns
                .Concat(defaultSelectColumns)
                .Concat(OrderByExplicitState(reorderableColumns))
                .ToList();

            if (RenderedColumns.SequenceEqual(orderedColumns))
            {
                return false;
            }

            RenderedColumns.Clear();
            RenderedColumns.AddRange(orderedColumns);
            return true;

            static IEnumerable<Column<T>> OrderByExplicitState(List<Column<T>> columns)
            {
                if (columns.All(x => x._orderState.Value is not null)
                    && columns.Select(x => x._orderState.Value!.Value).Order().SequenceEqual(Enumerable.Range(0, columns.Count)))
                {
                    return columns
                        .OrderBy(x => x._orderState.Value)
                        .ThenBy(x => x.RegistrationIndex);
                }

                var normalized = new Column<T>?[columns.Count];
                var unresolvedExplicitColumns = new List<Column<T>>();
                var overflowExplicitColumns = new List<Column<T>>();
                foreach (var column in columns
                             .Where(x => x._orderState.Value is not null)
                             .OrderBy(x => x._orderState.Value)
                             .ThenBy(x => x.RegistrationIndex))
                {
                    var desiredIndex = column._orderState.Value!.Value;
                    if (desiredIndex >= normalized.Length)
                    {
                        // Past-the-end values rank behind every in-range value, so a tail keeps sparse survivors of a conditional removal in relative order instead of jumping into earlier gaps.
                        overflowExplicitColumns.Add(column);
                        continue;
                    }

                    if (desiredIndex < 0 || normalized[desiredIndex] is not null)
                    {
                        unresolvedExplicitColumns.Add(column);
                        continue;
                    }

                    normalized[desiredIndex] = column;
                }

                using var fillOrder = columns
                    .Where(x => x._orderState.Value is null)
                    .OrderBy(x => x.RegistrationIndex)
                    .Concat(unresolvedExplicitColumns)
                    .GetEnumerator();
                for (var i = 0; i < normalized.Length; i++)
                {
                    if (normalized[i] is null && fillOrder.MoveNext())
                    {
                        normalized[i] = fillOrder.Current;
                    }
                }

                return normalized.OfType<Column<T>>().Concat(overflowExplicitColumns);
            }
        }

        private void PlaceAddedColumn(Column<T> column)
        {
            RenderedColumns.Remove(column);

            var hierarchyCount = RenderedColumns.Count(IsHierarchyColumn);
            if (IsHierarchyColumn(column))
            {
                RenderedColumns.Insert(hierarchyCount, column);
                return;
            }

            if (IsDefaultSelectColumn(column))
            {
                RenderedColumns.Insert(hierarchyCount, column);
                return;
            }

            var defaultSelectCount = RenderedColumns.Count(IsDefaultSelectColumn);
            var reorderableCount = RenderedColumns.Count - hierarchyCount - defaultSelectCount;
            var insertIndex = column._orderState.Value is { } order && order >= 0 && order <= reorderableCount
                ? order
                : reorderableCount;
            RenderedColumns.Insert(hierarchyCount + defaultSelectCount + insertIndex, column);
        }

        private void AnchorRegistrationIndexToPlacement(Column<T> column)
        {
            // A column re-added after the first render carries the highest lifetime counter value, which would rank it behind columns declared after it in markup and break the declaration-order fallback on an all-null reset.
            // Anchoring its rank at the placed slot keeps the fallback aligned with the position the column re-entered.
            var placedIndex = RenderedColumns.IndexOf(column);
            var anchor = placedIndex > 0 ? RenderedColumns[placedIndex - 1].RegistrationIndex + 1 : 0;
            foreach (var existing in RenderedColumns)
            {
                if (!ReferenceEquals(existing, column) && existing.RegistrationIndex >= anchor)
                {
                    existing.RegistrationIndex++;
                }
            }

            column.RegistrationIndex = anchor;
        }

        private async Task UpdateColumnOrderStateAsync(Column<T> changedColumn, int previousIndex)
        {
            await NormalizeColumnOrderStateAsync(changedColumn, previousIndex, ColumnOrderChangeOrigin.UserInteraction);
        }

        private async Task NormalizeColumnOrderStateAsync(Column<T>? changedColumn, int previousIndex, ColumnOrderChangeOrigin origin)
        {
            if (origin != ColumnOrderChangeOrigin.ParameterUpdate)
            {
                var orderedColumns = GetColumnsToNormalize();
                // A parent-driven update observed during an awaited write supersedes this user reorder, so stop writing stale indices.
                var generation = _columnOrderParameterGeneration;
                for (var i = 0; i < orderedColumns.Count; i++)
                {
                    if (orderedColumns[i]._orderState.Value != i)
                    {
                        await orderedColumns[i]._orderState.SetValueAsync(i);
                        if (generation != _columnOrderParameterGeneration)
                        {
                            break;
                        }
                    }
                }
            }

            ApplyColumnOrdering();
            DropContainerHasChanged();

            if (origin == ColumnOrderChangeOrigin.UserInteraction && changedColumn is not null)
            {
                await NotifyColumnOrderChangedAsync(changedColumn, previousIndex, RenderedColumns.IndexOf(changedColumn));
            }

            // User interactions re-render through their own EventCallback, so only the parameter-driven path needs an explicit render.
            if (origin == ColumnOrderChangeOrigin.ParameterUpdate)
            {
                await InvokeAsync(StateHasChanged);
            }
        }

        private List<Column<T>> GetColumnsToNormalize()
        {
            var orderedColumns = RenderedColumns.Where(x => !IsHierarchyColumn(x)).ToList();
            if (orderedColumns.Count > 0 && IsDefaultSelectColumn(orderedColumns[0]))
            {
                orderedColumns.RemoveAt(0);
            }

            return orderedColumns;
        }

        private static bool IsHierarchyColumn(Column<T> column) => column.Tag?.ToString() == "hierarchy-column";

        private static bool IsDefaultSelectColumn(Column<T> column) => column.Tag?.ToString() == "select-column" && column._orderState.Value is null;

        private Task NotifyColumnOrderChangedAsync(Column<T> column, int previousIndex, int currentIndex)
        {
            var orderedColumns = RenderedColumns.ToList().AsReadOnly();
            return ColumnOrderChanged.InvokeAsync(new DataGridColumnOrderChangedEventArgs<T>(column, previousIndex, currentIndex, orderedColumns));
        }

        private enum ColumnOrderChangeOrigin
        {
            ParameterUpdate,
            UserInteraction
        }
        /// <summary>
        /// Performs grouping of the current items.
        /// </summary>
        /// <param name="noStateChange">Defaults to <c>false</c>.  When <c>true</c>, calls to <c>StateHasChanged</c> will not occur.</param>
        /// <remarks>
        /// Applies when <see cref="Groupable"/> is <c>true</c>.
        /// </remarks>
        public void GroupItems(bool noStateChange = false)
        {
            if (!noStateChange)
                DropContainerHasChanged();

            _groupDefinition = default;

            // get all columns that have Groupable set to true
            var groupedColumns = RenderedColumns.Where(x => x.groupable).ToList();
            // is groupable on either DataGrid level or column level
            var isGroupable = Groupable || groupedColumns.Count > 0;
            // any columns that are groupable and have grouping set to true
            groupedColumns = [.. groupedColumns.Where(x => x.GroupingState.Value).OrderBy(x => x._groupByOrderState.Value)];
            // it's only groupable if a column can be grouped
            isGroupable = isGroupable && groupedColumns.Count > 0;

            if (!isGroupable || GetFilteredItemsCount() == 0)
            {
                if (_isFirstRendered && !noStateChange)
                    StateHasChanged();
                return;
            }

            // Initialize with the first group definition
            _groupDefinition = ProcessGroup(groupedColumns[0]);

            // Create a reference to build the hierarchy
            var currentGroupDef = _groupDefinition;

            // Start from index 1 since we've already processed the first column
            for (var i = 1; i < groupedColumns.Count; i++)
            {
                var nextGroupDef = ProcessGroup(groupedColumns[i]);
                // Connect it to the current level
                currentGroupDef.InnerGroup = nextGroupDef;
                // Move to the next level for the next iteration
                currentGroupDef = nextGroupDef;
            }

            if ((_isFirstRendered || HasServerData) && !noStateChange)
                StateHasChanged();
        }

        private IEnumerable<IGrouping<object?, T>> GroupItemsPage
        {
            get
            {
                return GetItemsOfGroup(_groupDefinition, CurrentPageItems);
            }
        }

        internal IEnumerable<IGrouping<object?, T>> GetItemsOfGroup(GroupDefinition<T>? parent, IEnumerable<T>? sourceList)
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

        private GroupDefinition<T> ProcessGroup(Column<T> column)
        {
            var expanded = _groupInitialExpanded ?
                            (GroupExpanded || column._groupExpandedState.Value) :
                            column._groupExpandedState.Value;
            return new()
            {
                DataGrid = this,
                Selector = column.groupBy,
                Expanded = expanded,
                GroupTemplate = column.GetGroupTemplate(),
                Indentation = column.GroupIndented,
                Title = column.Title,
                Grouping = new EmptyGrouping<object?, T>(null), // Ensure Grouping is not null
                KeyPath = new GroupKeyPath([])
            };
        }

        internal IEnumerable<GroupDefinition<T>> GetGroupDefinitions(GroupDefinition<T> groupDef, IEnumerable<IGrouping<object?, T>> groups)
        {
            List<GroupDefinition<T>> result = new();
            foreach (var group in groups)
            {
                var expanded = false;
                var currentKeyPath = groupDef.Parent?.KeyPath.ToList() ?? [];
                GroupKeyPath? keyPath = null;
                if (group is not null)
                {
                    currentKeyPath.Add(group.Key);
                    keyPath = new GroupKeyPath(currentKeyPath);
                    var key = new GroupKey(groupDef.Title, keyPath);
                    expanded = _groupExpansionsDict.TryGetValue(key, out var value) ? value :
                                   groupDef.Expanded;
                    _groupExpansionsDict.TryAdd(key, expanded);
                }
                var newGroupDefinition = new GroupDefinition<T>
                {
                    DataGrid = this,
                    Selector = groupDef.Selector,
                    Expanded = expanded,
                    GroupTemplate = groupDef.GroupTemplate,
                    Indentation = groupDef.Indentation,
                    Title = groupDef.Title,
                    Parent = groupDef.Parent,
                    Grouping = group ?? new EmptyGrouping<object?, T>(null),
                    KeyPath = keyPath ?? new GroupKeyPath(currentKeyPath),
                };

                var innerGroup = groupDef.InnerGroup;
                if (innerGroup != null)
                {
                    // Create a new InnerGroup instance to prevent unwanted side effects from shared references at different grouping levels (e.g., tracking the Expanded state)
                    newGroupDefinition.InnerGroup = new GroupDefinition<T>
                    {
                        DataGrid = this,
                        Selector = innerGroup.Selector,
                        Expanded = innerGroup.Expanded,
                        GroupTemplate = innerGroup.GroupTemplate,
                        Indentation = innerGroup.Indentation,
                        Title = innerGroup.Title,
                        Parent = newGroupDefinition,
                        Grouping = innerGroup.Grouping,
                        KeyPath = new GroupKeyPath(innerGroup.KeyPath),
                        InnerGroup = innerGroup.InnerGroup
                    };
                }
                result.Add(newGroupDefinition);
            }
            return result;
        }

        internal async Task UpdateGroupingOrder(Column<T> column, bool added)
        {
            // if added then add to the end if no _groupByOrderState.Value
            if (added)
            {
                var groupedColumns = RenderedColumns.Where(x => x.GroupingState.Value && x != column);
                var newOrder = groupedColumns.Any() ? groupedColumns.Max(x => x._groupByOrderState.Value) + 1 : 0;
                await column._groupByOrderState.SetValueAsync(newOrder);
            }
            // if removed then reset _groupByOrderState.Value
            else
            {
                await column._groupByOrderState.SetValueAsync(default);
            }
            // expand all but last grouped column when changed
            await GroupExpansion();
        }

        private async Task GroupExpansion()
        {
            var groupedColumns = RenderedColumns.Where(x => x.GroupingState.Value).OrderBy(x => x._groupByOrderState.Value).SkipLast(1);
            foreach (var col in groupedColumns.OrderBy(x => x._groupByOrderState.Value))
            {
                await col._groupExpandedState.SetValueAsync(true);
            }
        }

        /// <summary>
        /// Expands or collapses a single group.
        /// </summary>
        /// <param name="columnName">The <see cref="Column{T}.Title"/> of the grouped column, which for a <see cref="PropertyColumn{T, TProperty}"/> defaults to the property name.</param>
        /// <param name="key">
        /// A <see cref="GroupKeyPath"/> with the group's key at each grouping level, from the top level down to this group, matching <see cref="GroupDefinition{T}.KeyPath"/>.
        /// For example, <c>new GroupKeyPath(["Engineering", "Platform"])</c> identifies the Platform group within the Engineering group.
        /// A group key passed on its own, such as <c>"Platform"</c>, matches no group.
        /// </param>
        /// <param name="expanded">Whether the group should be expanded (true) or collapsed (false).</param>
        /// <remarks>
        /// A nested group is only visible while its parent groups are expanded.
        /// <see cref="ExpandAllGroupsAsync"/> and <see cref="CollapseAllGroupsAsync"/> replace the state set by this method.
        /// </remarks>
        public void ToggleGroupExpand(string? columnName, object? key, bool expanded)
        {
            SetGroupExpanded(columnName, key, expanded);
            StateHasChanged();
        }

        /// <summary>
        /// Records whether a group is expanded without rendering the grid.
        /// </summary>
        /// <remarks>
        /// A group row renders its own rows, so a click on its expander only needs that row to render.
        /// The grid reads the recorded state the next time it renders.
        /// </remarks>
        internal void SetGroupExpanded(string? columnName, object? key, bool expanded)
        {
            // Record the state even when it matches the column default.
            // A group row builds its nested groups from definitions made at the last grid render, which can still carry the grid-level GroupExpanded default, so a missing entry would fall back to that stale value.
            _groupExpansionsDict[new GroupKey(columnName, key)] = expanded;

            _groupInitialExpanded = false;
        }

        /// <summary>
        /// Expands all groups async.
        /// </summary>
        /// <remarks>
        /// Applies when <see cref="Groupable"/> is <c>true</c>.
        /// </remarks>
        public async Task ExpandAllGroupsAsync()
        {
            if (_groupDefinition != null && _groupable)
            {
                await ToggleGroupExpandRecursively(true);
            }
        }

        /// <summary>
        /// Collapses all groups async.
        /// </summary>
        /// <remarks>
        /// Applies when <see cref="Groupable"/> is <c>true</c>.
        /// </remarks>
        public async Task CollapseAllGroupsAsync()
        {
            if (_groupDefinition != null && _groupable)
            {
                await ToggleGroupExpandRecursively(false);
            }
        }

        private async Task ToggleGroupExpandRecursively(bool expanded)
        {
            _groupExpansionsDict.Clear();
            foreach (var column in RenderedColumns)
            {
                if (column.GroupingState.Value)
                {
                    await column._groupExpandedState.SetValueAsync(expanded);
                }
            }
            _groupInitialExpanded = false;
            GroupItems();
        }

        /// <summary>
        /// Expands all Hierarchy columns
        /// </summary>
        public async Task ExpandAllHierarchy()
        {
            Debug.Assert(_buttonDisabledFunc is not null);
            var expandedItems = FilteredItems.Where(x => !_buttonDisabledFunc(x) && _openHierarchies.Add(x));
            foreach (var item in expandedItems)
            {
                await InvokeHierarchyVisibilityToggledAsync(new(item, true));
            }
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Collapses all Hierarchy columns
        /// </summary>
        public async Task CollapseAllHierarchy()
        {
            Debug.Assert(_buttonDisabledFunc is not null);
            foreach (var openedHierarchy in _openHierarchies.Where(x => !_buttonDisabledFunc(x)).ToList())
            {
                await InvokeHierarchyVisibilityToggledAsync(new(openedHierarchy, false));
                _openHierarchies.Remove(openedHierarchy);
            }
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Collapses or expands the hierarchy of the specified item.
        /// </summary>
        /// <param name="item">The item whose hierarchy visibility is to be toggled.</param>
        public async Task ToggleHierarchyVisibilityAsync(T item)
        {
            // With ExpandSingleRow, the other rows close before the clicked one opens.
            if (_expandSingleRowState.Value)
            {
                if (!await TryCollapseOtherHierarchiesAsync(item))
                {
                    return;
                }

                var itemWasOpen = _openHierarchies.Remove(item);
                _openHierarchies.Add(item);
                if (!itemWasOpen)
                {
                    await InvokeHierarchyVisibilityToggledAsync(new(item, true));
                }
                await InvokeAsync(StateHasChanged);
                return;
            }

            // if item doesn't exist remove will return false and add the item
            if (!_openHierarchies.Remove(item))
            {
                _openHierarchies.Add(item);
                await InvokeHierarchyVisibilityToggledAsync(new(item, true));
            }
            else
            {
                await InvokeHierarchyVisibilityToggledAsync(new(item, false));
            }

            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Collapses every open hierarchy except the one of the specified item.
        /// </summary>
        /// <returns><c>false</c> when another row was toggled while a callback ran, which makes this request outdated.</returns>
        private async Task<bool> TryCollapseOtherHierarchiesAsync(T item)
        {
            var request = ++_expandSingleRowRequest;

            // The user can toggle another row while a callback is awaited, so the loop needs its own list.
            foreach (var openedHierarchy in _openHierarchies.Where(x => !_openHierarchies.Comparer.Equals(x, item)).ToList())
            {
                if (_openHierarchies.Remove(openedHierarchy))
                {
                    await InvokeHierarchyVisibilityToggledAsync(new(openedHierarchy, false));
                }

                if (request != _expandSingleRowRequest)
                {
                    return false;
                }
            }

            return true;
        }

        private async Task InvokeHierarchyVisibilityToggledAsync(DataGridHierarchyVisibilityToggledEventArgs<T> args)
        {
            await HierarchyVisibilityToggled.InvokeAsync(args);
            await _hierarchyColumnVisibilityToggled.InvokeAsync(args);
        }

        #region Resize feature

        internal bool IsResizing { get; set; }

        private ElementReference _gridElement;

        internal async Task<double> GetActualHeight()
        {
            var gridRect = await _gridElement.MudGetBoundingClientRectAsync();
            var gridHeight = gridRect.Height;
            return gridHeight;
        }

        #endregion

        /// <summary>
        /// Releases resources used by this data grid.
        /// </summary>
        public void Dispose()
        {
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            // A collection that outlives the grid, such as one held by a service, would otherwise keep the grid alive.
            StopCollectionChangeTracking();

            // Cancel a load still in flight so its data source can stop and its result is discarded.
            var source = _serverDataCancellationTokenSource;
            try
            {
                source?.Cancel();
            }
            catch
            {
                /*ignored*/
            }
            finally
            {
                source?.Dispose();
            }
        }

        private sealed class EmptyGrouping<TKey, TElement> : IGrouping<TKey, TElement>
        {
            public TKey Key { get; }

            public EmptyGrouping(TKey key)
            {
                Key = key;
            }

            public IEnumerator<TElement> GetEnumerator() => Enumerable.Empty<TElement>().GetEnumerator();

            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        }

        internal record GroupKey(string? Title, object? ItemsKey);
    }
}
