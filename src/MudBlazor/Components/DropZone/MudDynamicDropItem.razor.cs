// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using MudBlazor.Utilities;

namespace MudBlazor;

/// <summary>
/// Wraps a single item inside a <see cref="MudDropZone{T}"/> so it can be dragged and dropped between zones using mouse or touch gestures.
/// </summary>
/// <typeparam name="T">The type of the data item this element carries.</typeparam>
/// <seealso cref="MudDropContainer{T}"/>
/// <seealso cref="MudDropZone{T}"/>
public partial class MudDynamicDropItem<T> : MudComponentBase where T : notnull
{
    private bool _dragOperationIsInProgress = false;
    private readonly string _id = Identifier.Create();

    // The id actually rendered on the item div: a consumer-supplied id (splatted after the explicit id, so it wins)
    // overrides _id. The mudDragAndDrop touch helpers do document.getElementById on this value (and compare it to
    // sibling element ids), so they must target the rendered id or drag movement throws / mis-targets the item.
    private string ResolvedElementId => GetEffectiveElementId(_id);
    private double _onTouchStartX;
    private double _onTouchStartY;
    private double _onTouchLastX;
    private double _onTouchLastY;
    private bool _touchMoved;
    private int _dragHandleCount = 0;

    [Inject] private IJSRuntime JsRuntime { get; set; } = null!;

    [CascadingParameter]
    protected MudDropContainer<T>? Container { get; set; }

    /// <summary>
    /// The zone identifier of the corresponding drop zone
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.DropZone.Behavior)]
    public string? ZoneIdentifier { get; set; }

    /// <summary>
    /// the data item that is represented by this item
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.DropZone.Behavior)]
    public T? Item { get; set; }

    /// <summary>
    /// Child content of component
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.DropZone.Appearance)]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// An additional class that is applied to this element when a drag operation is in progress
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.DropZone.DraggingClass)]
    public string? DraggingClass { get; set; }

    /// <summary>
    /// An event callback set fires, when a drag operation has been started
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.DropZone.Behavior)]
    public EventCallback<T> OnDragStarted { get; set; }

    /// <summary>
    /// An event callback set fires, when a drag operation has been ended. This included also a canceled transaction
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.DropZone.Behavior)]
    public EventCallback<T> OnDragEnded { get; set; }

    /// <summary>
    /// When true, the item can't be dragged. defaults to false
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.DropZone.Disabled)]
    public bool Disabled { get; set; } = false;

    /// <summary>
    /// The class that is applied when disabled <see cref="Disabled"/> is set to true
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.DropZone.Disabled)]
    public string? DisabledClass { get; set; }

    /// <summary>
    /// The index of this item within its drop zone.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.DropZone.Sorting)]
    public int Index { get; set; } = -1;

    /// <summary>
    /// Hides this item's content.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.DropZone.Sorting)]
    public bool HideContent { get; set; }

    /// <summary>
    /// At least one <see cref="MudDragHandle{T}"/> is registered for this item.
    /// When <c>true</c>, the item is not directly draggable and drag starts from a handle.
    /// </summary>
    public bool HasDragHandle => _dragHandleCount > 0;

    /// <summary>
    /// Returns <c>true</c> when the outer div should carry <c>draggable="true"</c>.
    /// This is suppressed when a <see cref="MudDragHandle{T}"/> is present so that only
    /// the handle element initiates the browser drag gesture.
    /// </summary>
    private bool IsEffectivelyDraggable => !Disabled && !HasDragHandle;

    #region Drag-handle registration

    /// <summary>
    /// Increments the handle reference count and, once at least one handle exists,
    /// suppresses the default full-item draggable behavior.
    /// </summary>
    internal void RegisterDragHandle()
    {
        _dragHandleCount++;
        // Re-render so the draggable attribute reflects the new state.
        StateHasChanged();
    }

    /// <summary>
    /// Decrements the handle reference count and restores full-item draggable behavior
    /// when no handles remain.
    /// </summary>
    internal void UnregisterDragHandle()
    {
        if (_dragHandleCount > 0)
        {
            _dragHandleCount--;
            StateHasChanged();
        }
    }

    #endregion

    #region Event handling and callbacks

    private Task OnTouchStart(TouchEventArgs e) => IsEffectivelyDraggable ? TouchStartedAsync(e) : Task.CompletedTask;
    private Task OnTouchMove(TouchEventArgs e) => IsEffectivelyDraggable ? TouchMovedAsync(e) : Task.CompletedTask;
    private Task OnTouchEnd(TouchEventArgs e) => IsEffectivelyDraggable ? TouchEndedAsync(e) : Task.CompletedTask;

    internal async Task DragStartedAsync()
    {
        if (Container is null)
        {
            return;
        }

        _dragOperationIsInProgress = true;
        Container.StartTransaction(Item, ZoneIdentifier ?? string.Empty, Index, OnDroppedSucceeded, OnDroppedCanceled);
        await OnDragStarted.InvokeAsync();
    }

    internal Task TouchStartedAsync(TouchEventArgs e)
    {
        if (Index == -1) return Task.CompletedTask; //the -1 item shouldn't be ever moved.
        if (Disabled) return Task.CompletedTask; //disabled items shouldn't be moved.

        _onTouchStartX = e.ChangedTouches[0].ClientX;
        _onTouchStartY = e.ChangedTouches[0].ClientY;
        _onTouchLastX = _onTouchStartX;
        _onTouchLastY = _onTouchStartY;
        _touchMoved = false;

        return Task.CompletedTask;
    }

    private async Task StartTouchDragAsync()
    {
        if (Container is null)
        {
            return;
        }

        _dragOperationIsInProgress = true;
        await JsRuntime.InvokeVoidAsyncWithErrorHandling("mudDragAndDrop.makeDropZonesNotRelative");
        Container.StartTransaction(Item, ZoneIdentifier ?? string.Empty, Index, OnDroppedSucceeded,
            OnDroppedCanceled);
        await OnDragStarted.InvokeAsync();
    }

    private async Task OnDroppedSucceeded()
    {
        _dragOperationIsInProgress = false;
        await JsRuntime.InvokeVoidAsyncWithErrorHandling("mudDragAndDrop.resetItem", ResolvedElementId);
        await OnDragEnded.InvokeAsync(Item);
        StateHasChanged();
    }

    private async Task OnDroppedCanceled()
    {
        _dragOperationIsInProgress = false;
        await JsRuntime.InvokeVoidAsyncWithErrorHandling("mudDragAndDrop.resetItem", ResolvedElementId);
        await OnDragEnded.InvokeAsync(Item);
        StateHasChanged();
    }

    internal async Task DragEndedAsync()
    {
        if (_dragOperationIsInProgress)
        {
            _dragOperationIsInProgress = false;
            if (Container is not null)
            {
                await Container.CancelTransaction();
            }
        }
        else
        {
            await OnDragEnded.InvokeAsync(Item);
        }
    }

    internal async Task TouchMovedAsync(TouchEventArgs e)
    {
        if (Index == -1 || Disabled) return;

        // A finger can shift a few pixels during a tap, so the drag starts once it moves further.
        var startsDrag = !_touchMoved;
        if (startsDrag && Math.Abs(e.ChangedTouches[0].ClientX - _onTouchStartX) < 5 && Math.Abs(e.ChangedTouches[0].ClientY - _onTouchStartY) < 5) return;

        _touchMoved = true;

        //Calculate change from last Move event
        var x = e.ChangedTouches[0].ClientX - _onTouchLastX;
        var y = e.ChangedTouches[0].ClientY - _onTouchLastY;

        _onTouchLastX = e.ChangedTouches[0].ClientX;
        _onTouchLastY = e.ChangedTouches[0].ClientY;

        // This is awaited last, so a slow OnDragStarted handler doesn't hold back the move.
        var dragStart = startsDrag ? StartTouchDragAsync() : Task.CompletedTask;

        //Send to JS to move DOM element
        await JsRuntime.InvokeVoidAsyncWithErrorHandling("mudDragAndDrop.moveItemByDifference", ResolvedElementId, x, y);

        if (Container is not null && Container.TransactionInProgress())
        {
            var (_, dropIndexOnPositionString) = await JsRuntime.InvokeAsyncWithErrorHandling<string>("mudDragAndDrop.getDropIndexOnPosition", _onTouchLastX, _onTouchLastY, ResolvedElementId);
            if (int.TryParse(dropIndexOnPositionString, out var dropIndex))
            {
                Container.UpdateTransactionIndex(dropIndex);
            }
        }

        await dragStart;
    }

    internal async Task TouchEndedAsync(TouchEventArgs e)
    {
        if (Index == -1 || Disabled)
        {
            return;
        }

        if (_dragOperationIsInProgress)
        {
            _onTouchLastX = e.ChangedTouches[0].ClientX;
            _onTouchLastY = e.ChangedTouches[0].ClientY;
            // A tap after an interrupted drag only cancels that drag.
            // This is read before the lookup, because the next touch can reset it in the meantime.
            var touchMoved = _touchMoved;
            // A failed lookup leaves no zone to drop on, so the empty identifier cancels the transaction below.
            var (_, dropZoneIdentifier) =
                await JsRuntime.InvokeAsyncWithErrorHandling(string.Empty, "mudDragAndDrop.getDropZoneIdentifierOnPosition", _onTouchLastX,
                    _onTouchLastY);

            var (_, isValidZone) = ItemCanBeDropped(dropZoneIdentifier);
            if (touchMoved && isValidZone)
            {
                Container?.UpdateTransactionZone(dropZoneIdentifier);
                var dropZone = Container?.GetDropZone(dropZoneIdentifier);
                if (dropZone is not null)
                {
                    await dropZone.HandleDrop();
                }
            }
            else
            {
                _dragOperationIsInProgress = false;
                if (Container is not null)
                {
                    await Container.CancelTransaction();
                }

                StateHasChanged();
            }
        }
    }

    /// <summary>
    /// This allows us to know if an item can be dropped on a given drop zone.
    /// </summary>
    /// <param name="identifier"></param>
    /// <returns></returns>
    private (T?, bool) ItemCanBeDropped(string identifier)
    {
        var dropZone = Container?.GetDropZone(identifier);
        if (dropZone is null || Container is null || !Container.TransactionInProgress())
        {
            return (default, false);
        }

        var item = Container.GetTransactionItem();

        var result = true;
        if (dropZone.CanDrop is not null)
        {
            if (item is not null)
            {
                result = dropZone.CanDrop(item);
            }
        }
        else if (Container.CanDrop is not null)
        {
            if (item is not null)
            {
                result = Container.CanDrop(item, identifier);
            }
        }

        return (item, result);
    }

    private void HandleDragEnter()
    {
        if (Container is not null && Container.TransactionInProgress())
        {
            Container.UpdateTransactionIndex(Index);
        }
    }

    private void HandleDragLeave()
    {
    }

    #endregion

    protected string Classname =>
        new CssBuilder("mud-drop-item")
            .AddClass("mud-drop-item-draggable", IsEffectivelyDraggable)
            .AddClass(DraggingClass, _dragOperationIsInProgress)
            .AddClass(DisabledClass, Disabled)
            .AddClass(Class)
            .Build();

    protected string Stylename =>
        new StyleBuilder()
            .AddStyle("transform", "translate3d(0px, 0px, 0px)")
            .AddStyle(Style)
            .Build();
}
