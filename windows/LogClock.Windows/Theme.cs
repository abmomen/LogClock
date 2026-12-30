using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace LogClock.Windows;

/// <summary>Panel colors, following the Windows light or dark app setting.</summary>
internal static class Theme
{
    private const string Key = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    public static void Apply(ResourceDictionary resources)
    {
        var dark = Registry.GetValue(Key, "AppsUseLightTheme", 1) is 0;

        Set("PanelBackground", dark ? "#FF2B2B2B" : "#FFF9F9F9");
        Set("PanelBorder", dark ? "#FF454545" : "#FFD0D0D0");
        Set("PanelText", dark ? "#FFFFFFFF" : "#FF1B1B1B");
        Set("PanelSecondaryText", dark ? "#FFC5C5C5" : "#FF5D5D5D");
        Set("PanelSwitchOff", dark ? "#FF8A8A8A" : "#FF868686");
        Set("PanelAccent", dark ? "#FF4CA0E8" : "#FF0067C0");

        var key = new LinearGradientBrush(
            dark ? Color.FromRgb(0x66, 0x66, 0x66) : Colors.White,
            dark ? Color.FromRgb(0x4F, 0x4F, 0x4F) : Color.FromRgb(0xE6, 0xE6, 0xE6),
            angle: 90);
        key.Freeze();
        resources["PanelKey"] = key;

        void Set(string name, string color)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
            brush.Freeze();
            resources[name] = brush;
        }
    }
}
