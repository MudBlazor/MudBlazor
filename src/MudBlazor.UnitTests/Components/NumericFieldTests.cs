// Copyright (c) MudBlazor 2022
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Globalization;
using System.Numerics;
using AngleSharp.Dom;
using AwesomeAssertions;
using Bunit;
using FluentValidation;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.HtmlRendering;
using Microsoft.Extensions.Logging.Abstractions;
using MudBlazor.Extensions;
using MudBlazor.UnitTests.Dummy;
using MudBlazor.UnitTests.TestComponents.NumericField;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components
{
    [TestFixture]
    public class NumericFieldTests : BunitTest
    {
        /// <summary>
        /// The counter tracks the displayed number as the field is populated and cleared.
        /// </summary>
        [TestCase(0, "3", "0")]
        [TestCase(8, "3 / 8", "0 / 8")]
        public async Task NumericCounter_FollowsDisplayedValue(int limit, string filled, string empty)
        {
            var comp = Context.Render<MudNumericField<int?>>(p => p.Add(x => x.Counter, limit));
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Value, 123));
            comp.FindComponent<MudInputControl>().Instance.CounterText.Should().Be(filled);
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Value, null));
            comp.FindComponent<MudInputControl>().Instance.CounterText.Should().Be(empty);
        }

        // TestCaseSource does not know about "Nullable<T>" so having values as Nullable<T> does not make sense here
        static object[] TypeCases =
        {
            new object[] { (byte)5 },
            new object[] { (sbyte)5 },
            new object[] { (short)5 },
            new object[] { (ushort)5 },
            new object[] { (int)5 },
            new object[] { (uint)5 },
            new object[] { (long)5 },
            new object[] { (ulong)5 },
            new object[] { (float)5 },
            new object[] { (double)5 },
            new object[] { (decimal)5 }
        };

        // Numeric types outside the built-in list above, which only expose their bounds and step through IMinMaxValue<T> and INumberBase<T>.
        static object[] GenericMathTypeCases =
        {
            new object[] { (Int128)5 },
            new object[] { (UInt128)5 },
            new object[] { (Half)5 },
            new object[] { (nint)5 },
            new object[] { (nuint)5 }
        };

        /// <summary>
        /// Min, Max and Step default to the IMinMaxValue and INumberBase values of the numeric type (#14086).
        /// </summary>
        [TestCaseSource(nameof(TypeCases))]
        [TestCaseSource(nameof(GenericMathTypeCases))]
        public void NumericField_DefaultsMinMaxStep_FromGenericMath<T>(T value) where T : struct, IMinMaxValue<T>, INumberBase<T>
        {
            var comp = Context.Render<MudNumericField<T>>();
            comp.Instance.Min.Should().Be(T.MinValue);
            comp.Instance.Max.Should().Be(T.MaxValue);
            comp.Instance.Step.Should().Be(T.One);

            var nullableComp = Context.Render<MudNumericField<T?>>();
            nullableComp.Instance.Min.Should().Be(T.MinValue);
            nullableComp.Instance.Max.Should().Be(T.MaxValue);
            nullableComp.Instance.Step.Should().Be(T.One);
        }

        /// <summary>
        /// A typed value of a numeric type outside the built-in list is kept instead of clamping to default bounds of zero (#14086).
        /// </summary>
        [TestCaseSource(nameof(GenericMathTypeCases))]
        public async Task NumericField_GenericMathType_ShouldKeepTypedValue<T>(T value) where T : struct, INumberBase<T>
        {
            var comp = Context.Render<MudNumericField<T>>();
            await comp.Find("input").ChangeAsync("5");
            comp.Instance.ReadValue.Should().Be(value);
        }

        /// <summary>
        /// Floating-point types default to the decimal input mode, integer types to the numeric input mode.
        /// </summary>
        [Test]
        public void NumericField_DefaultInputMode_DependsOnFloatingPoint()
        {
            Context.Render<MudNumericField<int>>().Instance.InputMode.Should().Be(InputMode.numeric);
            Context.Render<MudNumericField<Int128?>>().Instance.InputMode.Should().Be(InputMode.numeric);
            Context.Render<MudNumericField<double>>().Instance.InputMode.Should().Be(InputMode.@decimal);
            Context.Render<MudNumericField<decimal?>>().Instance.InputMode.Should().Be(InputMode.@decimal);
            Context.Render<MudNumericField<Half>>().Instance.InputMode.Should().Be(InputMode.@decimal);
        }

        /// <summary>
        /// Numeric Field id should propagate to label for attribute
        /// </summary>
        [Test]
        public void NumericFieldLabelFor()
        {
            var comp = Context.Render<NumericFieldTest>();
            var label = comp.FindAll(".mud-input-label");
            label[0].Attributes.GetNamedItem("for")?.Value.Should().Be("numericFieldLabelTest");
        }

        /// <summary>
        /// Initial Text for double should be 0, with F1 format it should be 0.0
        /// </summary>
        [Test]
        public async Task NumericFieldTest1()
        {
            var comp = Context.Render<MudNumericField<double>>();
            // print the generated html
            // select elements needed for the test
            var numericField = comp.Instance;
            numericField.ReadValue.Should().Be(0.0);
            numericField.ReadText.Should().Be("0");
            //
            0.0.ToString("F1", CultureInfo.InvariantCulture).Should().Be("0.0");
            //
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Format, "F1")
                .Add(x => x.Culture, CultureInfo.InvariantCulture));

            numericField.ReadValue.Should().Be(0.0);
            numericField.ReadText.Should().Be("0.0");
            comp.FindAll("div.mud-input-error").Count.Should().Be(0);
        }

        /// <summary>
        /// Initial Text for double? should be null
        /// </summary>
        [Test]
        public void NumericFieldTest2()
        {
            var comp = Context.Render<MudNumericField<double?>>();
            // print the generated html
            // select elements needed for the test
            var numericField = comp.Instance;
            numericField.ReadValue.Should().Be(null);
            numericField.ReadText.Should().BeNullOrEmpty();
            comp.FindAll("div.mud-input-error").Count.Should().Be(0);
        }

        /// <summary>
        /// Setting the value to null should not cause a validation error
        /// </summary>
        [TestCaseSource(nameof(TypeCases))]
        public async Task NumericField_WithNullableTypes_ShouldAllowNulls<T>(T value) where T : struct
        {
            var comp = Context.Render<MudNumericField<T?>>(parameters => parameters.Add(x => x.Value, value));
            // print the generated html
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Value, null));
            await comp.Find("input").BlurAsync();
            comp.FindAll("div.mud-input-error").Count.Should().Be(0);
            await comp.Find("input").ChangeAsync("");
            await comp.Find("input").BlurAsync();
            comp.FindAll("div.mud-input-error").Count.Should().Be(0);
        }

        /// <summary>
        /// If Debounce Interval is null or 0, Value should change immediately
        /// </summary>
        [Test]
        public async Task WithNoDebounceIntervalValueShouldChangeImmediately()
        {
            //no interval passed, so, by default is 0
            // We pass the Immediate parameter set to true, in order to bind to oninput
            var comp = Context.Render<MudNumericField<int?>>(parameters => parameters
                .Add(x => x.Immediate, true));
            var numericField = comp.Instance;
            var input = comp.Find("input");
            //Act
            await input.InputAsync(new ChangeEventArgs() { Value = "100" });
            //Assert
            //input value has changed, DebounceInterval is 0, so Value should change in NumericField immediately
            numericField.ReadValue.Should().Be(100);
            numericField.ReadText.Should().Be("100");
        }

        /// <summary>
        /// Value should not change immediately. Should respect the Debounce Interval
        /// </summary>
        [Test]
        public async Task ShouldRespectDebounceIntervalPropertyInNumericField()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            var comp = Context.Render<MudNumericField<int?>>(parameters => parameters
                .Add(x => x.DebounceInterval, 200d));
            var numericField = comp.Instance;
            var input = comp.Find("input");
            //Act
            // The debounce timer is created after the input event returns, so wait for it before advancing the fake clock.
            var timers = timeProvider.TimersCreated;
            await input.InputAsync(new ChangeEventArgs() { Value = "100" });
            await timeProvider.WaitForTimerAsync(timers);
            //Assert
            //if DebounceInterval is set, Immediate should be true by default
            numericField.EffectiveImmediate.Should().BeTrue();
            //input value has changed, but elapsed time is 0, so Value should not change in NumericField
            numericField.ReadValue.Should().BeNull();
            numericField.ReadText.Should().Be("100");
            //DebounceInterval is 200 ms, so at 100 ms Value should not change in NumericField
            timeProvider.Advance(TimeSpan.FromMilliseconds(100));
            numericField.ReadValue.Should().BeNull();
            numericField.ReadText.Should().Be("100");
            //More than 200 ms had elapsed, so Value should be updated
            timeProvider.Advance(TimeSpan.FromMilliseconds(100));
            await comp.WaitForAssertionAsync(() => numericField.ReadValue.Should().Be(100));
            numericField.ReadText.Should().Be("100");
        }

        /// <summary>
        /// Label and placeholder should not overlap.
        /// When placeholder is set, label should shrink
        /// </summary>
        [Test]
        public async Task LabelShouldShrinkWhenPlaceholderIsSet()
        {
            //Arrange
            //with no placeholder, label is not shrunk
            var comp = Context.Render<MudNumericField<int?>>(parameters => parameters
                .Add(x => x.Label, "label"));
            comp.Markup.Should().NotContain("shrink");
            //with placeholder label is shrunk
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Placeholder, "placeholder"));
            comp.Markup.Should().Contain("shrink");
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
        /// FluentValidation rules can be used for validating a NumericFields
        /// </summary>
        [Test]
        public async Task NumericFieldFluentValidationTest1()
        {
            var validator = new FluentValueValidator<string>(x => x.Cascade(CascadeMode.Stop)
                .NotEmpty()
                .Length(1, 100));
            var comp = Context.Render<MudNumericField<decimal>>(parameters => parameters
                .Add(x => x.Validation, validator.Validation)
                .Add(x => x.Max, 100M));
            var numericField = comp.Instance;
            // first try a valid value
            await comp.Find("input").ChangeAsync(99);
            numericField.GetState(x => x.Error).Should().BeFalse(because: "The value is < 100");
            numericField.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            // now try something that's outside of range
            await comp.Find("input").ChangeAsync("100.1");
            numericField.GetState(x => x.Error).Should().BeFalse(because: "The value should be set to Max (100)");
            numericField.ReadValue.Should().Be(100M);
            numericField.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
        }

        /// <summary>
        /// Validate handling of decimal support & precision kept
        /// </summary>
        [Test]
        public async Task NumericField_HandleDecimalPrecisionAndValues()
        {
            var comp = Context.Render<MudNumericField<decimal>>();
            var numericField = comp.Instance;

            // first try set max decimal value
            await comp.Find("input").ChangeAsync(decimal.MaxValue);
            numericField.ReadValue.Should().Be(decimal.MaxValue);
            numericField.GetState(x => x.ErrorText).Should().BeNullOrEmpty();

            // next try set minimum decimal value
            await comp.Find("input").ChangeAsync(decimal.MinValue);
            numericField.ReadValue.Should().Be(decimal.MinValue);
            numericField.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
        }

        // Regression test for #6762: 0 + 0.1 * 3 used to display "0.30000000000000004".
        [Test]
        public async Task NumericField_Double_FractionalStep_ShouldNotIntroducePrecisionError()
        {
            var comp = Context.Render<MudNumericField<double>>(parameters => parameters
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.Value, 0.0)
                .Add(x => x.Step, 0.1));
            var numericField = comp.Instance;

            await comp.InvokeAsync(() => numericField.Increment());
            await comp.InvokeAsync(() => numericField.Increment());
            await comp.InvokeAsync(() => numericField.Increment());

            numericField.ReadValue.Should().Be(0.3);
            comp.Find("input").GetAttribute("value").Should().Be("0.3");

            // decrement back across 0.0 must land exactly on zero, not 1.38e-16.
            await comp.InvokeAsync(() => numericField.Decrement());
            await comp.InvokeAsync(() => numericField.Decrement());
            await comp.InvokeAsync(() => numericField.Decrement());

            numericField.ReadValue.Should().Be(0.0);
            comp.Find("input").GetAttribute("value").Should().Be("0");
        }

        // Regression test for #6762: same as the double case but for float.
        // Steps deep enough (0.01 x 16) to expose float noise: converting via the widened double renders
        // "0.16000001" here, so the decimal conversion must come from the float's own 7-digit value.
        [Test]
        public async Task NumericField_Float_FractionalStep_ShouldNotIntroducePrecisionError()
        {
            var comp = Context.Render<MudNumericField<float>>(parameters => parameters
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.Value, 0f)
                .Add(x => x.Step, 0.01f));
            var numericField = comp.Instance;

            for (var i = 0; i < 16; i++)
                await comp.InvokeAsync(() => numericField.Increment());

            numericField.ReadValue.Should().Be(0.16f);
            comp.Find("input").GetAttribute("value").Should().Be("0.16");
        }

        /// <summary>
        /// Fractional double steps reaching zero should produce positive zero from either direction.
        /// </summary>
        [TestCase(-0.2, true, TestName = "NumericField_Double_IncrementFromNegativeFraction_ZeroHasPositiveSign")]
        [TestCase(0.2, false, TestName = "NumericField_Double_DecrementFromPositiveFraction_ZeroHasPositiveSign")]
        public async Task NumericField_Double_FractionalStep_ZeroHasPositiveSign(double value, bool increment)
        {
            var changedValueBits = BitConverter.DoubleToInt64Bits(value);
            var comp = Context.Render<MudNumericField<double>>(parameters => parameters
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.Value, value)
                .Add(x => x.Step, 0.1)
                .Add(x => x.ValueChanged, changedValue => changedValueBits = BitConverter.DoubleToInt64Bits(changedValue)));
            var numericField = comp.Instance;

            for (var i = 0; i < 2; i++)
            {
                if (increment)
                    await comp.InvokeAsync(() => numericField.Increment());
                else
                    await comp.InvokeAsync(() => numericField.Decrement());
            }

            BitConverter.DoubleToInt64Bits(numericField.ReadValue).Should().Be(0L);
            changedValueBits.Should().Be(0L);
            comp.Find("input").GetAttribute("value").Should().Be("0");
        }

        /// <summary>
        /// Fractional float steps reaching zero should produce positive zero from either direction.
        /// </summary>
        [TestCase(-0.2f, true, TestName = "NumericField_Float_IncrementFromNegativeFraction_ZeroHasPositiveSign")]
        [TestCase(0.2f, false, TestName = "NumericField_Float_DecrementFromPositiveFraction_ZeroHasPositiveSign")]
        public async Task NumericField_Float_FractionalStep_ZeroHasPositiveSign(float value, bool increment)
        {
            var changedValueBits = BitConverter.SingleToInt32Bits(value);
            var comp = Context.Render<MudNumericField<float>>(parameters => parameters
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.Value, value)
                .Add(x => x.Step, 0.1f)
                .Add(x => x.ValueChanged, changedValue => changedValueBits = BitConverter.SingleToInt32Bits(changedValue)));
            var numericField = comp.Instance;

            for (var i = 0; i < 2; i++)
            {
                if (increment)
                    await comp.InvokeAsync(() => numericField.Increment());
                else
                    await comp.InvokeAsync(() => numericField.Decrement());
            }

            BitConverter.SingleToInt32Bits(numericField.ReadValue).Should().Be(0);
            changedValueBits.Should().Be(0);
            comp.Find("input").GetAttribute("value").Should().Be("0");
        }

        // Values beyond decimal range must fall back to double arithmetic instead of overflowing.
        [Test]
        public async Task NumericField_Double_BeyondDecimalRange_ShouldStillStep()
        {
            var comp = Context.Render<MudNumericField<double>>(parameters => parameters
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.Value, 1e300)
                .Add(x => x.Step, 1e300));
            var numericField = comp.Instance;

            await comp.InvokeAsync(() => numericField.Increment());

            numericField.ReadValue.Should().Be(2e300);
        }

        // A value with more significant digits than the decimal conversion keeps must step in double arithmetic.
        // The lossy round trip used to land below the original value and trip the overflow clamp, jumping to double.MaxValue.
        [Test]
        public async Task NumericField_Double_PrecisionBeyondDecimal_ShouldUseDoubleArithmetic()
        {
            var comp = Context.Render<MudNumericField<double>>(parameters => parameters
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.Value, Math.PI)
                .Add(x => x.Step, 5e-16));
            var numericField = comp.Instance;

            await comp.InvokeAsync(() => numericField.Increment());

            numericField.ReadValue.Should().Be(Math.PI + 5e-16);
        }

        // Stepping by zero must be a no-op regardless of the value's precision.
        [Test]
        public async Task NumericField_Double_ZeroStep_ShouldNotChangeValue()
        {
            var comp = Context.Render<MudNumericField<double>>(parameters => parameters
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.Value, Math.PI)
                .Add(x => x.Step, 0.0));
            var numericField = comp.Instance;

            await comp.InvokeAsync(() => numericField.Increment());

            numericField.ReadValue.Should().Be(Math.PI);
        }

        // A sum that exceeds decimal's range while both operands fit must fall back to double arithmetic instead of clamping.
        [Test]
        public async Task NumericField_Double_SumBeyondDecimalRange_ShouldStillStep()
        {
            var comp = Context.Render<MudNumericField<double>>(parameters => parameters
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.Value, 7e28)
                .Add(x => x.Step, 7e28));
            var numericField = comp.Instance;

            await comp.InvokeAsync(() => numericField.Increment());

            numericField.ReadValue.Should().Be(7e28 + 7e28);
        }

        // The doubles nearest decimal.MinValue/MaxValue pass a lenient range check but overflow when converted; they must not clamp or flip sign.
        [Test]
        public async Task NumericField_Double_NearDecimalBoundary_ShouldNotClamp()
        {
            var boundary = (double)decimal.MinValue;
            var comp = Context.Render<MudNumericField<double>>(parameters => parameters
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.Value, boundary)
                .Add(x => x.Step, 0.0));
            var numericField = comp.Instance;

            await comp.InvokeAsync(() => numericField.Increment());

            numericField.ReadValue.Should().Be(boundary);
        }

        // Steps smaller than decimal's epsilon must not collapse to zero, and values that small must not corrupt when stepped.
        [Test]
        public async Task NumericField_Double_StepBelowDecimalEpsilon_ShouldStillStep()
        {
            var comp = Context.Render<MudNumericField<double>>(parameters => parameters
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.Value, 0.0)
                .Add(x => x.Step, 1e-30));
            var numericField = comp.Instance;

            await comp.InvokeAsync(() => numericField.Increment());
            numericField.ReadValue.Should().Be(1e-30);

            await comp.InvokeAsync(() => numericField.Increment());
            numericField.ReadValue.Should().Be(1e-30 + 1e-30);
        }

        // Float variant of the sub-epsilon step: 1e-30f is a valid float but converts to 0m.
        [Test]
        public async Task NumericField_Float_StepBelowDecimalEpsilon_ShouldStillStep()
        {
            var comp = Context.Render<MudNumericField<float>>(parameters => parameters
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.Value, 0f)
                .Add(x => x.Step, 1e-30f));
            var numericField = comp.Instance;

            await comp.InvokeAsync(() => numericField.Increment());

            numericField.ReadValue.Should().Be(1e-30f);
        }

        /// <summary>
        /// An unstable converter should not cause an infinite update loop. This test must complete in under 1 sec!
        /// </summary>
        [Test, CancelAfter(1000)]
        public async Task NumericFieldUpdateLoopProtection()
        {
            var comp = Context.Render<MudNumericField<int>>(parameters => parameters
                .Add(x => x.Converter, Conversions.From((int s) => s.ToString(), int.Parse)));
            // these conversion funcs are nonsense of course, but they are designed this way to
            // test against an infinite update loop that numericFields and other inputs are now protected against.
            var numericField = comp.Instance;
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Value, 1));
            numericField.ReadValue.Should().Be(1);
            numericField.ReadText.Should().Be("1");
            await comp.Find("input").ChangeAsync("3");
            numericField.ReadValue.Should().Be(3);
            numericField.ReadText.Should().Be("3");
        }

        [Test]
        public async Task NumericField_Should_FireValueChangedOnTextParameterChange()
        {
            var changed_value = 4;
            var comp = Context.Render<MudNumericField<int>>(parameters => parameters
                .Add(x => x.ValueChanged, x => changed_value = x));
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Text, "4"));
            changed_value.Should().Be(4);
        }

        [Test]
        public async Task NumericField_Should_FireTextChangedOnValueParameterChange()
        {
            var changed_text = "4";
            var comp = Context.Render<MudNumericField<int>>(parameters => parameters
                .Add(x => x.TextChanged, x => changed_text = x));
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Value, 4));
            changed_text.Should().Be("4");
        }

        [Test]
        public async Task NumericField_Should_FireTextAndValueChangedOnTextInput()
        {
            var changed_value = 4;
            string changed_text = null;
            var comp = Context.Render<MudNumericField<int>>(parameters => parameters
                .Add(x => x.ValueChanged, x => changed_value = x)
                .Add(x => x.TextChanged, x => changed_text = x));
            await comp.Find("input").ChangeAsync("4");
            changed_value.Should().Be(4);
            changed_text.Should().Be("4");
        }

        //This doesn't make any sense because you cannot set anything that's not a number
        ///// <summary>
        ///// Instead of RequiredError it should show the conversion error, because typing something (even if not a number) should
        ///// already fulfill the requirement of Required="true". If it is a valid value is a different question.
        ///// </summary>
        ///// <returns></returns>
        //[Test]
        //public async Task NumericField_ShouldNot_ShowRequiredErrorWhenThereIsAConversionError()
        //{
        //    var comp = ctx.RenderComponent<MudNumericField<int?>>(parameters => parameters.Add(p => p.Required, true));
        //    var numericField = comp.Instance;
        //    await comp.Find("input").ChangeAsync("A");
        //    await comp.Find("input").BlurAsync();
        //    numericField.ReadValue.Should().BeNull();
        //    numericField.HasErrors.Should().Be(true);
        //    numericField.GetState(x => x.ErrorText).Should().Be("Not a valid number");
        //}

        /// <summary>
        /// Instead of RequiredError it should show the conversion error, because typing something (even if not a number) should
        /// already fulfill the requirement of Required="true". If it is a valid value is a different question.
        /// </summary>
        /// <returns></returns>
        [Test]
        public void NumericField_ShouldNot_ShowRequiredErrorWhenInitialTextIsEmpty()
        {
            var comp = Context.Render<NumericFieldRequiredTest>();
            var numericField = comp.FindComponent<MudNumericField<int?>>().Instance;
            numericField.Touched.Should().BeFalse();
            numericField.GetState(x => x.ErrorText).Should().BeNullOrEmpty();
            numericField.HasErrors.Should().Be(false);
        }

        /// <summary>
        /// NumericField with any numeric type parameter should render.
        /// Test for decimal type moved to another method because it cannot be parameter for TestCaseAttribute.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="value"></param>
        /// <returns></returns>
        [TestCaseSource(nameof(TypeCases))]
        public void NumericField_OfAnyType_Should_Render<T>(T value)
        {
            Assert.DoesNotThrow(() => Context.Render<MudNumericField<T>>(), $"{typeof(MudNumericField<>)}<{typeof(T)}> render failed.");
        }

        /// <summary>
        /// Increment / Decrement via up / down keys should work
        /// </summary>
        [Test]
        public async Task NumericField_KeyboardInput()
        {
            var comp = Context.Render<MudNumericField<double>>();
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.Format, "F2")
                .Add(x => x.Value, 1234.56));
            // print the generated html
            // select elements needed for the test
            var numericField = comp.Instance;
            numericField.ReadValue.Should().Be(1234.56);
            numericField.ReadText.Should().Be("1234.56");
            await comp.Find("input").KeyDownAsync(new KeyboardEventArgs() { Key = "ArrowUp", Type = "keydown", });
            await comp.Find("input").KeyUpAsync(new KeyboardEventArgs() { Key = "ArrowUp", Type = "keyup", });
            await comp.WaitForAssertionAsync(() => numericField.ReadValue.Should().Be(1235.56));
            await comp.Find("input").KeyDownAsync(new KeyboardEventArgs() { Key = "ArrowDown", Type = "keydown", });
            await comp.Find("input").KeyUpAsync(new KeyboardEventArgs() { Key = "ArrowDown", Type = "keyup", });
            await comp.WaitForAssertionAsync(() => numericField.ReadValue.Should().Be(1234.56));
            await comp.Find("input").KeyDownAsync(new KeyboardEventArgs() { Key = "c", Type = "keydown", CtrlKey = false });
            await comp.Find("input").KeyUpAsync(new KeyboardEventArgs() { Key = "c", Type = "keyup", CtrlKey = false });
            await comp.WaitForAssertionAsync(() => numericField.ReadValue.Should().Be(1234.56));
            await comp.Find("input").KeyDownAsync(new KeyboardEventArgs() { Key = "a", Type = "keydown", });
            await comp.Find("input").KeyUpAsync(new KeyboardEventArgs() { Key = "a", Type = "keyup", });
            await comp.WaitForAssertionAsync(() => numericField.ReadValue.Should().Be(1234.56));
            await comp.Find("input").KeyDownAsync(new KeyboardEventArgs() { Key = "9", Type = "keydown", });
            await comp.Find("input").KeyUpAsync(new KeyboardEventArgs() { Key = "9", Type = "keyup", });
            await comp.WaitForAssertionAsync(() => numericField.ReadValue.Should().Be(1234.56));
        }

        /// <summary>
        /// Programmatically resetting Value (e.g. from an OnKeyDown handler) while the field is focused must
        /// update the displayed text, not only the bound Value. Regression test for #8565 / #10486: on Blazor
        /// Server the rendered input kept the typed text because the old TextUpdateSuppression skipped the
        /// _internalText refresh while focused. The key assertion is on the rendered value attribute, since
        /// ReadText already updated correctly even when the bug was present.
        /// </summary>
        [Test]
        public async Task NumericField_Should_UpdateDisplayedTextOnBoundValueChange_WhenFocused()
        {
            var comp = Context.Render<NumericFieldUpdateViaBindingTest>();
            var input = comp.FindComponent<MudInput<string>>();

            // Focus the field (sets _isFocused = true, the condition that used to suppress the text refresh).
            await comp.Find("input").KeyDownAsync(new KeyboardEventArgs() { Key = "a", Type = "keydown", });

            // Simulate the user typing a value (Immediate => commits on input).
            await comp.Find("input").InputAsync(new ChangeEventArgs() { Value = "123" });

            comp.Find("#value-display").TrimmedText().Should().Be("value: 123");
            input.Instance.ReadText.Should().Be("123");
            comp.Find("input").GetAttribute("value").Should().Be("123");

            // Hit Enter: the handler resets the bound value to 0 while the field is still focused.
            await comp.Find("input").KeyDownAsync(new KeyboardEventArgs() { Key = "Enter", Type = "keydown", });

            await comp.WaitForAssertionAsync(() => comp.Find("#value-display").TrimmedText().Should().Be("value: 0"));
            await comp.WaitForAssertionAsync(() => input.Instance.ReadText.Should().Be("0"));
            // Crucial assertion: the displayed text (rendered value attribute) must reflect the reset and not
            // keep the typed "123". This is what regressed on Server in #8565 / #10486.
            await comp.WaitForAssertionAsync(() => comp.Find("input").GetAttribute("value").Should().Be("0"));
        }

        /// <summary>
        /// KeyDown disabled, should not do anything
        /// </summary>
        [Test]
        public async Task NumericField_KeyboardInput_Disabled()
        {
            var comp = Context.Render<MudNumericField<double>>();
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.Format, "F2")
                .Add(x => x.Value, 1234.56)
                .Add(x => x.Disabled, true));
            comp.Instance.ReadValue.Should().Be(1234.56);
            comp.Instance.ReadText.Should().Be("1234.56");
            await comp.Find("input").KeyDownAsync(new KeyboardEventArgs() { Key = "ArrowUp", Type = "keydown", });
            await comp.WaitForAssertionAsync(() => comp.Instance.ReadValue.Should().Be(1234.56));
            await comp.Find("input").KeyUpAsync(new KeyboardEventArgs() { Key = "9", Type = "keyup", });
            await comp.WaitForAssertionAsync(() => comp.Instance.ReadValue.Should().Be(1234.56));
        }

        /// <summary>
        /// KeyDown readonly, should not do anything
        /// </summary>
        [Test]
        public async Task NumericField_KeyboardInput_Readonly()
        {
            var comp = Context.Render<MudNumericField<double>>();
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.Format, "F2")
                .Add(x => x.Value, 1234.56)
                .Add(x => x.ReadOnly, true));
            comp.Instance.ReadValue.Should().Be(1234.56);
            comp.Instance.ReadText.Should().Be("1234.56");
            await comp.Find("input").KeyDownAsync(new KeyboardEventArgs() { Key = "ArrowUp", Type = "keydown", });
            await comp.WaitForAssertionAsync(() => comp.Instance.ReadValue.Should().Be(1234.56));
            await comp.Find("input").KeyUpAsync(new KeyboardEventArgs() { Key = "9", Type = "keyup", });
            await comp.WaitForAssertionAsync(() => comp.Instance.ReadValue.Should().Be(1234.56));
        }

        /// <summary>
        /// NumericalField Formats input according to culture
        /// </summary>
        [Test]
        public async Task NumericFieldTestCultureFormat()
        {
            var comp = Context.Render<NumericFieldCultureTest>();
            IElement Immediate() => comp.Find("#immediate");
            IElement NotImmediate() => comp.Find("#notImmediate");

            //german
            await NotImmediate().ChangeAsync("1234");
            await NotImmediate().BlurAsync();
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldNotImmediate.ReadText.Should().Be("1.234,00"));
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldNotImmediate.ReadValue.Should().Be(1234.0));
            NotImmediate().GetAttribute("type").Should().Be("text");
            NotImmediate().GetAttribute("value").Should().Be("1.234,00");
            await NotImmediate().ChangeAsync("0");
            await NotImmediate().BlurAsync();
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldNotImmediate.ReadText.Should().Be("0,00"));
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldNotImmediate.ReadValue.Should().Be(0.0));
            await NotImmediate().ChangeAsync("");
            await NotImmediate().BlurAsync();
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldNotImmediate.ReadText.Should().Be(null));
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldNotImmediate.ReadValue.Should().Be(null));
            // English
            await Immediate().InputAsync("1234");
            await Immediate().BlurAsync();
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldImmediate.ReadText.Should().Be("1,234.00"));
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldImmediate.ReadValue.Should().Be(1234.0));
            Immediate().GetAttribute("type").Should().Be("text");
            Immediate().GetAttribute("value").Should().Be("1,234.00");
            await Immediate().InputAsync("0");
            await Immediate().BlurAsync();
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldImmediate.ReadText.Should().Be("0.00"));
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldImmediate.ReadValue.Should().Be(0.0));
            await Immediate().InputAsync("");
            await Immediate().BlurAsync();
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldImmediate.ReadText.Should().Be(null));
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldImmediate.ReadValue.Should().Be(null));
        }

        /// <summary>
        /// NumericalField will not accept illegal chars
        /// </summary>
        [Test]
        public async Task NumericField_should_RejectIllegalCharacters()
        {
            var comp = Context.Render<NumericFieldCultureTest>();
            //german
            await comp.FindAll("input").Last().ChangeAsync("abcd");
            await comp.FindAll("input").Last().BlurAsync();
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldNotImmediate.ReadText.Should().Be(null));
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldNotImmediate.ReadValue.Should().Be(null));
            // English
            await comp.FindAll("input").First().InputAsync("abcd");
            await comp.FindAll("input").First().BlurAsync();
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldImmediate.ReadText.Should().Be(null));
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldImmediate.ReadValue.Should().Be(null));
            // English
            await comp.FindAll("input").First().InputAsync("-12-34abc.56");
            await comp.FindAll("input").First().BlurAsync();
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldImmediate.ReadText.Should().Be(null));
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldImmediate.ReadValue.Should().Be(null));
            await comp.FindAll("input").First().InputAsync("-1234.56");
            await comp.FindAll("input").First().BlurAsync();
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldImmediate.ReadText.Should().Be("-1,234.56"));
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldImmediate.ReadValue.Should().Be(-1234.56));
            await comp.FindAll("input").Last().ChangeAsync("x+17,9y9z");
            await comp.FindAll("input").Last().BlurAsync();
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldNotImmediate.ReadText.Should().Be(null));
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldNotImmediate.ReadValue.Should().Be(null));
            await comp.FindAll("input").Last().ChangeAsync("17,99");
            await comp.FindAll("input").Last().BlurAsync();
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldNotImmediate.ReadText.Should().Be("17,99"));
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldNotImmediate.ReadValue.Should().Be(17.99));
        }

        [Test]
        public async Task NumericField_should_ReformatTextOnBlur()
        {
            var comp = Context.Render<NumericFieldCultureTest>();
            // english
            await comp.FindAll("input").First().InputAsync("1,234.56");
            await comp.FindAll("input").First().BlurAsync();
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldImmediate.ReadText.Should().Be("1,234.56"));
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldImmediate.ReadValue.Should().Be(1234.56));
            await comp.FindAll("input").First().InputAsync("1234.56");
            await comp.FindAll("input").First().BlurAsync();
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldImmediate.ReadText.Should().Be("1,234.56"));
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldImmediate.ReadValue.Should().Be(1234.56));
            // german
            await comp.FindAll("input").Last().ChangeAsync("7.000,99");
            await comp.FindAll("input").Last().BlurAsync();
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldNotImmediate.ReadText.Should().Be("7.000,99"));
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldNotImmediate.ReadValue.Should().Be(7000.99));
            await comp.FindAll("input").Last().ChangeAsync("7000,99");
            await comp.FindAll("input").Last().BlurAsync();
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldNotImmediate.ReadText.Should().Be("7.000,99"));
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldNotImmediate.ReadValue.Should().Be(7000.99));
        }

        [Test]
        public async Task NumericField_Immediate_Should_Not_Reformat_While_Typing_But_Format_On_Blur_With_F3()
        {
            // Regression test for #13266 / #13002 / #13250: with Immediate=true and a Format, the field
            // must NOT reformat the text on every keystroke (which jumped the caret and made multi-digit
            // entry impossible). The parsed value stays correct while typing; the format is applied on blur.
            var comp = Context.Render<MudNumericField<double?>>(parameters => parameters
                .Add(x => x.Immediate, true)
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US"))
                .Add(x => x.Format, "F3"));

            var input = comp.Find("input");

            // While the user is typing (oninput), the raw text is preserved, not reformatted to "3.145".
            await input.InputAsync("3.14514515415414515");
            await comp.WaitForAssertionAsync(() => comp.Instance.ReadValue.Should().Be(3.14514515415414515d));
            comp.Instance.ReadText.Should().Be("3.14514515415414515");
            input.GetAttribute("value").Should().Be("3.14514515415414515");

            // On blur the value is reformatted with the supplied format.
            await input.BlurAsync();
            await comp.WaitForAssertionAsync(() => comp.Instance.ReadText.Should().Be("3.145"));
            await comp.WaitForAssertionAsync(() => comp.Instance.ReadValue.Should().Be(3.14514515415414515d));
            input.GetAttribute("value").Should().Be("3.145");
        }

        // Simulate a user typing one character at a time, appending each keystroke to whatever is
        // currently displayed in the input (cursor-at-end), exactly like a browser does.
        private static async Task TypeCharByCharAsync(IRenderedComponent<MudNumericField<double?>> comp, string toType)
        {
            IElement Input() => comp.Find("input");
            foreach (var ch in toType)
            {
                var current = Input().GetAttribute("value") ?? string.Empty;
                await Input().InputAsync(current + ch);
            }
        }

        [Test]
        public async Task NumericField_Immediate_WithFormat_TypingMultiDigit_IsNotReformattedMidway()
        {
            // #13266: typing "1234" one character at a time with Immediate=true and Format="F3" must
            // build up the value 1234, not collapse to 1 because the field reformatted to "1.000"
            // after the first keystroke (which moved the caret to the end and ate every later digit).
            var comp = Context.Render<MudNumericField<double?>>(parameters => parameters
                .Add(x => x.Immediate, true)
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US"))
                .Add(x => x.Format, "F3"));

            await TypeCharByCharAsync(comp, "1234");

            comp.Instance.ReadText.Should().Be("1234", "the raw text is preserved while typing");
            comp.Instance.ReadValue.Should().Be(1234d);

            await comp.Find("input").BlurAsync();
            await comp.WaitForAssertionAsync(() => comp.Instance.ReadText.Should().Be("1234.000"));
            comp.Instance.ReadValue.Should().Be(1234d);
        }

        [Test]
        public async Task NumericField_Immediate_Format_TwoWayBound_RawWhileTyping_FormatsOnBlur()
        {
            // #13266 completion on Blazor Server: with a two-way @bind-Value the value echoes back through
            // the parent and previously reformatted the text mid-typing (the wrapper never tracked focus,
            // so the SetParametersAsync "preserve user text" guard never engaged). Simulate real typing
            // (keydown sets focus, then input) and assert the raw text is preserved while typing and only
            // formatted on blur. Keydown is the key difference from the one-way test above.
            double? bound = null;
            var comp = Context.Render<MudNumericField<double?>>(parameters => parameters
                .Add(x => x.Immediate, true)
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US"))
                .Add(x => x.Format, "F3")
                .Bind(x => x.Value, bound, v => bound = v));

            foreach (var ch in "1234")
            {
                var current = comp.Find("input").GetAttribute("value") ?? string.Empty;
                await comp.Find("input").KeyDownAsync(new KeyboardEventArgs { Key = ch.ToString() });
                await comp.Find("input").InputAsync(current + ch);
            }

            comp.Instance.ReadText.Should().Be("1234", "the raw text is preserved while typing");
            bound.Should().Be(1234d);

            await comp.Find("input").BlurAsync();
            await comp.WaitForAssertionAsync(() => comp.Instance.ReadText.Should().Be("1234.000"));
        }

        /// <summary>
        /// A debounced field commits from oninput just like an Immediate one, so its own value echo must not rewrite the text the user is still typing.
        /// </summary>
        [Test]
        public async Task NumericField_Debounced_ValueEcho_DoesNotRewriteTextWhileTyping()
        {
            // The debounce commit echoes back through the parent binding, and that echo used to reformat mid-typing because the suppression read Immediate, which a debounced field leaves false.
            // "1." became "1", so continuing with "50" produced 150 instead of 1.50.
            var timeProvider = Context.AddFakeTimeProvider();
            var comp = Context.Render<MudNumericField<double?>>(parameters => parameters
                .Add(x => x.DebounceInterval, 200d)
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US")));

            comp.Instance.Immediate.Should().BeFalse();
            comp.Instance.EffectiveImmediate.Should().BeTrue("a debounced field still commits from oninput");

            // Each input's debounce timer is created after the input event returns, so wait for it before the next step.
            await comp.Find("input").KeyDownAsync(new KeyboardEventArgs { Key = "1" });
            var timers = timeProvider.TimersCreated;
            await comp.Find("input").InputAsync("1");
            await timeProvider.WaitForTimerAsync(timers);
            await comp.Find("input").KeyDownAsync(new KeyboardEventArgs { Key = "." });
            timers = timeProvider.TimersCreated;
            await comp.Find("input").InputAsync("1.");
            await timeProvider.WaitForTimerAsync(timers);

            timeProvider.Advance(TimeSpan.FromMilliseconds(300));
            await comp.WaitForAssertionAsync(() => comp.Instance.ReadValue.Should().Be(1d));

            // The parent's two-way binding hands the committed value straight back.
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Value, 1d));

            comp.Instance.ReadText.Should().Be("1.", "the trailing separator the user typed must survive the echo");

            await comp.Find("input").KeyDownAsync(new KeyboardEventArgs { Key = "5" });
            timers = timeProvider.TimersCreated;
            await comp.Find("input").InputAsync("1.5");
            await timeProvider.WaitForTimerAsync(timers);
            timeProvider.Advance(TimeSpan.FromMilliseconds(300));
            await comp.WaitForAssertionAsync(() => comp.Instance.ReadValue.Should().Be(1.5d));
        }

        [Test]
        public async Task NumericField_Immediate_WithCulture_CanTypeZeroAfterDecimalPoint()
        {
            // #13250: with Immediate=true and an explicit Culture (as the DataGrid numeric filter uses),
            // typing "1.008" one character at a time must produce 1.008. Previously the "." and the
            // leading "0" were stripped by the mid-typing reformat, turning the input into 1008.
            var comp = Context.Render<MudNumericField<double?>>(parameters => parameters
                .Add(x => x.Immediate, true)
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US")));

            await TypeCharByCharAsync(comp, "1.008");

            comp.Instance.ReadText.Should().Be("1.008", "the raw text is preserved while typing");
            comp.Instance.ReadValue.Should().Be(1.008d);
        }

        [Test]
        public async Task NumericField_Immediate_WithPattern_IsNotReformattedWhileTyping()
        {
            // Covers the Pattern trigger of UsesManagedFormatting (the Format and Culture triggers are
            // covered by the two tests above). Typing "1.5" one character at a time with Immediate must
            // not strip the "." mid-entry.
            var comp = Context.Render<MudNumericField<double?>>(parameters => parameters
                .Add(x => x.Immediate, true)
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US"))
                .Add(x => x.Pattern, @"[0-9.\-]"));

            await TypeCharByCharAsync(comp, "1.5");

            comp.Instance.ReadText.Should().Be("1.5", "the raw text is preserved while typing");
            comp.Instance.ReadValue.Should().Be(1.5d);
        }

        [Test]
        public async Task NumericField_Should_Reformat_On_Blur_With_Custom_Format_When_Not_Immediate()
        {
            var comp = Context.Render<MudNumericField<double?>>(parameters => parameters
                .Add(x => x.Immediate, false)
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US"))
                .Add(x => x.Format, "#.###"));

            var input = comp.Find("input");

            await input.ChangeAsync("3.14514515415414515");
            await comp.WaitForAssertionAsync(() => comp.Instance.ReadText.Should().Be("3.145"));
            await comp.WaitForAssertionAsync(() => comp.Instance.ReadValue.Should().Be(3.14514515415414515d));
            input.GetAttribute("value").Should().Be("3.145");

            await input.BlurAsync();
            await comp.WaitForAssertionAsync(() => comp.Instance.ReadText.Should().Be("3.145"));
            await comp.WaitForAssertionAsync(() => comp.Instance.ReadValue.Should().Be(3.14514515415414515d));
            input.GetAttribute("value").Should().Be("3.145");
        }

        [Test]
        public async Task NumericField_NotImmediate_Should_Reformat_When_Blur_Fires_Before_Change()
        {
            var comp = Context.Render<MudNumericField<double?>>(parameters => parameters
                .Add(x => x.Immediate, false)
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US"))
                .Add(x => x.Format, "#.###"));

            var input = comp.Find("input");

            await input.BlurAsync();
            await input.ChangeAsync("3.14514515415414515");

            await comp.WaitForAssertionAsync(() => comp.Instance.ReadText.Should().Be("3.145"));
            await comp.WaitForAssertionAsync(() => comp.Instance.ReadValue.Should().Be(3.14514515415414515d));
            input.GetAttribute("value").Should().Be("3.145");
        }

        [Test]
        public async Task NumericField_NotImmediate_Should_Reformat_Consistently_Across_Repeated_Blurs()
        {
            var comp = Context.Render<MudNumericField<double?>>(parameters => parameters
                .Add(x => x.Immediate, false)
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US"))
                .Add(x => x.Format, "#.###"));

            var input = comp.Find("input");
            const string rawText = "3.14514515415414515";

            for (var i = 0; i < 5; i++)
            {
                await input.ChangeAsync(rawText);
                await input.BlurAsync();

                await comp.WaitForAssertionAsync(() => comp.Instance.ReadText.Should().Be("3.145"));
                await comp.WaitForAssertionAsync(() => comp.Instance.ReadValue.Should().Be(3.14514515415414515d));
                input.GetAttribute("value").Should().Be("3.145");
            }
        }

        /// <summary>
        /// Leaving a field that updates while typing keeps the digits its Format hides when nothing was typed (#10225).
        /// </summary>
        [TestCase(true, 0, false)]
        [TestCase(true, 0, true)]
        [TestCase(false, 300, false)]
        public async Task NumericField_WithFormat_BlurWithoutTyping_KeepsValue(bool immediate, double debounceInterval, bool readOnly)
        {
            var changes = new List<double>();
            var comp = Context.Render<MudNumericField<double>>(parameters => parameters
                .Add(x => x.Immediate, immediate)
                .Add(x => x.DebounceInterval, debounceInterval)
                .Add(x => x.ReadOnly, readOnly)
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.Format, "N2")
                .Add(x => x.Value, 1.2345)
                .Add(x => x.ValueChanged, value => { changes.Add(value); }));

            await comp.Find("input").BlurAsync();

            comp.Instance.ReadText.Should().Be("1.23");
            comp.Instance.ReadValue.Should().Be(1.2345);
            changes.Should().BeEmpty();
        }

        /// <summary>
        /// A typed value keeps the digits its Format hides after leaving the field, and after passing through it again (#10225).
        /// </summary>
        [Test]
        public async Task NumericField_Immediate_WithFormat_KeepsTypedValueAcrossBlurs()
        {
            var comp = Context.Render<NumericFieldCultureTest>();

            await comp.Find("#immediate").KeyDownAsync(new KeyboardEventArgs { Key = "5" });
            await comp.Find("#immediate").InputAsync("1.2345");

            for (var i = 0; i < 2; i++)
            {
                await comp.Find("#immediate").BlurAsync();

                comp.Find("#immediate").GetAttribute("value").Should().Be("1.23");
                comp.Instance.FieldImmediate.Value.Should().Be(1.2345);
            }
        }

        /// <summary>
        /// Leaving a debounced field stores the text typed before the interval elapsed, even when it matches how the old value was displayed.
        /// </summary>
        [Test]
        public async Task NumericField_Debounced_WithFormat_BlurStoresPendingTextThatMatchesOldDisplay()
        {
            Context.AddFakeTimeProvider();

            // OnlyValidateIfDirty skips validation on this blur, which would otherwise store the pending text first.
            var comp = Context.Render<MudNumericField<double>>(parameters => parameters
                .Add(x => x.DebounceInterval, 300)
                .Add(x => x.OnlyValidateIfDirty, true)
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.Format, "N2")
                .Add(x => x.Value, 1.2345));

            await comp.Find("input").InputAsync("1.2");
            await comp.Find("input").InputAsync("1.23");
            await comp.Find("input").BlurAsync();

            comp.Instance.ReadValue.Should().Be(1.23);
        }

        /// <summary>
        /// Leaving a field that updates while typing still applies Max to a value set from code, even when a custom validation replaces the built-in range check.
        /// </summary>
        [Test]
        public async Task NumericField_Immediate_BlurWithoutTyping_AppliesMax()
        {
            var comp = Context.Render<MudNumericField<double>>(parameters => parameters
                .Add(x => x.Immediate, true)
                .Add(x => x.Validation, new Func<double, bool>(_ => true))
                .Add(x => x.Max, 100)
                .Add(x => x.Value, 150));

            await comp.Find("input").BlurAsync();

            comp.Instance.ReadValue.Should().Be(100);
            comp.Instance.ReadText.Should().Be("100");
        }

        /// <summary>
        /// Leaving a field keeps the digits its Format hides when the value was stepped after invalid text, and the conversion error is cleared.
        /// </summary>
        [Test]
        public async Task NumericField_Immediate_WithFormat_BlurKeepsValueSteppedAfterInvalidText()
        {
            var comp = Context.Render<MudNumericField<double>>(parameters => parameters
                .Add(x => x.Immediate, true)
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.Format, "N2")
                .Add(x => x.Step, 1.2345));

            await comp.Find("input").InputAsync("abc");
            await comp.InvokeAsync(comp.Instance.Increment);
            comp.Instance.ConversionError.Should().BeTrue();

            await comp.Find("input").BlurAsync();

            comp.Instance.ReadText.Should().Be("1.23");
            comp.Instance.ReadValue.Should().Be(1.2345);
            comp.Instance.ConversionError.Should().BeFalse();
            comp.Instance.HasErrors.Should().BeFalse();
            comp.Markup.Should().NotContain("Not a valid number");
        }

        /// <summary>
        /// The error for invalid text stays visible when the field is left again without typing.
        /// </summary>
        [Test]
        public async Task NumericField_Immediate_WithFormat_InvalidTextErrorStaysAcrossBlurs()
        {
            var comp = Context.Render<MudNumericField<double?>>(parameters => parameters
                .Add(x => x.Immediate, true)
                .Add(x => x.Format, "N2")
                .Add(x => x.Value, 1.2345));

            await comp.Find("input").InputAsync("abc");
            await comp.Find("input").BlurAsync();
            await comp.Find("input").BlurAsync();

            comp.Instance.ReadValue.Should().BeNull();
            comp.Markup.Should().Contain("Not a valid number");
        }

        /// <summary>
        /// Testing that <see cref="MudBaseInput{T}.EffectiveImmediate"/> reflects the Immediate and Debounce state of this component.
        /// </summary>
        /// <remarks>Added for <a href="https://github.com/MudBlazor/MudBlazor/pull/13610">PR #13610</a></remarks>
        [Test]
        public void NumericField_EffectiveImmediate_Should_Reflect_Immediate_And_Debounced_State()
        {
            Context.Render<MudNumericField<int>>()
                .Instance.EffectiveImmediate.Should().BeFalse();

            Context.Render<MudNumericField<int>>(parameters => parameters
                    .Add(x => x.Immediate, true))
                .Instance.EffectiveImmediate.Should().BeTrue();

            Context.Render<MudNumericField<int>>(parameters => parameters
                    .Add(x => x.DebounceInterval, 500))
                .Instance.EffectiveImmediate.Should().BeTrue();

            Context.Render<MudNumericField<int>>(parameters => parameters
                    .Add(x => x.Immediate, true)
                    .Add(x => x.DebounceInterval, 500))
                .Instance.EffectiveImmediate.Should().BeTrue();
        }

        [TestCaseSource(nameof(TypeCases))]
        public async Task NumericField_Validation<T>(T value)
        {
            var comp = Context.Render<MudNumericField<T>>();
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Max, value)
                .Add(x => x.Min, value)
                .Add(x => x.Value, value));
            var numericField = comp.Instance;
            numericField.ReadValue.Should().Be(value);
            await comp.InvokeAsync(numericField.ValidateAsync);
            numericField.ReadValue.Should().Be(value);
        }

        [TestCaseSource(nameof(TypeCases))]
        public async Task NumericFieldMinMax<T>(T value)
        {
            var min = (T)Convert.ChangeType(1, typeof(T));
            var max = (T)Convert.ChangeType(10, typeof(T));
            var comp = Context.Render<MudNumericField<T>>();
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Min, min)
                .Add(x => x.Max, max));

            await comp.Find("input").ChangeAsync("15");
            await comp.Find("input").BlurAsync();

            await comp.WaitForAssertionAsync(() => comp.Instance.ReadValue.Should().Be(max));

            await comp.Find("input").ChangeAsync("0");
            await comp.Find("input").BlurAsync();

            await comp.WaitForAssertionAsync(() => comp.Instance.ReadValue.Should().Be(min));
        }

        [TestCaseSource(nameof(TypeCases))]
        public async Task NumericFieldMinMaxNullable<T>(T value) where T : struct
        {
            var min = (T)Convert.ChangeType(1, typeof(T));
            var max = (T)Convert.ChangeType(10, typeof(T));
            var comp = Context.Render<MudNumericField<T?>>();
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Min, min)
                .Add(x => x.Max, max));

            await comp.Find("input").ChangeAsync("15");
            await comp.Find("input").BlurAsync();

            await comp.WaitForAssertionAsync(() => comp.Instance.ReadValue.Should().Be(max));

            await comp.Find("input").ChangeAsync("0");
            await comp.Find("input").BlurAsync();

            await comp.WaitForAssertionAsync(() => comp.Instance.ReadValue.Should().Be(min));
        }

        [TestCaseSource(nameof(TypeCases))]
        [TestCaseSource(nameof(GenericMathTypeCases))]
        public async Task NumericField_Increment_Decrement<T>(T value) where T : INumberBase<T>
        {
            var comp = Context.Render<MudNumericField<T>>();
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Max, T.CreateChecked(10))
                .Add(x => x.Min, T.Zero)
                .Add(x => x.Step, value)
                .Add(x => x.Value, value));
            await comp.InvokeAsync(() => comp.Instance.Increment());
            await comp.InvokeAsync(() => comp.Instance.Decrement());
            comp.Instance.ReadValue.Should().Be(value);
            // setting min and max to value will cover the boundary checking code
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Max, value)
                .Add(x => x.Min, value));
            await comp.InvokeAsync(() => comp.Instance.Increment());
            await comp.InvokeAsync(() => comp.Instance.Decrement());
            comp.Instance.ReadValue.Should().Be(value);
        }

        /// <summary>
        /// A negative Step reverses Increment and Decrement and stops at Min and Max instead of jumping to the opposite one (#14600).
        /// </summary>
        [Test]
        public async Task NumericField_NegativeStep_ReversesDirection()
        {
            await AssertNegativeStepAsync<int>(5, -1, 0, 100, 4);
            await AssertNegativeStepAsync<int?>(5, -1, 0, 100, 4);
            await AssertNegativeStepAsync<double>(5, -0.5, 0, 100, 4.5);

            async Task AssertNegativeStepAsync<T>(T value, T step, T min, T max, T incremented)
            {
                var comp = Context.Render<MudNumericField<T>>(parameters => parameters
                    .Add(x => x.Min, min)
                    .Add(x => x.Max, max)
                    .Add(x => x.Step, step)
                    .Add(x => x.Value, value));

                await comp.InvokeAsync(comp.Instance.Increment);
                comp.Instance.ReadValue.Should().Be(incremented);
                await comp.InvokeAsync(comp.Instance.Decrement);
                comp.Instance.ReadValue.Should().Be(value);

                await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Value, min));
                await comp.InvokeAsync(comp.Instance.Increment);
                comp.Instance.ReadValue.Should().Be(min);

                await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Value, max));
                await comp.InvokeAsync(comp.Instance.Decrement);
                comp.Instance.ReadValue.Should().Be(max);
            }
        }

        /// <summary>
        /// Overflowing the numeric type with a negative Step keeps the limit that was reached (#14600).
        /// </summary>
        [Test]
        public async Task NumericField_NegativeStep_OverflowKeepsReachedLimit()
        {
            var comp = Context.Render<MudNumericField<int>>(parameters => parameters
                .Add(x => x.Step, -1)
                .Add(x => x.Value, int.MinValue));

            await comp.InvokeAsync(comp.Instance.Increment);
            comp.Instance.ReadValue.Should().Be(int.MinValue);

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Value, int.MaxValue));
            await comp.InvokeAsync(comp.Instance.Decrement);
            comp.Instance.ReadValue.Should().Be(int.MaxValue);
        }

        [Test]
        public async Task NumericField_SpinButtonsShouldFocusInput()
        {
            var comp = Context.Render<MudNumericField<int>>(parameters => parameters
                .Add(x => x.HideSpinButtons, false)
                .Add(x => x.Value, 5)
                .Add(x => x.Step, 1));

            await comp.FindAll(".mud-input-numeric-spin .mud-button-root")[0].TriggerEventAsync("onpointerdown", new PointerEventArgs());
            await comp.FindAll(".mud-input-numeric-spin .mud-button-root")[1].TriggerEventAsync("onpointerdown", new PointerEventArgs());

            Context.JSInterop.Invocations
                .Count(x => x.Identifier == "Blazor._internal.domWrapper.focus")
                .Should().Be(2);
        }

        [TestCaseSource(nameof(TypeCases))]
        [TestCaseSource(nameof(GenericMathTypeCases))]
        public async Task NumericFieldNullable_Increment_Decrement<T>(T value) where T : struct, INumberBase<T>
        {
            var comp = Context.Render<MudNumericField<T?>>();
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Max, T.CreateChecked(10))
                .Add(x => x.Min, T.Zero)
                .Add(x => x.Step, value)
                .Add(x => x.Value, value));
            await comp.InvokeAsync(() => comp.Instance.Increment());
            await comp.InvokeAsync(() => comp.Instance.Decrement());
            comp.Instance.ReadValue.Should().Be(value);
            // setting min and max to value will cover the boundary checking code
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Max, value)
                .Add(x => x.Min, value));
            await comp.InvokeAsync(() => comp.Instance.Increment());
            await comp.InvokeAsync(() => comp.Instance.Decrement());
            comp.Instance.ReadValue.Should().Be(value);
        }

        [TestCaseSource(nameof(TypeCases))]
        [TestCaseSource(nameof(GenericMathTypeCases))]
        public async Task NumericFieldNullable_NoMinMax_Increment_Decrement<T>(T value) where T : struct, IMinMaxValue<T>, INumberBase<T>
        {
            var comp = Context.Render<MudNumericField<T?>>();
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Step, value));

            await comp.InvokeAsync(() => comp.Instance.Increment());
            comp.Instance.ReadValue.Should().Be(value);

            await comp.Find("input").ChangeAsync("");

            await comp.InvokeAsync(() => comp.Instance.Decrement());
            comp.Instance.ReadValue.Should().Be(T.MinValue == T.Zero ? T.Zero : -value);
        }

        [TestCaseSource(nameof(TypeCases))]
        [TestCaseSource(nameof(GenericMathTypeCases))]
        public async Task NumericField_Increment_Decrement_OverflowHandled<T>(T value)
        {
            var comp = Context.Render<MudNumericField<T>>();
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Step, value));

            // test max overflow
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Value, comp.Instance.Max));
            await comp.InvokeAsync(() => comp.Instance.Increment());
            comp.Instance.ReadValue.Should().Be(comp.Instance.Max);

            // test min overflow
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Value, comp.Instance.Min));
            await comp.InvokeAsync(() => comp.Instance.Decrement());
            comp.Instance.ReadValue.Should().Be(comp.Instance.Min);
        }

        [TestCaseSource(nameof(TypeCases))]
        [TestCaseSource(nameof(GenericMathTypeCases))]
        public async Task NumericFieldNullable_Increment_Decrement_OverflowHandled<T>(T value) where T : struct
        {
            var comp = Context.Render<MudNumericField<T?>>();
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Step, value));

            // test max overflow
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Value, comp.Instance.Max));
            await comp.InvokeAsync(() => comp.Instance.Increment());
            comp.Instance.ReadValue.Should().Be(comp.Instance.Max);

            // test min overflow
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Value, comp.Instance.Min));
            await comp.InvokeAsync(() => comp.Instance.Decrement());
            comp.Instance.ReadValue.Should().Be(comp.Instance.Min);
        }

        /// <summary>
        /// NumericField with min/max set and nullable int can be cleared
        /// </summary>
        [TestCase(10, 20, 15)]
        [TestCase(-20, -10, -15)]
        public async Task NumericFieldCanBeCleared(int min, int max, int value)
        {
            var comp = Context.Render<MudNumericField<int?>>();
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Min, min)
                .Add(x => x.Max, max)
                .Add(x => x.Value, value));

            await comp.Find("input").ChangeAsync("");
            await comp.Find("input").BlurAsync();

            await comp.WaitForAssertionAsync(() => comp.Instance.ReadValue.Should().BeNull());
        }

        /// <summary>
        /// Special format with currency format should not result in error
        /// </summary>
        [Test]
        public async Task NumericFieldWithCurrencyFormat()
        {
            var comp = Context.Render<MudNumericField<int?>>();
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Format, "€0")
                .Add(x => x.Culture, CultureInfo.InvariantCulture));
            // print the generated html
            // select elements needed for the test
            var numericField = comp.Instance;
            numericField.ReadValue.Should().Be(null);
            numericField.ReadText.Should().Be(null);
            //
            77.ToString("€0", CultureInfo.InvariantCulture).Should().Be("€77");
            var conv = new DefaultConverter<int?>()
            {
                Culture = () => CultureInfo.InvariantCulture,
                Format = () => "€0"
            };
            conv.Convert(77).Should().Be("€77");
            //
            await comp.FindAll("input").First().ChangeAsync("1234");
            await comp.FindAll("input").First().BlurAsync();
            await comp.WaitForAssertionAsync(() => numericField.ReadText.Should().Be("€1234"));
            await comp.WaitForAssertionAsync(() => numericField.ReadValue.Should().Be(1234));
        }

        /// <summary>
        /// Test that thousands separator is parsed properly
        /// </summary>
        [Test]
        public async Task NumericFieldThousandsSeparator()
        {
            var comp = Context.Render<MudNumericField<int?>>();
            var numericField = comp.Instance;

            numericField.ReadValue.Should().Be(null);
            numericField.ReadText.Should().Be(null);

            // comma separator
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Culture, CultureInfo.InvariantCulture));
            await comp.FindAll("input").First().ChangeAsync("1,000");
            await comp.FindAll("input").First().BlurAsync();
            await comp.WaitForAssertionAsync(() => numericField.ReadText.Should().Be("1000"));
            await comp.WaitForAssertionAsync(() => numericField.ReadValue.Should().Be(1000));

            // period separator
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Culture, new CultureInfo("de-DE", false)));
            await comp.FindAll("input").First().ChangeAsync("1.000");
            await comp.FindAll("input").First().BlurAsync();
            await comp.WaitForAssertionAsync(() => numericField.ReadText.Should().Be("1000"));
            await comp.WaitForAssertionAsync(() => numericField.ReadValue.Should().Be(1000));
        }

        /// <summary>
        /// Validate that a re-render of a debounced numeric field does not cause a loss of uncommitted text.
        /// </summary>
        [Test]
        // Debounce-render test: the interleaved external re-render churns the input's event-handler IDs and the
        // post-debounce render can race under heavy parallel CPU contention, so this runs serially (deterministic;
        // no deadlock after the redesign).
        [NonParallelizable]
        public async Task DebouncedNumericFieldRerender()
        {
            var timeProvider = Context.AddFakeTimeProvider();

            var comp = Context.Render<DebouncedNumericFieldRerenderTest>();
            var numericField = comp.FindComponent<MudNumericField<int>>().Instance;
            // The debounce commit re-renders off the test thread after the clock advances, which can replace the input's event handler between a Find and the event dispatch.
            // Looking up the input and dispatching on the renderer makes the two atomic.
            Task InputAsync(string text) => comp.InvokeAsync(() => comp.Find("input").InputAsync(text));
            var converter = new DefaultConverter<int>();
            var currentText = "1";
            // Each input's debounce timer is created after the input event returns, so wait for it before advancing the fake clock.
            var timers = timeProvider.TimersCreated;
            await InputAsync(currentText);
            await timeProvider.WaitForTimerAsync(timers);
            // trigger first value change
            timeProvider.Advance(TimeSpan.FromMilliseconds(comp.Instance.DebounceInterval));
            // imitate "typing in progress" with an external re-render interleaved before the debounce commits
            for (var i = 0; i < 4; i++)
            {
                currentText += "2";
                timers = timeProvider.TimersCreated;
                await InputAsync(currentText);
                // Validation of the previous commit can commit this text right away instead of starting a timer.
                var typedValue = converter.ConvertBack(currentText);
                await timeProvider.WaitForTimerAsync(timers, () => numericField.ReadValue == typedValue);
                // external re-render while the user is mid-typing (before debounce commits)
                await comp.InvokeAsync(comp.Instance.TriggerExternalRerender);
                // advance by less than the debounce interval so it does NOT commit mid-typing
                timeProvider.Advance(TimeSpan.FromMilliseconds(comp.Instance.DebounceInterval / 2));
            }
            // after the final debounce, the value should be updated without swallowing any user input
            timeProvider.Advance(TimeSpan.FromMilliseconds(comp.Instance.DebounceInterval));
            comp.WaitForAssertion(() => comp.Instance.Value.Should().Be(converter.ConvertBack(currentText)));
            comp.WaitForAssertion(() => numericField.ReadText.Should().Be(currentText));
        }

        [Test]
        public void DebouncedNumericField_Should_RenderDefaultValueTextOnFirstRender()
        {
            var defaultValue = 1;
            var converter = new DefaultConverter<int>();
            var comp = Context.Render<DebouncedNumericFieldRerenderTest>(parameters => parameters
                .Add(x => x.Value, defaultValue));
            var textfield = comp.FindComponent<MudNumericField<int>>().Instance;
            textfield.ReadText.Should().Be(converter.Convert(defaultValue));
        }

        /// <summary>
        /// Validate that a re-render of a debounced numeric field does not cause a loss of uncommitted text while changing culture.
        /// </summary>
        [Test]
        // Converter-change mid-debounce: the post-debounce reinterpretation render can exceed the default WaitForAssertion
        // timeout under heavy parallel CPU contention, so this runs serially (deterministic; no deadlock after the redesign).
        [NonParallelizable]
        public async Task DebouncedNumericFieldCultureChangeRerender()
        {
            var timeProvider = Context.AddFakeTimeProvider();

            var comp = Context.Render<NumericFieldCultureChangeTest>();
            var numericField = comp.FindComponent<MudNumericField<double>>().Instance;
            IElement Input() => comp.Find("input");
            // ensure text is updated on initialize
            numericField.ReadText.Should().Be(comp.Instance.Value.ToString(comp.Instance.Format, comp.Instance.Culture));
            // trigger first value change
            timeProvider.Advance(TimeSpan.FromMilliseconds(comp.Instance.DebounceInterval));
            // change the culture while typing is in progress (runs on the renderer dispatcher synchronously, avoiding the deadlock)
            await comp.InvokeAsync(comp.Instance.ApplyCultureChange);
            // imitate "typing in progress" by advancing only half the debounce interval each iteration so it never commits mid-typing
            var currentText = comp.Instance.Value.ToString(comp.Instance.Format, comp.Instance.Culture);
            for (var i = 0; i < 4; i++)
            {
                currentText += "2";
                var timers = timeProvider.TimersCreated;
                await Input().InputAsync(new ChangeEventArgs { Value = currentText });
                await timeProvider.WaitForTimerAsync(timers);
                timeProvider.Advance(TimeSpan.FromMilliseconds(comp.Instance.DebounceInterval / 2));
            }
            // after the culture change, the uncommitted text is retained (with the old culture)
            numericField.ReadText.Should().Be(currentText);
            // once the final debounce occurs, both value and text are translated into the new culture
            // e.g. 1.00222222 (one comma something in en-US) turns into 100.222.222 (hundred million something in de-DE)
            timeProvider.Advance(TimeSpan.FromMilliseconds(comp.Instance.DebounceInterval));
            comp.WaitForAssertion(() => numericField.ReadText.Should().Be(comp.Instance.Value.ToString(comp.Instance.Format, comp.Instance.Culture)));
        }

        /// <summary>
        /// Blurring a debounced numeric field with OnlyValidateIfDirty flushes the value via UpdateValuePropertyAsync(true), cancelling the pending debounce so the text formats on blur and no stale commit fires later (#14077).
        /// </summary>
        [Test]
        // Off-context debounce dispatch can race NUnit's blocked async worker thread under parallel CPU load, so this runs serially.
        [NonParallelizable]
        public async Task DebouncedNumericField_OnlyValidateIfDirty_BlurFlushesAndCancelsPendingDebounce()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            var elapsedTexts = new List<string>();

            var comp = Context.Render<MudNumericField<double>>(parameters => parameters
                .Add(p => p.DebounceInterval, 300)
                .Add(p => p.OnlyValidateIfDirty, true)
                .Add(p => p.Format, "F2")
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.OnDebounceIntervalElapsed, EventCallback.Factory.Create<string>(this, text => elapsedTexts.Add(text))));
            var numericField = comp.Instance;

            var timers = timeProvider.TimersCreated;
            await comp.Find("input").InputAsync("42");
            await timeProvider.WaitForTimerAsync(timers);

            await comp.InvokeAsync(() =>
            {
                var syncContext = SynchronizationContext.Current;
                SynchronizationContext.SetSynchronizationContext(null);
                try
                {
                    timeProvider.Advance(TimeSpan.FromMilliseconds(300));
                }
                finally
                {
                    SynchronizationContext.SetSynchronizationContext(syncContext);
                }

                return comp.Find("input").BlurAsync();
            });

            await comp.InvokeAsync(() => Task.CompletedTask);

            numericField.ReadValue.Should().Be(42d);
            numericField.ReadText.Should().Be("42.00");
            elapsedTexts.Should().BeEmpty();
        }

        /// <summary>
        /// A numeric field with a label should auto-generate an id and use that id on the input element and the label's for attribute.
        /// </summary>
        [Test]
        public void NumericFieldWithLabel_Should_GenerateIdForInputAndAccompanyingLabel()
        {
            var comp = Context.Render<MudNumericField<int>>(parameters
                => parameters.Add(p => p.Label, "Test Label"));

            comp.Find("input").Id.Should().NotBeNullOrEmpty();
            comp.Find("label").Attributes.GetNamedItem("for").Should().NotBeNull();
            comp.Find("label").Attributes.GetNamedItem("for")!.Value.Should().Be(comp.Find("input").Id);
        }

        /// <summary>
        /// A numeric field with a label and UserAttributesId should use the UserAttributesId on the input element and the label's for attribute.
        /// </summary>
        [Test]
        public void NumericFieldWithLabelAndUserAttributesId_Should_UseUserAttributesIdForInputAndAccompanyingLabel()
        {
            var expectedId = "userattributes-id";
            var comp = Context.Render<MudNumericField<int>>(parameters
                => parameters
                    .Add(p => p.Label, "Test Label")
                    .Add(p => p.UserAttributes, new Dictionary<string, object>
                    {
                        { "Id", expectedId }
                    }));

            comp.Find("input").Id.Should().Be(expectedId);
            comp.Find("label").Attributes.GetNamedItem("for").Should().NotBeNull();
            comp.Find("label").Attributes.GetNamedItem("for")!.Value.Should().Be(expectedId);
        }

        /// <summary>
        /// A numeric field with a label, a UserAttributesId, and an InputId should use the InputId on the input element and the label's for attribute.
        /// </summary>
        [Test]
        public void NumericFieldWithLabelAndUserAttributesIdAndInputId_Should_UseInputIdForInputAndAccompanyingLabel()
        {
            var expectedId = "input-id";
            var comp = Context.Render<MudNumericField<int>>(parameters
                => parameters
                    .Add(p => p.Label, "Test Label")
                    .Add(p => p.UserAttributes, new Dictionary<string, object>
                    {
                        { "Id", "userattributes-id" }
                    })
                    .Add(p => p.InputId, expectedId));

            comp.Find("input").Id.Should().Be(expectedId);
            comp.Find("label").Attributes.GetNamedItem("for").Should().NotBeNull();
            comp.Find("label").Attributes.GetNamedItem("for")!.Value.Should().Be(expectedId);
        }

        /// <summary>
        /// Optional NumericField should not have required attribute and aria-required should be false.
        /// </summary>
        [Test]
        public void OptionalNumericField_Should_NotHaveRequiredAttributeAndAriaRequiredShouldBeFalse()
        {
            var comp = Context.Render<MudNumericField<int>>();

            comp.Find("input").HasAttribute("required").Should().BeFalse();
            comp.Find("input").GetAttribute("aria-required").Should().Be("false");
        }

        /// <summary>
        /// Required NumericField should have required and aria-required attributes.
        /// </summary>
        [Test]
        public void RequiredNumericField_Should_HaveRequiredAndAriaRequiredAttributes()
        {
            var comp = Context.Render<MudNumericField<int>>(parameters => parameters
                .Add(p => p.Required, true));

            comp.Find("input").HasAttribute("required").Should().BeTrue();
            comp.Find("input").GetAttribute("aria-required").Should().Be("true");
        }

        /// <summary>
        /// Required and aria-required NumericField attributes should be dynamic.
        /// </summary>
        [Test]
        public async Task RequiredAndAriaRequiredNumericFieldAttributes_Should_BeDynamic()
        {
            var comp = Context.Render<MudNumericField<int>>();

            comp.Find("input").HasAttribute("required").Should().BeFalse();
            comp.Find("input").GetAttribute("aria-required").Should().Be("false");

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.Required, true));

            comp.Find("input").HasAttribute("required").Should().BeTrue();
            comp.Find("input").GetAttribute("aria-required").Should().Be("true");
        }

        [Test]
        public async Task Should_render_text_input_and_only_emit_pattern_when_explicitly_set()
        {
            var comp = Context.Render<NumericFieldRenderTest>();
            var field = comp.Find("#num-field-id");

            comp.Markup.Should().NotContain("pattern");
            field.GetAttribute("type").Should().Be("text");

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.UsePattern, true));
            comp.Markup.Should().Contain("pattern");
            field.GetAttribute("type").Should().Be("text");

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.UsePattern, false));

            comp.Markup.Should().NotContain("pattern");
            field.GetAttribute("type").Should().Be("text");
        }

        /// <summary>
        /// Existing quantifiers and end anchors are preserved while single-key patterns remain repeatable (#13646).
        /// </summary>
        [TestCase("", "")]
        [TestCase(@"[0-9,.\-]", @"[0-9,.\-]*")]
        [TestCase(@"[0-9,.\-]*", @"[0-9,.\-]*")]
        [TestCase(@"[0-9]+", @"[0-9]+")]
        [TestCase(@"[0-9]?", @"[0-9]?")]
        [TestCase(@"[0-9]{1,3}", @"[0-9]{1,3}")]
        [TestCase(@"^-?[0-9.,]*$", @"^-?[0-9.,]*$")]
        public void NumericField_Should_RenderEffectivePattern(string pattern, string expectedPattern)
        {
            var comp = Context.Render<MudNumericField<decimal>>(parameters => parameters
                .Add(x => x.Pattern, pattern));

            comp.Find("input").GetAttribute("pattern").Should().Be(expectedPattern);
        }

        [Test]
        public void NumericField_Should_RenderSpinbuttonAriaAttributes()
        {
            var comp = Context.Render<MudNumericField<int>>(parameters => parameters
                .Add(p => p.Value, 4)
                .Add(p => p.Min, 1)
                .Add(p => p.Max, 10));

            var input = comp.Find("input");

            input.GetAttribute("type").Should().Be("text");
            input.GetAttribute("role").Should().Be("spinbutton");
            input.GetAttribute("aria-valuenow").Should().Be("4");
            input.GetAttribute("aria-valuemin").Should().Be("1");
            input.GetAttribute("aria-valuemax").Should().Be("10");
            input.HasAttribute("aria-valuetext").Should().BeFalse();
        }

        [Test]
        public void NumericField_Should_RenderAriaValueText_WhenFormattedTextDiffers()
        {
            var comp = Context.Render<MudNumericField<double>>(parameters => parameters
                .Add(p => p.Value, 1234.56)
                .Add(p => p.Culture, CultureInfo.GetCultureInfo("en-US"))
                .Add(p => p.Format, "N2"));

            var input = comp.Find("input");

            input.GetAttribute("aria-valuenow").Should().Be("1234.56");
            input.GetAttribute("aria-valuetext").Should().Be("1,234.56");
        }

        [Test]
        [SetUICulture("ru-RU")]
        public async Task Should_ignore_default_culture()
        {
            var comp = Context.Render<NumericFieldRenderTest>();
            var numericField = comp.FindComponent<MudNumericField<decimal>>();

            await comp.Find("input").ChangeAsync("123.45");
            await comp.Find("input").BlurAsync();

            await comp.WaitForAssertionAsync(() => comp.Instance.Value.Should().Be(123.45M));
            numericField.Instance.ReadText.Should().Be("123.45");
            numericField.Instance.GetState(x => x.Culture).Name.Should().Be("");
        }

        /// <summary>
        /// A field without a Culture under a comma-decimal UI culture renders its first frame with the invariant dot decimal separator.
        /// </summary>
        [Test]
        [SetCulture("de-DE")]
        [SetUICulture("de-DE")]
        public void NumericField_DefaultCommaDecimalCulture_FirstRender_UsesInvariantText()
        {
            var comp = Context.Render<MudNumericField<double>>(parameters => parameters
                .Add(p => p.Value, 1.5));

            comp.Instance.ReadText.Should().Be("1.5");
            comp.Find("input").GetAttribute("value").Should().Be("1.5");
            comp.Instance.GetState(x => x.Culture).Should().BeSameAs(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Blurring a field without a Culture under a comma-decimal UI culture without typing keeps its value instead of re-parsing "1,5" as 15.
        /// </summary>
        [Test]
        [SetCulture("de-DE")]
        [SetUICulture("de-DE")]
        public async Task NumericField_DefaultCommaDecimalCulture_BlurWithoutTyping_KeepsValue()
        {
            var comp = Context.Render<MudNumericField<double>>(parameters => parameters
                .Add(p => p.Value, 1.5));

            await comp.Find("input").BlurAsync(new FocusEventArgs());

            comp.Instance.ReadValue.Should().Be(1.5);
            comp.Instance.ReadText.Should().Be("1.5");
            comp.Find("input").GetAttribute("value").Should().Be("1.5");
        }

        /// <summary>
        /// Typing a dot decimal into a field without a Culture under a comma-decimal UI culture parses it with the invariant culture.
        /// </summary>
        [Test]
        [SetCulture("de-DE")]
        [SetUICulture("de-DE")]
        public async Task NumericField_DefaultCommaDecimalCulture_ParsesTypedDotDecimal()
        {
            var comp = Context.Render<MudNumericField<double>>();

            await comp.Find("input").ChangeAsync("12.5");
            await comp.Find("input").BlurAsync(new FocusEventArgs());

            comp.Instance.ReadValue.Should().Be(12.5);
            comp.Instance.ReadText.Should().Be("12.5");
        }

        /// <summary>
        /// Stepping a field without a Culture under a comma-decimal UI culture keeps the invariant dot decimal separator before and after the step.
        /// </summary>
        [Test]
        [SetCulture("de-DE")]
        [SetUICulture("de-DE")]
        public async Task NumericField_DefaultCommaDecimalCulture_ArrowUp_KeepsInvariantFormatting()
        {
            var comp = Context.Render<MudNumericField<double>>(parameters => parameters
                .Add(p => p.Value, 1.5));

            comp.Instance.ReadText.Should().Be("1.5");

            await comp.Find("input").KeyDownAsync(new KeyboardEventArgs { Key = "ArrowUp", Type = "keydown" });

            comp.Instance.ReadValue.Should().Be(2.5);
            comp.Instance.ReadText.Should().Be("2.5");
        }

        /// <summary>
        /// A ColorPicker-style alpha field without a Culture under a comma-decimal UI culture keeps 0.5 on blur instead of clamping a re-parsed 5 to 1.
        /// </summary>
        [Test]
        [SetCulture("de-DE")]
        [SetUICulture("de-DE")]
        public async Task NumericField_DefaultCommaDecimalCulture_AlphaField_BlurWithoutTyping_KeepsValue()
        {
            var comp = Context.Render<MudNumericField<double>>(parameters => parameters
                .Add(p => p.Value, 0.5)
                .Add(p => p.Min, 0)
                .Add(p => p.Max, 1)
                .Add(p => p.Step, 0.01));

            await comp.Find("input").BlurAsync(new FocusEventArgs());

            comp.Instance.ReadValue.Should().Be(0.5);
            comp.Instance.ReadText.Should().Be("0.5");
        }

        /// <summary>
        /// A field without a Culture under the en-US UI culture keeps its dot-decimal formatting, parsing, and stepping.
        /// </summary>
        [Test]
        [SetCulture("en-US")]
        [SetUICulture("en-US")]
        public Task NumericField_DefaultDotDecimalCulture_BehaviorUnchanged() => AssertDotDecimalDefaultCultureBehavior();

        /// <summary>
        /// A field without a Culture under the invariant UI culture keeps its dot-decimal formatting, parsing, and stepping.
        /// </summary>
        [Test]
        public Task NumericField_DefaultInvariantCulture_BehaviorUnchanged() => AssertDotDecimalDefaultCultureBehavior();

        /// <summary>
        /// Asserts that a field without a Culture formats, survives a blur without typing, parses typed text, and steps with a dot decimal separator.
        /// </summary>
        private async Task AssertDotDecimalDefaultCultureBehavior()
        {
            var comp = Context.Render<MudNumericField<double>>(parameters => parameters
                .Add(p => p.Value, 1.5));

            comp.Instance.ReadText.Should().Be("1.5");

            await comp.Find("input").BlurAsync(new FocusEventArgs());
            comp.Instance.ReadValue.Should().Be(1.5);
            comp.Instance.ReadText.Should().Be("1.5");

            await comp.Find("input").KeyDownAsync(new KeyboardEventArgs { Key = "ArrowUp", Type = "keydown" });
            comp.Instance.ReadValue.Should().Be(2.5);
            comp.Instance.ReadText.Should().Be("2.5");

            await comp.Find("input").ChangeAsync("12.5");
            await comp.Find("input").BlurAsync(new FocusEventArgs());
            comp.Instance.ReadValue.Should().Be(12.5);
            comp.Instance.ReadText.Should().Be("12.5");
        }

        /// <summary>
        /// A Culture supplied by the parent after the first render replaces the invariant default.
        /// </summary>
        [Test]
        [SetCulture("de-DE")]
        [SetUICulture("de-DE")]
        public async Task NumericField_DefaultCommaDecimalCulture_CultureSetLater_Wins()
        {
            var comp = Context.Render<MudNumericField<double>>(parameters => parameters
                .Add(p => p.Value, 1.5));

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.Culture, CultureInfo.GetCultureInfo("de-DE")));

            comp.Instance.GetState(x => x.Culture).Name.Should().Be("de-DE");
            comp.Instance.ReadText.Should().Be("1,5");
        }

        /// <summary>
        /// A Format without a Culture keeps the UI culture, so the invariant default only applies to fully unconfigured fields.
        /// </summary>
        [Test]
        [SetCulture("de-DE")]
        [SetUICulture("de-DE")]
        public void NumericField_DefaultCommaDecimalCulture_FormatWithoutCulture_UsesUiCulture()
        {
            var comp = Context.Render<MudNumericField<double>>(parameters => parameters
                .Add(p => p.Value, 1.5)
                .Add(p => p.Format, "F2"));

            comp.Instance.GetState(x => x.Culture).Name.Should().Be("de-DE");
            comp.Instance.ReadText.Should().Be("1,50");
        }

        /// <summary>
        /// A static server render of a field without a Culture under a comma-decimal UI culture emits invariant text, because the culture is chosen before the first render.
        /// </summary>
        [Test]
        [SetCulture("de-DE")]
        [SetUICulture("de-DE")]
        public async Task NumericField_DefaultCommaDecimalCulture_StaticRender_UsesInvariantText()
        {
            await using var htmlRenderer = new HtmlRenderer(Context.Services, NullLoggerFactory.Instance);

            var html = await htmlRenderer.Dispatcher.InvokeAsync(async () =>
            {
                var output = await htmlRenderer.RenderComponentAsync<MudNumericField<double>>(ParameterView.FromDictionary(new Dictionary<string, object>
                {
                    [nameof(MudNumericField<double>.Value)] = 1.5,
                }));

                return output.ToHtmlString();
            });

            html.Should().Contain("value=\"1.5\"");
            html.Should().NotContain("value=\"1,5\"");
        }

        [Test]
        [SetUICulture("ru-RU")]
        public async Task Should_apply_explicit_current_ui_culture()
        {
            var comp = Context.Render<MudNumericField<decimal>>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.GetCultureInfo("ru-RU")));

            await comp.Find("input").ChangeAsync("123,45");
            await comp.Find("input").BlurAsync();

            await comp.WaitForAssertionAsync(() => comp.Instance.ReadValue.Should().Be(123.45M));
            comp.Instance.ReadText.Should().Be("123,45");
            comp.Instance.Culture.Name.Should().Be("ru-RU");
        }

        [Test]
        [SetUICulture("ru-RU")]
        public async Task Format_should_use_default_culture()
        {
            var comp = Context.Render<MudNumericField<decimal>>(parameters => parameters
                                .Add(p => p.Format, "N3"));

            await comp.Find("input").ChangeAsync("123,45");
            await comp.Find("input").BlurAsync();

            await comp.WaitForAssertionAsync(() => comp.Instance.ReadValue.Should().Be(123.45M));
            comp.Instance.ReadText.Should().Be("123,450");
            comp.Instance.Culture.Name.Should().Be("ru-RU");
        }

        [Test]
        [SetUICulture("ru-RU")]
        public async Task Pattern_should_use_default_culture()
        {
            var comp = Context.Render<MudNumericField<decimal>>(parameters => parameters
                                .Add(p => p.Pattern, "[0-9,.\\-]"));

            await comp.Find("input").ChangeAsync("123,45");
            await comp.Find("input").BlurAsync();

            await comp.WaitForAssertionAsync(() => comp.Instance.ReadValue.Should().Be(123.45M));
            comp.Instance.ReadText.Should().Be("123,45");
            comp.Instance.GetState(x => x.Culture).Name.Should().Be("ru-RU");
        }

        [Test]
        [SetUICulture("ru-RU")]
        public async Task Should_apply_defined_culture()
        {
            var comp = Context.Render<NumericFieldCultureTest>();
            IElement Immediate() => comp.Find("#immediate");
            IElement NotImmediate() => comp.Find("#notImmediate");

            //german
            await NotImmediate().ChangeAsync("1.234,56");
            await NotImmediate().BlurAsync();
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldNotImmediate.ReadText.Should().Be("1.234,56"));
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldNotImmediate.ReadValue.Should().Be(1234.56));
            comp.Instance.FieldNotImmediate.Culture.Name.Should().Be("de-DE");

            // English
            await Immediate().InputAsync("1234.56");
            await Immediate().BlurAsync();
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldImmediate.ReadText.Should().Be("1,234.56"));
            await comp.WaitForAssertionAsync(() => comp.Instance.FieldImmediate.ReadValue.Should().Be(1234.56));
            comp.Instance.FieldImmediate.Culture.Name.Should().Be("en-US");
        }

        [Test]
        [SetUICulture("ru-RU")]
        public async Task Format_should_use_defined_culture()
        {
            var comp = Context.Render<MudNumericField<decimal>>(parameters => parameters
                                .Add(p => p.Format, "N3")
                                .Add(p => p.Culture, CultureInfo.GetCultureInfo("en-US")));

            await comp.Find("input").ChangeAsync("123.45");
            await comp.Find("input").BlurAsync();

            await comp.WaitForAssertionAsync(() => comp.Instance.ReadValue.Should().Be(123.45M));
            comp.Instance.ReadText.Should().Be("123.450");
            comp.Instance.Culture.Name.Should().Be("en-US");
        }

        [Test]
        [SetUICulture("ru-RU")]
        public async Task Pattern_should_use_defined_culture()
        {
            var comp = Context.Render<MudNumericField<decimal>>(parameters => parameters
                                .Add(p => p.Pattern, "[0-9,.\\-]")
                                .Add(p => p.Culture, CultureInfo.GetCultureInfo("en-US")));

            await comp.Find("input").ChangeAsync("123.45");
            await comp.Find("input").BlurAsync();

            await comp.WaitForAssertionAsync(() => comp.Instance.ReadValue.Should().Be(123.45M));
            comp.Instance.ReadText.Should().Be("123.45");
            comp.Instance.Culture.Name.Should().Be("en-US");
        }

        [Test]
        public void Should_render_conversion_error_message()
        {
            var comp = Context.Render<MudNumericField<int>>(parameters => parameters
                .Add(p => p.ErrorId, "error-id")
                .Add(p => p.Text, "not a number")
                .Add(p => p.Converter, new DummyErrorConverter()));

            comp.Instance.ConversionErrorMessage.Should().NotBeNullOrEmpty();
            comp.Find("#error-id").InnerHtml.Should().Be(comp.Instance.ConversionErrorMessage);
            comp.Find("input").GetAttribute("aria-describedby").Should().Be("error-id");
            comp.Find("input").GetAttribute("aria-invalid").Should().Be("true");
        }

        [TestCase(Adornment.Start)]
        [TestCase(Adornment.End)]
        public void Should_render_aria_label_for_adornment_if_provided(Adornment adornment)
        {
            var ariaLabel = "the aria label";
            var comp = Context.Render<MudNumericField<int>>(parameters => parameters
                .Add(p => p.Adornment, adornment)
                .Add(p => p.AdornmentIcon, Icons.Material.Filled.Accessibility)
                .Add(p => p.AdornmentAriaLabel, ariaLabel));

            comp.Find(".mud-input-adornment-icon").Attributes.GetNamedItem("aria-label")!.Value.Should().Be(ariaLabel);
        }

#nullable enable
        /// <summary>
        /// Verifies that a numeric field with various configurations renders the expected <c>aria-describedby</c> attribute.
        /// </summary>
        // no helpers, validates error id is present when error is present
        [TestCase(false, false)]
        // with helper text, helper element should only be present when there is no error
        [TestCase(false, true)]
        // with user helper id, helper id should always be present
        [TestCase(true, false)]
        // with user helper id and helper text, should always favour user helper id
        [TestCase(true, true)]
        public async Task Should_pass_various_aria_describedby_tests(
            bool withUserHelperId,
            bool withHelperText)
        {
            var inputId = "input-id";
            var helperId = withUserHelperId ? "user-helper-id" : null;
            var helperText = withHelperText ? "helper text" : null;
            var errorId = "error-id";
            var errorText = "error text";
            var inputSelector = "input";
            var firstExpectedAriaDescribedBy = withUserHelperId
                ? helperId
                : withHelperText
                    ? $"{inputId}-helper-text"
                    : null;

            var comp = Context.Render<MudNumericField<string>>(parameters => parameters
                .Add(p => p.InputId, inputId)
                .Add(p => p.HelperId, helperId)
                .Add(p => p.HelperText, helperText)
                .Add(p => p.Error, false)
                .Add(p => p.ErrorId, errorId)
                .Add(p => p.ErrorText, errorText));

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
#nullable disable

        /// <summary>
        /// Test that reset method clears conversion errors.
        /// </summary>
        [Test]
        public async Task NumericFieldConverterErrorReset()
        {
            var comp = Context.Render<MudNumericField<int>>();
            var numericField = comp.Instance;

            // insert an invalid int number, greater then maximum int value
            await comp.FindAll("input").First().ChangeAsync("2147483648");
            await comp.FindAll("input").First().BlurAsync();

            // conversion is not possible and conversion error is set
            await comp.WaitForAssertionAsync(() =>
            {
                numericField.ReadValue.Should().Be(0);
                numericField.HasErrors.Should().Be(true);
                numericField.ConversionError.Should().Be(true);
                numericField.ConversionErrorMessage.Should().NotBeNullOrEmpty();
            });

            // reset the field
            await comp.InvokeAsync(numericField.ResetAsync);

            // conversion error is cleared
            await comp.WaitForAssertionAsync(() =>
            {
                numericField.ReadValue.Should().Be(0);
                numericField.HasErrors.Should().Be(false);
                numericField.ConversionError.Should().Be(false);
                numericField.ConversionErrorMessage.Should().BeNull();
            });
        }

        [Test]
        public void AutoFocus_ShouldFocusWithoutScrolling()
        {
            Context.Render<MudNumericField<int>>(parameters => parameters
                .Add(p => p.AutoFocus, true));

            var focusInvocation = Context.JSInterop.Invocations["Blazor._internal.domWrapper.focus"].Single();
            var preventScroll = focusInvocation.Arguments.OfType<bool>().Single();
            preventScroll.Should().BeTrue();
        }

        [Test]
        public async Task FocusAsync_ShouldFocusWithScrolling()
        {
            var comp = Context.Render<MudNumericField<int>>();

            await comp.InvokeAsync(async () => await comp.Instance.FocusAsync());

            var focusInvocation = Context.JSInterop.Invocations["Blazor._internal.domWrapper.focus"].Single();
            var preventScroll = focusInvocation.Arguments.OfType<bool>().Single();
            preventScroll.Should().BeFalse();
        }
    }
}
