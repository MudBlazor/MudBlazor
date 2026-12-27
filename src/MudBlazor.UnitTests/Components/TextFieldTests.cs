using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq.Expressions;
using AwesomeAssertions;
using Bunit;
using FluentValidation;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;
using Moq;
using MudBlazor.Extensions;
using MudBlazor.Resources;
using MudBlazor.UnitTests.Dummy;
using MudBlazor.UnitTests.TestComponents.Field;
using MudBlazor.UnitTests.TestComponents.Form;
using MudBlazor.UnitTests.TestComponents.TextField;
using MudBlazor.UnitTests.Utilities;
using MudBlazor.Utilities;
using NUnit.Framework;

#nullable enable
namespace MudBlazor.UnitTests.Components
{
    [TestFixture]
    public class TextFieldTests : BunitTest
    {
        /// <summary>
        /// Text Field id should propagate to label for attribute
        /// </summary>
        [Test]
        public void TestFieldLabelFor()
        {
            var comp = Context.Render<FormIsValidTest3>();
            var label = comp.FindAll(".mud-input-label");
            label[0].Attributes.GetNamedItem("for")?.Value.Should().Be("textFieldLabelTest");
            label[1].Attributes.GetNamedItem("for")?.Value.Should().StartWith("mudinput");
        }

        /// <summary>
        /// Initial Text for double should be 0, with F1 format it should be 0.0
        /// </summary>
        [Test]
        public void TextFieldLabelFor()
        {
            var comp = Context.Render<FieldTest>();
            var label = comp.FindAll(".mud-input-label");
            label[0].Attributes.GetNamedItem("for")?.Value.Should().StartWith("mudinput");
            label[1].Attributes.GetNamedItem("for")?.Value.Should().StartWith("mudinput");
            label[2].Attributes.GetNamedItem("for")?.Value.Should().Be("fieldLabelTest");
        }

        /// <summary>
        /// Initial Text for double should be 0, with F1 format it should be 0.0
        /// </summary>
        [Test]
        public async Task TextFieldTest1()
        {
            var comp = Context.Render<MudTextField<double>>();

            // print the generated html
            // select elements needed for the test
            var textfield = comp.Instance;
            textfield.ReadValue.Should().Be(0.0);
            textfield.ReadText.Should().Be("0");

            //
            0.0.ToString("F1", CultureInfo.InvariantCulture).Should().Be("0.0");

            //
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Format, "F1")
                .Add(x => x.Culture, CultureInfo.InvariantCulture));

            textfield.ReadValue.Should().Be(0.0);
            textfield.ReadText.Should().Be("0.0");
            comp.FindAll("div.mud-input-error").Count.Should().Be(0);
        }

        /// <summary>
        /// Initial Text for double? should be null
        /// </summary>
        [Test]
        public void TextFieldTest2()
        {
            var comp = Context.Render<MudTextField<double?>>();

            // print the generated html
            // select elements needed for the test
            var textfield = comp.Instance;
            textfield.ReadValue.Should().Be(null);
            textfield.ReadText.Should().BeNullOrEmpty();
            comp.FindAll("div.mud-input-error").Count.Should().Be(0);
        }

        /// <summary>
        /// Setting the value to null should not cause a validation error
        /// </summary>
        [Test]
        public async Task TextFieldWithNullableTypes()
        {
            var comp = Context.Render<MudTextField<int?>>(parameters => parameters.Add(p => p.Value, 17));

            // print the generated html
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Value, null));
            await comp.Find("input").BlurAsync();
            comp.FindAll("div.mud-input-error").Count.Should().Be(0);
            await comp.Find("input").ChangeAsync("");
            await comp.Find("input").BlurAsync();
            comp.FindAll("div.mud-input-error").Count.Should().Be(0);
        }

        /// <summary>
        /// Setting an invalid number should show the conversion error message
        /// </summary>
        [Test]
        public async Task TextFieldConversionError()
        {
            var comp = Context.Render<MudTextField<int?>>();

            // print the generated html
            await comp.Find("input").ChangeAsync("seventeen");
            await comp.Find("input").BlurAsync();
            comp.FindAll("div.mud-input-error").Count.Should().Be(3);
            comp.Find("div.mud-input-error").TextContent.Trim().Should().Be("Not a valid number");
        }

        /// <summary>
        /// A TimeOnly field without a Format accepts a typed time instead of showing a conversion error.
        /// </summary>
        [Test]
        public async Task TextField_TimeOnly_WithoutFormat_AcceptsTypedTime()
        {
            var bound = default(TimeOnly);
            var comp = Context.Render<MudTextField<TimeOnly>>(parameters => parameters
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US"))
                .Bind(x => x.Value, bound, v => bound = v));

            await comp.Find("input").ChangeAsync("14:05");
            await comp.Find("input").BlurAsync();

            comp.Instance.ConversionError.Should().BeFalse();
            bound.Should().Be(new TimeOnly(14, 5));
        }

        /// <summary>
        /// A DateTimeOffset field without a Format accepts an edit to the text it displays instead of showing a conversion error.
        /// </summary>
        [Test]
        public async Task TextField_DateTimeOffset_WithoutFormat_AcceptsEditedText()
        {
            var bound = new DateTimeOffset(2025, 11, 30, 13, 45, 12, TimeSpan.FromHours(2));
            var comp = Context.Render<MudTextField<DateTimeOffset>>(parameters => parameters
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Bind(x => x.Value, bound, v => bound = v));

            comp.Find("input").GetAttribute("value").Should().Be("11/30/2025 13:45:12 +02:00");
            await comp.Find("input").ChangeAsync("11/30/2025 14:50:12 +02:00");
            await comp.Find("input").BlurAsync();

            comp.Instance.ConversionError.Should().BeFalse();
            bound.Should().BeExactly(new DateTimeOffset(2025, 11, 30, 14, 50, 12, TimeSpan.FromHours(2)));
        }

        /// <summary>
        /// After ResetValidationAsync, blurring an empty required field must re-run validation and show the required error again (#11503).
        /// </summary>
        [Test]
        public async Task TextField_ResetValidation_ThenBlur_RevalidatesRequired()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Required, true)
                .Add(p => p.RequiredError, "required"));

            await comp.Find("input").BlurAsync();
            comp.FindAll("div.mud-input-error").Count.Should().BeGreaterThan(0);

            await comp.InvokeAsync(() => comp.Instance.ResetValidationAsync());
            comp.FindAll("div.mud-input-error").Count.Should().Be(0);

            // Without resetting _validated, this blur short-circuits and the error never returns.
            await comp.Find("input").BlurAsync();
            comp.FindAll("div.mud-input-error").Count.Should().BeGreaterThan(0);
        }

        [Test]
        public async Task TextField_Should_PreserveInvalidTextOnKeyRerender()
        {
            var comp = Context.Render<TextFieldConversionErrorKeyRerenderTest>();

            await comp.Find("input").InputAsync("123456");

            var textField = comp.FindComponent<MudTextField<TextFieldConversionErrorKeyRerenderTest.Pod>>().Instance;
            textField.ReadValue.Should().BeNull();
            textField.ReadText.Should().Be("123456");
            textField.ConversionError.Should().BeTrue();
            textField.ConversionErrorMessage.Should().Be("Error message");

            await comp.Find("input").KeyDownAsync(new KeyboardEventArgs { Key = "6", Type = "keydown" });

            textField = comp.FindComponent<MudTextField<TextFieldConversionErrorKeyRerenderTest.Pod>>().Instance;
            textField.ReadValue.Should().BeNull();
            textField.ReadText.Should().Be("123456");
            textField.ConversionError.Should().BeTrue();
            comp.Find("input").GetAttribute("value").Should().Be("123456");
        }

        /// <summary>
        /// If Debounce Interval is null or 0, Value should change immediately
        /// </summary>
        [Test]
        public async Task WithNoDebounceIntervalValueShouldChangeImmediately()
        {
            //no interval passed, so, by default is 0
            // We pass the Immediate parameter set to true, in order to bind to oninput
            var comp = Context.Render<MudTextField<string>>(parameters => parameters.Add(p => p.Immediate, true));
            var textField = comp.Instance;
            var input = comp.Find("input");

            //Act
            await input.InputAsync(new ChangeEventArgs() { Value = "Some Value" });

            //Assert
            //input value has changed, DebounceInterval is 0, so Value should change in TextField immediately
            textField.ReadValue.Should().Be("Some Value");
        }

        /// <summary>
        /// Value should not change immediately. Should respect the Debounce Interval
        /// </summary>
        [Test]
        public async Task ShouldRespectDebounceIntervalPropertyInTextField()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            var comp = Context.Render<MudTextField<string>>(parameters => parameters.Add(p => p.DebounceInterval, 200d));
            var textField = comp.Instance;
            var input = comp.Find("input");

            //Act
            // The debounce timer is created after the input event returns, so wait for it before advancing the fake clock.
            var timers = timeProvider.TimersCreated;
            await input.InputAsync(new ChangeEventArgs() { Value = "Some Value" });
            await timeProvider.WaitForTimerAsync(timers);

            //Assert
            //if DebounceInterval is set, Immediate should be true by default
            textField.EffectiveImmediate.Should().BeTrue();

            //input value has changed, but elapsed time is 0, so Value should not change in TextField
            textField.ReadValue.Should().BeNull();

            //DebounceInterval is 200 ms, so at 100 ms Value should not change in TextField
            timeProvider.Advance(TimeSpan.FromMilliseconds(100));
            textField.ReadValue.Should().BeNull();

            //More than 200 ms had elapsed, so Value should be updated
            timeProvider.Advance(TimeSpan.FromMilliseconds(100));
            await comp.WaitForAssertionAsync(() => textField.ReadValue.Should().Be("Some Value"));
        }

        /// <summary>
        /// A DebounceInterval assigned in the constructor of a derived component never travels through the
        /// ParameterView, so the change handler does not run for it. It must still be honored.
        /// </summary>
        [Test]
        public async Task DebounceInterval_SetInDerivedComponentConstructor_ShouldDebounce()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            var comp = Context.Render<InheritedDebouncedTextField>();
            var textField = comp.Instance;
            var input = comp.Find("input");

            //Act
            // The debounce timer is created after the input event returns, so wait for it before advancing the fake clock.
            var timers = timeProvider.TimersCreated;
            await input.InputAsync(new ChangeEventArgs() { Value = "Some Value" });
            await timeProvider.WaitForTimerAsync(timers);

            //Assert
            textField.DebounceInterval.Should().Be(200d);
            textField.EffectiveImmediate.Should().BeTrue();

            //input value has changed, but elapsed time is 0, so Value should not change in TextField
            textField.ReadValue.Should().BeNull();

            //DebounceInterval is 200 ms, so at 100 ms Value should not change in TextField
            timeProvider.Advance(TimeSpan.FromMilliseconds(100));
            textField.ReadValue.Should().BeNull();

            //More than 200 ms had elapsed, so Value should be updated
            timeProvider.Advance(TimeSpan.FromMilliseconds(100));
            await comp.WaitForAssertionAsync(() => textField.ReadValue.Should().Be("Some Value"));
        }

        /// <summary>
        /// When the constructor value and the value passed in markup are equal, the parameter counts as
        /// unchanged and the change handler is skipped. Debouncing must still work.
        /// </summary>
        [Test]
        public async Task DebounceInterval_MatchingConstructorAndParameterValue_ShouldDebounce()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            var comp = Context.Render<InheritedDebouncedTextField>(parameters => parameters.Add(p => p.DebounceInterval, 200d));
            var textField = comp.Instance;
            var input = comp.Find("input");

            //Act
            // The debounce timer is created after the input event returns, so wait for it before advancing the fake clock.
            var timers = timeProvider.TimersCreated;
            await input.InputAsync(new ChangeEventArgs() { Value = "Some Value" });
            await timeProvider.WaitForTimerAsync(timers);

            //Assert
            textField.ReadValue.Should().BeNull();

            timeProvider.Advance(TimeSpan.FromMilliseconds(100));
            textField.ReadValue.Should().BeNull();

            timeProvider.Advance(TimeSpan.FromMilliseconds(100));
            await comp.WaitForAssertionAsync(() => textField.ReadValue.Should().Be("Some Value"));
        }

        /// <summary>
        /// DebounceInterval updates with epsilon-equivalent values should not break debouncing
        /// </summary>
        [Test]
        public async Task DebounceInterval_EpsilonEquivalentValues_PreservesDebounce()
        {
            // Arrange
            var comp = Context.Render<MudTextField<string>>(parameters => parameters.Add(p => p.DebounceInterval, 200.0));
            var textField = comp.Instance;
            var input = comp.Find("input");

            // Act - Input a value
            await input.InputAsync(new ChangeEventArgs() { Value = "Test Value" });

            // Change DebounceInterval to an epsilon-equivalent value (should not reset debouncer)
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.DebounceInterval, 200.0000001));

            // Assert - Value should still be null (debounce still pending)
            textField.ReadValue.Should().BeNull();

            // Wait for the debounce to complete
            await comp.WaitForAssertionAsync(() => textField.ReadValue.Should().Be("Test Value"));
        }

        [Test]
        public async Task DebouncedTextField_ShouldStayInSyncWithBoundValueAfterAsyncInitialization()
        {
            var comp = Context.Render<TextFieldAsyncInitTest>();

            await comp.WaitForAssertionAsync(() =>
            {
                var inputs = comp.FindAll("input");
                inputs[0].GetAttribute("value").Should().Be("init value");
                inputs[1].GetAttribute("value").Should().Be("init value");
            });

            var immediateInput = comp.FindAll("input")[1];
            await immediateInput.ChangeAsync(new ChangeEventArgs { Value = "changed value" });

            await comp.WaitForAssertionAsync(() =>
            {
                var inputs = comp.FindAll("input");
                inputs[0].GetAttribute("value").Should().Be("changed value");
                inputs[1].GetAttribute("value").Should().Be("changed value");
            });
        }

        [Test]
        public async Task DebouncedTextField_Should_ValidatePendingValueImmediatelyWhenFormIsValidated()
        {
            Context.AddFakeTimeProvider();

            var comp = Context.Render<DebouncedTextFieldFormValidationSyncTest>();
            var form = comp.FindComponent<MudForm>().Instance;
            var textField = comp.FindComponents<MudTextField<string>>();

            await comp.Find("#username").InputAsync(new ChangeEventArgs { Value = "username" });
            await comp.Find("#password").ChangeAsync(new ChangeEventArgs { Value = "password" });

            textField[0].Instance.ReadText.Should().Be("username");
            textField[0].Instance.ReadValue.Should().BeNull();
            comp.Instance.Model.Username.Should().BeNull();
            textField[1].Instance.ReadText.Should().Be("password");
            textField[1].Instance.ReadValue.Should().Be("password");
            comp.Instance.Model.Password.Should().Be("password");
            // #13421: the debounced Username's value has not committed yet (ReadValue is null), so its required field is not yet satisfied and the form stays invalid until the pending value commits (on validate below).
            form.IsValid.Should().BeFalse();

            await comp.Find("#validate-button").ClickAsync();

            await comp.WaitForAssertionAsync(() =>
            {
                comp.Instance.Model.Username.Should().Be("username");
                comp.Instance.Model.Password.Should().Be("password");
                comp.Instance.ResultText.Should().Be("succeeded");
                form.IsValid.Should().BeTrue();
                textField[0].Instance.ReadValue.Should().Be("username");
                textField[1].Instance.ReadValue.Should().Be("password");
            });
        }

        /// <summary>
        /// Label and placeholder should not overlap.
        /// When placeholder is set, label should shrink
        /// </summary>
        [Test]
        public async Task LabelShouldShrinkWhenPlaceholderIsSet()
        {
            //Arrange
            //with no placeholder, label is not shrinked
            var comp = Context.Render<MudTextField<string>>(parameters => parameters.Add(p => p.Label, "label"));
            comp.Markup.Should().NotContain("shrink");

            //with placeholder label is shrinked
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Placeholder, "placeholder"));
            comp.Markup.Should().Contain("shrink");
        }

        /// <summary>
        /// Setting ShrinkLabel should apply mud-shrink class.
        /// </summary>
        [Test]
        public void LabelShouldShrinkWhenShrinkLabelIsSet()
        {
            var comp = Context.Render<TextFieldShrinkLabelTest>();
            var noMask = comp.FindComponents<MudTextField<string>>()[0];
            var masked = comp.FindComponents<MudTextField<string>>()[1];

            noMask.Markup.Should().Contain("mud-shrink");
            masked.Markup.Should().Contain("mud-shrink");
        }

        /// <summary>
        /// A telephone field puts mud-ltr on the input slot, not the outer container, so the label still follows RTL (issue #12126).
        /// </summary>
        [Test]
        public void TelephoneInput_Should_ApplyLtrClassToInputSlot()
        {
            var comp = Context.Render<TextFieldShrinkLabelTest>();
            var noMask = comp.FindComponents<MudTextField<string>>()[0];

            noMask.Find(".mud-input").ClassList.Should().NotContain("mud-ltr");
            noMask.Find("input").ClassList.Should().Contain("mud-ltr");
        }

        /// <summary>
        /// An email field puts mud-ltr on the input slot, not the outer container, so the label still follows RTL (issue #12126).
        /// </summary>
        [Test]
        public void EmailInput_Should_ApplyLtrClassToInputSlot()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.InputType, InputType.Email));

            comp.Find(".mud-input").ClassList.Should().NotContain("mud-ltr");
            comp.Find("input").ClassList.Should().Contain("mud-ltr");
        }

        /// <summary>
        /// A masked telephone field puts mud-ltr on the input slot, not the outer container, so the label still follows RTL (issue #12126).
        /// </summary>
        [Test]
        public void TelephoneInputWithMask_Should_ApplyLtrClassToInputSlot()
        {
            var comp = Context.Render<TextFieldShrinkLabelTest>();
            var masked = comp.FindComponents<MudTextField<string>>()[1];

            masked.Find(".mud-input").ClassList.Should().NotContain("mud-ltr");
            masked.Find("input").ClassList.Should().Contain("mud-ltr");
        }

        /// <summary>
        /// A glue class to make it easy to define validation rules for single values using FluentValidation
        /// </summary>
        /// <typeparam name="T"></typeparam>
        public class FluentValueValidator<T> : AbstractValidator<T>
        {
            public FluentValueValidator(Action<IRuleBuilderInitial<T, T>> rule)
            {
                rule(RuleFor(x => x));
            }

            private IEnumerable<string> ValidateValue(T arg)
            {
                var result = Validate(arg);
                if (result.IsValid)
                {
                    return Array.Empty<string>();
                }

                return result.Errors.Select(e => e.ErrorMessage);
            }

            public Func<T, IEnumerable<string>> Validation => ValidateValue;
        }

        /// <summary>
        /// FluentValidation rules can be used for validating a TextFields
        /// </summary>
        [Test]
        public async Task TextFieldFluentValidationTest1()
        {
            var validator = new FluentValueValidator<string>(x => x.Cascade(CascadeMode.Stop)
                .NotEmpty()
                .Length(1, 100)
                .CreditCard());
            var comp = Context.Render<MudTextField<string>>(parameters => parameters.Add(p => p.Validation, validator.Validation));
            var textfield = comp.Instance;

            // first try a valid credit card number
            await comp.Find("input").ChangeAsync("4012 8888 8888 1881");
            textfield.GetState(x => x.Error).Should().BeFalse(because: "The number is a valid VISA test credit card number");
            textfield.GetState(x => x.ErrorText).Should().BeNullOrEmpty();

            // now try something that produces a validation error
            await comp.Find("input").ChangeAsync("0000 1111 2222 3333");
            textfield.GetState(x => x.Error).Should().BeTrue(because: "The credit card number is fake");
            textfield.GetState(x => x.ErrorText).Should().NotBeNullOrEmpty();
        }

        /// <summary>
        /// An unstable converter should not cause an infinite update loop. This test must complete in under 1 sec!
        /// </summary>
        [Test, CancelAfter(1000)]
        public async Task TextFieldUpdateLoopProtection()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(x => x.Converter, Conversions.From<string?, string>(s => $"{s}x", s => $"{s}y")));

            // these conversion funcs are nonsense of course, but they are designed this way to
            // test against an infinite update loop that textfields and other inputs are now protected against.
            var textfield = comp.Instance;
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Value, "A"));
            textfield.ReadValue.Should().Be("A");
            textfield.ReadText.Should().Be("Ax");
            await comp.Find("input").ChangeAsync("B");
            textfield.ReadValue.Should().Be("By");
            textfield.ReadText.Should().Be("B");
        }

        /// <summary>
        /// Regression test for https://github.com/MudBlazor/MudBlazor/issues/13096 (Converter case).
        /// Entering text that parses to the same Value a second time must still re-apply the converter's
        /// formatting, not leave the raw text. Previously the unchanged value short-circuited the
        /// value->text round-trip, so only the first occurrence of a value formatted.
        /// </summary>
        [Test]
        public async Task TextField_WithConverter_ReformatsWhenSameValueReentered()
        {
            var comp = Context.Render<TextFieldReformatSameValueConverterTest>();
            var input = comp.Find("input");

            await input.ChangeAsync("10");
            await comp.WaitForAssertionAsync(() => comp.Find("input").GetAttribute("value").Should().Be("1.0"));

            // Re-enter the same raw value: it parses to the same Value, but the display must still reformat.
            await comp.Find("input").ChangeAsync("10");
            await comp.WaitForAssertionAsync(() => comp.Find("input").GetAttribute("value").Should().Be("1.0"));
        }

        /// <summary>
        /// Regression test for https://github.com/MudBlazor/MudBlazor/issues/13096 (Format case).
        /// Re-entering a raw value that parses to the same number must still re-apply the Format.
        /// </summary>
        [Test]
        public async Task TextField_WithFormat_ReformatsWhenSameValueReentered()
        {
            var comp = Context.Render<TextFieldReformatSameValueFormatTest>();
            var input = comp.Find("input");

            await input.ChangeAsync("1");
            await comp.WaitForAssertionAsync(() => comp.Find("input").GetAttribute("value").Should().Be("1.00"));

            await comp.Find("input").ChangeAsync("1");
            await comp.WaitForAssertionAsync(() => comp.Find("input").GetAttribute("value").Should().Be("1.00"));
        }

        [Test]
        public async Task TextField_Immediate_Format_TwoWayBound_RawWhileTyping_FormatsOnBlur()
        {
            // #13002 on Blazor Server: a two-way @bind-Value MudTextField with Format reformatted the text
            // mid-typing because the value echo round-trip re-derived the formatted text on each keystroke.
            // Simulate real typing (keydown + input) and assert the raw text is preserved while typing and
            // the format is applied on blur (the pre-v9 "format on LostFocus" behavior).
            decimal? bound = null;
            var comp = Context.Render<MudTextField<decimal?>>(parameters => parameters
                .Add(x => x.Immediate, true)
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US"))
                .Add(x => x.Format, "N2")
                .Bind(x => x.Value, bound, v => bound = v));

            foreach (var ch in "1234")
            {
                var current = comp.Find("input").GetAttribute("value") ?? string.Empty;
                await comp.Find("input").KeyDownAsync(new KeyboardEventArgs { Key = ch.ToString() });
                await comp.Find("input").InputAsync(current + ch);
            }

            comp.Instance.ReadText.Should().Be("1234", "the raw text is preserved while typing");
            bound.Should().Be(1234m);

            await comp.Find("input").BlurAsync();
            await comp.WaitForAssertionAsync(() => comp.Instance.ReadText.Should().Be("1,234.00"));
        }

        [Test]
        public void TextField_Should_FireValueChangedOnTextParameterChange()
        {
            string? changed_value = null;
            _ = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.ValueChanged, x => changed_value = x)
                .Add(p => p.Text, "A"));
            changed_value.Should().Be("A");
        }

        [Test]
        public void TextField_Should_FireTextChangedOnValueParameterChange()
        {
            string? changed_text = null;
            _ = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.TextChanged, x => changed_text = x)
                .Add(p => p.Value, "A"));
            changed_text.Should().Be("A");
        }

        [Test]
        public async Task TextField_Should_FireTextAndValueChangedOnTextInput()
        {
            string? changed_value = null;
            string? changed_text = null;
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.ValueChanged, x => changed_value = x)
                .Add(p => p.TextChanged, x => changed_text = x)
            );
            await comp.Find("input").ChangeAsync("B");
            changed_value.Should().Be("B");
            changed_text.Should().Be("B");
        }

        /// <summary>
        /// Instead of RequiredError it should show the conversion error, because typing something (even if not a number) should
        /// already fulfill the requirement of Required="true". If it is a valid value is a different question.
        /// </summary>
        [Test]
        public async Task TextField_ShouldNot_ShowRequiredErrorWhenThereIsAConversionError()
        {
            var comp = Context.Render<MudTextField<int?>>(parameters => parameters.Add(p => p.Required, true));
            var textfield = comp.Instance;
            await comp.Find("input").ChangeAsync("A");
            await comp.Find("input").BlurAsync();
            textfield.ReadText.Should().Be("A");
            textfield.HasErrors.Should().Be(true);
            textfield.GetState(x => x.ErrorText).Should().Be("Not a valid number");
        }

        [Test]
        public async Task RequiredTextField_Should_ReuseGeneratedErrorIdWhileInvalid()
        {
            var localizer = Context.Services.GetRequiredService<InternalMudLocalizer>();
            var comp = Context.Render<MudTextField<string>>(parameters => parameters.Add(p => p.Required, true));

            await comp.InvokeAsync(() => comp.Instance.ValidateAsync());

            var firstErrorId = comp.Find("input").GetAttribute("aria-describedby");
            firstErrorId.Should().NotBeNullOrWhiteSpace();
            comp.Find($"[id='{firstErrorId}']").TextContent.Should().Be(localizer[LanguageResource.MudFormComponent_Required]);

            await comp.InvokeAsync(() => comp.Instance.ValidateAsync());

            comp.Find("input").GetAttribute("aria-describedby").Should().Be(firstErrorId);

            await comp.Find("input").ChangeAsync("valid");
            await comp.Find("input").BlurAsync();

            comp.Find("input").HasAttribute("aria-describedby").Should().BeFalse();

            await comp.Find("input").ChangeAsync(string.Empty);
            await comp.Find("input").BlurAsync();

            var secondErrorId = comp.Find("input").GetAttribute("aria-describedby");
            secondErrorId.Should().NotBeNullOrWhiteSpace();
            secondErrorId.Should().NotBe(firstErrorId);
        }

        [Test]
        public async Task RequiredTextField_Should_RestoreProvidedErrorIdAfterBecomingValid()
        {
            const string errorId = "provided-error-id";

            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Required, true)
                .Add(p => p.ErrorId, errorId));

            await comp.InvokeAsync(() => comp.Instance.ValidateAsync());
            comp.Find("input").GetAttribute("aria-describedby").Should().Be(errorId);

            await comp.Find("input").ChangeAsync("valid");
            await comp.Find("input").BlurAsync();
            comp.Find("input").HasAttribute("aria-describedby").Should().BeFalse();

            await comp.Find("input").ChangeAsync(string.Empty);
            await comp.Find("input").BlurAsync();
            comp.Find("input").GetAttribute("aria-describedby").Should().Be(errorId);
        }

        /// <summary>
        /// Instead of RequiredError it should show the conversion error, because typing something (even if not a number) should
        /// already fulfill the requirement of Required="true". If it is a valid value is a different question.
        /// </summary>
        [Test]
        public void TextField_ShouldNot_ShowRequiredErrorWhenInitialTextIsEmpty()
        {
            var comp = Context.Render<TextFieldRequiredTest>();
            var textfield = comp.FindComponent<MudTextField<string>>().Instance;
            textfield.Touched.Should().BeFalse();
            textfield.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            textfield.HasErrors.Should().Be(false);
        }

        /// <summary>
        /// A required outlined text field renders its legend on the path the stylesheet uses to reserve notch space for the asterisk (#11050).
        /// </summary>
        [Test]
        public void RequiredOutlinedTextField_Should_RenderLegendUnderRequiredInputControl()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Label, "First name")
                .Add(p => p.Variant, Variant.Outlined)
                .Add(p => p.Required, true));

            comp.Find(".mud-input-control").ClassList.Should().Contain("mud-input-required");
            comp.FindAll(".mud-input-control.mud-input-required > .mud-input-control-input-container .mud-input-outlined-border > legend")
                .Should().ContainSingle();
        }

        /// <summary>
        /// An outlined text field which is not required renders the same legend but keeps the required class off, so the notch is not widened (#11050).
        /// </summary>
        [Test]
        public void OutlinedTextField_Should_RenderLegendWithoutRequiredClass()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Label, "First name")
                .Add(p => p.Variant, Variant.Outlined));

            comp.Find(".mud-input-control").ClassList.Should().NotContain("mud-input-required");
            comp.FindAll(".mud-input-control-input-container .mud-input-outlined-border > legend").Should().ContainSingle();
        }

        [Test]
        public async Task SetTextAsync_ProgrammaticSet_DoesNotMarkTouched()
        {
            var comp = Context.Render<MudTextField<string>>();
            var textField = comp.Instance;
            textField.Touched.Should().BeFalse();

            await comp.InvokeAsync(() => textField.SetTextAsync("hello"));

            textField.GetState(x => x.Text).Should().Be("hello");
            textField.Touched.Should().BeFalse("programmatic SetTextAsync is not a user interaction (#12997)");

            await comp.InvokeAsync(() => textField.ResetAsync());
            textField.Touched.Should().BeFalse();
        }

        [Test]
        public async Task SetTextAsync_InForm_DoesNotMarkFormTouched()
        {
            var comp = Context.Render<MudForm>(parameters => parameters
                .Add(f => f.ValidationDelay, 0)
                .AddChildContent<MudTextField<string>>());
            var form = comp.Instance;
            var textField = comp.FindComponent<MudTextField<string>>().Instance;

            await comp.InvokeAsync(() => textField.SetTextAsync("hello"));

            textField.Touched.Should().BeFalse("a programmatic set is not a user interaction (#12997)");
            form.IsTouched.Should().BeFalse("a programmatic set must not mark the form touched, even briefly during the value sync (#12997)");
        }

        [Test]
        public async Task SetTextAsync_FiresFieldChangedOnChangeButNotOnNoOp()
        {
            var fieldChangedCount = 0;
            var comp = Context.Render<MudForm>(parameters => parameters
                .Add(f => f.ValidationDelay, 0)
                .Add(f => f.FieldChanged, EventCallback.Factory.Create<FormFieldChangedEventArgs>(this, () => fieldChangedCount++))
                .AddChildContent<MudTextField<string>>());
            var textField = comp.FindComponent<MudTextField<string>>().Instance;

            await comp.InvokeAsync(() => textField.SetTextAsync("hello"));
            fieldChangedCount.Should().Be(1, "a programmatic set that changes the value still notifies the form");

            await comp.InvokeAsync(() => textField.SetTextAsync("hello"));
            fieldChangedCount.Should().Be(1, "setting the same value is a no-op and must not fire a spurious FieldChanged (#12997)");
        }

        /// <summary>
        /// This is based on a bug reported by a user
        /// </summary>
        [Test]
        public void DebouncedTextField_ShouldNot_ThrowException()
        {
            // Arrange & Act
            var renderComponent = () => Context.Render<DebouncedTextFieldTest>();

            // Assert
            renderComponent.Should().NotThrow();
        }

        [Test]
        public void TextFieldMultiline_CheckRenderedText()
        {
            var text = "Hello world!";
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Text, text)
                .Add(p => p.Lines, 2));

            // print the generated html
            // select elements needed for the test
            comp.Find("textarea").InnerHtml.Should().Be(text);
        }

        /// <summary>
        /// Ensures that a text field with both 'Lines' > 1 and 'Mask' parameters generates a 'textarea'.
        /// </summary>
        /// <returns></returns>
        [Test]
        public void TextFieldMultilineWithMask_CheckRendered()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Mask, new RegexMask(@"\d"))
                .Add(p => p.Lines, 2));
            comp.Find("textarea").Should().NotBeNull();
        }

        [Test]
        public async Task MultilineTextField_Should_UpdateTextOnInput()
        {
            var comp = Context.Render<MudTextField<string>>();
            var textfield = comp.Instance;
            await comp.Find("input").ChangeAsync("A");
            await comp.Find("input").BlurAsync();
            textfield.ReadText.Should().Be("A");
            textfield.ReadValue.Should().Be("A");
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Lines, 2));
            await comp.Find("textarea").ChangeAsync("B\nC");
            await comp.Find("textarea").BlurAsync();
            textfield.ReadText.Should().Be("B\nC");
            textfield.ReadValue.Should().Be("B\nC");
        }

        /// <summary>
        /// <para>This is based on a bug reported by a user</para>
        /// <para>After editing the second (multi-line) tf it would not accept any updates from the first tf.</para>
        /// </summary>
        [Test]
        public async Task MultiLineTextField_ShouldBe_TwoWayBindable()
        {
            var comp = Context.Render<MultilineTextFieldBindingTest>();

            // print the generated html
            var tf1 = comp.FindComponents<MudTextField<string>>()[0].Instance;
            var tf2 = comp.FindComponents<MudTextField<string>>()[1].Instance;
            await comp.Find("input").InputAsync("Bossmang");
            await comp.Find("input").BlurAsync(); // <-- note: Blur is important here because input does not allow render updates while focused!
            tf1.ReadText.Should().Be("Bossmang");
            tf2.ReadText.Should().Be("Bossmang");
            comp.Find("textarea").TrimmedText().Should().Be("Bossmang");
            await comp.Find("textarea").InputAsync("Beltalowda");
            await comp.Find("textarea").BlurAsync(); // Blur is important
            tf1.ReadText.Should().Be("Beltalowda");
            tf2.ReadText.Should().Be("Beltalowda");
            comp.Find("textarea").TrimmedText().Should().Be("Beltalowda");
            await comp.Find("input").InputAsync("Beratna");
            await comp.Find("input").BlurAsync(); // Blur is important
            tf1.ReadText.Should().Be("Beratna");
            tf2.ReadText.Should().Be("Beratna");
            comp.Find("textarea").TrimmedText().Should().Be("Beratna");
        }

        [Test]
        public async Task AutoSizingTextField_Should_InvokeJavaScriptInitOnRender()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Sizing, InputSizing.Auto)
                .Add(p => p.MaxLines, 5));

            Context.JSInterop.VerifyInvoke("mudInputSizing.init", 1);
            Context.JSInterop.Invocations["mudInputSizing.init"].Single()
                .Arguments
                .Should()
                .HaveCount(2)
                .And
                .HaveElementAt(1, 5); // MaxLines

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Value, "A"));

            Context.JSInterop.Invocations["mudInputSizing.adjustHeight"].Single()
                .Arguments
                .Should()
                .HaveCount(1);
        }

        [Test]
        public async Task TextFieldClearable()
        {
            var comp = Context.Render<TextFieldClearableTest>();
            var textField = comp.FindComponent<MudTextField<string>>();

            // No button when initialized
            comp.FindAll(".mud-input-clear-button").Should().BeEmpty();

            // Button shows after entering text
            await comp.Find("input").ChangeAsync("text");
            textField.Instance.Value.Should().Be("text");
            comp.Find(".mud-input-clear-button").Should().NotBeNull();

            // Text cleared and button removed after clicking clear button
            await comp.Find(".mud-input-clear-button").ClickAsync();
            textField.Instance.Value.Should().BeNullOrEmpty();
            comp.FindAll("button").Should().BeEmpty();

            // Clear button click handler should have been invoked
            comp.Instance.ClearButtonClicked.Should().BeTrue();

            // Button shows again after entering text
            await comp.Find("input").ChangeAsync("text");
            textField.Instance.Value.Should().Be("text");
            comp.Find(".mud-input-clear-button").Should().NotBeNull();

            // Button removed after clearing text by typing
            await comp.Find("input").ChangeAsync(string.Empty);
            comp.FindAll(".mud-input-clear-button").Should().BeEmpty();
        }

        [Test]
        public void TextField_ClearButton_TabIndex()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(parameter => parameter.Clearable, true)
                .Add(x => x.Text, "Test"));

            // Button should have tabindex -1
            comp.Find(".mud-input-clear-button").GetAttribute("tabindex").Should().Be("-1");
        }

        /// <summary>
        /// Testing that <see cref="MudBaseInput{T}.EffectiveImmediate"/> reflects the Immediate and Debounce state of this component.
        /// </summary>
        /// <remarks>Added for <a href="https://github.com/MudBlazor/MudBlazor/pull/13610">PR #13610</a></remarks>
        [Test]
        public void TextField_EffectiveImmediate_Should_Reflect_Immediate_And_Debounced_State()
        {
            Context.Render<MudTextField<string>>()
                .Instance.EffectiveImmediate.Should().BeFalse();

            Context.Render<MudTextField<string>>(parameters => parameters
                    .Add(x => x.Immediate, true))
                .Instance.EffectiveImmediate.Should().BeTrue();

            Context.Render<MudTextField<string>>(parameters => parameters
                    .Add(x => x.DebounceInterval, 500))
                .Instance.EffectiveImmediate.Should().BeTrue();

            Context.Render<MudTextField<string>>(parameters => parameters
                    .Add(x => x.Immediate, true)
                    .Add(x => x.DebounceInterval, 500))
                .Instance.EffectiveImmediate.Should().BeTrue();
        }

        #region ValidationAttribute support
        [Test]
        public async Task TextField_Should_Validate_Data_Attribute_Fail()
        {
            var comp = Context.Render<TextFieldValidationDataAttrTest>();
            var textfieldcomp = comp.FindComponent<MudTextField<string>>();
            var textfield = textfieldcomp.Instance;
            await textfieldcomp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.DebounceInterval, 0));

            // Set invalid text
            await comp.Find("input").ChangeAsync("Quux");

            // check initial state
            textfield.ReadValue.Should().Be("Quux");
            textfield.ReadText.Should().Be("Quux");

            // check validity
            await comp.InvokeAsync(() => textfield.ValidateAsync());
            textfield.ValidationErrors.Should().NotBeEmpty();
            textfield.ValidationErrors.Should().HaveCount(1);
            textfield.ValidationErrors[0].Should().Be("Should not be longer than 3");
        }

        [Test]
        public async Task TextField_Should_Validate_Data_Attribute_Success()
        {
            var comp = Context.Render<TextFieldValidationDataAttrTest>();
            var textfieldcomp = comp.FindComponent<MudTextField<string>>();
            var textfield = textfieldcomp.Instance;
            await textfieldcomp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.DebounceInterval, 0));

            // Set valid text
            await comp.Find("input").ChangeAsync("Qux");

            // check initial state
            textfield.ReadValue.Should().Be("Qux");
            textfield.ReadText.Should().Be("Qux");

            // check validity
            await comp.InvokeAsync(() => textfield.ValidateAsync());
            textfield.ValidationErrors.Should().BeEmpty();
        }

        #region Custom ValidationAttribute
        public class CustomFailingValidationAttribute : ValidationAttribute
        {
            protected override ValidationResult IsValid(object? value, ValidationContext validationContext)
            {
                return new ValidationResult(ErrorMessage);
            }
        }

        class TestFailingModel
        {
            [CustomFailingValidation(ErrorMessage = "Foo")]
            public virtual string? Foo { get; set; }
        }

        [Test]
        public async Task TextField_Should_HaveCorrectMessageWithCustomAttr_Failing()
        {
            var model = new TestFailingModel();
            var comp = Context.Render<MudTextField<string>>(parameters =>
                parameters.Add(p => p.For, (Expression<Func<string>>)(() => model.Foo!)));
            await comp.InvokeAsync(() => comp.Instance.ValidateAsync());
            comp.Instance.GetState(x => x.Error).Should().BeTrue();
            comp.Instance.ValidationErrors.Should().HaveCount(1);
            comp.Instance.ValidationErrors[0].Should().Be("Foo");
            comp.Instance.GetErrorText().Should().Be("Foo");
        }

        class TestFailingModel2 : TestFailingModel
        {
            [CustomFailingValidation(ErrorMessage = "Bar")]
            public override string? Foo { get; set; }
        }

        /// <summary>
        /// This test checks specifically the case where validation is made on a child class, but linq expression returns the property of the parent.
        /// </summary>
        [Test]
        public async Task TextField_Should_HaveCorrectMessageWithCustomAttr_Override_Failing()
        {
            TestFailingModel model = new TestFailingModel2();
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                    .Add(p => p.For, (Expression<Func<string>>)(() => (model as TestFailingModel2)!.Foo!))

            //ComponentParameter.CreateParameter("ForModel", typeof(TestFailingModel2)) // Explicitly set the `For` class
            );
            await comp.InvokeAsync(() => comp.Instance.ValidateAsync());
            comp.Instance.GetState(x => x.Error).Should().BeTrue();
            comp.Instance.ValidationErrors.Should().HaveCount(1);
            comp.Instance.ValidationErrors[0].Should().Be("Bar");
            comp.Instance.GetErrorText().Should().Be("Bar");
        }

        public class CustomThrowingValidationAttribute : ValidationAttribute
        {
            protected override ValidationResult IsValid(object? value, ValidationContext validationContext)
            {
                throw new Exception("This is a test exception");
            }
        }

        class TestThrowingModel
        {
            [CustomThrowingValidation]
            public string? Foo { get; set; }
        }

        [Test]
        public async Task TextField_Should_HaveCorrectMessageWithCustomAttr_Throwing()
        {
            var model = new TestThrowingModel();
            var comp = Context.Render<MudTextField<string>>(parameters =>
                parameters.Add(p => p.For, (Expression<Func<string>>)(() => model.Foo!)));
            await comp.InvokeAsync(() => comp.Instance.ValidateAsync());
            comp.Instance.GetState(x => x.Error).Should().BeTrue();
            comp.Instance.ValidationErrors.Should().HaveCount(1);
            comp.Instance.ValidationErrors[0].Should().Be("An unhandled exception occurred: This is a test exception");
            comp.Instance.GetErrorText().Should().Be("An unhandled exception occurred: This is a test exception");
        }
        #endregion
        #endregion

        [Test]
        public async Task TextField_ClearTest1()
        {
            var comp = Context.Render<MudTextField<int>>();
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Text, "17"));
            var textfield = comp.Instance;
            textfield.ReadValue.Should().Be(17);
            textfield.ReadText.Should().Be("17");
            await comp.InvokeAsync(async () => await textfield.ClearAsync());
            textfield.ReadValue.Should().Be(0);
            textfield.ReadText.Should().Be(null);
        }

        [Test]
        public async Task TextField_ClearTest2()
        {
            var comp = Context.Render<MudTextField<string>>();
            await comp.Find("input").ChangeAsync("Viva la ignorancia");
            var textfield = comp.Instance;
            textfield.ReadValue.Should().Be("Viva la ignorancia");
            textfield.ReadText.Should().Be("Viva la ignorancia");
            await comp.InvokeAsync(async () => await textfield.ClearAsync());
            textfield.ReadValue.Should().Be(null);
            textfield.ReadText.Should().Be(null);
        }

        [Test]
        public async Task TextField_CharacterCount()
        {
            var comp = Context.Render<MudTextField<string>>();
            var inputControl = comp.FindComponent<MudInputControl>();

            //Condition 1
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Counter, null));
            inputControl.Instance.CounterText.Should().Be("");

            //Condition 2
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Counter, 25));
            await comp.Find("input").ChangeAsync("Test text");
            inputControl.Instance.CounterText.Should().Be("9 / 25");

            //Condition 3
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Counter, 0));
            await comp.Find("input").ChangeAsync("Test text with total of 56 characters a aaaaaaaaa aaaaaa");
            inputControl.Instance.CounterText.Should().Be("56");

            //Condition 4
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Counter, 25)
                .Add(x => x.MaxLength, 30));
            await comp.Find("input").ChangeAsync("Test text with total of25");
            inputControl.Instance.CounterText.Should().Be("25 / 25");

            //Condition 5
            await comp.Find("input").ChangeAsync("Test text with total of 56 characters a aaaaaaaaa aaaaaa");
            inputControl.Instance.CounterText.Should().Be("56 / 25");
        }

        /// <summary>
        /// This tests the suppression of the suppression (fix for #1012)
        /// </summary>
        /// <returns></returns>
        [Test]
        public async Task TextField_TextUpdateSuppression()
        {
            var comp = Context.Render<MudTextField<string>>();
            var input = comp.FindComponent<MudInput<string>>();
            var textfield = comp.Instance;
            await comp.Find("input").ChangeAsync("Vat of acid");

            // this will make the input focused!
            comp.Find("input").KeyDown(new KeyboardEventArgs() { Key = "Enter", Type = "keydown", });
            textfield.ReadValue.Should().Be("Vat of acid");
            textfield.ReadText.Should().Be("Vat of acid");

            // TextUpdateSuppression has been removed - text now always updates
            // Setting value directly will always update the text
            await input.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Value, ""));
            input.Instance.ReadValue.Should().Be("");
            input.Instance.ReadText.Should().Be("");

            // Set a new value
            await input.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Value, "In case of ladle"));
            input.Instance.ReadValue.Should().Be("In case of ladle");
            input.Instance.ReadText.Should().Be("In case of ladle");

            // Set empty again
            await input.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Value, ""));
            input.Instance.ReadValue.Should().Be("");
            input.Instance.ReadText.Should().Be("");

            // force text update (should still work)
            await input.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Value, "Test"));
            await comp.InvokeAsync(() => input.Instance.ForceRender(forceTextUpdate: true));

            input.Instance.ReadValue.Should().Be("Test");
            input.Instance.ReadText.Should().Be("Test");
        }

        [Test]
        public async Task TextField_Should_UpdateOnBoundValueChange_WhenFocused_WithTextUpdateSuppressionOff()
        {
            var comp = Context.Render<TextFieldUpdateViaBindingTest>();
            var input = comp.FindComponent<MudInput<string>>();

            // this will make the input focused!
            await comp.Find("input").KeyDownAsync(new KeyboardEventArgs() { Key = "a", Type = "keydown", });

            // now simulate user input:
            await comp.Find("input").InputAsync("The Stormlight Archive");

            // check binding update
            comp.Find("span").TrimmedText().Should().Be("value: The Stormlight Archive");
            input.Instance.ReadValue.Should().Be("The Stormlight Archive");
            input.Instance.ReadText.Should().Be("The Stormlight Archive");
            comp.Find("input").GetAttribute("value").Should().Be("The Stormlight Archive");

            // now hit Enter to cause the clearing of the focused text field
            await comp.Find("input").KeyDownAsync(new KeyboardEventArgs() { Key = "Enter", Type = "keydown", });
            await comp.WaitForAssertionAsync(() => comp.Find("span").TrimmedText().Should().Be("value:"));
            await comp.WaitForAssertionAsync(() => input.Instance.ReadValue.Should().Be(""));
            await comp.WaitForAssertionAsync(() => input.Instance.ReadText.Should().Be(""));
            // Assert the rendered value attribute too: the displayed text (not just ReadText) must clear while
            // focused. This is the user-visible part that regressed on Server in #8565 / #10486.
            await comp.WaitForAssertionAsync(() => comp.Find("input").GetAttribute("value").Should().Be(""));
        }

        [Test]
        public void TextField_ElementReferenceId_ShouldNot_BeEmpty()
        {
            var comp = Context.Render<MudTextField<string>>();
            var inputId = comp.Instance.InputReference?.ElementReference.Id;

            inputId.Should().NotBeEmpty();
        }

        private class TestDataAnnotationModel
        {
            [Required(ErrorMessage = "The {0} field is required.")]
            public string? Foo1 { get; set; }

            [Required(ErrorMessage = "The {0} field is required.")]
            [Display(Name = FooTwoDisplayName)]
            [Compare(nameof(Foo1), ErrorMessage = "'{0}' and '{1}' do not match.")]
            public string? Foo2 { get; set; }

            public const string FooTwoDisplayName = "Foo two";
        }

        [Test]
        public async Task TextField_Data_Annotation_Resolve_Name_Of_Field()
        {
            var model = new TestDataAnnotationModel();
            var comp = Context.Render<MudTextField<string>>(parameters =>
                parameters.Add(p => p.For, (Expression<Func<string>>)(() => model.Foo1!)));
            await comp.InvokeAsync(() => comp.Instance.ValidateAsync());
            comp.Instance.GetState(x => x.Error).Should().BeTrue();
            comp.Instance.ValidationErrors.Should().HaveCount(1);
            comp.Instance.ValidationErrors[0].Should().Be($"The {nameof(TestDataAnnotationModel.Foo1)} field is required.");
            comp.Instance.GetErrorText().Should().Be($"The {nameof(TestDataAnnotationModel.Foo1)} field is required.");
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Value, "Foo"));
            await comp.InvokeAsync(() =>
            {
                comp.Instance.ValidateAsync();
            });
            comp.Instance.GetState(x => x.Error).Should().BeFalse();
            comp.Instance.ValidationErrors.Should().HaveCount(0);
        }

        [Test]
        public async Task TextField_Data_Annotation_Resolve_Display_Name_Of_Field()
        {
            var model = new TestDataAnnotationModel();
            var comp = Context.Render<MudTextField<string>>(parameters =>
                parameters.Add(p => p.For, (Expression<Func<string>>)(() => model.Foo2!)));
            await comp.InvokeAsync(() => comp.Instance.ValidateAsync());
            comp.Instance.GetState(x => x.Error).Should().BeTrue();
            comp.Instance.ValidationErrors.Should().HaveCount(1);
            comp.Instance.ValidationErrors[0].Should().Be($"The {TestDataAnnotationModel.FooTwoDisplayName} field is required.");
            comp.Instance.GetErrorText().Should().Be($"The {TestDataAnnotationModel.FooTwoDisplayName} field is required.");
        }

        [Test]
        public async Task TextField_Data_Annotation_Compare()
        {
            var model = new TestDataAnnotationModel();
            var value = "Foo";
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.For, (Expression<Func<string>>)(() => model.Foo2!))
                .Add(p => p.Value, value));
            await comp.InvokeAsync(() => comp.Instance.ValidateAsync());
            comp.Instance.GetState(x => x.Error).Should().BeTrue();
            comp.Instance.ValidationErrors.Should().HaveCount(1);
            comp.Instance.ValidationErrors[0].Should().Be($"'{TestDataAnnotationModel.FooTwoDisplayName}' and '{nameof(TestDataAnnotationModel.Foo1)}' do not match.");
            comp.Instance.GetErrorText().Should().Be($"'{TestDataAnnotationModel.FooTwoDisplayName}' and '{nameof(TestDataAnnotationModel.Foo1)}' do not match.");
            model.Foo1 = value;
            await comp.InvokeAsync(() =>
            {
                comp.Instance.ValidateAsync();
            });
            comp.Instance.GetState(x => x.Error).Should().BeFalse();
            comp.Instance.ValidationErrors.Should().HaveCount(0);

            await comp.WaitForAssertionAsync(() => comp.Instance.GetInputType().Should().Be(InputType.Text));
            await comp.InvokeAsync(async () => await comp.Instance.SelectAsync());
            await comp.InvokeAsync(async () => await comp.Instance.SelectRangeAsync(0, 1));
            await comp.WaitForAssertionAsync(() => comp.Instance.ValidationErrors.Should().HaveCount(0));
        }

        [Test]
        public void InputMode_DefaultValue_IsText()
        {
            var comp = Context.Render<MudTextField<string>>();

            comp.Instance.InputMode.Should().Be(InputMode.text);
            comp
                .Find("input")
                .Attributes
                .First(x => x.Name.Equals("inputmode", StringComparison.Ordinal))
                .Value
                .Should()
                .Be("text");
        }

        [Test]
        public void InputMode_DefaultValueWithMask_IsText()
        {
            var mask = new PatternMask("0000");
            var comp = Context.Render<MudTextField<string>>(x =>
                x.Add(f => f.Mask, mask));

            comp.Instance.InputMode.Should().Be(InputMode.text);
            comp
                .Find("input")
                .Attributes
                .First(x => x.Name.Equals("inputmode", StringComparison.Ordinal))
                .Value
                .Should()
                .Be("text");
        }

        [Test]
        public void InputMode_ChangedValue_IsPropagated()
        {
            var comp = Context.Render<MudTextField<string>>(x =>
                x.Add(f => f.InputMode, InputMode.numeric));

            comp.Instance.InputMode.Should().Be(InputMode.numeric);
            comp
                .Find("input")
                .Attributes
                .First(x => x.Name.Equals("inputmode", StringComparison.Ordinal))
                .Value
                .Should()
                .Be("numeric");
        }

        [Test]
        public void InputMode_ChangedValueWithMask_IsPropagated()
        {
            var mask = new PatternMask("0000");
            var comp = Context.Render<MudTextField<string>>(x => x
                .Add(f => f.InputMode, InputMode.numeric)
                .Add(f => f.Mask, mask));

            comp.Instance.InputMode.Should().Be(InputMode.numeric);
            comp
                .Find("input")
                .Attributes
                .First(x => x.Name.Equals("inputmode", StringComparison.Ordinal))
                .Value
                .Should()
                .Be("numeric");
        }

        [Test]
        public async Task TextField_OnlyValidateIfDirty_Is_True_Should_OnlyHaveInputErrorWhenValueChanged()
        {
            var comp = Context.Render<MudTextField<int?>>(parameters => parameters
                .Add(p => p.Required, true)
                .Add(p => p.OnlyValidateIfDirty, true));
            comp.FindAll("div.mud-input-error").Count.Should().Be(0);

            // user does not change input value but changes focus
            await comp.Find("input").BlurAsync();
            comp.FindAll("div.mud-input-error").Count.Should().Be(0);

            // user puts in a invalid integer value
            await comp.Find("input").ChangeAsync("invalid");
            await comp.Find("input").BlurAsync();
            comp.FindAll("div.mud-input-error").Count.Should().Be(3);
            comp.Find("div.mud-input-error").TextContent.Trim().Should().Be("Not a valid number");

            // user does not change invalid input value but changes focus
            await comp.Find("input").BlurAsync();
            comp.FindAll("div.mud-input-error").Count.Should().Be(3);
            comp.Find("div.mud-input-error").TextContent.Trim().Should().Be("Not a valid number");

            // reset (must reset dirty state)
            await comp.InvokeAsync(() => comp.Instance.ResetAsync());
            comp.FindAll("div.mud-input-error").Count.Should().Be(0);

            // user does not change input value but changes focus
            await comp.Find("input").BlurAsync();
            comp.FindAll("div.mud-input-error").Count.Should().Be(0);

            // user puts in a invalid integer value
            await comp.Find("input").ChangeAsync("invalid");
            await comp.Find("input").BlurAsync();
            comp.FindAll("div.mud-input-error").Count.Should().Be(3);
            comp.Find("div.mud-input-error").TextContent.Trim().Should().Be("Not a valid number");

            // user corrects input
            await comp.Find("input").ChangeAsync(55);
            await comp.Find("input").BlurAsync();
            comp.FindAll("div.mud-input-error").Count.Should().Be(0);
        }

        [Test]
        public async Task TextField_OnlyValidateIfDirty_WithNonDefaultInitialValue_ShouldNotValidateOnBlur()
        {
            var localizer = Context.Services.GetRequiredService<InternalMudLocalizer>();
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Value, string.Empty)
                .Add(p => p.Required, true)
                .Add(p => p.OnlyValidateIfDirty, true));
            comp.FindAll("div.mud-input-error").Count.Should().Be(0);

            // blur without user interaction should not trigger validation
            await comp.Find("input").BlurAsync();
            comp.FindAll("div.mud-input-error").Count.Should().Be(0);

            // user types then clears — now dirty, validation should fire
            await comp.Find("input").ChangeAsync("x");
            await comp.Find("input").ChangeAsync("");
            await comp.Find("input").BlurAsync();
            comp.FindAll("div.mud-input-error").Count.Should().BeGreaterThan(0);
            comp.Find("div.mud-input-error").TextContent.Trim().Should().Be(localizer[LanguageResource.MudFormComponent_Required]);
        }

        [Test]
        public async Task TextField_OnlyValidateIfDirty_Is_False_Should_HaveInputErrorWhenFocusChanged()
        {
            var localizer = Context.Services.GetRequiredService<InternalMudLocalizer>();
            var comp = Context.Render<MudTextField<int?>>(parameters => parameters
                .Add(p => p.Required, true)
                .Add(p => p.OnlyValidateIfDirty, false));
            comp.FindAll("div.mud-input-error").Count.Should().Be(0);

            // user does not change input value but changes focus
            await comp.Find("input").BlurAsync();
            comp.FindAll("div.mud-input-error").Count.Should().Be(3);
            comp.Find("div.mud-input-error").TextContent.Trim().Should().Be(localizer[LanguageResource.MudFormComponent_Required]);

            // user puts in a invalid integer value
            await comp.Find("input").ChangeAsync("invalid");
            await comp.Find("input").BlurAsync();
            comp.FindAll("div.mud-input-error").Count.Should().Be(3);
            comp.Find("div.mud-input-error").TextContent.Trim().Should().Be("Not a valid number");

            // reset
            await comp.InvokeAsync(() => comp.Instance.ResetAsync());
            comp.FindAll("div.mud-input-error").Count.Should().Be(0);

            // user does not change input value but changes focus
            await comp.Find("input").BlurAsync();
            comp.FindAll("div.mud-input-error").Count.Should().Be(3);
            comp.Find("div.mud-input-error").TextContent.Trim().Should().Be(localizer[LanguageResource.MudFormComponent_Required]);

            // user corrects input
            await comp.Find("input").ChangeAsync(55);
            await comp.Find("input").BlurAsync();
            comp.FindAll("div.mud-input-error").Count.Should().Be(0);
        }

        [Test]
        public void TextFieldLabel()
        {
            var value = new DisplayNameLabelClass();

            var comp = Context.Render<MudTextField<string>>(x => x.Add(f => f.For, () => value.String));
            comp.Instance.Label.Should().Be("String LabelAttribute"); //label should be set by the attribute

            var comp2 = Context.Render<MudTextField<string>>(x => x.Add(f => f.For, () => value.String).Add(l => l.Label, "Label Parameter"));
            comp2.Instance.Label.Should().Be("Label Parameter"); //existing label should remain
        }

        /// <summary>
        /// ReadOnly TextFields should not validate when blurred
        /// </summary>
        [Test]
        public async Task ReadOnlyTextFieldShouldNotValidate()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.ReadOnly, true)
                .Add(p => p.Required, true));

            await comp.Find("input").BlurAsync();
            comp.FindAll("div.mud-input-error").Count.Should().Be(0);
        }

        /// <summary>
        /// https://github.com/MudBlazor/MudBlazor/issues/6322
        /// </summary>
        [Test]
        public async Task OnBlurErrorContentCaughtException()
        {
            var comp = Context.Render<TextFieldErrorContenCaughtException>();
            await comp.Find("input").BlurAsync(new FocusEventArgs());
            var mudAlert = comp.FindComponent<MudAlert>();
            var text = mudAlert.Find("div.mud-alert-message");
            text.InnerHtml.Should().Be("Oh my! We caught an error and handled it!");
        }

        /// <summary>
        /// Reproduce https://github.com/MudBlazor/MudBlazor/issues/7034
        /// </summary>
        [Test]
        public async Task OnBlurWithModifiedValueTriggerValidationOnce1()
        {
            var callCounter = 0;
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Validation, (string _) =>
                {
                    callCounter++;
                    return true;
                })
            );
            await comp.Find("input").ChangeAsync("A");
            callCounter.Should().Be(1);
            await comp.Find("input").BlurAsync();
            callCounter.Should().Be(1);
        }

        /// <summary>
        /// Reproduce https://github.com/MudBlazor/MudBlazor/issues/7034
        /// </summary>
        [Test]
        public async Task OnBlurWithModifiedValueTriggerValidationOnce2()
        {
            var callCounter = 0;
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.OnlyValidateIfDirty, true)
                .Add(p => p.Validation, (string _) =>
                {
                    callCounter++;
                    return true;
                })
            );
            await comp.Find("input").ChangeAsync("A");
            callCounter.Should().Be(1);
            await comp.Find("input").BlurAsync();
            callCounter.Should().Be(1);
        }

        /// <summary>
        /// Reproduce https://github.com/MudBlazor/MudBlazor/issues/7034
        /// </summary>
        [Test]
        public async Task OnBlurWithModifiedValueTriggerValidationOnce3()
        {
            var callCounter = 0;
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.OnlyValidateIfDirty, true)
                .Add(p => p.Validation, async (string _) =>
                {
                    callCounter++;
                    await Task.Delay(TimeSpan.FromMilliseconds(100));
                    return true;
                })
            );
            await comp.Find("input").ChangeAsync("A");
            await comp.WaitForAssertionAsync(() => callCounter.Should().Be(1));
            await comp.Find("input").BlurAsync();
            await Task.Delay(TimeSpan.FromMilliseconds(200));
            callCounter.Should().Be(1);
        }

        [Test]
        public async Task InputBlurBridgeShouldNotProcessBlurTwiceWhenNativeBlurRunsFirst()
        {
            var blurCount = 0;
            var comp = Context.Render<MudInput<string>>(parameters => parameters
                .Add(p => p.Immediate, true)
                .Add(p => p.OnBlur, _ => blurCount++));

            await comp.Find("input").InputAsync("abc");
            await comp.Find("input").BlurAsync();
            await comp.InvokeAsync(comp.Instance.CallOnBlurredAsync);

            blurCount.Should().Be(1);
        }

        /// <summary>
        /// A keystroke does not change what the text field shows, so it does not render the text field; typing still does.
        /// </summary>
        /// <remarks>
        /// A handler on OnKeyDown or OnKeyUp renders its own component, which renders the text field as before.
        /// </remarks>
        [Test]
        public async Task TextField_KeyStrokes_DoNotRenderTheTextField()
        {
            // RenderCount of bUnit also counts the renders of the inner input, which handles the keystroke itself
            var comp = Context.Render<RenderCountingTextField>();
            var renders = comp.Instance.OwnRenders;

            await comp.Find("input").KeyDownAsync(new KeyboardEventArgs { Key = "a", Type = "keydown" });
            await comp.Find("input").KeyUpAsync(new KeyboardEventArgs { Key = "a", Type = "keyup" });

            comp.Instance.OwnRenders.Should().Be(renders);

            await comp.Find("input").ChangeAsync("a");
            comp.Instance.ReadText.Should().Be("a");
            comp.Instance.OwnRenders.Should().BeGreaterThan(renders);
        }

        /// <summary>
        /// A text field with a mask still renders on keystrokes.
        /// </summary>
        /// <remarks>
        /// MudMask sets the caret on each render, so arrow, Home and End keys keep behaving as before.
        /// </remarks>
        [Test]
        public async Task TextFieldWithMask_KeyStrokes_StillRenderTheTextField()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var comp = Context.Render<RenderCountingTextField>(parameters => parameters
                .Add(p => p.Mask, new PatternMask("(000) 000-0000")));
            var mask = comp.FindComponent<MudMask>();
            var renders = comp.Instance.OwnRenders;

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(mask.Instance.ElementId, new KeyboardEventArgs { Key = "ArrowLeft" }));
            await comp.WaitForAssertionAsync(() => comp.Instance.OwnRenders.Should().BeGreaterThan(renders));

            renders = comp.Instance.OwnRenders;
            await comp.Find("input").KeyUpAsync(new KeyboardEventArgs { Key = "ArrowLeft", Type = "keyup" });
            comp.Instance.OwnRenders.Should().BeGreaterThan(renders);
        }

        private sealed class RenderCountingTextField : MudTextField<string>
        {
            public int OwnRenders { get; private set; }

            protected override void OnAfterRender(bool firstRender)
            {
                OwnRenders++;
                base.OnAfterRender(firstRender);
            }
        }

        /// <summary>
        /// OnKeyDown and OnKeyUp still receive every keystroke.
        /// </summary>
        [Test]
        public async Task TextField_KeyStrokes_ReachOnKeyDownAndOnKeyUp()
        {
            var keys = new List<string>();
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.OnKeyDown, (KeyboardEventArgs e) => keys.Add("down " + e.Key))
                .Add(p => p.OnKeyUp, (KeyboardEventArgs e) => keys.Add("up " + e.Key)));

            await comp.Find("input").KeyDownAsync(new KeyboardEventArgs { Key = "a", Type = "keydown" });
            await comp.Find("input").KeyUpAsync(new KeyboardEventArgs { Key = "a", Type = "keyup" });

            keys.Should().Equal("down a", "up a");
        }

        /// <summary>
        /// A parent that changes its state in OnKeyDown still renders the text field, because the handler's component renders.
        /// </summary>
        [Test]
        public async Task TextField_OnKeyDownHandler_StillRendersTheTextFieldThroughItsComponent()
        {
            var comp = Context.Render<TextFieldKeyDownStateTest>();
            comp.Find(".mud-input-helper-text").TextContent.Should().Contain("keys 0");

            await comp.Find("input").KeyDownAsync(new KeyboardEventArgs { Key = "a", Type = "keydown" });

            comp.Find(".mud-input-helper-text").TextContent.Should().Contain("keys 1");
        }

        [Test]
        public async Task OnKeyDownErrorContentCaughtException()
        {
            var comp = Context.Render<TextFieldErrorContenCaughtException>();
            await comp.Find("input").KeyDownAsync(new KeyboardEventArgs { Key = "Enter", Type = "keydown" });
            var mudAlert = comp.FindComponent<MudAlert>();
            var text = mudAlert.Find("div.mud-alert-message");
            text.InnerHtml.Should().Be("Oh my! We caught an error and handled it!");
        }

        [Test]
        public async Task OnKeyUpErrorContentCaughtException()
        {
            var comp = Context.Render<TextFieldErrorContenCaughtException>();
            await comp.Find("input").KeyUpAsync(new KeyboardEventArgs { Key = "Enter", Type = "keyup" });
            var mudAlert = comp.FindComponent<MudAlert>();
            var text = mudAlert.Find("div.mud-alert-message");
            text.InnerHtml.Should().Be("Oh my! We caught an error and handled it!");
        }

        /// <summary>
        /// Validate that a re-render of a debounced text field does not cause a loss of uncommitted text.
        /// </summary>
        [Test]
        // Debounce-render test: the interleaved external re-render churns the input's event-handler IDs and the
        // post-debounce render can race under heavy parallel CPU contention, so this runs serially (deterministic;
        // no deadlock after the redesign).
        [NonParallelizable]
        public async Task DebouncedTextFieldRerender()
        {
            var timeProvider = Context.AddFakeTimeProvider();

            var comp = Context.Render<DebouncedTextFieldRerenderTest>();
            var textField = comp.FindComponent<MudTextField<string>>().Instance;
            // The debounce commit re-renders off the test thread after the clock advances, which can replace the input's event handler between a Find and the event dispatch.
            // Looking up the input and dispatching on the renderer makes the two atomic.
            Task InputAsync(string text) => comp.InvokeAsync(() => comp.Find("input").InputAsync(text));
            // The debounce timer is created after the input event returns, so wait for it before advancing the fake clock.
            var timers = timeProvider.TimersCreated;
            await InputAsync("test");
            await timeProvider.WaitForTimerAsync(timers);

            // trigger first value change
            timeProvider.Advance(TimeSpan.FromMilliseconds(comp.Instance.DebounceInterval));

            // imitate "typing in progress" with an external re-render between keystrokes,
            // advancing fake time by less than the debounce interval so it does not commit mid-typing
            var currentText = "test";
            for (var i = 0; i < 4; i++)
            {
                currentText += "a";
                timers = timeProvider.TimersCreated;
                await InputAsync(currentText);
                // Validation of the previous commit can commit this text right away instead of starting a timer.
                var typedText = currentText;
                await timeProvider.WaitForTimerAsync(timers, () => textField.ReadValue == typedText);

                // external re-render dispatched on the renderer's synchronization context
                await comp.InvokeAsync(comp.Instance.TriggerExternalRerender);

                timeProvider.Advance(TimeSpan.FromMilliseconds(comp.Instance.DebounceInterval / 2));
            }

            // after the final debounce, the value should be updated without swallowing any user input
            timeProvider.Advance(TimeSpan.FromMilliseconds(comp.Instance.DebounceInterval));
            comp.WaitForAssertion(() =>
            {
                textField.ReadValue.Should().Be(currentText);
                textField.ReadText.Should().Be(currentText);
            });
        }

        [Test]
        public void DebouncedTextField_Should_RenderDefaultValueTextOnFirstRender()
        {
            var defaultValue = "test";
            var comp = Context.Render<DebouncedTextFieldRerenderTest>(parameters => parameters
                .Add(p => p.Value, defaultValue));
            var textfield = comp.FindComponent<MudTextField<string>>().Instance;
            textfield.ReadText.Should().Be(defaultValue);
        }

        /// <summary>
        /// Validate that a re-render of a debounced text field does not cause a loss of uncommitted text while changing format.
        /// </summary>
        [Test]
        // Converter-change mid-debounce: the post-debounce reset render can exceed the default WaitForAssertion
        // timeout under heavy parallel CPU contention, so this runs serially (deterministic; no deadlock after the redesign).
        [NonParallelizable]
        public async Task DebouncedTextFieldFormatChangeRerender()
        {
            var timeProvider = Context.AddFakeTimeProvider();

            var comp = Context.Render<DebouncedTextFieldFormatChangeRerenderTest>();
            var textField = comp.FindComponent<MudTextField<DateTime>>().Instance;
            DateTime expectedFinalDateTime = default;

            // ensure text is updated on initialize
            textField.ReadText.Should().Be(comp.Instance.Date.Date.ToString(comp.Instance.Format, CultureInfo.InvariantCulture));

            // imitate "typing in progress" with an external format change between keystrokes,
            // advancing fake time by less than the debounce interval so it does not commit mid-typing
            var currentText = comp.Instance.Date.Date.ToString(comp.Instance.Format, CultureInfo.InvariantCulture);
            for (var i = 0; i < 4; i++)
            {
                currentText += "a";
                var timers = timeProvider.TimersCreated;
                await comp.Find("input").InputAsync(new ChangeEventArgs { Value = currentText });
                await timeProvider.WaitForTimerAsync(timers);

                // external format change dispatched on the renderer's synchronization context
                await comp.InvokeAsync(comp.Instance.ApplyFormatChange);

                timeProvider.Advance(TimeSpan.FromMilliseconds(comp.Instance.DebounceInterval / 2));
            }

            // while typing after the format change, the uncommitted text is retained
            textField.ReadText.Should().Be(currentText);

            // once the final debounce occurs, the value resets to default because the typed text defines an invalid DateTime,
            // while the unparsable text stays visible alongside the conversion error (#7518)
            timeProvider.Advance(TimeSpan.FromMilliseconds(comp.Instance.DebounceInterval));
            comp.WaitForAssertion(() =>
            {
                textField.ReadValue.Should().Be(expectedFinalDateTime);
                textField.ConversionError.Should().BeTrue();
                textField.ReadText.Should().Be(currentText);
            });

            // entering a valid date in the updated format clears the conversion error and formats with the new Format
            var validDate = new DateTime(2024, 8, 15);
            var validTimers = timeProvider.TimersCreated;
            // The previous commit can still be re-rendering off the test thread, which replaces the input's event handler.
            // Looking up the input and dispatching on the renderer makes the two atomic.
            await comp.InvokeAsync(() => comp.Find("input").InputAsync(new ChangeEventArgs { Value = validDate.ToString(comp.Instance.Format, CultureInfo.InvariantCulture) }));
            await timeProvider.WaitForTimerAsync(validTimers);
            timeProvider.Advance(TimeSpan.FromMilliseconds(comp.Instance.DebounceInterval));
            comp.WaitForAssertion(() =>
            {
                textField.ConversionError.Should().BeFalse();
                textField.ReadValue.Should().Be(validDate);
                textField.ReadText.Should().Be(validDate.ToString(comp.Instance.Format, CultureInfo.InvariantCulture));
            });
        }

        /// <summary>
        /// Advances the fake clock with no ambient synchronization context so InvokeAsync enqueues behind the active dispatcher turn.
        /// </summary>
        private static void AdvanceOffSynchronizationContext(TimerTrackingFakeTimeProvider timeProvider, TimeSpan delta)
        {
            var syncContext = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(null);
            try
            {
                timeProvider.Advance(delta);
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(syncContext);
            }
        }

        /// <summary>
        /// When a busy Interactive Server circuit runs blur after the debounce timer elapses but before the queued commit runs on the dispatcher, blur flushes the pending text instead of validating stale Value and clearing the input (#14077).
        /// </summary>
        [Test]
        // Off-context debounce dispatch can race NUnit's blocked async worker thread under parallel CPU load, so this runs serially.
        [NonParallelizable]
        public async Task DebouncedTextField_BlurBeforeQueuedCommitRuns_PreservesTypedTextAndValidates()
        {
            var timeProvider = Context.AddFakeTimeProvider();

            var comp = Context.Render<DebouncedTextFieldRerenderTest>();
            var textField = comp.FindComponent<MudTextField<string>>().Instance;

            var timers = timeProvider.TimersCreated;
            await comp.Find("input").InputAsync("user@example.com");
            await timeProvider.WaitForTimerAsync(timers);

            await comp.InvokeAsync(() =>
            {
                // Hold the renderer synchronization context while the debounce interval expires off-context.
                // This queues OnDebouncedUpdateAsync behind this turn, matching a busy Interactive Server circuit.
                AdvanceOffSynchronizationContext(timeProvider, TimeSpan.FromMilliseconds(comp.Instance.DebounceInterval));

                return comp.Find("input").BlurAsync();
            });

            // Drain any stale queued OnDebouncedUpdateAsync work item so its generation guard runs before assertions.
            await comp.InvokeAsync(() => Task.CompletedTask);

            await comp.WaitForAssertionAsync(() =>
            {
                comp.Find("input").GetAttribute("value").Should().Be("user@example.com");
                comp.Find("input").GetAttribute("aria-invalid").Should().Be("false");
                textField.HasErrors.Should().BeFalse();
                comp.Instance.Value.Should().Be("user@example.com");
            });
        }

        /// <summary>
        /// When a parent re-render runs on a busy circuit after the debounce timer elapses but before the queued commit executes on the dispatcher, the pending text is preserved until the queued commit runs (#14077).
        /// </summary>
        [Test]
        // Off-context debounce dispatch can race NUnit's blocked async worker thread under parallel CPU load, so this runs serially.
        [NonParallelizable]
        [CancelAfter(5000)]
        public async Task DebouncedTextField_RerenderBeforeQueuedCommitRuns_PreservesTypedTextAndCommits()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            var elapsedTexts = new List<string>();
            var elapsed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Value, null)
                .Add(p => p.DebounceInterval, 300)
                .Add(p => p.Label, "Initial")
                .Add(p => p.OnDebounceIntervalElapsed, EventCallback.Factory.Create<string>(this, text =>
                {
                    elapsedTexts.Add(text);
                    elapsed.TrySetResult();
                })));
            var textField = comp.Instance;

            var timers = timeProvider.TimersCreated;
            await comp.Find("input").InputAsync("user@example.com");
            await timeProvider.WaitForTimerAsync(timers);

            await comp.InvokeAsync(() =>
            {
                AdvanceOffSynchronizationContext(timeProvider, TimeSpan.FromMilliseconds(300));

                // Force SetParametersAsync with unchanged Value while the queued commit is still waiting on the dispatcher.
                return comp.SetParametersAndRenderAsync(parameters => parameters
                    .Add(p => p.Value, null)
                    .Add(p => p.Label, "Updated"));
            });

            // The elapsed callback runs after the commit's last render, so a render wait could miss it.
            await elapsed.Task.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);

            textField.ReadText.Should().Be("user@example.com");
            textField.ReadValue.Should().Be("user@example.com");
            elapsedTexts.Should().Equal("user@example.com");
        }

        /// <summary>
        /// A new keystroke arriving before an already-queued debounce commit runs on the dispatcher supersedes the stale commit without clearing the new pending debounce state (#14077).
        /// </summary>
        [Test]
        // Off-context debounce dispatch can race NUnit's blocked async worker thread under parallel CPU load, so this runs serially.
        [NonParallelizable]
        [CancelAfter(5000)]
        public async Task DebouncedTextField_NewInputBeforeQueuedCommitRuns_IgnoresStaleQueuedCommit()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            var elapsedTexts = new List<string>();
            var elapsed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.DebounceInterval, 300)
                .Add(p => p.OnDebounceIntervalElapsed, EventCallback.Factory.Create<string>(this, text =>
                {
                    elapsedTexts.Add(text);
                    elapsed.TrySetResult();
                })));
            var textField = comp.Instance;

            var timers = timeProvider.TimersCreated;
            await comp.Find("input").InputAsync("first");
            await timeProvider.WaitForTimerAsync(timers);

            var nextTimers = timeProvider.TimersCreated;
            await comp.InvokeAsync(() =>
            {
                AdvanceOffSynchronizationContext(timeProvider, TimeSpan.FromMilliseconds(300));
                return comp.Find("input").InputAsync("second");
            });
            await timeProvider.WaitForTimerAsync(nextTimers);

            // Allow any stale queued InvokeAsync work item from "first" to drain on the dispatcher.
            await comp.InvokeAsync(() => Task.CompletedTask);

            textField.ReadValue.Should().BeNull();
            textField.ReadText.Should().Be("second");
            elapsedTexts.Should().BeEmpty();

            timeProvider.Advance(TimeSpan.FromMilliseconds(300));
            // The elapsed callback runs after the commit's last render, so a render wait could miss it.
            await elapsed.Task.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);

            textField.ReadValue.Should().Be("second");
            elapsedTexts.Should().Equal("second");
        }

        /// <summary>
        /// Disabling DebounceInterval before an already-queued debounce commit runs commits the pending text immediately and suppresses the stale elapsed callback (#14077).
        /// </summary>
        [Test]
        // Off-context debounce dispatch can race NUnit's blocked async worker thread under parallel CPU load, so this runs serially.
        [NonParallelizable]
        public async Task DebouncedTextField_DisableDebounceBeforeQueuedCommitRuns_CommitsPendingText()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            var elapsedTexts = new List<string>();

            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.DebounceInterval, 300)
                .Add(p => p.OnDebounceIntervalElapsed, EventCallback.Factory.Create<string>(this, text => elapsedTexts.Add(text))));
            var textField = comp.Instance;

            var timers = timeProvider.TimersCreated;
            await comp.Find("input").InputAsync("pending");
            await timeProvider.WaitForTimerAsync(timers);

            await comp.InvokeAsync(() =>
            {
                AdvanceOffSynchronizationContext(timeProvider, TimeSpan.FromMilliseconds(300));
                return comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.DebounceInterval, 0));
            });

            await comp.InvokeAsync(() => Task.CompletedTask);

            textField.ReadValue.Should().Be("pending");
            textField.ReadText.Should().Be("pending");
            elapsedTexts.Should().BeEmpty();
        }

        /// <summary>
        /// A text field with sizing enabled should contain the correct sizing class.
        /// </summary>
        [TestCase(InputSizing.Auto, "mud-input-sizing-auto")]
        [TestCase(InputSizing.Fixed, "mud-input-sizing-fixed")]
        public void TextFieldSizingHasClass(InputSizing sizing, string expectedClass)
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Sizing, sizing));

            comp.Find("div.mud-input").ClassList.Should().Contain(expectedClass);
        }

        /// <summary>
        /// A text field with a label should auto-generate an id and use that id on the input element and the label's for attribute.
        /// </summary>
        [Test]
        public void TextFieldWithLabel_Should_GenerateIdForInputAndAccompanyingLabel()
        {
            var comp = Context.Render<MudTextField<string>>(parameters
                => parameters.Add(p => p.Label, "Test Label"));

            comp.Find("input").Id.Should().NotBeNullOrEmpty();
            comp.Find("label").Attributes.GetNamedItem("for").Should().NotBeNull();
            comp.Find("label").Attributes.GetNamedItem("for")!.Value.Should().Be(comp.Find("input").Id);
        }

        /// <summary>
        /// A text field with a label and UserAttributesId should use the UserAttributesId on the input element and the label's for attribute.
        /// </summary>
        [Test]
        public void TextFieldWithLabelAndUserAttributesId_Should_UseUserAttributesIdForInputAndAccompanyingLabel()
        {
            var expectedId = "userattributes-id";
            var comp = Context.Render<MudTextField<string>>(parameters
                => parameters
                    .Add(p => p.Label, "Test Label")
                    .Add(p => p.UserAttributes!, new Dictionary<string, object> { { "Id", expectedId } }));

            comp.Find("input").Id.Should().Be(expectedId);
            comp.Find("label").Attributes.GetNamedItem("for").Should().NotBeNull();
            comp.Find("label").Attributes.GetNamedItem("for")!.Value.Should().Be(expectedId);
        }

        /// <summary>
        /// A text field with a label, a UserAttributesId, and an InputId should use the InputId on the input element and the label's for attribute.
        /// </summary>
        [Test]
        public void TextFieldWithLabelAndUserAttributesIdAndInputId_Should_UseInputIdForInputAndAccompanyingLabel()
        {
            var expectedId = "input-id";
            var comp = Context.Render<MudTextField<string>>(parameters
                => parameters
                    .Add(p => p.Label, "Test Label")
                    .Add(p => p.UserAttributes!, new Dictionary<string, object> { { "Id", "userattributes-id" } })
                    .Add(p => p.InputId, "input-id"));

            comp.Find("input").Id.Should().Be(expectedId);
            comp.Find("label").Attributes.GetNamedItem("for").Should().NotBeNull();
            comp.Find("label").Attributes.GetNamedItem("for")!.Value.Should().Be(expectedId);
        }

        /// <summary>
        /// A text field with a mask and a label should auto-generate an id and use that id on the input element and the label's for attribute.
        /// </summary>
        [Test]
        public void TextFieldWithMultipleLinesAndLabel_Should_GenerateIdForInputAndAccompanyingLabel()
        {
            var comp = Context.Render<MudTextField<string>>(parameters
                => parameters
                    .Add(p => p.Label, "Test Label")
                    .Add(p => p.Lines, 5));

            comp.Find("textarea").Id.Should().NotBeNullOrEmpty();
            comp.Find("label").Attributes.GetNamedItem("for").Should().NotBeNull();
            comp.Find("label").Attributes.GetNamedItem("for")!.Value.Should().Be(comp.Find("textarea").Id);
        }

        /// <summary>
        /// A text field with multiple lines, a label, and UserAttributesId should use the UserAttributesId on the input element and the label's for attribute.
        /// </summary>
        [Test]
        public void TextFieldWithMultipleLinesAndLabelAndUserAttributesId_Should_UseUserAttributesIdForInputAndAccompanyingLabel()
        {
            var expectedId = "userattributes-id";
            var comp = Context.Render<MudTextField<string>>(parameters
                => parameters
                    .Add(p => p.Label, "Test Label")
                    .Add(p => p.UserAttributes!, new Dictionary<string, object> { { "Id", expectedId } })
                    .Add(p => p.Lines, 5));

            comp.Find("textarea").Id.Should().Be(expectedId);
            comp.Find("label").Attributes.GetNamedItem("for").Should().NotBeNull();
            comp.Find("label").Attributes.GetNamedItem("for")!.Value.Should().Be(expectedId);
        }

        /// <summary>
        /// A text field with multiple lines, a label, a UserAttributesId, and an InputId should use the InputId on the input element and the label's for attribute.
        /// </summary>
        [Test]
        public void TextFieldWithMultipleLinesAndLabelAndUserAttributesIdAndInputId_Should_UseInputIdForInputAndAccompanyingLabel()
        {
            var expectedId = "input-id";
            var comp = Context.Render<MudTextField<string>>(parameters
                => parameters
                    .Add(p => p.Label, "Test Label")
                    .Add(p => p.UserAttributes!, new Dictionary<string, object> { { "Id", "userattributes-id" } })
                    .Add(p => p.InputId, "input-id")
                    .Add(p => p.Lines, 5));

            comp.Find("textarea").Id.Should().Be(expectedId);
            comp.Find("label").Attributes.GetNamedItem("for").Should().NotBeNull();
            comp.Find("label").Attributes.GetNamedItem("for")!.Value.Should().Be(expectedId);
        }

        /// <summary>
        /// A text field with a mask and a label should auto-generate an id and use that id on the input element and the label's for attribute.
        /// </summary>
        [Test]
        public void TextFieldWithMaskAndLabel_Should_GenerateIdForInputAndAccompanyingLabel()
        {
            var comp = Context.Render<MudTextField<string>>(parameters
                => parameters
                    .Add(p => p.Label, "Test Label")
                    .Add(p => p.Mask, new PatternMask("0000")));

            comp.Find("input").Id.Should().NotBeNullOrEmpty();
            comp.Find("label").Attributes.GetNamedItem("for").Should().NotBeNull();
            comp.Find("label").Attributes.GetNamedItem("for")!.Value.Should().Be(comp.Find("input").Id);
        }

        /// <summary>
        /// A text field with a mask, a label, and UserAttributesId should use the UserAttributesId on the input element and the label's for attribute.
        /// </summary>
        [Test]
        public void TextFieldWithMaskAndLabelAndUserAttributesId_Should_UseUserAttributesIdForInputAndAccompanyingLabel()
        {
            var expectedId = "userattributes-id";
            var comp = Context.Render<MudTextField<string>>(parameters
                => parameters
                    .Add(p => p.Label, "Test Label")
                    .Add(p => p.UserAttributes!, new Dictionary<string, object> { { "Id", expectedId } })
                    .Add(p => p.Mask, new PatternMask("0000")));

            comp.Find("input").Id.Should().Be(expectedId);
            comp.Find("label").Attributes.GetNamedItem("for").Should().NotBeNull();
            comp.Find("label").Attributes.GetNamedItem("for")!.Value.Should().Be(expectedId);
        }

        /// <summary>
        /// A text field with a mask, a label, a UserAttributesId, and an InputId should use the InputId on the input element and the label's for attribute.
        /// </summary>
        [Test]
        public void TextFieldWithMaskAndLabelAndUserAttributesIdAndInputId_Should_UseInputIdForInputAndAccompanyingLabel()
        {
            var expectedId = "input-id";
            var comp = Context.Render<MudTextField<string>>(parameters
                => parameters
                    .Add(p => p.Label, "Test Label")
                    .Add(p => p.UserAttributes!, new Dictionary<string, object> { { "Id", "userattributes-id" } })
                    .Add(p => p.InputId, expectedId)
                    .Add(p => p.Mask, new PatternMask("0000")));

            comp.Find("input").Id.Should().Be(expectedId);
            comp.Find("label").Attributes.GetNamedItem("for").Should().NotBeNull();
            comp.Find("label").Attributes.GetNamedItem("for")!.Value.Should().Be(expectedId);
        }

        /// <summary>
        /// A text field with a mask, multiple lines, and a label should auto-generate an id and use that id on the input element and the label's for attribute.
        /// </summary>
        [Test]
        public void TextFieldWithMaskAndMultipleLinesAndLabel_Should_GenerateIdForInputAndAccompanyingLabel()
        {
            var comp = Context.Render<MudTextField<string>>(parameters
                => parameters
                    .Add(p => p.Label, "Test Label")
                    .Add(p => p.Mask, new PatternMask("0000"))
                    .Add(p => p.Lines, 5));

            comp.Find("textarea").Id.Should().NotBeNullOrEmpty();
            comp.Find("label").Attributes.GetNamedItem("for").Should().NotBeNull();
            comp.Find("label").Attributes.GetNamedItem("for")!.Value.Should().Be(comp.Find("textarea").Id);
        }

        /// <summary>
        /// A text field with a mask, multiple lines, a label, and UserAttributesId should use the UserAttributesId on the input element and the label's for attribute.
        /// </summary>
        [Test]
        public void TextFieldWithMaskAndMultipleLinesAndLabelAndUserAttributesId_Should_UseUserAttributesIdForInputAndAccompanyingLabel()
        {
            var expectedId = "userattributes-id";
            var comp = Context.Render<MudTextField<string>>(parameters
                => parameters
                    .Add(p => p.Label, "Test Label")
                    .Add(p => p.UserAttributes!, new Dictionary<string, object> { { "Id", expectedId } })
                    .Add(p => p.Mask, new PatternMask("0000"))
                    .Add(p => p.Lines, 5));

            comp.Find("textarea").Id.Should().Be(expectedId);
            comp.Find("label").Attributes.GetNamedItem("for").Should().NotBeNull();
            comp.Find("label").Attributes.GetNamedItem("for")!.Value.Should().Be(expectedId);
        }

        /// <summary>
        /// A text field with a mask, multiple lines, a label, a UserAttributesId, and an InputId should use the InputId on the input element and the label's for attribute.
        /// </summary>
        [Test]
        public void TextFieldWithMaskAndMultipleLinesAndLabelAndUserAttributesIdAndInputId_Should_UseInputIdForInputAndAccompanyingLabel()
        {
            var expectedId = "input-id";
            var comp = Context.Render<MudTextField<string>>(parameters
                => parameters
                    .Add(p => p.Label, "Test Label")
                    .Add(p => p.UserAttributes!, new Dictionary<string, object> { { "Id", "userattributes-id" } })
                    .Add(p => p.InputId, expectedId)
                    .Add(p => p.Mask, new PatternMask("0000"))
                    .Add(p => p.Lines, 5));

            comp.Find("textarea").Id.Should().Be(expectedId);
            comp.Find("label").Attributes.GetNamedItem("for").Should().NotBeNull();
            comp.Find("label").Attributes.GetNamedItem("for")!.Value.Should().Be(expectedId);
        }

        /// <summary>
        /// Optional TextField should not have required attribute and aria-required should be false.
        /// </summary>
        [Test]
        public void OptionalTextField_Should_NotHaveRequiredAttributeAndAriaRequiredShouldBeFalse()
        {
            var comp = Context.Render<MudTextField<string>>();

            comp.Find("input").HasAttribute("required").Should().BeFalse();
            comp.Find("input").GetAttribute("aria-required").Should().Be("false");
        }

        /// <summary>
        /// Required TextField should have required and aria-required attributes.
        /// </summary>
        [Test]
        public void RequiredTextField_Should_HaveRequiredAndAriaRequiredAttributes()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Required, true));

            comp.Find("input").HasAttribute("required").Should().BeTrue();
            comp.Find("input").GetAttribute("aria-required").Should().Be("true");
        }

        /// <summary>
        /// A caller-supplied aria-required should win over the value computed from Required, and required should still follow the parameter.
        /// </summary>
        [Test]
        public void TextField_Should_LetUserAttributesOverrideAriaRequired()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.UserAttributes!, new Dictionary<string, object> { { "aria-required", "true" } }));

            comp.Find("input").GetAttribute("aria-required").Should().Be("true");
            comp.Find("input").HasAttribute("required").Should().BeFalse();
        }

        /// <summary>
        /// A caller-supplied aria-invalid should win over the value computed from the error state.
        /// </summary>
        [Test]
        public void TextField_Should_LetUserAttributesOverrideAriaInvalid()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.UserAttributes!, new Dictionary<string, object> { { "aria-invalid", "true" } }));

            comp.Find("input").GetAttribute("aria-invalid").Should().Be("true");
        }

        /// <summary>
        /// Bug : https://github.com/MudBlazor/MudBlazor/issues/10606
        /// When the user inputs a single space, the required text field should show an error.
        /// </summary>
        [Test]
        public async Task RequiredTextField_WhenInputOneSpace_ShowError()
        {
            // Arrange

            var comp = Context.Render<MudTextField<string>>(parameters =>
                parameters.Add(p => p.Required, true)
            );
            var textfield = comp.Instance;

            // Act

            await comp.Find("input").ChangeAsync(" ");

            // Assert

            textfield.GetState(x => x.Error).Should().BeTrue();
        }

        /// <summary>
        /// Required and aria-required TextField attributes should be dynamic.
        /// </summary>
        [Test]
        public async Task RequiredAndAriaRequiredTextFieldAttributes_Should_BeDynamic()
        {
            var comp = Context.Render<MudTextField<string>>();

            comp.Find("input").HasAttribute("required").Should().BeFalse();
            comp.Find("input").GetAttribute("aria-required").Should().Be("false");

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.Required, true));

            comp.Find("input").HasAttribute("required").Should().BeTrue();
            comp.Find("input").GetAttribute("aria-required").Should().Be("true");
        }

        /// <summary>
        /// Optional TextField with Sizing=Auto should not have required attribute and aria-required should be false.
        /// </summary>
        [Test]
        public void OptionalTextFieldWithAutoSizing_Should_NotHaveRequiredAttributeAndAriaRequiredShouldBeFalse()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Sizing, InputSizing.Auto));

            comp.Find("textarea").HasAttribute("required").Should().BeFalse();
            comp.Find("textarea").GetAttribute("aria-required").Should().Be("false");
        }

        /// <summary>
        /// Required TextField with Sizing=Auto should have required and aria-required attributes.
        /// </summary>
        [Test]
        public void RequiredTextFieldWithAutoSizing_Should_HaveRequiredAndAriaRequiredAttributes()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Required, true)
                .Add(p => p.Sizing, InputSizing.Auto));

            comp.Find("textarea").HasAttribute("required").Should().BeTrue();
            comp.Find("textarea").GetAttribute("aria-required").Should().Be("true");
        }

        /// <summary>
        /// Required and aria-required TextField with Sizing=Auto attributes should be dynamic.
        /// </summary>
        [Test]
        public async Task RequiredAndAriaRequiredTextFieldWithAutoSizingAttributes_Should_BeDynamic()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Sizing, InputSizing.Auto));

            comp.Find("textarea").HasAttribute("required").Should().BeFalse();
            comp.Find("textarea").GetAttribute("aria-required").Should().Be("false");

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.Required, true));

            comp.Find("textarea").HasAttribute("required").Should().BeTrue();
            comp.Find("textarea").GetAttribute("aria-required").Should().Be("true");
        }

        /// <summary>
        /// Optional TextField with Mask should not have required attribute and aria-required should be false.
        /// </summary>
        [Test]
        public void OptionalTextFieldWithMask_Should_NotHaveRequiredAttributeAndAriaRequiredShouldBeFalse()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Mask, new PatternMask("0000")));

            comp.Find("input").HasAttribute("required").Should().BeFalse();
            comp.Find("input").GetAttribute("aria-required").Should().Be("false");
        }

        /// <summary>
        /// Required TextField with Mask should have required and aria-required attributes.
        /// </summary>
        [Test]
        public void RequiredTextFieldWithMask_Should_HaveRequiredAndAriaRequiredAttributes()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Required, true)
                .Add(p => p.Mask, new PatternMask("0000")));

            comp.Find("input").HasAttribute("required").Should().BeTrue();
            comp.Find("input").GetAttribute("aria-required").Should().Be("true");
        }

        /// <summary>
        /// Required and aria-required TextField with Mask should be dynamic.
        /// </summary>
        [Test]
        public async Task RequiredAndAriaRequiredTextFieldWithMask_Should_BeDynamic()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Mask, new PatternMask("0000")));

            comp.Find("input").HasAttribute("required").Should().BeFalse();
            comp.Find("input").GetAttribute("aria-required").Should().Be("false");

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.Required, true));

            comp.Find("input").HasAttribute("required").Should().BeTrue();
            comp.Find("input").GetAttribute("aria-required").Should().Be("true");
        }

        /// <summary>
        /// Optional TextField with Mask and multiple lines should not have required attribute and aria-required should be false.
        /// </summary>
        [Test]
        public void OptionalTextFieldWithMaskAndMultipleLines_Should_NotHaveRequiredAttributeAndAriaRequiredShouldBeFalse()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Lines, 5)
                .Add(p => p.Mask, new PatternMask("0000")));

            comp.Find("textarea").HasAttribute("required").Should().BeFalse();
            comp.Find("textarea").GetAttribute("aria-required").Should().Be("false");
        }

        /// <summary>
        /// Required TextField with Mask and multiple lines should have required and aria-required attributes.
        /// </summary>
        [Test]
        public void RequiredTextFieldWithMaskAndMultipleLines_Should_HaveRequiredAndAriaRequiredAttributes()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Lines, 5)
                .Add(p => p.Required, true)
                .Add(p => p.Mask, new PatternMask("0000")));

            comp.Find("textarea").HasAttribute("required").Should().BeTrue();
            comp.Find("textarea").GetAttribute("aria-required").Should().Be("true");
        }

        /// <summary>
        /// Required and aria-required TextField with Mask and multiple lines should be dynamic.
        /// </summary>
        [Test]
        public async Task RequiredAndAriaRequiredTextFieldWithMaskAndMultipleLines_Should_BeDynamic()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Lines, 5)
                .Add(p => p.Mask, new PatternMask("0000")));

            comp.Find("textarea").HasAttribute("required").Should().BeFalse();
            comp.Find("textarea").GetAttribute("aria-required").Should().Be("false");

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.Required, true));

            comp.Find("textarea").HasAttribute("required").Should().BeTrue();
            comp.Find("textarea").GetAttribute("aria-required").Should().Be("true");
        }

        [Test]
        public void Should_render_conversion_error_message()
        {
            var comp = Context.Render<MudTextField<int>>(parameters => parameters
                .Add(p => p.ErrorId, "error-id")
                .Add(p => p.Text, "not a number")
                .Add(p => p.Converter, new DummyErrorConverter()));

            comp.Instance.ConversionErrorMessage.Should().NotBeNullOrEmpty();
            comp.Find("#error-id").InnerHtml.Should().Be(comp.Instance.ConversionErrorMessage);
            comp.Find("input").GetAttribute("aria-describedby").Should().Be("error-id");
            comp.Find("input").GetAttribute("aria-invalid").Should().Be("true");
        }

        [TestCase(Adornment.Start, false, false)]
        [TestCase(Adornment.Start, false, true)]
        [TestCase(Adornment.Start, true, false)]
        [TestCase(Adornment.Start, true, true)]
        [TestCase(Adornment.End, false, false)]
        [TestCase(Adornment.End, false, true)]
        [TestCase(Adornment.End, true, false)]
        [TestCase(Adornment.End, true, true)]
        public void Should_render_aria_label_for_adornment_if_provided(Adornment adornment, bool withMultipleLines, bool withMask)
        {
            var ariaLabel = "the aria label";
            var lines = withMultipleLines ? 5 : 1;
            var mask = withMask ? new PatternMask("0000") : null;
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Adornment, adornment)
                .Add(p => p.AdornmentIcon, Icons.Material.Filled.Accessibility)
                .Add(p => p.AdornmentAriaLabel, ariaLabel)
                .Add(p => p.Lines, lines)
                .Add(p => p.Mask, mask));

            comp.Find(".mud-input-adornment-icon").Attributes.GetNamedItem("aria-label")!.Value.Should().Be(ariaLabel);
        }

        /// <summary>
        /// Verifies that adornment tooltips are rendered for every text field input mode.
        /// </summary>
        [TestCase(Adornment.Start, false, false)]
        [TestCase(Adornment.Start, false, true)]
        [TestCase(Adornment.Start, true, false)]
        [TestCase(Adornment.Start, true, true)]
        [TestCase(Adornment.End, false, false)]
        [TestCase(Adornment.End, false, true)]
        [TestCase(Adornment.End, true, false)]
        [TestCase(Adornment.End, true, true)]
        public void Should_render_tooltip_for_adornment_if_provided(Adornment adornment, bool withMultipleLines, bool withMask)
        {
            const string tooltip = "the tooltip";
            const string ariaLabel = "the aria label";
            var lines = withMultipleLines ? 5 : 1;
            var mask = withMask ? new PatternMask("0000") : null;
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Adornment, adornment)
                .Add(p => p.AdornmentIcon, Icons.Material.Filled.Accessibility)
                .Add(p => p.AdornmentAriaLabel, ariaLabel)
                .Add(p => p.AdornmentTooltip, tooltip)
                .Add(p => p.Lines, lines)
                .Add(p => p.Mask, mask));

            comp.FindComponent<MudTooltip>().Instance.Text.Should().Be(tooltip);
            comp.Find(".mud-input-adornment [role=group]").GetAttribute("aria-label").Should().Be(ariaLabel);
            comp.Find(".mud-input-adornment-icon").GetAttribute("aria-hidden").Should().Be("true");
        }

        /// <summary>
        /// Tooltip adornments expose one keyboard target with a persistent description.
        /// </summary>
        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        [TestCase(false, true)]
        public async Task AdornmentTooltipProvidesAccessibleKeyboardTarget(bool clickable, bool disabled)
        {
            var clickCount = 0;
            var comp = Context.Render<MudTextField<string>>(parameters =>
            {
                parameters.Add(p => p.Adornment, Adornment.End)
                    .Add(p => p.AdornmentIcon, Icons.Material.Filled.Accessibility)
                    .Add(p => p.AdornmentTooltip, "Explanation")
                    .Add(p => p.AdornmentAriaLabel, "Details")
                    .Add(p => p.Disabled, disabled);
                if (clickable)
                    parameters.Add(p => p.OnAdornmentClick, _ => { clickCount++; });
            });

            var trigger = comp.Find(".mud-input-adornment [tabindex='0']");
            var id = trigger.GetAttribute("aria-describedby");
            id.Should().NotBeNullOrEmpty();
            comp.Find($"#{id}").TextContent.Should().Be("Explanation");
            comp.FindAll(".mud-input-adornment [tabindex='0']").Count.Should().Be(1);
            if (clickable && !disabled)
                trigger.TagName.Should().Be("BUTTON");
            else
                trigger.GetAttribute("role").Should().Be("group");
            comp.Find($"#{id}").HasAttribute("hidden").Should().BeTrue();
            if (disabled && clickable)
            {
                trigger.TagName.Should().Be("DIV");
                trigger.GetAttribute("aria-disabled").Should().Be("true");
                trigger.QuerySelectorAll("button").Should().BeEmpty();
                trigger.GetAttribute("aria-label").Should().Be("Details");
                await trigger.PointerUpAsync(new PointerEventArgs());
                clickCount.Should().Be(0);
            }
        }

        /// <summary>
        /// Only the tooltip group exposes the name of a passive or disabled icon.
        /// </summary>
        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void TooltipGroupOwnsIconAccessibleName(bool clickable, bool disabled)
        {
            var comp = Context.Render<MudTextField<string>>(parameters =>
            {
                parameters.Add(p => p.Adornment, Adornment.End)
                    .Add(p => p.AdornmentIcon, Icons.Material.Filled.Accessibility)
                    .Add(p => p.AdornmentTooltip, "Explanation")
                    .Add(p => p.AdornmentAriaLabel, "Details")
                    .Add(p => p.Disabled, disabled);
                if (clickable)
                    parameters.Add(p => p.OnAdornmentClick, _ => { });
            });

            var group = comp.Find(".mud-input-adornment [role=group]");
            group.GetAttribute("aria-label").Should().Be("Details");
            var icon = group.QuerySelector(".mud-input-adornment-icon")!;
            icon.GetAttribute("aria-hidden").Should().Be("true");
            icon.HasAttribute("aria-label").Should().BeFalse();
        }

        /// <summary>
        /// Without a tooltip the passive icon retains its accessible label.
        /// </summary>
        [Test]
        public void IconWithoutTooltipRetainsAccessibleName()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Adornment, Adornment.End)
                .Add(p => p.AdornmentIcon, Icons.Material.Filled.Accessibility)
                .Add(p => p.AdornmentAriaLabel, "Details"));

            var icon = comp.Find(".mud-input-adornment-icon");
            icon.GetAttribute("aria-label").Should().Be("Details");
            icon.GetAttribute("aria-hidden").Should().NotBe("true");
        }

        [Test]
        public void DisabledTooltipAdornment_IgnoresCustomColor()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Adornment, Adornment.End)
                .Add(p => p.AdornmentIcon, Icons.Material.Filled.Accessibility)
                .Add(p => p.AdornmentTooltip, "Explanation")
                .Add(p => p.AdornmentColor, Color.Error)
                .Add(p => p.Disabled, true)
                .Add(p => p.OnAdornmentClick, _ => { }));

            comp.Find(".mud-input-adornment-icon").ClassList.Should().NotContain("mud-error-text");
        }

        /// <summary>
        /// An adornment tooltip supplies a fallback accessible name and is omitted when no adornment content exists.
        /// </summary>
        [Test]
        public void AdornmentTooltipProvidesFallbackNameWithoutEmptyTrigger()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Adornment, Adornment.End)
                .Add(p => p.AdornmentIcon, Icons.Material.Filled.Accessibility)
                .Add(p => p.AdornmentTooltip, "More information"));

            var trigger = comp.Find(".mud-input-adornment [tabindex='0']");
            trigger.GetAttribute("aria-label").Should().Be("More information");
            trigger.HasAttribute("aria-describedby").Should().BeFalse();

            foreach (var clickable in new[] { false, true })
            {
                var fallback = Context.Render<MudTextField<string>>(parameters =>
                {
                    parameters.Add(p => p.Adornment, Adornment.End)
                        .Add(p => p.AdornmentIcon, Icons.Material.Filled.Accessibility)
                        .Add(p => p.AdornmentTooltip, "More information");
                    if (clickable)
                        parameters.Add(p => p.OnAdornmentClick, _ => { });
                });

                var fallbackTrigger = fallback.Find(".mud-input-adornment [tabindex='0']");
                fallbackTrigger.GetAttribute("aria-label").Should().Be("More information");
                fallbackTrigger.HasAttribute("aria-describedby").Should().BeFalse();
                fallback.FindAll(".mud-input-adornment .mud-sr-only").Should().BeEmpty();
                if (clickable)
                    fallbackTrigger.TagName.Should().Be("BUTTON");
                else
                    fallbackTrigger.GetAttribute("role").Should().Be("group");
            }

            var empty = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Adornment, Adornment.End)
                .Add(p => p.AdornmentTooltip, "No content"));
            empty.FindComponents<MudTooltip>().Should().BeEmpty();
            empty.FindAll(".mud-input-adornment [tabindex='0']").Should().BeEmpty();
        }

        /// <summary>
        /// Text adornment labels take precedence when determining the tooltip description.
        /// </summary>
        [TestCase("Price in dollars", true)]
        [TestCase("Currency", false)]
        [TestCase("$", true)]
        public void TextAdornmentTooltipUsesSuppliedAccessibleName(string tooltip, bool described)
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Adornment, Adornment.End)
                .Add(p => p.AdornmentText, "$")
                .Add(p => p.AdornmentAriaLabel, "Currency")
                .Add(p => p.AdornmentTooltip, tooltip));

            var trigger = comp.Find(".mud-input-adornment [tabindex='0']");
            trigger.GetAttribute("aria-label").Should().Be("Currency");
            trigger.HasAttribute("aria-describedby").Should().Be(described);
            if (described)
            {
                var description = comp.Find($"#{trigger.GetAttribute("aria-describedby")}");
                description.TextContent.Should().Be(tooltip);
                description.HasAttribute("hidden").Should().BeTrue();
            }
            else
                comp.FindAll(".mud-input-adornment .mud-sr-only").Should().BeEmpty();
        }

        /// <summary>
        /// Passive text provides the name while the distinct tooltip provides the description.
        /// </summary>
        [Test]
        public void TextAdornmentTooltipNamesPassiveGroupFromText()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Adornment, Adornment.End)
                .Add(p => p.AdornmentText, "$")
                .Add(p => p.AdornmentTooltip, "Price in dollars"));
            var trigger = comp.Find(".mud-input-adornment [tabindex='0']");
            trigger.GetAttribute("role").Should().Be("group");
            trigger.GetAttribute("aria-label").Should().Be("$");
            var descriptionId = trigger.GetAttribute("aria-describedby");
            descriptionId.Should().NotBeNullOrWhiteSpace();
            var description = comp.Find($"#{descriptionId}");
            description.TextContent.Should().Be("Price in dollars");
            description.HasAttribute("hidden").Should().BeTrue();
        }

        /// <summary>
        /// Verifies that an unset adornment tooltip preserves the existing adornment markup.
        /// </summary>
        [Test]
        public void Should_not_render_tooltip_for_adornment_if_not_provided()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Adornment, Adornment.End)
                .Add(p => p.AdornmentIcon, Icons.Material.Filled.Accessibility));

            comp.FindComponents<MudTooltip>().Should().BeEmpty();
        }

        /// <summary>
        /// Verifies that a text field with various configurations renders the expected <c>aria-describedby</c> attribute.
        /// </summary>
        // no helpers, validates error id is present when error is present
        [TestCase(false, false, false, false)]
        [TestCase(false, false, false, true)]
        [TestCase(false, false, true, false)]
        [TestCase(false, false, true, true)]
        // with helper text, helper element should only be present when there is no error
        [TestCase(false, true, false, false)]
        [TestCase(false, true, false, true)]
        [TestCase(false, true, true, false)]
        [TestCase(false, true, true, true)]
        // with user helper id, helper id should always be present
        [TestCase(true, false, false, false)]
        [TestCase(true, false, false, true)]
        [TestCase(true, false, true, false)]
        [TestCase(true, false, true, true)]
        // with user helper id and helper text, should always favour user helper id
        [TestCase(true, true, false, false)]
        [TestCase(true, true, false, true)]
        [TestCase(true, true, true, false)]
        [TestCase(true, true, true, true)]
        public async Task Should_pass_various_aria_describedby_tests(
            bool withUserHelperId,
            bool withHelperText,
            bool withMultipleLines,
            bool withMask)
        {
            var inputId = "input-id";
            var helperId = withUserHelperId ? "user-helper-id" : null;
            var helperText = withHelperText ? "helper text" : null;
            var lines = withMultipleLines ? 5 : 1;
            var mask = withMask ? new PatternMask("0000") : null;
            var errorId = "error-id";
            var errorText = "error text";
            var inputSelector = withMultipleLines ? "textarea" : "input";
            var firstExpectedAriaDescribedBy = withUserHelperId
                ? helperId
                : withHelperText
                    ? $"{inputId}-helper-text"
                    : null;

            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.InputId, inputId)
                .Add(p => p.HelperId, helperId)
                .Add(p => p.HelperText, helperText)
                .Add(p => p.Error, false)
                .Add(p => p.ErrorId, errorId)
                .Add(p => p.ErrorText, errorText)
                .Add(p => p.Lines, lines)
                .Add(p => p.Mask, mask));

            // verify helper text is rendered
            if (withUserHelperId is false && withHelperText)
            {
                var action = () => comp.Find($"#{inputId}-helper-text");
                action.Should().NotThrow();
            }

            if (firstExpectedAriaDescribedBy is null)
            {
                comp.Find(inputSelector).HasAttribute("aria-describedby").Should().BeFalse();
            }
            else
            {
                comp.Find(inputSelector).GetAttribute("aria-describedby").Should().Be(firstExpectedAriaDescribedBy);
            }

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.Error, true));
            var secondExpectedAriaDescribedBy = withUserHelperId ? $"{errorId} {helperId}" : errorId;

            // verify error text is rendered
            var errorAction = () => comp.Find($"#{errorId}");
            errorAction.Should().NotThrow();

            comp.Find(inputSelector).GetAttribute("aria-describedby").Should().Be(secondExpectedAriaDescribedBy);
        }

        [Test]
        public async Task ReadOnlyShouldNotHaveClearButton()
        {
            var comp = Context.Render<MudTextField<string>>(p => p
                .Add(x => x.Text, "some value")
                .Add(x => x.Clearable, true)
                .Add(x => x.ReadOnly, false));

            comp.FindAll(".mud-input-clear-button").Count.Should().Be(1);

            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.ReadOnly, true)); //no clear button when readonly
            comp.FindAll(".mud-input-clear-button").Count.Should().Be(0);
        }

        [Test]
        public void OutlineLegendRender()
        {
            var comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Variant, Variant.Outlined)
                .Add(p => p.Label, "Test Label"));
            var elem = comp.Find("legend");
            elem.InnerHtml.Should().Be("Test Label");

            comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Variant, Variant.Outlined)
                .Add(p => p.Label, ""));
            Assert.Throws<ElementNotFoundException>(() =>
            {
                elem = comp.Find("legend");
            });

            comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Variant, Variant.Outlined)
                .Add(p => p.Mask, new PatternMask("0000"))
                .Add(p => p.Label, "test"));
            elem = comp.Find("legend");
            elem.InnerHtml.Should().Be("test");

            comp = Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.Variant, Variant.Outlined)
                .Add(p => p.Mask, new PatternMask("0000"))
                .Add(p => p.Label, ""));
            Assert.Throws<ElementNotFoundException>(() =>
            {
                elem = comp.Find("legend");
            });
        }

        [Test]
        public async Task GetCurrentCaretPositionAsyncCallsJsCorrectly()
        {
            var jsRuntimeMock = new Mock<IJSRuntime>();
            jsRuntimeMock.Setup(x => x.InvokeAsync<int>("mudInput.getCaretPosition", It.IsAny<object[]>())).ReturnsAsync(5);
            Context.Services.AddSingleton(jsRuntimeMock.Object);

            var textField = Context.Render<MudTextField<string>>().Instance;
            await textField.GetCurrentCaretPositionAsync();

            jsRuntimeMock.Verify(x => x.InvokeAsync<int>("mudInput.getCaretPosition", It.IsAny<object[]>()), Times.Exactly(1));
        }

        [Test]
        public async Task InsertTextAsyncCallsJsCorrectly()
        {
            var jsRuntimeMock = new Mock<IJSRuntime>();
            jsRuntimeMock.Setup(x => x.InvokeAsync<IJSVoidResult>("mudInput.insertAtPosition", It.IsAny<object[]>()));
            Context.Services.AddSingleton(jsRuntimeMock.Object);

            var textField = Context.Render<MudTextField<string>>().Instance;
            await textField.InsertTextAsync("test", 3);
            jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudInput.insertAtPosition", It.IsAny<object[]>()), Times.Exactly(1));
        }

        [Test]
        public async Task InsertTextAtCurrentCaretPositionAsyncCallsJsCorrectly()
        {
            var jsRuntimeMock = new Mock<IJSRuntime>();
            jsRuntimeMock.Setup(x => x.InvokeAsync<IJSVoidResult>("mudInput.insertAtCurrentCaretPosition", It.IsAny<object[]>()));
            Context.Services.AddSingleton(jsRuntimeMock.Object);

            var textField = Context.Render<MudTextField<string>>().Instance;
            await textField.InsertTextAtCurrentCaretPositionAsync("test");
            jsRuntimeMock.Verify(x => x.InvokeAsync<IJSVoidResult>("mudInput.insertAtCurrentCaretPosition", It.IsAny<object[]>()), Times.Exactly(1));
        }

        [TestCase(2, InputSizing.Fixed)]
        [TestCase(1, InputSizing.Auto)]
        [TestCase(2, InputSizing.Auto)]
        public async Task TextFieldWithTextArea_Should_TriggerUserDefinedPasteEventAsync(int lines, InputSizing sizing)
        {
            var pasteEventCalled = false;
            var onPasteHandler = EventCallback.Factory.Create<ClipboardEventArgs>(this, _ =>
            {
                pasteEventCalled = true;
            });

            var comp = Context.Render<MudTextField<string>>(parameters
                => parameters
                    .Add(p => p.Lines, lines)
                    .Add(p => p.Sizing, sizing)
                    .Add(p => p.UserAttributes!, new Dictionary<string, object> { { "onpaste", onPasteHandler } }));

            var textarea = comp.Find("textarea");
            await textarea.TriggerEventAsync("onpaste", new ClipboardEventArgs());
            pasteEventCalled.Should().BeTrue();
        }

        /// <summary>
        /// A field with <see cref="MudBaseInput{T}.AutoFocus"/> must focus without scrolling (#13427).
        /// Inside a popover the input is still at its initial off-screen position when it first focuses,
        /// so a scrolling focus would jump the window to the top.
        /// </summary>
        [Test]
        public void AutoFocus_ShouldFocusWithoutScrolling()
        {
            Context.Render<MudTextField<string>>(parameters => parameters
                .Add(p => p.AutoFocus, true));

            var focusInvocation = Context.JSInterop.Invocations["Blazor._internal.domWrapper.focus"].Single();
            var preventScroll = focusInvocation.Arguments.OfType<bool>().Single();
            preventScroll.Should().BeTrue();
        }

        /// <summary>
        /// Calling <see cref="MudTextField{T}.FocusAsync()"/> explicitly keeps the default scrolling behavior.
        /// </summary>
        [Test]
        public async Task FocusAsync_ShouldFocusWithScrolling()
        {
            var comp = Context.Render<MudTextField<string>>();

            await comp.InvokeAsync(async () => await comp.Instance.FocusAsync());

            var focusInvocation = Context.JSInterop.Invocations["Blazor._internal.domWrapper.focus"].Single();
            var preventScroll = focusInvocation.Arguments.OfType<bool>().Single();
            preventScroll.Should().BeFalse();
        }

        /// <summary>
        /// #13282: a parent that replaces a committed value with the same value it stored last time still resets the displayed text.
        /// </summary>
        [Test]
        [TestCase(false)]
        [TestCase(true)]
        public async Task ParentCoercesSameValueTwice_ShowsCoercedValueEachTime(bool immediate)
        {
            var comp = Context.Render<TextFieldCoercedValueTest>(p => p.Add(x => x.Immediate, immediate));
            var field = comp.FindComponent<MudTextField<string>>().Instance;

            await EnterAsync("test123");
            comp.Find("input").GetAttribute("value").Should().Be("Incorrect?");

            await EnterAsync("other1");

            comp.Find("input").GetAttribute("value").Should().Be("Incorrect?");
            field.GetState(x => x.Text).Should().Be("Incorrect?");
            field.GetState(x => x.Value).Should().Be("Incorrect?");

            Task EnterAsync(string text) => immediate
                ? comp.Find("input").InputAsync(new ChangeEventArgs { Value = text })
                : comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = text });
        }

        /// <summary>
        /// #13282: after a parent has coerced a value, an async parent that has not stored the next value yet keeps the typed text, and the stored value is shown once it completes.
        /// </summary>
        [Test]
        public async Task ParentCoercedBeforeAndStoresAsync_KeepsTypedTextWhilePending()
        {
            var comp = Context.Render<TextFieldCoercedValueTest>();
            await comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "a1" });
            comp.Find("input").GetAttribute("value").Should().Be("Incorrect?");

            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            comp.Instance.Gate = gate;
            var change = comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "hello" });

            comp.Find("input").GetAttribute("value").Should().Be("hello");

            gate.SetResult();
            await change;

            comp.Find("input").GetAttribute("value").Should().Be("hello");
        }

        /// <summary>
        /// #13282: accepting a value in between does not stop later corrections from showing.
        /// </summary>
        [Test]
        [TestCase(false)]
        [TestCase(true)]
        public async Task ParentAlternatesBetweenAcceptingAndCoercing_ShowsParentValueEachTime(bool immediate)
        {
            var comp = Context.Render<TextFieldCoercedValueTest>(p => p.Add(x => x.Immediate, immediate));
            var field = comp.FindComponent<MudTextField<string>>().Instance;

            foreach (var (typed, shown) in new[] { ("a1", "Incorrect?"), ("hello", "hello"), ("b1", "Incorrect?"), ("c1", "Incorrect?"), ("world", "world"), ("d1", "Incorrect?") })
            {
                if (immediate)
                {
                    await comp.Find("input").InputAsync(new ChangeEventArgs { Value = typed });
                }
                else
                {
                    await comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = typed });
                }

                comp.Find("input").GetAttribute("value").Should().Be(shown, "typed {0}", typed);
                field.GetState(x => x.Value).Should().Be(shown, "typed {0}", typed);
            }
        }

        /// <summary>
        /// #13282: when async calls overlap, the input ends on the value the parent stored last, whichever call completes first.
        /// </summary>
        [Test]
        [TestCase(false, "hi")]
        [TestCase(true, "h")]
        public async Task ParentCoercedBeforeAndCallsOverlap_EndsOnTheValueTheParentStoredLast(bool newerCompletesFirst, string expected)
        {
            var comp = Context.Render<TextFieldCoercedValueTest>(p => p.Add(x => x.Immediate, true));
            var field = comp.FindComponent<MudTextField<string>>().Instance;
            await comp.Find("input").InputAsync(new ChangeEventArgs { Value = "a1" });

            var older = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            comp.Instance.Gate = older;
            var olderChange = comp.Find("input").InputAsync(new ChangeEventArgs { Value = "h" });

            var newer = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            comp.Instance.Gate = newer;
            var newerChange = comp.Find("input").InputAsync(new ChangeEventArgs { Value = "hi" });

            comp.Find("input").GetAttribute("value").Should().Be("hi");

            var order = newerCompletesFirst
                ? new[] { (newer, newerChange), (older, olderChange) }
                : new[] { (older, olderChange), (newer, newerChange) };
            foreach (var (gate, change) in order)
            {
                gate.SetResult();
                await change;
            }

            comp.Find("input").GetAttribute("value").Should().Be(expected);
            field.GetState(x => x.Value).Should().Be(expected);
        }

        /// <summary>
        /// #13282: a debounced commit is corrected too, although it does not come from a DOM event.
        /// </summary>
        [Test]
        public async Task ParentCoercesDebouncedValueTwice_ShowsCoercedValueEachTime()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            var comp = Context.Render<TextFieldCoercedValueTest>(p => p.Add(x => x.DebounceInterval, 100));
            var field = comp.FindComponent<MudTextField<string>>().Instance;

            foreach (var typed in new[] { "test123", "other1" })
            {
                await comp.Find("input").InputAsync(new ChangeEventArgs { Value = typed });
                timeProvider.Advance(TimeSpan.FromMilliseconds(100));

                await comp.WaitForAssertionAsync(() => comp.Find("input").GetAttribute("value").Should().Be("Incorrect?"));
                field.GetState(x => x.Value).Should().Be("Incorrect?");
            }
        }

        /// <summary>
        /// #13282 and #14574: a conversion error after a correction keeps the unparsable text and the error.
        /// </summary>
        [Test]
        public async Task ParentCoercedBefore_ConversionErrorKeepsTypedText()
        {
            var comp = Context.Render<TextFieldCoercedNumberTest>();
            var field = comp.FindComponent<MudTextField<int>>().Instance;

            await comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "200" });
            await comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "300" });
            comp.Find("input").GetAttribute("value").Should().Be("100");

            await comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "abc" });

            comp.Find("input").GetAttribute("value").Should().Be("abc");
            field.ConversionError.Should().BeTrue();
        }
    }
}
