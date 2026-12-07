// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Microsoft.AspNetCore.Components;
using MudBlazor.State;

namespace MudBlazor
{
    /// <summary>
    /// Base class for form inputs backed by a boolean value, such as <see cref="MudCheckBox{T}"/>, <see cref="MudSwitch{T}"/>, and <see cref="MudRadio{T}"/>.
    /// </summary>
    /// <typeparam name="T">The type of item managed by this component.</typeparam>
    public class MudBooleanInput<T> : MudFormComponent<T?, bool?>
    {
        private readonly ParameterState<T?> _valueState;

        public MudBooleanInput()
        {
            using var registerScope = CreateRegisterScope();
            _valueState = registerScope.RegisterParameter<T?>(nameof(Value))
                .WithParameter(() => Value)
                .WithEventCallback(() => ValueChanged);
        }

        protected virtual string? Classname { get; set; }
        protected virtual string? LabelClassname { get; set; }
        protected virtual string? IconClassname { get; set; }

        internal string TextClassname => HasErrors ? "mud-typography mud-typography-body1 mud-error-text" : "mud-typography mud-typography-body1";

        /// <summary>
        /// Prevents the user from interacting with this input.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public bool Disabled { get; set; }

        [CascadingParameter(Name = "ParentDisabled")]
        private bool? ParentDisabled { get; set; }

        private protected override bool ListensToFormState => true;

        protected bool GetDisabledState() => Disabled || (ParentDisabled ?? (FormState?.Disabled == true));

        /// <summary>
        /// Prevents the user from changing the input.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.  When <c>true</c>, the user can copy the input but cannot change it.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public bool ReadOnly { get; set; }

        [CascadingParameter(Name = "ParentReadOnly")]
        private bool? ParentReadOnly { get; set; }

        protected bool GetReadOnlyState() => ReadOnly || (ParentReadOnly ?? (FormState?.ReadOnly == true));

        /// <summary>
        /// The currently selected value.
        /// </summary>
        [Parameter, ParameterState]
        [Category(CategoryTypes.FormComponent.Data)]
        public T? Value { get; set; }

        /// <summary>
        /// Prevents the parent component from receiving click events.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>true</c>.  When <c>true</c>, the click will not bubble up to parent components.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public bool StopClickPropagation { get; set; } = true;

        /// <summary>
        /// Displays this input using right-to-left layout.
        /// </summary>
        [CascadingParameter(Name = "RightToLeft")]
        public bool RightToLeft { get; set; }

        /// <summary>
        /// The location of the label relative to the input icon.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public Placement LabelPlacement { get; set; } = Placement.End;

        /// <summary>
        /// The text/label will be displayed next to the switch if set.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public string? Label { get; set; }

        /// <summary>
        /// Shows a ripple effect when button is clicked. Default is <c>true</c>.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public bool Ripple { get; set; } = true;

        /// <summary>
        /// The Size of the component.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public Size Size { get; set; } = Size.Medium;

        /// <summary>
        /// The color of the component. It supports the theme colors.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public Color Color { get; set; } = Color.Default;

        /// <summary>
        /// The content within this component.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public RenderFragment? ChildContent { get; set; }

        /// <summary>
        /// Occurs when the <see cref="Value"/> has changed.
        /// </summary>
        [Parameter]
        public EventCallback<T?> ValueChanged { get; set; }

        protected bool? BoolValue => ConvertSet(_valueState.Value);

        protected virtual Task OnChange(ChangeEventArgs args)
        {
            return SetBoolValueAsync((bool?)args.Value, true);
        }

        protected Dictionary<string, object?> GetInputAttributes()
        {
            var attributes = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["tabindex"] = GetDisabledState() ? -1 : 0
            };

            if (HasErrors)
            {
                // Link the input to the rendered error text the same way MudInput does.
                attributes["aria-invalid"] = "true";
                attributes["aria-describedby"] = ErrorIdState.Value;
            }

            foreach (var userAttribute in UserAttributes)
            {
                attributes[userAttribute.Key] = userAttribute.Value;
            }

            return attributes;
        }

        protected Task SetBoolValueAsync(bool? value, bool? markAsTouched = null)
        {
            if (markAsTouched is true)
            {
                Touched = true;
            }

            return SetCheckedAsync(ConvertGet(value));
        }

        protected async Task SetCheckedAsync(T? value)
        {
            if (GetDisabledState())
            {
                return;
            }

            if (!EqualityComparer<T>.Default.Equals(_valueState.Value, value))
            {
                await _valueState.SetValueAsync(value);
                await BeginValidateAsync();
                FieldChanged(_valueState.Value);
            }
        }

        /// <inheritdoc />
        protected override IConverter<T?, bool?> GetDefaultConverter() => BoolConverter<T?>.Instance;

        /// <inheritdoc />
        protected override async Task OnConverterChangedAsync()
        {
            await base.OnConverterChangedAsync();
            await SetBoolValueAsync(ConvertSet(_valueState.Value));
        }

        protected internal override T? ReadValue => _valueState.Value;

        protected override Task SetValueCoreAsync(T? value) => _valueState.SetValueAsync(value);

        /// <summary>
        /// A value is required, so if not checked we return ERROR.
        /// </summary>
        protected override bool HasValue(T? value)
        {
            return BoolValue == true;
        }

        protected Placement ConvertPlacement(Placement placement)
        {
            return placement switch
            {
                Placement.Left => Placement.Start,
                Placement.Right => Placement.End,
                _ => placement
            };
        }

        /// <inheritdoc />
        protected override void OnInitialized()
        {
            base.OnInitialized();

            if (Label is null && For is not null)
            {
                Label = For.GetLabelString();
            }
        }
    }
}
