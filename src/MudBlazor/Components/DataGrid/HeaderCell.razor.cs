// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor.Interfaces;
using MudBlazor.Utilities;

namespace MudBlazor
{
    /// <summary>
    /// The header cell displayed at the top of a <see cref="MudDataGrid{T}"/> column, showing the title along with sorting, filtering, and resizing controls.
    /// </summary>
    /// <typeparam name="T">The kind of item managed by the grid.</typeparam>
    /// <seealso cref="MudDataGrid{T}"/>
    public partial class HeaderCell<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T> : MudComponentBase, IDisposable
    {
        private bool _isResizing;
        private double? _resizerHeight;
        private bool _filtersMenuVisible;
        private (double Top, double Left) _filtersMenuPosition;
        private ElementReference _headerElement;
        private ElementReference _resizerElement;
        private bool _firstSort = true;
        private readonly string _id = Identifier.Create();

        // Resize state
        private PointerEventArgs? _resizeEvent;
        private bool _finishingResize;
        private bool _resizeMoved;
        private double _resizeStartX;
        private double _resizeStartWidth;
        private double _resizeNextStartWidth;
        private Column<T>? _resizeNextColumn;

        /// <summary>
        /// The <see cref="MudDataGrid{T}"/> which contains this header cell.
        /// </summary>
        [CascadingParameter]
        public MudDataGrid<T> DataGrid { get; set; } = null!;

        /// <summary>
        /// Displays the content right-to-left.
        /// </summary>
        [CascadingParameter(Name = "RightToLeft")]
        public bool RightToLeft { get; set; }

        /// <summary>
        /// Shows this cell only in the header area.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.  When <c>true</c>, the header cell display in the header area and will not display cells with data like a normal column.  This property is set automatically when adding a header to the grid manually.
        /// </remarks>
        [CascadingParameter(Name = "IsOnlyHeader")]
        public bool IsOnlyHeader { get; set; } = false;

        /// <summary>
        /// The column associated with this header cell.
        /// </summary>
        [Parameter]
        public Column<T>? Column { get; set; }

        /// <summary>
        /// The content within this header cell.
        /// </summary>
        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        /// <summary>
        /// The direction to sort values in this column.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="SortDirection.None"/>.
        /// </remarks>
        [Parameter]
        public SortDirection SortDirection { get; set; }

        private string Classname =>
            new CssBuilder(Column?.HeaderClassname)
                .AddClass(Column?.HeaderClassFunc?.Invoke(DataGrid?.CurrentPageItems ?? Enumerable.Empty<T>()))
                .AddClass(Column?.HeaderClass)
                .AddClass(Class)
                .Build();

        private string Stylename =>
            new StyleBuilder()
                .AddStyle(Column?.HeaderStyleFunc?.Invoke(DataGrid?.CurrentPageItems ?? Enumerable.Empty<T>()))
                .AddStyle(Column?.HeaderStyle)
                .AddStyle("width", Width?.ToPx(), when: Width.HasValue)
                .AddStyle(Style)
                .Build();

        private string ResizerStyle =>
            new StyleBuilder()
                .AddStyle("height", _resizerHeight?.ToPx() ?? "100%")
                .AddStyle(Style)
                .Build();

        private string ResizerClass =>
            new CssBuilder()
                .AddClass("mud-resizing", when: _isResizing)
                .AddClass("mud-resizer")
                .Build();

        private string SortHeaderClass =>
            new CssBuilder()
                .AddClass("sortable-column-header")
                .AddClass("cursor-pointer", when: !_isResizing)
                .Build();

        private string OptionsClass =>
            new CssBuilder()
                .AddClass("column-options")
                .AddClass("cursor-pointer", when: !_isResizing)
                .Build();

        /// <summary>
        /// The width for this header cell, in pixels.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>.
        /// </remarks>
        public double? Width { get; internal set; }

        #region Computed Properties and Functions

        private bool Expanded => DataGrid?._openHierarchies.Count > 0;

        internal bool IncludeHierarchyToggle => Column?.HeaderClass?.Contains("mud-header-togglehierarchy") ?? false;

        private string? computedTitle
        {
            get
            {
                return Column?.Title;
            }
        }

        private bool sortable
        {
            get
            {
                return Column?.Sortable ?? (DataGrid?.SortMode != SortMode.None);
            }
        }

        /// <summary>
        /// The <c>aria-sort</c> value for the primary sorted header cell, or <c>null</c> otherwise.
        /// </summary>
        private string? GetAriaSort()
        {
            if (!sortable || SortDirection == SortDirection.None || Column?.PropertyName is not { } propertyName || DataGrid.SortDefinitions.Count == 0)
            {
                return null;
            }

            var primarySort = DataGrid.SortDefinitions.MinBy(sort => sort.Value.Index);
            if (!string.Equals(primarySort.Key, propertyName, StringComparison.Ordinal))
            {
                return null;
            }

            var ariaSortOwner = DataGrid.RenderedColumns.FirstOrDefault(column =>
                !column.HiddenState.Value
                && (column.Sortable ?? (DataGrid.SortMode != SortMode.None))
                && string.Equals(column.PropertyName, primarySort.Key, StringComparison.Ordinal));
            if (!ReferenceEquals(Column, ariaSortOwner))
            {
                return null;
            }

            return SortDirection switch
            {
                SortDirection.Ascending => "ascending",
                SortDirection.Descending => "descending",
                _ => null
            };
        }

        private bool resizable
        {
            get
            {
                return Column?.Resizable ?? (DataGrid?.ColumnResizeMode != ResizeMode.None);
            }
        }

        private bool filterable
        {
            get
            {
                return Column?.Filterable ?? DataGrid?.Filterable ?? true;
            }
        }

        private bool showFilterIcon
        {
            get
            {
                if (!filterable)
                    return false;

                return Column?.ShowFilterIcon ?? DataGrid?.ShowFilterIcons ?? true;
            }
        }

        private bool hideable
        {
            get
            {
                return Column?.Hideable ?? DataGrid?.Hideable ?? false;
            }
        }

        private bool groupable
        {
            get
            {
                return Column?.Groupable ?? DataGrid?.Groupable ?? false;
            }
        }

        private bool showColumnOptions
        {
            get
            {
                if (!sortable && !filterable && !groupable && !hideable)
                    return false;
                if (!sortable && DataGrid?.FilterMode == DataGridFilterMode.ColumnFilterRow)
                    return false;

                return Column?.ShowColumnOptions ?? DataGrid?.ShowColumnOptions ?? true;
            }
        }

        internal string sortIconClass
        {
            get
            {
                return SortDirection switch
                {
                    SortDirection.Descending => "sort-direction-icon mud-direction-desc",
                    SortDirection.Ascending => "sort-direction-icon mud-direction-asc",
                    _ => "sort-direction-icon"
                };
            }
        }

        internal bool hasFilter
        {
            get
            {
                return DataGrid?.HasFilter(Column) ?? false;
            }
        }

        private Dictionary<string, object> PositionAttributes => new()
        {
            { "data-pc-x", _filtersMenuPosition.Left.ToString(System.Globalization.CultureInfo.InvariantCulture) },
            { "data-pc-y", _filtersMenuPosition.Top.ToString(System.Globalization.CultureInfo.InvariantCulture) }
        };

        #endregion
        protected override async Task OnParametersSetAsync()
        {
            if (Column != null)
            {
                Column.HeaderCell = this;

                // A hidden column keeps its header component but loses its resize handle.
                if (_resizeEvent is { } active && (Column.HiddenState.Value || !resizable))
                    await EndResizeAsync(active.PointerId);

                if (Column.filterable)
                {
                    Column.FilterContext.HeaderCell = this;
                }

            }
            await base.OnParametersSetAsync();
        }

        protected override async Task OnInitializedAsync()
        {
            Debug.Assert(DataGrid is not null);
            await base.OnInitializedAsync();

            if (Column is { InitialDirection: not SortDirection.None })
            {
                // set initial sort
                SortDirection = Column.InitialDirection;
                Debug.Assert(Column.PropertyName is not null);
                await InvokeAsync(() => DataGrid.ExtendSortAsync(Column.PropertyName, SortDirection, Column.GetLocalSortFunc(), Column.Comparer));
            }

            if (DataGrid != null)
            {
                DataGrid.SortChangedEvent += OnGridSortChanged;
            }
        }

        #region Events

        internal async Task ToggleHierarchyAsync()
        {
            if (DataGrid is null)
            {
                return;
            }

            if (Expanded)
            {
                await DataGrid.CollapseAllHierarchy();
            }
            else
            {
                await DataGrid.ExpandAllHierarchy();
            }
        }

        internal string GetGroupIcon()
        {
            return DataGrid?.GetGroupIcon(Expanded, RightToLeft) ?? string.Empty;
        }

        /// <summary>
        /// This is triggered by the DataGrid when a sort is applied
        /// e.g. from another HeaderCell.
        /// </summary>
        /// <param name="activeSorts">The active sorts.</param>
        /// <param name="removedSorts">The removed sorts.</param>
        private void OnGridSortChanged(Dictionary<string, SortDefinition<T>> activeSorts, HashSet<string>? removedSorts)
        {
            if (Column == null || (Column.Sortable.HasValue && !Column.Sortable.Value) || string.IsNullOrWhiteSpace(Column.PropertyName))
                return;

            if (null != removedSorts && removedSorts.Contains(Column.PropertyName))
            {
                MarkAsUnsorted();
            }
        }

        private async Task ResetColumnWidth()
        {
            // A pending pointer-up measurement must not restore the width after a double-click.
            Width = null;
            if (_resizeEvent is { } start)
                await EndResizeAsync(start.PointerId);
        }

        private async Task OnResizerPointerDown(PointerEventArgs args)
        {
            Debug.Assert(DataGrid is not null);
            if (!resizable || args.Button != 0 || _finishingResize || (_resizeEvent is not null && _resizeEvent.PointerId != args.PointerId))
                return;

            // Capture before measuring so a release outside the handle can cancel the pending resize.
            _resizeEvent = args;
            _isResizing = false;
            await JSRuntime.InvokeVoidAsyncIgnoreErrors("mudPointerCapture.capture", _resizerElement, args.PointerId);
            if (_resizeEvent != args)
                return;

            var width = await GetCurrentCellWidth();
            if (_resizeEvent != args)
                return;

            _resizeStartX = args.ClientX;
            _resizeMoved = false;
            _resizeStartWidth = width;

            if (DataGrid.ColumnResizeMode == ResizeMode.Column && Column is not null)
            {
                // Find next resizable column
                var columns = DataGrid.RenderedColumns;
                var currentIndex = columns.IndexOf(Column);
                var nextIndex = currentIndex + (RightToLeft ? -1 : 1);

                _resizeNextColumn = columns.Skip(nextIndex)
                    .FirstOrDefault(c => (c.Resizable ?? true) && !c.HiddenState.Value);

                if (_resizeNextColumn?.HeaderCell is not null)
                {
                    var nextWidth = await _resizeNextColumn.HeaderCell.GetCurrentCellWidth();
                    if (_resizeEvent != args)
                        return;

                    _resizeNextStartWidth = nextWidth;
                }
                else
                {
                    await EndResizeAsync(args.PointerId);
                    return;
                }
            }

            _isResizing = true;
            DataGrid.IsResizing = true;

            await InvokeAsync(StateHasChanged);
            ((IMudStateHasChanged)DataGrid).StateHasChanged();
        }

        private async Task OnResizerPointerOver()
        {
            if (!_isResizing)
            {
                if (DataGrid is not null)
                {
                    _resizerHeight = await DataGrid.GetActualHeight();
                }
            }
        }

        private void OnResizerPointerLeave()
        {
            if (!_isResizing && _resizerHeight.HasValue)
            {
                _resizerHeight = null;
                StateHasChanged();
            }
        }

        private async Task OnResizerPointerMove(PointerEventArgs args)
        {
            if (_resizeEvent?.PointerId != args.PointerId || _finishingResize)
                return;

            // A native drag can consume pointerup while the handle still has capture.
            if (args.PointerType == "mouse" && args.Buttons == 0)
                await EndResizeAsync(args.PointerId);
            else if (_isResizing && (_resizeMoved || args.ClientX != _resizeStartX))
            {
                _resizeMoved = true;
                await HandleResize(args, false);
            }
        }

        private Task OnResizerPointerCancel(PointerEventArgs args) =>
            _resizeEvent?.PointerId == args.PointerId && !_finishingResize
                ? EndResizeAsync(args.PointerId)
                : Task.CompletedTask;

        private async Task OnResizerPointerUp(PointerEventArgs args)
        {
            if (_resizeEvent?.PointerId != args.PointerId || _finishingResize)
                return;

            // A click alone must not pin automatic widths on either column.
            if (_isResizing && (_resizeMoved || args.ClientX != _resizeStartX))
            {
                // A second click can reuse this pointer before both column measurements finish.
                _finishingResize = true;
                await HandleResize(args, true);
                if (_resizeEvent != args)
                    return;
            }

            await EndResizeAsync(args.PointerId);
        }

        internal void ClearResize()
        {
            if (_resizeEvent is null)
                return;

            _resizeEvent = null;
            _finishingResize = false;
            _isResizing = false;
            _resizeNextColumn = null;
            _resizerHeight = null;
            Debug.Assert(DataGrid is not null);
            DataGrid.IsResizing = false;
        }

        private async Task EndResizeAsync(long pointerId)
        {
            Debug.Assert(DataGrid is not null);
            ClearResize();
            await JSRuntime.InvokeVoidAsyncIgnoreErrors("mudPointerCapture.release", _resizerElement, pointerId);
            await InvokeAsync(StateHasChanged);
            ((IMudStateHasChanged)DataGrid).StateHasChanged();
        }

        private async Task HandleResize(PointerEventArgs args, bool finish)
        {
            Debug.Assert(DataGrid is not null);

            // Interop can finish out of order even for events from the same pointer.
            _resizeEvent = args;
            var gridHeight = await DataGrid.GetActualHeight();
            if (_resizeEvent != args)
                return;

            var deltaX = RightToLeft ? _resizeStartX - args.ClientX : args.ClientX - _resizeStartX;
            var targetWidth = _resizeStartWidth + deltaX;

            if (DataGrid.ColumnResizeMode == ResizeMode.Container)
            {
                // Simple case: just resize this column
                await UpdateColumnWidth(targetWidth, gridHeight, finish);
            }
            else if (DataGrid.ColumnResizeMode == ResizeMode.Column && _resizeNextColumn?.HeaderCell is not null)
            {
                // Column mode: resize both columns maintaining total width
                var nextTargetWidth = _resizeNextStartWidth - deltaX;

                if (deltaX < 0)
                {
                    // Shrinking current column
                    await ResizeColumns(args, this, _resizeNextColumn.HeaderCell, targetWidth, nextTargetWidth, gridHeight, finish);
                }
                else
                {
                    // Enlarging current column (shrink next column first)
                    await ResizeColumns(args, _resizeNextColumn.HeaderCell, this, nextTargetWidth, targetWidth, gridHeight, finish);
                }
            }
        }

        private async Task ResizeColumns(PointerEventArgs args, HeaderCell<T> columnToShrink, HeaderCell<T> columnToEnlarge,
            double shrinkedWidth, double enlargedWidth, double gridHeight, bool finish)
        {
            var actualWidth = await columnToShrink.UpdateColumnWidth(shrinkedWidth, gridHeight, finish);
            if (_resizeEvent != args)
                return;

            // Use actualWidth to see if the column could be made smaller or if it reached its min size.
            if (actualWidth >= shrinkedWidth)
                enlargedWidth -= actualWidth - shrinkedWidth;

            await columnToEnlarge.UpdateColumnWidth(enlargedWidth, gridHeight, finish);
        }

        internal async Task<double> UpdateColumnWidth(double targetWidth, double gridHeight, bool finishResize)
        {
            if (targetWidth > 0)
            {
                _resizerHeight = gridHeight;
                Width = targetWidth;
                await InvokeAsync(StateHasChanged);
            }

            if (finishResize)
            {
                _isResizing = false;
                await InvokeAsync(StateHasChanged);
            }

            return await GetCurrentCellWidth();
        }

        internal async Task<double> GetCurrentCellWidth()
        {
            var boundingRect = await _headerElement.MudGetBoundingClientRectAsync();
            return boundingRect.Width;
        }

        internal async Task SortChangedAsync(MouseEventArgs args)
        {
            Debug.Assert(DataGrid is not null);
            if (args.AltKey)
            {
                if (SortDirection != SortDirection.None)
                    await RemoveSortAsync();

                return;
            }

            var initialSortDirection = Column?.InitialSortDirection ?? SortDirection.Ascending;
            var firstSort = _firstSort;
            _firstSort = false;

            SortDirection = SortDirection switch
            {
                SortDirection.Ascending => SortDirection.Descending,
                SortDirection.Descending => DataGrid.AllowUnsorted
                    ? SortDirection.None
                    : SortDirection.Ascending,
                _ => initialSortDirection == SortDirection.None || !firstSort
                    ? SortDirection.Ascending
                    : initialSortDirection
            };

            if (SortDirection == SortDirection.None)
            {
                await RemoveSortAsync();
                return;
            }

            DataGrid.DropContainerHasChanged();

            Debug.Assert(Column is not null);
            Debug.Assert(Column.PropertyName is not null);
            if ((args.MetaKey || args.CtrlKey) && DataGrid.SortMode == SortMode.Multiple)
                await InvokeAsync(() => DataGrid.ExtendSortAsync(Column.PropertyName, SortDirection, Column.GetLocalSortFunc(), Column.Comparer));
            else
                await InvokeAsync(() => DataGrid.SetSortAsync(Column.PropertyName, SortDirection, Column.GetLocalSortFunc(), Column.Comparer));

            await DataGrid.ReloadDuringFirstLoadAsync(sortChanged: true);
        }

        internal async Task RemoveSortAsync()
        {
            Debug.Assert(DataGrid is not null);
            await InvokeAsync(() => DataGrid.RemoveSortAsync(Column?.PropertyName));
            MarkAsUnsorted();
            DataGrid.DropContainerHasChanged();
            await DataGrid.ReloadDuringFirstLoadAsync(sortChanged: true);
        }

        internal void AddFilter(MouseEventArgs args)
        {
            Debug.Assert(DataGrid is not null);
            var filterDefinition = Column?.FilterContext.FilterDefinition;

            if (DataGrid.FilterMode == DataGridFilterMode.Simple && filterDefinition != null)
            {
                var filterDefinitionToFocus = DataGrid.FilterDefinitions
                    .FirstOrDefault(x => x.Title == filterDefinition.Title);

                if (filterDefinitionToFocus is null)
                {
                    filterDefinitionToFocus = filterDefinition.Clone();
                    DataGrid.FilterDefinitions.Add(filterDefinitionToFocus);
                }

                DataGrid.SetFiltersMenuPosition(args.PageY, args.PageX);
                DataGrid.OpenFilters(filterDefinitionToFocus.Id);
            }
            else if (DataGrid.FilterMode == DataGridFilterMode.ColumnFilterMenu)
            {
                _filtersMenuPosition = (args.PageY, args.PageX);
                _filtersMenuVisible = true;
                DataGrid.HideColumnsPanelIfVisible();
                DataGrid.DropContainerHasChanged();
            }
        }

        internal void OpenFilters(MouseEventArgs args)
        {
            Debug.Assert(DataGrid is not null);

            if (DataGrid.FilterMode == DataGridFilterMode.Simple)
            {
                var filterDefinitionToFocus = DataGrid.FilterDefinitions
                    .FirstOrDefault(x =>
                        ReferenceEquals(x.Column, Column) ||
                        (Column?.PropertyName is not null && x.Column?.PropertyName == Column.PropertyName));

                DataGrid.SetFiltersMenuPosition(args.PageY, args.PageX);
                DataGrid.OpenFilters(filterDefinitionToFocus?.Id);
            }
            else if (DataGrid.FilterMode == DataGridFilterMode.ColumnFilterMenu)
            {
                _filtersMenuPosition = (args.PageY, args.PageX);
                _filtersMenuVisible = true;
                DataGrid.HideColumnsPanelIfVisible();
                DataGrid.DropContainerHasChanged();
            }
        }

        internal async Task ApplyFilterAsync()
        {
            Debug.Assert(DataGrid is not null);
            if (Column?.FilterContext.FilterDefinition is not null &&
                DataGrid.FilterDefinitions.All(x => x.Id != Column.FilterContext.FilterDefinition.Id))
            {
                DataGrid.FilterDefinitions.Add(Column.FilterContext.FilterDefinition);
            }
            if (DataGrid.HasServerData)
            {
                await DataGrid.ReloadServerData();
            }
            else
            {
                ((IMudStateHasChanged)DataGrid).StateHasChanged();
            }
            await DataGrid.NotifyFilterChangedAsync();
            _filtersMenuVisible = false;
            DataGrid.DropContainerHasChanged();
        }

        internal async Task ApplyFilterAsync(IFilterDefinition<T> filterDefinition)
        {
            Debug.Assert(DataGrid is not null);
            if (DataGrid.FilterDefinitions.All(x => x.Id != filterDefinition.Id))
            {
                DataGrid.FilterDefinitions.Add(filterDefinition);
            }
            if (DataGrid.HasServerData)
            {
                await DataGrid.ReloadServerData();
            }
            else
            {
                ((IMudStateHasChanged)DataGrid).StateHasChanged();
            }
            await DataGrid.NotifyFilterChangedAsync();
            _filtersMenuVisible = false;
            DataGrid.DropContainerHasChanged();
        }

        internal async Task ApplyFiltersAsync(IEnumerable<IFilterDefinition<T>> filterDefinitions)
        {
            Debug.Assert(DataGrid is not null);
            var filterDefinitionsToApply = filterDefinitions.Where(x => DataGrid.FilterDefinitions.All(y => y.Id != x.Id)).ToArray();
            DataGrid.FilterDefinitions.AddRange(filterDefinitionsToApply);
            if (DataGrid.HasServerData)
            {
                await DataGrid.ReloadServerData();
            }
            else
            {
                ((IMudStateHasChanged)DataGrid).StateHasChanged();
            }
            await DataGrid.NotifyFilterChangedAsync();
            _filtersMenuVisible = false;
            DataGrid.DropContainerHasChanged();
        }

        internal async Task ClearFilterAsync()
        {
            Debug.Assert(DataGrid is not null);
            Debug.Assert(Column is not null);
            Debug.Assert(Column.FilterContext.FilterDefinition is not null);
            Column.FilterContext.FilterDefinition.Value = null;
            await DataGrid.RemoveFilterAsync(Column.FilterContext.FilterDefinition.Id);
            if (!DataGrid.HasServerData)
                ((IMudStateHasChanged)DataGrid).StateHasChanged();
            _filtersMenuVisible = false;
            DataGrid.DropContainerHasChanged();
        }

        internal async Task ClearFilterAsync(IFilterDefinition<T> filterDefinition)
        {
            Debug.Assert(DataGrid is not null);
            await DataGrid.RemoveFilterAsync(filterDefinition.Id);
            if (!DataGrid.HasServerData)
                ((IMudStateHasChanged)DataGrid).StateHasChanged();
            _filtersMenuVisible = false;
            DataGrid.DropContainerHasChanged();
        }

        internal async Task ClearFiltersAsync(IEnumerable<IFilterDefinition<T>> filterDefinitions)
        {
            Debug.Assert(DataGrid is not null);
            DataGrid.FilterDefinitions.RemoveAll(x => filterDefinitions.Any(y => y.Id == x.Id));
            if (DataGrid.HasServerData)
            {
                await DataGrid.ReloadServerData();
            }
            else
            {
                ((IMudStateHasChanged)DataGrid).StateHasChanged();
            }
            await DataGrid.NotifyFilterChangedAsync();
            _filtersMenuVisible = false;
            DataGrid.DropContainerHasChanged();
        }

        /// <summary>
        /// Closes the filter UI owned by this header cell.
        /// </summary>
        /// <remarks>
        /// This method closes the column filter popover used by <see cref="DataGridFilterMode.ColumnFilterMenu"/>.
        /// </remarks>
        internal Task CloseFilterAsync()
        {
            _filtersMenuVisible = false;
            StateHasChanged();
            DataGrid.DropContainerHasChanged();
            return Task.CompletedTask;
        }

        private Task OnFilterMenuKeyDownAsync(KeyboardEventArgs args)
        {
            return args.Key == "Escape" ? CloseFilterAsync() : Task.CompletedTask;
        }

        private async Task CheckedChangedAsync(bool value)
        {
            if (DataGrid is not null)
            {
                await DataGrid.SetSelectAllAsync(value);
            }
        }

        internal async Task HideColumnAsync()
        {
            Debug.Assert(DataGrid is not null);
            if (Column is not null)
            {
                await Column.HideAsync();
                ((IMudStateHasChanged)DataGrid).StateHasChanged();
            }
        }

        internal async Task GroupColumnAsync()
        {
            Debug.Assert(DataGrid is not null);
            if (Column is not null)
            {
                await Column.SetGroupingAsync(true);
                await DataGrid.UpdateGroupingOrder(Column, true);
            }
            DataGrid.GroupItems();
            DataGrid.DropContainerHasChanged();
        }

        internal async Task UngroupColumnAsync()
        {
            Debug.Assert(DataGrid is not null);
            if (Column is not null)
            {
                await Column.SetGroupingAsync(false);
                await DataGrid.UpdateGroupingOrder(Column, false);
            }
            DataGrid.GroupItems();
            DataGrid.DropContainerHasChanged();
        }

        private void MarkAsUnsorted()
        {
            SortDirection = SortDirection.None;
        }

        #endregion

        /// <summary>
        /// Releases resources used by this header cell.
        /// </summary>
        public void Dispose()
        {
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Releases resources used by this header cell.
        /// </summary>
        /// <param name="disposing">When <c>true</c>, managed resources should be released.</param>
        protected virtual void Dispose(bool disposing)
        {
            if (!disposing)
            {
                return;
            }

            if (DataGrid is not null)
            {
                ClearResize();
                DataGrid.SortChangedEvent -= OnGridSortChanged;
            }
        }
    }
}
