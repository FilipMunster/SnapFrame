using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Forms;
using SnapFrame.Core;
using SnapFrame.Helpers;
using SnapFrame.Models;
using SnapFrame.UI;

namespace SnapFrame;

public partial class App : System.Windows.Application
{
    private NotifyIcon? _trayIcon;
    private TrayMenuWindow? _trayMenu;
    private GlobalHotkeyHook? _hotkeyHook;
    private MouseHook? _mouseHook;
    private OverlayWindow? _overlay;
    private readonly SettingsManager _settingsManager = new();
    private AppSettings _settings = new();
    private bool _isEnabled = true;

    private bool _drawing;
    private IntPtr _targetHwnd;

    // Keyboard hook
    private IntPtr _kbHookHandle;
    private KbProc? _kbDelegate;

    private delegate IntPtr KbProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, KbProc lpfn, IntPtr hMod, uint dwThreadId);

    [StructLayout(LayoutKind.Sequential)]
    private struct KbllHookStruct
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        _settings = _settingsManager.Load();

        _hotkeyHook = new GlobalHotkeyHook();
        _hotkeyHook.Register(_settings);

        _mouseHook = new MouseHook();
        _mouseHook.MouseDown += OnMouseDown;
        _mouseHook.MouseMove += OnMouseMove;
        _mouseHook.MouseUp += OnMouseUp;
        _mouseHook.Install();

        _overlay = new OverlayWindow();
        _overlay.ApplySettings(_settings);

        InstallKeyboardHook();
        BuildTrayIcon();
        BuildTrayMenu();
    }

    private void BuildTrayIcon()
    {
        Icon icon = LoadTrayIcon();

        _trayIcon = new NotifyIcon
        {
            Icon = icon,
            Text = "SnapFrame",
            Visible = true,
        };

        _trayIcon.MouseClick += TrayIcon_Click;
        _trayIcon.DoubleClick += (_, _) => OpenSettings();
    }

    private void BuildTrayMenu()
    {
        _trayMenu = new TrayMenuWindow { SnapActive = _isEnabled };
        _trayMenu.ToggleClicked += (_, _) => ToggleEnabled();
        _trayMenu.SettingsClicked += (_, _) => OpenSettings();
        _trayMenu.ExitClicked += (_, _) => Shutdown();
    }

    private void TrayIcon_Click(object? sender, System.Windows.Forms.MouseEventArgs e)
    {
        if (e.Button == System.Windows.Forms.MouseButtons.Right && _trayMenu is not null)
        {
            System.Drawing.Point cursor = System.Windows.Forms.Cursor.Position;
            _trayMenu.SnapActive = _isEnabled;
            _trayMenu.ShowAtCursor(cursor.X, cursor.Y);
        }
    }

    private void ToggleEnabled()
    {
        _isEnabled = !_isEnabled;
        if (_isEnabled)
        {
            _hotkeyHook?.Register(_settings);
        }
        else
        {
            _hotkeyHook?.Unregister();
            CancelDraw();
        }
    }

    private static Icon LoadTrayIcon()
    {
        try
        {
            System.IO.Stream? stream = Assembly.GetExecutingAssembly()
                .GetManifestResourceStream("SnapFrame.Assets.tray.ico");
            if (stream is not null)
            {
                return new Icon(stream);
            }
        }
        catch { }

        return SystemIcons.Application;
    }

    private void OpenSettings()
    {
        SettingsWindow win = new(_settings);
        if (win.ShowDialog() == true)
        {
            _settings = win.Result;
            _settingsManager.Save(_settings);

            _hotkeyHook?.Unregister();
            if (_isEnabled)
            {
                _hotkeyHook?.Register(_settings);
            }

            _overlay?.ApplySettings(_settings);

            string exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName
                ?? Environment.ProcessPath
                ?? string.Empty;
            _settingsManager.ApplyAutostart(_settings.RunAtStartup, exePath);
        }
    }

    private void OnMouseDown(object? sender, MouseEventData e)
    {
        if (!_isEnabled || _hotkeyHook is null || !_hotkeyHook.IsArmed)
        {
            return;
        }

        _targetHwnd = WindowResizer.GetTargetWindow(e.X, e.Y);
        if (_targetHwnd == IntPtr.Zero)
        {
            return;
        }

        NativeMethods.RECT monitorBounds = GetMonitorBounds(e.X, e.Y);
        _drawing = true;

        Dispatcher.InvokeAsync(() =>
        {
            _overlay?.ShowOnMonitor(monitorBounds);
            _overlay?.StartDraw(e.X, e.Y);
        });
    }

    private void OnMouseMove(object? sender, MouseEventData e)
    {
        if (!_drawing)
        {
            return;
        }

        Dispatcher.InvokeAsync(() =>
        {
            _overlay?.TrackLast(e.X, e.Y);
            _overlay?.UpdateDraw(e.X, e.Y);
        });
    }

    private void OnMouseUp(object? sender, MouseEventData e)
    {
        if (!_drawing)
        {
            return;
        }

        _drawing = false;
        _hotkeyHook?.Disarm();
        IntPtr target = _targetHwnd;
        _targetHwnd = IntPtr.Zero;

        Dispatcher.InvokeAsync(() =>
        {
            if (_overlay is null)
            {
                return;
            }

            _overlay.TrackLast(e.X, e.Y);
            (int x, int y, int w, int h) = _overlay.GetPhysicalRect();
            _overlay.HideOverlay();

            if (w >= 50 && h >= 50 && target != IntPtr.Zero)
            {
                WindowResizer.Resize(target, x, y, w, h);
            }
        });
    }

    private void CancelDraw()
    {
        _drawing = false;
        _targetHwnd = IntPtr.Zero;
        Dispatcher.InvokeAsync(() => _overlay?.HideOverlay());
    }

    // Modifier key state for arming
    private bool _winHeld;
    private bool _altHeld;
    private bool _shiftHeld;
    private bool _ctrlHeld;

    private void InstallKeyboardHook()
    {
        _kbDelegate = KbHookCallback;
        IntPtr module = NativeMethods.GetModuleHandle(null);
        _kbHookHandle = SetWindowsHookEx(13 /* WH_KEYBOARD_LL */, _kbDelegate, module, 0);
    }

    private IntPtr KbHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int msg = wParam.ToInt32();
            KbllHookStruct ks = Marshal.PtrToStructure<KbllHookStruct>(lParam);

            bool isKeyUp = msg is 0x0101 /* WM_KEYUP */ or 0x0105 /* WM_SYSKEYUP */;
            bool isKeyDown = msg is 0x0100 /* WM_KEYDOWN */ or 0x0104 /* WM_SYSKEYDOWN */;

            bool isWin = ks.vkCode is 0x5B or 0x5C;
            bool isAlt = ks.vkCode is 0x12 or 0xA4 or 0xA5;
            bool isShift = ks.vkCode is 0x10 or 0xA0 or 0xA1;
            bool isCtrl = ks.vkCode is 0x11 or 0xA2 or 0xA3;
            bool isEsc = ks.vkCode == 0x1B;
            bool isModifier = isWin || isAlt || isShift || isCtrl;

            if (isKeyDown && isWin) { _winHeld = true; }
            if (isKeyDown && isAlt) { _altHeld = true; }
            if (isKeyDown && isShift) { _shiftHeld = true; }
            if (isKeyDown && isCtrl) { _ctrlHeld = true; }
            if (isKeyUp && isWin) { _winHeld = false; }
            if (isKeyUp && isAlt) { _altHeld = false; }
            if (isKeyUp && isShift) { _shiftHeld = false; }
            if (isKeyUp && isCtrl) { _ctrlHeld = false; }

            // Arm when correct combo held
            if (isKeyDown && _isEnabled)
            {
                if (IsHotkeyComboHeld())
                {
                    _hotkeyHook?.Arm();
                }
            }

            // Disarm if a required modifier is released
            if (isKeyUp && isModifier)
            {
                if (!IsHotkeyComboHeld())
                {
                    if (_drawing)
                    {
                        CancelDraw();
                    }

                    _hotkeyHook?.Disarm();
                }
            }

            // Escape cancels
            if (isKeyDown && isEsc && _drawing)
            {
                CancelDraw();
                _hotkeyHook?.Disarm();
            }
        }

        return NativeMethods.CallNextHookEx(_kbHookHandle, nCode, wParam, lParam);
    }

    private bool IsHotkeyComboHeld()
    {
        return _settings.Hotkey switch
        {
            "WinAlt"   => _winHeld && _altHeld,
            "CtrlAlt"  => _ctrlHeld && _altHeld,
            "WinShift" => _winHeld && _shiftHeld,
            _          => _winHeld && _altHeld,
        };
    }

    private static NativeMethods.RECT GetMonitorBounds(int x, int y)
    {
        NativeMethods.POINT pt = new() { X = x, Y = y };
        IntPtr monitor = NativeMethods.MonitorFromPoint(pt, NativeMethods.MONITOR_DEFAULTTONEAREST);

        NativeMethods.MONITORINFO info = new()
        {
            cbSize = (uint)Marshal.SizeOf<NativeMethods.MONITORINFO>(),
        };
        NativeMethods.GetMonitorInfo(monitor, ref info);
        return info.rcMonitor;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hotkeyHook?.Unregister();
        _hotkeyHook?.Dispose();
        _mouseHook?.Dispose();

        if (_kbHookHandle != IntPtr.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_kbHookHandle);
        }

        _trayIcon?.Dispose();
        base.OnExit(e);
    }
}
