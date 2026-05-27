using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using SnapFrame.Helpers;
using SnapFrame.Models;
using WpfColor = System.Windows.Media.Color;

namespace SnapFrame.UI;

public partial class OverlayWindow : Window
{
    private int _startX;
    private int _startY;
    private int _lastX;
    private int _lastY;

    private const int WsExTransparent = 0x00000020;
    private const int WsExLayered = 0x00080000;
    private const int GwlExstyle = -20;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

    public OverlayWindow()
    {
        InitializeComponent();
        SourceInitialized += OnSourceInitialized;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        int exStyle = GetWindowLong(hwnd, GwlExstyle);
        SetWindowLong(hwnd, GwlExstyle, exStyle | WsExTransparent | WsExLayered);
    }

    internal void ApplySettings(AppSettings settings)
    {
        WpfColor strokeColor = ParseColor(settings.RectColor);
        WpfColor fillColor = WpfColor.FromArgb(
            (byte)(settings.FillOpacity * 255),
            strokeColor.R, strokeColor.G, strokeColor.B);

        SelectionRect.Stroke = new SolidColorBrush(strokeColor);
        SelectionRect.StrokeThickness = settings.StrokeThickness;
        SelectionRect.Fill = new SolidColorBrush(fillColor);
    }

    internal void ShowOnMonitor(NativeMethods.RECT monitorBounds)
    {
        Left = monitorBounds.Left;
        Top = monitorBounds.Top;
        Width = monitorBounds.Width;
        Height = monitorBounds.Height;

        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        NativeMethods.SetWindowPos(
            hwnd, IntPtr.Zero,
            monitorBounds.Left, monitorBounds.Top,
            monitorBounds.Width, monitorBounds.Height,
            NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_NOZORDER);

        SelectionRect.Visibility = Visibility.Collapsed;
        HudBorder.Visibility = Visibility.Collapsed;

        Show();
        NativeMethods.ShowWindow(hwnd, NativeMethods.SW_SHOWNOACTIVATE);
    }

    internal void StartDraw(int physX, int physY)
    {
        _startX = physX;
        _startY = physY;
        _lastX = physX;
        _lastY = physY;

        double logX = physX - Left;
        double logY = physY - Top;

        Canvas.SetLeft(SelectionRect, logX);
        Canvas.SetTop(SelectionRect, logY);
        SelectionRect.Width = 0;
        SelectionRect.Height = 0;
        SelectionRect.Opacity = 0;
        SelectionRect.Visibility = Visibility.Visible;
        HudBorder.Visibility = Visibility.Visible;

        DoubleAnimation fadeIn = new(0, 1, TimeSpan.FromMilliseconds(120));
        SelectionRect.BeginAnimation(OpacityProperty, fadeIn);
    }

    internal void UpdateDraw(int physX, int physY)
    {
        double logLeft = Math.Min(_startX, physX) - Left;
        double logTop = Math.Min(_startY, physY) - Top;
        double logWidth = Math.Abs(physX - _startX);
        double logHeight = Math.Abs(physY - _startY);

        Canvas.SetLeft(SelectionRect, logLeft);
        Canvas.SetTop(SelectionRect, logTop);
        SelectionRect.Width = logWidth;
        SelectionRect.Height = logHeight;

        int pixelW = Math.Abs(physX - _startX);
        int pixelH = Math.Abs(physY - _startY);
        HudText.Text = $"{pixelW} × {pixelH}";

        double hudX = physX - Left + 16;
        double hudY = physY - Top + 16;

        HudBorder.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
        double hudW = HudBorder.DesiredSize.Width;
        double hudH = HudBorder.DesiredSize.Height;

        if (hudX + hudW > ActualWidth)
        {
            hudX = physX - Left - hudW - 8;
        }

        if (hudY + hudH > ActualHeight)
        {
            hudY = physY - Top - hudH - 8;
        }

        Canvas.SetLeft(HudBorder, hudX);
        Canvas.SetTop(HudBorder, hudY);
    }

    internal void HideOverlay()
    {
        SelectionRect.BeginAnimation(OpacityProperty, null);
        SelectionRect.Visibility = Visibility.Collapsed;
        HudBorder.Visibility = Visibility.Collapsed;
        Hide();
    }

    internal void TrackLast(int physX, int physY)
    {
        _lastX = physX;
        _lastY = physY;
    }

    internal (int x, int y, int width, int height) GetPhysicalRect()
    {
        int x = Math.Min(_startX, _lastX);
        int y = Math.Min(_startY, _lastY);
        int w = Math.Abs(_lastX - _startX);
        int h = Math.Abs(_lastY - _startY);
        return (x, y, w, h);
    }

    private static System.Windows.Media.Color ParseColor(string hex)
    {
        try
        {
            return (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hex);
        }
        catch
        {
            return System.Windows.Media.Color.FromRgb(0x4A, 0x9F, 0xFF);
        }
    }
}
