<p align="center"><img src="assets/logo.png" width="160" alt="ShapeShot logo"></p>

<h1 align="center">ShapeShot</h1>

Take screenshots in **any shape**: draw a freehand outline around exactly what you want, or use a rectangle, ellipse, polygon, star or heart.
The area outside the shape is transparent in the resulting PNG.

Built natively for each platform:

| Platform | Tech | Folder |
|---|---|---|
| macOS 14+ | Swift · AppKit · ScreenCaptureKit | [`macos/`](macos/) |
| Windows 10/11 | C# · WPF · .NET 8 | [`windows/`](windows/) |

## How it works

1. Press the shortcut (**⌃⇧S** on Mac, **Ctrl+Shift+S** on Windows). The screen freezes.
2. Pick a shape tool from the toolbar (or press **1–6**) and draw.
3. Press **Enter** to copy, **⌘S / Ctrl+S** to save as a PNG, **R** to redraw, or **Esc** to cancel.

It works across multiple monitors, smooths shaky freehand lines, and remembers your last tool.

## Downloads

GitHub Actions builds both apps on every push: open **Actions**, pick the latest **macOS build** or **Windows build** run, and download the file under **Artifacts**.

See each folder's README for build instructions.
