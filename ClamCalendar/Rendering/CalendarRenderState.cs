namespace ClamCalendar.Rendering;

using System.Globalization;

using SkiaSharp;

// Everything the renderer needs besides the layout: texts, culture, selection callbacks and the month slide animation
internal sealed class CalendarRenderState
{
    public CultureInfo Culture { get; set; } = CultureInfo.CurrentCulture;

    public CalendarTextFormat HeaderFormat { get; set; } = CalendarTextFormat.Default;

    public Func<CalendarMonth, string>? HeaderFormatter { get; set; }

    public CalendarWeekdayNameFormat WeekdayNameFormat { get; set; }

    public string PrevButtonText { get; set; } = "◀";

    public string NextButtonText { get; set; } = "▶";

    public string TodayButtonText { get; set; } = "Today";

    public bool CanNavigateBackward { get; set; } = true;

    public bool CanNavigateForward { get; set; } = true;

    public bool MonthIndicatorVisible { get; set; }

    public bool OutsideMonthDaysVisible { get; set; } = true;

    public Func<DateOnly, bool>? IsSelected { get; set; }

    // Dates of a selected range, both ends included
    public Func<DateOnly, bool>? IsInRange { get; set; }

    public Func<DateOnly, bool>? IsDisabled { get; set; }

    public Action<SKCanvas, CalendarDayPaintContext>? DayPainter { get; set; }

    // Horizontal offset of the body in DIP and its opacity while the month slides in
    public float SlideOffset { get; set; }

    public float SlideOpacity { get; set; } = 1;
}
