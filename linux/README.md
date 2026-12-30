# LogClock for Linux

The LogClock stopwatch as a native GTK app, made for Ubuntu with its standard
GNOME desktop. Written in C#; the timer code in `shared/` is also used by the
[Windows app](../windows/README.md).

## Using it

- The running time shows in the top bar. Its menu opens the panel, starts, pauses and copies.
- In the panel: **Space** starts or pauses, **Ctrl+C** copies, **Ctrl+Q** quits, **Esc** closes the panel.
- Opening LogClock again from the app list always brings the panel back.

| Setting | Default | What it does |
|---|---|---|
| Restart after copying | Off | After copying, starts again from zero |
| Pause when locked | Off | Pauses when the screen locks, resumes on unlock if it was running |
| Copy format | Off | Shows a field for your own text around the copied time: `#time {time} #comment` copies `#time 4h #comment`. Switched off, only the time is copied and your text is kept |
| Show floating clock | Off | A small clock that stays on top; drag to move, click to open the panel |

Settings are kept in `~/.config/logclock/settings.json`.

## Install

```
sudo apt install ./logclock_1.0.0_amd64.deb
```

Remove it with `sudo apt remove logclock`.

The top bar item needs GNOME's AppIndicator extension. Ubuntu has it; on plain
GNOME, such as Debian or Fedora, install and enable it, or use the floating clock.
The first Ubuntu 24.04 release had a
[bug that hid the time next to the icon](https://bugs.launchpad.net/bugs/2059818);
updating Ubuntu should fix it.

## Build and run

With the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), from the repository folder:

```
sudo apt install libgtk-3-0 libayatana-appindicator3-1
dotnet run --project linux
```

Build the installer (works on Linux and macOS; add `arm64` for ARM machines).
The result is in `linux/dist`:

```
python3 linux/build-deb.py
```

Test the timer, formats, settings and clock position:

```
dotnet test shared/LogClock.Core.Tests
```

## To check on an Ubuntu machine

The panel has been run with GTK on a Mac, but nothing has been run on Linux yet.

- [ ] Copy format: switch on, type `#time {time} #comment` with spaces, Enter; the preview and the copied text match, and switching off hides the field and copies just the time
- [ ] The .deb installs, and LogClock appears in the app list with its icon
- [ ] The top bar shows the icon and the live time; every menu item works
- [ ] The panel looks right in light and dark mode, and is sharp with display scaling
- [ ] Copying from the panel and from the menu pastes into another app, also after quitting
- [ ] With Pause when locked on, Super+L pauses and unlocking resumes; a paused timer stays paused
- [ ] The same when the computer sleeps and wakes
- [ ] The floating clock stays on top, drags, does not take focus, and returns to its place after a restart
- [ ] Opening LogClock again shows the panel instead of a second timer
- [ ] Closing the panel keeps the timer running; Quit ends it
