; Inno Setup 6 script. Build it with installer\build-installer.cmd.

#ifndef SourceExe
  #error Pass /DSourceExe=<path to the published BHelper.exe>
#endif

#define AppName "Bellator Helper"
#define AppVersion RemoveFileExt(GetVersionNumbersString(SourceExe))

[Setup]
AppId={{7B0C2E4A-5D1F-4C8B-9A63-2F1E8D4B6A91}
AppName={#AppName}
AppVersion={#AppVersion}
VersionInfoVersion={#AppVersion}
AppPublisher=longvoquy
AppPublisherURL=https://github.com/longvoquy/Bellator-helper
; Program Files only: the startup task runs the exe elevated, so it must not sit in a user-writable folder.
DefaultDirName={autopf}\BHelper
DisableDirPage=yes
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=..\bin\Installer
OutputBaseFilename=BHelper-Setup
SetupIconFile=..\Resources\gcc.ico
UninstallDisplayIcon={app}\BHelper.exe
WizardStyle=modern

[Files]
Source: "{#SourceExe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\BHelper.exe"

[Run]
; runascurrentuser: the app requires Administrator, the default non-elevated launch would fail.
Filename: "{app}\BHelper.exe"; Description: "Start {#AppName}"; Flags: nowait postinstall skipifsilent runascurrentuser

[UninstallRun]
Filename: "{sys}\taskkill.exe"; Parameters: "/f /im BHelper.exe"; Flags: runhidden; RunOnceId: "StopApp"
Filename: "{sys}\schtasks.exe"; Parameters: "/delete /tn BHelper /f"; Flags: runhidden; RunOnceId: "RemoveStartupTask"

[Code]
const
  RuntimeUrl = 'https://aka.ms/dotnet/10.0/windowsdesktop-runtime-win-x64.exe';
  RuntimeFile = 'windowsdesktop-runtime-10-win-x64.exe';

var
  DownloadPage: TDownloadWizardPage;
  RuntimePage: TOutputMarqueeProgressWizardPage;

function HasDesktopRuntime: Boolean;
var
  FindRec: TFindRec;
begin
  Result := FindFirst(ExpandConstant('{commonpf64}\dotnet\shared\Microsoft.WindowsDesktop.App\10.0.*'), FindRec);
  if Result then
    FindClose(FindRec);
end;

procedure InitializeWizard;
begin
  DownloadPage := CreateDownloadPage('Downloading .NET 10 Desktop Runtime',
    '{#AppName} needs it to run (about 60 MB).', nil);
  DownloadPage.ShowBaseNameInsteadOfUrl := True;
  RuntimePage := CreateOutputMarqueeProgressPage('Installing .NET 10 Desktop Runtime',
    'This can take a minute.');
end;

function InstallDesktopRuntime: String;
var
  ResultCode: Integer;
begin
  Result := '';
  DownloadPage.Clear;
  DownloadPage.Add(RuntimeUrl, RuntimeFile, '');
  DownloadPage.Show;
  try
    try
      DownloadPage.Download;
    except
      Result := 'Could not download the .NET 10 Desktop Runtime: ' + GetExceptionMessage;
    end;
  finally
    DownloadPage.Hide;
  end;
  if Result <> '' then
    exit;

  // A separate page: installing takes much longer than downloading and has no progress to report.
  RuntimePage.Show;
  try
    RuntimePage.Animate;
    if not Exec(ExpandConstant('{tmp}\') + RuntimeFile, '/install /quiet /norestart', '', SW_SHOW, ewWaitUntilTerminated, ResultCode) then
      Result := 'Could not start the .NET Desktop Runtime installer.'
    // 3010 and 1641 mean installed, restart recommended.
    else if (ResultCode <> 0) and (ResultCode <> 3010) and (ResultCode <> 1641) then
      Result := 'The .NET Desktop Runtime installer failed with code ' + IntToStr(ResultCode) + '.';
  finally
    RuntimePage.Hide;
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  ResultCode: Integer;
begin
  Result := '';
  // A running copy (installed or portable) locks the file and holds the single-instance mutex.
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/f /im BHelper.exe', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);

  if not HasDesktopRuntime then
    Result := InstallDesktopRuntime;
end;

// "Run at startup" stores the exe path. Point an existing task (from a portable copy) at the installed exe.
procedure CurStepChanged(CurStep: TSetupStep);
var
  ResultCode: Integer;
  Command: String;
begin
  if CurStep <> ssPostInstall then
    exit;

  Command :=
    'if (Get-ScheduledTask -TaskName BHelper -ErrorAction SilentlyContinue) { ' +
    'Set-ScheduledTask -TaskName BHelper -Action (New-ScheduledTaskAction' +
    ' -Execute ''' + ExpandConstant('{app}\BHelper.exe') + '''' +
    ' -WorkingDirectory ''' + ExpandConstant('{app}') + ''') }';
  Exec(ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe'),
    '-NoProfile -Command "' + Command + '"', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
end;
