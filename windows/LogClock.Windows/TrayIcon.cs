using System.ComponentModel;
using System.Windows;
using LogClock.Core;
using Forms = System.Windows.Forms;

namespace LogClock.Windows;

internal sealed class TrayIcon : IDisposable
{
    private readonly TimerViewModel _viewModel;
    private readonly PanelWindow _panel;
    private readonly Forms.NotifyIcon _icon;
    private bool _clickCloses;

    public TrayIcon(TimerViewModel viewModel, PanelWindow panel)
    {
        _viewModel = viewModel;
        _panel = panel;

        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open LogClock", null, (_, _) => _panel.OpenAtCursor());
        menu.Items.Add("Quit", null, (_, _) => Application.Current.Shutdown());

        using var stream = Application.GetResourceStream(new Uri("pack://application:,,,/LogClock.ico")).Stream;
        _icon = new Forms.NotifyIcon
        {
            Icon = new System.Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize),
            ContextMenuStrip = menu,
        };

        // Pressing the mouse on the taskbar already closes an open panel, so
        // note that on the way down; otherwise the release would reopen it.
        _icon.MouseDown += (_, _) => _clickCloses = _panel.IsOpenOrJustClosed;
        _icon.MouseUp += OnMouseUp;

        _viewModel.PropertyChanged += OnViewModelChanged;
        UpdateText();
        _icon.Visible = true;
    }

    public void Dispose()
    {
        _viewModel.PropertyChanged -= OnViewModelChanged;
        _icon.Visible = false; // otherwise a dead icon stays until hovered
        _icon.ContextMenuStrip?.Dispose();
        _icon.Dispose();
    }

    private void OnMouseUp(object? sender, Forms.MouseEventArgs e)
    {
        if (e.Button != Forms.MouseButtons.Left) return;

        if (_clickCloses) _panel.Hide();
        else _panel.OpenAtCursor();
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(TimerViewModel.ClockTime) or nameof(TimerViewModel.IsRunning)) UpdateText();
    }

    private void UpdateText()
    {
        var text = _viewModel.IsRunning
            ? $"LogClock: {_viewModel.ClockTime}"
            : $"LogClock: {_viewModel.ClockTime} (not running)";

        if (_icon.Text != text) _icon.Text = text;
    }
}
