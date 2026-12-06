# ShapeShot for macOS

A native macOS menu bar app for taking screenshots in any shape: freehand (lasso), rectangle, ellipse, polygon, star or heart.

Press the shortcut and the screen freezes. Draw your shape, then copy or save it. Everything outside the shape is transparent in the resulting PNG.

## Usage

| Action | How |
|---|---|
| Start a capture | **⌃⇧S** (Control‑Shift‑S), or the ✂️ menu bar icon → Capture Shape |
| Pick a tool | Click it in the toolbar, or press **1–6** |
| Freehand | Hold the mouse button and draw around the area |
| Rectangle / Ellipse / Star / Heart | Drag; hold **⇧** to keep proportions |
| Polygon | Click to add corners; finish with a double-click, **⏎**, or a click on the first point. **⌫** removes the last corner |
| Copy to clipboard | **⏎**, **⌘C**, or the Copy button |
| Save as PNG | **⌘S** or the Save button |
| Redraw | **R** |
| Cancel | **Esc** |

Multiple displays work: each display is frozen, and you can draw on any of them.

## Build & run

Requires macOS 14+ and Xcode 16 (or the Swift 5.10+ toolchain).

```bash
cd macos
./scripts/build-app.sh
open build/ShapeShot.app
```

On first launch, macOS asks for **Screen Recording** permission. Turn ShapeShot on in
System Settings → Privacy & Security → Screen & System Audio Recording, then quit and reopen the app.

> The build is signed ad‑hoc, so macOS may ask for the permission again after each rebuild.
> If capturing stops working after a rebuild, remove ShapeShot from that list and add it again.

## How it works

1. **Freeze**: ScreenCaptureKit (`SCScreenshotManager`) grabs one full-resolution frame of each display.
2. **Overlay**: a borderless window per display shows that frame. The shape is drawn with Core Animation layers, so it stays smooth on 5K/6K screens.
3. **Cut out**: the shape's path clips the frozen frame in Core Graphics. The result is trimmed to the shape's bounds and keeps its alpha channel.
4. **Output**: PNG + TIFF go to the clipboard, or a PNG is saved with `NSSavePanel`.

## Project layout

```
Sources/ShapeShot/
  main.swift            app entry point (menu bar app, no Dock icon)
  AppDelegate.swift     status item, global shortcut, permission handling
  HotKey.swift          system-wide shortcut (Carbon RegisterEventHotKey)
  ScreenCapturer.swift  freezes each display with ScreenCaptureKit
  CaptureSession.swift  one capture: overlays, copy/save
  OverlayWindow.swift   full-screen borderless window per display
  OverlayView.swift     drawing and mouse/keyboard handling
  Bars.swift            tool picker and Copy/Save/Redraw bar
  Shapes.swift          shape tools and path geometry
  ImageCropper.swift    cuts the shape out with transparency
```
