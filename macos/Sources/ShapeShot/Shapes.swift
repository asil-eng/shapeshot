import CoreGraphics
import Foundation

enum ShapeTool: Int, CaseIterable {
    case freehand, rectangle, ellipse, polygon, star, heart

    var title: String {
        switch self {
        case .freehand: "Freehand"
        case .rectangle: "Rectangle"
        case .ellipse: "Ellipse"
        case .polygon: "Polygon"
        case .star: "Star"
        case .heart: "Heart"
        }
    }

    var symbolName: String {
        switch self {
        case .freehand: "lasso"
        case .rectangle: "rectangle"
        case .ellipse: "circle"
        case .polygon: "pentagon"
        case .star: "star"
        case .heart: "heart"
        }
    }

    var hint: String {
        switch self {
        case .freehand: "Hold and draw around what you want to capture"
        case .rectangle: "Drag to select · hold ⇧ for a square"
        case .ellipse: "Drag to select · hold ⇧ for a circle"
        case .polygon: "Click to add corners · double-click, ⏎ or click the first point to finish"
        case .star, .heart: "Drag to size the shape · hold ⇧ to keep proportions"
        }
    }

    /// Tools that are sized by dragging a box.
    var isBoxShape: Bool {
        switch self {
        case .rectangle, .ellipse, .star, .heart: true
        case .freehand, .polygon: false
        }
    }
}

/// All paths use view coordinates (origin bottom-left, y up).
enum ShapePaths {
    static func box(from a: CGPoint, to b: CGPoint, square: Bool) -> CGRect {
        var dx = b.x - a.x
        var dy = b.y - a.y
        if square {
            let side = max(abs(dx), abs(dy))
            dx = dx < 0 ? -side : side
            dy = dy < 0 ? -side : side
        }
        return CGRect(x: min(a.x, a.x + dx), y: min(a.y, a.y + dy), width: abs(dx), height: abs(dy))
    }

    static func path(for tool: ShapeTool, in r: CGRect) -> CGPath {
        switch tool {
        case .ellipse: CGPath(ellipseIn: r, transform: nil)
        case .star: star(in: r)
        case .heart: heart(in: r)
        default: CGPath(rect: r, transform: nil)
        }
    }

    static func star(in r: CGRect, points: Int = 5, innerRatio: CGFloat = 0.45) -> CGPath {
        let path = CGMutablePath()
        let center = CGPoint(x: r.midX, y: r.midY)
        let rx = r.width / 2, ry = r.height / 2
        let count = points * 2
        for i in 0..<count {
            let angle = CGFloat.pi / 2 + CGFloat(i) * .pi / CGFloat(points)
            let k: CGFloat = i.isMultiple(of: 2) ? 1 : innerRatio
            let p = CGPoint(x: center.x + cos(angle) * rx * k, y: center.y + sin(angle) * ry * k)
            i == 0 ? path.move(to: p) : path.addLine(to: p)
        }
        path.closeSubpath()
        return path
    }

    static func heart(in r: CGRect) -> CGPath {
        let w = r.width, h = r.height
        func p(_ x: CGFloat, _ y: CGFloat) -> CGPoint { CGPoint(x: r.minX + x * w, y: r.minY + y * h) }

        let path = CGMutablePath()
        path.move(to: p(0.5, 0))
        // left half
        path.addCurve(to: p(0, 0.62), control1: p(0.38, 0.14), control2: p(0, 0.36))
        path.addCurve(to: p(0.25, 1), control1: p(0, 0.86), control2: p(0.1, 1))
        path.addCurve(to: p(0.5, 0.78), control1: p(0.4, 1), control2: p(0.5, 0.9))
        // right half
        path.addCurve(to: p(0.75, 1), control1: p(0.5, 0.9), control2: p(0.6, 1))
        path.addCurve(to: p(1, 0.62), control1: p(0.9, 1), control2: p(1, 0.86))
        path.addCurve(to: p(0.5, 0), control1: p(1, 0.36), control2: p(0.62, 0.14))
        path.closeSubpath()
        return path
    }

    /// Smooths a shaky freehand line with quadratic curves through the midpoints.
    static func smooth(_ pts: [CGPoint], closed: Bool) -> CGPath {
        let path = CGMutablePath()
        guard let first = pts.first else { return path }
        path.move(to: first)
        if pts.count < 3 {
            pts.dropFirst().forEach { path.addLine(to: $0) }
        } else {
            for i in 1..<(pts.count - 1) {
                let mid = CGPoint(x: (pts[i].x + pts[i + 1].x) / 2, y: (pts[i].y + pts[i + 1].y) / 2)
                path.addQuadCurve(to: mid, control: pts[i])
            }
            path.addLine(to: pts[pts.count - 1])
        }
        if closed { path.closeSubpath() }
        return path
    }

    static func polygon(_ pts: [CGPoint], closed: Bool) -> CGPath {
        let path = CGMutablePath()
        guard let first = pts.first else { return path }
        path.move(to: first)
        pts.dropFirst().forEach { path.addLine(to: $0) }
        if closed { path.closeSubpath() }
        return path
    }
}

extension CGPoint {
    func distance(to other: CGPoint) -> CGFloat {
        hypot(x - other.x, y - other.y)
    }
}
