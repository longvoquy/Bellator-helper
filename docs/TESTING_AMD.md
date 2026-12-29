# Testing B-helper on an AMD laptop

For owners of a **Bellator / Lecoo Fighter with an AMD CPU**. The test takes about 10 minutes.

**Current status: untested on AMD.** B-helper is developed on the Intel N176B. Switching modes and reading fan speed should also work on AMD models that use the same firmware interface, but nobody has confirmed it yet. Your result, good or bad, is what we need.

> Laptop from another brand? Performance modes and the fan limit will most likely not work.

## Before you start

- **The app sets a performance mode as soon as it starts:** Balanced on the charger, Silent on battery. It does not touch the fan limit unless you turn it on.
- It does not flash the BIOS or replace your control center. Keep the control center installed, so you can go back to it.
- It needs Administrator rights, and the files are not code-signed, so SmartScreen may show a warning. Download only from the link below. You can also [build it from source](../README.md#build-from-source).
- Save your work and plug in the charger.

## 1. Install

1. Exit the Bellator / Lecoo control center, including its tray icon, so the two apps do not both change the mode.
2. Download **`BHelper-Setup.exe`** from the [latest release](https://github.com/longvoquy/Bellator-helper/releases/latest) and run it. It installs the .NET 10 Desktop Runtime if you do not have it.
3. Start **Bellator Helper** and left-click its tray icon to open the dashboard.

Leave **Run at startup** off while testing.

## 2. Check

| # | Do this | Expected |
|---|---|---|
| 1 | Look at the CPU temperature | A believable number that rises under load |
| 2 | Look at the GPU temperature | A believable number for the dedicated GPU |
| 3 | Look at the fan speed | RPM is not stuck at 0 while you can hear the fans |
| 4 | Select **Silent**, wait 30 seconds, then select **Battle** | The selected mode stays selected, and the fans get clearly faster |
| 5 | Press `Fn+F10` | The mode changes, and the dashboard follows |

**Do not use the fan limit yet** (**Fan** > **Limit max fan speed**). It has separate values for AMD, but they have never been tried on a real AMD laptop.

**Stop testing** if the fans stay off while the laptop is hot, or if it freezes or shuts down. Exit the app, restart the laptop, and report it.

## 3. Send the result

[Open a bug report](https://github.com/longvoquy/Bellator-helper/issues/new?template=bug_report.md), even if everything works. Replace the template with this:

```text
Title: [AMD] <laptop model>

Laptop model:
CPU:
GPU:
Windows version:
B-helper version:

1. CPU temperature: OK / wrong / missing
2. GPU temperature: OK / wrong / missing
3. Fan speed: OK / wrong / always 0
4. Silent to Battle: OK / no change / jumps back
5. Fn+F10: OK / nothing happens

Notes:
```

If any of checks 1 to 4 failed, please attach a hardware report as well. Exit B-helper, open PowerShell and run:

```powershell
Start-Process "C:\Program Files\BHelper\BHelper.exe" -ArgumentList "--debug"
```

A message shows where `hardware_dump.txt` was saved. It lists your sensors, CPU, fans, firmware interface and any Bellator / Lecoo services, including file paths. Read it before you post it, because issues are public.

## 4. Go back

1. If you turned on the fan limit, open **Fan** and choose **Turn off limit** first.
2. Remove **Bellator Helper** in **Settings > Apps**.
3. Open your control center and select the mode you want.

Two things stay behind: your settings in `%APPDATA%\BHelper`, which you can delete, and the .NET runtime, which other apps may use.
