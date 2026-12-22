#define AppName "EZ-Controller"
#define AppFile AppName + ".exe"
#define FirewallRule "ez-controller"
#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif

[Setup]
AppId={{6F1E4B2A-9C3D-4E8F-A7B1-2D5C9E0F4A63}
AppName={#AppName}
AppVersion={#AppVersion}
VersionInfoVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Peeksxx
AppPublisherURL=https://github.com/Peeksxx/ez-controller
DefaultDirName={autopf}\ez-controller
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.22000
OutputDir=..\out
OutputBaseFilename={#AppName}-Setup-{#AppVersion}
SetupIconFile=..\build\icon.ico
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\{#AppFile}
UninstallDisplayName={#AppName}
CloseApplications=no
UsedUserAreasWarning=no

[Files]
Source: "..\out\{#AppFile}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppFile}"

[Run]
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=""{#FirewallRule}"""; Flags: runhidden
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall add rule name=""{#FirewallRule}"" dir=in action=allow program=""{app}\{#AppFile}"" protocol=TCP localport=39473 remoteip=localsubnet profile=private"; Flags: runhidden
Filename: "{app}\{#AppFile}"; Description: "Open {#AppName}"; Flags: postinstall nowait skipifsilent runasoriginaluser

[UninstallRun]
Filename: "{sys}\netsh.exe"; Parameters: "advfirewall firewall delete rule name=""{#FirewallRule}"""; Flags: runhidden; RunOnceId: "RemoveFirewallRule"

[Code]
function RunTaskKill(Options: String): Boolean;
var
  Code: Integer;
begin
  Result := Exec(ExpandConstant('{sys}\taskkill.exe'), Options + '/im {#AppFile}', '', SW_HIDE,
    ewWaitUntilTerminated, Code) and (Code = 0);
end;

procedure StopApp;
begin
  if RunTaskKill('') then
    Sleep(3000);
  RunTaskKill('/f ');
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  StopApp;
  Result := '';
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Data: String;
begin
  if CurUninstallStep = usUninstall then
    StopApp;
  if CurUninstallStep <> usPostUninstall then
    exit;
  RegDeleteValue(HKEY_CURRENT_USER, 'Software\Microsoft\Windows\CurrentVersion\Run', 'ez-controller');
  Data := ExpandConstant('{localappdata}\ez-controller');
  if DirExists(Data) and not UninstallSilent and
    (MsgBox('Also delete the {#AppName} pairings and keys of ' + ExpandConstant('{username}') + '?' + #13#10 + 'Choose No if you plan to reinstall.',
      mbConfirmation, MB_YESNO) = IDYES) then
    DelTree(Data, True, True, True);
end;
