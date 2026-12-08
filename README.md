<p align="center"><img src="assets/logo.png" width="160" alt="ShapeShot logo"></p>

<h1 align="center">ShapeShot</h1>

<p align="center">
  <a href="https://asil-eng.github.io/shapeshot/"><b>🌐 Website</b></a> ·
  <a href="https://github.com/asil-eng/shapeshot/releases/latest/download/ShapeShot-macos.zip">Download for Mac</a> ·
  <a href="https://github.com/asil-eng/shapeshot/releases/latest/download/ShapeShot-windows-x64.exe">Download for Windows</a>
</p>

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

Grab the latest version from the [Releases](../../releases/latest) page:
`ShapeShot-macos.zip` (macOS 14+, Apple Silicon & Intel) or `ShapeShot-windows-x64.exe` (Windows 10/11).

To publish a release, push a version tag: `git tag v0.1.0 && git push origin v0.1.0`.
GitHub Actions then builds both apps and attaches them to a new release.

## Website

Live at **https://asil-eng.github.io/shapeshot/**

The landing page lives in [`docs/`](docs/) as a single `index.html`, served by GitHub Pages
from `main` / `docs`. Its download buttons link to the latest release.

See each platform folder's README for build instructions.
