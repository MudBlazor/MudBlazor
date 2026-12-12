// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using AwesomeAssertions;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Utilities.Mask;

[TestFixture]
public class DateMaskTests
{

    [Test]
    public void DateMask1()
    {
        var mask = new DateMask("yyyy-MM-dd");
        // input invalid text
        mask.ToString().Should().Be("|");
        mask.Insert("?asdfqa vyczlausdhf!°§$\"%\"$\"&\"");
        mask.ToString().Should().Be("|");
        // input invalid month and day, simple cases
        mask.Insert("9999");
        mask.ToString().Should().Be("9999-|");
        mask.Insert("9");
        mask.ToString().Should().Be("9999-09-|");
        mask.Insert("9");
        mask.ToString().Should().Be("9999-09-09|");
        mask.Clear();
        mask.Insert("2222 2 4");
        mask.ToString().Should().Be("2222-02-04|");
        mask.Clear();
        // month and day must be > 0
        mask.Insert("2222 00 00");
        mask.ToString().Should().Be("2222-01-01|");
        mask.Clear();
        // month must be < 13
        mask.Insert("0000 13");
        mask.ToString().Should().Be("0000-12-|");
        mask.Clear();
        // special cases that need awareness about the days in a month
        mask.Clear();
        mask.Insert("0000 01 32");
        mask.ToString().Should().Be("0000-01-31|");
        mask.Clear();
        // year 0000 was a leap year
        mask.Clear();
        mask.Insert("0000 02 3");
        mask.ToString().Should().Be("0000-02-03|");
        // try to paste invalid day
        mask.Selection = (8, 10);
        mask.ToString().Should().Be("0000-02-[03]");
        mask.Insert("44");
        mask.ToString().Should().Be("0000-02-04|");
        // ordinary feb
        mask.Clear();
        mask.Insert("0001 02 29");
        mask.ToString().Should().Be("0001-02-28|");
        mask.Selection = (8, 10);
        mask.ToString().Should().Be("0001-02-[28]");
        mask.Insert("29");
        mask.ToString().Should().Be("0001-02-28|");
        // mar
        mask.Clear();
        mask.Insert("0000 03 33");
        mask.ToString().Should().Be("0000-03-31|");
        mask.Clear();
    }

    [Test]
    public void DateMask2()
    {
        var mask = new DateMask("MM/dd/yyyy");
        // input invalid month and day, simple cases
        mask.Insert("999999");
        mask.ToString().Should().Be("09/09/9999|");
        mask.Clear();
        mask.Insert("2 4 2222");
        mask.ToString().Should().Be("02/04/2222|");
        mask.Clear();
        // special cases that need awareness about the days in a month
        mask.Clear();
        mask.Insert("01 32");
        mask.ToString().Should().Be("01/31/|");
        mask.Clear();
        // invalid feb
        mask.Clear();
        mask.Insert("02 3 0000");
        mask.ToString().Should().Be("02/03/0000|");
        // year 0000 was a leap year
        mask.Clear();
        mask.Insert("02 29");
        mask.ToString().Should().Be("02/29/|");
        // year is at the back so it should correct feb 29th to 28th once it is entered
        mask.Clear();
        mask.Insert("02 29 000");
        mask.ToString().Should().Be("02/29/000|");
        mask.Insert("1");
        mask.ToString().Should().Be("02/28/0001|");
        // set invalid days by changing month
        mask.Clear();
        mask.Insert("03 31 2000");
        mask.Selection = (1, 2);
        mask.ToString().Should().Be("0[3]/31/2000");
        mask.Insert("4");
        mask.ToString().Should().Be("04/|30/2000");
        // set not leap year once and then remove year, 29th must allow again
        mask.Clear();
        mask.Insert("02 29 2001");
        mask.ToString().Should().Be("02/28/2001|");
        mask.SetText("02/2");
        mask.Insert("9");
        mask.Text.Should().Be("02/29/");
    }

    [Test]
    public void DateMaskWithWrongYearPattern()
    {
        var mask = new DateMask("MM-dd-y");
        mask.Clear();
        mask.Insert("2292001");
        // 2/29 is allowed to be entered when the year pattern is incorrect
        // because the year cannot be converted properly.
        mask.Text.Should().Be("02-29-2");
    }

    [Test]
    public void DateMask_TwoDigitYear()
    {
        var mask = new DateMask("MM/dd/yy");
        // input invalid month and day, simple cases
        mask.Insert("9999");
        mask.ToString().Should().Be("09/09/99|");
        mask.Clear();
        mask.Insert("2 4 22");
        mask.ToString().Should().Be("02/04/22|");
        mask.Clear();
        // special cases that need awareness about the days in a month
        mask.Clear();
        mask.Insert("01 32");
        mask.ToString().Should().Be("01/31/|");
        mask.Clear();
        // invalid feb
        mask.Clear();
        mask.Insert("02 3 00");
        mask.ToString().Should().Be("02/03/00|");
        // year 0000 was a leap year
        mask.Clear();
        mask.Insert("02 29");
        mask.ToString().Should().Be("02/29/|");
        // year is at the back so it should correct feb 29th to 28th once it is entered
        mask.Clear();
        mask.Insert("02 29 0");
        mask.ToString().Should().Be("02/29/0|");
        mask.Insert("1");
        mask.ToString().Should().Be("02/28/01|");
    }

    [Test]
    public void DateMask_WithoutDay()
    {
        var mask = new DateMask("yy/MM");
        // input invalid month and day, simple cases
        mask.Insert("9999");
        mask.ToString().Should().Be("99/09|");
        mask.Clear();
        mask.Insert("02 4");
        mask.ToString().Should().Be("02/04|");
        mask.Clear();
        // month check
        mask.Clear();
        mask.Insert("01 13");
        mask.ToString().Should().Be("01/12|");
        mask.Clear();
        mask.Insert("00 00");
        mask.ToString().Should().Be("00/01|");
    }

    [Test]
    public void DateMask_CustomChars()
    {
        var mask = new DateMask("jjjj-mm-tt", 'j', 'm', 't');
        mask.Insert("2222 2 4");
        mask.ToString().Should().Be("2222-02-04|");
        mask = new DateMask("tt.mm.jjjj", 'j', 'm', 't');
        mask.Insert("421999");
        mask.ToString().Should().Be("04.02.1999|");
    }

    [Test]
    public void DateMask_Delete()
    {
        var mask = new DateMask("MM/dd/yy");
        mask.Insert("12/31/99");
        // delete creates invalid day 39
        mask.CaretPos = 4;
        mask.ToString().Should().Be("12/3|1/99");
        mask.Delete();
        mask.ToString().Should().Be("12/3|1/9");
        // delete creates invalid month 13
        mask.CaretPos = 1;
        mask.ToString().Should().Be("1|2/31/9");
        mask.Delete();
        mask.ToString().Should().Be("1|2/19/");
    }

    [Test]
    public void DateMask_Backspace()
    {
        var mask = new DateMask("MM/dd/yy");
        mask.Insert("12/31/99");
        // backspace creates invalid day 39
        mask.CaretPos = 5;
        mask.ToString().Should().Be("12/31|/99");
        mask.Backspace();
        mask.ToString().Should().Be("12/3|1/9");
        // backspace creates invalid month 13
        mask.CaretPos = 2;
        mask.ToString().Should().Be("12|/31/9");
        mask.Backspace();
        mask.ToString().Should().Be("1|2/19/");
    }

    [Test]
    public void DateMask_UpdateFrom()
    {
        var mask = new DateMask("MM/dd/yyyy");
        mask.UpdateFrom(new DateMask("jjjj-mm-tt", 'j', 'm', 't'));
        mask.Insert("2222 2 4");
        mask.ToString().Should().Be("2222-02-04|");
    }

    [Test]
    public void DateMask_WithPlaceholder()
    {
        var mask = new DateMask("yyyy-MM-dd") { Placeholder = '_' };
        // input invalid text
        mask.ToString().Should().Be("|");
        mask.Insert("?asdfqa vyczlausdhf!°§$\"%\"$\"&\"");
        mask.ToString().Should().Be("|");
        // input invalid month and day, simple cases
        mask.Insert("9999");
        mask.ToString().Should().Be("9999-|__-__");
        mask.Insert("9");
        mask.ToString().Should().Be("9999-09-|__");
        mask.Insert("9");
        mask.ToString().Should().Be("9999-09-09|");
        mask.Clear();
        mask.Insert("2222 2 4");
        mask.ToString().Should().Be("2222-02-04|");
        mask.Clear();
        // month and day must be > 0
        mask.Insert("2222 00 00");
        mask.ToString().Should().Be("2222-01-01|");
        mask.Clear();
        // month must be < 13
        mask.Insert("0000 13");
        mask.ToString().Should().Be("0000-12-|__");
        mask.Clear();
        // special cases that need awareness about the days in a month
        mask.Clear();
        mask.Insert("0000 01 32");
        mask.ToString().Should().Be("0000-01-31|");
        mask.Clear();
        // year 0000 was a leap year
        mask.Clear();
        mask.Insert("0000 02 3");
        mask.ToString().Should().Be("0000-02-03|");
        // try to paste invalid day
        mask.Selection = (8, 10);
        mask.ToString().Should().Be("0000-02-[03]");
        mask.Insert("44");
        mask.ToString().Should().Be("0000-02-04|");
        // ordinary feb
        mask.Clear();
        mask.Insert("0001 02 29");
        mask.ToString().Should().Be("0001-02-28|");
        mask.Selection = (8, 10);
        mask.ToString().Should().Be("0001-02-[28]");
        mask.Insert("29");
        mask.ToString().Should().Be("0001-02-28|");
        // mar
        mask.Clear();
        mask.Insert("0000 03 33");
        mask.ToString().Should().Be("0000-03-31|");
        mask.Clear();
    }

    [Test]
    public void DateMask_LeapYear_2000()
    {
        // Arrange
        var mask = new DateMask("MM/dd/yyyy");

        // Act
        mask.Insert("02/29/2000");

        // Assert
        mask.Text.Should().Be("02/29/2000");
    }

    [Test]
    public void DateMask_LeapYear_2024()
    {
        // Arrange
        var mask = new DateMask("MM/dd/yyyy");

        // Act
        mask.Insert("02/29/2024");

        // Assert
        mask.Text.Should().Be("02/29/2024");
    }

    [Test]
    public void DateMask_NonLeapYear_2023()
    {
        // Arrange
        var mask = new DateMask("MM/dd/yyyy");

        // Act
        mask.Insert("02/29/2023");

        // Assert - should correct to 28
        mask.Text.Should().Be("02/28/2023");
    }

    [Test]
    public void DateMask_SetText_Day31AfterShorterMonth_Issue10772()
    {
        var mask = new DateMask("dd.MM.yyyy");
        mask.SetText("01.04.2025");
        mask.Text.Should().Be("01.04.2025");
        // replacing the text must not clamp the day to the previous text's month (April = 30 days)
        mask.SetText("31.03.2025");
        mask.Text.Should().Be("31.03.2025");
    }

    [Test]
    public void DateMask_SetText_Day31AfterFebruary_Issue10772()
    {
        var mask = new DateMask("dd-MM-yyyy");
        mask.SetText("01-02-2025");
        mask.Text.Should().Be("01-02-2025");
        // the leading 3 must not be padded to 03 based on the previous text's month (February)
        mask.SetText("31-01-2025");
        mask.Text.Should().Be("31-01-2025");
    }

    [Test]
    public void DateMask_Insert_AfterSelectAll_DoesNotUseStaleMonth()
    {
        var mask = new DateMask("dd.MM.yyyy");
        mask.SetText("01.02.2025");
        mask.Selection = (0, 10);
        mask.Insert("3");
        mask.ToString().Should().Be("3|");
    }

    [Test]
    public void DateMask_GetCleanText_CleanDelimiters_StripsDateSeparators()
    {
        // CleanDelimiters must drop the date separators, leaving only the digit blocks.
        var mask = new DateMask("MM/dd/yyyy") { CleanDelimiters = true };
        mask.Insert("12/31/2023");
        mask.Text.Should().Be("12/31/2023");
        mask.GetCleanText().Should().Be("12312023");
    }

    [Test]
    public void DateMask_FullYearZero_AllowsFebruary29()
    {
        // Year 0000 is treated as a leap year (GetDaysInMonth substitutes year 4), so Feb 29 is not clamped to 28.
        var mask = new DateMask("yyyy-MM-dd");
        mask.Insert("0000-02-29");
        mask.Text.Should().Be("0000-02-29");
    }

    [Test]
    public void DateMask_AprilWith31Days()
    {
        // Arrange
        var mask = new DateMask("MM/dd/yyyy");

        // Act
        mask.Insert("04/31/2023");

        // Assert - April has 30 days
        mask.Text.Should().Be("04/30/2023");
    }

    [Test]
    public void DateMask_PartialInput_MonthOnly()
    {
        // Arrange
        var mask = new DateMask("MM/dd/yyyy");

        // Act
        mask.Insert("12");

        // Assert
        mask.Text.Should().Be("12/");
    }

    [Test]
    public void DateMask_PartialInput_MonthAndDay()
    {
        // Arrange
        var mask = new DateMask("MM/dd/yyyy");

        // Act
        mask.Insert("1231");

        // Assert
        mask.Text.Should().Be("12/31/");
    }

    [Test]
    public void DateMask_ZeroMonth_ConvertsToOne()
    {
        // Arrange
        var mask = new DateMask("MM/dd/yyyy");

        // Act
        mask.Insert("00/15/2023");

        // Assert
        mask.Text.Should().Be("01/15/2023");
    }

    [Test]
    public void DateMask_ZeroDay_ConvertsToOne()
    {
        // Arrange
        var mask = new DateMask("MM/dd/yyyy");

        // Act
        mask.Insert("12/00/2023");

        // Assert
        mask.Text.Should().Be("12/01/2023");
    }

    [Test]
    public void DateMask_MonthYear_Format()
    {
        // Arrange
        var mask = new DateMask("MM/yyyy");

        // Act
        mask.Insert("12/2023");

        // Assert
        mask.Text.Should().Be("12/2023");
    }

    [Test]
    public void DateMask_YearMonth_Format()
    {
        // Arrange
        var mask = new DateMask("yyyy/MM");

        // Act
        mask.Insert("2023/12");

        // Assert
        mask.Text.Should().Be("2023/12");
    }

    [Test]
    [TestCase("MM/dd/yyyy", "1/1/2024", "01/01/2024")]
    [TestCase("MM/dd/yyyy", "2/2/2024", "02/02/2024")]
    [TestCase("MM/dd/yyyy", "3/3/2024", "03/03/2024")]
    [TestCase("MM/dd/yyyy", "10/3/2024", "10/03/2024")]
    [TestCase("MM/dd/yyyy", "11/2/2024", "11/02/2024")]
    [TestCase("MM/dd/yyyy", "1/15/2024", "01/15/2024")]
    [TestCase("MM/dd/yy", "1/2/24", "01/02/24")]
    [TestCase("dd.MM.yyyy", "1.3.2024", "01.03.2024")]
    [TestCase("dd.MM.yyyy", "3.1.2024", "03.01.2024")]
    [TestCase("yyyy-MM-dd", "2024-1-03", "2024-01-03")]
    [TestCase("yyyy-MM-dd", "2024-1-3", "2024-01-3")]
    [TestCase("MM/yyyy", "1/2024", "01/2024")]
    [TestCase("MM / dd / yyyy", "1 / 3 / 2024", "01 / 03 / 2024")]
    [TestCase("MM / dd / yyyy", "1/3/2024", "01 / 03 / 2024")]
    [TestCase("yyyy. MM. dd.", "2024. 1. 03.", "2024. 01. 03.")]
    [TestCase("yyyy. MM.", "2024. 1.9", "2024. 01.")]
    [TestCase("MM/dd/yyyy", "0/1/2024", "01/20/24")]
    [TestCase("MM/dd/yyyy", "01/0/2024", "01/02/024")]
    public void DateMask_SingleDigitMonthOrDayBeforeDelimiter_PadsWithLeadingZero(string pattern, string input, string expected)
    {
        var mask = new DateMask(pattern);

        mask.SetText(input);

        mask.Text.Should().Be(expected);
    }

    [Test]
    public void DateMask_CustomChars_SingleDigitMonthAndDayBeforeDelimiter_Issue9898()
    {
        var mask = new DateMask("MM/DD/YYYY", 'Y', 'M', 'D');

        mask.SetText("1/1/2024");
        mask.Text.Should().Be("01/01/2024");

        mask.SetText("11/2/2024");
        mask.Text.Should().Be("11/02/2024");

        mask.SetText("3/3/2024");
        mask.Text.Should().Be("03/03/2024");

        mask.SetText("10/3/2024");
        mask.Text.Should().Be("10/03/2024");
    }

    [Test]
    public void DateMask_InteractiveDelimiterAfterSingleDigit_PadsWithoutBreakingPlaceholderOrMidTextEdits()
    {
        // Interactive typing without placeholder: 1 / 3 / 2024
        var mask = new DateMask("MM/dd/yyyy");
        mask.Insert("");
        mask.Insert(null);
        mask.Insert("/");
        mask.ToString().Should().Be("|");
        mask.Insert("1");
        mask.Insert("");
        mask.Insert(null);
        mask.ToString().Should().Be("1|");
        mask.Insert("/");
        mask.ToString().Should().Be("01/|");
        mask.Insert("/");
        mask.ToString().Should().Be("01/|");
        mask.Insert("3");
        mask.ToString().Should().Be("01/3|");
        mask.Insert("/");
        mask.ToString().Should().Be("01/03/|");
        mask.Insert("2024");
        mask.ToString().Should().Be("01/03/2024|");
        mask.Insert("/");
        mask.ToString().Should().Be("01/03/2024|");

        // Zero before separator is not padded into "00"
        mask.SetText("0");
        mask.Insert("/");
        mask.ToString().Should().Be("0|");
        mask.SetText("01/0");
        mask.Insert("/");
        mask.ToString().Should().Be("01/0|");

        // Pressing delimiter inside an already-entered date must not shift existing digits
        mask.SetText("12/05/2024");
        mask.CaretPos = 1;
        mask.Insert("/");
        mask.Text.Should().Be("12/05/2024");

        // Mid-text digit insert must not spuriously pad digits re-aligned in afterText
        mask.SetText("01/05/2024");
        mask.CaretPos = 0;
        mask.Insert("1");
        mask.Text.Should().Be("10/10/5202");

        // Replacing a selection with a delimiter or delimited tail still pads the remaining single digit
        mask.SetText("12/05/2024");
        mask.Selection = (1, 10);
        mask.Insert("/");
        mask.ToString().Should().Be("01/|");

        mask.SetText("12/05/2024");
        mask.Selection = (1, 10);
        mask.Insert("/3/2024");
        mask.ToString().Should().Be("01/03/2024|");

        mask.SetText("1");
        mask.Selection = (1, 1);
        mask.Insert("/");
        mask.ToString().Should().Be("01/|");

        // Placeholder and clean-text round-trips ("1//", "01/2/") must not pad prematurely
        var placeholderMask = new DateMask("MM/dd/yyyy") { Placeholder = '_' };
        placeholderMask.Insert("1");
        placeholderMask.Insert("_");
        placeholderMask.ToString().Should().Be("1_/|__/____");
        placeholderMask = new DateMask("MM/dd/yyyy") { Placeholder = '_' };
        placeholderMask.Insert("1");
        placeholderMask.SetText(placeholderMask.GetCleanText());
        placeholderMask.Text.Should().Be("1_/__/____");
        placeholderMask.UpdateFrom(new DateMask("MM/dd/yyyy") { Placeholder = '_' });
        placeholderMask.ToString().Should().Be("1|_/__/____");
        placeholderMask.Insert("2");
        placeholderMask.ToString().Should().Be("12/|__/____");
        placeholderMask.Insert("2");
        placeholderMask.SetText(placeholderMask.GetCleanText());
        placeholderMask.Text.Should().Be("12/2_/____");
        placeholderMask.Insert("5");
        placeholderMask.Insert("2024");
        placeholderMask.Text.Should().Be("12/25/2024");

        // Removing Placeholder via UpdateFrom must not prematurely pad "1_/__/____"
        placeholderMask.Clear();
        placeholderMask.Insert("1");
        placeholderMask.UpdateFrom(new DateMask("MM/dd/yyyy"));
        placeholderMask.Text.Should().Be("1");

        // Interactive typing with placeholder: 1 / 3 / 2024
        placeholderMask = new DateMask("MM/dd/yyyy") { Placeholder = '_' };
        placeholderMask.Insert("1");
        placeholderMask.Insert("/");
        placeholderMask.ToString().Should().Be("01/|__/____");
        placeholderMask.Insert("3");
        placeholderMask.Insert("/");
        placeholderMask.ToString().Should().Be("01/03/|____");
        placeholderMask.Insert("2024");
        placeholderMask.ToString().Should().Be("01/03/2024|");

        // Batch SetText with placeholder still pads before real separator
        placeholderMask.SetText("1/3/2024");
        placeholderMask.Text.Should().Be("01/03/2024");

        // Pressing delimiter after an unfilled day placeholder must not rewrite the placeholder into "0_"
        placeholderMask.SetText("01");
        placeholderMask.CaretPos = 4;
        placeholderMask.Insert("/");
        placeholderMask.Text.Should().Be("01/__/____");

        // Multi-character delimiter masks: caret at end of month/day before " / " must not corrupt already-entered digits
        var multiSepMask = new DateMask("MM / dd / yyyy") { Placeholder = '_' };
        multiSepMask.SetText("1 ");
        multiSepMask.Text.Should().Be("1_ / __ / ____");
        multiSepMask.SetText("01");
        multiSepMask.CaretPos = 2;
        multiSepMask.Insert("/");
        multiSepMask.Text.Should().Be("01 / __ / ____");
        multiSepMask.SetText("01 / 02");
        multiSepMask.CaretPos = 7;
        multiSepMask.Insert("/");
        multiSepMask.Text.Should().Be("01 / 02 / ____");

        // Placeholder equal to the mask's own delimiter must never trigger separator padding
        var sameCharMask = new DateMask("MM_dd_yyyy") { Placeholder = '_' };
        sameCharMask.Insert("1");
        sameCharMask.Insert("_");
        sameCharMask.Text.Should().Be("1_________");
        sameCharMask.SetText("12252024");
        sameCharMask.Text.Should().Be("12_25_2024");
    }

    [Test]
    public void DateMask_NonMatchingOrAbsentFieldDelimiter_DoesNotPad()
    {
        // Only the delimiter immediately following the field should trigger padding
        var mixedMask = new DateMask("MM/dd-yyyy");
        mixedMask.Insert("1");
        mixedMask.Insert("-");
        mixedMask.ToString().Should().Be("1|");
        mixedMask.Insert("/");
        mixedMask.ToString().Should().Be("01/|");
        mixedMask.Insert("3");
        mixedMask.Insert("/");
        mixedMask.ToString().Should().Be("01/3|");
        mixedMask.Insert("-");
        mixedMask.ToString().Should().Be("01/03-|");

        var compactMonthDay = new DateMask("MMdd/yyyy");
        compactMonthDay.Insert("1");
        compactMonthDay.Insert("/");
        compactMonthDay.ToString().Should().Be("1|");

        var trailingMonth = new DateMask("yyyy-MM");
        trailingMonth.Insert("20241");
        trailingMonth.Insert("-");
        trailingMonth.ToString().Should().Be("2024-1|");

        // Literal digits in fixed-century masks must not be treated as field separators
        var fixedCenturyMonth = new DateMask("MM/20yy");
        fixedCenturyMonth.Insert("1");
        fixedCenturyMonth.Insert("2");
        fixedCenturyMonth.ToString().Should().Be("12/2|");
        fixedCenturyMonth.SetText("12025");
        fixedCenturyMonth.Text.Should().Be("12/2025");
        fixedCenturyMonth.SetText("1/025");
        fixedCenturyMonth.Text.Should().Be("01/2025");

        var fixedCenturyDay = new DateMask("MM/dd/19yy");
        fixedCenturyDay.Insert("01");
        fixedCenturyDay.Insert("1");
        fixedCenturyDay.Insert("1");
        fixedCenturyDay.ToString().Should().Be("01/11/19|");
        fixedCenturyDay.SetText("1/1/19");
        fixedCenturyDay.Text.Should().Be("01/01/1919");
    }
}
