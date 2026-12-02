using System;
using System.Windows;
using System.Windows.Interop;

namespace RadioSwitcher;

internal sealed class GlobalHotkey : IDisposable
{
    private const int HotkeyId = 0x5241;
    private readonly IntPtr _hwnd;
    private readonly HwndSource _source;
    private bool _registered;

    internal GlobalHotkey(Window window)
    {
        _hwnd = new WindowInteropHelper(window).EnsureHandle();
        _source = HwndSource.FromHwnd(_hwnd) ?? throw new InvalidOperationException("Не удалось создать окно сообщений.");
        _source.AddHook(WindowProc);
        NativeMethods.ThrowIfHotKeyRegistrationFailed(NativeMethods.RegisterHotKey(
            _hwnd,
            HotkeyId,
            NativeMethods.ModControl | NativeMethods.ModAlt | NativeMethods.ModNoRepeat,
            NativeMethods.VkSpace));
        _registered = true;
    }

    internal event EventHandler? Pressed;

    private IntPtr WindowProc(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == NativeMethods.WmHotKey && wParam.ToInt32() == HotkeyId)
        {
            Pressed?.Invoke(this, EventArgs.Empty);
            handled = true;
        }

        return IntPtr.Zero;
    }

    public void Dispose()
    {
        _source.RemoveHook(WindowProc);
        if (_registered)
        {
            NativeMethods.UnregisterHotKey(_hwnd, HotkeyId);
            _registered = false;
        }
    }
}
