# LogClock

A tiny, always-on-top stopwatch for tracking time as you work — start it,
let it run in the background, and copy the elapsed time to your clipboard
in a ready-to-paste format (e.g. `1h 30m`) whenever you need it, for logging
work in Jira, timesheets, or anywhere else.

A native macOS menu bar app, built with SwiftUI. There are also
[Windows](windows/README.md) and [Linux](linux/README.md) versions; the rest of this page
is about the Mac app.

## Features

- **Start / pause** a single running timer, shown on a desk-timer style LCD
- **Copy time** — copies the elapsed time to your clipboard in a compact
  format; the display shows what will be copied and confirms it
- **Copy format** — optional text around the copied time, for example
  `#time {time} #comment` for Jira smart commits
- **Reset** — stops the timer and goes back to zero
- **Restart after copying** — optional setting to zero the timer out automatically
  right after copying, so you're ready for the next task
- **Pause when locked** — optional setting to auto-pause the timer when your
  screen locks, and resume it when you're back
- **Quit** — quick way to exit from the menu bar
- Small, unobtrusive window designed to sit out of the way while you work

## Settings

| Setting | Default | What it does |
|---|---|---|
| Restart after copying | Off | Resets the timer to 0 right after copying the elapsed time |
| Copy format | Off | Shows a field for your own text around the copied time: `#time {time} #comment` copies `#time 4h #comment`. Switched off, only the time is copied and your text is kept |
| Pause when locked | Off | Auto-pauses the timer when the screen locks, resumes on unlock |

Settings persist between launches.

## Installation

1. Go to the [Releases](../../releases) page.
2. Download the latest `LogClock.dmg`.
3. Open the DMG and drag **LogClock** into your **Applications** folder.
4. Launch LogClock from Applications (or Spotlight). On first launch,
   macOS Gatekeeper may ask you to confirm you want to open it, since
   it's downloaded from the internet rather than the App Store —
   right-click the app and choose **Open** if it's blocked.

## Building from source

Open the Xcode project and run the `LogClock` scheme.

## License

Add your license here.
