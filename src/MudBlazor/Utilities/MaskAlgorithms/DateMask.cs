// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Diagnostics;
using System.Text.RegularExpressions;
using MudBlazor.Utilities;

namespace MudBlazor;

/// <summary>
/// An input pattern mask which accepts date values.
/// </summary>
/// <remarks>
/// Date masks consist of a combination of: days (e.g. <c>dd</c>), months (e.g. <c>MM</c>), and years (e.g. <c>yy</c> or <c>yyyy</c>), and any delimiter.  Custom characters can be used to represent days, months, and years.<br />
/// Examples: <c>yyyy-MM-dd</c>, <c>MM/dd/yyyy</c>, <c>MM/yy</c>.  If custom characters are used, replace the letter blocks with custom characters.
/// </remarks>
/// <seealso cref="BlockMask" />
/// <seealso cref="MultiMask" />
/// <seealso cref="PatternMask" />
/// <seealso cref="RegexMask" />
public partial class DateMask : PatternMask
{
    private int _year;
    private int _month;
    private string? _insertingInput;
    private char _yearChar;
    private char _monthChar;
    private char _dayChar;

    /// <summary>
    /// Creates a new date mask.
    /// </summary>
    /// <param name="mask">The mask to use.  Days must be a two-letter block (e.g. <c>dd</c>), months must be a two-letter block (e.g. <c>MM</c>), and years must be a two- or four-letter block (e.g. <c>yy</c> or <c>yyyy</c>).<br />
    /// If custom characters are used for days, months, or years, change the blocks to use these custom characters.<br />
    /// Examples: <c>yyyy-MM-dd</c>, <c>MM/dd/yyyy</c>, <c>MM/yy</c>.
    /// </param>
    /// <param name="year">Defaults to <c>y</c>.  The character which represents years.</param>
    /// <param name="month">Defaults to <c>M</c>.  The character which represents months.</param>
    /// <param name="day">Defaults to <c>d</c>.  The character which represents days.</param>
    /// <remarks>
    /// Date masks consist of a combination of: days (e.g. <c>dd</c>), months (e.g. <c>MM</c>), and years (e.g. <c>yy</c> or <c>yyyy</c>), and any delimiter.<br />
    /// Examples: <c>yyyy-MM-dd</c>, <c>MM/dd/yyyy</c>, <c>MM/yy</c>.  If custom characters are used, replace the letter blocks with custom characters.
    /// </remarks>
    public DateMask(string mask, char year = 'y', char month = 'M', char day = 'd') : base(mask)
    {
        _yearChar = year;
        _monthChar = month;
        _dayChar = day;
        MaskChars = MaskChars.Concat(new[] { MaskChar.Digit(year), MaskChar.Digit(month), MaskChar.Digit(day), })
            .ToArray();
    }

    /// <inheritdoc />
    public override void Insert(string? input)
    {
        // _year and _month may still hold values from a previous text, for instance after SetText
        // replaced the text entirely. Reset them so day validation only uses what is re-extracted
        // from the current text during alignment, otherwise a valid day like 31 could be clamped
        // or padded based on the previous month (#10772).
        _year = 0;
        _month = 0;
        Init();
        Debug.Assert(Mask is not null);
        DeleteSelection(align: false);
        if (!string.IsNullOrEmpty(input))
        {
            var mask = Mask;
            var (beforeText, afterText) = SplitAt(Text, ConsolidateCaret(Text, CaretPos));
            var pos = beforeText.Length;
            if (pos > 0 && afterText.All(IsDelimiter) && FindFieldSeparatorIndex(mask, pos, input[0]) >= 0 &&
                ((mask[pos - 1] == _monthChar && mask[pos] == _monthChar && beforeText[pos - 1] == '1') ||
                 (mask[pos - 1] == _dayChar && mask[pos] == _dayChar && beforeText[pos - 1] is >= '1' and <= '3')))
            {
                CaretPos = pos - 1;
                Text = beforeText[..(pos - 1)] + (Placeholder is { } placeholder ? placeholder + afterText : afterText);
                input = $"0{beforeText[pos - 1]}{input}";
            }
        }

        _insertingInput = input;
        try
        {
            base.Insert(input);
        }
        finally
        {
            _insertingInput = null;
        }
    }

    private bool IsFieldSeparator(char c) => IsDelimiter(c) && c != Placeholder && !char.IsAsciiDigit(c);

    private int FindFieldSeparatorIndex(string mask, int fieldEndIndex, char c)
    {
        for (var i = fieldEndIndex + 1; i < mask.Length && IsFieldSeparator(mask[i]); i++)
        {
            if (mask[i] == c)
            {
                return i;
            }
        }

        return -1;
    }

    private bool HasFollowingDateSeparator(string mask, string text, int fieldEndIndex, int textIndex)
    {
        if (!ReferenceEquals(text, _insertingInput) || textIndex >= text.Length)
        {
            return false;
        }

        var separatorIndex = FindFieldSeparatorIndex(mask, fieldEndIndex, text[textIndex]);
        if (separatorIndex < 0)
        {
            return false;
        }

        var nextIndex = textIndex + 1;
        for (var i = separatorIndex + 1; i < mask.Length && IsFieldSeparator(mask[i]) && nextIndex < text.Length && text[nextIndex] == mask[i]; i++)
        {
            nextIndex++;
        }

        return nextIndex < text.Length && char.IsAsciiDigit(text[nextIndex]);
    }

    /// <inheritdoc />
    protected override void ModifyPartiallyAlignedMask(string mask, string text, int maskOffset, ref int textIndex, ref int maskIndex, ref string alignedText)
    {
        if (alignedText.IsEmpty())
        {
            return;
        }

        _year = ExtractYear(mask, alignedText, maskOffset);
        MonthLogic(mask, text, maskOffset, textIndex, ref maskIndex, ref alignedText);
        DayLogic(mask, text, maskOffset, textIndex, ref maskIndex, ref alignedText);
    }

    private int ExtractYear(string mask, string alignedText, int maskOffset)
    {
        var longYearPattern = new string(_yearChar, 4);
        var shortYearPattern = new string(_yearChar, 2);
        if (mask.Contains(longYearPattern))
        {
            var (yearString, _) = Extract(longYearPattern, mask, maskOffset, alignedText);
            if (yearString == null || yearString.Length < 4)
                return 0;
            if (int.TryParse(yearString, out var year))
                return year;
        }
        else if (mask.Contains(shortYearPattern))
        {
            var (yearString, _) = Extract(shortYearPattern, mask, maskOffset, alignedText);
            if (yearString == null || yearString.Length < 2)
                return 0;
            if (int.TryParse(yearString, out var y))
                return (DateTime.Today.Year / 100 * 100) + y; // this code will still work in 2100 until 2900. I guess in a thousand years we'll have to update this line ;)
        }
        return 0;
    }

    private void MonthLogic(string mask, string text, int maskOffset, int textIndex, ref int maskIndex, ref string alignedText)
    {
        var monthPattern = new string(_monthChar, 2);
        var (monthString, index) = Extract(monthPattern, mask, maskOffset, alignedText);
        if (monthString == null)
            return;
        if (!int.TryParse(monthString, out var month))
            return;
        if (monthString.Length == 1)
        {
            // we are at the first digit of MM, only 0 and 1 are allowed; a following date separator ends the single-digit month
            if (month > 1 || (month == 1 && HasFollowingDateSeparator(mask, text, maskOffset + index + 1, textIndex)))
            {
                alignedText = alignedText.Insert(index, "0");
                maskIndex++;
            }
        }
        else if (monthString.Length == 2)
        {
            var fixedMonth = FixMonth(month);
            _month = fixedMonth;
            if (fixedMonth != month)
                alignedText = alignedText.Remove(index, 2).Insert(index, $"{fixedMonth:D2}");
        }
    }

    private void DayLogic(string mask, string text, int maskOffset, int textIndex, ref int maskIndex, ref string alignedText)
    {
        var dayPattern = new string(_dayChar, 2);
        var (dayString, index) = Extract(dayPattern, mask, maskOffset, alignedText);
        if (dayString == null)
            return;
        if (!int.TryParse(dayString, out var day))
            return;
        if (dayString.Length == 1)
        {
            // we are at the first digit of dd, only 0..3 are allowed except if month is February; a following date separator ends the single-digit day
            if (day > 3 || (day == 3 && _month == 2) || (day > 0 && HasFollowingDateSeparator(mask, text, maskOffset + index + 1, textIndex)))
            {
                // by inserting a 0 we make 09 out of 9
                alignedText = alignedText.Insert(index, "0");
                maskIndex++;
            }
        }
        else if (dayString.Length == 2)
        {
            var fixedDay = FixDay(_year, _month, day);
            if (fixedDay != day)
                alignedText = alignedText.Remove(index, 2).Insert(index, $"{fixedDay:D2}");
        }
    }

    /// <summary>
    /// Adjusts the input to be valid for special situations, such as when the last character input results in an invalid date.
    /// </summary>
    /// <remarks>
    /// Only takes effect for complete dates.<br />
    /// For example: for mask <c>MM/dd/yyyy</c>, text of <c>02/29/202_</c>, and a character input of <c>3</c>, the resulting date <c>02/29/2023</c> would be invalid because 2023 is not a leap year.<br />
    /// Another example: for mask <c>MM/dd/yyyy</c>, text of <c>0_/31/2023</c>, and a character input of <c>4</c>, the resulting date <c>04/31/2023</c> would be invalid because April 31st, 2023 does not exist.<br />
    /// </remarks>
    protected override string ModifyFinalText(string text)
    {
        if (Mask is null)
        {
            return text;
        }

        try
        {
            var yyyy = new string(_yearChar, 4);
            var yy = new string(_yearChar, 2);
            var dd = new string(_dayChar, 2);
            var mm = new string(_monthChar, 2);
            var maskHasDay = Mask.Contains(dd);
            var maskHasMonth = Mask.Contains(mm);
            var maskHasYear = Mask.Contains(yy) || Mask.Contains(yyyy);
            var (dayString, dayIndex) = Extract(dd, Mask, 0, text);
            var (monthString, monthIndex) = Extract(mm, Mask, 0, text);
            var dayFound = dayIndex >= 0;
            var dayComplete = dayString?.Length == 2;
            var monthFound = monthIndex >= 0;
            var monthComplete = monthString?.Length == 2;
            var y = ExtractYear(Mask, text, 0);
            int.TryParse(dayString ?? "", out var d);
            int.TryParse(monthString ?? "", out var m);
            if (!maskHasYear)
                y = 0;
            if (maskHasMonth && (monthFound || monthComplete))
            {
                var m1 = FixMonth(m);
                if (m1 != m)
                    text = text.Remove(monthIndex, 2).Insert(monthIndex, $"{m1:D2}");
            }

            if (maskHasDay && (dayFound || dayComplete))
            {
                var d1 = FixDay(y, m, d);
                text = text.Remove(dayIndex, 2).Insert(dayIndex, $"{d1:D2}");
            }
        }
        catch (Exception)
        {
            return text;
        }
        return text;
    }

    private int FixDay(int year, int month, int day)
    {
        if (day == 0)
            return 1;
        if (day > 28)
        {
            var daysInMonth = GetDaysInMonth(year, month);
            if (day > daysInMonth)
                return daysInMonth;
        }
        return day;
    }

    private static int FixMonth(int month)
    {
        return month switch
        {
            0 => 1,
            > 12 => 12,
            _ => month
        };
    }

    private static int GetDaysInMonth(int year, int month)
    {
        if (month <= 0 || month > 12) // we don't know yet which month the user means, so assume 31
            return 31;
        if (year == 0) // DateTime.DaysInMonth does not support year 0, but we just use 4 instead because it was a leap year too
            year = 4;
        return DateTime.DaysInMonth(year, Math.Min(12, Math.Max(1, month)));
    }

    private static (string?, int) Extract(string maskPart, string mask, int maskOffset, string alignedText)
    {
        var maskIndex = mask.IndexOf(maskPart, StringComparison.Ordinal);
        var index = maskIndex - maskOffset;
        if (index < 0 || index >= alignedText.Length)
            return (null, -1);
        var subString = alignedText.Substring(index, Math.Min(maskPart.Length, alignedText.Length - index));
        if (!ValidDigitRegularExpression().IsMatch(subString))
            return (null, -1);
        return (subString, index);
    }

    /// <inheritdoc />
    public override void UpdateFrom(IMask? mask)
    {
        base.UpdateFrom(mask);
        if (mask is DateMask dateMask)
        {
            _yearChar = dateMask._yearChar;
            _monthChar = dateMask._monthChar;
            _dayChar = dateMask._dayChar;
        }
    }

    [GeneratedRegex(@"^\d+$", RegexOptions.None, RegexDefaults.MatchTimeoutMilliseconds)]
    private static partial Regex ValidDigitRegularExpression();
}
