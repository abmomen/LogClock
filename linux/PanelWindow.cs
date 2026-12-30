using System.ComponentModel;
using LogClock.Core;

namespace LogClock.Linux;

internal sealed class PanelWindow : Gtk.Window
{
    private readonly TimerViewModel _viewModel;
    private readonly Func<bool> _canHide;
    private readonly LcdText _time = new(50);
    private readonly Gtk.Label _status = new() { Xalign = 0 };
    private readonly Gtk.Label _copyText = new() { Xalign = 0, Ellipsize = Pango.EllipsizeMode.End };
    private readonly Gtk.Entry _format = new() { PlaceholderText = "#time {time} #comment" };
    private readonly Gtk.Button _toggle;
    private readonly Gtk.Button _copy;
    private readonly Gtk.Button _reset;
    private string? _copyFeedback;
    private uint _copyFeedbackTimeout;
    private bool _hasBeenPlaced;

    public PanelWindow(TimerViewModel viewModel, Func<bool> canHide) : base(Gtk.WindowType.Toplevel)
    {
        _viewModel = viewModel;
        _canHide = canHide;

        Title = "LogClock";
        IconName = "io.github.abmomen.LogClock";
        Resizable = false;
        Titlebar = new Gtk.HeaderBar { Title = "LogClock", ShowCloseButton = true };

        _toggle = Key("media-playback-start-symbolic", "Start", "Start or pause (Space)", _viewModel.Toggle)
            .WithClass("primary");
        _copy = Key("edit-copy-symbolic", "Copy", "Copy the time (Ctrl+C)", Copy);
        _reset = Key("view-refresh-symbolic", "Reset", "Stop and go back to zero", _viewModel.Reset);

        var keys = new Gtk.Box(Gtk.Orientation.Horizontal, 8) { Homogeneous = true };
        foreach (var key in new[] { _toggle, _copy, _reset }) keys.PackStart(key, true, true, 0);

        var content = new Gtk.Box(Gtk.Orientation.Vertical, 14) { Margin = 14, WidthRequest = 270 };
        content.Add(TimerDisplay());
        content.Add(keys);
        content.Add(new Gtk.Separator(Gtk.Orientation.Horizontal));
        content.Add(Setting("Restart after copying", _viewModel.ResetOnCopy, v => _viewModel.ResetOnCopy = v));
        content.Add(Setting("Pause when locked", _viewModel.PauseOnLock, v => _viewModel.PauseOnLock = v));
        content.Add(Setting("Show floating clock", _viewModel.ShowClock, v => _viewModel.ShowClock = v));
        content.Add(FormatSetting());
        content.Add(new Gtk.Separator(Gtk.Orientation.Horizontal));
        content.Add(QuitButton());
        content.ShowAll();
        Add(content);
        Titlebar.ShowAll();

        _viewModel.PropertyChanged += OnViewModelChanged;
        Update();
    }

    public void Open()
    {
        if (!_hasBeenPlaced)
        {
            // Under the top bar item, at the right. Wayland ignores this and picks a place itself.
            var area = (Display.PrimaryMonitor ?? Display.GetMonitor(0)).Workarea;
            GetPreferredSize(out _, out var size);
            Move(area.Right - size.Width - 12, area.Top + 12);
            _hasBeenPlaced = true;
        }

        Present();
        _toggle.GrabFocus();
    }

    protected override bool OnDeleteEvent(Gdk.Event e)
    {
        if (_canHide()) Hide();
        else Iconify();
        return true;
    }

    protected override bool OnKeyPressEvent(Gdk.EventKey e)
    {
        // While typing the copy format, keys belong to the text.
        if (_format.HasFocus && e.Key != Gdk.Key.Escape) return base.OnKeyPressEvent(e);

        var control = (e.State & Gdk.ModifierType.ControlMask) != 0;

        switch (e.Key)
        {
            // Unless a switch or button reached with Tab should get it.
            case Gdk.Key.space when Focus is null || Focus == _toggle:
                _viewModel.Toggle();
                return true;

            case Gdk.Key.c or Gdk.Key.C when control:
                Copy();
                return true;

            case Gdk.Key.q or Gdk.Key.Q when control:
                Gtk.Application.Quit();
                return true;

            case Gdk.Key.Escape:
                Close();
                return true;

            default:
                return base.OnKeyPressEvent(e);
        }
    }

    private Gtk.Widget TimerDisplay()
    {
        var lines = new Gtk.Box(Gtk.Orientation.Vertical, 2);
        lines.Add(_status);
        lines.Add(_copyText);

        var glass = new Gtk.Box(Gtk.Orientation.Vertical, 10).WithClass("lcd-glass");
        glass.Add(_time);
        glass.Add(lines);

        var body = new Gtk.Box(Gtk.Orientation.Vertical, 0).WithClass("lcd-case");
        body.Add(glass);
        return body;
    }

    private static Gtk.Button Key(string icon, string label, string tooltip, Action action)
    {
        var button = new Gtk.Button
        {
            Image = Gtk.Image.NewFromIconName(icon, Gtk.IconSize.Button),
            ImagePosition = Gtk.PositionType.Top,
            AlwaysShowImage = true,
            Label = label,
            TooltipText = tooltip,
            FocusOnClick = false,
        };
        button.Clicked += (_, _) => action();
        return button.WithClass("key");
    }

    private static Gtk.Widget Setting(string text, bool isOn, Action<bool> set)
    {
        var toggle = new Gtk.Switch { Active = isOn, Valign = Gtk.Align.Center, FocusOnClick = false };
        toggle.AddNotification("active", (_, _) => set(toggle.Active));

        var row = new Gtk.Box(Gtk.Orientation.Horizontal, 8);
        row.PackStart(new Gtk.Label(text) { Xalign = 0, MnemonicWidget = toggle }, true, true, 0);
        row.PackEnd(toggle, false, false, 0);
        return row;
    }

    private Gtk.Widget FormatSetting()
    {
        var hint = new Gtk.Label("{time} becomes the time.")
        {
            Xalign = 0, Wrap = true, MaxWidthChars = 30,
        };
        hint.WithClass("dim-label");

        var editor = new Gtk.Box(Gtk.Orientation.Vertical, 6);
        editor.Add(_format);
        editor.Add(hint);
        editor.ShowAll();
        editor.NoShowAll = true;
        editor.Visible = _viewModel.UseCopyFormat;

        _format.Text = _viewModel.CopyFormat;
        _format.Changed += (_, _) => _viewModel.CopyFormat = _format.Text;
        _format.Activated += (_, _) => _toggle.GrabFocus();

        var setting = new Gtk.Box(Gtk.Orientation.Vertical, 8);
        setting.Add(Setting("Copy format", _viewModel.UseCopyFormat, isOn =>
        {
            _viewModel.UseCopyFormat = isOn;
            editor.Visible = isOn;
            if (isOn) _format.GrabFocus();
            else _toggle.GrabFocus();
        }));
        setting.Add(editor);
        return setting;
    }

    private static Gtk.Widget QuitButton()
    {
        var quit = new Gtk.Button("Quit LogClock")
        {
            Relief = Gtk.ReliefStyle.None,
            Halign = Gtk.Align.Center,
            TooltipText = "Quit LogClock (Ctrl+Q)",
            FocusOnClick = false,
        };
        quit.Clicked += (_, _) => Gtk.Application.Quit();
        return quit;
    }

    private void Copy()
    {
        _viewModel.Refresh();
        if (!_viewModel.CanCopy) return;

        var text = _viewModel.CopyText;
        _copyFeedback = _viewModel.CopyTime() ? $"Copied {text}" : "Clipboard busy, try again";
        Update();

        if (_copyFeedbackTimeout != 0) GLib.Source.Remove(_copyFeedbackTimeout);
        _copyFeedbackTimeout = GLib.Timeout.Add(1500, () =>
        {
            _copyFeedbackTimeout = 0;
            _copyFeedback = null;
            Update();
            return false;
        });
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        // StatusText is sent last for every timer change.
        if (e.PropertyName is nameof(TimerViewModel.StatusText) or nameof(TimerViewModel.CopyText)) Update();
    }

    private void Update()
    {
        _time.Text = _viewModel.PanelTime;
        _status.Text = _viewModel.StatusText;
        _copyText.Text = _copyFeedback ?? (_viewModel.CanCopy || _viewModel.UseCopyFormat ? $"Copies as {_viewModel.CopyText}" : "");
        _copy.Sensitive = _reset.Sensitive = _viewModel.CanCopy;

        var label = _viewModel.IsRunning ? "Pause" : "Start";
        if (_toggle.Label == label) return;
        _toggle.Label = label;
        ((Gtk.Image)_toggle.Image).IconName =
            _viewModel.IsRunning ? "media-playback-pause-symbolic" : "media-playback-start-symbolic";
    }
}
