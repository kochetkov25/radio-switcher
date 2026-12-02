using Microsoft.Win32;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace RadioSwitcher;

internal enum ThemeMode
{
    System,
    Light,
    Dark
}

internal static class ThemeResolver
{
    internal static bool UseLightTheme(ThemeMode mode)
    {
        return mode switch
        {
            ThemeMode.Light => true,
            ThemeMode.Dark => false,
            _ => IsSystemLightTheme()
        };
    }

    private static bool IsSystemLightTheme()
    {
        try
        {
            const string key = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
            return Registry.GetValue(key, "AppsUseLightTheme", 0) is int value && value != 0;
        }
        catch
        {
            return false;
        }
    }
}

internal sealed class ThemePalette
{
    private ThemePalette(bool light)
    {
        Sector = CreateGradient(
            light ? 0xE6FFFFFF : 0xE62B2E34,
            light ? 0xE6F0F1F4 : 0xE61E2126);
        SelectedSector = CreateGradient(
            light ? 0xF24C98FF : 0xF23282ED,
            light ? 0xF22176E4 : 0xF21159BA);
        SectorStroke = CreateBrush(light ? 0xB0CBD0D6 : 0x805E6670);
        SelectedSectorStroke = CreateBrush(0xFF8CBFFF);
        Center = CreateGradient(
            light ? 0xF0FFFFFF : 0xF017191E,
            light ? 0xF0FAFAFA : 0xF0111317);
        CenterStroke = CreateBrush(light ? 0xB0D1D5DA : 0x80434A54);
        CenterText = CreateBrush(light ? 0xFF30343A : 0xFFF4F5F7);
        IconFallback = CreateBrush(light ? 0xFF3C4652 : 0xFFEDEFF2);
        SelectedIconFallback = CreateBrush(0xFFFFFFFF);
        SectorShadow = CreateShadow(0xFF000000, 10, light ? 0.16 : 0.34, 1);
        SelectedGlow = CreateShadow(0xFF2A83FF, 20, light ? 0.5 : 0.72, 0);
        CenterShadow = CreateShadow(0xFF000000, 16, light ? 0.2 : 0.48, 0);
    }

    internal Brush Sector { get; }
    internal Brush SelectedSector { get; }
    internal Brush SectorStroke { get; }
    internal Brush SelectedSectorStroke { get; }
    internal Brush Center { get; }
    internal Brush CenterStroke { get; }
    internal Brush CenterText { get; }
    internal Brush IconFallback { get; }
    internal Brush SelectedIconFallback { get; }
    internal Effect SectorShadow { get; }
    internal Effect SelectedGlow { get; }
    internal Effect CenterShadow { get; }

    internal static ThemePalette Create(bool light) => new(light);

    private static LinearGradientBrush CreateGradient(uint top, uint bottom)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 1),
            GradientStops = new GradientStopCollection
            {
                new GradientStop(ToColor(top), 0),
                new GradientStop(ToColor(bottom), 1)
            }
        };
        brush.Freeze();
        return brush;
    }

    private static SolidColorBrush CreateBrush(uint argb)
    {
        var brush = new SolidColorBrush(ToColor(argb));
        brush.Freeze();
        return brush;
    }

    private static Color ToColor(uint argb) => Color.FromArgb(
        (byte)(argb >> 24),
        (byte)(argb >> 16),
        (byte)(argb >> 8),
        (byte)argb);

    private static DropShadowEffect CreateShadow(uint argb, double blurRadius, double opacity, double depth)
    {
        var effect = new DropShadowEffect
        {
            Color = ToColor(argb),
            BlurRadius = blurRadius,
            Opacity = opacity,
            ShadowDepth = depth
        };
        effect.Freeze();
        return effect;
    }
}
