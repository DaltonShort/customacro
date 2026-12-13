# CustoMacro

A customizable Windows macro app for gaming and productivity: hotkey-triggered
macros, record mode, per-app profiles, and a panic key.

> Rebuild in progress. See [docs/PLAN.md](docs/PLAN.md) for status.

- [Requirements](docs/REQUIREMENTS.md)
- [Research notes](docs/RESEARCH.md)
- [Phased plan](docs/PLAN.md)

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
