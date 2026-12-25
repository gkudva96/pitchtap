; Per-user installer (no admin prompt). WinSparkle downloads and runs it to update.
#ifndef Version
  #error Pass /DVersion=x.y.z
#endif

[Setup]
AppId={{6C0B4E0E-3B7E-4C1D-9A52-7D0F4A1E2B91}
AppName=PitchTap
AppVersion={#Version}
AppVerName=PitchTap {#Version}
AppPublisher=gkudva96
AppPublisherURL=https://github.com/gkudva96/pitchtap
VersionInfoVersion={#Version}
PrivilegesRequired=lowest
DefaultDirName={autopf}\PitchTap
DisableDirPage=yes
DisableProgramGroupPage=yes
MinVersion=10.0.19041
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
CloseApplications=no
LicenseFile=LICENSE.txt
SetupIconFile=app.ico
UninstallDisplayIcon={app}\PitchTap.exe
OutputDir=.
OutputBaseFilename=PitchTap-Setup
SolidCompression=yes
WizardStyle=modern

[Files]
Source: "PitchTap.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "ptstretch.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "WinSparkle.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "LICENSE.txt"; DestDir: "{app}"
Source: "THIRD-PARTY.txt"; DestDir: "{app}"

[Dirs]
; Remove the folder on uninstall even if it was there before (e.g. left empty by an antivirus).
Name: "{app}"; Flags: uninsalwaysuninstall

[Icons]
Name: "{autoprograms}\PitchTap"; Filename: "{app}\PitchTap.exe"

[Registry]
; The app adds this itself for "Launch at login"; remove it on uninstall.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "PitchTap"; Flags: dontcreatekey uninsdeletevalue
; Settings: the app's own, then WinSparkle's (Software\<company>\<app>).
Root: HKCU; Subkey: "Software\PitchTap"; ValueType: none; Flags: dontcreatekey uninsdeletekey
Root: HKCU; Subkey: "Software\gkudva96\PitchTap"; ValueType: none; Flags: dontcreatekey uninsdeletekey
Root: HKCU; Subkey: "Software\gkudva96"; ValueType: none; Flags: dontcreatekey uninsdeletekeyifempty

[Run]
; Also runs after a silent update, so PitchTap comes back by itself.
Filename: "{app}\PitchTap.exe"; Description: "Open PitchTap"; Flags: nowait postinstall

[UninstallRun]
Filename: "{app}\PitchTap.exe"; Parameters: "--quit"; RunOnceId: "quit"
Filename: "{app}\PitchTap.exe"; Parameters: "--restore"; RunOnceId: "restore"

[Code]
function PrepareToInstall(var NeedsRestart: Boolean): String;
var Code: Integer;
begin
  Result := '';
  // The copy being installed asks the running one to quit (restoring app volumes) before files are replaced.
  ExtractTemporaryFile('PitchTap.exe');
  Exec(ExpandConstant('{tmp}\PitchTap.exe'), '--quit', '', SW_HIDE, ewWaitUntilTerminated, Code);
end;
