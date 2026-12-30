using System.ComponentModel;
using LogClock.Core;

namespace LogClock.Linux;

/// <summary>The small always-on-top clock. Drag to move, click to open the panel.</summary>
internal sealed class ClockWindow : Gtk.Window
{
    private readonly TimerViewModel _viewModel;
    private readonly AppSettings _settings;
    private readonly Action<AppSettings> _save;
    private readonly Action _openPanel;
    private readonly LcdText _time = new(20);
    private (double X, double Y)? _pressedAt;
    private uint _saveTimeout;
    private bool _wasDragged;

    public ClockWindow(TimerViewModel viewModel, AppSettings settings, Action<AppSettings> save, Action openPanel)
        : base(Gtk.WindowType.Toplevel)
    {
        _viewModel = viewModel;
        _settings = settings;
        _save = save;
        _openPanel = openPanel;

        Title = "LogClock";
        Decorated = false;
        Resizable = false;
        KeepAbove = true;
        SkipTaskbarHint = true;
        SkipPagerHint = true;
        AcceptFocus = false;
        TypeHint = Gdk.WindowTypeHint.Utility;
        TooltipText = "Drag to move, click to open";
        Stick(); // on every workspace
        if (Screen.RgbaVisual is { } transparent) Visual = transparent;
        AppPaintable = true;
        this.WithClass("clock");
        AddEvents((int)(Gdk.EventMask.ButtonPressMask | Gdk.EventMask.ButtonReleaseMask
            | Gdk.EventMask.PointerMotionMask | Gdk.EventMask.StructureMask));

        var glass = new Gtk.Box(Gtk.Orientation.Vertical, 0).WithClass("lcd-glass");
        glass.Add(_time);
        var body = new Gtk.Box(Gtk.Orientation.Vertical, 0).WithClass("lcd-case");
        body.Add(glass);
        body.ShowAll();
        Add(body);

        _viewModel.PropertyChanged += OnViewModelChanged;
        Screen.MonitorsChanged += (_, _) => Place();
        Update();
    }

    protected override void OnShown()
    {
        Place();
        base.OnShown();
        Place(); // some window managers only listen once it is visible
    }

    protected override bool OnDeleteEvent(Gdk.Event e) => true;

    protected override bool OnButtonPressEvent(Gdk.EventButton e)
    {
        if (e.Button == 1) _pressedAt = (e.XRoot, e.YRoot);
        return true;
    }

    protected override bool OnMotionNotifyEvent(Gdk.EventMotion e)
    {
        if (_pressedAt is var (x, y) && Gtk.Drag.CheckThreshold(this, (int)x, (int)y, (int)e.XRoot, (int)e.YRoot))
        {
            // From here the window manager moves it, and no release event follows.
            _pressedAt = null;
            _wasDragged = true;
            BeginMoveDrag(1, (int)x, (int)y, e.Time);
        }

        return true;
    }

    protected override bool OnButtonReleaseEvent(Gdk.EventButton e)
    {
        if (_pressedAt is null) return true;
        _pressedAt = null;
        _openPanel();
        return true;
    }

    protected override bool OnConfigureEvent(Gdk.EventConfigure e)
    {
        if (_wasDragged) SaveSoon();
        return base.OnConfigureEvent(e);
    }

    // The position changes many times during a drag; save once it settles.
    private void SaveSoon()
    {
        if (_saveTimeout != 0) GLib.Source.Remove(_saveTimeout);
        _saveTimeout = GLib.Timeout.Add(500, () =>
        {
            _saveTimeout = 0;
            GetPosition(out var x, out var y);
            _settings.ClockX = x;
            _settings.ClockY = y;
            _save(_settings);
            return false;
        });
    }

    private void Place()
    {
        var areas = Enumerable.Range(0, Display.NMonitors)
            .Select(i => Display.GetMonitor(i))
            .OrderByDescending(m => m.IsPrimary)
            .Select(m => new PixelRect(m.Workarea.X, m.Workarea.Y, m.Workarea.Width, m.Workarea.Height))
            .ToList();
        if (areas.Count == 0) return;

        GetPreferredSize(out _, out var size);
        var (x, y) = ClockPlacement.Resolve(_settings.ClockX, _settings.ClockY, size.Width, size.Height, areas);
        Move(x, y);
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TimerViewModel.StatusText)) Update();
    }

    private void Update()
    {
        _time.Text = _viewModel.ClockTime;
        _time.InkOpacity = _viewModel.IsRunning ? 1 : 0.5;
    }
}
