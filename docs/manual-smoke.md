# KeepAwakeTool — Manual Smoke Test Plan (Windows v1)

Run after each release build (`dotnet publish -c Release -r win-x64 --self-contained`).

## Pre-flight
- Fresh log in to a Windows 11 box with Microsoft Teams installed.
- No prior KeepAwakeTool config in `%AppData%\KeepAwakeTool\`.
- **Required: pin the tray icon to the always-visible system tray.** After first launch,
  go to Settings → Personalization → Taskbar → "Other system tray icons" and toggle
  **KeepAwakeTool** to On. If the icon is left in the Windows 11 "hidden icons" overflow
  flyout, the right-click context menu can hang/orphan when hovering items: the overflow
  flyout auto-closes on focus loss and Avalonia's `TrayIcon`/`NativeMenu` does not keep it
  alive or dismiss correctly (a framework-level limitation in `Avalonia.Win32`, not app
  code). Pinning the icon avoids the focus-fragile flyout and the menu behaves normally.

## 1. First run / defaults
1. Launch the published `KeepAwakeTool.exe`.
2. Expect: the welcome screen opens. The tray icon shows a closed grey eye (Stopped).
3. Pick **Stay active**, leave **Start KeepAwake when I sign in** ticked, press **Start keeping awake**.
4. Expect: a toast says KeepAwake is on; the tray icon becomes an open green eye.
5. Expect: `%AppData%\KeepAwakeTool\config.json` exists with `"firstRunCompleted": true`.
6. Quit and launch again. Expect: no welcome screen, and the icon goes straight to green.
7. Left-click the tray icon. Expect: the quick panel opens above the tray. Click the icon again, press Esc, or click elsewhere: it hides.
8. Right-click the tray icon. Expect: Open KeepAwake, Turn off, Pause, Settings…, Quit.

## 1a. Quick panel
1. Open the panel. Expect: the ring counts down from the idle time while you are idle, and refills when you move the mouse.
2. Turn the **Keep awake** switch off. Expect: pill and icon show Stopped; your PC can sleep again.
3. Turn it on, then pick **30 min**. Expect: ring shows "30 min left" and "Awake until …"; tooltip says "Stops at …".
4. Temporarily set the clock or wait for the timer to end. Expect: KeepAwake stops by itself with a toast.
5. **Until 5 PM** is greyed out after 5 PM.
6. Switch **Mode** between the three options. Expect: the help line changes, and Settings → Power shows the same choice.
7. Switch Windows between light and dark taskbar (Settings → Personalization → Colors). Expect: the tray icon switches between dark and light colours so it stays visible.

## 1b. New pauses
1. Settings → Activity → turn on **Pause while the PC is locked**. Lock with Win+L, wait, unlock.
   Expect: the panel shows "Paused while your PC is locked" while locked, then Running again. The log has "Session locked"/"Session unlocked".
2. On a laptop, leave **Pause on low battery** on (default, below 20%), unplug and run the battery below the threshold.
   Expect: "Paused on low battery (NN%)", and the PC is allowed to sleep. Plug in: it resumes.

## 2. Presence with default config
1. Open Teams; sign in.
2. Do not touch keyboard/mouse for 15 minutes.
3. Expect: Teams status stays "Available" throughout.

## 3. Idle-anchored countdown
1. Open Settings → General; note the keep-alive interval (default 60 s).
2. Move the mouse; observe the tray tooltip — it should show a countdown close to the full interval.
3. Stop all input and wait.
4. Expect: the tooltip countdown decrements only while you are idle; at zero a synthetic input fires and the countdown resets to the full interval.
5. Move the mouse again; expect the countdown immediately resets toward the full interval and no injection occurs until idle ≥ interval.

## 4. Screen off mode
1. Settings → Power → pick **Screen off** (saves straight away, no Apply button).
2. Open the quick panel — **Screen off** is selected there too (and the other way round).
3. After idle ≥ one interval an injection fires; ~200 ms later the display turns off. Expect a brief blink on each injection.

## 5. Power-save mode
1. Settings → Power → pick **Power-save** (or pick it in the quick panel).
2. Tray icon shows a red eye with a lightning bolt. No mouse/keyboard input is injected. System still does not sleep (verify by waiting beyond the OS power-plan sleep timer).
4. Teams will mark you Away after its normal threshold. This is expected.

## 6. Global hotkey (key capture)
1. Settings → Hotkey → turn on **Pause from anywhere**.
2. Click **Record…**; the button shows "Press keys…". Press and hold Ctrl+Alt then tap **P**; release — the captured combination "Ctrl+Alt+P" is shown next to the button. (You do not type the combo; it is captured from real key presses. Pressing **Esc** while recording cancels and restores the previous combo. Pressing a key with no modifier shows a validation hint.)
3. From any focused app, press Ctrl+Alt+P. Tray icon turns yellow (Paused). Press again — returns to green.
5. Hotkey-registration-failure toast: set the hotkey to a combo already owned by Windows/another app (e.g. a Win+ shortcut the OS reserves), and expect a bottom-right toast: "Hotkey '…' could not be registered. It may already be in use…".

## 7. Working hours schedule
1. Settings → Schedule → turn on; set From = the next quarter hour, To = 15 minutes after it.
2. (Changes save straight away.)
3. Before start: tray reflects no activity. After start: activity resumes. After end: stops again.

## 8. Autostart
1. Settings → General → turn on **Start with Windows**.
2. Confirm registry value `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\KeepAwakeTool` points to the exe.
3. Reboot.
4. Expect: tray icon appears within ~10 s of login.

## 9. Single instance
1. With the app running, launch the exe again.
2. Expect: second instance exits immediately; original tray icon remains.

## 10. Theme
1. Settings → General → set Theme = Dark.
2. Expect: the Settings window (and any subsequent windows/toasts) switch to the dark variant immediately. Set back to Light, then System; each applies live without restart.

## 11. Heartbeat animation
1. Settings → General → turn on **Flash the tray icon on each nudge**.
2. Stay idle through an injection.
3. Expect: on each injection the tray icon briefly flashes the heartbeat icon (~160 ms) then returns to the normal state icon. With the flag off (default), no flash.

## 12. RDP / remote session note
1. Connect to the box over Remote Desktop and launch (or already have) the app.
2. Hover the tray icon. Expect: the tooltip includes "Remote session" (injection still works; local display-off is not meaningful over RDP). A line is also written to the log.

## 13. Corrupt config recovery + toast
1. Quit the app. Replace `%AppData%\KeepAwakeTool\config.json` with invalid JSON (e.g. `{`).
2. Launch the app. Expect: a bottom-right toast stating config.json was unreadable and reset to defaults, naming a `config.corrupt.<timestamp>.json` backup; that backup file exists alongside a fresh default `config.json`; the app runs normally (tray icon green).
3. (Runtime variant) With the app running, overwrite `config.json` with invalid JSON and save. Expect: the same corrupt-quarantine toast appears via the file watcher.

## 14. Idle countdown tooltip
1. With the app Running, hover the tray icon.
2. Expect: tooltip reads like "KeepAwake: Running · Runs until you turn it off", and the panel ring shows the seconds, and the seconds decrement only while idle, resetting on real input (mirrors §3).

## 15. Crash safety
1. Force-kill `KeepAwakeTool.exe` via Task Manager.
2. Expect: no Windows sleep block remains; ES_CONTINUOUS clears.
3. Logs under `%AppData%\KeepAwakeTool\logs\keepawaketool-YYYYMMDD.log` are present and readable.
