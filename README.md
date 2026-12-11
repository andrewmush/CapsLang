# CapsLang

A lightweight Windows utility that switches keyboard layout on **CapsLock** (macOS-style), with zero third-party dependencies.

## Features

- **`CapsLock`** — instantaneously switches keyboard layout via `WM_INPUTLANGCHANGEREQUEST` (no `Win+Space` popup, no `Alt` menu focus glitches).
- **`Shift + CapsLock`** — toggles regular Caps Lock.
- **Works in elevated (Administrator) windows** when installed via the Task Scheduler script.
- **No external dependencies** — single-file C# source (~220 lines), compiled locally with the built-in Windows `.NET Framework` compiler (`csc.exe`).
- **System tray icon** — quiet tray icon with an Exit option.
- **Standard Windows uninstall** — appears in **Settings → Apps → Installed apps** as *CapsLang (CapsLock Layout Switcher)*.

## Installation

1. Clone or download this repository.
2. Right-click `install-elevated.cmd` → **Run as administrator**.

This will:
- Compile `CapsLang.cs` into `C:\Program Files\CapsLang\CapsLang.exe`.
- Register a Scheduled Task (`CapsLang`) to start at logon with highest privileges (no UAC prompt on login).
- Register the app in **Windows Settings → Apps → Installed apps**.
- Start `CapsLang` immediately.

## Uninstallation

Either:
- Open **Settings → Apps → Installed apps**, find **CapsLang (CapsLock Layout Switcher)**, and click **Uninstall**, or
- Run `uninstall.ps1` as administrator.

## License

MIT
