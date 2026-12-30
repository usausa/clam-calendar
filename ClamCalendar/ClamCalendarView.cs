namespace ClamCalendar;

using System.Diagnostics;
using System.Globalization;

using ClamCalendar.Layout;
using ClamCalendar.Platform;
using ClamCalendar.Rendering;

using Microsoft.Maui.Dispatching;

using SkiaSharp;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;

public partial class ClamCalendarView : SKCanvasView, IDisposable
{
    public static readonly BindableProperty EventsProperty = BindableProperty.Create(nameof(Events), typeof(IEnumerable<CalendarEvent>), typeof(ClamCalendarView), propertyChanged: OnEventsChanged);
    public static readonly BindableProperty StampsProperty = BindableProperty.Create(nameof(Stamps), typeof(IEnumerable<CalendarStamp>), typeof(ClamCalendarView), propertyChanged: OnStampsChanged);
    public static readonly BindableProperty HolidaysProperty = BindableProperty.Create(nameof(Holidays), typeof(IEnumerable<DateOnly>), typeof(ClamCalendarView), propertyChanged: OnHolidaysChanged);
    public static readonly BindableProperty DayLabelsProperty = BindableProperty.Create(nameof(DayLabels), typeof(IReadOnlyDictionary<DateOnly, string>), typeof(ClamCalendarView), propertyChanged: OnMonthInputChanged);
    public static readonly BindableProperty DayAppearancesProperty = BindableProperty.Create(nameof(DayAppearances), typeof(IReadOnlyDictionary<DateOnly, CalendarDayAppearance>), typeof(ClamCalendarView), propertyChanged: OnMonthInputChanged);
    public static readonly BindableProperty TodayProperty = BindableProperty.Create(nameof(Today), typeof(DateOnly?), typeof(ClamCalendarView), propertyChanged: OnTodayChanged);
    public static readonly BindableProperty FirstDayOfWeekProperty = BindableProperty.Create(nameof(FirstDayOfWeek), typeof(DayOfWeek?), typeof(ClamCalendarView), propertyChanged: OnMonthInputChanged);
    public static readonly BindableProperty CultureProperty = BindableProperty.Create(nameof(Culture), typeof(CultureInfo), typeof(ClamCalendarView), propertyChanged: OnCultureChanged);
    public static readonly BindableProperty FixedWeekRowsProperty = BindableProperty.Create(nameof(FixedWeekRows), typeof(bool), typeof(ClamCalendarView), true, propertyChanged: OnMonthInputChanged);
    public static readonly BindableProperty OutsideMonthDaysVisibleProperty = BindableProperty.Create(nameof(OutsideMonthDaysVisible), typeof(bool), typeof(ClamCalendarView), true, propertyChanged: OnMonthInputChanged);
    public static readonly BindableProperty MaxVisibleSlotsProperty = BindableProperty.Create(nameof(MaxVisibleSlots), typeof(int), typeof(ClamCalendarView), 0, validateValue: static (_, value) => ValidateCount(value, nameof(MaxVisibleSlots)), propertyChanged: OnMonthInputChanged);
    public static readonly BindableProperty HeaderVisibleProperty = BindableProperty.Create(nameof(HeaderVisible), typeof(bool), typeof(ClamCalendarView), true, propertyChanged: OnLayoutInputChanged);
    public static readonly BindableProperty NavigationButtonsVisibleProperty = BindableProperty.Create(nameof(NavigationButtonsVisible), typeof(bool), typeof(ClamCalendarView), true, propertyChanged: OnLayoutInputChanged);
    public static readonly BindableProperty TodayButtonVisibleProperty = BindableProperty.Create(nameof(TodayButtonVisible), typeof(bool), typeof(ClamCalendarView), false, propertyChanged: OnLayoutInputChanged);
    public static readonly BindableProperty HeaderFormatProperty = BindableProperty.Create(nameof(HeaderFormat), typeof(string), typeof(ClamCalendarView), validateValue: static (_, value) => ValidateHeaderFormat(value), propertyChanged: OnHeaderFormatChanged);
    public static readonly BindableProperty HeaderFormatterProperty = BindableProperty.Create(nameof(HeaderFormatter), typeof(Func<CalendarMonth, string>), typeof(ClamCalendarView), propertyChanged: OnRenderInputChanged);
    public static readonly BindableProperty DayPainterProperty = BindableProperty.Create(nameof(DayPainter), typeof(Action<SKCanvas, CalendarDayPaintContext>), typeof(ClamCalendarView), propertyChanged: OnRenderInputChanged);
    public static readonly BindableProperty PrevButtonTextProperty = BindableProperty.Create(nameof(PrevButtonText), typeof(string), typeof(ClamCalendarView), "◀", validateValue: static (_, value) => ValidateNotNull(value, nameof(PrevButtonText)), propertyChanged: OnRenderInputChanged);
    public static readonly BindableProperty NextButtonTextProperty = BindableProperty.Create(nameof(NextButtonText), typeof(string), typeof(ClamCalendarView), "▶", validateValue: static (_, value) => ValidateNotNull(value, nameof(NextButtonText)), propertyChanged: OnRenderInputChanged);
    public static readonly BindableProperty TodayButtonTextProperty = BindableProperty.Create(nameof(TodayButtonText), typeof(string), typeof(ClamCalendarView), "Today", validateValue: static (_, value) => ValidateNotNull(value, nameof(TodayButtonText)), propertyChanged: OnRenderInputChanged);
    public static readonly BindableProperty WeekdayHeaderVisibleProperty = BindableProperty.Create(nameof(WeekdayHeaderVisible), typeof(bool), typeof(ClamCalendarView), true, propertyChanged: OnLayoutInputChanged);
    public static readonly BindableProperty WeekdayNameFormatProperty = BindableProperty.Create(nameof(WeekdayNameFormat), typeof(CalendarWeekdayNameFormat), typeof(ClamCalendarView), CalendarWeekdayNameFormat.Initial, propertyChanged: OnRenderInputChanged);
    public static readonly BindableProperty MonthIndicatorVisibleProperty = BindableProperty.Create(nameof(MonthIndicatorVisible), typeof(bool), typeof(ClamCalendarView), false, propertyChanged: OnRenderInputChanged);
    public static readonly BindableProperty WeekNumberVisibleProperty = BindableProperty.Create(nameof(WeekNumberVisible), typeof(bool), typeof(ClamCalendarView), false, propertyChanged: OnLayoutInputChanged);

    private readonly CalendarCollectionWatcher eventsWatcher;
    private readonly CalendarCollectionWatcher stampsWatcher;
    private readonly CalendarCollectionWatcher holidaysWatcher;
    private readonly Func<DateOnly, bool> isDateSelected;
    private readonly Func<DateOnly, bool> isDateInSelectedRange;
    private readonly Func<DateOnly, bool> isDateDisabled;
    private readonly CalendarRenderState renderState = new();
    private CalendarRenderer? renderer;
    private CalendarTextFormat headerFormat = CalendarTextFormat.Default;
    private CultureInfo cultureSource = CultureInfo.InvariantCulture;
    private CultureInfo formatCulture = CultureInfo.InvariantCulture;
    private CalendarLayout? currentLayout;
    private ICalendarPlatformBridge? platform;
    private IDispatcherTimer? dateTimer;
    private bool layoutDirty = true;
    private int fittingSlots;
    private bool disposed;

    public event EventHandler<CalendarFrameEventArgs>? FrameRendered;

    public IEnumerable<CalendarEvent>? Events
    {
        get => (IEnumerable<CalendarEvent>?)GetValue(EventsProperty);
        set => SetValue(EventsProperty, value);
    }

    public IEnumerable<CalendarStamp>? Stamps
    {
        get => (IEnumerable<CalendarStamp>?)GetValue(StampsProperty);
        set => SetValue(StampsProperty, value);
    }

    public IEnumerable<DateOnly>? Holidays
    {
        get => (IEnumerable<DateOnly>?)GetValue(HolidaysProperty);
        set => SetValue(HolidaysProperty, value);
    }

    public IReadOnlyDictionary<DateOnly, string>? DayLabels
    {
        get => (IReadOnlyDictionary<DateOnly, string>?)GetValue(DayLabelsProperty);
        set => SetValue(DayLabelsProperty, value);
    }

    public IReadOnlyDictionary<DateOnly, CalendarDayAppearance>? DayAppearances
    {
        get => (IReadOnlyDictionary<DateOnly, CalendarDayAppearance>?)GetValue(DayAppearancesProperty);
        set => SetValue(DayAppearancesProperty, value);
    }

    // Overrides the system date used for the today mark and GoToToday
    public DateOnly? Today
    {
        get => (DateOnly?)GetValue(TodayProperty);
        set => SetValue(TodayProperty, value);
    }

    public DayOfWeek? FirstDayOfWeek
    {
        get => (DayOfWeek?)GetValue(FirstDayOfWeekProperty);
        set => SetValue(FirstDayOfWeekProperty, value);
    }

    public CultureInfo? Culture
    {
        get => (CultureInfo?)GetValue(CultureProperty);
        set => SetValue(CultureProperty, value);
    }

    public bool FixedWeekRows
    {
        get => (bool)GetValue(FixedWeekRowsProperty);
        set => SetValue(FixedWeekRowsProperty, value);
    }

    public bool OutsideMonthDaysVisible
    {
        get => (bool)GetValue(OutsideMonthDaysVisibleProperty);
        set => SetValue(OutsideMonthDaysVisibleProperty, value);
    }

    public int MaxVisibleSlots
    {
        get => (int)GetValue(MaxVisibleSlotsProperty);
        set => SetValue(MaxVisibleSlotsProperty, value);
    }

    public bool HeaderVisible
    {
        get => (bool)GetValue(HeaderVisibleProperty);
        set => SetValue(HeaderVisibleProperty, value);
    }

    public bool NavigationButtonsVisible
    {
        get => (bool)GetValue(NavigationButtonsVisibleProperty);
        set => SetValue(NavigationButtonsVisibleProperty, value);
    }

    public bool TodayButtonVisible
    {
        get => (bool)GetValue(TodayButtonVisibleProperty);
        set => SetValue(TodayButtonVisibleProperty, value);
    }

    public string? HeaderFormat
    {
        get => (string?)GetValue(HeaderFormatProperty);
        set => SetValue(HeaderFormatProperty, value);
    }

    public Func<CalendarMonth, string>? HeaderFormatter
    {
        get => (Func<CalendarMonth, string>?)GetValue(HeaderFormatterProperty);
        set => SetValue(HeaderFormatterProperty, value);
    }

    public Action<SKCanvas, CalendarDayPaintContext>? DayPainter
    {
        get => (Action<SKCanvas, CalendarDayPaintContext>?)GetValue(DayPainterProperty);
        set => SetValue(DayPainterProperty, value);
    }

    public string PrevButtonText
    {
        get => (string)GetValue(PrevButtonTextProperty);
        set => SetValue(PrevButtonTextProperty, value);
    }

    public string NextButtonText
    {
        get => (string)GetValue(NextButtonTextProperty);
        set => SetValue(NextButtonTextProperty, value);
    }

    public string TodayButtonText
    {
        get => (string)GetValue(TodayButtonTextProperty);
        set => SetValue(TodayButtonTextProperty, value);
    }

    public bool WeekdayHeaderVisible
    {
        get => (bool)GetValue(WeekdayHeaderVisibleProperty);
        set => SetValue(WeekdayHeaderVisibleProperty, value);
    }

    public CalendarWeekdayNameFormat WeekdayNameFormat
    {
        get => (CalendarWeekdayNameFormat)GetValue(WeekdayNameFormatProperty);
        set => SetValue(WeekdayNameFormatProperty, value);
    }

    public bool MonthIndicatorVisible
    {
        get => (bool)GetValue(MonthIndicatorVisibleProperty);
        set => SetValue(MonthIndicatorVisibleProperty, value);
    }

    public bool WeekNumberVisible
    {
        get => (bool)GetValue(WeekNumberVisibleProperty);
        set => SetValue(WeekNumberVisibleProperty, value);
    }

    // Month model built from DisplayDate and the data properties
    public CalendarMonth Month { get; private set; } = default!;

    public DateOnly EffectiveToday => Today ?? DateOnly.FromDateTime(DateTime.Today);

    public ClamCalendarView()
    {
        eventsWatcher = new CalendarCollectionWatcher(OnDataCollectionChanged);
        stampsWatcher = new CalendarCollectionWatcher(OnDataCollectionChanged);
        holidaysWatcher = new CalendarCollectionWatcher(OnDataCollectionChanged);
        isDateSelected = IsDateSelected;
        isDateInSelectedRange = IsDateInSelectedRange;
        isDateDisabled = IsDateDisabled;
        disabledDatesWatcher = new CalendarCollectionWatcher(OnDisabledDatesCollectionChanged);
        selectedDatesWatcher = new CalendarCollectionWatcher(OnSelectedDatesCollectionChanged);
        selectedDatesWatcher.Watch(SelectedDates);
        EnableTouchEvents = true;
        Touch += OnCalendarTouch;
        SizeChanged += OnSizeChanged;
        Unloaded += OnUnloaded;
        RebuildMonth();
    }

    //--------------------------------------------------------------------------------
    // Platform
    //--------------------------------------------------------------------------------

    partial void AttachPlatform();

    private void DetachPlatform()
    {
        platform?.Dispose();
        platform = null;
    }

    private void SetParentIntercept(bool allow) => platform?.SetParentIntercept(allow);

    //--------------------------------------------------------------------------------
    // Lifecycle
    //--------------------------------------------------------------------------------

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposing || disposed)
        {
            return;
        }

        disposed = true;
        CancelInput(true);
        AbortSlide();
        if (inputTimer is not null)
        {
            inputTimer.Tick -= OnInputTick;
            inputTimer = null;
        }

        if (dateTimer is not null)
        {
            dateTimer.Stop();
            dateTimer.Tick -= OnDateTick;
            dateTimer = null;
        }

        DeactivateWatchers();
        DetachPlatform();
        renderer?.Dispose();
        renderer = null;
        Touch -= OnCalendarTouch;
        SizeChanged -= OnSizeChanged;
        Unloaded -= OnUnloaded;
    }

    protected override void OnHandlerChanging(HandlerChangingEventArgs args)
    {
        CancelInput(true);
        AbortSlide();
        StopDateTimer();
        DeactivateWatchers();
        DetachPlatform();
        renderer?.Dispose();
        renderer = null;
        layoutDirty = true;
        base.OnHandlerChanging(args);
    }

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        if (!disposed && (Handler is not null))
        {
            ActivateWatchers();
            UpdateDisabledDates();
            RebuildMonth(false);
            AnnounceDisplayRange(true);
            StartDateTimer();
        }

        AttachPlatform();
        InvalidateSurface();
    }

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if ((propertyName is nameof(IsEnabled) or nameof(IsVisible)) && (!IsEnabled || !IsVisible))
        {
            CancelInput(true);
        }

        if (propertyName is nameof(BackgroundColor))
        {
            RequireUiThread();
            RefreshStyle();
            InvalidateSurface();
        }
    }

    private static ClamCalendarView ChangedView(BindableObject bindable)
    {
        var view = (ClamCalendarView)bindable;
        view.RequireUiThread();
        return view;
    }

    private void RequireUiThread()
    {
        if (!disposed && (FindDispatcher() is { IsDispatchRequired: true }))
        {
            throw new InvalidOperationException("Calendar changes must run on the UI thread.");
        }
    }

    private IDispatcher? FindDispatcher() =>
        (Handler is null) && (Application.Current is null) && (Microsoft.Maui.Dispatching.Dispatcher.GetForCurrentThread() is null) ? null : Dispatcher;

    //--------------------------------------------------------------------------------
    // Render
    //--------------------------------------------------------------------------------

    protected override void OnPaintSurface(SKPaintSurfaceEventArgs e)
    {
        EnsureLayout();
        if ((currentLayout is not { } layout) || (renderer is not { } currentRenderer) || (Width <= 0) || (Height <= 0))
        {
            e.Surface.Canvas.Clear();
            return;
        }

        var started = Stopwatch.GetTimestamp();
        var measurements = currentRenderer.Measurements;
        var canvas = e.Surface.Canvas;
        canvas.Save();
        try
        {
            canvas.Scale((float)(e.Info.Width / Width), (float)(e.Info.Height / Height));
            currentRenderer.Render(canvas, layout, PrepareRenderState());
        }
        finally
        {
            canvas.Restore();
        }

        base.OnPaintSurface(e);
        FrameRendered?.Invoke(this, new CalendarFrameEventArgs(Stopwatch.GetElapsedTime(started).TotalMilliseconds, layout.WeekCount * CalendarLayout.DaysPerWeek, currentRenderer.Measurements - measurements, slideDirection != 0));
    }

    internal CalendarRenderState PrepareRenderState()
    {
        var state = renderState;
        state.Culture = ResolveFormatCulture();
        state.HeaderFormat = headerFormat;
        state.HeaderFormatter = HeaderFormatter;
        state.WeekdayNameFormat = WeekdayNameFormat;
        state.PrevButtonText = PrevButtonText;
        state.NextButtonText = NextButtonText;
        state.TodayButtonText = TodayButtonText;
        state.CanNavigateBackward = CanNavigate(-1);
        state.CanNavigateForward = CanNavigate(1);
        state.MonthIndicatorVisible = MonthIndicatorVisible;
        state.OutsideMonthDaysVisible = OutsideMonthDaysVisible;
        state.IsSelected = isDateSelected;
        state.IsInRange = isDateInSelectedRange;
        state.IsDisabled = isDateDisabled;
        state.DayPainter = DayPainter;
        state.SlideOffset = (float)SlideOffset;
        state.SlideOpacity = (float)SlideOpacity;
        return state;
    }

    private CultureInfo ResolveFormatCulture()
    {
        var culture = Culture ?? CultureInfo.CurrentCulture;
        if (!ReferenceEquals(culture, cultureSource))
        {
            cultureSource = culture;
            formatCulture = CalendarCulture.Gregorian(culture);
        }

        return formatCulture;
    }

    //--------------------------------------------------------------------------------
    // Month
    //--------------------------------------------------------------------------------

    private DayOfWeek ResolveFirstDayOfWeek() =>
        FirstDayOfWeek ?? (Culture ?? CultureInfo.CurrentCulture).DateTimeFormat.FirstDayOfWeek;

    private void RebuildMonth() => RebuildMonth(true);

    private void RebuildMonth(bool announce)
    {
        if (disposed)
        {
            return;
        }

        var firstDayOfWeek = ResolveFirstDayOfWeek();
        var display = ShownMonth(DisplayDate);
        fittingSlots = CountFittingSlots(CalendarMonthBuilder.GetWeekCount(display, firstDayOfWeek, FixedWeekRows));
        var builder = new CalendarMonthBuilder
        {
            FirstDayOfWeek = firstDayOfWeek,
            FixedWeekRows = FixedWeekRows,
            OutsideMonthDaysVisible = OutsideMonthDaysVisible,
            MaxVisibleSlots = MaxVisibleSlots,
            FittingSlots = fittingSlots
        };
        Month = builder.Build(display.Year, display.Month, EffectiveToday, Events, Stamps, Holidays, DayLabels, DayAppearances);
        OnPropertyChanged(nameof(Month));
        InvalidateLayout();
        if (announce)
        {
            AnnounceDisplayRange(false);
        }
    }

    private int CountFittingSlots(int weekCount) =>
        (Height <= 0) || (EventDisplayMode == CalendarEventDisplayMode.Dots) ? 0 : CalendarLayout.CountFittingSlots(EffectiveStyle, Height, weekCount, HeaderVisible, WeekdayHeaderVisible);

    private void RefitMonth()
    {
        if (CountFittingSlots(Month.Weeks.Count) == fittingSlots)
        {
            InvalidateLayout();
        }
        else
        {
            RebuildMonth(false);
        }
    }

    private void StartDateTimer()
    {
        if (disposed || (Handler is null) || (Today is not null))
        {
            return;
        }

        if (dateTimer is null)
        {
            dateTimer = Dispatcher.CreateTimer();
            dateTimer.IsRepeating = false;
            dateTimer.Tick += OnDateTick;
        }

        dateTimer.Interval = CalendarNavigation.NextDateCheckDelay(DateTime.Now);
        dateTimer.Start();
    }

    private void StopDateTimer() => dateTimer?.Stop();

    private void OnDateTick(object? sender, EventArgs e)
    {
        if (Month.Today != DateOnly.FromDateTime(DateTime.Today))
        {
            RebuildMonth(false);
        }

        StartDateTimer();
    }

    private void ActivateWatchers()
    {
        eventsWatcher.Activate();
        stampsWatcher.Activate();
        holidaysWatcher.Activate();
        disabledDatesWatcher.Activate();
        selectedDatesWatcher.Activate();
    }

    private void DeactivateWatchers()
    {
        eventsWatcher.Deactivate();
        stampsWatcher.Deactivate();
        holidaysWatcher.Deactivate();
        disabledDatesWatcher.Deactivate();
        selectedDatesWatcher.Deactivate();
    }

    private static void OnEventsChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = ChangedView(bindable);
        view.eventsWatcher.Watch(newValue);
        view.RebuildMonth();
    }

    private static void OnStampsChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = ChangedView(bindable);
        view.stampsWatcher.Watch(newValue);
        view.RebuildMonth();
    }

    private static void OnHolidaysChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = ChangedView(bindable);
        view.holidaysWatcher.Watch(newValue);
        view.RebuildMonth();
    }

    private void OnDataCollectionChanged()
    {
        RequireUiThread();
        RebuildMonth();
    }

    private static void OnMonthInputChanged(BindableObject bindable, object oldValue, object newValue) =>
        ChangedView(bindable).RebuildMonth();

    private static void OnCultureChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = ChangedView(bindable);
        if (view.Month.FirstDate.DayOfWeek == view.ResolveFirstDayOfWeek())
        {
            view.InvalidateSurface();
        }
        else
        {
            view.RebuildMonth();
        }
    }

    private static void OnTodayChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = ChangedView(bindable);
        view.RebuildMonth();
        view.StopDateTimer();
        view.StartDateTimer();
    }

    private static void OnLayoutInputChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = ChangedView(bindable);
        view.CancelInput();
        view.RefitMonth();
    }

    private static void OnRenderInputChanged(BindableObject bindable, object oldValue, object newValue) =>
        ChangedView(bindable).InvalidateSurface();

    private static void OnHeaderFormatChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var view = ChangedView(bindable);
        view.headerFormat = CalendarTextFormat.Parse((string?)newValue);
        view.InvalidateSurface();
    }

    private static bool ValidateHeaderFormat(object? value)
    {
        _ = CalendarTextFormat.Parse((string?)value).Format(new DateTime(2000, 1, 1), CultureInfo.InvariantCulture);
        return true;
    }

    private void OnSizeChanged(object? sender, EventArgs e)
    {
        CancelInput();
        RefitMonth();
    }

    private void OnUnloaded(object? sender, EventArgs e) => CancelInput(true);

    //--------------------------------------------------------------------------------
    // Geometry
    //--------------------------------------------------------------------------------

    public Rect DayAreaBounds
    {
        get
        {
            EnsureLayout();
            return currentLayout is { } layout ? ToRect(layout.DayAreaBounds) : Rect.Zero;
        }
    }

    public Rect? GetDayBounds(DateOnly date) =>
        Locate(date) is { } located ? ToRect(located.Layout.GetCellBounds(located.Week, located.Column)) : null;

    public Rect? GetDateNumberBounds(DateOnly date) =>
        Locate(date) is { } located ? ToRect(located.Layout.GetDateNumberBounds(located.Week, located.Column)) : null;

    private (CalendarLayout Layout, int Week, int Column)? Locate(DateOnly date)
    {
        EnsureLayout();
        if ((currentLayout is not { } layout) || (CalendarNavigation.LocatePosition(new CalendarDateRange(Month.FirstDate, Month.LastDate), date) is not { } position))
        {
            return null;
        }

        return (layout, position.Week, position.Column);
    }

    private static Rect ToRect(CalendarRect rect) => new(rect.X, rect.Y, rect.Width, rect.Height);

    private void InvalidateLayout()
    {
        layoutDirty = true;
        InvalidateSurface();
    }

    private void EnsureLayout()
    {
        if (disposed || (Width <= 0) || (Height <= 0) || (!layoutDirty && (currentLayout is not null)))
        {
            return;
        }

        renderer ??= new CalendarRenderer(EffectiveStyle);
        currentLayout = new CalendarLayout(Month, EffectiveStyle, Width, Height, HeaderVisible, NavigationButtonsVisible, TodayButtonVisible, WeekdayHeaderVisible, WeekNumberVisible);
        layoutDirty = false;
    }

    internal CalendarHit HitTest(double x, double y)
    {
        EnsureLayout();
        return currentLayout?.HitTest(x, y) ?? CalendarHit.None;
    }
}
