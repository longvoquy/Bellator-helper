# BHelper: improvement roadmap

> `[x]` means done, `[ ]` not started, `[~]` partly done or dropped. Update this file when something is finished or the plan changes.
> Layer rules and the checklist for adding a feature: see [PROJECT_SPEC.md](PROJECT_SPEC.md).
> "Coded" means the code is written and builds cleanly (0 warnings, 0 errors). It has not been tried on a real machine.

## Do first (quick, low risk)

- [x] **1. Make the docs match the code**
  - [x] `PROJECT_SPEC.md`: `PowerMode` calls Bellator WMI and is no longer a stub
  - [x] `PROJECT_SPEC.md` + `AGENTS.md`: `RamMonitor` / `FanMonitor` are wired into the tray app
  - [x] `docs/structure.json` reflects the actual status
- [x] **2. Show RAM** (coded)
  - [x] Wire `RamMonitor` into `TrayApp`
  - [x] Add `RamUsagePercent` to `HardwareSnapshot`
  - [x] Show RAM in `SettingsForm` (RAM row below GPU)
- [x] **3. Switch mode by power source** (coded)
  - [x] `IsOnAcPower()` logic in `PowerMode`; `TrayApp` listens to `SystemEvents.PowerModeChanged`
  - [x] Remember separate modes for AC and battery (`AcPowerMode`, `BatteryPowerMode` in `Settings.cs`), updated when the user picks a mode
  - [x] No on/off toggle any more: the feature is always on
  - [x] Background mode changes do not overwrite `DefaultPowerMode`
- [x] **4. Mode hotkey** (coded)
  - [x] Global hotkey through `GlobalHotkeyWindow`, default Ctrl+Alt+P, cycles through the modes
  - [x] Configurable with `HotkeyModifiers` / `HotkeyKey` in `settings.json`, and with the hotkey button in the dashboard
  - [x] The Bellator key (Fn+F10) is received through WMI `HID_EVENT20`, see `UPGRADES.md` section C2
- [x] **5. Finish the update check** (coded)
  - [x] "Check for updates" in the tray menu uses `UpdateChecker`
  - [x] When a new version exists, offer to open the release page; otherwise say the app is up to date

## Do later (needs more information from the machine)

- [~] **6. Temperature history sparkline** (built, then removed)
  - [x] Tried a ring buffer and a sparkline panel. Dropped because it repeated the numbers already on the dashboard and the two lines almost overlapped
- [x] **7. Battery information** (coded)
  - [x] `BatteryMonitor`: percentage and power source through `Win32_Battery`; health and cycles through the battery driver IOCTL (`BatteryInfoReader`)
  - [x] Shown in the "Battery" row of `SettingsForm` (removed from the tray menu in v1.3.0)
- [x] **9. Power log file** (coded)
  - [x] `PowerDebugLog` writes `logs/power_debug.txt` in `%APPDATA%\BHelper`
  - [x] Off by default, enabled with `EnablePowerDebugLog` in `settings.json`

## Not done (the vendor source already has the WMI methods, see `UPGRADES.md` section E)

- [~] **10. Fan control** (max fan): caps work in Silent mode on an Intel N176B; Balanced, Beast and AMD are untested. See `UPGRADES.md` section E1
- [ ] **11. GPU mode switching** (hybrid / discrete): `GPUMode` method
