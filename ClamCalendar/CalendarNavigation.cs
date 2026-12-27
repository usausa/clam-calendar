namespace ClamCalendar;

using ClamCalendar.Layout;

// Month arithmetic of ClamCalendarView kept free of bindable properties so it can be unit tested
internal static class CalendarNavigation
{
    private const int DaysPerWeek = CalendarEventPlacer.DaysPerWeek;

    private static readonly TimeSpan DateCheckInterval = TimeSpan.FromMinutes(1);

    public static DateOnly FirstOfMonth(DateOnly date) => new(date.Year, date.Month, 1);

    public static int MonthIndex(DateOnly date) => (date.Year * 12) + date.Month;

    public static DateOnly FirstShownMonth(DayOfWeek firstDayOfWeek, bool fixedWeekRows) =>
        CalendarMonthBuilder.FitsCalendar(DateOnly.MinValue, firstDayOfWeek, fixedWeekRows) ? DateOnly.MinValue : new DateOnly(DateOnly.MinValue.Year, 2, 1);

    public static DateOnly LastShownMonth(DayOfWeek firstDayOfWeek, bool fixedWeekRows)
    {
        var last = FirstOfMonth(DateOnly.MaxValue);
        return CalendarMonthBuilder.FitsCalendar(last, firstDayOfWeek, fixedWeekRows) ? last : new DateOnly(DateOnly.MaxValue.Year, 11, 1);
    }

    public static DateOnly ShownMonth(DateOnly date, DayOfWeek firstDayOfWeek, bool fixedWeekRows) =>
        ClampMonth(date, FirstShownMonth(firstDayOfWeek, fixedWeekRows), LastShownMonth(firstDayOfWeek, fixedWeekRows));

    // First day of the month that is months away, or null when the calendar cannot represent it
    public static DateOnly? OffsetMonth(DateOnly date, int months, DayOfWeek firstDayOfWeek, bool fixedWeekRows)
    {
        var first = FirstShownMonth(firstDayOfWeek, fixedWeekRows);
        var last = LastShownMonth(firstDayOfWeek, fixedWeekRows);
        var index = MonthIndex(ClampMonth(date, first, last)) - 1 + months;
        if ((index < MonthIndex(first) - 1) || (index > MonthIndex(last) - 1))
        {
            return null;
        }

        return new DateOnly(index / 12, (index % 12) + 1, 1);
    }

    // First day of the nearest month inside the limits
    public static DateOnly ClampMonth(DateOnly date, DateOnly? min, DateOnly? max)
    {
        var first = FirstOfMonth(date);
        if ((min is { } lower) && (first < FirstOfMonth(lower)))
        {
            return FirstOfMonth(lower);
        }

        if ((max is { } upper) && (first > FirstOfMonth(upper)))
        {
            return FirstOfMonth(upper);
        }

        return first;
    }

    public static bool LeadsInsideLimits(DateOnly date, int months, DateOnly? min, DateOnly? max)
    {
        var distance = MonthIndex(ClampMonth(date, min, max)) - MonthIndex(date);
        return (distance == 0) || (Math.Sign(distance) == Math.Sign(months));
    }

    public static (int Week, int Column)? LocatePosition(CalendarDateRange range, DateOnly date)
    {
        if (!range.Contains(date))
        {
            return null;
        }

        var offset = date.DayNumber - range.Start.DayNumber;
        return (offset / DaysPerWeek, offset % DaysPerWeek);
    }

    public static TimeSpan NextDateCheckDelay(DateTime now)
    {
        var untilTomorrow = (TimeSpan.FromDays(1) - now.TimeOfDay) + TimeSpan.FromSeconds(1);
        return untilTomorrow < DateCheckInterval ? untilTomorrow : DateCheckInterval;
    }
}
