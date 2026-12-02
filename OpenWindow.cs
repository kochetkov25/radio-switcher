using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RadioSwitcher;

internal sealed class OpenWindow
{
    internal OpenWindow(IntPtr handle, string title, ImageSource? icon)
    {
        Handle = handle;
        Title = title;
        Icon = icon;
    }

    internal IntPtr Handle { get; }
    internal string Title { get; }
    internal ImageSource? Icon { get; }
}

internal static class WindowSwitcher
{
    private static readonly List<IntPtr> WindowOrder = new();

    internal static IReadOnlyList<OpenWindow> GetOpenWindows()
    {
        var windows = new List<OpenWindow>();
        var currentProcessId = Environment.ProcessId;
        var shellWindow = NativeMethods.GetShellWindow();

        NativeMethods.EnumWindows((hwnd, _) =>
        {
            if (!IsCandidate(hwnd, currentProcessId, shellWindow))
            {
                return true;
            }

            var title = GetTitle(hwnd);
            if (title.Length > 0)
            {
                windows.Add(new OpenWindow(hwnd, title, GetIcon(hwnd)));
            }

            return true;
        }, IntPtr.Zero);

        var currentHandles = new HashSet<IntPtr>(windows.ConvertAll(window => window.Handle));
        WindowOrder.RemoveAll(handle => !currentHandles.Contains(handle));
        foreach (var window in windows)
        {
            if (!WindowOrder.Contains(window.Handle))
            {
                WindowOrder.Add(window.Handle);
            }
        }

        var positions = new Dictionary<IntPtr, int>();
        for (var index = 0; index < WindowOrder.Count; index++)
        {
            positions[WindowOrder[index]] = index;
        }

        windows.Sort((left, right) => positions[left.Handle].CompareTo(positions[right.Handle]));
        return windows;
    }

    internal static bool Activate(OpenWindow window)
    {
        if (!NativeMethods.IsWindow(window.Handle))
        {
            return false;
        }

        if (NativeMethods.IsIconic(window.Handle))
        {
            NativeMethods.ShowWindowAsync(window.Handle, NativeMethods.SwRestore);
        }

        return NativeMethods.SetForegroundWindow(window.Handle);
    }

    internal static void Restore(IntPtr hwnd)
    {
        if (hwnd != IntPtr.Zero && NativeMethods.IsWindow(hwnd))
        {
            NativeMethods.SetForegroundWindow(hwnd);
        }
    }

    private static bool IsCandidate(IntPtr hwnd, int currentProcessId, IntPtr shellWindow)
    {
        if (hwnd == shellWindow || !NativeMethods.IsWindowVisible(hwnd))
        {
            return false;
        }

        if (NativeMethods.GetWindow(hwnd, NativeMethods.GwOwner) != IntPtr.Zero)
        {
            return false;
        }

        var extendedStyle = NativeMethods.GetWindowLong(hwnd, NativeMethods.GwlExStyle);
        if ((extendedStyle & (NativeMethods.WsExToolWindow | NativeMethods.WsExNoActivate)) != 0)
        {
            return false;
        }

        try
        {
            NativeMethods.GetWindowThreadProcessId(hwnd, out var processId);
            if (processId == currentProcessId)
            {
                return false;
            }
        }
        catch
        {
            return false;
        }

        return NativeMethods.DwmGetWindowAttribute(
                   hwnd,
                   NativeMethods.DwmwaCloaked,
                   out var cloaked,
                   sizeof(int)) != 0 || cloaked == 0;
    }

    private static string GetTitle(IntPtr hwnd)
    {
        var length = NativeMethods.GetWindowTextLength(hwnd);
        if (length == 0)
        {
            return string.Empty;
        }

        var text = new StringBuilder(length + 1);
        NativeMethods.GetWindowText(hwnd, text, text.Capacity);
        return text.ToString().Trim();
    }

    private static ImageSource? GetIcon(IntPtr hwnd)
    {
        var executableIcon = GetExecutableIcon(hwnd);
        if (executableIcon is not null)
        {
            return executableIcon;
        }

        var icon = GetWindowIcon(hwnd, NativeMethods.IconBig);
        if (icon == IntPtr.Zero)
        {
            icon = NativeMethods.GetClassLongPtr(hwnd, NativeMethods.GclpHIcon);
        }

        if (icon == IntPtr.Zero)
        {
            icon = GetWindowIcon(hwnd, NativeMethods.IconSmall2);
        }

        if (icon == IntPtr.Zero)
        {
            icon = GetWindowIcon(hwnd, NativeMethods.IconSmall);
        }

        return ConvertIcon(icon);
    }

    private static ImageSource? GetExecutableIcon(IntPtr hwnd)
    {
        NativeMethods.GetWindowThreadProcessId(hwnd, out var processId);
        var process = NativeMethods.OpenProcess(
            NativeMethods.ProcessQueryLimitedInformation,
            false,
            processId);
        if (process == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            var path = new StringBuilder(1024);
            var pathLength = (uint)path.Capacity;
            if (!NativeMethods.QueryFullProcessImageName(process, 0, path, ref pathLength))
            {
                return null;
            }

            using var icon = System.Drawing.Icon.ExtractAssociatedIcon(path.ToString());
            return icon is null ? null : ConvertIcon(icon.Handle);
        }
        catch
        {
            return null;
        }
        finally
        {
            NativeMethods.CloseHandle(process);
        }
    }

    private static ImageSource? ConvertIcon(IntPtr icon)
    {
        if (icon == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            var source = Imaging.CreateBitmapSourceFromHIcon(
                icon,
                System.Windows.Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            return source;
        }
        catch
        {
            return null;
        }
    }

    private static IntPtr GetWindowIcon(IntPtr hwnd, int iconType)
    {
        NativeMethods.SendMessageTimeout(
            hwnd,
            NativeMethods.WmGetIcon,
            (UIntPtr)iconType,
            IntPtr.Zero,
            NativeMethods.SmtoAbortIfHung,
            100,
            out var icon);
        return icon;
    }
}
