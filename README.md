# CustomMacro

A premium-looking, customizable macro profile manager built for Windows today with Linux compatibility in mind.

## Features

- Create, save, activate, and deactivate macro profiles
- Define simple macros as a trigger key and planned keystrokes
- Global trigger listener works while the app is running
- Toggle individual macros on/off
- Modern UI with sidebar, profile controls, and macro editor
- JSON-based profile persistence in `profiles/`

## Install

1. Create a Python virtual environment:

   ```powershell
   python -m venv .venv
   .\.venv\Scripts\Activate.ps1
   ```

2. Install dependencies:

   ```powershell
   pip install -r requirements.txt
   ```

## Run

```powershell
python main.py
```

## Project structure

- `main.py` — application entrypoint
- `src/models.py` — profile and macro data models
- `src/storage.py` — JSON persistence for profiles
- `src/ui.py` — Qt GUI frontend
- `profiles/` — saved profile files

## Future enhancements

- hotkey capture and runtime macro execution
- Linux-compatible input drivers and daemon mode
- advanced macro conditions, sequences and folder import/export
