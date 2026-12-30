namespace LogClock.Core;

/// <summary>
/// The stopwatch. Like the Mac app it measures against the system clock, so
/// time spent asleep counts unless the timer was paused.
/// </summary>
public sealed class TimerService(TimeProvider time)
{
    private DateTimeOffset _startedAt;
    private TimeSpan _accumulated;

    public TimeSpan Elapsed { get; private set; }

    public TimerState State { get; private set; } = TimerState.Stopped;

    public void Start()
    {
        if (State == TimerState.Running) return;

        _startedAt = time.GetUtcNow();
        State = TimerState.Running;
    }

    public void Pause()
    {
        if (State != TimerState.Running) return;

        Refresh();
        _accumulated = Elapsed;
        State = TimerState.Paused;
    }

    public void Reset()
    {
        _accumulated = TimeSpan.Zero;
        Elapsed = TimeSpan.Zero;
        State = TimerState.Stopped;
    }

    public void Toggle()
    {
        if (State == TimerState.Running) Pause();
        else Start();
    }

    /// <summary>Brings <see cref="Elapsed"/> up to date.</summary>
    public void Refresh()
    {
        if (State != TimerState.Running) return;

        Elapsed = _accumulated + (time.GetUtcNow() - _startedAt);
    }
}
