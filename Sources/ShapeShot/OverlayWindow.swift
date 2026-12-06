import AppKit

/// A borderless window that covers one display and shows its frozen frame.
final class OverlayWindow: NSWindow {
    let overlayView: OverlayView

    @MainActor
    init(shot: ScreenShot, session: CaptureSession) {
        let frame = shot.screen.frame
        overlayView = OverlayView(
            frame: NSRect(origin: .zero, size: frame.size),
            image: shot.image,
            scale: shot.screen.backingScaleFactor,
            session: session
        )
        super.init(contentRect: frame, styleMask: .borderless, backing: .buffered, defer: false)

        level = .screenSaver
        isOpaque = true
        backgroundColor = .black
        hasShadow = false
        isReleasedWhenClosed = false
        acceptsMouseMovedEvents = true
        collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .stationary, .ignoresCycle]
        contentView = overlayView
        setFrame(frame, display: false)
    }

    override var canBecomeKey: Bool { true }
    override var canBecomeMain: Bool { true }
}
