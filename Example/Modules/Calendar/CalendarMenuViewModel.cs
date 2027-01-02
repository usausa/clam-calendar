namespace Example.Modules.Calendar;

public sealed class CalendarMenuViewModel : AppViewModelBase
{
    public IObserveCommand ForwardCommand { get; }

    public CalendarMenuViewModel()
    {
        ForwardCommand = MakeAsyncCommand<ViewId>(x => Navigator.ForwardAsync(x));
    }

    protected override Task OnNotifyBackAsync()
    {
#if ANDROID
        AndroidHelper.MoveTaskToBack();
#endif
        return Task.CompletedTask;
    }

    protected override Task OnNotifyFunction1() => OnNotifyBackAsync();

    protected override Task OnNotifyFunction2()
    {
        if (Application.Current is { } application)
        {
            application.UserAppTheme = application.RequestedTheme == AppTheme.Dark ? AppTheme.Light : AppTheme.Dark;
        }

        return Task.CompletedTask;
    }
}
