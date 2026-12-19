# KeepAwakeTool

A small Windows tray and macOS menu bar app that keeps your computer awake and your status "Available" in presence-aware
apps such as Microsoft Teams or Slack while you step away, with options to turn the screen off
to save power.

> Use it in line with your organisation's policies. It only simulates harmless input locally
> (an invisible mouse nudge and an unused F13–F15 key) and never sends data anywhere.

## Download

Open the [Releases](../../releases) page and pick the file for your computer from the newest release.

**Windows 10 or 11 (x64):** `KeepAwakeTool-win-x64.zip`

1. Unzip it and run `KeepAwakeTool.exe`. There is no installer; it is a single self-contained file.
2. Windows SmartScreen may warn because the app is not code-signed yet. Choose **More info → Run anyway**.
3. Pin the tray icon so it is always visible: **Settings → Personalization → Taskbar → Other system tray icons → KeepAwakeTool: On**.

**macOS 14 or later on Apple silicon (M1 or newer):** `KeepAwakeTool-macos-arm64.zip`

1. Unzip it and drag **KeepAwake** into **Applications**.
2. The app is not notarized by Apple yet, so the first time, right-click it and choose **Open**, then **Open** again.
3. KeepAwake lives in the menu bar (no Dock icon). macOS asks for **Accessibility** permission, which it needs
   to send nudges: turn KeepAwake on in **System Settings → Privacy & Security → Accessibility**.
   After an update you may need to turn it off and on there again.

## How it works

The app watches how long you have been idle. When you have been idle for the chosen time
(60 seconds by default), it sends a tiny synthetic input, which resets the system idle timer,
then repeats while you stay away. Any real mouse or keyboard input restarts the countdown,
so it never gets in your way while you work.

| Mode | What happens | Screen |
|---|---|---|
| Stay active (default) | Input is simulated after each idle interval; the PC stays awake | Follows your Windows sleep settings |
| Screen off | Same as Stay active, then the screen is turned off right after each nudge | Brief blink, otherwise off |
| Power-save | No simulated input; only keeps the PC from sleeping | Presence apps will show Away |

## Using it

**Click the eye in the tray** to open the quick panel:

- A ring counts down to the next nudge, or shows the time left on a timer.
- **Keep awake** switch turns it on and off.
- **Mode** switches between Stay active, Screen off and Power-save.
- **Keep awake for** 30 min, 1 hour, until 5 PM or with no limit. When a timer ends,
  KeepAwake stops by itself and your PC can sleep as usual.
- A yellow banner appears if Windows refused a nudge (for example on the lock screen or
  when an admin app has focus). KeepAwake keeps trying.

**Right-click** the icon for Open, Turn on/off, Pause, Settings and Quit.
The icon is an eye: open and green when running, with pause bars when paused, with a
lightning bolt in Power-save and closed when stopped. It picks light or dark colours to
match your taskbar.

Settings has a side menu, and every change is saved straight away:

- **General:** start with Windows, start hidden in the tray, theme, flash the icon on each nudge.
- **Activity:** idle time before a nudge (10 s to 4 min), invisible nudge or a 1–10 px jiggle,
  an optional F13/F14/F15 key press (off by default), pause while the PC is locked (off by
  default), and pause on low battery (on by default, below 20%).
- **Power:** the three modes.
- **Schedule:** only nudge during working hours on chosen days.
- **Hotkey:** record a global shortcut (for example Ctrl+Alt+P) to pause and resume.
- **About:** version, log and settings folders, and the welcome screen.

The first time it starts, KeepAwake shows a short welcome screen to pick a mode and whether
to start with Windows.

Settings are saved to `%AppData%\KeepAwakeTool\config.json` and logs to `%AppData%\KeepAwakeTool\logs`.

## Privacy

KeepAwakeTool has no network access, accounts, telemetry or crash reporting. Everything stays on your PC.

## Build from source

Needs the .NET 10 SDK.

```
dotnet build -c Release
dotnet test  -c Release -- xUnit.ParallelizeTestCollections=false
# Windows (the App targets both platforms, so name the framework):
dotnet publish src/KeepAwakeTool.App -c Release -f net10.0-windows -r win-x64 --self-contained -p:PublishSingleFile=true -o publish
# macOS, on a Mac (then packaging/macos/make-app.sh wraps it into KeepAwake.app):
dotnet publish src/KeepAwakeTool.App -c Release -f net10.0 -r osx-arm64 --self-contained -o publish-mac
```

On a Mac, add `-p:EnableWindowsTargeting=true` to `dotnet build` so the Windows projects in the
solution compile too.

`docs/manual-smoke.md` and `docs/manual-smoke-macos.md` are the manual test checklists, `tools/make_icons.py` redraws the icons
(needs Python with Pillow), and
`docs/superpowers/specs/2026-05-14-keepawaketool-design.md` is the design spec.

## Releases

Releases are built only from `main`. Either:

- open **Actions → Release → Run workflow**, keep `main` selected and type the version (for example `1.0.0`), or
- tag a commit that is on `main` and push the tag:

  ```
  git tag v1.0.0 origin/main
  git push origin v1.0.0
  ```

The **Release** workflow checks the commit is on `main`, runs the tests on Windows and macOS, and
attaches `KeepAwakeTool-win-x64.zip` and `KeepAwakeTool-macos-arm64.zip` to a GitHub release.
