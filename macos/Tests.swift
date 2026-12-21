import AppKit

@main
struct Tests {
    static func main() throws {
        _ = NSApplication.shared
        precondition(Target.matches(bundle: "com.openai.chat", name: nil))
        precondition(Target.matches(bundle: "com.openai.chatgpt", name: "ChatGPT"))
        precondition(!Target.matches(bundle: "org.example.browser", name: "ChatGPT"))
        let bounds = CGRect(x: -900, y: -120, width: 800, height: 610)
        let target = Target(pid: 12, number: 45, bounds: bounds)
        let row: [String: Any] = [
            kCGWindowOwnerPID as String: 12, kCGWindowNumber as String: 45,
            kCGWindowLayer as String: 0, kCGWindowBounds as String: bounds.dictionaryRepresentation
        ]
        precondition(Target.find(pid: 12, windows: [row]) == target)
        precondition(Target.find(pid: 13, windows: [row]) == nil)
        precondition(target.screenFrame(primaryHeight: 1080).minY == 590)
        let effects = Effects()
        let options = Options(frost: true)
        effects.configure(size: bounds.size, options: options)
        for height: CGFloat in [46, 78, 204, 46] {
            let rect = CGRect(x: -800, y: 460 - height, width: 600, height: height)
            let local = target.composerFrame(rect)
            precondition(local?.minY == 30)
            effects.showFrost(local)
            precondition(effects.frost.frame == local && !effects.frost.isHidden)
        }
        precondition(target.composerFrame(bounds) == nil)
        effects.showFrost(nil)
        precondition(effects.frost.isHidden)
        precondition(effects.snow.sublayers?.first?.animation(forKey: "snowfall") != nil)
        let normal = effects.snow.sublayers!.count
        effects.configure(size: bounds.size, options: Options(eco: true))
        precondition(effects.snow.sublayers!.count < normal)
        for route in Route.allCases {
            for reverse in [true, false] {
                let middle = route.point(0.5, size: bounds.size, reverse: reverse)
                precondition(CGRect(origin: .zero, size: bounds.size).contains(middle))
            }
        }
        effects.fly()
        effects.stopFlight()
        let encoded = try JSONEncoder().encode(options)
        let decoded = try JSONDecoder().decode(Options.self, from: encoded)
        precondition(decoded == options)
        var legacy = try JSONSerialization.jsonObject(with: encoded) as! [String: Any]
        legacy.removeValue(forKey: "performance")
        let restored = try JSONDecoder().decode(Options.self, from: JSONSerialization.data(withJSONObject: legacy))
        precondition(restored.frost && !restored.fast && !restored.collecting)
        var high = Options(performance: true, gifts: true, fill: true)
        precondition(high.showInBackground && high.collecting)
        high.eco = true
        precondition(!high.fast && !high.collecting)
        let pile = GiftPile()
        let area = CGSize(width: 360, height: 360)
        pile.layout(area, fill: false, avoiding: nil)
        for _ in 0..<100 { pile.drop(from: CGPoint(x: 120, y: 250)) }
        precondition(pile.count == 72)
        pile.layout(area, fill: false, avoiding: CGRect(x: 0, y: 26, width: 360, height: 80))
        precondition(pile.count == 18)
        pile.clear()
        pile.layout(area, fill: true, avoiding: nil)
        for _ in 0..<110 { pile.drop(from: CGPoint(x: 150, y: 300)) }
        precondition(pile.count == 100)
        pile.layer.sublayers?.forEach { $0.removeAllAnimations() }
        pile.sweep(to: CGPoint(x: -100, y: 18))
        pile.sweep(to: CGPoint(x: 359, y: 18))
        precondition(pile.count == 70, "Expected 70 remaining, got \(pile.count)")
        pile.clear()
        precondition(pile.count == 0 && (pile.layer.sublayers ?? []).isEmpty)
        print("Migration, performance, stacking, composer clearance and pointer sweep passed")
        let fixture = NSWindow(contentRect: NSRect(x: 30, y: 40, width: 620, height: 420),
                               styleMask: [.borderless], backing: .buffered, defer: false)
        fixture.orderFrontRegardless()
        // AppKit ordering is asynchronous with respect to the Quartz window list.
        fixture.display()
        var detected: Target?
        var ownWindows = [[String: Any]]()
        for _ in 0..<40 {
            CATransaction.flush()
            RunLoop.main.run(until: Date(timeIntervalSinceNow: 0.05))
            let windows = CGWindowListCopyWindowInfo(.optionOnScreenOnly, kCGNullWindowID) as! [[String: Any]]
            ownWindows = windows.filter { ($0[kCGWindowOwnerPID as String] as? NSNumber)?.int32Value == getpid() }
            detected = Target.find(pid: getpid(), windows: windows)
            if detected?.number == fixture.windowNumber { break }
        }
        if detected?.number != fixture.windowNumber {
            fatalError("Missing window \(fixture.windowNumber) in \(ownWindows)")
        }
        print("Actual Quartz window discovery and snow animation passed")
        var visible = true
        let controller = Winter { _ in
            guard visible else { return nil }
            var frame = fixture.frame
            frame.origin.y = NSScreen.screens.first!.frame.height - frame.maxY
            return Target(pid: getpid(), number: fixture.windowNumber, bounds: frame)
        }
        precondition(controller.panel.isVisible && controller.panel.ignoresMouseEvents)
        precondition(controller.panel.frame == fixture.frame)
        fixture.setFrame(CGRect(x: 75, y: 100, width: 710, height: 500), display: true)
        controller.refresh()
        precondition(controller.panel.frame == fixture.frame)
        visible = false
        controller.refresh()
        precondition(!controller.panel.isVisible && controller.effects.superlayer == nil)
        fixture.orderOut(nil)
        print("Live panel placement, click-through, resize and hide passed")
        print("Geometry, attachments, routes, preferences and effects passed")
    }
}
