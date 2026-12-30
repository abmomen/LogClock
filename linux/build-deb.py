#!/usr/bin/env python3
"""Builds dist/logclock_<version>_<arch>.deb. Needs only the .NET SDK, on Linux or macOS."""
import gzip, io, os, re, shutil, subprocess, sys, tarfile, time
from pathlib import Path

HERE = Path(__file__).resolve().parent
APP_ID = "io.github.abmomen.LogClock"
ARCHES = {"amd64": "linux-x64", "arm64": "linux-arm64"}

arch = sys.argv[1] if len(sys.argv) > 1 else "amd64"
if arch not in ARCHES:
    sys.exit(f"usage: build-deb.py [{'|'.join(ARCHES)}]")

version = re.search(r"<Version>(.+?)</Version>", (HERE / "LogClock.Linux.csproj").read_text()).group(1)
published = HERE / "dist" / arch
shutil.rmtree(published, ignore_errors=True)
dotnet = os.environ.get("DOTNET") or shutil.which("dotnet") or str(Path.home() / ".dotnet" / "dotnet")
subprocess.run([dotnet, "publish", HERE / "LogClock.Linux.csproj", "-c", "Release",
                "-r", ARCHES[arch], "-o", published], check=True)

files = {
    "usr/lib/logclock/logclock": (published / "logclock", 0o755),
    "usr/lib/logclock/icons/logclock-symbolic.svg": (HERE / "icons/logclock-symbolic.svg", 0o644),
    f"usr/share/icons/hicolor/scalable/apps/{APP_ID}.svg": (HERE / f"icons/{APP_ID}.svg", 0o644),
    f"usr/share/applications/{APP_ID}.desktop": (HERE / f"{APP_ID}.desktop", 0o644),
}
links = {"usr/bin/logclock": "../lib/logclock/logclock"}

control = f"""Package: logclock
Version: {version}
Architecture: {arch}
Maintainer: LogClock <abmomen@users.noreply.github.com>
Installed-Size: {sum(source.stat().st_size for source, _ in files.values()) // 1024}
Depends: libc6, libstdc++6, libgtk-3-0t64 | libgtk-3-0, libayatana-appindicator3-1
Recommends: gnome-shell-extension-appindicator
Section: utils
Priority: optional
Homepage: https://github.com/abmomen/LogClock
Description: Tiny stopwatch for logging work time
 Shows a running timer in the top bar and copies the elapsed time in a
 ready-to-paste format such as "1h 30m".
"""


def tar_gz(add_members):
    raw = io.BytesIO()
    with tarfile.open(fileobj=raw, mode="w", format=tarfile.GNU_FORMAT) as tar:
        add_members(tar)
    return gzip.compress(raw.getvalue(), 6)


def add(tar, name, data=b"", mode=0o644, kind=tarfile.REGTYPE, link=""):
    info = tarfile.TarInfo("./" + name)
    info.size, info.mode, info.type, info.linkname, info.mtime = len(data), mode, kind, link, int(time.time())
    info.uname = info.gname = "root"
    tar.addfile(info, io.BytesIO(data))


def add_files(tar):
    folders = {str(parent) for name in [*files, *links] for parent in Path(name).parents if str(parent) != "."}
    for folder in sorted(folders):
        add(tar, folder, mode=0o755, kind=tarfile.DIRTYPE)
    for name, (source, mode) in files.items():
        add(tar, name, source.read_bytes(), mode)
    for name, target in links.items():
        add(tar, name, mode=0o777, kind=tarfile.SYMTYPE, link=target)


output = HERE / "dist" / f"logclock_{version}_{arch}.deb"
with output.open("wb") as deb:  # a .deb is an "ar" archive of these three
    deb.write(b"!<arch>\n")
    for name, data in [
        ("debian-binary", b"2.0\n"),
        ("control.tar.gz", tar_gz(lambda tar: add(tar, "control", control.encode()))),
        ("data.tar.gz", tar_gz(add_files)),
    ]:
        deb.write(f"{name:<16}{int(time.time()):<12}{0:<6}{0:<6}{'100644':<8}{len(data):<10}`\n".encode())
        deb.write(data + b"\n" * (len(data) % 2))

print(output)
