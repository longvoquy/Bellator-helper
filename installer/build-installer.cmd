@echo off
rem Builds the two release files into bin\Installer: BHelper-Setup.exe and the portable BHelper.exe.
setlocal
cd /d "%~dp0.."

set "ISCC=%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe"
if not exist "%ISCC%" set "ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if not exist "%ISCC%" (
    echo Inno Setup 6 not found. Install it with: winget install JRSoftware.InnoSetup
    goto :failed
)

dotnet publish BHelper.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true --disable-build-servers -o bin\Installer\publish
if errorlevel 1 goto :failed

"%ISCC%" /Qp "/DSourceExe=%CD%\bin\Installer\publish\BHelper.exe" installer\BHelper.iss
if errorlevel 1 goto :failed

copy /y bin\Installer\publish\BHelper.exe bin\Installer\BHelper.exe >nul
if errorlevel 1 goto :failed

echo.
echo Done: %CD%\bin\Installer
exit /b 0

:failed
echo.
echo BUILD FAILED
pause
exit /b 1
