# BHelper: guide for AI agents

Read this file **before** changing code. Full details are in [`docs/`](docs/).

## Project goal

A lightweight **system tray** app (WinForms, .NET 10) that replaces Bellator Control Center on **Bellator / Lecoo Fighter N176B** laptops (and similar). Display name: **Bellator Helper** / **B-helper**. Windows 10/11 only.

## Required reading

| File | Purpose |
|------|---------|
| [docs/PROJECT_SPEC.md](docs/PROJECT_SPEC.md) | Architecture, where code belongs, status of each module |
| [docs/structure.json](docs/structure.json) | Machine-readable structure (JSON) for tools |
| [README.md](README.md) | Build, publish, `--debug` |

## Short rules (do not break)

1. **One sensor source:** all LibreHardwareMonitor reads go through `HardwareMonitorHost` + `SensorReader`. Never create a `Computer` in another class.
2. **New monitors:** inherit `PollingMonitorBase`, live in `App/Hardware/`, expose properties and the `Updated` event.
3. **Tray UI:** only in `App/Tray/`. No WinForms in `Hardware/` or `Power/`. Update controls from background events through `SynchronizationContext.Post`, and extend `SettingsForm` instead of adding a `PopupForm`.
4. **Power modes:** logic lives in `App/Power/PowerMode.cs`. The UI only calls `PowerMode.SetMode`.
5. **Settings / registry:** only in `App/Utils/`.
6. **Do not** add packages or frameworks unless the user asks.
7. **Do not** copy ASUS/G-Helper logic. Use it only as a reference for folder organization.
8. **Allowed:** running `dotnet build` / compiling to check code (the AI may build; the user can still rebuild when needed).
9. **Console/log:** no emoji or icons in `Console.WriteLine`.
10. **Scope of changes:** edit the right layer; do not refactor files unrelated to the task.
11. **Building while the app is running:** before `dotnet build` or a test run, check whether `BHelper.exe` is running. If it is, try to stop it (`Stop-Process -Name BHelper -Force`), then build. An instance running as Administrator usually cannot be stopped from a non-elevated shell ("Access is denied"). In that case do not elevate yourself; ask the user to close the app, then build again.
12. **Language:** write docs, code comments, commit messages and release notes in English. In chat, reply in the language the user writes in.

## Skills (`.claude/skills/`)

A set of skills is available (using-superpowers, brainstorming, writing-plans, systematic-debugging, verification-before-completion, karpathy-guidelines, etc.). Invoke the matching skill with the Skill tool **before** starting, without waiting for the user to name it.

- Large or multi-step new task: `brainstorming` → `writing-plans`.
- Bugs and odd behavior (especially UI lag, WMI, sensors): `systematic-debugging` before proposing a fix.
- Writing or editing code: apply `karpathy-guidelines` (minimal change, right layer, state assumptions).
- Before saying "done": `verification-before-completion`.
- If no skill fits the task, work normally; do not force one.

**Priority on conflict:** the short rules above win over skills. Specifically:

- The repo has **no test project**. The "build to verify" step of `verification-before-completion` is `dotnet build BHelper.sln` (rule 8). There are still no automated tests: reread the diff, check it against the layer rules, and do not report a "pass" without real evidence (a successful build only proves the code compiles, not that the app works).
- Do not add a test project or package (rule 6) just because the TDD skill recommends it; ask the user first.
- `using-git-worktrees` / `finishing-a-development-branch`: only when the user asks. Do not commit, push or open a PR on your own.
- When editing code: the UI thread must not call WMI, `schtasks` or `Computer.Open()` directly (this is what made the tray slow to open in the past).

## Releasing a new version

Only when the user asks (this includes commit, push and creating the release).

1. Bump `Version` in `BHelper.csproj`. `UpdateChecker` compares the latest release tag with the exe version, so the tag must be `v<Version>`.
2. Update `docs/UPGRADES.md`, and `README.md` if features or installation changed.
3. Commit, then run `installer\build-installer.cmd` (needs Inno Setup 6). Output in `bin\Installer\`: `BHelper-Setup.exe` and `BHelper.exe` (portable).
4. Create the release with **both** files, keeping their names. Then compare the SHA-256 on GitHub with the local files.

Easy things to break:

- The release does **not** bundle the .NET runtime, which keeps it to a few MB. Do not switch to self-contained (about 158 MB).
- Keep `IncludeNativeLibrariesForSelfExtract=true` when publishing. Without it the native DLLs end up outside the exe and the installer does not package them.
- Icons and images must be embedded in the exe, not read from files next to it (v1.2.0 once lost its icons this way).
- Do not change `AppId` in `installer/BHelper.iss`; Windows would treat it as a different app.
- The `BHelper` scheduled task (Run at startup) stores the exe path: the installer repoints an existing task, the uninstaller deletes it.
- When moving to a new major .NET version, update together: `TargetFramework`, `build.cmd`, `dev.cmd`, the runtime download link and check in `installer/BHelper.iss`, and the README.
- The tray menu must be opened with `TrayContextMenu.ShowAtCursor()`: it calls `SetForegroundWindow` first, otherwise clicking outside the menu does not close it.

## Entry point

- `Program.cs`: single instance (`Mutex`), `--debug` → `HardwareDebugger.DumpAll()`, otherwise → `TrayApp`.
- UAC admin: `app.manifest` (`requireAdministrator`), needed for Intel CPU temperature (MSR).

## Structure at a glance

```
Program.cs
App/
  Hardware/   # Sensor polling (LibreHardwareMonitor, WMI, PerformanceCounter)
  Power/      # Performance profiles
  Tray/       # NotifyIcon, menu, SettingsForm (dashboard)
  Utils/      # Settings JSON, AutoStart, AdminHelper, HardwareDebugger
Resources/
  gcc.ico
installer/    # Inno Setup, builds into bin/Installer/
```

## Existing modules (do not duplicate)

- `RamMonitor` and `FanMonitor` are already wired into `TrayApp` and `SettingsForm`. To add a metric, extend `HardwareSnapshot`; do not create a second monitor.

## Status at a glance

| Area | Status |
|------|--------|
| CPU/GPU monitor + tray | Working |
| SettingsForm (dashboard) | Working |
| PowerMode.SetMode | Bellator WMI |
| RamMonitor / FanMonitor | Wired into the tray app |
| AutoStart in the UI | Task Scheduler task `BHelper` |

[docs/archive/](docs/archive/) holds outdated planning notes (in Vietnamese). Do not follow them.

If you are not sure where a file belongs, see **Responsibility matrix** and **Checklist for adding a feature** in [docs/PROJECT_SPEC.md](docs/PROJECT_SPEC.md).
