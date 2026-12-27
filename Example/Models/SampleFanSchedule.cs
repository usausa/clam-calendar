namespace Example.Models;

public static class SampleFanSchedule
{
    private static readonly Color Stream = Color.FromArgb("#D7C9F7");
    private static readonly Color Live = Color.FromArgb("#F6B9D9");
    private static readonly Color Goods = Color.FromArgb("#BAE8DE");
    private static readonly Color Text = Color.FromArgb("#4C3D5E");

    private static readonly (int Start, int End, string Title, Color Background, string? Glyph)[] EventTemplates =
    [
        (3, 3, "新曲配信", Stream, null),
        (5, 5, "ライブ", Live, null),
        (7, 7, "メン限", Stream, null),
        (10, 10, "グッズ", Goods, null),
        (12, 12, "歌枠", Stream, null),
        (13, 13, "誕生日", Live, "♥"),
        (16, 16, "ラジオ", Stream, null),
        (19, 20, "ファンミ遠征", Live, null),
        (22, 22, "通販予約", Goods, null),
        (24, 24, "Xmas配信", Stream, null),
        (26, 26, "振り返り", Stream, null),
        (27, 27, "年末LIVE", Live, null),
        (29, 30, "冬コミ遠征", Goods, null),
        (31, 31, "年越し", Stream, null)
    ];

    private static readonly (int Day, string Glyph, CalendarStampPosition Position, double FontSize)[] StampTemplates =
    [
        (3, "🎵", CalendarStampPosition.BottomCenter, 28),
        (5, "🎤", CalendarStampPosition.BottomLeft, 32),
        (10, "🛍️", CalendarStampPosition.BottomCenter, 28),
        (12, "🎸", CalendarStampPosition.TopRight, 17),
        (13, "🎂", CalendarStampPosition.BottomLeft, 32),
        (19, "🎟️", CalendarStampPosition.BottomLeft, 28),
        (20, "📸", CalendarStampPosition.BottomCenter, 28),
        (24, "🎄", CalendarStampPosition.BottomCenter, 28),
        (26, "⭐", CalendarStampPosition.TopRight, 17),
        (27, "🎤", CalendarStampPosition.BottomCenter, 32),
        (29, "🚄", CalendarStampPosition.BottomLeft, 28),
        (30, "📚", CalendarStampPosition.BottomRight, 28),
        (31, "✨", CalendarStampPosition.BottomCenter, 28)
    ];

    public static IReadOnlyList<CalendarEvent> CreateEvents() =>
    [
        .. EventTemplates.Select(static x => new CalendarEvent
        {
            Title = x.Title,
            LeadingGlyph = x.Glyph,
            StartDate = new DateOnly(2026, 12, x.Start),
            EndDate = new DateOnly(2026, 12, x.End),
            BackgroundColor = x.Background,
            TextColor = Text
        })
    ];

    public static IReadOnlyList<CalendarStamp> CreateStamps() =>
    [
        .. StampTemplates.Select(static x => new CalendarStamp
        {
            Date = new DateOnly(2026, 12, x.Day),
            Glyph = x.Glyph,
            Position = x.Position,
            FontSize = x.FontSize
        })
    ];
}
