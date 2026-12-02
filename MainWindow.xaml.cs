using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace RadioSwitcher;

internal sealed class SelectionCompletedEventArgs : EventArgs
{
    internal SelectionCompletedEventArgs(OpenWindow? selectedWindow, IntPtr previousWindow)
    {
        SelectedWindow = selectedWindow;
        PreviousWindow = previousWindow;
    }

    internal OpenWindow? SelectedWindow { get; }
    internal IntPtr PreviousWindow { get; }
}

public partial class MainWindow : Window
{
    private const double OuterRadius = 190;
    private const double InnerRadius = 92;
    private const double IconRadius = 136;
    private const double SelectionDeadZone = 24;
    private readonly DispatcherTimer _timer;
    private readonly List<Path> _sectorPaths = new();
    private readonly List<TextBlock> _fallbackTexts = new();
    private ThemePalette _palette = ThemePalette.Create(false);
    private ThemeMode _themeMode = ThemeMode.System;
    private IReadOnlyList<OpenWindow> _windows = Array.Empty<OpenWindow>();
    private NativeMethods.Point _selectionOrigin;
    private NativeMethods.Point _initialCursor;
    private IntPtr _previousWindow;
    private int _selectedIndex = -1;

    public MainWindow()
    {
        InitializeComponent();
        ApplyTheme(ThemeMode.System);
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(15) };
        _timer.Tick += OnTimerTick;
    }

    internal event EventHandler<SelectionCompletedEventArgs>? SelectionCompleted;

    internal bool IsMenuOpen { get; private set; }

    internal void ApplyTheme(ThemeMode mode)
    {
        _themeMode = mode;
        _palette = ThemePalette.Create(ThemeResolver.UseLightTheme(mode));
        CenterEllipse.Fill = _palette.Center;
        CenterEllipse.Stroke = _palette.CenterStroke;
        CenterEllipse.Effect = _palette.CenterShadow;
        SelectionText.Foreground = _palette.CenterText;

        for (var index = 0; index < _sectorPaths.Count; index++)
        {
            var isSelected = index == _selectedIndex;
            _sectorPaths[index].Fill = isSelected ? _palette.SelectedSector : _palette.Sector;
            _sectorPaths[index].Stroke = isSelected ? _palette.SelectedSectorStroke : _palette.SectorStroke;
            _sectorPaths[index].Effect = isSelected ? _palette.SelectedGlow : _palette.SectorShadow;
            _fallbackTexts[index].Foreground = isSelected
                ? _palette.SelectedIconFallback
                : _palette.IconFallback;
        }
    }

    internal void Open(IReadOnlyList<OpenWindow> windows, IntPtr previousWindow)
    {
        if (IsMenuOpen || windows.Count == 0)
        {
            return;
        }

        ApplyTheme(_themeMode);
        _windows = windows;
        _previousWindow = previousWindow;
        _selectedIndex = -1;
        SelectionText.Text = Localization.SelectWindow;
        NativeMethods.GetCursorPos(out _initialCursor);

        BuildSectors();
        PositionAtCursor(_initialCursor);
        IsMenuOpen = true;
        Show();
        Activate();
        var visualCenter = PointToScreen(new Point(Width / 2, Height / 2));
        _selectionOrigin = new NativeMethods.Point
        {
            X = (int)Math.Round(visualCenter.X),
            Y = (int)Math.Round(visualCenter.Y)
        };
        _timer.Start();
    }

    private void BuildSectors()
    {
        SectorsCanvas.Children.Clear();
        _sectorPaths.Clear();
        _fallbackTexts.Clear();

        var iconSize = _windows.Count > 12 ? 32.0 : 42.0;
        for (var index = 0; index < _windows.Count; index++)
        {
            var sector = new Path
            {
                Data = CreateSectorGeometry(index, _windows.Count),
                Fill = _palette.Sector,
                Stroke = _palette.SectorStroke,
                StrokeThickness = 1.4,
                StrokeLineJoin = PenLineJoin.Round,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Effect = _palette.SectorShadow
            };
            SectorsCanvas.Children.Add(sector);
            _sectorPaths.Add(sector);
            SectorsCanvas.Children.Add(CreateIcon(_windows[index], index, iconSize));
        }
    }

    private FrameworkElement CreateIcon(OpenWindow window, int index, double size)
    {
        var container = new Grid
        {
            Width = size,
            Height = size,
            Background = Brushes.Transparent,
            ToolTip = window.Title
        };

        var fallback = new TextBlock
        {
            Text = string.IsNullOrWhiteSpace(window.Title) ? "?" : window.Title[..1].ToUpperInvariant(),
            Foreground = _palette.IconFallback,
            FontSize = size * 0.48,
            FontWeight = FontWeights.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        container.Children.Add(fallback);
        _fallbackTexts.Add(fallback);

        if (window.Icon is not null)
        {
            var image = new Image
            {
                Source = window.Icon,
                Stretch = Stretch.None,
                SnapsToDevicePixels = true,
                UseLayoutRounding = true
            };
            container.Children.Add(image);
        }

        var angle = (-90 + index * 360.0 / _windows.Count) * Math.PI / 180.0;
        var center = new Point(Width / 2, Height / 2);
        Canvas.SetLeft(container, center.X + IconRadius * Math.Cos(angle) - size / 2);
        Canvas.SetTop(container, center.Y + IconRadius * Math.Sin(angle) - size / 2);
        return container;
    }

    private static StreamGeometry CreateSectorGeometry(int index, int count)
    {
        var center = new Point(220, 220);
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            if (count == 1)
            {
                var outerTop = Polar(center, OuterRadius, -90);
                var outerBottom = Polar(center, OuterRadius, 90);
                var innerTop = Polar(center, InnerRadius, -90);
                var innerBottom = Polar(center, InnerRadius, 90);
                context.BeginFigure(outerTop, true, true);
                context.ArcTo(outerBottom, new Size(OuterRadius, OuterRadius), 0, false, SweepDirection.Clockwise, true, true);
                context.ArcTo(outerTop, new Size(OuterRadius, OuterRadius), 0, false, SweepDirection.Clockwise, true, true);
                context.LineTo(innerTop, true, true);
                context.ArcTo(innerBottom, new Size(InnerRadius, InnerRadius), 0, false, SweepDirection.Counterclockwise, true, true);
                context.ArcTo(innerTop, new Size(InnerRadius, InnerRadius), 0, false, SweepDirection.Counterclockwise, true, true);
            }
            else
            {
                var step = 360.0 / count;
                var middle = -90 + index * step;
                var start = middle - step / 2;
                var end = middle + step / 2;
                var gap = Math.Min(6.0, InnerRadius * step * Math.PI / 180.0 * 0.4);
                var halfGap = gap / 2;
                var isLargeArc = step > 180;

                context.BeginFigure(PolarWithOffset(center, OuterRadius, start, halfGap), true, true);
                context.ArcTo(PolarWithOffset(center, OuterRadius, end, -halfGap), new Size(OuterRadius, OuterRadius), 0, isLargeArc, SweepDirection.Clockwise, true, true);
                context.LineTo(PolarWithOffset(center, InnerRadius, end, -halfGap), true, true);
                context.ArcTo(PolarWithOffset(center, InnerRadius, start, halfGap), new Size(InnerRadius, InnerRadius), 0, isLargeArc, SweepDirection.Counterclockwise, true, true);
            }
        }

        geometry.Freeze();
        return geometry;
    }

    private static Point Polar(Point center, double radius, double angleDegrees)
    {
        var angle = angleDegrees * Math.PI / 180.0;
        return new Point(center.X + radius * Math.Cos(angle), center.Y + radius * Math.Sin(angle));
    }

    private static Point PolarWithOffset(Point center, double radius, double angleDegrees, double offset)
    {
        var angle = angleDegrees * Math.PI / 180.0;
        var radialLength = Math.Sqrt(radius * radius - offset * offset);
        return new Point(
            center.X + radialLength * Math.Cos(angle) - offset * Math.Sin(angle),
            center.Y + radialLength * Math.Sin(angle) + offset * Math.Cos(angle));
    }

    private void PositionAtCursor(NativeMethods.Point cursor)
    {
        var monitor = NativeMethods.MonitorFromPoint(cursor, NativeMethods.MonitorDefaultToNearest);
        var scale = NativeMethods.GetMonitorScale(monitor);
        var monitorInfo = new NativeMethods.MonitorInfo { Size = System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.MonitorInfo>() };

        Left = cursor.X / scale.X - Width / 2;
        Top = cursor.Y / scale.Y - Height / 2;

        if (NativeMethods.GetMonitorInfo(monitor, ref monitorInfo))
        {
            var work = monitorInfo.Work;
            Left = Math.Clamp(Left, work.Left / scale.X, work.Right / scale.X - Width);
            Top = Math.Clamp(Top, work.Top / scale.Y, work.Bottom / scale.Y - Height);
        }
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (NativeMethods.IsKeyDown(NativeMethods.VkEscape))
        {
            CompleteSelection(null);
            return;
        }

        if (!NativeMethods.IsKeyDown(NativeMethods.VkControl)
            || !NativeMethods.IsKeyDown(NativeMethods.VkMenu)
            || !NativeMethods.IsKeyDown(NativeMethods.VkSpace))
        {
            CompleteSelection(_selectedIndex >= 0 ? _windows[_selectedIndex] : null);
            return;
        }

        if (!NativeMethods.GetCursorPos(out var cursor))
        {
            return;
        }

        var initialDeltaX = cursor.X - _initialCursor.X;
        var initialDeltaY = cursor.Y - _initialCursor.Y;
        var centerDeltaX = cursor.X - _selectionOrigin.X;
        var centerDeltaY = cursor.Y - _selectionOrigin.Y;
        if (Math.Sqrt(initialDeltaX * initialDeltaX + initialDeltaY * initialDeltaY) < SelectionDeadZone
            || Math.Sqrt(centerDeltaX * centerDeltaX + centerDeltaY * centerDeltaY) < SelectionDeadZone)
        {
            SetSelectedIndex(-1);
            return;
        }

        var angle = Math.Atan2(centerDeltaX, -centerDeltaY) * 180.0 / Math.PI;
        if (angle < 0)
        {
            angle += 360;
        }

        var step = 360.0 / _windows.Count;
        SetSelectedIndex((int)Math.Floor((angle + step / 2) / step) % _windows.Count);
    }

    private void SetSelectedIndex(int index)
    {
        if (_selectedIndex == index)
        {
            return;
        }

        if (_selectedIndex >= 0)
        {
            _sectorPaths[_selectedIndex].Fill = _palette.Sector;
            _sectorPaths[_selectedIndex].Stroke = _palette.SectorStroke;
            _sectorPaths[_selectedIndex].Effect = _palette.SectorShadow;
            _fallbackTexts[_selectedIndex].Foreground = _palette.IconFallback;
        }

        _selectedIndex = index;
        if (_selectedIndex >= 0)
        {
            _sectorPaths[_selectedIndex].Fill = _palette.SelectedSector;
            _sectorPaths[_selectedIndex].Stroke = _palette.SelectedSectorStroke;
            _sectorPaths[_selectedIndex].Effect = _palette.SelectedGlow;
            _fallbackTexts[_selectedIndex].Foreground = _palette.SelectedIconFallback;
            SelectionText.Text = _windows[_selectedIndex].Title;
        }
        else
        {
            SelectionText.Text = Localization.SelectWindow;
        }
    }

    private void CompleteSelection(OpenWindow? selectedWindow)
    {
        _timer.Stop();
        IsMenuOpen = false;
        Hide();
        SelectionCompleted?.Invoke(this, new SelectionCompletedEventArgs(selectedWindow, _previousWindow));
    }

}
