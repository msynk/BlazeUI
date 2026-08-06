using System.Globalization;
using BlazeUI.Components;
using Xunit;

namespace BlazeUI.Forms.Tests;

public sealed class CalendarMathTests
{
    [Fact]
    public void BuildMonthGrid_Always_Has42Cells_InSixWeeks()
    {
        var grid = CalendarMath.BuildMonthGrid(2024, 6, DayOfWeek.Sunday);
        Assert.Equal(42, grid.Count);
        Assert.Equal(CalendarMath.WeeksPerGrid * CalendarMath.DaysPerWeek, grid.Count);
    }

    [Fact]
    public void BuildMonthGrid_FebLeapYear_Sunday_StartsOnLeadingSunday_AndIncludesFeb29()
    {
        // Feb 2024 is a leap year; Feb 1 2024 is a Thursday.
        var grid = CalendarMath.BuildMonthGrid(2024, 2, DayOfWeek.Sunday);

        // The grid backs up to the Sunday before the 1st (Jan 28 2024).
        Assert.Equal(new DateOnly(2024, 1, 28), grid[0]);
        Assert.Contains(new DateOnly(2024, 2, 29), grid);

        var febDays = grid.Count(d => d.Month == 2 && d.Year == 2024);
        Assert.Equal(29, febDays);
    }

    [Fact]
    public void BuildMonthGrid_FebLeapYear_Monday_BacksUpToLeadingMonday()
    {
        // With Monday as the first day, the grid backs up to Jan 29 2024.
        var grid = CalendarMath.BuildMonthGrid(2024, 2, DayOfWeek.Monday);
        Assert.Equal(new DateOnly(2024, 1, 29), grid[0]);
        Assert.Equal(new DateOnly(2024, 2, 1), grid[3]); // Mon,Tue,Wed,Thu(1st)
    }

    [Fact]
    public void BuildMonthGrid_NonLeapFeb_Has28Days()
    {
        var grid = CalendarMath.BuildMonthGrid(2023, 2, DayOfWeek.Sunday);
        Assert.Contains(new DateOnly(2023, 2, 28), grid);
        Assert.Equal(28, grid.Count(d => d is { Month: 2, Year: 2023 }));
    }

    [Theory]
    [InlineData(DayOfWeek.Sunday, DayOfWeek.Sunday, DayOfWeek.Saturday)]
    [InlineData(DayOfWeek.Monday, DayOfWeek.Monday, DayOfWeek.Sunday)]
    public void WeekdayOrder_StartsAtFirstDay_AndWrapsAround(DayOfWeek first, DayOfWeek expectedFirst, DayOfWeek expectedLast)
    {
        var order = CalendarMath.WeekdayOrder(first);
        Assert.Equal(7, order.Count);
        Assert.Equal(expectedFirst, order[0]);
        Assert.Equal(expectedLast, order[6]);
        Assert.Equal(7, order.Distinct().Count());
    }

    [Fact]
    public void StartAndEndOfWeek_Sunday_SpanSevenDays()
    {
        // Wed 2024-06-12 -> week is Sun 06-09 .. Sat 06-15.
        var mid = new DateOnly(2024, 6, 12);
        Assert.Equal(new DateOnly(2024, 6, 9), CalendarMath.StartOfWeek(mid, DayOfWeek.Sunday));
        Assert.Equal(new DateOnly(2024, 6, 15), CalendarMath.EndOfWeek(mid, DayOfWeek.Sunday));
    }

    [Fact]
    public void StartAndEndOfWeek_Monday_SpanSevenDays()
    {
        var mid = new DateOnly(2024, 6, 12);
        Assert.Equal(new DateOnly(2024, 6, 10), CalendarMath.StartOfWeek(mid, DayOfWeek.Monday));
        Assert.Equal(new DateOnly(2024, 6, 16), CalendarMath.EndOfWeek(mid, DayOfWeek.Monday));
    }

    [Fact]
    public void MoveFocusDays_RollsOverMonthEdges()
    {
        // Last day of January -> first day of February.
        Assert.Equal(new DateOnly(2024, 2, 1), CalendarMath.MoveFocusDays(new DateOnly(2024, 1, 31), 1, null, null));
        // First day of March -> last day of a leap February.
        Assert.Equal(new DateOnly(2024, 2, 29), CalendarMath.MoveFocusDays(new DateOnly(2024, 3, 1), -1, null, null));
        // A week forward across a month edge.
        Assert.Equal(new DateOnly(2024, 7, 2), CalendarMath.MoveFocusDays(new DateOnly(2024, 6, 25), 7, null, null));
    }

    [Fact]
    public void MoveFocusDays_ClampsToRange_RefusingToLeaveIt()
    {
        var max = new DateOnly(2024, 6, 30);
        Assert.Equal(max, CalendarMath.MoveFocusDays(max, 1, null, max));

        var min = new DateOnly(2024, 6, 1);
        Assert.Equal(min, CalendarMath.MoveFocusDays(min, -1, min, null));
    }

    [Fact]
    public void MoveFocusMonths_ClampsDayToTargetMonthLength()
    {
        // Jan 31 + 1 month -> Feb 29 (leap year), not an invalid Feb 31.
        Assert.Equal(new DateOnly(2024, 2, 29), CalendarMath.MoveFocusMonths(new DateOnly(2024, 1, 31), 1, null, null));
        // Non-leap year clamps to Feb 28.
        Assert.Equal(new DateOnly(2023, 2, 28), CalendarMath.MoveFocusMonths(new DateOnly(2023, 1, 31), 1, null, null));
    }

    [Fact]
    public void MoveFocusMonths_ClampsIntoRange()
    {
        var max = new DateOnly(2024, 6, 15);
        Assert.Equal(max, CalendarMath.MoveFocusMonths(new DateOnly(2024, 6, 10), 1, null, max));
    }

    [Fact]
    public void MoveFocusYears_ShiftsByTwelveMonths_AndClamps()
    {
        Assert.Equal(new DateOnly(2025, 6, 10), CalendarMath.MoveFocusYears(new DateOnly(2024, 6, 10), 1, null, null));

        var min = new DateOnly(2024, 1, 1);
        Assert.Equal(min, CalendarMath.MoveFocusYears(new DateOnly(2024, 6, 10), -1, min, null));
    }

    [Fact]
    public void ClampDayToMonth_ReanchorsDay_ClampedToMonthLength()
    {
        Assert.Equal(new DateOnly(2024, 2, 29), CalendarMath.ClampDayToMonth(new DateOnly(2024, 1, 31), 2024, 2));
        Assert.Equal(new DateOnly(2023, 2, 28), CalendarMath.ClampDayToMonth(new DateOnly(2023, 1, 31), 2023, 2));
        Assert.Equal(new DateOnly(2024, 6, 10), CalendarMath.ClampDayToMonth(new DateOnly(2024, 1, 10), 2024, 6));
    }

    [Fact]
    public void IsInRange_And_Clamp_RespectInclusiveBounds()
    {
        var min = new DateOnly(2024, 6, 1);
        var max = new DateOnly(2024, 6, 30);

        Assert.True(CalendarMath.IsInRange(min, min, max));
        Assert.True(CalendarMath.IsInRange(max, min, max));
        Assert.False(CalendarMath.IsInRange(new DateOnly(2024, 5, 31), min, max));

        Assert.Equal(min, CalendarMath.Clamp(new DateOnly(2024, 1, 1), min, max));
        Assert.Equal(max, CalendarMath.Clamp(new DateOnly(2024, 12, 31), min, max));
        Assert.Equal(new DateOnly(2024, 6, 15), CalendarMath.Clamp(new DateOnly(2024, 6, 15), min, max));
    }

    [Fact]
    public void ResolveFirstDayOfWeek_PrefersExplicit_ElseCulture()
    {
        var culture = CultureInfo.InvariantCulture; // FirstDayOfWeek == Sunday
        Assert.Equal(DayOfWeek.Sunday, CalendarMath.ResolveFirstDayOfWeek(culture, null));
        Assert.Equal(DayOfWeek.Monday, CalendarMath.ResolveFirstDayOfWeek(culture, DayOfWeek.Monday));
    }

    [Fact]
    public void SafeAddDays_SaturatesAtBounds_InsteadOfThrowing()
    {
        Assert.Equal(DateOnly.MinValue, CalendarMath.SafeAddDays(DateOnly.MinValue, -10));
        Assert.Equal(DateOnly.MaxValue, CalendarMath.SafeAddDays(DateOnly.MaxValue, 10));
    }
}
