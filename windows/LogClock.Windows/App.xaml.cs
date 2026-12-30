using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using LogClock.Core;
using Microsoft.Win32;

namespace LogClock.Windows;

public partial class App : Application
{
    // Exists while LogClock runs. A second launch signals it and exits.
    private const string OpenSignalName = @"Local\LogClock.OpenPanel";

    private readonly DispatcherTimer _refresh = new() { Interval = TimeSpan.FromMilliseconds(250) };

    private EventWaitHandle? _openSignal;
    private RegisteredWaitHandle? _openSignalWait;
    private TimerViewModel? _viewModel;
    private ClockWindow? _clock;
    private PanelWindow? _panel;
    private TrayIcon? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _openSignal = new EventWaitHandle(false, EventResetMode.AutoReset, OpenSignalName, out var isFirst);
        if (!isFirst)
        {
            Native.LetOtherProcessTakeFocus();
            _openSignal.Set();
            Shutdown();
            return;
        }

        var store = new SettingsStore(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LogClock", "settings.json"));
        var settings = store.Load();

        _viewModel = new TimerViewModel(
            new TimerService(TimeProvider.System), new WindowsClipboard(), settings, store.Save);

        Theme.Apply(Resources);
        _panel = new PanelWindow(_viewModel);
        _clock = new ClockWindow(_viewModel, settings, store.Save);
        _clock.Clicked += () => _panel.ToggleNear(_clock);
        _tray = new TrayIcon(_viewModel, _panel);

        _viewModel.PropertyChanged += OnViewModelChanged;
        _refresh.Tick += (_, _) => _viewModel.Refresh();
        SystemEvents.SessionSwitch += OnSessionSwitch;
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        _openSignalWait = ThreadPool.RegisterWaitForSingleObject(
            _openSignal,
            (_, _) => Dispatcher.BeginInvoke(_panel.OpenInCorner),
            null, Timeout.Infinite, executeOnlyOnce: false);

        if (_viewModel.ShowClock) _clock.ShowInPlace();
        else _panel.OpenInCorner();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        SystemEvents.SessionSwitch -= OnSessionSwitch;
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        _openSignalWait?.Unregister(null);
        _tray?.Dispose();
        base.OnExit(e);
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(TimerViewModel.IsRunning):
                _refresh.IsEnabled = _viewModel!.IsRunning;
                break;

            case nameof(TimerViewModel.ShowClock):
                if (_viewModel!.ShowClock) _clock!.ShowInPlace();
                else _clock!.Hide();
                break;
        }
    }

    // System events can arrive on another thread.
    private void OnSessionSwitch(object sender, SessionSwitchEventArgs e) =>
        Dispatcher.BeginInvoke(() =>
        {
            if (e.Reason == SessionSwitchReason.SessionLock) _viewModel!.ScreenLocked();
            else if (e.Reason == SessionSwitchReason.SessionUnlock) _viewModel!.ScreenUnlocked();
        });

    private void OnDisplaySettingsChanged(object? sender, EventArgs e) =>
        Dispatcher.BeginInvoke(() =>
        {
            if (_clock!.IsVisible) _clock.ShowInPlace();
        });
}
