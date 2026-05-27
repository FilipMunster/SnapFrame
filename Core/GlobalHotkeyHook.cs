using System.Windows;
using System.Windows.Interop;
using SnapFrame.Models;

namespace SnapFrame.Core;

internal sealed class GlobalHotkeyHook : IDisposable
{
    internal event EventHandler? HotkeyReleased;

    internal bool IsArmed { get; private set; }
    private bool _enabled = true;

    internal void Initialize(Window ownerWindow)
    {
        // No RegisterHotKey needed — arming is driven by keyboard hook in App
    }

    internal bool Register(AppSettings settings)
    {
        _enabled = true;
        return true;
    }

    internal void Unregister()
    {
        _enabled = false;
        IsArmed = false;
    }

    internal void Arm()
    {
        if (_enabled)
        {
            IsArmed = true;
        }
    }

    internal void Disarm()
    {
        IsArmed = false;
    }

    internal void NotifyKeyReleased()
    {
        if (IsArmed)
        {
            IsArmed = false;
            HotkeyReleased?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Dispose()
    {
        IsArmed = false;
    }
}
