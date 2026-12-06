#!/usr/bin/env bash
# Builds ShapeShot.app into ./build
set -euo pipefail
cd "$(dirname "$0")/.."

# Universal binary: runs natively on Apple Silicon and Intel Macs.
ARCHS=(--arch arm64 --arch x86_64)
swift build -c release "${ARCHS[@]}"
BIN="$(swift build -c release "${ARCHS[@]}" --show-bin-path)/ShapeShot"

APP="build/ShapeShot.app"
rm -rf "$APP"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp "$BIN" "$APP/Contents/MacOS/ShapeShot"
cp Resources/Info.plist "$APP/Contents/Info.plist"
cp Resources/AppIcon.icns "$APP/Contents/Resources/AppIcon.icns"

# Ad-hoc signature so macOS can remember the Screen Recording permission.
codesign --force --sign - "$APP"

echo "Built $APP"
echo "Run it with: open $APP"
