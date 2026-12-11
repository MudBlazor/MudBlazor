using System.Globalization;
using System.Numerics;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor.State;
using MudBlazor.Utilities;

namespace MudBlazor
{
    /// <summary>
    /// Allows users to select a value within a specified range. Sliders should present the full range of available values and the value should take effect immediately.
    /// </summary>
    /// <typeparam name="T">The type of the value the slider represents.</typeparam>
    public partial class MudSlider<T> : MudComponentBase where T : struct, INumber<T>
    {
        private int _tickMarkCount = 0;
        private bool _nullableValueResetToDefault = false;
        private bool _dragging = false;
        private bool _dragReleased = false;
        private long _dragPointerId;
        private T? _pendingValue;
        private T? _committedInputValue;
        private T _dragOriginValue;
        private Task _gestureQueue = Task.CompletedTask;
        private readonly ParameterState<T> _valueState;
        private readonly ParameterState<T?> _nullableValueState;
        private readonly string _labelId = Identifier.Create("slider-label");
        private bool _pressed;

        public MudSlider()
        {
            using var registerScope = CreateRegisterScope();
            _valueState = registerScope.RegisterParameter<T>(nameof(Value))
                .WithParameter(() => Value)
                .WithEventCallback(() => ValueChanged)
                .WithChangeHandler(OnValueParameterChangedAsync);
            _nullableValueState = registerScope.RegisterParameter<T?>(nameof(NullableValue))
                .WithParameter(() => NullableValue)
                .WithEventCallback(() => NullableValueChanged)
                .WithChangeHandler(OnNullableValueParameterChangedAsync);
        }

        private string? AriaLabelledBy =>
            ChildContent is null || UserAttributes.ContainsKey("aria-label") || UserAttributes.ContainsKey("aria-labelledby")
                ? null
                : _labelId;

        protected string Classname =>
            new CssBuilder("mud-slider")
                .AddClass($"mud-slider-{Size.ToStringFast(true)}")
                .AddClass($"mud-slider-{Color.ToStringFast(true)}")
                .AddClass("mud-slider-vertical", Vertical)
                .AddClass("mud-slider-pressed", _pressed)
                .AddClass(Class)
                .Build();

        /// <summary>
        /// The minimum allowed value.
        /// </summary>
        /// <remarks>
        /// Defauls to <c>0</c>.  Must be less than <see cref="Max"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Slider.Validation)]
        public T Min { get; set; } = T.Zero;

        /// <summary>
        /// The maximum allowed value.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>100</c>.  Must be greater than <see cref="Min"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Slider.Validation)]
        public T Max { get; set; } = T.CreateTruncating(100);

        /// <summary>
        /// How much the value changes on each move.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>1</c>.  
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Slider.Validation)]
        public T Step { get; set; } = T.One;

        /// <summary>
        /// Prevents the user from interacting with this slider.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Slider.Behavior)]
        public bool Disabled { get; set; } = false;

        /// <summary>
        /// The option content rendered above the slider.
        /// </summary>
        /// <remarks>
        /// Typically used for displaying text.   When the slider is vertical, content is displayed to the left of the slider.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Slider.Behavior)]
        public RenderFragment? ChildContent { get; set; }

        /// <summary>
        /// Occurs when <see cref="Value"/> has changed.
        /// </summary>
        [Parameter]
        public EventCallback<T> ValueChanged { get; set; }

        /// <summary>
        /// Occurs when <see cref="NullableValue" /> has changed.
        /// </summary>
        [Parameter]
        public EventCallback<T?> NullableValueChanged { get; set; }

        /// <summary>
        /// The value of this slider.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>0</c>.  When this value changes, <see cref="ValueChanged"/> occurs.
        /// </remarks>
        [Parameter, ParameterState]
        [Category(CategoryTypes.Slider.Data)]
        public T Value { get; set; } = T.Zero;

        /// <summary>
        /// The nullable value of this slider.
        /// </summary>
        /// <remarks>
        /// When this value changes, <see cref="NullableValueChanged"/> occurs.
        /// </remarks>
        [Parameter, ParameterState]
        [Category(CategoryTypes.Slider.Data)]
        public T? NullableValue { get; set; } = default;

        /// <summary>
        /// The color of this slider.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Color.Primary"/>.  <c>Primary</c>, <c>Secondary</c> and <c>Tertiary</c> colors are supported.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Slider.Appearance)]
        public Color Color { get; set; } = Color.Primary;

        /// <summary>
        /// Controls when the value is updated.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>true</c>.<br />
        /// When <c>true</c>, dragging the slider changes <see cref="Value"/> (or <see cref="NullableValue"/>) immediately.<br />
        /// When <c>false</c>, <see cref="Value"/> (or <see cref="NullableValue"/>) changes when releasing the handle.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Slider.Behavior)]
        public bool Immediate { get; set; } = true;

        /// <summary>
        /// Displays this slider vertically.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.  When <c>true</c>, the slider is displayed like a horizontal slider, but rotated 90° counterclockwise.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Slider.Appearance)]
        public bool Vertical { get; set; } = false;

        /// <summary>
        /// Displays tick marks along the track.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Slider.Appearance)]
        public bool TickMarks { get; set; } = false;

        /// <summary>
        /// The tick mark labels for each step.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>.  Only applies when <see cref="TickMarks"/> is <c>true</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Slider.Appearance)]
        public string[]? TickMarkLabels { get; set; }

        /// <summary>
        /// The size of this slider.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Size.Small"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Slider.Appearance)]
        public Size Size { get; set; } = Size.Small;

        /// <summary>
        /// The display variant to use.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Variant.Text"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Button.Appearance)]
        public Variant Variant { get; set; } = Variant.Text;

        /// <summary>
        /// Displays the value over the slider thumb.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Button.Appearance)]
        public bool ValueLabel { get; set; }

        /// <summary>
        /// The culture used to format the value label.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="CultureInfo.InvariantCulture"/>.  Only applied when <see cref="ValueLabel"/> is <c>true</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Button.Appearance)]
        public CultureInfo Culture { get; set; } = CultureInfo.InvariantCulture;

        /// <summary>
        /// The format of the value label.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>.  
        /// Only applies when <see cref="ValueLabelContent"/> is not set.<br />
        /// See: <see href="https://learn.microsoft.com/dotnet/standard/base-types/standard-numeric-format-strings">Standard Numeric Format Strings</see>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Button.Appearance)]
        public string? ValueLabelFormat { get; set; }

        /// <summary>
        /// The custom content for value labels.
        /// </summary>
        /// <remarks>
        /// Use the supplied context to access the current value.<br />
        /// Only applies when <see cref="ValueLabel"/> is <c>true</c> and <see cref="ValueLabelFormat"/> is not set.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Button.Appearance)]
        public RenderFragment<SliderContext<T>>? ValueLabelContent { get; set; }

        /// <summary>
        /// Occurs when interaction with the slider starts.
        /// </summary>
        /// <remarks>
        /// Only a primary button press starts an interaction, and other pointers are ignored until it ends.
        /// Interaction callbacks and value changes run in the order of the browser events that cause them, so a slow handler delays the ones after it.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Slider.Behavior)]
        public EventCallback OnDragStart { get; set; }

        /// <summary>
        /// Occurs when interaction with the slider ends.
        /// </summary>
        /// <remarks>
        /// When <see cref="Immediate"/> is <c>false</c> and the released value differs from <see cref="Value"/>, occurs after <see cref="ValueChanged"/> completes.
        /// A new interaction that starts before then begins after this occurs.
        /// A change event that repeats the value already applied from input does not replace a value written by this callback.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Slider.Behavior)]
        public EventCallback OnDragEnd { get; set; }

        /// <inheritdoc />
        protected override void OnParametersSet()
        {
            if (TickMarks)
            {
                var min = Num.ToDecimal(Min);
                var max = Num.ToDecimal(Max);
                var step = Num.ToDecimal(Step);

                _tickMarkCount = 1 + (int)((max - min) / step);
            }
            base.OnParametersSet();
        }

        /// <inheritdoc />
        protected override async Task OnParametersSetAsync()
        {
            // Disabling the input ends the drag after any commit already in progress.
            if (Disabled && _dragging)
            {
                await EnqueueGestureStepAsync(EndDisabledDragAsync);
            }

            await base.OnParametersSetAsync();
        }

        private double CalculatePosition()
        {
            var min = Convert.ToDouble(Min);
            var max = Convert.ToDouble(Max);
            var value = Convert.ToDouble(_valueState.Value);
            var result = 100.0 * (value - min) / (max - min);

            result = Math.Min(Math.Max(0, result), 100);

            return Math.Round(result, 2);
        }

        private string GetValueText => _valueState.Value.ToString(null, CultureInfo.InvariantCulture);

        // The value label is shown through :active, which doesn't match while a range input is dragged by touch.
        // A mouse press is skipped because :active already covers it and its release can land outside the input.
        private void OnPointerDown(PointerEventArgs args)
        {
            if (args.PointerType != "mouse")
            {
                SetPressed(true);
            }
        }

        private void OnPointerRelease() => SetPressed(false);

        private void SetPressed(bool pressed)
        {
            if (_pressed == pressed)
            {
                return;
            }

            _pressed = pressed;
            StateHasChanged();
        }

        // Blazor names MudSlider<T> only as a type argument, so Mono full AOT on iOS runs it as shared generic code, which can't call T.TryParse.
        // A range input's value is a JavaScript number, so a double holds anything the browser sends.
        // Other types try a decimal first, which keeps every digit of a long, ulong or decimal where a double keeps about 15.
        // Go back to T.TryParse once Mono fixes this (https://github.com/dotnet/runtime/issues/137120) or every supported .NET runs iOS on CoreCLR, as .NET 11 does.
        private static bool TryParseValueText(string? text, out T result)
        {
            var isFloatingPoint = typeof(T) == typeof(double) || typeof(T) == typeof(float) || typeof(T) == typeof(Half);
            if (!isFloatingPoint && decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var exact))
            {
                result = T.CreateSaturating(exact);
                return true;
            }

            if (double.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var number))
            {
                result = T.CreateSaturating(number);
                return true;
            }

            result = T.Zero;
            return false;
        }

        // Each pointer, input, change and disable step runs after the previous one completes, including an awaited ValueChanged or drag callback.
        // An event that arrives during a slow step then applies after it, so a drag can't end before its commit or change value before it starts.
        private Task EnqueueGestureStepAsync(Func<Task> step)
        {
            _gestureQueue = RunAfterAsync(_gestureQueue, step);
            return _gestureQueue;
        }

        private static async Task RunAfterAsync(Task previous, Func<Task> step)
        {
            // A failed step already reported its exception to its own event, so the steps after it still run.
            await previous.ConfigureAwait(ConfigureAwaitOptions.ContinueOnCapturedContext | ConfigureAwaitOptions.SuppressThrowing);
            await step();
        }

        private Task SetValueTextAsync(string? text)
        {
            return TryParseValueText(text, out var value) ? EnqueueGestureStepAsync(() => CommitChangeAsync(value)) : Task.CompletedTask;
        }

        private async Task CommitChangeAsync(T value)
        {
            // The browser fires change after the input that already committed this same value.
            // Applying it again would undo a value written by a slow OnDragEnd.
            if (_committedInputValue is { } committed && committed.Equals(value))
            {
                _committedInputValue = null;
                return;
            }

            _committedInputValue = null;
            await CommitValueAsync(value);

            // A released deferred drag waits for this commit, so it ends only after ValueChanged completes.
            if (_dragReleased)
            {
                await EndDragAsync();
            }
        }

        private async Task CommitValueAsync(T value)
        {
            _pendingValue = null;
            await _valueState.SetValueAsync(value);
            await _nullableValueState.SetValueAsync(value);
        }

        private async Task EndDisabledDragAsync()
        {
            if (!_dragging)
            {
                return;
            }

            // The browser can still deliver the pending change after disabling, so commit it first and let the late change find the same value.
            if (_pendingValue is { } pending)
            {
                await CommitValueAsync(pending);
            }

            await EndDragAsync();
        }

        // Immediate input commits and renders like a binding.
        // Deferred input only records the value the browser will commit, without publishing or rendering it.
        // Both read the value when the event arrives and apply it in event order.
        private EventCallback<ChangeEventArgs> InputHandler => Immediate
            ? EventCallback.Factory.Create<ChangeEventArgs>(this, OnImmediateInputAsync)
            : EventCallback.Factory.Create<ChangeEventArgs>(this, this.AsNonRenderingEventHandler<ChangeEventArgs>(OnDeferredInputAsync));

        private Task OnImmediateInputAsync(ChangeEventArgs args)
        {
            return TryParseValueText(Convert.ToString(args.Value, CultureInfo.InvariantCulture), out var value)
                ? EnqueueGestureStepAsync(() => CommitImmediateInputAsync(value))
                : Task.CompletedTask;
        }

        private async Task CommitImmediateInputAsync(T value)
        {
            _committedInputValue = value;
            await CommitValueAsync(value);
        }

        private Task OnDeferredInputAsync(ChangeEventArgs args)
        {
            if (!TryParseValueText(Convert.ToString(args.Value, CultureInfo.InvariantCulture), out var value))
            {
                return Task.CompletedTask;
            }

            return EnqueueGestureStepAsync(() =>
            {
                // A deferred change must still commit, even when it matches an earlier immediate input.
                _committedInputValue = null;
                _pendingValue = value;
                return Task.CompletedTask;
            });
        }

        private Task OnValueParameterChangedAsync(ParameterChangedEventArgs<T> arg)
        {
            if (_nullableValueResetToDefault)
            {
                _nullableValueResetToDefault = false;

                return Task.CompletedTask;
            }

            return _nullableValueState.SetValueAsync(arg.Value);
        }

        private Task OnNullableValueParameterChangedAsync(ParameterChangedEventArgs<T?> arg)
        {
            if (arg.Value is null)
            {
                // if Value and NullableValue will be two-way bind at same time they will sync each other.
                // When attempting to reset NullableValue back to null, Value to zero,
                // and subsequently, Value will update NullableValue to zero.
                // This check prevents this.
                _nullableValueResetToDefault = true;
            }

            return _valueState.SetValueAsync(arg.Value.GetValueOrDefault(T.Zero));
        }

        private Task OnPointerDownAsync(PointerEventArgs args)
        {
            OnPointerDown(args);
            return EnqueueGestureStepAsync(() => StartDragAsync(args));
        }

        private Task OnPointerUpAsync(PointerEventArgs args)
        {
            OnPointerRelease();
            return EnqueueGestureStepAsync(() => ReleaseDragAsync(args));
        }

        private Task OnPointerCancelAsync(PointerEventArgs args)
        {
            OnPointerRelease();
            return EnqueueGestureStepAsync(() => CancelDragAsync(args));
        }

        private async Task StartDragAsync(PointerEventArgs args)
        {
            // Only the primary button moves the thumb; a right click opens the context menu instead.
            if (Disabled || args.Button != 0)
            {
                return;
            }

            if (_dragging)
            {
                // Another pointer can't take over a drag that is still pressed.
                if (!_dragReleased)
                {
                    return;
                }

                // Every earlier step has completed, so the change that would end the released drag hasn't arrived.
                await EndDragAsync();
            }

            // Resolve the shown thumb before any drag state changes, so a range that cannot be aligned cannot leave a drag open.
            var origin = AlignedRangeValue(_valueState.Value);
            _dragging = true;
            _dragReleased = false;
            _dragPointerId = args.PointerId;
            _pendingValue = null;
            _dragOriginValue = origin;
            await OnDragStart.InvokeAsync();
        }

        private Task ReleaseDragAsync(PointerEventArgs args)
        {
            if (!_dragging || _dragReleased || args.PointerId != _dragPointerId)
            {
                return Task.CompletedTask;
            }

            // The browser fires change only when the thumb differs from the value it showed when the gesture started.
            // That shown value is the aligned range value, not a later parent update and not an out-of-range Value.
            // Waiting for any other difference leaves the drag stuck, because no change event follows a return to that thumb.
            if (_pendingValue is { } pending && pending != _dragOriginValue)
            {
                _dragReleased = true;
                return Task.CompletedTask;
            }

            return EndDragAsync();
        }

        // A range input shows the closest step inside min and max, and a tie takes the larger step.
        // A non-positive step is invalid on a range input, so the browser's default step of 1 is used.
        // A positive step that decimal cannot represent is aligned in double instead, because treating it as 1 moves the thumb.
        // A range that cannot be aligned keeps Value, because failing the arithmetic must not cancel the press.
        private T AlignedRangeValue(T value)
        {
            if (TryAlignDecimal(value, out var aligned) || TryAlignDouble(value, out aligned))
            {
                return aligned;
            }

            return value;
        }

        private bool TryAlignDecimal(T value, out T aligned)
        {
            aligned = default;
            try
            {
                var step = Num.ToDecimal(Step);
                // Decimal turns a tiny positive step into zero. That is not the invalid-step default of 1.
                if (Step > T.Zero && step <= 0)
                {
                    return false;
                }

                if (!TryClosestStep(Num.ToDecimal(value), Num.ToDecimal(Min), Num.ToDecimal(Max), step, out var chosen))
                {
                    return false;
                }

                aligned = T.CreateSaturating(chosen);
                return true;
            }
            catch (OverflowException)
            {
                return false;
            }
        }

        private bool TryAlignDouble(T value, out T aligned)
        {
            aligned = default;
            try
            {
                if (!TryClosestStep(Convert.ToDouble(value), Convert.ToDouble(Min), Convert.ToDouble(Max), Convert.ToDouble(Step), out var chosen))
                {
                    return false;
                }

                aligned = T.CreateSaturating(chosen);
                return true;
            }
            catch (OverflowException)
            {
                return false;
            }
        }

        private static bool TryClosestStep(decimal number, decimal min, decimal max, decimal step, out decimal chosen)
        {
            chosen = number;
            if (step <= 0)
            {
                step = 1;
            }

            if (max < min)
            {
                return false;
            }

            var stepsFromMin = (number - min) / step;
            var lower = min + decimal.Floor(stepsFromMin) * step;
            var upper = min + decimal.Ceiling(stepsFromMin) * step;
            var lastInsideMax = min + decimal.Floor((max - min) / step) * step;
            chosen = ClosestStep(number, min, max, lower, upper, lastInsideMax);
            return true;
        }

        private static bool TryClosestStep(double number, double min, double max, double step, out double chosen)
        {
            chosen = number;
            if (!double.IsFinite(number) || !double.IsFinite(min) || !double.IsFinite(max) || !double.IsFinite(step) || max < min)
            {
                return false;
            }

            if (step <= 0)
            {
                step = 1;
            }

            var stepsFromMin = (number - min) / step;
            if (!double.IsFinite(stepsFromMin))
            {
                return false;
            }

            var lower = min + Math.Floor(stepsFromMin) * step;
            var upper = min + Math.Ceiling(stepsFromMin) * step;
            var lastInsideMax = min + Math.Floor((max - min) / step) * step;
            if (!double.IsFinite(lower) || !double.IsFinite(upper) || !double.IsFinite(lastInsideMax))
            {
                return false;
            }

            chosen = ClosestStep(number, min, max, lower, upper, lastInsideMax);
            return double.IsFinite(chosen);
        }

        private static TNumber ClosestStep<TNumber>(TNumber number, TNumber min, TNumber max, TNumber lower, TNumber upper, TNumber lastInsideMax)
            where TNumber : INumber<TNumber>
        {
            if (lower < min)
            {
                lower = min;
            }

            if (lower > max)
            {
                lower = lastInsideMax;
            }

            if (upper < min)
            {
                upper = min;
            }

            if (upper > max)
            {
                upper = lastInsideMax;
            }

            var lowerDistance = number >= lower ? number - lower : lower - number;
            var upperDistance = upper >= number ? upper - number : number - upper;
            return upperDistance < lowerDistance ? upper : lowerDistance < upperDistance ? lower : upper;
        }

        private Task CancelDragAsync(PointerEventArgs args)
        {
            // A cancelled drag keeps the committed value.
            return _dragging && args.PointerId == _dragPointerId ? EndDragAsync() : Task.CompletedTask;
        }

        private async Task EndDragAsync()
        {
            if (!_dragging)
            {
                return;
            }

            _dragging = false;
            _dragReleased = false;
            _pendingValue = null;
            await OnDragEnd.InvokeAsync();
        }

        private string Width => CalculatePosition().ToString(CultureInfo.InvariantCulture);

        private string ValueLabelPositionStyle => RightToLeft ? $"right:{Width}%;" : $"left:{Width}%;";

        /// <summary>
        /// Displays content in right-to-left order.
        /// </summary>
        [CascadingParameter(Name = "RightToLeft")]
        public bool RightToLeft { get; set; }
    }
}
