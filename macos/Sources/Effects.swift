import AppKit
import QuartzCore

struct Options: Codable, Equatable {
    var enabled = true
    var snow = true
    var density = 0.55
    var speed = 0.5
    var rim = true
    var frost = false
    var santa = true
    var eco = false
    var background = false
}

enum Route: CaseIterable {
    case rise, dive, wave, arc, glide, swoop

    func point(_ t: CGFloat, size: CGSize, reverse: Bool) -> CGPoint {
        let y: CGFloat
        switch self {
        case .rise: y = 0.18 + 0.66 * t
        case .dive: y = 0.85 - 0.64 * t
        case .wave: y = 0.60 + 0.17 * sin(4 * .pi * t)
        case .arc: y = 0.30 + 0.52 * sin(.pi * t)
        case .glide: y = 0.79 + 0.04 * sin(6 * .pi * t)
        case .swoop: y = 0.83 - 0.55 * sin(.pi * t)
        }
        return CGPoint(x: (size.width + 240) * (reverse ? 1 - t : t) - 120,
                       y: size.height * y)
    }
}

final class Effects: CALayer {
    let snow = CAEmitterLayer()
    let rim = CALayer()
    let frost = CAShapeLayer()
    private let sleigh = CALayer()
    private var presents = [CALayer]()
    private var previous: Route?
    private var configured: Options?

    override init() {
        super.init()
        masksToBounds = true
        cornerRadius = 12
        snow.emitterShape = .line
        snow.emitterMode = .surface
        rim.backgroundColor = NSColor.white.withAlphaComponent(0.42).cgColor
        frost.fillColor = nil
        frost.strokeColor = NSColor(calibratedRed: 0.71, green: 0.88, blue: 1, alpha: 0.46).cgColor
        frost.lineWidth = 1
        frost.masksToBounds = true
        for opposite in [false, true] {
            let branch = CALayer()
            branch.contents = Art.crystals
            branch.contentsGravity = .resize
            branch.name = opposite ? "upper" : "lower"
            if opposite { branch.setAffineTransform(CGAffineTransform(rotationAngle: .pi)) }
            frost.addSublayer(branch)
        }
        sleigh.bounds.size = CGSize(width: 206, height: 68)
        sleigh.contents = Art.sleigh
        for layer in [snow, rim, frost, sleigh] as [CALayer] {
            layer.isHidden = true
            addSublayer(layer)
        }
    }

    override init(layer: Any) { super.init(layer: layer) }
    required init?(coder: NSCoder) { fatalError("Programmatic layer") }

    func configure(size: CGSize, options: Options) {
        guard configured != options || bounds.size != size else { return }
        if bounds.size != size || !options.santa { stopFlight() }
        bounds.size = size
        position = CGPoint(x: size.width / 2, y: size.height / 2)
        rim.frame = CGRect(x: 0, y: size.height - 2, width: size.width, height: 2)
        rim.isHidden = !options.rim
        if !options.frost { showFrost(nil) }
        snow.frame = bounds
        snow.emitterPosition = CGPoint(x: size.width / 2, y: size.height + 5)
        snow.emitterSize = CGSize(width: size.width, height: 1)
        snow.isHidden = !options.snow
        let cell = CAEmitterCell()
        cell.contents = Art.flake
        cell.scale = 0.27
        cell.scaleRange = 0.15
        cell.emissionLongitude = -.pi / 2
        cell.emissionRange = 0.23
        cell.velocity = CGFloat(44 + 100 * options.speed)
        cell.velocityRange = 12
        cell.lifetime = Float((size.height + 12) / (cell.velocity - 14))
        let count = min(320, size.width * size.height / 4700) * options.density
        cell.birthRate = Float(count * (options.eco ? 0.38 : 1)) / cell.lifetime
        cell.alphaRange = 0.2
        snow.emitterCells = options.snow ? [cell] : []
        configured = options
    }

    func showFrost(_ rect: CGRect?) {
        guard let rect else { frost.isHidden = true; return }
        if !frost.isHidden && frost.frame == rect { return }
        frost.isHidden = false
        frost.frame = rect
        let radius = min(26, rect.height / 2)
        frost.cornerRadius = radius
        frost.path = CGPath(roundedRect: frost.bounds.insetBy(dx: 0.6, dy: 0.6),
                            cornerWidth: radius, cornerHeight: radius, transform: nil)
        for corner in frost.sublayers ?? [] {
            let upper = corner.name == "upper"
            let h = min(rect.height * 0.64, 60)
            let w = min(rect.width * 0.34, 148)
            corner.bounds.size = CGSize(width: w, height: h)
            corner.position = CGPoint(x: upper ? rect.width - w / 2 : w / 2,
                                      y: upper ? rect.height - h / 2 : h / 2)
        }
    }

    func fly() {
        stopFlight()
        let route = Route.allCases.filter { $0 != previous }.randomElement() ?? .rise
        previous = route
        let reverse = Bool.random()
        sleigh.isHidden = false
        sleigh.setAffineTransform(CGAffineTransform(scaleX: reverse ? -1 : 1, y: 1))
        let flight = CAKeyframeAnimation(keyPath: "position")
        flight.values = (0...80).map {
            NSValue(point: route.point(CGFloat($0) / 80, size: bounds.size, reverse: reverse))
        }
        flight.duration = 6
        sleigh.position = CGPoint(x: -140, y: -90)
        sleigh.add(flight, forKey: "flight")
    }

    var sleighFrame: CGRect? {
        guard !sleigh.isHidden, sleigh.animation(forKey: "flight") != nil else { return nil }
        return sleigh.presentation()?.frame
    }

    func drop() {
        guard presents.count < 18, let point = sleigh.presentation()?.position, bounds.contains(point) else { return }
        for offset in [-18, 0, 18] {
            let box = CALayer()
            box.contents = Art.gift
            box.bounds.size = CGSize(width: 21, height: 21)
            box.position = CGPoint(x: point.x + CGFloat(offset), y: -25)
            let fall = CABasicAnimation(keyPath: "position.y")
            fall.fromValue = point.y - 15
            fall.toValue = -25
            fall.duration = .random(in: 1.1...1.9)
            fall.timingFunction = CAMediaTimingFunction(name: .easeIn)
            box.add(fall, forKey: "fall")
            addSublayer(box)
            presents.append(box)
        }
    }

    func stopFlight() {
        sleigh.removeAllAnimations()
        sleigh.isHidden = true
        presents.forEach { $0.removeFromSuperlayer() }
        presents.removeAll()
    }
}
