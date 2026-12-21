import AppKit
import QuartzCore

// Resting boxes have no running animations. Only columns touched by a sweep move.
final class GiftPile {
    let layer = CALayer()
    private var columns = [[CALayer]]()
    private var pitch: CGFloat = 0
    private var size = CGSize.zero
    private var rows = 0
    private var filling = false
    private var composer: CGRect?
    private var settlingUntil = 0.0
    private var lastPoint: CGPoint?
    private var debris = [CALayer]()
    private(set) var count = 0

    func clear() {
        layer.sublayers = nil
        columns.removeAll()
        debris.removeAll()
        size = .zero
        count = 0
        lastPoint = nil
    }

    func layout(_ area: CGSize, fill: Bool, avoiding rect: CGRect?) {
        let exclusion = fill ? nil : rect
        guard area != size || filling != fill || exclusion != composer else { return }
        let old = columns.flatMap { $0 }
        let scale = area.width / max(1, size.width)
        clear()
        size = area
        filling = fill
        composer = exclusion
        layer.frame = CGRect(origin: .zero, size: size)
        let minimum: CGFloat = fill ? 36 : 20
        pitch = max(minimum, size.width / 96, size.height / 54)
        rows = min(fill ? 54 : 4, Int(size.height / pitch))
        columns = Array(repeating: [], count: max(1, Int(size.width / pitch)))
        for box in old {
            box.removeAllAnimations()
            place(box, from: CGPoint(x: box.position.x * scale, y: 0), animate: false)
        }
    }

    func drop(from point: CGPoint) {
        let box = CALayer()
        box.contents = Art.parcels.randomElement()
        place(box, from: point, animate: true)
    }

    private func place(_ box: CALayer, from point: CGPoint, animate: Bool) {
        guard !columns.isEmpty else { return }
        let width = size.width / CGFloat(columns.count)
        let origin = min(columns.count - 1, max(0, Int(point.x / width)))
        for distance in columns.indices {
            for index in [origin - distance, origin + distance] where columns.indices.contains(index) {
                let row = columns[index].count
                guard row < rows else { continue }
                let center = CGPoint(x: (CGFloat(index) + 0.5) * width, y: (CGFloat(row) + 0.5) * pitch)
                if let rect = composer, abs(center.x - rect.midX) < (rect.width + pitch) / 2,
                   center.y + pitch / 2 + 4 > rect.minY { continue }
                box.bounds.size = CGSize(width: pitch * 0.92, height: pitch * 0.92)
                layer.addSublayer(box)
                columns[index].append(box)
                count += 1
                if animate {
                    var source = point
                    if source.y < center.y { source.y = size.height + pitch }
                    fall(box, from: source, to: center)
                } else {
                    box.position = center
                }
                return
            }
        }
    }

    private func fall(_ box: CALayer, from source: CGPoint, to end: CGPoint) {
        let motion = CABasicAnimation(keyPath: "position")
        motion.fromValue = NSValue(point: source)
        motion.toValue = NSValue(point: end)
        motion.duration = max(0.12, sqrt(Double(abs(source.y - end.y)) / 650))
        motion.timingFunction = CAMediaTimingFunction(name: .easeIn)
        settlingUntil = max(settlingUntil, CACurrentMediaTime() + motion.duration + 0.1)
        box.position = end
        box.add(motion, forKey: "fall")
    }

    func sweep(to point: CGPoint?) {
        defer { lastPoint = point }
        guard filling, let point, count > 0 else { return }
        if point == lastPoint && CACurrentMediaTime() > settlingUntil { return }
        let start = lastPoint ?? point
        let dx = point.x - start.x, dy = point.y - start.y
        let radius: CGFloat = 88
        for index in columns.indices {
            guard let first = columns[index].first,
                  first.position.x >= min(start.x, point.x) - radius,
                  first.position.x <= max(start.x, point.x) + radius else { continue }
            var kept = [CALayer]()
            for box in columns[index] {
                let center = box.position
                let dot = (center.x - start.x) * dx + (center.y - start.y) * dy
                let t = max(0, min(1, dot / max(1, dx * dx + dy * dy)))
                let x = center.x - start.x - t * dx
                let y = center.y - start.y - t * dy
                if hypot(x, y) < radius && box.animation(forKey: "fall") == nil {
                    scatter(box, direction: x < 0 ? -1 : 1)
                    count -= 1
                } else {
                    let floor = (CGFloat(kept.count) + 0.5) * pitch
                    if floor < center.y {
                        fall(box, from: box.presentation()?.position ?? center,
                             to: CGPoint(x: center.x, y: floor))
                    }
                    kept.append(box)
                }
            }
            columns[index] = kept
        }
    }

    private func scatter(_ box: CALayer, direction: CGFloat) {
        guard debris.count < 96 else { box.removeFromSuperlayer(); return }
        let center = box.position
        let speed = CGFloat.random(in: 360...610)
        let duration = sqrt(Double(center.y + pitch) / 570) + 0.7
        let arc = CAKeyframeAnimation(keyPath: "position")
        arc.values = (0...48).map { i -> NSValue in
            let t = CGFloat(duration) * CGFloat(i) / 48
            let travel = (1 - exp(-1.6 * t)) / 1.6
            return NSValue(point: CGPoint(x: center.x + direction * speed * travel,
                                          y: center.y + 340 * t - 570 * t * t))
        }
        arc.duration = duration
        let turn = CABasicAnimation(keyPath: "transform.rotation")
        turn.fromValue = 0
        turn.toValue = direction * 5
        turn.duration = duration
        box.position.y = -pitch
        box.add(arc, forKey: "throw")
        box.add(turn, forKey: "spin")
        debris.append(box)
    }

    func prune() {
        guard !debris.isEmpty else { return }
        debris.removeAll { box in
            guard box.animation(forKey: "throw") == nil else { return false }
            box.removeFromSuperlayer()
            return true
        }
    }
}
