namespace ClamCalendar.Tests;

using SkiaSharp;
using SkiaSharp.Views.Maui;

public sealed class NavigationTests
{
    [Fact]
    public void MonthOffsetsCrossYearsAndStopAtTheCalendarLimits()
    {
        // Act & Assert
        Assert.Equal(new DateOnly(2027, 1, 1), CalendarNavigation.OffsetMonth(new DateOnly(2026, 11, 15), 2, DayOfWeek.Monday, true));
        Assert.Equal(new DateOnly(2025, 12, 1), CalendarNavigation.OffsetMonth(new DateOnly(2026, 1, 31), -1, DayOfWeek.Monday, true));
        Assert.Equal(new DateOnly(2026, 9, 1), CalendarNavigation.OffsetMonth(new DateOnly(2026, 9, 20), 0, DayOfWeek.Monday, true));
        Assert.Null(CalendarNavigation.OffsetMonth(DateOnly.MaxValue, 1, DayOfWeek.Saturday, false));
        Assert.Null(CalendarNavigation.OffsetMonth(DateOnly.MinValue, -1, DayOfWeek.Monday, true));
        Assert.Equal(new DateOnly(9999, 12, 1), CalendarNavigation.OffsetMonth(new DateOnly(9999, 11, 1), 1, DayOfWeek.Saturday, false));
        Assert.Null(CalendarNavigation.OffsetMonth(new DateOnly(9999, 11, 1), 1, DayOfWeek.Monday, true));
        Assert.Null(CalendarNavigation.OffsetMonth(new DateOnly(1, 2, 1), -1, DayOfWeek.Sunday, true));
        Assert.Equal(new DateOnly(9999, 10, 1), CalendarNavigation.OffsetMonth(DateOnly.MaxValue, -1, DayOfWeek.Monday, true));
    }

    [Theory]
    [InlineData(DayOfWeek.Monday, true, 1, 1, 9999, 11)]
    [InlineData(DayOfWeek.Monday, false, 1, 1, 9999, 11)]
    [InlineData(DayOfWeek.Sunday, true, 1, 2, 9999, 11)]
    [InlineData(DayOfWeek.Saturday, true, 1, 2, 9999, 11)]
    [InlineData(DayOfWeek.Saturday, false, 1, 2, 9999, 12)]
    public void ShownMonthsAreTheMonthsWhoseRowsFitTheCalendar(DayOfWeek firstDayOfWeek, bool fixedWeekRows, int firstYear, int firstMonth, int lastYear, int lastMonth)
    {
        // Act & Assert
        Assert.Equal(new DateOnly(firstYear, firstMonth, 1), CalendarNavigation.FirstShownMonth(firstDayOfWeek, fixedWeekRows));
        Assert.Equal(new DateOnly(lastYear, lastMonth, 1), CalendarNavigation.LastShownMonth(firstDayOfWeek, fixedWeekRows));
        Assert.Equal(new DateOnly(lastYear, lastMonth, 1), CalendarNavigation.ShownMonth(DateOnly.MaxValue, firstDayOfWeek, fixedWeekRows));
        Assert.Equal(new DateOnly(firstYear, firstMonth, 1), CalendarNavigation.ShownMonth(DateOnly.MinValue, firstDayOfWeek, fixedWeekRows));
        Assert.Equal(new DateOnly(2026, 9, 1), CalendarNavigation.ShownMonth(new DateOnly(2026, 9, 20), firstDayOfWeek, fixedWeekRows));
    }

    [Theory]
    [InlineData(DayOfWeek.Monday, true)]
    [InlineData(DayOfWeek.Sunday, true)]
    [InlineData(DayOfWeek.Sunday, false)]
    [InlineData(DayOfWeek.Saturday, false)]
    public void ViewShowsTheNearestMonthItCanHoldAtTheCalendarLimits(DayOfWeek firstDayOfWeek, bool fixedWeekRows)
    {
        // Arrange
        using var view = new ClamCalendarView();
        view.FirstDayOfWeek = firstDayOfWeek;
        view.FixedWeekRows = fixedWeekRows;
        var first = CalendarNavigation.FirstShownMonth(firstDayOfWeek, fixedWeekRows);
        var last = CalendarNavigation.LastShownMonth(firstDayOfWeek, fixedWeekRows);

        // Act
        view.DisplayDate = DateOnly.MaxValue;

        // Assert
        Assert.Equal((last.Year, last.Month), (view.Month.Year, view.Month.Month));
        Assert.False(view.CanNavigate(1));
        Assert.True(view.CanNavigate(-1));

        // Act
        view.Navigate(-1);

        // Assert
        Assert.Equal(last.AddMonths(-1), view.DisplayDate);

        // Act
        view.DisplayDate = default;

        // Assert
        Assert.Equal((first.Year, first.Month), (view.Month.Year, view.Month.Month));
        Assert.False(view.CanNavigate(-1));
        Assert.True(view.CanNavigate(1));

        // Act
        view.Navigate(1);

        // Assert
        Assert.Equal(first.AddMonths(1), view.DisplayDate);
    }

    [Fact]
    public void ClampKeepsTheMonthInsideTheLimits()
    {
        // Arrange
        var min = new DateOnly(2026, 8, 15);
        var max = new DateOnly(2026, 10, 5);

        // Act & Assert
        Assert.Equal(new DateOnly(2026, 8, 1), CalendarNavigation.ClampMonth(new DateOnly(2026, 6, 1), min, max));
        Assert.Equal(new DateOnly(2026, 10, 1), CalendarNavigation.ClampMonth(new DateOnly(2027, 1, 1), min, max));
        Assert.Equal(new DateOnly(2026, 9, 1), CalendarNavigation.ClampMonth(new DateOnly(2026, 9, 20), min, max));
    }

    [Theory]
    [InlineData(5, 1, true)]
    [InlineData(5, 0, false)]
    [InlineData(5, -1, false)]
    [InlineData(8, -1, true)]
    [InlineData(10, 1, true)]
    [InlineData(10, 0, true)]
    [InlineData(12, 1, false)]
    [InlineData(12, 0, false)]
    [InlineData(12, -1, true)]
    public void AMonthLeadsInsideTheLimitsOnlyWhenTheMoveGoesTowardsThem(int month, int months, bool expected)
    {
        // Act & Assert
        Assert.Equal(expected, CalendarNavigation.LeadsInsideLimits(new DateOnly(2026, month, 20), months, new DateOnly(2026, 8, 15), new DateOnly(2026, 10, 5)));
        Assert.True(CalendarNavigation.LeadsInsideLimits(new DateOnly(2026, month, 20), months, null, null));
    }

    [Theory]
    [InlineData(-60, 4)]
    [InlineData(60, 12)]
    public void SwipeFromAMonthBeforeTheLimitsGoesOnlyTowardsThem(float distance, int expected)
    {
        // Arrange
        using var view = CreateView(new DateOnly(2026, 12, 1));
        view.MinDate = new DateOnly(2027, 4, 15);

        // Act
        Swipe(view, distance);

        // Assert
        Assert.Equal(expected, view.DisplayDate.Month);
    }

    [Theory]
    [InlineData(60, 8)]
    [InlineData(-60, 12)]
    public void SwipeFromAMonthAfterTheLimitsGoesOnlyTowardsThem(float distance, int expected)
    {
        // Arrange
        using var view = CreateView(new DateOnly(2026, 12, 1));
        view.MaxDate = new DateOnly(2026, 8, 15);

        // Act
        Swipe(view, distance);

        // Assert
        Assert.Equal(expected, view.DisplayDate.Month);
    }

    [Theory]
    [InlineData(340, 12)]
    [InlineData(10, 11)]
    public void ButtonsFromAMonthAfterTheLimitsGoOnlyTowardsThem(float x, int expected)
    {
        // Arrange
        using var view = CreateView(new DateOnly(2026, 12, 1));
        view.MaxDate = new DateOnly(2026, 11, 15);

        // Act
        Tap(view, x);

        // Assert
        Assert.Equal(expected, view.DisplayDate.Month);
    }

    [Theory]
    [InlineData(340, 1)]
    [InlineData(10, 12)]
    public void ButtonsFromAMonthBeforeTheLimitsGoOnlyTowardsThem(float x, int expected)
    {
        // Arrange
        using var view = CreateView(new DateOnly(2026, 12, 1));
        view.MinDate = new DateOnly(2027, 1, 15);

        // Act
        Tap(view, x);

        // Assert
        Assert.Equal(expected, view.DisplayDate.Month);
    }

    private static void Tap(ISKCanvasView view, float x)
    {
        view.OnTouch(new SKTouchEventArgs(1, SKTouchAction.Pressed, new SKPoint(x, 20), true));
        view.OnTouch(new SKTouchEventArgs(1, SKTouchAction.Released, new SKPoint(x, 20), false));
    }

    private static ClamCalendarView CreateView(DateOnly displayDate)
    {
        var view = new ClamCalendarView
        {
            DisplayDate = displayDate,
            NavigationAnimationEnabled = false,
            Handler = new TestViewHandler(),
            Frame = new Rect(0, 0, 350, 500)
        };
        ((ISKCanvasView)view).OnCanvasSizeChanged(new SKSizeI(350, 500));
        return view;
    }

    private static void Swipe(ISKCanvasView view, float distance)
    {
        view.OnTouch(new SKTouchEventArgs(1, SKTouchAction.Pressed, new SKPoint(175, 250), true));
        view.OnTouch(new SKTouchEventArgs(1, SKTouchAction.Moved, new SKPoint(175 + distance, 250), true));
        view.OnTouch(new SKTouchEventArgs(1, SKTouchAction.Released, new SKPoint(175 + distance, 250), false));
    }

    [Fact]
    public void NavigateMovesTheDisplayMonthAndAnnouncesTheRange()
    {
        // Arrange
        using var view = new ClamCalendarView();
        view.DisplayDate = new DateOnly(2026, 9, 15);
        var ranges = new List<CalendarDisplayDateChangedEventArgs>();
        view.DisplayDateChanged += (_, e) => ranges.Add(e);

        // Act
        view.Navigate(1);

        // Assert
        Assert.Equal(new DateOnly(2026, 10, 1), view.DisplayDate);
        Assert.Equal(10, view.Month.Month);
        var range = Assert.Single(ranges);
        Assert.Equal(new DateOnly(2026, 10, 1), range.DisplayDate);
        Assert.Equal(new DateOnly(2026, 9, 28), range.FirstDate);
        Assert.Equal(new DateOnly(2026, 11, 8), range.LastDate);

        // Act
        view.DisplayDate = new DateOnly(2026, 10, 20);
        view.Navigate(-2);

        // Assert
        Assert.Equal(new DateOnly(2026, 8, 1), view.DisplayDate);
        Assert.Equal(2, ranges.Count);
    }

    [Fact]
    public void NavigationStopsAtTheMonthsOfMinAndMax()
    {
        // Arrange
        using var view = new ClamCalendarView();
        view.DisplayDate = new DateOnly(2026, 9, 1);
        view.MinDate = new DateOnly(2026, 8, 15);
        view.MaxDate = new DateOnly(2026, 10, 5);

        // Act & Assert
        Assert.True(view.CanNavigate(-1));
        view.Navigate(-2);
        Assert.Equal(new DateOnly(2026, 8, 1), view.DisplayDate);
        Assert.False(view.CanNavigate(-1));
        view.Navigate(-1);
        Assert.Equal(new DateOnly(2026, 8, 1), view.DisplayDate);
        view.Navigate(5);
        Assert.Equal(new DateOnly(2026, 10, 1), view.DisplayDate);
        Assert.False(view.CanNavigate(1));
        Assert.True(view.CanNavigate(-1));
    }

    [Fact]
    public void GoToTodayUsesTheTodayPropertyAndTheLimits()
    {
        // Arrange
        using var view = new ClamCalendarView();
        view.Today = new DateOnly(2026, 3, 3);
        view.DisplayDate = new DateOnly(2026, 9, 1);

        // Act
        view.GoToToday();

        // Assert
        Assert.Equal(new DateOnly(2026, 3, 1), view.DisplayDate);
        Assert.True(view.Month.FindDay(new DateOnly(2026, 3, 3))!.IsToday);

        // Arrange
        view.MinDate = new DateOnly(2026, 5, 1);

        // Act
        view.GoToToday();

        // Assert
        Assert.Equal(new DateOnly(2026, 5, 1), view.DisplayDate);
    }

    [Fact]
    public void DisplayDateInsideTheSameMonthAndDataChangesDoNotAnnounceAgain()
    {
        // Arrange
        using var view = new ClamCalendarView();
        view.DisplayDate = new DateOnly(2026, 9, 1);
        var count = 0;
        view.DisplayDateChanged += (_, _) => count++;

        // Act
        view.DisplayDate = new DateOnly(2026, 9, 2);
        view.Events = [new CalendarEvent { Title = "a", StartDate = new DateOnly(2026, 9, 2), EndDate = new DateOnly(2026, 9, 2) }];

        // Assert
        Assert.Equal(0, count);
        Assert.Single(view.Month.FindDay(new DateOnly(2026, 9, 2))!.Events);

        // Act
        view.FirstDayOfWeek = DayOfWeek.Sunday;

        // Assert
        Assert.Equal(1, count);
        Assert.Equal(new DateOnly(2026, 8, 30), view.Month.FirstDate);
    }

    [Fact]
    public void FirstDayOfWeekDefaultsToTheCultureOfTheView()
    {
        // Arrange
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-EG");
        using var view = new ClamCalendarView();
        view.DisplayDate = new DateOnly(2026, 9, 1);
        var count = 0;
        view.DisplayDateChanged += (_, _) => count++;

        // Assert
        Assert.Null(view.FirstDayOfWeek);
        Assert.Equal(new DateOnly(2026, 8, 29), view.Month.FirstDate);

        // Act
        view.Culture = CultureInfo.GetCultureInfo("de-DE");

        // Assert
        Assert.Equal(new DateOnly(2026, 8, 31), view.Month.FirstDate);
        Assert.Equal(1, count);

        // Act
        var month = view.Month;
        view.Culture = CultureInfo.GetCultureInfo("fr-FR");

        // Assert
        Assert.Same(month, view.Month);
        Assert.Equal(1, count);

        // Act
        view.FirstDayOfWeek = DayOfWeek.Wednesday;
        view.Culture = CultureInfo.GetCultureInfo("ja-JP");

        // Assert
        Assert.Equal(new DateOnly(2026, 8, 26), view.Month.FirstDate);
        Assert.Equal(2, count);

        // Act
        view.FirstDayOfWeek = null;

        // Assert
        Assert.Equal(new DateOnly(2026, 8, 30), view.Month.FirstDate);
        Assert.Equal(3, count);
    }

    [Fact]
    public void CalendarLimitsFollowTheWeekOfTheCulture()
    {
        // Arrange
        using var view = new ClamCalendarView();
        view.Culture = CultureInfo.GetCultureInfo("de-DE");
        view.DisplayDate = new DateOnly(1, 2, 1);

        // Act & Assert
        Assert.True(view.CanNavigate(-1));
        view.Culture = CultureInfo.GetCultureInfo("ja-JP");
        Assert.False(view.CanNavigate(-1));
        view.DisplayDate = new DateOnly(1, 1, 1);
        Assert.Equal((1, 2), (view.Month.Year, view.Month.Month));
    }

    [Fact]
    public void CommandReceivesTheSameArgumentsAsTheEvent()
    {
        // Arrange
        using var view = new ClamCalendarView();
        view.DisplayDate = new DateOnly(2026, 9, 1);
        CalendarDisplayDateChangedEventArgs? received = null;
        view.DisplayDateChangedCommand = new Command<CalendarDisplayDateChangedEventArgs>(e => received = e);

        // Act
        view.Navigate(1);

        // Assert
        Assert.NotNull(received);
        Assert.Equal(new DateOnly(2026, 10, 1), received.DisplayDate);
    }

    [Fact]
    public void PositionOfADateIsItsRowAndColumn()
    {
        // Arrange
        var range = new CalendarDateRange(new DateOnly(2026, 8, 31), new DateOnly(2026, 10, 11));

        // Act & Assert
        Assert.Equal((0, 0), CalendarNavigation.LocatePosition(range, new DateOnly(2026, 8, 31)));
        Assert.Equal((1, 3), CalendarNavigation.LocatePosition(range, new DateOnly(2026, 9, 10)));
        Assert.Equal((5, 6), CalendarNavigation.LocatePosition(range, new DateOnly(2026, 10, 11)));
        Assert.Null(CalendarNavigation.LocatePosition(range, new DateOnly(2026, 8, 30)));
        Assert.Null(CalendarNavigation.LocatePosition(range, new DateOnly(2026, 10, 12)));
    }

    [Fact]
    public void GeometryIsUnavailableUntilTheViewHasASize()
    {
        // Arrange
        using var view = new ClamCalendarView();
        view.DisplayDate = new DateOnly(2026, 9, 1);

        // Act & Assert
        Assert.Equal(Rect.Zero, view.DayAreaBounds);
        Assert.Equal(0, view.SlideOffset);
        Assert.Equal(1, view.SlideOpacity);
        Assert.Null(view.GetDayBounds(new DateOnly(2026, 9, 10)));
        Assert.Null(view.GetDateNumberBounds(new DateOnly(2026, 9, 10)));
        Assert.Null(view.GetDayBounds(new DateOnly(2026, 7, 1)));
    }

    [Fact]
    public void DateCheckDelayIsAMinuteAtMostAndReachesTheNextDayWithAMargin()
    {
        // Act & Assert
        Assert.Equal(TimeSpan.FromMinutes(1), CalendarNavigation.NextDateCheckDelay(new DateTime(2026, 10, 19, 0, 0, 0, DateTimeKind.Local)));
        Assert.Equal(TimeSpan.FromMinutes(1), CalendarNavigation.NextDateCheckDelay(new DateTime(2026, 3, 8, 0, 0, 1, DateTimeKind.Local)));
        Assert.Equal(TimeSpan.FromMinutes(1), CalendarNavigation.NextDateCheckDelay(new DateTime(2026, 10, 19, 12, 0, 0, DateTimeKind.Local)));
        Assert.Equal(TimeSpan.FromMinutes(1), CalendarNavigation.NextDateCheckDelay(new DateTime(2026, 10, 19, 23, 59, 0, DateTimeKind.Local)));
        Assert.Equal(TimeSpan.FromSeconds(32), CalendarNavigation.NextDateCheckDelay(new DateTime(2026, 10, 19, 23, 59, 29, DateTimeKind.Local)));
        Assert.Equal(TimeSpan.FromSeconds(1.5), CalendarNavigation.NextDateCheckDelay(new DateTime(2026, 10, 19, 23, 59, 59, 500, DateTimeKind.Local)));
    }

    [Fact]
    public void DateTimerComparesTheDateAgainWithinAMinute()
    {
        // Arrange
        using var view = new ClamCalendarView();

        // Act
        view.Handler = new TestViewHandler();

        // Assert
        var timer = ((TestDispatcher)view.Dispatcher).LastTimer;
        Assert.NotNull(timer);
        Assert.True(timer.IsRunning);
        Assert.InRange(timer.Interval, TimeSpan.Zero, TimeSpan.FromMinutes(1));

        // Act
        timer.Stop();
        timer.Fire();

        // Assert
        Assert.True(timer.IsRunning);
        Assert.InRange(timer.Interval, TimeSpan.Zero, TimeSpan.FromMinutes(1));
    }
}
