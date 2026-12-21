import AppKit
import SwiftUI

// A per-user advisory lock survives renames of the app, but not process exit.
final class LaunchLock {
    private var fd: Int32 = -1

    func acquire() -> Bool {
        if fd >= 0 { return true }
        let url = FileManager.default.temporaryDirectory
            .appendingPathComponent("io.github.AhmetYTK.cheWinter.lock")
        fd = open(url.path, O_CREAT | O_RDWR | O_EXLOCK | O_NONBLOCK | O_NOFOLLOW | O_CLOEXEC, 0o600)
        return fd >= 0
    }

    deinit {
        if fd >= 0 { close(fd) }
    }
}

#if !FIXTURE
final class WinterDelegate: NSObject, NSApplicationDelegate {
    private let lock = LaunchLock()
    private let reopen = Notification.Name("io.github.AhmetYTK.cheWinter.reopen")
    private var settings: NSWindow?
    lazy var winter = Winter()

    func applicationWillFinishLaunching(_ notification: Notification) {
        guard lock.acquire() else {
            if errno == EWOULDBLOCK {
                DistributedNotificationCenter.default().postNotificationName(
                    reopen, object: nil, userInfo: nil, deliverImmediately: true)
            } else {
                let alert = NSAlert()
                alert.messageText = "che Winter başlatılamadı"
                alert.informativeText = "Geçici klasöre erişilemiyor. Uygulamayı yeniden açmayı dene."
                alert.runModal()
            }
            exit(0)
        }
        DistributedNotificationCenter.default().addObserver(
            self, selector: #selector(handleReopen(_:)), name: reopen, object: nil)
    }

    func applicationDidFinishLaunching(_ notification: Notification) {
        _ = winter
        let defaults = UserDefaults.standard
        if !defaults.bool(forKey: "introducedMenuBar") {
            showSettings()
            defaults.set(true, forKey: "introducedMenuBar")
        }
    }

    func applicationShouldHandleReopen(_ sender: NSApplication, hasVisibleWindows flag: Bool) -> Bool {
        showSettings()
        return false
    }

    @objc private func handleReopen(_ note: Notification) { showSettings() }

    @objc private func showSettings() {
        if settings == nil {
            let window = NSWindow(contentViewController: NSHostingController(rootView: Controls(winter: winter)))
            window.title = "che Winter"
            window.styleMask = [.titled, .closable]
            window.isReleasedWhenClosed = false
            window.center()
            settings = window
        }
        if #available(macOS 14, *) { NSApp.activate() } else { NSApp.activate(ignoringOtherApps: true) }
        settings?.makeKeyAndOrderFront(nil)
    }
}
#endif
