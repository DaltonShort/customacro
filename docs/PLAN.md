# CustoMacro — Phased plan to MVP

Approach: **TDD** for everything in `CustoMacro.Core` (red → green → refactor),
with Windows specifics behind interfaces so they can be faked. Win32 adapters and the
WPF UI stay thin and are verified on a real Windows machine against the checklist
at the bottom.

## Architecture

```
CustoMacro.App (WPF, net9.0-windows)       UI, view models, overlay banner
        │
CustoMacro.Windows (net9.0-windows)        Low-level hooks, SendInput, foreground watcher, launcher
        │ implements
CustoMacro.Core (net9.0, no Windows deps)  Models, JSON store, engines, interfaces
        ▲
CustoMacro.Core.Tests (xUnit)              Unit tests with fakes (clock, input sink, input source)
```

Core interfaces (faked in tests):

- `IInputSource` — raises `InputEvent`s (key down/up, mouse down/up with position, timestamp, injected flag).
- `IInputSink` — key down/up by virtual key, type text, mouse move/down/up at a point.
- `IDelay` — `Task DelayAsync(TimeSpan, CancellationToken)`.
- `IClock` — monotonic now.
- `IForegroundAppSource` — raises focused process-name changes.
- `IShell` — launch app, open URL, run command.

## Phase 0 — Requirements, research, scaffold ✅
- Interview → `docs/REQUIREMENTS.md`; research → `docs/RESEARCH.md`; this plan.
- Wipe v1. Solution with Core / Windows / App / Core.Tests. Windows CI (build + test).

## Phase 1 — Domain model + persistence (Core, TDD) ✅
- `Key` (virtual-key codes + names), `KeyChord` parse/format/match (`"Ctrl+Shift+F1"`).
- `Macro`, `Profile`, `TriggerMode` (Once w/ tap count 1–3, RepeatN, ToggleLoop, WhileHeld), `Settings`.
- Step types (polymorphic): KeyTap, KeyDown, KeyUp, TypeText, Delay, MouseClick,
  MouseMove, MouseDown, MouseUp, LaunchApp, OpenUrl, RunCommand.
- `ProfileStore`: JSON round-trip (System.Text.Json polymorphism), safe file names,
  corrupt-file tolerance, settings file.
- Done when: round-trip and validation tests pass.

## Phase 2 — Engines (Core, TDD) ✅
- `KeyboardState`: tracks held keys from input events; detects chord press/release.
- Trigger handling (in `MacroHost`): per-macro state for all trigger modes, tap counting in a
  window, ignores injected events, disabled while recording.
- `MacroRunner`: executes steps through `IInputSink`/`IShell`/`IDelay`, loops,
  cancellation, releases held keys/buttons on stop, releases physically held
  trigger modifiers before playback.
- `PanicKey`: cancels all runs.
- `Recorder`: builds steps from events, inserts default delays, collapses
  down/up pairs into taps / clicks, detects stop-combo hold, strips stop keys.
- `ProfileSwitcher`: foreground process → active profile with default fallback.
- `MacroHost`: wires the above together (the app's single entry point into Core).
- Done when: engine tests cover every trigger mode, tap counts, panic, recorder rules.

## Phase 3 — Windows adapters (CustoMacro.Windows) ✅
- Hook thread with message loop (`WH_KEYBOARD_LL`, `WH_MOUSE_LL`) → `IInputSource`.
- `SendInput` scan-code sink → `IInputSink`; Unicode text; absolute virtual-desktop mouse.
- `SetWinEventHook` foreground watcher → `IForegroundAppSource`.
- `IShell` via `Process.Start`.
- Pure helpers (VK→scan code ext flag table, coordinate normalization) unit-tested.

## Phase 4 — WPF UI (CustoMacro.App) ✅
- Main window: profile list (add/rename/duplicate/delete, process names, default,
  activate), master on/off, macro list (enable toggle), macro editor (name, trigger
  capture box, mode + tap count / N), step editor (add/edit/delete/reorder/duplicate).
- Record flow: hide window → top-center click-through banner → stop combo → editor.
- Settings dialog (panic key, stop combo + hold, tap window, default delay).
- Status bar: active profile, running macros. PerMonitorV2 manifest.

## Phase 5 — MVP verification & packaging
- Run the acceptance checklist below on Windows.
- `dotnet publish` self-contained single-file `CustoMacro.exe`; CI uploads it as an artifact.

## MVP acceptance checklist (Windows)
1. Create profile, add macro `Ctrl+Shift+1` → type "hello" into Notepad. Fires every time.
2. Tap count 2: single press does nothing; double press within 300 ms fires.
3. Repeat N=3 runs three times; Toggle loop starts/stops; While held stops on release.
4. Panic key stops a looping macro immediately; no stuck modifier keys afterwards.
5. Record: click Record, window hides, banner shows top-center, click a browser
   button and type keys, hold Esc 1 s → editor shows clicks/keys with 500 ms delays.
   Playing it back clicks the same button.
6. Auto-switch: profile bound to `notepad.exe` activates when Notepad is focused.
7. Restart the app: profiles and settings are restored.
8. Macro output never re-triggers macros and is never recorded.
