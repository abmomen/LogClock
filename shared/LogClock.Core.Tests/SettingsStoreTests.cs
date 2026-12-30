namespace LogClock.Core.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
    private string FilePath => Path.Combine(_folder, "nested", "settings.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void MissingFileGivesDefaults()
    {
        var settings = new SettingsStore(FilePath).Load();

        Assert.False(settings.ResetOnCopy);
        Assert.False(settings.PauseOnLock);
        Assert.True(settings.ShowClock);
        Assert.Null(settings.ClockX);
    }

    [Fact]
    public void PlatformDefaultsApplyOnlyWithoutAFile()
    {
        var store = new SettingsStore(FilePath, () => new AppSettings { ShowClock = false });
        Assert.False(store.Load().ShowClock);

        store.Save(new AppSettings { ShowClock = true });
        Assert.True(store.Load().ShowClock);
    }

    [Fact]
    public void SavedSettingsComeBack()
    {
        var store = new SettingsStore(FilePath);
        store.Save(new AppSettings
        {
            ResetOnCopy = true, PauseOnLock = true, ShowClock = false, UseCopyFormat = true, CopyFormat = "#time {time}",
            ClockX = -40, ClockY = 12,
        });

        var settings = store.Load();

        Assert.True(settings.ResetOnCopy);
        Assert.True(settings.PauseOnLock);
        Assert.False(settings.ShowClock);
        Assert.True(settings.UseCopyFormat);
        Assert.Equal("#time {time}", settings.CopyFormat);
        Assert.Equal(-40, settings.ClockX);
        Assert.Equal(12, settings.ClockY);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{ \"ResetOnCopy\": tr")]
    public void DamagedFileGivesDefaults(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, content);

        Assert.True(new SettingsStore(FilePath).Load().ShowClock);
    }

    [Fact]
    public void SaveFailureIsNotFatal()
    {
        Directory.CreateDirectory(FilePath); // a folder where the file should go
        new SettingsStore(FilePath).Save(new AppSettings());
    }
}
