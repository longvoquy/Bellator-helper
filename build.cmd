@echo off
cd /d "%~dp0"

rem BHelper runs as administrator, so closing and reopening it needs an elevated window.
fltmc >nul 2>&1
if errorlevel 1 (
    powershell -NoProfile -Command "Start-Process -FilePath '%~f0' -Verb RunAs"
    exit /b
)

taskkill /im BHelper.exe /f >nul 2>&1
timeout /t 2 /nobreak >nul

dotnet build BHelper.sln --disable-build-servers
if errorlevel 1 (
    echo.
    echo Build failed.
    pause
    exit /b 1
)

start "" "%~dp0bin\Debug\net10.0-windows\BHelper.exe"
