import AppKit

/// Rounded, blurred panel used for the floating bars.
class FloatingBar: NSVisualEffectView {
    let stack = NSStackView()

    init() {
        super.init(frame: .zero)
        material = .hudWindow
        blendingMode = .withinWindow
        state = .active
        appearance = NSAppearance(named: .vibrantDark)
        wantsLayer = true
        layer?.cornerRadius = 12
        layer?.masksToBounds = true

        stack.translatesAutoresizingMaskIntoConstraints = false
        stack.edgeInsets = NSEdgeInsets(top: 8, left: 10, bottom: 8, right: 10)
        addSubview(stack)
        NSLayoutConstraint.activate([
            stack.leadingAnchor.constraint(equalTo: leadingAnchor),
            stack.trailingAnchor.constraint(equalTo: trailingAnchor),
            stack.topAnchor.constraint(equalTo: topAnchor),
            stack.bottomAnchor.constraint(equalTo: bottomAnchor),
        ])
    }

    @available(*, unavailable)
    required init?(coder: NSCoder) { fatalError() }

    func sizeToFit() {
        layoutSubtreeIfNeeded()
        setFrameSize(fittingSize)
    }
}

/// Tool picker shown at the top of the screen.
final class ToolbarView: FloatingBar {
    private let segmented: NSSegmentedControl
    private let hintLabel = NSTextField(labelWithString: "")
    private let onSelect: (ShapeTool) -> Void

    init(selected: ShapeTool, onSelect: @escaping (ShapeTool) -> Void) {
        self.onSelect = onSelect
        let images = ShapeTool.allCases.map {
            NSImage(systemSymbolName: $0.symbolName, accessibilityDescription: $0.title) ?? NSImage()
        }
        segmented = NSSegmentedControl(images: images, trackingMode: .selectOne, target: nil, action: nil)
        super.init()

        segmented.target = self
        segmented.action = #selector(segmentChanged)
        segmented.segmentStyle = .separated
        for tool in ShapeTool.allCases {
            segmented.setToolTip("\(tool.title) (\(tool.rawValue + 1))", forSegment: tool.rawValue)
            segmented.setWidth(40, forSegment: tool.rawValue)
        }

        hintLabel.font = .systemFont(ofSize: 12)
        hintLabel.textColor = .secondaryLabelColor
        hintLabel.alignment = .center

        stack.orientation = .vertical
        stack.spacing = 6
        stack.addArrangedSubview(segmented)
        stack.addArrangedSubview(hintLabel)

        show(selected)
    }

    func show(_ tool: ShapeTool) {
        segmented.selectedSegment = tool.rawValue
        hintLabel.stringValue = "\(tool.hint)   ·   Esc to cancel"
        sizeToFit()
    }

    @objc private func segmentChanged() {
        guard let tool = ShapeTool(rawValue: segmented.selectedSegment) else { return }
        onSelect(tool)
    }
}

/// Copy / Save / Redraw buttons shown after a shape is drawn.
final class ActionBarView: FloatingBar {
    private let handlers: [() -> Void]

    init(copy: @escaping () -> Void, save: @escaping () -> Void, redraw: @escaping () -> Void, cancel: @escaping () -> Void) {
        handlers = [copy, save, redraw, cancel]
        super.init()
        stack.orientation = .horizontal
        stack.spacing = 6

        let items: [(String, String, String)] = [
            ("Copy", "doc.on.clipboard", "Copy to clipboard (⏎)"),
            ("Save", "square.and.arrow.down", "Save as PNG (⌘S)"),
            ("Redraw", "arrow.uturn.backward", "Draw again (R)"),
            ("Cancel", "xmark", "Cancel (Esc)"),
        ]
        for (index, item) in items.enumerated() {
            let button = NSButton(title: item.0, target: self, action: #selector(buttonPressed(_:)))
            button.image = NSImage(systemSymbolName: item.1, accessibilityDescription: item.0)
            button.imagePosition = .imageLeading
            button.bezelStyle = .rounded
            button.toolTip = item.2
            button.tag = index
            button.refusesFirstResponder = true
            if index == 0 { button.keyEquivalent = "\r" } // shows as the default (blue) button
            stack.addArrangedSubview(button)
        }
        sizeToFit()
    }

    @objc private func buttonPressed(_ sender: NSButton) {
        handlers[sender.tag]()
    }
}
