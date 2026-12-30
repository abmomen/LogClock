using System.Text.Json;

namespace LogClock.Core;

/// <summary>
/// Keeps settings in a JSON file. Problems with the file never stop the app:
/// unreadable settings become defaults, and a failed save is skipped.
/// </summary>
/// <param name="defaults">Used when there is no readable file; null for the standard ones.</param>
public sealed class SettingsStore(string path, Func<AppSettings>? defaults = null)
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public AppSettings Load()
    {
        try
        {
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path)) ?? Defaults();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return Defaults();
        }
    }

    public void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(settings, Options));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }

    private AppSettings Defaults() => defaults?.Invoke() ?? new AppSettings();
}
