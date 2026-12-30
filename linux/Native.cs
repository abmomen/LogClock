using System.Runtime.InteropServices;

namespace LogClock.Linux;

/// <summary>C functions that GtkSharp does not cover.</summary>
internal static class Native
{
    private const string Gdk = "libgdk-3.so.0";
    private const string Gio = "libgio-2.0.so.0";
    private const string GLibrary = "libglib-2.0.so.0";
    private const string GObject = "libgobject-2.0.so.0";
    private const string Indicator = "libayatana-appindicator3.so.1";

    /// <summary>
    /// Wayland does not let an app keep a window on top or choose where it goes,
    /// so run through XWayland when it is there. Must come before GTK starts.
    /// </summary>
    public static void PreferX11()
    {
        if (OperatingSystem.IsLinux()) gdk_set_allowed_backends("x11,*");
    }

    [DllImport(Gdk)]
    private static extern void gdk_set_allowed_backends(string backends);

    // MARK: D-Bus

    public const int SystemBus = 1;

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    public delegate void SignalCallback(
        nint connection, nint sender, nint path, nint iface, nint signal, nint parameters, nint userData);

    [DllImport(Gio)]
    public static extern nint g_bus_get_sync(int busType, nint cancellable, nint error);

    [DllImport(Gio)]
    public static extern uint g_dbus_connection_signal_subscribe(
        nint connection, string sender, string iface, string member, string? path, string? arg0,
        int flags, SignalCallback callback, nint userData, nint freeUserData);

    [DllImport(Gio)]
    public static extern nint g_dbus_connection_call_sync(
        nint connection, string busName, string path, string iface, string method, nint parameters,
        nint replyType, int flags, int timeoutMs, nint cancellable, nint error);

    [DllImport(GLibrary)]
    public static extern nint g_variant_new_string(string value);

    [DllImport(GLibrary)]
    public static extern nint g_variant_new_tuple(nint[] children, nuint count);

    [DllImport(GLibrary)]
    public static extern nint g_variant_get_child_value(nint value, nuint index);

    [DllImport(GLibrary)]
    public static extern nint g_variant_get_variant(nint value);

    [DllImport(GLibrary)]
    public static extern int g_variant_get_boolean(nint value);

    [DllImport(GLibrary)]
    public static extern void g_variant_unref(nint value);

    // MARK: Top bar item

    [DllImport(Indicator)]
    public static extern nint app_indicator_new(string id, string iconName, int category);

    [DllImport(Indicator)]
    public static extern void app_indicator_set_icon_theme_path(nint indicator, string path);

    [DllImport(Indicator)]
    public static extern void app_indicator_set_status(nint indicator, int status);

    [DllImport(Indicator)]
    public static extern void app_indicator_set_title(nint indicator, string title);

    [DllImport(Indicator)]
    public static extern void app_indicator_set_label(nint indicator, string label, string widestLabel);

    [DllImport(Indicator)]
    public static extern void app_indicator_set_menu(nint indicator, nint menu);

    [DllImport(GObject)]
    public static extern void g_object_get_property(nint instance, string name, ref GLib.Value value);
}
