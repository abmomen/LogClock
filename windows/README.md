# LogClock for Windows

The LogClock stopwatch as a Windows 10/11 tray app, written in C# with WPF.
It is separate from the Mac app; the timer code in `shared/` is also used by the
[Linux app](../linux/README.md).

## Using it

- A small clock stays on top of other windows. Drag it anywhere, or click it to open the panel.
- The tray icon opens the same panel; hover over it to see the time. Windows may
  put new icons behind the `^` arrow; drag it onto the taskbar to keep it visible.
- In the panel: **Space** starts or pauses, **Ctrl+C** copies, **Ctrl+Q** quits, **Esc** closes the panel.

| Setting | Default | What it does |
|---|---|---|
| Restart after copying | Off | After copying, starts again from zero |
| Pause when locked | Off | Pauses when Windows locks, resumes on unlock if it was running |
| Copy format | Off | Shows a field for your own text around the copied time: `#time {time} #comment` copies `#time 4h #comment`. Switched off, only the time is copied and your text is kept |
| Show clock | On | Shows the floating clock |

Settings are kept in `%APPDATA%\LogClock\settings.json`.

## Build and run

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), then from the
repository folder on Windows:

```
dotnet run --project windows/LogClock.Windows
```

To make a single `LogClock.exe` that needs nothing else installed (works on Windows and macOS):

```
dotnet publish windows/LogClock.Windows -c Release -r win-x64 -o windows/publish
```

The `.exe` is not signed, so on first launch Windows SmartScreen may show a warning:
choose **More info**, then **Run anyway**.

Tests for the timer, formats, settings and clock position run on Windows and macOS:

```
dotnet test shared/LogClock.Core.Tests
```

## Layout

- `shared/LogClock.Core`: timer, time formats, settings; no Windows code
- `shared/LogClock.Core.Tests`: its tests
- `windows/LogClock.Windows`: tray icon, panel, floating clock, clipboard, lock detection

The copied time format must stay the same as in the Mac app. If you change
`TimeFormatter.swift`, change `TimeFormatter.cs` and its tests too. The same goes for the
LCD digits in `SevenSegmentText.swift` and `SevenSegment.cs`.

## To check on a Windows machine

The interface has been compiled but not yet run on Windows.

- [ ] Copy format: switch on, type `#time {time} #comment` with spaces, Enter; the preview and the copied text match, and switching off hides the field and copies just the time
- [ ] First launch shows the clock at the bottom right and an icon in the tray
- [ ] Clicking the tray icon opens the panel next to it; clicking again closes it, as does clicking elsewhere
- [ ] Right-clicking the tray icon offers Open and Quit
- [ ] The panel looks like the Mac app's: LCD digits in a dark case, raised buttons
- [ ] Start, pause, reset and Space work; clock, panel and tray tooltip agree
- [ ] Copy pastes correctly into another program, also after quitting LogClock
- [ ] Restart after copying goes to zero and keeps running
- [ ] With Pause when locked on, Win+L pauses and unlocking resumes; a paused timer stays paused
- [ ] The same when the PC sleeps and wakes: check whether the sleeping time was counted
- [ ] The clock drags smoothly, stays on top, does not take focus, and returns to its place after a restart
- [ ] With two screens at different scaling: sizes look right, and unplugging one brings the clock back
- [ ] Panel is readable in light and dark mode
- [ ] Launching a second time opens the panel instead of a second timer
- [ ] Quit from the panel, from the tray and with Ctrl+Q: no error, and the tray icon disappears
