# CustoMacro

A customizable Windows macro app for gaming and productivity: hotkey-triggered
macros, record mode, per-app profiles, and a panic key.

> Rebuild in progress. See [docs/PLAN.md](docs/PLAN.md) for status.

- [Requirements](docs/REQUIREMENTS.md)
- [Research notes](docs/RESEARCH.md)
- [Phased plan](docs/PLAN.md)

## Download

Every CI run uploads a self-contained `CustoMacro.exe` (no .NET install needed) as the
`CustoMacro-win-x64` artifact on the PR / Actions run page.

## Using it

1. **Profiles** (left): the `Default` profile is used when no other profile matches.
   Add `.exe` names (e.g. `eso64.exe, chrome.exe`) to switch profiles automatically
   when that app is focused.
2. **Macros** (middle): click *New*, name it, click the trigger box and press a combo.
   Pick a mode: run once (1–3 taps), run N times, toggle loop, or loop while held.
3. **Steps** (right): *Add step* for keys, text, waits, clicks, drags, programs, URLs
   and commands, or click **● Record**. The window hides, a red banner appears at the
   top of the screen, and every key press and mouse click is recorded (with a 500 ms
   wait between them) until you hold **Esc** for 1 second.
4. **Panic key** `Ctrl+Shift+F12` stops every running macro and releases held keys.
   Change it, the stop combo and the default delays in *Settings*.

If a game runs as administrator, run CustoMacro as administrator too, or Windows will
block its input.

## Build & test

Requires the .NET 9 SDK.

```powershell
dotnet build CustoMacro.sln
dotnet test CustoMacro.sln
dotnet run --project src/CustoMacro.App   # Windows only
```

Core logic (`src/CustoMacro.Core`) is platform-independent and its tests run on any OS.

## Layout

| Path | Purpose |
| --- | --- |
| `src/CustoMacro.Core` | Models, persistence, trigger/record/playback engines (no Windows deps) |
| `src/CustoMacro.Windows` | Win32 hooks, `SendInput`, foreground-window watcher |
| `src/CustoMacro.App` | WPF desktop UI |
| `tests/CustoMacro.Core.Tests` | xUnit tests |
