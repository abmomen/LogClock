namespace LogClock.Core.Tests;

public class TimerViewModelTests
{
    private readonly FakeTime _time = new();
    private readonly FakeClipboard _clipboard = new();
    private readonly AppSettings _settings = new();
    private int _saves;

    private TimerViewModel Create() =>
        new(new TimerService(_time), _clipboard, _settings, _ => _saves++);

    private TimerViewModel CreateRunningFor(double seconds)
    {
        var model = Create();
        model.Toggle();
        _time.Advance(seconds);
        model.Refresh();
        return model;
    }

    [Fact]
    public void CopyKeepsTheTimeByDefault()
    {
        var model = CreateRunningFor(5400);

        Assert.True(model.CopyTime());
        Assert.Equal("1h 30m", _clipboard.Text);
        Assert.Equal("1h 30m", model.CopyText);
        Assert.Equal("01:30:00", model.PanelTime);
        Assert.True(model.IsRunning);
    }

    [Fact]
    public void CopyUsesTheFormatAndPreviewsIt()
    {
        var model = CreateRunningFor(4 * 3600);
        model.UseCopyFormat = true;
        var changed = new List<string?>();
        model.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        model.CopyFormat = "#time {time} #comment";
        model.CopyTime();

        Assert.Contains(nameof(TimerViewModel.CopyText), changed);
        Assert.Equal(2, _saves);
        Assert.Equal("#time 4h #comment", model.CopyText);
        Assert.Equal("#time 4h #comment", _clipboard.Text);
    }

    [Fact]
    public void SwitchingTheFormatOffCopiesJustTheTimeAndKeepsTheText()
    {
        var model = CreateRunningFor(4 * 3600);
        model.UseCopyFormat = true;
        model.CopyFormat = "#time {time} #comment";

        model.UseCopyFormat = false;
        model.CopyTime();
        Assert.Equal("4h", _clipboard.Text);

        model.UseCopyFormat = true;
        Assert.Equal("#time 4h #comment", model.CopyText);
    }

    [Fact]
    public void CopyUsesTheTimeAtTheMomentOfCopying()
    {
        var model = CreateRunningFor(60);
        _time.Advance(60);

        model.CopyTime();

        Assert.Equal("2m", _clipboard.Text);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RestartOnCopyStartsAgainFromZero(bool pausedFirst)
    {
        var model = CreateRunningFor(60);
        model.ResetOnCopy = true;
        if (pausedFirst) model.Toggle();

        Assert.True(model.CopyTime());
        Assert.Equal("00:00", model.ClockTime);
        Assert.True(model.IsRunning);
    }

    [Fact]
    public void FailedCopyDoesNotLoseTheTime()
    {
        var model = CreateRunningFor(60);
        model.ResetOnCopy = true;
        _clipboard.Fails = true;

        Assert.False(model.CopyTime());
        Assert.Equal("01:00", model.ClockTime);
    }

    [Fact]
    public void ResetGoesBackToReady()
    {
        var model = CreateRunningFor(60);
        Assert.Equal("Running", model.StatusText);
        model.Toggle();
        Assert.Equal("Paused", model.StatusText);

        model.Reset();

        Assert.Equal("Ready", model.StatusText);
        Assert.Equal("00:00:00", model.PanelTime);
        Assert.False(model.CanCopy);
    }

    [Fact]
    public void NothingToCopyAtZero()
    {
        var model = Create();

        Assert.False(model.CanCopy);
        Assert.False(model.CopyTime());
        Assert.Null(_clipboard.Text);
    }

    [Fact]
    public void LockIsIgnoredWhenTheSettingIsOff()
    {
        var model = CreateRunningFor(1);
        model.ScreenLocked();
        Assert.True(model.IsRunning);
    }

    [Fact]
    public void LockPausesAndUnlockResumesEvenIfLockIsReportedTwice()
    {
        var model = CreateRunningFor(60);
        model.PauseOnLock = true;

        model.ScreenLocked();
        model.ScreenLocked();
        Assert.False(model.IsRunning);
        _time.Advance(1000);
        model.ScreenUnlocked();
        model.Refresh();

        Assert.True(model.IsRunning);
        Assert.Equal("01:00", model.ClockTime);
    }

    [Fact]
    public void UnlockDoesNotStartATimerTheUserPaused()
    {
        var model = CreateRunningFor(60);
        model.PauseOnLock = true;
        model.Toggle();

        model.ScreenLocked();
        model.ScreenUnlocked();

        Assert.False(model.IsRunning);
    }

    [Fact]
    public void ChangingASwitchSavesOnce()
    {
        var model = Create();
        model.ShowClock = false;
        model.ShowClock = false;

        Assert.False(_settings.ShowClock);
        Assert.Equal(1, _saves);
    }

    [Fact]
    public void AnnouncesChangesTheWindowsDisplay()
    {
        var model = Create();
        var changed = new List<string?>();
        model.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        model.Toggle();

        Assert.Contains(nameof(TimerViewModel.IsRunning), changed);
        Assert.Contains(nameof(TimerViewModel.ClockTime), changed);
        Assert.Contains(nameof(TimerViewModel.PanelTime), changed);
        Assert.Contains(nameof(TimerViewModel.CopyText), changed);
        Assert.Contains(nameof(TimerViewModel.StatusText), changed);
        Assert.Contains(nameof(TimerViewModel.CanCopy), changed);
    }

    private sealed class FakeClipboard : IClipboardService
    {
        public string? Text { get; private set; }
        public bool Fails { get; set; }

        public bool TryCopy(string text)
        {
            if (Fails) return false;
            Text = text;
            return true;
        }
    }
}
