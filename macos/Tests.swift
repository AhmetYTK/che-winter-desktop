import AppKit

@main
struct Tests {
    static func main() throws {
        _ = NSApplication.shared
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
        let normal = effects.snow.emitterCells!.first!.birthRate
        effects.configure(size: bounds.size, options: Options(eco: true))
        precondition(effects.snow.emitterCells!.first!.birthRate < normal)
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
        let fixture = NSWindow(contentRect: NSRect(x: 30, y: 40, width: 620, height: 420),
                               styleMask: [.borderless], backing: .buffered, defer: false)
        fixture.orderFrontRegardless()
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
