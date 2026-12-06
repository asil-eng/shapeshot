import AppKit
import CoreGraphics

struct CroppedImage {
    let cgImage: CGImage
    /// Size in points, so Retina captures paste at the right size.
    let pointSize: CGSize

    var bitmap: NSBitmapImageRep {
        let rep = NSBitmapImageRep(cgImage: cgImage)
        rep.size = pointSize
        return rep
    }

    var pngData: Data? { bitmap.representation(using: .png, properties: [:]) }
}

enum ImageCropper {
    /// Cuts `path` out of `image`. Everything outside the path becomes transparent,
    /// and the result is trimmed to the path's bounding box.
    /// `path` is in view points; `viewSize` is the size the image was shown at.
    static func crop(_ image: CGImage, to path: CGPath, viewSize: CGSize) -> CroppedImage? {
        let bounds = path.boundingBoxOfPath
            .intersection(CGRect(origin: .zero, size: viewSize))
            .integral
        guard !bounds.isNull, bounds.width >= 1, bounds.height >= 1 else { return nil }

        let scaleX = CGFloat(image.width) / viewSize.width
        let scaleY = CGFloat(image.height) / viewSize.height
        let pixelWidth = Int((bounds.width * scaleX).rounded())
        let pixelHeight = Int((bounds.height * scaleY).rounded())

        let bitmapInfo = CGImageAlphaInfo.premultipliedLast.rawValue
        let context = image.colorSpace.flatMap {
            CGContext(data: nil, width: pixelWidth, height: pixelHeight, bitsPerComponent: 8,
                      bytesPerRow: 0, space: $0, bitmapInfo: bitmapInfo)
        } ?? CGContext(data: nil, width: pixelWidth, height: pixelHeight, bitsPerComponent: 8,
                       bytesPerRow: 0, space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: bitmapInfo)
        guard let context else { return nil }

        context.scaleBy(x: scaleX, y: scaleY)
        context.translateBy(x: -bounds.minX, y: -bounds.minY)
        context.addPath(path)
        context.clip()
        context.interpolationQuality = .none
        context.draw(image, in: CGRect(origin: .zero, size: viewSize))

        guard let output = context.makeImage() else { return nil }
        return CroppedImage(cgImage: output, pointSize: bounds.size)
    }
}
