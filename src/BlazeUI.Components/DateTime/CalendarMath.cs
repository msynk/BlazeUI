using System.Globalization;

namespace BlazeUI.Components;

/// <summary>
/// Pure, renderer-free date math for <see cref="Calendar"/> and
/// <see cref="DatePicker"/>: building the fixed six-week month grid (first-day-of-week
/// aware), ordering weekday headers, resolving week ranges, clamping to a range and
/// computing the next roving-focus target with month rollover. Kept separate so the
/// logic is unit-testable without a component renderer.
/// </summary>
public static class CalendarMath
{
    /// <summary>The number of week rows in a month grid. Fixed at six so the grid never changes height.</summary>
    public const int WeeksPerGrid = 6;

    /// <summary>The number of day columns in a week.</summary>
    public const int DaysPerWeek = 7;

    /// <summary>The total number of day cells in a month grid (<see cref="WeeksPerGrid"/> × <see cref="DaysPerWeek"/>).</summary>
    public const int CellsPerGrid = WeeksPerGrid * DaysPerWeek;

    /// <summary>
    /// The first day of the week to lay the grid out from: <paramref name="explicitFirstDay"/>
    /// when supplied, otherwise the culture's <see cref="DateTimeFormatInfo.FirstDayOfWeek"/>.
    /// </summary>
    public static DayOfWeek ResolveFirstDayOfWeek(CultureInfo culture, DayOfWeek? explicitFirstDay)
    {
        ArgumentNullException.ThrowIfNull(culture);
        return explicitFirstDay ?? culture.DateTimeFormat.FirstDayOfWeek;
    }

    /// <summary>The seven <see cref="DayOfWeek"/> values in display order, starting at <paramref name="firstDayOfWeek"/>.</summary>
    public static IReadOnlyList<DayOfWeek> WeekdayOrder(DayOfWeek firstDayOfWeek)
    {
        var days = new DayOfWeek[DaysPerWeek];
        for (var i = 0; i < DaysPerWeek; i++)
        {
            days[i] = (DayOfWeek)(((int)firstDayOfWeek + i) % DaysPerWeek);
        }

        return days;
    }

    /// <summary>The number of days (0..6) from <paramref name="firstDayOfWeek"/> up to <paramref name="day"/>.</summary>
    public static int DayOffset(DayOfWeek day, DayOfWeek firstDayOfWeek)
        => (((int)day - (int)firstDayOfWeek) % DaysPerWeek + DaysPerWeek) % DaysPerWeek;

    /// <summary>The first day of the week containing <paramref name="date"/>, given <paramref name="firstDayOfWeek"/>.</summary>
    public static DateOnly StartOfWeek(DateOnly date, DayOfWeek firstDayOfWeek)
        => SafeAddDays(date, -DayOffset(date.DayOfWeek, firstDayOfWeek));

    /// <summary>The last day of the week containing <paramref name="date"/>, given <paramref name="firstDayOfWeek"/>.</summary>
    public static DateOnly EndOfWeek(DateOnly date, DayOfWeek firstDayOfWeek)
        => SafeAddDays(StartOfWeek(date, firstDayOfWeek), DaysPerWeek - 1);

    /// <summary>The first cell of the month grid: the start of the week containing the 1st of the month.</summary>
    public static DateOnly GridStart(int year, int month, DayOfWeek firstDayOfWeek)
        => StartOfWeek(new DateOnly(year, month, 1), firstDayOfWeek);

    /// <summary>
    /// Builds the fixed six-week (42-cell) grid for <paramref name="year"/>/<paramref name="month"/>,
    /// laid out from <paramref name="firstDayOfWeek"/>. The grid spans the days of the month plus the
    /// adjacent leading/trailing days needed to fill complete weeks.
    /// </summary>
    public static IReadOnlyList<DateOnly> BuildMonthGrid(int year, int month, DayOfWeek firstDayOfWeek)
    {
        var start = GridStart(year, month, firstDayOfWeek);
        var cells = new DateOnly[CellsPerGrid];
        for (var i = 0; i < cells.Length; i++)
        {
            cells[i] = SafeAddDays(start, i);
        }

        return cells;
    }

    /// <summary>Whether <paramref name="date"/> falls in the given display month.</summary>
    public static bool IsSameMonth(DateOnly date, int year, int month)
        => date.Year == year && date.Month == month;

    /// <summary>Whether <paramref name="date"/> is within the optional inclusive [<paramref name="min"/>, <paramref name="max"/>] range.</summary>
    public static bool IsInRange(DateOnly date, DateOnly? min, DateOnly? max)
        => (min is not { } lo || date >= lo) && (max is not { } hi || date <= hi);

    /// <summary>Clamps <paramref name="date"/> into the optional inclusive [<paramref name="min"/>, <paramref name="max"/>] range.</summary>
    public static DateOnly Clamp(DateOnly date, DateOnly? min, DateOnly? max)
    {
        if (min is { } lo && date < lo)
        {
            return lo;
        }

        if (max is { } hi && date > hi)
        {
            return hi;
        }

        return date;
    }

    /// <summary>
    /// The roving-focus target after moving <paramref name="focus"/> by <paramref name="days"/> days
    /// (negative moves back), clamped into [<paramref name="min"/>, <paramref name="max"/>]. Moving past a
    /// month edge naturally rolls into the adjacent month.
    /// </summary>
    public static DateOnly MoveFocusDays(DateOnly focus, int days, DateOnly? min, DateOnly? max)
        => Clamp(SafeAddDays(focus, days), min, max);

    /// <summary>
    /// The roving-focus target after moving <paramref name="focus"/> by <paramref name="months"/> months
    /// (day-of-month clamped to the target month's length), clamped into [<paramref name="min"/>, <paramref name="max"/>].
    /// </summary>
    public static DateOnly MoveFocusMonths(DateOnly focus, int months, DateOnly? min, DateOnly? max)
        => Clamp(SafeAddMonths(focus, months), min, max);

    /// <summary>
    /// The roving-focus target after moving <paramref name="focus"/> by <paramref name="years"/> years,
    /// clamped into [<paramref name="min"/>, <paramref name="max"/>].
    /// </summary>
    public static DateOnly MoveFocusYears(DateOnly focus, int years, DateOnly? min, DateOnly? max)
        => Clamp(SafeAddMonths(focus, years * 12), min, max);

    /// <summary>
    /// Re-anchors <paramref name="day"/> into <paramref name="year"/>/<paramref name="month"/>, keeping the
    /// day-of-month but clamping it to the target month's length (e.g. Jan 31 → Feb 28).
    /// </summary>
    public static DateOnly ClampDayToMonth(DateOnly day, int year, int month)
    {
        var lastDay = DateTime.DaysInMonth(year, month);
        return new DateOnly(year, month, Math.Min(day.Day, lastDay));
    }

    /// <summary>Adds <paramref name="days"/> to <paramref name="date"/>, saturating at <see cref="DateOnly"/>'s bounds instead of throwing.</summary>
    public static DateOnly SafeAddDays(DateOnly date, int days)
    {
        var dayNumber = (long)date.DayNumber + days;
        var clamped = Math.Clamp(dayNumber, DateOnly.MinValue.DayNumber, DateOnly.MaxValue.DayNumber);
        return DateOnly.FromDayNumber((int)clamped);
    }

    /// <summary>Adds <paramref name="months"/> to <paramref name="date"/>, saturating at <see cref="DateOnly"/>'s bounds instead of throwing.</summary>
    public static DateOnly SafeAddMonths(DateOnly date, int months)
    {
        try
        {
            return date.AddMonths(months);
        }
        catch (ArgumentOutOfRangeException)
        {
            return months < 0 ? DateOnly.MinValue : DateOnly.MaxValue;
        }
    }
}
