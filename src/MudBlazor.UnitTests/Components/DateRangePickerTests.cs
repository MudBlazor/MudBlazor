using System.Diagnostics;
using System.Globalization;
using AngleSharp.Css.Dom;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor.Extensions;
using MudBlazor.UnitTests.TestComponents.DatePicker;
using MudBlazor.Utilities;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components
{
    [TestFixture]
    public class DateRangePickerTests : BunitTest
    {
        /// <summary>
        /// Selection and focus commands target the requested endpoint and forward both range offsets.
        /// </summary>
        [Test]
        public async Task RangeSelection_TargetsTheCorrectInput()
        {
            var comp = Context.Render<MudDateRangePicker>(p => p.Add(x => x.Editable, true));
            await comp.InvokeAsync(async () =>
            {
                await comp.Instance.FocusStartAsync();
                await comp.Instance.SelectStartAsync();
                await comp.Instance.SelectRangeStartAsync(1, 3);
                await comp.Instance.FocusEndAsync();
                await comp.Instance.SelectEndAsync();
                await comp.Instance.SelectRangeEndAsync(4, 6);
            });

            var focus = Context.JSInterop.Invocations["Blazor._internal.domWrapper.focus"];
            var start = focus[0].Arguments[0];
            var end = focus[1].Arguments[0];
            end.Should().NotBe(start);
            Context.JSInterop.Invocations["mudElementRef.select"].Select(call => call.Arguments[0]).Should().Equal(start, end);
            var ranges = Context.JSInterop.Invocations["mudElementRef.selectRange"];
            ranges[0].Arguments.Should().Equal(start, 1, 3);
            ranges[1].Arguments.Should().Equal(end, 4, 6);
        }

        [Test]
        public void Default()
        {
            var comp = Context.Render<MudDateRangePicker>();
            var picker = comp.Instance;

            picker.Text.Should().Be(null);
            picker.DateRange.Should().Be(null);
            picker.MaxDate.Should().Be(null);
            picker.MinDate.Should().Be(null);
            picker.OpenTo.Should().Be(OpenTo.Date);
            picker.FirstDayOfWeek.Should().Be(null);
            picker.ClosingDelay.Should().Be(100);
            picker.DisplayMonths.Should().Be(2);
            picker.MaxMonthColumns.Should().Be(null);
            picker.StartMonth.Should().Be(null);
            picker.ShowWeekNumbers.Should().BeFalse();
            picker.AutoClose.Should().BeFalse();
            picker.FixYear.Should().Be(null);
            picker.FixMonth.Should().Be(null);
            picker.FixDay.Should().Be(null);
            picker.PlaceholderStart.Should().Be(null);
            picker.PlaceholderEnd.Should().Be(null);
            picker.SeparatorIcon.Should().Be(Icons.Material.Filled.ArrowRightAlt);
        }

        [Test]
        public async Task DateRangePickerPlaceHolders()
        {
            var comp = Context.Render<MudDateRangePicker>();
            await comp.SetParametersAndRenderAsync(parameters =>
                parameters
                    .Add(picker => picker.PlaceholderStart, "Start")
                    .Add(picker => picker.PlaceholderEnd, "End")
            );

            comp.Find("input").Attributes["placeholder"].Value.Should().Be("Start");
            comp.FindAll("input").Skip(1).First().Attributes["placeholder"].Value.Should().Be("End");
        }

        [Test]
        public void DateRangePickerInputDefaultAriaLabels()
        {
            var comp = Context.Render<MudDateRangePicker>();
            var inputs = comp.FindAll("input");

            inputs[0].Attributes.GetNamedItem("aria-label")?.Value.Should().Be("Start date");
            inputs[1].Attributes.GetNamedItem("aria-label")?.Value.Should().Be("End date");
        }

        [Test]
        public async Task DateRangePickerSeparatorIcon()
        {
            var newIcon = Icons.Material.Filled.Star;
            var comp = Context.Render<MudDateRangePicker>();
            await comp.SetParametersAndRenderAsync(parameters =>
                parameters
                    .Add(picker => picker.SeparatorIcon, newIcon)
            );
            var markup = comp.Markup;

            // Only check first svg section
            string startText = "<svg", endText = "</svg>";
            var sectionStart = markup.IndexOf(startText);
            var length = markup.IndexOf(endText) - sectionStart + endText.Length;
            var section = markup.Substring(sectionStart, length);

            section.Should().Contain(newIcon);
        }

        [Test]
        public void DateRangePickerOpenButtonDefaultAriaLabel()
        {
            var comp = Context.Render<MudDateRangePicker>();
            var openButton = comp.Find(".mud-input-adornment button");
            openButton.Attributes.GetNamedItem("aria-label")?.Value.Should().Be("Open");
        }

        [Test]
        public void DateRangePicker_Preset_No_Timestamp()
        {
            var comp = Context.Render<DateRangePickerPresetWithoutTimestampTest>();

            comp.Markup.Should().Contain("mud-range-start-selected");
            comp.Markup.Should().Contain("mud-range-end-selected");
        }

        [Test]
        public void DateRangePicker_Preset_Timestamp()
        {
            var comp = Context.Render<DateRangePickerPresetRangeWithTimestampTest>();

            comp.Markup.Should().Contain("mud-range-start-selected");
            comp.Markup.Should().Contain("mud-range-end-selected");
        }

        [Test]
        public void DateRangePickerLabelFor()
        {
            var comp = Context.Render<DateRangePickerValidationTest>();
            var label = comp.Find(".mud-input-label");
            label.Attributes.GetNamedItem("for")?.Value.Should().Be("dateRangeLabelTest");
        }

        [Test]
        public async Task SetPickerValue_CheckDateRange_SetPickerDate_CheckValue()
        {
            var comp = Context.Render<MudDateRangePicker>();
            // select elements needed for the test
            var picker = comp.Instance;
            picker.Text.Should().BeNullOrEmpty();
            picker.DateRange.Should().Be(null);
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Text, RangeUtility.Join(
                    new DateTime(2021, 01, 01).ToShortDateString(),
                    new DateTime(2021, 01, 10).ToShortDateString())));
            picker.DateRange.Start.Should().Be(new DateTime(2021, 01, 01));
            picker.DateRange.End.Should().Be(new DateTime(2021, 01, 10));
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.DateRange, new DateRange(new DateTime(2020, 12, 26), new DateTime(2021, 02, 01))));
            picker.Text.Should().Be(RangeUtility.Join(new DateTime(2020, 12, 26).ToShortDateString(), new DateTime(2021, 02, 01).ToShortDateString()));
        }

        [Test]
        public void RangeConverter_RoundTrip_Ok()
        {
            var d1 = "val1";
            var d2 = "val2";

            var repr = RangeUtility.Join(d1, d2);
            RangeUtility.Split(repr, out var c1, out var c2).Should().BeTrue();

            c1.Should().Be(d1);
            c2.Should().Be(d2);
        }

        [Test]
        public async Task Open_SelectTheSameDateTwice_RangeStartShouldEqualsEnd()
        {
            var comp = await OpenPicker();
            // clicking a day button to select a date
            await comp
                .FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("10")).ClickAsync();
            // clicking a same date then close
            await comp
                .FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("10")).ClickAsync();
            comp.Instance.DateRange.Start.Should().Be(comp.Instance.DateRange.End);
        }

        [Test]
        public async Task OpenPickerWithCustomStartMonth_SetDateRange_CheckValue()
        {
            var start = DateTime.Now.AddMonths(-1);
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.StartMonth, start));
            // clicking a day buttons to select a range and close
            await comp
                .FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("10")).ClickAsync();
            await comp
                .FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("12")).ClickAsync();
            //check result
            comp.Instance.DateRange.Start.Value.Month.Should().Be(start.Month);
            comp.Instance.DateRange.End.Value.Month.Should().Be(start.Month);
        }

        public async Task<IRenderedComponent<SimpleMudMudDateRangePickerTest>> OpenPicker(Action<ComponentParameterCollectionBuilder<SimpleMudMudDateRangePickerTest>> parameterBuilder = null)
        {
            IRenderedComponent<SimpleMudMudDateRangePickerTest> comp;
            if (parameterBuilder is null)
            {
                comp = Context.Render<SimpleMudMudDateRangePickerTest>();
            }
            else
            {
                comp = Context.Render<SimpleMudMudDateRangePickerTest>(parameterBuilder);
            }

            // should not be open
            comp.FindAll("div.mud-picker-open").Count.Should().Be(0);
            // click to to open menu
            await comp.Find("input").ClickAsync();
            // now its open
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(1));
            return comp;
        }

        /// <summary>
        /// Opening a read-only range picker from the keyboard traps focus in its popup, and Escape there closes it (#10568).
        /// </summary>
        [TestCase("Enter", false)]
        [TestCase("NumpadEnter", false)]
        [TestCase(" ", false)]
        [TestCase("ArrowDown", false)]
        [TestCase("ArrowUp", false)]
        [TestCase("ArrowDown", true)]
        public async Task KeyboardOpen_TrapsFocusInPopup(string key, bool altKey)
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDateRangePicker>();

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(comp.Instance.ElementId, new KeyboardEventArgs { Key = key, AltKey = altKey, Type = "keydown" }));
            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open .mud-focus-trap").Count.Should().Be(1));

            await provider.Find(".mud-focus-trap").KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });
            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(0));
        }

        /// <summary>
        /// Tabbing past a closed range picker, or pressing Escape on it, doesn't raise PickerClosed for a popup that never opened.
        /// </summary>
        [TestCase("Escape")]
        [TestCase("Tab")]
        public async Task CloseKeyWhileClosed_DoesNotRaisePickerClosed(string key)
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var closedCount = 0;
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters.Add(x => x.PickerClosed, () => closedCount++));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(comp.Instance.ElementId, new KeyboardEventArgs { Key = key, Type = "keydown" }));

            closedCount.Should().Be(0);
        }

        /// <summary>
        /// An editable range picker keeps Enter, Space and the plain arrow keys for typing and opens with Alt+Down (#10568).
        /// </summary>
        [Test]
        public async Task KeyboardOpen_Editable_OpensOnlyWithAltDown()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters.Add(x => x.Editable, true));

            foreach (var key in new[] { "Enter", "NumpadEnter", " ", "ArrowDown", "ArrowUp" })
            {
                await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(comp.Instance.ElementId, new KeyboardEventArgs { Key = key, Type = "keydown" }));
                provider.FindAll("div.mud-picker-open").Should().BeEmpty($"'{key}' types into an editable picker");
            }

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(comp.Instance.ElementId, new KeyboardEventArgs { Key = "ArrowDown", AltKey = true, Type = "keydown" }));
            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open .mud-focus-trap").Count.Should().Be(1));
        }

        /// <summary>
        /// A disabled or read-only range picker does not open from the keyboard (#10568).
        /// </summary>
        [TestCase(true, false)]
        [TestCase(false, true)]
        public async Task KeyboardOpen_DisabledOrReadOnly_StaysClosed(bool disabled, bool readOnly)
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(x => x.Disabled, disabled)
                .Add(x => x.ReadOnly, readOnly));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(comp.Instance.ElementId, new KeyboardEventArgs { Key = "Enter", Type = "keydown" }));

            provider.FindAll("div.mud-picker-open").Should().BeEmpty();
        }

        /// <summary>
        /// The popup is a modal dialog while the keyboard-opened focus trap holds it, and not when the mouse opened it (#10568).
        /// </summary>
        [Test]
        public async Task KeyboardOpen_PopupIsModalDialog()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters.Add(x => x.Label, "Stay"));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(comp.Instance.ElementId, new KeyboardEventArgs { Key = "Enter", Type = "keydown" }));
            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open .mud-focus-trap").Count.Should().Be(1));

            var popup = provider.Find("div.mud-picker-inline-paper");
            popup.GetAttribute("role").Should().Be("dialog");
            popup.GetAttribute("aria-modal").Should().Be("true");

            await provider.Find(".mud-focus-trap").KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });
            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(0));

            await comp.Find("input").ClickAsync();
            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(1));

            popup = provider.Find("div.mud-picker-inline-paper");
            popup.GetAttribute("role").Should().Be("dialog");
            popup.HasAttribute("aria-modal").Should().BeFalse();
        }

        /// <summary>
        /// Both range inputs are comboboxes for the same dialog, and the start and end labels stay their own (#10568).
        /// </summary>
        [Test]
        public async Task Inputs_ExposeComboboxForPopup()
        {
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters.Add(x => x.Label, "Trip dates"));

            var inputs = comp.FindAll("input");
            inputs.Should().HaveCount(2);
            inputs.Should().AllSatisfy(input =>
            {
                input.GetAttribute("role").Should().Be("combobox");
                input.GetAttribute("aria-haspopup").Should().Be("dialog");
                input.GetAttribute("aria-expanded").Should().Be("false");
            });
            inputs.Select(input => input.GetAttribute("aria-label")).Should().Equal("Start date", "End date");

            await comp.InvokeAsync(comp.Instance.OpenAsync);

            inputs = comp.FindAll("input");
            inputs.Should().AllSatisfy(input => input.GetAttribute("aria-expanded").Should().Be("true"));
            var popupId = inputs[0].GetAttribute("aria-controls");
            inputs[1].GetAttribute("aria-controls").Should().Be(popupId);
            await provider.WaitForAssertionAsync(() => provider.Find($"#{popupId}").GetAttribute("role").Should().Be("dialog"));
        }

        /// <summary>
        /// Opening the range picker with the mouse renders no focus trap, even after a keyboard user opened and closed it (#10568).
        /// </summary>
        [Test]
        public async Task MouseOpen_RendersNoFocusTrap()
        {
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDateRangePicker>();

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(comp.Instance.ElementId, new KeyboardEventArgs { Key = "Enter", Type = "keydown" }));
            await provider.WaitForAssertionAsync(() => provider.FindAll(".mud-focus-trap").Count.Should().Be(1));
            await provider.Find(".mud-focus-trap").KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });
            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(0));

            await comp.Find("input").ClickAsync();

            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(1));
            provider.FindAll(".mud-focus-trap").Should().BeEmpty();
        }

        /// <summary>
        /// Opening from the keyboard marks the range's start day, or today without a range, for the focus trap to focus first, as in the APG date picker dialog.
        /// </summary>
        [TestCase(true, "Friday, January 10, 2025")]
        [TestCase(false, "Wednesday, January 15, 2025")]
        public async Task KeyboardOpen_MarksStartDayOrTodayForFocus(bool withRange, string expectedDay)
        {
            var timeProvider = Context.AddFakeTimeProvider();
            timeProvider.SetUtcNow(new DateTimeOffset(2025, 1, 15, 12, 0, 0, TimeSpan.Zero));
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDateRangePicker>(p => p
                .Add(x => x.Culture, new CultureInfo("en-US"))
                .Add(x => x.DateRange, withRange ? new DateRange(new DateTime(2025, 1, 10), new DateTime(2025, 1, 17)) : null));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(comp.Instance.ElementId, new KeyboardEventArgs { Key = "Enter", Type = "keydown" }));

            await provider.WaitForAssertionAsync(() => provider.FindAll("[data-mud-initial-focus]")
                .Should().ContainSingle().Which.GetAttribute("aria-label").Should().Be(expectedDay));
            Context.JSInterop.VerifyInvoke("mudElementRef.focusInitial");
        }

        /// <summary>
        /// A range without a start day, or with a disabled one, marks today instead, and marks no day when today is disabled too, leaving the focus trap on its first button.
        /// </summary>
        [TestCase(false, false, "Wednesday, January 15, 2025")]
        [TestCase(true, false, "Wednesday, January 15, 2025")]
        [TestCase(true, true, null)]
        public async Task KeyboardOpen_MarksTodayOrNoDayWithoutEnabledStart(bool disabledStart, bool disabledToday, string expectedDay)
        {
            var start = new DateTime(2025, 1, 10);
            var today = new DateTime(2025, 1, 15);
            var timeProvider = Context.AddFakeTimeProvider();
            timeProvider.SetUtcNow(new DateTimeOffset(today.AddHours(12), TimeSpan.Zero));
            var keyInterceptorService = Context.AddKeyInterceptorService();
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDateRangePicker>(p => p
                .Add(x => x.Culture, new CultureInfo("en-US"))
                .Add(x => x.DateRange, new DateRange(disabledStart ? start : null, new DateTime(2025, 1, 17)))
                .Add(x => x.IsDateDisabledFunc, date => date == start || (disabledToday && date == today)));

            await comp.InvokeAsync(() => keyInterceptorService.OnKeyDown(comp.Instance.ElementId, new KeyboardEventArgs { Key = "Enter", Type = "keydown" }));

            await provider.WaitForAssertionAsync(() => provider.FindAll(".mud-focus-trap").Count.Should().Be(1));
            var markedDays = provider.FindAll("[data-mud-initial-focus]").Select(day => day.GetAttribute("aria-label"));
            markedDays.Should().BeEquivalentTo(expectedDay is null ? [] : [expectedDay]);
        }

        /// <summary>
        /// Opening with the mouse marks no day, since focus stays where the user clicked.
        /// </summary>
        [Test]
        public async Task MouseOpen_MarksNoDayForFocus()
        {
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDateRangePicker>(p => p
                .Add(x => x.DateRange, new DateRange(new DateTime(2025, 1, 10), new DateTime(2025, 1, 17))));

            await comp.Find("input").ClickAsync();

            await provider.WaitForAssertionAsync(() => provider.FindAll("div.mud-picker-open").Count.Should().Be(1));
            provider.FindAll("[data-mud-initial-focus]").Should().BeEmpty();
        }

        [Test]
        public async Task Open_CloseByClickingOutsidePicker_CheckClosed()
        {
            var comp = await OpenPicker();
            // clicking outside to close
            await comp.Find("div.mud-overlay").ClickAsync();
            // should not be open any more
            comp.FindAll("div.mud-picker-open").Count.Should().Be(0);
        }

        [Test]
        public async Task Open_CloseBySelectingADateRange_CheckClosed()
        {
            var comp = await OpenPicker();
            // clicking a day buttons to select a range and close
            await comp
                .FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("10")).ClickAsync();
            await comp
                .FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("23")).ClickAsync();
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0), TimeSpan.FromSeconds(5));
            comp.Instance.DateRange.Should().NotBeNull();
        }

        [Test]
        public async Task Open_SelectEndDateLowerThanStart_CheckClosed()
        {
            var comp = await OpenPicker();
            // clicking a day buttons to select a range and close
            await comp.SelectDateAsync("10");
            comp.FindAll("div.mud-picker-open").Count.Should().Be(1);
            await comp.SelectDateAsync("8");
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-picker-open").Count.Should().Be(0), TimeSpan.FromSeconds(5));
            comp.Instance.DateRange.Should().NotBeNull();
            comp.Instance.DateRange.Start.Should().Be(new DateTime(DateTime.Now.Year, DateTime.Now.Month, 8));
            comp.Instance.DateRange.End.Should().Be(new DateTime(DateTime.Now.Year, DateTime.Now.Month, 10));
        }

        [Test]
        public async Task OpenToYear_CheckYearsShown()
        {
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.OpenTo, OpenTo.Year));
            comp.Instance.DateRange.Should().BeNull();
            // should show years
            comp.FindAll("div.mud-picker-year-container").Count.Should().Be(1);
        }

        [Test]
        public async Task OpenToYear_ClickYear_CheckMonthsShown()
        {
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.OpenTo, OpenTo.Year));
            comp.Instance.DateRange.Should().BeNull();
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
            comp.Instance.DateRange.Should().BeNull();
            // should show years
            comp.FindAll("div.mud-picker-year-container").Count.Should().Be(1);
            await comp.FindAll("div.mud-picker-year")[0].ClickAsync();
            comp.FindAll("div.mud-picker-month-container").Count.Should().Be(1);
            // clicking outside to close
            await comp.Find("div.mud-overlay").ClickAsync();
            // should not be open any more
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
            comp.Instance.DateRange.Should().BeNull();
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
        public async Task OpenToMonth_Select3rdMonth_Select2ndDay_CheckDateRange()
        {
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.OpenTo, OpenTo.Month));
            comp.Instance.DateRange.Should().BeNull();
            // should show months
            comp.FindAll("div.mud-picker-month-container").Count.Should().Be(1);
            await comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-month-container > button.mud-picker-month")[2].ClickAsync();
            await comp
                .FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("2")).ClickAsync();
            await comp
                .FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("10")).ClickAsync();
            comp.Instance.DateRange.Start.Should().Be(new DateTime(DateTime.Now.Year, 3, 2));
        }

        public async Task<IRenderedComponent<SimpleMudMudDateRangePickerTest>> OpenTo12thMonth()
        {
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.PickerMonth, new DateTime(DateTime.Now.Year, 12, 01)));
            comp.Instance.PickerMonth.Value.Month.Should().Be(12);
            return comp;
        }

        [Test]
        public async Task Open_ClickCalendarHeader_Click4thMonth_Click23rdDay_CheckDateRange()
        {
            var comp = await OpenPicker();
            var picker = comp.Instance;
            await comp.Find("button.mud-picker-calendar-header-transition").ClickAsync();
            // should show months
            comp.FindAll("div.mud-picker-month-container").Count.Should().Be(1);
            await comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-month-container > button.mud-picker-month")
                [3].ClickAsync();
            await comp
                .FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("10")).ClickAsync();
            await comp
                .FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("12")).ClickAsync();
            comp.Instance.DateRange.End.Should().Be(new DateTime(DateTime.Now.Year, 4, 12));
        }

        [Test]
        public async Task OpenTo12thMonth_NavigateBack_CheckMonth()
        {
            var comp = await OpenTo12thMonth();
            var picker = comp.Instance;
            await comp.Find("div.mud-picker-calendar-header-switch > button:nth-child(1)").ClickAsync();
            picker.PickerMonth.Value.Month.Should().Be(11);
            picker.PickerMonth.Value.Year.Should().Be(DateTime.Now.Year);
        }

        [Test]
        public async Task OpenTo12thMonth_NavigateForward_CheckYear()
        {
            var comp = await OpenTo12thMonth();
            var picker = comp.Instance;
            await comp.Find("div.mud-picker-calendar-header-switch > button:nth-child(3)").ClickAsync();
            picker.PickerMonth.Value.Month.Should().Be(1);
            picker.PickerMonth.Value.Year.Should().Be(DateTime.Now.Year + 1);
        }

        [Test]
        public async Task Open_ClickYear_ClickCurrentYear_Click2ndMonth_Click1_Click3_CheckDateRange()
        {
            var comp = await OpenPicker();
            await comp.Find("div.mud-picker-datepicker-toolbar > button.mud-button-year").ClickAsync();
            comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-year-container").Count.Should().Be(1);
            await comp
                .FindAll("div.mud-picker-calendar-container > div.mud-picker-year-container > div.mud-picker-year").First(x => x.TrimmedText().Contains("2022")).ClickAsync();
            comp.FindAll("div.mud-picker-month-container").Count.Should().Be(1);
            await comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-month-container > button.mud-picker-month")[1].ClickAsync();
            comp.FindAll("div.mud-picker-calendar-container > div.mud-picker-calendar-header").Count.Should().Be(2);
            await comp
                .FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("1")).ClickAsync();
            await comp
                .FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("3")).ClickAsync();
            comp.Instance.DateRange.End.Should().Be(new DateTime(2022, 2, 3));
        }

        [Test]
        public async Task Open_Programmatically_CheckOpen_Close_Programmatically_CheckClosed()
        {
            var comp = Context.Render<SimpleMudMudDateRangePickerTest>();
            comp.FindAll("div.mud-picker-content").Count.Should().Be(0);
            // open programmatically
            await comp.Instance.Open();
            comp.FindAll("div.mud-picker-content").Count.Should().Be(1);
            // closing programmatically
            await comp.Instance.Close();

            comp.FindAll("div.mud-picker-content").Count.Should().Be(0);
        }

        [Test]
        public void SetPickerValue_CheckText()
        {
            var date = DateTime.Now;
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(x => x.DateRange, new DateRange(date, date.AddDays(5))));
            // select elements needed for the test
            var picker = comp.Instance;

            var textStart = date.ToShortDateString();
            var textEnd = date.AddDays(5).ToShortDateString();

            picker.Text.Should().Be(RangeUtility.Join(textStart, textEnd));
            var inputs = comp.FindAll("input");
            ((IHtmlInputElement)inputs[0]).Value.Should().Be(textStart);
            ((IHtmlInputElement)inputs[1]).Value.Should().Be(textEnd);
        }

        [Test]
        public async Task SetPickerToday_CheckSelected()
        {
            var today = DateTime.Now.Date;
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.DateRange, new DateRange(today, today)));
            comp.FindAll("button.mud-selected").Count.Should().Be(1);
        }

        [Test]
        public async Task IsDateDisabledFunc_DisablesCalendarDateButtons()
        {
            Func<DateTime, bool> isDisabledFunc = date => true;
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.IsDateDisabledFunc, isDisabledFunc));

            comp.Instance.IsDateDisabledFunc.Should().Be(isDisabledFunc);
            comp.FindAll("button.mud-picker-calendar-day").Select(button => ((IHtmlButtonElement)button).IsDisabled)
                .Should().OnlyContain(disabled => disabled);
        }

        [Test]
        public async Task IsDateDisabledFunc_SettingRangeToIncludeADisabledDateYieldsNull()
        {
            var today = DateTime.Today;
            var yesterday = DateTime.Today.Subtract(TimeSpan.FromDays(1));
            var twoDaysAgo = DateTime.Today.Subtract(TimeSpan.FromDays(2));
            var wasEventCallbackCalled = false;

            Func<DateTime, bool> isDisabledFunc = date => date == yesterday;
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(x => x.IsDateDisabledFunc, isDisabledFunc)
                .Add(x => x.DateRangeChanged, (DateRange _) => wasEventCallbackCalled = true));

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(picker => picker.DateRange, new DateRange(twoDaysAgo, today)));

            comp.Instance.DateRange.Should().BeNull();
            wasEventCallbackCalled.Should().BeFalse();
        }

        [Test]
        public async Task IsDateDisabledFunc_SettingRangeToExcludeADisabledDateYieldsTheRange()
        {
            var today = DateTime.Today;
            var yesterday = DateTime.Today.Subtract(TimeSpan.FromDays(1));
            var twoDaysAgo = DateTime.Today.Subtract(TimeSpan.FromDays(2));
            var wasEventCallbackCalled = false;

            Func<DateTime, bool> isDisabledFunc = date => date == twoDaysAgo;
            var range = new DateRange(yesterday, today);
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(x => x.IsDateDisabledFunc, isDisabledFunc)
                .Add(x => x.DateRangeChanged, (DateRange _) => wasEventCallbackCalled = true));

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(picker => picker.DateRange, range));

            comp.Instance.DateRange.Should().Be(range);
            wasEventCallbackCalled.Should().BeFalse();
        }

        [Test]
        public async Task IsDateDisabledFunc_NoDisabledDatesByDefault()
        {
            var comp = await OpenPicker();
            comp.FindAll("button.mud-picker-calendar-day").Select(button => ((IHtmlButtonElement)button).IsDisabled)
                .Should().OnlyContain(disabled => disabled == false);
        }

        [Test]
        public async Task AdditionalDateClassesFunc_ClassIsAdded()
        {
            Func<DateTime, string> additionalDateClassesFunc = date => "__addedtestclass__";

            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.AdditionalDateClassesFunc, additionalDateClassesFunc));

            var daysCount = comp.FindAll("button.mud-picker-calendar-day")
                                .Select(button => (IHtmlButtonElement)button)
                                .Count();

            comp.FindAll("button.mud-day")
                .Where(button => ((IHtmlButtonElement)button).ClassName.Contains("__addedtestclass__"))
                .Should().HaveCount(daysCount);
        }

        [Test]
        public async Task SetRangeTextFunc_NullInputNoError()
        {
            var comp = Context.Render<MudDateRangePicker>(parameters =>
                parameters.Add(p => p.DateRange,
                    new DateRange(new DateTime(2020, 12, 26), null)));
            await comp.Find("input").ChangeAsync("");
            comp.Instance.DateRange.Should().BeNull();
        }

        [Test]
        public async Task SetRangeTextFunc_NullRangeTextNoError()
        {
            var dateTime = new DateTime(2020, 12, 26);
            var comp = Context.Render<MudDateRangePicker>(parameters =>
                parameters.Add(p => p.DateRange, null)
                    .Add(p => p.Culture, CultureInfo.CurrentCulture));
            await comp.Find("input").ChangeAsync(dateTime.ToString(CultureInfo.CurrentCulture.DateTimeFormat.ShortDatePattern));
            comp.Instance.DateRange.Start.Should().Be(dateTime);

        }

        [Test]
        public async Task SetDateRange_NoChangedIfSameValues()
        {
            var dr1 = new DateRange(new DateTime(2021, 10, 08), new DateTime(2021, 10, 09));
            var dr2 = new DateRange(new DateTime(2021, 10, 08), new DateTime(2021, 10, 09));

            var wasEventCallbackCalled = false;

            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(x => x.DateRange, dr1)
                .Add(x => x.DateRangeChanged, (DateRange _) => wasEventCallbackCalled = true));

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.DateRange, dr2));

            comp.Instance.DateRange.Should().Be(dr2);
            wasEventCallbackCalled.Should().BeFalse();
        }

        /// <summary>
        /// A parent assigning DateRange shows the new range without raising DateRangeChanged (#10834).
        /// </summary>
        [Test]
        public async Task DateRangeChanged_NotRaised_WhenParentSetsDateRange()
        {
            var changedCount = 0;
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(x => x.Culture, CultureInfo.InvariantCulture)
                .Add(x => x.DateRangeChanged, (DateRange _) => changedCount++)
                .Add(x => x.DateRange, new DateRange(new DateTime(2020, 10, 26), new DateTime(2020, 10, 29))));

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.DateRange, new DateRange(new DateTime(2021, 3, 1), new DateTime(2021, 3, 5))));

            comp.FindAll("input").Select(x => x.GetAttribute("value")).Should().Equal("03/01/2021", "03/05/2021");
            changedCount.Should().Be(0);
        }

        // new DateRange() chains to new DateRange(null, null), so both produce an all-null range.
        [Test]
        public async Task InitializeDateRange_AllNull_StartAndEndAreNull()
        {
            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.DateRange, new DateRange()));

            comp.Instance.DateRange.Should().NotBeNull();
            comp.Instance.DateRange.Start.Should().BeNull();
            comp.Instance.DateRange.End.Should().BeNull();
        }

        [Test]
        public async Task InitializeDateRange_WithMinValue_ShouldTreatAsNull()
        {
            var range = new DateRange(DateTime.MinValue, DateTime.MinValue);

            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.DateRange, range));

            await comp.WaitForAssertionAsync(() =>
            {
                var picker = comp.FindComponent<MudDateRangePicker>();

                picker.Instance.DateRange.Should().NotBeNull();
                picker.Instance.DateRange.Start.Should().BeNull();
                picker.Instance.DateRange.End.Should().BeNull();
            });
        }

        [Test]
        public async Task InitializeDateRange_WithMinValueStartOnly_ShouldNormalizeStart()
        {
            var range = new DateRange(DateTime.MinValue, DateTime.Today);

            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.DateRange, range));

            await comp.WaitForAssertionAsync(() =>
            {
                var picker = comp.FindComponent<MudDateRangePicker>();

                picker.Instance.DateRange.Should().NotBeNull();
                picker.Instance.DateRange.Start.Should().BeNull();
                picker.Instance.DateRange.End.Should().Be(DateTime.Today);
            });
        }

        [Test]
        public async Task InitializeDateRange_WithMinValueEndOnly_ShouldNormalizeEnd()
        {
            var range = new DateRange(DateTime.Today, DateTime.MinValue);

            var comp = await OpenPicker(parameters => parameters
                .Add(x => x.DateRange, range));

            await comp.WaitForAssertionAsync(() =>
            {
                var picker = comp.FindComponent<MudDateRangePicker>();

                picker.Instance.DateRange.Should().NotBeNull();
                picker.Instance.DateRange.Start.Should().Be(DateTime.Today);
                picker.Instance.DateRange.End.Should().BeNull();
            });
        }

        [Test]
        public async Task DateRangePicker_RequiredValidation()
        {
            // define some "constant" values
            var errorMessage = "A valid date has to be picked";
            var startDate = DateTime.Now.Date;
            var endDate = DateTime.Now.Date.AddDays(2);

            // create the component
            var dateRangePickerComponent = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(x => x.Required, true)
                .Add(x => x.RequiredError, errorMessage));

            // select the instance to work with
            var dateRangePickerInstance = dateRangePickerComponent.Instance;

            // assert default's
            dateRangePickerInstance.Text.Should().BeNullOrEmpty();
            dateRangePickerInstance.DateRange.Should().Be(null);

            // validated the picker
            await dateRangePickerComponent.InvokeAsync(() => dateRangePickerInstance.ValidateAsync());
            dateRangePickerInstance.GetState(x => x.Error).Should().BeTrue("Value is required and should be handled as invalid");
            dateRangePickerComponent.Markup.Should().Contain(errorMessage);
            dateRangePickerInstance.GetState(x => x.ErrorText).Should().Be(errorMessage);

            // set a value
            await dateRangePickerComponent.SetParametersAndRenderAsync(parameters => parameters
                .Add(x => x.Text, RangeUtility.Join(
                    startDate.ToShortDateString(),
                    endDate.ToShortDateString())));

            // assert new values have been applied
            dateRangePickerInstance.DateRange.Start.Should().Be(startDate);
            dateRangePickerInstance.DateRange.End.Should().Be(endDate);
            dateRangePickerInstance.GetState(x => x.Error).Should().BeFalse("Value has been set and should be handled as valid");
            dateRangePickerComponent.Markup.Should().NotContain(errorMessage);
            dateRangePickerInstance.GetState(x => x.ErrorText).Should().BeNull();

            // reset value
            await dateRangePickerComponent.InvokeAsync(() => dateRangePickerInstance.ClearAsync());

            // assert values have been nulled
            dateRangePickerInstance.Text.Should().BeNullOrEmpty();
            dateRangePickerInstance.DateRange.Should().Be(null);
            dateRangePickerInstance.GetState(x => x.Error).Should().BeTrue("Value has been cleared and should be handled as invalid");
            dateRangePickerComponent.Markup.Should().Contain(errorMessage);
            dateRangePickerInstance.GetState(x => x.ErrorText).Should().Be(errorMessage);
        }

        /// <summary>
        /// Clearing either date preserves the partial range and fails form validation only when both dates are required.
        /// </summary>
        [TestCase(0, true)]
        [TestCase(1, true)]
        [TestCase(0, false)]
        [TestCase(1, false)]
        public async Task DateRangePicker_RequiredValidation_WhenOneDateIsCleared(int input, bool required)
        {
            var start = new DateTime(2026, 1, 10);
            var end = new DateTime(2026, 1, 14);
            var changes = new List<DateRange>();
            var form = Context.Render<MudForm>(parameters => parameters
                .Add(p => p.ValidationDelay, 0)
                .AddChildContent<MudDateRangePicker>(picker => picker
                    .Add(p => p.Editable, true)
                    .Add(p => p.Culture, CultureInfo.InvariantCulture)
                    .Add(p => p.Required, required)
                    .Add(p => p.DateRange, new DateRange(start, end))
                    .Add(p => p.DateRangeChanged, changes.Add)));

            await form.FindAll("input")[input].ChangeAsync(string.Empty);
            await form.InvokeAsync(form.Instance.ValidateAsync);

            var remaining = input == 0 ? end : start;
            var remainingText = remaining.ToString("d", CultureInfo.InvariantCulture);
            var partial = input == 0 ? new DateRange(null, end) : new DateRange(start, null);
            changes.Should().ContainSingle().Which.Should().Be(partial);
            form.FindAll("input")[1 - input].GetAttribute("value").Should().Be(remainingText);
            form.Instance.IsValid.Should().Be(!required);
            form.Instance.Errors.Should().HaveCount(required ? 1 : 0);

            await form.FindAll("input")[input].ChangeAsync(remainingText);
            await form.InvokeAsync(form.Instance.ValidateAsync);

            changes.Should().HaveCount(2);
            changes[1].Should().Be(new DateRange(remaining, remaining));
            form.Instance.IsValid.Should().BeTrue();
            form.Instance.Errors.Should().BeEmpty();
        }

        [Test]
        public async Task CheckAutoCloseDateRangePicker_DoNotCloseWhenValueIsOff()
        {
            // Define a date range for comparison
            var initialDateRange = new DateRange(
               new DateTime(DateTime.Now.Year, DateTime.Now.Month, 01),
                new DateTime(DateTime.Now.Year, DateTime.Now.Month, 02));

            // Get access to the date range picker of the instance
            var comp = Context.Render<AutoCloseDateRangePickerTest>(parameters => parameters
                .Add(x => x.DateRange, initialDateRange));

            // Open the date range picker
            await comp.Find("input").ClickAsync();

            // Clicking day buttons to select a date range
            await comp
                .FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("10")).ClickAsync();
            await comp
                .FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("11")).ClickAsync();

            // Check that the date range should remain the same because autoclose is false even when actions are defined
            comp.Instance.DateRange.Should().Be(initialDateRange);
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-popover").Count.Should().Be(1));
        }

        [Test]
        public async Task CheckAutoCloseDateRangePicker_CloseWhenValueIsOn()
        {
            // Define a date range for comparison
            var initialDateRange = new DateRange(
                new DateTime(DateTime.Now.Year, DateTime.Now.Month, 01),
                  new DateTime(DateTime.Now.Year, DateTime.Now.Month, 02));

            // Get access to the date range picker of the instance
            var comp = Context.Render<AutoCloseDateRangePickerTest>(parameters => parameters
                .Add(x => x.DateRange, initialDateRange)
                .Add(x => x.AutoClose, true));

            // Open the date range picker
            await comp.Find("input").ClickAsync();
            // verify open
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-popover-open").Count.Should().Be(1));

            // Clicking day buttons to select a date range
            await comp
                .FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("10")).ClickAsync();
            await comp
                .FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("11")).ClickAsync();

            // Check that the date range is changed because autoclose is true even when actions are defined
            comp.Instance.DateRange.Should().NotBe(initialDateRange);
            comp.Instance.DateRange.Should().Be(new DateRange(
                new DateTime(DateTime.Now.Year, DateTime.Now.Month, 10),
                  new DateTime(DateTime.Now.Year, DateTime.Now.Month, 11)));
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-popover-open").Count.Should().Be(0));
        }

        /// <summary>
        /// Starting on the last supported month renders that month alone instead of throwing for the month after it.
        /// </summary>
        [Test]
        public void StartAtLastSupportedMonth_RendersWithoutNextMonth()
        {
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.StartMonth, new DateTime(9999, 12, 1)));

            comp.FindAll("button.mud-button-month").Select(header => header.TextContent.Trim()).Should().Equal("9999 December");
        }

        /// <summary>
        /// Selecting a range that ends on the last supported day commits it instead of throwing.
        /// </summary>
        [Test]
        public async Task SelectRangeEndingOnLastSupportedDay_SetsDateRange()
        {
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.StartMonth, new DateTime(9999, 12, 1)));

            await comp.FindAll("button.mud-picker-calendar-day:not(.mud-hidden)").First(day => day.TextContent.Trim() == "1").ClickAsync();
            await comp.FindAll("button.mud-picker-calendar-day:not(.mud-hidden)").First(day => day.TextContent.Trim() == "31").ClickAsync();

            comp.Instance.DateRange.Should().Be(new DateRange(new DateTime(9999, 12, 1), new DateTime(9999, 12, 31)));
        }

        [Test]
        public async Task CurrentDate_ShouldBeMarked()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            timeProvider.SetUtcNow(new DateTime(2003, 4, 4, 0, 0, 0, DateTimeKind.Utc));
            var currentDate = timeProvider.GetLocalNow().Date;
            var comp = Context.Render<DateRangePickerImpl>(parameters => parameters
                .Add(x => x.PickerVariant, PickerVariant.Static));
            var currentDay = currentDate.Day.ToString(CultureInfo.InvariantCulture);

            // Check that only one date is marked
            comp.FindAll("button.mud-current").Count.Should().Be(1);
            comp.Find("button.mud-current").TrimmedText().Should().Be(currentDay);

            await comp.InvokeAsync(() => comp.Instance.ClickDayAsync(currentDate));
            await comp.InvokeAsync(() => comp.Instance.ClickDayAsync(currentDate));

            comp.Instance.DateRange.Should().Be(new DateRange(currentDate, currentDate));
        }

        [Test]
        [SetCulture("en-US")]
        public async Task DateRangePicker_CustomTimeProvider()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            timeProvider.SetUtcNow(new DateTime(2003, 4, 4, 0, 0, 0, DateTimeKind.Utc));

            var comp = await OpenPicker();

            comp.FindAll("button.mud-current").Count.Should().Be(1);
            comp.Find("button.mud-current").TrimmedText().Should().Be("4");
            comp.Find(".mud-button-month").TrimmedText().Should().Contain("April");
            comp.Find(".mud-button-year").TrimmedText().Should().Be("2003");
        }

        [Test]
        public async Task SingleDayRange_Should_Render_Selected()
        {
            var today = DateTime.Today;
            var initialRange = new DateRange(new DateTime(today.Year, today.Month, 01), new DateTime(today.Year, today.Month, 05));

            var comp = Context.Render<AutoCloseDateRangePickerTest>(parameters => parameters
                .Add(x => x.DateRange, initialRange));

            await comp.Find("input").ClickAsync();

            //Select same date as start and end
            await comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("10")).ClickAsync(new MouseEventArgs());
            await comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("10")).ClickAsync(new MouseEventArgs());

            // Check that the date range should remain the same because autoclose is false
            comp.Instance.DateRange.Should().Be(initialRange);
            await comp.WaitForAssertionAsync(() => comp.FindAll("div.mud-popover").Count.Should().Be(1));

            //mud-selected should be applied instead of mud-range-start-selected and mud-range-end-selected
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("10"))
                .ToMarkup().Should().Contain("mud-selected")
                .And.NotContain("mud-range-start-selected")
                .And.NotContain("mud-range-end-selected");
        }

        [Test]
        public async Task DateRangePicker_Should_Clear()
        {
            var comp = Context.Render<MudDateRangePicker>();
            // select elements needed for the test
            var picker = comp.Instance;
            picker.Text.Should().Be(null);
            picker.DateRange.Should().Be(null);
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.Clearable, true)
                .Add(p => p.DateRange, new DateRange(new DateTime(2020, 10, 26), new DateTime(2020, 10, 29))));
            picker.DateRange.Should().Be(new DateRange(new DateTime(2020, 10, 26), new DateTime(2020, 10, 29)));

            await comp.Find("button").ClickAsync(); //clear the input

            picker.DateRange.Should().BeNull();
        }

        /// <summary>
        /// Backspace clears a closed, non-editable Clearable range picker without raising PickerClosed for a calendar that never opened (#10568).
        /// </summary>
        [Test]
        public async Task DateRangePicker_BackspaceKey_ClearsClosedClearablePicker()
        {
            var keys = Context.AddKeyInterceptorService();
            var rangeChanges = new List<DateRange>();
            var closedCount = 0;
            var comp = Context.Render<MudDateRangePicker>(p => p
                .Add(x => x.Clearable, true)
                .Add(x => x.DateRange, new DateRange(new DateTime(2020, 10, 26), new DateTime(2020, 10, 29)))
                .Add(x => x.DateRangeChanged, range => rangeChanges.Add(range))
                .Add(x => x.PickerClosed, () => closedCount++));

            await comp.InvokeAsync(() => keys.OnKeyDown(comp.Instance.ElementId, new KeyboardEventArgs { Key = "Backspace", Type = "keydown" }));

            comp.Instance.DateRange.Should().BeNull();
            rangeChanges.Should().ContainSingle().Which.Should().BeNull();
            comp.FindAll("input").Should().AllSatisfy(input => input.GetAttribute("value").Should().BeNullOrEmpty());
            closedCount.Should().Be(0);
        }

        /// <summary>
        /// Two edits that overlap inside a yielding TextChanged handler still leave Text and DateRange describing the same edit.
        /// </summary>
        [Test]
        [CancelAfter(20000)]
        public async Task DateRangePicker_OverlappingEdits_ShouldKeepTextAndDateRangeInStep()
        {
            var start = new DateTime(2020, 10, 26);
            var comp = await RenderGatedRangePicker(gateTextChanged: true, out var gate, out var arm);
            var picker = comp.Instance;
            await comp.FindAll("input")[0].ChangeAsync(start.ToShortDateString());

            // Hold the first end-date edit inside its callback, then let a second one overtake it.
            arm();
            await comp.FindAll("input")[1].ChangeAsync(new DateTime(2020, 10, 29).ToShortDateString());
            await comp.FindAll("input")[1].ChangeAsync(new DateTime(2020, 10, 30).ToShortDateString());
            gate.SetResult();

            await comp.WaitForAssertionAsync(() => picker.DateRange.Should().Be(new DateRange(start, new DateTime(2020, 10, 30))));
            picker.Text.Should().Be(RangeUtility.Join(start.ToShortDateString(), new DateTime(2020, 10, 30).ToShortDateString()));
        }

        /// <summary>
        /// An edit superseded while its DateRangeChanged handler yields does not write its stale text over the newer edit.
        /// </summary>
        [Test]
        [CancelAfter(20000)]
        public async Task DateRangePicker_SupersededEdit_ShouldNotOverwriteNewerText()
        {
            var start = new DateTime(2020, 10, 26);
            var comp = await RenderGatedRangePicker(gateTextChanged: false, out var gate, out var arm);
            var picker = comp.Instance;
            await comp.FindAll("input")[0].ChangeAsync(start.ToShortDateString());

            arm();
            await comp.FindAll("input")[1].ChangeAsync(new DateTime(2020, 10, 29).ToShortDateString());
            await comp.FindAll("input")[1].ChangeAsync(new DateTime(2020, 10, 30).ToShortDateString());
            gate.SetResult();

            await comp.WaitForAssertionAsync(() => picker.DateRange.Should().Be(new DateRange(start, new DateTime(2020, 10, 30))));
            picker.Text.Should().Be(RangeUtility.Join(start.ToShortDateString(), new DateTime(2020, 10, 30).ToShortDateString()));
        }

        /// <summary>
        /// Renders an editable range picker whose TextChanged or DateRangeChanged handler blocks on a gate the first time it is armed.
        /// </summary>
        /// <param name="gateTextChanged">When <c>true</c> the gate sits on TextChanged; otherwise it sits on DateRangeChanged.</param>
        /// <param name="gate">Receives the gate to release once both edits have been dispatched.</param>
        /// <param name="arm">Receives the action that arms the gate for the next callback only.</param>
        private Task<IRenderedComponent<MudDateRangePicker>> RenderGatedRangePicker(bool gateTextChanged, out TaskCompletionSource gate, out Action arm)
        {
            var source = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var armed = false;
            gate = source;
            arm = () => armed = true;

            async Task WaitIfArmedAsync()
            {
                if (armed)
                {
                    armed = false;
                    await source.Task;
                }
            }

            var comp = Context.Render<MudDateRangePicker>(parameters =>
            {
                parameters.Add(p => p.Editable, true);
                if (gateTextChanged)
                {
                    parameters.Add(p => p.TextChanged, async (string _) => await WaitIfArmedAsync());
                }
                else
                {
                    parameters.Add(p => p.DateRangeChanged, async (DateRange _) => await WaitIfArmedAsync());
                }
            });

            return Task.FromResult(comp);
        }

        /// <summary>
        /// The clear button clears Text along with DateRange and both visible inputs, and tells a bound consumer.
        /// </summary>
        [Test]
        public async Task DateRangePicker_ClearButton_ShouldClearText()
        {
            var textChanges = new List<string>();
            var comp = Context.Render<MudDateRangePicker>();
            var picker = comp.Instance;
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.Clearable, true)
                .Add(p => p.TextChanged, text => textChanges.Add(text))
                .Add(p => p.DateRange, new DateRange(new DateTime(2020, 10, 26), new DateTime(2020, 10, 29))));

            var rangeText = RangeUtility.Join(new DateTime(2020, 10, 26).ToShortDateString(), new DateTime(2020, 10, 29).ToShortDateString());
            picker.Text.Should().Be(rangeText);
            textChanges.Should().Equal(rangeText);

            await comp.Find(".mud-input-clear-button").ClickAsync();

            picker.DateRange.Should().BeNull();
            comp.FindAll("input").Should().AllSatisfy(input => input.GetAttribute("value").Should().BeNullOrEmpty());
            picker.Text.Should().BeNull();
            textChanges.Should().Equal(rangeText, null);
        }

        /// <summary>
        /// Calling ClearAsync directly clears Text as well as DateRange, unlike the clear button.
        /// </summary>
        [Test]
        public async Task DateRangePicker_ClearAsync_ShouldClearTextAndDateRange()
        {
            var comp = Context.Render<MudDateRangePicker>();
            var picker = comp.Instance;
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.DateRange, new DateRange(new DateTime(2020, 10, 26), new DateTime(2020, 10, 29))));
            picker.Text.Should().NotBeNull();

            await comp.InvokeAsync(() => picker.ClearAsync());

            picker.DateRange.Should().BeNull();
            picker.Text.Should().BeNull();
        }

        /// <summary>
        /// Clearing from code outside a render batch reaches the bound DateRange when the parent also handles TextChanged: https://github.com/MudBlazor/MudBlazor/issues/14423.
        /// </summary>
        [Test]
        public async Task ClearAsync_ClearsBoundDateRange_WhenParentHandlesTextChanged()
        {
            var comp = Context.Render<DateRangePickerTextChangedTest>();
            var picker = comp.FindComponent<MudDateRangePicker>();
            var input = comp.Instance.Inputs[0];
            input.HasText.Should().BeTrue();

            // Outside a render batch, as after an await in a parent's handler, the parent's TextChanged re-render runs at once.
            // It runs before DateRangeChanged has updated the DateRange it hands back.
            await comp.InvokeAsync(() => picker.Instance.ClearAsync());

            input.DateRange.Should().BeNull();
            input.HasText.Should().BeFalse();
            picker.Instance.Text.Should().BeNull();
        }

        /// <summary>
        /// ResetAsync clears the range and moves the calendar off the cleared range's month back to the current month (#9692).
        /// </summary>
        [Test]
        public async Task DateRangePicker_ResetAsync_ShouldReturnPickerMonthToCurrentMonth()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            timeProvider.SetUtcNow(new DateTime(2024, 8, 22, 12, 0, 0, DateTimeKind.Utc));
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.DateRange, new DateRange(new DateTime(2021, 3, 10), new DateTime(2021, 3, 15))));
            var picker = comp.Instance;
            picker.PickerMonth.Should().Be(new DateTime(2021, 3, 1));

            await comp.InvokeAsync(() => picker.ResetAsync());

            picker.DateRange.Should().BeNull();
            picker.PickerMonth.Should().Be(new DateTime(2024, 8, 1));
        }

        /// <summary>
        /// ResetAsync returns the calendar to StartMonth when one is set, not to the month the user navigated to.
        /// </summary>
        [Test]
        public async Task DateRangePicker_ResetAsync_ShouldReturnPickerMonthToStartMonth()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            timeProvider.SetUtcNow(new DateTime(2024, 8, 22, 12, 0, 0, DateTimeKind.Utc));
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.StartMonth, new DateTime(2023, 5, 1)));
            var picker = comp.Instance;
            picker.PickerMonth.Should().Be(new DateTime(2023, 5, 1));

            await comp.FindAll("button.mud-picker-nav-button-next")[0].ClickAsync();
            picker.PickerMonth.Should().Be(new DateTime(2023, 6, 1));

            await comp.InvokeAsync(() => picker.ResetAsync());

            picker.PickerMonth.Should().Be(new DateTime(2023, 5, 1));
            comp.FindAll("button.mud-button-month")[0].TrimmedText().Should().Be("2023 May");
        }

        /// <summary>
        /// ResetAsync on a static picker clears a bound DateRange and the touched state, even though clearing the range on its own marks the picker as touched.
        /// </summary>
        [Test]
        public async Task DateRangePicker_ResetAsync_Static_ShouldClearBoundDateRangeAndTouched()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            timeProvider.SetUtcNow(new DateTime(2024, 8, 22, 12, 0, 0, DateTimeKind.Utc));
            DateRange boundRange = null;
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Bind(p => p.DateRange, boundRange, range => boundRange = range));
            var picker = comp.Instance;

            await comp.SelectDateAsync("10");
            await comp.SelectDateAsync("12");
            boundRange.Should().Be(new DateRange(new DateTime(2024, 8, 10), new DateTime(2024, 8, 12)));
            picker.Touched.Should().BeTrue();

            await comp.InvokeAsync(() => picker.ResetAsync());

            boundRange.Should().BeNull();
            picker.DateRange.Should().BeNull();
            picker.Touched.Should().BeFalse();
        }

        /// <summary>
        /// Typing a range into the inputs updates Text as well as DateRange, even though the range input binds its Value rather than its Text.
        /// </summary>
        [Test]
        public async Task DateRangePicker_TypedRange_ShouldUpdateText()
        {
            var start = new DateTime(2020, 10, 26);
            var end = new DateTime(2020, 10, 29);
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters.Add(p => p.Editable, true));
            var picker = comp.Instance;

            await comp.FindAll("input")[0].ChangeAsync(start.ToShortDateString());
            await comp.FindAll("input")[1].ChangeAsync(end.ToShortDateString());

            picker.DateRange.Should().Be(new DateRange(start, end));
            picker.Text.Should().Be(RangeUtility.Join(start.ToShortDateString(), end.ToShortDateString()));
        }

        /// <summary>
        /// Opening an editable range picker must not read its text, which holds both dates, as a single date.
        /// That recorded a conversion error, so a form holding a valid range failed validation once the picker had been opened.
        /// </summary>
        [Test]
        public async Task DateRangePicker_Editable_OpenAndClose_ShouldKeepValidRangeValid()
        {
            var range = new DateRange(new DateTime(2020, 10, 20), new DateTime(2020, 10, 27));
            var comp = Context.Render<MudForm>(parameters => parameters
                .AddChildContent<MudDateRangePicker>(pickerParameters => pickerParameters
                    .Add(p => p.Editable, true)
                    .Add(p => p.Required, true)
                    .Add(p => p.DateRange, range)));
            var form = comp.Instance;
            var picker = comp.FindComponent<MudDateRangePicker>().Instance;

            await comp.InvokeAsync(picker.OpenAsync);

            picker.ConversionError.Should().BeFalse();
            picker.Touched.Should().BeFalse("opening the picker is not an edit");

            await comp.InvokeAsync(() => picker.CloseAsync());
            await comp.InvokeAsync(form.ValidateAsync);

            picker.ConversionError.Should().BeFalse();
            picker.DateRange.Should().Be(range);
            form.IsValid.Should().BeTrue();
            form.Errors.Should().BeEmpty();
        }

        /// <summary>
        /// A start date that fails to convert must not take the end date with it, because the null range echoes back through a two-way binding while the user is still editing.
        /// </summary>
        [Test]
        public async Task DateRangePicker_ShouldKeepTheOtherHalf_WhenOneInputFailsToConvert()
        {
            var start = new DateTime(2020, 10, 26);
            var end = new DateTime(2020, 10, 30);
            DateRange bound = null;
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Bind(x => x.DateRange, bound, value => bound = value));
            var picker = comp.Instance;

            await comp.FindAll("input")[0].ChangeAsync(start.ToShortDateString());
            await comp.FindAll("input")[1].ChangeAsync(end.ToShortDateString());
            picker.DateRange.Should().Be(new DateRange(start, end));

            await comp.FindAll("input")[0].ChangeAsync("INVALID");
            picker.DateRange.Should().BeNull("the range no longer converts");

            // The two-way binding hands that null straight back while the user is still in the field.
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.DateRange, null));

            ((IHtmlInputElement)comp.FindAll("input")[0]).Value.Should().Be("INVALID", "the text the user typed must stay put");
            ((IHtmlInputElement)comp.FindAll("input")[1]).Value.Should().Be(end.ToShortDateString(), "the end date still converts and was not edited");

            await comp.FindAll("input")[0].ChangeAsync(start.ToShortDateString());
            picker.DateRange.Should().Be(new DateRange(start, end));
        }

        /// <summary>
        /// Text that fails to convert in either half reports the converter's error, as <see cref="MudDatePicker"/> does (#14126).
        /// </summary>
        [TestCase(0)]
        [TestCase(1)]
        public async Task DateRangePicker_InvalidText_ShowsConversionError(int invalidInput)
        {
            var start = new DateTime(2020, 10, 26);
            var end = new DateTime(2020, 10, 30);
            DateRange bound = null;
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.Editable, true)
                .Bind(x => x.DateRange, bound, value => bound = value));
            var picker = comp.Instance;

            await comp.FindAll("input")[0].ChangeAsync(start.ToString("d", CultureInfo.InvariantCulture));
            await comp.FindAll("input")[1].ChangeAsync(end.ToString("d", CultureInfo.InvariantCulture));
            await comp.FindAll("input")[invalidInput].ChangeAsync("22/22/1996");

            picker.DateRange.Should().BeNull();
            picker.ConversionError.Should().BeTrue();
            picker.GetState(x => x.Error).Should().BeTrue();
            comp.Markup.Should().Contain(picker.ConversionErrorMessage);

            // The two-way binding hands the null range back while the user is still in the field, which must not clear the error.
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.DateRange, null));
            picker.ConversionError.Should().BeTrue();

            var valid = invalidInput == 0 ? start : end;
            await comp.FindAll("input")[invalidInput].ChangeAsync(valid.ToString("d", CultureInfo.InvariantCulture));

            picker.DateRange.Should().Be(new DateRange(start, end));
            picker.ConversionError.Should().BeFalse();
            picker.GetState(x => x.Error).Should().BeFalse();
        }

        /// <summary>
        /// Text that fails to convert in the start input shows the error even when it is the first edit and the end input is empty (#14126).
        /// </summary>
        [Test]
        public async Task DateRangePicker_InvalidStartText_WithEmptyEnd_ShowsConversionError()
        {
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.Editable, true));
            var picker = comp.Instance;

            await comp.FindAll("input")[0].ChangeAsync("22/22/1996");

            picker.DateRange.Should().BeNull();
            picker.ConversionError.Should().BeTrue();
            picker.GetState(x => x.Error).Should().BeTrue();
            comp.Markup.Should().Contain(picker.ConversionErrorMessage);
        }

        /// <summary>
        /// Emptying the input that held text which failed to convert clears the conversion error, as <see cref="MudDatePicker"/> does (#14126).
        /// </summary>
        [Test]
        public async Task DateRangePicker_InvalidText_EmptyingBothInputs_ClearsConversionError()
        {
            var comp = Context.Render<MudForm>(parameters => parameters
                .AddChildContent<MudDateRangePicker>(pickerParameters => pickerParameters
                    .Add(p => p.Culture, CultureInfo.InvariantCulture)
                    .Add(p => p.Editable, true)));
            var form = comp.Instance;
            var picker = comp.FindComponent<MudDateRangePicker>().Instance;

            await comp.FindAll("input")[0].ChangeAsync("22/22/1996");
            picker.ConversionError.Should().BeTrue();

            await comp.FindAll("input")[0].ChangeAsync("");
            await comp.InvokeAsync(form.ValidateAsync);

            picker.ConversionError.Should().BeFalse();
            picker.GetState(x => x.Error).Should().BeFalse();
            form.IsValid.Should().BeTrue();
        }

        /// <summary>
        /// A form holding a range picker with text that fails to convert is invalid until the text converts (#14126).
        /// </summary>
        [Test]
        public async Task DateRangePicker_InvalidText_MakesFormInvalid()
        {
            var comp = Context.Render<MudForm>(parameters => parameters
                .AddChildContent<MudDateRangePicker>(pickerParameters => pickerParameters
                    .Add(p => p.Culture, CultureInfo.InvariantCulture)
                    .Add(p => p.Editable, true)));
            var form = comp.Instance;
            var picker = comp.FindComponent<MudDateRangePicker>().Instance;

            await comp.FindAll("input")[0].ChangeAsync("22/22/1996");
            await comp.InvokeAsync(form.ValidateAsync);

            form.IsValid.Should().BeFalse();
            form.Errors.Should().Contain(picker.ConversionErrorMessage);

            await comp.FindAll("input")[0].ChangeAsync(new DateTime(2020, 10, 26).ToString("d", CultureInfo.InvariantCulture));
            await comp.InvokeAsync(form.ValidateAsync);

            form.IsValid.Should().BeTrue();
            form.Errors.Should().BeEmpty();
        }

        /// <summary>
        /// A deliberate null assignment must still clear text that failed to convert, even after the binding echo preserved it.
        /// </summary>
        [Test]
        public async Task DateRangePicker_ExplicitNull_ShouldClearInvalidText_AfterTheEchoPreservedIt()
        {
            var start = new DateTime(2020, 10, 26);
            var end = new DateTime(2020, 10, 30);
            DateRange bound = null;
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Bind(x => x.DateRange, bound, value => bound = value));

            await comp.FindAll("input")[0].ChangeAsync(start.ToShortDateString());
            await comp.FindAll("input")[1].ChangeAsync(end.ToShortDateString());
            await comp.FindAll("input")[0].ChangeAsync("INVALID");

            // The binding hands the resulting null straight back, which must leave the edit alone.
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.DateRange, null));

            ((IHtmlInputElement)comp.FindAll("input")[0]).Value.Should().Be("INVALID");
            ((IHtmlInputElement)comp.FindAll("input")[1]).Value.Should().Be(end.ToShortDateString());

            // Assigning null again is the consumer deliberately clearing, which is the only way out of a conversion error.
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.DateRange, null));

            comp.Instance.Text.Should().BeNull();
            ((IHtmlInputElement)comp.FindAll("input")[0]).Value.Should().BeEmpty();
            ((IHtmlInputElement)comp.FindAll("input")[1]).Value.Should().BeEmpty();
        }

        /// <summary>
        /// Setting DateRange to null clears text that failed to convert, which is the only way out of the conversion error.
        /// </summary>
        [Test]
        public async Task DateRangePicker_ShouldClearInvalidText_WhenDateRangeSetNull()
        {
            const string Invalid = "INVALID_RANGE";
            var comp = Context.Render<MudDateRangePicker>();
            var picker = comp.Instance;

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Text, Invalid));
            picker.DateRange.Should().BeNull();
            picker.Text.Should().Be(Invalid);

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.DateRange, null));

            picker.DateRange.Should().BeNull();
            picker.Text.Should().BeNull();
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
        /// Clicking the first day sets the hover position, so a day picked by keyboard does not preview from a stale or initial position.
        /// The second click completes the range and needs no preview.
        /// </summary>
        [Test]
        public async Task DayClick_SetsSelectedDayWhenRangeStarts()
        {
            var comp = await OpenPicker();
            var contentId = comp.Find(".mud-picker-calendar-content").Id;

            await comp.FindAll("button.mud-picker-calendar-day").Single(x => x.GetAttribute("style") == "--day-id: 15;").ClickAsync(new MouseEventArgs());
            await comp.FindAll("button.mud-picker-calendar-day").Single(x => x.GetAttribute("style") == "--day-id: 20;").ClickAsync(new MouseEventArgs());

            Context.JSInterop.Invocations["mudWindow.updateStyleProperty"].Single().Arguments.Should().Equal(contentId, "--selected-day", 15);
        }

        /// <summary>
        /// Optional DateRangePicker should not have required attribute and aria-required should be false.
        /// </summary>
        [Test]
        public void OptionalDateRangePicker_Should_NotHaveRequiredAttributeAndAriaRequiredShouldBeFalse()
        {
            var comp = Context.Render<MudDateRangePicker>();

            comp.FindAll("input").Should().AllSatisfy(input =>
            {
                input.HasAttribute("required").Should().BeFalse();
                input.GetAttribute("aria-required").Should().Be("false");
            });
        }

        /// <summary>
        /// Required DateRangePicker should have required and aria-required attributes.
        /// </summary>
        [Test]
        public void RequiredDateRangePicker_Should_HaveRequiredAndAriaRequiredAttributes()
        {
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(p => p.Required, true));

            comp.FindAll("input").Should().AllSatisfy(input =>
            {
                input.HasAttribute("required").Should().BeTrue();
                input.GetAttribute("aria-required").Should().Be("true");
            });
        }

        /// <summary>
        /// Required and aria-required DateRangePicker attributes should be dynamic.
        /// </summary>
        [Test]
        public async Task RequiredAndAriaRequiredDateRangePickerAttributes_Should_BeDynamic()
        {
            var comp = Context.Render<MudDateRangePicker>();

            comp.FindAll("input").Should().AllSatisfy(input =>
            {
                input.HasAttribute("required").Should().BeFalse();
                input.GetAttribute("aria-required").Should().Be("false");
            });

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.Required, true));

            comp.FindAll("input").Should().AllSatisfy(input =>
            {
                input.HasAttribute("required").Should().BeTrue();
                input.GetAttribute("aria-required").Should().Be("true");
            });
        }

        [Test]
        [SetCulture("en-US")]
        public void FormatFirst_Should_RenderCorrectly()
        {
            DateRange range = new DateRange(new DateTime(2024, 04, 22), new DateTime(2024, 04, 23));
            var comp = Context.Render<DateRangePickerFormatTest>
            (parameters =>
            {
                parameters.Add(p => p.DateRange, range);
                parameters.Add(p => p.FormatFirst, true);
            });
            var instance = comp.FindComponent<MudDateRangePicker>().Instance;
            instance.DateRange.Should().Be(range);
            instance.DateFormat.Should().Be("yyyy MMMM dd");
            comp.Markup.Should().Contain("2024 April 22");
            comp.Markup.Should().Contain("2024 April 23");
        }

        [Test]
        [SetCulture("en-US")]
        public void FormatLast_Should_RenderCorrectly()
        {
            DateRange range = new DateRange(new DateTime(2024, 04, 22), new DateTime(2024, 04, 23));
            var comp = Context.Render<DateRangePickerFormatTest>
            (parameters =>
            {
                parameters.Add(p => p.DateRange, range);
                parameters.Add(p => p.FormatFirst, false);
            });
            var instance = comp.FindComponent<MudDateRangePicker>().Instance;
            instance.DateRange.Should().Be(range);
            instance.DateFormat.Should().Be("yyyy MMMM dd");
            comp.Markup.Should().Contain("2024 April 22");
            comp.Markup.Should().Contain("2024 April 23");
        }

        [Test]
        [TestCase(false)]
        [TestCase(true)]
        public async Task CheckCloseOnClearDateRangePicker(bool closeOnClear)
        {
            // Define a date range for comparison
            var initialDateRange = new DateRange(
                new DateTime(DateTime.Now.Year, DateTime.Now.Month, 01),
                new DateTime(DateTime.Now.Year, DateTime.Now.Month, 02));

            // Get access to the date range picker of the instance
            var comp = Context.Render<DateRangePickerCloseOnClearTest>(parameters => parameters
                .Add(x => x.DateRange, initialDateRange)
                .Add(x => x.CloseOnClear, closeOnClear));

            // Open the date range picker
            await comp.Find("input").ClickAsync();

            // Clicking day buttons to select a date range
            await comp
                .FindAll("button.mud-button").First(x => x.TrimmedText().Equals("Clear")).ClickAsync();

            // Check that the date range was cleared
            comp.Instance.DateRange.Should().NotBe(initialDateRange);
            if (closeOnClear)
            {
                // Check that the component is closed
                await comp.WaitForAssertionAsync(() => comp.Markup.Should().NotContain("mud-popover-open"));
            }
            else
            {
                // Check that the component is open
                await comp.WaitForAssertionAsync(() => comp.Find("div.mud-popover").ClassList.Should().Contain("mud-popover-open"));
            }
        }

        [Test]
        public void Should_respect_underline_parameter()
        {
            var underlinedComp = Context.Render<MudDateRangePicker>(parameters
                => parameters.Add(p => p.Underline, true));
            var notUnderlinedComp = Context.Render<MudDateRangePicker>(parameters
                => parameters.Add(p => p.Underline, false));

            underlinedComp.FindAll(".mud-input-underline").Should().HaveCount(1);
            notUnderlinedComp.FindAll(".mud-input-underline").Should().HaveCount(0);
        }

        [Test]
        public async Task StrictCaptureRange_ShouldCaptureDisabledDates_WhenFalse()
        {
            var today = DateTime.Today;
            var yesterday = DateTime.Today.Subtract(TimeSpan.FromDays(1));
            var twoDaysAgo = DateTime.Today.Subtract(TimeSpan.FromDays(2));
            var wasEventCallbackCalled = false;

            var range = new DateRange(twoDaysAgo, today);
            Func<DateTime, bool> isDisabledFunc = date => date == yesterday;
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(x => x.AllowDisabledDatesInRange, true)
                .Add(x => x.IsDateDisabledFunc, isDisabledFunc)
                .Add(x => x.DateRangeChanged, (DateRange _) => wasEventCallbackCalled = true));

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(picker => picker.DateRange, new DateRange(twoDaysAgo, today)));

            comp.Instance.DateRange.Should().Be(range);
            wasEventCallbackCalled.Should().BeFalse();
        }

        [Test]
        public async Task TestDateRangeClearableWithFormat()
        {
            var comp = Context.Render<DateRangePickerClearableTest>();
            var picker = comp.FindComponents<MudDateRangePicker>();
            picker.Count.Should().Be(2);
            var openBtn = picker[0].FindComponents<MudIconButton>();
            openBtn.Count.Should().Be(1);
            var openBtnElement = openBtn[0].Find("button");
            await openBtnElement.ClickAsync();
            IElement DayButton(string dayNumber) =>
                comp.FindAll("button")
                    .SingleOrDefault(x => x.GetStyle().GetPropertyValue("--day-id") == dayNumber);
            await comp.WaitForAssertionAsync(() => DayButton("5").Should().NotBeNull());
            await DayButton("5").ClickAsync();
            await DayButton("7").ClickAsync();

            IReadOnlyList<IRenderedComponent<MudIconButton>> IconButtons(int index) =>
                picker[index].FindComponents<MudIconButton>();

            // A range is now selected, so each picker shows both the clear and open adornment buttons.
            await comp.WaitForAssertionAsync(() => IconButtons(0).Count.Should().Be(2));
            IconButtons(1).Count.Should().Be(2);
            picker[0].Instance.DateRange.Should().NotBeNull();

            // Clicking the clear button removes the value and the clear adornment.
            await IconButtons(0)[0].Find("button").ClickAsync();
            await IconButtons(1)[0].Find("button").ClickAsync();
            await comp.WaitForAssertionAsync(() => IconButtons(0).Count.Should().Be(1));
            IconButtons(1).Count.Should().Be(1);
            picker[0].Instance.DateRange.Should().BeNull();
        }

        [Test]
        [SetCulture("en-US")]
        public async Task DateRangePickerToolbar_DisplaysSelectedDate()
        {
            var selectedRange = new DateRange(new DateTime(2025, 1, 10).Date, new DateTime(2025, 1, 20).Date);
            var comp = Context.Render<DateRangePickerPresetWithoutTimestampTest>(p => p.Add(x => x.DateRange, selectedRange));

            comp.FindAll("button.mud-picker-calendar-day")
                .First(x => x.TrimmedText().Equals("10"))
                .ToMarkup().Should().Contain("mud-range-start-selected");
            comp.FindAll("button.mud-picker-calendar-day")
                .First(x => x.TrimmedText().Equals("20"))
                .ToMarkup().Should().Contain("mud-range-end-selected");
            comp.Find("button.mud-button-date .mud-button-label").InnerHtml.Should().Be("Fri, 10 Jan - Mon, 20 Jan");
            comp.Find("button.mud-button-year .mud-button-label").InnerHtml.Should().Be("2025");

            //navigate to previous month
            await comp.Find(".mud-picker-nav-button-prev").ClickAsync(new MouseEventArgs());

            //toolbar should display original range
            comp.Find("button.mud-button-year .mud-button-label").InnerHtml.Should().Be("2025");
            comp.Find("button.mud-button-date .mud-button-label").InnerHtml.Should().Be("Fri, 10 Jan - Mon, 20 Jan");
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("10")).ToMarkup().Should().NotContain("mud-selected");

            //select new month
            await comp.FindAll("button.mud-button-month")[0].ClickAsync(new MouseEventArgs());
            await comp.FindAll("button.mud-picker-month").First(x => x.TrimmedText().Equals("May")).ClickAsync(new MouseEventArgs());

            //toolbar should display 2025 and original range
            comp.Find("button.mud-button-year .mud-button-label").InnerHtml.Should().Be("2025");
            comp.Find("button.mud-button-date .mud-button-label").InnerHtml.Should().Be("Fri, 10 Jan - Mon, 20 Jan");
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("10")).ToMarkup().Should().NotContain("mud-selected");

            //select new year
            await comp.FindAll("button.mud-button-month")[0].ClickAsync(new MouseEventArgs());
            await comp.FindAll("button.mud-picker-calendar-header-transition")[0].ClickAsync(new MouseEventArgs());
            await comp.FindAll("div.mud-picker-year").First(x => x.TrimmedText().Equals("2022")).ClickAsync(new MouseEventArgs());

            //toolbar should display 2025 and original range
            comp.Find("button.mud-button-year .mud-button-label").InnerHtml.Should().Be("2025");
            comp.Find("button.mud-button-date .mud-button-label").InnerHtml.Should().Be("Fri, 10 Jan - Mon, 20 Jan");
        }

        /// <summary>
        /// The toolbar's date button does nothing when pressed, so it is never a Tab stop, and screen readers skip it while it is empty (#10568).
        /// </summary>
        [Test]
        public async Task ToolbarDateButton_IsNotTabStop()
        {
            var comp = Context.Render<MudDateRangePicker>(p => p.Add(x => x.PickerVariant, PickerVariant.Static));

            var button = comp.Find("button.mud-button-date");
            button.TrimmedText().Should().BeEmpty();
            button.GetAttribute("tabindex").Should().Be("-1");
            button.GetAttribute("aria-hidden").Should().Be("true");

            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.DateRange, new DateRange(new DateTime(2025, 1, 10), new DateTime(2025, 1, 20))));

            button = comp.Find("button.mud-button-date");
            button.TrimmedText().Should().NotBeEmpty();
            button.GetAttribute("tabindex").Should().Be("-1");
            button.HasAttribute("aria-hidden").Should().BeFalse();
        }

        /// <summary>
        /// Day buttons are named with their full date, expose every day of the committed or pending range as pressed, and mark today.
        /// </summary>
        [Test]
        public async Task DayButtons_ExposeFullDateRangeAndToday()
        {
            var timeProvider = Context.AddFakeTimeProvider();
            timeProvider.SetUtcNow(new DateTimeOffset(2025, 1, 15, 12, 0, 0, TimeSpan.Zero));
            var comp = Context.Render<MudDateRangePicker>(p => p
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.Culture, new CultureInfo("en-US"))
                .Add(x => x.DateRange, new DateRange(new DateTime(2025, 1, 10), new DateTime(2025, 1, 17))));

            IElement Day(string label) => comp.Find($"button.mud-picker-calendar-day[aria-label='{label}']");
            string Pressed(string label) => Day(label).GetAttribute("aria-pressed");

            Pressed("Thursday, January 9, 2025").Should().Be("false");
            Pressed("Friday, January 10, 2025").Should().Be("true");
            Pressed("Monday, January 13, 2025").Should().Be("true");
            Pressed("Friday, January 17, 2025").Should().Be("true");
            Pressed("Saturday, January 18, 2025").Should().Be("false");
            Day("Wednesday, January 15, 2025").GetAttribute("aria-current").Should().Be("date");
            Day("Monday, January 13, 2025").HasAttribute("aria-current").Should().BeFalse();

            // The first pick of a new range replaces the committed one, as it does on screen.
            await Day("Monday, January 20, 2025").ClickAsync();

            Pressed("Monday, January 20, 2025").Should().Be("true");
            Pressed("Monday, January 13, 2025").Should().Be("false");

            await Day("Wednesday, January 22, 2025").ClickAsync();

            Pressed("Monday, January 20, 2025").Should().Be("true");
            Pressed("Tuesday, January 21, 2025").Should().Be("true");
            Pressed("Wednesday, January 22, 2025").Should().Be("true");
            Pressed("Friday, January 17, 2025").Should().Be("false");
        }

        [Test]
        public async Task DateRangePickerToolbar_UpdatesYear_WhenNoDateRangeIsSelected()
        {
            var comp = await OpenPicker();
            var currentYear = int.Parse(comp.Find("button.mud-button-year .mud-button-label").InnerHtml);
            var targetYear = (currentYear - 1).ToString(CultureInfo.InvariantCulture);

            await comp.Find("button.mud-button-month").ClickAsync();
            await comp.Find("button.mud-picker-calendar-header-transition").ClickAsync();
            await comp.FindAll("div.mud-picker-year")
                .First(x => x.TrimmedText().Equals(targetYear))
                .ClickAsync();

            comp.Find("button.mud-button-year .mud-button-label").InnerHtml.Should().Be(targetYear);
        }

        [Test]
        [SetCulture("en-US")]
        public async Task DateRangePicker_HighlightSelectedMonthOnly()
        {
            var selectedRange = new DateRange(new DateTime(2025, 1, 10).Date, new DateTime(2025, 1, 20).Date);
            var comp = Context.Render<DateRangePickerPresetWithoutTimestampTest>(p => p.Add(x => x.DateRange, selectedRange));

            //go to month view
            await comp.FindAll("button.mud-button-month")[0].ClickAsync(new MouseEventArgs());

            //confirm Jan is highlighted
            comp.FindAll("button.mud-picker-month").First(x => x.TrimmedText().Equals("Jan")).ToMarkup().Should().Contain("mud-picker-month-selected");

            //select new month (March)
            await comp.FindAll("button.mud-picker-month").First(x => x.TrimmedText().Equals("Mar")).ClickAsync(new MouseEventArgs());
            await comp.FindAll("button.mud-button-month")[0].ClickAsync(new MouseEventArgs());

            //confirm Jan is highlighted
            comp.FindAll("button.mud-picker-month").First(x => x.TrimmedText().Equals("Jan")).ToMarkup().Should().Contain("mud-picker-month-selected");

            //change year
            await comp.Find(".mud-picker-calendar-header-switch button[aria-label^='Previous year']").ClickAsync(new MouseEventArgs());
            await comp.Find(".mud-picker-calendar-header-switch button[aria-label^='Previous year']").ClickAsync(new MouseEventArgs());

            //confirm no month is highlighted
            comp.Find(".mud-picker-month-container").ToMarkup().Should().NotContain("mud-picker-month-selected");

            //back to present year
            await comp.Find(".mud-picker-calendar-header-switch button[aria-label^='Next year']").ClickAsync(new MouseEventArgs());
            await comp.Find(".mud-picker-calendar-header-switch button[aria-label^='Next year']").ClickAsync(new MouseEventArgs());

            //confirm Jan is highlighted
            comp.FindAll("button.mud-picker-month").First(x => x.TrimmedText().Equals("Jan")).ToMarkup().Should().Contain("mud-picker-month-selected");
        }

        [Test]
        [SetCulture("en-US")]
        public async Task DateRangePicker_HighlightSelectedYearOnly()
        {
            var selectedRange = new DateRange(new DateTime(2025, 1, 10).Date, new DateTime(2025, 1, 20).Date);
            var comp = Context.Render<DateRangePickerPresetWithoutTimestampTest>(p => p.Add(x => x.DateRange, selectedRange));

            //go to year view
            await comp.FindAll("button.mud-button-month")[0].ClickAsync(new MouseEventArgs());
            await comp.FindAll("button.mud-picker-calendar-header-transition")[0].ClickAsync(new MouseEventArgs());

            //2025 is highlighted
            comp.FindAll("div.mud-picker-year").First(x => x.TrimmedText().Equals("2025")).ToMarkup().Should().Contain("mud-picker-year-selected");

            //select new year
            await comp.FindAll("div.mud-picker-year").First(x => x.TrimmedText().Equals("2020")).ClickAsync(new MouseEventArgs());
            await comp.FindAll("button.mud-picker-calendar-header-transition")[0].ClickAsync(new MouseEventArgs());

            //2025 is still highlighted
            comp.FindAll("div.mud-picker-year").First(x => x.TrimmedText().Equals("2025")).ToMarkup().Should().Contain("mud-picker-year-selected");
        }

        [Test]
        [SetCulture("en-US")]
        public async Task DateRangePicker_JumpToYear()
        {
            var selectedRange = new DateRange(new DateTime(2025, 1, 10).Date, new DateTime(2025, 1, 20).Date);
            var comp = Context.Render<DateRangePickerPresetWithoutTimestampTest>(p => p.Add(x => x.DateRange, selectedRange));
            var picker = comp.Instance;

            await comp.FindAll("button.mud-button-month")[0].ClickAsync(new MouseEventArgs());

            //back 5 years
            await comp.Find(".mud-picker-calendar-header-switch button[aria-label^='Previous year']").ClickAsync(new MouseEventArgs());
            await comp.Find(".mud-picker-calendar-header-switch button[aria-label^='Previous year']").ClickAsync(new MouseEventArgs());
            await comp.Find(".mud-picker-calendar-header-switch button[aria-label^='Previous year']").ClickAsync(new MouseEventArgs());
            await comp.Find(".mud-picker-calendar-header-switch button[aria-label^='Previous year']").ClickAsync(new MouseEventArgs());
            await comp.Find(".mud-picker-calendar-header-switch button[aria-label^='Previous year']").ClickAsync(new MouseEventArgs());

            //Jump to 2020
            await comp.FindAll("button.mud-picker-calendar-header-transition")[0].ClickAsync(new MouseEventArgs());

            picker.PickerReference.PickerMonth!.Value.Year.Should().Be(2020);
            comp.FindAll("div.mud-picker-year").First(x => x.TrimmedText().Equals("2025")).ToMarkup().Should().Contain("mud-picker-year-selected");

            //Jump to 2025
            await comp.Find("button.mud-button-year").ClickAsync(new MouseEventArgs());

            picker.PickerReference.PickerMonth!.Value.Year.Should().Be(2025);
            comp.FindAll("div.mud-picker-year").First(x => x.TrimmedText().Equals("2025")).ToMarkup().Should().Contain("mud-picker-year-selected");
        }

        [Test(Description = "https://github.com/MudBlazor/MudBlazor/issues/13611")]
        public async Task DateRangePicker_MinMaxDays()
        {
            //no restrictions - minimum of 3 days
            var startingRange = new DateRange(new DateTime(2025, 1, 1).Date, new DateTime(2025, 1, 1).Date);
            var comp = Context.Render<DateRangePickerMinMaxDaysTest>(p => p.Add(x => x.DateRange, startingRange));

            await comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("16")).ClickAsync(new MouseEventArgs());
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("16")).ToMarkup().Should().Contain("disabled"); //1 day not allowed
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("17")).ToMarkup().Should().Contain("disabled");
            await comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("18")).ClickAsync(new MouseEventArgs());

            comp.Instance.DateRange.Should().Be(new DateRange(new DateTime(2025, 1, 16).Date, new DateTime(2025, 1, 18).Date));

            //minimum of 1 day allows selecting only the start date
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.MinDays, 1));
            await comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("16")).ClickAsync(new MouseEventArgs());
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("16")).ToMarkup().Should().NotContain("disabled");
            await comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("16")).ClickAsync(new MouseEventArgs());

            comp.Instance.DateRange.Should().Be(new DateRange(new DateTime(2025, 1, 16).Date, new DateTime(2025, 1, 16).Date));

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.MinDays, 3));

            //no restrictions - maximum of 7 days
            await comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("16")).ClickAsync(new MouseEventArgs());
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("17")).ToMarkup().Should().Contain("disabled"); //2 days not allowed
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("18")).ToMarkup().Should().NotContain("disabled"); //3 days valid
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("19")).ToMarkup().Should().NotContain("disabled"); //4 days valid
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("20")).ToMarkup().Should().NotContain("disabled"); //5 days valid
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("21")).ToMarkup().Should().NotContain("disabled"); //6 days valid
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("22")).ToMarkup().Should().NotContain("disabled"); //7 days valid
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("23")).ToMarkup().Should().Contain("disabled"); //8 days not allowed
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("24")).ToMarkup().Should().Contain("disabled"); //9 days not allowed
            await comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("22")).ClickAsync(new MouseEventArgs());

            comp.Instance.DateRange.Should().Be(new DateRange(new DateTime(2025, 1, 16).Date, new DateTime(2025, 1, 22).Date));

            //weekends not allowed - minimum of 3 days - count disabled
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.AllowWeekends, false));
            comp.Render();

            await comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("16")).ClickAsync(new MouseEventArgs()); //                              [1]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("17")).ToMarkup().Should().Contain("disabled"); //2 days not allowed           [2]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("18")).ToMarkup().Should().Contain("disabled"); //3 disabled (weekend)         [3]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("19")).ToMarkup().Should().Contain("disabled"); //4 disabled (weekend)         [4]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("20")).ToMarkup().Should().NotContain("disabled"); //5 days valid              [5]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("21")).ToMarkup().Should().NotContain("disabled"); //6 days valid              [6]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("22")).ToMarkup().Should().NotContain("disabled"); //7 days valid              [7]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("23")).ToMarkup().Should().Contain("disabled"); //8 days not allowed
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("24")).ToMarkup().Should().Contain("disabled"); //9 days not allowed
            await comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("20")).ClickAsync(new MouseEventArgs());

            comp.Instance.DateRange.Should().Be(new DateRange(new DateTime(2025, 1, 16).Date, new DateTime(2025, 1, 20).Date)); //min valid range 5 days

            //weekends not allowed - maximum of 7 days - count disabled
            await comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("16")).ClickAsync(new MouseEventArgs()); //                              [1]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("17")).ToMarkup().Should().Contain("disabled"); //2 days not allowed           [2]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("18")).ToMarkup().Should().Contain("disabled"); //3 disabled (weekend)         [3]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("19")).ToMarkup().Should().Contain("disabled"); //4 disabled (weekend)         [4]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("20")).ToMarkup().Should().NotContain("disabled"); //5 days valid              [5]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("21")).ToMarkup().Should().NotContain("disabled"); //6 days valid              [6]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("22")).ToMarkup().Should().NotContain("disabled"); //7 days valid              [7]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("23")).ToMarkup().Should().Contain("disabled"); //8 days not allowed
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("24")).ToMarkup().Should().Contain("disabled"); //9 days not allowed
            await comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("22")).ClickAsync(new MouseEventArgs());

            comp.Instance.DateRange.Should().Be(new DateRange(new DateTime(2025, 1, 16).Date, new DateTime(2025, 1, 22).Date)); //max valid range 7 days

            //weekends not allowed - minimum of 3 days - exclude disabled (skip weekends)
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.CountDisabledDays, false));
            comp.Render();

            await comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("16")).ClickAsync(new MouseEventArgs());  //                             [1]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("17")).ToMarkup().Should().Contain("disabled"); //2 days not allowed           [2]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("18")).ToMarkup().Should().Contain("disabled"); //3 disabled (weekend)         [ ]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("19")).ToMarkup().Should().Contain("disabled"); //4 disabled (weekend)         [ ]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("20")).ToMarkup().Should().NotContain("disabled"); //5 days valid              [3]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("21")).ToMarkup().Should().NotContain("disabled"); //6 days valid              [4]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("22")).ToMarkup().Should().NotContain("disabled"); //7 days valid              [5]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("23")).ToMarkup().Should().NotContain("disabled"); //8 days valid              [6]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("24")).ToMarkup().Should().NotContain("disabled"); //9 days valid              [7]
            await comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("20")).ClickAsync(new MouseEventArgs());

            comp.Instance.DateRange.Should().Be(new DateRange(new DateTime(2025, 1, 16).Date, new DateTime(2025, 1, 20).Date)); //min valid range 5 days

            //weekends not allowed - maximum of 7 days - exclude disabled (skip weekends)
            await comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("16")).ClickAsync(new MouseEventArgs());  //                             [1]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("17")).ToMarkup().Should().Contain("disabled"); //2 days not allowed           [2]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("18")).ToMarkup().Should().Contain("disabled"); //3 disabled (weekend)         [ ]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("19")).ToMarkup().Should().Contain("disabled"); //4 disabled (weekend)         [ ]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("20")).ToMarkup().Should().NotContain("disabled"); //5 days valid              [3]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("21")).ToMarkup().Should().NotContain("disabled"); //6 days valid              [4]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("22")).ToMarkup().Should().NotContain("disabled"); //7 days valid              [5]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("23")).ToMarkup().Should().NotContain("disabled"); //8 days valid              [6]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("24")).ToMarkup().Should().NotContain("disabled"); //9 days valid              [7]
            comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("25")).ToMarkup().Should().Contain("disabled"); //9 days valid                 [8]

            await comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals("24")).ClickAsync(new MouseEventArgs());

            comp.Instance.DateRange.Should().Be(new DateRange(new DateTime(2025, 1, 16).Date, new DateTime(2025, 1, 24).Date)); //max valid range 9 days
        }

        /// <summary>
        /// MaxDays limits dates before the first clicked date as well as after it, since an earlier second click becomes the range start.
        /// </summary>
        [TestCase(true, 9, 21)]
        [TestCase(false, 7, 23)]
        public async Task DateRangePicker_MaxDays_LimitsEarlierDates(bool allowDisabledDatesInCount, int earliestDay, int latestDay)
        {
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(picker => picker.PickerVariant, PickerVariant.Static)
                .Add(picker => picker.StartMonth, new DateTime(2025, 1, 1))
                .Add(picker => picker.MaxDays, 7)
                .Add(picker => picker.IsDateDisabledFunc, date => date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                .Add(picker => picker.AllowDisabledDatesInRange, true)
                .Add(picker => picker.AllowDisabledDatesInCount, allowDisabledDatesInCount));

            IElement Day(int day) => comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals(day.ToString()));

            // Wednesday, January 15, 2025.
            await Day(15).ClickAsync(new MouseEventArgs());

            Day(earliestDay - 1).HasAttribute("disabled").Should().BeTrue();
            Day(earliestDay).HasAttribute("disabled").Should().BeFalse();
            Day(latestDay).HasAttribute("disabled").Should().BeFalse();
            Day(latestDay + 1).HasAttribute("disabled").Should().BeTrue();

            await Day(earliestDay).ClickAsync(new MouseEventArgs());

            comp.Instance.DateRange.Should().Be(new DateRange(new DateTime(2025, 1, earliestDay), new DateTime(2025, 1, 15)));
        }

        /// <summary>
        /// MinDays and MaxDays bound dates before the first clicked date the same way as dates after it, since an earlier second click becomes the range start.
        /// </summary>
        [TestCase(true, 3, 9, 13, 17, 21)]
        [TestCase(false, 3, 7, 13, 17, 23)]
        [TestCase(false, 5, 7, 9, 21, 23)]
        public async Task DateRangePicker_MinMaxDays_BoundEarlierDates(bool allowDisabledDatesInCount, int minDays, int earliestDay, int latestEarlierDay, int earliestLaterDay, int latestDay)
        {
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(picker => picker.PickerVariant, PickerVariant.Static)
                .Add(picker => picker.StartMonth, new DateTime(2025, 1, 1))
                .Add(picker => picker.MinDays, minDays)
                .Add(picker => picker.MaxDays, 7)
                .Add(picker => picker.IsDateDisabledFunc, date => date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                .Add(picker => picker.AllowDisabledDatesInRange, true)
                .Add(picker => picker.AllowDisabledDatesInCount, allowDisabledDatesInCount));

            IElement Day(int day) => comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals(day.ToString()));

            // Wednesday, January 15, 2025.
            await Day(15).ClickAsync(new MouseEventArgs());

            Day(earliestDay - 1).HasAttribute("disabled").Should().BeTrue();
            Day(earliestDay).HasAttribute("disabled").Should().BeFalse();
            Day(latestEarlierDay).HasAttribute("disabled").Should().BeFalse();
            Day(latestEarlierDay + 1).HasAttribute("disabled").Should().BeTrue();
            Day(15).HasAttribute("disabled").Should().BeTrue();
            Day(earliestLaterDay - 1).HasAttribute("disabled").Should().BeTrue();
            Day(earliestLaterDay).HasAttribute("disabled").Should().BeFalse();
            Day(latestDay).HasAttribute("disabled").Should().BeFalse();
            Day(latestDay + 1).HasAttribute("disabled").Should().BeTrue();

            await Day(earliestDay).ClickAsync(new MouseEventArgs());

            comp.Instance.DateRange.Should().Be(new DateRange(new DateTime(2025, 1, earliestDay), new DateTime(2025, 1, 15)));
        }

        /// <summary>
        /// After the first click, days on both sides of it get the hover preview classes, with earlier days marked so the preview fills toward the first date.
        /// </summary>
        [Test]
        public async Task DateRangePicker_HoverPreview_CoversEarlierDates()
        {
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(picker => picker.PickerVariant, PickerVariant.Static)
                .Add(picker => picker.StartMonth, new DateTime(2025, 1, 1)));

            IElement Day(int day) => comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals(day.ToString()));

            Day(10).ClassList.Should().NotContain("mud-range-selection");

            await Day(15).ClickAsync(new MouseEventArgs());

            Day(10).ClassList.Should().Contain(["mud-range", "mud-range-selection", "mud-range-selection-before", "mud-range-selection-primary"]);
            Day(20).ClassList.Should().Contain(["mud-range", "mud-range-selection", "mud-range-selection-primary"]);
            Day(20).ClassList.Should().NotContain("mud-range-selection-before");
            Day(15).ClassList.Should().Contain(["mud-range-start-selected", "mud-range-selection-anchor"]);

            await Day(10).ClickAsync(new MouseEventArgs());

            comp.Instance.DateRange.Should().Be(new DateRange(new DateTime(2025, 1, 10), new DateTime(2025, 1, 15)));
            Day(10).ClassList.Should().Contain("mud-range-start-selected").And.NotContain("mud-range-selection-anchor");
            Day(5).ClassList.Should().NotContain("mud-range-selection-before");
        }

        /// <summary>
        /// MinDays of one allows dates before the first clicked date, the same as leaving MinDays unset.
        /// </summary>
        [TestCase(true)]
        [TestCase(false)]
        public async Task DateRangePicker_MinDaysOne_AllowsEarlierDates(bool allowDisabledDatesInCount)
        {
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(picker => picker.PickerVariant, PickerVariant.Static)
                .Add(picker => picker.StartMonth, new DateTime(2025, 1, 1))
                .Add(picker => picker.MinDays, 1)
                .Add(picker => picker.AllowDisabledDatesInCount, allowDisabledDatesInCount));

            IElement Day(int day) => comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals(day.ToString()));

            await Day(15).ClickAsync(new MouseEventArgs());

            Day(1).HasAttribute("disabled").Should().BeFalse();
            Day(15).HasAttribute("disabled").Should().BeFalse();

            await Day(1).ClickAsync(new MouseEventArgs());

            comp.Instance.DateRange.Should().Be(new DateRange(new DateTime(2025, 1, 1), new DateTime(2025, 1, 15)));
        }

        /// <summary>
        /// MinDays disables every date on a side with too few enabled dates to reach the minimum, rather than allowing a shorter range.
        /// </summary>
        [TestCase(true, 14, 17)]
        [TestCase(false, 16, 13)]
        public async Task DateRangePicker_MinDays_DisablesSideThatCannotReachMinimum(bool earlierSideBlocked, int blockedDay, int otherSideDay)
        {
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(picker => picker.PickerVariant, PickerVariant.Static)
                .Add(picker => picker.StartMonth, new DateTime(2025, 1, 1))
                .Add(picker => picker.MinDays, 3)
                .Add(picker => picker.IsDateDisabledFunc, date => earlierSideBlocked ? date < new DateTime(2025, 1, 14) : date > new DateTime(2025, 1, 16))
                .Add(picker => picker.AllowDisabledDatesInCount, false));

            IElement Day(int day) => comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals(day.ToString()));

            await Day(15).ClickAsync(new MouseEventArgs());

            Day(blockedDay).HasAttribute("disabled").Should().BeTrue();
            Day(15).HasAttribute("disabled").Should().BeTrue();
            Day(otherSideDay).HasAttribute("disabled").Should().BeFalse();
        }

        /// <summary>
        /// MinDays and MaxDays set after the first click apply immediately when disabled dates are not counted.
        /// </summary>
        [Test]
        public async Task DateRangePicker_MinMaxDaysSetAfterFirstClick_ApplyImmediately()
        {
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(picker => picker.PickerVariant, PickerVariant.Static)
                .Add(picker => picker.StartMonth, new DateTime(2025, 1, 1))
                .Add(picker => picker.AllowDisabledDatesInCount, false));

            IElement Day(int day) => comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals(day.ToString()));

            await Day(15).ClickAsync(new MouseEventArgs());
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(picker => picker.MinDays, 3)
                .Add(picker => picker.MaxDays, 5));

            Day(10).HasAttribute("disabled").Should().BeTrue();
            Day(11).HasAttribute("disabled").Should().BeFalse();
            Day(14).HasAttribute("disabled").Should().BeTrue();
            Day(16).HasAttribute("disabled").Should().BeTrue();
            Day(17).HasAttribute("disabled").Should().BeFalse();
            Day(19).HasAttribute("disabled").Should().BeFalse();
            Day(20).HasAttribute("disabled").Should().BeTrue();

            await Day(19).ClickAsync(new MouseEventArgs());

            comp.Instance.DateRange.Should().Be(new DateRange(new DateTime(2025, 1, 15), new DateTime(2025, 1, 19)));
        }

        /// <summary>
        /// Raising MaxDate after the first click lets MaxDays reach past the old MaxDate when disabled dates are not counted.
        /// </summary>
        [Test]
        public async Task DateRangePicker_MaxDateRaisedAfterFirstClick_ExtendsMaxDays()
        {
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(picker => picker.PickerVariant, PickerVariant.Static)
                .Add(picker => picker.StartMonth, new DateTime(2025, 1, 1))
                .Add(picker => picker.MaxDate, new DateTime(2025, 1, 18))
                .Add(picker => picker.MaxDays, 7)
                .Add(picker => picker.AllowDisabledDatesInCount, false));

            IElement Day(int day) => comp.FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals(day.ToString()));

            await Day(15).ClickAsync(new MouseEventArgs());
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(picker => picker.MaxDate, new DateTime(2025, 1, 31)));

            Day(21).HasAttribute("disabled").Should().BeFalse();
            Day(22).HasAttribute("disabled").Should().BeTrue();
        }

        [Test]
        public async Task DateRangePicker_MaxSelectableDate()
        {
            var comp = Context.Render<MudDateRangePicker>();

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(picker => picker.MaxDays, 30)
                                                                .Add(picker => picker.PickerVariant, PickerVariant.Static)
                                                                .Add(picker => picker.IsDateDisabledFunc, x => x.Date > DateTime.Today));

            var today = DateTime.Today;

            await comp
                .FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals(today.Day.ToString())).ClickAsync(new MouseEventArgs());
            await comp
                .FindAll("button.mud-picker-calendar-day").First(x => x.TrimmedText().Equals(today.Day.ToString())).ClickAsync(new MouseEventArgs());

            comp.Instance.DateRange.Start.Should().Be(comp.Instance.DateRange.End);
        }

        /// <summary>
        /// Blur releases both endpoints of the range, whichever input was focused last.
        /// </summary>
        [Test]
        public async Task DateRangePicker_Blur()
        {
            var comp = Context.Render<MudDateRangePicker>(p => p.Add(x => x.Editable, true));
            await comp.InvokeAsync(async () =>
            {
                await comp.Instance.FocusStartAsync();
                await comp.Instance.FocusEndAsync();
            });
            var inputs = Context.JSInterop.Invocations["Blazor._internal.domWrapper.focus"].Select(call => call.Arguments[0]).ToList();
            inputs.Should().HaveCount(2).And.OnlyHaveUniqueItems();

            var blurs = Context.JSInterop.Invocations["mudElementRef.blur"].Count;
            await comp.InvokeAsync(async () => await comp.Instance.BlurAsync());
            Context.JSInterop.Invocations["mudElementRef.blur"].Skip(blurs).Select(call => call.Arguments[0])
                .Should().BeEquivalentTo(inputs);
        }

        [Test]
        public void DateRangePickerInputId()
        {
            var comp = Context.Render<SimpleMudMudDateRangePickerTest>(parameters => parameters
                .Add(c => c.InputId, "event-range"));

            comp.Find("input[id='event-range-start']").Should().NotBeNull();
            comp.Find("input[id='event-range-end']").Should().NotBeNull();
        }

        [Test]
        public async Task StartMonth_SetInitially_IsRespected()
        {
            var startMonth = new DateTime(2025, 12, 3); //expected Dec. 3rd
            var dateRange = new DateRange(new DateTime(2025, 12, 5), new DateTime(2025, 12, 20));

            var picker = Context.Render<DateRangePickerImpl>(ps => ps
                .Add(p => p.StartMonth, startMonth)
                .Add(p => p.DateRange, dateRange)
            );

            var calendarStart = await picker.InvokeAsync(() => picker.Instance.StartOfMonth());
            Assert.That(startMonth.Year == calendarStart.Year);
            Assert.That(startMonth.Month == calendarStart.Month);
        }

        [Test]
        public async Task Unset_StartMonth_IsIgnored_RangeStart_IsUsed()
        {
            var dateRangeStart = new DateTime(2025, 12, 3);
            var dateRange = new DateRange(new DateTime(2025, 12, 5), new DateTime(2025, 12, 20));

            var picker = Context.Render<DateRangePickerImpl>(ps => ps
                .Add(p => p.DateRange, dateRange)
            );

            var calendarStart = await picker.InvokeAsync(() => picker.Instance.StartOfMonth());
            Assert.That(dateRangeStart.Year == calendarStart.Year);
            Assert.That(dateRangeStart.Month == calendarStart.Month);
        }

        [Test]
        public void MudDateRangePickerStaticVariant_DisabledIsNotSpecified_EnabledByDefault()
        {
            var comp = Context.Render<DateRangePickerStaticDisabledTest>();
            var picker = comp.FindComponents<MudDateRangePicker>();
            picker.Count.Should().Be(2);

            picker[1].Instance.Disabled.Should().BeFalse();
        }

        [Test]
        public void DisabledMudDateRangePickerStaticVariant_ShouldHave_DisabledIsTrue()
        {
            var comp = Context.Render<DateRangePickerStaticDisabledTest>();
            var picker = comp.FindComponents<MudDateRangePicker>();
            picker.Count.Should().Be(2);

            picker[0].Instance.Disabled.Should().BeTrue();
        }

        [Test]
        public void MudDateRangePickerStaticVariant_Disabled_HasMudDisabledClass()
        {
            var comp = Context.Render<DateRangePickerStaticDisabledTest>();
            var picker = comp.FindComponents<MudDateRangePicker>();
            picker.Count.Should().Be(2);

            picker[0].Markup.Should().Contain("mud-disabled");
            picker[1].Markup.Should().NotContain("mud-disabled");
        }

        [Test]
        public void DisabledMudDateRangePickerStaticVariant_ShouldHave_MudDisabledMarkup()
        {
            var comp = Context.Render<DateRangePickerStaticDisabledTest>();

            var pickers = comp.FindComponents<MudDateRangePicker>();
            pickers.Count.Should().Be(2);

            pickers[0].Markup.Should().Contain("opacity:0.5");
            pickers[0].Markup.Should().Contain("pointer-events:none");
            pickers[0].Markup.Should().Contain("filter:grayscale(1)");

            pickers[1].Markup.Should().NotContain("opacity:0.5");
            pickers[1].Markup.Should().NotContain("pointer-events:none");
            pickers[1].Markup.Should().NotContain("filter:grayscale(1)");
        }

        [Test]
        public void DateRangePicker_CustomClearIcon_Should_BeRenderedInMarkup()
        {
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(p => p.DateRange, new DateRange(new DateTime(2020, 12, 26), new DateTime(2021, 02, 01)))
                .Add(p => p.Editable, true)
                .Add(p => p.Clearable, true)
                .Add(p => p.ClearIcon, Icons.Custom.Brands.MudBlazor));

            comp.Markup.Should().Contain(comp.Instance.ClearIcon);
        }

        /// <summary>
        /// Clearing with the clear button and then picking the same range in the calendar raises DateRangeChanged for both changes.
        /// </summary>
        [Test]
        public async Task DateRangePicker_ClearAndReselectSameDateRange_ShouldFireDateRangeChanged()
        {
            var initialRange = new DateRange(new DateTime(2020, 10, 26), new DateTime(2020, 10, 29));
            var changedRanges = new List<DateRange>();

            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(p => p.Clearable, true)
                .Add(p => p.DateRange, initialRange)
                .Add(p => p.DateRangeChanged, (DateRange range) => changedRanges.Add(range)));

            await comp.Find("button").ClickAsync();
            await comp.Find("input").ClickAsync();
            await provider.SelectDateAsync("26");
            await provider.SelectDateAsync("29");

            changedRanges.Should().Equal(null, initialRange);
        }

        /// <summary>
        /// Clearing with ClearAsync and then picking the same range in the calendar raises DateRangeChanged for both changes.
        /// </summary>
        [Test]
        public async Task DateRangePicker_ClearViaClearAsync_ShouldFireDateRangeChanged()
        {
            var initialRange = new DateRange(new DateTime(2020, 10, 26), new DateTime(2020, 10, 29));
            var changedRanges = new List<DateRange>();

            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(p => p.DateRange, initialRange)
                .Add(p => p.DateRangeChanged, (DateRange range) => changedRanges.Add(range)));

            await comp.InvokeAsync(() => comp.Instance.ClearAsync());
            await comp.Find("input").ClickAsync();
            await provider.SelectDateAsync("26");
            await provider.SelectDateAsync("29");

            changedRanges.Should().Equal(null, initialRange);
        }

        /// <summary>
        /// Opening the picker leaves <see cref="MudDateRangePicker.PendingStartDate"/> null until the first day is clicked (#13927).
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public async Task PendingStartDate_OnOpeningAndFirstClick(bool withRange)
        {
            Context.AddFakeTimeProvider();
            var initialRange = withRange ? new DateRange(new DateTime(2025, 1, 10), new DateTime(2025, 1, 12)) : null;
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<DateRangePickerImpl>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.StartMonth, new DateTime(2025, 1, 1))
                .Add(p => p.DateRange, initialRange));
            var picker = comp.Instance;

            picker.SelectionStart.Should().BeNull();

            await comp.InvokeAsync(picker.OpenAsync);

            await provider.WaitForAssertionAsync(() => provider.FindAll(".mud-popover-open").Should().ContainSingle());
            picker.SelectionStart.Should().BeNull();

            await provider.SelectDateAsync("15");

            picker.SelectionStart.Should().Be(new DateTime(2025, 1, 15));
            picker.DateRange.Should().Be(initialRange);
        }

        /// <summary>
        /// Automatic range submission clears <see cref="MudDateRangePicker.PendingStartDate"/> regardless of click order (#13927).
        /// </summary>
        [TestCase(10, false)]
        [TestCase(20, false)]
        [TestCase(10, true)]
        [TestCase(20, true)]
        public async Task PendingStartDate_ClearedByAutomaticSubmission(int secondDay, bool withPickerActions)
        {
            Context.AddFakeTimeProvider();
            RenderFragment<MudPicker<DateTime?>> pickerActions = withPickerActions ? _ => builder => builder.AddContent(0, "OK") : null;
            var comp = Context.Render<DateRangePickerImpl>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.StartMonth, new DateTime(2025, 1, 1))
                .Add(p => p.PickerActions, pickerActions)
                .Add(p => p.AutoClose, withPickerActions));
            var picker = comp.Instance;

            await comp.SelectDateAsync("15");

            picker.SelectionStart.Should().Be(new DateTime(2025, 1, 15));

            await comp.SelectDateAsync(secondDay.ToString(CultureInfo.InvariantCulture));

            picker.DateRange.Should().Be(new DateRange(new DateTime(2025, 1, Math.Min(15, secondDay)), new DateTime(2025, 1, Math.Max(15, secondDay))));
            picker.SelectionStart.Should().BeNull();
        }

        /// <summary>
        /// With action buttons enabled, <see cref="MudDateRangePicker.PendingStartDate"/> is set only while waiting for an end date (#13927).
        /// </summary>
        [Test]
        public async Task PendingStartDate_WithPickerActions_TracksOnlyIncompleteSelection()
        {
            Context.AddFakeTimeProvider();
            RenderFragment<MudPicker<DateTime?>> pickerActions = _ => builder => builder.AddContent(0, "OK");
            var comp = Context.Render<DateRangePickerImpl>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.StartMonth, new DateTime(2025, 1, 1))
                .Add(p => p.PickerActions, pickerActions)
                .Add(p => p.AutoClose, false));
            var picker = comp.Instance;

            await comp.SelectDateAsync("10");

            picker.SelectionStart.Should().Be(new DateTime(2025, 1, 10));

            await comp.SelectDateAsync("15");

            picker.SelectionStart.Should().BeNull();
            picker.DateRange.Should().BeNull();

            await comp.SelectDateAsync("20");

            picker.SelectionStart.Should().Be(new DateTime(2025, 1, 20));
            picker.DateRange.Should().BeNull();

            await comp.SelectDateAsync("25");

            picker.SelectionStart.Should().BeNull();
            picker.DateRange.Should().BeNull();

            await comp.InvokeAsync(picker.Submit);

            picker.DateRange.Should().Be(new DateRange(new DateTime(2025, 1, 20), new DateTime(2025, 1, 25)));
            picker.SelectionStart.Should().BeNull();
        }

        /// <summary>
        /// Closing the picker clears <see cref="MudDateRangePicker.PendingStartDate"/> and reopening keeps it null (#13927).
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public async Task PendingStartDate_ClearedByClosing(bool submit)
        {
            Context.AddFakeTimeProvider();
            var provider = Context.Render<MudPopoverProvider>();
            var comp = Context.Render<DateRangePickerImpl>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.StartMonth, new DateTime(2025, 1, 1)));
            var picker = comp.Instance;
            await comp.InvokeAsync(picker.OpenAsync);
            await provider.WaitForAssertionAsync(() => provider.FindAll(".mud-popover-open").Should().ContainSingle());
            await provider.SelectDateAsync("15");
            picker.SelectionStart.Should().Be(new DateTime(2025, 1, 15));

            await comp.InvokeAsync(() => picker.CloseAsync(submit));

            picker.SelectionStart.Should().BeNull();
            picker.DateRange.Should().BeNull();
            await provider.WaitForAssertionAsync(() => provider.FindAll(".mud-popover-open").Should().BeEmpty());

            await comp.InvokeAsync(picker.OpenAsync);
            await provider.WaitForAssertionAsync(() => provider.FindAll(".mud-popover-open").Should().ContainSingle());

            picker.SelectionStart.Should().BeNull();
        }

        /// <summary>
        /// Clearing or resetting the picker clears <see cref="MudDateRangePicker.PendingStartDate"/> (#13927).
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public async Task PendingStartDate_ClearedByClearOrReset(bool reset)
        {
            Context.AddFakeTimeProvider();
            var comp = Context.Render<DateRangePickerImpl>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.StartMonth, new DateTime(2025, 1, 1)));
            var picker = comp.Instance;
            await comp.SelectDateAsync("15");
            picker.SelectionStart.Should().Be(new DateTime(2025, 1, 15));

            if (reset)
            {
                await comp.InvokeAsync(picker.ResetAsync);
            }
            else
            {
                await comp.InvokeAsync(() => picker.ClearAsync(close: false));
            }

            picker.SelectionStart.Should().BeNull();
            picker.DateRange.Should().BeNull();
        }

        /// <summary>
        /// Clicking a day while read-only does not set <see cref="MudDateRangePicker.PendingStartDate"/> (#13927).
        /// </summary>
        [Test]
        public async Task PendingStartDate_ReadOnlyClickDoesNotStartSelection()
        {
            Context.AddFakeTimeProvider();
            var comp = Context.Render<DateRangePickerImpl>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.StartMonth, new DateTime(2025, 1, 1)));
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.ReadOnly, true));

            await comp.SelectDateAsync("15");

            comp.Instance.SelectionStart.Should().BeNull();
            comp.Instance.DateRange.Should().BeNull();
        }

        /// <summary>
        /// A subclass overriding <see cref="MudDateRangePicker.IsDayDisabled"/> can use <see cref="MudDateRangePicker.PendingStartDate"/> to cap only the first click (#13927).
        /// </summary>
        [TestCase(12, 18)]
        [TestCase(15, 20)]
        public async Task PendingStartDate_AllowsSubclassToRestrictOnlyFirstClick(int startDay, int endDay)
        {
            Context.AddFakeTimeProvider();
            var comp = Context.Render<BookingRangePicker>(parameters => parameters
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.StartMonth, new DateTime(2025, 1, 1))
                .Add(p => p.MaxDays, 7)
                .Add(p => p.MaxDate, new DateTime(2025, 1, 20)));

            IElement Day(int day) => comp.FindAll("button.mud-picker-calendar-day:not(.mud-hidden)")
                .First(x => x.TrimmedText().Equals(day.ToString(CultureInfo.InvariantCulture)));

            Day(startDay).HasAttribute("disabled").Should().BeFalse();
            Day(15).HasAttribute("disabled").Should().BeFalse();
            Day(16).HasAttribute("disabled").Should().BeTrue();
            Day(endDay).HasAttribute("disabled").Should().BeTrue();

            await Day(startDay).ClickAsync();

            Day(16).HasAttribute("disabled").Should().BeFalse();
            Day(endDay).HasAttribute("disabled").Should().BeFalse();
            // January 19 exceeds MaxDays for a January 12 start; January 21 exceeds MaxDate for a January 15 start.
            Day(endDay + 1).HasAttribute("disabled").Should().BeTrue();

            await Day(endDay).ClickAsync();

            comp.Instance.DateRange.Should().Be(new DateRange(new DateTime(2025, 1, startDay), new DateTime(2025, 1, endDay)));
            Day(15).HasAttribute("disabled").Should().BeFalse();
            Day(16).HasAttribute("disabled").Should().BeTrue();
            Day(endDay).HasAttribute("disabled").Should().BeTrue();
        }

        [Test]
        public async Task StaticReadOnly_ShouldNotChangeDateRange()
        {
            var initialRange = new DateRange(new DateTime(2025, 6, 10), new DateTime(2025, 6, 20));
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.ReadOnly, true)
                .Add(p => p.DateRange, initialRange));
            var picker = comp.Instance;

            // Try to select different days - should be blocked by ReadOnly
            await comp.SelectDateAsync("5", firstOccurrence: true);
            await comp.SelectDateAsync("25", firstOccurrence: true);

            // DateRange should remain unchanged because ReadOnly is true
            picker.DateRange.Should().Be(initialRange);
        }

        [Test]
        public async Task SubmitAsync_WhenReadOnly_DoesNotCommitCompleteRange()
        {
            // PickerActions present means the second day click does not auto-submit, so we can build a
            // COMPLETE pending range (both dates set) and prove the ReadOnly guard - not the null guard -
            // is what blocks SubmitAsync.
            RenderFragment<MudPicker<DateTime?>> pickerActions = _ => builder => { };
            var comp = Context.Render<DateRangePickerImpl>(parameters => parameters
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.PickerActions, pickerActions));
            var picker = comp.Instance;

            await comp.InvokeAsync(() => picker.ClickDayAsync(new DateTime(2025, 6, 10)));
            await comp.InvokeAsync(() => picker.ClickDayAsync(new DateTime(2025, 6, 20)));

            // Both dates are selected but nothing is committed yet (waiting for the OK button).
            picker.DateRange.Should().BeNull();

            // Flip to ReadOnly and submit the complete pending range: the guard must block the commit.
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.ReadOnly, true));
            await comp.InvokeAsync(picker.Submit);

            picker.DateRange.Should().BeNull();
        }

        [Test]
        [SetCulture("en-US")]
        public void DateRangePicker_ShowAdjacentMonthDays_ShowsAdjacentDays()
        {
            var displayedMonth = new DateTime(2025, 3, 15);
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.StartMonth, displayedMonth)
                .Add(x => x.ShowAdjacentMonthDays, true));

            var adjacentDays = comp.FindAll("button.mud-picker-calendar-day")
                .Where(x => x.ClassList.Contains("mud-adjacent-month"))
                .ToList();

            adjacentDays.Should().NotBeEmpty();
            // Adjacent days on the outer edges of the two-month view stay visible.
            adjacentDays.Should().Contain(x => !x.ClassList.Contains("mud-hidden"));
        }

        [Test]
        [SetCulture("en-US")]
        public void DateRangePicker_ShowAdjacentMonthDays_DoesNotDuplicateBoundaryDaysAcrossPanels()
        {
            // March/April 2025: without the fix March 30-31 and April 1-5 are visible in both panels.
            var displayedMonth = new DateTime(2025, 3, 15);
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.StartMonth, displayedMonth)
                .Add(x => x.ShowAdjacentMonthDays, true));

            var panels = comp.FindAll("div.mud-picker-calendar-container");
            panels.Count.Should().Be(2);

            static List<IElement> DayButtons(IElement panel) =>
                panel.QuerySelectorAll("button.mud-picker-calendar-day").ToList();

            static bool IsAdjacent(IElement button) => button.ClassList.Contains("mud-adjacent-month");

            var firstPanel = DayButtons(panels[0]);
            var secondPanel = DayButtons(panels[1]);

            // The current-month days form a contiguous block; adjacent days only appear before/after it.
            var firstPrimaryStart = firstPanel.FindIndex(b => !IsAdjacent(b));
            var firstPrimaryEnd = firstPanel.FindLastIndex(b => !IsAdjacent(b));
            var secondPrimaryStart = secondPanel.FindIndex(b => !IsAdjacent(b));
            var secondPrimaryEnd = secondPanel.FindLastIndex(b => !IsAdjacent(b));

            // First panel: previous-month days (outer edge) stay visible, next-month days (also rendered as real days in the second panel) are hidden.
            firstPanel.Take(firstPrimaryStart).Should().OnlyContain(b => !b.ClassList.Contains("mud-hidden"));
            firstPanel.Skip(firstPrimaryEnd + 1).Should().NotBeEmpty().And.OnlyContain(b => b.ClassList.Contains("mud-hidden"));

            // Second panel: next-month days (outer edge) stay visible, previous-month days (also rendered as real days in the first panel) are hidden.
            secondPanel.Take(secondPrimaryStart).Should().NotBeEmpty().And.OnlyContain(b => b.ClassList.Contains("mud-hidden"));
            secondPanel.Skip(secondPrimaryEnd + 1).Should().OnlyContain(b => !b.ClassList.Contains("mud-hidden"));
        }

        /// <summary>
        /// Regression test for: https://github.com/MudBlazor/MudBlazor/issues/11564.
        /// The user supplied <see cref="MudComponentBase.Class"/> should style the picker's
        /// input, but must not be copied onto the adornment (the calendar icon).
        /// </summary>
        [Test]
        public void Class_IsNotAppliedToAdornment()
        {
            const string customClass = "__custom_picker_class__";

            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(p => p.Class, customClass));

            // The class is still applied to the input itself.
            comp.Find("div.mud-input").ClassList.Should().Contain(customClass);

            // But not to the adornment that holds the calendar icon.
            comp.Find("div.mud-input-adornment-end").ClassList.Should().NotContain(customClass);
        }

        [Test]
        public void Static_StartMonth_IsShownOnFirstRender()
        {
            var startMonth = new DateTime(2025, 12, 3);
            var culture = CultureInfo.GetCultureInfo("en-US");

            var comp = Context.Render<MudDateRangePicker>(ps => ps
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.StartMonth, startMonth)
                .Add(p => p.DisplayMonths, 1)
                .Add(p => p.Culture, culture)
            );

            var expectedMonthName = new DateTime(2025, 12, 1).ToString(culture.DateTimeFormat.YearMonthPattern, culture);
            comp.Find(".mud-button-month").TextContent.Trim().Should().Be(expectedMonthName);
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task PendingSelection_ParentReplacesRange_DiscardsUncommittedDates(bool complete)
        {
            RenderFragment<MudPicker<DateTime?>> actions = _ => builder => builder.AddContent(0, "OK");
            var changes = new List<DateRange>();
            var comp = Context.Render<DateRangePickerImpl>(parameters => parameters
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.StartMonth, new DateTime(2025, 1, 1))
                .Add(p => p.PickerActions, actions)
                .Add(p => p.DateRangeChanged, changes.Add));
            await comp.SelectDateAsync("10");
            if (complete)
            {
                await comp.SelectDateAsync("12");
            }

            var replacement = new DateRange(new DateTime(2025, 1, 25), new DateTime(2025, 1, 28));
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.DateRange, replacement));
            await comp.InvokeAsync(comp.Instance.Submit);

            comp.Instance.SelectionStart.Should().BeNull();
            comp.Instance.DateRange.Should().Be(replacement);
            changes.Should().BeEmpty();

            await comp.SelectDateAsync("20");
            comp.Instance.SelectionStart.Should().Be(new DateTime(2025, 1, 20));
            await comp.SelectDateAsync("22");
            await comp.InvokeAsync(comp.Instance.Submit);
            changes.Should().ContainSingle().Which.Should().Be(new DateRange(new DateTime(2025, 1, 20), new DateTime(2025, 1, 22)));
        }

        [Test]
        public async Task PendingStartDate_EqualRangeAndValidNewLimits_PreserveFirstClick()
        {
            var comp = Context.Render<DateRangePickerImpl>(parameters => parameters
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.DateRange, new DateRange(new DateTime(2025, 1, 1), new DateTime(2025, 1, 2)))
                .Add(p => p.MinDays, 3));

            await comp.SelectDateAsync("10");
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.DateRange, new DateRange(new DateTime(2025, 1, 1), new DateTime(2025, 1, 2)))
                .Add(p => p.MinDate, new DateTime(2025, 1, 10))
                .Add(p => p.MaxDate, new DateTime(2025, 1, 12)));

            comp.Instance.SelectionStart.Should().Be(new DateTime(2025, 1, 10));
            await comp.SelectDateAsync("12");
            comp.Instance.DateRange.Should().Be(new DateRange(new DateTime(2025, 1, 10), new DateTime(2025, 1, 12)));
        }

        [TestCase(true, false)]
        [TestCase(false, false)]
        [TestCase(true, true)]
        [TestCase(false, true)]
        public async Task PendingSelection_LimitsExcludeEitherEndpoint_DiscardsSelection(bool minimum, bool complete)
        {
            RenderFragment<MudPicker<DateTime?>> actions = _ => builder => builder.AddContent(0, "OK");
            var comp = Context.Render<DateRangePickerImpl>(parameters => parameters
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.StartMonth, new DateTime(2025, 1, 1))
                .Add(p => p.PickerActions, actions));

            await comp.SelectDateAsync("10");
            if (complete)
            {
                await comp.SelectDateAsync("20");
            }

            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.MinDate, minimum ? new DateTime(2025, 1, 15) : null)
                .Add(p => p.MaxDate, minimum ? null : new DateTime(2025, 1, complete ? 15 : 6)));
            await comp.InvokeAsync(comp.Instance.Submit);
            comp.Instance.DateRange.Should().BeNull();
            comp.Instance.SelectionStart.Should().BeNull();

            await comp.SelectDateAsync(minimum ? "21" : "4");
            comp.Instance.SelectionStart.Should().Be(new DateTime(2025, 1, minimum ? 21 : 4));
        }

        [Test]
        [CancelAfter(20000)]
        public async Task SubmitAsync_EarlierCallbackCompletes_DoesNotClearNextStart()
        {
            var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var token = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
            var changes = new List<DateRange>();
            var comp = Context.Render<DateRangePickerImpl>(parameters => parameters
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.StartMonth, new DateTime(2025, 1, 1))
                .Add(p => p.DateRangeChanged, async range =>
                {
                    changes.Add(range);
                    entered.TrySetResult();
                    await release.Task.WaitAsync(token);
                }));

            await comp.SelectDateAsync("10");
            var first = comp.SelectDateAsync("12");
            await entered.Task.WaitAsync(token);
            await comp.SelectDateAsync("17");
            release.SetResult();
            await first;

            comp.Instance.SelectionStart.Should().Be(new DateTime(2025, 1, 17));
            await comp.SelectDateAsync("20");
            changes.Should().Equal(new DateRange(new DateTime(2025, 1, 10), new DateTime(2025, 1, 12)),
                new DateRange(new DateTime(2025, 1, 17), new DateTime(2025, 1, 20)));
        }

        [Test]
        public async Task RangeText_ParentReplacesRangeDuringChange_DoesNotRestoreEarlierText()
        {
            var replacement = new DateRange(new DateTime(2025, 1, 20), new DateTime(2025, 1, 25));
            var changes = new List<string>();
            IRenderedComponent<MudDateRangePicker> picker = null;
            picker = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(p => p.Editable, true)
                .Add(p => p.Culture, CultureInfo.InvariantCulture)
                .Add(p => p.DateFormat, "yyyy-MM-dd")
                .Add(p => p.DateRange, new DateRange(new DateTime(2025, 1, 10), new DateTime(2025, 1, 14)))
                .Add(p => p.TextChanged, changes.Add)
                .Add(p => p.DateRangeChanged, _ => picker!.SetParametersAndRenderAsync(p => p.Add(x => x.DateRange, replacement))));
            changes.Clear();

            await picker.FindAll("input")[0].ChangeAsync("");

            var text = RangeUtility.Join("2025-01-20", "2025-01-25");
            picker.Instance.DateRange.Should().Be(replacement);
            picker.Instance.Text.Should().Be(text);
            changes.Should().Equal(text);
        }

        [Test]
        public async Task PendingStartDate_ParentRerenderPreservesAPredicateThatRestrictsTheEnd()
        {
            DateRangePickerImpl picker = null;
            var comp = Context.Render<DateRangePickerImpl>(parameters => parameters
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.StartMonth, new DateTime(2025, 1, 1))
                .Add(p => p.IsDateDisabledFunc, date => date <= picker?.SelectionStart));
            picker = comp.Instance;

            await comp.SelectDateAsync("10");
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Label, "Booking"));

            picker.SelectionStart.Should().Be(new DateTime(2025, 1, 10));
            await comp.SelectDateAsync("17");
            picker.DateRange.Should().Be(new DateRange(new DateTime(2025, 1, 10), new DateTime(2025, 1, 17)));
        }

        [TestCase(false)]
        [TestCase(true)]
        [CancelAfter(20000)]
        public async Task StaticPicker_ApplyDoesNotDiscardASelectionStartedDuringTheCallback(bool complete)
        {
            var token = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
            var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            RenderFragment<MudPicker<DateTime?>> actions = _ => builder => builder.AddContent(0, "OK");
            var changes = new List<DateRange>();
            var comp = Context.Render<DateRangePickerImpl>(parameters => parameters
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.PickerActions, actions)
                .Add(p => p.StartMonth, new DateTime(2025, 1, 1))
                .Add(p => p.DateRangeChanged, async range =>
                {
                    changes.Add(range);
                    entered.TrySetResult();
                    await release.Task.WaitAsync(token);
                }));

            await comp.SelectDateAsync("10");
            await comp.SelectDateAsync("12");
            var applying = comp.InvokeAsync(() => comp.Instance.CloseAsync());
            await entered.Task.WaitAsync(token);
            await comp.SelectDateAsync("17");
            if (complete)
            {
                await comp.SelectDateAsync("20");
            }

            release.SetResult();
            await applying;
            if (!complete)
            {
                await comp.SelectDateAsync("20");
            }

            await comp.InvokeAsync(() => comp.Instance.CloseAsync());
            changes.Should().Equal(new DateRange(new DateTime(2025, 1, 10), new DateTime(2025, 1, 12)),
                new DateRange(new DateTime(2025, 1, 17), new DateTime(2025, 1, 20)));
        }

        [TestCase(3, 7, true, false)]
        [TestCase(12, 15, false, false)]
        [TestCase(11, 11, false, true)]
        public async Task PendingSelection_ApplyUsesCurrentDayCount(int min, int max, bool countDisabled, bool valid)
        {
            RenderFragment<MudPicker<DateTime?>> actions = _ => builder => builder.AddContent(0, "OK");
            var comp = Context.Render<DateRangePickerImpl>(parameters => parameters
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.StartMonth, new DateTime(2025, 1, 1))
                .Add(p => p.PickerActions, actions)
                .Add(p => p.AllowDisabledDatesInCount, countDisabled));

            await comp.SelectDateAsync("20");
            await comp.SelectDateAsync("10");
            await comp.SetParametersAndRenderAsync(parameters => parameters
                .Add(p => p.MinDays, min)
                .Add(p => p.MaxDays, max));
            await comp.InvokeAsync(comp.Instance.Submit);

            comp.Instance.DateRange.Should().Be(valid ? new DateRange(new DateTime(2025, 1, 10), new DateTime(2025, 1, 20)) : null);
        }

        [Test]
        [CancelAfter(20000)]
        public async Task AutoClose_PreviousDelayDoesNotCloseReopenedPicker()
        {
            var time = Context.AddFakeTimeProvider();
            var provider = Context.Render<MudPopoverProvider>();
            var closed = 0;
            var comp = Context.Render<DateRangePickerImpl>(parameters => parameters
                .Add(p => p.StartMonth, new DateTime(2025, 1, 1))
                .Add(p => p.ClosingDelay, 100)
                .Add(p => p.PickerClosed, () => closed++));

            await comp.InvokeAsync(comp.Instance.OpenAsync);
            await provider.SelectDateAsync("10");
            var selecting = provider.SelectDateAsync("12");
            await comp.WaitForAssertionAsync(() => comp.Instance.DateRange.Should().NotBeNull());
            await comp.InvokeAsync(() => comp.Instance.CloseAsync(false));
            await comp.InvokeAsync(comp.Instance.OpenAsync);
            await comp.InvokeAsync(() => time.Advance(TimeSpan.FromMilliseconds(100)));
            await selecting.WaitAsync(NUnit.Framework.TestContext.CurrentContext.CancellationToken);

            closed.Should().Be(1);
            provider.FindAll(".mud-popover-open").Should().ContainSingle();
        }

        [Test]
        [CancelAfter(20000)]
        public async Task SubmitAsync_ParentReplacesRangeDuringCallback_ReportsReplacementTextOnce()
        {
            var token = NUnit.Framework.TestContext.CurrentContext.CancellationToken;
            var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var changes = new List<string>();
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(p => p.PickerVariant, PickerVariant.Static)
                .Add(p => p.StartMonth, new DateTime(2025, 1, 1))
                .Add(p => p.DateFormat, "yyyy-MM-dd")
                .Add(p => p.TextChanged, changes.Add)
                .Add(p => p.DateRangeChanged, async _ =>
                {
                    entered.SetResult();
                    await release.Task.WaitAsync(token);
                }));

            await comp.SelectDateAsync("10");
            var selecting = comp.SelectDateAsync("12");
            await entered.Task.WaitAsync(token);
            var replacement = new DateRange(new DateTime(2025, 1, 20), new DateTime(2025, 1, 25));
            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.DateRange, replacement));
            release.SetResult();
            await selecting;

            comp.Instance.DateRange.Should().Be(replacement);
            changes.Should().Equal(RangeUtility.Join("2025-01-20", "2025-01-25"));
        }

        private sealed class DateRangePickerImpl : MudDateRangePicker
        {
            public DateTime? SelectionStart => PendingStartDate;

            public DateTime StartOfMonth() => GetCalendarStartOfMonth();

            public Task ClickDayAsync(DateTime date) => OnDayClickedAsync(date);

            public Task Submit() => SubmitAsync();
        }

        private sealed class BookingRangePicker : MudDateRangePicker
        {
            private DateTime LatestStart { get; } = new(2025, 1, 15);

            protected override bool IsDayDisabled(DateTime date) => base.IsDayDisabled(date) || (PendingStartDate is null && date > LatestStart);
        }

        /// <summary>
        /// Both range inputs link to the error text when the picker is invalid.
        /// </summary>
        [Test]
        public async Task DateRangePicker_ShouldLinkInputsToErrorText()
        {
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(p => p.ErrorId, "range-error")
                .Add(p => p.ErrorText, "Invalid range"));

            comp.FindAll("input").Should().OnlyContain(input => !input.HasAttribute("aria-invalid"));

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(p => p.Error, true));

            var inputs = comp.FindAll("input");
            inputs.Count.Should().Be(2);
            inputs.Should().OnlyContain(input => input.GetAttribute("aria-invalid") == "true");
            inputs.Should().OnlyContain(input => input.GetAttribute("aria-describedby") == "range-error");
            comp.Find("#range-error").TextContent.Trim().Should().Be("Invalid range");
        }

        /// <summary>
        /// Clicking the second month's title opens the month view on that month's year in the culture's calendar.
        /// </summary>
        [Test]
        public async Task SecondMonthTitleClick_UsesCultureCalendar()
        {
            var culture = CultureInfo.GetCultureInfo("fa-IR");
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(x => x.Culture, culture)
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.StartMonth, new DateTime(1403, 12, 1, culture.Calendar)));

            await comp.FindAll("button.mud-button-month")[1].ClickAsync();

            comp.Instance.PickerMonth.Should().Be(new DateTime(1404, 1, 1, culture.Calendar));
        }

        /// <summary>
        /// Picking a year keeps the month of the culture's calendar.
        /// </summary>
        [Test]
        public async Task YearClick_UsesCultureCalendar()
        {
            var culture = CultureInfo.GetCultureInfo("fa-IR");
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(x => x.Culture, culture)
                .Add(x => x.PickerVariant, PickerVariant.Static)
                .Add(x => x.OpenTo, OpenTo.Year)
                .Add(x => x.StartMonth, new DateTime(1403, 1, 1, culture.Calendar)));

            await comp.FindAll("div.mud-picker-year").First(x => x.TrimmedText() == "1404").ClickAsync();

            comp.Instance.PickerMonth.Should().Be(new DateTime(1404, 1, 1, culture.Calendar));
        }

        /// <summary>
        /// A culture assigned after the range, or changed later, re-formats both inputs.
        /// </summary>
        [Test]
        public async Task Culture_AfterDateRange_FormatsText()
        {
            var comp = Context.Render<MudDateRangePicker>(parameters => parameters
                .Add(x => x.DateRange, new DateRange(new DateTime(2026, 12, 15), new DateTime(2026, 12, 20)))
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("de-DE")));

            comp.FindAll("input").Select(x => x.GetAttribute("value")).Should().Equal("15.12.2026", "20.12.2026");

            await comp.SetParametersAndRenderAsync(parameters => parameters.Add(x => x.Culture, CultureInfo.GetCultureInfo("en-US")));

            comp.FindAll("input").Select(x => x.GetAttribute("value")).Should().Equal("12/15/2026", "12/20/2026");
        }
    }
    public static class DatePickerRenderedFragmentExtensions
    {
        public static Task SelectDateAsync(this IRenderedComponent<IComponent> comp, string day, bool firstOccurrence = true)
        {
            return comp.InvokeAsync(async () => await comp.ValidateSelection(day, firstOccurrence).ClickAsync());
        }

        private static IElement ValidateSelection(this IRenderedComponent<IComponent> comp, string day, bool firstOccurrence)
        {
            var matchingDays = comp.FindAll("button.mud-picker-calendar-day")
                       .Where(x => !x.ClassList.Contains("mud-hidden") && x.TrimmedText().Equals(day))
                       .ToList();

            Assert.That(matchingDays.Count != 0, $"Invalid day ({day}) selected");

            if (!firstOccurrence)
            {
                Assert.That(matchingDays.Count == 2, $"Only one instance of date ({day}) found");
            }

            var selectedDate = matchingDays[firstOccurrence ? 0 : 1];

            Assert.That(!selectedDate.IsDisabled(), $"Selected date ({day}) is disabled");

            return selectedDate;
        }
    }
}
