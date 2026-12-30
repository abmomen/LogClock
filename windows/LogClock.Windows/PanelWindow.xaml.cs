using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using LogClock.Core;

namespace LogClock.Windows;

public partial class PanelWindow : Window
{
    private const int Gap = 8;

    private readonly TimerViewModel _viewModel;
    private readonly DispatcherTimer _copyFeedback = new() { Interval = TimeSpan.FromSeconds(1.5) };
    private long _closedAt = long.MinValue / 2;

    public PanelWindow(TimerViewModel viewModel)
    {
        InitializeComponent();
        DataContext = _viewModel = viewModel;
        Deactivated += (_, _) => HideSoon();
        IsVisibleChanged += (_, _) =>
        {
            if (!IsVisible) _closedAt = Environment.TickCount64;
        };
        _copyFeedback.Tick += (_, _) => ClearCopyFeedback();
    }

    public bool IsOpenOrJustClosed => IsVisible || Environment.TickCount64 - _closedAt < 300;

    public void OpenAtCursor()
    {
        var (x, y) = Native.CursorPosition();
        Open(new PixelRect(x, y, 0, 0));
    }

    public void OpenInCorner()
    {
        var primary = Native.WorkAreas()[0];
        Open(new PixelRect(primary.Right, primary.Bottom, 0, 0));
    }

    public void ToggleNear(Window window)
    {
        if (IsVisible) Hide();
        else Open(Native.BoundsOf(window));
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        // While typing the copy format, keys belong to the text.
        if (FormatBox.IsKeyboardFocusWithin)
        {
            if (e.Key is not (Key.Enter or Key.Escape)) return;
            Keyboard.Focus(this);
            e.Handled = true;
            return;
        }

        // A button or switch reached with Tab handles Space itself and it never gets here.
        if (e.Key == Key.Space && !e.IsRepeat) _viewModel.Toggle();
        else if (e.Key == Key.Escape) Hide();
        else if (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control) Copy();
        else if (e.Key == Key.Q && Keyboard.Modifiers == ModifierKeys.Control) Application.Current.Shutdown();
        else return;

        e.Handled = true;
    }

    protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnPreviewMouseLeftButtonUp(e);
        // After a mouse click, Space goes back to start/pause instead of repeating the click.
        Dispatcher.BeginInvoke(() =>
        {
            if (!FormatBox.IsKeyboardFocusWithin) Keyboard.Focus(this);
        }, DispatcherPriority.Input);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        // Alt+F4 only hides the panel. Quitting the app closes it regardless.
        e.Cancel = true;
        HideSoon();
        base.OnClosing(e);
    }

    // Hiding a window while it is being closed is an error, and quitting closes
    // this one, which also deactivates it. Queued work is dropped on quit.
    private void HideSoon() => Dispatcher.BeginInvoke(Hide);

    /// <summary>Opens above <paramref name="anchor"/>, or below it if there is no room.</summary>
    private void Open(PixelRect anchor)
    {
        Theme.Apply(Application.Current.Resources);
        ClearCopyFeedback();

        var centerX = anchor.X + anchor.Width / 2;
        var area = Native.WorkAreaAt(centerX, anchor.Y + anchor.Height / 2);

        // Move to the right screen first, so the size is measured at its scaling.
        Opacity = 0;
        Native.MoveTo(this, area.X, area.Y);
        Show();
        UpdateLayout();

        var size = Native.BoundsOf(this);
        var y = anchor.Y - size.Height - Gap;
        if (y < area.Y) y = anchor.Bottom + Gap;

        var (left, top) = ClockPlacement.FitInside(
            centerX - size.Width / 2, y, size.Width, size.Height, area);
        Native.MoveTo(this, left, top);
        Opacity = 1;

        Activate();
        Keyboard.Focus(this);
    }

    private void OnToggleClick(object sender, RoutedEventArgs e) => _viewModel.Toggle();

    private void OnQuitClick(object sender, RoutedEventArgs e) => Application.Current.Shutdown();

    private void OnCopyClick(object sender, RoutedEventArgs e) => Copy();

    private void OnResetClick(object sender, RoutedEventArgs e) => _viewModel.Reset();

    private void OnFormatSwitchClick(object sender, RoutedEventArgs e)
    {
        UpdateLayout();
        KeepInView();
        if (_viewModel.UseCopyFormat) FormatBox.Focus();
    }

    // The panel grows downwards, which could be under the taskbar.
    private void KeepInView()
    {
        var bounds = Native.BoundsOf(this);
        var area = Native.WorkAreaAt(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
        var (x, y) = ClockPlacement.FitInside(bounds.X, bounds.Y, bounds.Width, bounds.Height, area);
        Native.MoveTo(this, x, y);
    }

    private void Copy()
    {
        _viewModel.Refresh();
        if (!_viewModel.CanCopy) return;

        var text = _viewModel.CopyText;
        CopyResult.Text = _viewModel.CopyTime() ? $"Copied {text}" : "Clipboard busy, try again";
        CopyResult.Visibility = Visibility.Visible;
        CopyHint.Visibility = Visibility.Collapsed;

        _copyFeedback.Stop();
        _copyFeedback.Start();
    }

    private void ClearCopyFeedback()
    {
        _copyFeedback.Stop();
        CopyResult.Visibility = Visibility.Collapsed;
        CopyHint.Visibility = Visibility.Visible;
    }
}
