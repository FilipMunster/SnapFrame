using SnapFrame.Helpers;

namespace SnapFrame.Core;

internal static class WindowResizer
{
    private static readonly IntPtr DesktopHwnd = NativeMethods.GetDesktopWindow();
    private static readonly IntPtr ShellHwnd = NativeMethods.GetShellWindow();

    internal static IntPtr GetTargetWindow(int x, int y)
    {
        NativeMethods.POINT pt = new() { X = x, Y = y };
        IntPtr hwnd = NativeMethods.WindowFromPoint(pt);

        if (hwnd == IntPtr.Zero)
        {
            return IntPtr.Zero;
        }

        hwnd = NativeMethods.GetAncestor(hwnd, NativeMethods.GA_ROOT);

        if (hwnd == IntPtr.Zero || hwnd == DesktopHwnd || hwnd == ShellHwnd)
        {
            return IntPtr.Zero;
        }

        return hwnd;
    }

    internal static void Resize(IntPtr hwnd, int x, int y, int width, int height)
    {
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        if (NativeMethods.IsZoomed(hwnd))
        {
            NativeMethods.ShowWindow(hwnd, NativeMethods.SW_RESTORE);
        }

        NativeMethods.SetWindowPos(
            hwnd,
            IntPtr.Zero,
            x, y, width, height,
            NativeMethods.SWP_NOZORDER | NativeMethods.SWP_NOACTIVATE);
    }
}
