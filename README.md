<div align="center">

<img src="Resources/gcc.ico" width="72" alt="B-helper icon">

# B-helper

**A lightweight tray app that replaces the control center on Bellator / Lecoo Fighter laptops.**

[![Release](https://img.shields.io/github/v/release/longvoquy/Bellator-helper)](https://github.com/longvoquy/Bellator-helper/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/longvoquy/Bellator-helper/total)](https://github.com/longvoquy/Bellator-helper/releases)
[![License: MIT](https://img.shields.io/github/license/longvoquy/Bellator-helper)](LICENSE)
![Windows 10/11](https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-0078D4)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)

[**Download**](https://github.com/longvoquy/Bellator-helper/releases/latest) · [Features](#features) · [FAQ](#faq) · [Build from source](#build-from-source)

<img src="docs/images/overview.png" alt="Dashboard, fan control window and tray menu">

</div>

## Features

- **Four performance modes**: Silent, Balanced, Beast and Battle, from the dashboard, the tray menu or the keyboard.
- **Remembers a mode per power source**: one for the charger, one for battery, switched automatically.
- **Live temperatures and fan speed** for CPU and GPU, with colors that change as they get hotter. The CPU temperature is a 5-second average, so it stays readable instead of jumping around.
- **Fan limit**: cap the maximum fan speed per mode, within the manufacturer's own range.
- **RAM and battery**: usage, charge, battery health and cycle count.
- **Mode key**: `Fn+F10`, or a shortcut you choose (default `Ctrl+Alt+P`).
- **Run at startup** without a UAC prompt at every sign-in.

Each mode has its own accent color:

<img src="docs/images/modes.png" alt="The dashboard in Silent, Balanced, Beast and Battle mode">

<sub>Screenshots use sample values.</sub>

## Install

Get the files from the [latest release](https://github.com/longvoquy/Bellator-helper/releases/latest).

| File | Best for | .NET 10 Desktop Runtime |
|---|---|---|
| **`BHelper-Setup.exe`** (recommended) | Most people. Installs to `C:\Program Files\BHelper`. | Downloaded from Microsoft if missing |
| `BHelper.exe` | Portable use, no installation | [Install it yourself](https://dotnet.microsoft.com/download/dotnet/10.0) |

The files are not code-signed, so Windows SmartScreen may show a warning the first time you open them.

**Update:** run the new `BHelper-Setup.exe` over the old version. Your settings are kept.

**Uninstall:** choose **Turn off limit** in the fan window if you use a fan limit, then remove Bellator Helper in **Settings > Apps**.

## Usage

| Action | Result |
|---|---|
| Left-click the tray icon | Open or close the dashboard |
| Right-click the tray icon | Switch mode, check for updates, exit |
| Hover over the tray icon | CPU and GPU temperature |
| `Fn+F10` or `Ctrl+Alt+P` | Next performance mode |
| Click **Fan** in the dashboard | Set a fan limit |

## Supported hardware

Developed for the **Bellator / Lecoo Fighter N176B** (Intel i7-13650HX, RTX 5060 Laptop) on Windows 11. Similar models may work, but they have not been tested. If you try one, please [open an issue](https://github.com/longvoquy/Bellator-helper/issues) with the result.

**AMD CPU?** Not tested yet. Follow the 10-minute [AMD testing guide](docs/TESTING_AMD.md) and tell us how it went.

## FAQ

<details>
<summary><b>Why does it need Administrator rights?</b></summary>

Reading the CPU temperature on Intel requires low-level access (MSR) that Windows only gives to administrators.
</details>

<details>
<summary><b>How does Run at startup work?</b></summary>

It creates a scheduled task named `BHelper` that starts the app with the rights it needs. The task stores the path of the exe, so if you move the portable version, turn the switch off and on again.
</details>

<details>
<summary><b>Does the fan limit set a fixed speed?</b></summary>

No. It is a ceiling: the fans still slow down when the laptop is cool. A lower limit is quieter but hotter.
</details>

<details>
<summary><b>Where are my settings?</b></summary>

In `%APPDATA%\BHelper\settings.json`. Uninstalling does not delete them.
</details>

<details>
<summary><b>Does it connect to the internet?</b></summary>

Only to GitHub, at most once a day or when you choose **Check for updates**, to see whether there is a new version.
</details>

## Build from source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), and [Inno Setup 6](https://jrsoftware.org/isinfo.php) for the installer.

```powershell
dotnet build BHelper.sln          # debug build
installer\build-installer.cmd     # release files, in bin\Installer\
dotnet run -- --debug             # write a hardware report (run as Administrator)
```

The hardware report is saved to `bin\Debug\net10.0-windows\logs\hardware_dump.txt`.

To try a change while the app is installed, double-click `dev.cmd`. It stops the running app, builds and starts the Debug build, and reopens the installed app after you exit. A Debug build shows `DEV` next to the version, adds a pin button that keeps the dashboard on top (handy for comparing readings with another monitoring tool), and locks "Run at startup". It also logs fan speeds, fan caps and temperatures to `%APPDATA%\BHelper\logs\fans_<start time>.csv`.

<details>
<summary><b>Project layout</b></summary>

```
App/
  Hardware/   Sensor polling: CPU, GPU, RAM, fans, battery
  Power/      Performance modes and fan limit
  Tray/       Tray icon, dashboard, fan window
  Utils/      Settings, startup task, update check
installer/    Inno Setup script
docs/         Architecture notes and roadmap
```
</details>

## Contributing

Issues and pull requests are welcome. Start with [CONTRIBUTING.md](CONTRIBUTING.md); the architecture rules are in [docs/PROJECT_SPEC.md](docs/PROJECT_SPEC.md) and planned work is in [docs/ROADMAP.md](docs/ROADMAP.md).

## Credits

- [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) for the sensors
- [G-Helper](https://github.com/seerge/g-helper) for the idea of a small tray app instead of a heavy control center

B-helper is an independent project, not affiliated with Bellator or Lecoo. Released under the [MIT License](LICENSE).
