import SwiftUI
import AppKit
import ServiceManagement

final class Winter: ObservableObject {
    @Published var options: Options {
        didSet {
            if let data = try? JSONEncoder().encode(options) {
                UserDefaults.standard.set(data, forKey: "effects")
            }
            refresh()
        }
    }
    @Published private(set) var status = "ChatGPT bekleniyor"
    let panel = NSPanel(contentRect: .zero, styleMask: [.borderless, .nonactivatingPanel],
                                backing: .buffered, defer: false)
    let effects = Effects()
    private let worker = DispatchQueue(label: "winter.geometry", qos: .userInitiated)
    private let reader = ComposerReader()
    private var target: Target?
    private var timer: Timer?
    private var pointerTimer: Timer?
    private var busy = false
    private var geometryToken: NSObjectProtocol?
    private var geometryDirty = false
    private var nextRead = 0.0
    private var nextFlight = Double.random(in: 180...300)
    private var previousTick = CACurrentMediaTime()
    private var windowID: Int?
    private var nextDrop = Double.infinity
    private var lastOrder = 0.0
    private var generation = 0
    private var lastActive = false

    private let locate: (Bool) -> Target?
    private var pendingFlight = false
    private var mouseDown = false

    init(locate: @escaping (Bool) -> Target? = Target.current) {
        self.locate = locate
        let data = UserDefaults.standard.data(forKey: "effects") ?? Data()
        options = (try? JSONDecoder().decode(Options.self, from: data)) ?? Options()
        panel.isOpaque = false
        panel.backgroundColor = .clear
        panel.hasShadow = false
        panel.ignoresMouseEvents = true
        panel.hidesOnDeactivate = false
        panel.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .ignoresCycle]
        panel.contentView?.wantsLayer = true
        panel.contentView?.layer?.addSublayer(effects)
        geometryToken = NotificationCenter.default.addObserver(
            forName: ComposerReader.changed, object: nil, queue: .main
        ) { [weak self] _ in
            guard let self, self.options.frost, self.target != nil, !self.geometryDirty else { return }
            self.geometryDirty = true
            DispatchQueue.main.async { [weak self] in
                guard let self, !self.busy else { return }
                self.nextRead = 0
                self.tick()
            }
        }
        refresh()
    }

    deinit {
        if let geometryToken { NotificationCenter.default.removeObserver(geometryToken) }
        timer?.invalidate()
        pointerTimer?.invalidate()
        worker.async { [reader] in reader.reset() }
    }

    func refresh() {
        timer?.invalidate()
        if !options.enabled || !options.frost { worker.async { [reader] in reader.reset() } }
        if !options.enabled || !options.santa { pendingFlight = false }
        generation += 1
        nextRead = 0
        if !options.santa || !options.enabled {
            effects.stopFlight()
            effects.pile.clear()
            windowID = nil
            nextDrop = .infinity
        }
        if !options.frost { effects.showFrost(nil) }
        tick()
        guard options.enabled else { return }
        let interval = target == nil ? 0.8 : (options.eco ? 0.18 : 0.075)
        let repeating = Timer(timeInterval: interval, repeats: true) { [weak self] _ in
            guard let self else { return }
            let visible = self.target != nil
            self.tick()
            if visible != (self.target != nil) { self.refresh() }
        }
        repeating.tolerance = interval * 0.15
        RunLoop.main.add(repeating, forMode: .common)
        timer = repeating
    }

    func demonstrate() {
        guard let app = Target.apps.first(where: { $0.isActive }) ?? Target.apps.first else {
            status = Target.hint
            return
        }
        var demo = options
        demo.enabled = true
        demo.snow = true
        demo.santa = true
        options = demo
        pendingFlight = true
        app.unhide()
        app.activate(options: [.activateIgnoringOtherApps])
        refresh()
    }

    func launchSleigh() {
        pendingFlight = true
        tick()
    }

    private func trackPointer(_ enabled: Bool) {
        guard enabled != (pointerTimer != nil) else { return }
        pointerTimer?.invalidate()
        pointerTimer = nil
        guard enabled else {
            effects.pointer(nil)
            return
        }
        let timer = Timer(timeInterval: 1.0 / 60, repeats: true) { [weak self] _ in
            guard let self else { return }
            CATransaction.begin()
            CATransaction.setDisableActions(true)
            self.effects.pointer(self.panel.convertPoint(fromScreen: NSEvent.mouseLocation))
            CATransaction.commit()
        }
        RunLoop.main.add(timer, forMode: .common)
        pointerTimer = timer
    }

    private func tick() {
        let now = CACurrentMediaTime()
        let elapsed = min(1, now - previousTick)
        previousTick = now
        CATransaction.begin()
        CATransaction.setDisableActions(true)
        defer { CATransaction.commit() }
        guard options.enabled, let screen = NSScreen.screens.first,
              let current = locate(options.showInBackground) else {
            trackPointer(false)
            if target != nil {
                generation += 1
                effects.stopFlight()
                effects.showFrost(nil)
                effects.removeFromSuperlayer()
                worker.async { [reader] in reader.reset() }
                panel.orderOut(nil)
                target = nil
                lastActive = false
            }
            let message = options.enabled ? Target.hint : "Duraklatıldı"
            if status != message { status = message }
            return
        }

        let frame = current.screenFrame(primaryHeight: screen.frame.height)
        let active = NSWorkspace.shared.frontmostApplication?.processIdentifier == current.pid
        if current != target || active != lastActive || panel.frame != frame || now >= lastOrder + 1 {
            if current != target {
                generation += 1
                nextRead = 0
                effects.showFrost(nil)
            }
            if panel.frame != frame { panel.setFrame(frame, display: true) }
            if effects.superlayer == nil { panel.contentView?.layer?.addSublayer(effects) }
            // Floating panels must return to the target's level as soon as focus changes.
            if active && (!lastActive || current != target || !panel.isVisible) {
                panel.level = .floating
                panel.orderFrontRegardless()
            } else if !active {
                panel.level = .normal
                panel.order(.above, relativeTo: current.number)
            }
            target = current
            lastActive = active
            lastOrder = now
        }
        if current.number != windowID {
            effects.stopFlight()
            effects.pile.clear()
            windowID = current.number
        }
        effects.configure(size: frame.size, options: options)
        effects.pile.prune()
        let interactive = options.fast && (options.candy == true ||
            (options.collecting && options.fill == true && effects.pile.count > 0))
        trackPointer(active && interactive)
        if (!active && !options.fast) || !options.santa {
            effects.stopFlight()
            nextDrop = .infinity
            return updateFrost(now, current)
        }
        nextFlight -= elapsed
        if pendingFlight || nextFlight <= 0 {
            pendingFlight = false
            effects.fly()
            nextFlight = .random(in: 180...300)
            nextDrop = now + (options.collecting ? 0.15 : 3)
        } else if now >= nextDrop {
            effects.drop()
            if options.collecting, effects.sleighFrame != nil {
                nextDrop = now + (options.fill == true ? 0.065 : 0.18)
            } else {
                nextDrop = .infinity
            }
        }

        if active, let area = effects.sleighFrame,
           area.contains(panel.convertPoint(fromScreen: NSEvent.mouseLocation)) {
            let pressed = NSEvent.pressedMouseButtons & 1 != 0
            if pressed && !mouseDown {
                effects.drop()
                if !options.collecting { nextDrop = .infinity }
            }
            mouseDown = pressed
        } else {
            mouseDown = false
        }

        updateFrost(now, current)
    }

    private func updateFrost(_ now: Double, _ current: Target) {
        guard options.frost else {
            if status != "ChatGPT bulundu" { status = "ChatGPT bulundu" }
            return
        }
        guard !busy, now >= nextRead else { return }
        busy = true
        geometryDirty = false
        let revision = generation
        worker.async { [reader, weak self] in
            let allowed = AXIsProcessTrusted()
            if !allowed { reader.reset() }
            let rect = allowed ? reader.read(current) : nil
            let delay = rect == nil ? 0.65 : (reader.hasNotifications ? 0.20 : 0)
            DispatchQueue.main.async { [weak self] in
                guard let self else { return }
                self.busy = false
                guard self.generation == revision else { return }
                self.nextRead = self.geometryDirty ? 0 : CACurrentMediaTime() + delay
                CATransaction.begin()
                CATransaction.setDisableActions(true)
                self.effects.showFrost(rect)
                CATransaction.commit()
                let message = !allowed ? "Erişilebilirlik izni gerekli"
                    : (rect == nil ? "Yazı alanı bekleniyor" : "Buzlanma etkin")
                if self.status != message { self.status = message }
            }
        }
    }
}


struct LoginControl: View {
    @State private var status = SMAppService.mainApp.status
    @State private var error: String?

    private func update(_ enabled: Bool) {
        let service = SMAppService.mainApp
        do {
            if enabled {
                try service.register()
            } else {
                try service.unregister()
            }
            error = nil
        } catch {
            self.error = "Uygulamayı Uygulamalar klasörüne taşı ve giriş ayarlarını kontrol et."
        }
        status = service.status
    }

    var body: some View {
        Toggle("Oturum açınca başlat", isOn: Binding(
            get: { status == .enabled || status == .requiresApproval },
            set: update
        ))
        .onAppear { status = SMAppService.mainApp.status }
        if let error { Text(error).font(.caption) }
        if status == .requiresApproval || error != nil {
            Button("Giriş öğelerini aç") { SMAppService.openSystemSettingsLoginItems() }
        }
    }
}

struct Controls: View {
    @ObservedObject var winter: Winter
    @AppStorage("seenMacBuild") private var seenBuild = ""
    private let build = Bundle.main.object(forInfoDictionaryKey: "CFBundleVersion") as? String ?? "2"

    private func preference(_ key: WritableKeyPath<Options, Bool?>) -> Binding<Bool> {
        Binding(get: { winter.options[keyPath: key] ?? false },
                set: { winter.options[keyPath: key] = $0 })
    }

    var body: some View {
        VStack(alignment: .leading, spacing: 8) {
            HStack {
                Image(systemName: "snowflake").font(.title).foregroundStyle(.cyan)
                Text("che Winter").font(.title2.bold())
                Spacer()
                Toggle("Kış teması", isOn: $winter.options.enabled).labelsHidden()
            }
            Text(winter.status).font(.caption).foregroundStyle(.secondary)
                .fixedSize(horizontal: false, vertical: true)
            Button("ChatGPT’de karı ve kızağı dene") { winter.demonstrate() }
                .buttonStyle(.borderedProminent)
            Divider()
            Toggle("Kar yağışı", isOn: $winter.options.snow)
            Slider(value: $winter.options.density, in: 0.1...1) { Text("Yoğunluk") }
            Slider(value: $winter.options.speed) { Text("Hız") }
            Toggle("Buzlu üst kenar", isOn: $winter.options.rim)
            Toggle("Yazı kutusunda buzlanma", isOn: $winter.options.frost)
            if winter.options.frost {
                Button("Erişilebilirlik ayarlarını aç") {
                    let key = kAXTrustedCheckOptionPrompt.takeUnretainedValue() as String
                    _ = AXIsProcessTrustedWithOptions([key: true] as CFDictionary)
                    NSWorkspace.shared.open(URL(string: "x-apple.systempreferences:com.apple.preference.security?Privacy_Accessibility")!)
                }
                .font(.caption)
            }
            Toggle("Noel Baba ve hediyeler", isOn: $winter.options.santa)
            Picker("Performans", selection: Binding(
                get: { winter.options.eco ? 0 : (winter.options.fast ? 2 : 1) },
                set: { mode in
                    var updated = winter.options
                    updated.eco = mode == 0
                    updated.performance = mode == 2
                    winter.options = updated
                }
            )) {
                Text("Tasarruf").tag(0)
                Text("Normal").tag(1)
                Text("Güçlü Mac").tag(2)
            }.pickerStyle(.segmented).labelsHidden()
            if winter.options.fast {
                Toggle("J şekeri imlecin yanında", isOn: preference(\.candy))
                Toggle("Hediye modu", isOn: preference(\.gifts)).disabled(!winter.options.santa)
                if winter.options.collecting {
                    Picker("Hediyeler", selection: preference(\.fill)) {
                        Text("4 sıra").tag(false)
                        Text("Ekranı doldur").tag(true)
                    }.pickerStyle(.segmented).labelsHidden()
                }
            } else {
                Toggle("Arka planda göster", isOn: $winter.options.background)
            }
            LoginControl()
            Divider()
            HStack {
                Button("Kızağı çağır") { winter.launchSleigh() }
                    .disabled(!winter.options.enabled || !winter.options.santa)
                Spacer()
                Button("Çıkış") { NSApp.terminate(nil) }
            }
            if seenBuild != build {
                VStack(alignment: .leading, spacing: 6) {
                    Text("che Winter’a hoş geldin").bold()
                    Text("Ayarları kapatsan da che Winter çalışır. Tekrar açmak için menü çubuğundaki kar tanesine tıkla. Kar ve kızak için izin gerekmez.")
                        .fixedSize(horizontal: false, vertical: true)
                    Button("Tamam") { seenBuild = build }
                }.font(.caption).padding(10).background(.quaternary, in: RoundedRectangle(cornerRadius: 12))
            }
            Text("che studios").font(.caption.bold()).foregroundStyle(.secondary)
        }
        .toggleStyle(.switch)
        .tint(.red)
        .padding(20)
        .frame(width: 346)
    }
}

#if !FIXTURE
@main
struct WinterApp: App {
    @NSApplicationDelegateAdaptor(WinterDelegate.self) private var delegate
    var body: some Scene {
        MenuBarExtra("che Winter", systemImage: "snowflake") {
            Controls(winter: delegate.winter)
        }
        .menuBarExtraStyle(.window)
    }
}
#endif
