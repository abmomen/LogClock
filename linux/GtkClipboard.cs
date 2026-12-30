using LogClock.Core;

namespace LogClock.Linux;

internal sealed class GtkClipboard : IClipboardService
{
    public bool TryCopy(string text)
    {
        var clipboard = Gtk.Clipboard.Get(Gdk.Selection.Clipboard);
        clipboard.Text = text;
        clipboard.Store(); // asks the desktop to keep it after LogClock quits
        return true;
    }
}
