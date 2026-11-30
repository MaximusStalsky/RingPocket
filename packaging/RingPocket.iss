#ifndef AppVersion
  #define AppVersion "0.5.0"
#endif
#ifdef TestPackage
  #define AppKey "Orbit.DesktopGroups.SetupCheck"
  #define MenuKey "Software\OrbitSetupCheck\DesktopBackground\Shell\OrbitRadialMenu"
  #define Shortcut "{app}\qa-shortcuts\RingPocket"
  #define SetupName "RingPocket-SetupCheck"
  #define InstallDir "{tmp}\RingPocket-SetupCheck"
#else
  #define AppKey "Orbit.DesktopGroups"
  #define MenuKey "Software\Classes\DesktopBackground\Shell\OrbitRadialMenu"
  #define Shortcut "{userprograms}\RingPocket"
  #define SetupName "RingPocket-Setup-" + AppVersion + "-x64"
  #define InstallDir "{localappdata}\Programs\RingPocket"
#endif
[Setup]
AppId={#AppKey}
AppName=RingPocket
AppPublisher=MaximusStalsky
AppPublisherURL=https://github.com/MaximusStalsky/RingPocket
AppSupportURL=https://github.com/MaximusStalsky/RingPocket/issues
AppVersion={#AppVersion}
VersionInfoVersion={#AppVersion}.0
VersionInfoDescription=RingPocket Setup
DefaultDirName={#InstallDir}
DefaultGroupName=RingPocket
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.22000
DisableProgramGroupPage=yes
AllowNoIcons=yes
ChangesAssociations=yes
CloseApplications=yes
RestartApplications=no
OutputDir=..\dist
OutputBaseFilename={#SetupName}
SetupIconFile=..\build\RingPocket.ico
UninstallDisplayIcon={app}\RingPocket.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
[Languages]
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"
[CustomMessages]
russian.CreateGroup=Создать круговую группу
english.CreateGroup=Create a RingPocket group
[Files]
Source: "..\build\RingPocket.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\build\RingPocket.ico"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\README.md"; DestDir: "{app}"; Flags: ignoreversion
#ifndef TestPackage
[InstallDelete]
Type: files; Name: "{app}\Orbit.exe"; Check: IsLegacyInstall
Type: files; Name: "{app}\Orbit.ico"; Check: IsLegacyInstall
Type: files; Name: "{userprograms}\Orbit — круговое меню.lnk"; Check: IsLegacyInstall
#endif
[Icons]
Name: "{#Shortcut}"; Filename: "{app}\RingPocket.exe"
[Registry]
Root: HKCU; Subkey: "{#MenuKey}"; ValueType: string; ValueName: ""; ValueData: "{cm:CreateGroup}"; Flags: uninsdeletekey
Root: HKCU; Subkey: "{#MenuKey}"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\RingPocket.exe"",0"
Root: HKCU; Subkey: "{#MenuKey}"; ValueType: string; ValueName: "Owner"; ValueData: "Orbit.DesktopGroups"
Root: HKCU; Subkey: "{#MenuKey}\command"; ValueType: string; ValueName: ""; ValueData: """{app}\RingPocket.exe"" --new-group"
#ifndef TestPackage
[Run]
Filename: "{app}\RingPocket.exe"; Description: "{cm:LaunchProgram,RingPocket}"; Flags: postinstall nowait skipifsilent runasoriginaluser
#endif
[Code]
#ifndef TestPackage
var LegacyInstall: Boolean;

function IsLegacyInstall: Boolean;
begin
  Result := LegacyInstall;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  ResultCode: Integer;
  PreviousDir, PreviousName: String;
begin
  if CurStep <> ssInstall then Exit;
  LegacyInstall := RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\Orbit.DesktopGroups_is1',
    'InstallLocation', PreviousDir) and RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\Orbit.DesktopGroups_is1',
    'DisplayName', PreviousName) and (Pos('Orbit', PreviousName) = 1) and
    (CompareText(RemoveBackslashUnlessRoot(PreviousDir), RemoveBackslashUnlessRoot(ExpandConstant('{app}'))) = 0);
  if LegacyInstall and FileExists(ExpandConstant('{app}\Orbit.exe')) then
    Exec(ExpandConstant('{app}\Orbit.exe'), '--exit', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
end;
#endif
[UninstallRun]
#ifdef TestPackage
Filename: "{app}\RingPocket.exe"; Parameters: "--test-dir ""{app}\qa-profile"" --exit"; Flags: waituntilterminated skipifdoesntexist; RunOnceId: "StopRingPocket"
#else
Filename: "{app}\RingPocket.exe"; Parameters: "--exit"; Flags: waituntilterminated skipifdoesntexist; RunOnceId: "StopRingPocket"
#endif
