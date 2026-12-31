namespace ClamCalendar.Tests;

using Microsoft.Maui.Dispatching;

internal sealed class TestDispatcher : IDispatcher
{
    private readonly int threadId = Environment.CurrentManagedThreadId;

    public bool IsDispatchRequired => Environment.CurrentManagedThreadId != threadId;

    public bool Dispatch(Action action) => false;

    public bool DispatchDelayed(TimeSpan delay, Action action) => false;

    public IDispatcherTimer CreateTimer() => new TestDispatcherTimer();
}
