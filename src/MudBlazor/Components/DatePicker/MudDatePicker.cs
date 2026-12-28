using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor.Extensions;
using MudBlazor.Utilities;

namespace MudBlazor
{
    /// <summary>
    /// Selects a single date from a calendar shown in a drop-down, dialog, or inline.
    /// </summary>
    /// <seealso cref="MudDateRangePicker" />
    /// <seealso cref="MudTimePicker" />
    public class MudDatePicker : MudBaseDatePicker
    {
        private DateTime? _selectedDate;
        private DateTimeKind? _dateKind;

        /// <summary>
        /// Occurs when the <see cref="Date"/> has changed.
        /// </summary>
        /// <remarks>
        /// Not raised when the parent assigns <see cref="Date"/>.
        /// </remarks>
        [Parameter]
        public EventCallback<DateTime?> DateChanged { get; set; }

        /// <summary>
        /// The currently selected date.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Data)]
        public DateTime? Date
        {
            get => _value;
            // Assigning Date from the parameter is programmatic, not user interaction. Pass the suppression
            // as an explicit argument (NOT an instance flag) so it cannot leak across the awaits inside
            // SetDateAsync into a concurrent user calendar pick on Blazor Server (PR #13328 review).
            set => SetDateAsync(value, updateValue: true, forceUpdate: false, suppressInteraction: true).CatchAndLog();
        }

        private DateTimeOffset _lastSetTime = DateTimeOffset.MinValue;
        private const int DebounceTimeoutMs = 100;

        protected Task SetDateAsync(DateTime? date, bool updateValue)
            => SetDateAsync(date, updateValue, false);

        protected async Task SetDateAsync(DateTime? date, bool updateValue, bool forceUpdate, bool suppressInteraction = false)
        {
            // Picks and typed dates come back Unspecified, so they take the Kind of the last accepted date, which outlives a clear (#3321).
            // A date the parent assigns takes the current value's Kind, as before.
            var kind = suppressInteraction ? _value?.Kind : _dateKind;
            if (date is { Kind: DateTimeKind.Unspecified } && kind is { } k)
            {
                date = DateTime.SpecifyKind(date.Value, k);
            }

            var now = TimeProvider.GetUtcNow();
            var isSameDate = _value == date && _value?.Kind == date?.Kind;

            /* See #7866 for more details
             * When the date is set in the UI, this method gets called with the same value multiple time. This guard
             * debounces the value to the same value in a short time frame is ignored. The debounce is ignored if
             * forceUpdate is true
             */
            if (isSameDate && (now - _lastSetTime).TotalMilliseconds < DebounceTimeoutMs && !forceUpdate)
            {
                return;
            }

            _lastSetTime = now;

            // When the _value is null and an invalid date is entered into the UI, the data value passed to this method
            // will be null. We need to check if the text has been set my the user and if so handle tha validation
            // without this the UI doesn't display a validation error correctly
            // Empty text is not user input that failed to convert, so it must not re-enter this branch.
            // A clear-button click empties the text before ClearAsync runs, so re-entering would overwrite Text with null once the debounce window above had closed.
            // That would leave the observable result dependent on the wall clock.
            // Only the user can produce text the converter rejects, so the programmatic parameter write is excluded too.
            // Blazor runs the Date setter on every render, even when the parent supplies the same value, so leaving it in
            // let any unrelated re-render mid-typing (a form's bound Errors, for instance) wipe the half-typed date (#13887).
            if (!isSameDate || (date is null && !suppressInteraction && !string.IsNullOrEmpty(Text)))
            {
                if (!suppressInteraction)
                {
                    Touched = true;
                }

                HighlightedDate = date;

                if (date is not null && IsDateDisabledFunc(date.Value.Date))
                {
                    await SetTextAsync(null, false);
                    return;
                }

                if (date is not null)
                    PickerMonth = new DateTime(GetCulture().Calendar.GetYear(date.Value),
                        GetCulture().Calendar.GetMonth(date.Value),
                        1,
                        GetCulture().Calendar);

                _value = date;
                if (date is not null)
                {
                    _dateKind = date.Value.Kind;
                }

                var textChanged = false;
                if (updateValue)
                {
                    ResetConverterErrors();
                    textChanged = StoreText(ConvertSet(_value));
                }

                // The parent already knows a date it assigned, so only changes made in the picker are reported back.
                if (!suppressInteraction)
                {
                    await DateChanged.InvokeAsync(_value);
                }
                if (textChanged)
                {
                    await TextChanged.InvokeAsync(Text);
                }
                await BeginValidateAsync();
                if (!suppressInteraction)
                {
                    FieldChanged(_value);
                }
            }
            else if (forceUpdate)
            {
                // If the field is quickly cleared after an error: just reset and resubmit.
                ResetConverterErrors();
                await BeginValidateAsync();
            }
        }

        protected override Task DateFormatChangedAsync(string? newFormat)
        {
            Touched = true;
            return SetTextAsync(ConvertSet(_value), false);
        }

        internal override Task FormatTextForCultureAsync() => SetTextAsync(ConvertSet(_value), false);

        protected override Task StringValueChangedAsync(string? value)
        {
            Touched = true;
            var hadConversionError = ConversionError;
            var date = ConvertGet(value);
            // Update the date property (without updating back the Value property)
            // If the date had a conversion error and is now null or empty forceUpdate is true
            return SetDateAsync(date, false, forceUpdate: string.IsNullOrEmpty(value) && hadConversionError);
        }

        private protected override bool IsDaySelected(DateTime day) => (_selectedDate ?? Date)?.Date == day;

        protected override string GetDayClasses(int month, DateTime day)
        {
            var b = new CssBuilder("mud-day");
            b.AddClass(AdditionalDateClassesFunc?.Invoke(day) ?? string.Empty);
            b.AddClass("mud-adjacent-month", IsAdjacentMonthDay(month, day));
            if (IsHiddenAdjacentMonthDay(month, day))
                return b.AddClass("mud-hidden").Build();
            if ((Date?.Date == day && _selectedDate == null) || _selectedDate?.Date == day)
                return b.AddClass("mud-selected").AddClass($"mud-theme-{Color.ToStringFast(true)}").Build();
            if (day == TimeProvider.GetLocalNow().Date)
                return b.AddClass("mud-current mud-button-outlined")
                        .AddClass(
                            $"mud-button-outlined-{Color.ToStringFast(true)} mud-{Color.ToStringFast(true)}-text")
                        .Build();
            return b.Build();
        }

        protected override async Task OnDayClickedAsync(DateTime dateTime)
        {
            if (GetReadOnlyState())
                return;
            await FocusAsync();
            _selectedDate = dateTime;
            if (PickerActions == null || AutoClose || PickerVariant == PickerVariant.Static)
            {
                await SubmitAsync();

                if (PickerVariant != PickerVariant.Static)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(ClosingDelay), TimeProvider);
                    await CloseAsync(false);
                }
            }
        }

        /// <summary>
        /// user clicked on a month
        /// </summary>
        /// <param name="month"></param>
        protected override async Task OnMonthSelectedAsync(DateTime month)
        {
            if (GetReadOnlyState())
                return;
            await FocusAsync();
            var nextView = GetNextView();
            PickerMonth = nextView == OpenTo.Date ? GetFirstMonthKeepingColumn(month) : month;
            if (nextView == null)
            {
                var culture = GetCulture();
                var calendar = culture.Calendar;
                _selectedDate = _selectedDate.HasValue
                    ?
                    //everything has to be set because a value could already defined -> fix values can be ignored as they are set in submit anyway
                    new DateTime(
                        calendar.GetYear(month),
                        calendar.GetMonth(month),
                        // The arrow keys can have moved to a month that is longer than the clicked one.
                        Math.Min(calendar.GetDayOfMonth(_selectedDate.Value), calendar.GetDaysInMonth(calendar.GetYear(month), calendar.GetMonth(month))),
                        calendar.GetHour(_selectedDate.Value),
                        calendar.GetMinute(_selectedDate.Value),
                        calendar.GetSecond(_selectedDate.Value),
                        (int)calendar.GetMilliseconds(_selectedDate.Value),
                        calendar,
                        _selectedDate.Value.Kind)
                    //We can assume day here, as it was not set yet. If a fix value is set, it will be overridden in Submit
                    : new DateTime(calendar.GetYear(month),
                        calendar.GetMonth(month),
                        1,
                        calendar);
                await SubmitAndCloseAsync();
            }
            else
            {
                CurrentView = (OpenTo)nextView;
            }
        }

        /// <summary>
        /// user clicked on a year
        /// </summary>
        /// <param name="year"></param>
        protected override async Task OnYearClickedAsync(int year)
        {
            if (GetReadOnlyState() || IsFixedDayMissing(year))
                return;
            await FocusAsync();
            var current = GetMonthStart(0);
            var culture = GetCulture();
            var calendar = culture.Calendar;
            PickerMonth = new DateTime(year, calendar.GetMonth(current), 1, calendar);
            var nextView = GetNextView();
            if (nextView == null)
            {
                _selectedDate = _selectedDate.HasValue
                    ?
                    //everything has to be set because a value could already defined -> fix values can be ignored as they are set in submit anyway
                    new DateTime(
                        year,
                        calendar.GetMonth(_selectedDate.Value),
                        calendar.GetDayOfMonth(_selectedDate.Value),
                        calendar.GetHour(_selectedDate.Value),
                        calendar.GetMinute(_selectedDate.Value),
                        calendar.GetSecond(_selectedDate.Value),
                        (int)calendar.GetMilliseconds(_selectedDate.Value),
                        calendar,
                        _selectedDate.Value.Kind)
                    //We can assume month and day here, as they were not set yet
                    : new DateTime(year, 1, 1, calendar);
                await SubmitAndCloseAsync();
            }
            else
            {
                CurrentView = (OpenTo)nextView;
            }
        }

        protected override Task OnOpenedAsync()
        {
            ReturnToDate();

            return base.OnOpenedAsync();
        }

        private void ReturnToDate()
        {
            _selectedDate = null;
            // Start the keyboard from the selected date, not from a day left highlighted when the popup last closed without picking it.
            // Show that date's month too, since Shift+Arrow may have left the calendar on another one.
            if (Date is { } date && HighlightedDate != date)
            {
                HighlightedDate = date;
                PickerMonth = date.StartOfMonth(GetCulture());
            }
        }

        // With no day selected there is nothing to step from, so the first arrow key enters the month at its first or last day.
        private bool HasSelectedDay => _selectedDate != null || Date != null;

        protected internal override async Task SubmitAsync()
        {
            if (GetReadOnlyState())
                return;
            if (_selectedDate == null)
                return;
            if (IsSelectionDisabled())
            {
                // Forget the disabled day, so the closed picker doesn't hold on to it.
                ReturnToDate();
                return;
            }

            if (FixYear.HasValue || FixMonth.HasValue || FixDay.HasValue)
            {
                var culture = GetCulture();
                var calendar = culture.Calendar;
                _selectedDate = new DateTime(FixYear ?? calendar.GetYear(_selectedDate.Value),
                    FixMonth ?? calendar.GetMonth(_selectedDate.Value),
                    FixDay ?? calendar.GetDayOfMonth(_selectedDate.Value),
                    calendar.GetHour(_selectedDate.Value),
                    calendar.GetMinute(_selectedDate.Value),
                    calendar.GetSecond(_selectedDate.Value),
                    (int)calendar.GetMilliseconds(_selectedDate.Value),
                    calendar);
            }

            // Keyboard navigation preserves HighlightedDate's Kind, so align with _dateKind if Date's Kind changed before submit.
            if (_dateKind is { } kind)
            {
                _selectedDate = DateTime.SpecifyKind(_selectedDate.Value, kind);
            }

            await SetDateAsync(_selectedDate, true);
            _selectedDate = null;
        }

        /// <inheritdoc />
        public override async Task ClearAsync(bool close = true)
        {
            _selectedDate = null;
            await SetDateAsync(null, true);

            if (AutoClose)
            {
                await CloseAsync(false);
            }
        }

        protected override async Task ResetValueAsync()
        {
            // The base reset raises DateChanged only through the input field, which a static picker doesn't have, so clear through ClearAsync first.
            await ClearAsync();
            // The base reset still clears the input field, even inside the debounce window that ClearAsync is subject to, and puts Touched back to false.
            await base.ResetValueAsync();
            // Clearing keeps the month the user was looking at, but a reset should reopen the calendar where an empty picker starts.
            ResetCalendarToStart();
        }

        protected override string GetTitleDateString()
        {
            return FormatTitleDate(_selectedDate ?? Date);
        }

        protected override DateTime GetCalendarStartOfMonth()
        {
            var date = StartMonth ?? Date ?? HighlightedDate ?? TimeProvider.GetLocalNow().Date;
            return date.StartOfMonth(GetCulture());
        }

        protected override int GetCalendarYear(DateTime yearDate)
        {
            if (FixYear.HasValue)
            {
                return FixYear.Value;
            }

            var date = Date ?? TimeProvider.GetLocalNow().Date;
            var diff = GetCulture().Calendar.GetYear(date) - GetCulture().Calendar.GetYear(yearDate);
            var calenderYear = GetCulture().Calendar.GetYear(date);
            return calenderYear - diff;
        }

        //To be completed on next PR
        protected internal override async Task OnHandleKeyDownAsync(KeyboardEventArgs args)
        {
            if (GetDisabledState() || GetReadOnlyState())
                return;
            await base.OnHandleKeyDownAsync(args);
            // The days and months run right to left in an RTL calendar, so ArrowLeft moves forward there.
            var key = args.Key switch
            {
                "ArrowLeft" when CalendarRightToLeft => "ArrowRight",
                "ArrowRight" when CalendarRightToLeft => "ArrowLeft",
                var other => other,
            };

            if (Open && key is "ArrowRight" or "ArrowLeft" or "ArrowUp" or "ArrowDown")
                MoveHighlightIntoView();

            switch (key)
            {
                case "ArrowRight":
                    if (!Open)
                        break;
                    if (args.ShiftKey && CurrentView is OpenTo.Date or OpenTo.Month)
                    {
                        MoveToNextMonth();
                        PickerMonth = HighlightedDate!.Value.StartOfMonth(GetCulture());
                    }
                    else
                        switch (CurrentView)
                        {
                            case OpenTo.Date:
                                var currentDay = HighlightedDate ?? GetMonthStart(0);
                                var newDay = currentDay.AddDays(1);
                                // move to first day of current month when we overflow to next month
                                if (LeavesMonth(currentDay, 1) || !HasSelectedDay)
                                    newDay = currentDay.StartOfMonth(GetCulture());
                                HighlightedDate = _selectedDate = newDay;
                                break;
                            case OpenTo.Month:
                                MoveToNextMonth();
                                break;
                        }
                    break;
                case "ArrowLeft":
                    if (!Open)
                        break;
                    if (args.ShiftKey && CurrentView is OpenTo.Date or OpenTo.Month)
                    {
                        MoveToPreviousMonth();
                        PickerMonth = HighlightedDate!.Value.StartOfMonth(GetCulture());
                    }
                    else
                        switch (CurrentView)
                        {
                            case OpenTo.Date:
                                var currentDay = HighlightedDate ?? GetMonthStart(0);
                                var newDay = currentDay.AddDays(-1);
                                // move to last day of current month when we overflow to previous month
                                if (LeavesMonth(currentDay, -1) || !HasSelectedDay)
                                    newDay = currentDay.EndOfMonth(GetCulture());
                                HighlightedDate = _selectedDate = newDay;
                                break;
                            case OpenTo.Month:
                                MoveToPreviousMonth();
                                break;
                        }
                    break;
                case "ArrowUp":
                    if (!Open)
                    {
                        // While an editable picker is closed, its arrow keys belong to the text box.
                        if (!Editable)
                            await OpenFromKeyboardAsync();
                    }
                    else if (args.AltKey)
                    {
                        await CloseAsync(false);
                    }
                    else if (args.ShiftKey && CurrentView is OpenTo.Month or OpenTo.Date)
                    {
                        MoveToPreviousYear();
                        PickerMonth = HighlightedDate!.Value.StartOfMonth(GetCulture());
                    }
                    else
                    {
                        switch (CurrentView)
                        {
                            case OpenTo.Year:
                                MoveToPreviousYear();
                                break;
                            case OpenTo.Month:
                                MoveToPreviousMonth(3);
                                break;
                            case OpenTo.Date:
                                var currentDay = HighlightedDate ?? GetMonthStart(0);
                                var newDay = currentDay.AddDays(-7);
                                // move to last same week day of current month when we overflow to previous month
                                if (LeavesMonth(currentDay, -7) || !HasSelectedDay)
                                {
                                    newDay = currentDay.LastWeekDayOfMonth(currentDay.DayOfWeek, GetCulture());
                                }

                                HighlightedDate = _selectedDate = newDay;
                                break;
                        }
                    }

                    break;
                case "ArrowDown":
                    if (!Open)
                    {
                        // An editable picker keeps its plain arrow keys, so it opens on Alt+ArrowDown, as in the APG combobox pattern.
                        if (!Editable || args.AltKey)
                            await OpenFromKeyboardAsync();
                    }
                    else if (args.ShiftKey && CurrentView is OpenTo.Month or OpenTo.Date)
                    {
                        MoveToNextYear();
                        PickerMonth = HighlightedDate!.Value.StartOfMonth(GetCulture());
                    }
                    else
                    {
                        switch (CurrentView)
                        {
                            case OpenTo.Year:
                                MoveToNextYear();
                                break;
                            case OpenTo.Month:
                                MoveToNextMonth(3);
                                break;
                            case OpenTo.Date:
                                var currentDay = HighlightedDate ?? GetMonthStart(0);
                                var newDay = currentDay.AddDays(7);
                                // move to same week day of beginning of current month when we overflow to next month
                                if (LeavesMonth(currentDay, 7) || !HasSelectedDay)
                                    newDay = currentDay.FirstWeekDayOfMonth(currentDay.DayOfWeek, GetCulture());
                                HighlightedDate = _selectedDate = newDay;
                                break;
                        }
                    }

                    break;
                case "Backspace":
                    // A closed picker has no view to step back from, and closing it again would raise PickerClosed.
                    if (!Open)
                        break;
                    var previousView = GetPreviousView();
                    if (previousView != null)
                    {
                        CurrentView = (OpenTo)previousView;
                        if (CurrentView == OpenTo.Year)
                            // there is second render when opening with enter unlike with mouse click, which resets scroll to
                            // beginning of list, so reset the flag again
                            _scrollToYearAfterRender = true;
                    }
                    else
                        await ReturnDateBackUpAsync();

                    break;
                case "Enter":
                case "NumpadEnter":
                    if (!Open)
                    {
                        await OpenFromKeyboardAsync();
                    }
                    else
                    {
                        await CommitView();
                    }

                    break;
                case " ":
                    if (!Editable)
                    {
                        if (!Open)
                        {
                            await OpenFromKeyboardAsync();
                        }
                        else if (!IsSelectionDisabled())
                        {
                            await SubmitAsync();
                            await CloseAsync();
                            _inputReference?.SetTextAsync(Text);
                        }
                    }

                    break;
            }

            StateHasChanged();
        }

        private async Task OpenFromKeyboardAsync()
        {
            await OpenAsync();
            if (CurrentView == OpenTo.Year)
                // there is second render when opening with a key unlike with mouse click, which resets scroll to
                // beginning of list, so reset the flag again
                _scrollToYearAfterRender = true;
        }

        private async Task CommitView()
        {
            switch (CurrentView)
            {
                case OpenTo.Date:
                    if (GetDayToCommit() is { } day && !IsPickDisabled(day, OpenTo.Date))
                    {
                        // Keep the keyboard highlight in sync with the day being committed.
                        HighlightedDate = day;
                        await OnDayClickedAsync(day);
                    }
                    break;
                case OpenTo.Year:
                    if (HighlightedDate != null)
                        await OnYearClickedAsync(GetCulture().Calendar.GetYear(HighlightedDate.Value));
                    break;
                case OpenTo.Month:
                    if (HighlightedDate != null && !IsPickDisabled(HighlightedDate.Value, OpenTo.Month))
                        await OnMonthSelectedAsync(HighlightedDate.Value.StartOfMonth(GetCulture()));
                    break;
                default:
                    await SubmitAsync();
                    _inputReference?.SetTextAsync(Text);
                    await CloseAsync();
                    break;
            }
        }

        // An empty picker visually marks today, even though its initial keyboard highlight is the first day of the month.
        private DateTime? GetDayToCommit()
        {
            // A click with picker actions selects a day without moving the keyboard highlight.
            if (_selectedDate is not null)
                return _selectedDate;

            // A typed or already selected date must take precedence over today's date.
            if (Date is not null)
                return HighlightedDate;

            var today = TimeProvider.GetLocalNow().Date;
            var isShown = today >= GetMonthStart(0) && today <= GetMonthStart(DisplayMonths - 1).EndOfMonth(GetCulture());
            return isShown ? today : null;
        }

        // The arrow keys also reach disabled days and months, which a click can't pick, so picking the highlighted one checks here.
        private bool IsPickDisabled(DateTime date, OpenTo view)
        {
            var culture = GetCulture();
            var calendar = culture.Calendar;
            // A year picker ignores day limits but still needs a date the calendar can represent.
            if (view == OpenTo.Year)
                return IsFixedDayMissing(calendar.GetYear(date));

            // The fixed year and month replace those of the picked date, which can be outside the limits itself.
            if (FixMonth is { } month)
                date = calendar.AddMonths(date, month - calendar.GetMonth(date));
            if (FixYear is { } year)
                date = calendar.AddYears(date, year - calendar.GetYear(date));

            return view switch
            {
                OpenTo.Date => IsDayDisabled(date.Date),
                OpenTo.Month => IsMonthDisabled(date.StartOfMonth(culture)),
                _ => false,
            };
        }

        // A fixed day such as February 29 does not exist in every year.
        private bool IsFixedDayMissing(int year)
        {
            if (FixMonth is not { } month || FixDay is not { } day)
                return false;

            var calendar = GetCulture().Calendar;
            return month > calendar.GetMonthsInYear(year) || day > calendar.GetDaysInMonth(year, month);
        }

        private bool IsSelectionDisabled()
        {
            if (_selectedDate is not { } date)
                return false;

            // A month or year picker ends in that view, and its fixed or first day can be outside the limits of a month or year that is enabled.
            // Closing before the last view picks a whole date, or a month with FixDay.
            var view = GetNextView() is null ? CurrentView : FixDay.HasValue ? OpenTo.Month : OpenTo.Date;
            return IsPickDisabled(date, view);
        }

        // A month of the culture's calendar can start in the middle of a Gregorian month.
        // The calendar can't tell the month of a day past its supported range, so this only looks at the current month.
        private bool LeavesMonth(DateTime date, int days)
        {
            var calendar = GetCulture().Calendar;
            var day = calendar.GetDayOfMonth(date) + days;
            return day < 1 || day > calendar.GetDaysInMonth(calendar.GetYear(date), calendar.GetMonth(date), calendar.GetEra(date));
        }

        private void MoveToNextMonth(int numberOfMonths = 1) => MoveMonth(numberOfMonths);

        private void MoveToPreviousMonth(int numberOfMonths = 1) => MoveMonth(-numberOfMonths);

        private void MoveMonth(int monthOffset)
        {
            if (FixMonth != null)
                return;
            var calendar = GetCulture().Calendar;
            var currentMonth = HighlightedDate ?? GetMonthStart(0);
            var era = calendar.GetEra(currentMonth);
            var year = calendar.GetYear(currentMonth);
            var month = calendar.GetMonth(currentMonth);
            var day = calendar.GetDayOfMonth(currentMonth);
            var monthsInYear = calendar.GetMonthsInYear(year, era);
            var targetMonth = ((((month - 1 + monthOffset) % monthsInYear) + monthsInYear) % monthsInYear) + 1;
            var daysInTargetMonth = calendar.GetDaysInMonth(year, targetMonth, era);

            // Keep the time and kind, as day and year navigation do.
            var target = calendar.ToDateTime(year, targetMonth, Math.Min(day, daysInTargetMonth), 0, 0, 0, 0, era);
            HighlightedDate = _selectedDate = DateTime.SpecifyKind(target + currentMonth.TimeOfDay, currentMonth.Kind);
        }

        // The header buttons change the shown month or year without moving the keyboard highlight.
        // Without this, the next arrow key would step from a day or month that isn't on screen.
        private void MoveHighlightIntoView()
        {
            if (HighlightedDate is not { } highlight)
                return;
            var culture = GetCulture();
            var calendar = culture.Calendar;
            var shownStart = GetMonthStart(0);
            DateTime target;
            switch (CurrentView)
            {
                case OpenTo.Date:
                    var lastShownStart = GetMonthStart(DisplayMonths - 1);
                    if (highlight.Date >= shownStart && highlight.Date <= lastShownStart.EndOfMonth(culture))
                        return;
                    // Take the same day in the nearest shown month, or that month's last day if it is shorter.
                    var month = highlight.Date < shownStart ? shownStart : lastShownStart;
                    var day = Math.Min(calendar.GetDayOfMonth(highlight), calendar.GetDaysInMonth(calendar.GetYear(month), calendar.GetMonth(month)));
                    target = calendar.AddDays(month, day - 1);
                    break;
                case OpenTo.Month:
                    var era = calendar.GetEra(shownStart);
                    var year = calendar.GetYear(shownStart);
                    if (calendar.GetYear(highlight) == year)
                        return;
                    // Take the same month and day in the shown year.
                    var monthInYear = Math.Min(calendar.GetMonth(highlight), calendar.GetMonthsInYear(year, era));
                    var dayInMonth = Math.Min(calendar.GetDayOfMonth(highlight), calendar.GetDaysInMonth(year, monthInYear, era));
                    target = calendar.ToDateTime(year, monthInYear, dayInMonth, 0, 0, 0, 0, era);
                    break;
                default:
                    return;
            }

            // Keep the time and kind, as the arrow keys do.
            HighlightedDate = DateTime.SpecifyKind(target + highlight.TimeOfDay, highlight.Kind);
        }

        private void MoveToNextYear()
        {
            if (FixYear != null)
                return;
            var newYear = AddYears(HighlightedDate ?? GetMonthStart(0), 1);
            if (GetCulture().Calendar.GetYear(newYear) > GetMaxYear())
                return;
            HighlightedDate = _selectedDate = newYear;
            ScrollToYearAsync(HighlightedDate).CatchAndLog();
        }

        private void MoveToPreviousYear()
        {
            if (FixYear != null)
                return;
            var newYear = AddYears(HighlightedDate ?? GetMonthStart(0), -1);
            if (GetCulture().Calendar.GetYear(newYear) < GetMinYear())
                return;
            HighlightedDate = _selectedDate = newYear;
            ScrollToYearAsync(HighlightedDate).CatchAndLog();
        }

        private Task ReturnDateBackUpAsync() => CloseAsync(false);

        /// <summary>
        /// Scrolls to the date.
        /// </summary>
        public void GoToDate()
        {
            if (Date.HasValue)
            {
                PickerMonth = new DateTime(GetCulture().Calendar.GetYear(Date.Value),
                    GetCulture().Calendar.GetMonth(Date.Value),
                    1,
                    GetCulture().Calendar);
                ScrollToYearAsync().CatchAndLog();
            }
        }

        /// <summary>
        /// Scrolls to the defined date.
        /// </summary>
        public async Task GoToDate(DateTime date, bool submitDate = true)
        {
            var culture = GetCulture();
            var calendar = culture.Calendar;
            PickerMonth = new DateTime(calendar.GetYear(date),
                calendar.GetMonth(date),
                1,
                calendar);
            if (submitDate)
            {
                await SetDateAsync(date, true);
                ScrollToYearAsync().CatchAndLog();
            }
        }
    }
}
