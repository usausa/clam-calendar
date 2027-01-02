namespace ClamCalendar;

using ClamCalendar.Platform;

public partial class ClamCalendarView
{
    static ClamCalendarView() => CalendarCanvasView.Register();

    partial void AttachPlatform()
    {
        if (!disposed && (Handler?.PlatformView is UIKit.UIView view))
        {
            platform = new CalendarPlatformBridge(view, () => CancelInput(true));
        }
    }

    static partial void ApplyReduceMotion(ref bool enabled)
    {
        if (UIKit.UIAccessibility.IsReduceMotionEnabled)
        {
            enabled = false;
        }
    }
}
