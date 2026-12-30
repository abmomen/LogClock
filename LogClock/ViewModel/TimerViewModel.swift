//
//  TimerViewModel.swift
//  TinyTimer
//
//  Created by Abdul Momen on 14/8/26.
//

import Combine
import Foundation

@MainActor
final class TimerViewModel: ObservableObject {

    // MARK: - Published State

    @Published private(set) var elapsed: TimeInterval = 0
    @Published private(set) var state: TimerState = .stopped

    // MARK: - Dependencies

    private let timerService: TimerService
    private let clipboardService: ClipboardServiceProtocol
    private let screenLockMonitor: ScreenLockMonitoring

    // MARK: - Settings

    /// Mirrors the "Auto-pause when locked" toggle in TimerView.
    /// Read fresh from UserDefaults each time a lock/unlock event fires,
    /// so the setting takes effect immediately without needing a binding.
    private var autoPauseOnLock: Bool {
        UserDefaults.standard.bool(forKey: "autoPauseOnLock")
    }

    // MARK: - Private State

    private var wasRunningBeforeLock = false

    // MARK: - Initialization

    init(
        timerService: TimerService? = nil,
        clipboardService: ClipboardServiceProtocol? = nil,
        screenLockMonitor: ScreenLockMonitoring? = nil
    ) {
        let timerService = timerService ?? TimerService()
        let clipboardService = clipboardService ?? ClipboardService()
        let screenLockMonitor = screenLockMonitor ?? ScreenLockMonitor()

        self.timerService = timerService
        self.clipboardService = clipboardService
        self.screenLockMonitor = screenLockMonitor

        configureTimer()
        configureScreenLockHandling()

        screenLockMonitor.start()
    }

    // MARK: - UI State

    var isRunning: Bool {
        state == .running
    }

    var displayTime: String {
        TimeFormatter.clock(elapsed)
    }

    var panelTime: String {
        TimeFormatter.fullClock(elapsed)
    }

    var statusText: String {
        switch state {
        case .stopped: "Ready"
        case .running: "Running"
        case .paused: "Paused"
        }
    }

    var menuBarTime: String {
        TimeFormatter.jira(elapsed)
    }

    /// What gets copied. Reads the format fresh, like `autoPauseOnLock`.
    var copyText: String {
        let time = TimeFormatter.jira(elapsed)
        let defaults = UserDefaults.standard

        guard defaults.bool(forKey: CopyFormat.isOnSettingsKey) else {
            return time
        }
        return CopyFormat.apply(defaults.string(forKey: CopyFormat.settingsKey) ?? "", to: time)
    }

    // MARK: - Actions

    func toggleTimer() {
        timerService.toggle()
    }

    func startTimer() {
        timerService.start()
    }

    func pauseTimer() {
        timerService.pause()
    }

    func copyTime(reset: Bool) {
        guard elapsed > 0 else {
            return
        }

        clipboardService.copy(copyText)

        if reset {
            timerService.reset()
            timerService.start()
        }
    }

    func reset() {
        timerService.reset()
    }

    // MARK: - Timer Binding

    private func configureTimer() {
        timerService.onUpdate = { [weak self] elapsed, state in
            self?.elapsed = elapsed
            self?.state = state
        }
    }

    // MARK: - Screen Lock

    private func configureScreenLockHandling() {

        screenLockMonitor.onLock = { [weak self] in
            self?.handleScreenLocked()
        }

        screenLockMonitor.onUnlock = { [weak self] in
            self?.handleScreenUnlocked()
        }
    }

    private func handleScreenLocked() {
        // A repeated lock event finds the timer already paused; keep the
        // earlier decision to resume.
        guard autoPauseOnLock, isRunning else {
            return
        }

        wasRunningBeforeLock = true
        timerService.pause()
    }

    private func handleScreenUnlocked() {
        guard wasRunningBeforeLock else {
            return
        }

        wasRunningBeforeLock = false

        timerService.start()
    }
}
