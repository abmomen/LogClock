using System.ComponentModel;
using LogClock.Core;

namespace LogClock.Linux;

/// <summary>Icon, live time and menu in the top bar (an "AppIndicator").</summary>
internal sealed class TopBarItem
{
    private const int ApplicationStatus = 0;
    private const int Active = 1;

    private readonly TimerViewModel _viewModel;
    private readonly nint _indicator;
    private readonly Gtk.Menu _menu = new();
    private readonly Gtk.MenuItem _toggle = new("Start");
    private readonly Gtk.MenuItem _copy = new("Copy time");
    private string _label = "";

    private TopBarItem(TimerViewModel viewModel, Action openPanel)
    {
        _viewModel = viewModel;
        _indicator = Native.app_indicator_new("logclock", "logclock-symbolic", ApplicationStatus);
        Native.app_indicator_set_icon_theme_path(_indicator, Path.Combine(AppContext.BaseDirectory, "icons"));
        Native.app_indicator_set_title(_indicator, "LogClock");

        var open = new Gtk.MenuItem("Open LogClock");
        open.Activated += (_, _) => openPanel();
        _toggle.Activated += (_, _) => _viewModel.Toggle();
        _copy.Activated += (_, _) => _viewModel.CopyTime();
        var quit = new Gtk.MenuItem("Quit");
        quit.Activated += (_, _) => Gtk.Application.Quit();

        foreach (var item in new[] { open, _toggle, _copy, new Gtk.SeparatorMenuItem(), quit }) _menu.Append(item);
        _menu.ShowAll();

        Native.app_indicator_set_menu(_indicator, _menu.Handle);
        Native.app_indicator_set_status(_indicator, Active);

        _viewModel.PropertyChanged += OnViewModelChanged;
        Update();
    }

    /// <summary>False when the desktop has no place for it, as on GNOME without the extension.</summary>
    public bool IsShown
    {
        get
        {
            var value = new GLib.Value(GLib.GType.Boolean);
            Native.g_object_get_property(_indicator, "connected", ref value);
            var isShown = (bool)value.Val;
            value.Dispose();
            return isShown;
        }
    }

    /// <summary>Null when the indicator library is not installed.</summary>
    public static TopBarItem? TryCreate(TimerViewModel viewModel, Action openPanel)
    {
        try
        {
            return new TopBarItem(viewModel, openPanel);
        }
        catch (DllNotFoundException)
        {
            return null;
        }
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(TimerViewModel.ClockTime) or nameof(TimerViewModel.IsRunning)) Update();
    }

    // Every change is sent to the desktop, so only pass on real ones.
    private void Update()
    {
        var toggle = _viewModel.IsRunning ? "Pause" : "Start";
        if (_toggle.Label != toggle) _toggle.Label = toggle;
        if (_copy.Sensitive != _viewModel.CanCopy) _copy.Sensitive = _viewModel.CanCopy;

        if (_label == _viewModel.ClockTime) return;
        _label = _viewModel.ClockTime;
        Native.app_indicator_set_label(_indicator, _label, "00:00:00");
    }
}
