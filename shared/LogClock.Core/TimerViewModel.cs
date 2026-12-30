using System.ComponentModel;

namespace LogClock.Core;

public sealed class TimerViewModel(
    TimerService timer,
    IClipboardService clipboard,
    AppSettings settings,
    Action<AppSettings> save) : INotifyPropertyChanged
{
    private bool _resumeOnUnlock;

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsRunning => timer.State == TimerState.Running;

    public bool CanCopy => timer.Elapsed > TimeSpan.Zero;

    /// <summary>For the floating clock: "42:10".</summary>
    public string ClockTime => TimeFormatter.Clock(timer.Elapsed);

    /// <summary>For the panel: "00:42:10".</summary>
    public string PanelTime => TimeFormatter.FullClock(timer.Elapsed);

    /// <summary>What gets copied: "42.17m", or for example "#time 42.17m #comment".</summary>
    public string CopyText
    {
        get
        {
            var time = TimeFormatter.Jira(timer.Elapsed);
            return UseCopyFormat ? Core.CopyFormat.Apply(settings.CopyFormat, time) : time;
        }
    }

    public string StatusText => timer.State switch
    {
        TimerState.Running => "Running",
        TimerState.Paused => "Paused",
        _ => "Ready",
    };

    public bool ResetOnCopy
    {
        get => settings.ResetOnCopy;
        set => Change(settings.ResetOnCopy, value, v => settings.ResetOnCopy = v, nameof(ResetOnCopy));
    }

    public bool UseCopyFormat
    {
        get => settings.UseCopyFormat;
        set
        {
            Change(settings.UseCopyFormat, value, v => settings.UseCopyFormat = v, nameof(UseCopyFormat));
            Notify(nameof(CopyText));
        }
    }

    public string CopyFormat
    {
        get => settings.CopyFormat ?? "";
        set
        {
            if (CopyFormat == value) return;

            settings.CopyFormat = value;
            save(settings);
            Notify(nameof(CopyFormat));
            Notify(nameof(CopyText));
        }
    }

    public bool PauseOnLock
    {
        get => settings.PauseOnLock;
        set => Change(settings.PauseOnLock, value, v => settings.PauseOnLock = v, nameof(PauseOnLock));
    }

    public bool ShowClock
    {
        get => settings.ShowClock;
        set => Change(settings.ShowClock, value, v => settings.ShowClock = v, nameof(ShowClock));
    }

    public void Toggle()
    {
        timer.Toggle();
        NotifyTimer();
    }

    public void Reset()
    {
        timer.Reset();
        NotifyTimer();
    }

    public void Refresh()
    {
        timer.Refresh();
        NotifyTimer();
    }

    /// <summary>Returns false, leaving the timer alone, if nothing was copied.</summary>
    public bool CopyTime()
    {
        timer.Refresh();

        if (!CanCopy || !clipboard.TryCopy(CopyText)) return false;

        if (ResetOnCopy)
        {
            timer.Reset();
            timer.Start();
        }

        NotifyTimer();
        return true;
    }

    public void ScreenLocked()
    {
        // A repeated lock event finds the timer already paused; keep the
        // earlier decision to resume.
        if (!PauseOnLock || !IsRunning) return;

        _resumeOnUnlock = true;
        timer.Pause();
        NotifyTimer();
    }

    public void ScreenUnlocked()
    {
        if (!_resumeOnUnlock) return;

        _resumeOnUnlock = false;
        timer.Start();
        NotifyTimer();
    }

    private void Change(bool current, bool value, Action<bool> set, string name)
    {
        if (current == value) return;

        set(value);
        save(settings);
        Notify(name);
    }

    private void NotifyTimer()
    {
        Notify(nameof(IsRunning));
        Notify(nameof(CanCopy));
        Notify(nameof(ClockTime));
        Notify(nameof(PanelTime));
        Notify(nameof(CopyText));
        Notify(nameof(StatusText));
    }

    private void Notify(string name) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
