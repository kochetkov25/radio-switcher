using System;
using System.IO;
using System.Text.Json;

namespace RadioSwitcher;

internal static class SettingsStore
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "RadioSwitcher",
        "settings.json");

    internal static ThemeMode LoadTheme()
    {
        try
        {
            if (!File.Exists(SettingsPath))
            {
                return ThemeMode.System;
            }

            var settings = JsonSerializer.Deserialize<StoredSettings>(File.ReadAllText(SettingsPath));
            return settings is not null && Enum.IsDefined(typeof(ThemeMode), settings.Theme)
                ? settings.Theme
                : ThemeMode.System;
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or JsonException
            or NotSupportedException)
        {
            return ThemeMode.System;
        }
    }

    internal static void SaveTheme(ThemeMode theme)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            var json = JsonSerializer.Serialize(
                new StoredSettings { Theme = theme },
                new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(SettingsPath, json);
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or NotSupportedException)
        {
        }
    }

    private sealed class StoredSettings
    {
        public ThemeMode Theme { get; set; }
    }
}
