using System.Globalization;
using System.Linq.Expressions;
using AngleSharp.Dom;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Extensions;
using MudBlazor.Interfaces;
using MudBlazor.Resources;
using MudBlazor.UnitTests.Dummy;
using MudBlazor.UnitTests.TestComponents.Form;
using MudBlazor.Utilities;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components
{
    [TestFixture]
    public class FormTests : BunitTest
    {
        /// <summary>
        /// A failed model validator surfaces its message and a successful retry clears the field error.
        /// </summary>
        [Test]
        public async Task AsyncModelValidation_RecoversFromFailure()
        {
            var model = new { Name = "Ada" };
            var comp = Context.Render<FormWithSingleTextField>();
            await comp.FindComponent<MudForm>().SetParametersAndRenderAsync(p => p.Add(x => x.Model, model));
            var field = comp.FindComponent<MudTextField<string>>();
            var available = false;
            Func<object, string, Task<IEnumerable<string>>> validate = (_, property) => available
                ? Task.FromResult(Enumerable.Empty<string>())
                : Task.FromException<IEnumerable<string>>(new InvalidOperationException($"{property} unavailable"));
            await field.SetParametersAndRenderAsync(p => p.Add(x => x.For, () => model.Name).Add(x => x.Validation, validate));

            await field.InvokeAsync(field.Instance.ValidateAsync);
            field.Instance.GetState(x => x.ErrorText).Should().Be("Error in validation func: Name unavailable");

            available = true;
            await field.InvokeAsync(field.Instance.ValidateAsync);
            field.Instance.GetState(x => x.Error).Should().BeFalse();
            field.Instance.ValidationErrors.Should().BeEmpty();
        }

        /// <summary>
        /// A false asynchronous predicate reports the default validation error until the value is corrected.
        /// </summary>
        [Test]
        public async Task AsyncPredicate_RequiresMatchingValue()
        {
            Func<string, Task<bool>> validate = value => Task.FromResult(value == "approved");
            var field = Context.Render<MudTextField<string>>(p => p.Add(x => x.Validation, validate));

            await field.Find("input").ChangeAsync("pending");
            field.Instance.ValidationErrors.Should().Equal("Invalid");
            await field.Find("input").ChangeAsync("approved");
            field.Instance.ValidationErrors.Should().BeEmpty();
        }

        /// <summary>
        /// An async validator can return multiple errors, and stale errors cannot replace a newer valid result.
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task AsyncValidation_MultipleMessagesRespectTheLatestValue()
        {
            var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var pending = new TaskCompletionSource<IEnumerable<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
            Task<IEnumerable<string>> Validate(string value)
            {
                if (value != "old")
                    return Task.FromResult<IEnumerable<string>>(value == "invalid" ? ["Too short", "", "Missing digit"] : []);

                started.TrySetResult();
                return pending.Task;
            }

            var field = Context.Render<MudTextField<string>>(p => p.Add(x => x.Validation, (Func<string, Task<IEnumerable<string>>>)Validate));

            await field.Find("input").ChangeAsync("invalid");
            field.Instance.ValidationErrors.Should().Equal("Too short", "Missing digit");
            field.Instance.GetState(x => x.ErrorText).Should().Be("Too short");

            var token = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
            var old = field.Find("input").ChangeAsync("old");
            await started.Task.WaitAsync(token);
            await field.Find("input").ChangeAsync("corrected1");
            pending.SetResult(["Stale error"]);
            await old.WaitAsync(token);

            field.Instance.ValidationErrors.Should().BeEmpty();
            field.Instance.GetState(x => x.Error).Should().BeFalse();
        }

        /// <summary>
        /// A failing validation delegate surfaces its message and a corrected value clears it.
        /// </summary>
        [TestCaseSource(nameof(FailingValidators))]
        public async Task Validation_RecoversFromDelegateException(object validation)
        {
            var field = Context.Render<MudTextField<string>>(p => p.Add(x => x.Validation, validation));
            await field.Find("input").ChangeAsync("bad");
            field.Instance.ValidationErrors.Should().ContainSingle().Which.Should().Contain("Service unavailable");

            await field.Find("input").ChangeAsync("good");
            field.Instance.ValidationErrors.Should().BeEmpty();
        }

        /// <summary>
        /// Each supported field validator signature reports failures through the same validation state.
        /// </summary>
        private static IEnumerable<TestCaseData> FailingValidators()
        {
            static bool IsValid(string value) => value == "bad" ? throw new InvalidOperationException("Service unavailable") : true;
            static string Message(string value) => IsValid(value) ? null : "Invalid";
            static IEnumerable<string> Messages(string value) => IsValid(value) ? [] : ["Invalid"];
            yield return new TestCaseData((Func<string, bool>)IsValid).SetArgDisplayNames("bool");
            yield return new TestCaseData((Func<string, string>)Message).SetArgDisplayNames("string");
            yield return new TestCaseData((Func<string, IEnumerable<string>>)Messages).SetArgDisplayNames("messages");

            static Task<T> ValidateAsync<T>(string value, T valid) => value == "bad"
                ? Task.FromException<T>(new InvalidOperationException("Service unavailable"))
                : Task.FromResult(valid);

            yield return new TestCaseData((Func<string, Task<bool>>)(value => ValidateAsync(value, true))).SetArgDisplayNames("async bool");
            yield return new TestCaseData((Func<string, Task<string>>)(value => ValidateAsync<string>(value, null))).SetArgDisplayNames("async string");
            yield return new TestCaseData((Func<string, Task<IEnumerable<string>>>)(value => ValidateAsync<IEnumerable<string>>(value, []))).SetArgDisplayNames("async messages");
        }

        /// <summary>
        /// Setting the required textfield's value should set IsValid true
        /// Clearing the value of a required textfield should set form's IsValid to false.
        /// </summary>
        [Test]
        public async Task FormIsValid()
        {
            var comp = Context.Render<FormIsValidTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var textFieldcomp = comp.FindComponent<MudTextField<string>>();
            var textField = textFieldcomp.Instance;
            // check initial state: form should not be valid, but text field does not display an error initially!
            form.IsValid.Should().Be(false);
            textField.GetState(x => x.Error).Should().BeFalse();
            textField.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            await textFieldcomp.Find("input").ChangeAsync("Marilyn Manson");
            form.IsValid.Should().Be(true);
            form.Errors.Length.Should().Be(0);
            textField.GetState(x => x.Error).Should().BeFalse();
            textField.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            // clear value to null
            await textFieldcomp.Find("input").ChangeAsync(null);
            form.IsValid.Should().Be(false);
            form.Errors.Length.Should().Be(1);
            form.Errors[0].Should().Be("Enter a rock star");
            textField.GetState(x => x.Error).Should().BeTrue();
            textField.GetState(x => x.ErrorText).Should().Be("Enter a rock star");
            // set value to "" -> should also be an error
            await textFieldcomp.Find("input").ChangeAsync("");
            form.IsValid.Should().Be(false);
            form.Errors.Length.Should().Be(1);
            form.Errors[0].Should().Be("Enter a rock star");
            textField.GetState(x => x.Error).Should().BeTrue();
            textField.GetState(x => x.ErrorText).Should().Be("Enter a rock star");
            //
            await textFieldcomp.Find("input").ChangeAsync("Kurt Cobain");
            form.IsValid.Should().Be(true);
            form.Errors.Length.Should().Be(0);
            textField.GetState(x => x.Error).Should().BeFalse();
            textField.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
        }

        /// <summary>
        /// Form's isvalid should be true, no matter whether or not the field was touched
        /// </summary>
        /// <returns></returns>
        [Test]
        public async Task FormIsValidTest2()
        {
            var comp = Context.Render<FormIsValidTest2>();
            var form = comp.FindComponent<MudForm>().Instance;
            var textFieldcomp = comp.FindComponent<MudTextField<string>>();
            // check initial state: form should be valid due to field not being required!
            form.IsValid.Should().Be(true);
            await textFieldcomp.Find("input").ChangeAsync("This value doesn't matter");
            form.IsValid.Should().Be(true);
        }

        /// <summary>
        /// Form should update the bound variables valid and touched whenever they change.
        /// </summary>
        [Test]
        public async Task FormIsValidTest3()
        {
            var comp = Context.Render<FormIsValidTest3>();
            var form = comp.FindComponent<MudForm>().Instance;
            var textFields = comp.FindComponents<MudTextField<string>>();
            // check initial state: form should be invalid due to having a required field that is not filled
            form.IsValid.Should().Be(false);
            form.IsTouched.Should().Be(false);
            comp.FindComponents<MudSwitch<bool>>()[0].Instance.ReadValue.Should().Be(false);
            comp.FindComponents<MudSwitch<bool>>()[1].Instance.ReadValue.Should().Be(false);
            // filling in the required field
            await textFields[1].Find("input").ChangeAsync("Fill in the required field to make this form valid");
            form.IsValid.Should().Be(true);
            comp.FindComponents<MudSwitch<bool>>()[0].Instance.ReadValue.Should().Be(true);
            comp.FindComponents<MudSwitch<bool>>()[1].Instance.ReadValue.Should().Be(true);
        }

        /// <summary>
        /// Form should update the bound variable valid to true even though it is set false upon first render because there is no required field.
        /// </summary>
        [Test]
        public async Task FormIsValidTest4()
        {
            var comp = Context.Render<FormIsValidTest4>();
            var form = comp.FindComponent<MudForm>().Instance;
            // check initial state: form should be valid due to having no required field, but the user's two-way binding did override that value to false
            await comp.WaitForAssertionAsync(() => form.IsValid.Should().Be(true));
            await comp.WaitForAssertionAsync(() => comp.FindComponent<MudSwitch<bool>>().Instance.ReadValue.Should().Be(true));
        }

        /// <summary>
        /// Changing a fields value should set IsTouched to true
        /// </summary>
        [Test]
        public async Task FormIsTouched()
        {
            var comp = Context.Render<FormIsTouchedTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var textFieldcomp = comp.FindComponent<MudTextField<string>>();
            var dateComp = comp.FindComponent<MudDatePicker>();
            // check initial state: form should not be touched
            form.IsTouched.Should().Be(false);
            // input a date, istouched should be true
            await dateComp.Find("input").ChangeAsync("2001-01-31");
            form.IsTouched.Should().Be(true);

            //reset should set touched to false
            await comp.InvokeAsync(() => form.ResetAsync());
            form.IsTouched.Should().Be(false);

            // clear value to null
            await textFieldcomp.Find("input").ChangeAsync("value is changed");
            form.IsTouched.Should().Be(true);

            //reset validation should not reset touched state
            await comp.InvokeAsync(() => form.ResetValidationAsync());
            form.IsTouched.Should().Be(true);
        }

        /// <summary>
        /// Regression test for https://github.com/MudBlazor/MudBlazor/issues/13174.
        /// With Immediate=true and a two-way @bind-Value, the validation func must run exactly once per
        /// keystroke. The parent's ValueChanged echo (the @bind round-trip) must NOT trigger a second
        /// validation (regression introduced in 9.3.0 by PR #12892, which added BeginValidateAsync to
        /// MudBaseInput.OnValueParameterChangedAsync).
        /// </summary>
        [Test]
        public async Task FormValidationFuncRunsOncePerKeystrokeWithImmediateBoundInput()
        {
            var comp = Context.Render<FormValidationFuncOncePerKeystrokeTest>();
            var input = comp.Find("input");

            await input.InputAsync(new ChangeEventArgs { Value = "A" });
            await comp.WaitForAssertionAsync(() => comp.Instance.ValidationCount.Should().Be(1));

            await input.InputAsync(new ChangeEventArgs { Value = "AB" });
            await comp.WaitForAssertionAsync(() => comp.Instance.ValidationCount.Should().Be(2));

            await input.InputAsync(new ChangeEventArgs { Value = "ABC" });
            await comp.WaitForAssertionAsync(() => comp.Instance.ValidationCount.Should().Be(3));
        }

        /// <summary>
        /// With Immediate=false and @bind-Value, editing and blurring a field invokes Validation once (#14444).
        /// </summary>
        [Test]
        public async Task FormValidationFuncRunsOnceOnChangeAndBlurWithNonImmediateBoundInput()
        {
            var comp = Context.Render<FormValidationOnBlurTest>();
            var input = comp.Find("input");

            await input.ChangeAsync(new ChangeEventArgs { Value = "hello" });
            await input.BlurAsync(new FocusEventArgs());

            await comp.WaitForAssertionAsync(() => comp.Instance.ValidationCount.Should().Be(1));
        }

        /// <summary>
        /// Clearing a pre-filled Required field and blurring still reports the required error (#14444).
        /// </summary>
        [Test]
        public async Task FormClearingPrefilledRequiredFieldShowsErrorOnBlur()
        {
            var comp = Context.Render<FormValidationOnBlurTest>(p => p
                .Add(x => x.InitialText, "initial")
                .Add(x => x.Required, true));
            var field = comp.FindComponent<MudTextField<string>>().Instance;
            var input = comp.Find("input");

            await input.ChangeAsync(new ChangeEventArgs { Value = string.Empty });
            await input.BlurAsync(new FocusEventArgs());

            await comp.WaitForAssertionAsync(() =>
            {
                field.Touched.Should().BeTrue();
                field.HasErrors.Should().BeTrue();
                comp.Instance.Form.IsValid.Should().BeFalse();
            });
        }

        /// <summary>
        /// Reformatting a committed MudNumericField value on change does not trigger a second validation on blur (#14444).
        /// </summary>
        [Test]
        public async Task FormValidationFuncRunsOnceOnReformattedNumericChangeAndBlur()
        {
            var comp = Context.Render<FormValidationOnBlurTest>(p => p
                .Add(x => x.ShowNumericField, true));
            var input = comp.Find("input");

            await input.ChangeAsync(new ChangeEventArgs { Value = "5" });
            await input.BlurAsync(new FocusEventArgs());

            await comp.WaitForAssertionAsync(() =>
            {
                comp.FindComponent<MudNumericField<decimal?>>().Instance.ReadText.Should().Be("5.00");
                comp.Instance.ValidationCount.Should().Be(1);
            });
        }

        /// <summary>
        /// Blurring while an async @bind-Value:after handler is still pending, or after it, validates only once (#14444).
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task FormValidationFuncRunsOnceWithAsyncBindAfter([Values] bool blurWhilePending)
        {
            var afterStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var releaseAfter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            var comp = Context.Render<FormValidationOnBlurTest>(p => p
                .Add(x => x.AfterChangeTask, () =>
                {
                    afterStarted.TrySetResult();
                    return releaseAfter.Task;
                }));
            var input = comp.Find("input");

            var changeTask = input.ChangeAsync(new ChangeEventArgs { Value = "hello" });
            await afterStarted.Task.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);

            if (blurWhilePending)
            {
                await input.BlurAsync(new FocusEventArgs());
            }

            releaseAfter.TrySetResult();
            await changeTask.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);

            if (!blurWhilePending)
            {
                await input.BlurAsync(new FocusEventArgs());
            }

            await comp.WaitForAssertionAsync(() => comp.Instance.ValidationCount.Should().Be(1));
        }

        /// <summary>
        /// Clearing a pre-filled Required field and blurring during an async @bind-Value:after validates once and reports the required error (#14444).
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task FormClearingPrefilledRequiredFieldDuringAsyncBindAfterShowsErrorOnBlur()
        {
            var afterStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var releaseAfter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            var comp = Context.Render<FormValidationOnBlurTest>(p => p
                .Add(x => x.InitialText, "initial")
                .Add(x => x.Required, true)
                .Add(x => x.AfterChangeTask, () =>
                {
                    afterStarted.TrySetResult();
                    return releaseAfter.Task;
                }));
            var field = comp.FindComponent<MudTextField<string>>().Instance;
            var input = comp.Find("input");

            var changeTask = input.ChangeAsync(new ChangeEventArgs { Value = string.Empty });
            await afterStarted.Task.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);

            await input.BlurAsync(new FocusEventArgs());
            releaseAfter.TrySetResult();
            await changeTask.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);

            await comp.WaitForAssertionAsync(() =>
            {
                field.Touched.Should().BeTrue();
                field.HasErrors.Should().BeTrue();
                comp.Instance.Form.IsValid.Should().BeFalse();
                comp.Instance.ValidationCount.Should().Be(1);
            });
        }

        /// <summary>
        /// Validating from the value change handler still notifies the EditContext that the field changed (#14444).
        /// </summary>
        [Test]
        public async Task FormValidatingInValueChangedStillNotifiesEditContext()
        {
            var model = new FormChangeModel();
            var editContext = new EditContext(model);
            IRenderedComponent<MudTextField<string>> comp = null!;
            comp = Context.Render<MudTextField<string>>(p => p
                .AddCascadingValue(editContext)
                .Add(x => x.For, () => model.Text)
                .Add(x => x.ValueChanged, async value =>
                {
                    model.Text = value;
                    await comp.Instance.ValidateAsync();
                }));

            await comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "hello" });

            editContext.IsModified(() => model.Text).Should().BeTrue();
        }

        /// <summary>
        /// When async value changes overlap, the last one to finish validates, in either completion order (#14444).
        /// </summary>
        [Test]
        [TestCase(0, 1)]
        [TestCase(1, 0)]
        [CancelAfter(5000)]
        public async Task FormOverlappingValueChangesValidateAfterLastCompletes(int first, int second)
        {
            var cancellationToken = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
            var release = new[] { new TaskCompletionSource(), new TaskCompletionSource() };
            var started = 0;
            var completed = 0;
            var comp = Context.Render<MudTextField<string>>(p => p
                .Add(x => x.ValueChanged, async _ =>
                {
                    await release[started++].Task;
                    completed++;
                })
                .Add(x => x.Validation, new Func<string, bool>(_ => completed == 2)));

            var changes = new[]
            {
                comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "a" }),
                comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "b" })
            };
            await comp.InvokeAsync(release[first].SetResult);
            await changes[first].WaitAsync(cancellationToken);
            comp.Instance.HasErrors.Should().BeTrue();

            await comp.InvokeAsync(release[second].SetResult);
            await changes[second].WaitAsync(cancellationToken);
            comp.Instance.HasErrors.Should().BeFalse();
        }

        /// <summary>
        /// An async OnBlur that finishes after a pending value change is followed by validation, so its changes are seen (#14444).
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task FormAsyncOnBlurFinishingAfterValueChangeValidates()
        {
            var cancellationToken = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
            var releaseChange = new TaskCompletionSource();
            var releaseBlur = new TaskCompletionSource();
            var valid = false;
            var comp = Context.Render<MudTextField<string>>(p => p
                .Add(x => x.ValueChanged, _ => releaseChange.Task)
                .Add(x => x.OnBlur, async _ =>
                {
                    await releaseBlur.Task;
                    valid = true;
                })
                .Add(x => x.Validation, new Func<string, bool>(_ => valid)));

            var change = comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "a" });
            var blur = comp.Find("input").BlurAsync(new FocusEventArgs());
            await comp.InvokeAsync(releaseChange.SetResult);
            await change.WaitAsync(cancellationToken);
            comp.Instance.HasErrors.Should().BeTrue();

            await comp.InvokeAsync(releaseBlur.SetResult);
            await blur.WaitAsync(cancellationToken);
            comp.Instance.HasErrors.Should().BeFalse();
        }

        /// <summary>
        /// Blurring validates after OnBlur even when the value was already validated, so changes made by OnBlur are seen (#14444).
        /// </summary>
        [Test]
        public async Task FormOnBlurChangesAreValidatedAfterCompletedValueChange([Values] bool immediate)
        {
            var text = string.Empty;
            var taken = false;
            var comp = Context.Render<MudTextField<string>>(p => p
                .Bind(x => x.Value, text, value => text = value)
                .Add(x => x.Immediate, immediate)
                .Add(x => x.OnBlur, _ => taken = text == "alex")
                .Add(x => x.Validation, new Func<string, bool>(_ => !taken)));

            await EnterAndBlurAsync("alex");
            comp.Instance.HasErrors.Should().BeTrue();

            await EnterAndBlurAsync("bob");
            comp.Instance.HasErrors.Should().BeFalse();

            async Task EnterAndBlurAsync(string value)
            {
                var args = new ChangeEventArgs { Value = value };
                await (immediate ? comp.Find("input").InputAsync(args) : comp.Find("input").ChangeAsync(args));
                await comp.Find("input").BlurAsync(new FocusEventArgs());
            }
        }

        /// <summary>
        /// Replacing Validation after the value was validated makes the next blur validate with the new function (#14444).
        /// </summary>
        [Test]
        public async Task FormReplacedValidationIsUsedOnBlur([Values] bool immediate)
        {
            var text = string.Empty;
            var comp = Context.Render<MudForm>(p => p
                .Add(x => x.ValidationDelay, 0)
                .Add(x => x.ChildContent, CreateField(_ => true)));
            var args = new ChangeEventArgs { Value = "alex" };
            await (immediate ? comp.Find("input").InputAsync(args) : comp.Find("input").ChangeAsync(args));
            comp.Instance.IsValid.Should().BeTrue();

            // For example, an async FieldChanged lookup finds that the name is taken.
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.ChildContent, CreateField(value => value != "alex")));
            await comp.Find("input").BlurAsync(new FocusEventArgs());

            await comp.WaitForAssertionAsync(() => comp.Instance.IsValid.Should().BeFalse());

            RenderFragment CreateField(Func<string, bool> validation) => builder =>
            {
                builder.OpenComponent<MudTextField<string>>(0);
                builder.AddComponentParameter(1, nameof(MudTextField<string>.Value), text);
                builder.AddComponentParameter(2, nameof(MudTextField<string>.ValueChanged), EventCallback.Factory.Create<string>(this, value => text = value));
                builder.AddComponentParameter(3, nameof(MudTextField<string>.Immediate), immediate);
                builder.AddComponentParameter(4, nameof(MudTextField<string>.Validation), validation);
                builder.CloseComponent();
            };
        }

        /// <summary>
        /// An async FieldChanged lookup that finishes before the blur is seen by the same Validation function on blur (#14444).
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task FormFieldChangedLookupIsValidatedOnBlur([Values] bool immediate)
        {
            var cancellationToken = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
            var lookup = new TaskCompletionSource();
            var comp = Context.Render<FormFieldChangedLookupTest>(p => p
                .Add(x => x.Immediate, immediate)
                .Add(x => x.Lookup, () => lookup.Task));

            var args = new ChangeEventArgs { Value = "alex" };
            await (immediate ? comp.Find("input").InputAsync(args) : comp.Find("input").ChangeAsync(args)).WaitAsync(cancellationToken);
            comp.Instance.Form.IsValid.Should().BeTrue();

            await comp.InvokeAsync(lookup.SetResult);
            await comp.Find("input").BlurAsync(new FocusEventArgs());

            await comp.WaitForAssertionAsync(() => comp.Instance.Form.IsValid.Should().BeFalse());
        }

        private sealed class FormChangeModel
        {
            public string Text { get; set; } = string.Empty;
        }

        /// <summary>
        /// Blurring after typing in an Immediate @bind-Value field does not run Validation a second time (#14444).
        /// </summary>
        [Test]
        public async Task FormValidationFuncRunsOnceOnImmediateInputAndBlur()
        {
            var comp = Context.Render<FormValidationFuncOncePerKeystrokeTest>();
            var input = comp.Find("input");

            await input.InputAsync(new ChangeEventArgs { Value = "A" });
            await input.BlurAsync(new FocusEventArgs());

            await comp.WaitForAssertionAsync(() => comp.Instance.ValidationCount.Should().Be(1));
        }

        /// <summary>
        /// Regression test for https://github.com/MudBlazor/MudBlazor/issues/13246 and
        /// https://github.com/MudBlazor/MudBlazor/issues/13064.
        /// Inputs that receive a non-default value via @bind-Value / @bind-Text must NOT mark the form
        /// touched and must NOT fire FieldChanged on the initial render (no user interaction occurred).
        /// Regressed in 9.3.0 by PR #12892: the programmatic value->text sync sets Touched=true.
        /// </summary>
        [Test]
        public async Task FormWithNonDefaultInitialValuesIsNotTouchedAndDoesNotFireFieldChanged()
        {
            var comp = Context.Render<FormInitialValuesNotTouchedTest>(parameters => parameters
                .Add(p => p.Preloaded, true));
            var form = comp.Instance.Form;

            using var _ = new AssertionScope();
            comp.FindComponent<MudNumericField<int>>().Instance.Touched.Should().BeFalse("numeric");
            comp.FindComponent<MudTextField<string>>().Instance.Touched.Should().BeFalse("textfield");
            comp.FindComponent<MudSelect<FormInitialValuesNotTouchedTest.Fruit?>>().Instance.Touched.Should().BeFalse("select");
            comp.FindComponent<MudSelect<string>>().Instance.Touched.Should().BeFalse("multiselect");
            comp.Instance.FormFieldChangedEventArgs.Should().BeNull("FieldChanged");
            form.IsTouched.Should().BeFalse("form.IsTouched");
        }

        /// <summary>
        /// Regression test for https://github.com/MudBlazor/MudBlazor/issues/13064.
        /// When values arrive after the first render (e.g. an async data load), the form must remain
        /// untouched and FieldChanged must not fire.
        /// </summary>
        [Test]
        public async Task FormFieldsRemainUntouchedWhenValuesLoadedAfterRender()
        {
            var comp = Context.Render<FormInitialValuesNotTouchedTest>();
            var form = comp.Instance.Form;

            // Baseline: empty form is not touched.
            form.IsTouched.Should().BeFalse();

            // Simulate an async data load arriving after the first render.
            await comp.InvokeAsync(() => comp.Instance.LoadValuesAsync());

            using var _ = new AssertionScope();
            // Per-field Touched is the source of truth for MudForm.IsTouched and is reliable in bUnit;
            // the form-level _touched aggregation is recomputed on a later cycle.
            comp.FindComponent<MudNumericField<int>>().Instance.Touched.Should().BeFalse("numeric");
            comp.FindComponent<MudTextField<string>>().Instance.Touched.Should().BeFalse("textfield");
            comp.FindComponent<MudSelect<FormInitialValuesNotTouchedTest.Fruit?>>().Instance.Touched.Should().BeFalse("select");
            comp.FindComponent<MudSelect<string>>().Instance.Touched.Should().BeFalse("multiselect");
            comp.Instance.FormFieldChangedEventArgs.Should().BeNull("FieldChanged");
            form.IsTouched.Should().BeFalse("form.IsTouched");
        }

        /// <summary>
        /// The Touched suppression for programmatic/parameter sync must not leak into genuine user
        /// interaction: a real user edit after a non-default value was loaded must still touch the form
        /// and fire FieldChanged.
        /// </summary>
        [Test]
        public async Task FormBecomesTouchedAfterUserInteractionWithPreloadedValues()
        {
            var comp = Context.Render<FormInitialValuesNotTouchedTest>(parameters => parameters
                .Add(p => p.Preloaded, true));
            var form = comp.Instance.Form;
            var textField = comp.FindComponent<MudTextField<string>>();
            textField.Instance.Touched.Should().BeFalse();

            // A real user edit (DOM change) must still touch the field and raise FieldChanged: the
            // suppression must not leak past the programmatic sync into genuine user interaction.
            await textField.Find("input").ChangeAsync(new ChangeEventArgs { Value = "user typed" });

            textField.Instance.Touched.Should().BeTrue();
            comp.Instance.FormFieldChangedEventArgs.Should().NotBeNull();
        }

        /// <summary>
        /// Changing the nested form fields value should set IsTouched
        /// </summary>
        [Test]
        public async Task FormIsTouchedAndNestedFormIsNotTouchedWhenParentFormFieldIsTouched()
        {
            var comp = Context.Render<FormIsTouchedNestedTest>();
            var formsComp = comp.FindComponents<MudForm>();
            var textCompFields = comp.FindComponents<MudTextField<string>>();
            var form = formsComp[0].Instance;
            var nestedForm = formsComp[1].Instance;

            // check initial state: form should not be touched
            form.IsTouched.Should().Be(false);
            nestedForm.IsTouched.Should().Be(false);
            // input a date, istouched should be true
            await textCompFields[0].Find("input").ChangeAsync("2001-01-31");
            form.IsTouched.Should().Be(true);
            nestedForm.IsTouched.Should().Be(false);

            //reset should set touched to false
            await comp.InvokeAsync(() => form.ResetAsync());
            form.IsTouched.Should().Be(false);
            nestedForm.IsTouched.Should().Be(false);

            // clear value to null
            await textCompFields[0].Find("input").ChangeAsync("value is changed");
            form.IsTouched.Should().Be(true);
            nestedForm.IsTouched.Should().Be(false);

            //reset validation should not reset touched state
            await comp.InvokeAsync(() => form.ResetValidationAsync());
            form.IsTouched.Should().Be(true);
            nestedForm.IsTouched.Should().Be(false);
        }

        /// <summary>
        /// Changing the nested form fields value should set IsTouched to true on parent form
        /// </summary>
        [Test]
        public async Task FormIsUnTouchedWhenNestedFormTouched()
        {
            var comp = Context.Render<FormIsTouchedNestedTest>();
            var formsComp = comp.FindComponents<MudForm>();
            var textCompFields = comp.FindComponents<MudTextField<string>>();
            var dateCompFields = comp.FindComponents<MudDatePicker>();
            var form = formsComp[0].Instance;
            var nestedForm = formsComp[1].Instance;
            var nestedFormDateField = dateCompFields[1].Instance;

            // check initial state: form should not be touched
            form.IsTouched.Should().Be(false);
            nestedForm.IsTouched.Should().Be(false);
            // input a date into the OUTER form's date picker (textCompFields[1] is that picker's inner
            // input); only the outer form becomes touched. The nested form stays untouched - previously it
            // appeared touched only because its date picker was erroneously marked touched on initial load
            // by its bound value (#13246/#13064), which this fix corrects.
            await textCompFields[1].Find("input").ChangeAsync("2001-01-31");
            form.IsTouched.Should().Be(true);
            nestedForm.IsTouched.Should().Be(false);

            //reset should set touched to false
            await comp.InvokeAsync(() => form.ResetAsync());
            form.IsTouched.Should().Be(false);
            nestedForm.IsTouched.Should().Be(false);

            // clear value to null
            await textCompFields[3].Find("input").ChangeAsync("value is changed");
            form.IsTouched.Should().Be(false);
            nestedForm.IsTouched.Should().Be(true);

            //reset validation should not reset touched state
            await comp.InvokeAsync(() => nestedFormDateField.ResetValidationAsync());
            form.IsTouched.Should().Be(false);
            nestedForm.IsTouched.Should().Be(true);
        }

        /// <summary>
        /// Calling ResetTouched should set the IsTouched property to false
        /// </summary>
        [Test]
        public async Task FormIsTouchedReset()
        {
            var comp = Context.Render<FormIsTouchedTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var dateComp = comp.FindComponent<MudDatePicker>();
            // check initial state: form should not be touched
            form.IsTouched.Should().Be(false);
            // input a date, isTouched should be true
            await dateComp.Find("input").ChangeAsync("2001-01-31");
            form.IsTouched.Should().Be(true);

            // resetTouched should set the IsTouched property to default(false)
            await comp.InvokeAsync(() => form.ResetTouched());
            form.IsTouched.Should().Be(false);
        }

        /// <summary>
        /// Custom validation func should be called to determine whether or not a form value is good
        /// </summary>
        [Test]
        public async Task FormValidationTest1()
        {
            var validationFunc = new Func<string, bool>(x => x?.StartsWith("Marilyn") == true);
            var comp = Context.Render<FormValidationTest>(parameters => parameters.Add(p => p.Validation, validationFunc));
            var form = comp.FindComponent<MudForm>().Instance;
            var textFieldcomp = comp.FindComponent<MudTextField<string>>();
            var textField = textFieldcomp.Instance;
            // check initial state: form should not be valid, but text field does not display an error initially!
            form.IsValid.Should().Be(false);
            textField.GetState(x => x.Error).Should().BeFalse();
            textField.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            // this rock star starts with Marilyn
            await textFieldcomp.Find("input").ChangeAsync("Marilyn Manson");
            form.IsValid.Should().Be(true);
            form.Errors.Length.Should().Be(0);
            textField.GetState(x => x.Error).Should().BeFalse();
            textField.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            // this rock star doesn't start with Marilyn
            await textFieldcomp.Find("input").ChangeAsync("Kurt Cobain");
            form.IsValid.Should().Be(false);
            form.Errors.Length.Should().Be(1);
            textField.GetState(x => x.Error).Should().BeTrue();
            textField.GetState(x => x.ErrorText).Should().Be("Invalid");

            // note: this logic is invalid, so it was removed. Validation funcs are always called
            // the validation func must validate non-required empty fields as valid.
            //
            //// value is not required, so don't call the validation func on empty text
            //await comp.InvokeAsync(() => textField.ReadValue = "");
            //form.IsValid.Should().Be(true);
            //form.Errors.Length.Should().Be(0);
            //textField.Error.Should().BeFalse();
            //textField.GetState(x => x.ErrorText).Should().BeNullOrEmpty();

            // ok, not a rock star, but a star nonetheless
            await textFieldcomp.Find("input").ChangeAsync("Marilyn Monroe");
            form.IsValid.Should().Be(true);
            form.Errors.Length.Should().Be(0);
            textField.GetState(x => x.Error).Should().BeFalse();
            textField.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
        }

        /// <summary>
        /// Custom validation func should be called to determine whether or not a form value is good
        /// </summary>
        [Test]
        public async Task FormValidationTest2()
        {
            var validationFunc = new Func<string, string>(s =>
            {
                if (!(s.StartsWith("Marilyn") || s.EndsWith("Manson")))
                {
                    return "Not a star!";
                }

                return null;
            });
            var comp = Context.Render<FormValidationTest>(parameters => parameters.Add(p => p.Validation, validationFunc));
            var form = comp.FindComponent<MudForm>().Instance;
            var textFieldcomp = comp.FindComponent<MudTextField<string>>();
            form.IsValid.Should().Be(false);
            await textFieldcomp.Find("input").ChangeAsync("Marilyn Manson");
            form.IsValid.Should().Be(true);
            // this one might not be a star, but our custom validation func deems him valid nonetheless
            await textFieldcomp.Find("input").ChangeAsync("Charles Manson");
            form.IsValid.Should().Be(true);

            // note: this logic is invalid, so it was removed. Validation funcs are always called
            // the validation func must validate non-required empty fields as valid.
            //
            //// value is not required, so don't call the validation func on empty text
            //await comp.InvokeAsync(() => textField.ReadValue = "");
            //form.IsValid.Should().Be(true);

            // clearly a star
            await textFieldcomp.Find("input").ChangeAsync("Marilyn Monroe");
            form.IsValid.Should().Be(true);
            // not a star according to our validation func
            await textFieldcomp.Find("input").ChangeAsync("Manson Marilyn");
            form.IsValid.Should().Be(false);
        }

        /// <summary>
        /// Reset() should reset the input components of the form
        /// </summary>
        [Test]
        public async Task FormValidationTest3()
        {
            var comp = Context.Render<FormValidationTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var textFieldcomp = comp.FindComponent<MudTextField<string>>();
            var textField = textFieldcomp.Instance;
            form.IsValid.Should().Be(false);
            await textFieldcomp.Find("input").ChangeAsync("Some value");
            form.IsValid.Should().Be(true);
            // calling Reset() should reset the textField's value
            await comp.InvokeAsync(() => form.ResetAsync());
            textField.ReadValue.Should().Be(null);
            textField.ReadText.Should().Be(null);
            form.IsValid.Should().Be(false); // because we did reset validation state as a side-effect.
        }

        /// <summary>
        /// An older failed validation cannot overwrite a newer valid value.
        /// </summary>
        [Test]
        [CancelAfter(5000)]
        public async Task FormAsyncValidation()
        {
            var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var pending = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            Task<string> Validate(string value)
            {
                if (value != "pending")
                    return Task.FromResult(value == "bad" ? "invalid" : null);

                started.TrySetResult();
                return pending.Task;
            }

            var comp = Context.Render<FormValidationTest>(p => p.Add(x => x.Validation, (Func<string, Task<string>>)Validate));
            var field = comp.FindComponent<MudTextField<string>>();
            await field.Find("input").ChangeAsync("bad");
            field.Instance.ValidationErrors.Should().Equal("invalid");

            var token = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
            var older = field.Find("input").ChangeAsync("pending");
            await started.Task.WaitAsync(token);
            await field.Find("input").ChangeAsync("valid");
            field.Instance.ValidationErrors.Should().BeEmpty();

            pending.SetResult("stale error");
            await older.WaitAsync(token);
            field.Instance.ValidationErrors.Should().BeEmpty();
            field.Instance.GetState(x => x.Value).Should().Be("valid");
        }

        /// <summary>
        /// Validate that text typed during async validation of a component won't swallow user input on re-render.
        /// </summary>
        [Test]
        public async Task FormAsyncValidationWithFieldChangedSubscriber()
        {
            var comp = Context.Render<FormFieldChangedSubTest>();
            var textField = comp.FindComponent<MudTextField<string>>().Instance;
            // Debounce commits and validation re-render off the test thread, which can replace the input's event handler between a Find and the event dispatch.
            // Looking up the input and dispatching on the renderer makes the two atomic.
            Task InputAsync(string text) => comp.InvokeAsync(() => comp.Find("input").InputAsync(text));
            await InputAsync("test");
            // trigger validation
            await Task.Delay(comp.Instance.DebounceInterval);
            // imitate "typing in progress" by extending the debounce interval until the async validation terminates
            var elapsedTime = 0;
            var currentText = "test";
            while (elapsedTime < comp.Instance.AsyncTaskDelay)
            {
                var delay = comp.Instance.DebounceInterval / 2;
                currentText += "a";
                await InputAsync(currentText);
                await Task.Delay(delay);
                elapsedTime += delay;
            }
            // after the final debounce, the value should be updated without swallowing any user input
            await comp.WaitForAssertionAsync(() =>
            {
                textField.ReadValue.Should().Be(currentText);
                textField.ReadText.Should().Be(currentText);
            });
        }

        /// <summary>
        /// #12790: After changing any of the textfields with a For expression the corresponding chip should show a change message after the textfield blurred.
        /// </summary>
        [Test]
        public async Task EditFormOnFieldChanged_BlurWithoutValueChange_ShouldNotNotify()
        {
            var comp = Context.Render<EditFormOnFieldChangedTest>();
            var chips = comp.FindAll("span.mud-chip-content");
            chips.Count.Should().Be(3);

            await comp.FindAll("input")[0].BlurAsync();

            chips = comp.FindAll("span.mud-chip-content");
            chips[0].TextContent.Trim().Should().EndWith("not changed");
            chips[1].TextContent.Trim().Should().EndWith("not changed");
            chips[2].TextContent.Trim().Should().EndWith("not changed");
        }

        /// <summary>
        /// After changing any of the textfields with a For expression the corresponding chip should show a change message after the textfield blurred.
        /// </summary>
        /// <returns></returns>
        [Test]
        public async Task EditFormOnFieldChanged()
        {
            var comp = Context.Render<EditFormOnFieldChangedTest>();
            var textFields = comp.FindAll("input");
            textFields.Count.Should().Be(3);
            var chips = comp.FindAll("span.mud-chip-content");
            chips.Count.Should().Be(3);
            foreach (var chip in chips)
            {
                chip.TextContent.Trim().Should().EndWith("not changed");
            }

            await comp.FindAll("input")[0].ChangeAsync(new ChangeEventArgs() { Value = "asdf" });
            await comp.FindAll("input")[0].BlurAsync();
            comp.FindComponents<MudTextField<string>>()[0].Instance.ReadText.Should().Be("asdf");
            comp.FindAll("span.mud-chip-content")[0].TextContent.Trim().Should().Be("Field1 changed");
            comp.FindAll("span.mud-chip-content")[1].TextContent.Trim().Should().EndWith("not changed");
            comp.FindAll("span.mud-chip-content")[2].TextContent.Trim().Should().EndWith("not changed");
            await comp.FindAll("input")[1].ChangeAsync(new ChangeEventArgs() { Value = "yxcv" });
            await comp.FindAll("input")[1].BlurAsync();
            comp.FindComponents<MudTextField<string>>()[1].Instance.ReadText.Should().Be("yxcv");
            comp.FindAll("span.mud-chip-content")[0].TextContent.Trim().Should().Be("Field1 changed");
            comp.FindAll("span.mud-chip-content")[1].TextContent.Trim().Should().EndWith("not changed", "Because it has no For, so the change can not be forwarded to the edit context for lack of a FieldIdentifier");
            comp.FindAll("span.mud-chip-content")[2].TextContent.Trim().Should().EndWith("not changed");
            await comp.FindAll("input")[2].ChangeAsync(new ChangeEventArgs() { Value = "qwer" });
            await comp.FindAll("input")[2].BlurAsync();
            comp.FindComponents<MudTextField<string>>()[2].Instance.ReadText.Should().Be("qwer");
            comp.FindAll("span.mud-chip-content")[0].TextContent.Trim().Should().Be("Field1 changed");
            comp.FindAll("span.mud-chip-content")[1].TextContent.Trim().Should().EndWith("not changed");
            comp.FindAll("span.mud-chip-content")[2].TextContent.Trim().Should().EndWith("Field3 changed");
        }

        /// <summary>
        /// #12406: an empty Required MudSelect under an EditForm/DataAnnotationsValidator fails validation on submit and shows the error, like other inputs.
        /// </summary>
        [Test]
        public async Task EditForm_RequiredSelect_EmptySubmit_IsInvalidAndShowsError()
        {
            var comp = Context.Render<EditFormRequiredSelectTest>();
            var select = comp.FindComponent<MudSelect<int?>>().Instance;

            await comp.Find("button[type=submit]").ClickAsync();

            comp.Instance.InvalidSubmits.Should().Be(1);
            comp.Instance.ValidSubmits.Should().Be(0);
            select.HasErrors.Should().BeTrue("an empty required select fails EditForm validation on submit (#12406)");
        }

        /// <summary>
        /// #11946: selecting a value in a Required MudAutocomplete inside a MudForm updates the form to touched and valid.
        /// </summary>
        [Test]
        public async Task MudForm_AutocompleteSelection_UpdatesFormValidity()
        {
            var comp = Context.Render<FormAutocompleteRequiredTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var autocomplete = comp.FindComponent<MudAutocomplete<string>>();

            form.IsValid.Should().BeFalse();

            await autocomplete.Find("div.mud-input-control").FocusAsync();
            await autocomplete.Find("input").InputAsync(new ChangeEventArgs { Value = "Al" });
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-list-item").Count.Should().BeGreaterThan(0));
            await comp.FindAll("div.mud-list-item")[0].ClickAsync();

            await comp.WaitForAssertionAsync(() =>
            {
                form.IsTouched.Should().BeTrue("typing then selecting is a user interaction (#11946)");
                form.IsValid.Should().BeTrue("selecting a valid value makes the required form valid (#11946)");
            });
        }

        /// <summary>
        /// #6127: a MudTextField with For under an EditContext raises OnFieldChanged exactly once per change, including the second and later changes.
        /// </summary>
        [Test]
        public async Task EditForm_FieldChange_RaisesOnFieldChangedOncePerChange()
        {
            var comp = Context.Render<FormRequiredValidationEditContextTest>();

            await comp.FindAll("input")[0].ChangeAsync(new ChangeEventArgs { Value = "first" });
            comp.Instance.FieldChangedCount.Should().Be(1, "the first change raises OnFieldChanged once");

            await comp.FindAll("input")[0].ChangeAsync(new ChangeEventArgs { Value = "second" });
            comp.Instance.FieldChangedCount.Should().Be(2, "the second change raises OnFieldChanged once more, not twice (#6127)");
        }

        /// <summary>
        /// #13381: blurring an empty required field under an EditContext validates it (both [Required] via For and the Required parameter) without dirtying the form or firing OnFieldChanged (the #12790 contract).
        /// </summary>
        [Test]
        public async Task EditForm_BlurEmptyRequiredField_Validates_WithoutDirtying()
        {
            var comp = Context.Render<FormRequiredValidationEditContextTest>();
            var textFields = comp.FindComponents<MudTextField<string>>();
            var nameField = textFields[0].Instance;   // guarded by data-annotation [Required]
            var otherField = textFields[1].Instance;  // guarded by the component's Required parameter

            nameField.HasErrors.Should().BeFalse();
            otherField.HasErrors.Should().BeFalse();

            // Blur the empty [Required] (data-annotation) field. The error state is applied via
            // EditContext.OnValidationStateChanged (async), so wait for it.
            await comp.FindAll("input")[0].BlurAsync();
            await comp.WaitForAssertionAsync(() =>
            {
                nameField.HasErrors.Should().BeTrue("blurring an empty [Required] field under an EditContext should validate it (#13381)");
                nameField.GetState(x => x.ErrorText).Should().Be("Name is required");
            });

            // Blur the empty component-Required field (no data-annotation).
            await comp.FindAll("input")[1].BlurAsync();
            await comp.WaitForAssertionAsync(() =>
            {
                otherField.HasErrors.Should().BeTrue("blurring an empty Required field under an EditContext should validate it (#13381)");
                otherField.GetState(x => x.ErrorText).Should().Be("Other is required");
            });

            // #12790: blur must not dirty the form nor fire OnFieldChanged.
            comp.Instance.EditContext.IsModified().Should().BeFalse("blur validation must not mark the form dirty (#12790)");
            comp.Instance.FieldChangedCount.Should().Be(0, "blur validation must not fire OnFieldChanged (#12790)");
        }

        /// <summary>
        /// #13381: after a blur-triggered required error, entering a valid value clears it.
        /// </summary>
        [Test]
        public async Task EditForm_BlurRequired_ThenValidInput_ClearsError()
        {
            var comp = Context.Render<FormRequiredValidationEditContextTest>();
            var nameField = comp.FindComponents<MudTextField<string>>()[0].Instance;

            await comp.FindAll("input")[0].BlurAsync();
            await comp.WaitForAssertionAsync(() => nameField.HasErrors.Should().BeTrue());

            await comp.FindAll("input")[0].ChangeAsync(new ChangeEventArgs { Value = "Sam" });
            await comp.WaitForAssertionAsync(() => nameField.HasErrors.Should().BeFalse("a valid value clears the blur-triggered required error (#13381)"));
        }

        /// <summary>
        /// #13381: a blur-staged message must not duplicate the external validator's message on submit.
        /// </summary>
        [Test]
        public async Task EditForm_BlurThenSubmit_NoDuplicateMessage()
        {
            var comp = Context.Render<FormRequiredValidationEditContextTest>();
            var editContext = comp.Instance.EditContext;

            await comp.FindAll("input")[0].BlurAsync();

            // Simulate submit: full-form validation runs the external DataAnnotationsValidator.
            (await editContext.ValidateAsync()).Should().BeFalse();
            editContext.GetValidationMessages().Count(m => m == "Name is required")
                .Should().Be(1, "the blur-staged message must be handed back to the external validator, not duplicated (#13381)");
        }

        /// <summary>
        /// #13381: blurring after a failed submit must not duplicate the external validator's message (would double in a ValidationSummary).
        /// </summary>
        [Test]
        public async Task EditForm_SubmitThenBlur_NoDuplicateMessage()
        {
            var comp = Context.Render<FormRequiredValidationEditContextTest>();
            var editContext = comp.Instance.EditContext;

            (await editContext.ValidateAsync()).Should().BeFalse();
            editContext.GetValidationMessages().Count(m => m == "Name is required").Should().Be(1);

            // The external message is still in its store; blur must defer to it instead of staging a copy.
            await comp.FindAll("input")[0].BlurAsync();
            await comp.WaitForAssertionAsync(() =>
            {
                editContext.GetValidationMessages().Count(m => m == "Name is required").Should().Be(1);
                comp.FindComponents<MudTextField<string>>()[0].Instance.HasErrors.Should().BeTrue();
            });
        }

        /// <summary>
        /// #13381: ResetValidationAsync clears a blur-staged message so it can't resurface on the next validation-state notification.
        /// </summary>
        [Test]
        public async Task EditForm_ResetValidation_ClearsStagedMessage()
        {
            var comp = Context.Render<FormRequiredValidationEditContextTest>();
            var nameField = comp.FindComponents<MudTextField<string>>()[0].Instance;

            await comp.FindAll("input")[0].BlurAsync();
            await comp.WaitForAssertionAsync(() => nameField.HasErrors.Should().BeTrue());

            await comp.InvokeAsync(() => nameField.ResetValidationAsync());
            nameField.HasErrors.Should().BeFalse();

            // A validation-state event from another field must not resurrect the reset error.
            await comp.FindAll("input")[1].BlurAsync();
            await comp.WaitForAssertionAsync(() =>
            {
                nameField.HasErrors.Should().BeFalse();
                comp.Instance.EditContext.GetValidationMessages().Should().NotContain("Name is required");
            });
        }

        /// <summary>
        /// #12732/#4593: when a component has no validation source of its own, Error/ErrorText are consumer-managed and a validate pass (here a value change) must not wipe them.
        /// </summary>
        [Test]
        public async Task ValidateValue_KeepsConsumerManagedError_WhenNoValidationSource()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(x => x.Error, true)
                .Add(x => x.ErrorText, "consumer error"));
            var textField = comp.Instance;

            textField.GetState(x => x.Error).Should().BeTrue();

            // A value change runs ValidateValue; with no Validation/Required/For it produces no errors of its own.
            await comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "hello" });

            textField.GetState(x => x.Error).Should().BeTrue("a validate pass must not clobber a consumer-managed Error (#12732)");
            textField.GetState(x => x.ErrorText).Should().Be("consumer error");
            textField.HasErrors.Should().BeTrue();
        }

        /// <summary>
        /// #11244: selecting an option must not clear an Error the consumer manages on a MudSelect with no validation source.
        /// </summary>
        [Test]
        public async Task MudSelect_KeepsConsumerManagedError_OnSelection()
        {
            var comp = Context.Render<MudSelect<string>>(parameters => parameters
                .Add(x => x.Error, true)
                .Add(x => x.ErrorText, "consumer error")
                .AddChildContent<MudSelectItem<string>>(item => item.Add(x => x.Value, "1"))
                .AddChildContent<MudSelectItem<string>>(item => item.Add(x => x.Value, "2")));
            var select = comp.Instance;

            select.GetState(x => x.Error).Should().BeTrue();

            await comp.InvokeAsync(() => select.SelectOption("2"));

            select.GetState(x => x.Error).Should().BeTrue("selecting an option must not clobber a consumer-managed Error (#11244)");
            select.GetState(x => x.ErrorText).Should().Be("consumer error");
        }

        /// <summary>
        /// The consumer-error guard must still let a component clear its own error: a conversion error set on a bad edit is cleared once the value is corrected, even though no validation source remains configured.
        /// </summary>
        [Test]
        public async Task ValidateValue_ClearsOwnConversionError_AfterCorrection()
        {
            var comp = Context.Render<MudTextField<int?>>(parameters => parameters
                .Add(x => x.Value, 5));
            var textField = comp.Instance;

            await comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "not a number" });
            textField.HasErrors.Should().BeTrue("an unparseable edit is a conversion error");

            await comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "10" });
            textField.HasErrors.Should().BeFalse("correcting the value must clear the component's own error");
        }

        /// <summary>
        /// A For whose target property carries no ValidationAttribute is not a validation source (the attribute enumerable is non-null but empty), so a consumer-managed Error must still survive a validate pass.
        /// </summary>
        [Test]
        public async Task ValidateValue_KeepsConsumerManagedError_WhenForHasNoValidationAttributes()
        {
            var model = new { data = "asdf" };
            Expression<Func<string>> expression = () => model.data;
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(x => x.Error, true)
                .Add(x => x.ErrorText, "consumer error")
                .Add(x => x.For, expression));
            var textField = comp.Instance;

            textField.GetState(x => x.Error).Should().BeTrue();

            await comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "hello" });

            textField.GetState(x => x.Error).Should().BeTrue("a For without validation attributes is not a validation source (#13415 review)");
            textField.GetState(x => x.ErrorText).Should().Be("consumer error");
        }

        /// <summary>
        /// #13389: selecting a value in a Required MudSelect (wrapped by a one-way forwarding component) marks the field touched and the form valid on the first selection.
        /// </summary>
        [Test]
        public async Task MudForm_FirstSelectionOnWrappedRequiredSelect_MarksTouchedAndValid()
        {
            var comp = Context.Render<FormWrappedRequiredSelectTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var select = comp.FindComponent<MudSelect<string>>().Instance;

            form.IsValid.Should().BeFalse();

            await comp.Find("div.mud-input-control").MouseDownAsync();
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-list-item").Count.Should().BeGreaterThan(0));
            await comp.FindAll("div.mud-list-item")[0].ClickAsync();

            await comp.WaitForAssertionAsync(() =>
            {
                select.Touched.Should().BeTrue("the first selection is a user interaction and must touch the field (#13389)");
                form.IsValid.Should().BeTrue("selecting a value in the only required field makes the form valid (#13389)");
            });
        }

        /// <summary>
        /// #13381: on submit the external validators own the verdict; a blur-staged component-Required error must not linger as stale display.
        /// </summary>
        [Test]
        public async Task EditForm_SubmitWithComponentRequiredError_ReconcilesDisplay()
        {
            var comp = Context.Render<FormRequiredValidationEditContextTest>();
            var otherField = comp.FindComponents<MudTextField<string>>()[1].Instance;

            await comp.FindAll("input")[0].ChangeAsync(new ChangeEventArgs { Value = "Sam" });
            await comp.FindAll("input")[1].BlurAsync();
            await comp.WaitForAssertionAsync(() => otherField.HasErrors.Should().BeTrue());

            (await comp.Instance.EditContext.ValidateAsync()).Should().BeTrue("only external validators decide the submit verdict");
            await comp.WaitForAssertionAsync(() => otherField.HasErrors.Should().BeFalse("the staged error must be reconciled, not left as a stale display"));
        }

        /// <summary>
        /// #13381: emptying a field guarded only by the Required parameter keeps its error, though external validators say nothing.
        /// </summary>
        [Test]
        public async Task EditForm_ComponentRequired_EmptiedValue_ShowsError()
        {
            var comp = Context.Render<FormRequiredValidationEditContextTest>();
            var otherField = comp.FindComponents<MudTextField<string>>()[1].Instance;

            await comp.FindAll("input")[1].ChangeAsync(new ChangeEventArgs { Value = "x" });
            otherField.HasErrors.Should().BeFalse();

            await comp.FindAll("input")[1].ChangeAsync(new ChangeEventArgs { Value = "" });
            await comp.WaitForAssertionAsync(() => otherField.HasErrors.Should().BeTrue());
            otherField.GetState(x => x.ErrorText).Should().Be("Other is required");
        }

        /// <summary>
        /// #13381: staged state must not outlive a removed cascaded EditContext; the next value change must not throw.
        /// </summary>
        [Test]
        public async Task EditForm_EditContextRemovedAfterBlur_DoesNotThrow()
        {
            var comp = Context.Render<FormEditContextRemovedTest>();
            var field = comp.FindComponent<MudTextField<string>>().Instance;

            // Blur the empty Required field so it stages an error against the cascaded EditContext.
            await comp.Find("input").BlurAsync();
            await comp.WaitForAssertionAsync(() => field.HasErrors.Should().BeTrue());

            // Remove the cascaded EditContext while the field stays alive.
            await comp.InvokeAsync(() => comp.Instance.RemoveEditContext());

            // A later value change once ran EditContext!.GetValidationMessages on the now-null context (NRE).
            await comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "Sam" });
            field.HasErrors.Should().BeFalse();
        }

        /// <summary>
        /// #13381: disposing a field that staged a blur error refreshes the ValidationSummary instead of leaving it stale.
        /// </summary>
        [Test]
        public async Task EditForm_DisposeFieldWithStagedError_RefreshesValidationSummary()
        {
            var comp = Context.Render<FormDisposedFieldValidationSummaryTest>();

            await comp.Find("input").BlurAsync();
            await comp.WaitForAssertionAsync(() =>
                comp.FindAll("li.validation-message").Select(x => x.TextContent).Should().Contain("Name is required"));

            // Removing the field disposes it; its staged message must not linger in the summary.
            await comp.InvokeAsync(() => comp.Instance.HideField());
            await comp.WaitForAssertionAsync(() =>
                comp.FindAll("li.validation-message").Should().BeEmpty("disposing the field must refresh the summary (#13381)"));
        }

        /// <summary>
        /// Removing a required field that failed validation makes the form valid again and clears its error, without revalidating (#14409).
        /// </summary>
        [TestCase(300)]
        [TestCase(0)]
        public async Task Form_RemoveInvalidRequiredField_RefreshesValidity(int validationDelay)
        {
            var timeProvider = Context.AddFakeTimeProvider();
            var comp = Context.Render<MudForm>(parameters => parameters
                .Add(x => x.ValidationDelay, validationDelay)
                .Add(x => x.ChildContent, RequiredField("Reason", "Reason is required")));
            var form = comp.Instance;
            await comp.InvokeAsync(form.ValidateAsync);
            form.IsValid.Should().BeFalse();
            form.Errors.Should().Equal("Reason is required");

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.ChildContent, (RenderFragment)(_ => { })));
            timeProvider.Advance(TimeSpan.FromMilliseconds(validationDelay));

            await comp.WaitForAssertionAsync(() => form.IsValid.Should().BeTrue());
            form.Errors.Should().BeEmpty();
        }

        /// <summary>
        /// Removing an optional field without errors does not trigger a form evaluation.
        /// </summary>
        [Test]
        public async Task Form_RemoveOptionalValidField_DoesNotRaiseErrorsChanged()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            var errorsChangedCount = 0;
            var comp = Context.Render<MudForm>(parameters => parameters
                .Add(x => x.ErrorsChanged, (string[] _) => errorsChangedCount++)
                .Add(x => x.ChildContent, (RenderFragment)(builder =>
                {
                    builder.OpenComponent<MudTextField<string>>(0);
                    builder.AddComponentParameter(1, nameof(MudTextField<string>.Label), "Note");
                    builder.CloseComponent();
                })));

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.ChildContent, (RenderFragment)(_ => { })));
            timeProvider.Advance(TimeSpan.FromMilliseconds(comp.Instance.ValidationDelay));

            errorsChangedCount.Should().Be(0);
        }

        /// <summary>
        /// Disposing a whole form with an invalid required field does not evaluate the form after it is gone.
        /// </summary>
        [Test]
        public async Task Form_Dispose_DoesNotEvaluateRemovedFields()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            var isValidChanges = new List<bool>();
            var comp = Context.Render<MudForm>(parameters => parameters
                .Add(x => x.IsValidChanged, (bool valid) => isValidChanges.Add(valid))
                .Add(x => x.ChildContent, RequiredField("Reason", "Reason is required")));
            var form = comp.Instance;
            await comp.InvokeAsync(form.ValidateAsync);
            isValidChanges.Clear();

            await Context.DisposeComponentsAsync();
            timeProvider.Advance(TimeSpan.FromMilliseconds(form.ValidationDelay));

            isValidChanges.Should().BeEmpty();
        }

        /// <summary>
        /// Hiding a required field after a record is loaded from code updates IsValid but does not mark the form touched, although a masked field reports Touched after the load.
        /// </summary>
        [Test]
        public async Task Form_RemoveRequiredFieldAfterCodeLoad_KeepsIsTouched()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            var touchedChanges = new List<bool>();
            var comp = Context.Render<MudForm>(parameters => parameters
                .Add(x => x.IsTouchedChanged, (bool touched) => touchedChanges.Add(touched))
                .Add(x => x.ChildContent, ContactFields(loaded: false, showCompany: true)));
            var form = comp.Instance;

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.ChildContent, ContactFields(loaded: true, showCompany: true)));
            await comp.InvokeAsync(() => timeProvider.Advance(TimeSpan.FromMilliseconds(form.ValidationDelay)));
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.ChildContent, ContactFields(loaded: true, showCompany: false)));
            await comp.InvokeAsync(() => timeProvider.Advance(TimeSpan.FromMilliseconds(form.ValidationDelay)));

            await comp.WaitForAssertionAsync(() => form.IsValid.Should().BeTrue());
            form.IsTouched.Should().BeFalse("the user has not edited anything");
            touchedChanges.Should().BeEmpty();
        }

        /// <summary>
        /// Hiding the only touched required field updates IsValid but keeps IsTouched true, because removing a field is not a reset.
        /// </summary>
        [Test]
        public async Task Form_RemoveTouchedRequiredField_KeepsIsTouched()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            var touchedChanges = new List<bool>();
            var comp = Context.Render<MudForm>(parameters => parameters
                .Add(x => x.IsTouchedChanged, (bool touched) => touchedChanges.Add(touched))
                .Add(x => x.ChildContent, RequiredField("Reason", "Reason is required")));
            var form = comp.Instance;
            await comp.Find("input").ChangeAsync("Because");
            await comp.InvokeAsync(() => timeProvider.Advance(TimeSpan.FromMilliseconds(form.ValidationDelay)));
            await comp.WaitForAssertionAsync(() => form.IsTouched.Should().BeTrue());
            await comp.Find("input").ChangeAsync("");
            await comp.InvokeAsync(() => timeProvider.Advance(TimeSpan.FromMilliseconds(form.ValidationDelay)));
            await comp.WaitForAssertionAsync(() => form.IsValid.Should().BeFalse());

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.ChildContent, (RenderFragment)(_ => { })));
            await comp.InvokeAsync(() => timeProvider.Advance(TimeSpan.FromMilliseconds(form.ValidationDelay)));

            await comp.WaitForAssertionAsync(() => form.IsValid.Should().BeTrue());
            form.IsTouched.Should().BeTrue();
            touchedChanges.Should().Equal(true);
        }

        /// <summary>
        /// A field edit still waiting for the validation delay when its field is hidden recomputes IsTouched over the remaining fields, as before #14410.
        /// </summary>
        [Test]
        public async Task Form_RemoveFieldWithPendingEdit_RecomputesIsTouched()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            var comp = Context.Render<MudForm>(parameters => parameters
                .Add(x => x.ChildContent, RequiredField("Reason", "Reason is required")));
            var form = comp.Instance;

            await comp.Find("input").ChangeAsync("Because");
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.ChildContent, (RenderFragment)(_ => { })));
            await comp.InvokeAsync(() => timeProvider.Advance(TimeSpan.FromMilliseconds(form.ValidationDelay)));

            await comp.WaitForAssertionAsync(() => form.IsValid.Should().BeTrue());
            form.IsTouched.Should().BeFalse("no remaining field is touched");
        }

        /// <summary>
        /// Builds a contact section with a required name, a masked phone and an optional required company, empty or loaded with a record.
        /// </summary>
        private static RenderFragment ContactFields(bool loaded, bool showCompany) => builder =>
        {
            builder.OpenComponent<MudTextField<string>>(0);
            builder.AddComponentParameter(1, nameof(MudTextField<string>.Label), "Name");
            builder.AddComponentParameter(2, nameof(MudTextField<string>.Required), true);
            builder.AddComponentParameter(3, nameof(MudTextField<string>.Value), loaded ? "Ann" : null);
            builder.CloseComponent();
            builder.OpenComponent<MudTextField<string>>(4);
            builder.AddComponentParameter(5, nameof(MudTextField<string>.Label), "Phone");
            builder.AddComponentParameter(6, nameof(MudTextField<string>.Mask), new PatternMask("(000) 000-0000"));
            builder.AddComponentParameter(7, nameof(MudTextField<string>.Value), loaded ? "5551234567" : null);
            builder.CloseComponent();
            if (showCompany)
            {
                builder.OpenComponent<MudTextField<string>>(8);
                builder.AddComponentParameter(9, nameof(MudTextField<string>.Label), "Company");
                builder.AddComponentParameter(10, nameof(MudTextField<string>.Required), true);
                builder.AddComponentParameter(11, nameof(MudTextField<string>.Value), loaded ? "Acme" : null);
                builder.CloseComponent();
            }
        };

        /// <summary>
        /// Builds a required text field with the given label and required error.
        /// </summary>
        private static RenderFragment RequiredField(string label, string requiredError) => builder =>
        {
            builder.OpenComponent<MudTextField<string>>(0);
            builder.AddComponentParameter(1, nameof(MudTextField<string>.Label), label);
            builder.AddComponentParameter(2, nameof(MudTextField<string>.Required), true);
            builder.AddComponentParameter(3, nameof(MudTextField<string>.RequiredError), requiredError);
            builder.CloseComponent();
        };

        /// <summary>
        /// Based on error report. Clicking the checkbox should not influence the other form fields.
        /// </summary>
        [Test]
        public async Task FormWithCheckbox()
        {
            var comp = Context.Render<FormWithCheckBoxAndTextFieldsTest>();
            var textFields = comp.FindAll("input");
            textFields.Count.Should().Be(4); // three textfields, one checkbox
            // let's fill in some values
            await comp.FindAll("input")[0].ChangeAsync("Garfield");
            await comp.FindAll("input")[0].BlurAsync();
            await comp.FindAll("input")[1].ChangeAsync("Jon");
            await comp.FindAll("input")[1].BlurAsync();
            await comp.FindAll("input")[2].ChangeAsync("17"); // kg ;)
            await comp.FindAll("input")[2].BlurAsync();
            foreach (var tf in comp.FindComponents<MudTextField<string>>())
            {
                tf.Instance.ReadText.Should().NotBeNullOrEmpty();
            }

            comp.FindComponent<MudTextField<int>>().Instance.ReadValue.Should().Be(17);
            // then click the checkbox
            comp.FindComponent<MudCheckBox<bool>>().Instance.ReadValue.Should().Be(true);
            await comp.FindAll("input")[3].ChangeAsync(false); // it was on before
            comp.FindComponent<MudCheckBox<bool>>().Instance.ReadValue.Should().Be(false);
            // the text fields should be unchanged
            foreach (var tf in comp.FindComponents<MudTextField<string>>())
            {
                tf.Instance.ReadText.Should().NotBeNullOrEmpty();
            }

            comp.FindComponent<MudTextField<int>>().Instance.ReadValue.Should().Be(17);
        }

        /// <summary>
        /// Based on error report. Even without clicking the checkbox the form should
        /// be valid if the checkbox is not required.
        /// </summary>
        [Test]
        public void FormWithCheckboxTest2()
        {
            var comp = Context.Render<FormWithCheckBoxAndTextFieldsTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            form.IsValid.Should().BeTrue(because: "none of the fields are required");
        }

        /// <summary>
        /// Form should become valid as soon as all required fields are filled in correctly.
        /// </summary>
        [Test]
        public async Task Form_Should_BecomeValidIfUntouchedFieldsAreNotRequired()
        {
            var comp = Context.Render<FormValidationTest2>();
            var form = comp.FindComponent<MudForm>().Instance;
            form.IsValid.Should().BeFalse(because: "textfield is required");
            var textfield = comp.FindComponent<MudTextField<string>>();
            await textfield.Find("input").ChangeAsync("Moby Dick");
            form.IsValid.Should().BeTrue(because: "select is not required");
        }

        /// <summary>
        /// Form should become invalid as soon as an in-convertible value is entered.
        /// </summary>
        [Test]
        public async Task Form_Should_BecomeInValidWhenAConversionErrorOccurs()
        {
            var comp = Context.Render<FormConversionErrorTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            form.IsValid.Should().BeTrue();
            var textfield = comp.FindComponent<MudTextField<int>>();
            await textfield.Find("input").InputAsync("Not and int");
            form.IsValid.Should().BeFalse(because: "conversion error is forwarded to form");
            await textfield.Find("input").InputAsync("17");
            form.IsValid.Should().BeTrue(because: "conversion error is gone");
        }

        /// <summary>
        /// Testing the functionality of the MudForm example from the docs.
        /// </summary>
        [Test]
        public async Task MudFormExample()
        {
            var comp = Context.Render<FormValidationTest4>();
            var form = comp.FindComponent<MudForm>().Instance;
            await comp.FindComponent<MudForm>().SetParametersAndRenderAsync(parameters => parameters.Add(x => x.ValidationDelay, 0));
            await comp.WaitForAssertionAsync(() => form.IsValid.Should().BeFalse(because: "it contains required fields that are not filled out"));
            var buttons = comp.FindComponents<MudButton>();
            // click validate button
            var validateButton = buttons[1];
            await validateButton.Find("button").ClickAsync();
            var textfields = comp.FindComponents<MudTextField<string>>();
            await comp.WaitForAssertionAsync(() => textfields[0].Instance.HasErrors.Should().BeTrue());
            textfields[0].Instance.GetState(x => x.ErrorText).Should().Be("User name is required!");
            await comp.WaitForAssertionAsync(() => textfields[1].Instance.HasErrors.Should().BeTrue());
            textfields[1].Instance.GetState(x => x.ErrorText).Should().Be("Email is required!");
            await comp.WaitForAssertionAsync(() => textfields[2].Instance.HasErrors.Should().BeTrue());
            textfields[2].Instance.GetState(x => x.ErrorText).Should().Be("Password is required!");
            var checkbox = comp.FindComponent<MudCheckBox<bool>>();
            await comp.WaitForAssertionAsync(() => checkbox.Instance.HasErrors.Should().BeTrue());
            checkbox.Instance.GetState(x => x.ErrorText).Should().Be("You must agree");
            // click reset validation
            var resetValidationButton = buttons[3];
            await resetValidationButton.Find("button").ClickAsync();
            await comp.WaitForStateAsync(() => form.Errors.Length == 0);
            await comp.WaitForAssertionAsync(() => textfields[0].Instance.HasErrors.Should().BeFalse());
            textfields[0].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            await comp.WaitForAssertionAsync(() => textfields[1].Instance.HasErrors.Should().BeFalse());
            textfields[1].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            await comp.WaitForAssertionAsync(() => textfields[2].Instance.HasErrors.Should().BeFalse());
            textfields[2].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            await comp.WaitForAssertionAsync(() => checkbox.Instance.HasErrors.Should().BeFalse());
            checkbox.Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            // fill in the form to make it valid
            await textfields[0].Find("input").ChangeAsync("Rick Sanchez");
            await textfields[1].Find("input").ChangeAsync("rick.sanchez@citadel-of-ricks.com");
            await textfields[2].Find("input").ChangeAsync("Wabalabadubdub1234!");
            await textfields[3].Find("input").ChangeAsync("Wabalabadubdub1234!");
            await checkbox.Find("input").ChangeAsync(true);
            // #13421: the required radio group must actually be selected for the form to be valid (it was previously satisfied only by being touched-but-empty).
            await comp.Find("input[type=radio]").ClickAsync();
            await comp.WaitForAssertionAsync(() => form.IsValid.Should().BeTrue());
            await comp.WaitForStateAsync(() => form.Errors.Length == 0);
            // click reset
            var resetButton = buttons[2];
            await resetButton.Find("button").ClickAsync();
            await comp.WaitForStateAsync(() => form.Errors.Length == 0);
            await comp.WaitForAssertionAsync(() => textfields[0].Instance.HasErrors.Should().BeFalse());
            textfields[0].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            textfields[0].Instance.ReadText.Should().BeNullOrEmpty();
            await comp.WaitForAssertionAsync(() => textfields[1].Instance.HasErrors.Should().BeFalse());
            textfields[1].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            textfields[1].Instance.ReadText.Should().BeNullOrEmpty();
            await comp.WaitForAssertionAsync(() => textfields[2].Instance.HasErrors.Should().BeFalse());
            textfields[2].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            textfields[2].Instance.ReadText.Should().BeNullOrEmpty();
            await comp.WaitForAssertionAsync(() => checkbox.Instance.HasErrors.Should().BeFalse());
            checkbox.Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            await comp.WaitForAssertionAsync(() => checkbox.Instance.ReadValue.Should().BeFalse());
            // TODO: fill out the form with errors, field after field, check how fields get validation errors after blur
        }

        /// <summary>
        /// #11540: an input nested inside a MudRadioGroup must register with the surrounding MudForm.
        /// </summary>
        [Test]
        public async Task FormRadioGroup_NestedInput_ParticipatesInValidation()
        {
            var comp = Context.Render<FormRadioGroupNestedInputTest>();
            var form = comp.FindComponent<MudFormTestable>().Instance;

            form.IsValid.Should().BeFalse("the nested required text field must count against form validity (#11540)");

            await comp.InvokeAsync(form.ValidateAsync);
            form.Errors.Should().Contain("Detail is required");

            await comp.Find("input[type=text]").ChangeAsync(new ChangeEventArgs { Value = "some detail" });
            await comp.InvokeAsync(form.ValidateAsync);
            form.IsValid.Should().BeTrue();
            form.Errors.Should().BeEmpty();
        }

        /// <summary>
        /// #11540 guard: radios must still not register with the form (#9472); only the group and the nested input do.
        /// </summary>
        [Test]
        public async Task FormRadioGroup_RadioSelection_DoesNotRegisterRadiosWithForm()
        {
            var comp = Context.Render<FormRadioGroupNestedInputTest>();
            var form = comp.FindComponent<MudFormTestable>().Instance;

            await comp.Find("input[type=radio]").ClickAsync();

            comp.Instance.FieldChangedFieldTypes.Should().NotContain("MudRadio`1",
                "radios participate through their group, not as form fields themselves");

            // Assert registration directly - a click cannot reveal it (the radio's own
            // FieldChanged is unreachable from markup even when wrongly registered).
            var registeredTypes = form.FormControls.Select(c => c.GetType()).ToList();
            registeredTypes.Should().NotContain(typeof(MudRadio<string>));
            registeredTypes.Should().Contain(typeof(MudRadioGroup<string>));
            registeredTypes.Should().Contain(typeof(MudTextField<string>), "the nested input registers (#11540)");
        }

        /// <summary>
        /// Setting the required radiogroup value should set IsValid true
        /// Clearing the value of a required radiogroup should set form's IsValid to false.
        /// </summary>
        [Test]
        public async Task FormWithRadioGroupIsValid()
        {
            var localizer = Context.Services.GetRequiredService<InternalMudLocalizer>();
            var comp = Context.Render<FormWithRadioGroupTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var radioGroupcomp = comp.FindComponent<MudRadioGroup<string>>();
            var radioGroup = radioGroupcomp.Instance;
            // check initial state: form should not be valid
            form.IsValid.Should().Be(false);
            radioGroup.GetState(x => x.Error).Should().BeFalse();
            radioGroup.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            // click on first radio: form should be valid now
            await radioGroupcomp.Find("input").ClickAsync();
            form.IsValid.Should().Be(true);
            form.Errors.Length.Should().Be(0);
            radioGroup.GetState(x => x.Error).Should().BeFalse();
            radioGroup.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            // clear selection
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Selected, null));
            form.IsValid.Should().Be(false);
            form.Errors.Length.Should().Be(1);
            form.Errors[0].Should().Be(localizer[LanguageResource.MudFormComponent_Required]);
            radioGroup.GetState(x => x.Error).Should().BeTrue();
            radioGroup.GetState(x => x.ErrorText).Should().Be(localizer[LanguageResource.MudFormComponent_Required]);
        }

        /// <summary>
        /// ColorPicker should be validated like every other form component
        /// </summary>
        [Test]
        public async Task FormWithColorPicker()
        {
            var localizer = Context.Services.GetRequiredService<InternalMudLocalizer>();
            var comp = Context.Render<FormWithColorPickerTest>(parameters => parameters.Add(x => x.ColorValue, null));
            var form = comp.FindComponent<MudForm>().Instance;
            var colorPickerComp = comp.FindComponent<MudColorPicker>();
            var colorPicker = comp.FindComponent<MudColorPicker>().Instance;
            // check initial state: form should not be valid because colorpicker is required
            form.IsTouched.Should().BeFalse();
            form.IsValid.Should().BeFalse();
            colorPicker.GetState(x => x.Error).Should().BeFalse();
            colorPicker.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            // input a valid color
            await colorPickerComp.FindAll("input")[0].ChangeAsync("#111111");
            form.IsTouched.Should().BeTrue();
            form.IsValid.Should().BeTrue();
            form.Errors.Length.Should().Be(0);
            colorPicker.GetState(x => x.Error).Should().BeFalse();
            colorPicker.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            // clear selection
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.ColorValue, null));
            form.IsValid.Should().Be(false);
            form.Errors.Length.Should().Be(1);
            form.Errors[0].Should().Be(localizer[LanguageResource.MudFormComponent_Required]);
            colorPicker.GetState(x => x.Error).Should().BeTrue();
            colorPicker.GetState(x => x.ErrorText).Should().Be(localizer[LanguageResource.MudFormComponent_Required]);
        }

        /// <summary>
        /// ColorPicker should be validated like every other form component when text input is cleared
        /// </summary>
        [Test]
        public async Task Form_Should_Validate_ColorPicker_When_EditableInputCleared()
        {
            var localizer = Context.Services.GetRequiredService<InternalMudLocalizer>();
            var comp = Context.Render<FormWithColorPickerTest>(parameters => parameters.Add(x => x.ColorValue, null));
            var form = comp.FindComponent<MudForm>().Instance;
            var colorPickerComp = comp.FindComponent<MudColorPicker>();
            var colorPicker = comp.FindComponent<MudColorPicker>().Instance;
            await colorPickerComp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Editable, true));
            // check initial state: form should not be valid because colorpicker is required
            form.IsTouched.Should().BeFalse();
            form.IsValid.Should().BeFalse();
            colorPicker.GetState(x => x.Error).Should().BeFalse();
            colorPicker.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            // input a valid color
            await colorPickerComp.FindAll("input")[0].ChangeAsync("#111111");
            form.IsTouched.Should().BeTrue();
            form.IsValid.Should().BeTrue();
            form.Errors.Length.Should().Be(0);
            colorPicker.GetState(x => x.Error).Should().BeFalse();
            colorPicker.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            // clear selection
            await colorPickerComp.FindAll("input")[0].ChangeAsync(null);
            form.IsValid.Should().Be(false);
            form.Errors.Length.Should().Be(1);
            form.Errors[0].Should().Be(localizer[LanguageResource.MudFormComponent_Required]);
            colorPicker.GetState(x => x.Error).Should().BeTrue();
            colorPicker.GetState(x => x.ErrorText).Should().Be(localizer[LanguageResource.MudFormComponent_Required]);
        }

        /// <summary>
        /// #12400: a required MudDatePicker participates in MudForm.IsValid — an empty one is invalid on load, and a preset date is valid on load.
        /// </summary>
        [Test]
        public async Task MudForm_RequiredDatePicker_EmptyIsInvalid_PresetIsValid()
        {
            var empty = Context.Render<FormRequiredDatePickerTest>();
            await empty.WaitForAssertionAsync(() => empty.Instance.Form.IsValid.Should().BeFalse("an empty required date picker (and text field) is invalid on load"));

            var preset = Context.Render<FormRequiredDatePickerTest>(parameters => parameters
                .Add(x => x.Name, "Sam")
                .Add(x => x.Date, new DateTime(2020, 1, 1)));
            await preset.WaitForAssertionAsync(() => preset.Instance.Form.IsValid.Should().BeTrue("a preset required date picker and text field are valid on load (#12400)"));
        }

        /// <summary>
        /// #5196: a form with a validator and pre-populated required fields is valid on load and does not flip IsValid to false.
        /// </summary>
        [Test]
        public async Task MudForm_ValidatorWithPrefilledRequiredFields_IsValidOnLoad()
        {
            var comp = Context.Render<FormValidatorPrefilledTest>();
            await comp.WaitForAssertionAsync(() => comp.Instance.Form.IsValid.Should().BeTrue("pre-populated required fields with a passing validator are valid on load (#5196)"));
        }

        /// <summary>
        /// A required multi-file MudFileUpload bound to an empty (non-null) collection is not satisfied, so the form is invalid until a file is present.
        /// </summary>
        [Test]
        public async Task MudForm_RequiredMultiFileUpload_EmptyCollectionIsInvalid()
        {
            var empty = Context.Render<FormRequiredMultiFileUploadTest>();
            await empty.WaitForAssertionAsync(() => empty.Instance.Form.IsValid.Should().BeFalse("a required multi-file upload bound to an empty list is invalid on load"));

            var withFile = Context.Render<FormRequiredMultiFileUploadTest>(parameters => parameters
                .Add(x => x.Files, new List<IBrowserFile> { new DummyBrowserFile("cat.jpg", DateTimeOffset.Now, 0, "image/jpeg", Array.Empty<byte>()) }));
            await withFile.WaitForAssertionAsync(() => withFile.Instance.Form.IsValid.Should().BeTrue("a required multi-file upload holding a file is valid on load"));
        }

        /// <summary>
        /// ColorPicker should be validated like every other form component when color is changed via inputs
        /// </summary>
        [Test]
        public async Task Form_Should_Validate_ColorPicker_When_ColorSelectedViaInputs()
        {
            var comp = Context.Render<FormWithColorPickerTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var colorPickerComp = comp.FindComponent<MudColorPicker>();
            var colorPicker = comp.FindComponent<MudColorPicker>().Instance;
            var forbiddenColor = colorPicker.Value;
            await colorPickerComp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Validation, new Func<MudColor, string>(color => color != null && color.Value == forbiddenColor.Value ? $"{forbiddenColor.Value} is not allowed" : null)));
            // #13421 limitation: the picker holds a (default) value, so the form reads valid on load; the Validation func that rejects the default color only runs once the field is validated/touched.
            form.IsTouched.Should().BeFalse();
            form.IsValid.Should().BeTrue();
            colorPicker.GetState(x => x.Error).Should().BeFalse();
            colorPicker.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            // input a valid color
            await colorPickerComp.FindAll("input")[0].ChangeAsync("#111111");
            form.IsTouched.Should().BeTrue();
            form.IsValid.Should().BeTrue();
            form.Errors.Length.Should().Be(0);
            colorPicker.GetState(x => x.Error).Should().BeFalse();
            colorPicker.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            // reset to forbidden color
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.ColorValue, forbiddenColor));
            form.IsValid.Should().Be(false);
            form.Errors.Length.Should().Be(1);
            form.Errors[0].Should().Be($"{forbiddenColor.Value} is not allowed");
            colorPicker.GetState(x => x.Error).Should().BeTrue();
            colorPicker.GetState(x => x.ErrorText).Should().Be($"{forbiddenColor.Value} is not allowed");
        }

        /// <summary>
        /// ColorPicker should be validated like every other form component when color is selected using picker
        /// </summary>
        [Test]
        public async Task Form_Should_ValidateColorPickerTest_When_ColorSelectedViaPicker()
        {
            var comp = Context.Render<FormWithColorPickerTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var colorPickerComp = comp.FindComponent<MudColorPicker>();
            var colorPicker = comp.FindComponent<MudColorPicker>().Instance;
            var forbiddenColor = colorPicker.Palette.First();
            await colorPickerComp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Validation, new Func<MudColor, string>(color => color != null && color.Value == forbiddenColor.Value ? $"{forbiddenColor.Value} is not allowed" : null)));
            // initial form state (#13421 limitation: the picker holds a default value, so the form reads valid until the field is validated)
            form.IsTouched.Should().BeFalse();
            form.IsValid.Should().BeTrue();

            await comp.InvokeAsync(() => comp.Find("input").Click());
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));
            // open color collection view
            await comp.InvokeAsync(() => comp.Find("div.mud-picker-color-dot-current").Click());
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-color-collection").Count.Should().Be(1));

            // set valid color
            await comp.InvokeAsync(() => comp.FindAll("div.mud-picker-color-collection>div.mud-picker-color-dot").Skip(1).First().Click());
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-color-collection").Count.Should().Be(0));
            form.IsTouched.Should().BeTrue();
            form.IsValid.Should().BeTrue();
            form.Errors.Length.Should().Be(0);
            colorPicker.GetState(x => x.Error).Should().BeFalse();
            colorPicker.GetState(x => x.ErrorText).Should().BeNullOrEmpty();

            await comp.InvokeAsync(() => comp.Find("div.mud-picker-color-dot-current").Click());
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-color-collection").Count.Should().Be(1));

            // set invalid color
            await comp.InvokeAsync(() => comp.FindAll("div.mud-picker-color-collection>div.mud-picker-color-dot").First().Click());
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-color-collection").Count.Should().Be(0));
            form.IsTouched.Should().BeTrue();
            form.IsValid.Should().BeFalse();
            form.Errors.Length.Should().Be(1);
            form.Errors[0].Should().Be($"{forbiddenColor.Value} is not allowed");
            colorPicker.GetState(x => x.Error).Should().BeTrue();
            colorPicker.GetState(x => x.ErrorText).Should().Be($"{forbiddenColor.Value} is not allowed");
        }

        /// <summary>
        /// DatePicker should be validated like every other form component
        /// </summary>
        [Test]
        public async Task FormWithDatePicker()
        {
            var localizer = Context.Services.GetRequiredService<InternalMudLocalizer>();
            var comp = Context.Render<FormWithDatePickerTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var dateComp = comp.FindComponent<MudDatePicker>();
            var datepicker = comp.FindComponent<MudDatePicker>().Instance;
            // check initial state: form should not be valid because datepicker is required
            form.IsValid.Should().Be(false);
            datepicker.GetState(x => x.Error).Should().BeFalse();
            datepicker.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            // input a date
            await dateComp.Find("input").ChangeAsync(new DateTime(2001, 01, 31).ToShortDateString());
            form.IsValid.Should().Be(true);
            form.Errors.Length.Should().Be(0);
            datepicker.GetState(x => x.Error).Should().BeFalse();
            datepicker.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            // clear selection
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Date, null));
            form.IsValid.Should().Be(false);
            form.Errors.Length.Should().Be(1);
            form.Errors[0].Should().Be(localizer[LanguageResource.MudFormComponent_Required]);
            datepicker.GetState(x => x.Error).Should().BeTrue();
            datepicker.GetState(x => x.ErrorText).Should().Be(localizer[LanguageResource.MudFormComponent_Required]);
        }

        /// <summary>
        /// DatePicker should be validated like every other form component
        /// </summary>
        [Test]
        public async Task Form_Should_ValidateDatePicker()
        {
            var comp = Context.Render<FormWithDatePickerTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var dateComp = comp.FindComponent<MudDatePicker>();
            var datepicker = comp.FindComponent<MudDatePicker>().Instance;
            await dateComp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Validation, new Func<DateTime?, string>(date => date != null && date.Value.Year >= 2000 ? null : "Year must be >= 2000")));
            await dateComp.Find("input").ChangeAsync(new DateTime(2001, 01, 31).ToShortDateString());
            form.IsValid.Should().Be(true);
            form.Errors.Length.Should().Be(0);
            datepicker.GetState(x => x.Error).Should().BeFalse();
            datepicker.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            // set invalid date:
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Date, (DateTime?)new DateTime(1999, 1, 1)));
            form.IsValid.Should().Be(false);
            form.Errors.Length.Should().Be(1);
            form.Errors[0].Should().Be("Year must be >= 2000");
            datepicker.GetState(x => x.Error).Should().BeTrue();
            datepicker.GetState(x => x.ErrorText).Should().Be("Year must be >= 2000");
        }

        /// <summary>
        /// DateRangePicker should be validated like every other form component when the dateRange
        /// is changed via inputs
        /// </summary>
        [Test]
        public async Task Form_Should_Validate_DateRangePicker_When_DateRangeSelectedViaInputs()
        {
            var localizer = Context.Services.GetRequiredService<InternalMudLocalizer>();
            var comp = Context.Render<FormWithDateRangePickerTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var dateRangeComp = comp.FindComponent<MudDateRangePicker>();
            var dateRangePicker = comp.FindComponent<MudDateRangePicker>().Instance;
            var firstDateTime = new DateTime(2023, 01, 20);
            var secondDateTime = new DateTime(2023, 02, 20);
            // check initial state: form should not be valid because dateRangePicker is required
            form.IsValid.Should().Be(false);
            dateRangePicker.GetState(x => x.Error).Should().BeFalse();
            dateRangePicker.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            // input a date
            await dateRangeComp.FindAll("input")[0].ChangeAsync(firstDateTime.ToString(CultureInfo.CurrentCulture.DateTimeFormat.ShortDatePattern));
            await dateRangeComp.FindAll("input")[1].ChangeAsync(secondDateTime.ToString(CultureInfo.CurrentCulture.DateTimeFormat.ShortDatePattern));
            form.IsValid.Should().Be(true);
            form.Errors.Length.Should().Be(0);
            dateRangePicker.GetState(x => x.Error).Should().BeFalse();
            dateRangePicker.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            // clear selection
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.DateRange, null));
            form.IsValid.Should().Be(false);
            form.Errors.Length.Should().Be(1);
            form.Errors[0].Should().Be(localizer[LanguageResource.MudFormComponent_Required]);
            dateRangePicker.GetState(x => x.Error).Should().BeTrue();
            dateRangePicker.GetState(x => x.ErrorText).Should().Be(localizer[LanguageResource.MudFormComponent_Required]);
        }

        /// <summary>
        /// DateRangePicker should be validated like every other form component when the dateRange is selected using
        /// the picker
        /// </summary>
        [Test]
        public async Task Form_Should_Validate_DateRangePicker_When_DateRangeSelectedViaPicker()
        {
            var localizer = Context.Services.GetRequiredService<InternalMudLocalizer>();
            var comp = Context.Render<FormWithDateRangePickerTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var dateRangePicker = comp.FindComponent<MudDateRangePicker>().Instance;
            // check initial state: form should not be valid because dateRangePicker is required
            form.IsValid.Should().Be(false);
            dateRangePicker.GetState(x => x.Error).Should().BeFalse();
            dateRangePicker.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            await comp.Find("input").ClickAsync();
            // clicking day buttons to select a date range
            await comp.InvokeAsync(() => comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("10")).Click());
            await comp.InvokeAsync(() => comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("11")).Click());
            // wait for picker to close
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-popover-open").Count.Should().Be(0));

            form.IsTouched.Should().Be(true);
            form.IsValid.Should().Be(true);
            form.Errors.Length.Should().Be(0);
            dateRangePicker.GetState(x => x.Error).Should().BeFalse();
            dateRangePicker.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            // clear selection
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.DateRange, null));
            form.IsValid.Should().Be(false);
            form.Errors.Length.Should().Be(1);
            form.Errors[0].Should().Be(localizer[LanguageResource.MudFormComponent_Required]);
            dateRangePicker.GetState(x => x.Error).Should().BeTrue();
            dateRangePicker.GetState(x => x.ErrorText).Should().Be(localizer[LanguageResource.MudFormComponent_Required]);
        }

        /// <summary>
        /// TimePicker should be validated like every other form component
        /// </summary>
        [Test]
        public async Task FormWithTimePicker()
        {
            var localizer = Context.Services.GetRequiredService<InternalMudLocalizer>();
            var comp = Context.Render<FormWithTimePickerTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var timePickerComp = comp.FindComponent<MudTimePicker>();
            var timePicker = comp.FindComponent<MudTimePicker>().Instance;
            // check initial state: form should not be valid because datepicker is required
            form.IsValid.Should().Be(false);
            timePicker.GetState(x => x.Error).Should().BeFalse();
            timePicker.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            // input a date
            await timePickerComp.Find("input").ChangeAsync("09:30");
            form.IsValid.Should().Be(true);
            form.Errors.Length.Should().Be(0);
            timePicker.GetState(x => x.Error).Should().BeFalse();
            timePicker.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            // clear selection
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Time, null));
            form.IsValid.Should().Be(false);
            form.Errors.Length.Should().Be(1);
            form.Errors[0].Should().Be(localizer[LanguageResource.MudFormComponent_Required]);
            timePicker.GetState(x => x.Error).Should().BeTrue();
            timePicker.GetState(x => x.ErrorText).Should().Be(localizer[LanguageResource.MudFormComponent_Required]);
        }

        /// <summary>
        /// TimePicker should be validated like every other form component
        /// </summary>
        [Test]
        public async Task Form_Should_ValidateTimePicker()
        {
            var comp = Context.Render<FormWithTimePickerTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var timeComp = comp.FindComponent<MudTimePicker>();
            var timePicker = comp.FindComponent<MudTimePicker>().Instance;
            await timeComp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Validation, new Func<TimeSpan?, string>(time => time != null && time.Value.Minutes == 0 ? null : "Only full hours allowed")));
            await timeComp.Find("input").ChangeAsync("09:00");
            form.IsValid.Should().Be(true);
            form.Errors.Length.Should().Be(0);
            timePicker.GetState(x => x.Error).Should().BeFalse();
            timePicker.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            // set invalid date:
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Time, (TimeSpan?)new TimeSpan(0, 17, 05, 00)));
            form.IsValid.Should().Be(false);
            form.Errors.Length.Should().Be(1);
            form.Errors[0].Should().Be("Only full hours allowed");
            timePicker.GetState(x => x.Error).Should().BeTrue();
            timePicker.GetState(x => x.ErrorText).Should().Be("Only full hours allowed");
        }

        /// <summary>
        /// FileUpload should be validated like every other form component when a file is added
        /// </summary>
        [Test]
        public async Task Form_Should_Validate_FileUpload_When_FileAdded()
        {
            var localizer = Context.Services.GetRequiredService<InternalMudLocalizer>();
            var comp = Context.Render<FormWithFileUploadTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var fileUploadComp = comp.FindComponent<MudFileUpload<IBrowserFile>>();
            var fileUploadInstance = comp.FindComponent<MudFileUpload<IBrowserFile>>().Instance;
            var input = fileUploadComp.FindComponent<InputFile>();
            var fileName = "cat.jpg";
            var fileToUpload = InputFileContent.CreateFromText("I am a cat image, trust me.", fileName);

            // check initial state: form should not be valid because fileUploadInstance is required
            form.IsValid.Should().BeFalse();
            form.IsTouched.Should().BeFalse();
            fileUploadInstance.GetState(x => x.Error).Should().BeFalse();
            fileUploadInstance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();

            // add a file
            input.UploadFiles(fileToUpload);
            fileUploadInstance.Files.Should().NotBeNull();
            fileUploadInstance.Files.Name.Should().Be(fileName);

            // form should now be valid and touched
            form.IsValid.Should().BeTrue();
            form.IsTouched.Should().BeTrue();
            form.Errors.Length.Should().Be(0);

            // clear selection, form should now be invalid
            await input.ClearFilesAsync();
            form.IsValid.Should().BeFalse();
            form.IsTouched.Should().BeTrue();
            form.Errors.Length.Should().Be(1);
            form.Errors[0].Should().Be(localizer[LanguageResource.MudFormComponent_Required]);
            fileUploadInstance.GetState(x => x.Error).Should().BeTrue();
            fileUploadInstance.GetState(x => x.ErrorText).Should().Be(localizer[LanguageResource.MudFormComponent_Required]);
        }

        /// <summary>
        /// FileUpload should be validated like every other form component when a file is cleared
        /// </summary>
        [Test]
        public async Task Form_Should_Validate_FileUpload_When_FileCleared()
        {
            var fileName = "cat.jpg";
            var defaultFile = new DummyBrowserFile(fileName, DateTimeOffset.Now, 0, "image/jpeg", Array.Empty<byte>());
            var fileToUpload = InputFileContent.CreateFromText("I am a cat image, trust me.", "cat.jpg");
            var localizer = Context.Services.GetRequiredService<InternalMudLocalizer>();
            var comp = Context.Render<FormWithFileUploadTest>(parameters =>
                parameters.Add(x => x.File, defaultFile));
            var form = comp.FindComponent<MudForm>().Instance;
            var fileUploadComp = comp.FindComponent<MudFileUpload<IBrowserFile>>();
            var fileUploadInstance = comp.FindComponent<MudFileUpload<IBrowserFile>>().Instance;
            var input = fileUploadComp.FindComponent<InputFile>();

            // #13421: a pre-populated file satisfies the required field, so the form is valid on load even though it is untouched
            form.IsValid.Should().BeTrue();
            form.IsTouched.Should().BeFalse();
            fileUploadInstance.GetState(x => x.Error).Should().BeFalse();
            fileUploadInstance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();

            // clear files
            await input.ClearFilesAsync();
            fileUploadInstance.Files.Should().BeNull();

            // form should now be invalid because a file is required
            form.IsValid.Should().BeFalse();
            form.IsTouched.Should().BeTrue();
            form.Errors.Length.Should().Be(1);
            form.Errors[0].Should().Be(localizer[LanguageResource.MudFormComponent_Required]);
            fileUploadInstance.GetState(x => x.Error).Should().BeTrue();
            fileUploadInstance.GetState(x => x.ErrorText).Should().Be(localizer[LanguageResource.MudFormComponent_Required]);

            // re-add a file, form should now be valid and touched
            input.UploadFiles(fileToUpload);
            form.IsValid.Should().BeTrue();
            form.IsTouched.Should().BeTrue();
            form.Errors.Length.Should().Be(0);
            fileUploadInstance.GetState(x => x.Error).Should().BeFalse();
            fileUploadInstance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            fileUploadInstance.Files.Name.Should().Be(fileName);
        }

        /// <summary>
        /// FileUpload should be validated like every other form component when a file is cleared programmatically
        /// </summary>
        [Test]
        public async Task Form_Should_Validate_FileUpload_When_File_Cleared_Programmatically()
        {
            var fileName = "cat.jpg";
            var defaultFile = new DummyBrowserFile(fileName, DateTimeOffset.Now, 0, "image/jpeg", Array.Empty<byte>());
            var fileToUpload = InputFileContent.CreateFromText("I am a cat image, trust me.", "cat.jpg");
            var localizer = Context.Services.GetRequiredService<InternalMudLocalizer>();
            var comp = Context.Render<FormWithFileUploadTest>(
                parameters => parameters.Add(x => x.File, defaultFile));
            var form = comp.FindComponent<MudForm>().Instance;
            var fileUploadComp = comp.FindComponent<MudFileUpload<IBrowserFile>>();
            var fileUploadInstance = comp.FindComponent<MudFileUpload<IBrowserFile>>().Instance;
            var input = fileUploadComp.FindComponent<InputFile>();

            // #13421: a pre-populated file satisfies the required field, so the form is valid on load even though it is untouched
            form.IsValid.Should().BeTrue();
            form.IsTouched.Should().BeFalse();
            fileUploadInstance.Files.Should().NotBeNull();
            fileUploadInstance.GetState(x => x.Error).Should().BeFalse();
            fileUploadInstance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();

            // clear files
            await comp.InvokeAsync(async () => await fileUploadInstance.ClearAsync());
            fileUploadInstance.Files.Should().BeNull();

            // form should now be invalid because a file is required
            form.IsValid.Should().BeFalse();
            form.IsTouched.Should().BeTrue();
            form.Errors.Length.Should().Be(1);
            form.Errors[0].Should().Be(localizer[LanguageResource.MudFormComponent_Required]);
            fileUploadInstance.GetState(x => x.Error).Should().BeTrue();
            fileUploadInstance.GetState(x => x.ErrorText).Should().Be(localizer[LanguageResource.MudFormComponent_Required]);

            // re-add a file, form should now be valid and touched
            input.UploadFiles(fileToUpload);
            form.IsValid.Should().BeTrue();
            form.IsTouched.Should().BeTrue();
            form.Errors.Length.Should().Be(0);
            fileUploadInstance.GetState(x => x.Error).Should().BeFalse();
            fileUploadInstance.Files.Name.Should().Be(fileName);
        }

        /// <summary>
        /// FileUpload should be validated like every other form component when a file is cleared via ClearAsync method
        /// </summary>
        [Test]
        public async Task Form_Should_Validate_FileUpload_When_File_Cleared_Via_ClearAsync_Method()
        {
            var fileName = "cat.jpg";
            var fileToUpload = InputFileContent.CreateFromText("I am a cat image, trust me.", "cat.jpg");
            var localizer = Context.Services.GetRequiredService<InternalMudLocalizer>();
            var comp = Context.Render<FormFileUploadDndTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var fileUploadComp = comp.FindComponent<MudFileUpload<IBrowserFile>>();
            var fileUploadInstance = comp.FindComponent<MudFileUpload<IBrowserFile>>().Instance;
            var input = fileUploadComp.FindComponent<InputFile>();

            // #13421: a pre-populated file satisfies the required field, so the form is valid on load even though it is untouched
            form.IsValid.Should().BeTrue();
            form.IsTouched.Should().BeFalse();
            fileUploadInstance.Files.Should().NotBeNull();
            fileUploadInstance.GetState(x => x.Error).Should().BeFalse();
            fileUploadInstance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();

            // clear files
            await comp.InvokeAsync(() => comp.Find("button#clear-button").Click());
            fileUploadInstance.Files.Should().BeNull();

            // form should now be invalid because a file is required
            form.IsValid.Should().BeFalse();
            form.IsTouched.Should().BeTrue();
            form.Errors.Length.Should().Be(1);
            form.Errors[0].Should().Be(localizer[LanguageResource.MudFormComponent_Required]);
            fileUploadInstance.GetState(x => x.Error).Should().BeTrue();
            fileUploadInstance.GetState(x => x.ErrorText).Should().Be(localizer[LanguageResource.MudFormComponent_Required]);

            // re-add a file, form should now be valid and touched
            input.UploadFiles(fileToUpload);
            form.IsValid.Should().BeTrue();
            form.IsTouched.Should().BeTrue();
            form.Errors.Length.Should().Be(0);
            fileUploadInstance.GetState(x => x.Error).Should().BeFalse();
            fileUploadInstance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            fileUploadInstance.Files.Name.Should().Be(fileName);
        }

        /// <summary>
        /// Testing the functionality of the EditForm example from the docs.
        /// </summary>
        [Test]
        public async Task EditFormExample_EmptyValidation()
        {
            var comp = Context.Render<FormValidationTest3>();
            // same effect as clicking the validate button
            await comp.Find("form").SubmitAsync();
            var textfields = comp.FindComponents<MudTextField<string>>();
            textfields[0].Instance.HasErrors.Should().BeTrue();
            textfields[0].Markup.Should().Contain("The Username field is required.");
            textfields[0].Instance.GetState(x => x.ErrorText).Should().Be("The Username field is required.");
            textfields[1].Instance.HasErrors.Should().BeTrue();
            textfields[1].Markup.Should().Contain("The Email field is required.");
            textfields[1].Instance.GetState(x => x.ErrorText).Should().Be("The Email field is required.");
            textfields[2].Instance.HasErrors.Should().BeTrue();
            textfields[2].Markup.Should().Contain("The Password field is required.");
            textfields[2].Instance.GetState(x => x.ErrorText).Should().Be("The Password field is required.");
            textfields[3].Instance.HasErrors.Should().BeTrue();
            textfields[3].Markup.Should().Contain("The Password2 field is required.");
            textfields[3].Instance.GetState(x => x.ErrorText).Should().Be("The Password2 field is required.");
        }

        /// <summary>
        /// Testing the functionality of the EditForm example from the docs.
        /// </summary>
        [Test]
        public async Task EditFormExample_FillInValues()
        {
            var comp = Context.Render<FormValidationTest3>();
            await comp.FindAll("input")[0].ChangeAsync("Rick Sanchez");
            await comp.FindAll("input")[0].BlurAsync();
            await comp.FindAll("input")[1].ChangeAsync("rick.sanchez@citadel-of-ricks.com");
            await comp.FindAll("input")[1].BlurAsync();
            await comp.FindAll("input")[2].ChangeAsync("Wabalabadubdub1234!");
            await comp.FindAll("input")[2].BlurAsync();
            await comp.FindAll("input")[3].ChangeAsync("Wabalabadubdub1234!");
            await comp.FindAll("input")[3].BlurAsync();
            // same effect as clicking the validate button
            await comp.Find("form").SubmitAsync();
            var textfields = comp.FindComponents<MudTextField<string>>();
            textfields[0].Markup.Should().Contain("Name length can't be more than 8.");
            textfields[0].Instance.GetState(x => x.ErrorText).Should().Be("Name length can't be more than 8.");
            textfields[0].Instance.HasErrors.Should().BeTrue();
            textfields[1].Instance.HasErrors.Should().BeFalse();
            textfields[1].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            textfields[2].Instance.HasErrors.Should().BeFalse();
            textfields[2].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            textfields[3].Instance.HasErrors.Should().BeFalse();
            textfields[3].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
        }

        /// <summary>
        /// Ensure validation attributes aren't incorrectly called with `null` context.
        /// </summary>
        /// <see cref="https://github.com/MudBlazor/MudBlazor/issues/1229"/>
        [Test]
        public async Task EditForm_Validation_NullContext()
        {
            var comp = Context.Render<EditFormIssue1229>();
            // Check first run attribute
            EditFormIssue1229.TestAttribute.ValidationContextOnCall.Should().BeEmpty();
            // Trigger change
            var input = comp.Find("input");
            await input.ChangeAsync("Test");
            await input.BlurAsync();
            // Verify context was set
            EditFormIssue1229.TestAttribute.ValidationContextOnCall.Should().NotBeEmpty();
            foreach (var vc in EditFormIssue1229.TestAttribute.ValidationContextOnCall)
            {
                vc.Should().NotBeNull();
            }
        }

        /// <summary>
        /// This test should prevent regressions like #1912, caused by commit 86bc257d (#1868)
        /// </summary>
        [Test]
        public async Task MudForm_MustNot_ValidateOnInitialRender()
        {
            var comp = Context.Render<FormValidationTest4>();
            await Task.Delay(100);
            var form = comp.FindComponent<MudForm>().Instance;
            form.Errors.Should().BeEmpty();
        }

        /// <summary>
        /// Testing the functionality of the MudForm example from the docs.
        /// Root MudForm is valid and nested MudForm is invalid
        /// </summary>
        [Test]
        public async Task MudFormExample_FillInValuesRootForm()
        {
            var comp = Context.Render<FormValidationTest5>();
            await comp.FindAll("input")[0].InputAsync("Rick Sanchez");
            await comp.FindAll("input")[0].BlurAsync();
            await comp.FindAll("input")[1].InputAsync("rick.sanchez@citadel-of-ricks.com");
            await comp.FindAll("input")[1].BlurAsync();
            await comp.FindAll("input")[3].InputAsync("Wabalabadubdub1234!");
            await comp.FindAll("input")[3].BlurAsync();
            await comp.FindAll("input")[4].InputAsync("sdfsfsdf!");
            await comp.FindAll("input")[4].BlurAsync();
            await comp.FindAll("input")[5].InputAsync("adsadasad!");
            await comp.FindAll("input")[5].BlurAsync();

            var form = comp.FindComponent<MudForm>().Instance;
            await comp.InvokeAsync(() => form.ValidateAsync());
            form.IsValid.Should().BeFalse();

            var textfields = comp.FindComponents<MudTextField<string>>();
            var numericFields = comp.FindComponents<MudNumericField<decimal>>();

            textfields[0].Instance.HasErrors.Should().BeFalse();
            textfields[0].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            textfields[1].Instance.HasErrors.Should().BeFalse();
            textfields[1].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            textfields[2].Instance.HasErrors.Should().BeFalse();
            textfields[2].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            textfields[3].Instance.HasErrors.Should().BeFalse();
            textfields[3].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            textfields[4].Instance.HasErrors.Should().BeFalse();
            textfields[4].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            textfields[5].Instance.HasErrors.Should().BeFalse();
            textfields[5].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();

            //Nested Forms
            textfields[6].Instance.HasErrors.Should().BeFalse();
            textfields[6].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            numericFields[0].Instance.HasErrors.Should().BeFalse();
            numericFields[0].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();

            textfields[7].Instance.HasErrors.Should().BeTrue();
            textfields[7].Instance.GetState(x => x.ErrorText).Should().NotBeNullOrEmpty();
            numericFields[1].Instance.HasErrors.Should().BeTrue();
            numericFields[1].Instance.GetState(x => x.ErrorText).Should().NotBeNullOrEmpty();
        }

        /// <summary>
        /// Testing the functionality of the MudForm example from the docs.
        /// Root MudForm is invalid and nested MudForm is valid
        /// </summary>
        [Test]
        public async Task MudFormExample_FillInValuesNestedForm()
        {
            var comp = Context.Render<FormValidationTest5>();
            await comp.FindAll("input")[8].ChangeAsync("SomeWork");
            await comp.FindAll("input")[8].BlurAsync();
            await comp.FindAll("input")[9].ChangeAsync("99");
            await comp.FindAll("input")[9].BlurAsync();

            var form = comp.FindComponent<MudForm>().Instance;
            await comp.InvokeAsync(() => form.ValidateAsync());
            form.IsValid.Should().BeFalse();

            var textfields = comp.FindComponents<MudTextField<string>>();
            var numericFields = comp.FindComponents<MudNumericField<decimal>>();

            textfields[0].Instance.HasErrors.Should().BeTrue();
            textfields[0].Instance.GetState(x => x.ErrorText).Should().NotBeNullOrEmpty();
            textfields[1].Instance.HasErrors.Should().BeTrue();
            textfields[1].Instance.GetState(x => x.ErrorText).Should().NotBeNullOrEmpty();
            textfields[2].Instance.HasErrors.Should().BeFalse();
            textfields[2].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            textfields[3].Instance.HasErrors.Should().BeTrue();
            textfields[3].Instance.GetState(x => x.ErrorText).Should().NotBeNullOrEmpty();
            textfields[4].Instance.HasErrors.Should().BeTrue();
            textfields[4].Instance.GetState(x => x.ErrorText).Should().NotBeNullOrEmpty();
            textfields[5].Instance.HasErrors.Should().BeTrue();
            textfields[5].Instance.GetState(x => x.ErrorText).Should().NotBeNullOrEmpty();

            //Nested Forms
            textfields[6].Instance.HasErrors.Should().BeFalse();
            textfields[6].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            numericFields[0].Instance.HasErrors.Should().BeFalse();
            numericFields[0].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();

            textfields[7].Instance.HasErrors.Should().BeFalse();
            textfields[7].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            numericFields[1].Instance.HasErrors.Should().BeFalse();
            numericFields[1].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
        }

        /// <summary>
        /// Testing the functionality of the MudForm example from the docs.
        /// Both root MudForm and nested MudForm are valid
        /// </summary>
        [Test]
        public async Task MudFormExample_FillInValues()
        {
            var comp = Context.Render<FormValidationTest5>();
            await comp.FindAll("input")[0].InputAsync("Rick Sanchez");
            await comp.FindAll("input")[0].BlurAsync();
            await comp.FindAll("input")[1].InputAsync("rick.sanchez@citadel-of-ricks.com");
            await comp.FindAll("input")[1].BlurAsync();
            await comp.FindAll("input")[3].InputAsync("Wabalabadubdub1234!");
            await comp.FindAll("input")[3].BlurAsync();
            await comp.FindAll("input")[4].InputAsync("sdfsfsdf!");
            await comp.FindAll("input")[4].BlurAsync();
            await comp.FindAll("input")[5].InputAsync("adsadasad!");
            await comp.FindAll("input")[5].BlurAsync();
            await comp.FindAll("input")[8].ChangeAsync("SomeWork");
            await comp.FindAll("input")[8].BlurAsync();
            await comp.FindAll("input")[9].ChangeAsync("99");
            await comp.FindAll("input")[9].BlurAsync();

            var form = comp.FindComponent<MudForm>().Instance;
            await comp.InvokeAsync(() => form.ValidateAsync());
            form.IsValid.Should().BeTrue();

            var textfields = comp.FindComponents<MudTextField<string>>();
            var numericFields = comp.FindComponents<MudNumericField<decimal>>();

            textfields[0].Instance.HasErrors.Should().BeFalse();
            textfields[0].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            textfields[1].Instance.HasErrors.Should().BeFalse();
            textfields[1].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            textfields[2].Instance.HasErrors.Should().BeFalse();
            textfields[2].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            textfields[3].Instance.HasErrors.Should().BeFalse();
            textfields[3].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            textfields[4].Instance.HasErrors.Should().BeFalse();
            textfields[4].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            textfields[5].Instance.HasErrors.Should().BeFalse();
            textfields[5].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();

            //Nested Forms
            textfields[6].Instance.HasErrors.Should().BeFalse();
            textfields[6].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            numericFields[0].Instance.HasErrors.Should().BeFalse();
            numericFields[0].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();

            textfields[7].Instance.HasErrors.Should().BeFalse();
            textfields[7].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            numericFields[1].Instance.HasErrors.Should().BeFalse();
            numericFields[1].Instance.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
        }

        /// <summary>
        /// Testing error handling of MudFormComponent.ValidateModelWithFullPathOfMember
        /// Validation func throws an error, the error should contain the exception message
        /// </summary>
        [Test]
        public async Task MudFormComponent_ValidationWithModel_UnexpectedErrorInValidationFunc3()
        {
            var comp = Context.Render<FormWithSingleTextField>();
            var form = comp.FindComponent<MudForm>();
            var model = new { data = "asdf" };
            await form.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Model, model));
            var tf = comp.FindComponent<MudTextField<string>>();
            var validationFunc = new Func<object, string, IEnumerable<string>>((obj, property) =>
            {
                throw new InvalidOperationException("User error");
            });
            await tf.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Validation, validationFunc));
            Expression<Func<string>> expression = () => model.data;
            await tf.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.For, expression));
            await comp.InvokeAsync(tf.Instance.ValidateAsync);
            tf.Instance.GetState(x => x.Error).Should().Be(true);
            tf.Instance.GetState(x => x.ErrorText).Should().Be("Error in validation func: User error");
        }

        /// <summary>
        /// Testing error handling of MudFormComponent.ValidateModelWithFullPathOfMember
        /// We have set no For expression, error should reflect that
        /// </summary>
        [Test]
        public async Task MudFormComponent_ValidationWithModelWithNoFor_ShouldShow_ExpectedError()
        {
            var comp = Context.Render<FormWithSingleTextField>();
            var form = comp.FindComponent<MudForm>();
            var model = new { data = "asdf" };
            await form.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Model, model));
            var tf = comp.FindComponent<MudTextField<string>>();
            var validationFunc = new Func<object, string, IEnumerable<string>>((obj, property) => throw new InvalidOperationException("User error"));
            await tf.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Validation, validationFunc));
            await comp.InvokeAsync(tf.Instance.ValidateAsync);
            tf.Instance.GetState(x => x.Error).Should().Be(true);
            tf.Instance.GetState(x => x.ErrorText).Should().Be("For is null, please set parameter For on the form input component of type MudTextField`1");
        }

        /// <summary>
        /// Testing error handling of MudFormComponent.ValidateModelWithFullPathOfMember
        /// We have set no For expression, error should reflect that
        /// </summary>
        [Test]
        public async Task MudFormComponent_AsyncValidationWithModelWithNoFor_ShouldShow_ExpectedError()
        {
            var comp = Context.Render<FormWithSingleTextField>();
            var form = comp.FindComponent<MudForm>();
            var model = new { data = "asdf" };
            await form.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Model, model));
            var tf = comp.FindComponent<MudTextField<string>>();
            var validationFunc = new Func<object, string, Task<IEnumerable<string>>>((obj, property) =>
            {
                throw new InvalidOperationException("User error");
            });
            await tf.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Validation, validationFunc));
            await comp.InvokeAsync(tf.Instance.ValidateAsync);
            tf.Instance.GetState(x => x.Error).Should().Be(true);
            tf.Instance.GetState(x => x.ErrorText).Should().Be("For is null, please set parameter For on the form input component of type MudTextField`1");
        }

        /// <summary>
        /// Testing validation with MudFormComponent.ValidateModelWithFullPathOfMember
        /// </summary>
        [Test]
        public async Task MudFormComponent_ValidationWithModel_UnexpectedErrorInValidationFunc5()
        {
            var comp = Context.Render<FormWithSingleTextField>();
            var form = comp.FindComponent<MudForm>();
            var model = new { data = "asdf" };
            await form.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Model, model));
            var tf = comp.FindComponent<MudTextField<string>>();
            var validationFunc = new Func<object, string, IEnumerable<string>>((obj, property) =>
            {
                obj.Should().Be(model);
                property.Should().Be("data");
                return new[] { "Error1", "Error2" };
            });
            await tf.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Validation, validationFunc));
            Expression<Func<string>> expression = () => model.data;
            await tf.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.For, expression));
            await comp.InvokeAsync(tf.Instance.ValidateAsync);
            tf.Instance.GetState(x => x.Error).Should().Be(true);
            tf.Instance.GetState(x => x.ErrorText).Should().Be("Error1");
        }

        /// <summary>
        /// Calling form.Reset() should clear the text field
        /// </summary>
        [Test]
        public async Task FormReset_Should_ClearTextField()
        {
            var comp = Context.Render<FormResetTest>();
            var form = comp.FindComponent<MudForm>();
            var textFieldComp = comp.FindComponents<MudTextField<string>>()[1]; //the picker includes a MudTextField, so the MudTextField we want is the second in the DOM
            var textField = textFieldComp.Instance;

            // input some text
            await textFieldComp.Find("input").InputAsync("asdf");
            textField.ReadValue.Should().Be("asdf");
            textField.ReadText.Should().Be("asdf");
            // call reset directly
            await comp.InvokeAsync(() => form.Instance.ResetAsync());
            textField.ReadValue.Should().BeNullOrEmpty();
            textField.ReadText.Should().BeNullOrEmpty();
            // input some text
            await textFieldComp.Find("input").InputAsync("asdf");
            textField.ReadValue.Should().Be("asdf");
            textField.ReadText.Should().Be("asdf");
            // hit reset button
            await comp.Find("button.reset").ClickAsync();
            textField.ReadValue.Should().BeNullOrEmpty();
            textField.ReadText.Should().BeNullOrEmpty();
        }

        /// <summary>
        /// Calling form.Reset() should clear the numeric field
        /// </summary>
        [Test]
        public async Task FormReset_Should_ClearNumericField()
        {
            var comp = Context.Render<FormResetTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var numericFieldComp = comp.FindComponent<MudNumericField<int?>>();
            var numericField = numericFieldComp.Instance;

            // input some text
            await numericFieldComp.Find("input").InputAsync(10);
            numericField.Value.Should().Be(10);
            numericField.ReadText.Should().Be("10");
            // call reset directly
            await comp.InvokeAsync(() => form.ResetAsync());
            numericField.Value.Should().BeNull();
            numericField.ReadText.Should().BeNullOrEmpty();
            // input some text

            await numericFieldComp.Find("input").InputAsync(20);
            numericField.Value.Should().Be(20);
            numericField.ReadText.Should().Be("20");
            // hit reset button
            await comp.Find("button.reset").ClickAsync();
            numericField.Value.Should().BeNull();
            numericField.ReadText.Should().BeNullOrEmpty();
        }

        /// <summary>
        /// Calling form.Reset() should clear the datepicker
        /// </summary>
        [Test]
        public async Task FormReset_Should_ClearDatePicker()
        {
            var comp = Context.Render<FormResetTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var datePickerComp = comp.FindComponent<MudDatePicker>();
            var datePicker = datePickerComp.Instance;
            // create test value and it's localized string representation
            var testDate = new DateTime(2020, 05, 24);
            var testDateString = testDate.ToShortDateString();  // locale independent test, will work e.g. in germany too

            // input a date
            await datePickerComp.Find("input").ChangeAsync(testDateString);
            datePicker.Date.Should().Be(testDate);
            datePicker.Text.Should().Be(testDateString);
            // call reset directly
            await comp.InvokeAsync(() => form.ResetAsync());
            datePicker.Date.Should().BeNull();
            datePicker.Text.Should().BeNullOrEmpty();
            datePicker.Touched.Should().BeFalse();
            form.IsTouched.Should().BeFalse();

            // input a date
            await datePickerComp.Find("input").ChangeAsync(testDateString);
            datePicker.Date.Should().Be(testDate);
            datePicker.Text.Should().Be(testDateString);
            // hit reset button
            await comp.Find("button.reset").ClickAsync();
            datePicker.Date.Should().BeNull();
            datePicker.Text.Should().BeNullOrEmpty();
            datePicker.Touched.Should().BeFalse();
            form.IsTouched.Should().BeFalse();
        }

        /// <summary>
        /// Calling form.Reset() should clear the DateRangePicker
        /// </summary>
        [Test]
        public async Task FormReset_Should_ClearDateRangePicker()
        {
            var comp = Context.Render<FormResetTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var dateRangePickerComp = comp.FindComponent<MudDateRangePicker>();
            var dateRangePicker = dateRangePickerComp.Instance;
            // create test value and it's localized string representation
            var testStartDate = new DateTime(2020, 05, 24);
            var testEndDate = new DateTime(2020, 06, 24);

            // input a date
            await dateRangePickerComp.FindAll("input")[0].ChangeAsync(testStartDate.ToShortDateString());
            await dateRangePickerComp.FindAll("input")[1].ChangeAsync(testEndDate.ToShortDateString());
            dateRangePicker.DateRange.Start.Should().Be(testStartDate);
            dateRangePicker.DateRange.End.Should().Be(testEndDate);

            // call reset directly
            await comp.InvokeAsync(() => form.ResetAsync());
            dateRangePicker.DateRange.Should().BeNull();
            dateRangePicker.Touched.Should().BeFalse();
            form.IsTouched.Should().BeFalse();

            // input a date
            await dateRangePickerComp.FindAll("input")[0].ChangeAsync(testStartDate.ToShortDateString());
            await dateRangePickerComp.FindAll("input")[1].ChangeAsync(testEndDate.ToShortDateString());
            dateRangePicker.DateRange.Start.Should().Be(testStartDate);
            dateRangePicker.DateRange.End.Should().Be(testEndDate);
            // hit reset button
            await comp.Find("button.reset").ClickAsync();
            dateRangePicker.DateRange.Should().BeNull();
            dateRangePicker.Touched.Should().BeFalse();
            form.IsTouched.Should().BeFalse();
        }

        /// <summary>
        /// Reset() should reset the form's state
        /// </summary>
        [Test]
        public async Task FormReset_Should_ResetFormStateForFieldsThatWrapMudInput()
        {
            var comp = Context.Render<FormResetTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var datePickerComp = comp.FindComponent<MudDatePicker>();
            var textFieldComp = comp.FindComponents<MudTextField<string>>()[1]; //the picker includes a MudTextField, so the MudTextField we want is the second in the DOM
            var numericFieldComp = comp.FindComponent<MudNumericField<int?>>();
            // create test value and it's localized string representation
            var testDate = new DateTime(2022, 07, 29);
            var testDateString = testDate.ToShortDateString();  // locale independent test, will work e.g. in germany too

            form.IsValid.Should().Be(false);
            await datePickerComp.Find("input").ChangeAsync(testDateString);
            form.IsValid.Should().Be(false);
            await textFieldComp.Find("input").InputAsync("Some value");
            form.IsValid.Should().Be(false);
            await numericFieldComp.Find("input").InputAsync("1");
            form.IsValid.Should().Be(true);

            await comp.InvokeAsync(() => form.ResetAsync());
            form.IsValid.Should().Be(false); // required fields
        }

        /// <summary>
        /// Only the top SubscribeToParentForm fields should be registered inside the form.
        /// </summary>
        [Test]
        public void MudForm_Should_RegisterOnlyTopSubscribeToParentFormFormControls()
        {
            var comp = Context.Render<FormTopLevelControlsTest>();
            var form = comp.FindComponent<MudFormTestable>().Instance;

            form.FormControls.Count.Should().Be(13);
        }

        /// <summary>
        /// Test the cascading validaton parameter to override field validations or not depending of context.
        /// </summary>
        [Test]
        public void MudForm_Validation_Should_OverrideFieldValidation()
        {
            var comp = Context.Render<FormValidationOverrideFieldValidationTest>();
            var textFields = comp.FindComponents<MudTextField<string>>();
            var numericFields = comp.FindComponents<MudNumericField<int>>();
            var defaultValidation = "v";

            textFields[0].Instance.Validation.Should().Be(defaultValidation);
            textFields[1].Instance.Validation.Should().Be(defaultValidation);
            textFields[2].Instance.Validation.Should().Be(defaultValidation);
            textFields[3].Instance.Validation.Should().Be("a");

            numericFields[0].Instance.Validation.Should().Be(defaultValidation);
            numericFields[1].Instance.Validation.Should().NotBe(defaultValidation);
            numericFields[2].Instance.Validation.Should().Be(defaultValidation);
            numericFields[3].Instance.Validation.Should().Be("b");
        }

        /// <summary>
        /// A form-level Validation must keep applying to a child whose own Validation binds to null, even after a parent re-render overwrites the copied default (#12842).
        /// </summary>
        [Test]
        public async Task MudForm_ChildValidationNull_ReappliesFormValidationEachValidate()
        {
            var comp = Context.Render<FormNullChildValidationTest>();
            var form = comp.Instance.Form;
            var field = comp.Instance.Field;

            await comp.InvokeAsync(() => form.ValidateAsync());
            field.HasErrors.Should().BeTrue();

            // The child's Validation expression now evaluates to null, overwriting the copy the form made at registration.
            // The child's Validation expression now evaluates to null, overwriting the copy the form made at registration.
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.UseChildValidation, false));

            await comp.InvokeAsync(() => form.ValidateAsync());
            field.HasErrors.Should().BeTrue();
        }

        /// <summary>
        /// When the field is initialised from cache, the value can be set before the cascading parameter "Form",
        /// triggering validation. Validations requiring "Form" or "For" properties should not crash.
        /// </summary>
        [Test]
        public void FieldValidationWithoutRequiredForm_ShouldNot_Validate()
        {
            var comp = Context.Render<FieldValidationWithoutRequiredFormTest>();

            Assert.Throws<ElementNotFoundException>(() => comp.Find(".mud-input-error"));
        }

        /// <summary>
        /// When changing field values, the FieldChanged event should fire with the correct IFormComponent and new value
        /// </summary>
        [Test]
        public async Task FieldChangedEventShouldTrigger()
        {
            var comp = Context.Render<FormFieldChangedTest>();

            var textField = comp.FindComponent<MudTextField<string>>().Instance;
            var numeric = comp.FindComponent<MudNumericField<int>>().Instance;
            var radioGroup = comp.FindComponent<MudRadioGroup<string>>().Instance;

            comp.Instance.FormFieldChangedEventArgs.Should().BeNull();

            //in all below cases, the event args should switch to an instance of the field changed and contain the new value that was set

            await comp.InvokeAsync(() => textField.SetTextAsync("new value"));
            comp.Instance.FormFieldChangedEventArgs!.NewValue.Should().Be("new value");
            textField.Should().Be(comp.Instance.FormFieldChangedEventArgs.Field);

            numeric.Value.Should().Be(0);
            await comp.InvokeAsync(() => numeric.Increment());
            comp.Instance.FormFieldChangedEventArgs.NewValue.Should().Be(1);
            numeric.Should().Be(comp.Instance.FormFieldChangedEventArgs.Field);

            var inputs = comp.FindAll("input").ToArray();
            // check initial state
            radioGroup.Value.Should().Be(null);
            // click radio 1
            await inputs[2].ClickAsync();
            radioGroup.Value.Should().Be("1");
            comp.Instance.FormFieldChangedEventArgs.NewValue.Should().Be("1");
            radioGroup.Should().Be(comp.Instance.FormFieldChangedEventArgs.Field);

            var fileContent = InputFileContent.CreateFromText("", "upload.txt");

            var mudFile = comp.FindComponent<MudFileUpload<IBrowserFile>>().Instance;
            var input = comp.FindComponent<InputFile>();
            input.UploadFiles(fileContent);

            (comp.Instance.FormFieldChangedEventArgs.NewValue is IBrowserFile).Should().BeTrue();
            mudFile.Should().Be(comp.Instance.FormFieldChangedEventArgs.Field);
        }

        /// <summary>
        /// Regression test for #13246 / #13064 for pickers. A picker that receives a non-default value via
        /// its value parameter (Date/Time/DateRange) on initial render must not become touched or fire
        /// FieldChanged.
        /// </summary>
        [Test]
        public void FormWithNonDefaultInitialPickerValuesIsNotTouched()
        {
            var comp = Context.Render<FormInitialPickerValuesNotTouchedTest>(parameters => parameters
                .Add(p => p.Preloaded, true));

            using var _ = new AssertionScope();
            comp.FindComponent<MudDatePicker>().Instance.Touched.Should().BeFalse("date");
            comp.FindComponent<MudTimePicker>().Instance.Touched.Should().BeFalse("time");
            comp.FindComponent<MudDateRangePicker>().Instance.Touched.Should().BeFalse("daterange");
            comp.FindComponent<MudColorPicker>().Instance.Touched.Should().BeFalse("color");
            comp.Instance.FormFieldChangedEventArgs.Should().BeNull("FieldChanged");
        }

        /// <summary>
        /// Regression test for #13064 for pickers. Values that arrive after the first render (e.g. an async
        /// data load), including an external MudColorPicker Value change, must leave the pickers untouched.
        /// </summary>
        [Test]
        public async Task FormPickersRemainUntouchedWhenValuesLoadedAfterRender()
        {
            var comp = Context.Render<FormInitialPickerValuesNotTouchedTest>();

            await comp.InvokeAsync(() => comp.Instance.LoadValuesAsync());

            using var _ = new AssertionScope();
            comp.FindComponent<MudDatePicker>().Instance.Touched.Should().BeFalse("date");
            comp.FindComponent<MudTimePicker>().Instance.Touched.Should().BeFalse("time");
            comp.FindComponent<MudDateRangePicker>().Instance.Touched.Should().BeFalse("daterange");
            comp.FindComponent<MudColorPicker>().Instance.Touched.Should().BeFalse("color");
            comp.Instance.FormFieldChangedEventArgs.Should().BeNull("FieldChanged");
        }

        /// <summary>
        /// The picker Touched suppression must not leak into user interaction: typing a date into the
        /// picker's input must still touch it.
        /// </summary>
        [Test]
        public async Task DatePickerStillTouchesOnUserTextInput()
        {
            var comp = Context.Render<FormInitialPickerValuesNotTouchedTest>(parameters => parameters
                .Add(p => p.Preloaded, true));
            var datePicker = comp.FindComponent<MudDatePicker>();
            datePicker.Instance.Touched.Should().BeFalse();

            await datePicker.Find("input").ChangeAsync(new ChangeEventArgs { Value = "2020-02-20" });

            datePicker.Instance.Touched.Should().BeTrue();
        }

        /// <summary>
        /// When changing field values, the FieldChanged event should fire with the correct IFormComponent and new value
        /// </summary>
        [Test]
        public async Task FieldChangedEventShouldTriggerPicker()
        {
            var comp = Context.Render<FormFieldChangedPickerTest>();
            var formsComp = comp.FindComponents<MudForm>();

            var datePicker = comp.FindComponent<MudDatePicker>();
            var timePicker = comp.FindComponent<MudTimePicker>();
            var colorPicker = comp.FindComponent<MudColorPicker>();

            comp.Instance.FormFieldChangedEventArgs.Should().BeNull();

            //in all below cases, the event args should switch to an instance of the field changed and contain the new value that was set

            var dateString = new DateTime(2022, 04, 03).ToShortDateString();
            await datePicker.Find("input").ChangeAsync(dateString);
            comp.Instance.FormFieldChangedEventArgs.NewValue.Should().Be(new DateTime(2022, 04, 03));
            datePicker.Instance.Should().Be(comp.Instance.FormFieldChangedEventArgs.Field);

            await timePicker.Find("input").ChangeAsync("00:45");
            comp.Instance.FormFieldChangedEventArgs.NewValue.Should().Be(new TimeSpan(00, 45, 00));
            timePicker.Instance.Should().Be(comp.Instance.FormFieldChangedEventArgs.Field);

            await colorPicker.Find("input").ChangeAsync("#180f6fff");
            comp.Instance.FormFieldChangedEventArgs.NewValue.Should().Be(new MudColor("#180f6fff"));
            colorPicker.Instance.Should().Be(comp.Instance.FormFieldChangedEventArgs.Field);
        }

        /// <summary>
        /// When Validation is set on a Form, it should only set validation on fields that have a For parameter
        /// </summary>
        [Test]
        public void FormAutoValidationSet()
        {
            var comp = Context.Render<FormAutomaticValidationTest>();
            var textComps = comp.FindComponents<MudTextField<string>>();
            var dateComps = comp.FindComponents<MudDatePicker>();

            textComps[0].Instance.For.Should().NotBeNull(); //For is set
            textComps[1].Instance.For.Should().BeNull(); //For is not set
            dateComps[0].Instance.For.Should().NotBeNull(); //For is set
            dateComps[1].Instance.For.Should().BeNull(); //For is not set

            //Ensure Validation is only set where For is set
            textComps[0].Instance.Validation.Should().NotBeNull(); //Validation is set
            textComps[1].Instance.Validation.Should().BeNull(); //Validation is not set
            dateComps[0].Instance.Validation.Should().NotBeNull(); //Validation is set
            dateComps[1].Instance.Validation.Should().BeNull(); //Validation is not set
        }

        /// <summary>
        /// Ensures that all child components are Readonly when the Form is Readonly
        /// </summary>
        [Test]
        public async Task FormReadonly()
        {
            var comp = Context.Render<FormReadOnlyDisabledTest>();

            var textField = comp.FindComponents<MudTextField<string>>()[0];
            var maskedTextField = comp.FindComponents<MudTextField<string>>()[1];
            var checkBox = comp.FindComponent<MudCheckBox<bool>>();
            var radioGroup = comp.FindComponent<MudRadioGroup<string>>();
            var switch_ = comp.FindComponent<MudSwitch<bool>>();
            var select = comp.FindComponent<MudSelect<string>>(); //at present, we can't test if select is readonly based on attribute or classname. A future PR should enable this.
            var colorPicker = comp.FindComponent<MudColorPicker>();
            var datePicker = comp.FindComponent<MudDatePicker>();
            var dateRangePicker = comp.FindComponent<MudDateRangePicker>();
            var timePicker = comp.FindComponent<MudTimePicker>();
            var autocomplete = comp.FindComponent<MudAutocomplete<string>>();
            var numericField = comp.FindComponent<MudNumericField<int>>();
            var fileUpload = comp.FindComponent<MudFileUpload<IBrowserFile>>();

            //form readonly = false, comp readonly = false
            textField.Find("input").HasAttribute("readonly").Should().BeFalse();
            maskedTextField.Find("input").HasAttribute("readonly").Should().BeFalse();
            checkBox.Find("label").ClassList.Should().NotContain("mud-readonly");
            radioGroup.Find("label").ClassList.Should().NotContain("mud-readonly");
            switch_.Find("label").ClassList.Should().NotContain("mud-readonly");
            autocomplete.Find("input").HasAttribute("readonly").Should().BeFalse();
            numericField.Find("input").HasAttribute("readonly").Should().BeFalse();
            fileUpload.Find("input").HasAttribute("disabled").Should().BeFalse(); //readonly = disabled in the calse of fileUpload

            //form readonly = true, comp readonly = false
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.FormReadOnly, true).Add(p => p.CompReadOnly, false));

            textField.Find("input").HasAttribute("readonly").Should().BeTrue();
            maskedTextField.Find("input").HasAttribute("readonly").Should().BeTrue();
            checkBox.Find("label").ClassList.Should().Contain("mud-readonly");
            radioGroup.Find("label").ClassList.Should().Contain("mud-readonly");
            switch_.Find("label").ClassList.Should().Contain("mud-readonly");
            autocomplete.Find("input").HasAttribute("readonly").Should().BeTrue();
            numericField.Find("input").HasAttribute("readonly").Should().BeTrue();
            fileUpload.Find("input").HasAttribute("disabled").Should().BeTrue();

            //form readonly = false, comp readonly = true
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.FormReadOnly, false).Add(p => p.CompReadOnly, true));

            textField.Find("input").HasAttribute("readonly").Should().BeTrue();
            maskedTextField.Find("input").HasAttribute("readonly").Should().BeTrue();
            checkBox.Find("label").ClassList.Should().Contain("mud-readonly");
            radioGroup.Find("label").ClassList.Should().Contain("mud-readonly");
            switch_.Find("label").ClassList.Should().Contain("mud-readonly");
            autocomplete.Find("input").HasAttribute("readonly").Should().BeTrue();
            numericField.Find("input").HasAttribute("readonly").Should().BeTrue();
            fileUpload.Find("input").HasAttribute("disabled").Should().BeFalse(); //the file upload can't be readonly

            //form readonly = false, comp readonly = false
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.FormReadOnly, false).Add(p => p.CompReadOnly, false));

            textField.Find("input").HasAttribute("readonly").Should().BeFalse();
            maskedTextField.Find("input").HasAttribute("readonly").Should().BeFalse();
            checkBox.Find("label").ClassList.Should().NotContain("mud-readonly");
            radioGroup.Find("label").ClassList.Should().NotContain("mud-readonly");
            switch_.Find("label").ClassList.Should().NotContain("mud-readonly");
            autocomplete.Find("input").HasAttribute("readonly").Should().BeFalse();
            numericField.Find("input").HasAttribute("readonly").Should().BeFalse();
            fileUpload.Find("input").HasAttribute("disabled").Should().BeFalse();
        }

        /// <summary>
        /// Ensures that all child components are Disabled when the Form is Disabled
        /// </summary>
        [Test]
        public async Task FormDisabled()
        {
            var comp = Context.Render<FormReadOnlyDisabledTest>();

            var textField = comp.FindComponents<MudTextField<string>>()[0];
            var maskedTextField = comp.FindComponents<MudTextField<string>>()[1];
            var checkBox = comp.FindComponent<MudCheckBox<bool>>();
            var radioGroup = comp.FindComponent<MudRadioGroup<string>>();
            var switch_ = comp.FindComponent<MudSwitch<bool>>();
            var select = comp.FindComponent<MudSelect<string>>();
            var colorPicker = comp.FindComponent<MudColorPicker>();
            var datePicker = comp.FindComponent<MudDatePicker>();
            var dateRangePicker = comp.FindComponent<MudDateRangePicker>();
            var timePicker = comp.FindComponent<MudTimePicker>();
            var autocomplete = comp.FindComponent<MudAutocomplete<string>>();
            var numericField = comp.FindComponent<MudNumericField<int>>();
            var fileUpload = comp.FindComponent<MudFileUpload<IBrowserFile>>();

            //form disabled = false, comp disabled = false
            textField.Find("input").HasAttribute("disabled").Should().BeFalse();
            maskedTextField.Find("input").HasAttribute("disabled").Should().BeFalse();
            checkBox.Find("input").HasAttribute("disabled").Should().BeFalse();
            radioGroup.Find("input").HasAttribute("disabled").Should().BeFalse();
            switch_.Find("input").HasAttribute("disabled").Should().BeFalse();
            select.Find("input").HasAttribute("disabled").Should().BeFalse();
            colorPicker.Find("input").HasAttribute("disabled").Should().BeFalse();
            datePicker.Find("input").HasAttribute("disabled").Should().BeFalse();
            dateRangePicker.Find("input").HasAttribute("disabled").Should().BeFalse();
            timePicker.Find("input").HasAttribute("disabled").Should().BeFalse();
            autocomplete.Find("input").HasAttribute("disabled").Should().BeFalse();
            numericField.Find("input").HasAttribute("disabled").Should().BeFalse();
            fileUpload.Find("input").HasAttribute("disabled").Should().BeFalse();

            //form disabled = true, comp disabled = false
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.FormDisabled, true).Add(p => p.CompDisabled, false));

            textField.Find("input").HasAttribute("disabled").Should().BeTrue();
            maskedTextField.Find("input").HasAttribute("disabled").Should().BeTrue();
            checkBox.Find("input").HasAttribute("disabled").Should().BeTrue();
            radioGroup.Find("input").HasAttribute("disabled").Should().BeTrue();
            switch_.Find("input").HasAttribute("disabled").Should().BeTrue();
            select.Find("input").HasAttribute("disabled").Should().BeTrue();
            colorPicker.Find("input").HasAttribute("disabled").Should().BeTrue();
            datePicker.Find("input").HasAttribute("disabled").Should().BeTrue();
            dateRangePicker.Find("input").HasAttribute("disabled").Should().BeTrue();
            timePicker.Find("input").HasAttribute("disabled").Should().BeTrue();
            autocomplete.Find("input").HasAttribute("disabled").Should().BeTrue();
            numericField.Find("input").HasAttribute("disabled").Should().BeTrue();
            fileUpload.Find("input").HasAttribute("disabled").Should().BeTrue();

            //form disabled = false, comp disabled = true
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.FormDisabled, false).Add(p => p.CompDisabled, true));

            textField.Find("input").HasAttribute("disabled").Should().BeTrue();
            maskedTextField.Find("input").HasAttribute("disabled").Should().BeTrue();
            checkBox.Find("input").HasAttribute("disabled").Should().BeTrue();
            radioGroup.Find("input").HasAttribute("disabled").Should().BeTrue();
            switch_.Find("input").HasAttribute("disabled").Should().BeTrue();
            select.Find("input").HasAttribute("disabled").Should().BeTrue();
            colorPicker.Find("input").HasAttribute("disabled").Should().BeTrue();
            datePicker.Find("input").HasAttribute("disabled").Should().BeTrue();
            dateRangePicker.Find("input").HasAttribute("disabled").Should().BeTrue();
            timePicker.Find("input").HasAttribute("disabled").Should().BeTrue();
            autocomplete.Find("input").HasAttribute("disabled").Should().BeTrue();
            numericField.Find("input").HasAttribute("disabled").Should().BeTrue();
            fileUpload.Find("input").HasAttribute("disabled").Should().BeTrue();

            //form disabled = false, comp disabled = false
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.FormDisabled, false).Add(p => p.CompDisabled, false));

            textField.Find("input").HasAttribute("disabled").Should().BeFalse();
            maskedTextField.Find("input").HasAttribute("disabled").Should().BeFalse();
            checkBox.Find("input").HasAttribute("disabled").Should().BeFalse();
            radioGroup.Find("input").HasAttribute("disabled").Should().BeFalse();
            switch_.Find("input").HasAttribute("disabled").Should().BeFalse();
            select.Find("input").HasAttribute("disabled").Should().BeFalse();
            colorPicker.Find("input").HasAttribute("disabled").Should().BeFalse();
            datePicker.Find("input").HasAttribute("disabled").Should().BeFalse();
            dateRangePicker.Find("input").HasAttribute("disabled").Should().BeFalse();
            timePicker.Find("input").HasAttribute("disabled").Should().BeFalse();
            autocomplete.Find("input").HasAttribute("disabled").Should().BeFalse();
            numericField.Find("input").HasAttribute("disabled").Should().BeFalse();
            fileUpload.Find("input").HasAttribute("disabled").Should().BeFalse();
        }

        /// <summary>
        /// Ensures the child MudForm correctly inherits ReadOnly and applies it to its children
        /// </summary>
        [Test]
        public async Task FormNestedReadOnly()
        {
            var comp = Context.Render<FormNestedReadOnlyDisabledTest>();
            comp.FindAll(".mud-checkbox.mud-readonly").Count.Should().Be(0);

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.ReadOnly, true));
            comp.FindAll(".mud-checkbox.mud-readonly").Count.Should().Be(1);

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.NestedReadOnly, true));
            comp.FindAll(".mud-checkbox.mud-readonly").Count.Should().Be(1);

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.ReadOnly, true).Add(p => p.NestedReadOnly, true));
            comp.FindAll(".mud-checkbox.mud-readonly").Count.Should().Be(1);

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.ReadOnly, false).Add(p => p.NestedReadOnly, false));
            comp.FindAll(".mud-checkbox.mud-readonly").Count.Should().Be(0);
        }

        /// <summary>
        /// Ensures the child MudForm correctly inherits Disabled and applies it to its children
        /// </summary>
        [Test]
        public async Task FormNestedDisabled()
        {
            var comp = Context.Render<FormNestedReadOnlyDisabledTest>();
            comp.FindAll(".mud-checkbox.mud-disabled").Count.Should().Be(0);

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Disabled, true));
            comp.FindAll(".mud-checkbox.mud-disabled").Count.Should().Be(1);

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.NestedDisabled, true));
            comp.FindAll(".mud-checkbox.mud-disabled").Count.Should().Be(1);

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Disabled, true).Add(p => p.NestedDisabled, true));
            comp.FindAll(".mud-checkbox.mud-disabled").Count.Should().Be(1);

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Disabled, false).Add(p => p.NestedDisabled, false));
            comp.FindAll(".mud-checkbox.mud-disabled").Count.Should().Be(0);
        }

        [Test]
        public async Task FormWithChildForm()
        {
            var comp = Context.Render<FormWithChildFormTest>();
            var childFormSwitch = comp.Find(".mud-switch-input");
            var parentForm = comp.FindComponent<MudForm>().Instance;
            var parentTextFieldCmp = comp.FindComponent<MudTextField<string>>();
            var parentTextField = parentTextFieldCmp.Instance;
            // check initial state: form should not be valid, but text field does not display an error initially!
            parentForm.IsValid.Should().Be(false);
            parentTextField.GetState(x => x.Error).Should().BeFalse();
            parentTextField.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            await parentTextFieldCmp.Find("input").ChangeAsync("Marilyn Manson");
            parentForm.IsValid.Should().Be(true);
            parentForm.Errors.Length.Should().Be(0);
            parentTextField.GetState(x => x.Error).Should().BeFalse();
            parentTextField.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            // display the child form
            await childFormSwitch.ChangeAsync(true);
            var forms = comp.FindComponents<MudForm>();
            forms.Count.Should().Be(2);
            var childForm = forms[1];
            childForm.Instance.IsValid.Should().BeFalse();
            parentForm.IsValid.Should().Be(false);

            // remove the child form
            await childFormSwitch.ChangeAsync(false);
            forms = comp.FindComponents<MudForm>();
            forms.Count.Should().Be(1);
            parentForm.IsValid.Should().BeTrue();
        }

        [Test]
        public async Task FormComponent_Should_UpdateValidationMessagesOnEditContextChanged()
        {
            var comp = Context.Render<FormEditContextMessagesTest>();
            var validator = comp.FindComponent<FormComponentUpdateValidationMessagesValidator>();
            var errorMessage = "some error";

            await validator.InvokeAsync(() => validator.Instance.AddError(nameof(FormComponentUpdateValidationMessagesModel.Name), errorMessage));

            var tf = comp.FindComponent<MudTextField<string>>();
            tf.Instance.ValidationErrors.Should().HaveCount(1).And.Contain(new[] { errorMessage });

            await validator.InvokeAsync(() => validator.Instance.ClearErrors());

            tf.Instance.ValidationErrors.Should().HaveCount(0);
        }

        /// <summary>
        /// 
        /// </summary>
        [Test]
        public async Task FormComponent_ErrorTextTwoWayBinding()
        {
            var comp = Context.Render<FormWithErrorTextTwoWayBindingTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var textField = comp.FindComponent<MudTextField<string>>().Instance;

            // check initial state: ErrorText and bound Property should be the default value defined inside the component property.
            comp.Instance.BoundErrorText.Should().Be("Default value not changed by binding");
            textField.GetState(x => x.ErrorText).Should().Be("Default value not changed by binding");

            // call validation on the textfield: now the error text should be null and the bound property aswell
            await comp.InvokeAsync(() => textField.ValidateAsync());
            textField.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            comp.Instance.BoundErrorText.Should().BeNullOrEmpty();

            // empty the input text and call validation: now the error text and the bound property should be the validation error message.
            await comp.Find("input").ChangeAsync("");
            await comp.InvokeAsync(() => textField.ValidateAsync());
            textField.GetState(x => x.ErrorText).Should().Be("EmptyOrWhitespace!");
            comp.Instance.BoundErrorText.Should().Be("EmptyOrWhitespace!");
            comp.Markup.Should().Contain("EmptyOrWhitespace!");
        }

        /// <summary>
        /// CheckBox should be validated like every other form component when ticked using mouse
        /// </summary>
        [Test]
        public async Task FormWithCheckBox_When_CheckBoxTickedUsingMouse()
        {
            var localizer = Context.Services.GetRequiredService<InternalMudLocalizer>();
            var comp = Context.Render<FormWithCheckBoxTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var checkBox = comp.FindComponent<MudCheckBox<bool>>().Instance;

            // check initial state: form should not be valid because checkBox is required
            form.IsValid.Should().Be(false);
            checkBox.GetState(x => x.Error).Should().BeFalse();
            checkBox.GetState(x => x.ErrorText).Should().BeNullOrEmpty();

            // tick checkBox with an emulated mouse click
            await comp.Find("input").ChangeAsync(true);
            form.IsTouched.Should().Be(true);
            form.IsValid.Should().Be(true);
            form.Errors.Length.Should().Be(0);
            checkBox.GetState(x => x.Error).Should().BeFalse();
            checkBox.GetState(x => x.ErrorText).Should().BeNullOrEmpty();

            // untick checkBox with an emulated mouse click
            await comp.Find("input").ChangeAsync(false);
            form.IsValid.Should().Be(false);
            form.Errors.Length.Should().Be(1);
            form.Errors[0].Should().Be(localizer[LanguageResource.MudFormComponent_Required]);
            checkBox.GetState(x => x.Error).Should().BeTrue();
            checkBox.GetState(x => x.ErrorText).Should().Be(localizer[LanguageResource.MudFormComponent_Required]);
        }

        /// <summary>
        /// CheckBox should be validated like every other form component when ticked using keyboard
        /// </summary>
        [Test]
        public void FormWithCheckBox_When_CheckBoxTickedUsingKeyboard()
        {
            var localizer = Context.Services.GetRequiredService<InternalMudLocalizer>();
            var comp = Context.Render<FormWithCheckBoxTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var checkBox = comp.FindComponent<MudCheckBox<bool>>().Instance;

            // check initial state: form should not be valid because checkBox is required
            form.IsValid.Should().Be(false);
            checkBox.GetState(x => x.Error).Should().BeFalse();
            checkBox.GetState(x => x.ErrorText).Should().BeNullOrEmpty();

            // tick checkBox with a key press
            comp.Find("input").KeyDown(Key.Space);
            form.IsTouched.Should().Be(true);
            form.IsValid.Should().Be(true);
            form.Errors.Length.Should().Be(0);
            checkBox.GetState(x => x.Error).Should().BeFalse();
            checkBox.GetState(x => x.ErrorText).Should().BeNullOrEmpty();

            // untick checkBox with a key press
            comp.Find("input").KeyDown(Key.Space);
            form.IsValid.Should().Be(false);
            form.Errors.Length.Should().Be(1);
            form.Errors[0].Should().Be(localizer[LanguageResource.MudFormComponent_Required]);
            checkBox.GetState(x => x.Error).Should().BeTrue();
            checkBox.GetState(x => x.ErrorText).Should().Be(localizer[LanguageResource.MudFormComponent_Required]);
        }

        [Test]
        public async Task FormSpacingClass()
        {
            var comp = Context.Render<MudForm>();

            for (var i = 0; i <= 20; i++)
            {
                await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Spacing, i));
                comp.Find("form.mud-form").ClassList.Should().Contain($"gap-{i}");
            }
        }

        [Test]
        public async Task ChildForm_TouchChangedPropagate()
        {
            var comp = Context.Render<FormWithChildFormTest>();
            var childFormSwitch = () => comp.Find(".mud-switch-input");
            var parentForm = comp.FindComponent<MudForm>().Instance;
            // display the child form
            await childFormSwitch().ChangeAsync(true);
            var forms = comp.FindComponents<MudForm>();
            forms.Count.Should().Be(2);
            var childForm = forms[1];
            var childTextFieldCmp = childForm.FindComponent<MudTextField<string>>();
            childForm.Instance.IsValid.Should().BeFalse();
            parentForm.IsValid.Should().Be(false);

            // triggering childform touch should trigger parent form touched
            await childTextFieldCmp.Find("input").ChangeAsync("Marilyn Manson");

            // verify child and parent touch events happened
            comp.Instance.IsParentTouchChanged.Should().BeTrue();
            comp.Instance.IsChildTouchChanged.Should().BeTrue();

            // verify they start as false
            await comp.InvokeAsync(async () => await parentForm.ResetAsync());
            comp.Instance.IsParentTouchChanged.Should().BeFalse();
            comp.Instance.IsChildTouchChanged.Should().BeFalse();
        }

        /// <summary>
        /// Resetting or validating reaches the remaining child forms when the first one replaces another, and skips the removed one.
        /// </summary>
        [TestCase(nameof(MudForm.ResetAsync))]
        [TestCase(nameof(MudForm.ResetValidationAsync))]
        [TestCase(nameof(MudForm.ValidateAsync))]
        public async Task ChildForms_ReplacedByFirstChildForm(string method)
        {
            var processed = new List<string>();
            IRenderedComponent<MudForm> comp = null;
            comp = Context.Render<MudForm>(parameters => parameters
                .Add(x => x.ChildContent, builder =>
                {
                    foreach (var name in new[] { "first", processed.Count == 0 ? "removed" : "added", "last" })
                    {
                        builder.OpenComponent<MudForm>(0);
                        builder.AddComponentParameter(1, nameof(MudForm.ErrorsChanged), EventCallback.Factory.Create<string[]>(this, () =>
                        {
                            processed.Add(name);
                            ((IMudStateHasChanged)comp.Instance).StateHasChanged();
                        }));
                        builder.SetKey(name);
                        builder.CloseComponent();
                    }
                }));

            await comp.InvokeAsync(() => method switch
            {
                nameof(MudForm.ResetAsync) => comp.Instance.ResetAsync(),
                nameof(MudForm.ResetValidationAsync) => comp.Instance.ResetValidationAsync(),
                _ => comp.Instance.ValidateAsync(),
            });

            processed.Should().Equal("first", "last");
        }

        /// <summary>
        /// Regression test for: https://github.com/MudBlazor/MudBlazor/issues/12012.
        /// When a form has a validation error and the bound property is updated through code,
        /// the validation error should be cleared if the new value is valid, or updated if still invalid.
        /// </summary>
        [Test]
        public async Task FormValidationErrorClearedOnProgrammaticValueChange()
        {
            var comp = Context.Render<FormWithSingleTextField>();
            var form = comp.FindComponent<MudForm>().Instance;
            var textFieldComp = comp.FindComponent<MudTextField<string>>();
            var textField = textFieldComp.Instance;

            // Set validation that requires non-empty string
            await textFieldComp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Required, true)
                .Add(x => x.RequiredError, "This field is required"));

            // Simulate user interaction: Tab out of field to trigger validation error
            await textFieldComp.Find("input").BlurAsync();
            await comp.WaitForAssertionAsync(() =>
            {
                form.IsValid.Should().BeFalse();
                textField.GetState(x => x.Error).Should().BeTrue();
                textField.GetState(x => x.ErrorText).Should().Be("This field is required");
            });

            // Now set a valid value programmatically through parameter binding
            await textFieldComp.SetParametersAndRenderAsync(parameters =>
                parameters.Add(x => x.Value, "Valid Value"));

            // The validation error should be cleared because the value is now valid
            await comp.WaitForAssertionAsync(() =>
            {
                form.IsValid.Should().BeTrue();
                textField.GetState(x => x.Error).Should().BeFalse();
                textField.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            });

            // Clear the value programmatically through parameter binding
            await textFieldComp.SetParametersAndRenderAsync(parameters =>
                parameters.Add(x => x.Value, string.Empty));

            // The validation error should reappear because the value is now invalid
            await comp.WaitForAssertionAsync(() =>
            {
                form.IsValid.Should().BeFalse();
                textField.GetState(x => x.Error).Should().BeTrue();
                textField.GetState(x => x.ErrorText).Should().Be("This field is required");
            });
        }

        /// <summary>
        /// #11828: while unparsable text is present, the conversion error fails the form.
        /// </summary>
        [Test]
        public async Task ConversionError_WhileInvalidTextPresent_FailsForm()
        {
            var (form, comp, field) = RenderNumberForm();

            await comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "ABCDE" });
            field.ConversionError.Should().BeTrue();
            field.GetErrorText().Should().Be("Not a valid number");
            comp.Find("input").GetAttribute("value").Should().Be("ABCDE", "the unparsable text is preserved, not silently discarded");

            await comp.InvokeAsync(form.ValidateAsync);
            form.IsValid.Should().BeFalse();
            form.Errors.Should().Contain("Not a valid number");
        }

        /// <summary>
        /// #11828: clearing the unparsable text clears the conversion error; the non-required form validates clean again.
        /// </summary>
        [Test]
        public async Task ConversionError_UserClearsInvalidText_FormBecomesValid()
        {
            var (form, comp, field) = RenderNumberForm();

            await comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "ABCDE" });
            field.ConversionError.Should().BeTrue();

            await comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "" });
            field.ConversionError.Should().BeFalse("the offending input is gone");

            await comp.InvokeAsync(form.ValidateAsync);
            form.IsValid.Should().BeTrue();
            form.Errors.Should().BeEmpty();
            field.HasErrors.Should().BeFalse();
        }

        /// <summary>
        /// #11828: ResetValidationAsync drops the conversion error so a later form validation cannot resurrect it.
        /// </summary>
        [Test]
        public async Task ConversionError_ResetValidation_ClearsIt()
        {
            var (form, comp, field) = RenderNumberForm();

            await comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "ABCDE" });
            await comp.InvokeAsync(form.ValidateAsync);
            form.IsValid.Should().BeFalse();

            await comp.InvokeAsync(form.ResetValidationAsync);
            field.ConversionError.Should().BeFalse();

            await comp.InvokeAsync(form.ValidateAsync);
            form.IsValid.Should().BeTrue();
            form.Errors.Should().BeEmpty();
        }

        /// <summary>
        /// #11704: setting a new Value programmatically from the parent clears a stale conversion error and re-validates the form.
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public async Task ConversionError_ProgrammaticValueUpdate_ClearsError(bool startWithNonEmptyGuid)
        {
            var initial = startWithNonEmptyGuid ? new Guid("11111111-1111-1111-1111-111111111111") : Guid.Empty;
            var boundValue = initial;
            var comp = Context.Render<MudForm>(p => p
                .Add(x => x.ValidationDelay, 0)
                .AddChildContent<MudTextField<Guid>>(tf => tf
                    .Bind(x => x.Value, boundValue, v => boundValue = v)));

            var form = comp.Instance;
            var fieldComp = comp.FindComponent<MudTextField<Guid>>();
            var field = fieldComp.Instance;

            await comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "not-a-guid" });
            await comp.Find("input").BlurAsync();

            // bUnit's Bind only updates the local, so hand the committed value back as the parent's two-way binding would.
            await fieldComp.SetParametersAndRenderAsync(p => p.Add(x => x.Value, boundValue));

            field.ConversionError.Should().BeTrue();
            field.HasErrors.Should().BeTrue();
            form.IsValid.Should().BeFalse();
            form.Errors.Should().NotBeEmpty();

            var validGuid = new Guid("22222222-2222-2222-2222-222222222222");
            await fieldComp.SetParametersAndRenderAsync(p => p.Add(x => x.Value, validGuid));

            field.ConversionError.Should().BeFalse();
            field.ConversionErrorMessage.Should().BeNull();
            field.HasErrors.Should().BeFalse();
            field.GetErrorText().Should().BeNull();
            comp.Find("input").GetAttribute("value").Should().Be(validGuid.ToString());
            form.IsValid.Should().BeTrue();
            form.Errors.Should().BeEmpty();
        }

        /// <summary>
        /// #11704 guard: a child-originated two-way binding echo back from invalid input must not clear the conversion error.
        /// </summary>
        [Test]
        public async Task ConversionError_ChildOriginatedBindEcho_DoesNotClearError()
        {
            var boundValue = new Guid("11111111-1111-1111-1111-111111111111");
            var comp = Context.Render<MudForm>(p => p
                .Add(x => x.ValidationDelay, 0)
                .AddChildContent<MudTextField<Guid>>(tf => tf
                    .Bind(x => x.Value, boundValue, v => boundValue = v)));

            var fieldComp = comp.FindComponent<MudTextField<Guid>>();
            var field = fieldComp.Instance;

            await comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "not-a-guid" });

            boundValue.Should().Be(Guid.Empty);

            // bUnit's Bind only updates the local, so hand the committed value back as the parent's two-way binding would.
            await fieldComp.SetParametersAndRenderAsync(p => p.Add(x => x.Value, boundValue));

            field.ConversionError.Should().BeTrue();
            field.HasErrors.Should().BeTrue();
            field.GetErrorText().Should().NotBeNullOrEmpty();
        }

        /// <summary>
        /// A parent that stores a different value for a failed conversion's fallback keeps the conversion error, and a later value set by the app still clears it.
        /// </summary>
        [Test]
        public async Task ConversionError_ParentCoercesFallbackValue_KeepsError()
        {
            var comp = Context.Render<FormCoercedValueTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var field = comp.FindComponent<MudTextField<int?>>().Instance;

            await comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "1..2" });

            comp.Find("#age").TextContent.Should().Be("0");
            field.ConversionError.Should().BeTrue();
            comp.Find("input").GetAttribute("aria-invalid").Should().Be("true");
            form.IsValid.Should().BeFalse();

            await comp.InvokeAsync(() => comp.Instance.SetAge(9));

            field.ConversionError.Should().BeFalse();
            comp.Find("input").GetAttribute("aria-invalid").Should().Be("false");
            form.IsValid.Should().BeTrue();
        }

        /// <summary>
        /// #11704: setting a new Value programmatically clears a staged conversion error from EditContext inside an EditForm.
        /// </summary>
        [Test]
        public async Task ConversionError_ProgrammaticValueUpdate_InEditForm_ClearsStagedMessage()
        {
            var model = new GuidEditModel();
            var editContext = new EditContext(model);
            var comp = Context.Render<EditForm>(p => p
                .Add(x => x.EditContext, editContext)
                .Add<MudTextField<Guid>, EditContext>(x => x.ChildContent, _ => tf => tf
                    .Bind(x => x.Value, model.Id, v => model.Id = v)
                    .Add(x => x.For, () => model.Id)));

            var fieldComp = comp.FindComponent<MudTextField<Guid>>();
            var field = fieldComp.Instance;

            await comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "not-a-guid" });
            await comp.Find("input").BlurAsync();

            field.ConversionError.Should().BeTrue();
            editContext.GetValidationMessages().Should().NotBeEmpty();

            var validGuid = new Guid("22222222-2222-2222-2222-222222222222");
            model.Id = validGuid;
            await fieldComp.SetParametersAndRenderAsync(p => p.Add(x => x.Value, validGuid));

            field.ConversionError.Should().BeFalse();
            field.HasErrors.Should().BeFalse();
            editContext.GetValidationMessages().Should().BeEmpty();
        }

        private sealed class GuidEditModel
        {
            public Guid Id { get; set; }
        }

        private (MudForm Form, IRenderedComponent<MudForm> Comp, MudTextField<int?> Field) RenderNumberForm()
        {
            var comp = Context.Render<MudForm>(p => p
                .Add(x => x.ValidationDelay, 0)
                .AddChildContent<MudTextField<int?>>());
            return (comp.Instance, comp, comp.FindComponent<MudTextField<int?>>().Instance);
        }

        /// <summary>
        /// #13769: OnEnterPressed waits for the Enter keyup so a value committed on change between keydown and keyup is already applied.
        /// </summary>
        [TestCase("Enter")]
        [TestCase("NumpadEnter")]
        public async Task OnEnterPressed_InvokedOnKeyUp_AfterValueCommitted(string key)
        {
            var observed = new List<string>();
            string value = null;
            var comp = RenderEnterForm(() => observed.Add(value), v => value = v);

            await comp.Find("form").KeyDownAsync(new KeyboardEventArgs { Key = key });
            await comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "a" });
            observed.Should().BeEmpty();

            await comp.Find("form").KeyUpAsync(new KeyboardEventArgs { Key = key });
            observed.Should().Equal("a");
        }

        /// <summary>
        /// OnEnterPressed does not wait for a change commit that is still awaiting an asynchronous TextChanged callback.
        /// </summary>
        [Test]
        public async Task OnEnterPressed_PendingAsyncTextChanged_ValueNotYetApplied()
        {
            var observed = new List<string>();
            string value = null;
            var textChanged = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var comp = RenderEnterForm(() => observed.Add(value), v => value = v, _ => textChanged.Task);

            await comp.Find("form").KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });
            var change = comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "a" });
            change.IsCompleted.Should().BeFalse();
            observed.Should().BeEmpty();

            await comp.Find("form").KeyUpAsync(new KeyboardEventArgs { Key = "Enter" });
            observed.Should().ContainSingle().Which.Should().BeNull();

            textChanged.SetResult();
            await change;
            value.Should().Be("a");
        }

        /// <summary>
        /// An Enter keyup without a preceding Enter keydown does not invoke OnEnterPressed.
        /// </summary>
        [Test]
        public async Task OnEnterPressed_KeyUpWithoutKeyDown_NotInvoked()
        {
            var invocations = 0;
            var comp = RenderEnterForm(() => invocations++);

            await comp.Find("form").KeyUpAsync(new KeyboardEventArgs { Key = "Enter" });

            invocations.Should().Be(0);
        }

        /// <summary>
        /// A different key pressed while Enter is still held does not disarm OnEnterPressed, matching the keydown behavior it replaced.
        /// </summary>
        [Test]
        public async Task OnEnterPressed_OtherKeyDownAfterEnter_Invoked()
        {
            var invocations = 0;
            var comp = RenderEnterForm(() => invocations++);

            await comp.Find("form").KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });
            await comp.Find("form").KeyDownAsync(new KeyboardEventArgs { Key = "a" });
            await comp.Find("form").KeyUpAsync(new KeyboardEventArgs { Key = "a" });
            await comp.Find("form").KeyUpAsync(new KeyboardEventArgs { Key = "Enter" });

            invocations.Should().Be(1);
        }

        /// <summary>
        /// Key handlers passed to MudForm as attributes still run, with or without OnEnterPressed.
        /// </summary>
        [Test]
        public async Task UserKeyHandler_Invoked(
            [Values("onkeydown", "onkeyup")] string eventName,
            [Values] bool withOnEnterPressed,
            [Values("TypedCallback", "EventArgsCallback", "ObjectCallback", "UntypedCallback", "Action", "ActionWithArgs", "FuncTask", "FuncTaskWithArgs", "CustomDelegate")] string handlerShape)
        {
            var received = new List<object>();
            object handler = handlerShape switch
            {
                "TypedCallback" => EventCallback.Factory.Create<KeyboardEventArgs>(this, received.Add),
                "EventArgsCallback" => EventCallback.Factory.Create<EventArgs>(this, received.Add),
                "ObjectCallback" => EventCallback.Factory.Create<object>(this, received.Add),
                "UntypedCallback" => EventCallback.Factory.Create(this, () => received.Add(null)),
                "Action" => new Action(() => received.Add(null)),
                "ActionWithArgs" => new Action<KeyboardEventArgs>(received.Add),
                "FuncTask" => new Func<Task>(() => { received.Add(null); return Task.CompletedTask; }),
                "FuncTaskWithArgs" => new Func<KeyboardEventArgs, Task>(a => { received.Add(a); return Task.CompletedTask; }),
                "CustomDelegate" => new KeyboardHandler(received.Add),
                _ => throw new ArgumentOutOfRangeException(nameof(handlerShape)),
            };
            var takesArgs = handlerShape is not ("UntypedCallback" or "Action" or "FuncTask");
            var comp = Context.Render<MudForm>(p =>
            {
                p.AddUnmatched(eventName, handler);
                if (withOnEnterPressed)
                {
                    p.Add(x => x.OnEnterPressed, () => { });
                }
            });

            var args = new KeyboardEventArgs { Key = "Enter" };
            if (eventName == "onkeydown")
            {
                await comp.Find("form").KeyDownAsync(args);
            }
            else
            {
                await comp.Find("form").KeyUpAsync(args);
            }

            received.Should().ContainSingle();
            if (takesArgs)
            {
                received[0].Should().BeSameAs(args);
            }
        }

        /// <summary>
        /// The keyup that started a dispatch calls the onkeyup handler it started with, even when OnEnterPressed rerenders the parent and replaces that handler.
        /// </summary>
        [Test]
        public async Task UserKeyUpHandler_CapturedBeforeOnEnterPressed()
        {
            var comp = Context.Render<FormEnterPressedSwapsKeyUpHandlerTest>();

            await comp.Find("form").KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });
            await comp.Find("form").KeyUpAsync(new KeyboardEventArgs { Key = "Enter" });

            comp.Instance.Calls.Should().Equal("enter", "original");
        }

        /// <summary>
        /// A user onkeyup handler still runs when OnEnterPressed throws.
        /// </summary>
        [Test]
        public async Task UserKeyUpHandler_InvokedWhenOnEnterPressedThrows()
        {
            var userCalls = 0;
            var comp = Context.Render<MudForm>(p => p
                .AddUnmatched("onkeyup", EventCallback.Factory.Create<KeyboardEventArgs>(this, () => userCalls++))
                .Add(x => x.OnEnterPressed, () => throw new InvalidOperationException()));

            await comp.Find("form").KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });
            var keyUp = () => comp.Find("form").KeyUpAsync(new KeyboardEventArgs { Key = "Enter" });

            await keyUp.Should().ThrowAsync<InvalidOperationException>();
            userCalls.Should().Be(1);
        }

        /// <summary>
        /// A derived input can run a value sync through SuppressInteractionEffectsWhileAsync without firing FieldChanged on its form.
        /// </summary>
        [Test]
        public async Task DerivedInputSyncInsideSuppressionDoesNotFireFieldChanged()
        {
            var changes = new List<FormFieldChangedEventArgs>();
            var comp = Context.Render<MudForm>(p => p
                .Add(x => x.FieldChanged, changes.Add)
                .AddChildContent<CodeSyncTextField>());
            var field = comp.FindComponent<CodeSyncTextField>().Instance;

            await comp.InvokeAsync(() => field.SyncFromCodeAsync("Apple"));

            using (new AssertionScope())
            {
                field.SuppressedDuringSync.Should().BeTrue();
                field.IsSuppressed.Should().BeFalse();
                field.CurrentValue.Should().Be("Apple");
                changes.Should().BeEmpty();
            }

            await comp.InvokeAsync(() => field.SetFromUserAsync("Pear"));

            changes.Should().ContainSingle().Which.NewValue.Should().Be("Pear");
        }

        /// <summary>
        /// #7518: When an unparsable value is entered and the form rerenders on submit after blur,
        /// the invalid text must remain visible alongside the conversion error until cleared or replaced.
        /// </summary>
        [Test]
        public async Task MudForm_ConversionError_PreservesInvalidTextAcrossSubmitRerenderAndAllowsClearing()
        {
            int? boundValue = null;
            var comp = Context.Render<MudForm>(form => form
                .AddChildContent<MudTextField<int?>>(field => field
                    .Add(x => x.Value, boundValue)
                    .Add(x => x.ValueChanged, EventCallback.Factory.Create<int?>(this, v => boundValue = v))));

            var form = comp.Instance;
            var fieldComp = comp.FindComponent<MudTextField<int?>>();
            var field = fieldComp.Instance;

            await fieldComp.Find("input").ChangeAsync("abc");
            await fieldComp.Find("input").BlurAsync();

            field.ConversionError.Should().BeTrue();
            field.ReadText.Should().Be("abc");

            // Simulate clicking Submit: validate the form and rerender the field with the unchanged bound Value (null).
            await comp.InvokeAsync(() => form.ValidateAsync());
            await fieldComp.SetParametersAndRenderAsync(p => p.Add(x => x.Value, boundValue));

            using (new AssertionScope())
            {
                form.IsValid.Should().BeFalse();
                field.ConversionError.Should().BeTrue();
                field.HasErrors.Should().BeTrue();
                field.ReadText.Should().Be("abc");
                fieldComp.Find("input").GetAttribute("value").Should().Be("abc");
            }

            // Clearing the invalid text clears the conversion error so submitting with null succeeds.
            await fieldComp.Find("input").ChangeAsync(string.Empty);
            await fieldComp.Find("input").BlurAsync();
            await comp.InvokeAsync(() => form.ValidateAsync());
            await fieldComp.SetParametersAndRenderAsync(p => p.Add(x => x.Value, boundValue));

            using (new AssertionScope())
            {
                boundValue.Should().BeNull();
                field.ConversionError.Should().BeFalse();
                field.HasErrors.Should().BeFalse();
                field.ReadText.Should().BeNullOrEmpty();
                form.IsValid.Should().BeTrue();
            }
        }

        /// <summary>
        /// #7518: Entering unparsable text into a non-immediate field with a non-default starting value
        /// must keep the invalid text across the bind-Value echo instead of replacing it with default(T),
        /// while external Value writes, ClearAsync, ResetAsync, and ForceRender still refresh the text.
        /// </summary>
        [Test]
        public async Task MudForm_ConversionError_NonDefaultInitialValue_PreservesTextAcrossBindEcho()
        {
            int? nullableValue = 42;
            var nonNullableValue = 42;
            var comp = Context.Render<MudForm>(form => form
                .AddChildContent(builder =>
                {
                    builder.OpenComponent<MudTextField<int?>>(0);
                    builder.AddAttribute(1, nameof(MudTextField<int?>.Value), nullableValue);
                    builder.AddAttribute(2, nameof(MudTextField<int?>.ValueChanged), EventCallback.Factory.Create<int?>(this, v => nullableValue = v));
                    builder.CloseComponent();

                    builder.OpenComponent<MudTextField<int>>(3);
                    builder.AddAttribute(4, nameof(MudTextField<int>.Value), nonNullableValue);
                    builder.AddAttribute(5, nameof(MudTextField<int>.ValueChanged), EventCallback.Factory.Create<int>(this, v => nonNullableValue = v));
                    builder.CloseComponent();
                }));

            var form = comp.Instance;
            var nullableComp = comp.FindComponent<MudTextField<int?>>();
            var nonNullableComp = comp.FindComponent<MudTextField<int>>();
            var nullableField = nullableComp.Instance;
            var nonNullableField = nonNullableComp.Instance;

            // Commit invalid text on both fields and echo the updated @bind-Value values (42 -> null / 42 -> 0) back through SetParametersAsync.
            await nullableComp.Find("input").ChangeAsync("abc");
            await nullableComp.SetParametersAndRenderAsync(p => p.Add(x => x.Value, nullableValue));
            await nonNullableComp.Find("input").ChangeAsync("xyz");
            await nonNullableComp.SetParametersAndRenderAsync(p => p.Add(x => x.Value, nonNullableValue));

            using (new AssertionScope())
            {
                nullableValue.Should().BeNull();
                nullableField.ConversionError.Should().BeTrue();
                nullableField.ReadText.Should().Be("abc");
                nullableComp.Find("input").GetAttribute("value").Should().Be("abc");

                nonNullableValue.Should().Be(0);
                nonNullableField.ConversionError.Should().BeTrue();
                nonNullableField.ReadText.Should().Be("xyz");
                nonNullableComp.Find("input").GetAttribute("value").Should().Be("xyz");
            }

            // Blurring and re-rendering with the unchanged bound values must continue preserving the unparsable text.
            await nullableComp.Find("input").BlurAsync();
            await nullableComp.SetParametersAndRenderAsync(p => p.Add(x => x.Value, nullableValue));
            await nonNullableComp.Find("input").BlurAsync();
            await nonNullableComp.SetParametersAndRenderAsync(p => p.Add(x => x.Value, nonNullableValue));

            using (new AssertionScope())
            {
                nullableField.ConversionError.Should().BeTrue();
                nullableField.ReadText.Should().Be("abc");
                nullableComp.Find("input").GetAttribute("value").Should().Be("abc");

                nonNullableField.ConversionError.Should().BeTrue();
                nonNullableField.ReadText.Should().Be("xyz");
                nonNullableComp.Find("input").GetAttribute("value").Should().Be("xyz");
            }

            // ForceRender(forceTextUpdate: true) followed by a Value parameter change refreshes Text via forceTextUpdate on OnValueParameterChangedAsync.
            await comp.InvokeAsync(() => nullableField.ForceRender(true));
            nullableValue = 99;
            await nullableComp.SetParametersAndRenderAsync(p => p.Add(x => x.Value, nullableValue));
            using (new AssertionScope())
            {
                nullableField.ConversionError.Should().BeFalse();
                nullableField.ReadText.Should().Be("99");
                nullableComp.Find("input").GetAttribute("value").Should().Be("99");
            }

            // ForceRender(forceTextUpdate: true) followed by an unchanged Value rerender refreshes Text via _forceTextUpdate on SetParametersAsync.
            await comp.InvokeAsync(() => nonNullableField.ForceRender(true));
            await nonNullableComp.SetParametersAndRenderAsync(p => p.Add(x => x.Value, nonNullableValue));
            nonNullableField.ReadText.Should().Be("0");
            nonNullableComp.Find("input").GetAttribute("value").Should().Be("0");

            // Re-enter invalid text on both fields, then verify ClearAsync and form.ResetAsync clear ConversionError and Text.
            await nullableComp.Find("input").ChangeAsync("bad1");
            await nullableComp.Find("input").BlurAsync();
            await nonNullableComp.Find("input").ChangeAsync("bad2");
            await nonNullableComp.Find("input").BlurAsync();
            nullableField.ReadText.Should().Be("bad1");
            nonNullableField.ReadText.Should().Be("bad2");

            await comp.InvokeAsync(() => nullableField.ClearAsync());
            using (new AssertionScope())
            {
                nullableField.ConversionError.Should().BeFalse();
                nullableField.ReadText.Should().BeNullOrEmpty();
            }

            await comp.InvokeAsync(() => form.ResetAsync());
            using (new AssertionScope())
            {
                nonNullableField.ConversionError.Should().BeFalse();
                nonNullableField.ReadText.Should().BeNullOrEmpty();
            }
        }

        private delegate void KeyboardHandler(KeyboardEventArgs args);

        /// <summary>
        /// A text field that syncs its value the way a component outside the library would.
        /// </summary>
        private sealed class CodeSyncTextField : MudTextField<string>
        {
            public bool SuppressedDuringSync { get; private set; }

            public bool IsSuppressed => InteractionEffectsSuppressed;

            public string CurrentValue => ReadValue;

            public Task SyncFromCodeAsync(string value) => SuppressInteractionEffectsWhileAsync(async () =>
            {
                SuppressedDuringSync = InteractionEffectsSuppressed;
                await SetValueAndUpdateTextAsync(value);
            });

            public Task SetFromUserAsync(string value) => SetValueAndUpdateTextAsync(value);
        }

        private IRenderedComponent<MudForm> RenderEnterForm(Action onEnterPressed, Action<string> valueChanged = null, Func<string, Task> textChanged = null)
        {
            return Context.Render<MudForm>(p => p
                .Add(x => x.OnEnterPressed, onEnterPressed)
                .AddChildContent<MudTextField<string>>(field => field
                    .Add(x => x.ValueChanged, valueChanged ?? (_ => { }))
                    .Add(x => x.TextChanged, textChanged ?? (_ => Task.CompletedTask))));
        }
    }
}
