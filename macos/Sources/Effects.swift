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
    // Missing keys in Preview 1 preferences decode as nil.
    var performance: Bool?
    var gifts: Bool?
    var fill: Bool?
    var candy: Bool?

    var fast: Bool { performance == true && !eco }
    var collecting: Bool { fast && santa && gifts == true }
    var showInBackground: Bool { fast || background }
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
    let pile = GiftPile()
    private let candy = CALayer()
    let snow = CALayer()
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
        candy.contents = Art.candy
        candy.bounds.size = CGSize(width: 24, height: 27)
        for layer in [snow, rim, frost, sleigh, candy] as [CALayer] {
            layer.isHidden = true
            addSublayer(layer)
        }
    }

    func pointer(_ point: CGPoint?) {
        let local = point.flatMap { bounds.contains($0) ? $0 : nil }
        candy.isHidden = local == nil || configured?.fast != true || configured?.candy != true
        if let local, !candy.isHidden { candy.position = CGPoint(x: local.x + 14, y: local.y - 17) }
        pile.sweep(to: local)
    }

    override init(layer: Any) { super.init(layer: layer) }
    required init?(coder: NSCoder) { fatalError("Programmatic layer") }

    func configure(size: CGSize, options: Options) {
        guard configured != options || bounds.size != size else { layoutPile(); return }
        if bounds.size != size || !options.santa { stopFlight() }
        bounds.size = size
        position = CGPoint(x: size.width / 2, y: size.height / 2)
        rim.frame = CGRect(x: 0, y: size.height - 2, width: size.width, height: 2)
        rim.isHidden = !options.rim
        if !options.frost { showFrost(nil) }
        if snow.frame.size != size || configured?.snow != options.snow ||
            configured?.speed != options.speed || configured?.density != options.density ||
            configured?.eco != options.eco {
            configureSnow(options)
        }
        if !options.collecting || configured?.fill != options.fill { pile.clear() }
        configured = options
        if pile.layer.superlayer == nil { insertSublayer(pile.layer, below: sleigh) }
        layoutPile()
        pointer(nil)
    }

    // Start at staggered phases so snow is visible immediately, even on a short visit.
    private func configureSnow(_ options: Options) {
        snow.frame = bounds
        snow.sublayers = nil
        snow.isHidden = !options.snow
        guard options.snow else { return }
        let size = bounds.size
        let density = options.density * (options.eco ? 0.38 : 1)
        let count = max(6, Int(min(260, size.width * size.height / 4700) * density))
        for index in 0..<count {
            let flake = CALayer()
            let diameter = CGFloat.random(in: 2.2...4.8)
            flake.bounds.size = CGSize(width: diameter, height: diameter)
            flake.contents = Art.flake
            flake.opacity = Float.random(in: 0.54...1)
            let x = CGFloat.random(in: 0...size.width)
            let start = CGPoint(x: x, y: size.height + 4)
            let end = CGPoint(x: x + CGFloat.random(in: -36...36), y: -4)
            let motion = CABasicAnimation(keyPath: "position")
            motion.fromValue = NSValue(point: start)
            motion.toValue = NSValue(point: end)
            motion.duration = Double(size.height + 8) / (44 + 100 * options.speed) * Double.random(in: 0.8...1.3)
            motion.timeOffset = motion.duration * Double(index) / Double(count)
            motion.repeatCount = .infinity
            flake.position = start
            snow.addSublayer(flake)
            flake.add(motion, forKey: "snowfall")
        }
    }

    private func layoutPile() {
        guard let options = configured, options.collecting else { return }
        pile.layout(bounds.size, fill: options.fill == true, avoiding: frost.isHidden ? nil : frost.frame)
    }

    func showFrost(_ rect: CGRect?) {
        defer { layoutPile() }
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
        guard let point = sleigh.presentation()?.position, bounds.contains(point) else { return }
        if configured?.collecting == true {
            pile.drop(from: point)
            return
        }
        guard presents.count < 18 else { return }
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
