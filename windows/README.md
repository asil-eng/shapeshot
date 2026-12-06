# ShapeShot for Windows

A native Windows (C# / WPF) tray app for taking screenshots in any shape: freehand (lasso), rectangle, ellipse, polygon, star or heart.

## Usage

| Action | How |
|---|---|
| Start a capture | **Ctrl+Shift+S**, or click the ShapeShot tray icon |
| Pick a tool | Click it in the toolbar, or press **1–6** |
| Freehand | Hold the mouse button and draw around the area |
| Rectangle / Ellipse / Star / Heart | Drag; hold **Shift** to keep proportions |
| Polygon | Click to add corners; finish with a double-click, **Enter**, or a click on the first point. **Backspace** removes the last corner |
| Copy to clipboard | **Enter**, **Ctrl+C**, or the Copy button |
| Save as PNG | **Ctrl+S** or the Save button |
| Redraw | **R** |
| Cancel | **Esc** |

The clipboard gets the image both as a PNG (which keeps transparency, for apps like Word, PowerPoint, browsers and Figma) and as a normal bitmap.

## Download

Every push builds a ready-to-run `ShapeShot.exe` with GitHub Actions:
**Actions → Windows build → latest run → Artifacts → ShapeShot-windows-x64**.

It's a single self-contained file, so .NET doesn't need to be installed. Windows SmartScreen may warn
because the exe isn't code-signed: click **More info → Run anyway**.

## Build it yourself

Requires Windows 10/11 and the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
cd windows\ShapeShot
dotnet run                       # run in place
dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o out
```

## How it works

1. **Freeze**: GDI `CopyFromScreen` grabs one full-resolution frame of each display. The app is per-monitor DPI-aware (`app.manifest`), so captures are pixel-exact on scaled displays.
2. **Overlay**: a borderless, topmost WPF window per display shows that frame, and the shape is drawn on top as WPF `Path`s.
3. **Cut out**: the shape's geometry clips the frozen frame (`DrawingVisual` + `RenderTargetBitmap`). The result is trimmed to the shape's bounds and keeps its alpha channel.
4. **Output**: PNG + bitmap go to the clipboard, or a PNG is saved with a save dialog.

## Project layout

```
ShapeShot/
  Program.cs          entry point (single instance)
  TrayApp.cs          tray icon, global shortcut, starting captures
  HotKey.cs           system-wide shortcut (RegisterHotKey)
  ScreenCapturer.cs   freezes each display
  CaptureSession.cs   one capture: overlays, copy/save, remembered tool
  OverlayWindow.cs    full-screen window per display: drawing, mouse/keyboard
  Bars.cs             tool picker and Copy/Save/Redraw bar
  Shapes.cs           shape tools and geometry
  ImageCropper.cs     cuts the shape out with transparency
  app.manifest        per-monitor DPI awareness
```
