import AppKit
import UniformTypeIdentifiers

/// One capture, from the frozen screen to copy or save.
/// Owns one overlay window per display.
@MainActor
final class CaptureSession {
    enum Output { case copy, save }

    private static let toolKey = "lastTool"

    private var windows: [OverlayWindow] = []
    private let onEnd: () -> Void
    private(set) var tool: ShapeTool

    init(shots: [ScreenShot], onEnd: @escaping () -> Void) {
        self.onEnd = onEnd
        self.tool = ShapeTool(rawValue: UserDefaults.standard.integer(forKey: Self.toolKey)) ?? .freehand
        self.windows = shots.map { OverlayWindow(shot: $0, session: self) }
    }

    func begin() {
        NSApp.activate()
        let mouse = NSEvent.mouseLocation
        let keyWindow = windows.first { $0.frame.contains(mouse) } ?? windows.first
        for window in windows {
            window.overlayView.setToolbarVisible(window === keyWindow)
            window.orderFrontRegardless()
        }
        keyWindow?.makeKeyAndOrderFront(nil)
        keyWindow?.makeFirstResponder(keyWindow?.overlayView)
    }

    func select(_ tool: ShapeTool) {
        self.tool = tool
        UserDefaults.standard.set(tool.rawValue, forKey: Self.toolKey)
        windows.forEach { $0.overlayView.toolDidChange() }
    }

    /// Only one display can hold a selection at a time.
    func userBeganSelection(in view: OverlayView) {
        for window in windows where window.overlayView !== view {
            window.overlayView.reset()
        }
        if let window = view.window, !window.isKeyWindow {
            window.makeKeyAndOrderFront(nil)
        }
    }

    func complete(path: CGPath, in view: OverlayView, output: Output) {
        let result = ImageCropper.crop(view.image, to: path, viewSize: view.bounds.size)
        end()
        guard let result else { NSSound.beep(); return }

        switch output {
        case .copy:
            copyToClipboard(result)
        case .save:
            // Run after the overlay is gone so the panel isn't hidden behind it.
            DispatchQueue.main.async { Self.save(result) }
        }
    }

    func cancel() {
        end()
    }

    private func end() {
        windows.forEach { $0.orderOut(nil) }
        let finished = windows
        windows = []
        DispatchQueue.main.async { [onEnd] in
            _ = finished // keep windows alive until the current event has finished
            onEnd()
        }
    }

    private func copyToClipboard(_ image: CroppedImage) {
        let item = NSPasteboardItem()
        if let png = image.pngData { item.setData(png, forType: .png) }
        if let tiff = image.bitmap.tiffRepresentation { item.setData(tiff, forType: .tiff) }
        let pasteboard = NSPasteboard.general
        pasteboard.clearContents()
        pasteboard.writeObjects([item])
        NSSound(named: "Tink")?.play()
    }

    private static func save(_ image: CroppedImage) {
        guard let png = image.pngData else { return }

        let formatter = DateFormatter()
        formatter.dateFormat = "yyyy-MM-dd 'at' HH.mm.ss"

        let panel = NSSavePanel()
        panel.allowedContentTypes = [.png]
        panel.nameFieldStringValue = "ShapeShot \(formatter.string(from: Date())).png"
        panel.directoryURL = FileManager.default.urls(for: .desktopDirectory, in: .userDomainMask).first
        panel.canCreateDirectories = true

        NSApp.activate()
        guard panel.runModal() == .OK, let url = panel.url else { return }
        do {
            try png.write(to: url)
        } catch {
            NSAlert(error: error).runModal()
        }
    }
}
