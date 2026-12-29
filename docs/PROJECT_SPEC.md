# BHelper: project specification

> This document describes the **current structure** and the **rules for extending it**, so that every platform or agent (Claude Code, Copilot, etc.) edits the code consistently, without sprawl or duplication.

**Structure version:** 2026-12-29  
**Target:** .NET 10 WinForms, `net10.0-windows`, Windows 10/11 x64

---

## 1. Purpose & scope

| Item | Description |
|------|-------------|
| Product | Tray app that shows CPU/GPU temperature and usage, switches performance modes, and has a small dashboard |
| Target hardware | Intel i7-13650HX, NVIDIA RTX 5060 Laptop, 16GB DDR5, Win11 |
| Out of scope | Proprietary Lecoo drivers that have not been reversed; web/mobile; cross-platform |
| Style reference | [G-Helper](https://github.com/seerge/g-helper): **only** how it splits folders, **do not** copy ASUS code |

---

## 2. Technology & dependencies

| Component | Details |
|-----------|---------|
| Runtime | .NET 10, Windows Forms (framework-dependent: users need the .NET 10 Desktop Runtime) |
| Packaging | `installer/` (Inno Setup 6): installer and portable build |
| Sensors | `LibreHardwareMonitorLib` 0.9.6, a singleton behind `HardwareMonitorHost` |
| CPU usage | `System.Diagnostics.PerformanceCounter` |
| WMI | `System.Management` (in `WmiHelper`, monitors) |
| Registry | `Microsoft.Win32.Registry`: AutoStart, debug dump |
| Settings | `%APPDATA%\BHelper\settings.json` (`System.Text.Json`) |
| Privileges | `app.manifest` → `requireAdministrator` (Intel CPU temperature/MSR) |

**Do not add** UI packages (WPF, Avalonia), a DI container or a logging framework unless explicitly requested.

---

## 3. Directory tree (source)

```
BHelper/
├── AGENTS.md                 ← Entry point for AI (read first)
├── README.md                 ← User guide: install, build, debug
├── Program.cs                ← Main, mutex, --debug
├── BHelper.csproj
├── BHelper.sln
├── app.manifest              ← UAC administrator
├── installer/                ← BHelper.iss + build-installer.cmd (output in bin/Installer/)
├── docs/
│   ├── PROJECT_SPEC.md       ← This file
│   ├── ROADMAP.md            ← Improvement roadmap
│   ├── UPGRADES.md           ← Feature checklist and what has been tested
│   ├── structure.json        ← Machine-readable metadata
│   ├── archive/              ← Outdated planning notes, history only
│   └── images/               ← README screenshots
├── App/
│   ├── Hardware/
│   ├── Power/
│   ├── Tray/
│   └── Utils/
└── Resources/
    └── gcc.ico               ← App icon, plus the PNG icons
```

**Skip when searching or editing:** `bin/`, `obj/`, `.vs/`, `node_modules/` (if present).

---

## 4. Layered architecture

```
                    ┌─────────────────┐
                    │   Program.cs    │
                    └────────┬────────┘
                             │
              --debug        │         normal
                 │           │           │
                 ▼           ▼           ▼
        HardwareDebugger   Mutex      TrayApp (ApplicationContext)
                                        │
                    ┌───────────────────┼───────────────────┐
                    ▼                   ▼                   ▼
              CpuMonitor           GpuMonitor          SettingsForm
              GpuMonitor...        PowerMode           NotifyIcon + menu
                    │                   │
                    └─────────┬─────────┘
                              ▼
                    HardwareMonitorHost (singleton Computer)
                    SensorReader / WmiHelper
```

### Polling data flow

1. `TrayApp` creates `CpuMonitor` and `GpuMonitor`. `GpuMonitor` polls every `Settings.UpdateIntervalMs`; `CpuMonitor` samples every second and reports the average of the last 5 temperature readings.
2. Monitor `Start()` → `HardwareMonitorHost.Acquire()` → timer → `UpdateAll()` → `Refresh()` → `Updated` event.
3. `TrayApp` subscribes to `Updated` → marshals to the UI thread → updates the menu, icon and `SettingsForm` through `HardwareSnapshot`.

### Tray UI flow (Windows 11)

- **Do not** assign a `ContextMenuStrip` directly to the `NotifyIcon` (it blocks left-click).
- Left-click → open `SettingsForm`, or close it if it is open.
- Right-click → `TrayContextMenu.ShowAtCursor()`: takes focus before `Show`, otherwise clicking outside or pressing Esc does not close the menu.
- The menu only has the 4 modes, Open dashboard, Check for updates and Exit. Temperatures are in the tooltip and dashboard, battery in the dashboard.

---

## 5. Namespaces & naming

| Rule | Example |
|------|---------|
| Root namespace | `BHelper` |
| App code | `BHelper.App.{Layer}` |
| Layer = folder name | `BHelper.App.Hardware` |
| Monitor class | `{Part}Monitor` : `PollingMonitorBase` |
| Static helpers | `{Name}Helper` or a descriptive name (`SensorReader`) |
| UI form | `{Name}Form` in `Tray/` |
| Internal when used only inside the layer | `HardwareMonitorHost`, `SensorReader`, `HardwareSnapshot` |

**One main public type** per file (small nested types excepted). Do not put several monitors in one file.

---

## 6. Responsibility matrix (file → role)

### `App/Hardware/`

| File | Responsibility | Notes |
|------|----------------|-------|
| `HardwareMonitorHost.cs` | Singleton `Computer`, ref-counted Acquire/Release, `UpdateAll()` | The **only** place with `new Computer()` |
| `PollingMonitorBase.cs` | Timer, Acquire/Release, `PollNow()`, `Updated` event | Base for every monitor |
| `SensorReader.cs` | Reads LHM sensors by `HardwareType` / `SensorType` | `internal static` |
| `WmiHelper.cs` | Shared WMI queries | Avoids duplicate WMI strings |
| `CpuMonitor.cs` | Usage %, temp, freq | PerformanceCounter + LHM |
| `GpuMonitor.cs` | Load, temp, VRAM, clock | LHM GpuNvidia |
| `RamMonitor.cs` | RAM used/total % | Wired into the tray app (RAM row in `SettingsForm`) |
| `FanMonitor.cs` | Fan RPM from LHM + WMI fallback | Wired into the tray app (fan RPM in `SettingsForm`) |

### `App/Power/`

| File | Responsibility | Notes |
|------|----------------|-------|
| `PowerMode.cs` | `PowerModeKind` enum, `SetMode`, `Current`, `TrySyncFromSystem`, `Next`, `IsOnAcPower` | Modes: Silent, Balanced, Beast, Battle. Calls Bellator WMI; `Next` is for the hotkey; `IsOnAcPower` is for switching by power source |
| `PerformanceProfile.cs` | Menu display metadata (`All`) | The UI reads from here; do not hardcode mode names |

### `App/Tray/`

| File | Responsibility | Notes |
|------|----------------|-------|
| `TrayApp.cs` | `ApplicationContext`, NotifyIcon, menu, monitor lifecycle | UI orchestrator |
| `SettingsForm.cs` | Dashboard popup (replaces PopupForm from the old plan) | Dark theme through `TrayTheme` |
| `HardwareSnapshot.cs` | Readonly DTO with the metrics for the UI | Extend it when adding a metric |
| `TrayContextMenu.cs`, `TrayMenuRenderer.cs` | Right-click menu and its dark renderer | Open it with `ShowAtCursor()` |
| `TrayTheme.cs` | Palette, DPI-aware fonts, accent color per mode (`ModeAccent`) | Charcoal background; no hardcoded colors in forms |
| `FanForm.cs` | Fan limit window | Opened from the Fan row of the dashboard |
| `CardPanel.cs`, `UiButton.cs`, `ModeButton.cs`, `ToggleSwitch.cs`, `ThinProgressBar.cs`, `DarkSlider.cs` | Custom-drawn controls | Logical sizes at 96 DPI, scaled with `TrayTheme.Scale` |
| `UiDraw.cs`, `WindowChrome.cs` | Rounded drawing; window corners (DWM on Win 11, `Region` on Win 10) and window dragging | Shared by both forms |
| `GlobalHotkeyWindow.cs` | Global hotkey (`RegisterHotKey`) through a hidden `NativeWindow` | Default Ctrl+Alt+P, configured in `Settings` |

### `App/Utils/`

| File | Responsibility | Notes |
|------|----------------|-------|
| `Settings.cs` | Load/Save JSON in AppData | |
| `StartupHelper.cs` | Run at startup through the Task Scheduler task `BHelper` | |
| `AutoStart.cs` | HKCU `Run` key `BHelper` | Older method; the dashboard toggle uses `StartupHelper` |
| `AdminHelper.cs` | Checks for admin rights | Shows the CPU temp hint |
| `UpdateChecker.cs` | Compares the latest GitHub release with the app version | |
| `HardwareDebugger.cs` | `--debug` dump of sensors/WMI/registry | Output `logs/hardware_dump.txt` |

### Root

| File | Responsibility |
|------|----------------|
| `Program.cs` | Args, mutex, startup |

---

## 7. Allowed / forbidden dependencies

### Dependency matrix (row may import column)

|  | Hardware | Power | Tray | Utils |
|--|:--------:|:-----:|:----:|:-----:|
| **Hardware** | ✓ | ✗ | ✗ | ✗ |
| **Power** | ✗ | ✓ | ✗ | ✗* |
| **Tray** | ✓ | ✓ | ✓ | ✓ |
| **Utils** | ✓** | ✗ | ✗ | ✓ |

\* If Power needs to write a log file, use `System.IO` directly; do not reference Tray.  
\** Only `HardwareDebugger` references Hardware/LHM.

### Strictly forbidden

- `Hardware` → `Tray` / WinForms
- Creating another `Computer` outside `HardwareMonitorHost`
- Duplicating WMI/LHM parsing that `SensorReader` / `WmiHelper` already do
- Power mode logic in `TrayApp` (it must go through `PowerMode`)
- New files directly in `App/` (always use a subfolder)

---

## 8. Required patterns

### Adding a hardware monitor

```csharp
// App/Hardware/XxxMonitor.cs
public sealed class XxxMonitor : PollingMonitorBase
{
    public XxxMonitor(int intervalMs = 2000) : base(intervalMs) { }

    public float SomeMetric { get; private set; }

    protected override void Refresh()
    {
        // Read through HardwareMonitorHost.Computer + SensorReader
        // or WmiHelper; never new Computer()
    }
}
```

Wire it in `TrayApp`: construct → `Updated` → `HardwareSnapshot` → UI.

### Updating the UI from the background

- Use `SynchronizationContext.Post` (already in `TrayApp`); never touch controls directly from a timer thread.

### Power mode

`PowerMode.SetMode` switches modes through Bellator WMI (`BellatorWmiClient`). Keep all of this logic in `App/Power/`. The optional debug log is `%APPDATA%\BHelper\logs\power_debug.txt` (`EnablePowerDebugLog`).

### Settings

- Read: `Settings.Load()` when `TrayApp` starts
- Write: `settings.Save()` after a UI change; do not write JSON files elsewhere

---

## 9. Implementation status

| Phase | Description | Status |
|-------|-------------|--------|
| 1 | CPU/GPU hardware monitoring | ✅ |
| 2 | Tray + SettingsForm dashboard | ✅ (SettingsForm replaces PopupForm) |
| 3 | Real power mode control (Bellator WMI, switching by power source, hotkey) | ✅ |
| 4 | Auto-start + settings persistence | ✅ |
| 5 | `--debug` HardwareDebugger | ✅ |
| — | RamMonitor / FanMonitor in the UI | ✅ |

---

## 10. Anti-patterns (avoid code sprawl)

| Do not | Do instead |
|--------|------------|
| Copy a whole monitor class from another repo | Adapt it to `PollingMonitorBase` + `SensorReader` |
| Add a `PopupForm` next to `SettingsForm` | Extend `SettingsForm` |
| Hardcode mode strings in the menu | `PerformanceProfile.All` |
| Run several timers that each read LHM | One host + several monitors sharing the ref-count |
| Put sensor logic in `TrayApp` | A property on the monitor |
| Create `Helper2`, `UtilsNew` files | Extend the existing helper, or use the right layer |

---

## 11. Checklist for adding a feature

Before creating a file, answer:

1. Which layer does it belong to? (`Hardware` / `Power` / `Tray` / `Utils`)
2. Does a similar class already exist? (grep the metric name)
3. Does it need `PollingMonitorBase`?
4. Does the UI need new snapshot data? → edit `HardwareSnapshot`
5. Does it need a new setting? → a property in `Settings.cs`
6. Does it break the dependency matrix?

---

## 12. Commands

| Command | Purpose |
|---------|---------|
| `dotnet build` | Build |
| `dotnet run -- --debug` | Dump hardware → `bin/.../logs/hardware_dump.txt` |
| `installer\build-installer.cmd` | Publish the framework-dependent build and the installer into `bin/Installer/` |

---

## 13. Keeping the docs in sync

When the **structure** changes (new folder, main class, monitor wiring):

1. Update `docs/structure.json`
2. Update the status table in this file, and `AGENTS.md` if needed
3. Update `README.md` if a user-facing path changes

---

## 14. The old plan

[`archive/original-plan.md`](archive/original-plan.md) describes `PopupForm.cs`, but **the code uses `SettingsForm.cs`**. **Do not** bring PopupForm back unless the user asks to change the name or flow.
