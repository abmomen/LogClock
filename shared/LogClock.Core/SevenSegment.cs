namespace LogClock.Core;

/// <summary>One filled shape of an LCD readout.</summary>
public sealed record LcdShape(bool IsLit, IReadOnlyList<(double X, double Y)> Points);

/// <summary>
/// The shapes that make up LCD digits and colons, including unlit segments.
/// Same geometry as SevenSegmentText.swift in the Mac app.
/// </summary>
public static class SevenSegment
{
    public const double Height = 18;

    private const double Gap = 2.4;

    // Lit segments of 0-9, by the names used in Bars.
    private static readonly string[] Digits =
        ["abcdef", "bc", "abdeg", "abcdg", "bcfg", "acdfg", "acdefg", "abc", "abcdefg", "abcdfg"];

    // Center lines of the segments in a 10 x 18 digit; each is 8 long.
    private static readonly (char Name, double X, double Y, bool IsHorizontal)[] Bars =
    [
        ('a', 1, 1, true),
        ('b', 9, 1, false),
        ('c', 9, 9, false),
        ('d', 1, 17, true),
        ('e', 1, 9, false),
        ('f', 1, 1, false),
        ('g', 1, 9, true),
    ];

    public static double WidthOf(string text) => Math.Max(1, text.Sum(c => CharacterWidth(c) + Gap) - Gap);

    public static IEnumerable<LcdShape> Shapes(string text)
    {
        double left = 0;

        foreach (var c in text)
        {
            if (c == ':')
            {
                yield return Dot(left, 5);
                yield return Dot(left, 11);
            }
            else
            {
                var lit = char.IsAsciiDigit(c) ? Digits[c - '0'] : "";
                foreach (var bar in Bars)
                {
                    yield return new LcdShape(lit.Contains(bar.Name), Bar(left + bar.X, bar.Y, bar.IsHorizontal));
                }
            }

            left += CharacterWidth(c) + Gap;
        }
    }

    private static double CharacterWidth(char c) => c == ':' ? 2 : 10;

    private static LcdShape Dot(double x, double y) =>
        new(true, [(x, y), (x + 2, y), (x + 2, y + 2), (x, y + 2)]);

    // A bar with pointed ends, slightly shorter than its center line.
    private static (double X, double Y)[] Bar(double x, double y, bool isHorizontal)
    {
        const double length = 8, inset = 0.25, half = 1;

        return
        [
            Point(inset, 0),
            Point(inset + half, -half),
            Point(length - inset - half, -half),
            Point(length - inset, 0),
            Point(length - inset - half, half),
            Point(inset + half, half),
        ];

        (double, double) Point(double along, double across) =>
            isHorizontal ? (x + along, y + across) : (x + across, y + along);
    }
}
