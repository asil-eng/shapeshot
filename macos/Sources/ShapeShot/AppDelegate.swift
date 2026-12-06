import AppKit
import Carbon.HIToolbox

@MainActor
final class AppDelegate: NSObject, NSApplicationDelegate {
    private var statusItem: NSStatusItem!
    private var hotKey: HotKey?
    private var session: CaptureSession?
    private var isStarting = false

    func applicationDidFinishLaunching(_ notification: Notification) {
        setupStatusItem()

        // ⌃⇧S starts a capture from anywhere.
        hotKey = HotKey(keyCode: UInt32(kVK_ANSI_S), modifiers: UInt32(controlKey | shiftKey)) { [weak self] in
            self?.startCapture()
        }

        if !CGPreflightScreenCaptureAccess() {
            CGRequestScreenCaptureAccess()
        }
    }

    private func setupStatusItem() {
        statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        statusItem.button?.image = NSImage(systemSymbolName: "scissors", accessibilityDescription: "ShapeShot")

        let menu = NSMenu()

        let capture = NSMenuItem(title: "Capture Shape", action: #selector(captureFromMenu), keyEquivalent: "s")
        capture.keyEquivalentModifierMask = [.control, .shift]
        capture.target = self
        menu.addItem(capture)

        menu.addItem(.separator())

        let permissions = NSMenuItem(title: "Screen Recording Settings…", action: #selector(openPermissionSettings), keyEquivalent: "")
        permissions.target = self
        menu.addItem(permissions)

        menu.addItem(.separator())
        menu.addItem(NSMenuItem(title: "Quit ShapeShot", action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q"))

        statusItem.menu = menu
    }

    @objc private func captureFromMenu() {
        // Let the menu finish closing so it isn't in the frozen frame.
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.15) { [weak self] in
            self?.startCapture()
        }
    }

    func startCapture() {
        guard session == nil, !isStarting else { return }
        guard CGPreflightScreenCaptureAccess() else {
            showPermissionAlert()
            return
        }

        isStarting = true
        Task { @MainActor in
            defer { isStarting = false }
            do {
                let shots = try await ScreenCapturer.captureAllScreens()
                guard !shots.isEmpty else { return }
                let session = CaptureSession(shots: shots) { [weak self] in
                    self?.session = nil
                }
                self.session = session
                session.begin()
            } catch {
                showError(error)
            }
        }
    }

    private func showPermissionAlert() {
        NSApp.activate()
        let alert = NSAlert()
        alert.messageText = "ShapeShot needs Screen Recording permission"
        alert.informativeText = "Turn on ShapeShot in System Settings → Privacy & Security → Screen & System Audio Recording, then quit and reopen ShapeShot."
        alert.addButton(withTitle: "Open System Settings")
        alert.addButton(withTitle: "Cancel")
        if alert.runModal() == .alertFirstButtonReturn {
            openPermissionSettings()
        }
    }

    @objc private func openPermissionSettings() {
        if let url = URL(string: "x-apple.systempreferences:com.apple.preference.security?Privacy_ScreenCapture") {
            NSWorkspace.shared.open(url)
        }
    }

    private func showError(_ error: Error) {
        NSApp.activate()
        let alert = NSAlert(error: error)
        alert.messageText = "Couldn't capture the screen"
        alert.runModal()
    }
}
