namespace LogClock.Linux;

internal static class Styles
{
    public static void Load()
    {
        using var stream = typeof(Styles).Assembly.GetManifestResourceStream("style.css")!;
        using var reader = new StreamReader(stream);

        var provider = new Gtk.CssProvider();
        provider.LoadFromData(reader.ReadToEnd());
        Gtk.StyleContext.AddProviderForScreen(
            Gdk.Screen.Default, provider, Gtk.StyleProviderPriority.Application);
    }

    public static T WithClass<T>(this T widget, string name) where T : Gtk.Widget
    {
        widget.StyleContext.AddClass(name);
        return widget;
    }
}
