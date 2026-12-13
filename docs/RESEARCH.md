# CustoMacro — Research notes

## Why v1 (Python, PySide6 + pynput) never ran macros

From reading the old `src/ui.py`:

1. **Modifier combos never matched.** With Ctrl held, pynput reports control
   characters (`Ctrl+A` → `'\x01'`), so the normalized pressed-key set never equalled
   the trigger set parsed from text like `ctrl+a`.
2. **Only the profile selected in the UI was checked**, and only when it was also
   marked active, so switching selection silently disabled macros.
3. **Qt widgets touched from the listener thread** (`_update_status` from the pynput
   callback), which is undefined behaviour in Qt and can fail silently or crash.
4. **Synthetic output re-entered the listener**, and keys were typed while the
   trigger's modifiers were still physically held (so `a` became `Ctrl+A`).
5. No tests, so none of this was caught.

The rebuild addresses each: virtual-key based chords (1), an explicit active-profile
model (2), hook events marshalled off the hook thread to the engine / UI dispatcher (3),
`LLKHF_INJECTED` filtering + releasing held modifiers before playback (4), TDD (5).

## Windows input APIs

| Need | API | Notes |
| --- | --- | --- |
| Global keyboard input | `SetWindowsHookEx(WH_KEYBOARD_LL)` | Needs a message loop on the installing thread. Use a dedicated thread with `GetMessage`. |
| Global mouse input | `SetWindowsHookEx(WH_MOUSE_LL)` | Same thread. Gives screen coords in physical pixels when per-monitor DPI aware. |
| Ignore own output | `KBDLLHOOKSTRUCT.flags & LLKHF_INJECTED`, `MSLLHOOKSTRUCT.flags & LLMHF_INJECTED` | Plus tag our input with a `dwExtraInfo` marker to distinguish from other injectors. |
| Hook timeout | `LowLevelHooksTimeout` (default ~1 s; Win7+ silently removes hooks that time out) | Callback only enqueues the event and returns `CallNextHookEx`. |
| Send keys | `SendInput` with `KEYEVENTF_SCANCODE` (+ `KEYEVENTF_EXTENDEDKEY` for arrows, Ins/Del, etc.) | Scan codes are what DirectInput / raw-input games read. VK→scan via `MapVirtualKey(MAPVK_VK_TO_VSC_EX)`. |
| Type text | `SendInput` with `KEYEVENTF_UNICODE` | Works for any char; some games ignore it — use key taps there. |
| Mouse move/click | `SendInput` with `MOUSEEVENTF_ABSOLUTE \| MOUSEEVENTF_VIRTUALDESK` | Coords normalized to 0–65535 over the virtual desktop (`GetSystemMetrics(SM_*VIRTUALSCREEN)`). Alternative: `SetCursorPos` then click. |
| DPI | `<dpiAwareness>PerMonitorV2</dpiAwareness>` in app manifest | Keeps recorded and replayed coordinates in the same physical-pixel space. |
| Focused app | `SetWinEventHook(EVENT_SYSTEM_FOREGROUND)` + `GetWindowThreadProcessId` + `Process.GetProcessById` | Event-driven profile auto-switch. |
| Elevated targets | UIPI blocks input to higher-integrity windows | If a game runs as admin, CustoMacro must too. Offer "Run as administrator" guidance. |
| Overlay banner | WPF `Window` with `Topmost`, `AllowsTransparency`, `WS_EX_TRANSPARENT \| WS_EX_TOOLWINDOW \| WS_EX_NOACTIVATE` | Click-through, never steals focus, hidden from Alt+Tab. |

## Timing

- `Task.Delay` / `Thread.Sleep` have ~15.6 ms resolution by default. Fine for the
  500 ms default; for tighter combos use `timeBeginPeriod(1)` during playback or a
  high-resolution waitable timer (`CREATE_WAITABLE_TIMER_HIGH_RESOLUTION`).

## Anti-cheat / terms of service

Games with kernel anti-cheat (Vanguard, EAC, BattlEye) may detect `SendInput`
(`LLKHF_INJECTED`) and ban. Many MMOs (e.g. ESO) prohibit automating combat.
CustoMacro makes no attempt to hide injected input. The user is responsible for
using it where allowed.

## Libraries considered

| Option | Verdict |
| --- | --- |
| Raw P/Invoke (`LibraryImport`) | **Chosen.** Small surface, no deps, full control of scan codes / flags. |
| InputSimulator / H.InputSimulator | VK-based by default; less control over scan codes. |
| SharpHook (libuiohook) | Cross-platform, but we're Windows-only and need injected-flag detail. |
| AutoHotkey | Great engine, but not an app we own/customize. |
