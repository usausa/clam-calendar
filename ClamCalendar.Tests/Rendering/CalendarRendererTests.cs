namespace ClamCalendar.Tests.Rendering;

using SkiaSharp;

public sealed class CalendarRendererTests
{
    private const int Width = 350;
    private const int Height = 600;

    private static readonly DateOnly Today = new(2026, 9, 3);

    [Fact]
    public void TitleFollowsTheCultureOrTheFormat()
    {
        // Arrange
        var month = new CalendarMonthBuilder().Build(2026, 9, Today);

        // Act & Assert
        Assert.Equal("September 2026", CalendarRenderer.FormatTitle(month, CultureInfo.GetCultureInfo("en-US"), CalendarTextFormat.Default));
        Assert.Equal("2026年9月", CalendarRenderer.FormatTitle(month, CultureInfo.GetCultureInfo("ja-JP"), CalendarTextFormat.Default));
        Assert.Equal("2026/09", CalendarRenderer.FormatTitle(month, CultureInfo.GetCultureInfo("ja-JP"), CalendarTextFormat.Parse("yyyy/MM")));
        Assert.Equal("2026年9月の予定", CalendarRenderer.FormatTitle(month, CultureInfo.GetCultureInfo("ja-JP"), CalendarTextFormat.Parse("{0:yyyy年M月}の予定")));
        Assert.Equal("Plan for September", CalendarRenderer.FormatTitle(month, CultureInfo.GetCultureInfo("en-US"), CalendarTextFormat.Parse("Plan for {0:MMMM}")));
    }

    [Fact]
    public void HeaderFormatterIsUsedBeforeTheFormat()
    {
        // Arrange
        var month = new CalendarMonthBuilder().Build(2026, 9, Today);

        // Act & Assert
        Assert.Equal("2026 Q3", CalendarRenderer.FormatTitle(month, CultureInfo.GetCultureInfo("ja-JP"), CalendarTextFormat.Parse("yyyy/MM"), static x => $"{x.Year} Q{((x.Month - 1) / 3) + 1}"));
    }

    [Fact]
    public void HeaderFormatterFlowsIntoTheRenderState()
    {
        // Arrange
        using var view = new ClamCalendarView();
        Func<CalendarMonth, string> formatter = static x => x.Year.ToString(CultureInfo.InvariantCulture);

        // Act
        view.HeaderFormatter = formatter;

        // Assert
        Assert.Same(formatter, view.PrepareRenderState().HeaderFormatter);
    }

    [Fact]
    public void HeaderFormatterRunsAgainWhenTheDataOfTheMonthChanges()
    {
        // Arrange
        var titled = new List<int>();
        var state = new CalendarRenderState
        {
            HeaderFormatter = x =>
            {
                titled.Add(x.Weeks.Sum(static week => week.Placements.Count));
                return "Title";
            }
        };
        var style = new CalendarStyle();
        var date = new DateOnly(2026, 9, 10);
        var empty = new CalendarLayout(new CalendarMonthBuilder().Build(2026, 9, Today), style, Width, 620);
        var filled = new CalendarLayout(new CalendarMonthBuilder().Build(2026, 9, Today, [new CalendarEvent { Title = "a", StartDate = date, EndDate = date }]), style, Width, 620);
        using var renderer = new CalendarRenderer(style);
        using var surface = SKSurface.Create(new SKImageInfo(Width, 620));

        // Act
        renderer.Render(surface.Canvas, empty, state);
        renderer.Render(surface.Canvas, empty, state);
        renderer.Render(surface.Canvas, filled, state);

        // Assert
        Assert.Equal([0, 1], titled);
    }

    [Fact]
    public void HeaderFormatIsParsedOnceUntilItChanges()
    {
        // Arrange
        using var view = new ClamCalendarView();
        view.HeaderFormat = "yyyy/MM";

        // Act
        var first = view.PrepareRenderState().HeaderFormat;
        var second = view.PrepareRenderState().HeaderFormat;
        view.HeaderFormat = "{0:yyyy/MM} plan";
        var changed = view.PrepareRenderState().HeaderFormat;

        // Assert
        Assert.Same(first, second);
        Assert.NotSame(first, changed);
        Assert.Equal("2026/09 plan", changed.Format(new DateTime(2026, 9, 1), CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("{0:yyyy")]
    [InlineData("{1}")]
    [InlineData("{0:q}")]
    [InlineData("q")]
    public void InvalidHeaderFormatsAreRejectedWhenAssigned(string format)
    {
        // Arrange
        using var view = new ClamCalendarView();
        view.HeaderFormat = "yyyy/MM";

        // Act & Assert
        Assert.Throws<FormatException>(() => view.HeaderFormat = format);
        Assert.Equal("yyyy/MM", view.HeaderFormat);
        Assert.Equal("2026/09", view.PrepareRenderState().HeaderFormat.Format(new DateTime(2026, 9, 1), CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("fa-IR", 2026, 9)]
    [InlineData("th-TH", 2026, 9)]
    [InlineData("ar-SA", 2078, 1)]
    public void TitleUsesTheGregorianCalendarOfTheCulture(string name, int year, int month)
    {
        // Arrange
        using var view = new ClamCalendarView();
        view.Culture = CultureInfo.GetCultureInfo(name);
        view.DisplayDate = new DateOnly(year, month, 1);

        // Act
        var culture = view.PrepareRenderState().Culture;
        var title = CalendarRenderer.FormatTitle(view.Month, culture, CalendarTextFormat.Default);
        var formatted = CalendarRenderer.FormatTitle(view.Month, culture, CalendarTextFormat.Parse("{0:yyyy-MM}"));

        // Assert
        Assert.IsType<GregorianCalendar>(culture.DateTimeFormat.Calendar);
        Assert.Equal(name, culture.Name);
        Assert.Contains(year.ToString(CultureInfo.InvariantCulture), title, StringComparison.Ordinal);
        Assert.Equal($"{year:D4}-{month:D2}", formatted);
        Assert.Same(culture, view.PrepareRenderState().Culture);
    }

    [Fact]
    public void GregorianCulturesAreUsedAsTheyAre()
    {
        // Arrange
        using var view = new ClamCalendarView();
        var japanese = CultureInfo.GetCultureInfo("ja-JP");
        var thai = CultureInfo.GetCultureInfo("th-TH");

        // Act & Assert
        view.Culture = japanese;
        Assert.Same(japanese, view.PrepareRenderState().Culture);
        view.Culture = thai;
        Assert.NotSame(thai, view.PrepareRenderState().Culture);
        view.Culture = japanese;
        Assert.Same(japanese, view.PrepareRenderState().Culture);
    }

    [Fact]
    public void WeekdayNamesFollowTheFormat()
    {
        // Arrange
        var english = CultureInfo.GetCultureInfo("en-US");
        var japanese = CultureInfo.GetCultureInfo("ja-JP");

        // Act & Assert
        Assert.Equal("M", CalendarRenderer.FormatWeekdayName(DayOfWeek.Monday, english, CalendarWeekdayNameFormat.Initial));
        Assert.Equal("Mon", CalendarRenderer.FormatWeekdayName(DayOfWeek.Monday, english, CalendarWeekdayNameFormat.Abbreviated));
        Assert.Equal("Monday", CalendarRenderer.FormatWeekdayName(DayOfWeek.Monday, english, CalendarWeekdayNameFormat.Full));
        Assert.Equal("月", CalendarRenderer.FormatWeekdayName(DayOfWeek.Monday, japanese, CalendarWeekdayNameFormat.Initial));
        Assert.Equal("月曜日", CalendarRenderer.FormatWeekdayName(DayOfWeek.Monday, japanese, CalendarWeekdayNameFormat.Full));
    }

    [Theory]
    [InlineData("Su Mo Tu We Th Fr Sa", "S M T W T F S")]
    [InlineData("周日 周一 周二 周三 周四 周五 周六", "日 一 二 三 四 五 六")]
    [InlineData("dg. dl. dt. dc. dj. dv. ds.", "G L T C J V S")]
    [InlineData("CN T2 T3 T4 T5 T6 T7", "C T T T T T T")]
    [InlineData("ab1 ab2 ab3 ab4 ab5 ab6 ab7", "1 2 3 4 5 6 7")]
    [InlineData("ab ab ab ab ab ab ab", "B B B B B B B")]
    [InlineData("a ab ac ad ae af ag", "A A A A A A A")]
    [InlineData("      ", "      ")]
    public void InitialLeavesOutTheHeadThatAllTheNamesShare(string names, string expected)
    {
        // Arrange
        var culture = new CultureInfo("en-US") { DateTimeFormat = { ShortestDayNames = names.Split(' ') } };

        // Act
        var initials = Enum.GetValues<DayOfWeek>().Select(x => CalendarRenderer.FormatWeekdayName(x, culture, CalendarWeekdayNameFormat.Initial));

        // Assert
        Assert.Equal(expected, String.Join(' ', initials));
    }

    [Fact]
    public void EventTextCombinesTimeGlyphAndTitle()
    {
        // Arrange
        var plain = new CalendarEvent { Title = "Title", StartDate = Today, EndDate = Today };
        var timed = new CalendarEvent { Title = "Title", StartDate = Today, EndDate = Today, StartTime = new TimeSpan(9, 5, 0), LeadingGlyph = "🎂" };
        var glyph = new CalendarEvent { Title = "Title", StartDate = Today, EndDate = Today, LeadingGlyph = "★" };

        // Act & Assert
        Assert.Equal("Title", CalendarRenderer.FormatEventText(plain));
        Assert.Equal("9:05 🎂 Title", CalendarRenderer.FormatEventText(timed));
        Assert.Equal("★ Title", CalendarRenderer.FormatEventText(glyph));
    }

    [Fact]
    public void WeekNumberFollowsTheThursdayOfTheRow()
    {
        // Arrange
        var monday = new CalendarMonthBuilder().Build(2026, 9, Today);
        var sunday = new CalendarMonthBuilder { FirstDayOfWeek = DayOfWeek.Sunday }.Build(2026, 9, Today);

        // Act & Assert
        Assert.Equal(36, CalendarRenderer.GetWeekNumber(monday.Weeks[0]));
        Assert.Equal(36, CalendarRenderer.GetWeekNumber(sunday.Weeks[0]));
        Assert.Equal(37, CalendarRenderer.GetWeekNumber(monday.Weeks[1]));
        Assert.Equal(41, CalendarRenderer.GetWeekNumber(monday.Weeks[5]));
    }

    [Fact]
    public void RenderDrawsEveryFeatureWithoutError()
    {
        // Arrange
        var events = new[]
        {
            new CalendarEvent { Title = "Filled 🍎", StartDate = new DateOnly(2026, 9, 5), EndDate = new DateOnly(2026, 9, 8), BackgroundColor = Colors.Blue },
            new CalendarEvent { Title = "Text", StartDate = new DateOnly(2026, 9, 10), EndDate = new DateOnly(2026, 9, 10), Style = CalendarEventStyle.Text, TextColor = Colors.Green, StartTime = TimeSpan.FromHours(10) },
            new CalendarEvent { Title = "Hidden 1", StartDate = new DateOnly(2026, 9, 10), EndDate = new DateOnly(2026, 9, 10) },
            new CalendarEvent { Title = "Hidden 2", StartDate = new DateOnly(2026, 9, 10), EndDate = new DateOnly(2026, 9, 10) }
        };
        var stamps = new[] { new CalendarStamp { Date = new DateOnly(2026, 9, 12), Glyph = "🐈", Position = CalendarStampPosition.TopRight }, new CalendarStamp { Date = new DateOnly(2026, 9, 13), Glyph = "✈️", Opacity = 0.5f } };
        var labels = new Dictionary<DateOnly, string> { [new DateOnly(2026, 9, 21)] = "敬老の日" };
        var month = new CalendarMonthBuilder { MaxVisibleSlots = 1, OutsideMonthDaysVisible = false }.Build(2026, 9, Today, events, stamps, [new DateOnly(2026, 9, 21)], labels);
        using var renderer = new CalendarRenderer(new CalendarStyle());
        var state = new CalendarRenderState
        {
            Culture = CultureInfo.GetCultureInfo("ja-JP"),
            MonthIndicatorVisible = true,
            OutsideMonthDaysVisible = false,
            WeekdayNameFormat = CalendarWeekdayNameFormat.Abbreviated,
            IsSelected = static date => date == new DateOnly(2026, 9, 5),
            IsInRange = static date => (date >= new DateOnly(2026, 9, 5)) && (date <= new DateOnly(2026, 9, 9)),
            IsDisabled = static date => date < new DateOnly(2026, 9, 2),
            SlideOffset = 12,
            SlideOpacity = 0.7f
        };

        // Act
        using var surface = SKSurface.Create(new SKImageInfo(Width, Height));
        renderer.Render(surface.Canvas, new CalendarLayout(month, new CalendarStyle(), Width, Height, todayButtonVisible: true), state);
        renderer.Render(surface.Canvas, new CalendarLayout(month, new CalendarStyle(), Width, Height, headerVisible: false, weekdayHeaderVisible: false), new CalendarRenderState());
        renderer.Render(surface.Canvas, new CalendarLayout(month, new CalendarStyle(), 0, 0), new CalendarRenderState());

        // Assert
        Assert.True(renderer.Measurements > 0);
    }

    [Fact]
    public void CellBackgroundsFollowTheDayKindAndTheSelection()
    {
        // Arrange
        var style = new CalendarStyle();
        var month = new CalendarMonthBuilder().Build(2026, 9, Today, holidays: [new DateOnly(2026, 9, 21)]);
        var layout = new CalendarLayout(month, style, Width, Height);
        using var renderer = new CalendarRenderer(style);
        var state = new CalendarRenderState { IsSelected = static date => date == new DateOnly(2026, 9, 5), IsInRange = static date => date == new DateOnly(2026, 9, 16) };

        // Act
        using var surface = SKSurface.Create(new SKImageInfo(Width, Height));
        renderer.Render(surface.Canvas, layout, state);
        using var image = surface.Snapshot();
        using var bitmap = SKBitmap.FromImage(image);

        // Assert
        Assert.Equal(ToSkColor(style.HeaderBackground), Pixel(bitmap, layout.TitleBounds.X + 2, layout.TitleBounds.Y + 2));
        Assert.Equal(ToSkColor(style.WeekendBackground), CellPixel(bitmap, layout, 1, 5));
        Assert.Equal(ToSkColor(style.WeekendBackground), CellPixel(bitmap, layout, 1, 6));
        Assert.Equal(ToSkColor(style.HolidayBackground), CellPixel(bitmap, layout, 3, 0));
        Assert.Equal(ToSkColor(style.OutsideMonthBackground), CellPixel(bitmap, layout, 0, 0));
        Assert.Equal(ToSkColor(style.Background), CellPixel(bitmap, layout, 1, 1));
        Assert.Equal(ToSkColor(style.RangeBackground), Pixel(bitmap, layout.GetDateRowBounds(2, 2).Right - 2, layout.GetDateRowBounds(2, 2).Y + 2));
        var selected = layout.GetDateNumberBounds(0, 5);
        Assert.Equal(ToSkColor(style.SelectedDayBackground), Pixel(bitmap, selected.X + 3, selected.CenterY));
        var today = layout.GetDateNumberBounds(0, 3);
        Assert.Equal(ToSkColor(style.TodayBackground), Pixel(bitmap, today.X + 3, today.CenterY));
    }

    [Fact]
    public void StampsUseTheStyleColorUntilOneIsGiven()
    {
        // Arrange
        var style = new CalendarStyle { StampColor = Colors.Blue };
        var stamps = new[]
        {
            new CalendarStamp { Date = new DateOnly(2026, 9, 7), Glyph = "■" },
            new CalendarStamp { Date = new DateOnly(2026, 9, 8), Glyph = "■", Color = Colors.Red }
        };
        var month = new CalendarMonthBuilder().Build(2026, 9, Today, stamps: stamps);
        var layout = new CalendarLayout(month, style, Width, Height);
        using var renderer = new CalendarRenderer(style);

        // Act
        using var surface = SKSurface.Create(new SKImageInfo(Width, Height));
        renderer.Render(surface.Canvas, layout, new CalendarRenderState());
        using var image = surface.Snapshot();
        using var bitmap = SKBitmap.FromImage(image);

        // Assert
        Assert.True(ContainsPixel(bitmap, layout.GetCellBounds(1, 0), ToSkColor(Colors.Blue)));
        Assert.True(ContainsPixel(bitmap, layout.GetCellBounds(1, 1), ToSkColor(Colors.Red)));
    }

    [Fact]
    public void StampOpacityMultipliesTheAlphaOfTheColor()
    {
        // Arrange
        var style = new CalendarStyle();
        var color = Color.FromRgba(255, 0, 0, 128);
        var stamps = new[]
        {
            new CalendarStamp { Date = new DateOnly(2026, 9, 8), Glyph = "■", Color = color },
            new CalendarStamp { Date = new DateOnly(2026, 9, 9), Glyph = "■", Color = color, Opacity = 0.5 }
        };
        var month = new CalendarMonthBuilder().Build(2026, 9, Today, stamps: stamps);
        var layout = new CalendarLayout(month, style, Width, Height);

        // Act
        using var bitmap = Render(month, style, new CalendarRenderState(), Width, Height);

        // Assert
        Assert.True(ContainsPixelNear(bitmap, layout.GetCellBounds(1, 1), new SKColor(255, 127, 127)));
        Assert.False(ContainsPixelNear(bitmap, layout.GetCellBounds(1, 1), SKColors.Red));
        Assert.True(ContainsPixelNear(bitmap, layout.GetCellBounds(1, 2), new SKColor(255, 191, 191)));
        Assert.False(ContainsPixelNear(bitmap, layout.GetCellBounds(1, 2), new SKColor(255, 127, 127)));
    }

    [Fact]
    public void DayAppearanceOverridesTheColorsOfTheCell()
    {
        // Arrange
        var appearance = new CalendarDayAppearance
        {
            Background = Colors.Lime,
            DateNumberColor = Colors.Magenta,
            DateNumberBackground = Colors.Navy,
            LabelColor = Colors.Orange,
            BorderColor = Colors.Teal,
            BorderWidth = 3
        };
        var date = new DateOnly(2026, 9, 10);
        var style = new CalendarStyle { DayLabelFontSize = 16 };
        var labels = new Dictionary<DateOnly, string> { [date] = "■" };
        var appearances = new Dictionary<DateOnly, CalendarDayAppearance> { [date] = appearance };
        var month = new CalendarMonthBuilder().Build(2026, 9, Today, labels: labels, appearances: appearances);
        var layout = new CalendarLayout(month, style, Width, Height);
        using var renderer = new CalendarRenderer(style);

        // Act
        using var surface = SKSurface.Create(new SKImageInfo(Width, Height));
        renderer.Render(surface.Canvas, layout, new CalendarRenderState { OutsideMonthDaysVisible = true });
        using var image = surface.Snapshot();
        using var bitmap = SKBitmap.FromImage(image);

        // Assert
        var cell = layout.GetCellBounds(1, 3);
        Assert.Equal(ToSkColor(Colors.Lime), Pixel(bitmap, cell.X + 10, cell.Bottom - 10));
        Assert.True(ContainsPixel(bitmap, cell, ToSkColor(Colors.Navy)));
        Assert.True(ContainsPixel(bitmap, cell, ToSkColor(Colors.Magenta)));
        Assert.True(ContainsPixel(bitmap, cell, ToSkColor(Colors.Orange)));
        Assert.True(ContainsPixel(bitmap, cell, ToSkColor(Colors.Teal)));
        Assert.Equal(ToSkColor(style.Background), CellPixel(bitmap, layout, 1, 2));
    }

    [Fact]
    public void GridLineModeChoosesTheLinesOfTheBodyAndKeepsTheHeaderSeparator()
    {
        // Arrange
        const int height = 620;
        var defaults = new CalendarStyle();
        var line = ToSkColor(defaults.GridLineColor);
        var background = ToSkColor(defaults.Background);
        var month = new CalendarMonthBuilder().Build(2026, 9, Today);
        var modes = new[]
        {
            (Mode: CalendarGridLineMode.All, Horizontal: true, Vertical: true),
            (Mode: CalendarGridLineMode.Horizontal, Horizontal: true, Vertical: false),
            (Mode: CalendarGridLineMode.Vertical, Horizontal: false, Vertical: true),
            (Mode: CalendarGridLineMode.None, Horizontal: false, Vertical: false)
        };

        // Act & Assert
        foreach (var (mode, horizontal, vertical) in modes)
        {
            using var bitmap = Render(month, new CalendarStyle { GridLineMode = mode, GridLineWidth = 2 }, new CalendarRenderState(), Width, height);
            Assert.Equal(horizontal ? line : background, Pixel(bitmap, 25, 170));
            Assert.Equal(vertical ? line : background, Pixel(bitmap, 49, 220));
            Assert.Equal(line, Pixel(bitmap, 25, 79));
        }
    }

    [Fact]
    public void DateNumberMarkFollowsTheMarkStyleAndTheShape()
    {
        // Arrange
        const int height = 620;
        var defaults = new CalendarStyle();
        var todayColor = ToSkColor(defaults.TodayBackground);
        var selectedColor = ToSkColor(defaults.SelectedDayBackground);
        var background = ToSkColor(defaults.Background);
        var month = new CalendarMonthBuilder().Build(2026, 9, Today);
        var selectedState = new CalendarRenderState { IsSelected = static date => date == Today };
        var bubble = new CalendarLayout(month, new CalendarStyle { DateNumberSize = 40 }, Width, height).GetDateNumberBounds(0, 3);

        // Act & Assert
        using (var bitmap = Render(month, new CalendarStyle { DateNumberSize = 40 }, new CalendarRenderState(), Width, height))
        {
            Assert.Equal(todayColor, Pixel(bitmap, bubble.X + 4, bubble.CenterY));
            Assert.Equal(todayColor, Pixel(bitmap, bubble.X + 4, bubble.Y + 4));
        }

        using (var bitmap = Render(month, new CalendarStyle { DateNumberSize = 40, DateNumberShape = CalendarDateNumberShape.Circle }, new CalendarRenderState(), Width, height))
        {
            Assert.Equal(todayColor, Pixel(bitmap, bubble.X + 4, bubble.CenterY));
            Assert.Equal(background, Pixel(bitmap, bubble.X + 4, bubble.Y + 4));
        }

        using (var bitmap = Render(month, new CalendarStyle { DateNumberSize = 40, TodayMarkStyle = CalendarMarkStyle.Outline }, new CalendarRenderState(), Width, height))
        {
            Assert.Equal(background, Pixel(bitmap, bubble.X + 4, bubble.CenterY));
            Assert.True(ContainsPixel(bitmap, bubble, todayColor));
        }

        using (var bitmap = Render(month, new CalendarStyle { DateNumberSize = 40, TodayMarkStyle = CalendarMarkStyle.Underline }, new CalendarRenderState(), Width, height))
        {
            Assert.Equal(background, Pixel(bitmap, bubble.X + 4, bubble.CenterY));
            Assert.Equal(todayColor, Pixel(bitmap, bubble.CenterX, bubble.Bottom - 1));
        }

        using (var bitmap = Render(month, new CalendarStyle { DateNumberSize = 40, TodayMarkStyle = CalendarMarkStyle.None }, new CalendarRenderState(), Width, height))
        {
            Assert.False(ContainsPixel(bitmap, bubble, todayColor));
        }

        using (var bitmap = Render(month, new CalendarStyle { DateNumberSize = 40, TodayMarkStyle = CalendarMarkStyle.Outline }, selectedState, Width, height))
        {
            Assert.Equal(selectedColor, Pixel(bitmap, bubble.X + 4, bubble.CenterY));
            Assert.False(ContainsPixel(bitmap, bubble, todayColor));
        }

        using (var bitmap = Render(month, new CalendarStyle { DateNumberSize = 40, TodayMarkStyle = CalendarMarkStyle.Outline, TodayMarkOnSelected = true }, selectedState, Width, height))
        {
            Assert.Equal(selectedColor, Pixel(bitmap, bubble.X + 4, bubble.CenterY));
            Assert.True(ContainsPixel(bitmap, bubble, todayColor));
        }
    }

    [Fact]
    public void EventDotsReplaceTheBarsAndStopAtTheLimit()
    {
        // Arrange
        const int height = 620;
        var date = new DateOnly(2026, 9, 10);
        var events = new[]
        {
            new CalendarEvent { Title = "a", StartDate = date, EndDate = date, BackgroundColor = Colors.Red },
            new CalendarEvent { Title = "b", StartDate = date, EndDate = date, Style = CalendarEventStyle.Text, TextColor = Colors.Lime },
            new CalendarEvent { Title = "c", StartDate = date, EndDate = date, BackgroundColor = Colors.Magenta }
        };
        var style = new CalendarStyle { EventDisplayMode = CalendarEventDisplayMode.Dots, EventDotSize = 10, EventDotSpacing = 4, MaxVisibleDots = 2 };
        var month = new CalendarMonthBuilder().Build(2026, 9, Today, events);
        var cell = new CalendarLayout(month, style, Width, height).GetCellBounds(1, 3);

        // Act
        using var bitmap = Render(month, style, new CalendarRenderState(), Width, height);

        // Assert
        Assert.True(ContainsPixel(bitmap, cell, ToSkColor(Colors.Red)));
        Assert.True(ContainsPixel(bitmap, cell, ToSkColor(Colors.Lime)));
        Assert.False(ContainsPixel(bitmap, cell, ToSkColor(Colors.Magenta)));
    }

    [Theory]
    [InlineData(null, "#FFFFFF")]
    [InlineData("#000000", "#FFFFFF")]
    [InlineData("#D3D3D3", "#424242")]
    [InlineData("#F6BF26", "#424242")]
    [InlineData("#33B679", "#FFFFFF")]
    [InlineData("#FF0000", "#FFFFFF")]
    public void EventsWithoutATextColorStayReadableOnTheirBar(string? background, string expected)
    {
        // Arrange
        var date = new DateOnly(2026, 9, 10);
        var calendarEvent = background is null
            ? new CalendarEvent { Title = "■■■■", StartDate = date, EndDate = date }
            : new CalendarEvent { Title = "■■■■", StartDate = date, EndDate = date, BackgroundColor = Color.FromArgb(background) };

        var style = new CalendarStyle { EventFontSize = 14 };
        var month = new CalendarMonthBuilder().Build(2026, 9, Today, [calendarEvent]);
        var bounds = new CalendarLayout(month, style, Width, 620).GetEventBounds(1, month.Weeks[1].Placements[0]);

        // Act
        using var bitmap = Render(month, style, new CalendarRenderState(), Width, 620);

        // Assert
        Assert.True(ContainsPixel(bitmap, new CalendarRect(bounds.X + 5, bounds.Y + 2, bounds.Width - 10, bounds.Height - 4), ToSkColor(Color.FromArgb(expected))));
        Assert.True(ContainsPixel(bitmap, bounds, ToSkColor(Color.FromArgb(background ?? "#039BE5"))));
    }

    [Fact]
    public void EventsWithoutATextColorUseTheWeekdayTextColorOrWhite()
    {
        // Arrange
        const int height = 620;
        var date = new DateOnly(2026, 9, 10);
        var events = new[]
        {
            new CalendarEvent { Title = "■■■■", StartDate = date, EndDate = date, Style = CalendarEventStyle.Text },
            new CalendarEvent { Title = "■■■■", StartDate = date.AddDays(1), EndDate = date.AddDays(1), BackgroundColor = Colors.Blue }
        };
        var month = new CalendarMonthBuilder().Build(2026, 9, Today, events);
        var bars = new CalendarStyle { WeekdayTextColor = Colors.Magenta, EventFontSize = 14 };
        var dots = bars with { EventDisplayMode = CalendarEventDisplayMode.Dots, EventDotSize = 10 };
        var barLayout = new CalendarLayout(month, bars, Width, height);
        var dotLayout = new CalendarLayout(month, dots, Width, height);
        var week = month.Weeks[1];

        // Act
        using var barBitmap = Render(month, bars, new CalendarRenderState(), Width, height);
        using var dotBitmap = Render(month, dots, new CalendarRenderState(), Width, height);

        // Assert
        var text = barLayout.GetEventBounds(1, week.Placements.First(static x => x.Event.Style == CalendarEventStyle.Text));
        var filled = barLayout.GetEventBounds(1, week.Placements.First(static x => x.Event.Style == CalendarEventStyle.Filled));
        Assert.True(ContainsPixel(barBitmap, text, ToSkColor(Colors.Magenta)));
        Assert.True(ContainsPixel(barBitmap, new CalendarRect(filled.X + 5, filled.Y + 2, filled.Width - 10, filled.Height - 4), ToSkColor(Colors.White)));
        Assert.True(ContainsPixel(dotBitmap, dotLayout.GetSlotBounds(1, 0, 3, 1), ToSkColor(Colors.Magenta)));
    }

    [Theory]
    [InlineData(4, true)]
    [InlineData(0, false)]
    public void OnlyRoundedBarsAreAntialiased(double radius, bool expected)
    {
        // Arrange
        var style = new CalendarStyle { EventCornerRadius = radius, GridLineMode = CalendarGridLineMode.None };
        var day = new DateOnly(2026, 9, 10);
        var month = new CalendarMonthBuilder().Build(2026, 9, Today, [new CalendarEvent { Title = String.Empty, StartDate = day, EndDate = day, BackgroundColor = Colors.Red }]);
        var layout = new CalendarLayout(month, style, Width, Height);
        using var renderer = new CalendarRenderer(style);
        using var surface = SKSurface.Create(new SKImageInfo(Width * 2, Height * 2));

        // Act
        surface.Canvas.Scale(2);
        renderer.Render(surface.Canvas, layout, new CalendarRenderState());
        using var image = surface.Snapshot();
        using var bitmap = SKBitmap.FromImage(image);

        // Assert
        var bounds = layout.GetSlotBounds(1, 0, 3, 1);
        var blended = 0;
        for (var y = (int)(bounds.Y * 2); y <= (int)(bounds.Bottom * 2); y++)
        {
            for (var x = (int)(bounds.X * 2); x < (int)(bounds.Right * 2); x++)
            {
                var pixel = bitmap.GetPixel(x, y);
                blended += (pixel.Red == 255) && (pixel.Green is > 0 and < 255) ? 1 : 0;
            }
        }

        Assert.Equal(expected, blended > 0);
    }

    [Fact]
    public void SlidingFrameWithBarsAllocatesNothing()
    {
        // Arrange
        var style = new CalendarStyle();
        var date = new DateOnly(2026, 9, 7);
        var events = Enumerable.Range(0, 10).Select(i => new CalendarEvent { Title = "e", StartDate = date.AddDays(i), EndDate = date.AddDays(i + 1), BackgroundColor = Colors.Blue }).ToArray();
        var month = new CalendarMonthBuilder { MaxVisibleSlots = 2 }.Build(2026, 9, Today, events);
        var layout = new CalendarLayout(month, style, Width, Height);
        var state = new CalendarRenderState { SlideOffset = 12, SlideOpacity = 0.7f };
        using var renderer = new CalendarRenderer(style);
        using var surface = SKSurface.Create(new SKImageInfo(Width, Height));
        renderer.Render(surface.Canvas, layout, state);
        renderer.Render(surface.Canvas, layout, state);

        // Act
        var started = GC.GetAllocatedBytesForCurrentThread();
        renderer.Render(surface.Canvas, layout, state);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - started;

        // Assert
        Assert.Equal(0, allocated);
    }

    private static SKBitmap Render(CalendarMonth month, CalendarStyle style, CalendarRenderState state, int width, int height)
    {
        var layout = new CalendarLayout(month, style, width, height);
        using var renderer = new CalendarRenderer(style);
        using var surface = SKSurface.Create(new SKImageInfo(width, height));
        renderer.Render(surface.Canvas, layout, state);
        using var image = surface.Snapshot();
        return SKBitmap.FromImage(image);
    }

    private static bool ContainsPixel(SKBitmap bitmap, CalendarRect rect, SKColor color)
    {
        for (var y = (int)rect.Y; y < (int)rect.Bottom; y++)
        {
            for (var x = (int)rect.X; x < (int)rect.Right; x++)
            {
                if (bitmap.GetPixel(x, y) == color)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool ContainsPixelNear(SKBitmap bitmap, CalendarRect rect, SKColor color)
    {
        for (var y = (int)rect.Y; y < (int)rect.Bottom; y++)
        {
            for (var x = (int)rect.X; x < (int)rect.Right; x++)
            {
                var pixel = bitmap.GetPixel(x, y);
                if ((Math.Abs(pixel.Red - color.Red) <= 3) && (Math.Abs(pixel.Green - color.Green) <= 3) && (Math.Abs(pixel.Blue - color.Blue) <= 3))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static SKColor CellPixel(SKBitmap bitmap, CalendarLayout layout, int week, int column)
    {
        var cell = layout.GetCellBounds(week, column);
        return Pixel(bitmap, cell.Right - 3, cell.Bottom - 3);
    }

    private static SKColor Pixel(SKBitmap bitmap, double x, double y) => bitmap.GetPixel((int)x, (int)y);

    private static SKColor ToSkColor(Color color) => new((byte)(color.Red * 255), (byte)(color.Green * 255), (byte)(color.Blue * 255), (byte)(color.Alpha * 255));
}
