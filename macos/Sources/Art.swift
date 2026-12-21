import AppKit

enum Art {
    private static func image(_ width: Int, _ height: Int,
                              draw: (CGContext) -> Void) -> CGImage {
        let context = CGContext(data: nil, width: width * 2, height: height * 2,
                                bitsPerComponent: 8, bytesPerRow: 0,
                                space: CGColorSpaceCreateDeviceRGB(),
                                bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
        context.scaleBy(x: 2, y: 2)
        context.setLineCap(.round)
        draw(context)
        return context.makeImage()!
    }

    static let flake = image(6, 6) { c in
        c.setFillColor(gray: 1, alpha: 0.74)
        c.fillEllipse(in: CGRect(x: 0, y: 0, width: 6, height: 6))
    }

    static let crystals = image(148, 60) { c in
        c.setStrokeColor(red: 0.82, green: 0.93, blue: 1, alpha: 0.37)
        c.setLineWidth(0.5)
        for _ in 0..<56 {
            c.saveGState()
            let x = CGFloat.random(in: 0...145)
            c.translateBy(x: x, y: .random(in: 0...max(1, 40 - x * 0.32)))
            let length = CGFloat.random(in: 1...12)
            for _ in 0..<6 {
                c.rotate(by: .pi / 3)
                c.move(to: .zero)
                c.addLine(to: CGPoint(x: length, y: 0))
                for side: CGFloat in [-1, 1] {
                    c.move(to: CGPoint(x: length * 0.48, y: 0))
                    c.addLine(to: CGPoint(x: length * 0.75, y: side * length * 0.24))
                }
            }
            c.strokePath()
            c.restoreGState()
        }
    }

    private static func symbol(_ text: String, size: CGFloat, x: CGFloat, y: CGFloat) {
        (text as NSString).draw(at: CGPoint(x: x, y: y),
                                withAttributes: [.font: NSFont.systemFont(ofSize: size)])
    }

    static let gift = image(24, 24) { c in
        NSGraphicsContext.saveGraphicsState()
        NSGraphicsContext.current = NSGraphicsContext(cgContext: c, flipped: false)
        symbol("🎁", size: 18, x: 1, y: 1)
        NSGraphicsContext.restoreGraphicsState()
    }

    static let sleigh = image(206, 68) { c in
        NSGraphicsContext.saveGraphicsState()
        NSGraphicsContext.current = NSGraphicsContext(cgContext: c, flipped: false)
        c.setStrokeColor(red: 1, green: 0.79, blue: 0.34, alpha: 1)
        c.setLineWidth(1.6)
        c.move(to: CGPoint(x: 48, y: 27))
        c.addQuadCurve(to: CGPoint(x: 180, y: 40), control: CGPoint(x: 96, y: 6))
        c.strokePath()
        symbol("🎁", size: 22, x: 4, y: 22)
        symbol("🎅", size: 30, x: 22, y: 24)
        c.translateBy(x: 206, y: 0)
        c.scaleBy(x: -1, y: 1)
        symbol("🛷", size: 54, x: 143, y: 0)
        for i in 0..<3 {
            symbol("🦌", size: 37, x: CGFloat(i * 43), y: CGFloat(19 - i * 5))
        }
        NSGraphicsContext.restoreGraphicsState()
    }
}

extension Art {
    static let parcels: [CGImage] = [0xc92746, 0x158567, 0x3886aa, 0xe69236, 0x88508d].map { rgb in
        image(36, 36) { c in
            c.setFillColor(red: CGFloat(rgb >> 16) / 255, green: CGFloat((rgb >> 8) & 255) / 255,
                           blue: CGFloat(rgb & 255) / 255, alpha: 1)
            c.addPath(CGPath(roundedRect: CGRect(x: 4, y: 1, width: 28, height: 23),
                             cornerWidth: 4, cornerHeight: 4, transform: nil))
            c.fillPath()
            c.fill(CGRect(x: 2, y: 19, width: 32, height: 7))
            c.setFillColor(gray: 0, alpha: 0.18)
            c.fill(CGRect(x: 4, y: 17, width: 28, height: 2))
            c.setFillColor(red: 1, green: 0.88, blue: 0.6, alpha: 1)
            c.fill(CGRect(x: 15, y: 1, width: 6, height: 26))
            c.setStrokeColor(red: 1, green: 0.88, blue: 0.6, alpha: 1)
            c.setLineWidth(3)
            for x: CGFloat in [9, 18] {
                c.strokeEllipse(in: CGRect(x: x, y: 26, width: 9, height: 8))
            }
            c.setFillColor(gray: 1, alpha: 0.9)
            for x: CGFloat in [9, 26] { c.fillEllipse(in: CGRect(x: x, y: 8, width: 2, height: 2)) }
        }
    }

    static let candy = image(32, 36) { c in
        c.translateBy(x: 5, y: 33)
        c.rotate(by: 0.37)
        let path = CGMutablePath()
        path.move(to: .zero)
        path.addLine(to: CGPoint(x: 0, y: -23))
        path.addArc(center: CGPoint(x: 7, y: -23), radius: 7, startAngle: .pi, endAngle: 2 * .pi, clockwise: false)
        c.setLineWidth(6)
        c.setStrokeColor(gray: 1, alpha: 1)
        c.addPath(path)
        c.strokePath()
        c.setLineCap(.butt)
        c.setLineDash(phase: 0, lengths: [4, 5])
        c.setStrokeColor(red: 0.88, green: 0.08, blue: 0.2, alpha: 1)
        c.addPath(path)
        c.strokePath()
    }
}
