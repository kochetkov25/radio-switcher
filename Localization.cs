using System;
using System.Globalization;

namespace RadioSwitcher;

internal static class Localization
{
    private static readonly bool IsRussian = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals(
        "ru",
        StringComparison.OrdinalIgnoreCase);

    internal static string Theme => IsRussian ? "Тема" : "Theme";
    internal static string SystemTheme => IsRussian ? "Системная" : "System";
    internal static string LightTheme => IsRussian ? "Светлая" : "Light";
    internal static string DarkTheme => IsRussian ? "Тёмная" : "Dark";
    internal static string Exit => IsRussian ? "Выход" : "Exit";
    internal static string SelectWindow => IsRussian ? "Выберите окно" : "Select a window";

    internal static string HotkeyRegistrationFailed(string error) => IsRussian
        ? $"Не удалось зарегистрировать Ctrl+Alt+Space. Возможно, сочетание уже занято другой программой.\n\n{error}"
        : $"Could not register Ctrl+Alt+Space. Another application may already be using this shortcut.\n\n{error}";
}
