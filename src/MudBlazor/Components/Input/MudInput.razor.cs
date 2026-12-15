using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using MudBlazor.Utilities;

namespace MudBlazor
{
    /// <summary>
    /// Renders the underlying HTML input element used by text-based components such as <see cref="MudTextField{T}"/> and <see cref="MudNumericField{T}"/>.
    /// </summary>
    /// <typeparam name="T">The type of object managed by this input.</typeparam>
    /// <seealso cref="MudBaseInput{T}" />
    /// <seealso cref="MudInputControl" />
    /// <seealso cref="MudRangeInput{T}" />
    /// <seealso cref="MudTextField{T}" />
    public partial class MudInput<T> : MudBaseInput<T>
    {
        private string? _internalText;
        private string? _oldText = null;
        private bool _shouldInitSizing;
        private bool _shouldUpdateSizingParams;
        private bool _shouldAdjustSizingAfterRender;
        private bool _disposed;
        private bool _isClearing;
        private bool _clearButtonPressed;
        private ElementReference _elementReference1;
        private readonly Lazy<DotNetObjectReference<MudInput<T>>> _dotNetReferenceLazy;

        [DynamicDependency(nameof(CallOnBlurredAsync))]
        public MudInput()
        {
            _dotNetReferenceLazy = new Lazy<DotNetObjectReference<MudInput<T>>>(DotNetObjectReference.Create(this));
        }

        protected string Classname =>
            new CssBuilder(
                    MudInputCssHelper.GetClassname(this,
                        () => HasNativeHtmlPlaceholder() ||
                              !string.IsNullOrEmpty(ReadText) ||
                              Adornment == Adornment.Start ||
                              !string.IsNullOrWhiteSpace(Placeholder) ||
                              ShrinkLabel))
                .AddClass($"mud-input-sizing-{Sizing.ToStringFast(true)}")
                .AddClass("mud-input-full-width", FullWidth)
                .Build();

        protected string InputClassname => MudInputCssHelper.GetInputClassname(this);

        protected string AdornmentClassname => MudInputCssHelper.GetAdornmentClassname(this);

        protected string ClearButtonClassname =>
            new CssBuilder("mud-input-clear-button")
                .AddClass("me-n1", Adornment == Adornment.End && !HideSpinButtons)
                .AddClass("mud-icon-button-edge-end", Adornment == Adornment.End && HideSpinButtons)
                .AddClass("me-6", Adornment != Adornment.End && !HideSpinButtons)
                .AddClass("mud-icon-button-edge-margin-end", Adornment != Adornment.End && HideSpinButtons)
                .AddClass("mud-no-activator")
                .Build();

        protected internal override InputType GetInputType() => InputType;

        protected string InputTypeString => InputType.ToStringFast(true);

        internal bool IsClearing
        {
            get => _isClearing || _clearButtonPressed;
            set => _isClearing = value;
        }

        internal bool IsClearButtonPressed => _clearButtonPressed;

        /// <summary>
        /// The type of input collected by this component.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="InputType.Text"/>.  Represents a valid HTML5 input type.
        /// </remarks>
        [Parameter]
        public InputType InputType { get; set; } = InputType.Text;

        /// <summary>
        /// The content within this input component.
        /// </summary>
        /// <remarks>
        /// Will only display if <see cref="InputType"/> is <see cref="InputType.Hidden"/>.
        /// </remarks>
        [Parameter]
        public RenderFragment? ChildContent { get; set; }

        /// <summary>
        /// The reference to the HTML element for this component.
        /// </summary>
        public ElementReference ElementReference { get; private set; }

        /// <summary>
        /// Occurs when the <c>Up</c> arrow button is clicked.
        /// </summary>
        /// <remarks>
        /// Only occurs when <see cref="InputType"/> is <see cref="InputType.Number"/>.  For numeric inputs, use the <see cref="MudNumericField{T}"/> component.
        /// </remarks>
        [Parameter]
        public EventCallback OnIncrement { get; set; }

        /// <summary>
        /// Occurs when the <c>Down</c> arrow button is clicked.
        /// </summary>
        /// <remarks>
        /// Only occurs when <see cref="InputType"/> is <see cref="InputType.Number"/>.  For numeric inputs, use the <see cref="MudNumericField{T}"/> component.
        /// </remarks>
        [Parameter]
        public EventCallback OnDecrement { get; set; }

        /// <summary>
        /// For <see cref="MudNumericField{T}"/>, hides the spin buttons.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>true</c>.
        /// </remarks>
        [Parameter]
        public bool HideSpinButtons { get; set; } = true;

        /// <summary>
        /// Shows a button to clear this input's value.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        public bool Clearable { get; set; } = false;

        /// <summary>
        /// Occurs when the clear button is clicked.
        /// </summary>
        /// <remarks>
        /// When clicked, the <see cref="MudBaseInput{T}.Text"/> and <see cref="MudBaseInput{T}.Value"/> properties are reset.
        /// </remarks>
        [Parameter]
        public EventCallback<MouseEventArgs> OnClearButtonClick { get; set; }

        /// <summary>
        /// The icon to display when <see cref="Clearable"/> is <c>true</c>.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Icons.Material.Filled.Clear"/>.
        /// </remarks>
        [Parameter]
        public string ClearIcon { get; set; } = Icons.Material.Filled.Clear;

        /// <summary>
        /// The icon to display for the <c>Up</c> arrow button.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Icons.Material.Filled.KeyboardArrowUp"/>.
        /// </remarks>
        [Parameter]
        public string NumericUpIcon { get; set; } = Icons.Material.Filled.KeyboardArrowUp;

        /// <summary>
        /// The icon to display for the <c>Down</c> arrow button.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Icons.Material.Filled.KeyboardArrowDown"/>.
        /// </remarks>
        [Parameter]
        public string NumericDownIcon { get; set; } = Icons.Material.Filled.KeyboardArrowDown;

        /// <summary>
        /// Defines the resizing behavior of this input.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="InputSizing.Fixed"/>.
        /// </remarks>
        [Parameter]
        public InputSizing Sizing { get; set; } = InputSizing.Fixed;

        /// <summary>
        /// The maximum vertical lines to display when <see cref="Sizing"/> is <see cref="InputSizing.Auto"/>.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>0</c>.  When <c>0</c>. this property is ignored.
        /// </remarks>
        [Parameter]
        public int MaxLines { get; set; }

        /// <summary>
        /// Indicates whether the input should use a textarea element for dynamic sizing.
        /// </summary>
        private bool ShouldUseTextArea => Sizing != InputSizing.Fixed || Lines > 1;

        private Task OnInputOrOnChangeAsync(string? input) => Immediate ? OnInput(input) : OnChange(input);

        protected async Task OnInput(string? args)
        {
            _isFocused = true;
            _internalText = args;
            await OnInternalInputChanged.InvokeAsync(args);
            await SetTextAndUpdateValueAsync(args);
        }

        protected async Task OnChange(string? args)
        {
            _internalText = args;
            await OnInternalInputChanged.InvokeAsync(args);
            await SetTextAndUpdateValueAsync(args);
        }

        /// <inheritdoc />
        public override ValueTask FocusAsync() => FocusAsync(preventScroll: false);

        /// <inheritdoc />
        internal override async ValueTask FocusAsync(bool preventScroll)
        {
            try
            {
                if (InputType == InputType.Hidden && ChildContent != null)
                    await _elementReference1.FocusAsync(preventScroll);
                else
                    await ElementReference.FocusAsync(preventScroll);
            }
            catch (Exception e)
            {
                Console.WriteLine($@"MudInput.FocusAsync: {e.Message}");
            }
        }

        /// <inheritdoc />
        public override ValueTask BlurAsync()
        {
            return ElementReference.MudBlurAsync();
        }

        /// <inheritdoc />
        public override ValueTask SelectAsync()
        {
            return ElementReference.MudSelectAsync();
        }

        /// <inheritdoc />
        public override ValueTask SelectRangeAsync(int pos1, int pos2)
        {
            return ElementReference.MudSelectRangeAsync(pos1, pos2);
        }

        /// <summary>
        /// Builds the attributes mirrored onto the focusable display element for hidden-input rendering.
        /// </summary>
        /// <remarks>
        /// In this render the <c>&lt;input&gt;</c> is <c>type="hidden"</c> and the display <c>div</c> is what actually receives focus and clicks.
        /// Every consumer-supplied attribute must move there — event handlers such as <c>@onfocus</c>, <c>data-*</c>, and accessibility attributes alike — or it silently stops working once a value is selected.
        /// The hidden input can no longer fire them, so forwarding them here does not double up.
        /// Caller-provided <c>UserAttributes</c> take precedence over the computed accessibility fallbacks. Returns <c>null</c> for every other render so the always-emitted (but hidden) presenter <c>div</c> does not get spurious attributes or allocate on the common input path.
        /// </remarks>
        private Dictionary<string, object?>? GetDisplayUserAttributes()
        {
            if (InputType != InputType.Hidden || ChildContent is null)
            {
                return null;
            }

            var attributes = new Dictionary<string, object?>(UserAttributes, StringComparer.OrdinalIgnoreCase);

            // The hidden input still owns the id, and the presenter markup owns tabindex (the disabled branch deliberately omits it so a disabled control cannot take focus).
            // Forwarding either would duplicate the id across both elements or make a disabled presenter focusable again.
            attributes.Remove("id");
            attributes.Remove("tabindex");

            // The hidden input keeps name and form because it is what posts the value; on a div they do nothing but duplicate selectors.
            attributes.Remove("name");
            attributes.Remove("form");

            var describedBy = GetAriaDescribedByString();
            if (describedBy is not null)
            {
                attributes.TryAdd("aria-describedby", describedBy);
            }

            attributes.TryAdd("aria-invalid", HasErrors.ToString().ToLowerInvariant());
            attributes.TryAdd("aria-required", Required.ToString().ToLowerInvariant());

            // The presenter is a div, so the native disabled attribute on the hidden input no longer
            // conveys the disabled state to assistive tech; mirror it as aria-disabled.
            if (GetDisabledState())
            {
                attributes.TryAdd("aria-disabled", "true");
            }

            return attributes;
        }

        /// <summary>
        /// Builds the attributes splatted onto the <c>&lt;input&gt;</c> element.
        /// </summary>
        /// <remarks>
        /// Returns <c>UserAttributes</c> unchanged for every render except hidden-input rendering with child content.
        /// In that render <see cref="GetDisplayUserAttributes"/> already moves the consumer attributes to the focusable display element.
        /// Splatting them onto the hidden input as well would duplicate selectors such as <c>data-testid</c> across two elements.
        /// The hidden input keeps only <c>id</c>, <c>name</c>, and <c>form</c>.
        /// It is still the element that posts the value in a native form, so it needs <c>name</c> and <c>form</c>.
        /// The explicit <c>id</c> attribute after the splat takes precedence, so keeping <c>id</c> here only preserves the previous attribute set.
        /// </remarks>
        private Dictionary<string, object?> GetInputElementUserAttributes()
        {
            if (InputType != InputType.Hidden || ChildContent is null)
            {
                return UserAttributes;
            }

            var attributes = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            foreach (var (key, value) in UserAttributes)
            {
                if (string.Equals(key, "id", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(key, "name", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(key, "form", StringComparison.OrdinalIgnoreCase))
                {
                    attributes[key] = value;
                }
            }

            return attributes;
        }

        private Size GetButtonSize() => Margin == Margin.Dense ? Size.Small : Size.Medium;

        /// <summary>
        /// Determine whether to show the clear button when Clearable==true.
        /// Of course the clear button won't show up if the text field is empty
        /// </summary>
        private bool ShowClearButton()
        {
            if (GetDisabledState())
            {
                return false;
            }

            if (!Clearable)
            {
                return false;
            }

            // If this is a standalone input it will not be clearable when read-only
            if (SubscribeToParentForm && GetReadOnlyState())
            {
                return false;
            }

            if (ReadValue is string stringValue)
            {
                return !string.IsNullOrWhiteSpace(stringValue);
            }

            return ReadValue is not string and not null;
        }

        protected virtual async Task HandleClearButtonAsync(MouseEventArgs e)
        {
            IsClearing = true;
            _clearButtonPressed = false;
            try
            {
                await SetTextAndUpdateValueAsync(string.Empty, updateValue: true);
                await ClearBadInputAsync();
                await ElementReference.FocusAsync();
                await OnClearButtonClick.InvokeAsync(e);
            }
            finally
            {
                IsClearing = false;
            }
        }

        // The clear button lives inside components that open on mousedown, such as MudSelect and the pickers, so its own mousedown must not reach them.
        // A `@onmousedown:stopPropagation` directive cannot sit beside `@onmousedown` on a component, so both travel through the splat instead, which is what the directive compiles to anyway.
        private Dictionary<string, object>? _clearButtonAttributes;

        private Dictionary<string, object> ClearButtonAttributes => _clearButtonAttributes ??= new Dictionary<string, object>(3)
        {
            ["onmousedown"] = EventCallback.Factory.Create<MouseEventArgs>(this, HandleClearMouseDownAsync),
            ["__internal_stopPropagation_onmousedown"] = true,
            ["onmouseleave"] = EventCallback.Factory.Create<MouseEventArgs>(this, HandleClearMouseLeaveAsync),
        };

        protected virtual async Task HandleClearMouseDownAsync(MouseEventArgs e)
        {
            _clearButtonPressed = true;
        }

        protected virtual async Task HandleClearMouseLeaveAsync(MouseEventArgs e)
        {
            _clearButtonPressed = false;
        }

        protected virtual async Task HandleSpinButtonPointerDownAsync()
        {
            await ElementReference.FocusAsync();
        }

        private readonly record struct AutoSizingVisualState(
            Variant Variant,
            Margin Margin,
            Typo Typo,
            Adornment Adornment,
            string? Class,
            string? Style,
            bool Disabled);

        private AutoSizingVisualState CaptureAutoSizingVisualState()
            => new(Variant, Margin, Typo, Adornment, Class, Style, GetDisabledState());

        private void ResetAutoSizingFlags()
        {
            _shouldInitSizing = false;
            _shouldUpdateSizingParams = false;
            _shouldAdjustSizingAfterRender = false;
        }

        private void SyncAutoSizingTextSnapshot()
        {
            _oldText = _internalText;
        }

        /// <inheritdoc />
        public override async Task SetParametersAsync(ParameterView parameters)
        {
            // Visual/style-affecting changes.
            var oldVisualState = CaptureAutoSizingVisualState();

            // Handled separately because they drive different lifecycle actions.
            var oldLines = Lines;
            var oldMaxLines = MaxLines;
            var oldSizing = Sizing;

            await base.SetParametersAsync(parameters);

            var newSizing = Sizing;
            var hasAutoSizingVisualChange = oldVisualState != CaptureAutoSizingVisualState();
            var hasAutoSizingParameterChange = oldLines != Lines || oldMaxLines != MaxLines || oldSizing != newSizing;

            // Always update internal text (TextUpdateSuppression removed)
            _internalText = ReadText;

            if (oldSizing == InputSizing.Fixed && newSizing != InputSizing.Fixed)
            {
                _shouldInitSizing = true;
            }

            if (newSizing != InputSizing.Fixed && !_shouldInitSizing && hasAutoSizingVisualChange)
            {
                // Re-measure after style/class-related updates because runtime classes and computed styles can affect textarea metrics.
                _shouldAdjustSizingAfterRender = true;
            }

            if (oldSizing != InputSizing.Fixed && newSizing == InputSizing.Fixed)
            {
                // Disable dynamic sizing.
                ResetAutoSizingFlags();
                if (IsJSRuntimeAvailable)
                {
                    await JsRuntime.InvokeVoidAsyncWithErrorHandling("mudInputSizing.destroy", ElementReference);
                }
            }
            else if (newSizing != InputSizing.Fixed && !_shouldInitSizing && hasAutoSizingParameterChange)
            {
                // Defer until OnAfterRender so measurements use the latest DOM/classes.
                _shouldUpdateSizingParams = true;
            }
        }

        [Inject]
        private IJSRuntime JsRuntime { get; set; } = null!;

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (_clearButtonPressed && !ShowClearButton())
            {
                // Pressing the button blurs the input, and a host that empties the text on blur removes the button before its click or mouseleave can end the press.
                _clearButtonPressed = false;
            }

            if (Sizing != InputSizing.Fixed)
            {
                if (firstRender || _shouldInitSizing)
                {
                    ResetAutoSizingFlags();
                    await JsRuntime.InvokeVoidAsyncWithErrorHandling("mudInputSizing.init", ElementReference, MaxLines);
                    SyncAutoSizingTextSnapshot();
                }
                else if (_shouldUpdateSizingParams)
                {
                    _shouldUpdateSizingParams = false;
                    _shouldAdjustSizingAfterRender = false;
                    await JsRuntime.InvokeVoidAsyncWithErrorHandling("mudInputSizing.updateParams", ElementReference, MaxLines);
                    SyncAutoSizingTextSnapshot();
                }
                else if (_shouldAdjustSizingAfterRender || _oldText != _internalText)
                {
                    _shouldAdjustSizingAfterRender = false;
                    await JsRuntime.InvokeVoidAsyncWithErrorHandling("mudInputSizing.adjustHeight", ElementReference);
                    SyncAutoSizingTextSnapshot();
                }
            }

            if (firstRender && !_disposed)
            {
                // Attach a JS blur fallback for cases where focus is dismissed without Blazor observing the native blur event.
                await ElementReference.MudAttachBlurEventWithJS(_dotNetReferenceLazy.Value);
            }

            await base.OnAfterRenderAsync(firstRender);
        }

        /// <summary>
        /// Set the <see cref="MudBaseInput{T}.Text"/> to the specified value.
        /// </summary>
        /// <param name="text">The new value.</param>
        public Task SetText(string? text)
        {
            return SetText(text, updateValue: true);
        }

        internal Task SetText(string? text, bool updateValue)
        {
            _internalText = text;
            return SetTextAndUpdateValueAsync(text, updateValue);
        }

        /// <summary>
        /// Clears the text displayed by the browser when it rejected that text as input for the native element,
        /// such as "e1234" in a number input, where updating the bound value alone cannot refresh the display.
        /// </summary>
        internal async Task ClearBadInputAsync()
        {
            if (IsJSRuntimeAvailable)
            {
                await JsRuntime.InvokeVoidAsyncWithErrorHandling("mudInput.clearValueIfBadInput", ElementReference);
            }
        }

        // Certain HTML5 inputs (dates and color) have a native placeholder
        private bool HasNativeHtmlPlaceholder()
        {
            return GetInputType()
                is InputType.Color
                or InputType.Date
                or InputType.DateTimeLocal
                or InputType.Month
                or InputType.Time
                or InputType.Week;
        }

        /// <inheritdoc />
        protected override async ValueTask DisposeAsyncCore()
        {
            // Set before disposing the reference so a racing first-render blur attach skips.
            _disposed = true;

            if (IsJSRuntimeAvailable)
            {
                await JsRuntime.InvokeVoidAsyncWithErrorHandling("mudElementRef.removeOnBlurEvent", ElementReference);
                if (Sizing != InputSizing.Fixed)
                {
                    await JsRuntime.InvokeVoidAsyncWithErrorHandling("mudInputSizing.destroy", ElementReference);
                }
            }

            if (_dotNetReferenceLazy.IsValueCreated)
            {
                _dotNetReferenceLazy.Value.Dispose();
            }

            await base.DisposeAsyncCore();
        }

        [JSInvokable]
        public async Task CallOnBlurredAsync()
        {
            // If native blur already ran, do not process the fallback callback again.
            if (!_isFocused)
            {
                return;
            }

            await OnBlurredAsync(new FocusEventArgs { Type = "jsBlur.OnBlur" });
        }
    }

    /// <summary>
    /// An input component for collecting alphanumeric values.
    /// </summary>
    public class MudInputString : MudInput<string> { }
}
