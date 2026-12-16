import AppKit
import ApplicationServices

struct Target: Equatable {
    let pid: pid_t
    let number: Int
    let bounds: CGRect

    func screenFrame(primaryHeight: CGFloat) -> CGRect {
        CGRect(x: bounds.minX, y: primaryHeight - bounds.maxY,
               width: bounds.width, height: bounds.height)
    }

    static func find(pid: pid_t, windows: [[String: Any]]) -> Target? {
        for row in windows {
            guard row[kCGWindowOwnerPID as String] as? Int == Int(pid),
                  row[kCGWindowLayer as String] as? Int == 0,
                  let number = row[kCGWindowNumber as String] as? Int,
                  let data = row[kCGWindowBounds as String] as? NSDictionary,
                  let rect = CGRect(dictionaryRepresentation: data),
                  rect.width >= 320, rect.height >= 240 else { continue }
            return Target(pid: pid, number: number, bounds: rect)
        }
        return nil
    }

    static func current(background: Bool) -> Target? {
        guard let app = NSRunningApplication.runningApplications(
            withBundleIdentifier: "com.openai.chat").first(where: { !$0.isHidden && !$0.isTerminated }),
              background || app.isActive,
              let windows = CGWindowListCopyWindowInfo(
                [.optionOnScreenOnly, .excludeDesktopElements], kCGNullWindowID
              ) as? [[String: Any]] else { return nil }
        return find(pid: app.processIdentifier, windows: windows)
    }

    // Accessibility and Quartz use a top-left origin. The effect layer starts at bottom left.
    func composerFrame(_ rect: CGRect) -> CGRect? {
        guard bounds.contains(rect), rect.width >= max(180, bounds.width * 0.28),
              rect.height >= 22, rect.height <= bounds.height * 0.55,
              rect.midY > bounds.minY + bounds.height * 0.34,
              rect.maxX > bounds.midX else { return nil }
        return CGRect(x: rect.minX - bounds.minX, y: bounds.maxY - rect.maxY,
                      width: rect.width, height: rect.height)
    }
}

// Confine all potentially blocking cross-process calls to one worker.
final class ComposerReader {
    static let changed = Notification.Name("WinterComposerGeometry")
    private var observer: AXObserver?
    private var expires = 0.0
    private var cached: AXUIElement?

    func reset() {
        if let observer {
            CFRunLoopRemoveSource(CFRunLoopGetMain(), AXObserverGetRunLoopSource(observer), .commonModes)
        }
        observer = nil
        cached = nil
    }

    private func observe(_ node: AXUIElement, pid: pid_t) {
        var handle: AXObserver?
        let callback: AXObserverCallback = { _, _, _, _ in
            NotificationCenter.default.post(name: ComposerReader.changed, object: nil)
        }
        guard AXObserverCreate(pid, callback, &handle) == .success, let handle else { return }
        let resized = AXObserverAddNotification(handle, node, kAXResizedNotification as CFString, nil)
        let moved = AXObserverAddNotification(handle, node, kAXMovedNotification as CFString, nil)
        guard resized == .success || moved == .success else { return }
        observer = handle
        CFRunLoopAddSource(CFRunLoopGetMain(), AXObserverGetRunLoopSource(handle), .commonModes)
    }

    var hasNotifications: Bool { observer != nil }

    private var previous: Target?

    private func attribute(_ node: AXUIElement, _ name: String) -> CFTypeRef? {
        var value: CFTypeRef?
        guard AXUIElementCopyAttributeValue(node, name as CFString, &value) == .success
        else { return nil }
        return value
    }

    private func frame(_ node: AXUIElement) -> CGRect? {
        guard let p = attribute(node, kAXPositionAttribute),
              let s = attribute(node, kAXSizeAttribute),
              CFGetTypeID(p) == AXValueGetTypeID(), CFGetTypeID(s) == AXValueGetTypeID()
        else { return nil }
        var position = CGPoint.zero
        var size = CGSize.zero
        guard AXValueGetValue(p as! AXValue, .cgPoint, &position),
              AXValueGetValue(s as! AXValue, .cgSize, &size) else { return nil }
        return CGRect(origin: position, size: size)
    }

    func read(_ target: Target) -> CGRect? {
        if previous != target || CACurrentMediaTime() >= expires {
            reset()
            previous = target
        }
        if let node = cached, let rect = frame(node), let local = target.composerFrame(rect) {
            return local
        }
        reset()
        let app = AXUIElementCreateApplication(target.pid)
        AXUIElementSetMessagingTimeout(app, 0.08)
        guard let windows = attribute(app, kAXWindowsAttribute) as? [AXUIElement],
              let window = windows.first(where: {
                  guard let r = frame($0) else { return false }
                  return r.insetBy(dx: -3, dy: -3).contains(target.bounds)
                      && target.bounds.insetBy(dx: -3, dy: -3).contains(r)
              }) else { return nil }
        var pending = [window]
        let deadline = CACurrentMediaTime() + 0.18
        for _ in 0..<180 {
            guard let node = pending.popLast(), CACurrentMediaTime() < deadline else { break }
            let role = attribute(node, kAXRoleAttribute) as? String
            if role == kAXTextAreaRole, let rect = frame(node),
               let local = target.composerFrame(rect) {
                cached = node
                expires = CACurrentMediaTime() + 5
                observe(node, pid: target.pid)
                return local
            }
            if role == kAXStaticTextRole || role == kAXButtonRole { continue }
            if let children = attribute(node, kAXChildrenAttribute) as? [AXUIElement] {
                pending.append(contentsOf: children.suffix(180))
            }
        }
        return nil
    }
}
