namespace LogClock.Core.Tests;

public class CopyFormatTests
{
    [Theory]
    [InlineData("", "4h")]
    [InlineData("   ", "4h")]
    [InlineData(null, "4h")]
    [InlineData("{time}", "4h")]
    [InlineData("#time {time} #comment", "#time 4h #comment")]
    [InlineData("#time {time} #comment ", "#time 4h #comment ")] // ready to type the comment
    [InlineData("({Time})", "(4h)")]
    [InlineData("#time", "#time 4h")] // never leaves the time out
    [InlineData("#time ", "#time 4h")]
    public void Apply(string? format, string expected) =>
        Assert.Equal(expected, CopyFormat.Apply(format, "4h"));
}
