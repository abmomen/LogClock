namespace LogClock.Core;

/// <summary>
/// Puts the user's own text around the copied time. Same rules as
/// CopyFormat.swift in the Mac app.
/// </summary>
public static class CopyFormat
{
    public const string Placeholder = "{time}";

    public static string Apply(string? format, string time)
    {
        if (string.IsNullOrWhiteSpace(format)) return time;

        return format.Contains(Placeholder, StringComparison.OrdinalIgnoreCase)
            ? format.Replace(Placeholder, time, StringComparison.OrdinalIgnoreCase)
            : $"{format.TrimEnd()} {time}";
    }
}
