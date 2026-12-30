using LogClock.Core;
using LogClock.Linux;

const string AppId = "io.github.abmomen.LogClock";

Native.PreferX11();
Gtk.Application.Init();

// GTK keeps one running copy: launching again activates the first one.
var app = new Gtk.Application(AppId, GLib.ApplicationFlags.None);
app.Register(GLib.Cancellable.Current);
if (app.IsRemote)
{
    app.Activate();
    return;
}

GLib.Global.ProgramName = AppId; // ties the windows to the .desktop file
GLib.Global.ApplicationName = "LogClock";
Styles.Load();

var store = new SettingsStore(
    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "logclock", "settings.json"),
    // The top bar already shows the time, so the floating clock is opt-in.
    () => new AppSettings { ShowClock = false });
var settings = store.Load();
var viewModel = new TimerViewModel(new TimerService(TimeProvider.System), new GtkClipboard(), settings, store.Save);

TopBarItem? topBar = null;
// With no top bar item and no clock, a hidden panel could not be found again.
var panel = new PanelWindow(viewModel, canHide: () => topBar is { IsShown: true } || viewModel.ShowClock);
topBar = TopBarItem.TryCreate(viewModel, panel.Open);

var clock = new ClockWindow(viewModel, settings, store.Save, panel.Open);
var lockMonitor = new ScreenLockMonitor(viewModel.ScreenLocked, viewModel.ScreenUnlocked);
lockMonitor.Start();

viewModel.PropertyChanged += (_, e) =>
{
    if (e.PropertyName == nameof(TimerViewModel.ShowClock)) clock.Visible = viewModel.ShowClock;
};
clock.Visible = viewModel.ShowClock;

GLib.Timeout.Add(250, () =>
{
    if (viewModel.IsRunning) viewModel.Refresh();
    return true;
});

app.Activated += (_, _) => panel.Open();
panel.Open();

Gtk.Application.Run();
