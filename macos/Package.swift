// swift-tools-version:5.10
import PackageDescription

let package = Package(
    name: "ShapeShot",
    platforms: [.macOS(.v14)],
    targets: [
        .executableTarget(
            name: "ShapeShot",
            path: "Sources/ShapeShot"
        )
    ]
)
