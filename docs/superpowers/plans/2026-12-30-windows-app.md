# LogClock for Windows: design and implementation plan

**Goal:** the LogClock stopwatch on Windows 10 and 11, without changing the Mac app.

## Design

**Approach (approved):** a separate C#/.NET 10 WPF tray app in `windows/`.
Considered and not chosen: one shared Tauri app (rewrites a working Mac app),
and Swift on Windows (reuses ~200 lines; the UI is still all new).

**What the user sees**
- Tray icon. Hover shows the time; click opens or closes a panel with the time
  (`1h 30.5m`), start/pause, copy, quit and three switches. Right-click: Open, Quit.
- A small always-on-top clock (`42:10`). Drag to move, click to open the panel.
- Keys while the panel is open: Space start/pause, Ctrl+Q quit, Esc close.

**Rules**
- Formats match the Mac app exactly and never vary with the Windows language.
- "Restart on copy": after a copy, go to zero and start running.
- "Pause when locked": pause on lock; on unlock resume only if it was running.
- Defaults: both of those off, "Show clock" on. The switch always matches behavior.
- Settings and clock position persist in `%APPDATA%\LogClock\settings.json`.
- One running copy; launching again opens the panel of the first.

**Updated look (approved later, for both apps):** the panel is a digital desk timer:
LCD with seven-segment `00:42:10`, status and "Copies as 42.17m", then labeled
Start/Pause, Copy and Reset keys, switches, and Quit. Ctrl+C (⌘C on Mac) copies.
This replaces "no Mac changes" for the Mac panel only.

**Not included:** installer, code signing, launch at startup, global shortcuts, history.

## Constraints

- No changes to `LogClock/` or `LogClock.xcodeproj`. No commits.
- No runtime packages beyond .NET; xUnit for tests only.
- `LogClock.Core` targets `net10.0`, so its tests run on a Mac.

## Review focus (each has a test in Task 1 unless noted)

1. Another program holds the clipboard: the time must not be reset.
2. A decimal-comma Windows language still copies `30.5m`.
3. Two lock events in a row still resume on unlock.
4. A damaged settings file gives defaults, not a crash.
5. The clock was on a monitor that is now unplugged: it returns to a visible place.

## Tasks

### Task 1: `windows/LogClock.Core` and `windows/LogClock.Core.Tests`

- `TimerState { Stopped, Running, Paused }`
- `TimeFormatter.Clock(TimeSpan)`, `TimeFormatter.Jira(TimeSpan)` -> `string`
- `TimerService(TimeProvider)`: `Elapsed`, `State`, `Start()`, `Pause()`, `Reset()`, `Toggle()`, `Refresh()`
- `AppSettings`: `ResetOnCopy`, `PauseOnLock`, `ShowClock`, `ClockX`, `ClockY` (screen pixels, `int?`)
- `SettingsStore(string path)`: `Load()`, `Save(AppSettings)`
- `IClipboardService.TryCopy(string)` -> `bool`
- `TimerViewModel(TimerService, IClipboardService, AppSettings, Action<AppSettings> save)`:
  `Toggle()`, `CopyTime()` -> `bool`, `Refresh()`, `ScreenLocked()`, `ScreenUnlocked()`
- `ClockPlacement.Resolve(int? x, int? y, int w, int h, IReadOnlyList<PixelRect> workAreas)`;
  the first work area is the primary screen

- [ ] Write the tests, see them fail, implement, see them pass:
  `dotnet test windows/LogClock.Core.Tests`

### Task 2: `windows/LogClock.Windows`

- `App` (startup, single instance, 250 ms refresh while running), `TrayIcon`,
  `PanelWindow`, `ClockWindow`, `WindowsClipboard`, `Native` (window placement), `Theme`
- [ ] Builds with no warnings: `dotnet build windows/LogClock.Windows -warnaserror`

### Task 3: package and document

- [ ] Single-file `win-x64` publish produces `LogClock.exe`
- [ ] `windows/README.md`: run, build, and a checklist for a real Windows machine;
  link it from the main README
- [ ] Mac app still builds and `git diff` shows no Mac source changes

## Linux (added later)

**Approach (approved):** a native GTK 3 app in C# in `linux/`, for Ubuntu/GNOME first.
Considered and not chosen: one Avalonia app replacing the WPF one, or Avalonia for Linux only.
`LogClock.Core` and its tests moved from `windows/` to `shared/`; both apps use them.

- GTK 3, not 4: the top bar library needs 3, and 4 dropped always-on-top.
- Top bar: icon, live time, menu (Open, Start/Pause, Copy time, Quit).
- Panel: the same desk timer, as a normal window. Launching again opens it.
- Floating clock: included, off by default. Always-on-top needs XWayland.
- Lock detection: the login session's `LockedHint` over D-Bus.
- Installer: `linux/build-deb.py`.
