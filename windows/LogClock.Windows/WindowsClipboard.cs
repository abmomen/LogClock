using System.Runtime.InteropServices;
using LogClock.Core;
using Forms = System.Windows.Forms;

namespace LogClock.Windows;

public sealed class WindowsClipboard : IClipboardService
{
    public bool TryCopy(string text)
    {
        try
        {
            // Another program can hold the clipboard for a moment, so retry.
            // "copy: true" keeps the text available after LogClock quits.
            Forms.Clipboard.SetDataObject(text, copy: true, retryTimes: 5, retryDelay: 50);
            return true;
        }
        catch (ExternalException)
        {
            return false;
        }
    }
}
