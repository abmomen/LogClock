//
//  TimerView.swift
//  TinyTimer
//

import SwiftUI

struct TimerView: View {

    @ObservedObject var viewModel: TimerViewModel

    @AppStorage("resetOnCopy")
    private var resetOnCopy = false

    @AppStorage("autoPauseOnLock")
    private var autoPauseOnLock = false

    @AppStorage(CopyFormat.settingsKey)
    private var copyFormat = ""

    @AppStorage(CopyFormat.isOnSettingsKey)
    private var useCopyFormat = false

    @FocusState private var isFormatFocused: Bool

    /// What was just copied, while the screen confirms it.
    @State private var copiedText: String?
    @State private var clearCopiedTask: Task<Void, Never>?

    var body: some View {
        VStack(spacing: 14) {
            display
            controls
            Divider()
            settings
            Divider()
            quitButton
        }
        .padding(14)
        .frame(width: 270)
        .background(.regularMaterial)
        .onReceive(NotificationCenter.default.publisher(for: NSWindow.didBecomeKeyNotification)) { notification in
            // macOS puts the cursor in the format field whenever the panel
            // opens, and Space would type there instead of starting the timer.
            let window = notification.object as? NSWindow
            DispatchQueue.main.async { window?.makeFirstResponder(nil) }
        }
    }

    // MARK: - Display

    private var display: some View {
        VStack(spacing: 10) {
            SevenSegmentText(text: viewModel.panelTime, ink: Self.ink)
                .frame(height: 50)

            VStack(alignment: .leading, spacing: 3) {
                Text(viewModel.statusText)
                Text(copyStatus)
                    .monospacedDigit()
                    .truncationMode(.tail)
                    .help(copyStatus)
            }
            .font(.system(size: 11, weight: .medium))
            .lineLimit(1)
            .frame(maxWidth: .infinity, alignment: .leading)
            .foregroundStyle(Self.ink)
        }
        .padding(.horizontal, 14)
        .padding(.top, 16)
        .padding(.bottom, 9)
        .background(lcdGlass)
        .padding(9)
        .background(deviceCase)
        .accessibilityElement(children: .ignore)
        .accessibilityLabel("\(viewModel.statusText), \(viewModel.panelTime)")
    }

    private static let ink = Color(red: 0.09, green: 0.14, blue: 0.09)

    private var lcdGlass: some View {
        RoundedRectangle(cornerRadius: 6, style: .continuous)
            .fill(
                LinearGradient(
                    colors: [
                        Color(red: 0.70, green: 0.77, blue: 0.62),
                        Color(red: 0.79, green: 0.85, blue: 0.70),
                    ],
                    startPoint: .top,
                    endPoint: .bottom
                )
                .shadow(.inner(color: .black.opacity(0.45), radius: 4, y: 2))
            )
    }

    private var deviceCase: some View {
        RoundedRectangle(cornerRadius: 13, style: .continuous)
            .fill(
                LinearGradient(
                    colors: [Color(white: 0.34), Color(white: 0.17)],
                    startPoint: .top,
                    endPoint: .bottom
                )
            )
            .overlay(
                RoundedRectangle(cornerRadius: 13, style: .continuous)
                    .strokeBorder(
                        LinearGradient(
                            colors: [.white.opacity(0.35), .black.opacity(0.4)],
                            startPoint: .top,
                            endPoint: .bottom
                        )
                    )
            )
            .shadow(color: .black.opacity(0.25), radius: 3, y: 2)
    }

    // MARK: - Controls

    private var controls: some View {
        HStack(spacing: 8) {
            Button(action: viewModel.toggleTimer) {
                Label(
                    viewModel.isRunning ? "Pause" : "Start",
                    systemImage: viewModel.isRunning ? "pause.fill" : "play.fill"
                )
            }
            .buttonStyle(DeviceButtonStyle(isPrimary: true))
            .keyboardShortcut(isFormatFocused ? nil : KeyboardShortcut(.space, modifiers: []))
            .help("Start or pause (Space)")

            Button(action: copy) {
                Label("Copy", systemImage: copiedText == nil ? "doc.on.doc" : "checkmark")
            }
            .buttonStyle(DeviceButtonStyle())
            .keyboardShortcut(isFormatFocused ? nil : KeyboardShortcut("c"))
            .help(resetOnCopy ? "Copy the time and restart (⌘C)" : "Copy the time (⌘C)")
            .disabled(viewModel.elapsed <= 0)

            Button(action: viewModel.reset) {
                Label("Reset", systemImage: "arrow.counterclockwise")
            }
            .buttonStyle(DeviceButtonStyle())
            .help("Stop and go back to zero")
            .disabled(viewModel.elapsed <= 0)
        }
    }

    // MARK: - Settings

    private var settings: some View {
        VStack(spacing: 10) {
            settingRow("Restart after copying", isOn: $resetOnCopy)
            settingRow("Pause when locked", isOn: $autoPauseOnLock)
            settingRow("Copy format", isOn: $useCopyFormat)
            if useCopyFormat {
                formatEditor
            }
        }
        .onChange(of: useCopyFormat) { isOn in
            // Ready to type, once the field is there.
            DispatchQueue.main.async { isFormatFocused = isOn }
        }
    }

    private var formatEditor: some View {
        VStack(alignment: .leading, spacing: 6) {
            TextField("Copy format", text: $copyFormat, prompt: Text("#time {time} #comment"))
                .textFieldStyle(.roundedBorder)
                .labelsHidden()
                .focused($isFormatFocused)
                .onSubmit { isFormatFocused = false }
            Text("{time} becomes the time.")
                .font(.system(size: 11))
                .foregroundStyle(.secondary)
        }
        .frame(maxWidth: .infinity, alignment: .leading)
    }

    private func settingRow(_ title: String, isOn: Binding<Bool>) -> some View {
        HStack {
            Text(title)
                .font(.system(size: 13))
            Spacer()
            Toggle(title, isOn: isOn)
                .toggleStyle(.switch)
                .controlSize(.small)
                .labelsHidden()
        }
    }

    private var quitButton: some View {
        Button("Quit LogClock") {
            NSApplication.shared.terminate(nil)
        }
        .buttonStyle(.plain)
        .font(.system(size: 12))
        .foregroundStyle(.secondary)
        .keyboardShortcut("q")
        .help("Quit LogClock (⌘Q)")
    }

    // MARK: - Actions

    /// With a format, shows it at work even before the timer has run.
    private var copyStatus: String {
        if let copiedText {
            return "Copied \(copiedText)"
        }
        guard viewModel.elapsed > 0 || useCopyFormat else {
            return " " // keeps the line, so nothing moves when it fills
        }
        let time = viewModel.menuBarTime
        return "Copies as \(useCopyFormat ? CopyFormat.apply(copyFormat, to: time) : time)"
    }

    private func copy() {
        let text = viewModel.copyText
        viewModel.copyTime(reset: resetOnCopy)
        copiedText = text

        clearCopiedTask?.cancel()
        clearCopiedTask = Task {
            try? await Task.sleep(for: .seconds(1.5))
            guard !Task.isCancelled else { return }
            copiedText = nil
        }
    }
}

// MARK: - Device Button Style

/// A raised key that sinks when pressed.
private struct DeviceButtonStyle: ButtonStyle {

    var isPrimary = false

    @Environment(\.isEnabled) private var isEnabled
    @Environment(\.colorScheme) private var colorScheme

    func makeBody(configuration: Configuration) -> some View {
        let shape = RoundedRectangle(cornerRadius: 8, style: .continuous)

        configuration.label
            .labelStyle(StackedLabelStyle())
            .foregroundStyle(isPrimary ? .white : .primary)
            .opacity(isEnabled ? 1 : 0.4)
            .frame(maxWidth: .infinity)
            .frame(height: 46)
            .background(
                shape
                    .fill(LinearGradient(colors: colors, startPoint: .top, endPoint: .bottom))
                    .brightness(configuration.isPressed ? -0.08 : 0)
                    .shadow(
                        color: .black.opacity(configuration.isPressed ? 0.1 : 0.3),
                        radius: configuration.isPressed ? 0.5 : 1.5,
                        y: configuration.isPressed ? 0 : 1.5
                    )
            )
            .overlay(shape.strokeBorder(.black.opacity(0.18), lineWidth: 0.5))
            .offset(y: configuration.isPressed ? 1 : 0)
            .contentShape(shape)
            .animation(.easeOut(duration: 0.08), value: configuration.isPressed)
    }

    private var colors: [Color] {
        if isPrimary {
            return [Color(red: 0.16, green: 0.47, blue: 0.80), Color(red: 0.07, green: 0.34, blue: 0.65)]
        }
        return colorScheme == .dark
            ? [Color(white: 0.40), Color(white: 0.31)]
            : [Color(white: 1.0), Color(white: 0.90)]
    }
}

private struct StackedLabelStyle: LabelStyle {

    func makeBody(configuration: Configuration) -> some View {
        VStack(spacing: 3) {
            configuration.icon
                .font(.system(size: 13, weight: .semibold))
                .frame(height: 15)
            configuration.title
                .font(.system(size: 11, weight: .medium))
        }
    }
}
