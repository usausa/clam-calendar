namespace ClamCalendar;

public sealed class CalendarEvent
{
    private const double DarkLightness = 0.75;

    private static readonly Color DarkText = Color.FromArgb("#424242");

    public string? Key { get; init; }

    public required string Title { get; init; }

    public required DateOnly StartDate { get; init; }

    public required DateOnly EndDate { get; init; }

    public CalendarEventStyle Style { get; init; } = CalendarEventStyle.Filled;

    public Color BackgroundColor { get; init; } = Color.FromArgb("#039BE5");

    public Color? TextColor { get; init; }

    // Drawn before the title, for example an emoji
    public string? LeadingGlyph { get; init; }

    // Drawn before the title as "H:mm" when set
    public TimeSpan? StartTime { get; init; }

    public object? Tag { get; init; }

    public int DurationDays => Math.Max(1, (EndDate.DayNumber - StartDate.DayNumber) + 1);

    public bool IsMultiDay => DurationDays > 1;

    internal Color BarTextColor => field ??= GetLightness(BackgroundColor) < DarkLightness ? Colors.White : DarkText;

    private static double GetLightness(Color color)
    {
        var red = ToLinear(color.Red);
        var green = ToLinear(color.Green);
        var blue = ToLinear(color.Blue);
        var l = Math.Cbrt((0.4122214708 * red) + (0.5363325363 * green) + (0.0514459929 * blue));
        var m = Math.Cbrt((0.2119034982 * red) + (0.6806995451 * green) + (0.1073969566 * blue));
        var s = Math.Cbrt((0.0883024619 * red) + (0.2817188376 * green) + (0.6299787005 * blue));
        return (0.2104542553 * l) + (0.7936177850 * m) - (0.0040720468 * s);
    }

    private static double ToLinear(double value) =>
        value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
}
