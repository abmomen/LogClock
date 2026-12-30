using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using LogClock.Core;
using Forms = System.Windows.Forms;

namespace LogClock.Windows;

/// <summary>
/// Window placement in real screen pixels. WPF's own Left and Top are scaled
/// per screen, which goes wrong when screens use different scaling.
/// </summary>
internal static class Native
{
    private const int GwlExStyle = -20;
    private const int WsExToolWindow = 0x00000080;
    private const int WsExNoActivate = 0x08000000;
    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;
    private const int AnyProcess = -1;

    /// <summary>Primary screen first.</summary>
    public static IReadOnlyList<PixelRect> WorkAreas() =>
        [.. Forms.Screen.AllScreens.OrderByDescending(s => s.Primary).Select(s => ToRect(s.WorkingArea))];

    public static PixelRect WorkAreaAt(int x, int y) =>
        ToRect(Forms.Screen.FromPoint(new System.Drawing.Point(x, y)).WorkingArea);

    public static (int X, int Y) CursorPosition()
    {
        var point = Forms.Cursor.Position;
        return (point.X, point.Y);
    }

    public static PixelRect BoundsOf(Window window)
    {
        GetWindowRect(HandleOf(window), out var r);
        return new PixelRect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
    }

    public static void MoveTo(Window window, int x, int y) =>
        SetWindowPos(HandleOf(window), 0, x, y, 0, 0, SwpNoSize | SwpNoZOrder | SwpNoActivate);

    /// <summary>Clicks do not take focus from the user's work, and Alt+Tab skips the window.</summary>
    public static void MakeUnobtrusive(Window window)
    {
        var handle = HandleOf(window);
        SetWindowLong(handle, GwlExStyle,
            GetWindowLong(handle, GwlExStyle) | WsExToolWindow | WsExNoActivate);
    }

    public static void LetOtherProcessTakeFocus() => AllowSetForegroundWindow(AnyProcess);

    private static nint HandleOf(Window window) => new WindowInteropHelper(window).EnsureHandle();

    private static PixelRect ToRect(System.Drawing.Rectangle r) => new(r.X, r.Y, r.Width, r.Height);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left, Top, Right, Bottom;
    }

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(nint window, out NativeRect rect);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(
        nint window, nint insertAfter, int x, int y, int width, int height, uint flags);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(nint window, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(nint window, int index, int value);

    [DllImport("user32.dll")]
    private static extern bool AllowSetForegroundWindow(int processId);
}
