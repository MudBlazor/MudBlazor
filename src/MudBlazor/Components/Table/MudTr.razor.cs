using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor.Utilities;

namespace MudBlazor
{

    /// <summary>
    /// A row of data within a <see cref="MudTable{T}"/>.
    /// </summary>
    public partial class MudTr : MudComponentBase, IDisposable
    {
        private bool _checked;
        private bool _hasBeenCanceled;
        private bool _hasBeenCommitted;
        private bool _hasBeenClickedFirstTime;
        private RowLink? _link;
        private MudTd? _linkCell;

        protected string Classname => new CssBuilder("mud-table-row")
            .AddClass(Class)
            .AddClass(DisabledClass, Disabled)
            .AddClass("mud-table-row-link", _link is not null)
            .Build();

        protected string ActionsStylename => new StyleBuilder()
            .AddStyle("padding-left", "34px", Expandable)
            .Build();

        /// <summary>
        /// The current state of the <see cref="MudTable{T}"/> containing this data row.
        /// </summary>
        [CascadingParameter]
        public TableContext? Context { get; set; }

        /// <summary>
        /// The content within this data row.
        /// </summary>
        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        /// <summary>
        /// Optional ID for the row, used for programmatic scrolling and focusing.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.Table.Behavior)]
        public string? RowId { get; set; }

        /// <summary>
        /// The data being displayed for this row.
        /// </summary>
        [Parameter]
        public object? Item { get; set; }

        /// <summary>
        /// Displays a checkbox at the start of this row.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.  Managed automatically by the parent <see cref="MudTable{T}"/>.
        /// </remarks>
        [Parameter]
        public bool Checkable { get; set; }

        /// <summary>
        /// Prevents the change of the current selection.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>true</c>.  Requires <see cref="Checkable"/> to be <c>true</c>. Managed automatically by the parent <see cref="MudTable{T}"/>.
        /// </remarks>
        [Parameter]
        public bool SelectionChangeable { get; set; } = true;

        /// <summary>
        /// Allows this row to be edited.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>. Managed automatically by the parent <see cref="MudTable{T}"/>.
        /// </remarks>
        [Parameter]
        public bool Editable { get; set; }

        /// <summary>
        /// Allows this row to expand to display nested content.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>. Managed automatically by the parent <see cref="MudTable{T}"/>.
        /// </remarks>
        [Parameter]
        public bool Expandable { get; set; }

        /// <summary>
        /// Occurs when <see cref="Checked"/> has changed.
        /// </summary>
        [Parameter]
        public EventCallback<bool> CheckedChanged { get; set; }

        /// <summary>
        /// Disables mouse events and sets the color to <c>--mud-palette-text-disabled</c>.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>. Managed automatically by the parent <see cref="MudTable{T}"/>.
        /// </remarks>
        [Parameter]
        public bool Disabled { get; set; }

        /// <summary>
        /// The class to use if <see cref="Disabled"/> is <c>true</c>.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>mud-table-row-disabled</c>
        /// </remarks>
        [Parameter]
        public string DisabledClass { get; set; } = "mud-table-row-disabled";

        /// <summary>
        /// Suppresses the browser's default context menu when a custom <c>@oncontextmenu</c> handler is supplied via <see cref="MudComponentBase.UserAttributes"/>.
        /// </summary>
        protected bool PreventContextMenuDefault => UserAttributes is not null && UserAttributes.ContainsKey("oncontextmenu");

        /// <summary>
        /// The state of the checkbox when <see cref="Checkable"/> is <c>true</c>.
        /// </summary>
        [Parameter]
        public bool Checked
        {
            get => _checked;
            set
            {
                if (value != _checked)
                {
                    _checked = value;
                    CheckedChanged.InvokeAsync(value);
                }
            }
        }

        /// <summary>
        /// A row link: the URL from <see cref="MudTable{T}.RowHref"/> and the target from <see cref="MudTable{T}.RowTarget"/>.
        /// </summary>
        internal readonly record struct RowLink(string Href, string? Target);

        /// <summary>
        /// Works out this row's link for the current render and lets the first cell rendered claim it.
        /// </summary>
        /// <remarks>
        /// No link while the row is disabled or being edited, so it never covers inputs or disabled content.
        /// No link either when a row click already edits or selects the row, so a click never does both and navigates away.
        /// Clearing the claim on every render keeps the link on the leftmost cell when columns are hidden or shown again.
        /// </remarks>
        private void ResolveLink()
        {
            _linkCell = null;
            _link = null;

            var table = Context?.Table;
            if (table is null || Disabled || (table.Editable && ReferenceEquals(table._editingItem, Item)) || RowClickHasAction(table))
            {
                return;
            }

            var href = table.GetRowHref(Item);
            if (!string.IsNullOrWhiteSpace(href))
            {
                _link = new RowLink(href, table.RowLinkTarget);
            }
        }

        // Mirrors the row-click behavior in OnRowClickedAsync and StartEditingItem.
        private bool RowClickHasAction(MudTableBase table) =>
            (Editable && table.EditTrigger == TableEditTrigger.RowClick) ||
            table is { MultiSelection: true, SelectionChangeable: true, SelectOnRowClick: true, Editable: false };

        /// <summary>
        /// Returns the row link when <paramref name="cell"/> is the first cell rendered in this row, so the row renders one link.
        /// </summary>
        internal RowLink? ClaimLink(MudTd cell)
        {
            // Cells of a table nested in this row see this row too, but belong to the other table.
            if (_link is null || !ReferenceEquals(cell.Context, Context))
            {
                return null;
            }

            _linkCell ??= cell;
            return ReferenceEquals(_linkCell, cell) ? _link : null;
        }

        /// <summary>
        /// Occurs when this row is clicked.
        /// </summary>
        /// <param name="args">The mouse coordinates of the click.</param>
        public async Task OnRowClickedAsync(MouseEventArgs args)
        {
            var table = Context?.Table;
            if (table is null)
            {
                return;
            }

            table.SetSelectedItem(Item);
            StartEditingItem(buttonClicked: false);
            if (table is { MultiSelection: true, SelectionChangeable: true, SelectOnRowClick: true, Editable: false })
            {
                Checked = !Checked;
            }

            await table.FireRowClickEventAsync(args, this, Item);
        }

        /// <summary>
        /// Occurs when the pointer enters this row.
        /// </summary>
        /// <param name="args">The coordinates of the pointer.</param>
        public async Task OnRowMouseEnterAsync(PointerEventArgs args)
        {
            var table = Context?.Table;
            if (table is null)
            {
                return;
            }

            await table.FireRowMouseEnterEventAsync(args, this, Item);
        }

        /// <summary>
        /// Occurs when the pointer leaves this row.
        /// </summary>
        /// <param name="args">The coordinates of the pointer.</param>
        public async Task OnRowMouseLeaveAsync(PointerEventArgs args)
        {
            var table = Context?.Table;
            if (table is null)
            {
                return;
            }

            await table.FireRowMouseLeaveEventAsync(args, this, Item);
        }

        private EventCallback<PointerEventArgs> RowMouseEnterEventCallback
        {
            get
            {
                var hasEventHandler = Context?.Table?.HasRowMouseEnterEventHandler ?? false;

                if (hasEventHandler)
                {
                    return EventCallback.Factory.Create<PointerEventArgs>(this, OnRowMouseEnterAsync);
                }

                return default;
            }
        }

        private EventCallback<PointerEventArgs> RowMouseLeaveEventCallback
        {
            get
            {
                var hasEventHandler = Context?.Table?.HasRowMouseLeaveEventHandler ?? false;

                if (hasEventHandler)
                {
                    return EventCallback.Factory.Create<PointerEventArgs>(this, OnRowMouseLeaveAsync);
                }

                return default;
            }
        }

        private void StartEditingItem() => StartEditingItem(buttonClicked: true);

        private void StartEditingItem(bool buttonClicked)
        {
            if (!Editable) return;

            if (Context?.Table?.Editable == true && Context?.Table.Editing == true && Context?.Table.IsEditRowSwitchingBlocked == true) return;

            if ((Context?.Table?.EditTrigger == TableEditTrigger.RowClick && buttonClicked) || (Context?.Table?.EditTrigger == TableEditTrigger.EditButton && !buttonClicked)) return;

            // Manage any previous edited row
            Context?.ManagePreviousEditedRow(this);

            if (!(Context?.Table?.Validator.IsValid ?? true))
                return;

            // Manage edition the first time the row is clicked and if the table is editable
            if (!_hasBeenClickedFirstTime && Editable)
            {
                // Sets hasBeenClickedFirstTime to true
                _hasBeenClickedFirstTime = true;

                // Set to false that the item has been committed
                // Set to false that the item has been canceled
                _hasBeenCanceled = false;
                _hasBeenCommitted = false;

                // Trigger the preview event
                Context?.Table?.OnPreviewEditHandler(Item);

                // Trigger the row edit preview event
                Context?.Table?.RowEditPreview?.Invoke(Item);

                Context?.Table?.SetEditingItem(Item);

                if (Context?.Table is not null)
                {
                    Context.Table.Validator.Model = Item;
                }
            }
        }

        protected override Task OnInitializedAsync()
        {
            Context?.Add(this, Item);
            return base.OnInitializedAsync();
        }

        /// <summary>
        /// Releases resources used by this row.
        /// </summary>
        public void Dispose()
        {
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Releases resources used by this row.
        /// </summary>
        /// <param name="disposing">When <c>true</c>, managed resources should be released.</param>
        protected virtual void Dispose(bool disposing)
        {
            if (!disposing)
            {
                return;
            }

            Context?.Remove(this, Item);
        }

        /// <summary>
        /// Sets <see cref="Checked"/> to the specified value.
        /// </summary>
        /// <param name="checkedState">The new checked state.</param>
        /// <param name="notify">When <c>true</c>, the table's <see cref="MudTable{T}.OnHeaderCheckboxClicked(bool)"/> event occurs.</param>
        public void SetChecked(bool checkedState, bool notify)
        {
            if (_checked != checkedState)
            {
                if (notify)
                {
                    Checked = checkedState;
                }
                else
                {
                    _checked = checkedState;
                    if (Checkable)
                    {
                        InvokeAsync(StateHasChanged);
                    }
                }
            }
        }

        private async Task FinishEdit(MouseEventArgs ev)
        {
            // The button that calls this is only rendered in an editable table.
            var table = Context!.Table!;
            var editFinished = table._editFinished;

            // Gating the commit on the synchronous IsValid alone let an async validator's errors arrive after the check, committing an invalid row.
            // Read Errors directly: the IsValid getter starts a fresh fire-and-forget validation pass, which would clear the errors just gathered.
            var validator = Context?.Table?.Validator;
            if (validator is not null)
            {
                await validator.ValidateAsync();
                if (validator.Errors.Length > 0) return;
            }

            // The edit may have been saved by another click or canceled during validation.
            if (editFinished.Value) return;

            editFinished.Value = true;

            // Set the item value to cancel edit mode, unless another edit has started during validation
            if (ReferenceEquals(table._editFinished, editFinished))
            {
                table.SetEditingItem(null);
            }

            var isEditedAgain = ReferenceEquals(table._editingItem, Item);

            // Trigger the commit event
            Context?.Table?.OnCommitEditHandler(ev, Item);

            // Trigger the row edit commit event
            Context?.Table?.RowEditCommit?.Invoke(Item);

            // The state below belongs to the new edit if this row was opened again during validation.
            if (isEditedAgain) return;

            // Set to true that the item has been committed
            // Set to false that the item has been canceled
            _hasBeenCommitted = true;
            _hasBeenCanceled = false;

            // Set hasBeenClickedFirstTime to false 
            _hasBeenClickedFirstTime = false;
        }

        private void CancelEdit(MouseEventArgs ev)
        {
            // The button that calls this is only rendered in an editable table.
            Context!.Table!._editFinished.Value = true;

            // Set the item value to cancel edit mode
            Context?.Table?.SetEditingItem(null);

            // Trigger the cancel event
            Context?.Table?.OnCancelEditHandler(ev);

            // Trigger the row edit cancel event
            Context?.Table?.RowEditCancel?.Invoke(Item);

            // Set to true that the item has been canceled
            // Set to false that the items has been committed
            _hasBeenCanceled = true;
            _hasBeenCommitted = false;

            // Set hasBeenClickedFirstTime to false 
            _hasBeenClickedFirstTime = false;
        }

        /// <summary>
        /// Resets this row's editing state.
        /// </summary>
        /// <remarks>
        /// Typically occurs when another row has been selected.  Managed automatically by the parent table.
        /// </remarks>
        public void ManagePreviousEdition()
        {
            // Reset the item to its original value if no cancellation and no commit has been done
            if (!_hasBeenCanceled && !_hasBeenCommitted)
            {
                // Set the item value to cancel edit mode
                Context?.Table?.SetEditingItem(null);

                // Force/indicate a refresh on the component to remove the edition mode for the row
                StateHasChanged();

                // Trigger the row edit cancel event
                Context?.Table?.RowEditCancel?.Invoke(Item);
            }

            // Reset the variables
            _hasBeenCanceled = false;
            _hasBeenCommitted = false;
            _hasBeenClickedFirstTime = false;
        }
    }
}
