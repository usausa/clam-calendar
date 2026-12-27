namespace Example.Modules.Calendar;

public sealed partial class CalendarAdventViewModel : AppViewModelBase
{
    [ObservableProperty]
    public partial DateOnly DisplayDate { get; set; } = new(2026, 12, 1);

    [ObservableProperty]
    public partial DateOnly? SelectedStartDate { get; set; } = new DateOnly(2026, 12, 23);

    [ObservableProperty]
    public partial DateOnly? SelectedEndDate { get; set; } = new DateOnly(2026, 12, 25);

    public DateOnly Today { get; } = new(2026, 12, 26);

    public IReadOnlyList<CalendarEvent> Events { get; } = SampleAdventSchedule.CreateEvents();

    public IReadOnlyList<CalendarStamp> Stamps { get; } = SampleAdventSchedule.CreateStamps();

    public IReadOnlyList<DateOnly> Holidays { get; } = [new(2027, 1, 1)];

    public IReadOnlyDictionary<DateOnly, string> DayLabels { get; } = new Dictionary<DateOnly, string> { [new(2027, 1, 1)] = "元日" };

    //--------------------------------------------------------------------------------
    // Navigation
    //--------------------------------------------------------------------------------

    protected override Task OnNotifyBackAsync() => Navigator.ForwardAsync(ViewId.CalendarMenu);

    protected override Task OnNotifyFunction1() => OnNotifyBackAsync();
}
