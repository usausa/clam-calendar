namespace Example.Models;

public static class SampleAdventSchedule
{
    private static readonly Color Burnable = Color.FromArgb("#5C6C80");
    private static readonly Color Recyclable = Color.FromArgb("#287F83");
    private static readonly Color Leave = Color.FromArgb("#536EAA");
    private static readonly Color Travel = Color.FromArgb("#AA7851");
    private static readonly Color Party = Color.FromArgb("#A94D79");

    private static readonly DateOnly FirstDate = new(2026, 12, 1);

    private static readonly (DateOnly Start, DateOnly End, string Title, Color Background)[] EventTemplates =
    [
        (new(2026, 12, 9), new(2026, 12, 11), "年休", Leave),
        (new(2026, 12, 19), new(2026, 12, 21), "温泉旅行", Travel),
        (new(2026, 12, 24), new(2026, 12, 25), "Xmas", Party),
        (new(2026, 12, 28), new(2026, 12, 28), "年休", Leave),
        (new(2026, 12, 31), new(2026, 12, 31), "帰省", Travel),
        (new(2027, 1, 1), new(2027, 1, 3), "お正月休み", Travel)
    ];

    // One stamp a day from December 1 to January 10
    private static readonly string[] Glyphs =
    [
        "📚", "🎧", "🎵", "📺", "🎤", "🎫", "🎮", "☕", "🛍️", "📦",
        "⭐", "🎸", "🎂", "📝", "🎬", "🎶", "🧸", "📖", "🎟️", "📸",
        "☀️", "🎁", "🎄", "🍰", "🎅", "🕯️", "🎤", "💌", "🚄", "📚",
        "🎆", "🎍", "🧧", "🍊", "⛩️", "🐇", "🪁", "🍵", "🧣", "🎎",
        "💐"
    ];

    public static IReadOnlyList<CalendarEvent> CreateEvents() =>
    [
        .. Enumerable.Range(0, 31).Select(static x => FirstDate.AddDays(x)).Select(CreateCollection).OfType<CalendarEvent>(),
        .. EventTemplates.Select(static x => CreateEvent(x.Start, x.End, x.Title, x.Background))
    ];

    private static CalendarEvent? CreateCollection(DateOnly date) => date.DayOfWeek switch
    {
        DayOfWeek.Monday or DayOfWeek.Thursday => CreateEvent(date, date, "可燃", Burnable, "🗑️"),
        DayOfWeek.Tuesday => CreateEvent(date, date, "資源", Recyclable, "♻️"),
        _ => null
    };

    private static CalendarEvent CreateEvent(DateOnly start, DateOnly end, string title, Color background, string? glyph = null) => new()
    {
        Title = title,
        LeadingGlyph = glyph,
        StartDate = start,
        EndDate = end,
        BackgroundColor = background,
        TextColor = Colors.White
    };

    public static IReadOnlyList<CalendarStamp> CreateStamps() =>
    [
        .. Glyphs.Select(static (x, i) => new CalendarStamp
        {
            Date = FirstDate.AddDays(i),
            Glyph = x,
            Position = CalendarStampPosition.BottomRight,
            FontSize = 25
        })
    ];
}
