namespace LogClock.Core.Tests;

public class SevenSegmentTests
{
    [Theory]
    [InlineData("0", 6)]
    [InlineData("1", 2)]
    [InlineData("2", 5)]
    [InlineData("3", 5)]
    [InlineData("4", 4)]
    [InlineData("5", 5)]
    [InlineData("6", 6)]
    [InlineData("7", 3)]
    [InlineData("8", 7)]
    [InlineData("9", 6)]
    [InlineData(":", 2)]
    public void LightsTheRightNumberOfSegments(string text, int lit) =>
        Assert.Equal(lit, SevenSegment.Shapes(text).Count(s => s.IsLit));

    [Theory]
    [InlineData("00:42:10")]
    [InlineData("100:00:00")]
    public void StaysInsideItsSize(string text)
    {
        var points = SevenSegment.Shapes(text).SelectMany(s => s.Points).ToList();

        Assert.InRange(points.Min(p => p.X), 0, 0.001);
        Assert.InRange(points.Max(p => p.X), SevenSegment.WidthOf(text) - 0.001, SevenSegment.WidthOf(text));
        Assert.True(points.All(p => p.Y >= 0 && p.Y <= SevenSegment.Height));
    }
}
