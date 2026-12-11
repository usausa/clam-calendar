namespace ClamCalendar.Tests;

public sealed class ThreadTests
{
    [Fact]
    public async Task ChangesFromAnotherThreadAreRejected()
    {
        // Arrange
        var date = new DateOnly(2026, 9, 10);
        var events = new ObservableCollection<CalendarEvent>();
        var stamps = new ObservableCollection<CalendarStamp>();
        var holidays = new ObservableCollection<DateOnly>();
        var disabled = new ObservableCollection<DateOnly>();
        using var view = new ClamCalendarView();
        view.Events = events;
        view.Stamps = stamps;
        view.Holidays = holidays;
        view.DisabledDates = disabled;
        view.Handler = new TestViewHandler();

        // Act
        var errors = await RunOnThread(view, x => new[]
        {
            Record.Exception(() => events.Add(new CalendarEvent { Title = "a", StartDate = date, EndDate = date })),
            Record.Exception(() => stamps.Add(new CalendarStamp { Date = date, Glyph = "a" })),
            Record.Exception(() => holidays.Add(date)),
            Record.Exception(() => disabled.Add(date)),
            Record.Exception(() => x.SelectedDates.Add(date)),
            Record.Exception(() => x.Events = null),
            Record.Exception(() => x.DisplayDate = date.AddMonths(1)),
            Record.Exception(() => x.SelectedDate = date),
            Record.Exception(() => x.GridLineColor = Colors.Red),
            Record.Exception(() => x.BackgroundColor = Colors.Red),
            Record.Exception(() => x.Navigate(1)),
            Record.Exception(x.GoToToday),
            Record.Exception(x.ClearSelection),
            Record.Exception(x.CancelInteraction)
        }).ConfigureAwait(true);

        // Assert
        Assert.All(errors, static x => Assert.IsType<InvalidOperationException>(x));
    }

    [Fact]
    public void ChangesOnTheThreadOfTheViewAreApplied()
    {
        // Arrange
        var date = new DateOnly(2026, 9, 10);
        var events = new ObservableCollection<CalendarEvent>();
        using var view = new ClamCalendarView();
        view.NavigationAnimationEnabled = false;
        view.DisplayDate = date;
        view.Events = events;
        view.Handler = new TestViewHandler();

        // Act
        events.Add(new CalendarEvent { Title = "a", StartDate = date, EndDate = date });

        // Assert
        Assert.Single(view.Month.FindDay(date)!.Events);

        // Act
        view.Navigate(1);

        // Assert
        Assert.Equal(new DateOnly(2026, 10, 1), view.DisplayDate);
        Assert.Equal(10, view.Month.Month);
    }

    private static Task<T> RunOnThread<T>(ClamCalendarView view, Func<ClamCalendarView, T> function) =>
        Task.Factory.StartNew(() => function(view), TestContext.Current.CancellationToken, TaskCreationOptions.LongRunning, TaskScheduler.Default);
}
