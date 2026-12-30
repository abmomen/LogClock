namespace LogClock.Core;

public readonly record struct PixelRect(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;

    public int Bottom => Y + Height;
}

public static class ClockPlacement
{
    private const int Margin = 16;

    /// <summary>
    /// Where to put the clock so that it is fully visible. A saved place on a
    /// screen that is gone falls back to the bottom right of the primary
    /// screen, which must be the first of <paramref name="workAreas"/>.
    /// </summary>
    public static (int X, int Y) Resolve(
        int? x, int? y, int width, int height, IReadOnlyList<PixelRect> workAreas)
    {
        if (x is int savedX && y is int savedY)
        {
            foreach (var area in workAreas)
            {
                if (savedX < area.Right && savedX + width > area.X
                    && savedY < area.Bottom && savedY + height > area.Y)
                {
                    return FitInside(savedX, savedY, width, height, area);
                }
            }
        }

        var primary = workAreas[0];
        return (primary.Right - width - Margin, primary.Bottom - height - Margin);
    }

    public static (int X, int Y) FitInside(int x, int y, int width, int height, PixelRect area) =>
        (Math.Max(area.X, Math.Min(x, area.Right - width)),
         Math.Max(area.Y, Math.Min(y, area.Bottom - height)));
}
