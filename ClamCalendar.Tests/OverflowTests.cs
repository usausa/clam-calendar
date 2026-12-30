namespace ClamCalendar.Tests;

using SkiaSharp;
using SkiaSharp.Views.Maui;

public sealed class OverflowTests
{
    private static readonly DateOnly Day = new(2026, 9, 10);

    [Fact]
    public void EveryEventIsShownOrCountedAtEveryHeight()
    {
        // Arrange
        using var view = CreateView(10, 0);

        for (var height = 200; height <= 1400; height += 10)
        {
            // Act
            view.Frame = new Rect(0, 0, 411, height);

            // Assert
            var day = view.Month.FindDay(Day)!;
            var shown = view.Month.Weeks[1].Placements.Count;
            Assert.Equal(10, shown + day.HiddenEventCount);
            Assert.Equal(height < 1304, day.HiddenEventCount > 0);
            var (events, overflow) = Kinds(view);
            Assert.Equal(height is > 254 and < 1304, overflow);
            Assert.Equal(shown, events);
        }
    }

    [Theory]
    [InlineData(720, 0, 10, 3)]
    [InlineData(720, 0, 4, 4)]
    [InlineData(720, 0, 5, 3)]
    [InlineData(720, 2, 10, 2)]
    [InlineData(720, 9, 10, 3)]
    [InlineData(440, 2, 10, 1)]
    [InlineData(440, 2, 2, 2)]
    [InlineData(380, 2, 2, 0)]
    [InlineData(380, 2, 1, 1)]
    public void OverflowTakesARowOnlyWhenEventsAreHidden(double height, int maximum, int count, int shown)
    {
        // Arrange
        using var view = CreateView(count, maximum);

        // Act
        view.Frame = new Rect(0, 0, 411, height);

        // Assert
        Assert.Equal(shown, view.Month.Weeks[1].Placements.Count);
        Assert.Equal(count - shown, view.Month.FindDay(Day)!.HiddenEventCount);
        Assert.Equal((shown, shown < count), Kinds(view));
    }

    [Fact]
    public void OnlyMaxVisibleSlotsLimitsAViewWithoutASize()
    {
        // Arrange
        using var unlimited = CreateView(10, 0);
        using var limited = CreateView(10, 2);

        // Act & Assert
        Assert.Equal(0, Hidden(unlimited));
        Assert.Equal(8, Hidden(limited));
    }

    [Fact]
    public void OverflowTapReportsTheHiddenEvents()
    {
        // Arrange
        using var view = CreateView(10, 0);
        view.Events = [.. view.Events!, .. Enumerable.Range(0, 4).Select(static i => new CalendarEvent { Title = $"n{i}", StartDate = Day.AddDays(1), EndDate = Day.AddDays(1) })];
        view.Handler = new TestViewHandler();
        view.Frame = new Rect(0, 0, 411, 720);
        ((ISKCanvasView)view).OnCanvasSizeChanged(new SKSizeI(411, 720));
        CalendarOverflowEventArgs? received = null;
        view.OverflowTapped += (_, e) => received = e;
        var bounds = view.GetDayBounds(Day)!.Value;
        var point = new SKPoint((float)bounds.X + 10, (float)(bounds.Y + view.DateRowHeight + (3 * view.SlotRowHeight) + 5));

        // Act
        ((ISKCanvasView)view).OnTouch(new SKTouchEventArgs(1, SKTouchAction.Pressed, point, true));
        ((ISKCanvasView)view).OnTouch(new SKTouchEventArgs(1, SKTouchAction.Released, point, false));

        // Assert
        Assert.Equal(4, view.Month.Weeks[1].SlotCount);
        Assert.NotNull(received);
        Assert.Equal(7, received.HiddenCount);
        Assert.Equal(10, received.Events.Count);
    }

    [Fact]
    public void TheMonthIsBuiltAgainOnlyWhenTheNumberOfFittingRowsChanges()
    {
        // Arrange
        using var view = CreateView(10, 0);
        view.Frame = new Rect(0, 0, 411, 720);
        var month = view.Month;
        var announced = 0;
        view.DisplayDateChanged += (_, _) => announced++;

        // Act
        view.Frame = new Rect(0, 0, 300, 725);

        // Assert
        Assert.Same(month, view.Month);

        // Act
        view.Frame = new Rect(0, 0, 300, 800);

        // Assert
        Assert.NotSame(month, view.Month);
        Assert.Equal(6, Hidden(view));
        Assert.Equal(0, announced);
    }

    [Fact]
    public void FittingRowsFollowTheStyleAndTheVisibleRows()
    {
        // Arrange
        using var view = CreateView(10, 0);
        view.Frame = new Rect(0, 0, 411, 720);

        // Act & Assert
        Assert.Equal(7, Hidden(view));
        view.SlotRowHeight = 40;
        Assert.Equal(9, Hidden(view));
        view.SlotRowHeight = 18;
        view.EventRowHeight = 1;
        Assert.Equal(6, Hidden(view));
        view.EventRowHeight = 16;
        view.EventFontSize = 1;
        Assert.Equal(6, Hidden(view));
        view.EventFontSize = 11;
        view.HeaderHeight = 200;
        Assert.Equal(8, Hidden(view));
        view.HeaderVisible = false;
        Assert.Equal(6, Hidden(view));
        view.HeaderHeight = 48;
        view.HeaderVisible = true;
        view.WeekdayHeaderVisible = false;
        view.DateRowHeight = 60;
        Assert.Equal(8, Hidden(view));
        view.WeekdayHeaderVisible = true;
        view.DateRowHeight = 28;
        view.FixedWeekRows = false;
        Assert.Equal(6, Hidden(view));
    }

    [Fact]
    public void DotsAreNotLimitedByTheHeight()
    {
        // Arrange
        using var view = CreateView(10, 0);
        view.Frame = new Rect(0, 0, 411, 720);

        // Act & Assert
        view.EventDisplayMode = CalendarEventDisplayMode.Dots;
        Assert.Equal(0, Hidden(view));
        view.EventDisplayMode = CalendarEventDisplayMode.Bars;
        Assert.Equal(7, Hidden(view));
    }

    private static ClamCalendarView CreateView(int count, int maximum) =>
        new()
        {
            FirstDayOfWeek = DayOfWeek.Monday,
            DisplayDate = Day,
            MaxVisibleSlots = maximum,
            Events = Enumerable.Range(0, count).Select(static i => new CalendarEvent { Key = $"e{i}", Title = $"e{i}", StartDate = Day, EndDate = Day }).ToArray()
        };

    private static int Hidden(ClamCalendarView view) => view.Month.FindDay(Day)!.HiddenEventCount;

    private static (int Events, bool Overflow) Kinds(ClamCalendarView view)
    {
        var bounds = view.GetDayBounds(Day)!.Value;
        var events = new HashSet<CalendarEvent>();
        var overflow = false;
        for (var y = bounds.Y + 0.25; y < bounds.Bottom; y += 0.5)
        {
            var hit = view.HitTest(bounds.X + 10, y);
            overflow |= hit.Kind == CalendarHitKind.Overflow;
            if (hit.Placement is { } placement)
            {
                events.Add(placement.Event);
            }
        }

        return (events.Count, overflow);
    }
}
