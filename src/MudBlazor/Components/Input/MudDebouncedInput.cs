using Microsoft.AspNetCore.Components;
using MudBlazor.State;
using MudBlazor.Utilities.Debounce;

namespace MudBlazor
{
    /// <summary>
    /// Base class for MudBlazor inputs that wait for typing to pause before updating their value, such as <see cref="MudTextField{T}"/> and <see cref="MudNumericField{T}"/>.
    /// </summary>
    /// <typeparam name="T">The type of object managed by this input.</typeparam>
    public abstract class MudDebouncedInput<T> : MudBaseInput<T>
    {
        private DebounceDispatcher? _debouncer;
        private DebounceDispatcher? _pendingDebouncer;
        private int _debounceGeneration;

        protected MudDebouncedInput()
        {
            using var registerScope = CreateRegisterScope();
            registerScope.RegisterParameter<double>(nameof(DebounceInterval))
                .WithParameter(() => DebounceInterval)
                .WithComparer(DoubleEpsilonEqualityComparer.Default)
                .WithChangeHandler(OnDebounceIntervalChangedAsync);
        }

        [Inject]
        private TimeProvider TimeProvider { get; set; } = null!;

        /// <summary>
        /// The number of milliseconds to wait before updating the <see cref="MudBaseInput{T}.Text"/> value.
        /// </summary>
        [Parameter, ParameterState(ParameterUsage = ParameterUsageOptions.None)]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public double DebounceInterval { get; set; }

        /// <summary>
        /// Occurs when the <see cref="DebounceInterval"/> has elapsed.
        /// </summary>
        /// <remarks>
        /// The value in <see cref="MudBaseInput{T}.Text"/> is included in this event.
        /// </remarks>
        [Parameter]
        public EventCallback<string> OnDebounceIntervalElapsed { get; set; }

        /// <inheritdoc />
        protected internal override bool EffectiveImmediate => Immediate || DebounceInterval > 0;

        /// <summary>
        /// Indicates whether typed text is still waiting for <see cref="DebounceInterval"/> to elapse before it updates the value.
        /// </summary>
        private protected bool HasPendingUpdate => _pendingDebouncer is not null;

        /// <inheritdoc />
        protected override Task UpdateTextPropertyAsync(bool updateValue)
        {
            // Don't update text if we're debouncing and the value hasn't actually changed.
            // _pendingDebouncer stays set after the timer elapses until OnDebouncedUpdateAsync runs on the component dispatcher (#14077).
            var suppressTextUpdate = !updateValue
                                     && DebounceInterval > 0
                                     && _debouncer is not null
                                     && _pendingDebouncer is not null;

            return suppressTextUpdate
                ? Task.CompletedTask
                : base.UpdateTextPropertyAsync(updateValue);
        }

        /// <inheritdoc />
        protected override async Task UpdateValuePropertyAsync(bool updateText)
        {
            // This method is called when Value property needs to be refreshed from the current Text property, so typically because Text property has changed.
            // We want to debounce only text-input, not a value being set, so the debouncing is only done when updateText==false (because that indicates the
            // change came from a Text setter)
            if (updateText)
            {
                if (_pendingDebouncer is { } pendingDebouncer)
                {
                    _pendingDebouncer = null;
                    _debounceGeneration++;
                    await pendingDebouncer.CancelAsync();
                }

                // we have a change coming not from the Text setter, no debouncing is needed
                await base.UpdateValuePropertyAsync(updateText);
                return;
            }
            // if debounce interval is 0 or no debouncer, we update immediately
            if (DebounceInterval <= 0 || _debouncer is null)
            {
                await base.UpdateValuePropertyAsync(updateText);
                return;
            }

            var generation = ++_debounceGeneration;
            _pendingDebouncer = _debouncer;

            // Debounce the update - use fire-and-forget pattern to match the old Timer implementation.
            _ = _debouncer.DebounceAsync(() => OnDebouncedUpdateAsync(generation));
        }

        /// <inheritdoc />
        protected override async Task ValidateValue()
        {
            if (await SynchronizePendingValueForValidationAsync())
            {
                return;
            }

            await base.ValidateValue();
        }

        /// <inheritdoc />
        protected override void OnInitialized()
        {
            base.OnInitialized();
            // The DebounceInterval change handler only runs for values that arrive through the ParameterView.
            // A value coming from a property initializer or from the constructor of a derived component never
            // does, so seed the debouncer here from the initial value.
            _debouncer ??= CreateDebouncer(DebounceInterval);
        }

        private async Task OnDebounceIntervalChangedAsync(ParameterChangedEventArgs<double> args)
        {
            if (args.Value <= 0)
            {
                // not debounced, dispose debouncer if any
                var hasPendingUpdate = _pendingDebouncer is not null;
                _pendingDebouncer = null;
                _debounceGeneration++;
                _debouncer?.Dispose();
                _debouncer = null;

                if (hasPendingUpdate)
                {
                    await base.UpdateValuePropertyAsync(false);
                }

                return;
            }

            // Create debouncer if we don't have one
            if (_debouncer is null)
            {
                _debouncer = CreateDebouncer(args.Value);
            }
            else
            {
                // Only update interval if it has meaningfully changed
                // Use DoubleEpsilonEqualityComparer to avoid unnecessary updates due to floating-point precision
                if (!DoubleEpsilonEqualityComparer.Default.Equals(args.LastValue, args.Value))
                {
                    await _debouncer.UpdateIntervalAsync(TimeSpan.FromMilliseconds(args.Value));
                }
            }
        }

        private DebounceDispatcher? CreateDebouncer(double intervalMilliseconds) => intervalMilliseconds > 0
            ? new DebounceDispatcher(TimeSpan.FromMilliseconds(intervalMilliseconds), false, TimeProvider)
            : null;

        private async Task<bool> SynchronizePendingValueForValidationAsync()
        {
            if (_pendingDebouncer is not { } pendingDebouncer)
            {
                return false;
            }

            _pendingDebouncer = null;
            _debounceGeneration++;

            var pendingValue = ConvertGet(ReadText);
            var pendingValueChanged = !EqualityComparer<T?>.Default.Equals(ReadValue, pendingValue);

            await pendingDebouncer.CancelAsync();

            if (!pendingValueChanged)
            {
                return false;
            }

            // SetValueAndUpdateTextAsync already triggers FieldChanged and BeginValidateAsync,
            // so the synced validation happens there and this call can stop.
            await SetValueAndUpdateTextAsync(pendingValue, updateText: false);
            return true;
        }

        private Task OnDebouncedUpdateAsync(int generation)
        {
            return InvokeAsync(async () =>
            {
                if (generation != _debounceGeneration)
                {
                    return;
                }

                _pendingDebouncer = null;
                await base.UpdateValuePropertyAsync(false);
                await OnDebounceIntervalElapsed.InvokeAsync(ReadText);
            });
        }

        /// <inheritdoc />
        protected override async ValueTask DisposeAsyncCore()
        {
            await base.DisposeAsyncCore();
            _pendingDebouncer = null;
            _debounceGeneration++;
            _debouncer?.Dispose();
            _debouncer = null;
        }
    }
}
