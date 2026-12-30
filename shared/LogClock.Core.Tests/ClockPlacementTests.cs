namespace LogClock.Core.Tests;

public class ClockPlacementTests
{
    private static readonly PixelRect Primary = new(0, 0, 1920, 1040);
    private static readonly PixelRect Left = new(-1280, 0, 1280, 1024);

    private static (int X, int Y) Resolve(int? x, int? y, params PixelRect[] areas) =>
        ClockPlacement.Resolve(x, y, 100, 40, areas);

    [Fact]
    public void FirstRunGoesToTheBottomRightOfThePrimaryScreen() =>
        Assert.Equal((1804, 984), Resolve(null, null, Primary, Left));

    [Fact]
    public void SavedPlaceIsKeptIncludingOnALeftHandScreen() =>
        Assert.Equal((-600, 300), Resolve(-600, 300, Primary, Left));

    [Fact]
    public void UnpluggedScreenFallsBackToThePrimary() =>
        Assert.Equal((1804, 984), Resolve(-600, 300, Primary));

    [Fact]
    public void PartlyHiddenClockIsPulledBackIntoView() =>
        Assert.Equal((1820, 1000), Resolve(1900, 1030, Primary));
}
