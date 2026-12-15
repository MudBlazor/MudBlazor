using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor.Interfaces;
using MudBlazor.Utilities;

namespace MudBlazor
{
    /// <summary>
    /// Collects and validates user input, monitoring and validating every input derived from MudFormComponent within it.
    /// </summary>
    public partial class MudForm : MudComponentBase, IDisposable, IForm
    {
        // Note: w/o any children the form is automatically valid.
        // It stays valid, as long as non-required fields are added or
        // a required field is added or the user touches a field that fails validation.
        private bool _valid = true;
        private bool _touched = false;
        private ITimer? _timer;
        private ITimer? _validityTimer;
        // Default is true, we need the form children to render
        private bool _shouldRender = true;
        // A non-immediate input commits its value on change, which the browser delivers between keydown and keyup, so Enter is handled on keyup.
        private bool _enterKeyDown;

        [Inject]
        private TimeProvider TimeProvider { get; set; } = null!;

        protected string Classname =>
            new CssBuilder("mud-form")
                .AddClass($"gap-{Spacing}", Spacing >= 0)
                .AddClass(Class)
                .Build();

        [CascadingParameter]
        private MudForm? ParentMudForm { get; set; }

        [CascadingParameter(Name = "ParentDisabled")]
        private bool ParentDisabled { get; set; }

        [CascadingParameter(Name = "ParentReadOnly")]
        private bool ParentReadOnly { get; set; }

        /// <summary>
        /// The content within this form.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.Form.ValidatedData)]
        public RenderFragment? ChildContent { get; set; }

        /// <summary>
        /// Whether all inputs and child forms passed validation.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>true</c>.  When this value changes, <see cref="IsValidChanged"/> occurs.
        /// A required input without a value makes this <c>false</c> before the input shows an error.
        /// Call <see cref="ValidateAsync"/> before submitting to validate every input and show all errors.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Form.ValidationResult)]
        public bool IsValid
        {
            get => _valid && ChildForms.All(x => x.IsValid);
            set => _valid = value;
        }

        // Note: w/o any children the form is automatically valid.
        // It stays valid, as long as non-required fields are added or
        // a required field is added or the user touches a field that fails validation.

        /// <summary>
        /// Whether any input's value has changed.
        /// </summary>
        /// <remarks>
        /// When <c>true</c>, an input has changed in this form or any child forms.  Becomes <c>false</c> when input values have been reset.  When this value changes, <see cref="IsTouchedChanged"/> occurs.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Form.Behavior)]
        public bool IsTouched { get => _touched; set {/* readonly parameter! */ } }

        /// <summary>
        /// Prevents the user from interacting with this form.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Form.Behavior)]
        public bool Disabled { get; set; }

        /// <summary>
        /// Prevents the user from changing any inputs.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Form.Behavior)]
        public bool ReadOnly { get; set; }

        /// <summary>
        /// The delay, in milliseconds, before performing validation.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>300</c> (300 milliseconds).  This delay can improve rendering performance for larger forms with inputs which set <see cref="MudBaseInput{T}.Immediate"/> to <c>true</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Form.Behavior)]
        public int ValidationDelay { get; set; } = 300;

        /// <summary>
        /// Prevents child components from rendering when <see cref="IsValid"/> changes.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.  When <c>true</c>, rendering performance may improve for larger forms and older devices.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Form.Behavior)]
        public bool SuppressRenderingOnValidation { get; set; } = false;

        /// <summary>
        /// Prevents <c>Enter</c> from triggering the browser's implicit submission of this form.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>true</c>, which adds a hidden disabled submit button so that pressing <c>Enter</c> in an input does nothing.  This is also what stops a parent dialog from closing when <c>Enter</c> is pressed.
        /// <para>
        /// Setting this to <c>false</c> only removes that suppression; it does not add a submit-on-<c>Enter</c> feature, and <see cref="MudForm"/> has no submit handler.  Whether <c>Enter</c> then submits is decided by the browser's
        /// <see href="https://www.w3.org/TR/2018/SPSD-html5-20180327/forms.html#implicit-submission">implicit submission</see> rules: a form with a single text field submits, but a form with two or more text fields and no enabled submit button does nothing.
        /// </para>
        /// <para>
        /// To run logic when <c>Enter</c> is pressed, use <see cref="OnEnterPressed"/>.  For standard submit semantics such as an <c>OnValidSubmit</c> handler, wrap your inputs in an <see cref="Microsoft.AspNetCore.Components.Forms.EditForm"/> rather than placing a submit button inside <see cref="MudForm"/>.
        /// </para>
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Form.Behavior)]
        public bool SuppressImplicitSubmission { get; set; } = true;

        /// <summary>
        /// The amount of spacing between input components, in increments of <c>4px</c>.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>0</c>.  A spacing of <c>1</c> means <c>4px</c>, <c>2</c> means <c>8px</c>, and so on.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Form.Behavior)]
        public int Spacing { set; get; }

        /// <summary>
        /// Occurs when <see cref="IsValid"/> has changed.
        /// </summary>
        [Parameter]
        public EventCallback<bool> IsValidChanged { get; set; }

        /// <summary>
        /// Occurs when <see cref="IsTouched"/> has changed.
        /// </summary>
        [Parameter]
        public EventCallback<bool> IsTouchedChanged { get; set; }

        /// <summary>
        /// Occurs when an <see cref="IFormComponent"/> within this form has changed.
        /// </summary>
        [Parameter]
        public EventCallback<FormFieldChangedEventArgs> FieldChanged { get; set; }

        /// <summary>
        /// Occurs when <c>Enter</c> is released after being pressed on any child input of this form.
        /// </summary>
        /// <remarks>
        /// A value that an input commits synchronously on <c>change</c> is already applied when this occurs.
        /// A commit that is still awaiting an asynchronous callback, such as <c>TextChanged</c>, is not.
        /// </remarks>
        [Parameter]
        public EventCallback OnEnterPressed { get; set; }

        /// <summary>
        /// The default function or attribute used to validate form components which cannot validate themselves.
        /// </summary>
        /// <remarks>
        /// Supported values are:
        /// <para>
        /// 1. A <c>Func&lt;T,bool&gt;</c> or <c>Func&lt;T,Task&lt;bool&gt;&gt;</c> function.  Returns <c>true</c> if valid.  When <c>false</c>, a standard <c>"Invalid"</c> message is shown.
        /// </para>
        /// <para>
        /// 2. A <c>Func&lt;T,string&gt;</c> or <c>Func&lt;T,Task&lt;string&gt;&gt;</c> function.  Returns <c>null</c> if valid, or a string explaining the error.
        /// </para>
        /// <para>
        /// 3. A <c>Func&lt;T,IEnumerable&lt;string&gt;&gt;</c> or <c>Func&lt;T,Task&lt;IEnumerable&lt;string&gt;&gt;&gt;</c> function.  Returns an empty list if valid, or a list of validation errors.
        /// </para>
        /// <para>
        /// 3. A <c>Func&lt;object,string,IEnumerable&lt;string&gt;&gt;</c> or <c>Func&lt;object,string,Task&lt;IEnumerable&lt;string&gt;&gt;&gt;</c> function.  Given the form model and path to the member, returns an empty list if valid, or a list of validation errors.
        /// </para>
        /// <para>
        /// 4. A <see cref="System.ComponentModel.DataAnnotations.ValidationAttribute"/> object.
        /// </para>
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Validation)]
        public object? Validation { get; set; }

        /// <summary>
        /// Overrides input validation with the function or attribute in <see cref="Validation"/>.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Validation)]
        public bool? OverrideFieldValidation { get; set; }

        /// <summary>
        /// The validation errors for inputs within this form.
        /// </summary>
        /// <remarks>
        /// When this property changes, <see cref="ErrorsChanged"/> occurs.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Form.ValidationResult)]
        public string[] Errors
        {
            get => _errors.ToArray();
            set { /* readonly */ }
        }

        /// <summary>
        /// Occurs when <see cref="Errors"/> has changed.
        /// </summary>
        [Parameter]
        public EventCallback<string[]> ErrorsChanged { get; set; }

        /// <summary>
        /// The model populated by this form.
        /// </summary>
        /// <remarks>
        /// Properties of this model are typically linked to form input components via their <see cref="MudFormComponent{T, U}.For"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Form.ValidatedData)]
        public object? Model { get; set; }

        // keeps track of validation. if the input was validated at least once the value will be true
        protected HashSet<IFormComponent> _formControls = [];
        protected HashSet<string> _errors = [];
        private bool _disposed;

        // Null when no evaluation is pending, true while every pending one comes from a removed field.
        // Those recompute IsValid and Errors but leave IsTouched as it was, because removing a field is not a reset.
        private bool? _keepTouched;

        protected bool GetDisabledState() => Disabled || ParentDisabled;

        protected bool GetReadOnlyState() => ReadOnly || ParentReadOnly;

        protected HashSet<MudForm> ChildForms { get; } = [];

        protected async Task OnEvaluateForm()
        {
            var keepTouched = _keepTouched == true;
            _keepTouched = null;
            _errors.Clear();
            foreach (var error in _formControls.SelectMany(control => control.ValidationErrors))
                _errors.Add(error);
            var valid = EvaluateIsValid();

            var oldTouched = _touched;
            if (!keepTouched)
            {
                _touched = _formControls.Any(x => x.Touched);
            }
            try
            {
                _shouldRender = false;
                SetIsValid(valid);
                await ErrorsChanged.InvokeAsync(Errors);
                if (oldTouched != _touched)
                {
                    await IsTouchedChanged.InvokeAsync(_touched);
                    if (ParentMudForm != null)
                    {
                        await ParentMudForm.IsTouchedChanged.InvokeAsync(_touched);
                    }
                }
            }
            finally
            {
                _shouldRender = true;
            }
        }

        private bool EvaluateIsValid()
        {
            // The form is valid when no control has an error and every required control holds a value.
            // A required field is satisfied by having a value, not by being touched.
            var noErrors = _formControls.All(x => !x.HasErrors);
            var requiredAllHaveValue = _formControls.Where(x => x.Required).All(x => x.HasValue());
            return noErrors && requiredAllHaveValue;
        }

        protected override bool ShouldRender()
        {
            return !SuppressRenderingOnValidation || _shouldRender;
        }

        protected override Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                var valid = EvaluateIsValid();
                if (valid != IsValid)
                {
                    // the user probably bound a variable to IsValid, and it conflicts with our state.
                    // let's set this right
                    SetIsValid(valid);
                }

            }
            return base.OnAfterRenderAsync(firstRender);
        }

        protected override void OnInitialized()
        {
            ParentMudForm?.ChildForms.Add(this);

            base.OnInitialized();
        }

        /// <summary>
        /// Forces a validation of all form controls (including in child forms).
        /// </summary>
        /// <remarks>
        /// Validation will occur even if form controls haven't changed yet.
        /// </remarks>
        [Obsolete("Use ValidateAsync instead.")]
        public Task Validate()
        {
            return ValidateAsync();
        }

        /// <summary>
        /// Forces a validation of all form controls (including in child forms).
        /// </summary>
        /// <remarks>
        /// Validation will occur even if form controls haven't changed yet.
        /// </remarks>
        public async Task ValidateAsync()
        {
            // Snapshot the controls so a field registering or unregistering mid-validation can't throw, and the set is enumerated only once.
            var controls = _formControls.ToArray();

            // Re-apply the form-level default Validation before validating.
            // A child that binds Validation to an expression evaluating to null (e.g. a conditional) has the copy made at registration overwritten to null on every parent render, so without this the form's Validation would only run on the first validation (#12842).
            foreach (var control in controls)
            {
                SetDefaultControlValidation(control);
            }

            await Task.WhenAll(controls.Select(x => x.ValidateAsync()));

            if (ChildForms.Count > 0)
            {
                await Task.WhenAll(EnumerateChildForms().Select(x => x.ValidateAsync()));
            }

            EvaluateForm(debounce: false);
        }

        /// <summary>
        /// Resets all form controls and resets their validation state.
        /// </summary>
        /// <remarks>
        /// Any existing value in any form input component will be cleared.
        /// </remarks>
        public async Task ResetAsync()
        {
            foreach (var control in _formControls.ToArray())
            {
                await control.ResetAsync();
            }

            foreach (var form in EnumerateChildForms())
            {
                await form.ResetAsync();
            }

            EvaluateForm(debounce: false);
        }

        /// <summary>
        /// Resets the validation state of all form controls.
        /// </summary>
        /// <remarks>
        /// The values in each form input component will not be changed.
        /// </remarks>
        public async Task ResetValidationAsync()
        {
            foreach (var control in _formControls.ToArray())
            {
                await control.ResetValidationAsync();
            }

            foreach (var form in EnumerateChildForms())
            {
                await form.ResetValidationAsync();
            }

            EvaluateForm(debounce: false);
        }

        /// <summary>
        /// Marks all form input components as unchanged.
        /// </summary>
        /// <remarks>
        /// When called, <see cref="IsTouched"/> becomes <c>false</c>.
        /// </remarks>
        public void ResetTouched()
        {
            _touched = false;
        }

        // Resetting or validating a child form can add or remove others, so this loops over a copy.
        // The filter must stay lazy, so that a form removed before its turn is skipped.
        private IEnumerable<MudForm> EnumerateChildForms() => ChildForms.ToArray().Where(ChildForms.Contains);

        private void SetDefaultControlValidation(IFormComponent formComponent)
        {
            if (Validation == null) return;

            if (!formComponent.IsForNull && (formComponent.Validation == null || (OverrideFieldValidation ?? true)))
            {
                formComponent.Validation = Validation;
            }
        }

        private void SetIsValid(bool value)
        {
            if (IsValid == value)
                return;
            IsValid = value;
            IsValidChanged.InvokeAsync(IsValid).CatchAndLog();
        }

        private void EvaluateForm(bool debounce = true, bool keepTouched = false)
        {
            // A pending evaluation from anything else still recomputes IsTouched when a removal joins it.
            _keepTouched = keepTouched && _keepTouched is not false;
            _timer?.Dispose();
            if (debounce && ValidationDelay > 0)
                _timer = TimeProvider.CreateTimer(OnTimerComplete, null, TimeSpan.FromMilliseconds(ValidationDelay), Timeout.InfiniteTimeSpan);
            else
                _ = OnEvaluateForm();
        }

        private void OnTimerComplete(object? stateInfo)
        {
            try
            {
                InvokeAsync(OnEvaluateForm);
            }
            catch (Exception e)
            {
                Console.WriteLine($@"An error occurred while executing {nameof(OnEvaluateForm)}: {e.Message}");
            }
        }

        void IForm.FieldChanged(IFormComponent formControl, object? newValue)
        {
            FieldChanged.InvokeAsync(new FormFieldChangedEventArgs { Field = formControl, NewValue = newValue }).CatchAndLog();
        }

        void IForm.Add(IFormComponent formControl)
        {
            // The first render ends with a check of every field, but nothing re-checks a field added later.
            // So a later field must only make the form invalid when it has no value or already has an error.
            if (formControl.Required && (!HasRendered || formControl.HasErrors || !formControl.HasValue()))
                SetIsValid(false);
            _formControls.Add(formControl);
            SetDefaultControlValidation(formControl);
        }

        void IForm.Remove(IFormComponent formControl)
        {
            if (!_formControls.Remove(formControl) || _disposed)
            {
                return;
            }

            // A removed field can hold the only error or the only empty required value, so validity must be recomputed without it.
            if (formControl.HasErrors || formControl.Required)
            {
                EvaluateForm(keepTouched: true);
            }
        }

        /// <summary>
        /// Called by any input of the form to signal that its value changed.
        /// </summary>
        /// <param name="formControl"></param>
        void IForm.Update(IFormComponent formControl) => EvaluateForm();

        void IForm.UpdateValidity(IFormComponent formControl)
        {
            if (_disposed)
            {
                return;
            }

            // Code can fill one field and empty another in the same render, so wait for that to finish even without a delay.
            _validityTimer?.Dispose();
            _validityTimer = TimeProvider.CreateTimer(_ => InvokeAsync(RefreshIsValid).CatchAndLog(), null, TimeSpan.FromMilliseconds(Math.Max(0, ValidationDelay)), Timeout.InfiniteTimeSpan);
        }

        // Unlike OnEvaluateForm, this leaves IsTouched alone, because code and not the user changed a field.
        private void RefreshIsValid()
        {
            try
            {
                _shouldRender = false;
                SetIsValid(EvaluateIsValid());
            }
            finally
            {
                _shouldRender = true;
            }
        }

        private Dictionary<string, object?> GetAttributes()
        {
            if (!OnEnterPressed.HasDelegate)
            {
                return UserAttributes;
            }

            return new Dictionary<string, object?>(UserAttributes)
            {
                ["onkeydown"] = this.AsNonRenderingEventHandler<KeyboardEventArgs>(OnKeyDownAsync),
                ["onkeyup"] = this.AsNonRenderingEventHandler<KeyboardEventArgs>(OnKeyUpAsync),
            };
        }

        private Task OnKeyDownAsync(KeyboardEventArgs args)
        {
            // Other keys leave the flag alone so typing ahead while Enter is held still fires, as it did on keydown.
            if (args.Key is "Enter" or "NumpadEnter")
            {
                _enterKeyDown = true;
            }
            UserAttributes.TryGetValue("onkeydown", out var userHandler);
            return InvokeUserKeyHandlerAsync(userHandler, args);
        }

        private async Task OnKeyUpAsync(KeyboardEventArgs args)
        {
            // Captured first: OnEnterPressed may rerender the parent and replace the attribute.
            UserAttributes.TryGetValue("onkeyup", out var userHandler);
            try
            {
                if (args.Key is "Enter" or "NumpadEnter" && _enterKeyDown)
                {
                    _enterKeyDown = false;
                    await OnEnterPressed.InvokeAsync();
                }
            }
            finally
            {
                await InvokeUserKeyHandlerAsync(userHandler, args);
            }
        }

        private static Task InvokeUserKeyHandlerAsync(object? handler, KeyboardEventArgs args)
        {
            return handler switch
            {
                EventCallback<KeyboardEventArgs> typed => typed.InvokeAsync(args),
                EventCallback<EventArgs> eventArgs => eventArgs.InvokeAsync(args),
                EventCallback<object> boxed => boxed.InvokeAsync(args),
                EventCallback untyped => untyped.InvokeAsync(args),
                // Mirrors how the renderer wraps a delegate attribute on a plain element.
                MulticastDelegate @delegate => new EventCallback(@delegate.Target as IHandleEvent, @delegate).InvokeAsync(args),
                _ => Task.CompletedTask,
            };
        }

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                _disposed = true;
                _timer?.Dispose();
                _validityTimer?.Dispose();
                if (ParentMudForm != null)
                {
                    ParentMudForm.ChildForms.Remove(this);
                    ParentMudForm.EvaluateForm(); // Need this to refresh the form state
                }
            }
        }

        /// <summary>
        /// Releases resources used by this form.
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
    }
}
