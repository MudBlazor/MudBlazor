// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor.Services;
using MudBlazor.State;
using MudBlazor.Utilities;

namespace MudBlazor
{
    /// <summary>
    /// Base class for MudBlazor pickers such as <see cref="MudDatePicker"/>, <see cref="MudTimePicker"/>, and <see cref="MudColorPicker"/>.
    /// </summary>
    /// <typeparam name="T">The type of value being chosen.</typeparam>
    /// <seealso cref="MudPickerContent" />
    /// <seealso cref="MudPickerToolbar" />
    public abstract partial class MudPicker<T> : MudFormComponent<T, string>
    {
        private string? _text;
        private string? _lastTextParameter;
        private bool _textParameterInitialized;
        private bool _pickerSquare;
        private ElementReference _pickerInlineRef;
        private bool _keyInterceptorObserving;

        internal string ElementId { get; } = Identifier.Create("picker");

        private readonly string _popupId = Identifier.Create("picker-popup");

        protected MudPicker()
        {
            using var registerScope = CreateRegisterScope();
            registerScope.RegisterParameter<bool>(nameof(Editable))
                .WithParameter(() => Editable)
                .WithChangeHandler(OnEditableChangedAsync);
        }

        /// <summary>
        /// The element that names the popup: an explicit <see cref="PopupAriaLabelledBy"/>, else nothing.
        /// </summary>
        private string? GetPopupAriaLabelledBy()
        {
            return string.IsNullOrWhiteSpace(PopupAriaLabelledBy) ? null : PopupAriaLabelledBy;
        }

        /// <summary>
        /// The text that names the popup when no element does: an explicit <see cref="PopupAriaLabel"/>, else the field label, else the placeholder.
        /// </summary>
        private string? GetPopupAriaLabel()
        {
            if (GetPopupAriaLabelledBy() is not null)
            {
                return null;
            }

            if (!string.IsNullOrWhiteSpace(PopupAriaLabel))
            {
                return PopupAriaLabel;
            }

            if (!string.IsNullOrWhiteSpace(Label))
            {
                return Label;
            }

            return string.IsNullOrWhiteSpace(Placeholder) ? null : Placeholder;
        }

        /// <summary>
        /// The popup is announced as a dialog only when it has a name, since an unnamed dialog tells the user nothing.
        /// </summary>
        private string? GetPopupRole()
        {
            return GetPopupAriaLabelledBy() is not null || GetPopupAriaLabel() is not null ? "dialog" : null;
        }

        /// <summary>
        /// The dialog is modal only while the keyboard-opened focus trap holds it, so screen readers then keep their reading inside it too.
        /// </summary>
        private string? GetPopupAriaModal()
        {
            return _focusPopup && GetPopupRole() is not null ? "true" : null;
        }

        /// <summary>
        /// Builds the input's attributes, adding combobox semantics that the caller's own attributes can override.
        /// </summary>
        /// <remarks>
        /// Follows the APG date picker combobox: the input says that a dialog pops up, whether it is open, and which element it is.
        /// </remarks>
        private protected Dictionary<string, object?>? GetInputUserAttributes()
        {
            // aria-haspopup has to match the popup's role, and the popup only has one when it has a name.
            if (GetPopupRole() is null)
            {
                return UserAttributesOrNull;
            }

            var attributes = new Dictionary<string, object?>(UserAttributes, StringComparer.OrdinalIgnoreCase);
            attributes.TryAdd("role", "combobox");
            attributes.TryAdd("aria-haspopup", "dialog");
            attributes.TryAdd("aria-expanded", Open ? "true" : "false");
            if (Open)
            {
                // Only reference the popup while it is rendered; a dangling IDREF is an invalid aria-controls value.
                attributes.TryAdd("aria-controls", _popupId);
            }

            return attributes;
        }

        [Inject]
        private protected IKeyInterceptorService KeyInterceptorService { get; set; } = null!;

        [Inject]
        private IPopoverService PopoverService { get; set; } = null!;

        protected string PickerClassname =>
            new CssBuilder("mud-picker")
                .AddClass("mud-picker-inline", PickerVariant != PickerVariant.Static)
                .AddClass("mud-picker-static", PickerVariant == PickerVariant.Static)
                .AddClass("mud-rounded", PickerVariant == PickerVariant.Static && !_pickerSquare)
                .AddClass(PickerVariant != PickerVariant.Inline, $"mud-elevation-{Elevation ?? 0}")
                .AddClass("mud-picker-input-button", !Editable && PickerVariant != PickerVariant.Static)
                .AddClass("mud-picker-input-text", Editable && PickerVariant != PickerVariant.Static)
                .AddClass("mud-disabled", GetDisabledState())
                .AddClass(Class)
                .Build();

        protected string PickerPaperClassname =>
            new CssBuilder("mud-picker")
                .AddClass("mud-picker-paper")
                .AddClass("mud-picker-view", PickerVariant == PickerVariant.Inline)
                .AddClass("mud-picker-open", Open && PickerVariant == PickerVariant.Inline)
                .AddClass("mud-picker-popover-paper", PickerVariant == PickerVariant.Inline)
                .AddClass("mud-dialog", PickerVariant == PickerVariant.Dialog)
                .Build();

        protected string PickerPaperStylename =>
            new StyleBuilder()
                .AddStyle("transition-duration", $"{Math.Round(PopoverService.PopoverOptions.Duration.TotalMilliseconds)}ms")
                .AddStyle("transition-delay", $"{Math.Round(PopoverService.PopoverOptions.Delay.TotalMilliseconds)}ms")
                .AddStyle("opacity", "0.5", GetDisabledState() && PickerVariant == PickerVariant.Static)
                .AddStyle("pointer-events", "none", GetDisabledState() && PickerVariant == PickerVariant.Static)
                .AddStyle("filter", "grayscale(1)", GetDisabledState() && PickerVariant == PickerVariant.Static)
                .AddStyle(Style)
                .Build();

        /// <summary>
        /// The caller's attributes for the inline popup's paper, without the <c>id</c> that the input already carries.
        /// </summary>
        private Dictionary<string, object?>? GetInlinePaperUserAttributes()
        {
            // An id has to be unique in the document, and the input renders while the popup is open.
            if (UserAttributesOrNull is null || !UserAttributes.Keys.Any(key => string.Equals(key, "id", StringComparison.OrdinalIgnoreCase)))
            {
                return UserAttributesOrNull;
            }

            Dictionary<string, object?>? attributes = null;
            foreach (var (key, value) in UserAttributes)
            {
                if (!string.Equals(key, "id", StringComparison.OrdinalIgnoreCase))
                {
                    attributes ??= new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                    attributes[key] = value;
                }
            }

            return attributes;
        }

        protected string PickerInlineClassname =>
            new CssBuilder("mud-picker-inline-paper")
                .Build();

        protected string PickerContainerClassname =>
            new CssBuilder("mud-picker-container")
                .AddClass("mud-paper-square", _pickerSquare)
                .AddClass("mud-picker-container-landscape",
                    Orientation == Orientation.Landscape && PickerVariant == PickerVariant.Static)
                .Build();

        protected string PickerInputClassname =>
            new CssBuilder("mud-input-input-control")
                .AddClass(Class)
                .Build();

        protected string PopoverClassname =>
            new CssBuilder("mud-picker-popover")
                // We can't use the Elevation parameter because it requires Paper=true; Instead we define the class explicitly.
                .AddClass($"mud-elevation-{Elevation ?? 8}")
                .Build();

        protected string ActionsClassname =>
            new CssBuilder("mud-picker-actions")
                .AddClass(ActionsClass)
                .Build();

        [CascadingParameter(Name = "ParentDisabled")]
        private bool ParentDisabled { get; set; }

        [CascadingParameter(Name = "ParentReadOnly")]
        private bool ParentReadOnly { get; set; }

        /// <summary>
        /// The color of the <see cref="AdornmentIcon"/>.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Color.Default"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public Color AdornmentColor { get; set; } = Color.Default;

        /// <summary>
        /// The icon shown next to the text input.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Icons.Material.Filled.Event"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public string AdornmentIcon { get; set; } = Icons.Material.Filled.Event;

        /// <summary>
        /// The <c>aria-label</c> for the adornment.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public string? AdornmentAriaLabel { get; set; }

        /// <summary>
        /// The tooltip displayed for the adornment.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public string? AdornmentTooltip { get; set; }

        /// <summary>
        /// The text displayed in the input if no value is specified.
        /// </summary>
        /// <remarks>
        /// This property is typically used to give the user a hint as to what kind of input is expected.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public string? Placeholder { get; set; }

        /// <summary>
        /// The accessible name announced for the popup.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>, which names the popup after <see cref="Label"/>, or <see cref="Placeholder"/> when there is no label. Without any of these the popup is not announced as a dialog.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public string? PopupAriaLabel { get; set; }

        /// <summary>
        /// The id of the element that names the popup.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>. Takes precedence over <see cref="PopupAriaLabel"/> and the field text.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public string? PopupAriaLabelledBy { get; set; }

        /// <summary>
        /// Occurs when this picker has opened.
        /// </summary>
        [Parameter]
        public EventCallback PickerOpened { get; set; }

        /// <summary>
        /// Occurs when this picker has closed.
        /// </summary>
        [Parameter]
        public EventCallback PickerClosed { get; set; }

        /// <summary>
        /// The size of the drop shadow.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>8</c> for inline pickers; otherwise <c>0</c>.<br />
        /// A higher number creates a heavier drop shadow.  Use a value of <c>0</c> for no shadow.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.PickerAppearance)]
        public int? Elevation { set; get; }

        /// <summary>
        /// Disables rounded corners.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.PickerAppearance)]
        public bool Square { get; set; }

        /// <summary>
        /// Shows rounded corners.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// When <c>true</c>, the <c>border-radius</c> style is set to the theme's default value.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.PickerAppearance)]
        public bool Rounded { get; set; }

        /// <summary>
        /// The text displayed below the text field.
        /// </summary>
        /// <remarks>
        /// This property is typically used to help the user understand what kind of input is allowed.  The <see cref="HelperTextOnFocus"/> property controls when this text is visible.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public string? HelperText { get; set; }

        /// <summary>
        /// Displays the <see cref="HelperText"/> only when this input has focus.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public bool HelperTextOnFocus { get; set; }

        /// <summary>
        /// The label for this input.
        /// </summary>
        /// <remarks>
        /// If no value is specified, the label will be displayed in the input.  Otherwise, it will be scaled down to the top of the input.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public string? Label { get; set; }

        /// <summary>
        /// Displays the Clear icon button.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.<br />
        /// When <c>true</c>, an icon is displayed which, when clicked, clears the Text and Value.  Use the <see cref="ClearIcon"/> property to control the Clear button icon.<br />
        /// When <see cref="Editable"/> is <c>false</c>, pressing <c>Delete</c> or <c>Backspace</c> in the closed picker also clears them.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public bool Clearable { get; set; }

        /// <summary>
        /// Custom clear icon when <see cref="Clearable"/> is enabled.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Icons.Material.Filled.Clear"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public string ClearIcon { get; set; } = Icons.Material.Filled.Clear;

        /// <summary>
        /// Prevents the user from interacting with this button.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public bool Disabled { get; set; }

        /// <summary>
        /// Shows an underline under the input text.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>true</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public bool Underline { get; set; } = true;

        /// <summary>
        /// Prevents the input from being changed by the user.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.<br />
        /// When <c>true</c>, the user can copy text in the control, but cannot change the value.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public bool ReadOnly { get; set; }

        /// <summary>
        /// Allows the value to be edited.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter, ParameterState(ParameterUsage = ParameterUsageOptions.None)]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public bool Editable { get; set; }

        /// <summary>
        /// The ID of the input element.
        /// </summary>
        /// <remarks>
        /// When set takes precedence over any internally generated IDs.
        /// When used with a range picker, the ID is suffixed with <c>-start</c> for the start input and <c>-end</c> for the end input.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public string? InputId { get; set; }

        /// <summary>
        /// Shows the toolbar.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>true</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.PickerAppearance)]
        public bool ShowToolbar { get; set; } = true;

        /// <summary>
        /// The CSS classes for the toolbar when <see cref="ShowToolbar"/> is <c>true</c>.
        /// </summary>
        /// <remarks>
        /// Multiple classes must be separated by spaces.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.PickerAppearance)]
        public string? ToolbarClass { get; set; }

        /// <summary>
        /// The display variant for this picker.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="PickerVariant.Inline"/>.<br />
        /// Other values are <see cref="PickerVariant.Dialog"/> and <see cref="PickerVariant.Static"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public PickerVariant PickerVariant { get; set; } = PickerVariant.Inline;

        /// <summary>
        /// The display variant of the text input.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Variant.Text"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public Variant Variant { get; set; } = Variant.Text;

        /// <summary>
        /// The location of the <see cref="AdornmentIcon"/> for the input.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Adornment.End"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public Adornment Adornment { get; set; } = Adornment.End;

        /// <summary>
        /// The orientation of the picker when <see cref="PickerVariant"/> is <see cref="PickerVariant.Static"/>.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Orientation.Portrait"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.PickerAppearance)]
        public Orientation Orientation { get; set; } = Orientation.Portrait;

        /// <summary>
        /// The size of the icon in the input field.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Size.Medium"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public Size IconSize { get; set; } = Size.Medium;

        /// <summary>
        /// The color of the toolbar, selected, and active values.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Color.Primary"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.PickerAppearance)]
        public Color Color { get; set; } = Color.Primary;

        /// <summary>
        /// Occurs when <see cref="Text"/> has changed.
        /// </summary>
        [Parameter]
        public EventCallback<string?> TextChanged { get; set; }

        /// <summary>
        /// Updates <see cref="Text"/> immediately upon typing when <see cref="Editable"/> is <c>true</c>.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.<br />
        /// When <c>false</c>, <see cref="Text"/> is only updated when pressing <c>Enter</c> or upon loss of focus.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public bool ImmediateText { get; set; }

        /// <summary>
        /// Occurs when the text input has been clicked.
        /// </summary>
        [Parameter]
        public EventCallback<MouseEventArgs> OnClick { get; set; }

        /// <summary>
        /// The currently selected value, as a string.
        /// </summary>
        /// <remarks>
        /// Prefer binding the picker's typed value parameter (such as <c>Date</c>, <c>DateRange</c>, <c>Time</c>, or <c>Value</c>) as the single source of truth.
        /// Avoid setting <see cref="Text"/> alongside the typed value parameter on the same picker, as supplying both can leave the displayed text out of sync with the value.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Data)]
        public virtual string? Text
        {
            get => _text;
            set
            {
                // This setter is the parameter-write path (Blazor assigns it during SetParametersAsync).
                // Only re-parse when the incoming parameter actually differs from the last one supplied.
                // The old behavior compared against _text, which drifts as the user picks values, so a
                // parent re-supplying the same literal Text every render re-ran StringValueChanged and
                // pushed a conflicting value back; combined with a bound Time/Date, that spun an infinite
                // render loop and froze the page (#13439). This mirrors ParameterState: a parameter the
                // parent does not change is applied once. User edits go through WriteTextAsync, not here.
                if (_textParameterInitialized && value == _lastTextParameter)
                {
                    return;
                }

                _lastTextParameter = value;
                _textParameterInitialized = true;
                SetTextAsync(value, true).CatchAndLog();
            }
        }

        /// <summary>
        /// The CSS classes applied to the action buttons container.
        /// </summary>
        /// <remarks>Multiple classes must be separated by a space.</remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.PickerAppearance)]
        public string? ActionsClass { get; set; }

        /// <summary>
        /// The custom action buttons to display.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.PickerBehavior)]
        public RenderFragment<MudPicker<T>>? PickerActions { get; set; }

        /// <summary>
        /// The amount of vertical spacing for the text input.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Margin.None"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public Margin Margin { get; set; } = Margin.None;

        /// <summary>
        /// Shows the label inside the text input if no <see cref="Text"/> is specified.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// When <c>true</c>, the label will not move into the input when the input is empty.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public bool ShrinkLabel { get; set; }

        /// <summary>
        /// The mask to apply to input values when <see cref="Editable"/> is <c>true</c>.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public IMask? Mask
        {
            get => _mask;
            set => _mask = value;
        }

        /// <summary>
        /// Prevents interaction with background elements while the picker is open.
        /// </summary>
        /// <remarks>
        /// <para>Defaults to <see cref="PopoverOptions.ModalOverlay" />.</para>
        /// <para>Only possible to set to <c>false</c> when <see cref="PickerVariant"/> is <see cref="PickerVariant.Inline"/>.</para>
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public bool? Modal { get; set; }

        /// <summary>
        /// Gets the resolved modal overlay value, using the global default from <see cref="PopoverOptions"/> if not explicitly set.
        /// </summary>
        protected bool GetModal() => Modal ?? PopoverService.PopoverOptions.ModalOverlay;

        /// <summary>
        /// The location the popover opens, relative to its container.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Origin.BottomLeft"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Popover.Appearance)]
        public Origin AnchorOrigin { get; set; } = Origin.BottomLeft;

        /// <summary>
        /// The direction the popover opens, relative to its container.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Origin.TopLeft"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Popover.Appearance)]
        public Origin TransformOrigin { get; set; } = Origin.TopLeft;

        /// <summary>
        /// Determines the width of the Popover dropdown in relation the parent container.
        /// </summary>
        /// <remarks>
        /// <para>Defaults to <see cref="DropdownWidth.Ignore" />. </para>
        /// <para>When <see cref="DropdownWidth.Relative" />, restricts the max-width of the component to the width of the parent container</para>
        /// <para>When <see cref="DropdownWidth.Adaptive" />, restricts the min-width of the component to the width of the parent container</para>
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Popover.Appearance)]
        public DropdownWidth RelativeWidth { get; set; } = DropdownWidth.Ignore;

        protected IMask? _mask = null;

        protected bool GetDisabledState() => Disabled || ParentDisabled;

        protected bool GetReadOnlyState() => ReadOnly || ParentReadOnly;

        // Opening moves focus into the input, and on touch devices the keyboard would then cover the picker.
        // Only a closed, editable picker takes typed text, so it alone asks for a keyboard.
        private protected InputMode GetInputMode() => Editable && !Open ? InputMode.text : InputMode.none;

        protected virtual async Task SetTextAsync(string? value, bool callback)
        {
            if (_text != value)
            {
                _text = value;
                if (callback)
                    await StringValueChangedAsync(_text);
                await TextChanged.InvokeAsync(_text);
            }
        }

        /// <summary>
        /// Stores the text for a value the picker changed, without raising <see cref="TextChanged"/>.
        /// </summary>
        /// <remarks>
        /// The caller raises the value's own changed event first and <see cref="TextChanged"/> after it.
        /// A parent that handles <see cref="TextChanged"/> re-renders as soon as it runs, and until the new value has reached the parent, that render hands the old one back (#14423).
        /// </remarks>
        /// <returns><c>true</c> when the text changed, so the caller still has to raise <see cref="TextChanged"/>.</returns>
        private protected bool StoreText(string? value)
        {
            if (_text == value)
            {
                return false;
            }

            _text = value;
            return true;
        }

        /// <summary>
        /// Occurs when the string value has changed.
        /// </summary>
        protected virtual Task StringValueChangedAsync(string? value) => Task.CompletedTask;

        private string? _textCultureName;

        /// <inheritdoc />
        protected override async Task OnCultureAndFormatChangedAsync()
        {
            await base.OnCultureAndFormatChangedAsync();

            // A parent that writes Culture="@(new CultureInfo(...))" passes a new instance on every render.
            // Comparing names keeps those re-renders from wiping text the user is still typing (#13887).
            var cultureName = GetCulture().Name;
            if (_textCultureName != cultureName)
            {
                _textCultureName = cultureName;
                await FormatTextForCultureAsync();
            }
        }

        /// <summary>
        /// Re-formats the text after <see cref="MudFormComponent{T, U}.Culture"/> changes to a different culture.
        /// </summary>
        internal virtual Task FormatTextForCultureAsync() => Task.CompletedTask;

        protected bool Open { get; set; }

        // Set when the keyboard opened a picker that takes focus into its popup.
        private bool _focusPopup;

        /// <summary>
        /// Whether the keyboard opened the popup, which then holds focus until it closes.
        /// </summary>
        private protected bool PopupHoldsFocus => _focusPopup;

        /// <summary>
        /// Opens or closes this picker.
        /// </summary>
        public Task ToggleOpenAsync()
        {
            if (Open)
            {
                return CloseAsync();
            }

            return OpenAsync();
        }

        /// <summary>
        /// Closes this picker.
        /// </summary>
        /// <param name="submit">When <c>true</c>, the value is committed.</param>
        public async Task CloseAsync(bool submit = true)
        {
            Open = false;
            OnClosing(submit);

            if (submit)
            {
                await SubmitAsync();
            }

            await OnClosedAsync();
            StateHasChanged();
        }

        /// <summary>
        /// Displays this picker.
        /// </summary>
        public Task OpenAsync()
        {
            Open = true;
            StateHasChanged();

            return OnOpenedAsync();
        }

        private Task CloseOverlayAsync() => CloseAsync(PickerActions == null);

        protected internal virtual Task SubmitAsync() => Task.CompletedTask;

        /// <summary>
        /// Hides this picker.
        /// </summary>
        /// <param name="close">When <c>true</c>, the picker will be closed if <see cref="PickerVariant"/> is not <see cref="PickerVariant.Static"/>.</param>
        public virtual async Task ClearAsync(bool close = true)
        {
            if (close && PickerVariant != PickerVariant.Static)
            {
                await CloseAsync(false);
            }
        }

        protected override async Task ResetValueAsync()
        {
            if (_inputReference is not null)
            {
                await _inputReference.ResetAsync();
            }
            await base.ResetValueAsync();
        }

        protected internal MudTextField<string>? _inputReference;

        /// <summary>
        /// Focuses the input.
        /// </summary>
        public virtual ValueTask FocusAsync() => _inputReference?.FocusAsync() ?? ValueTask.CompletedTask;

        /// <summary>
        /// Releases focus for the input.
        /// </summary>
        public virtual ValueTask BlurAsync() => _inputReference?.BlurAsync() ?? ValueTask.CompletedTask;

        /// <summary>
        /// Selects the input content.
        /// </summary>
        public virtual ValueTask SelectAsync() => _inputReference?.SelectAsync() ?? ValueTask.CompletedTask;

        /// <summary>
        /// Selects a portion of the input content.
        /// </summary>
        /// <param name="pos1">The index of the first character to select.</param>
        /// <param name="pos2">The index of the last character to select.</param>
        public virtual ValueTask SelectRangeAsync(int pos1, int pos2) =>
            _inputReference?.SelectRangeAsync(pos1, pos2) ?? ValueTask.CompletedTask;

        protected override void OnInitialized()
        {
            base.OnInitialized();
            if (PickerVariant == PickerVariant.Static)
            {
                Open = true;

                if (!Rounded)
                {
                    _pickerSquare = true;
                }
            }
            else
            {
                _pickerSquare = Square;
            }

            if (Label == null && For != null)
                Label = For.GetLabelString();
        }

        private async Task EnsureKeyInterceptorAsync()
        {
            if (_keyInterceptorObserving)
            {
                return;
            }

            _keyInterceptorObserving = true;
            var options = new KeyInterceptorOptions(
                "mud-input-slot",
                [
                    GetSpaceKeyOptions(),
                    new("ArrowUp", preventDown: "key+none"),
                    new("ArrowDown", preventDown: "key+none"),
                    new("Enter", preventDown: "key+none"),
                    new("NumpadEnter", preventDown: "key+none"),
                    new("/./", subscribeDown: true, subscribeUp: true)
                ]);

            await KeyInterceptorService.SubscribeAsync(ElementId, options, keys => keys
                // Hooks run in order, and OnHandleKeyDownAsync can close the popup on Backspace, so the clear sees whether it was open first.
                .HookKeyDown(ClearOnDeleteKeyAsync)
                .HookKeyDown(HandleKeyDownAsync)
                .When(CanHandleKeys, builder => builder
                    .OnKeyDownLiteral("Backspace", HandleBackspaceAsync)
                    // Both keys also reach a closed picker, where there is nothing to close.
                    .OnKeyDownLiteral("Escape", () => Open ? CloseAsync(false) : Task.CompletedTask)
                    .OnKeyDownLiteral("Tab", () => Open ? CloseAsync(PickerActions == null) : Task.CompletedTask)));
        }

        private KeyOptions GetSpaceKeyOptions() => new(" ", preventDown: Editable ? "none" : "key+none");

        private async Task OnEditableChangedAsync()
        {
            if (_keyInterceptorObserving)
            {
                await KeyInterceptorService.UpdateKeyAsync(ElementId, GetSpaceKeyOptions());
            }
        }

        private bool CanHandleKeys() => !GetDisabledState() && !GetReadOnlyState();

        private Task ClearOnDeleteKeyAsync(KeyboardEventArgs args)
        {
            // The clear button is not a tab stop, so these keys are how a keyboard user clears an input they cannot type into.
            // An editable input keeps them for its text, and an open popup keeps them for its own navigation.
            if (args.Key is not ("Delete" or "Backspace") || args.CtrlKey || args.AltKey || args.MetaKey
                || !Clearable || Editable || Open || !CanHandleKeys() || string.IsNullOrWhiteSpace(ReadText))
            {
                return Task.CompletedTask;
            }

            return ClearFromKeyboardAsync();
        }

        /// <summary>
        /// Clears the value the way the clear button does.
        /// </summary>
        private protected virtual async Task ClearFromKeyboardAsync()
        {
            // The clear button empties the input, which hands the picker empty text, and then calls ClearAsync.
            await WriteTextAsync(string.Empty);
            await ClearAsync();
        }

        private async Task HandleBackspaceAsync(KeyboardEventArgs args)
        {
            // Ctrl+Shift+Backspace clears the value
            if (args.CtrlKey && args.ShiftKey)
            {
                await ClearAsync();
                await SetValueCoreAsync(default);
                await ResetAsync();
            }
        }

        protected internal virtual Task OnHandleKeyDownAsync(KeyboardEventArgs args)
        {
            return Task.CompletedTask;
        }

        /// <summary>
        /// Whether opening from the keyboard moves focus into the popup and keeps it there until the popup closes.
        /// </summary>
        /// <remarks>
        /// For pickers whose popup can't be operated from the input with the arrow keys.
        /// </remarks>
        private protected virtual bool FocusPopupOnKeyboardOpen => false;

        private Task HandleKeyDownAsync(KeyboardEventArgs args)
        {
            if (FocusPopupOnKeyboardOpen && !Open && CanHandleKeys() && IsOpenKey(args))
            {
                _focusPopup = true;
                return OpenAsync();
            }

            return OnHandleKeyDownAsync(args);
        }

        // The keys the APG combobox pattern opens a popup with; Enter, Space and plain arrows only open a picker that isn't typed into.
        private bool IsOpenKey(KeyboardEventArgs args) => args.Key switch
        {
            "Enter" or "NumpadEnter" => !Editable,
            "ArrowDown" => args.AltKey || !Editable,
            "ArrowUp" or " " => !Editable,
            _ => false,
        };

        private Task HandlePopupKeyDownAsync(KeyboardEventArgs args)
        {
            // Closing removes the focus trap, which returns focus to the input.
            return args.Key == "Escape" ? CloseAsync(false) : Task.CompletedTask;
        }

        private async Task OnClickAsync(MouseEventArgs args)
        {
            if (!Editable)
            {
                await ToggleStateAsync();
            }

            if (OnClick.HasDelegate)
            {
                await OnClick.InvokeAsync(args);
            }
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                await EnsureKeyInterceptorAsync();
            }

            await base.OnAfterRenderAsync(firstRender);
        }

        protected internal async Task ToggleStateAsync()
        {
            if (GetDisabledState() || GetReadOnlyState())
                return;
            if (Open)
            {
                Open = false;
                OnClosing(submit: false);
                await OnClosedAsync();
            }
            else
            {
                Open = true;
                await OnOpenedAsync();
                await FocusAsync();
            }
        }

        protected virtual async Task OnOpenedAsync()
        {
            await OnPickerOpenedAsync();

            if (PickerVariant == PickerVariant.Inline)
            {
                await _pickerInlineRef.MudChangeCssAsync(PickerInlineClassname);
            }

            await EnsureKeyInterceptorAsync();
            // The picker can be closed again while PickerOpened runs, and a closed picker has to let Escape through to a dialog around it.
            if (Open)
            {
                await KeyInterceptorService.UpdateKeyAsync(ElementId, new("Escape", stopDown: "key+none"));
            }
        }

        // Discard pending input before a submission callback can yield to a new selection.
        private protected virtual void OnClosing(bool submit)
        {
        }

        protected virtual async Task OnClosedAsync()
        {
            _focusPopup = false;

            await OnPickerClosedAsync();

            await EnsureKeyInterceptorAsync();
            await KeyInterceptorService.UpdateKeyAsync(ElementId, new("Escape", stopDown: "none"));
        }

        protected virtual Task OnPickerOpenedAsync() => PickerOpened.InvokeAsync(this);

        protected virtual Task OnPickerClosedAsync() => PickerClosed.InvokeAsync(this);

        // A proxy for components that will utilize ParameterState
        // Since for ParameterState we don't want to read directly from the Text property, but we have other components that inherit from MudPicker
        // In future when all Pickers will use ParameterState, we can remove this.
        protected virtual string? ReadText => Text;

        // A proxy for components that will utilize ParameterState
        // Since for ParameterState we don't want to write directly from the Text property, but we have other components that inherit from MudPicker
        // In future when all Pickers will use ParameterState, we can remove this.
        // Goes straight to SetTextAsync rather than through the Text parameter setter so a user edit is
        // never mistaken for a repeated parameter and skipped by that setter's idempotency guard (#13439).
        protected virtual Task WriteTextAsync(string? value) => SetTextAsync(value, true);

        /// <inheritdoc />
        protected override async ValueTask DisposeAsyncCore()
        {
            await base.DisposeAsyncCore();

            if (IsJSRuntimeAvailable)
            {
                await KeyInterceptorService.UnsubscribeAsync(ElementId);
            }
        }
    }
}
