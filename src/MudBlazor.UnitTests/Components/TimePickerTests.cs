using System.Globalization;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor.Services;
using MudBlazor.UnitTests.TestComponents.TimePicker;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components
{
    [TestFixture]
    public class TimePickerTests : BunitTest
    {
        /// <summary>
        /// A custom time separator controls display, while both local and invariant pasted values are accepted.
        /// </summary>
        [Test]
        public void TimeConverter_AcceptsLocalAndInvariantInput()
        {
            var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            culture.DateTimeFormat.TimeSeparator = ".";
            var converter = new TimeSpanConverter { Culture = () => culture };
            var time = new TimeSpan(17, 45, 0);

            converter.Convert(time).Should().Be("17.45");
            converter.ConvertBack("17.45").Should().Be(time);
            converter.ConvertBack("17:45").Should().Be(time);
            converter.ConvertBack("05:45 PM").Should().Be(time);
        }

        public async Task<IRenderedComponent<SimpleTimePickerTest>> OpenPicker(Action<ComponentParameterCollectionBuilder<SimpleTimePickerTest>> parameterBuilder = null)
        {
            IRenderedComponent<SimpleTimePickerTest> comp;
            if (parameterBuilder is null)
            {
                comp = Context.Render<SimpleTimePickerTest>();
            }
            else
            {
                comp = Context.Render<SimpleTimePickerTest>(parameterBuilder);
            }

            // should not be open
            comp.FindAll("div.mud-picker-open").Count.Should().Be(0);
            // click to to open menu
            await comp.Find("input").ClickAsync();
            // now its open
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));
            comp.FindAll("div.mud-picker-open").Count.Should().Be(1);
            return comp;
        }

        [Test]
        public void TimePickerOpenButtonDefaultAriaLabel()
        {
            var comp = Context.Render<MudTimePicker>();
            var openButton = comp.Find(".mud-input-adornment button");
            openButton.Attributes.GetNamedItem("aria-label")?.Value.Should().Be("Open");
        }

        [Test]
        public async Task TimePicker_Should_Clear()
        {
            var comp = Context.Render<MudTimePicker>();
            // select elements needed for the test
            var picker = comp.Instance;
            picker.ReadOnly.Should().Be(false);
            picker.Text.Should().Be(null);
            picker.ReadValue.Should().Be(null);
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.Clearable, true)
                .Add(p => p.Time, new TimeSpan(637940935730000000)));
            picker.ReadValue.Should().Be(new TimeSpan(637940935730000000));
            picker.Text.Should().Be(new TimeSpan(637940935730000000).ToIsoString());

            await comp.Find(".mud-input-clear-button").ClickAsync(); //clear the input

            picker.Text.Should().Be(""); //ensure the text and time are reset. Note this is an empty string rather than null due to how the reset works internally
            picker.ReadValue.Should().Be(null);
        }

        /// <summary>
        /// A programmatic clear leaves Text as an empty string, because TimeSpanConverter converts null to string.Empty where the date converter yields null.
        /// </summary>
        [Test]
        public async Task TimePicker_ClearAsync_ShouldLeaveEmptyText()
        {
            var comp = Context.Render<MudTimePicker>(parameters => parameters.Add(p => p.Time, new TimeSpan(10, 30, 0)));
            var picker = comp.Instance;
            picker.Text.Should().Be("10:30");

            await comp.InvokeAsync(() => picker.ClearAsync());

            picker.ReadValue.Should().BeNull();
            picker.Text.Should().Be("");
        }

        /// <summary>
        /// Setting Time to null clears text that failed to convert, which is the only way out of the conversion error.
        /// </summary>
        [Test]
        public async Task TimePicker_ShouldClearInvalidText_WhenTimeSetNull()
        {
            var comp = Context.Render<MudTimePicker>();
            var picker = comp.Instance;
            picker.Text.Should().Be(null);
            picker.ReadValue.Should().Be(null);

            const string Invalid = "INVALID_TIME";
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Text, Invalid));
            picker.ReadValue.Should().Be(null);
            picker.Text.Should().Be(Invalid);

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Time, null));

            // TimeSpanConverter converts null to string.Empty, where the date converter would yield null.
            picker.ReadValue.Should().Be(null);
            picker.Text.Should().Be("");
        }

        /// <summary>
        /// ClearAsync also clears text that failed to convert, even though the value was already null.
        /// </summary>
        [Test]
        public async Task TimePicker_ClearAsync_ShouldClearInvalidText()
        {
            const string Invalid = "INVALID_TIME";
            var comp = Context.Render<MudTimePicker>(parameters => parameters.Add(p => p.Text, Invalid));
            var picker = comp.Instance;
            picker.Text.Should().Be(Invalid);
            picker.ReadValue.Should().Be(null);

            await comp.InvokeAsync(() => picker.ClearAsync());

            picker.Text.Should().Be("");
        }

        [Test]
        public async Task Open_ClickOutside_CheckClosed()
        {
            var comp = await OpenPicker();
            // clicking outside to close
            await comp.Find("div.mud-overlay").ClickAsync();
            // should not be open any more
            // should not be open any more
            comp.FindAll("div.mud-picker-open").Count.Should().Be(0);
        }

        [Test]
        public async Task Change_24hrsTo12Hours_CheckHours()
        {
            var comp = await OpenPicker();
            var picker = comp.Instance;
            var underlyingPicker = comp.FindComponent<MudTimePicker>();
            // count hours
            underlyingPicker.Instance.AmPm.Should().Be(false);
            comp.FindAll("div.mud-hour").Count.Should().Be(24);
            // change to 12 hour

            await underlyingPicker.SetParametersAndRenderAsync(x => x.Add(p =>
                p.AmPm, true));

            // count hours
            underlyingPicker.Instance.AmPm.Should().Be(true);
            comp.FindAll("div.mud-hour").Count.Should().Be(12);
        }

        [Test]
        [TestCase(false, "", "17:45")]          // 24-hour default
        [TestCase(true, "", "05:45 PM")]         // 12-hour default when AmPm is on
        [TestCase(false, "hh.mm tt", "05.45 PM")] // a custom TimeFormat overrides the AmPm-derived default
        [TestCase(true, "HH-mm", "17-45")]
        public void TimePicker_FormatsInputValue(bool amPm, string timeFormat, string expected)
        {
            var comp = Context.Render<MudTimePicker>(parameters => parameters
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.AmPm, amPm)
                .Add(x => x.TimeFormat, timeFormat)
                .Add(x => x.Time, new TimeSpan(17, 45, 0)));

            comp.Find("input").GetAttribute("value").Should().Be(expected);
        }

        /// <summary>
        /// A parent assigning Time shows the new time without raising TimeChanged (#10834).
        /// </summary>
        [Test]
        public async Task TimeChanged_NotRaised_WhenParentSetsTime()
        {
            var changedCount = 0;
            var comp = Context.Render<MudTimePicker>(parameters => parameters
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.TimeChanged, (TimeSpan? _) => changedCount++)
                .Add(x => x.Time, new TimeSpan(9, 15, 0)));

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Time, new TimeSpan(17, 45, 0)));

            comp.Find("input").GetAttribute("value").Should().Be("17:45");
            changedCount.Should().Be(0);
        }

        [Test]
        [TestCase(OpenTo.Hours, "minute")]
        [TestCase(OpenTo.Minutes, "hour")]
        public async Task OpenTo_ShowsRequestedDial_HidesOther(OpenTo openTo, string hiddenDial)
        {
            var comp = await OpenPicker(parameters => parameters.Add(x => x.OpenTo, openTo));

            comp.FindAll($"div.mud-time-picker-{hiddenDial}.mud-time-picker-dial-hidden").Count.Should().Be(1);
        }

        [Test]
        public async Task OpenToHours_ChangeTo_Minutes_ReOpen_CheckStillHours()
        {
            var comp = await OpenPicker(parameters => parameters.Add(x => x.OpenTo, OpenTo.Hours));
            // Are minutes hidden
            comp.FindAll("div.mud-time-picker-minute.mud-time-picker-dial-hidden").Count.Should().Be(1);
            // click on the minutes input
            await comp.FindAll("button.mud-timepicker-button")[1].ClickAsync();
            // the view switched to minutes, so the hour dial is now the hidden one
            comp.FindAll("div.mud-time-picker-hour.mud-time-picker-dial-hidden").Count.Should().Be(1);
            // clicking outside to close
            await comp.Find("div.mud-overlay").ClickAsync();
            // should not be open
            comp.FindAll("div.mud-picker-open").Count.Should().Be(0);
            await comp.FindAll("input")[0].ClickAsync();
            // Are hours displayed
            comp.FindAll("div.mud-time-picker-minute.mud-time-picker-dial-hidden").Count.Should().Be(1);
        }

        // Normal defers to OpenTo (default Hours); OnlyHours/OnlyMinutes force their single dial.
        [Test]
        [TestCase(TimeEditMode.Normal, "minute")]
        [TestCase(TimeEditMode.OnlyHours, "minute")]
        [TestCase(TimeEditMode.OnlyMinutes, "hour")]
        public async Task TimeEditMode_ShowsOnlyEditableDial(TimeEditMode mode, string hiddenDial)
        {
            var comp = await OpenPicker(parameters => parameters.Add(x => x.TimeEditMode, mode));

            comp.FindAll($"div.mud-time-picker-{hiddenDial}.mud-time-picker-dial-hidden").Count.Should().Be(1);
        }

        [Test]
        public async Task ChangeToMinutes_FromHours_CheckHoursHidden()
        {
            var comp = await OpenPicker();
            // click on the minutes input
            await comp.FindAll("button.mud-timepicker-button")[1].ClickAsync();
            // Are minutes displayed
            comp.FindAll("div.mud-time-picker-hour.mud-time-picker-dial-hidden").Count.Should().Be(1);
        }

        [Test]
        public async Task InputStringValues_CheckParsing()
        {
            var comp = Context.Render<MudTimePicker>();
            var picker = comp.Instance;

            // valid time
            await comp.Find("input").ChangeAsync("23:02");
            picker.TimeIntermediate.Should().Be(new TimeSpan(23, 2, 0));
            picker.ConversionError.Should().BeFalse();
            picker.ConversionErrorMessage.Should().BeNull();
            // empty string equals null TimeSpan?
            await comp.Find("input").ChangeAsync("");
            picker.TimeIntermediate.Should().BeNull();
            picker.ConversionError.Should().BeFalse();
            picker.ConversionErrorMessage.Should().BeNull();
            // invalid time (format, AmPm)
            await comp.Find("input").ChangeAsync("09:o6 AM");
            picker.TimeIntermediate.Should().BeNull();
            picker.ConversionError.Should().BeTrue();
            picker.ConversionErrorMessage.Should().Be("Not a valid time span");
            comp.Find("input").GetAttribute("aria-invalid").Should().Be("true");
            // invalid time (overflow, AmPm)
            await comp.Find("input").ChangeAsync("13:45 AM");
            picker.TimeIntermediate.Should().BeNull();
            picker.ConversionError.Should().BeTrue();
            picker.ConversionErrorMessage.Should().Be("Not a valid time span");
            // invalid time (format)
            await comp.Find("input").ChangeAsync("2o:32");
            picker.TimeIntermediate.Should().BeNull();
            picker.ConversionError.Should().BeTrue();
            picker.ConversionErrorMessage.Should().Be("Not a valid time span");
            // invalid time (overflow)
            await comp.Find("input").ChangeAsync("25:06");
            picker.TimeIntermediate.Should().BeNull();
            picker.ConversionError.Should().BeTrue();
            picker.ConversionErrorMessage.Should().Be("Not a valid time span");
        }

        [Test]
        public async Task Open_Programmatically_CheckOpen_Close_Programmatically_CheckClosed()
        {
            var comp = Context.Render<SimpleTimePickerTest>();
            comp.FindAll("div.mud-picker-content").Count.Should().Be(0);
            // clicking the button should open the picker
            await comp.Instance.Open();
            comp.FindAll("div.mud-picker-content").Count.Should().Be(1);
            // closing programmatically
            await comp.Instance.Close();
            comp.FindAll("div.mud-picker-content").Count.Should().Be(0);
        }

        [Test]
        public async Task TimePicker_KeyboardNavigation()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var comp = Context.Render<SimpleTimePickerTest>();
            var timePickerComponent = comp.FindComponent<MudTimePicker>();
            var timePicker = timePickerComponent.Instance;

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "Escape", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = " ", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowUp", AltKey = true, Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowDown", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowUp", AltKey = true, Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0));

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Time, new TimeSpan(02, 00, 00)));
            await comp.WaitForAssertionAsync(() => comp.Instance.Time.Should().Be(new TimeSpan(02, 00, 00)));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowUp", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowDown", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => timePicker.TimeIntermediate.Should().Be(new TimeSpan(01, 00, 00)));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowUp", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => timePicker.TimeIntermediate.Should().Be(new TimeSpan(02, 00, 00)));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowLeft", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => timePicker.TimeIntermediate.Should().Be(new TimeSpan(01, 59, 00)));
            //Enter keys submit, so time should only change with enter
            await comp.WaitForAssertionAsync(() => timePicker.ReadValue.Should().Be(new TimeSpan(02, 00, 00)));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => timePicker.ReadValue.Should().Be(new TimeSpan(01, 59, 00)));
            //If Open is false, arrowkeys should now change TimeIntermediate
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowRight", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => timePicker.ReadValue.Should().Be(new TimeSpan(01, 59, 00)));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = " ", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowRight", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => timePicker.TimeIntermediate.Should().Be(new TimeSpan(02, 00, 00)));
            //Escape key should turn last submitted time
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "Escape", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => timePicker.TimeIntermediate.Should().Be(new TimeSpan(01, 59, 00)));
            await comp.WaitForAssertionAsync(() => timePicker.ReadValue.Should().Be(new TimeSpan(01, 59, 00)));
            //Space key should also submit
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = " ", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowRight", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = " ", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => timePicker.TimeIntermediate.Should().Be(new TimeSpan(02, 00, 00)));
            await comp.WaitForAssertionAsync(() => timePicker.ReadValue.Should().Be(new TimeSpan(02, 00, 00)));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = " ", CtrlKey = true, Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowRight", CtrlKey = true, Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => timePicker.TimeIntermediate.Should().Be(new TimeSpan(03, 00, 00)));

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Time, new TimeSpan(03, 56, 00)));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowRight", ShiftKey = true, Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => timePicker.TimeIntermediate.Should().Be(new TimeSpan(04, 01, 00)));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowLeft", ShiftKey = true, Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => timePicker.TimeIntermediate.Should().Be(new TimeSpan(03, 56, 00)));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowLeft", CtrlKey = true, Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => timePicker.TimeIntermediate.Should().Be(new TimeSpan(02, 56, 00)));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowLeft", ShiftKey = true, Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => timePicker.TimeIntermediate.Should().Be(new TimeSpan(02, 51, 00)));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowRight", ShiftKey = true, Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => timePicker.TimeIntermediate.Should().Be(new TimeSpan(02, 56, 00)));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowUp", ShiftKey = true, Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => timePicker.TimeIntermediate.Should().Be(new TimeSpan(07, 56, 00)));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowDown", ShiftKey = true, Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => timePicker.TimeIntermediate.Should().Be(new TimeSpan(02, 56, 00)));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "Backspace", CtrlKey = true, ShiftKey = true, Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => timePicker.TimeIntermediate.Should().Be(null));
            await comp.WaitForAssertionAsync(() => timePicker.ReadValue.Should().Be(null));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "Escape", Type = "keydown", }));
            //When its disabled, keys should not work
            await timePickerComponent.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Disabled, true));

            await timePicker.FocusAsync();
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "Escape", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0));
        }

        /// <summary>
        /// Delete clears a closed, non-editable Clearable time picker, since its clear button is not a tab stop (#10568).
        /// </summary>
        [Test]
        public async Task TimePicker_DeleteKey_ClearsClosedClearablePicker()
        {
            var keys = Context.AddKeyInterceptorService();
            var timeChanges = new List<TimeSpan?>();
            var comp = Context.Render<MudTimePicker>(p => p
                .Add(x => x.Clearable, true)
                .Add(x => x.Time, new TimeSpan(14, 30, 0))
                .Add(x => x.TimeChanged, time => timeChanges.Add(time)));

            await comp.InvokeAsync(() => keys.OnKeyDown(comp.Instance.ElementId, new KeyboardEventArgs { Key = "Delete", Type = "keydown" }));

            comp.Instance.Time.Should().BeNull();
            timeChanges.Should().ContainSingle().Which.Should().BeNull();
            comp.Find("input").GetAttribute("value").Should().BeNullOrEmpty();
        }

        /// <summary>
        /// Regression test for the PR #13328 review: the Time parameter setter is suppressed so a
        /// parameter-driven value does not touch the picker, but a genuine user submit (Enter) must still
        /// mark the picker Touched and fire MudForm.FieldChanged.
        /// </summary>
        [Test]
        public async Task TimePicker_UserSubmit_TouchesAndFiresFieldChanged()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var comp = Context.Render<FormTimePickerSubmitTest>();
            var timePicker = comp.FindComponent<MudTimePicker>().Instance;

            timePicker.Touched.Should().BeFalse();
            comp.Instance.FormFieldChangedEventArgs.Should().BeNull();

            // Open the picker and change the time with the keyboard.
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs { Key = "Enter", Type = "keydown" }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs { Key = "ArrowUp", Type = "keydown" }));
            await comp.WaitForAssertionAsync(() => timePicker.TimeIntermediate.Should().NotBeNull());

            // Submit the user-picked time.
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs { Key = "Enter", Type = "keydown" }));

            await comp.WaitForAssertionAsync(() => timePicker.Touched.Should().BeTrue());
            comp.Instance.FormFieldChangedEventArgs.Should().NotBeNull();
        }

        /// <summary>
        /// An editable time picker opens on Alt+ArrowDown, as in the APG combobox pattern, instead of turning its hour back.
        /// </summary>
        [Test]
        public async Task Editable_AltArrowDown_OpensWithoutChangingHour()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudTimePicker>(parameters => parameters
                .Add(x => x.Editable, true)
                .Add(x => x.Time, new TimeSpan(10, 0, 0)));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(comp.Instance.ElementId, new KeyboardEventArgs { Key = "ArrowDown", AltKey = true, Type = "keydown" }));

            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(1));
            comp.Instance.TimeIntermediate.Should().Be(new TimeSpan(10, 0, 0));
        }

        /// <summary>
        /// A time picker with a label should auto-generate an id and use that id on the input element and the label's for attribute.
        /// </summary>
        [Test]
        public void TimePickerWithLabel_Should_GenerateIdForInputAndAccompanyingLabel()
        {
            var comp = Context.Render<MudTimePicker>(parameters
                => parameters.Add(p => p.Label, "Test Label"));

            comp.Find("input").Id.Should().NotBeNullOrEmpty();
            comp.Find("label").Attributes.GetNamedItem("for").Should().NotBeNull();
            comp.Find("label").Attributes.GetNamedItem("for")!.Value.Should().Be(comp.Find("input").Id);
        }

        /// <summary>
        /// A time picker with a label and UserAttributesId should use the UserAttributesId on the input element and the label's for attribute.
        /// </summary>
        [Test]
        public void TimePickerWithLabelAndUserAttributesId_Should_UseUserAttributesIdForInputAndAccompanyingLabel()
        {
            var expectedId = "test-id";
            var comp = Context.Render<MudTimePicker>(parameters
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

        [Test]
        public void TimePickerInputId()
        {
            var comp = Context.Render<SimpleTimePickerTest>(parameters => parameters
                .Add(c => c.InputId, "start-time"));

            comp.Find("input[id='start-time']").Should().NotBeNull();
        }

        [Test]
        public void TimePicker_CustomClearIcon_Should_BeRenderedInMarkup()
        {
            var comp = Context.Render<MudTimePicker>(parameters => parameters
                .Add(p => p.Time, new TimeSpan(10, 30, 0))
                .Add(p => p.Editable, true)
                .Add(p => p.Clearable, true)
                .Add(p => p.ClearIcon, Icons.Custom.Brands.MudBlazor));

            comp.Markup.Should().Contain(comp.Instance.ClearIcon);
        }

        /// <summary>
        /// The clock prevents the browser context menu, so it must register its own contextmenu listener.
        /// Until .NET 10, Blazor ignores a handler-less preventDefault unless some other contextmenu listener exists on the page.
        /// </summary>
        [Test]
        public async Task StaticClock_RegistersContextMenuListener()
        {
            var comp = Context.Render<MudTimePicker>(parameters => parameters
                .Add(p => p.PickerVariant, PickerVariant.Static));
            var clock = comp.Find(".mud-picker-time-clock-mask");

            clock.HasAttribute("blazor:oncontextmenu").Should().BeTrue();

            var contextMenu = async () => await clock.ContextMenuAsync(new MouseEventArgs { Button = 2 });

            await contextMenu.Should().NotThrowAsync();
        }

        /// <summary>
        /// The clock numbers render as plain elements with the classes and transform a MudText gave them, so no text component renders per number.
        /// </summary>
        [Test]
        public void StaticClock_RendersNumbersWithoutTextComponents()
        {
            var comp = Context.Render<MudTimePicker>(parameters => parameters
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.Time, new TimeSpan(14, 25, 0)));

            comp.FindComponents<MudText>().Select(text => text.Instance.Class ?? string.Empty).Should().NotContain(c => c.Contains("mud-clock-number"));

            var numbers = comp.FindAll(".mud-clock-number");
            numbers.Should().HaveCount(36);
            numbers.Should().AllSatisfy(number =>
            {
                number.TagName.Should().Be("P");
                number.GetAttribute("style").Should().StartWith("transform: translate(");
            });
            numbers.Single(n => n.TextContent == "14").ClassName.Should().Be("mud-typography mud-typography-body1 mud-clock-number mud-theme-primary");
            numbers.Single(n => n.TextContent == "13").ClassName.Should().Be("mud-typography mud-typography-body1 mud-clock-number");
            numbers.Single(n => n.TextContent == "02").ClassName.Should().Be("mud-typography mud-typography-body2 mud-clock-number");
            numbers.Single(n => n.TextContent == "25").ClassName.Should().Be("mud-typography mud-typography-body1 mud-clock-number");
        }

        [Test]
        public async Task StaticReadOnly_ShouldNotChangeTime()
        {
            var initialTime = new TimeSpan(10, 30, 0);
            var comp = Context.Render<MudTimePicker>(parameters => parameters
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.ReadOnly, true)
                .Add(p => p.Time, initialTime));
            var picker = comp.Instance;

            // Simulate clock stick interaction (as invoked from JS)
            await comp.InvokeAsync(() => picker.SelectTimeFromStick(5, false));

            // Time should remain unchanged because ReadOnly is true
            picker.Time.Should().Be(initialTime);
            picker.TimeIntermediate.Should().Be(initialTime);

            // SubmitAsync is likewise a no-op while ReadOnly
            await comp.InvokeAsync(picker.SubmitAsync);
            picker.Time.Should().Be(initialTime);
        }

        [Test]
        public async Task SelectTimeFromStick_IgnoresSentinelValue()
        {
            var comp = await OpenPicker(parameters => parameters.Add(x => x.Time, new TimeSpan(8, 20, 0)));
            var picker = comp.FindComponent<MudTimePicker>().Instance;

            // -1 signals that no stick was the event target; it must be a no-op.
            await comp.InvokeAsync(() => picker.SelectTimeFromStick(-1, false));

            picker.TimeIntermediate.Should().Be(new TimeSpan(8, 20, 0));
        }

        [Test]
        public async Task OnStickClick_OnHour_SwitchesToMinutesView_InNormalMode()
        {
            var comp = await OpenPicker(parameters => parameters.Add(x => x.OpenTo, OpenTo.Hours));
            var picker = comp.FindComponent<MudTimePicker>().Instance;

            // Picking an hour in Normal mode advances the dial to minutes.
            await comp.InvokeAsync(() => picker.OnStickClick(3));

            comp.FindAll("div.mud-time-picker-hour.mud-time-picker-dial-hidden").Count.Should().Be(1);
        }

        [Test]
        public async Task OnStickClick_OnMinute_SubmitsAndClosesPicker()
        {
            // ClosingDelay = 0 removes the post-commit close timer so the minute click commits and closes
            // deterministically, without depending on a timer settling (advancing a fake clock after the
            // commit races the timer registration and hangs under CI load).
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.OpenTo, OpenTo.Minutes)
                .Add(x => x.ClosingDelay, 0));
            var picker = comp.FindComponent<MudTimePicker>().Instance;

            await comp.InvokeAsync(() => picker.SelectTimeFromStick(20, false));

            await comp.InvokeAsync(() => picker.OnStickClick(20));

            await comp.WaitForAssertionAsync(() =>
            {
                picker.Time.Should().Be(new TimeSpan(0, 20, 0));
                comp.FindAll("div.mud-picker-open").Count.Should().Be(0);
            });
        }

        [Test]
        public async Task OnStickClick_OnHour_InOnlyHoursMode_SubmitsAndCloses()
        {
            // OnlyHours mode has nothing left to pick, so the hour click commits and closes. ClosingDelay = 0
            // removes the post-commit close timer so the close is deterministic, without depending on a timer
            // settling (advancing a fake clock after the commit races the timer registration and hangs).
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.OpenTo, OpenTo.Hours)
                .Add(x => x.TimeEditMode, TimeEditMode.OnlyHours)
                .Add(x => x.ClosingDelay, 0));
            var picker = comp.FindComponent<MudTimePicker>().Instance;

            await comp.InvokeAsync(() => picker.SelectTimeFromStick(9, false));

            await comp.InvokeAsync(() => picker.OnStickClick(9));

            await comp.WaitForAssertionAsync(() =>
            {
                picker.Time.Should().Be(new TimeSpan(9, 0, 0));
                comp.FindAll("div.mud-picker-open").Count.Should().Be(0);
            });
        }

        /// <summary>
        /// A clock pick reaches the bound Time and the input when the parent also handles TextChanged: https://github.com/MudBlazor/MudBlazor/issues/14423.
        /// </summary>
        [Test]
        public async Task OnStickClick_KeepsPickedTime_WhenParentHandlesTextChanged()
        {
            var comp = Context.Render<TimePickerTextChangedTest>(parameters => parameters
                .Add(x => x.ClosingDelay, 0));
            var picker = comp.FindComponent<MudTimePicker>();
            await comp.Find("input").ClickAsync();

            // The clock reports picks through JS interop rather than a DOM event, so no render batch holds back the parent's TextChanged re-render.
            // It runs at once, before TimeChanged has updated the Time it hands back.
            await comp.InvokeAsync(() => picker.Instance.SelectTimeFromStick(9, false));
            await comp.InvokeAsync(() => picker.Instance.OnStickClick(9));
            await comp.InvokeAsync(() => picker.Instance.SelectTimeFromStick(20, false));
            await comp.InvokeAsync(() => picker.Instance.OnStickClick(20));

            var input = comp.Instance.Inputs[0];
            input.Time.Should().Be(new TimeSpan(9, 20, 0));
            input.HasText.Should().BeTrue();
            picker.Instance.Text.Should().Be("09:20");
            comp.Find("input").GetAttribute("value").Should().Be("09:20");
        }

        [Test]
        public async Task LiteralText_WithBoundTime_DoesNotLoopOnSelection()
        {
            // #13439: a literal Text ("Broken") alongside a bound Time froze the page. The unparseable Text
            // was re-parsed to null on every render and pushed back through TimeChanged, fighting the bound
            // Time and spinning an infinite render loop. Picking a time must fire TimeChanged a bounded number
            // of times and leave the picked value in place.
            var comp = Context.Render<TimePickerTextLoopTest>();
            var picker = comp.Instance.Picker;

            // Pick an hour as the clock JS would; on a static picker this commits the time.
            await comp.InvokeAsync(() => picker.SelectTimeFromStick(10, false));

            comp.Instance.LoopGuardTripped.Should().BeFalse("a literal Text must not spin an infinite render loop");
            comp.Instance.TimeChangedCount.Should().BeLessThan(5);
            picker.Time.Should().Be(new TimeSpan(10, 0, 0));
        }

        [Test]
        [TestCase(7, 0)]   // rounds down to 0
        [TestCase(8, 15)]  // rounds up to 15
        [TestCase(22, 15)] // rounds down to 15
        [TestCase(23, 30)] // rounds up to 30
        [TestCase(58, 0)]  // rounds up to 60, which wraps back to 0
        public async Task MinuteSelectionStep_SnapsSelectedMinuteToInterval(int rawMinute, int expectedMinute)
        {
            // Static + no actions submits immediately, so the snapped value lands on Time.
            var comp = Context.Render<MudTimePicker>(parameters => parameters
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.OpenTo, OpenTo.Minutes)
                .Add(x => x.MinuteSelectionStep, 15));
            var picker = comp.Instance;

            await comp.InvokeAsync(() => picker.SelectTimeFromStick(rawMinute, false));

            picker.Time!.Value.Minutes.Should().Be(expectedMinute);
        }

        [Test]
        [TestCase(9, false, 9)]   // AM: 9 stays 9
        [TestCase(12, false, 0)]  // AM: 12 maps to 0
        [TestCase(3, true, 15)]   // PM: 3 maps to 15
        [TestCase(12, true, 12)]  // PM: 12 stays 12
        public async Task AmPm_ConvertsClickedHourTo24HourClock(int clickedHour, bool pm, int expectedHour24)
        {
            var startTime = pm ? new TimeSpan(13, 0, 0) : new TimeSpan(9, 0, 0);
            var comp = Context.Render<MudTimePicker>(parameters => parameters
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.AmPm, true)
                .Add(x => x.OpenTo, OpenTo.Hours)
                .Add(x => x.Time, startTime));
            var picker = comp.Instance;

            await comp.InvokeAsync(() => picker.SelectTimeFromStick(clickedHour, false));

            picker.Time!.Value.Hours.Should().Be(expectedHour24);
        }

        [Test]
        public async Task Toolbar_AmPmButtons_ToggleBetween12And24Hour()
        {
            var comp = Context.Render<MudTimePicker>(parameters => parameters
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.AmPm, true)
                .Add(x => x.Time, new TimeSpan(15, 30, 0)));
            var picker = comp.Instance;

            // Toolbar buttons are [0]=hours [1]=minutes [2]=AM [3]=PM.
            await comp.FindAll("button.mud-timepicker-button")[2].ClickAsync();
            picker.Time.Should().Be(new TimeSpan(3, 30, 0));

            await comp.FindAll("button.mud-timepicker-button")[3].ClickAsync();
            picker.Time.Should().Be(new TimeSpan(15, 30, 0));
        }

        [Test]
        public async Task Toolbar_HoursButton_SwitchesBackToHoursView()
        {
            var comp = await OpenPicker(parameters => parameters.Add(x => x.OpenTo, OpenTo.Minutes));
            // Starts on the minutes view, so the hour dial is hidden.
            comp.FindAll("div.mud-time-picker-hour.mud-time-picker-dial-hidden").Count.Should().Be(1);

            await comp.FindAll("button.mud-timepicker-button")[0].ClickAsync();

            // The hours toolbar button brings the hour dial back and hides the minute dial.
            comp.FindAll("div.mud-time-picker-minute.mud-time-picker-dial-hidden").Count.Should().Be(1);
        }

        [Test]
        public async Task PickerActions_WithAutoClose_CommitsTimeOnClockSelection()
        {
            var comp = Context.Render<AutoCompleteTimePickerTest>(parameters => parameters.Add(x => x.AutoClose, true));
            var picker = comp.Instance.Picker;
            await comp.InvokeAsync(() => picker.OpenAsync());

            // With PickerActions defined but AutoClose enabled, a clock selection commits without clicking OK.
            await comp.InvokeAsync(() => picker.SelectTimeFromStick(5, false));

            await comp.WaitForAssertionAsync(() => picker.Time.Should().Be(new TimeSpan(5, 45, 0)));
        }

        [Test]
        public async Task Tab_CommitsPendingTime()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var comp = Context.Render<SimpleTimePickerTest>(parameters => parameters.Add(x => x.Time, new TimeSpan(2, 0, 0)));
            var picker = comp.FindComponent<MudTimePicker>().Instance;

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(picker.ElementId, new KeyboardEventArgs { Key = " ", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(picker.ElementId, new KeyboardEventArgs { Key = "ArrowUp", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => picker.TimeIntermediate.Should().Be(new TimeSpan(3, 0, 0)));
            picker.Time.Should().Be(new TimeSpan(2, 0, 0));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(picker.ElementId, new KeyboardEventArgs { Key = "Tab", Type = "keydown", }));

            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0));
            await comp.WaitForAssertionAsync(() => picker.Time.Should().Be(new TimeSpan(3, 0, 0)));
            comp.Find("input").GetAttribute("value").Should().Be("03:00");
        }

        [Test]
        public async Task Tab_AfterEscape_DoesNotCommitDiscardedTime()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var comp = Context.Render<SimpleTimePickerTest>(parameters => parameters.Add(x => x.Time, new TimeSpan(2, 0, 0)));
            var picker = comp.FindComponent<MudTimePicker>().Instance;

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(picker.ElementId, new KeyboardEventArgs { Key = " ", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(picker.ElementId, new KeyboardEventArgs { Key = "ArrowUp", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => picker.TimeIntermediate.Should().Be(new TimeSpan(3, 0, 0)));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(picker.ElementId, new KeyboardEventArgs { Key = "Escape", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0));
            picker.Time.Should().Be(new TimeSpan(2, 0, 0));

            // Tabbing on through the closed picker must not resurrect the selection Escape threw away.
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(picker.ElementId, new KeyboardEventArgs { Key = "Tab", Type = "keydown", }));

            await comp.WaitForAssertionAsync(() => picker.Time.Should().Be(new TimeSpan(2, 0, 0)));
            comp.Find("input").GetAttribute("value").Should().Be("02:00");
        }

        [Test]
        public async Task Tab_WithPickerActions_DoesNotCommitPendingTime()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var comp = Context.Render<AutoCompleteTimePickerTest>();
            var picker = comp.Instance.Picker;
            await comp.InvokeAsync(() => picker.OpenAsync());

            await comp.InvokeAsync(() => picker.SelectTimeFromStick(5, false));
            await comp.WaitForAssertionAsync(() => picker.TimeIntermediate.Should().Be(new TimeSpan(5, 45, 0)));

            // PickerActions means the user commits explicitly with OK, so Tab must leave the value alone.
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(picker.ElementId, new KeyboardEventArgs { Key = "Tab", Type = "keydown", }));

            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0));
            picker.Time.Should().Be(new TimeSpan(0, 45, 0));
            comp.Find("input").GetAttribute("value").Should().Be("00:45");
        }

        /// <summary>
        /// Closing without accepting drops the picked time, so the picker opens on the saved time and accepting keeps it.
        /// </summary>
        [Test]
        [TestCase("Cancel")]
        [TestCase("Outside")]
        [TestCase("Alt+ArrowUp")]
        public async Task CloseWithoutAccepting_ReopensOnSavedTime(string closeWith)
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var comp = Context.Render<AutoCompleteTimePickerTest>();
            var picker = comp.Instance.Picker;
            var savedTime = new TimeSpan(0, 45, 0);

            await comp.InvokeAsync(() => picker.OpenAsync());
            await comp.InvokeAsync(() => picker.SelectTimeFromStick(5, false));
            comp.Find("button.mud-timepicker-button").TextContent.Should().Be("05");

            switch (closeWith)
            {
                case "Cancel":
                    await comp.FindAll("div.mud-picker-actions button")[1].ClickAsync();
                    break;
                case "Outside":
                    await comp.Find("div.mud-overlay").ClickAsync();
                    break;
                case "Alt+ArrowUp":
                    await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(picker.ElementId, new KeyboardEventArgs { Key = "ArrowUp", AltKey = true, Type = "keydown" }));
                    break;
            }

            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(picker.ElementId, new KeyboardEventArgs { Key = "ArrowDown", Type = "keydown" }));

            await comp.WaitForAssertionAsync(() => comp.Find("button.mud-timepicker-button").TextContent.Should().Be("00"));
            picker.TimeIntermediate.Should().Be(savedTime);

            await comp.Find("#theCloseButton").ClickAsync();

            picker.Time.Should().Be(savedTime);
        }

        /// <summary>
        /// Escape drops the picked time without saving, even when AutoClose saves each pick next to custom actions.
        /// Saving the time again would cut off its seconds.
        /// </summary>
        [Test]
        public async Task Escape_WithAutoCloseAndActions_DoesNotSave()
        {
            var keys = Context.AddKeyInterceptorService();
            var changes = new List<TimeSpan?>();
            var comp = Context.Render<MudTimePicker>(p => p
                .Add(x => x.Time, new TimeSpan(10, 20, 45))
                .Add(x => x.TimeChanged, changes.Add)
                .Add(x => x.AutoClose, true)
                .Add(x => x.PickerActions, _ => builder => builder.AddContent(0, "Cancel")));

            await PressAsync(comp, keys, "Enter");
            await PressAsync(comp, keys, "Escape");

            changes.Should().BeEmpty();
        }

        /// <summary>
        /// ArrowUp and ArrowDown in the text box of a closed editable picker don't change a time the user can't see.
        /// The next close would save it, and AutoClose with custom actions saved it at once.
        /// </summary>
        [TestCase("ArrowUp", false, false)]
        [TestCase("ArrowDown", false, false)]
        [TestCase("ArrowDown", true, false)]
        [TestCase("ArrowUp", false, true)]
        public async Task Editable_ArrowKeyWhileClosed_KeepsTime(string key, bool shift, bool autoCloseWithActions)
        {
            var keys = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var changes = new List<TimeSpan?>();
            var comp = Context.Render<MudTimePicker>(p => p
                .Add(x => x.Editable, true)
                .Add(x => x.Time, new TimeSpan(10, 20, 0))
                .Add(x => x.TimeChanged, changes.Add)
                .Add(x => x.AutoClose, autoCloseWithActions)
                .Add(x => x.PickerActions, autoCloseWithActions ? _ => builder => builder.AddContent(0, "Cancel") : null));

            await PressAsync(comp, keys, key, shift: shift);

            provider.FindAll("div.mud-popover-open").Should().BeEmpty();
            comp.Instance.TimeIntermediate.Should().Be(new TimeSpan(10, 20, 0));
            changes.Should().BeEmpty();
        }

        /// <summary>
        /// An arrow shortcut for an excluded unit leaves the time and the visible dial alone, even at a rollover.
        /// </summary>
        [TestCase(TimeEditMode.OnlyHours, "ArrowRight", 30, false, false)]
        [TestCase(TimeEditMode.OnlyHours, "ArrowLeft", 0, true, false)]
        [TestCase(TimeEditMode.OnlyMinutes, "ArrowUp", 30, false, false)]
        [TestCase(TimeEditMode.OnlyMinutes, "ArrowDown", 30, true, false)]
        [TestCase(TimeEditMode.OnlyMinutes, "ArrowLeft", 30, false, true)]
        [TestCase(TimeEditMode.OnlyMinutes, "ArrowRight", 30, true, true)]
        public async Task TimeEditMode_IgnoresExcludedArrowKeys(TimeEditMode mode, string key, int minute, bool shift, bool ctrl)
        {
            var keys = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var changes = new List<TimeSpan?>();
            var initial = new TimeSpan(8, minute, 0);
            var comp = Context.Render<MudTimePicker>(p => p
                .Add(x => x.TimeEditMode, mode)
                .Add(x => x.Time, initial)
                .Add(x => x.TimeChanged, changes.Add));

            await PressAsync(comp, keys, "ArrowDown");
            await PressAsync(comp, keys, key, shift: shift, ctrl: ctrl);

            var dial = mode == TimeEditMode.OnlyHours ? "hour" : "minute";
            provider.Find($".mud-time-picker-{dial}").ClassList.Should().NotContain("mud-time-picker-dial-hidden");
            comp.Instance.TimeIntermediate.Should().Be(initial);

            await PressAsync(comp, keys, "Enter");

            comp.Instance.Time.Should().Be(initial);
            changes.Should().BeEmpty();
        }

        /// <summary>
        /// In minutes-only mode, stepping past either end of the dial wraps the minutes within the same hour.
        /// </summary>
        [TestCase("ArrowRight", 59, false, 0)]
        [TestCase("ArrowRight", 55, true, 0)]
        [TestCase("ArrowLeft", 0, false, 59)]
        [TestCase("ArrowLeft", 3, true, 58)]
        public async Task TimeEditMode_OnlyMinutes_WrapsWithinHour(string key, int minute, bool shift, int expectedMinute)
        {
            var keys = Context.AddKeyInterceptorService();
            var changes = new List<TimeSpan?>();
            var comp = Context.Render<MudTimePicker>(p => p
                .Add(x => x.TimeEditMode, TimeEditMode.OnlyMinutes)
                .Add(x => x.Time, new TimeSpan(23, minute, 0))
                .Add(x => x.AmPm, true)
                .Add(x => x.TimeChanged, changes.Add));

            await PressAsync(comp, keys, "ArrowDown");
            await PressAsync(comp, keys, key, shift: shift);
            changes.Should().BeEmpty();

            await PressAsync(comp, keys, "Enter");

            changes.Should().Equal(new TimeSpan(23, expectedMinute, 0));
        }

        /// <summary>
        /// Opening and closing the clock from the keyboard raises PickerOpened and PickerClosed once each, whichever keys do it.
        /// </summary>
        [TestCase("ArrowDown", "Escape")]
        [TestCase("ArrowUp", "Alt+ArrowUp")]
        [TestCase("Enter", "Escape")]
        [TestCase("Enter", "Tab")]
        public async Task OpenAndCloseFromKeyboard_RaisesEachEventOnce(string openWith, string closeWith)
        {
            var keys = Context.AddKeyInterceptorService();
            var events = new List<string>();
            var comp = Context.Render<MudTimePicker>(p => p
                .Add(x => x.PickerOpened, () => events.Add("opened"))
                .Add(x => x.PickerClosed, () => events.Add("closed")));

            await PressAsync(comp, keys, openWith);
            await PressAsync(comp, keys, closeWith.Replace("Alt+", ""), alt: closeWith.StartsWith("Alt+"));

            events.Should().Equal("opened", "closed");
        }

        /// <summary>
        /// Opening with an arrow key shows the OpenTo view, as opening with a click does, not the view left from the last time.
        /// </summary>
        [Test]
        public async Task ReopenWithArrowKey_StartsOnOpenToView()
        {
            var keys = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudTimePicker>(p => p.Add(x => x.Time, new TimeSpan(10, 20, 0)));

            await PressAsync(comp, keys, "ArrowDown");
            // ArrowRight moves to the minutes.
            await PressAsync(comp, keys, "ArrowRight");
            provider.Find(".mud-time-picker-hour").ClassList.Should().Contain("mud-time-picker-dial-hidden");
            await PressAsync(comp, keys, "Escape");
            await PressAsync(comp, keys, "ArrowDown");

            provider.Find(".mud-time-picker-hour").ClassList.Should().NotContain("mud-time-picker-dial-hidden");
        }

        private static Task PressAsync(IRenderedComponent<MudTimePicker> comp, KeyInterceptorService keys, string key, bool shift = false, bool alt = false, bool ctrl = false) =>
            comp.InvokeAsync(() => keys.OnKeyDown(comp.Instance.ElementId, new KeyboardEventArgs { Key = key, ShiftKey = shift, AltKey = alt, CtrlKey = ctrl, Type = "keydown" }));

        /// <summary>
        /// Escape on a picker without a time also resets the clock, so the arrow keys don't step from the dropped hour.
        /// </summary>
        [Test]
        public async Task Escape_WithoutTime_ResetsClock()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var comp = Context.Render<MudTimePicker>();
            var picker = comp.Instance;

            await comp.InvokeAsync(() => picker.OpenAsync());
            await comp.InvokeAsync(() => picker.SelectTimeFromStick(5, false));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(picker.ElementId, new KeyboardEventArgs { Key = "Escape", Type = "keydown" }));
            picker.TimeIntermediate.Should().BeNull();

            await comp.InvokeAsync(() => picker.OpenAsync());
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(picker.ElementId, new KeyboardEventArgs { Key = "ArrowUp", Type = "keydown" }));

            picker.TimeIntermediate.Should().Be(new TimeSpan(1, 0, 0));
        }

        /// <summary>
        /// A close that is still saving when the picker opens again leaves the new pick alone.
        /// </summary>
        [Test]
        public async Task Close_WhileSaving_KeepsPickMadeAfterReopening()
        {
            var save = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var comp = Context.Render<MudTimePicker>(parameters => parameters
                .Add(x => x.TimeChanged, _ => save.Task));
            var picker = comp.Instance;

            await comp.InvokeAsync(() => picker.OpenAsync());
            await comp.InvokeAsync(() => picker.SelectTimeFromStick(5, false));
            var closing = comp.InvokeAsync(() => picker.CloseAsync());
            picker.Time.Should().Be(new TimeSpan(5, 0, 0));

            await comp.InvokeAsync(() => picker.OpenAsync());
            await comp.InvokeAsync(() => picker.SelectTimeFromStick(8, false));
            save.SetResult();
            await closing;

            picker.TimeIntermediate.Should().Be(new TimeSpan(8, 0, 0));
        }

        /// <summary>
        /// Closing a static picker without submitting keeps the picked time on the clock.
        /// </summary>
        [Test]
        public async Task Static_CloseWithoutSubmit_KeepsPickedTime()
        {
            RenderFragment<MudPicker<TimeSpan?>> actions = _ => _ => { };
            var comp = Context.Render<MudTimePicker>(parameters => parameters
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.PickerActions, actions)
                .Add(x => x.Time, new TimeSpan(0, 45, 0)));

            await comp.InvokeAsync(() => comp.Instance.SelectTimeFromStick(5, false));
            await comp.InvokeAsync(() => comp.Instance.CloseAsync(false));

            comp.Instance.TimeIntermediate.Should().Be(new TimeSpan(5, 45, 0));
            comp.Instance.Time.Should().Be(new TimeSpan(0, 45, 0));
        }

        [Test]
        public async Task OnClick_Callback_FiresWhenInputClicked()
        {
            var clicked = false;
            var comp = Context.Render<SimpleTimePickerTest>();
            var picker = comp.FindComponent<MudTimePicker>();
            await picker.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.OnClick, EventCallback.Factory.Create<MouseEventArgs>(this, () => clicked = true)));

            await comp.Find("input").ClickAsync();

            // Clicking a non-editable picker's input toggles it open and invokes the OnClick callback.
            clicked.Should().BeTrue();
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));
        }

        [Test]
        public async Task ClearAsync_WithAutoClose_ClosesPicker()
        {
            var comp = Context.Render<AutoCompleteTimePickerTest>(parameters => parameters.Add(x => x.AutoClose, true));
            var picker = comp.Instance.Picker;
            await comp.InvokeAsync(() => picker.OpenAsync());
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));

            await comp.InvokeAsync(() => picker.ClearAsync());

            picker.Time.Should().BeNull();
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0));
        }

        /// <summary>
        /// An editable picker lets Space reach the input so a value such as "10:00 AM" can be typed (#10131).
        /// </summary>
        [Test]
        public void Editable_DoesNotPreventSpace()
        {
            var comp = Context.Render<MudTimePicker>(parameters => parameters
                .Add(p => p.Editable, true)
                .Add(p => p.AmPm, true));

            GetConnectedSpaceKeyOption(comp.Instance.ElementId).PreventDown.Should().Be("none");
        }

        /// <summary>
        /// A non-editable picker keeps preventing Space, which opens the picker instead (#10131).
        /// </summary>
        [Test]
        public void NotEditable_PreventsSpace()
        {
            var comp = Context.Render<MudTimePicker>();

            GetConnectedSpaceKeyOption(comp.Instance.ElementId).PreventDown.Should().Be("key+none");
        }

        /// <summary>
        /// Changing Editable after the first render updates whether Space is prevented (#10131).
        /// </summary>
        [Test]
        public async Task EditableChanged_UpdatesSpaceKeyOption()
        {
            var comp = Context.Render<MudTimePicker>();
            var elementId = comp.Instance.ElementId;

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Editable, true));
            GetUpdatedSpaceKeyOptions(elementId).Select(x => x.PreventDown).Should().Equal("none");

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Editable, false));
            GetUpdatedSpaceKeyOptions(elementId).Select(x => x.PreventDown).Should().Equal("none", "key+none");
        }

        private KeyOptions GetConnectedSpaceKeyOption(string elementId)
        {
            var options = (KeyInterceptorOptions)Context.JSInterop.Invocations["mudKeyInterceptor.connect"]
                .Single(x => Equals(x.Arguments[1], elementId))
                .Arguments[2];

            return options.Keys.Single(x => x.Key == " ");
        }

        /// <summary>
        /// A culture assigned after the time, or changed later, re-formats the text.
        /// </summary>
        [Test]
        public async Task Culture_AfterTime_FormatsText()
        {
            var comp = Context.Render<MudTimePicker>(parameters => parameters
                .Add(x => x.AmPm, true)
                .Add(x => x.Time, new TimeSpan(15, 30, 0))
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("ja-JP")));

            comp.Find("input").GetAttribute("value").Should().Be("03:30 午後");

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US")));

            comp.Find("input").GetAttribute("value").Should().Be("03:30 PM");
        }

        /// <summary>
        /// MinuteSelectionStep handles multiples of 60 without dividing by zero and wraps rounded values at or above 60 to 0.
        /// </summary>
        [Test]
        [TestCase(60, 30, 0)]
        [TestCase(120, 30, 0)]
        [TestCase(35, 55, 0)]
        [TestCase(35, 20, 35)]
        public async Task MinuteSelectionStep_HandlesSixtyAndStepOverflow(int step, int rawMinute, int expectedMinute)
        {
            var comp = Context.Render<MudTimePicker>(parameters => parameters
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.OpenTo, OpenTo.Minutes)
                .Add(x => x.Time, new TimeSpan(3, 0, 0))
                .Add(x => x.MinuteSelectionStep, step));
            var picker = comp.Instance;

            await comp.InvokeAsync(() => picker.SelectTimeFromStick(rawMinute, false));

            picker.Time.Should().Be(new TimeSpan(3, expectedMinute, 0));
        }

        /// <summary>
        /// Clicking the PM toolbar button preserves 12:xx PM instead of flipping to midnight while still converting AM hours to PM.
        /// </summary>
        [Test]
        [TestCase(12, 30, 12, 30)]
        [TestCase(11, 30, 23, 30)]
        [TestCase(0, 30, 12, 30)]
        [TestCase(13, 30, 13, 30)]
        public async Task Toolbar_PmButton_PreservesNoonAndConvertsAmHours(int startHour, int startMinute, int expectedHour, int expectedMinute)
        {
            var comp = Context.Render<MudTimePicker>(parameters => parameters
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.AmPm, true)
                .Add(x => x.Time, new TimeSpan(startHour, startMinute, 0)));
            var picker = comp.Instance;

            // Toolbar buttons are [0]=hours [1]=minutes [2]=AM [3]=PM.
            await comp.FindAll("button.mud-timepicker-button")[3].ClickAsync();

            picker.Time.Should().Be(new TimeSpan(expectedHour, expectedMinute, 0));
        }

        /// <summary>
        /// Pressing Shift+ArrowRight advances the hour when the minute is 55 and keeps the hour when the minute is 54.
        /// </summary>
        [Test]
        [TestCase(3, 55, 4, 0)]
        [TestCase(3, 54, 3, 59)]
        [TestCase(23, 55, 0, 0)]
        public async Task KeyboardNavigation_ShiftArrowRight_AdvancesHourAtMinute55(int startHour, int startMinute, int expectedHour, int expectedMinute)
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudTimePicker>(parameters => parameters
                .Add(x => x.Time, new TimeSpan(startHour, startMinute, 0)));
            var timePicker = comp.Instance;

            await comp.InvokeAsync(() => timePicker.OpenAsync());
            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(1));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(timePicker.ElementId, new KeyboardEventArgs { Key = "ArrowRight", ShiftKey = true, Type = "keydown" }));

            timePicker.TimeIntermediate.Should().Be(new TimeSpan(expectedHour, expectedMinute, 0));
        }

        private IEnumerable<KeyOptions> GetUpdatedSpaceKeyOptions(string elementId)
        {
            return Context.JSInterop.Invocations["mudKeyInterceptor.updatekey"]
                .Where(x => Equals(x.Arguments[0], elementId))
                .Select(x => (KeyOptions)x.Arguments[1])
                .Where(x => x.Key == " ");
        }
    }
}
