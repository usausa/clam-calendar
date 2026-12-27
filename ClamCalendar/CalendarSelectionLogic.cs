namespace ClamCalendar;

using ClamCalendar.Layout;

// Selection rules of ClamCalendarView kept free of bindable properties so they can be unit tested
internal static class CalendarSelectionLogic
{
    private const int DaysPerWeek = CalendarEventPlacer.DaysPerWeek;

    public static bool IsDisabled(DateOnly date, DateOnly? min, DateOnly? max, IReadOnlySet<DateOnly>? disabled) =>
        ((min is { } lower) && (date < lower)) || ((max is { } upper) && (date > upper)) || ((disabled is not null) && disabled.Contains(date));

    // The same date again clears the selection when deselecting is allowed
    public static DateOnly? TapSingle(DateOnly? current, DateOnly date, bool allowDeselect) =>
        current == date ? (allowDeselect ? null : date) : date;

    // Toggles the date and drops the ones disabled since they were selected; adding stops at the limit
    public static bool TapMultiple(IList<DateOnly> dates, DateOnly date, int maxSelectableDays, Func<DateOnly, bool> isDisabled)
    {
        ArgumentNullException.ThrowIfNull(dates);
        ArgumentNullException.ThrowIfNull(isDisabled);
        var selected = dates.Contains(date);
        if (!selected && (maxSelectableDays > 0) && (dates.Count(x => !isDisabled(x)) >= maxSelectableDays))
        {
            return false;
        }

        for (var i = dates.Count - 1; i >= 0; i--)
        {
            if ((dates[i] == date) || isDisabled(dates[i]))
            {
                dates.RemoveAt(i);
            }
        }

        if (!selected)
        {
            dates.Add(date);
        }

        return true;
    }

    // The first tap starts a range, the second completes it in either order; a range that is too long or crosses a disabled date starts over at the tapped date
    public static (DateOnly? Start, DateOnly? End) TapRange(DateOnly? start, DateOnly? end, DateOnly date, int maxSelectableDays, Func<DateOnly, bool> isDisabled)
    {
        ArgumentNullException.ThrowIfNull(isDisabled);
        if ((start is not { } first) || (end is not null))
        {
            return (date, null);
        }

        var (rangeStart, rangeEnd) = Normalize(first, date);
        var days = (rangeEnd.DayNumber - rangeStart.DayNumber) + 1;
        if ((maxSelectableDays > 0) && (days > maxSelectableDays))
        {
            return (date, null);
        }

        for (var number = rangeStart.DayNumber; number <= rangeEnd.DayNumber; number++)
        {
            if (isDisabled(DateOnly.FromDayNumber(number)))
            {
                return (date, null);
            }
        }

        return (rangeStart, rangeEnd);
    }

    public static DateOnly WeekStart(DateOnly date, DayOfWeek firstDayOfWeek) =>
        date.AddDays(-(((int)date.DayOfWeek - (int)firstDayOfWeek + DaysPerWeek) % DaysPerWeek));

    public static List<DateOnly> SelectWeek(DateOnly date, DayOfWeek firstDayOfWeek, Func<DateOnly, bool> isDisabled)
    {
        var start = WeekStart(date, firstDayOfWeek);
        var dates = new List<DateOnly>(DaysPerWeek);
        for (var offset = 0; offset < DaysPerWeek; offset++)
        {
            var current = start.AddDays(offset);
            if (!isDisabled(current))
            {
                dates.Add(current);
            }
        }

        return dates;
    }

    public static (DateOnly Start, DateOnly End) Normalize(DateOnly start, DateOnly end) =>
        start <= end ? (start, end) : (end, start);

    // Inclusive of both ends. A range with only its start tapped selects that day so the first tap is visible
    public static bool IsInRange(DateOnly date, DateOnly? start, DateOnly? end)
    {
        if (start is not { } first)
        {
            return false;
        }

        if (end is not { } last)
        {
            return date == first;
        }

        var (rangeStart, rangeEnd) = Normalize(first, last);
        return (date >= rangeStart) && (date <= rangeEnd);
    }
}
