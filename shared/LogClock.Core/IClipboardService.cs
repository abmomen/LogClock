namespace LogClock.Core;

public interface IClipboardService
{
    /// <summary>Returns false if the text did not reach the clipboard.</summary>
    bool TryCopy(string text);
}
