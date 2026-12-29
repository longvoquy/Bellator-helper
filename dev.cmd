@echo off
rem Dev loop: stop the running BHelper, build Debug, run it, then reopen the installed app when it exits.
setlocal
cd /d "%~dp0"

rem BHelper runs as Administrator, so stopping and starting it needs elevation too.
fltmc >nul 2>&1
if errorlevel 1 (
    powershell -NoProfile -Command "Start-Process -FilePath '%~f0' -Verb RunAs"
    exit /b
)

taskkill /f /im BHelper.exe >nul 2>&1

dotnet build BHelper.sln -c Debug
if errorlevel 1 (
    echo.
    echo Build failed. Fix the errors above and run dev.cmd again.
    pause
) else (
    echo.
    echo Dev build is running. Choose Exit in its tray menu to go back to the installed app.
    rem An earlier dev.cmd window may have just reopened the installed app: stop it again.
    taskkill /f /im BHelper.exe >nul 2>&1
    start "" /wait "%~dp0bin\Debug\net10.0-windows\BHelper.exe"
)

if exist "%ProgramFiles%\BHelper\BHelper.exe" start "" "%ProgramFiles%\BHelper\BHelper.exe"
