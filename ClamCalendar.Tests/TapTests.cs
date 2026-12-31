namespace ClamCalendar.Tests;

using SkiaSharp;
using SkiaSharp.Views.Maui;

public sealed class TapTests
{
    private static readonly DateOnly Day = new(2026, 9, 9);

    [Fact]
    public void EventTapSurvivesAChangeOfOtherEventsDuringThePress()
    {
        // Arrange
        var pressed = Event("a", Day);
        var events = new ObservableCollection<CalendarEvent> { pressed };
        using var view = CreateView(events);
        var tapped = new List<CalendarEventEventArgs>();
        view.EventTapped += (_, e) => tapped.Add(e);
        var point = FirstSlot(view);

        // Act
        Send(view, SKTouchAction.Pressed, point);
        events.Add(Event("b", Day.AddDays(16)));
        Send(view, SKTouchAction.Released, point);

        // Assert
        var args = Assert.Single(tapped);
        Assert.Same(pressed, args.Event);
        Assert.Same(view.Month.FindDay(Day), args.Day);
    }

    [Fact]
    public void EventTapIsDroppedWhenAnotherEventTakesThePlaceDuringThePress()
    {
        // Arrange
        var events = new ObservableCollection<CalendarEvent> { Event("a", Day) };
        using var view = CreateView(events);
        var tapped = 0;
        view.EventTapped += (_, _) => tapped++;
        view.DayTapped += (_, _) => tapped++;
        var point = FirstSlot(view);

        // Act
        Send(view, SKTouchAction.Pressed, point);
        events[0] = Event("b", Day);
        Send(view, SKTouchAction.Released, point);

        // Assert
        Assert.Equal(0, tapped);
    }

    [Fact]
    public void EventTapIsDroppedWhenTheReleaseIsOnAnotherDayOfTheEvent()
    {
        // Arrange
        using var view = CreateView([Event("a", Day, Day.AddDays(1))]);
        var tapped = 0;
        view.EventTapped += (_, _) => tapped++;
        var bounds = view.GetDayBounds(Day)!.Value;
        var y = bounds.Y + view.DateRowHeight + 5;

        // Act
        Send(view, SKTouchAction.Pressed, new Point(bounds.Right - 1, y));
        Send(view, SKTouchAction.Released, new Point(bounds.Right + 1, y));

        // Assert
        Assert.Equal(0, tapped);
    }

    [Fact]
    public void DayTappedCommandRunsWhenTheSelectionMovesTheMonth()
    {
        // Arrange
        using var view = CreateView([]);
        view.SelectionMode = CalendarSelectionMode.SingleDate;
        var executed = new List<DateOnly>();
        view.DayTappedCommand = new Command<CalendarDayEventArgs>(e => executed.Add(e.Date));
        view.SelectionChanged += (_, _) => view.DisplayDate = view.SelectedDate ?? view.DisplayDate;
        var outside = new DateOnly(2026, 10, 1);
        var bounds = view.GetDayBounds(outside)!.Value;
        var point = new Point(bounds.X + 10, bounds.Bottom - 5);

        // Act
        Send(view, SKTouchAction.Pressed, point);
        Send(view, SKTouchAction.Released, point);

        // Assert
        Assert.Equal(outside, view.DisplayDate);
        Assert.Equal(outside, Assert.Single(executed));
    }

    private static ClamCalendarView CreateView(IEnumerable<CalendarEvent> events)
    {
        var view = new ClamCalendarView
        {
            DisplayDate = Day,
            NavigationAnimationEnabled = false,
            Events = events,
            Handler = new TestViewHandler(),
            Frame = new Rect(0, 0, 350, 500)
        };
        ((ISKCanvasView)view).OnCanvasSizeChanged(new SKSizeI(350, 500));
        return view;
    }

    private static Point FirstSlot(ClamCalendarView view)
    {
        var bounds = view.GetDayBounds(Day)!.Value;
        return new Point(bounds.X + 10, bounds.Y + view.DateRowHeight + 5);
    }

    private static void Send(ISKCanvasView view, SKTouchAction action, Point point) =>
        view.OnTouch(new SKTouchEventArgs(1, action, new SKPoint((float)point.X, (float)point.Y), action != SKTouchAction.Released));

    private static CalendarEvent Event(string key, DateOnly start, DateOnly? end = null) =>
        new() { Key = key, Title = key, StartDate = start, EndDate = end ?? start };
}
