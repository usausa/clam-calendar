namespace Example.Modules.Calendar;

public sealed partial class CalendarFanViewModel : AppViewModelBase
{
    [ObservableProperty]
    public partial DateOnly DisplayDate { get; set; } = new(2026, 12, 1);

    [ObservableProperty]
    public partial DateOnly? SelectedDate { get; set; } = new DateOnly(2026, 12, 27);

    public DateOnly Today { get; } = new(2026, 12, 26);

    public IReadOnlyList<CalendarEvent> Events { get; } = SampleFanSchedule.CreateEvents();

    public IReadOnlyList<CalendarStamp> Stamps { get; } = SampleFanSchedule.CreateStamps();

    //--------------------------------------------------------------------------------
    // Navigation
    //--------------------------------------------------------------------------------

    protected override Task OnNotifyBackAsync() => Navigator.ForwardAsync(ViewId.CalendarMenu);

    protected override Task OnNotifyFunction1() => OnNotifyBackAsync();
}
