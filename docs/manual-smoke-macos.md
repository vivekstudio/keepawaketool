# KeepAwakeTool — macOS manual smoke test

Run on macOS 14 or later on Apple silicon, from the `KeepAwakeTool-macos-arm64.zip` that CI or a
release builds (unzip, drag **KeepAwake** to Applications, right-click → **Open** the first time).
To build it yourself on a Mac:

```
dotnet publish src/KeepAwakeTool.App -c Release -f net10.0 -r osx-arm64 --self-contained -o publish-mac
packaging/macos/make-app.sh publish-mac 0.0.0-dev KeepAwake-mac.zip
```

| # | Scenario | Steps | Expected |
|---|----------|-------|----------|
| 1 | First run | Launch a fresh install | Welcome screen opens; macOS asks for Accessibility; the eye shows in the menu bar, closed; no Dock icon |
| 2 | Without Accessibility | Pick **Start keeping awake** without granting the permission | Menu bar eye shows closed; tooltip says Accessibility permission needed; the quick panel and Settings show the yellow Accessibility notice; no nudges are sent, but the Mac does not sleep |
| 3 | Grant Accessibility at runtime | Settings → **Open System Settings**, turn KeepAwake on, then **Check again** | Notice goes away within a second; the eye opens; no restart needed |
| 4 | Quick panel | Click the menu bar eye | Panel opens at the top right under the menu bar; ring, switch, modes and timers work; clicking elsewhere hides it |
| 5 | Presence kept | Stay idle 15 min with Teams or Slack open | Status stays **Available**; the ring counts down and resets after each nudge |
| 6 | Idle-anchored timing | Move the mouse during the countdown | Countdown resets; no nudge until a full interval of real idle |
| 7 | Screen off mode | Pick **Screen off**, stay idle | Display sleeps shortly after each nudge; the Mac stays awake |
| 8 | Power-save mode | Pick **Power-save** | Eye shows a bolt; no synthetic input; the Mac does not idle-sleep |
| 9 | Timers | Pick **30 min** | Ring shows minutes left; at the end KeepAwake stops and a notice says so |
| 10 | Pause while locked | Settings → Activity → turn on **Pause while locked**, then lock the screen (Ctrl+Cmd+Q) | Panel shows **Paused while your Mac is locked**; it resumes after you unlock |
| 11 | Low battery | On a MacBook unplugged, set the low battery level above the current charge | KeepAwake pauses with the battery level shown; plugging in resumes it |
| 12 | Global hotkey | Set a hotkey, press it from another app | Pause and resume toggle; a combination already in use shows the failure notice |
| 13 | Start at login | Settings → General → **Start at login**, log out and in | KeepAwake starts; the switch matches **System Settings → General → Login Items** |
| 14 | Resume from sleep | Close the lid, reopen | Awake request is re-armed; nudges keep working |
| 15 | Single instance | Launch the app twice | Second launch exits; the first keeps running |
| 16 | Menu bar colour | Look at the eye on a light and a dark wallpaper, and in Light and Dark mode | The eye is drawn in the menu bar's own black or white, like Apple's icons; its shape shows the state (closed eye = off, pause bars, bolt = power-save) |
| 17 | Quit | Quit from the panel's Quit button and from the menu bar menu | KeepAwake closes within a second or two; the eye leaves the menu bar |
