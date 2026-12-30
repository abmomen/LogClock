namespace LogClock.Core.Tests;

public class TimerServiceTests
{
    private readonly FakeTime _time = new();
    private readonly TimerService _timer;

    public TimerServiceTests() => _timer = new TimerService(_time);

    [Fact]
    public void AccumulatesOnlyWhileRunning()
    {
        _timer.Start();
        _time.Advance(10);
        _timer.Pause();
        _time.Advance(100);
        _timer.Start();
        _time.Advance(5);
        _timer.Refresh();

        Assert.Equal(TimeSpan.FromSeconds(15), _timer.Elapsed);
        Assert.Equal(TimerState.Running, _timer.State);
    }

    [Fact]
    public void StartingTwiceKeepsTheTime()
    {
        _timer.Start();
        _time.Advance(10);
        _timer.Start();
        _time.Advance(10);
        _timer.Refresh();

        Assert.Equal(TimeSpan.FromSeconds(20), _timer.Elapsed);
    }

    [Fact]
    public void ResetStopsAtZero()
    {
        _timer.Start();
        _time.Advance(10);
        _timer.Reset();
        _time.Advance(10);
        _timer.Refresh();

        Assert.Equal(TimeSpan.Zero, _timer.Elapsed);
        Assert.Equal(TimerState.Stopped, _timer.State);
    }

    [Fact]
    public void ToggleSwitchesBetweenRunningAndPaused()
    {
        _timer.Toggle();
        Assert.Equal(TimerState.Running, _timer.State);
        _timer.Toggle();
        Assert.Equal(TimerState.Paused, _timer.State);
        _timer.Toggle();
        Assert.Equal(TimerState.Running, _timer.State);
    }
}

internal sealed class FakeTime : TimeProvider
{
    private DateTimeOffset _now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(double seconds) => _now = _now.AddSeconds(seconds);
}
