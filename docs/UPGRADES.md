# BHelper: feature upgrade checklist

> `[x]` means done. "Coded" means the code is written and builds cleanly (0 warnings, 0 errors). It has not been tried on a real machine.
> Overall roadmap: see [ROADMAP.md](ROADMAP.md).

## A. Show RAM in GB (coded)

- [x] `HardwareSnapshot` also carries `RamUsedGb` and `RamTotalGb`
- [x] `SettingsForm` shows `58%  (9.3 / 16 GB)`, or `--` while there is no data

## B. Switch mode by power source (coded)

- [x] On startup, apply the mode for the current power source without a balloon
- [x] 3-second debounce for `SystemEvents.PowerModeChanged`, so plugging in does not switch modes several times
- [x] Balloon when the mode changes automatically or by hotkey
- [x] Mode hotkey: announce the new mode after switching

## C. Settings in the dashboard (coded)

- [x] Removed the "Switch mode by power source" checkbox from the dashboard and tray menu. Switching by power source is always on
- [x] Remember the mode per power source: the mode the user picks while plugged in is used again the next time it is plugged in, and the same for battery. Defaults are Balanced (AC) and Silent (battery) until the user picks. There is no separate UI for this
- [x] Hotkey button: click it, then press a key combination to change it (needs at least one of Ctrl/Alt/Shift; Esc cancels)
- [x] If a hotkey cannot be registered, restore the old one and show an error
- [x] Dashboard changes are saved to `settings.json` immediately

## C2. Bellator key (Fn+F10) through WMI (coded, tested on the machine)

- [x] `HidEventListener` listens to `HID_EVENT20` (`root\WMI`): `01-23-xx` = Fn+F10 → cycle modes
- [x] The `01-0F-xx` event (SystemPerMode) updates the menu and dashboard immediately, with 100 ms de-duplication because the firmware sends it twice
- [x] Ctrl+Alt+P stays as a fallback and can be changed in the dashboard
- [x] `EnableHidEventLog` only turns on the raw log `hid_events.txt`; it does not affect Fn+F10
- Note: Fn alone sends VK `0xFF`; do not call `RegisterHotKey` with that code

## D. Battery and updates (coded, clean build)

- [x] "Battery" row in the dashboard: `99%  Plugged in  Health 98%  2 cycles`, hidden when the machine has no battery. Three states: Charging, Plugged in (connected and full, so not charging), On battery. Hovering over the row shows an explanation
- [x] Health and cycle count are read once through the battery driver IOCTL (`BatteryInfoReader`), not `root\WMI`, because `BatteryStaticData` returns "Generic failure" on this machine. Checked: 57990 / 57000 mWh, 2 cycles, 98%, matching `powercfg /batteryreport`
- [x] Automatic update check at most every 24 hours, 30 seconds after startup, announced with a balloon that opens the download page when clicked. A failed check is retried the next time the app starts
- [x] The `UpdateChecker` URL matches `git remote` (`longvoquy/Bellator-helper`)

## D2. UI adjustments (coded, clean build)

- [x] The Battery and RAM rows have data as soon as the app opens: `PollingMonitorBase.UsesHardwareHost = false` for monitors that only use WMI, so they do not wait for LibreHardwareMonitor to open; they run in their own task
- [x] When the Battery row appears late, the dashboard keeps its bottom edge and does not slide off the screen
- [x] Dark tray context menu (`TrayMenuRenderer`): background, border, hover, white check mark, light gray info lines
- [x] Clicking the tray icon while the dashboard is open closes it (the double-click event was removed so it does not open and close repeatedly)
- [x] The dashboard close button is tinted white (`ResourceImageHelper.LoadTinted`)
- [x] The Battery row tooltip is drawn dark, about 240 px wide at most
- [x] The tray menu is a tool window (`TrayContextMenu`), so no Bellator button appears on the taskbar while it is open. **Not verified**: the window needs to be measured again after a build

## D3. Windows 11 style UI (released in v1.2.0, clean build, **only partly tried on the machine**)

- [x] Charcoal background, rounded cards, gray secondary text, accent color per mode (Silent purple, Balanced white, Beast yellow, Battle red)
- [x] Dashboard: CPU and GPU cards (temperature changes color as it gets hotter), percentage bars for RAM and Battery, a settings card with Fan, Mode key and Run at startup
- [x] `FanForm` uses the same controls; Apply is the primary button
- [x] Mode changes from the dashboard and tray menu run in the background, in click order; toggling Run at startup also runs in the background and ignores clicks while waiting
- [x] Fan limits are saved only when the WMI command succeeds; on failure the saved state is sent again. The result is shown in `FanForm` itself instead of a balloon (except when it fails after the window was closed)
- [x] Window corners are drawn by DWM on Windows 11; Windows 10 uses `Region`
- [ ] To check on a machine: changing modes, changing the hotkey, dragging the window, moving between two screens with different DPI, Windows 10

## D4. .NET 10 and the installer (v1.3.0)

- [x] Targets `net10.0-windows`; the release does not bundle the runtime (needs the .NET 10 Desktop Runtime)
- [x] Inno Setup installer (`installer/`): installs to Program Files, downloads the runtime if missing, repoints the Run at startup task, can be removed in Settings > Apps
- [x] The tray menu now has only the 4 modes, Open dashboard, Check for updates and Exit
- [x] The tray menu takes focus before opening, so clicking outside or pressing Esc closes it
- [x] Tried on the machine: installing without .NET 10 (downloads and installs the runtime), uninstalling
- [ ] Not seen on a machine: the "Downloading" / "Installing" runtime screens since they were split

## D5. AMD testing support (v1.3.1)

- [x] `--debug` also reports the Bellator firmware interface: `MICommonInterface` instances, the current mode and the fan speeds (read only). Checked on the Intel N176B as Administrator
- [x] [TESTING_AMD.md](TESTING_AMD.md): how owners of an AMD model try the app and report the result
- [ ] Nobody has tried the app on an AMD laptop yet

## D6. Steadier CPU temperature and dev tools (v1.3.2)

- [x] The dashboard header shows the app version
- [x] CPU temperature is read from `CPU Package` (`Core Max` only when there is no package sensor), sampled every second and shown as a 5-second average
- [x] Compared with MSI Afterburner over 348 seconds of gaming on an Intel N176B: mean 71.6 °C vs 71.8 °C, GPU 61.7 °C vs 61.3 °C. Measured with a Debug build; idle readings and the extra CPU or battery cost of sampling every second were not measured
- [x] Debug builds only: `DEV` label, a pin button that keeps the dashboard on top, the latest single CPU reading, and "Run at startup" locked. `dev.cmd` switches between the installed app and the Debug build
- [x] Debug builds only: fan speeds, fan caps and temperatures are logged to `%APPDATA%\BHelper\logs\fans_<start time>.csv`, to check the fan limit (section E1) on the machine
- [x] Fan window: the button is now **Turn off limit** (it was "Reset to auto"), and each slider reads `Auto` while the limit is off
- [x] Fan window: **Apply** is on only when there is a change to send, **Turn off limit** only while a limit is in effect

## E1. Fan control (coded, **tested on an Intel N176B in Silent mode**)

- [x] `FanControl` (Power) + `BellatorWmiClient`: WMI methods 20 `MaxFanSpeedSwitch` `[fan type, on/off]` and 21 `MaxFanSpeed` `[fan type, value]`. The value is an RPM cap in hundreds (24 = 2400 RPM); 0 = CPU/GPU fan, 1 = system fan
- [x] The value range per mode comes from the vendor table (Intel/AMD): Silent = Work, Balanced = Playing, Beast = Fastest, Battle = Fullspeed. Values are always clamped to this range
- [x] Off by default (the firmware decides): the app sends no fan command until the user turns on "Limit max fan speed"
- [x] Saved per mode in `settings.json` (`FanLimitEnabled`, `FanCpuGpuLimits`, `FanSysLimits`), applied again on startup and on mode change (as the vendor app does)
- [x] The default cap is the top of the range (least restrictive, same as the vendor app shows). The allowed range is shown under the ends of the slider, the "Running: N RPM" line is the real fan speed, and a note explains that the cap only matters when the fan wants to run faster
- [x] UI: a "Fan" row in the dashboard (`Auto >` / `Limited >`) opens the separate `FanForm` window with 2 dark sliders (`DarkSlider`), live RPM, and the Apply and Turn off limit buttons
- [x] Silent mode: caps of 2200/3600 and 1900/2700 RPM (CPU-GPU/system) held the fans at about 2170-2220/3620 and 1900/2720 RPM within about 10 seconds; turning the limit off released them
- [x] Battle mode: the lowest cap (4000/7500 RPM) is above what the fans reached on their own in that test (about 2800/6000 RPM), so it changed nothing
- [ ] Not tested: caps in Balanced and Beast, AMD models, whether the firmware resets the cap on mode change (the app applies it again, so this did not show)
- [ ] Missing: reading the cap back from the firmware (the vendor has no Get command for these two methods)

## E. Possible next steps (the vendor source already has the methods)

- [ ] GPU mode (hybrid / discrete): `GPUMode`
- [ ] Fn Lock and touchpad lock: `FnLock`, `TPLock`
