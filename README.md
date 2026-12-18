# KeepAwakeTool

A small Windows tray app that keeps your PC awake and your status "Available" in presence-aware
apps such as Microsoft Teams or Slack while you step away, with options to turn the screen off
to save power.

> Use it in line with your organisation's policies. It only simulates harmless input locally
> (an invisible mouse nudge and an unused F13–F15 key) and never sends data anywhere.

## Download

1. Open the [Releases](../../releases) page and download `KeepAwakeTool-win-x64.zip` from the newest release.
2. Unzip it and run `KeepAwakeTool.exe`. There is no installer; it is a single self-contained file.
3. Windows SmartScreen may warn because the app is not code-signed yet. Choose **More info → Run anyway**.
4. Pin the tray icon so it is always visible: **Settings → Personalization → Taskbar → Other system tray icons → KeepAwakeTool: On**.

Requires Windows 10 or 11 (x64). A macOS version is in progress on the `feature/v2-macos` branch.

## How it works

The app watches how long you have been idle. When you have been idle for the chosen interval
(60 seconds by default), it sends a tiny synthetic input, which resets the system idle timer,
then repeats every interval while you stay away. Any real mouse or keyboard input restarts the
countdown, so it never gets in your way while you work.

| Mode | What happens | Screen |
|---|---|---|
| Normal (default) | Input is simulated after each idle interval; the PC stays awake | Follows your Windows sleep settings |
| Force display off (S1) | Same as Normal, then the screen is turned off right after each nudge | Brief blink, otherwise off |
| Power-Save Mode (S3) | No simulated input; only keeps the PC from sleeping | Sleeps normally; presence apps will show Away |

## Using it

- **Tray icon colour:** green = running, yellow = paused, red = Power-Save Mode, grey = stopped.
- **Hover** the icon to see the countdown to the next keep-alive.
- **Left-click** opens Settings. **Right-click** gives Pause/Resume, the S1 and S3 toggles, Settings and Quit.

Settings has five tabs:

- **General:** idle interval (10–240 s), start with Windows, start minimised, theme.
- **Activity:** invisible nudge or a visible 1–10 px jiggle; optional F13/F14/F15 key every Nth time.
- **Power:** the S1 and S3 toggles.
- **Schedule:** only keep awake during working hours on chosen days.
- **Hotkey:** record a global shortcut (for example Ctrl+Alt+P) to pause and resume.

Settings are saved to `%AppData%\KeepAwakeTool\config.json` and logs to `%AppData%\KeepAwakeTool\logs`.

## Privacy

KeepAwakeTool has no network access, accounts, telemetry or crash reporting. Everything stays on your PC.

## Build from source

Needs the .NET 10 SDK.

```
dotnet build -c Release
dotnet test  -c Release -- xUnit.ParallelizeTestCollections=false
dotnet publish src/KeepAwakeTool.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o publish
```

`docs/manual-smoke.md` is the manual test checklist, and
`docs/superpowers/specs/2026-05-14-keepawaketool-design.md` is the design spec.

## Releases

Releases are built only from `main`. To publish one, tag a commit that is on `main` and push the tag:

```
git tag v1.0.0 <commit-on-main>
git push origin v1.0.0
```

The **Release** workflow checks the tag is on `main`, runs the tests, builds the Windows app and
attaches `KeepAwakeTool-win-x64.zip` to a GitHub release for that tag.
