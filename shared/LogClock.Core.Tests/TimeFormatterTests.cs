using System.Globalization;

namespace LogClock.Core.Tests;

public class TimeFormatterTests
{
    [Theory]
    [InlineData(-5, "00:00")]
    [InlineData(0, "00:00")]
    [InlineData(59.9, "00:59")]
    [InlineData(2530, "42:10")]
    [InlineData(3600, "01:00:00")]
    [InlineData(360000, "100:00:00")]
    public void Clock(double seconds, string expected) =>
        Assert.Equal(expected, TimeFormatter.Clock(TimeSpan.FromSeconds(seconds)));

    [Theory]
    [InlineData(-5, "00:00:00")]
    [InlineData(2530, "00:42:10")]
    [InlineData(360000, "100:00:00")]
    public void FullClock(double seconds, string expected) =>
        Assert.Equal(expected, TimeFormatter.FullClock(TimeSpan.FromSeconds(seconds)));

    [Theory]
    [InlineData(-5, "0m")]
    [InlineData(0.5, "0m")]
    [InlineData(1, "0.02m")]
    [InlineData(6, "0.1m")]
    [InlineData(30, "0.5m")]
    [InlineData(600, "10m")]
    [InlineData(2530, "42.17m")]
    [InlineData(3599, "59.98m")]
    [InlineData(3600, "1h")]
    [InlineData(5400, "1h 30m")]
    [InlineData(5430, "1h 30.5m")]
    [InlineData(360000, "100h")]
    public void Jira(double seconds, string expected) =>
        Assert.Equal(expected, TimeFormatter.Jira(TimeSpan.FromSeconds(seconds)));

    [Fact]
    public void JiraIgnoresDecimalCommaLanguages()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        try
        {
            Assert.Equal("1h 30.5m", TimeFormatter.Jira(TimeSpan.FromSeconds(5430)));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
