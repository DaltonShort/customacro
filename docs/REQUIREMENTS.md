# CustoMacro — Requirements (MVP)

Gathered from a stakeholder interview with the owner (sole user), 2026-12-13.

## Product summary

A Windows desktop app for building and running keyboard/mouse macros, mainly for
gaming and also for productivity. It must be highly customizable, and macros
must actually run (the previous Python version never fired them).

## Constraints

- Windows 10/11 x64 only. Single user. Desktop window UI.
- Target single-player / non-anti-cheat games. No anti-cheat evasion.
- Stack: C# / .NET 9, WPF UI, Win32 low-level hooks + `SendInput`.

## Glossary

| Term | Meaning |
| --- | --- |
| Profile | Named set of macros. One profile is active at a time. |
| Macro | Name + trigger + trigger mode + ordered list of steps. |
| Trigger | A keyboard hotkey combo (modifiers + key), e.g. `Ctrl+Shift+F1`. |
| Step | One action: key, text, delay, mouse, launch app, open URL, run script. |
| Panic key | Global combo that immediately stops every running macro. |

## Functional requirements

### R1 Profiles
- R1.1 Create, rename, duplicate, delete profiles.
- R1.2 Profiles persist as JSON under `%APPDATA%\CustoMacro\profiles` and load on start.
- R1.3 Exactly one profile is active; the user can activate one manually.
- R1.4 A profile can list process names (e.g. `eso64.exe`, `chrome.exe`). When the
  focused window belongs to one of them, that profile auto-activates. A profile
  marked *default* is used when no profile matches.
- R1.5 Profiles can be enabled/disabled globally with a master on/off switch.

### R2 Macros
- R2.1 Add, edit, duplicate, delete, enable/disable macros in a profile.
- R2.2 Each macro has: name, trigger, trigger mode, steps.

### R3 Triggers
- R3.1 Trigger is a keyboard combo: zero or more modifiers (Ctrl, Shift, Alt, Win)
  plus one non-modifier key. Captured by pressing it in the editor.
- R3.2 The trigger key is **passed through** to the focused app (not swallowed).
- R3.3 Trigger modes:
  - **Once** — runs the macro once. Has a configurable **tap count** (1, 2 or 3):
    the combo must be pressed that many times within the tap window
    (default 300 ms, configurable) to fire.
  - **Repeat N** — runs the macro N times back to back.
  - **Toggle loop** — first trigger starts looping, next trigger stops it.
  - **While held** — loops while the combo is held, stops on release (finishes
    nothing further after the current step).
- R3.4 Triggering a running *Once*/*Repeat N* macro again is ignored until it finishes.

### R4 Steps
- R4.1 Supported step types:
  - Key tap (press + release), key down, key up — any key, incl. modifiers.
  - Type text (Unicode string).
  - Delay (ms).
  - Mouse click: left/right/middle, at an absolute screen position.
  - Mouse move to an absolute screen position.
  - Mouse button down / up (for drags).
  - Launch app (path + arguments).
  - Open URL.
  - Run script/command (`cmd /c` command line).
- R4.2 Default delay between recorded steps is **500 ms**; editable per step.

### R5 Record mode
- R5.1 A **Record** button hides the main window and starts recording.
- R5.2 While recording, a click-through banner is shown at the **top-center** of
  the primary screen: "Recording — hold Esc for 1s to stop" (shows the actual stop combo).
- R5.3 Records, in order: key presses/releases and mouse button clicks with their
  absolute screen position. Mouse movement paths are **not** recorded.
- R5.4 Real timing is **not** recorded; a 500 ms delay step is inserted between
  recorded actions.
- R5.5 Default stop combo: hold **Esc for 1 s**. The stop combo is configurable.
  Keys belonging to the stop combo are not added to the macro.
- R5.6 Macro triggers are disabled while recording.
- R5.7 On stop, the main window returns and shows the recorded steps in the step editor.

### R6 Step editor
- R6.1 Step list: add, delete, reorder (move up/down), duplicate, edit each step's fields.
- R6.2 For mouse steps, a "pick position" helper captures the next click's screen position.

### R7 Safety
- R7.1 Global panic key (default `Ctrl+Shift+F12`, configurable) stops every
  running macro immediately and releases any keys/buttons the macro is holding.
- R7.2 Input injected by CustoMacro itself never triggers macros or gets recorded.
- R7.3 A macro stopping for any reason releases keys/buttons it pressed and did not release.

### R8 Settings
- Panic key, record stop combo + hold duration, tap window, default recorded delay.

## Non-functional requirements

- N1 Reliability: a macro fires on every valid trigger (the #1 failure of v1).
- N2 Hook callbacks do minimal work and return fast (Windows drops slow hooks).
- N3 Works in games that read DirectInput/raw input: keys are sent as scan codes.
- N4 Coordinates are DPI-correct (per-monitor DPI aware), incl. multi-monitor.
- N5 Core logic is platform-independent and unit-tested (TDD).
- N6 Starts in under 2 s; idle CPU near 0.

## Out of scope for MVP

Humanize/randomization, mouse path recording, recorded real timing, image/pixel
detection, conditions/variables, mouse-button or text-abbreviation triggers,
tray-only mode, import/export, macOS/Linux, anti-cheat evasion.
