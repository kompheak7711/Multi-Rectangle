; Installer for Multi Rectangle on Windows. Built by GitHub Actions with Inno Setup:
;   iscc /DAppVersion=1.0.0 /DSourceExe=..\MultiRectangle\bin\Release\MultiRectangle.exe installer\MultiRectangle.iss
;
; Settings in %AppData%\Multi Rectangle are kept on uninstall, so a reinstall
; keeps your shortcuts.
;
; It installs for the current user only, so it never asks for an administrator
; password, and it can be removed from Settings > Apps.

#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif
#ifndef SourceExe
  #define SourceExe "..\MultiRectangle\bin\Release\MultiRectangle.exe"
#endif

[Setup]
AppId={{6F0C7E43-2B8E-4B7B-9C1E-5D0A7C2E9A41}
AppName=Multi Rectangle
AppVersion={#AppVersion}
AppVerName=Multi Rectangle {#AppVersion}
AppPublisher=kompheak7711
AppPublisherURL=https://github.com/kompheak7711/multi-rectangle
DefaultDirName={localappdata}\Programs\Multi Rectangle
DefaultGroupName=Multi Rectangle
DisableProgramGroupPage=yes
DisableDirPage=yes
PrivilegesRequired=lowest
OutputDir=output
OutputBaseFilename=MultiRectangle-Setup
SetupIconFile=..\MultiRectangle\MultiRectangle.ico
UninstallDisplayIcon={app}\MultiRectangle.exe
UninstallDisplayName=Multi Rectangle
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=no
MinVersion=10.0

[Tasks]
Name: "startup"; Description: "Start Multi Rectangle when I sign in to Windows"

[Files]
Source: "{#SourceExe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\Multi Rectangle"; Filename: "{app}\MultiRectangle.exe"

[Registry]
; The same value the app's "Start with Windows" menu item uses.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "Multi Rectangle"; ValueData: """{app}\MultiRectangle.exe"""; Tasks: startup

[Run]
Filename: "{app}\MultiRectangle.exe"; Description: "Start Multi Rectangle now"; Flags: nowait postinstall

[Code]
procedure StopRunningCopy();
var
  Code: Integer;
begin
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/f /im MultiRectangle.exe', '', SW_HIDE, ewWaitUntilTerminated, Code);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  StopRunningCopy();
  Result := '';
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
  begin
    StopRunningCopy();
    RegDeleteValue(HKEY_CURRENT_USER, 'Software\Microsoft\Windows\CurrentVersion\Run', 'Multi Rectangle');
  end;
end;
