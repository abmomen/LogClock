namespace LogClock.Linux;

/// <summary>
/// Follows the login session's "LockedHint", which GNOME and KDE keep up to
/// date. Without it (no systemd) the timer simply never pauses by itself.
/// </summary>
internal sealed class ScreenLockMonitor(Action onLock, Action onUnlock)
{
    private const string Login = "org.freedesktop.login1";
    private const string Session = "org.freedesktop.login1.Session";
    private const string Properties = "org.freedesktop.DBus.Properties";

    private nint _bus;
    private bool _isLocked;
    private Native.SignalCallback? _callback; // kept so it is not garbage collected

    public void Start()
    {
        if (!OperatingSystem.IsLinux()) return;

        _bus = Native.g_bus_get_sync(Native.SystemBus, 0, 0);
        if (_bus == 0) return;

        _isLocked = ReadLockedHint() ?? false;
        _callback = (_, _, _, _, _, _, _) => Update();
        // Signals name the session by its own path, so listen to all of them
        // and then ask about ours.
        Native.g_dbus_connection_signal_subscribe(
            _bus, Login, Properties, "PropertiesChanged", null, Session, 0, _callback, 0, 0);
    }

    private void Update()
    {
        if (ReadLockedHint() is not bool isLocked || isLocked == _isLocked) return;

        _isLocked = isLocked;
        if (isLocked) onLock();
        else onUnlock();
    }

    private bool? ReadLockedHint()
    {
        var arguments = Native.g_variant_new_tuple(
            [Native.g_variant_new_string(Session), Native.g_variant_new_string("LockedHint")], 2);
        var reply = Native.g_dbus_connection_call_sync(
            _bus, Login, "/org/freedesktop/login1/session/auto", Properties, "Get", arguments, 0, 0, 1000, 0, 0);
        if (reply == 0) return null;

        var boxed = Native.g_variant_get_child_value(reply, 0);
        var value = Native.g_variant_get_variant(boxed);
        var isLocked = Native.g_variant_get_boolean(value) != 0;

        Native.g_variant_unref(value);
        Native.g_variant_unref(boxed);
        Native.g_variant_unref(reply);
        return isLocked;
    }
}
