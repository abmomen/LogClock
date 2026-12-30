using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using LogClock.Core;

namespace LogClock.Windows;

public partial class ClockWindow : Window
{
    private const int DragThreshold = 4;

    private readonly AppSettings _settings;
    private readonly Action<AppSettings> _save;
    private (int X, int Y) _pressedAt;
    private PixelRect _boundsAtPress;
    private bool _isDragging;

    public ClockWindow(TimerViewModel viewModel, AppSettings settings, Action<AppSettings> save)
    {
        InitializeComponent();
        DataContext = viewModel;
        _settings = settings;
        _save = save;
        Native.MakeUnobtrusive(this);

        // It gets wider at one hour; keep it on the screen.
        SizeChanged += (_, _) => Dispatcher.BeginInvoke(KeepInView, DispatcherPriority.Loaded);
    }

    public event Action? Clicked;

    public void ShowInPlace()
    {
        Show();
        UpdateLayout();
        Place();
        Place(); // the first move can change the size if that screen is scaled differently
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        _pressedAt = Native.CursorPosition();
        _boundsAtPress = Native.BoundsOf(this);
        _isDragging = false;
        CaptureMouse();
    }

    // Moved by hand: DragMove does not follow the mouse in a window that never takes focus.
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!IsMouseCaptured) return;

        var (x, y) = Native.CursorPosition();
        var (dx, dy) = (x - _pressedAt.X, y - _pressedAt.Y);
        _isDragging |= Math.Abs(dx) >= DragThreshold || Math.Abs(dy) >= DragThreshold;

        if (_isDragging) Native.MoveTo(this, _boundsAtPress.X + dx, _boundsAtPress.Y + dy);
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (!IsMouseCaptured) return;

        ReleaseMouseCapture();

        if (!_isDragging)
        {
            Clicked?.Invoke();
            return;
        }

        _isDragging = false;
        KeepInView();
        var bounds = Native.BoundsOf(this);
        _settings.ClockX = bounds.X;
        _settings.ClockY = bounds.Y;
        _save(_settings);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        // Windows may ask it to close, but only quitting the app does; Shutdown ignores this.
        e.Cancel = true;
        base.OnClosing(e);
    }

    private void Place()
    {
        var bounds = Native.BoundsOf(this);
        var (x, y) = ClockPlacement.Resolve(
            _settings.ClockX, _settings.ClockY, bounds.Width, bounds.Height, Native.WorkAreas());
        Native.MoveTo(this, x, y);
    }

    private void KeepInView()
    {
        if (!IsVisible || _isDragging) return;

        var bounds = Native.BoundsOf(this);
        var area = Native.WorkAreaAt(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
        var (x, y) = ClockPlacement.FitInside(bounds.X, bounds.Y, bounds.Width, bounds.Height, area);
        Native.MoveTo(this, x, y);
    }
}
