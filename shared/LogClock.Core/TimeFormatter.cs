using System.Globalization;

namespace LogClock.Core;

/// <summary>Must give the same text as TimeFormatter.swift in the Mac app.</summary>
public static class TimeFormatter
{
    public static string Clock(TimeSpan elapsed)
    {
        var (hours, minutes, seconds) = Split(elapsed);

        return hours > 0
            ? $"{hours:00}:{minutes:00}:{seconds:00}"
            : $"{minutes:00}:{seconds:00}";
    }

    /// <summary>Always includes hours, so the digits keep their places.</summary>
    public static string FullClock(TimeSpan elapsed)
    {
        var (hours, minutes, seconds) = Split(elapsed);
        return $"{hours:00}:{minutes:00}:{seconds:00}";
    }

    public static string Jira(TimeSpan elapsed)
    {
        var (hours, minutes, seconds) = Split(elapsed);
        var parts = new List<string>();

        if (hours > 0)
        {
            parts.Add($"{hours}h");
        }

        if (minutes > 0 || seconds > 0)
        {
            // Always a decimal point, whatever language Windows uses.
            var total = minutes + seconds / 60.0;
            parts.Add(total.ToString("0.##", CultureInfo.InvariantCulture) + "m");
        }

        return parts.Count == 0 ? "0m" : string.Join(" ", parts);
    }

    private static (long Hours, long Minutes, long Seconds) Split(TimeSpan elapsed)
    {
        var total = Math.Max(0, (long)elapsed.TotalSeconds);
        return (total / 3600, total % 3600 / 60, total % 60);
    }
}
