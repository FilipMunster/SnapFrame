using System.Runtime.InteropServices;
using SnapFrame.Helpers;

namespace SnapFrame.Core;

internal sealed class MouseHook : IDisposable
{
    private IntPtr _hookHandle = IntPtr.Zero;
    private NativeMethods.LowLevelMouseProc? _proc;

    internal event EventHandler<MouseEventData>? MouseDown;
    internal event EventHandler<MouseEventData>? MouseMove;
    internal event EventHandler<MouseEventData>? MouseUp;

    internal void Install()
    {
        if (_hookHandle != IntPtr.Zero)
        {
            return;
        }

        _proc = HookCallback;
        IntPtr module = NativeMethods.GetModuleHandle(null);
        _hookHandle = NativeMethods.SetWindowsHookEx(NativeMethods.WH_MOUSE_LL, _proc, module, 0);
    }

    internal void Uninstall()
    {
        if (_hookHandle == IntPtr.Zero)
        {
            return;
        }

        NativeMethods.UnhookWindowsHookEx(_hookHandle);
        _hookHandle = IntPtr.Zero;
        _proc = null;
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            NativeMethods.MSLLHOOKSTRUCT hookStruct =
                Marshal.PtrToStructure<NativeMethods.MSLLHOOKSTRUCT>(lParam);

            int msg = wParam.ToInt32();
            MouseEventData data = new(hookStruct.pt.X, hookStruct.pt.Y);

            if (msg == NativeMethods.WM_LBUTTONDOWN)
            {
                MouseDown?.Invoke(this, data);
            }
            else if (msg == NativeMethods.WM_MOUSEMOVE)
            {
                MouseMove?.Invoke(this, data);
            }
            else if (msg == NativeMethods.WM_LBUTTONUP)
            {
                MouseUp?.Invoke(this, data);
            }
        }

        return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        Uninstall();
    }
}

internal sealed class MouseEventData(int x, int y) : EventArgs
{
    internal int X { get; } = x;
    internal int Y { get; } = y;
}
