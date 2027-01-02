using System.Globalization;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor.Extensions;
using MudBlazor.Services;
using MudBlazor.UnitTests.TestComponents.DatePicker;
using MudBlazor.UnitTests.Utilities;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components
{
#nullable enable
    [TestFixture]
    public class DatePickerTests : BunitTest
    {
        /// <summary>
        /// Modified arrow keys and unrelated keys leave the year selection and tab stop untouched.
        /// </summary>
        [TestCase("Shift")]
        [TestCase("Control")]
        [TestCase("Alt")]
        [TestCase("Meta")]
        [TestCase("Tab")]
        public async Task YearList_LeavesBrowserShortcutsAlone(string key)
        {
            var comp = RenderYearList();
            await comp.Find("div.mud-picker-year[tabindex='0']").KeyDownAsync(new KeyboardEventArgs
            {
                Key = key == "Tab" ? key : "ArrowDown",
                ShiftKey = key == "Shift",
                CtrlKey = key == "Control",
                AltKey = key == "Alt",
                MetaKey = key == "Meta"
            });

            YearTabStop(comp).Should().Be("2025");
            comp.Find("div.mud-picker-year[aria-checked='true']").TextContent.Trim().Should().Be("2025");
        }

        /// <summary>
        /// Backspace skips fixed views and cancelling at the top leaves the bound date unchanged.
        /// </summary>
        [TestCase(null)]
        [TestCase(2024)]
        public async Task DatePicker_BackspaceSkipsFixedMonth(int? year)
        {
            var keys = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var changes = new List<DateTime?>();
            var comp = Context.Render<MudDatePicker>(p => p
                .Add(x => x.Date, new DateTime(2024, 5, 10))
                .Add(x => x.FixMonth, 5)
                .Add(x => x.FixYear, year)
                .Add(x => x.DateChanged, changes.Add));

            await PressKeysAsync(comp, keys, "Enter", "ArrowRight", "Backspace");
            if (year is null)
            {
                provider.Find("div.mud-picker-year[tabindex='0']").TextContent.Trim().Should().Be("2024");
                await PressKeysAsync(comp, keys, "Backspace");
            }
            provider.FindAll(".mud-popover-open").Should().BeEmpty();
            changes.Should().BeEmpty();
        }

        [Test]
        public void Default()
        {
            var comp = Context.Render<MudDatePicker>();
            var picker = comp.Instance;

            picker.Text.Should().Be(null);
            picker.Date.Should().Be(null);
            picker.MaxDate.Should().Be(null);
            picker.MinDate.Should().Be(null);
            picker.OpenTo.Should().Be(OpenTo.Date);
            picker.FirstDayOfWeek.Should().Be(null);
            picker.ClosingDelay.Should().Be(100);
            picker.DisplayMonths.Should().Be(1);
            picker.MaxMonthColumns.Should().Be(null);
            picker.StartMonth.Should().Be(null);
            picker.ShowWeekNumbers.Should().BeFalse();
            picker.AutoClose.Should().BeFalse();
            picker.FixYear.Should().Be(null);
            picker.FixMonth.Should().Be(null);
            picker.FixDay.Should().Be(null);
        }

        [Test]
        public void DatePickerOpenButtonDefaultAriaLabel()
        {
            var comp = Context.Render<DatePickerValidationTest>();
            var openButton = comp.Find(".mud-input-adornment button");
            openButton.Attributes.GetNamedItem("aria-label")?.Value.Should().Be("Open");
        }

        [Test]
        public void DatePickerLabelFor()
        {
            var comp = Context.Render<DatePickerValidationTest>();
            var label = comp.Find(".mud-input-label");
            label.Attributes.GetNamedItem("for")?.Value.Should().Be("datePickerLabelTest");
        }

        [Test]
        public void DatePickerInputId()
        {
            var comp = Context.Render<SimpleMudDatePickerTest>(parameters => parameters
                .Add(c => c.InputId, "birthday"));

            comp.Find("input[id='birthday']").Should().NotBeNull();
        }

        [Test]
        public async Task SetPickerValue_CheckDate_SetPickerDate_CheckValue()
        {
            var comp = Context.Render<MudDatePicker>();
            // select elements needed for the test
            var picker = comp.Instance;
            picker.Text.Should().Be(null);
            picker.Date.Should().Be(null);
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Text, new DateTime(2020, 10, 23).ToShortDateString()));
            picker.Date.Should().Be(new DateTime(2020, 10, 23));
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Date, new DateTime(2020, 10, 26)));
            picker.Text.Should().Be(new DateTime(2020, 10, 26).ToShortDateString());
        }

        [Test]
        public async Task DatePicker_Should_ApplyDateFormat()
        {
            var comp = Context.Render<MudDatePicker>();
            // select elements needed for the test
            var picker = comp.Instance;
            picker.Text.Should().Be(null);
            picker.Date.Should().Be(null);
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.DateFormat, "dd/MM/yyyy")
                .Add(p => p.Culture, CultureInfo.InvariantCulture)); // <-- this makes a huge difference!
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Text, "23/10/2020"));
            picker.Date.Should().Be(new DateTime(2020, 10, 23));
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Date, new DateTime(2020, 10, 26)));
            picker.Text.Should().Be("26/10/2020");
        }

        [Test]
        public async Task DatePicker_Should_ApplyDateFormatAfterDate()
        {
            var comp = Context.Render<MudDatePicker>();
            // select elements needed for the test
            var picker = comp.Instance;
            picker.Text.Should().Be(null);
            picker.Date.Should().Be(null);
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.DateFormat, "dd/MM/yyyy")
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.Date, new DateTime(2020, 10, 26)));
            picker.Date.Should().Be(new DateTime(2020, 10, 26));
            picker.Text.Should().Be("26/10/2020");
        }

        [Test]
        public async Task DatePicker_Should_ApplyCultureDateFormat()
        {
            var comp = Context.Render<MudDatePicker>();
            // select elements needed for the test
            var picker = comp.Instance;
            picker.Text.Should().Be(null);
            picker.Date.Should().Be(null);

            var customCulture = new CultureInfo("en-US") { DateTimeFormat = { ShortDatePattern = "dd MM yyyy" } };
            customCulture.DateTimeFormat.ShortDatePattern.Should().Be("dd MM yyyy");
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Culture, customCulture));

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Text, "23 10 2020"));
            picker.Date.Should().Be(new DateTime(2020, 10, 23));
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Date, new DateTime(2020, 10, 26)));
            picker.Text.Should().Be("26 10 2020");

            customCulture.DateTimeFormat.ShortDatePattern = "yyyy-MM-dd";
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Text, "2020-10-13"));
            picker.Date.Should().Be(new DateTime(2020, 10, 13));
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Date, new DateTime(2020, 10, 16)));
            picker.Text.Should().Be("2020-10-16");
        }

        [Test]
        public async Task DatePicker_Should_DateFormatTakesPrecedenceOverCulture()
        {
            var comp = Context.Render<MudDatePicker>();
            // select elements needed for the test
            var picker = comp.Instance;
            picker.Text.Should().Be(null);
            picker.Date.Should().Be(null);
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.DateFormat, "dd MM yyyy")
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.Date, new DateTime(2020, 10, 26)));
            picker.Date.Should().Be(new DateTime(2020, 10, 26));
            picker.Text.Should().Be("26 10 2020");
        }

        [Test]
        public async Task ReadOnlyShouldNotHaveClearButton()
        {
            var comp = Context.Render<MudDatePicker>(p => p
                .Add(x => x.Text, "some value")
                .Add(x => x.Clearable, true)
                .Add(x => x.ReadOnly, false));

            comp.FindAll(".mud-input-clear-button").Count.Should().Be(1);

            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.ReadOnly, true)); //no clear button when readonly
            comp.FindAll(".mud-input-clear-button").Count.Should().Be(0);
        }

        [Test]
        public async Task DatePicker_Should_Clear()
        {
            var comp = Context.Render<MudDatePicker>();
            // select elements needed for the test
            var picker = comp.Instance;
            picker.ReadOnly.Should().Be(false);
            picker.Date.Should().Be(null);
            picker.Text.Should().Be(null);
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.Clearable, true)
                .Add(p => p.Date, new DateTime(2020, 10, 26)));
            picker.Date.Should().Be(new DateTime(2020, 10, 26));
            picker.Text.Should().Be(new DateTime(2020, 10, 26).ToShortDateString());

            await comp.Find(".mud-input-clear-button").ClickAsync(); //clear the input

            picker.Text.Should().Be(""); //ensure the text and date are reset. Note this is an empty string rather than null due to how the reset works internally
            picker.Date.Should().Be(null);
        }

        /// <summary>
        /// The clear button leaves Text as an empty string even when the SetDateAsync debounce window has already elapsed between the input clearing its text and the picker running ClearAsync.
        /// </summary>
        [Test]
        public async Task DatePicker_Should_Clear_WhenDebounceWindowElapsed()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            // A single clear-button click reaches SetDateAsync twice: once from the input emptying its text, and once from ClearAsync.
            // On a loaded machine the second call can land after the 100ms debounce window, which used to overwrite the already-empty Text with null.
            // Auto-advancing the clock on every read reproduces that slow machine deterministically.
            timeProvider.AutoAdvanceAmount = TimeSpan.FromMilliseconds(150);

            var comp = Context.Render<MudDatePicker>();
            var picker = comp.Instance;
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.Clearable, true)
                .Add(p => p.Date, new DateTime(2020, 10, 26)));
            picker.Date.Should().Be(new DateTime(2020, 10, 26));

            await comp.Find(".mud-input-clear-button").ClickAsync();

            picker.Text.Should().Be("");
            picker.Date.Should().Be(null);
        }

        [Test]
        public async Task DataPicker_ShouldClearText_WhenDateSetNull()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            var comp = Context.Render<MudDatePicker>();

            var picker = comp.Instance;
            picker.Text.Should().Be(null);
            picker.Date.Should().Be(null);

            var date = new DateTime(2020, 10, 26);
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Date, date));

            picker.Date.Should().Be(date);
            picker.Text.Should().Be(date.ToShortDateString());

            // Advance past the SetDateAsync debounce window so the clear is not debounced away.
            timeProvider.Advance(TimeSpan.FromMilliseconds(150));

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Date, null));

            picker.Date.Should().Be(null);
            picker.Text.Should().Be(null);
        }

        /// <summary>
        /// Re-supplying the same null Date must leave text the converter rejected alone: https://github.com/MudBlazor/MudBlazor/issues/13887.
        /// </summary>
        [Test]
        public async Task DataPicker_ShouldKeepInvalidText_WhenTheSameNullDateIsReSupplied()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            // Blazor re-runs the Date setter on every render of the parent, and a form that binds Errors re-renders on
            // each keystroke. Auto-advancing the clock puts every one of those writes past the SetDateAsync debounce
            // window, which is the slow machine that used to lose the half-typed date.
            timeProvider.AutoAdvanceAmount = TimeSpan.FromMilliseconds(150);
            var comp = Context.Render<MudDatePicker>();

            var picker = comp.Instance;
            const string Invalid = "INVALID_DATE";
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Text, Invalid));

            picker.Date.Should().Be(null);
            picker.Text.Should().Be(Invalid);

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Date, null));

            picker.Date.Should().Be(null);
            picker.Text.Should().Be(Invalid);
        }

        [Test]
        public async Task DataPicker_ShouldDeBounceSetDate_WhenDateSetToTheSameValueQuickly()
        {
            // Pin the clock so both quick sets land inside the same SetDateAsync debounce window
            // (contrast with the sibling above, which advances past it).
            _ = Context.AddFakeTimeProvider();
            var comp = Context.Render<MudDatePicker>();

            var picker = comp.Instance;
            picker.Text.Should().Be(null);
            picker.Date.Should().Be(null);

            var invalid = "INVALID_DATE";
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Text, "INVALID_DATE"));

            picker.Date.Should().Be(null);
            picker.Text.Should().Be(invalid);

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Date, null));

            // The clear is debounced (same value within the window), so the invalid text is retained.
            picker.Date.Should().Be(null);
            picker.Text.Should().Be(invalid);
        }

        [Test]
        public async Task DataPicker_ShouldDisplayError_WhenTextSetToInvalidValue()
        {
            var comp = Context.Render<MudDatePicker>();

            var picker = comp.Instance;
            picker.Text.Should().Be(null);
            picker.Date.Should().Be(null);
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Text, "INVALID_DATE"));

            picker.GetState(x => x.Error).Should().BeTrue();
        }

        [Test]
        public async Task DatePicker_ShouldClearValidationError_WhenInvalidDateIsQuicklyErased()
        {
            var comp = Context.Render<MudDatePicker>();

            var picker = comp.Instance;
            picker.Text.Should().Be(null);
            picker.Date.Should().Be(null);

            var invalid = "INVALID_DATE";
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Text, "INVALID_DATE"));

            picker.Date.Should().Be(null);
            picker.Text.Should().Be(invalid);

            picker.GetState(x => x.Error).Should().BeTrue();
            picker.ConversionError.Should().BeTrue();

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Text, ""));

            picker.GetState(x => x.Error).Should().BeFalse();
            picker.ConversionError.Should().BeFalse();
            picker.Date.Should().Be(null);
        }

        [Test]
        public void Check_Initial_Date_Format()
        {
            DateTime? date = new DateTime(2021, 1, 13);
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.DateFormat, "dd/MM/yyyy")
                .Add(p => p.Date, date)
            );
            var picker = comp.Instance;
            picker.Date.Should().Be(new DateTime(2021, 1, 13));
            picker.Text.Should().Be("13/01/2021");
        }

        [Test]
        public async Task Check_DateTime_MaxValue()
        {
            DateTime? date = DateTime.MaxValue;

            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.Date, date));

            comp.Instance.Date.Should().Be(DateTime.MaxValue);

            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("31")).ToMarkup().Should().Contain("mud-selected");
            comp.Find("button.mud-button-date .mud-button-label").InnerHtml.Should().Be("Fri, 31 Dec");
            comp.Find("button.mud-button-year .mud-button-label").InnerHtml.Should().Be("9999");
        }

        /// <summary>
        /// The toolbar's date button does nothing when pressed, so it is never a Tab stop, and screen readers skip it while it is empty (#10568).
        /// </summary>
        [Test]
        public async Task ToolbarDateButton_IsNotTabStop()
        {
            var comp = Context.Render<MudDatePicker>(p => p.Add(x => x.PickerVariant, PickerVariant.Static));

            var button = comp.Find("button.mud-button-date");
            button.TrimmedText().Should().BeEmpty();
            button.GetAttribute("tabindex").Should().Be("-1");
            button.GetAttribute("aria-hidden").Should().Be("true");

            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Date, new DateTime(2025, 1, 10)));

            button = comp.Find("button.mud-button-date");
            button.TrimmedText().Should().NotBeEmpty();
            button.GetAttribute("tabindex").Should().Be("-1");
            button.HasAttribute("aria-hidden").Should().BeFalse();
        }

        /// <summary>
        /// Day buttons are named with their full date in the picker's culture, expose the selected day as pressed, and mark today.
        /// </summary>
        [Test]
        public async Task DayButtons_ExposeFullDateSelectionAndToday()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            timeProvider.SetUtcNow(new DateTimeOffset(2025, 1, 15, 12, 0, 0, TimeSpan.Zero));
            var comp = Context.Render<MudDatePicker>(p => p
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.Culture, new CultureInfo("en-US"))
                .Add(x => x.Date, new DateTime(2025, 1, 10)));

            IElement Day(string label) => comp.Find($"button.mud-picker-calendar-day[aria-label='{label}']");

            Day("Friday, January 10, 2025").GetAttribute("aria-pressed").Should().Be("true");
            Day("Friday, January 10, 2025").HasAttribute("aria-current").Should().BeFalse();
            Day("Wednesday, January 15, 2025").GetAttribute("aria-pressed").Should().Be("false");
            Day("Wednesday, January 15, 2025").GetAttribute("aria-current").Should().Be("date");
            Day("Saturday, January 11, 2025").GetAttribute("aria-pressed").Should().Be("false");
            comp.Find(".mud-picker-calendar-header-day").GetAttribute("aria-hidden").Should().Be("true");

            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Culture, new CultureInfo("de-DE")));

            Day("Freitag, 10. Januar 2025").GetAttribute("aria-pressed").Should().Be("true");
        }

        /// <summary>
        /// Renders a static picker on its year list, with today fixed to 15 January 2025.
        /// </summary>
        private IRenderedComponent<MudDatePicker> RenderYearList(DateTime? minDate = null)
        {
            var timeProvider = Context.AddFakeTimeProvider();
            timeProvider.SetUtcNow(new DateTimeOffset(2025, 1, 15, 12, 0, 0, TimeSpan.Zero));

            return Context.Render<MudDatePicker>(p => p
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.OpenTo, OpenTo.Year)
                .Add(x => x.MinDate, minDate)
                .Add(x => x.Date, new DateTime(2025, 1, 10)));
        }

        private static string YearTabStop(IRenderedComponent<MudDatePicker> comp) => comp.Find("div.mud-picker-year[tabindex='0']").TextContent.Trim();

        /// <summary>
        /// The year list is a radio group whose selected year is checked and is its only Tab stop, and its keys don't run their default actions (#10568).
        /// </summary>
        [Test]
        public void YearList_IsRadioGroupWithOneTabStop()
        {
            var comp = RenderYearList();

            var list = comp.Find("div.mud-picker-year-container");
            list.GetAttribute("role").Should().Be("radiogroup");
            list.GetAttribute("aria-label").Should().Be("Year");
            var years = comp.FindAll("div.mud-picker-year");
            years.Should().OnlyContain(x => x.GetAttribute("role") == "radio");
            years.Where(x => x.GetAttribute("aria-checked") == "true").Select(x => x.TextContent.Trim()).Should().Equal("2025");
            years.Count(x => x.GetAttribute("aria-checked") == "false").Should().Be(years.Count - 1);
            YearTabStop(comp).Should().Be("2025");
            years.Count(x => x.GetAttribute("tabindex") == "-1").Should().Be(years.Count - 1);

            var options = (KeyInterceptorOptions)Context.JSInterop.Invocations["mudKeyInterceptor.connect"]
                .Single(x => Equals(x.Arguments[1], list.Id))
                .Arguments[2]!;
            options.TargetClass.Should().Be("mud-picker-year");
            options.Keys.Select(x => x.Key).Should().BeEquivalentTo("ArrowUp", "ArrowDown", "Home", "End", " ", "Enter", "NumpadEnter");
            options.Keys.Should().OnlyContain(x => x.PreventDown == "key+none");
        }

        /// <summary>
        /// A selected year before MinDate has no item, so the first year in the list takes the Tab stop.
        /// </summary>
        [Test]
        public void YearList_SelectedYearOutOfRange_TabStopOnNearestYear()
        {
            var comp = RenderYearList(minDate: new DateTime(2030, 1, 1));

            YearTabStop(comp).Should().Be("2030");
        }

        /// <summary>
        /// The arrow keys, Home and End move focus and the Tab stop through the years without changing the selected year (#10568).
        /// </summary>
        [Test]
        public async Task YearList_KeysMoveTabStop()
        {
            var comp = RenderYearList();
            // bUnit shows an element's reference id only in the render that captured it.
            var listRef = comp.Find("div.mud-picker-year-container").GetAttribute("blazor:elementReference");

            async Task<string> PressAsync(string key)
            {
                await comp.Find("div.mud-picker-year[tabindex='0']").KeyDownAsync(new KeyboardEventArgs { Key = key });
                return YearTabStop(comp);
            }

            (await PressAsync("ArrowDown")).Should().Be("2026");
            comp.Find("div.mud-picker-year[aria-checked='true']").TextContent.Trim().Should().Be("2025");
            var focused = (ElementReference)Context.JSInterop.Invocations["mudElementRef.focusFirst"][^1].Arguments[0]!;
            focused.Id.Should().Be(listRef);

            (await PressAsync("ArrowUp")).Should().Be("2025");
            (await PressAsync("End")).Should().Be("2125");
            (await PressAsync("ArrowDown")).Should().Be("2125");
            (await PressAsync("Home")).Should().Be("1925");
            (await PressAsync("ArrowUp")).Should().Be("1925");
        }

        /// <summary>
        /// Enter or Space picks the year the keyboard is on and moves focus to the title of the month view that replaces the list (#10568).
        /// </summary>
        [TestCase("Enter")]
        [TestCase(" ")]
        public async Task YearList_EnterOrSpacePicksYear(string key)
        {
            var comp = RenderYearList();
            var listId = comp.Find("div.mud-picker-year-container").Id;

            await comp.Find("div.mud-picker-year[tabindex='0']").KeyDownAsync(new KeyboardEventArgs { Key = "ArrowDown" });
            await comp.Find("div.mud-picker-year[tabindex='0']").KeyDownAsync(new KeyboardEventArgs { Key = key });

            comp.FindAll("div.mud-picker-year-container").Should().BeEmpty();
            comp.FindAll("div.mud-picker-month-container").Should().ContainSingle();
            var title = comp.Find("button.mud-picker-calendar-header-transition");
            title.TextContent.Trim().Should().Be("2026");
            var focused = (ElementReference)Context.JSInterop.Invocations["mudElementRef.focusFirst"][^1].Arguments[0]!;
            focused.Id.Should().Be(title.GetAttribute("blazor:elementReference"));
            Context.JSInterop.Invocations["mudKeyInterceptor.disconnect"].Should().Contain(x => Equals(x.Arguments[0], listId));

            // Coming back connects the new list and starts again from the selected year.
            await comp.Find("button.mud-button-year").ClickAsync();
            Context.JSInterop.Invocations["mudKeyInterceptor.connect"].Count(x => Equals(x.Arguments[1], listId)).Should().Be(2);
            YearTabStop(comp).Should().Be("2025");
        }

        [Test]
        public async Task Open_CloseByClickingOutsidePicker_CheckClosed()
        {
            var comp = await OpenPicker();
            // clicking outside to close
            await comp.Find("div.mud-overlay").ClickAsync();
            // should not be open anymore
            comp.FindAll("div.mud-picker-open").Count.Should().Be(0);
        }

        [Test]
        public async Task Open_CloseBySelectingADate_CheckClosed()
        {
            var comp = await OpenPicker();
            // clicking a day button to select a date and close
            await comp.SelectDateAsync("23");
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0), TimeSpan.FromSeconds(5));
            comp.Instance.Date.Should().NotBeNull();
        }

        [Test]
        public async Task Open_CloseBySelectingADate_CheckClosed_Check_DateChangedCount()
        {
            var eventCount = 0;
            DateTime? returnDate = null;
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.DateChanged, (DateTime? date) => { eventCount++; returnDate = date; }));
            // clicking a day button to select a date and close
            await comp.SelectDateAsync("23");
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0), TimeSpan.FromSeconds(5));
            comp.Instance.Date.Should().NotBeNull();
            eventCount.Should().Be(1);
            var now = DateTime.Now;
            returnDate.Should().Be(new DateTime(now.Year, now.Month, 23));
        }

        [Test]
        public async Task OpenToYear_CheckYearsShown()
        {
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.OpenTo, OpenTo.Year));
            comp.Instance.Date.Should().BeNull();
            // should show years
            comp.FindAll("div.mud-picker-year-container").Count.Should().Be(1);
        }

        /// <summary>
        /// Each year renders the same element a MudText would, with the current year highlighted.
        /// </summary>
        [Test]
        public async Task OpenToYear_YearsRenderTheSameMarkupAsMudText()
        {
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.OpenTo, OpenTo.Year));
            var picker = comp.FindComponent<MudDatePicker>().Instance;
            var currentYear = DateTime.Now.Year;

            var currentYearMarkup = comp.Find($"div.mud-picker-year[id$='{currentYear}']").InnerHtml;
            var otherYearMarkup = comp.Find($"div.mud-picker-year[id$='{currentYear - 1}']").InnerHtml;

            var selected = Context.Render<MudText>(parameters => parameters
                .Add(x => x.Typo, Typo.h5)
                .Add(x => x.Class, $"mud-picker-year-selected mud-{picker.Color.ToString().ToLowerInvariant()}-text")
                .AddChildContent(currentYear.ToString(CultureInfo.InvariantCulture)));
            var other = Context.Render<MudText>(parameters => parameters
                .Add(x => x.Typo, Typo.subtitle1)
                .AddChildContent((currentYear - 1).ToString(CultureInfo.InvariantCulture)));

            currentYearMarkup.Trim().Should().Be(selected.Markup.Trim());
            otherYearMarkup.Trim().Should().Be(other.Markup.Trim());
        }

        /// <summary>
        /// Scrolling the year list to the current year does not render the picker again.
        /// </summary>
        [Test]
        public async Task OpenToYear_ScrollToYear_DoesNotRender()
        {
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.OpenTo, OpenTo.Year));
            var picker = comp.FindComponent<MudDatePicker>();
            var renders = picker.RenderCount;

            await comp.InvokeAsync(() => picker.Instance.ScrollToYearAsync());

            picker.RenderCount.Should().Be(renders);
        }

        [Test]
        public async Task OpenToYear_ClickYear_CheckMonthsShown()
        {
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.OpenTo, OpenTo.Year));
            comp.Instance.Date.Should().BeNull();
            // should show years
            comp.FindAll("div.mud-picker-year-container").Count.Should().Be(1);
            await comp.FindAll("div.mud-picker-year")[0].ClickAsync();
            comp.FindAll("div.mud-picker-month-container").Count.Should().Be(1);
        }

        [Test]
        public async Task OpenToYear_ClickYear_CheckMonthsShown_Close_Reopen_CheckYearsShown()
        {
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.OpenTo, OpenTo.Year));
            comp.Instance.Date.Should().BeNull();
            // should show years
            comp.FindAll("div.mud-picker-year-container").Count.Should().Be(1);
            await comp.FindAll("div.mud-picker-year")[0].ClickAsync();
            comp.FindAll("div.mud-picker-month-container").Count.Should().Be(1);
            // clicking outside to close
            await comp.Find("div.mud-overlay").ClickAsync();
            // should not be open anymore
            comp.FindAll("div.mud-picker-open").Count.Should().Be(0);
            await comp.Find("input").ClickAsync();
            // should show years
            comp.FindAll("div.mud-picker-year-container").Count.Should().Be(1);
        }

        [Test]
        public async Task OpenToMonth_CheckMonthsShown()
        {
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.OpenTo, OpenTo.Month));
            comp.Instance.Date.Should().BeNull();
            // should show months
            comp.FindAll("div.mud-picker-month-container").Count.Should().Be(1);
        }

        [Test]
        public async Task Open_ClickCalendarHeader_CheckMonthsShown()
        {
            var comp = await OpenPicker();
            // should show months
            await comp.FindAll("button.mud-picker-calendar-header-transition")[0].ClickAsync();
            comp.FindAll("div.mud-picker-month-container").Count.Should().Be(1);
        }

        [Test]
        public async Task Open_ClickYear_CheckYearsShown()
        {
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.OpenTo, OpenTo.Month));
            // should show years
            await comp.FindAll("button.mud-picker-calendar-header-transition")[0].ClickAsync();
            comp.FindAll("div.mud-picker-year-container").Count.Should().Be(1);
        }

        [Test]
        public async Task OpenToMonth_Select3rdMonth_Select2ndDay_CheckDate()
        {
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.OpenTo, OpenTo.Month));
            comp.Instance.Date.Should().BeNull();
            // should show months
            comp.FindAll("div.mud-picker-month-container").Count.Should().Be(1);
            await comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-month-container > button.mud-picker-month")[2].ClickAsync();
            await comp.SelectDateAsync("2");
            comp.Instance.Date?.Date.Should().Be(new DateTime(DateTime.Now.Year, 3, 2));
        }

        [Test]
        public async Task Open_ClickCalendarHeader_Click4thMonth_Click23rdDay_CheckDate()
        {
            var comp = await OpenPicker();
            await comp.Find("button.mud-picker-calendar-header-transition").ClickAsync();
            // should show months
            comp.FindAll("div.mud-picker-month-container").Count.Should().Be(1);
            await comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-month-container > button.mud-picker-month")[3].ClickAsync();
            await comp.SelectDateAsync("23");
            comp.Instance.Date?.Date.Should().Be(new DateTime(DateTime.Now.Year, 4, 23));
        }

        /// <summary>
        /// Opens the month view in the column whose header was clicked when several months are shown (#6270).
        /// </summary>
        [Test]
        public async Task DisplayMonths_ClickSecondHeader_ShowsMonthsInSecondColumn()
        {
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.DisplayMonths, 2)
                .Add(p => p.StartMonth, new DateTime(2024, 1, 1)));

            await comp.FindAll("button.mud-button-month")[1].ClickAsync();

            var columns = comp.FindAll("div.mud-picker-calendar-container");
            columns[0].QuerySelector("div.mud-picker-month-container").Should().BeNull();
            columns[0].QuerySelector("button.mud-button-month")!.TextContent.Trim().Should().Be("2024 January");
            columns[1].QuerySelector("div.mud-picker-month-container").Should().NotBeNull();
            columns[1].QuerySelector("div.mud-picker-calendar-header")!.ClassList.Should().NotContain("mud-picker-calendar-header-1");
            comp.FindAll("div.mud-picker-calendar-header-1").Should().ContainSingle();
        }

        /// <summary>
        /// Keeps the selected month in the column where the month view was opened (#6270).
        /// </summary>
        [Test]
        public async Task DisplayMonths_ClickSecondHeader_SelectMonth_KeepsMonthInSecondColumn()
        {
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.DisplayMonths, 2)
                .Add(p => p.StartMonth, new DateTime(2024, 1, 1)));

            await comp.FindAll("button.mud-button-month")[1].ClickAsync();
            await comp.FindAll("button.mud-picker-month")[5].ClickAsync();

            comp.Instance.PickerMonth.Should().Be(new DateTime(2024, 5, 1));
            var headers = comp.FindAll("button.mud-button-month");
            headers.Select(header => header.TextContent.Trim()).Should().Equal("2024 May", "2024 June");

            // Opening the month view from the first header still uses the first column.
            await headers[0].ClickAsync();
            comp.FindAll("div.mud-picker-calendar-container")[0].QuerySelector("div.mud-picker-month-container").Should().NotBeNull();
        }

        /// <summary>
        /// Shows the year view in the same column and keeps the selected month there after picking a year (#6270).
        /// </summary>
        [Test]
        public async Task DisplayMonths_ClickSecondHeader_ClickYear_ShowsYearsInSecondColumn()
        {
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.DisplayMonths, 3)
                .Add(p => p.StartMonth, new DateTime(2024, 1, 1)));

            await comp.FindAll("button.mud-button-month")[1].ClickAsync();
            await comp.FindAll("div.mud-picker-calendar-container")[1].QuerySelector("button.mud-picker-calendar-header-transition")!.ClickAsync();

            var columns = comp.FindAll("div.mud-picker-calendar-container");
            columns[0].QuerySelector("div.mud-picker-year-container").Should().BeNull();
            columns[1].QuerySelector("div.mud-picker-year-container").Should().NotBeNull();
            columns[2].QuerySelector("button.mud-button-month")!.TextContent.Trim().Should().Be("2024 March");

            await comp.FindAll("div.mud-picker-year").First(year => year.TextContent.Trim() == "2026").ClickAsync();
            await comp.FindAll("button.mud-picker-month")[9].ClickAsync();

            comp.FindAll("button.mud-button-month").Select(header => header.TextContent.Trim()).Should().Equal("2026 September", "2026 October", "2026 November");
            comp.Instance.PickerMonth.Should().Be(new DateTime(2026, 9, 1));
        }

        /// <summary>
        /// Moves the open month view to another column when that column's header is clicked (#6270).
        /// </summary>
        [Test]
        public async Task DisplayMonths_MonthViewOpen_ClickThirdHeader_MovesMonthsToThirdColumn()
        {
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.DisplayMonths, 3)
                .Add(p => p.StartMonth, new DateTime(2024, 1, 1)));

            await comp.FindAll("button.mud-button-month")[1].ClickAsync();
            await comp.FindAll("div.mud-picker-calendar-container")[2].QuerySelector("button.mud-button-month")!.ClickAsync();

            var columns = comp.FindAll("div.mud-picker-calendar-container");
            columns[1].QuerySelector("div.mud-picker-month-container").Should().BeNull();
            columns[1].QuerySelector("button.mud-button-month")!.TextContent.Trim().Should().Be("2024 February");
            columns[2].QuerySelector("div.mud-picker-month-container").Should().NotBeNull();

            await comp.FindAll("button.mud-picker-month")[3].ClickAsync();

            comp.FindAll("button.mud-button-month").Select(header => header.TextContent.Trim()).Should().Equal("2024 February", "2024 March", "2024 April");
            comp.Instance.PickerMonth.Should().Be(new DateTime(2024, 2, 1));
        }

        /// <summary>
        /// A header or month pressed from the keyboard replaces its button, so the new view's title in the same column takes focus.
        /// </summary>
        [Test]
        public async Task DisplayMonths_KeyboardViewSwitch_FocusesTitleInSameColumn()
        {
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.DisplayMonths, 2)
                .Add(p => p.StartMonth, new DateTime(2024, 1, 1)));

            // Enter, Space and screen readers click with no press count.
            await comp.FindAll("button.mud-button-month")[1].ClickAsync(new MouseEventArgs { Detail = 0 });
            var yearTitle = comp.FindAll("div.mud-picker-calendar-container")[1].QuerySelector("button.mud-picker-calendar-header-transition")!;
            yearTitle.TextContent.Trim().Should().Be("2024");
            FocusedElementIds().Should().Equal(yearTitle.GetAttribute("blazor:elementReference"));

            await comp.FindAll("button.mud-picker-month")[4].ClickAsync(new MouseEventArgs { Detail = 0 });
            var monthTitle = comp.FindAll("div.mud-picker-calendar-container")[1].QuerySelector("button.mud-button-month")!;
            monthTitle.TextContent.Trim().Should().Be("2024 May");
            FocusedElementIds().Should().Equal(yearTitle.GetAttribute("blazor:elementReference"), monthTitle.GetAttribute("blazor:elementReference"));
        }

        /// <summary>
        /// A pointer click on a month or year title keeps the browser's focus handling.
        /// </summary>
        [Test]
        public async Task PointerViewSwitch_MovesNoFocus()
        {
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.PickerVariant, PickerVariant.Static));

            await comp.Find("button.mud-button-month").ClickAsync(new MouseEventArgs { Detail = 1 });
            comp.FindAll("div.mud-picker-month-container").Should().ContainSingle();

            await comp.Find("button.mud-picker-calendar-header-transition").ClickAsync(new MouseEventArgs { Detail = 1 });
            comp.FindAll("div.mud-picker-year-container").Should().ContainSingle();

            FocusedElementIds().Should().BeEmpty();
        }

        /// <summary>
        /// The year view has no title, so pressing the year title from the keyboard focuses the year list's Tab stop.
        /// </summary>
        [Test]
        public async Task KeyboardYearTitle_FocusesYearList()
        {
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.OpenTo, OpenTo.Month));

            await comp.Find("button.mud-picker-calendar-header-transition").ClickAsync(new MouseEventArgs { Detail = 0 });

            var yearList = comp.Find("div.mud-picker-year-container");
            FocusedElementIds().Should().Equal(yearList.GetAttribute("blazor:elementReference"));
        }

        private IEnumerable<string> FocusedElementIds()
        {
            return Context.JSInterop.Invocations["mudElementRef.focusFirst"].Select(invocation => ((ElementReference)invocation.Arguments[0]!).Id);
        }

        /// <summary>
        /// Keeps the adjacent days of the outer columns visible while the month view is open in a middle column (#6270).
        /// </summary>
        [Test]
        public async Task DisplayMonths_ShowAdjacentMonthDays_ClickSecondHeader_KeepsOuterAdjacentDays()
        {
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.DisplayMonths, 3)
                .Add(p => p.ShowAdjacentMonthDays, true)
                .Add(p => p.StartMonth, new DateTime(2024, 1, 1)));

            await comp.FindAll("button.mud-button-month")[1].ClickAsync();

            var columns = comp.FindAll("div.mud-picker-calendar-container");
            // December 31 leads the January grid and April 1 to 6 trail the March grid; no panel shows those months.
            var leadingDays = columns[0].QuerySelectorAll("button.mud-picker-calendar-day.mud-adjacent-month")
                .Where(day => int.Parse(day.TextContent.Trim(), CultureInfo.InvariantCulture) > 15).ToList();
            var trailingDays = columns[2].QuerySelectorAll("button.mud-picker-calendar-day.mud-adjacent-month")
                .Where(day => int.Parse(day.TextContent.Trim(), CultureInfo.InvariantCulture) < 15).ToList();
            leadingDays.Should().NotBeEmpty().And.OnlyContain(day => !day.ClassList.Contains("mud-hidden"));
            trailingDays.Should().NotBeEmpty().And.OnlyContain(day => !day.ClassList.Contains("mud-hidden"));
        }

        /// <summary>
        /// Moves the month view to the first column when the columns to its left would show months before the first supported month (#6270).
        /// </summary>
        [Test]
        public async Task DisplayMonths_ClickSecondHeader_SelectFirstYear_ShowsMonthsInFirstColumn()
        {
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.DisplayMonths, 2)
                .Add(p => p.MinDate, DateTime.MinValue)
                .Add(p => p.StartMonth, new DateTime(2023, 12, 1)));

            await comp.FindAll("button.mud-button-month")[1].ClickAsync();
            await comp.FindAll("div.mud-picker-calendar-container")[1].QuerySelector("button.mud-picker-calendar-header-transition")!.ClickAsync();
            await comp.FindAll("div.mud-picker-year").First(year => year.TextContent.Trim() == "1").ClickAsync();

            var columns = comp.FindAll("div.mud-picker-calendar-container");
            columns[0].QuerySelector("div.mud-picker-month-container").Should().NotBeNull();
            columns[1].QuerySelector("div.mud-picker-month-container").Should().BeNull();

            await comp.FindAll("button.mud-picker-month")[2].ClickAsync();

            comp.Instance.PickerMonth.Should().Be(new DateTime(1, 3, 1));
        }

        /// <summary>
        /// With several months displayed, starting on the last supported month leaves the later columns empty instead of throwing.
        /// </summary>
        [Test]
        public void DisplayMonths_StartAtLastSupportedMonth_LeavesLaterColumnsEmpty()
        {
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.DisplayMonths, 3)
                .Add(p => p.StartMonth, new DateTime(9999, 12, 1)));

            comp.FindAll("div.mud-picker-calendar-container").Should().HaveCount(3);
            comp.FindAll("button.mud-button-month").Select(header => header.TextContent.Trim()).Should().Equal("9999 December");
            comp.FindAll("div.mud-picker-calendar-container")[2].ChildElementCount.Should().Be(0);
        }

        /// <summary>
        /// Moving to the next month while a later column would pass the last supported month does not throw.
        /// </summary>
        [Test]
        public async Task DisplayMonths_NextMonthNearLastSupportedMonth_ShowsRemainingMonths()
        {
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.DisplayMonths, 3)
                .Add(p => p.StartMonth, new DateTime(9999, 10, 1)));

            await comp.FindAll("button.mud-picker-nav-button-next").Last().ClickAsync();

            comp.Instance.PickerMonth.Should().Be(new DateTime(9999, 11, 1));
            comp.FindAll("button.mud-button-month").Select(header => header.TextContent.Trim()).Should().Equal("9999 November", "9999 December");
        }

        /// <summary>
        /// Picking December 9999 from the month view in the second column keeps it there without throwing.
        /// </summary>
        [Test]
        public async Task DisplayMonths_ClickSecondHeader_SelectLastSupportedMonth_KeepsMonthInSecondColumn()
        {
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.DisplayMonths, 3)
                .Add(p => p.MaxDate, DateTime.MaxValue)
                .Add(p => p.StartMonth, new DateTime(2024, 1, 1)));

            await comp.FindAll("button.mud-button-month")[1].ClickAsync();
            await comp.FindAll("div.mud-picker-calendar-container")[1].QuerySelector("button.mud-picker-calendar-header-transition")!.ClickAsync();
            await comp.FindAll("div.mud-picker-year").First(year => year.TextContent.Trim() == "9999").ClickAsync();
            await comp.FindAll("button.mud-picker-month")[11].ClickAsync();

            comp.Instance.PickerMonth.Should().Be(new DateTime(9999, 11, 1));
            comp.FindAll("button.mud-button-month").Select(header => header.TextContent.Trim()).Should().Equal("9999 November", "9999 December");
        }

        [Test]
        public async Task DatePickerStaticWithPickerActionsDayClick()
        {
            var comp = Context.Render<DatePickerStaticTest>();
            var picker = comp.FindComponent<MudDatePicker>();

            picker.Markup.Should().Contain("mud-selected"); //confirm selected date is shown

            // Calculate expected date before selection
            var date = DateTime.Today.Subtract(TimeSpan.FromDays(60));
            var expectedDate = new DateTime(date.Year, date.Month, 23);

            // Select the date
            await comp.SelectDateAsync("23");

            // Wait for the date picker to update its state after selection
            await comp.WaitForAssertionAsync(() => picker.Instance.Date.Should().Be(expectedDate));
        }

        [Test]
        public async Task DatePickerBinding()
        {
            var comp = Context.Render<DatePickerBindingTest>();

            comp.FindAll("div.mud-picker-open").Count.Should().Be(0);
            await comp.Find(".mud-input-adornment button").ClickAsync();
            comp.FindAll("div.mud-picker-open").Count.Should().Be(1);

            var picker = comp.FindComponent<MudDatePicker>();

            comp.Markup.Should().Contain("mud-selected");

            picker.Instance.Date.Should().Be(comp.Instance.ExpiresOn);

            await comp.Find(".mud-overlay").ClickAsync();
            comp.FindAll("div.mud-picker-open").Count.Should().Be(0);

            var currentDate = comp.Instance.ExpiresOn;

            await comp.Find(".mud-button").ClickAsync();

            comp.Instance.ExpiresOn.Should().Be(currentDate!.Value.AddMonths(10));

            await comp.Find(".mud-input-adornment button").ClickAsync();
            comp.FindAll("div.mud-picker-open").Count.Should().Be(1);

            comp.Markup.Should().Contain("mud-selected");

            picker.Instance.Date.Should().Be(comp.Instance.ExpiresOn);
        }

        [Test]
        public async Task OpenTo12thMonth_NavigateBack_CheckMonth()
        {
            var comp = await OpenTo12ThMonth();
            var picker = comp.Instance;
            await comp.Find("div.mud-picker-calendar-header-switch > button:nth-child(1)").ClickAsync();
            picker.PickerMonth?.Month.Should().Be(11);
            picker.PickerMonth?.Year.Should().Be(DateTime.Now.Year);
        }

        [Test]
        public async Task OpenTo12thMonth_NavigateForward_CheckYear()
        {
            var comp = await OpenTo12ThMonth();
            var picker = comp.Instance;
            await comp.Find("div.mud-picker-calendar-header-switch > button:nth-child(3)").ClickAsync();
            picker.PickerMonth?.Month.Should().Be(1);
            picker.PickerMonth?.Year.Should().Be(DateTime.Now.Year + 1);
        }

        [Test]
        public async Task Open_ClickYear_ClickCurrentYear_Click2ndMonth_Click1_CheckDate()
        {
            var comp = await OpenPicker();
            await comp.Find("div.mud-picker-datepicker-toolbar > button.mud-button-year").ClickAsync();
            comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-year-container").Count.Should().Be(1);
            await comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-year-container > div.mud-picker-year").First(x => x.TrimmedText().Contains("2022")).ClickAsync();
            comp.FindAll("div.mud-picker-month-container").Count.Should().Be(1);
            await comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-month-container > button.mud-picker-month")[1].ClickAsync();
            comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-calendar-header").Count.Should().Be(1);
            await comp.SelectDateAsync("1");
            comp.Instance.Date?.Date.Should().Be(new DateTime(2022, 2, 1));
        }

        [Test]
        public async Task Open_FixYear_Click2ndMonth_Click3_CheckDate()
        {
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.FixYear, 2021));
            await comp.Find("div.mud-picker-datepicker-toolbar > button.mud-button-year").ClickAsync();
            comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-year-container").Count.Should().Be(0);
            await comp.Find("div.mud-picker-calendar-container > .mud-picker-calendar-header > .mud-picker-calendar-header-switch > .mud-button-month").ClickAsync();
            comp.FindAll("div.mud-picker-month-container").Count.Should().Be(1);
            await comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-month-container > button.mud-picker-month")[1].ClickAsync();
            comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-calendar-header").Count.Should().Be(1);
            await comp.SelectDateAsync("3");
            comp.Instance.Date?.Date.Should().Be(new DateTime(2021, 2, 3));
        }

        [Test]
        public async Task Open_FixDay_ClickYear_Click2ndMonth_CheckDate()
        {
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.FixDay, 1));
            await comp.Find("div.mud-picker-datepicker-toolbar > button.mud-button-year").ClickAsync();
            comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-year-container").Count.Should().Be(1);
            await comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-year-container > div.mud-picker-year").First(x => x.TrimmedText().Contains("2022")).ClickAsync();
            comp.FindAll("div.mud-picker-month-container").Count.Should().Be(1);
            await comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-month-container > button.mud-picker-month")[1].ClickAsync();
            comp.Instance.Date?.Date.Should().Be(new DateTime(2022, 2, 1));
        }

        [Test]
        public async Task Open_FixMonth_ClickYear_Click3_CheckDate()
        {
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.FixMonth, 1));
            comp.FindAll("div.mud-picker-calendar-container > .mud-picker-calendar-header > .mud-picker-calendar-header-switch > .mud-button-month").Count.Should().Be(0);
            await comp.Find("div.mud-picker-datepicker-toolbar > button.mud-button-year").ClickAsync();
            comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-year-container").Count.Should().Be(1);
            await comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-year-container > div.mud-picker-year").First(x => x.TrimmedText().Contains("2022")).ClickAsync();
            comp.FindAll("div.mud-picker-month-container").Count.Should().Be(0);
            comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-calendar-header").Count.Should().Be(1);
            await comp.SelectDateAsync("3");
            comp.Instance.Date?.Date.Should().Be(new DateTime(2022, 1, 3));
        }

        [Test]
        public async Task Open_FixYear_FixMonth_Click3_CheckDate()
        {
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.FixMonth, 1)
                .Add(x => x.FixYear, 2022));
            comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-year-container").Count.Should().Be(0);
            await comp.Find("div.mud-picker-datepicker-toolbar > button.mud-button-year").ClickAsync();
            comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-year-container").Count.Should().Be(0);
            comp.FindAll("div.mud-picker-calendar-container > .mud-picker-calendar-header > .mud-picker-calendar-header-switch > .mud-button-month").Count.Should().Be(0);
            comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-calendar-header").Count.Should().Be(1);
            await comp.SelectDateAsync("3");
            comp.Instance.Date?.Date.Should().Be(new DateTime(2022, 1, 3));
        }

        [Test]
        public async Task Open_FixMonth_FixDay_ClickYear2022_CheckDate()
        {
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.OpenTo, OpenTo.Year)
                .Add(x => x.FixMonth, 1)
                .Add(x => x.FixDay, 1));
            comp.FindAll("div.mud-picker-calendar-container > .mud-picker-calendar-header > .mud-picker-calendar-header-switch > .mud-button-month").Count.Should().Be(0);
            comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-year-container").Count.Should().Be(1);
            await comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-year-container > div.mud-picker-year").First(x => x.TrimmedText().Contains("2022")).ClickAsync();
            comp.Instance.Date?.Date.Should().Be(new DateTime(2022, 1, 1));
        }

        [Test]
        public async Task Open_FixYear_FixDay_Click3rdMonth_CheckDate()
        {
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.OpenTo, OpenTo.Month)
                .Add(x => x.FixYear, 2022)
                .Add(x => x.FixDay, 1));
            await comp.Find("div.mud-picker-datepicker-toolbar > button.mud-button-year").ClickAsync();
            comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-year-container").Count.Should().Be(0);
            comp.FindAll("div.mud-picker-month-container").Count.Should().Be(1);
            await comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-month-container > button.mud-picker-month")[2].ClickAsync();
            comp.Instance.Date?.Date.Should().Be(new DateTime(2022, 3, 1));
        }

        [Test]
        public async Task Open_FixDay_CheckOpenTo()
        {
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.FixDay, 1));
            comp.FindAll("div.mud-picker-month-container").Count.Should().Be(1);
        }

        [Test]
        public async Task Open_FixMonth_FixDay_CheckOpenTo()
        {
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.FixMonth, 1)
                .Add(x => x.FixDay, 1));
            comp.FindAll("div.mud-picker-year-container").Count.Should().Be(1);
        }

        [Test]
        public async Task Open_Programmatically_CheckOpen_Close_Programmatically_CheckClosed()
        {
            var comp = Context.Render<SimpleMudDatePickerTest>();
            comp.FindAll("div.mud-picker-content").Count.Should().Be(0);
            // open programmatically
            await comp.InvokeAsync(comp.Instance.Open);
            comp.FindAll("div.mud-picker-content").Count.Should().Be(1);
            // closing programmatically
            await comp.InvokeAsync(comp.Instance.Close);
            comp.FindAll("div.mud-picker-content").Count.Should().Be(0);
        }

        [Test]
        public async Task PersianCalendar()
        {
            var cal = new PersianCalendar();
            var date = new DateTime(2021, 02, 14);
            cal.GetYear(date).Should().Be(1399);
            cal.GetMonth(date).Should().Be(11);
            cal.GetDayOfMonth(date).Should().Be(26);
            // ---------------------------------------------------------------
            var comp = Context.Render<PersianDatePickerTest>();
            var datePicker = comp.FindComponent<MudDatePicker>();
            await comp.InvokeAsync(() => datePicker.Instance.OpenAsync());

            datePicker.Instance.Text.Should().Be("1399/11/26");
        }

        [Test]
        public async Task PersianCalendar_GoToDate()
        {
            var cal = new PersianCalendar();
            var comp = Context.Render<PersianDatePickerTest>();
            var datePicker = comp.FindComponent<MudDatePicker>().Instance;
            await comp.InvokeAsync(() => datePicker.OpenAsync());
            datePicker.Text.Should().Be("1399/11/26");
            await comp.InvokeAsync(() => datePicker.GoToDate(new DateTime(2024, 5, 8)));
            await comp.WaitForAssertionAsync(() => datePicker.Text.Should().Be("1403/02/19"));
            var button = comp
                .FindAll(".mud-button-root.mud-icon-button.mud-ripple.mud-ripple-icon.mud-picker-calendar-day.mud-day")
                .Single(x => x.GetAttribute("style") == "--day-id: 1;");
            button.TextContent.Should().Be("1");
        }

        [Test]
        public async Task PersianCalendarDefault()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            timeProvider.SetUtcNow(new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc));

            var comp = Context.Render<PersianDatePickerTest>(paramter => paramter.Add(p => p.Date, null));
            var datePicker = comp.FindComponent<MudDatePicker>().Instance;
            await comp.InvokeAsync(() => datePicker.OpenAsync());

            datePicker.Text.Should().BeNull();
            comp.Find("button.mud-button-year").TrimmedText().Equals("1403");
            comp.Find("button.mud-button-month").TrimmedText().Should().Contain("1403");
            comp.Find("button.mud-button-date").TrimmedText().Should().BeNullOrEmpty();
        }

        [Test]
        public async Task PersianCalendarFixedDay()
        {
            var cal = new PersianCalendar();
            var date = new DateTime(1404, 1, 1, cal);

            var comp = Context.Render<PersianDatePickerTest>(parameter => parameter.Add(p => p.Date, date).Add(p => p.FixDay, 1));

            comp.FindAll("button.mud-picker-month").Count.Should().Be(0);
            await comp.Find("input").ClickAsync();
            comp.FindAll("button.mud-picker-month").Count.Should().Be(12);
            await comp.FindAll("button.mud-picker-month")[0].ClickAsync();
            comp.Instance.Date?.Date.Should().Be(new DateTime(1404, 1, 1, cal));
        }

        [Test]
        public void SetPickerValue_CheckText()
        {
            var date = DateTime.Now;
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.Date, date));
            // select elements needed for the test
            var picker = comp.Instance;

            var text = date.ToShortDateString();

            picker.Text.Should().Be(text);
            ((IHtmlInputElement)comp.FindAll("input")[0]).Value.Should().Be(text);
        }

        [Test]
        public async Task IsDateDisabledFunc_DisablesCalendarDateButtons()
        {
            Func<DateTime, bool> isDisabledFunc = _ => true;
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.IsDateDisabledFunc, isDisabledFunc));

            comp.Instance.IsDateDisabledFunc.Should().Be(isDisabledFunc);
            comp.FindAll("button.mud-picker-calendar-day").Select(button => ((IHtmlButtonElement)button).IsDisabled)
                .Should().OnlyContain(disabled => disabled);
        }

        [Test]
        public async Task IsDateDisabledFunc_DisablesCalendarMonthButtons()
        {
            Func<DateTime, bool> isDisabledFunc = _ => true;
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.IsDateDisabledFunc, isDisabledFunc)
                .Add(x => x.OpenTo, OpenTo.Month)
                .Add(x => x.FixDay, 1));

            comp.Instance.IsDateDisabledFunc.Should().Be(isDisabledFunc);
            comp.FindAll("button.mud-picker-month").Select(button => ((IHtmlButtonElement)button).IsDisabled)
                .Should().OnlyContain(disabled => disabled);

            // None should be selected
            comp.FindAll("button.mud-picker-month > .mud-typography").Select(
                text => ((IHtmlElement)text).ClassList.Any(cls => cls == "mud-picker-month-select" || cls == "mud-primary-text"))
                .Should().OnlyContain(selected => selected == false);
        }

        [Test]
        public async Task DisableCalendarMonthButtonsWhenFixDayOutOfRange()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            timeProvider.SetUtcNow(new DateTime(2024, 2, 1, 0, 0, 0, DateTimeKind.Utc));

            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.OpenTo, OpenTo.Month)
                .Add(x => x.FixDay, 31));

            comp
                .FindAll("button.mud-picker-month")
                .Select(button => ((IHtmlButtonElement)button).IsDisabled)
                .Should()
                // Only months with 31 days not disabled
                .BeEquivalentTo(new[]
                    {
                        false,
                        true,
                        false,
                        true,
                        false,
                        true,
                        false,
                        false,
                        true,
                        false,
                        true,
                        false
                    },
                    options => options.WithStrictOrdering()
                );
        }

        [Test]
        public async Task IsDateDisabledFunc_DoesNotHaveEffectOnMonthsIfDayNotFixed()
        {
            Func<DateTime, bool> isDisabledFunc = _ => true;
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.IsDateDisabledFunc, isDisabledFunc)
                .Add(x => x.OpenTo, OpenTo.Month));

            comp.Instance.IsDateDisabledFunc.Should().Be(isDisabledFunc);
            comp.FindAll("button.mud-picker-month").Select(button => ((IHtmlButtonElement)button).IsDisabled)
                .Should().OnlyContain(disabled => disabled == false);
        }

        [Test]
        public async Task IsDateDisabledFunc_DoesNotHaveEffectOnMonthsIfFuncReturnsFalse()
        {
            Func<DateTime, bool> isDisabledFunc = _ => false;
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.IsDateDisabledFunc, isDisabledFunc)
                .Add(x => x.OpenTo, OpenTo.Month)
                .Add(x => x.FixDay, 1));

            comp.Instance.IsDateDisabledFunc.Should().Be(isDisabledFunc);
            comp.FindAll("button.mud-picker-month").Select(button => ((IHtmlButtonElement)button).IsDisabled)
                .Should().OnlyContain(disabled => disabled == false);
        }

        [TestCase(10, 8, 2, 2)]
        [TestCase(10, 9, 2, 2)]
        [TestCase(10, 10, 2, 1)]
        [TestCase(10, 11, 2, 1)]
        public async Task MinDateEffectOnDisablingMonthsIfDayFixed(int minDatesDay, int fixedDay, int month, int disabledOnes)
        {
            var currentDate = DateTime.Now;
            var minDate = new DateTime(currentDate.Year, month, minDatesDay);
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.MinDate, minDate)
                .Add(x => x.OpenTo, OpenTo.Month)
                .Add(x => x.FixDay, fixedDay));

            var expectedResult = new bool[12];
            for (var i = 0; i < disabledOnes; ++i)
            {
                expectedResult[i] = true;
            }

            comp.Instance.MinDate.Should().Be(minDate);
            comp.FindAll("button.mud-picker-month").Select(button => ((IHtmlButtonElement)button).IsDisabled)
                .Should().ContainInConsecutiveOrder(expectedResult);
        }

        [TestCase(10, 9, 11, 1)]
        [TestCase(10, 10, 11, 1)]
        [TestCase(10, 11, 11, 2)]
        [TestCase(10, 12, 11, 2)]
        public async Task MaxDateEffectOnDisablingMonthsIfDayFixed(int maxDatesDay, int fixedDay,
            int month, int disabledOnes)
        {
            var currentDate = DateTime.Now;
            var maxDate = new DateTime(currentDate.Year, month, maxDatesDay);
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.MaxDate, maxDate)
                .Add(x => x.OpenTo, OpenTo.Month)
                .Add(x => x.FixDay, fixedDay));

            var expectedResult = new bool[12];
            for (var i = 0; i < disabledOnes; ++i)
            {
                expectedResult[11 - i] = true;
            }

            comp.Instance.MaxDate.Should().Be(maxDate);
            comp.FindAll("button.mud-picker-month").Select(button => ((IHtmlButtonElement)button).IsDisabled)
                .Should().ContainInConsecutiveOrder(expectedResult);
        }

        [TestCase(30, 3, 2)]
        [TestCase(31, 3, 2)]
        [TestCase(1, 4, 3)]
        [TestCase(2, 4, 3)]
        public async Task MinDateEffectOnDisablingMonthsIfDayNotFixed(int minDatesDay, int month, int disabledOnes)
        {
            var currentYear = DateTime.Now.Year;
            var minDate = new DateTime(currentYear, month, minDatesDay);
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.MinDate, minDate)
                .Add(x => x.OpenTo, OpenTo.Month));

            var expectedResult = new bool[12];
            for (var i = 0; i < disabledOnes; ++i)
            {
                expectedResult[i] = true;
            }

            comp.Instance.MinDate.Should().Be(minDate);
            comp.FindAll("button.mud-picker-month").Select(button => ((IHtmlButtonElement)button).IsDisabled)
                .Should().ContainInConsecutiveOrder(expectedResult);
        }

        [TestCase(1, 10, 2)]
        [TestCase(2, 10, 2)]
        [TestCase(30, 9, 3)]
        [TestCase(29, 9, 3)]
        public async Task MaxDateEffectOnDisablingMonthsIfDayNotFixed(int maxDatesDay, int month, int disabledOnes)
        {
            var currentYear = DateTime.Now.Year;
            var maxDate = new DateTime(currentYear, month, maxDatesDay);
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.MaxDate, maxDate)
                .Add(x => x.OpenTo, OpenTo.Month));

            var expectedResult = new bool[12];
            for (var i = 0; i < disabledOnes; ++i)
            {
                expectedResult[11 - i] = true;
            }

            comp.Instance.MaxDate.Should().Be(maxDate);
            comp.FindAll("button.mud-picker-month").Select(button => ((IHtmlButtonElement)button).IsDisabled)
                .Should().ContainInConsecutiveOrder(expectedResult);
        }

        [Test]
        public async Task IsDateDisabledFunc_SettingDateToADisabledDateYieldsNull()
        {
            var wasEventCallbackCalled = false;
            Func<DateTime, bool> isDisabledFunc = _ => true;
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.IsDateDisabledFunc, isDisabledFunc)
                .Add(x => x.DateChanged, (DateTime? _) => wasEventCallbackCalled = true));

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(picker => picker.Date, DateTime.Now));

            comp.Instance.Date.Should().BeNull();
            wasEventCallbackCalled.Should().BeFalse();
        }

        [Test]
        public async Task IsDateDisabledFunc_SettingDateToAnEnabledDateYieldsTheDate()
        {
            var wasEventCallbackCalled = false;
            var today = DateTime.Today;
            Func<DateTime, bool> isDisabledFunc = date => date < today;
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.IsDateDisabledFunc, isDisabledFunc)
                .Add(x => x.DateChanged, (DateTime? _) => wasEventCallbackCalled = true));

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(picker => picker.Date, today));

            comp.Instance.Date.Should().Be(today);
            wasEventCallbackCalled.Should().BeFalse();
        }

        /// <summary>
        /// A parent assigning Date shows the new date without raising DateChanged (#10834).
        /// </summary>
        [Test]
        public async Task DateChanged_NotRaised_WhenParentSetsDate()
        {
            var changedCount = 0;
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.DateChanged, (DateTime? _) => changedCount++)
                .Add(x => x.Date, new DateTime(2020, 10, 26)));

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Date, new DateTime(2021, 3, 1)));

            comp.Find("input").GetAttribute("value").Should().Be("03/01/2021");
            changedCount.Should().Be(0);
        }

        [Test]
        public async Task IsDateDisabledFunc_NoDisabledDatesByDefault()
        {
            var comp = await OpenPicker();
            comp.FindAll("button.mud-picker-calendar-day").Select(button => ((IHtmlButtonElement)button).IsDisabled)
                .Should().OnlyContain(disabled => disabled == false);
        }

        [Test]
        //mud-button-root added for graying out and making buttons not clickable if month is disabled
        public async Task MonthButtons_ButtonRootClassPresent()
        {
            var comp = await OpenPicker(parameters => parameters.Add(x => x.FixDay, 1));
            var monthsCount = 12;

            comp.FindAll("button.mud-picker-month")
                .Should().HaveCount(monthsCount)
                .And.OnlyContain(button => button.ClassName != null && button.ClassName.Contains("mud-button-root"));
        }

        [Test]
        public async Task AdditionalDateClassesFunc_ClassIsAdded()
        {
            Func<DateTime, string> additionalDateClassesFunc = _ => "__addedtestclass__";

            var comp = await OpenPicker(parameters => parameters.Add(x => x.AdditionalDateClassesFunc, additionalDateClassesFunc));

            var daysCount = comp.FindAll("button.mud-picker-calendar-day")
                                .Select(button => (IHtmlButtonElement)button)
                                .Count();

            comp.FindAll("button.mud-picker-calendar-day")
                .Where(button => button.ClassName is not null && button.ClassName.Contains("__addedtestclass__"))
                .Should().HaveCount(daysCount);
        }

        // AutocompleteDatePickerTest initializes to a fixed date (2025-06-10); these tests select the 15th,
        // so a commit is observable as a change from the 10th to the 15th regardless of the run date.
        [Test]
        public async Task DatePicker_WithPickerActions_DayClickDoesNotAutoCommitOrClose()
        {
            var comp = Context.Render<AutocompleteDatePickerTest>();
            var datePicker = comp.FindComponent<MudDatePicker>();
            var initialDate = datePicker.Instance.Date;
            initialDate.Should().Be(new DateTime(2025, 6, 10));

            await comp.InvokeAsync(datePicker.Instance.OpenAsync);
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-popover-open").Count.Should().Be(1));

            await comp.SelectDateAsync("15");

            // With PickerActions defined and AutoClose off, the click waits for the OK button:
            // neither the value nor the open state changes.
            datePicker.Instance.Date.Should().Be(initialDate);
            comp.FindAll("div.mud-popover-open").Count.Should().Be(1);

            // ClearAsync also leaves the popover open while AutoClose is off.
            await comp.InvokeAsync(() => datePicker.Instance.ClearAsync());
            datePicker.Instance.Date.Should().BeNull();
            comp.FindAll("div.mud-popover-open").Count.Should().Be(1);
        }

        [Test]
        public async Task DatePicker_WithAutoClose_DayClickCommitsAndCloses()
        {
            // ClosingDelay = 0 removes the post-commit close timer so the day click commits the value
            // and closes the popover deterministically, without depending on a timer settling (the commit
            // runs on a pooled thread, so advancing a fake clock after the commit races the timer and hangs).
            var comp = Context.Render<AutocompleteDatePickerTest>(parameters => parameters
                .Add(p => p.AutoClose, true)
                .Add(p => p.ClosingDelay, 0));
            var datePicker = comp.FindComponent<MudDatePicker>();

            await comp.InvokeAsync(datePicker.Instance.OpenAsync);
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-popover-open").Count.Should().Be(1));

            // The initial date is the 10th, so committing the 15th is an observable change.
            await comp.SelectDateAsync("15");

            await comp.WaitForAssertionAsync(() =>
            {
                datePicker.Instance.Date.Should().Be(new DateTime(2025, 6, 15));
                comp.FindAll("div.mud-popover-open").Count.Should().Be(0);
            });
        }

        [Test]
        public async Task DatePicker_ClearAsync_WithAutoClose_ClosesPopover()
        {
            var comp = Context.Render<AutocompleteDatePickerTest>(parameters => parameters.Add(p => p.AutoClose, true));
            var datePicker = comp.FindComponent<MudDatePicker>();

            await comp.InvokeAsync(datePicker.Instance.OpenAsync);
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-popover-open").Count.Should().Be(1));

            await comp.InvokeAsync(() => datePicker.Instance.ClearAsync());

            // ClearAsync clears the value and, because AutoClose is on, closes the popover.
            datePicker.Instance.Date.Should().BeNull();
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-popover-open").Count.Should().Be(0));
        }

        /// <summary>
        /// ResetAsync on a static picker, which has no input to route the reset through, clears a bound Date, its text, and the touched state (#9692).
        /// </summary>
        [Test]
        public async Task DatePicker_ResetAsync_Static_ShouldClearBoundDateAndTouched()
        {
            DateTime? boundDate = new DateTime(2021, 3, 10);
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Bind(p => p.Date, boundDate, date => boundDate = date));
            var picker = comp.Instance;

            await comp.SelectDateAsync("15");
            boundDate.Should().Be(new DateTime(2021, 3, 15));
            picker.Touched.Should().BeTrue();

            await comp.InvokeAsync(() => picker.ResetAsync());

            boundDate.Should().BeNull();
            picker.Date.Should().BeNull();
            picker.Text.Should().BeNullOrEmpty();
            picker.Touched.Should().BeFalse();
        }

        /// <summary>
        /// ResetAsync right after typing unparsable text still clears it, even though clearing on its own is debounced at that point.
        /// </summary>
        [Test]
        public async Task DatePicker_ResetAsync_ShouldClearInvalidTextInsideDebounceWindow()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            timeProvider.SetUtcNow(new DateTime(2024, 8, 22, 12, 0, 0, DateTimeKind.Utc));
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.Editable, true));
            var picker = comp.Instance;
            await comp.Find("input").ChangeAsync("abc");
            picker.Text.Should().Be("abc");
            picker.ConversionError.Should().BeTrue();

            await comp.InvokeAsync(() => picker.ResetAsync());

            picker.Text.Should().BeNullOrEmpty();
            comp.Find("input").GetAttribute("value").Should().BeNullOrEmpty();
            picker.ConversionError.Should().BeFalse();
            picker.Touched.Should().BeFalse();
        }

        /// <summary>
        /// ResetAsync moves the calendar off the cleared date's month back to the current month (#9692).
        /// </summary>
        [Test]
        public async Task DatePicker_ResetAsync_ShouldReturnPickerMonthToCurrentMonth()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            timeProvider.SetUtcNow(new DateTime(2024, 8, 22, 12, 0, 0, DateTimeKind.Utc));
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.Date, new DateTime(2021, 3, 10)));
            var picker = comp.Instance;
            picker.PickerMonth.Should().Be(new DateTime(2021, 3, 1));

            await comp.InvokeAsync(() => picker.ResetAsync());

            picker.Date.Should().BeNull();
            picker.PickerMonth.Should().Be(new DateTime(2024, 8, 1));
        }

        /// <summary>
        /// ResetAsync returns the calendar to StartMonth when one is set, not to the month the user navigated to.
        /// </summary>
        [Test]
        public async Task DatePicker_ResetAsync_ShouldReturnPickerMonthToStartMonth()
        {
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.StartMonth, new DateTime(2023, 5, 1)));
            var picker = comp.Instance;
            picker.PickerMonth.Should().Be(new DateTime(2023, 5, 1));

            await comp.Find("button.mud-picker-nav-button-next").ClickAsync();
            picker.PickerMonth.Should().Be(new DateTime(2023, 6, 1));

            await comp.InvokeAsync(() => picker.ResetAsync());

            picker.PickerMonth.Should().Be(new DateTime(2023, 5, 1));
            comp.Find("button.mud-button-month").TrimmedText().Should().Be("2023 May");
        }

        /// <summary>
        /// ResetAsync returns a picker with FixYear, and optionally FixMonth, to the fixed month it starts on instead of the current month.
        /// </summary>
        [TestCase(null, 1)]
        [TestCase(5, 5)]
        public async Task DatePicker_ResetAsync_ShouldReturnPickerMonthToFixedMonth(int? fixMonth, int expectedMonth)
        {
            var timeProvider = Context.AddFakeTimeProvider();
            timeProvider.SetUtcNow(new DateTime(2024, 8, 22, 12, 0, 0, DateTimeKind.Utc));
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.FixYear, 2020)
                .Add(p => p.FixMonth, fixMonth)
                .Add(p => p.Date, new DateTime(2020, fixMonth ?? 7, 15)));
            var picker = comp.Instance;
            picker.PickerMonth.Should().Be(new DateTime(2020, fixMonth ?? 7, 1));

            await comp.InvokeAsync(() => picker.ResetAsync());

            picker.Date.Should().BeNull();
            picker.PickerMonth.Should().Be(new DateTime(2020, expectedMonth, 1));
        }

        /// <summary>
        /// ResetAsync does not keep a month reached by keyboard navigation, which moves the highlighted day along with the calendar.
        /// </summary>
        [Test]
        public async Task DatePicker_ResetAsync_ShouldDiscardKeyboardNavigatedMonth()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var timeProvider = Context.AddFakeTimeProvider();
            timeProvider.SetUtcNow(new DateTime(2024, 8, 22, 12, 0, 0, DateTimeKind.Utc));
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.PickerVariant, PickerVariant.Static));
            var picker = comp.Instance;

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(picker.ElementId, new KeyboardEventArgs { Key = "ArrowRight", Type = "keydown", ShiftKey = true }));
            picker.PickerMonth.Should().Be(new DateTime(2024, 9, 1));

            await comp.InvokeAsync(() => picker.ResetAsync());

            picker.PickerMonth.Should().Be(new DateTime(2024, 8, 1));
        }

        [Test]
        public async Task CheckReadOnly()
        {
            // Define a date for comparison
            var now = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day);

            // Get access to the datepicker of the instance
            var comp = Context.Render<SimpleMudDatePickerTest>();
            var picker = comp.Instance;

            // Open the datepicker
            await picker.Open();

            // Clicking a day button to select a date
            // It must be a different day than the day of now!
            // So the test is working when the day is 20
            if (now.Day != 20)
            {
                await comp.SelectDateAsync("20");
            }
            else
            {
                await comp.SelectDateAsync("19");
            }

            // Close the datepicker
            await picker.Close();

            // Check that the date should be equal to the new date 19 or 20
            if (now.Day != 20)
            {
                picker.Date.Should().Be(new DateTime(now.Year, now.Month, 20));
            }
            else
            {
                picker.Date.Should().Be(new DateTime(now.Year, now.Month, 19));
            }

            // Change the value of readonly and update the value of now
            if (picker.Date is not null)
            {
                now = picker.Date.Value;
            }

            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Readonly, true));

            // Open the datepicker
            await picker.Open();

            // Clicking a day button to select a date
            if (now.Day != 21)
            {
                await comp.SelectDateAsync("22");
            }
            else
            {
                await comp.SelectDateAsync("21");
            }

            // Close the datepicker
            await picker.Close();

            // Check that the date should remain the same because readonly is true
            picker.Date.Should().Be(now);
        }

        [Test]
        public async Task StaticReadOnly_ShouldNotChangeDate()
        {
            var initialDate = new DateTime(2025, 6, 15);
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.ReadOnly, true)
                .Add(p => p.Date, initialDate));
            var picker = comp.Instance;

            // Try to select a different day - should be blocked by ReadOnly
            await comp.SelectDateAsync("10");

            // Date should remain unchanged because ReadOnly is true
            picker.Date.Should().Be(initialDate);
        }

        [Test]
        public async Task LiteralText_WithBoundDate_DoesNotLoopOnSelection()
        {
            // #13439: a literal Text ("Broken") alongside a bound Date froze the page. The unparseable Text
            // was re-parsed to null on every render and pushed back through DateChanged, fighting the bound
            // Date and spinning an infinite render loop. Picking a date must fire DateChanged a bounded number
            // of times and leave the picked value in place.
            var comp = Context.Render<DatePickerTextLoopTest>();
            var picker = comp.Instance.Picker;

            await comp.SelectDateAsync("15");

            comp.Instance.LoopGuardTripped.Should().BeFalse("a literal Text must not spin an infinite render loop");
            comp.Instance.DateChangedCount.Should().BeLessThan(5);
            picker.Date.Should().NotBeNull();
            picker.Date!.Value.Day.Should().Be(15);
        }

        // In the editable path a month/year click advances the view (Year->Month, Month->Date); the ReadOnly
        // guard must suppress that, so the originally-shown container stays put. Asserting the view (not Date,
        // which a month/year click never commits anyway) is what actually proves the guard.
        [Test]
        [TestCase(OpenTo.Year, "div.mud-picker-year-container", "div.mud-picker-year")]
        [TestCase(OpenTo.Month, "div.mud-picker-month-container", "button.mud-picker-month")]
        public async Task StaticReadOnly_MonthOrYearClick_DoesNotAdvanceView(OpenTo openTo, string container, string entry)
        {
            var initialDate = new DateTime(2025, 6, 15);
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.ReadOnly, true)
                .Add(p => p.OpenTo, openTo)
                .Add(p => p.Date, initialDate));
            var picker = comp.Instance;

            // The requested view is shown.
            comp.FindAll(container).Count.Should().Be(1);

            await comp.FindAll(entry)[0].ClickAsync();

            // ReadOnly blocks the click: the view does not advance and the date is untouched.
            comp.FindAll(container).Count.Should().Be(1);
            picker.Date.Should().Be(initialDate);
        }

        [Test]
        public void ShowWeekNumbers_RendersWeekNumberColumn()
        {
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.ShowWeekNumbers, true)
                .Add(p => p.Culture, new CultureInfo("en-US"))
                .Add(p => p.PickerMonth, new DateTime(2025, 1, 1)));

            // A week cell is rendered in the header plus one per calendar row.
            comp.FindAll(".mud-picker-calendar-week").Count.Should().BeGreaterThan(1);

            // The first calendar week of January is week 1.
            var weekNumbers = comp.FindAll(".mud-picker-calendar-week-text")
                .Select(x => x.TrimmedText())
                .Where(t => !string.IsNullOrEmpty(t))
                .ToList();
            weekNumbers.Should().Contain("1");
        }

        [Test]
        public void For_WithoutExplicitLabel_UsesLabelAttribute()
        {
            var model = new DisplayNameLabelClass();

            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.For, () => model.Date));
            comp.Instance.Label.Should().Be("Date LabelAttribute");

            // An explicit Label always wins over the [Label] attribute.
            var explicitLabel = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.For, () => model.Date)
                .Add(p => p.Label, "Explicit"));
            explicitLabel.Instance.Label.Should().Be("Explicit");
        }

        [Test]
        public void Mask_Parameter_RoundTrips()
        {
            var mask = new DateMask("0000-00-00");
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.Editable, true)
                .Add(p => p.Mask, mask));

            comp.Instance.Mask.Should().BeSameAs(mask);
        }

        /// <summary>
        /// Setting the bound date to null from code must clear the masked input, not just the Date and Text properties: https://github.com/MudBlazor/MudBlazor/issues/12822.
        /// </summary>
        [Test]
        public async Task Mask_ClearingDateFromCode_ClearsTheInput()
        {
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.Editable, true)
                .Add(p => p.Mask, new DateMask("dd/MM/yyyy"))
                .Add(p => p.Date, new DateTime(2026, 6, 15)));

            comp.Find("input").GetAttribute("value").Should().NotBeNullOrEmpty();

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Date, (DateTime?)null));

            comp.Instance.Date.Should().BeNull();
            comp.Instance.Text.Should().BeNullOrEmpty();
            comp.Find("input").GetAttribute("value").Should().BeNullOrEmpty();
        }

        /// <summary>
        /// Typing into a masked, editable picker must survive the re-render a parent runs while the date is still incomplete: https://github.com/MudBlazor/MudBlazor/issues/13887.
        /// </summary>
        [Test]
        public async Task Mask_TypingInsideFormWithBoundErrors_KeepsTheTypedText()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            // Model the real gap between a keystroke and the re-render that the form's bound Errors triggers.
            // Every clock read lands past the debounce window in SetDateAsync, which is where the parameter write used to discard the text.
            Context.AddFakeTimeProvider().AutoAdvanceAmount = TimeSpan.FromMilliseconds(150);
            var comp = Context.Render<DatePickerFormErrorsTypingTest>();
            var picker = comp.FindComponent<MudDatePicker>().Instance;
            var mask = comp.FindComponent<MudMask>().Instance;

            var expected = new[] { "1", "15/", "15/0", "15/06/", "15/06/2", "15/06/20", "15/06/202", "15/06/2026" };
            var index = 0;
            foreach (var key in "15062026")
            {
                await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(mask.ElementId, new KeyboardEventArgs { Key = key.ToString() }));

                picker.Text.Should().Be(expected[index], $"the text must survive the parent re-render after the '{key}' keystroke");
                comp.Find("input").GetAttribute("value").Should().Be(expected[index]);
                index++;
            }

            picker.Date.Should().Be(new DateTime(2026, 6, 15));
            comp.Instance.Date.Should().Be(new DateTime(2026, 6, 15));
        }

        [Test]
        public async Task FocusSelectAndSelectRange_AreNoOps_WhenNoInputIsRendered()
        {
            // A Static picker renders no text input, so _inputReference stays null and these must not throw.
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.PickerVariant, PickerVariant.Static));
            var picker = comp.Instance;

            var act = async () => await comp.InvokeAsync(async () =>
            {
                await picker.FocusAsync();
                await picker.SelectAsync();
                await picker.SelectRangeAsync(0, 1);
            });

            await act.Should().NotThrowAsync();
        }

        [Test]
        public async Task CheckDateTimeMinValue()
        {
            // Get access to the datepicker of the instance
            var comp = Context.Render<DateTimeMinValueDatePickerTest>();
            var datePicker = comp.FindComponent<MudDatePicker>();

            // Open the datepicker
            await comp.InvokeAsync(() => datePicker.Instance.OpenAsync());

            // An error should be raised if the datepicker could not be not opened and the days could not generated
            // It means that there would be an exception!
            await comp.SelectDateAsync("1");
        }

        /// <summary>
        /// Tests if all buttons have type="button" to prevent accidental form submits.
        /// </summary>
        /// <param name="navigateToMonthSelection">If true navigates to the month selection page.</param>
        [Test]
        [TestCase(false)]
        [TestCase(true)]
        public async Task CheckButtonType(bool navigateToMonthSelection)
        {
            var dateComp = Context.Render<MudDatePicker>(p =>
            p.Add(x => x.PickerVariant, PickerVariant.Dialog));

            //open picker
            await dateComp.Find(".mud-picker input").ClickAsync();

            //navigate to month selection
            if (navigateToMonthSelection)
            {
                await dateComp.Find(".mud-picker button.mud-picker-calendar-header-transition").ClickAsync();
            }

            var buttons = dateComp.FindAll(".mud-picker button");
            //expected values
            foreach (var button in buttons)
            {
                button.ToMarkup().Contains("type=\"button\"").Should().BeTrue();
            }
        }

        [Test]
        public async Task DatePicker_Editable()
        {
            var comp = Context.Render<SimpleMudDatePickerTest>();

            var cultureInfo = new CultureInfo("en-US");

            var datePickerComponent = comp.FindComponent<MudDatePicker>();
            await datePickerComponent.SetParametersAndRenderAsync(parameters => parameters
                .Add(parameter => parameter.Editable, true)
                .Add(parameter => parameter.Culture, cultureInfo));

            var datePicker = datePickerComponent.Instance;

            await comp.Find("input").ChangeAsync("10/10/2020");
            await comp.WaitForAssertionAsync(() => datePicker.Date.Should().Be(new DateTime(2020, 10, 10)));
            await comp.WaitForAssertionAsync(() => datePicker.PickerMonth.Should().Be(new DateTime(2020, 10, 1)));

            await comp.InvokeAsync(datePicker.OpenAsync);
            await comp.WaitForAssertionAsync(() => datePicker.PickerMonth.Should().Be(new DateTime(2020, 10, 01)));
        }

        /// <summary>
        /// Reopening an editable picker returns the calendar to the month of the typed date, even after navigating away from it.
        /// </summary>
        [Test]
        public async Task DatePicker_Editable_Reopen_ShouldReturnToTypedMonth()
        {
            var comp = Context.Render<SimpleMudDatePickerTest>();
            var datePickerComponent = comp.FindComponent<MudDatePicker>();
            await datePickerComponent.SetParametersAndRenderAsync(parameters => parameters
                .Add(parameter => parameter.Editable, true)
                .Add(parameter => parameter.Culture, CultureInfo.InvariantCulture));
            var datePicker = datePickerComponent.Instance;

            await comp.Find("input").ChangeAsync("10/10/2020");
            await comp.WaitForAssertionAsync(() => datePicker.Date.Should().Be(new DateTime(2020, 10, 10)));

            await comp.InvokeAsync(datePicker.OpenAsync);
            await comp.Find("button.mud-picker-nav-button-next").ClickAsync();
            datePicker.PickerMonth.Should().Be(new DateTime(2020, 11, 1));
            await comp.InvokeAsync(() => datePicker.CloseAsync(false));

            await comp.InvokeAsync(datePicker.OpenAsync);

            datePicker.PickerMonth.Should().Be(new DateTime(2020, 10, 1));
            datePicker.ConversionError.Should().BeFalse();
        }

        /// <summary>
        /// An editable date picker opens on Alt+ArrowDown, while a plain ArrowDown doesn't open it, as in the APG combobox pattern.
        /// </summary>
        [Test]
        public async Task Editable_AltArrowDown_Opens()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDatePicker>(parameters => parameters.Add(x => x.Editable, true));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(comp.Instance.ElementId, new KeyboardEventArgs { Key = "ArrowDown", Type = "keydown" }));
            provider.FindAll("div.mud-picker-open").Should().BeEmpty();

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(comp.Instance.ElementId, new KeyboardEventArgs { Key = "ArrowDown", AltKey = true, Type = "keydown" }));
            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(1));
        }

        /// <summary>
        /// The date picker keeps focus in its input when opened from the keyboard, because the arrow keys drive its calendar from there (#10568).
        /// </summary>
        [Test]
        public async Task KeyboardOpen_KeepsFocusInInput()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDatePicker>();

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(comp.Instance.ElementId, new KeyboardEventArgs { Key = "Enter", Type = "keydown" }));

            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(1));
            provider.FindAll(".mud-focus-trap").Should().BeEmpty();
        }

        /// <summary>
        /// A named picker's input is a combobox that reports whether its dialog is open and points at it while it is (#10568).
        /// </summary>
        [TestCase(PickerVariant.Inline)]
        [TestCase(PickerVariant.Dialog)]
        public async Task Input_ExposesComboboxForPopup(PickerVariant variant)
        {
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.Label, "Delivery date")
                .Add(x => x.PickerVariant, variant));

            var input = comp.Find("input");
            input.GetAttribute("role").Should().Be("combobox");
            input.GetAttribute("aria-haspopup").Should().Be("dialog");
            input.GetAttribute("aria-expanded").Should().Be("false");
            input.HasAttribute("aria-controls").Should().BeFalse("the closed popup is not rendered");

            await comp.InvokeAsync(comp.Instance.OpenAsync);

            input = comp.Find("input");
            input.GetAttribute("aria-expanded").Should().Be("true");
            var popupId = input.GetAttribute("aria-controls");
            popupId.Should().NotBeNullOrEmpty();
            // The inline popup renders in the popover provider, while the dialog variant's overlay renders in place.
            await provider.WaitForAssertionAsync(() => provider.FindAll($"#{popupId}").Concat(comp.FindAll($"#{popupId}"))
                .Should().ContainSingle().Which.GetAttribute("role").Should().Be("dialog"));

            await comp.InvokeAsync(() => comp.Instance.CloseAsync(false));

            input = comp.Find("input");
            input.GetAttribute("aria-expanded").Should().Be("false");
            input.HasAttribute("aria-controls").Should().BeFalse();
        }

        /// <summary>
        /// Attributes the caller puts on the picker win over the generated combobox attributes (#10568).
        /// </summary>
        [Test]
        public void Input_CallerAttributesOverrideCombobox()
        {
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.Label, "Delivery date")
                .AddUnmatched("role", "textbox")
                .AddUnmatched("aria-haspopup", "grid"));

            var input = comp.Find("input");
            input.GetAttribute("role").Should().Be("textbox");
            input.GetAttribute("aria-haspopup").Should().Be("grid");
            input.GetAttribute("aria-expanded").Should().Be("false");
        }

        /// <summary>
        /// A caller's id stays on the input while the inline popup is open, and the popup's paper keeps the caller's other attributes.
        /// </summary>
        [Test]
        public async Task CallerId_StaysUniqueWhileOpen()
        {
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .AddUnmatched("id", "delivery")
                .AddUnmatched("data-test", "delivery-picker"));

            await comp.InvokeAsync(comp.Instance.OpenAsync);
            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(1));

            comp.FindAll("#delivery").Concat(provider.FindAll("#delivery")).Should().ContainSingle().Which.TagName.Should().Be("INPUT");
            provider.Find(".mud-picker-paper").GetAttribute("data-test").Should().Be("delivery-picker");
        }

        /// <summary>
        /// A picker without a name has an unnamed popup with no role, so its input claims no popup (#10568).
        /// </summary>
        [Test]
        public void Input_UnnamedPicker_HasNoCombobox()
        {
            var input = Context.Render<MudDatePicker>().Find("input");

            input.HasAttribute("role").Should().BeFalse();
            input.HasAttribute("aria-haspopup").Should().BeFalse();
            input.HasAttribute("aria-expanded").Should().BeFalse();
        }

        [Test]
        public async Task DatePicker_KeyboardNavigation()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var comp = Context.Render<SimpleMudDatePickerTest>();
            var datePickerComponent = comp.FindComponent<MudDatePicker>();
            var datePicker = datePickerComponent.Instance;

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = "Enter", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = "Escape", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = " ", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = " ", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = "ArrowDown", AltKey = true, Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = "ArrowUp", AltKey = true, Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = "NumpadEnter", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = "Tab", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0));

            await datePickerComponent.SetParametersAndRenderAsync(parameters => parameters.Add(parameter => parameter.Disabled, true));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = "Enter", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0));

            await comp.InvokeAsync(() => datePicker.ToggleOpenAsync());
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));

            await comp.InvokeAsync(() => datePicker.ToggleOpenAsync());
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0));

            await comp.InvokeAsync(() => datePicker.ToggleStateAsync());
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0));

            await datePickerComponent.SetParametersAndRenderAsync(parameters => parameters.Add(parameter => parameter.Disabled, false));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = "NumpadEnter", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));

            await comp.InvokeAsync(datePicker.ToggleStateAsync);
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));
        }

        [Test]
        public async Task DatePicker_KeyboardNavigation_SelectDate()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var comp = Context.Render<SimpleMudDatePickerTest>();
            var startDate = new DateTime(2022, 12, 31, new CultureInfo("en-US").Calendar);
            var expectedDate1 = new DateTime(2021, 1, 23, new CultureInfo("en-US").Calendar);
            var expectedDate2 = new DateTime(2023, 11, 22, new CultureInfo("en-US").Calendar);

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(parameter => parameter.Date, startDate)
                .Add(parameter => parameter.OpenTo, OpenTo.Year));
            var datePickerComponent = comp.FindComponent<MudDatePicker>();
            var datePicker = datePickerComponent.Instance;

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));

            //year
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowUp", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            //month
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowRight", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            //date
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowRight", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowLeft", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowLeft", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowUp", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowUp", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowDown", Type = "keydown", }));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0));
            datePicker.Date.Should().Be(expectedDate1);

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));

            //year
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowDown", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            //month
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowLeft", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            //date
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowLeft", Type = "keydown", }));
            // select month with shift key
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowLeft", Type = "keydown", ShiftKey = true }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowLeft", Type = "keydown", ShiftKey = true }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowRight", Type = "keydown", ShiftKey = true }));
            // select year with shift key
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowUp", Type = "keydown", ShiftKey = true }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowDown", Type = "keydown", ShiftKey = true }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowDown", Type = "keydown", ShiftKey = true }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0));
            datePicker.Date.Should().Be(expectedDate2);
        }

        [Test]
        public async Task DatePicker_KeyboardNavigation_SelectMonth()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var comp = Context.Render<SimpleMudDatePickerTest>();
            var startDate = new DateTime(2022, 12, 31, new CultureInfo("en-US").Calendar);
            var expectedDate1 = new DateTime(2022, 1, 28, new CultureInfo("en-US").Calendar);
            var expectedDate2 = new DateTime(2023, 1, 28, new CultureInfo("en-US").Calendar);

            // The harness binds PickerMonth, so pass the start date's month too, or the calendar keeps showing the month bound at first render.
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(parameter => parameter.Date, startDate)
                .Add(parameter => parameter.PickerMonth, new DateTime(2022, 12, 1))
                .Add(parameter => parameter.OpenTo, OpenTo.Month));
            var datePickerComponent = comp.FindComponent<MudDatePicker>();
            var datePicker = datePickerComponent.Instance;

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowUp", Type = "keydown" }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowRight", Type = "keydown" }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowRight", Type = "keydown" }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowUp", Type = "keydown" }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowUp", Type = "keydown" }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowUp", Type = "keydown" }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowLeft", Type = "keydown" }));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0));
            datePicker.Date.Should().Be(expectedDate1);

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));
            // select year with shift key
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowUp", Type = "keydown", ShiftKey = true }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowDown", Type = "keydown", ShiftKey = true }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowDown", Type = "keydown", ShiftKey = true }));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0));
            datePicker.Date.Should().Be(expectedDate2);

        }

        [Test]
        public async Task DatePicker_KeyboardNavigation_BackspacePreviousView()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var comp = Context.Render<SimpleMudDatePickerTest>();
            var startDate = new DateTime(2022, 12, 31, new CultureInfo("en-US").Calendar);
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(parameter => parameter.Date, startDate)
                .Add(parameter => parameter.OpenTo, OpenTo.Year));
            var datePickerComponent = comp.FindComponent<MudDatePicker>();
            var datePicker = datePickerComponent.Instance;

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));

            //year
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowUp", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            //month
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowRight", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            //date
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowRight", Type = "keydown", }));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Backspace", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Backspace", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Backspace", Type = "keydown", }));

            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0));
            // no change to date should happen
            datePicker.Date.Should().Be(startDate);

        }

        /// <summary>
        /// Delete or Backspace leaves a closed, non-editable Clearable picker in the state its clear button does, including the required error (#10568).
        /// </summary>
        [TestCase("Delete")]
        [TestCase("Backspace")]
        public async Task DatePicker_DeleteKey_ClearsLikeClearButton(string key)
        {
            var keys = Context.AddKeyInterceptorService();
            var buttonChanges = new List<DateTime?>();
            var keyChanges = new List<DateTime?>();
            var byButton = RenderClearablePicker(buttonChanges);
            var byKey = RenderClearablePicker(keyChanges);

            await byButton.Find(".mud-input-clear-button").ClickAsync();
            await byKey.InvokeAsync(() => keys.OnKeyDown(byKey.Instance.ElementId, new KeyboardEventArgs { Key = key, Type = "keydown" }));

            byKey.Instance.Date.Should().BeNull();
            keyChanges.Should().ContainSingle().Which.Should().BeNull();
            keyChanges.Should().Equal(buttonChanges);
            byKey.Instance.Text.Should().Be(byButton.Instance.Text);
            byKey.Instance.Touched.Should().Be(byButton.Instance.Touched);
            byKey.Instance.ValidationErrors.Should().ContainSingle().And.Equal(byButton.Instance.ValidationErrors);
            byKey.Find("input").GetAttribute("value").Should().BeNullOrEmpty();

            IRenderedComponent<MudDatePicker> RenderClearablePicker(List<DateTime?> changes) => Context.Render<MudDatePicker>(p => p
                .Add(x => x.Clearable, true)
                .Add(x => x.Required, true)
                .Add(x => x.Date, new DateTime(2022, 12, 31))
                .Add(x => x.DateChanged, date => changes.Add(date)));
        }

        /// <summary>
        /// An editable picker keeps Delete and Backspace for editing its text, so they never clear the date (#10568).
        /// </summary>
        [TestCase("Delete")]
        [TestCase("Backspace")]
        public async Task DatePicker_DeleteKey_KeepsEditableDate(string key)
        {
            var keys = Context.AddKeyInterceptorService();
            var date = new DateTime(2022, 12, 31);
            var comp = Context.Render<MudDatePicker>(p => p
                .Add(x => x.Clearable, true)
                .Add(x => x.Editable, true)
                .Add(x => x.Date, date));

            await comp.InvokeAsync(() => keys.OnKeyDown(comp.Instance.ElementId, new KeyboardEventArgs { Key = key, Type = "keydown" }));

            comp.Instance.Date.Should().Be(date);
        }

        /// <summary>
        /// Backspace in the open calendar goes back a view and finally closes it, without clearing a Clearable picker on the way out (#10568).
        /// </summary>
        [Test]
        public async Task DatePicker_BackspaceInOpenCalendar_DoesNotClear()
        {
            var keys = Context.AddKeyInterceptorService();
            var date = new DateTime(2022, 12, 31);
            var closedCount = 0;
            var comp = Context.Render<MudDatePicker>(p => p
                .Add(x => x.Clearable, true)
                .Add(x => x.Date, date)
                .Add(x => x.PickerClosed, () => closedCount++));

            await PressAsync("Enter");
            // The date view steps back to the month view, then the year view, and the third press closes the calendar.
            await PressAsync("Backspace");
            await PressAsync("Backspace");
            await PressAsync("Backspace");

            closedCount.Should().Be(1);
            comp.Instance.Date.Should().Be(date);

            Task PressAsync(string key) => comp.InvokeAsync(() => keys.OnKeyDown(comp.Instance.ElementId, new KeyboardEventArgs { Key = key, Type = "keydown" }));
        }

        /// <summary>
        /// Backspace while typing in a closed picker leaves the calendar alone instead of closing it again and raising PickerClosed (#10568).
        /// </summary>
        [Test]
        public async Task DatePicker_BackspaceWhileClosed_DoesNotRaisePickerClosed()
        {
            var keys = Context.AddKeyInterceptorService();
            var closedCount = 0;
            var comp = Context.Render<MudDatePicker>(p => p
                .Add(x => x.Editable, true)
                .Add(x => x.OpenTo, OpenTo.Year)
                .Add(x => x.PickerClosed, () => closedCount++));

            await comp.InvokeAsync(() => keys.OnKeyDown(comp.Instance.ElementId, new KeyboardEventArgs { Key = "Backspace", Type = "keydown" }));

            closedCount.Should().Be(0);
        }

        /// <summary>
        /// A day the arrow keys moved to is dropped when Escape or Alt+ArrowUp closes the calendar, so closing it again after opening it with an arrow key doesn't save that day.
        /// </summary>
        [TestCase("ArrowDown", "Escape")]
        [TestCase("ArrowDown", "Alt+ArrowUp")]
        [TestCase("ArrowUp", "Escape")]
        public async Task DatePicker_ReopenWithArrowAfterCancel_KeepsDate(string openWith, string cancelWith)
        {
            var keys = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var changes = new List<DateTime?>();
            var comp = Context.Render<MudDatePicker>(p => p
                .Add(x => x.Date, new DateTime(2024, 5, 10))
                .Add(x => x.DateChanged, changes.Add));

            await PressKeysAsync(comp, keys, openWith, "ArrowRight");
            provider.Find("button.mud-selected").TextContent.Trim().Should().Be("11");
            await PressKeysAsync(comp, keys, cancelWith);
            provider.FindAll("div.mud-popover-open").Should().BeEmpty();

            await PressKeysAsync(comp, keys, openWith);
            provider.Find("button.mud-selected").TextContent.Trim().Should().Be("10");
            // What a click outside calls.
            await comp.InvokeAsync(() => comp.Instance.CloseAsync());

            changes.Should().BeEmpty();
        }

        /// <summary>
        /// ArrowUp and ArrowDown in the text box of a closed editable picker don't move a date the user can't see, which the next close would save.
        /// </summary>
        [TestCase("ArrowUp", false, false)]
        [TestCase("ArrowDown", false, false)]
        [TestCase("ArrowUp", true, false)]
        [TestCase("ArrowDown", true, false)]
        [TestCase("ArrowUp", false, true)]
        public async Task DatePicker_EditableArrowKeyWhileClosed_KeepsDate(string key, bool shift, bool alt)
        {
            var keys = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var changes = new List<DateTime?>();
            var comp = Context.Render<MudDatePicker>(p => p
                .Add(x => x.Editable, true)
                .Add(x => x.Date, new DateTime(2024, 5, 10))
                .Add(x => x.DateChanged, changes.Add));

            await comp.InvokeAsync(() => keys.OnKeyDown(comp.Instance.ElementId, new KeyboardEventArgs { Key = key, ShiftKey = shift, AltKey = alt, Type = "keydown" }));

            provider.FindAll("div.mud-popover-open").Should().BeEmpty();
            comp.Instance.HighlightedDate.Should().Be(new DateTime(2024, 5, 10));
            await comp.InvokeAsync(() => comp.Instance.CloseAsync());
            changes.Should().BeEmpty();
        }

        /// <summary>
        /// Opening and closing the calendar from the keyboard raises PickerOpened and PickerClosed once each, whichever keys do it.
        /// </summary>
        [TestCase("ArrowDown", "Escape")]
        [TestCase("ArrowUp", "Alt+ArrowUp")]
        [TestCase("Enter", "Escape")]
        [TestCase("Enter", "Tab")]
        public async Task DatePicker_OpenAndCloseFromKeyboard_RaisesEachEventOnce(string openWith, string closeWith)
        {
            var keys = Context.AddKeyInterceptorService();
            var events = new List<string>();
            var comp = Context.Render<MudDatePicker>(p => p
                .Add(x => x.PickerOpened, () => events.Add("opened"))
                .Add(x => x.PickerClosed, () => events.Add("closed")));

            await PressKeysAsync(comp, keys, openWith, closeWith);

            events.Should().Equal("opened", "closed");
        }

        /// <summary>
        /// Tabbing past a closed picker, or pressing Escape on it, doesn't raise PickerClosed for a calendar that never opened.
        /// </summary>
        [TestCase("Escape")]
        [TestCase("Tab")]
        public async Task DatePicker_CloseKeyWhileClosed_DoesNotRaisePickerClosed(string key)
        {
            var keys = Context.AddKeyInterceptorService();
            var closedCount = 0;
            var comp = Context.Render<MudDatePicker>(p => p.Add(x => x.PickerClosed, () => closedCount++));

            await PressKeysAsync(comp, keys, key);

            closedCount.Should().Be(0);
        }

        /// <summary>
        /// A picker that closes while PickerOpened still runs goes back to letting Escape through, so Escape can close a dialog around it.
        /// </summary>
        [Test]
        public async Task DatePicker_CloseWhilePickerOpenedRuns_LetsEscapeThrough()
        {
            var opened = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var comp = Context.Render<MudDatePicker>(p => p.Add(x => x.PickerOpened, () => opened.Task));

            var opening = comp.InvokeAsync(comp.Instance.OpenAsync);
            await comp.InvokeAsync(() => comp.Instance.CloseAsync(false));
            opened.SetResult();
            await opening;

            Context.JSInterop.Invocations["mudKeyInterceptor.updatekey"]
                .Select(x => x.Arguments[1])
                .OfType<KeyOptions>()
                .Last(x => x.Key == "Escape")
                .StopDown.Should().Be("none");
        }

        [Test]
        public async Task DatePicker_KeyboardNavigation_MinMaxYearLimits()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var comp = Context.Render<SimpleMudDatePickerTest>();
            var startDate = new DateTime(2022, 12, 31, new CultureInfo("en-US").Calendar);
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(parameter => parameter.Date, startDate)
                .Add(parameter => parameter.OpenTo, OpenTo.Year));
            var maxDate = new DateTime(2023, 12, 31);
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(parameter => parameter.MaxDate, maxDate));
            var minDate = new DateTime(2021, 12, 31);
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(parameter => parameter.MinDate, minDate));
            var datePickerComponent = comp.FindComponent<MudDatePicker>();
            var datePicker = datePickerComponent.Instance;
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));
            //try to select year below min
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowUp", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowUp", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0));
            datePicker.Date.Should().Be(minDate);

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));
            //try to select year above max
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowDown", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowDown", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0));
            datePicker.Date.Should().Be(maxDate);

        }

        [Test]
        public async Task DatePicker_KeyboardNavigation_FixYear_CannotBeChanged()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var startDate = new DateTime(2022, 12, 31, new CultureInfo("en-US").Calendar);
            var comp = Context.Render<SimpleMudDatePickerTest>(parameters => parameters
                .Add(x => x.Date, startDate)
                .Add(x => x.OpenTo, OpenTo.Month)
                .Add(x => x.FixYear, 2022));
            var datePickerComponent = comp.FindComponent<MudDatePicker>();
            var datePicker = datePickerComponent.Instance;
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            comp.WaitForAssertion(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));
            //try to select year outside fixed year in month view
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowUp", Type = "keydown", ShiftKey = true }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowDown", Type = "keydown", ShiftKey = true }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowDown", Type = "keydown", ShiftKey = true }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            comp.WaitForAssertion(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0));
            datePicker.Date.Should().Be(startDate);
        }

        [Test]
        public async Task DatePicker_KeyboardNavigation_FixMonth_CannotBeChanged()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var startDate = new DateTime(2022, 12, 31, new CultureInfo("en-US").Calendar);
            var comp = Context.Render<SimpleMudDatePickerTest>(parameters => parameters
                .Add(x => x.Date, startDate)
                .Add(x => x.OpenTo, OpenTo.Date)
                .Add(x => x.FixMonth, 12));
            var datePickerComponent = comp.FindComponent<MudDatePicker>();
            var datePicker = datePickerComponent.Instance;
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            comp.WaitForAssertion(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));
            //try to select month outside fixed month in date view
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowLeft", Type = "keydown", ShiftKey = true }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowRight", Type = "keydown", ShiftKey = true }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "ArrowRight", Type = "keydown", ShiftKey = true }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs() { Key = "Enter", Type = "keydown", }));
            comp.WaitForAssertion(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0));
            datePicker.Date.Should().Be(startDate);
        }

        /// <summary>
        /// The arrow keys can reach a disabled day, but the keys that pick a day do nothing on it, as a click does.
        /// </summary>
        [TestCase("Enter", true)]
        [TestCase("Enter", false)]
        [TestCase("NumpadEnter", true)]
        [TestCase(" ", true)]
        [TestCase(" ", false)]
        public async Task DatePicker_PickKeyOnDisabledDay_DoesNothing(string key, bool useMaxDate)
        {
            var keys = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var friday = new DateTime(2024, 6, 14);
            var changes = new List<DateTime?>();
            var comp = Context.Render<MudDatePicker>(p => p
                .Add(x => x.Date, friday)
                .Add(x => x.DateChanged, changes.Add)
                .Add(x => x.DateFormat, "yyyy-MM-dd")
                .Add(x => x.ClosingDelay, 0)
                .Add(x => x.MaxDate, useMaxDate ? friday : null)
                .Add(x => x.IsDateDisabledFunc, day => !useMaxDate && day.DayOfWeek == DayOfWeek.Saturday));

            await PressKeysAsync(comp, keys, "Enter", "ArrowRight", key);

            provider.FindAll("div.mud-popover-open").Should().ContainSingle();
            var highlighted = provider.Find("button.mud-selected");
            highlighted.TextContent.Trim().Should().Be("15");
            highlighted.HasAttribute("disabled").Should().BeTrue();
            comp.Find("input").GetAttribute("value").Should().Be("2024-06-14");
            changes.Should().BeEmpty();

            // The keys still pick an enabled day afterwards.
            await PressKeysAsync(comp, keys, "ArrowLeft", "ArrowLeft", key);

            provider.FindAll("div.mud-popover-open").Should().BeEmpty();
            changes.Should().Equal(new DateTime(2024, 6, 13));
        }

        /// <summary>
        /// Closing the calendar picks the day the arrow keys moved to, unless that day is disabled.
        /// </summary>
        [TestCase("Tab", "2024-06-15", "2024-06-15")]
        [TestCase("Tab", "2024-06-14", null)]
        [TestCase("OK", "2024-06-15", "2024-06-15")]
        [TestCase("OK", "2024-06-14", null)]
        public async Task DatePicker_CloseAfterArrowKey_PicksOnlyEnabledDay(string closeWith, string maxDate, string? expected)
        {
            var keys = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var changes = new List<DateTime?>();
            var comp = Context.Render<MudDatePicker>(p => p
                .Add(x => x.Date, new DateTime(2024, 6, 14))
                .Add(x => x.DateChanged, changes.Add)
                .Add(x => x.MaxDate, DateTime.Parse(maxDate, CultureInfo.InvariantCulture))
                .Add(x => x.PickerActions, closeWith == "OK" ? _ => builder => builder.AddContent(0, "OK") : null));

            await PressKeysAsync(comp, keys, "Enter", "ArrowRight");
            if (closeWith == "Tab")
            {
                await PressKeysAsync(comp, keys, "Tab");
            }
            else
            {
                // What an OK button in PickerActions calls.
                await comp.InvokeAsync(() => comp.Instance.CloseAsync());
            }

            provider.FindAll("div.mud-popover-open").Should().BeEmpty();
            DateTime?[] expectedChanges = expected is null ? [] : [DateTime.Parse(expected, CultureInfo.InvariantCulture)];
            changes.Should().Equal(expectedChanges);

            // The calendar opens again on the date that was kept or picked.
            await PressKeysAsync(comp, keys, "ArrowDown");
            provider.Find("button.mud-selected").TextContent.Trim().Should().Be(expected is null ? "14" : "15");
        }

        /// <summary>
        /// After closing on a disabled day of another month, the calendar opens again on the month of the date that was kept.
        /// </summary>
        [TestCase("Enter", true)]
        [TestCase("Enter", false)]
        [TestCase("ArrowDown", true)]
        [TestCase("ArrowDown", false)]
        public async Task DatePicker_CloseOnDisabledDayOfOtherMonth_ReopensOnKeptDate(string openWith, bool useMaxDate)
        {
            var keys = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var changes = new List<DateTime?>();
            var comp = Context.Render<MudDatePicker>(p => p
                .Add(x => x.Date, new DateTime(2024, 6, 14))
                .Add(x => x.DateChanged, changes.Add)
                .Add(x => x.MaxDate, useMaxDate ? new DateTime(2024, 6, 20) : null)
                .Add(x => x.IsDateDisabledFunc, day => !useMaxDate && day.Month == 7));

            await PressKeysAsync(comp, keys, "Enter");
            await comp.InvokeAsync(() => keys.OnKeyDown(comp.Instance.ElementId, new KeyboardEventArgs { Key = "ArrowRight", ShiftKey = true, Type = "keydown" }));
            provider.Find("button.mud-selected").HasAttribute("disabled").Should().BeTrue();
            await PressKeysAsync(comp, keys, "Tab", openWith);

            provider.Find("button.mud-button-month").TextContent.Trim().Should().Be("2024 June");
            provider.Find("button.mud-selected").TextContent.Trim().Should().Be("14");
            changes.Should().BeEmpty();
        }

        /// <summary>
        /// Enter does nothing on a disabled month, whether a month is all there is to pick or the days come next.
        /// </summary>
        [TestCase(1)]
        [TestCase(null)]
        public async Task DatePicker_PickKeyOnDisabledMonth_DoesNothing(int? fixDay)
        {
            var keys = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var changes = new List<DateTime?>();
            var comp = Context.Render<MudDatePicker>(p => p
                .Add(x => x.Date, new DateTime(2024, 5, 1))
                .Add(x => x.DateChanged, changes.Add)
                .Add(x => x.ClosingDelay, 0)
                .Add(x => x.OpenTo, OpenTo.Month)
                .Add(x => x.FixDay, fixDay)
                .Add(x => x.MaxDate, new DateTime(2024, 5, 31)));

            await PressKeysAsync(comp, keys, "Enter", "ArrowRight", "Enter", " ");

            provider.FindAll("div.mud-popover-open").Should().ContainSingle();
            provider.FindAll("button.mud-picker-month").Should().HaveCount(12);
            changes.Should().BeEmpty();
        }

        /// <summary>
        /// Clicking a month after the arrow keys moved to a longer one picks it, even when it doesn't have the day they moved to.
        /// </summary>
        [Test]
        public async Task DatePicker_ClickShorterMonthAfterArrowKey_PicksMonth()
        {
            var keys = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var changes = new List<DateTime?>();
            var comp = Context.Render<MudDatePicker>(p => p
                .Add(x => x.Date, new DateTime(2024, 1, 31))
                .Add(x => x.DateChanged, changes.Add)
                .Add(x => x.ClosingDelay, 0)
                .Add(x => x.OpenTo, OpenTo.Month)
                .Add(x => x.FixDay, 1));

            // ArrowLeft goes from January 31 to December 31.
            await PressKeysAsync(comp, keys, "Enter", "ArrowLeft");
            await provider.FindAll("button.mud-picker-month")[1].ClickAsync();

            changes.Should().Equal(new DateTime(2024, 2, 1));
        }

        /// <summary>
        /// A year without February 29 cannot be picked, and the keyboard still works for the next leap year.
        /// </summary>
        [TestCase("Enter")]
        [TestCase(" ")]
        [TestCase("Tab")]
        [TestCase("Click")]
        public async Task DatePicker_FixedLeapDay_RejectsMissingDayAndPicksNextLeapYear(string pick)
        {
            var keys = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var changes = new List<DateTime?>();
            var comp = Context.Render<MudDatePicker>(p => p
                .Add(x => x.Date, new DateTime(2024, 2, 29))
                .Add(x => x.DateChanged, changes.Add)
                .Add(x => x.ClosingDelay, 0)
                .Add(x => x.FixMonth, 2)
                .Add(x => x.FixDay, 29));

            await PressKeysAsync(comp, keys, "ArrowDown");
            if (pick == "Click")
            {
                await provider.FindAll("div.mud-picker-year").Single(x => x.TrimmedText() == "2025").ClickAsync();
            }
            else
            {
                await PressKeysAsync(comp, keys, "ArrowDown", pick);
            }

            changes.Should().BeEmpty();
            if (pick == "Tab")
            {
                provider.FindAll("div.mud-popover-open").Should().BeEmpty();
                await PressKeysAsync(comp, keys, "ArrowDown");
            }

            provider.FindAll("div.mud-popover-open").Should().ContainSingle();
            if (pick is "Click" or "Tab")
            {
                await PressKeysAsync(comp, keys, "ArrowDown");
            }

            await PressKeysAsync(comp, keys, "ArrowDown", "ArrowDown", "ArrowDown", "Enter");

            provider.FindAll("div.mud-popover-open").Should().BeEmpty();
            changes.Should().Equal(new DateTime(2028, 2, 29));
        }

        /// <summary>
        /// The calendar never disables a year, so a picker for years picks one even when its fixed day is before MinDate.
        /// </summary>
        [TestCase("Enter")]
        [TestCase(" ")]
        public async Task DatePicker_PickKeyInYearPicker_IgnoresFixedDayOutOfRange(string key)
        {
            var keys = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var changes = new List<DateTime?>();
            var comp = Context.Render<MudDatePicker>(p => p
                .Add(x => x.Date, new DateTime(2025, 1, 1))
                .Add(x => x.DateChanged, changes.Add)
                .Add(x => x.ClosingDelay, 0)
                .Add(x => x.OpenTo, OpenTo.Year)
                .Add(x => x.FixMonth, 1)
                .Add(x => x.FixDay, 1)
                .Add(x => x.MinDate, new DateTime(2024, 6, 15)));

            await PressKeysAsync(comp, keys, "Enter", "ArrowUp", key);

            provider.FindAll("div.mud-popover-open").Should().BeEmpty();
            changes.Should().Equal(new DateTime(2024, 1, 1));
        }

        /// <summary>
        /// Enter looks at the day it would pick, not at a highlighted date whose month FixMonth is about to replace.
        /// </summary>
        [Test]
        public async Task DatePicker_EnterWithFixMonth_PicksEnabledDayOfFixedMonth()
        {
            var keys = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var changes = new List<DateTime?>();
            var comp = Context.Render<MudDatePicker>(p => p
                .Add(x => x.Date, new DateTime(2024, 3, 10))
                .Add(x => x.DateChanged, changes.Add)
                .Add(x => x.ClosingDelay, 0)
                .Add(x => x.FixMonth, 6)
                .Add(x => x.MinDate, new DateTime(2024, 6, 1)));

            await PressKeysAsync(comp, keys, "Enter", "Enter");

            provider.FindAll("div.mud-popover-open").Should().BeEmpty();
            changes.Should().Equal(new DateTime(2024, 6, 10));
        }

        /// <summary>
        /// A day is compared without its time, as the calendar does, so Enter still picks the last day when MaxDate is a plain date.
        /// </summary>
        [Test]
        public async Task DatePicker_EnterOnMaxDateWithTime_PicksDay()
        {
            var keys = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var changes = new List<DateTime?>();
            var comp = Context.Render<MudDatePicker>(p => p
                .Add(x => x.Date, new DateTime(2024, 6, 14, 13, 30, 0))
                .Add(x => x.DateChanged, changes.Add)
                .Add(x => x.ClosingDelay, 0)
                .Add(x => x.MaxDate, new DateTime(2024, 6, 15)));

            await PressKeysAsync(comp, keys, "Enter", "ArrowRight", "Enter");

            provider.FindAll("div.mud-popover-open").Should().BeEmpty();
            changes.Should().Equal(new DateTime(2024, 6, 15, 13, 30, 0));
        }

        /// <summary>
        /// A click picks an enabled month in a custom month picker, even when MinDate is after the first day of that month.
        /// </summary>
        [Test]
        public async Task DatePicker_ClickInCustomMonthPicker_PicksMonthOfMinDate()
        {
            var provider = Context.Render<MudPopoverProvider>();
            var changes = new List<DateTime?>();
            var comp = Context.Render<CustomMonthPicker>(p => p
                .Add(x => x.PickerMonth, new DateTime(2024, 1, 1))
                .Add(x => x.DateChanged, changes.Add)
                .Add(x => x.ClosingDelay, 0)
                .Add(x => x.OpenTo, OpenTo.Month)
                .Add(x => x.MinDate, new DateTime(2024, 6, 15)));
            await comp.InvokeAsync(comp.Instance.OpenAsync);

            await provider.FindAll("button.mud-picker-month")[5].ClickAsync();

            changes.Should().Equal(new DateTime(2024, 6, 1));
        }

        private class CustomMonthPicker : MudDatePicker
        {
            protected override OpenTo? GetNextView() => null;
        }

        /// <summary>
        /// Sends the keys to the picker's input one after another, with Alt held for those that start with "Alt+".
        /// </summary>
        private static async Task PressKeysAsync(IRenderedComponent<MudDatePicker> comp, KeyInterceptorService service, params string[] keys)
        {
            foreach (var key in keys)
            {
                await comp.InvokeAsync(() => service.OnKeyDown(comp.Instance.ElementId, new KeyboardEventArgs { Key = key.Replace("Alt+", ""), AltKey = key.StartsWith("Alt+"), Type = "keydown" }));
            }
        }

        [Test]
        public async Task DatePicker_GoToDate()
        {
            var comp = Context.Render<SimpleMudDatePickerTest>();

            var datePicker = comp.FindComponent<MudDatePicker>().Instance;

            await comp.InvokeAsync(() => datePicker.GoToDate(new DateTime(2022, 03, 20)));
            await comp.WaitForAssertionAsync(() => datePicker.Date.Should().Be(new DateTime(2022, 03, 20)));

            await comp.InvokeAsync(() => datePicker.GoToDate(new DateTime(2023, 04, 21), false));
            await comp.WaitForAssertionAsync(() => datePicker.Date.Should().Be(new DateTime(2022, 03, 20)));

            await comp.InvokeAsync(() => datePicker.GoToDate(new DateTime(2023, 04, 21)));
            await comp.WaitForAssertionAsync(() => datePicker.Date.Should().Be(new DateTime(2023, 04, 21)));

            await comp.InvokeAsync(datePicker.GoToDate);
            await comp.WaitForAssertionAsync(() => datePicker.Date.Should().Be(new DateTime(2023, 04, 21)));
        }

        [Test]
        public async Task DatePicker_CheckIfMonthsAreDisabled()
        {
            var comp = Context.Render<SimpleMudDatePickerTest>();
            var datePickerComponent = comp.FindComponent<MudDatePicker>();
            var datePicker = datePickerComponent.Instance;

            await datePickerComponent.SetParametersAndRenderAsync(parameters => parameters
                .Add(parameter => parameter.MinDate, DateTime.Now.AddDays(-1))
                .Add(parameter => parameter.MaxDate, DateTime.Now.AddDays(1)));

            // Open the datepicker
            await comp.InvokeAsync(datePicker.OpenAsync);

            await comp.Find("button.mud-button-month").ClickAsync();
            await comp.WaitForAssertionAsync(() => comp.FindAll("button.mud-picker-month").Any(x => x.IsDisabled()).Should().Be(true));

            await comp.FindAll("button.mud-picker-month").First(x => x.IsDisabled()).ClickAsync();

            var months = comp.FindAll("button.mud-picker-month");
            months.Should().NotBeNull();
            comp.Instance.Date.Should().BeNull();
        }

        [Test]
        public async Task OnPointerOver_ShouldCallJavaScriptFunction()
        {
            var comp = await OpenPicker();

            var button = comp
                .FindAll(".mud-button-root.mud-icon-button.mud-ripple.mud-ripple-icon.mud-picker-calendar-day.mud-day")
                .Single(x => x.GetAttribute("style") == "--day-id: 5;");

            await button.PointerOverAsync(new());

            Context.JSInterop.VerifyInvoke("mudWindow.updateStyleProperty", 1);
            Context.JSInterop.Invocations["mudWindow.updateStyleProperty"].Single()
                .Arguments
                .Should()
                .HaveCount(3)
                .And
                .HaveElementAt(1, "--selected-day")
                .And
                .HaveElementAt(2, 5);
        }

        /// <summary>
        /// A calendar pick reaches the bound Date and the input when the parent also handles TextChanged: https://github.com/MudBlazor/MudBlazor/issues/14423.
        /// </summary>
        [Test]
        public async Task SelectDate_KeepsPickedDate_WhenParentHandlesTextChanged()
        {
            // Fake time puts the calendar on January 2000.
            Context.AddFakeTimeProvider();
            var comp = Context.Render<DatePickerTextChangedTest>(parameters => parameters
                .Add(x => x.ClosingDelay, 0));
            var picker = comp.FindComponent<MudDatePicker>();
            await comp.Find(".mud-input-adornment button").ClickAsync();

            // In a browser the day click awaits a focus round-trip, so the rest of the pick runs outside the click's render batch.
            // There the parent's TextChanged re-render runs at once, before DateChanged has updated the Date it hands back.
            var focus = Context.JSInterop.SetupVoid("Blazor._internal.domWrapper.focus", _ => true);
            var click = comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText() == "23").ClickAsync();
            await comp.InvokeAsync(focus.SetVoidResult);
            await click;

            var input = comp.Instance.Inputs[0];
            input.Date.Should().Be(new DateTime(2000, 1, 23));
            input.HasText.Should().BeTrue();
            picker.Instance.Text.Should().Be("01/23/2000");
            comp.Find("input").GetAttribute("value").Should().Be("01/23/2000");
        }

        [Test]
        public async Task DatePicker_ImmediateText_Should_Callback_TextChanged()
        {
            string? changedText = null;

            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.TextChanged, x => changedText = x));

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Editable, true)
                .Add(x => x.ImmediateText, true));

            IElement Input() => comp.Find("input");

            // This will make the input focused!
            await Input().KeyDownAsync(new KeyboardEventArgs { Key = "9", Type = "keydown" });

            // Simulate user input
            await Input().InputAsync("22");

            changedText.Should().Be("22");

            // Set ImmediateText to false
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.ImmediateText, false));

            // Simulate user input
            await Input().ChangeAsync("33");

            changedText.Should().Be("33");

            // Set ImmediateText to true
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.ImmediateText, true));

            // Simulate user input
            await Input().InputAsync("44");

            //changed_text should be updated
            changedText.Should().Be("44");

            // Set Editable to false.
            // ImmediateText should only work if Editable is also true.
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Editable, false));

            // Simulate user input
            await Input().ChangeAsync("55");

            changedText.Should().Be("55");
        }

        [Test]
        public async Task OldDateWithDefinedKind_SetValue_KindUnchanged()
        {
            var comp = Context.Render<MudDatePicker>();
            var picker = comp.Instance;
            var oldDate = DateTime.Now;
            var newDate = oldDate.AddDays(1);
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Date, oldDate));

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Text, newDate.ToShortDateString()));

            picker.Date.Should().NotBeNull();
            picker.Date!.Value.Kind.Should().Be(oldDate.Kind);
        }

        [Test]
        public async Task Display_SelectedDate_WhenWrapped()
        {
            var comp = Context.Render<WrappedDatePickerTest>();

            comp.FindAll("div.mud-picker-open").Count.Should().Be(0);
            await comp.Find(".mud-input-adornment button").ClickAsync();
            comp.FindAll("div.mud-picker-open").Count.Should().Be(1);

            await comp.SelectDateAsync("15");

            ((IHtmlInputElement)comp.FindAll("input")[0]).Value.Should().Be(comp.Instance.Picker.Text);
        }

        /// <summary>
        /// A date picker with a label should auto-generate an id and use that id on the input element and the label's for attribute.
        /// </summary>
        [Test]
        public void DatePickerWithLabel_Should_GenerateIdForInputAndAccompanyingLabel()
        {
            var comp = Context.Render<MudDatePicker>(parameters =>
                parameters.Add(p => p.Label, "Test Label"));

            comp.Find("input").Id.Should().NotBeNullOrEmpty();
            comp.Find("label").Attributes.GetNamedItem("for").Should().NotBeNull();
            comp.Find("label").Attributes.GetNamedItem("for")!.Value.Should().Be(comp.Find("input").Id);
        }

        /// <summary>
        /// A date picker with a label and UserAttributesId should use the UserAttributesId on the input element and the label's for attribute.
        /// </summary>
        [Test]
        public void DatePickerWithLabelAndUserAttributesId_Should_UseUserAttributesIdForInputAndAccompanyingLabel()
        {
            var expectedId = "test-id";
            var comp = Context.Render<MudDatePicker>(parameters
                => parameters
                    .Add(p => p.Label, "Test Label")
                    .Add(p => p.UserAttributes, new Dictionary<string, object?>
                    {
                        { "Id", expectedId }
                    }));

            comp.Find("input").Id.Should().Be(expectedId);
            comp.Find("label").Attributes.GetNamedItem("for").Should().NotBeNull();
            comp.Find("label").Attributes.GetNamedItem("for")!.Value.Should().Be(expectedId);
        }

        /// <summary>
        /// Optional DatePicker should not have required attribute and aria-required should be false.
        /// </summary>
        [Test]
        public void OptionalDatePicker_Should_NotHaveRequiredAttributeAndAriaRequiredShouldBeFalse()
        {
            var comp = Context.Render<MudDatePicker>();

            comp.Find("input").HasAttribute("required").Should().BeFalse();
            comp.Find("input").GetAttribute("aria-required").Should().Be("false");
        }

        /// <summary>
        /// Required DatePicker should have required and aria-required attributes.
        /// </summary>
        [Test]
        public void RequiredDatePicker_Should_HaveRequiredAndAriaRequiredAttributes()
        {
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.Required, true));

            comp.Find("input").HasAttribute("required").Should().BeTrue();
            comp.Find("input").GetAttribute("aria-required").Should().Be("true");
        }

        /// <summary>
        /// Required and aria-required DatePicker attributes should be dynamic.
        /// </summary>
        [Test]
        public async Task RequiredAndAriaRequiredDatePickerAttributes_Should_BeDynamic()
        {
            var comp = Context.Render<MudDatePicker>();

            comp.Find("input").HasAttribute("required").Should().BeFalse();
            comp.Find("input").GetAttribute("aria-required").Should().Be("false");

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.Required, true));

            comp.Find("input").HasAttribute("required").Should().BeTrue();
            comp.Find("input").GetAttribute("aria-required").Should().Be("true");
        }

        /// <summary>
        /// Test to check if the outlined dates class shows up correctly
        /// </summary>
        [Test]
        [SetCulture("en-US")]
        public async Task DatePicker_CustomTimerProvider()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            timeProvider.SetUtcNow(new DateTime(2003, 4, 4, 0, 0, 0, DateTimeKind.Utc));
            var comp = Context.Render<DatePickerCustomDateTest>();

            // click to open menu
            await comp.Find("input").ClickAsync();

            comp.FindAll("div.mud-picker-open").Count.Should().Be(1);
            comp.Find(".mud-button-outlined").InnerHtml.Should().Contain("4");
            comp.Find(".mud-button-month").InnerHtml.Should().Contain("April");
            comp.Find(".mud-button-year").InnerHtml.Should().Contain("2003");
        }

        [Test]
        [SetCulture("en-US")]
        public async Task DatePickerWithFixYearAndFixMonth()
        {
            var comp = Context.Render<FixYearFixMonthTest>();
            await comp.Find("input").ClickAsync();
            await comp.WaitForAssertionAsync(() =>
            {
                comp.Find(".mud-button-year").GetInnerText().Should().Be("2022");
                comp.Find(".mud-picker-calendar-header-transition").GetInnerText().Should().Be("October 2022");
            });
        }

        [Test]
        [SetCulture("en-US")]
        public async Task DatePickerToolbar_DisplaysSelectedDate()
        {
            var selectedDate = new DateTime(2025, 1, 10);
            var comp = Context.Render<DatePickerStaticTest>(p => p.Add(x => x.Date, selectedDate));

            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("10")).ToMarkup().Should().Contain("mud-selected");
            comp.Find("button.mud-button-date .mud-button-label").InnerHtml.Should().Be("Fri, 10 Jan");
            comp.Find("button.mud-button-year .mud-button-label").InnerHtml.Should().Be("2025");

            //navigate to previous month
            await comp.Find(".mud-picker-nav-button-prev").ClickAsync();

            //toolbar should display 2025 Fri, 10 Jan
            comp.Find("button.mud-button-year .mud-button-label").InnerHtml.Should().Be("2025");
            comp.Find("button.mud-button-date .mud-button-label").InnerHtml.Should().Be("Fri, 10 Jan");
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("10")).ToMarkup().Should().NotContain("mud-selected");

            //select new month
            await comp.Find("button.mud-button-month").ClickAsync();
            await comp.FindAll("button.mud-picker-month").First(x => x.TrimmedText().Equals("May")).ClickAsync();

            //toolbar should display 2025 Fri, 10 Jan
            comp.Find("button.mud-button-year .mud-button-label").InnerHtml.Should().Be("2025");
            comp.Find("button.mud-button-date .mud-button-label").InnerHtml.Should().Be("Fri, 10 Jan");
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("10")).ToMarkup().Should().NotContain("mud-selected");

            //select new year
            await comp.Find("button.mud-button-month").ClickAsync();
            await comp.Find("button.mud-picker-calendar-header-transition").ClickAsync();
            await comp.FindAll("div.mud-picker-year").First(x => x.TrimmedText().Equals("2022")).ClickAsync();

            //toolbar should display 2025 Fri, 10 Jan
            comp.Find("button.mud-button-year .mud-button-label").InnerHtml.Should().Be("2025");
            comp.Find("button.mud-button-date .mud-button-label").InnerHtml.Should().Be("Fri, 10 Jan");
        }

        [Test]
        [SetCulture("en-US")]
        public async Task DatePicker_HighlightSelectedMonthOnly()
        {
            var selectedDate = new DateTime(2025, 1, 10);
            var comp = Context.Render<DatePickerStaticTest>(p => p.Add(x => x.Date, selectedDate));

            //go to month view
            await comp.Find("button.mud-button-month").ClickAsync();

            //confirm Jan is highlighted
            comp.FindAll("button.mud-picker-month").First(x => x.TrimmedText().Equals("Jan")).ToMarkup().Should().Contain("mud-picker-month-selected");

            //select new month (March)
            await comp.FindAll("button.mud-picker-month").First(x => x.TrimmedText().Equals("Mar")).ClickAsync();
            await comp.Find("button.mud-button-month").ClickAsync();

            //confirm Jan is highlighted
            comp.FindAll("button.mud-picker-month").First(x => x.TrimmedText().Equals("Jan")).ToMarkup().Should().Contain("mud-picker-month-selected");

            //change year
            await comp.Find(".mud-picker-calendar-header-switch button[aria-label^='Previous year']").ClickAsync();
            await comp.Find(".mud-picker-calendar-header-switch button[aria-label^='Previous year']").ClickAsync();

            //confirm no month is highlighted
            comp.Find(".mud-picker-month-container").ToMarkup().Should().NotContain("mud-picker-month-selected");

            //back to present year
            await comp.Find(".mud-picker-calendar-header-switch button[aria-label^='Next year']").ClickAsync();
            await comp.Find(".mud-picker-calendar-header-switch button[aria-label^='Next year']").ClickAsync();

            //confirm Jan is highlighted
            comp.FindAll("button.mud-picker-month").First(x => x.TrimmedText().Equals("Jan")).ToMarkup().Should().Contain("mud-picker-month-selected");
        }

        [Test]
        [SetCulture("en-US")]
        public async Task DatePicker_HighlightSelectedYearOnly()
        {
            var selectedDate = new DateTime(2025, 1, 10);
            var comp = Context.Render<DatePickerStaticTest>(p => p.Add(x => x.Date, selectedDate));

            //go to year view
            await comp.Find("button.mud-button-month").ClickAsync();
            await comp.Find("button.mud-picker-calendar-header-transition").ClickAsync();

            //2025 is highlighted
            comp.FindAll("div.mud-picker-year").First(x => x.TrimmedText().Equals("2025")).ToMarkup().Should().Contain("mud-picker-year-selected");

            //select new year
            await comp.FindAll("div.mud-picker-year").First(x => x.TrimmedText().Equals("2020")).ClickAsync();
            await comp.Find("button.mud-picker-calendar-header-transition").ClickAsync();

            //2025 is still highlighted
            comp.FindAll("div.mud-picker-year").First(x => x.TrimmedText().Equals("2025")).ToMarkup().Should().Contain("mud-picker-year-selected");
        }

        [Test]
        [SetCulture("en-US")]
        public async Task DatePicker_JumpToYear()
        {
            var selectedDate = new DateTime(2025, 1, 10);
            var comp = Context.Render<DatePickerStaticTest>(p => p.Add(x => x.Date, selectedDate));
            var picker = comp.Instance;

            await comp.Find("button.mud-button-month").ClickAsync();

            //back 5 years
            await comp.Find(".mud-picker-calendar-header-switch button[aria-label^='Previous year']").ClickAsync();
            await comp.Find(".mud-picker-calendar-header-switch button[aria-label^='Previous year']").ClickAsync();
            await comp.Find(".mud-picker-calendar-header-switch button[aria-label^='Previous year']").ClickAsync();
            await comp.Find(".mud-picker-calendar-header-switch button[aria-label^='Previous year']").ClickAsync();
            await comp.Find(".mud-picker-calendar-header-switch button[aria-label^='Previous year']").ClickAsync();

            //Jump to 2020
            await comp.Find("button.mud-picker-calendar-header-transition").ClickAsync();

            picker.PickerReference.PickerMonth!.Value.Year.Should().Be(2020);
            comp.FindAll("div.mud-picker-year").First(x => x.TrimmedText().Equals("2025")).ToMarkup().Should().Contain("mud-picker-year-selected");

            //Jump to 2025
            await comp.Find("button.mud-button-year").ClickAsync();

            picker.PickerReference.PickerMonth!.Value.Year.Should().Be(2025);
            comp.FindAll("div.mud-picker-year").First(x => x.TrimmedText().Equals("2025")).ToMarkup().Should().Contain("mud-picker-year-selected");
        }

        [Test]
        public async Task DatePicker_FixYear_Past()
        {
            var comp = Context.Render<DatePickerFixYearTest>(p => p.Add(x => x.FixYear, 1900));

            // click to open menu
            await comp.Find("input").ClickAsync();

            await comp.Find("button.mud-button-month").ClickAsync();
            var pickerHeader = comp.Find(".mud-picker-calendar-header-switch");
            pickerHeader.TextContent.Trim().Should().Be("1900");
        }

        [Test]
        public async Task DatePicker_FixYear_Future()
        {
            var futureYear = DateTime.Now.Year + 1;
            var component = Context.Render<DatePickerFixYearTest>(p => p.Add(x => x.FixYear, futureYear));
            var datePickerComponent = component.FindComponent<MudDatePicker>();

            // Click to open date picker menu
            await component.Find("input").ClickAsync();

            var highlightedDate = datePickerComponent.Instance.HighlightedDate.GetValueOrDefault();
            var firstDayOfMonth = new DateTime(highlightedDate.Year, highlightedDate.Month, 1);
            // Calculate how many days from the previous month are shown at the start
            var daysFromPreviousMonth = ((int)firstDayOfMonth.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;

            // Calculate total days in the current month
            var totalDaysInMonth = DateTime.DaysInMonth(highlightedDate.Year, highlightedDate.Month);

            // Get all the date buttons in the calendar
            var dayButtons = component.FindAll(".mud-button-root.mud-icon-button.mud-ripple.mud-ripple-icon.mud-picker-calendar-day.mud-day");

            // Split the buttons into previous, current, and next month days
            var prevMonthDays = dayButtons.Take(daysFromPreviousMonth);
            var currMonthDays = dayButtons.Skip(daysFromPreviousMonth).Take(totalDaysInMonth);
            var nextMonthDays = dayButtons.Skip(daysFromPreviousMonth + totalDaysInMonth);

            // Validate hidden and visible days
            foreach (var prevMonthDay in prevMonthDays)
            {
                prevMonthDay.ClassList.Contains("mud-hidden").Should().BeTrue("Previous month days should be hidden");
            }

            foreach (var currMonthDay in currMonthDays)
            {
                currMonthDay.ClassList.Contains("mud-hidden").Should().BeFalse("Current month days should be visible");
            }

            foreach (var nextMonthDay in nextMonthDays)
            {
                nextMonthDay.ClassList.Contains("mud-hidden").Should().BeTrue("Next month days should be hidden");
            }
        }

        /// <summary>
        /// Stepping over the year end with FixYear shows exactly the days of the new month, all in the fixed year.
        /// </summary>
        [TestCase(1, "prev", 12)]
        [TestCase(12, "next", 1)]
        public async Task DatePicker_FixYear_ShowsMonthDaysAcrossYearEnd(int startMonth, string arrow, int expectedMonth)
        {
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.FixYear, 2021)
                .Add(x => x.StartMonth, new DateTime(2021, startMonth, 1)));

            await comp.Find($"button.mud-picker-nav-button-{arrow}").ClickAsync();

            AssertShowsDaysOf(comp, new DateTime(2021, expectedMonth, 1));
        }

        /// <summary>
        /// A date outside FixMonth still shows exactly the days of the fixed month.
        /// </summary>
        [Test]
        public void DatePicker_FixMonth_ShowsMonthDaysWithDateInOtherMonth()
        {
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.FixMonth, 10)
                .Add(x => x.Date, new DateTime(2021, 3, 5)));

            AssertShowsDaysOf(comp, new DateTime(2021, 10, 1));
        }

        /// <summary>
        /// Going back over the year end with FixYear and forward again returns to the same PickerMonth.
        /// </summary>
        [Test]
        public async Task DatePicker_FixYear_KeepsPickerMonthWhenSteppingBackAndForward()
        {
            var startMonth = new DateTime(2021, 1, 1);
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.FixYear, 2021)
                .Add(x => x.StartMonth, startMonth));

            await comp.Find("button.mud-picker-nav-button-prev").ClickAsync();
            await comp.Find("button.mud-picker-nav-button-next").ClickAsync();

            comp.Instance.PickerMonth.Should().Be(startMonth);
        }

        /// <summary>
        /// The next month arrow steps from the current month when PickerMonth is null.
        /// </summary>
        [Test]
        public async Task DatePicker_NextMonth_StepsFromCurrentMonthWithoutPickerMonth()
        {
            Context.AddFakeTimeProvider().SetUtcNow(new DateTime(2024, 8, 22, 12, 0, 0, DateTimeKind.Utc));
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.PickerVariant, PickerVariant.Static));
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.PickerMonth, null));

            await comp.Find("button.mud-picker-nav-button-next").ClickAsync();

            comp.Instance.PickerMonth.Should().Be(new DateTime(2024, 9, 1));
        }

        /// <summary>
        /// Asserts that the visible day buttons are exactly the days of a month, in order.
        /// </summary>
        private static void AssertShowsDaysOf(IRenderedComponent<MudDatePicker> comp, DateTime month)
        {
            comp.FindAll("button.mud-picker-calendar-day")
                .Where(day => !day.ClassList.Contains("mud-hidden"))
                .Select(day => day.GetAttribute("aria-label"))
                .Should().Equal(Enumerable.Range(0, DateTime.DaysInMonth(month.Year, month.Month))
                    .Select(day => month.AddDays(day).ToString("D", CultureInfo.InvariantCulture)));
        }

        [Test]
        public void DatePicker_ShowAdjacentMonthDays_ShowsAdjacentDays()
        {
            var displayedMonth = new DateTime(2025, 3, 15);
            var component = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.Date, displayedMonth)
                .Add(x => x.ShowAdjacentMonthDays, true));

            var adjacentDays = component.FindAll("button.mud-picker-calendar-day")
                .Where(x => x.ClassList.Contains("mud-adjacent-month"))
                .ToList();

            adjacentDays.Should().NotBeEmpty();
            adjacentDays.Should().OnlyContain(x => !x.ClassList.Contains("mud-hidden"));
        }

        [Test]
        public async Task DatePicker_ShowAdjacentMonthDays_AllowsSelectingAdjacentDays()
        {
            var displayedMonth = new DateTime(2025, 3, 15);
            var component = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.Date, displayedMonth)
                .Add(x => x.ShowAdjacentMonthDays, true));
            var picker = component.Instance;

            var previousMonth = new DateTime(displayedMonth.Year, displayedMonth.Month, 1).AddMonths(-1);
            var adjacentDayButton = component.FindAll("button.mud-picker-calendar-day")
                .First(x => x.ClassList.Contains("mud-adjacent-month"));
            var adjacentDay = int.Parse(adjacentDayButton.TrimmedText());
            var expectedDate = new DateTime(previousMonth.Year, previousMonth.Month, adjacentDay);

            await adjacentDayButton.ClickAsync();

            picker.Date.Should().Be(expectedDate);
            picker.PickerMonth.Should().Be(new DateTime(expectedDate.Year, expectedDate.Month, 1));
        }

        [Test]
        public async Task DatePicker_NavigationButtons_ShouldNotThrowExceptionAtMaxDate()
        {
            // Test that clicking next month arrow at December 9999 doesn't throw exception
            var maxDate = new DateTime(9999, 12, 1);
            var comp = Context.Render<SimpleMudDatePickerTest>(parameters => parameters
                .Add(x => x.Date, maxDate));

            var datePicker = comp.FindComponent<MudDatePicker>().Instance;
            await comp.InvokeAsync(() => datePicker.OpenAsync());

            // Verify we're at December 9999
            comp.Find("button.mud-button-year").InnerHtml.Should().Contain("9999");
            comp.Find(".mud-button-month").InnerHtml.Should().Contain("Dec");

            // Click next month button - should not throw exception
            var nextMonthButton = comp.Find(".mud-picker-nav-button-next");
            await nextMonthButton.ClickAsync();

            // Should still be at December 9999
            comp.Find("button.mud-button-year").InnerHtml.Should().Contain("9999");
            comp.Find(".mud-button-month").InnerHtml.Should().Contain("Dec");
            datePicker.PickerMonth.Should().Be(maxDate);
        }

        [Test]
        public async Task DatePicker_NavigationButtons_ShouldNotThrowExceptionAtMinDate()
        {
            // Test that clicking previous month arrow at January 0001 doesn't throw exception
            var minDate = new DateTime(1, 1, 1);
            var comp = Context.Render<SimpleMudDatePickerTest>(parameters => parameters
                .Add(x => x.Date, minDate));

            var datePicker = comp.FindComponent<MudDatePicker>().Instance;
            await comp.InvokeAsync(() => datePicker.OpenAsync());

            // Verify we're at January 0001
            comp.Find("button.mud-button-year").InnerHtml.Should().Contain("1");

            // Click previous month button - should not throw exception
            var prevMonthButton = comp.Find(".mud-picker-nav-button-prev");
            await prevMonthButton.ClickAsync();

            // Should still be at January 0001
            comp.Find("button.mud-button-year").InnerHtml.Should().Contain("1");
            datePicker.PickerMonth.Should().Be(minDate);
        }

        [Test]
        public async Task DatePicker_YearNavigationButtons_ShouldNotThrowExceptionAtMaxYear()
        {
            // Test that clicking next year arrow at year 9999 doesn't throw exception
            var maxDate = new DateTime(9999, 6, 15);
            var comp = Context.Render<SimpleMudDatePickerTest>(parameters => parameters
                .Add(x => x.Date, maxDate)
                .Add(x => x.OpenTo, OpenTo.Month));

            var datePicker = comp.FindComponent<MudDatePicker>().Instance;
            await comp.InvokeAsync(() => datePicker.OpenAsync());

            // Navigate to month view
            comp.Find("button.mud-picker-calendar-header-transition").InnerHtml.Should().Contain("9999");

            // Click next year button - should not throw exception
            var button = comp.Find("button[aria-label*='Next year']");
            await button.ClickAsync();

            // Should still be at year 9999
            comp.Find("button.mud-picker-calendar-header-transition").InnerHtml.Should().Contain("9999");
            datePicker.PickerMonth.Should().NotBeNull();
            datePicker.PickerMonth!.Value.Year.Should().Be(9999);
        }

        [Test]
        public async Task DatePicker_YearNavigationButtons_ShouldNotThrowExceptionAtMinYear()
        {
            // Test that clicking previous year arrow at year 0001 doesn't throw exception
            var minDate = new DateTime(1, 6, 15);
            var comp = Context.Render<SimpleMudDatePickerTest>(parameters => parameters
                .Add(x => x.Date, minDate)
                .Add(x => x.OpenTo, OpenTo.Month));

            var datePicker = comp.FindComponent<MudDatePicker>().Instance;
            await comp.InvokeAsync(() => datePicker.OpenAsync());

            // Navigate to month view
            comp.Find("button.mud-picker-calendar-header-transition").InnerHtml.Should().Contain("1");

            // Click previous year button - should not throw exception
            var button = comp.Find("button[aria-label*='Previous year']");
            await button.ClickAsync();

            // Should still be at year 0001
            comp.Find("button.mud-picker-calendar-header-transition").InnerHtml.Should().Contain("1");
            datePicker.PickerMonth.Should().NotBeNull();
            datePicker.PickerMonth!.Value.Year.Should().Be(1);
        }

        [Test]
        public async Task GetMonthStart_Should_NormalizeToFirstDayOfMonth()
        {
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.PickerMonth, new DateTime(2026, 2, 15))
                .Add(x => x.FirstDayOfWeek, DayOfWeek.Sunday));

            var button = comp
                .FindAll(".mud-button-root.mud-icon-button.mud-ripple.mud-ripple-icon.mud-picker-calendar-day.mud-day")
                .Single(x => x.GetAttribute("style") == "--day-id: 1;");

            button.TextContent.Should().Be("1");
        }

        [Test]
        public void DatePicker_CustomClearIcon_Should_BeRenderedInMarkup()
        {
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.Date, new DateTime(2026, 2, 15))
                .Add(p => p.Editable, true)
                .Add(p => p.Clearable, true)
                .Add(p => p.ClearIcon, Icons.Custom.Brands.MudBlazor));

            comp.Markup.Should().Contain(comp.Instance.ClearIcon);
        }

        [Test]
        public void Static_StartMonth_IsShownOnFirstRender()
        {
            var startMonth = new DateTime(2025, 12, 3);
            var culture = CultureInfo.GetCultureInfo("en-US");

            var comp = Context.Render<MudDatePicker>(ps => ps
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.StartMonth, startMonth)
                .Add(p => p.Culture, culture)
            );

            var expectedMonthName = new DateTime(2025, 12, 1).ToString(culture.DateTimeFormat.YearMonthPattern, culture);
            comp.Find(".mud-button-month").TextContent.Trim().Should().Be(expectedMonthName);
        }

        /// <summary>
        /// An editable picker opened from its icon asks for no on-screen keyboard until it closes, so the keyboard doesn't cover it (#10336).
        /// </summary>
        [Test]
        public async Task Editable_OpenFromIcon_SuppressesOnScreenKeyboardUntilClosed()
        {
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(p => p.Editable, true));

            comp.Find("input").GetAttribute("inputmode").Should().Be("text");

            await comp.Find(".mud-input-adornment button").ClickAsync();
            provider.FindAll("div.mud-picker-open").Should().ContainSingle();
            comp.Find("input").GetAttribute("inputmode").Should().Be("none");

            await provider.Find("div.mud-overlay").ClickAsync();
            provider.FindAll("div.mud-picker-open").Should().BeEmpty();
            comp.Find("input").GetAttribute("inputmode").Should().Be("text");
        }

        /// <summary>
        /// A non-editable picker never asks for an on-screen keyboard, since its value is only chosen from the picker.
        /// </summary>
        [Test]
        public void NotEditable_SuppressesOnScreenKeyboard()
        {
            var comp = Context.Render<MudDatePicker>();

            comp.Find("input").GetAttribute("inputmode").Should().Be("none");
        }

        private async Task<IRenderedComponent<SimpleMudDatePickerTest>> OpenPicker(Action<ComponentParameterCollectionBuilder<SimpleMudDatePickerTest>>? parameterBuilder = null)
        {
            IRenderedComponent<SimpleMudDatePickerTest> comp;
            if (parameterBuilder is null)
            {
                comp = Context.Render<SimpleMudDatePickerTest>();
            }
            else
            {
                comp = Context.Render<SimpleMudDatePickerTest>(parameterBuilder);
            }

            // should not be open
            comp.FindAll("div.mud-picker-open").Count.Should().Be(0);
            // click to open menu
            await comp.Find("input").ClickAsync();
            // now its open
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));
            return comp;
        }

        private async Task<IRenderedComponent<SimpleMudDatePickerTest>> OpenTo12ThMonth()
        {
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.PickerMonth, new DateTime(DateTime.Now.Year, 12, 01)));
            comp.Instance.PickerMonth?.Month.Should().Be(12);
            return comp;
        }


        /// <summary>
        /// The inline popup is a dialog named after the field label so its purpose is announced when it opens.
        /// </summary>
        [Test]
        public async Task Open_PopupIsNamedDialogAfterLabel()
        {
            var comp = await OpenPicker();
            var picker = comp.FindComponent<MudDatePicker>();
            await picker.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Label, "Start date"));

            var popup = comp.Find("div.mud-picker-inline-paper");
            popup.GetAttribute("role").Should().Be("dialog");
            popup.GetAttribute("aria-label").Should().Be("Start date");
            popup.HasAttribute("aria-labelledby").Should().BeFalse();
        }

        /// <summary>
        /// A popup with nothing to name it is not announced as a dialog, because an unnamed dialog tells the user nothing.
        /// </summary>
        [Test]
        public async Task Open_PopupWithoutNameIsNotADialog()
        {
            var comp = await OpenPicker();

            var popup = comp.Find("div.mud-picker-inline-paper");
            popup.HasAttribute("role").Should().BeFalse();
            popup.HasAttribute("aria-label").Should().BeFalse();
            popup.HasAttribute("aria-labelledby").Should().BeFalse();
        }

        /// <summary>
        /// PopupAriaLabel names the popup ahead of the field label.
        /// </summary>
        [Test]
        public async Task Open_PopupAriaLabelWinsOverLabel()
        {
            var comp = await OpenPicker();
            var picker = comp.FindComponent<MudDatePicker>();
            await picker.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Label, "Start date")
                .Add(x => x.PopupAriaLabel, "Choose the start date"));

            var popup = comp.Find("div.mud-picker-inline-paper");
            popup.GetAttribute("role").Should().Be("dialog");
            popup.GetAttribute("aria-label").Should().Be("Choose the start date");
        }

        /// <summary>
        /// PopupAriaLabelledBy names the popup by an element and suppresses the text fallbacks.
        /// </summary>
        [Test]
        public async Task Open_PopupAriaLabelledByWinsOverEverything()
        {
            var comp = await OpenPicker();
            var picker = comp.FindComponent<MudDatePicker>();
            await picker.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Label, "Start date")
                .Add(x => x.PopupAriaLabel, "Ignored")
                .Add(x => x.PopupAriaLabelledBy, "trip-heading"));

            var popup = comp.Find("div.mud-picker-inline-paper");
            popup.GetAttribute("role").Should().Be("dialog");
            popup.GetAttribute("aria-labelledby").Should().Be("trip-heading");
            popup.HasAttribute("aria-label").Should().BeFalse();
        }

        /// <summary>
        /// The dialog variant is announced as a named dialog but not as modal, because the picker has no focus trap to back that claim.
        /// </summary>
        [Test]
        public async Task DialogVariant_PopupIsNamedDialogWithoutModalClaim()
        {
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.PickerVariant, PickerVariant.Dialog)
                .Add(x => x.Label, "Start date"));

            await comp.InvokeAsync(() => comp.Instance.OpenAsync());

            var popup = comp.Find("div.mud-overlay-dialog div.mud-picker-paper");
            popup.GetAttribute("role").Should().Be("dialog");
            popup.GetAttribute("aria-label").Should().Be("Start date");
            popup.HasAttribute("aria-modal").Should().BeFalse();
        }

        /// <summary>
        /// An editable picker lets Space reach the input so a date such as "Feb 2, 2026" can be typed (#10131).
        /// </summary>
        [Test]
        public void Editable_DoesNotPreventSpace()
        {
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.Editable, true)
                .Add(x => x.DateFormat, "MMM d, yyyy"));

            var options = (KeyInterceptorOptions)Context.JSInterop.Invocations["mudKeyInterceptor.connect"]
                .Single(x => Equals(x.Arguments[1], comp.Instance.ElementId))
                .Arguments[2]!;

            options.Keys.Single(x => x.Key == " ").PreventDown.Should().Be("none");
        }

        /// <summary>
        /// A culture assigned after the date, or changed later, re-formats the text.
        /// </summary>
        [Test]
        public async Task Culture_AfterDate_FormatsText()
        {
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.Date, new DateTime(2026, 12, 15))
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("de-DE")));

            comp.Find("input").GetAttribute("value").Should().Be("15.12.2026");

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US")));

            comp.Find("input").GetAttribute("value").Should().Be("12/15/2026");
        }

        /// <summary>
        /// Keyboard month navigation wraps within the year and clamps the day to the target month length.
        /// </summary>
        [Test]
        [TestCase(2023, 11, 30, "ArrowDown", 2023, 2, 28)]
        [TestCase(2024, 11, 30, "ArrowDown", 2024, 2, 29)]
        [TestCase(2023, 12, 31, "ArrowDown", 2023, 3, 31)]
        [TestCase(2023, 12, 31, "ArrowRight", 2023, 1, 31)]
        [TestCase(2023, 1, 31, "ArrowUp", 2023, 10, 31)]
        [TestCase(2023, 1, 31, "ArrowLeft", 2023, 12, 31)]
        [TestCase(2023, 12, 31, "ArrowUp", 2023, 9, 30)]
        [TestCase(2023, 1, 31, "ArrowRight", 2023, 2, 28)]
        public async Task KeyboardNavigation_MonthViewWrapsAndClampsDayToTargetMonth(
            int startYear, int startMonth, int startDay,
            string key,
            int expectedYear, int expectedMonth, int expectedDay)
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.Date, new DateTime(startYear, startMonth, startDay))
                .Add(x => x.OpenTo, OpenTo.Month)
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US")));
            var datePicker = comp.Instance;

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = "Enter", Type = "keydown" }));
            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(1));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = key, Type = "keydown" }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = "Enter", Type = "keydown" }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = "Enter", Type = "keydown" }));

            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(0));
            datePicker.Date.Should().Be(new DateTime(expectedYear, expectedMonth, expectedDay));
        }

        /// <summary>
        /// Keyboard month wrapping in non-Gregorian calendars uses the culture calendar year and month lengths.
        /// </summary>
        [Test]
        [TestCase(1402, 12, 29, "ArrowRight", 1402, 1, 29)]
        [TestCase(1402, 1, 31, "ArrowLeft", 1402, 12, 29)]
        [TestCase(1402, 10, 10, "ArrowRight", 1402, 11, 10)]
        [TestCase(1402, 10, 30, "ArrowDown", 1402, 1, 30)]
        [TestCase(1402, 3, 31, "ArrowUp", 1402, 12, 29)]
        public async Task KeyboardNavigation_MonthViewWrapsUsingCultureCalendar(
            int startYear, int startMonth, int startDay,
            string key,
            int expectedYear, int expectedMonth, int expectedDay)
        {
            var persianCulture = CultureInfo.GetCultureInfo("fa-IR");
            var calendar = persianCulture.Calendar;
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.Date, new DateTime(startYear, startMonth, startDay, calendar))
                .Add(x => x.OpenTo, OpenTo.Month)
                .Add(x => x.Culture, persianCulture));
            var datePicker = comp.Instance;

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = "Enter", Type = "keydown" }));
            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(1));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = key, Type = "keydown" }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = "Enter", Type = "keydown" }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = "Enter", Type = "keydown" }));

            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(0));
            datePicker.Date.Should().Be(new DateTime(expectedYear, expectedMonth, expectedDay, calendar));
        }

        /// <summary>
        /// Arrow keys stay in the month of the culture's calendar, and Shift with ArrowUp or ArrowDown keeps its month and day in another year.
        /// </summary>
        [Test]
        [TestCase("1403-01-12", "ArrowRight", false, "1403-01-13")]
        [TestCase("1403-01-13", "ArrowLeft", false, "1403-01-12")]
        [TestCase("1403-01-08", "ArrowDown", false, "1403-01-15")]
        [TestCase("1403-01-15", "ArrowUp", false, "1403-01-08")]
        [TestCase("1403-01-31", "ArrowRight", false, "1403-01-01")]
        [TestCase("1403-01-01", "ArrowLeft", false, "1403-01-31")]
        [TestCase("1403-01-28", "ArrowDown", false, "1403-01-07")]
        [TestCase("1403-01-03", "ArrowUp", false, "1403-01-31")]
        [TestCase("1403-01-01", "ArrowDown", true, "1404-01-01")]
        [TestCase("1403-01-01", "ArrowUp", true, "1402-01-01")]
        public async Task KeyboardNavigation_DateViewUsesCultureCalendar(string startDate, string key, bool shift, string expectedDate)
        {
            var culture = CultureInfo.GetCultureInfo("fa-IR");
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.Culture, culture)
                .Add(x => x.Date, DateTime.ParseExact(startDate, "yyyy-MM-dd", culture)));
            var datePicker = comp.Instance;

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = "Enter", Type = "keydown" }));
            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(1));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = key, ShiftKey = shift, Type = "keydown" }));

            datePicker.HighlightedDate.Should().Be(DateTime.ParseExact(expectedDate, "yyyy-MM-dd", culture));
        }

        /// <summary>
        /// Moving by a year with the keyboard keeps the time and <see cref="DateTimeKind"/> of the date.
        /// </summary>
        [Test]
        public async Task KeyboardNavigation_YearKeysKeepTimeAndKind()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US"))
                .Add(x => x.Date, new DateTime(2024, 2, 29, 13, 30, 0, DateTimeKind.Utc)));
            var datePicker = comp.Instance;

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = "Enter", Type = "keydown" }));
            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(1));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = "ArrowDown", ShiftKey = true, Type = "keydown" }));

            datePicker.HighlightedDate.Should().Be(new DateTime(2025, 2, 28, 13, 30, 0));
            datePicker.HighlightedDate!.Value.Kind.Should().Be(DateTimeKind.Utc);
        }

        /// <summary>
        /// The year buttons keep the month of the culture's calendar.
        /// </summary>
        [Test]
        [TestCase("1403-01-01", "Next year", "1404-01-01")]
        [TestCase("1404-01-01", "Previous year", "1403-01-01")]
        public async Task YearButtons_UseCultureCalendar(string startMonth, string button, string expectedMonth)
        {
            var culture = CultureInfo.GetCultureInfo("fa-IR");
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.Culture, culture)
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.OpenTo, OpenTo.Month)
                .Add(x => x.StartMonth, DateTime.ParseExact(startMonth, "yyyy-MM-dd", culture)));

            await comp.Find($"button[aria-label^='{button}']").ClickAsync();

            comp.Instance.PickerMonth.Should().Be(DateTime.ParseExact(expectedMonth, "yyyy-MM-dd", culture));
        }

        /// <summary>
        /// The month view enables the months whose FixDay, counted in the culture's calendar, exists and is between MinDate and MaxDate.
        /// </summary>
        [Test]
        [TestCase(31, "1403-01-01", "1403-12-30", new[] { 1, 2, 3, 4, 5, 6 })]
        [TestCase(1, "1403-03-01", "1403-05-01", new[] { 3, 4, 5 })]
        public void FixDay_DisablesMonthsUsingCultureCalendar(int fixDay, string minDate, string maxDate, int[] expectedMonths)
        {
            var culture = CultureInfo.GetCultureInfo("fa-IR");
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.Culture, culture)
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.OpenTo, OpenTo.Month)
                .Add(x => x.FixDay, fixDay)
                .Add(x => x.MinDate, DateTime.ParseExact(minDate, "yyyy-MM-dd", culture))
                .Add(x => x.MaxDate, DateTime.ParseExact(maxDate, "yyyy-MM-dd", culture))
                .Add(x => x.PickerMonth, DateTime.ParseExact("1403-01-01", "yyyy-MM-dd", culture)));

            var months = comp.FindAll("button.mud-picker-month");
            Enumerable.Range(1, months.Count).Where(month => !months[month - 1].HasAttribute("disabled")).Should().Equal(expectedMonths);
        }

        /// <summary>
        /// Every row with a day of the shown month has its week number, and the rows after the month have none.
        /// </summary>
        [Test]
        [TestCase("en-US", "2025-01-01", "1,2,3,4,5,")]
        [TestCase("en-US", "2025-08-01", "31,32,33,34,35,36")]
        [TestCase("en-US", "2026-02-01", "6,7,8,9,,")]
        [TestCase("fa-IR", "1403-01-01", "1,2,3,4,5,")]
        [TestCase("fa-IR", "1403-02-01", "6,7,8,9,10,")]
        [TestCase("fa-IR", "1403-04-01", "14,15,16,17,18,19")]
        public void ShowWeekNumbers_NumbersEveryWeekOfMonth(string cultureName, string month, string expectedNumbers)
        {
            var culture = new CultureInfo(cultureName, useUserOverride: false) { DateTimeFormat = { CalendarWeekRule = CalendarWeekRule.FirstDay } };
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.Culture, culture)
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.ShowWeekNumbers, true)
                .Add(x => x.PickerMonth, DateTime.ParseExact(month, "yyyy-MM-dd", culture)));

            // The first cell is the empty header.
            var numbers = comp.FindAll(".mud-picker-calendar-week-text").Skip(1).Select(week => week.TrimmedText());
            string.Join(',', numbers).Should().Be(expectedNumbers);
        }

        /// <summary>
        /// ArrowLeft and ArrowRight follow the direction the calendar is drawn in, which depends on whether MudPopoverProvider is inside the RTL cascade.
        /// </summary>
        [TestCase(false, false, "ArrowRight", false, 6, 16)]
        [TestCase(true, true, "ArrowLeft", false, 6, 16)]
        [TestCase(true, true, "ArrowRight", false, 6, 14)]
        [TestCase(true, true, "ArrowLeft", true, 7, 15)]
        [TestCase(true, true, "ArrowRight", true, 5, 15)]
        [TestCase(true, false, "ArrowRight", false, 6, 16)]
        public async Task KeyboardNavigation_ArrowKeys_FollowCalendarDirection(bool pickerRightToLeft, bool providerRightToLeft, string key, bool shift, int expectedMonth, int expectedDay)
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>(parameters => parameters.AddCascadingValue("RightToLeft", providerRightToLeft));
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .AddCascadingValue("RightToLeft", pickerRightToLeft)
                .Add(x => x.Date, new DateTime(2023, 6, 15))
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US")));
            var datePicker = comp.Instance;

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = "Enter", Type = "keydown" }));
            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(1));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = key, ShiftKey = shift, Type = "keydown" }));

            datePicker.HighlightedDate.Should().Be(new DateTime(2023, expectedMonth, expectedDay));
        }

        /// <summary>
        /// With a date selected, the first arrow key moves one step from it instead of jumping to the start or end of the month.
        /// </summary>
        [TestCase("ArrowRight", 16)]
        [TestCase("ArrowLeft", 14)]
        [TestCase("ArrowDown", 22)]
        [TestCase("ArrowUp", 8)]
        public async Task KeyboardNavigation_FirstArrowMovesFromSelectedDate(string key, int expectedDay)
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.Date, new DateTime(2023, 6, 15))
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US")));
            var datePicker = comp.Instance;

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = "Enter", Type = "keydown" }));
            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(1));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = key, Type = "keydown" }));

            datePicker.HighlightedDate.Should().Be(new DateTime(2023, 6, expectedDay));
            provider.Find(".mud-picker-calendar-day.mud-selected").TextContent.Trim().Should().Be($"{expectedDay}");
        }

        /// <summary>
        /// With no date selected, the first arrow key enters the month at its first or last day.
        /// </summary>
        [TestCase("ArrowRight", 1)]
        [TestCase("ArrowLeft", 30)]
        [TestCase("ArrowDown", 1)]
        [TestCase("ArrowUp", 29)]
        public async Task KeyboardNavigation_FirstArrowEntersEmptyMonth(string key, int expectedDay)
        {
            var timeProvider = Context.AddFakeTimeProvider();
            timeProvider.SetUtcNow(new DateTimeOffset(2023, 6, 15, 12, 0, 0, TimeSpan.Zero));
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US")));
            var datePicker = comp.Instance;

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = "Enter", Type = "keydown" }));
            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(1));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = key, Type = "keydown" }));

            datePicker.HighlightedDate.Should().Be(new DateTime(2023, 6, expectedDay));
        }

        [TestCase("Enter")]
        [TestCase("NumpadEnter")]
        public async Task DatePicker_EnterOnEmptyPicker_PicksToday(string key)
        {
            Context.AddFakeTimeProvider().SetUtcNow(new DateTimeOffset(2023, 6, 15, 12, 0, 0, TimeSpan.Zero));
            var keys = Context.AddKeyInterceptorService();
            Context.Render<MudPopoverProvider>();
            var changes = new List<DateTime?>();
            var comp = Context.Render<MudDatePicker>(p => p
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US"))
                .Add(x => x.ClosingDelay, 0)
                .Add(x => x.DateChanged, changes.Add));

            await PressKeysAsync(comp, keys, key, key);

            changes.Should().Equal(new DateTime(2023, 6, 15));
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task DatePicker_EnterOnEmptyPickerWithoutPickableToday_PicksNothing(bool todayDisabled)
        {
            Context.AddFakeTimeProvider().SetUtcNow(new DateTimeOffset(2023, 6, 15, 12, 0, 0, TimeSpan.Zero));
            var keys = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var changes = new List<DateTime?>();
            var comp = Context.Render<MudDatePicker>(p => p
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US"))
                .Add(x => x.ClosingDelay, 0)
                .Add(x => x.StartMonth, todayDisabled ? (DateTime?)null : new DateTime(2023, 8, 1))
                .Add(x => x.IsDateDisabledFunc, d => todayDisabled && d.Day == 15)
                .Add(x => x.DateChanged, changes.Add));

            await PressKeysAsync(comp, keys, "Enter", "Enter");

            changes.Should().BeEmpty();
            provider.FindAll("div.mud-popover-open").Should().ContainSingle();
        }

        [Test]
        public async Task DatePicker_EnterAfterDayClickWithActions_KeepsClickedDay()
        {
            Context.AddFakeTimeProvider().SetUtcNow(new DateTimeOffset(2023, 6, 15, 12, 0, 0, TimeSpan.Zero));
            var keys = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var changes = new List<DateTime?>();
            var comp = Context.Render<MudDatePicker>(p => p
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US"))
                .Add(x => x.ClosingDelay, 0)
                .Add(x => x.PickerActions, _ => builder => builder.AddContent(0, "OK"))
                .Add(x => x.DateChanged, changes.Add));
            await comp.InvokeAsync(comp.Instance.OpenAsync);
            await provider.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText() == "20").ClickAsync();

            await PressKeysAsync(comp, keys, "Enter", " ");

            changes.Should().Equal(new DateTime(2023, 6, 20));
        }

        [Test]
        public async Task DatePicker_EnterAfterMouseOpen_PicksToday()
        {
            Context.AddFakeTimeProvider().SetUtcNow(new DateTimeOffset(2023, 6, 15, 12, 0, 0, TimeSpan.Zero));
            var keys = Context.AddKeyInterceptorService();
            Context.Render<MudPopoverProvider>();
            var changes = new List<DateTime?>();
            var comp = Context.Render<MudDatePicker>(p => p
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US"))
                .Add(x => x.ClosingDelay, 0)
                .Add(x => x.DateChanged, changes.Add));

            await comp.Find("input").ClickAsync();
            await PressKeysAsync(comp, keys, "Enter");

            changes.Should().Equal(new DateTime(2023, 6, 15));
        }

        [Test]
        public async Task DatePicker_EnterAfterManualInput_KeepsTypedDate()
        {
            Context.AddFakeTimeProvider().SetUtcNow(new DateTimeOffset(2023, 6, 15, 12, 0, 0, TimeSpan.Zero));
            var keys = Context.AddKeyInterceptorService();
            Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDatePicker>(p => p
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US"))
                .Add(x => x.Editable, true)
                .Add(x => x.DateFormat, "yyyy-MM-dd")
                .Add(x => x.ClosingDelay, 0));

            await comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "2023-06-20" });
            await comp.InvokeAsync(comp.Instance.OpenAsync);
            await PressKeysAsync(comp, keys, "Enter");

            comp.Instance.Date.Should().Be(new DateTime(2023, 6, 20));
        }

        /// <summary>
        /// Reopening after Escape starts the keyboard from the selected date and shows its month, not the day or month left highlighted before Escape.
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public async Task KeyboardNavigation_ReopenStartsFromSelectedDate(bool moveToNextMonth)
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.Date, new DateTime(2023, 6, 15))
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US")));
            var datePicker = comp.Instance;
            Task PressAsync(string key, bool shift = false) => comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = key, ShiftKey = shift, Type = "keydown" }));

            await PressAsync("Enter");
            await PressAsync(moveToNextMonth ? "ArrowRight" : "ArrowDown", shift: moveToNextMonth);
            await PressAsync("Escape");
            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(0));
            await PressAsync("Enter");
            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(1));
            await PressAsync("ArrowRight");

            datePicker.HighlightedDate.Should().Be(new DateTime(2023, 6, 16));
            provider.Find(".mud-picker-calendar-day.mud-selected").TextContent.Trim().Should().Be("16");
        }

        /// <summary>
        /// After the header's month buttons change the shown month, the first arrow key moves within that month instead of to a day that isn't on screen.
        /// </summary>
        [TestCase(true, "next", "ArrowRight", 7, 16)]
        [TestCase(true, "next", "ArrowDown", 7, 22)]
        [TestCase(true, "prev", "ArrowLeft", 5, 14)]
        [TestCase(false, "next", "ArrowRight", 7, 1)]
        [TestCase(false, "prev", "ArrowLeft", 5, 31)]
        public async Task KeyboardNavigation_ArrowAfterHeaderMonthButtonStaysInShownMonth(bool hasDate, string button, string key, int expectedMonth, int expectedDay)
        {
            var timeProvider = Context.AddFakeTimeProvider();
            timeProvider.SetUtcNow(new DateTimeOffset(2023, 6, 15, 12, 0, 0, TimeSpan.Zero));
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.Date, hasDate ? new DateTime(2023, 6, 15) : null)
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US")));
            var datePicker = comp.Instance;
            Task PressAsync(string pressedKey) => comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = pressedKey, Type = "keydown" }));

            await PressAsync("Enter");
            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(1));
            await provider.Find($".mud-picker-nav-button-{button}").ClickAsync();
            await PressAsync(key);

            datePicker.HighlightedDate.Should().Be(new DateTime(2023, expectedMonth, expectedDay));
            provider.Find(".mud-picker-calendar-day.mud-selected").TextContent.Trim().Should().Be($"{expectedDay}");
        }

        /// <summary>
        /// In the month view, after the header's year buttons change the shown year, the arrow keys move within that year.
        /// </summary>
        [TestCase("Next year (2024)", "ArrowRight", 2024, 7)]
        [TestCase("Previous year (2022)", "ArrowLeft", 2022, 5)]
        public async Task KeyboardNavigation_ArrowAfterHeaderYearButtonStaysInShownYear(string buttonLabel, string key, int expectedYear, int expectedMonth)
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.Date, new DateTime(2023, 6, 15))
                .Add(x => x.OpenTo, OpenTo.Month)
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US")));
            var datePicker = comp.Instance;
            Task PressAsync(string pressedKey) => comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = pressedKey, Type = "keydown" }));

            await PressAsync("Enter");
            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(1));
            await provider.Find($"button[aria-label='{buttonLabel}']").ClickAsync();
            await PressAsync(key);

            datePicker.HighlightedDate.Should().Be(new DateTime(expectedYear, expectedMonth, 15));
        }

        /// <summary>
        /// Keyboard month navigation keeps the time of day, as day and year navigation do.
        /// </summary>
        [Test]
        [TestCase("ArrowRight", 6)]
        [TestCase("ArrowLeft", 4)]
        public async Task KeyboardNavigation_MonthViewKeepsTimeOfDay(string key, int expectedMonth)
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.Date, new DateTime(2023, 5, 15, 14, 30, 0))
                .Add(x => x.OpenTo, OpenTo.Month)
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US")));
            var datePicker = comp.Instance;

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = "Enter", Type = "keydown" }));
            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(1));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = key, Type = "keydown" }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = "Enter", Type = "keydown" }));
            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(datePicker.ElementId, new KeyboardEventArgs { Key = "Enter", Type = "keydown" }));

            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(0));
            datePicker.Date.Should().Be(new DateTime(2023, expectedMonth, 15, 14, 30, 0));
        }

        /// <summary>
        /// #3321: clicking a calendar day preserves the initial DateTimeKind of Date.
        /// </summary>
        [Test]
        [TestCase(DateTimeKind.Local)]
        [TestCase(DateTimeKind.Utc)]
        [TestCase(DateTimeKind.Unspecified)]
        public async Task CalendarDayClick_PreservesInitialDateTimeKind(DateTimeKind initialKind)
        {
            var initialDate = new DateTime(2026, 4, 10, 0, 0, 0, initialKind);
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.Date, initialDate));

            var dayButton = comp.FindAll("button.mud-picker-calendar-day")
                .Single(b => b.TextContent.Trim() == "20" && !b.ClassList.Contains("mud-adjacent-month"));
            await dayButton.ClickAsync();

            comp.Instance.Date.Should().Be(new DateTime(2026, 4, 20));
            comp.Instance.Date!.Value.Kind.Should().Be(initialKind);
        }

        /// <summary>
        /// #3321: clearing an editable date picker and typing a new date still preserves the initial DateTimeKind.
        /// </summary>
        [Test]
        [TestCase(DateTimeKind.Local)]
        [TestCase(DateTimeKind.Utc)]
        public async Task ClearThenEditableInput_PreservesInitialDateTimeKind(DateTimeKind initialKind)
        {
            var initialDate = new DateTime(2026, 4, 10, 0, 0, 0, initialKind);
            DateTime? emitted = null;
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.Editable, true)
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.DateFormat, "yyyy-MM-dd")
                .Add(x => x.Date, initialDate)
                .Add(x => x.DateChanged, d => emitted = d));

            await comp.InvokeAsync(() => comp.Instance.ClearAsync());
            comp.Instance.Date.Should().BeNull();
            emitted.Should().BeNull();

            await comp.Find("input").ChangeAsync(new ChangeEventArgs { Value = "2026-04-22" });

            comp.Instance.Date.Should().Be(new DateTime(2026, 4, 22));
            comp.Instance.Date!.Value.Kind.Should().Be(initialKind);
            emitted.Should().Be(new DateTime(2026, 4, 22));
            emitted!.Value.Kind.Should().Be(initialKind);
        }

        /// <summary>
        /// #3321: clearing a date picker and clicking a calendar day still preserves the initial DateTimeKind.
        /// </summary>
        [Test]
        [TestCase(DateTimeKind.Local)]
        [TestCase(DateTimeKind.Utc)]
        public async Task ClearThenCalendarDayClick_PreservesInitialDateTimeKind(DateTimeKind initialKind)
        {
            var initialDate = new DateTime(2026, 4, 10, 0, 0, 0, initialKind);
            DateTime? emitted = null;
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.Date, initialDate)
                .Add(x => x.DateChanged, d => emitted = d));

            await comp.InvokeAsync(() => comp.Instance.ClearAsync());
            comp.Instance.Date.Should().BeNull();

            var dayButton = comp.FindAll("button.mud-picker-calendar-day")
                .Single(b => b.TextContent.Trim() == "20" && !b.ClassList.Contains("mud-adjacent-month"));
            await dayButton.ClickAsync();

            comp.Instance.Date.Should().Be(new DateTime(2026, 4, 20));
            comp.Instance.Date!.Value.Kind.Should().Be(initialKind);
            emitted.Should().Be(new DateTime(2026, 4, 20));
            emitted!.Value.Kind.Should().Be(initialKind);
        }

        /// <summary>
        /// #3321: selecting a month with FixDay set preserves the initial DateTimeKind.
        /// </summary>
        [Test]
        public async Task FixDay_MonthSelection_PreservesInitialDateTimeKind()
        {
            var initialDate = new DateTime(2026, 4, 15, 0, 0, 0, DateTimeKind.Local);
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.OpenTo, OpenTo.Month)
                .Add(x => x.FixDay, 15)
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.Date, initialDate));

            await comp.FindAll("button.mud-picker-month")[4].ClickAsync();

            comp.Instance.Date.Should().Be(new DateTime(2026, 5, 15));
            comp.Instance.Date!.Value.Kind.Should().Be(DateTimeKind.Local);
        }

        /// <summary>
        /// #3321 guard: a programmatic Date update to the same instant with another Utc or Local DateTimeKind takes effect immediately, even inside the 100ms debounce window.
        /// </summary>
        [Test]
        public async Task ProgrammaticSameDateDifferentKind_UpdatesDateKindImmediately()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            timeProvider.SetUtcNow(new DateTimeOffset(2026, 4, 10, 12, 0, 0, TimeSpan.Zero));

            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.Date, new DateTime(2026, 4, 10, 0, 0, 0, DateTimeKind.Local)));

            comp.Instance.Date!.Value.Kind.Should().Be(DateTimeKind.Local);

            // Same ticks, different Kind within the debounce window.
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Date, new DateTime(2026, 4, 10, 0, 0, 0, DateTimeKind.Utc)));
            comp.Instance.Date!.Value.Kind.Should().Be(DateTimeKind.Utc);

            var dayButton = comp.FindAll("button.mud-picker-calendar-day")
                .Single(b => b.TextContent.Trim() == "20" && !b.ClassList.Contains("mud-adjacent-month"));
            await dayButton.ClickAsync();

            comp.Instance.Date.Should().Be(new DateTime(2026, 4, 20));
            comp.Instance.Date!.Value.Kind.Should().Be(DateTimeKind.Utc);
        }

        /// <summary>
        /// #3321 guard: an Unspecified date the parent assigns takes the Kind of the current value, as before, and so does a later pick.
        /// </summary>
        [Test]
        public async Task ParentAssignedUnspecifiedDate_TakesCurrentKind()
        {
            DateTime? emitted = null;
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.Date, new DateTime(2026, 4, 10, 0, 0, 0, DateTimeKind.Utc))
                .Add(x => x.DateChanged, d => emitted = d));

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Date, new DateTime(2026, 4, 12)));

            comp.Instance.Date.Should().Be(new DateTime(2026, 4, 12));
            comp.Instance.Date!.Value.Kind.Should().Be(DateTimeKind.Utc);
            emitted.Should().BeNull();

            await comp.FindAll("button.mud-picker-calendar-day")
                .Single(b => b.TextContent.Trim() == "20" && !b.ClassList.Contains("mud-adjacent-month"))
                .ClickAsync();

            comp.Instance.Date.Should().Be(new DateTime(2026, 4, 20));
            comp.Instance.Date!.Value.Kind.Should().Be(DateTimeKind.Utc);
            emitted.Should().Be(new DateTime(2026, 4, 20));
            emitted!.Value.Kind.Should().Be(DateTimeKind.Utc);
        }

        /// <summary>
        /// #3321 guard: starting from null, if the parent normalizes a picked date to Utc in DateChanged, the picker adopts Utc and preserves it across clears.
        /// </summary>
        [Test]
        public async Task NullInitialDate_ParentNormalizesInDateChanged_PreservesNormalizedKind()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            timeProvider.SetUtcNow(new DateTimeOffset(2026, 4, 10, 12, 0, 0, TimeSpan.Zero));

            DateTime? normalized = null;
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.Date, (DateTime?)null)
                .Add(x => x.DateChanged, d => normalized = d.HasValue ? DateTime.SpecifyKind(d.Value, DateTimeKind.Utc) : null));

            var day20 = comp.FindAll("button.mud-picker-calendar-day")
                .Single(b => b.TextContent.Trim() == "20" && !b.ClassList.Contains("mud-adjacent-month"));
            await day20.ClickAsync();

            // Parent hands back the same date normalized to Utc within the debounce window.
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Date, normalized));
            comp.Instance.Date!.Value.Kind.Should().Be(DateTimeKind.Utc);

            // Clearing and picking a new day preserves Utc.
            await comp.InvokeAsync(() => comp.Instance.ClearAsync());
            var day22 = comp.FindAll("button.mud-picker-calendar-day")
                .Single(b => b.TextContent.Trim() == "22" && !b.ClassList.Contains("mud-adjacent-month"));
            await day22.ClickAsync();

            comp.Instance.Date.Should().Be(new DateTime(2026, 4, 22));
            comp.Instance.Date!.Value.Kind.Should().Be(DateTimeKind.Utc);
        }

        /// <summary>
        /// #3321 guard: rejecting a disabled date with a different DateTimeKind must not corrupt the preserved DateTimeKind.
        /// </summary>
        [Test]
        public async Task DisabledDateWithDifferentKind_DoesNotCorruptPreservedKind()
        {
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.Date, new DateTime(2026, 4, 10, 0, 0, 0, DateTimeKind.Utc))
                .Add(x => x.IsDateDisabledFunc, d => d.Day == 15));

            await comp.InvokeAsync(() => comp.Instance.GoToDate(new DateTime(2026, 4, 15, 0, 0, 0, DateTimeKind.Local)));
            comp.Instance.Date.Should().Be(new DateTime(2026, 4, 10));
            comp.Instance.Date!.Value.Kind.Should().Be(DateTimeKind.Utc);

            await comp.InvokeAsync(() => comp.Instance.ClearAsync());
            var day20 = comp.FindAll("button.mud-picker-calendar-day")
                .Single(b => b.TextContent.Trim() == "20" && !b.ClassList.Contains("mud-adjacent-month"));
            await day20.ClickAsync();

            comp.Instance.Date.Should().Be(new DateTime(2026, 4, 20));
            comp.Instance.Date!.Value.Kind.Should().Be(DateTimeKind.Utc);
        }

        /// <summary>
        /// #3321 guard: a keyboard pick that steps from a rejected disabled date with a different DateTimeKind keeps the preserved DateTimeKind.
        /// </summary>
        [Test]
        public async Task KeyboardPickFromRejectedDateWithDifferentKind_KeepsPreservedKind()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var comp = Context.Render<MudDatePicker>(parameters => parameters
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.Date, new DateTime(2026, 4, 10, 0, 0, 0, DateTimeKind.Utc))
                .Add(x => x.IsDateDisabledFunc, d => d.Day == 15));
            Task PressAsync(string key) => comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(comp.Instance.ElementId, new KeyboardEventArgs { Key = key, Type = "keydown" }));

            // The rejected date stays highlighted with its own Kind, and the arrow keys step from it.
            await comp.InvokeAsync(() => comp.Instance.GoToDate(new DateTime(2026, 4, 15, 0, 0, 0, DateTimeKind.Local)));
            await PressAsync("ArrowRight");
            await PressAsync("Enter");

            comp.Instance.Date.Should().Be(new DateTime(2026, 4, 16));
            comp.Instance.Date!.Value.Kind.Should().Be(DateTimeKind.Utc);
        }
    }
}
