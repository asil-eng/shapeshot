import AppKit
import QuartzCore

/// Shows the frozen screen and lets the user draw a shape on it.
/// Drawing is done with Core Animation layers so it stays smooth even on 5K/6K displays.
@MainActor
final class OverlayView: NSView {
    let image: CGImage
    private weak var session: CaptureSession?

    private let canvas = LayerCanvas()
    private let imageLayer = CALayer()
    private let dimLayer = CAShapeLayer()
    private let outlineShadowLayer = CAShapeLayer()
    private let outlineLayer = CAShapeLayer()
    private let handlesLayer = CAShapeLayer()

    private var toolbar: ToolbarView?
    private var actionBar: ActionBarView?

    private enum Phase { case idle, dragging, polygon, done }
    private var phase: Phase = .idle
    private var dragStart: CGPoint = .zero
    private var freehandPoints: [CGPoint] = []
    private var polygonPoints: [CGPoint] = []
    private var selection: CGPath?

    private var tool: ShapeTool { session?.tool ?? .freehand }

    init(frame: NSRect, image: CGImage, scale: CGFloat, session: CaptureSession) {
        self.image = image
        self.session = session
        super.init(frame: frame)
        wantsLayer = true

        canvas.frame = bounds
        canvas.autoresizingMask = [.width, .height]
        addSubview(canvas)
        setUpLayers(scale: scale)

        addTrackingArea(NSTrackingArea(rect: .zero, options: [.mouseMoved, .activeAlways, .inVisibleRect], owner: self))
    }

    @available(*, unavailable)
    required init?(coder: NSCoder) { fatalError() }

    private func setUpLayers(scale: CGFloat) {
        let root = canvas.layer!

        imageLayer.frame = bounds
        imageLayer.contents = image
        imageLayer.contentsGravity = .resize
        imageLayer.magnificationFilter = .nearest

        dimLayer.frame = bounds
        dimLayer.fillColor = NSColor.black.withAlphaComponent(0.45).cgColor
        dimLayer.fillRule = .evenOdd

        for layer in [outlineShadowLayer, outlineLayer, handlesLayer] {
            layer.frame = bounds
            layer.contentsScale = scale
            layer.lineJoin = .round
            layer.lineCap = .round
        }
        outlineShadowLayer.fillColor = nil
        outlineShadowLayer.strokeColor = NSColor.black.withAlphaComponent(0.6).cgColor
        outlineShadowLayer.lineWidth = 3

        outlineLayer.fillColor = nil
        outlineLayer.strokeColor = NSColor.white.cgColor
        outlineLayer.lineWidth = 1.5
        outlineLayer.lineDashPattern = [6, 4]

        handlesLayer.fillColor = NSColor.white.cgColor
        handlesLayer.strokeColor = NSColor.systemBlue.cgColor
        handlesLayer.lineWidth = 1.5

        [imageLayer, dimLayer, outlineShadowLayer, outlineLayer, handlesLayer].forEach(root.addSublayer)
        render(path: nil)
    }

    // MARK: - Toolbar

    func setToolbarVisible(_ visible: Bool) {
        if visible, toolbar == nil {
            let bar = ToolbarView(selected: tool) { [weak self] tool in
                self?.session?.select(tool)
            }
            addSubview(bar)
            toolbar = bar
            layoutToolbar()
        } else if !visible {
            toolbar?.removeFromSuperview()
            toolbar = nil
        }
    }

    private func layoutToolbar() {
        guard let toolbar else { return }
        let topInset = max(window?.screen?.safeAreaInsets.top ?? 0, 24) + 16
        toolbar.setFrameOrigin(NSPoint(x: (bounds.width - toolbar.frame.width) / 2,
                                       y: bounds.height - toolbar.frame.height - topInset))
    }

    func toolDidChange() {
        toolbar?.show(tool)
        layoutToolbar()
        if phase != .done { reset() }
    }

    override func viewDidMoveToWindow() {
        super.viewDidMoveToWindow()
        layoutToolbar()
    }

    // MARK: - Rendering

    private func render(path: CGPath?, handles: [CGPoint] = []) {
        CATransaction.begin()
        CATransaction.setDisableActions(true)

        let dim = CGMutablePath()
        dim.addRect(bounds)
        if let path { dim.addPath(path) }
        dimLayer.path = dim

        outlineShadowLayer.path = path
        outlineLayer.path = path

        let dots = CGMutablePath()
        for (i, p) in handles.enumerated() {
            let r: CGFloat = i == 0 && handles.count >= 3 ? 5 : 3.5 // bigger first dot = "click here to close"
            dots.addEllipse(in: CGRect(x: p.x - r, y: p.y - r, width: r * 2, height: r * 2))
        }
        handlesLayer.path = handles.isEmpty ? nil : dots

        CATransaction.commit()
    }

    private func setMarchingAnts(_ on: Bool) {
        if on {
            let anim = CABasicAnimation(keyPath: "lineDashPhase")
            anim.fromValue = 0
            anim.toValue = 10
            anim.duration = 0.5
            anim.repeatCount = .infinity
            outlineLayer.add(anim, forKey: "ants")
        } else {
            outlineLayer.removeAnimation(forKey: "ants")
        }
    }

    // MARK: - State

    func reset() {
        phase = .idle
        freehandPoints = []
        polygonPoints = []
        selection = nil
        actionBar?.removeFromSuperview()
        actionBar = nil
        setMarchingAnts(false)
        render(path: nil)
        window?.makeFirstResponder(self)
    }

    private func finish(with path: CGPath) {
        let box = path.boundingBoxOfPath
        guard box.width >= 4, box.height >= 4 else { reset(); return }

        phase = .done
        selection = path
        polygonPoints = []
        freehandPoints = []
        render(path: path)
        setMarchingAnts(true)
        showActionBar(near: box)
    }

    private func showActionBar(near box: CGRect) {
        actionBar?.removeFromSuperview()
        let bar = ActionBarView(
            copy: { [weak self] in self?.output(.copy) },
            save: { [weak self] in self?.output(.save) },
            redraw: { [weak self] in self?.reset() },
            cancel: { [weak self] in self?.session?.cancel() }
        )
        let size = bar.frame.size
        let gap: CGFloat = 12
        var y = box.minY - size.height - gap               // below the shape
        if y < gap { y = box.maxY + gap }                   // otherwise above it
        if y + size.height > bounds.height - gap {          // otherwise inside it
            y = max(box.minY + gap, gap)
        }
        let x = min(max(box.midX - size.width / 2, gap), bounds.width - size.width - gap)
        bar.setFrameOrigin(NSPoint(x: x, y: y))
        addSubview(bar)
        actionBar = bar
    }

    private func output(_ output: CaptureSession.Output) {
        guard phase == .done, let selection else { return }
        session?.complete(path: selection, in: self, output: output)
    }

    // MARK: - Mouse

    override var acceptsFirstResponder: Bool { true }
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }

    override func resetCursorRects() {
        addCursorRect(bounds, cursor: .crosshair)
    }

    private func point(_ event: NSEvent) -> CGPoint {
        let p = convert(event.locationInWindow, from: nil)
        return CGPoint(x: min(max(p.x, 0), bounds.width), y: min(max(p.y, 0), bounds.height))
    }

    override func mouseDown(with event: NSEvent) {
        let p = point(event)
        window?.makeFirstResponder(self)

        if tool == .polygon {
            if phase != .polygon {
                reset()
                session?.userBeganSelection(in: self)
                phase = .polygon
            }
            if polygonPoints.count >= 3,
               event.clickCount >= 2 || p.distance(to: polygonPoints[0]) < 10 {
                finish(with: ShapePaths.polygon(polygonPoints, closed: true))
                return
            }
            if polygonPoints.last.map({ $0.distance(to: p) > 1 }) ?? true {
                polygonPoints.append(p)
            }
            render(path: ShapePaths.polygon(polygonPoints, closed: false), handles: polygonPoints)
            return
        }

        reset()
        session?.userBeganSelection(in: self)
        phase = .dragging
        dragStart = p
        freehandPoints = [p]
    }

    override func mouseDragged(with event: NSEvent) {
        guard phase == .dragging else { return }
        let p = point(event)

        if tool == .freehand {
            if let last = freehandPoints.last, last.distance(to: p) >= 1.5 {
                freehandPoints.append(p)
                render(path: ShapePaths.smooth(freehandPoints, closed: false))
            }
        } else {
            let box = ShapePaths.box(from: dragStart, to: p, square: event.modifierFlags.contains(.shift))
            render(path: ShapePaths.path(for: tool, in: box))
        }
    }

    override func mouseUp(with event: NSEvent) {
        guard phase == .dragging else { return }
        let p = point(event)

        if tool == .freehand {
            freehandPoints.append(p)
            guard freehandPoints.count >= 3 else { reset(); return }
            finish(with: ShapePaths.smooth(freehandPoints, closed: true))
        } else {
            let box = ShapePaths.box(from: dragStart, to: p, square: event.modifierFlags.contains(.shift))
            finish(with: ShapePaths.path(for: tool, in: box))
        }
    }

    override func mouseMoved(with event: NSEvent) {
        guard phase == .polygon, !polygonPoints.isEmpty else { return }
        let preview = polygonPoints + [point(event)]
        render(path: ShapePaths.polygon(preview, closed: false), handles: polygonPoints)
    }

    // MARK: - Keyboard

    override func keyDown(with event: NSEvent) {
        let key = event.charactersIgnoringModifiers?.lowercased() ?? ""
        let command = event.modifierFlags.contains(.command)

        switch event.keyCode {
        case 53: // Esc
            session?.cancel()
            return
        case 36, 76: // Return / Enter
            if phase == .polygon, polygonPoints.count >= 3 {
                finish(with: ShapePaths.polygon(polygonPoints, closed: true))
            } else if phase == .done {
                output(.copy)
            }
            return
        case 51: // Delete: remove the last polygon corner
            if phase == .polygon, !polygonPoints.isEmpty {
                polygonPoints.removeLast()
                render(path: ShapePaths.polygon(polygonPoints, closed: false), handles: polygonPoints)
            }
            return
        default:
            break
        }

        if command && key == "s" { output(.save); return }
        if command && key == "c" { output(.copy); return }
        if !command && key == "r" { reset(); return }
        if !command, let n = Int(key), let tool = ShapeTool(rawValue: n - 1) {
            session?.select(tool)
            return
        }
        super.keyDown(with: event)
    }

    override func cancelOperation(_ sender: Any?) {
        session?.cancel()
    }
}

/// Layer-hosting view for the image and shape layers. It ignores clicks so they
/// reach the OverlayView behind it.
private final class LayerCanvas: NSView {
    override init(frame: NSRect) {
        super.init(frame: frame)
        layer = CALayer()
        wantsLayer = true
    }

    @available(*, unavailable)
    required init?(coder: NSCoder) { fatalError() }

    override func hitTest(_ point: NSPoint) -> NSView? { nil }
}
