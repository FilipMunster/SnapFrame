# SnapFrame

Lightweight Windows systray app that lets you resize any window by drawing a rectangle on screen.

Hold a keyboard shortcut, drag to draw a rectangle, release — the target window snaps to that size.

## How it works

1. Hold **Win + Alt** (configurable)
2. Click and drag to draw a rectangle over any area of the screen
3. Release the mouse — the window under your cursor resizes to match the rectangle
4. Press **Escape** or release the modifier keys to cancel

A transparent overlay shows the rectangle as you draw, with a live pixel-dimension HUD next to the cursor.

## Features

- Draws a semi-transparent rectangle overlay with a live size readout
- Resizes any resizable window — restores maximized windows automatically
- Configurable hotkey: **Win+Alt**, **Ctrl+Alt**, or **Win+Shift**
- Configurable rectangle color, border thickness, and fill opacity
- Optional run-at-startup
- Settings persisted to `%AppData%\SnapFrame\settings.json`
- Single `.exe`, no installer, no dependencies

## Requirements

- Windows 10 / 11 (x64)
- .NET 8 runtime (included in the self-contained build)

## Installation

Download `SnapFrame.exe` from [Releases](../../releases) and run it. No installer needed.

To build from source:

```
dotnet publish -c Release -r win-x64
```

Output: `bin\Release\net8.0-windows\win-x64\publish\SnapFrame.exe`

## Settings

Right-click the tray icon → **Settings**

| Setting | Default |
|---|---|
| Hotkey | Win + Alt |
| Rectangle color | `#4A9FFF` |
| Border thickness | 2 px |
| Fill opacity | 12 % |
| Run at startup | Off |

## Edge cases

- Windows that cannot be resized are silently ignored
- Rectangles smaller than 50 × 50 px are ignored
- Clicking the desktop or shell is ignored
- Elevated (admin) windows are skipped if SnapFrame runs without admin rights

## Tech stack

.NET 8 · WPF · Win32 P/Invoke · No third-party NuGet packages
