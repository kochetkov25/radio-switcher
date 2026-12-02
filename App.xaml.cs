using Microsoft.Win32;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using Forms = System.Windows.Forms;

namespace RadioSwitcher;

public partial class App : Application
{
    private MainWindow? _menuWindow;
    private GlobalHotkey? _hotkey;
    private Forms.NotifyIcon? _trayIcon;
    private Forms.ContextMenuStrip? _trayMenu;
    private System.Threading.Mutex? _instanceMutex;
    private System.Drawing.Icon? _appIcon;
    private Forms.ToolStripMenuItem[] _themeMenuItems = Array.Empty<Forms.ToolStripMenuItem>();
    private ThemeMode _themeMode = ThemeMode.System;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _instanceMutex = new System.Threading.Mutex(true, "RadioSwitcher.SingleInstance", out var isFirstInstance);
        if (!isFirstInstance)
        {
            _instanceMutex.Dispose();
            _instanceMutex = null;
            Shutdown();
            return;
        }

        _themeMode = SettingsStore.LoadTheme();
        _menuWindow = new MainWindow();
        _menuWindow.ApplyTheme(_themeMode);
        _menuWindow.SelectionCompleted += OnSelectionCompleted;
        MainWindow = _menuWindow;

        try
        {
            _hotkey = new GlobalHotkey(_menuWindow);
            _hotkey.Pressed += OnHotkeyPressed;
        }
        catch (Win32Exception exception)
        {
            MessageBox.Show(
                Localization.HotkeyRegistrationFailed(exception.Message),
                "RadioSwitcher",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown();
            return;
        }

        var iconResource = GetResourceStream(new Uri("Assets/RadioSwitcher.ico", UriKind.Relative));
        if (iconResource is not null)
        {
            using (iconResource.Stream)
            {
                _appIcon = new System.Drawing.Icon(iconResource.Stream);
            }
        }

        _trayMenu = new Forms.ContextMenuStrip();
        var themeMenu = new Forms.ToolStripMenuItem(Localization.Theme);
        _themeMenuItems = new[]
        {
            CreateThemeMenuItem(Localization.SystemTheme, ThemeMode.System),
            CreateThemeMenuItem(Localization.LightTheme, ThemeMode.Light),
            CreateThemeMenuItem(Localization.DarkTheme, ThemeMode.Dark)
        };
        themeMenu.DropDownItems.AddRange(_themeMenuItems);
        _trayMenu.Items.Add(themeMenu);
        _trayMenu.Items.Add(new Forms.ToolStripSeparator());
        _trayMenu.Items.Add(Localization.Exit, null, (_, _) => Shutdown());
        UpdateThemeMenuChecks();

        _trayIcon = new Forms.NotifyIcon
        {
            Icon = _appIcon ?? System.Drawing.SystemIcons.Application,
            Text = "RadioSwitcher — Ctrl+Alt+Space",
            ContextMenuStrip = _trayMenu,
            Visible = true
        };
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
    }

    private Forms.ToolStripMenuItem CreateThemeMenuItem(string title, ThemeMode mode)
    {
        var item = new Forms.ToolStripMenuItem(title);
        item.Click += (_, _) => SetTheme(mode);
        return item;
    }

    private void SetTheme(ThemeMode mode)
    {
        _themeMode = mode;
        _menuWindow?.ApplyTheme(mode);
        SettingsStore.SaveTheme(mode);
        UpdateThemeMenuChecks();
    }

    private void UpdateThemeMenuChecks()
    {
        var modes = new[] { ThemeMode.System, ThemeMode.Light, ThemeMode.Dark };
        for (var index = 0; index < _themeMenuItems.Length; index++)
        {
            _themeMenuItems[index].Checked = modes[index] == _themeMode;
        }
    }

    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (_themeMode == ThemeMode.System)
            {
                _menuWindow?.ApplyTheme(ThemeMode.System);
            }
        }));
    }

    private void OnHotkeyPressed(object? sender, EventArgs e)
    {
        if (_menuWindow is null || _menuWindow.IsMenuOpen)
        {
            return;
        }

        var previousWindow = NativeMethods.GetForegroundWindow();
        var windows = WindowSwitcher.GetOpenWindows();
        if (windows.Count == 0)
        {
            return;
        }

        _menuWindow.Open(windows, previousWindow);
    }

    private static void OnSelectionCompleted(object? sender, SelectionCompletedEventArgs e)
    {
        if (e.SelectedWindow is not null)
        {
            if (!WindowSwitcher.Activate(e.SelectedWindow))
            {
                Debug.WriteLine($"Не удалось активировать окно: {e.SelectedWindow.Title}");
            }

            return;
        }

        WindowSwitcher.Restore(e.PreviousWindow);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        _hotkey?.Dispose();
        if (_trayIcon is not null)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
        }

        _trayMenu?.Dispose();
        _appIcon?.Dispose();
        if (_instanceMutex is not null)
        {
            _instanceMutex.ReleaseMutex();
            _instanceMutex.Dispose();
        }

        base.OnExit(e);
    }
}
