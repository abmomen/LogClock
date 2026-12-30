namespace LogClock.Core;

public sealed class AppSettings
{
    public bool ResetOnCopy { get; set; }

    /// <summary>Off copies just the time and keeps <see cref="CopyFormat"/> for later.</summary>
    public bool UseCopyFormat { get; set; }

    /// <summary>See <see cref="Core.CopyFormat"/>.</summary>
    public string? CopyFormat { get; set; }

    public bool PauseOnLock { get; set; }

    public bool ShowClock { get; set; } = true;

    /// <summary>Clock position in the units the platform places windows in; null until it has been moved.</summary>
    public int? ClockX { get; set; }

    public int? ClockY { get; set; }
}
