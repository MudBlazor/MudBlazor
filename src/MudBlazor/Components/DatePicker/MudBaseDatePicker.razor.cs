using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor.Extensions;
using MudBlazor.Services;
using MudBlazor.State;
using MudBlazor.Utilities;

namespace MudBlazor
{
    /// <summary>
    /// Base class for MudBlazor date pickers such as <see cref="MudDatePicker"/> and <see cref="MudDateRangePicker"/>.
    /// </summary>
    public abstract partial class MudBaseDatePicker : MudPicker<DateTime?>
    {
        private readonly string _mudPickerCalendarContentElementId;
        private readonly ParameterState<string?> _dateFormatState;
        internal readonly ParameterState<DateTime?> MinDateState;
        internal readonly ParameterState<DateTime?> MaxDateState;
        private MudPickerContent? _pickerContent;

        // The calendar takes its direction from where it is drawn, which differs from this picker's when the popup renders outside the RightToLeft cascade.
        internal bool CalendarRightToLeft => _pickerContent?.RightToLeft == true;

        protected MudBaseDatePicker()
        {
            _mudPickerCalendarContentElementId = Identifier.Create();
            Culture = CultureInfo.CurrentCulture;

            using var registerScope = CreateRegisterScope();
            _dateFormatState = registerScope.RegisterParameter<string?>(nameof(DateFormat))
                .WithParameter(() => DateFormat)
                .WithChangeHandler(DateFormatChangedAsync);
            MinDateState = registerScope.RegisterParameter<DateTime?>(nameof(MinDate))
                .WithParameter(() => MinDate)
                .WithChangeHandler(OnDateLimitsChanged);
            MaxDateState = registerScope.RegisterParameter<DateTime?>(nameof(MaxDate))
                .WithParameter(() => MaxDate)
                .WithChangeHandler(OnDateLimitsChanged);
        }

        [Inject]
        protected IScrollManager ScrollManager { get; set; } = null!;

        [Inject]
        private IJsApiService JsApiService { get; set; } = null!;

        [Inject]
        protected TimeProvider TimeProvider { get; set; } = null!;

        /// <summary>
        /// The maximum selectable date.
        /// </summary>
        [Parameter, ParameterState]
        [Category(CategoryTypes.FormComponent.Validation)]
        public DateTime? MaxDate { get; set; }

        /// <summary>
        /// The minimum selectable date.
        /// </summary>
        [Parameter, ParameterState]
        [Category(CategoryTypes.FormComponent.Validation)]
        public DateTime? MinDate { get; set; }

        /// <summary>
        /// The initial view to display.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="OpenTo.Date"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.PickerBehavior)]
        public OpenTo OpenTo { get; set; } = OpenTo.Date;

        /// <summary>
        /// The format for selected dates.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>, which uses the <see cref="DateTimeFormatInfo.ShortDatePattern"/> of <see cref="MudFormComponent{T, U}.Culture"/>.
        /// A <c>/</c> in the format is replaced by the culture's date separator; use <c>'/'</c> for a literal slash.
        /// </remarks>
        [Parameter, ParameterState]
        [Category(CategoryTypes.FormComponent.Behavior)]
        public string? DateFormat { get; set; }

        /// <summary>
        /// Occurs when the <see cref="DateFormat"/> has changed.
        /// </summary>
        protected virtual Task DateFormatChangedAsync(string? newFormat)
        {
            return Task.CompletedTask;
        }

        private Task DateFormatChangedAsync(ParameterChangedEventArgs<string?> args) => DateFormatChangedAsync(args.Value);

        /// <summary>
        /// Occurs when <see cref="MinDate"/> or <see cref="MaxDate"/> has changed.
        /// </summary>
        internal virtual void OnDateLimitsChanged()
        {
        }

        /// <summary>
        /// Whether a range has a first date and is waiting for its second.
        /// </summary>
        internal virtual bool IsRangeSelectionPending => false;

        /// <summary>
        /// The day representing the first day of the week.
        /// </summary>
        /// <remarks>
        /// Defaults to the current culture's <c>DateTimeFormat.FirstDayOfWeek</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.PickerBehavior)]
        public DayOfWeek? FirstDayOfWeek { get; set; }

        /// <summary>
        /// The current month shown in the date picker.
        /// </summary>
        /// <remarks>
        /// Defaults to the current month.<br />
        /// When bound via <c>@bind-PickerMonth</c>, controls the initial month displayed.  This value is always the first day of a month.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.PickerBehavior)]
        public DateTime? PickerMonth
        {
            get => _picker_month;
            set
            {
                if (value == _picker_month)
                    return;
                _picker_month = value;
                InvokeAsync(StateHasChanged);
                PickerMonthChanged.InvokeAsync(value);
            }
        }

        private DateTime? _picker_month;

        private int _monthViewColumn;

        /// <summary>
        /// The column that shows the month or year view, or <c>0</c> in the date view.
        /// </summary>
        /// <remarks>
        /// The columns to the left of the view show earlier months.
        /// The first column is used instead when one of them would show the first supported month or earlier, because its date grid starts before that month and the date math would go out of range.
        /// </remarks>
        private int MonthViewColumn
        {
            get
            {
                if (CurrentView == OpenTo.Date || _monthViewColumn <= 0 || !_picker_month.HasValue)
                {
                    return 0;
                }

                var calendar = GetCulture().Calendar;
                return calendar.AddMonths(calendar.MinSupportedDateTime, _monthViewColumn + 1) > _picker_month.Value ? 0 : _monthViewColumn;
            }
        }

        /// <summary>
        /// Represents the currently selected date
        /// </summary>
        /// <remarks>
        /// This date is highlighted in the UI
        /// </remarks>
        protected internal DateTime? HighlightedDate { get; set; }

        /// <summary>
        /// Occurs when <see cref="PickerMonth"/> has changed.
        /// </summary>
        [Parameter]
        public EventCallback<DateTime?> PickerMonthChanged { get; set; }

        /// <summary>
        /// The delay, in milliseconds, before closing the picker after a value is selected.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>100</c>.<br />
        /// This delay helps the user see that a date has been selected before the popover disappears.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.PickerBehavior)]
        public int ClosingDelay { get; set; } = 100;

        /// <summary>
        /// The number of months to display in the calendar.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>1</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.PickerBehavior)]
        public int DisplayMonths { get; set; } = 1;

        /// <summary>
        /// The maximum number of months allowed in one row.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>.<br />
        /// When <c>null</c>, the <see cref="DisplayMonths"/> is used.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.PickerAppearance)]
        public int? MaxMonthColumns { get; set; }

        /// <summary>
        /// The start month when opening the picker.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.FormComponent.PickerBehavior)]
        public DateTime? StartMonth { get; set; }

        /// <summary>
        /// Shows week numbers at the start of each week.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// The numbers follow the <see cref="DateTimeFormatInfo.CalendarWeekRule"/> of the <see cref="MudFormComponent{T, U}.Culture"/>, with weeks starting on <see cref="FirstDayOfWeek"/> or, when it isn't set, on the culture's first day of the week.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.PickerBehavior)]
        public bool ShowWeekNumbers { get; set; }

        /// <summary>
        /// Shows the days from the previous and next month when they appear in the current calendar grid.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.PickerBehavior)]
        public bool ShowAdjacentMonthDays { get; set; }

        /// <summary>
        /// The format of the selected date in the title.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>ddd, dd MMM</c>.<br />
        /// Supported date formats can be found here: <see href="https://learn.microsoft.com/dotnet/standard/base-types/standard-date-and-time-format-strings"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.PickerBehavior)]
        public string TitleDateFormat { get; set; } = "ddd, dd MMM";

        /// <summary>
        /// Controls automatic closing after a selection when <c>PickerActions</c> are defined.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// A selection is complete when a day is picked, or for a <see cref="MudDateRangePicker"/>, when the end of the range is picked.
        /// Inline and dialog pickers without <c>PickerActions</c> close after a complete selection regardless of this value.
        /// With <c>PickerActions</c>, set this to <c>true</c> to apply the selection and close the picker without an action such as OK.
        /// Clearing the value closes a <see cref="MudDatePicker"/> only when this is <c>true</c>, while a <see cref="MudDateRangePicker"/> closes on clear regardless.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.PickerBehavior)]
        public bool AutoClose { get; set; }

        /// <summary>
        /// The function used to disable one or more dates.
        /// </summary>
        /// <remarks>
        /// Defaults to a function that always returns <c>false</c>.<br />
        /// When set, a date will be disabled if the function returns <c>true</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Validation)]
        public Func<DateTime, bool> IsDateDisabledFunc { get; set; } = _ => false;

        /// <summary>
        /// The function which returns CSS classes for a date.
        /// </summary>
        /// <remarks>
        /// Multiple classes must be separated by spaces.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.Appearance)]
        public Func<DateTime, string>? AdditionalDateClassesFunc { get; set; }

        /// <summary>
        /// The icon for the button that navigates to the previous month or year.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Icons.Material.Filled.ChevronLeft"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.PickerAppearance)]
        public string PreviousIcon { get; set; } = Icons.Material.Filled.ChevronLeft;

        /// <summary>
        /// The icon for the button which navigates to the next month or year.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Icons.Material.Filled.ChevronRight"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.PickerAppearance)]
        public string NextIcon { get; set; } = Icons.Material.Filled.ChevronRight;

        /// <summary>
        /// The year to use, which cannot be changed.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.PickerBehavior)]
        public int? FixYear { get; set; }

        /// <summary>
        /// The month to use, which cannot be changed.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.PickerBehavior)]
        public int? FixMonth { get; set; }

        /// <summary>
        /// The day to use, which cannot be changed.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.FormComponent.PickerBehavior)]
        public int? FixDay { get; set; }

        protected OpenTo CurrentView;

        protected override async Task OnPickerOpenedAsync()
        {
            await base.OnPickerOpenedAsync();
            if (Editable && Text != null)
            {
                // Opening only moves the calendar, so convert without ConvertGet, which records a conversion error and marks the picker as touched.
                // A range picker's text holds both dates and never converts to one, so opening it flagged a valid range as invalid.
                var dateTime = GetConverter().TryConvertBack(Text).Value;
                if (dateTime.HasValue)
                {
                    var culture = GetCulture();
                    var calendar = culture.Calendar;
                    PickerMonth = new DateTime(calendar.GetYear(dateTime.Value), calendar.GetMonth(dateTime.Value), 1, calendar);
                }
            }
            if (OpenTo == OpenTo.Date && FixDay.HasValue && FixMonth.HasValue)
            {
                OpenTo = OpenTo.Year;
            }
            if (OpenTo == OpenTo.Date && FixDay.HasValue)
            {
                OpenTo = OpenTo.Month;
            }
            CurrentView = OpenTo;
            _monthViewColumn = 0;
            if (CurrentView == OpenTo.Year)
                _scrollToYearAfterRender = true;
        }

        /// <summary>
        /// Get the first of the month to display
        /// </summary>
        protected DateTime GetMonthStart(int month)
        {
            var culture = GetCulture();
            var calendar = culture.Calendar;

            // Handle explicit min boundary
            if (_picker_month is { Year: 1, Month: 1 })
            {
                return calendar.MinSupportedDateTime;
            }

            var baseDate = _picker_month ?? TimeProvider.GetLocalNow().Date.StartOfMonth(culture);

            var year = FixYear ?? calendar.GetYear(baseDate);
            var startMonth = FixMonth ?? calendar.GetMonth(baseDate);

            var monthStart = new DateTime(year, startMonth, 1, 0, 0, 0, 0, calendar, DateTimeKind.Utc);

            // Months after the last supported month can't be represented, so they start at the max boundary.
            if (month > 0 && calendar.AddMonths(calendar.MaxSupportedDateTime.StartOfMonth(culture), -month) < monthStart)
            {
                return calendar.MaxSupportedDateTime;
            }

            return calendar.AddMonths(monthStart, month);
        }

        /// <summary>
        /// Get the last of the month to display
        /// </summary>
        protected DateTime GetMonthEnd(int month)
        {
            var culture = GetCulture();
            var calendar = culture.Calendar;
            // FixYear and FixMonth replace the year and month of _picker_month, so count from the month that is shown.
            var monthStartDate = FixYear.HasValue || FixMonth.HasValue
                ? GetMonthStart(0)
                : _picker_month ?? TimeProvider.GetLocalNow().Date.StartOfMonth(culture);
            return calendar.AddMonths(monthStartDate, month).EndOfMonth(culture);
        }

        protected DayOfWeek GetFirstDayOfWeek()
        {
            if (FirstDayOfWeek.HasValue)
                return FirstDayOfWeek.Value;
            return GetCulture().DateTimeFormat.FirstDayOfWeek;
        }

        /// <summary>
        /// Gets the n-th week of the currently displayed month.
        /// </summary>
        /// <param name="month">offset from _picker_month</param>
        /// <param name="index">between 0 and 4</param>
        protected IEnumerable<DateTime> GetWeek(int month, int index)
        {
            if (index is < 0 or > 5)
            {
                throw new ArgumentException("Index must be between 0 and 5");
            }
            var culture = GetCulture();
            var calendar = culture.Calendar;
            var monthFirst = GetMonthStart(month);
            if ((calendar.MaxSupportedDateTime - monthFirst).Days >= index * 7)
            {
                var weekFirst = monthFirst.AddDays(index * 7).StartOfWeek(GetFirstDayOfWeek(), culture);
                for (var i = 0; i < 7; i++)
                {
                    if ((calendar.MaxSupportedDateTime - weekFirst).Days >= i)
                        yield return weekFirst.AddDays(i);
                    else
                        yield return calendar.MaxSupportedDateTime;
                }
            }
        }

        private string GetWeekNumber(int month, int index)
        {
            if (index is < 0 or > 5)
            {
                throw new ArgumentException("Index must be between 0 and 5");
            }

            var culture = GetCulture();
            var calendar = culture.Calendar;
            var monthFirst = GetMonthStart(month);
            var weekFirst = monthFirst.AddDays(index * 7).StartOfWeek(GetFirstDayOfWeek(), culture);
            // The first week of the year can start in the previous year, which would give it that year's last number.
            if (calendar.GetMonth(monthFirst) == 1 && index == 0)
            {
                weekFirst = monthFirst;
            }

            // The last rows can hold only days of the next month.
            var daysInMonth = calendar.GetDaysInMonth(calendar.GetYear(monthFirst), calendar.GetMonth(monthFirst), calendar.GetEra(monthFirst));
            if ((weekFirst - monthFirst).Days >= daysInMonth)
            {
                return string.Empty;
            }

            return calendar.GetWeekOfYear(weekFirst, culture.DateTimeFormat.CalendarWeekRule, FirstDayOfWeek ?? culture.DateTimeFormat.FirstDayOfWeek).ToString();
        }

        protected virtual OpenTo? GetNextView()
        {
            OpenTo? nextView = CurrentView switch
            {
                OpenTo.Year => GetNextViewFromYear(),
                OpenTo.Month => !FixDay.HasValue ? OpenTo.Date : null,
                _ => null,
            };
            return nextView;
        }

        protected virtual OpenTo? GetPreviousView()
        {
            OpenTo? previousView = CurrentView switch
            {
                OpenTo.Date => GetPreviousViewFromDate(),
                OpenTo.Month => !FixYear.HasValue ? OpenTo.Year : null,
                _ => null,
            };
            return previousView;
        }

        private OpenTo? GetNextViewFromYear()
        {
            if (!FixMonth.HasValue)
            {
                return OpenTo.Month;
            }

            if (!FixDay.HasValue)
            {
                return OpenTo.Date;
            }

            return null;
        }

        private OpenTo? GetPreviousViewFromDate()
        {
            if (!FixMonth.HasValue)
            {
                return OpenTo.Month;
            }

            if (!FixYear.HasValue)
            {
                return OpenTo.Year;
            }

            return null;
        }

        protected virtual async Task SubmitAndCloseAsync()
        {
            if (PickerActions == null)
            {
                await SubmitAsync();

                if (PickerVariant != PickerVariant.Static)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(ClosingDelay), TimeProvider);
                    await CloseAsync(false);
                }
            }
        }

        protected virtual bool IsDayDisabled(DateTime date)
        {
            return date < MinDateState.Value ||
                   date > MaxDateState.Value ||
                   IsDateDisabledFunc(date);
        }

        protected bool IsAdjacentMonthDay(int month, DateTime day)
        {
            return day < GetMonthStart(month) || day > GetMonthEnd(month);
        }

        /// <summary>
        /// Determines whether a day from an adjacent month should be hidden in the calendar grid.
        /// </summary>
        /// <remarks>
        /// Adjacent-month days are always hidden when <see cref="ShowAdjacentMonthDays"/> is disabled.
        /// When it is enabled in a multi-month layout (e.g. <see cref="MudDateRangePicker"/>), boundary days that belong to a month already rendered in a neighboring panel are hidden so the same date is not displayed twice across panels.
        /// </remarks>
        /// <param name="month">The month offset the panel is rendered with. In the month and year views it is relative to the column that shows the view.</param>
        /// <param name="day">The day being rendered.</param>
        protected bool IsHiddenAdjacentMonthDay(int month, DateTime day)
        {
            if (!IsAdjacentMonthDay(month, day))
            {
                return false;
            }

            if (!ShowAdjacentMonthDays)
            {
                return true;
            }

            // `month` is an offset from the month shown in the month or year view, so the panel position also needs that view's column.
            var column = month + MonthViewColumn;

            // Previous-month day: hide it when the previous month is shown in the panel to the left.
            if (day < GetMonthStart(month))
            {
                return column > 0;
            }

            // Next-month day: hide it when the next month is shown in the panel to the right.
            return column < DisplayMonths - 1;
        }

        protected abstract string GetDayClasses(int month, DateTime day);

        /// <summary>
        /// User clicked on a day
        /// </summary>
        protected abstract Task OnDayClickedAsync(DateTime dateTime);

        /// <summary>
        /// user clicked on a month
        /// </summary>
        /// <param name="month"></param>
        protected virtual Task OnMonthSelectedAsync(DateTime month)
        {
            var nextView = GetNextView();
            PickerMonth = nextView == OpenTo.Date ? GetFirstMonthKeepingColumn(month) : month;
            if (nextView != null)
            {
                CurrentView = (OpenTo)nextView;
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// user clicked on a year
        /// </summary>
        /// <param name="year"></param>
        protected virtual Task OnYearClickedAsync(int year)
        {
            var calendar = GetCulture().Calendar;
            // Only some Hebrew years have a 13th month.
            var month = Math.Min(calendar.GetMonth(GetMonthStart(0)), calendar.GetMonthsInYear(year));
            PickerMonth = new DateTime(year, month, 1, calendar);
            var nextView = GetNextView();
            if (nextView != null)
            {
                CurrentView = (OpenTo)nextView;
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// user clicked on a month
        /// </summary>
        protected virtual void OnMonthClicked(int month)
        {
            // Outside the date view, `month` is relative to the column that already shows the month or year view.
            _monthViewColumn = MonthViewColumn + month;
            CurrentView = OpenTo.Month;
            _picker_month = _picker_month is { } firstMonth ? GetCulture().Calendar.AddMonths(firstMonth, month) : null;
            StateHasChanged();
        }

        /// <summary>
        /// Gets the first displayed month that keeps <paramref name="month"/> in the column where the month view was opened.
        /// </summary>
        /// <param name="month">The month the user selected.</param>
        private protected DateTime GetFirstMonthKeepingColumn(DateTime month)
        {
            var column = MonthViewColumn;
            _monthViewColumn = 0;
            var calendar = GetCulture().Calendar;
            if (column <= 0 || calendar.AddMonths(calendar.MinSupportedDateTime, column) > month)
            {
                return month;
            }

            return calendar.AddMonths(month, -column);
        }

        /// <summary>
        /// Check if month is disabled
        /// </summary>
        /// <param name="month">Month given with first day of the month</param>
        /// <returns>True if month should be disabled, false otherwise</returns>
        private protected bool IsMonthDisabled(DateTime month)
        {
            var culture = GetCulture();
            var calendar = culture.Calendar;
            if (!FixDay.HasValue)
            {
                return month.EndOfMonth(culture) < MinDateState.Value || month > MaxDateState.Value;
            }
            if (calendar.GetDaysInMonth(calendar.GetYear(month), calendar.GetMonth(month)) < FixDay!.Value)
            {
                return true;
            }
            // The given date can be the highlighted one, with a time and a kind, but IsDateDisabledFunc gets a plain day.
            var day = DateTime.SpecifyKind(month.Date.AddDays(FixDay!.Value - calendar.GetDayOfMonth(month)), DateTimeKind.Unspecified);
            return day < MinDateState.Value || day > MaxDateState.Value || IsDateDisabledFunc(day);
        }

        /// <summary>
        /// return Mo, Tu, We, Th, Fr, Sa, Su in the right culture
        /// </summary>
        protected IEnumerable<string> GetAbbreviatedDayNames()
        {
            var dayNamesNormal = GetCulture().DateTimeFormat.AbbreviatedDayNames;
            var dayNamesShifted = Shift(dayNamesNormal, (int)GetFirstDayOfWeek());
            return dayNamesShifted;
        }

        /// <summary>
        /// Shift array and cycle around from the end
        /// </summary>
        private static T[] Shift<T>(T[] array, int positions)
        {
            var copy = new T[array.Length];
            Array.Copy(array, 0, copy, array.Length - positions, positions);
            Array.Copy(array, positions, copy, 0, array.Length - positions);
            return copy;
        }

        protected string GetMonthName(int month)
        {
            return GetMonthStart(month).ToString(GetCulture().DateTimeFormat.YearMonthPattern, GetCulture());
        }

        protected abstract string GetTitleDateString();

        protected string FormatTitleDate(DateTime? date)
        {
            return date?.ToString(TitleDateFormat ?? "ddd, dd MMM", GetCulture()) ?? "";
        }

        protected string GetFormattedYearString()
        {
            var selectedYear = HighlightedDate ?? GetMonthStart(0);

            return GetCalendarYear(selectedYear).ToString();
        }

        private void OnPreviousMonthClick()
        {
            var culture = GetCulture();
            var calendar = culture.Calendar;
            // It is impossible to go further into the past after reaching DateTime.MinValue
            if (PickerMonth.HasValue && calendar.GetYear(PickerMonth.Value) == DateTime.MinValue.Year && calendar.GetMonth(PickerMonth.Value) == DateTime.MinValue.Month)
            {
                return;
            }
            PickerMonth = GetMonthStart(0).AddDays(-1).StartOfMonth(GetCulture());
        }

        private void OnNextMonthClick()
        {
            var culture = GetCulture();
            var calendar = culture.Calendar;
            // It is impossible to go further into the future after reaching DateTime.MaxValue
            if (PickerMonth.HasValue && calendar.GetYear(PickerMonth.Value) == DateTime.MaxValue.Year
                && calendar.GetMonth(PickerMonth.Value) == DateTime.MaxValue.Month)
            {
                return;
            }
            // Step from PickerMonth instead of the shown month, so with FixYear going back over the year end and forward again returns to the same PickerMonth.
            PickerMonth = (PickerMonth ?? TimeProvider.GetLocalNow().Date).EndOfMonth(culture).AddDays(1);
        }

        private void OnPreviousYearClick()
        {
            var culture = GetCulture();
            var calendar = culture.Calendar;
            // It is impossible to go further into the past after reaching DateTime.MinValue
            if (PickerMonth.HasValue && calendar.GetYear(PickerMonth.Value) == DateTime.MinValue.Year)
            {
                return;
            }
            PickerMonth = AddYears(GetMonthStart(0), -1);
        }

        private void OnNextYearClick()
        {
            var culture = GetCulture();
            var calendar = culture.Calendar;
            // It is impossible to go further into the future after reaching DateTime.MaxValue
            if (PickerMonth.HasValue && calendar.GetYear(PickerMonth.Value) == DateTime.MaxValue.Year)
            {
                return;
            }
            PickerMonth = AddYears(GetMonthStart(0), 1);
        }

        /// <summary>
        /// Moves a date by years of the culture's calendar, where the date a Gregorian year later can fall in another month.
        /// </summary>
        private protected DateTime AddYears(DateTime date, int years)
        {
            return DateTime.SpecifyKind(GetCulture().Calendar.AddYears(date, years), date.Kind);
        }

        // The title button of each column's month or year header, which takes focus when a key press switches that column's view.
        private readonly Dictionary<int, ElementReference> _viewTitleRefs = [];
        private int? _focusViewTitleColumn;

        private Task SwitchViewAsync(MouseEventArgs args, int column, Action switchView)
        {
            return SwitchViewAsync(args, column, () =>
            {
                switchView();
                return Task.CompletedTask;
            });
        }

        // A view switch replaces the pressed button, so focus would fall back to the page.
        // A click without a press count comes from Enter, Space or a screen reader, and then the new view takes focus.
        // Pointer clicks keep the browser's own focus handling.
        private Task SwitchViewAsync(MouseEventArgs args, int column, Func<Task> switchView)
        {
            return args.Detail == 0 ? SwitchViewFromKeyboardAsync(column, switchView) : switchView();
        }

        // The new view's title in the same column takes focus, or the year list's Tab stop, since the year view has no title.
        private async Task SwitchViewFromKeyboardAsync(int column, Func<Task> switchView)
        {
            var view = CurrentView;
            await switchView();

            if (CurrentView == view)
            {
                return;
            }

            if (CurrentView == OpenTo.Year)
            {
                _focusYearAfterRender = true;
            }
            else
            {
                _focusViewTitleColumn = column;
            }
        }

        private void OnYearClick()
        {
            if (!FixYear.HasValue)
            {
                CurrentView = OpenTo.Year;
                _scrollToYearAfterRender = true;
            }
        }

        private void GoToSelectedYear()
        {
            _monthViewColumn = 0;
            PickerMonth = HighlightedDate;
            OnYearClick();
        }

        /// <summary>
        /// We need a random id for the year items in the year list so we can scroll to the item safely in every DatePicker.
        /// </summary>
        private readonly string _componentId = Identifier.Create();

        /// <summary>
        /// Is set to true to scroll to the actual year after the next render
        /// </summary>
        protected bool _scrollToYearAfterRender = false;

        /// <summary>
        /// Scrolls to the current year.
        /// </summary>
        public async Task ScrollToYearAsync(DateTime? date = null)
        {
            var culture = GetCulture();
            var calendar = culture.Calendar;
            _scrollToYearAfterRender = false;
            var dateTime = date ?? GetMonthStart(0);
            var id = $"{_componentId}{calendar.GetYear(dateTime)}";
            await ScrollManager.ScrollToYearAsync(id);
        }

        private readonly string _yearListId = Identifier.Create();
        private ElementReference _yearListRef;

        // The year the arrow keys moved to, which is the list's only Tab stop; null leaves the Tab stop on the selected year.
        private int? _keyboardYear;
        private bool _yearListKeysConnected;
        private bool _focusYearAfterRender;

        private bool IsYearListShown => CurrentView == OpenTo.Year && (Open || PickerVariant == PickerVariant.Static);

        private int GetYearTabStop()
        {
            var year = _keyboardYear ?? GetCulture().Calendar.GetYear(HighlightedDate ?? GetMonthStart(0));

            // A selected year outside MinDate and MaxDate has no item, so the nearest year in the list takes the Tab stop.
            return Math.Max(GetMinYear(), Math.Min(year, GetMaxYear()));
        }

        private async Task OnYearListKeyDownAsync(KeyboardEventArgs args)
        {
            if (args.ShiftKey || args.CtrlKey || args.AltKey || args.MetaKey)
            {
                return;
            }

            var year = GetYearTabStop();
            switch (args.Key)
            {
                case "ArrowUp":
                    MoveYearTabStop(year - 1);
                    break;
                case "ArrowDown":
                    MoveYearTabStop(year + 1);
                    break;
                case "Home":
                    MoveYearTabStop(GetMinYear());
                    break;
                case "End":
                    MoveYearTabStop(GetMaxYear());
                    break;
                case "Enter" or "NumpadEnter" or " ":
                    // The next view replaces the focused year, which would leave focus on the page behind the popup.
                    await SwitchViewFromKeyboardAsync(MonthViewColumn, () => OnYearClickedAsync(year));
                    break;
            }
        }

        private void MoveYearTabStop(int year)
        {
            _keyboardYear = Math.Max(GetMinYear(), Math.Min(year, GetMaxYear()));
            _focusYearAfterRender = true;
        }

        // The year list comes and goes with its view, so its interceptor is connected each time it renders and released when it leaves.
        private async Task UpdateYearListKeysAsync()
        {
            var shown = IsYearListShown;
            if (shown == _yearListKeysConnected)
            {
                return;
            }

            _yearListKeysConnected = shown;
            if (shown)
            {
                // The keys reach OnYearListKeyDownAsync through onkeydown, and the interceptor stops their default actions.
                // The arrows, Home, End and Space would scroll the list, and Enter would click the control that takes focus once a year is picked.
                var options = new KeyInterceptorOptions(
                    "mud-picker-year",
                    [
                        new("ArrowUp", preventDown: "key+none"),
                        new("ArrowDown", preventDown: "key+none"),
                        new("Home", preventDown: "key+none"),
                        new("End", preventDown: "key+none"),
                        new(" ", preventDown: "key+none"),
                        new("Enter", preventDown: "key+none"),
                        new("NumpadEnter", preventDown: "key+none")
                    ]);
                await KeyInterceptorService.SubscribeAsync(_yearListId, options, static _ => { });
            }
            else
            {
                _keyboardYear = null;
                await KeyInterceptorService.UnsubscribeAsync(_yearListId);
            }
        }

        protected int GetMinYear()
        {
            var culture = GetCulture();
            var calendar = culture.Calendar;
            if (MinDateState.Value is { } minDate)
                return calendar.GetYear(minDate);
            return calendar.GetYear(TimeProvider.GetLocalNow().Date) - 100;
        }

        protected int GetMaxYear()
        {
            var culture = GetCulture();
            var calendar = culture.Calendar;
            if (MaxDateState.Value is { } maxDate)
                return calendar.GetYear(maxDate);
            return calendar.GetYear(TimeProvider.GetLocalNow().Date) + 100;
        }

        private bool IsYearSelected(int year) => year == GetCulture().Calendar.GetYear(HighlightedDate ?? GetMonthStart(0));

        private string? GetYearClasses(int year)
        {
            if (IsYearSelected(year))
                return $"mud-picker-year-selected mud-{Color.ToStringFast(true)}-text";
            return null;
        }

        private string GetCalendarHeaderClasses(int month)
        {
            return new CssBuilder("mud-picker-calendar-header")
                .AddClass($"mud-picker-calendar-header-{month + 1}")
                .AddClass($"mud-picker-calendar-header-last", month == DisplayMonths - 1)
                .Build();
        }

        private Typo GetYearTypo(int year)
        {
            if (IsYearSelected(year))
                return Typo.h5;

            return Typo.subtitle1;
        }

        private void OnFormattedDateClick()
        {
            // todo: raise an event the user can handle
        }

        private IEnumerable<DateTime> GetAllMonths()
        {
            var current = GetMonthStart(0);
            var culture = GetCulture();
            var calendar = culture.Calendar;
            var calendarYear = calendar.GetYear(current);
            var firstOfCalendarYear = calendar.ToDateTime(calendarYear, 1, 1, 0, 0, 0, 0);
            for (var i = 0; i < calendar.GetMonthsInYear(calendarYear); i++)
                yield return calendar.AddMonths(firstOfCalendarYear, i);
        }

        private string GetAbbreviatedMonthName(DateTime month)
        {
            var culture = GetCulture();
            var calendar = culture.Calendar;
            var calendarMonth = calendar.GetMonth(month);
            return GetCulture().DateTimeFormat.AbbreviatedMonthNames[calendarMonth - 1];
        }

        private string GetMonthName(DateTime month)
        {
            var culture = GetCulture();
            var calendar = culture.Calendar;
            var calendarMonth = calendar.GetMonth(month);
            return GetCulture().DateTimeFormat.MonthNames[calendarMonth - 1];
        }

        private string? GetMonthClasses(DateTime month)
        {
            var selectedMonth = HighlightedDate ?? GetMonthStart(0);
            var culture = GetCulture();
            var calendar = culture.Calendar;
            if (calendar.GetYear(month) != calendar.GetYear(selectedMonth))
                return null;

            if (calendar.GetMonth(month) == calendar.GetMonth(selectedMonth) && !IsMonthDisabled(selectedMonth))
                return $"mud-picker-month-selected mud-{Color.ToStringFast(true)}-text";

            return null;
        }

        private Typo GetMonthTypo(DateTime month)
        {
            var selectedMonth = HighlightedDate ?? GetMonthStart(0);
            var culture = GetCulture();
            var calendar = culture.Calendar;
            if (calendar.GetYear(month) != calendar.GetYear(selectedMonth))
                return Typo.subtitle1;

            if (calendar.GetMonth(month) == calendar.GetMonth(selectedMonth))
                return Typo.h5;

            return Typo.subtitle1;
        }
        protected override void OnInitialized()
        {
            base.OnInitialized();
            AdornmentAriaLabel ??= Localizer[Resources.LanguageResource.MudBaseDatePicker_Open];
            CurrentView = OpenTo;

            HighlightedDate ??= GetInitialHighlightedDate();

            _picker_month ??= GetCalendarStartOfMonth();
        }

        private DateTime? GetInitialHighlightedDate()
        {
            var culture = GetCulture();
            var calendar = culture.Calendar;
            var today = TimeProvider.GetLocalNow().Date;

            var year = FixYear ?? calendar.GetYear(today);
            var month = FixMonth ?? (year == calendar.GetYear(today) ? calendar.GetMonth(today) : 1);
            var day = FixDay ?? 1;

            return DateTime.TryParseExact($"{year}-{month}-{day}", "yyyy-M-d", GetCulture(), DateTimeStyles.None, out var date)
                ? date
                : null;
        }

        /// <summary>
        /// Returns the calendar to where an empty picker starts, after a reset has cleared the value.
        /// </summary>
        private protected void ResetCalendarToStart()
        {
            // The start month can come from the highlighted day, which carries FixYear and FixMonth, so restore it rather than keep a highlight left over from the cleared value or keyboard navigation.
            HighlightedDate = GetInitialHighlightedDate();
            PickerMonth = GetCalendarStartOfMonth();
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender);

            await UpdateYearListKeysAsync();

            if (_focusYearAfterRender)
            {
                _focusYearAfterRender = false;

                // Only the year the keyboard is on is tabbable, so it is the list's first focusable element.
                await _yearListRef.MudFocusFirstAsync();
            }

            if (_focusViewTitleColumn is { } column)
            {
                _focusViewTitleColumn = null;

                // A picker closed by the switch shows no view.
                if ((Open || PickerVariant == PickerVariant.Static) && _viewTitleRefs.TryGetValue(column, out var title))
                {
                    await title.MudFocusFirstAsync();
                }
            }

            if (firstRender && CurrentView == OpenTo.Year)
            {
                ScrollToYearAsync().CatchAndLog();
                return;
            }

            if (_scrollToYearAfterRender)
                ScrollToYearAsync().CatchAndLog();
        }

        /// <inheritdoc />
        protected override async ValueTask DisposeAsyncCore()
        {
            await base.DisposeAsyncCore();

            if (_yearListKeysConnected && IsJSRuntimeAvailable)
            {
                await KeyInterceptorService.UnsubscribeAsync(_yearListId);
            }
        }

        /// <inheritdoc />
        protected override IConverter<DateTime?, string?> GetDefaultConverter()
        {
            return new DefaultConverter<DateTime?>
            {
                Culture = GetCulture,
                Format = GetFormat
            };
        }

        protected override string GetFormat()
        {
            if (!string.IsNullOrEmpty(_dateFormatState.Value))
            {
                return _dateFormatState.Value;
            }

            var culture = GetCulture();
            if (!string.IsNullOrEmpty(culture.DateTimeFormat.ShortDatePattern))
            {
                // In some cases, a custom culture may set the ShortDatePattern to an empty string.
                // This could result in an invalid or unintended date format, but if it's not empty, return the custom ShortDatePattern.
                return culture.DateTimeFormat.ShortDatePattern;
            }

            return CultureInfo.CurrentCulture.DateTimeFormat.ShortDatePattern;
        }

        protected abstract DateTime GetCalendarStartOfMonth();

        private int GetCalendarDayOfMonth(DateTime date)
        {
            var culture = GetCulture();
            var calendar = culture.Calendar;
            return calendar.GetDayOfMonth(date);
        }

        // The day number alone doesn't say which weekday or month a button is, so screen readers get the long date.
        private string GetDayLabel(DateTime date) => date.ToString("D", GetCulture());

        /// <summary>
        /// Whether a day is selected or inside the selected range, which its button exposes as pressed.
        /// </summary>
        private protected virtual bool IsDaySelected(DateTime day) => false;

        /// <summary>
        /// The day that focus starts on when the popup opens from the keyboard, or <c>null</c> to start on the popup's first button.
        /// </summary>
        private protected virtual DateTime? GetInitialFocusDay(DateTime today) => null;

        /// <summary>
        /// Converts gregorian date into whatever year it is in the provided culture
        /// </summary>
        /// <param name="yearDate">Gregorian Date</param>
        /// <returns>Year according to culture</returns>
        protected abstract int GetCalendarYear(DateTime yearDate);

        private ValueTask HandleMouseoverOnPickerCalendarDayButton(int tempId)
        {
            return JsApiService.UpdateStyleProperty(_mudPickerCalendarContentElementId, "--selected-day", tempId);
        }

        private async Task HandleDayButtonClickAsync(DateTime day, int tempId)
        {
            await OnDayClickedAsync(day);

            // A day picked by keyboard gets no pointerover, so a range started that way would preview from a stale or initial hover position.
            if (IsRangeSelectionPending)
            {
                await HandleMouseoverOnPickerCalendarDayButton(tempId);
            }
        }
    }
}
