[Setup]
AppId=WolGateway
AppName=WOL Gateway
AppVersion=0.1.0-alpha
DefaultDirName={autopf}\WOL Gateway
DefaultGroupName=WOL Gateway
DisableDirPage=yes
UsePreviousAppDir=no
OutputBaseFilename=WOL-Gateway-Setup
OutputDir=..\out\installer
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
Compression=lzma2
SolidCompression=yes
UninstallDisplayIcon={app}\manager\WolGateway.Manager.exe
[Files]
Source: "..\out\service\*"; DestDir: "{app}\service"; Flags: recursesubdirs createallsubdirs ignoreversion
Source: "..\out\manager\*"; DestDir: "{app}\manager"; Flags: recursesubdirs createallsubdirs ignoreversion
Source: "Manage-Service.ps1"; DestDir: "{app}"; Flags: ignoreversion
[Icons]
Name: "{group}\WOL Gateway"; Filename: "{app}\manager\WolGateway.Manager.exe"
Name: "{group}\Uninstall WOL Gateway"; Filename: "{uninstallexe}"
[Code]
function RunManagement(Action: String): Boolean;
var ResultCode: Integer;
begin
  Result := Exec(ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe'),
    '-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "' + ExpandConstant('{app}\Manage-Service.ps1') + '" -Action ' + Action,
    ExpandConstant('{app}'), SW_HIDE, ewWaitUntilTerminated, ResultCode);
  Result := Result and (ResultCode = 0);
end;
function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if DirExists(ExpandConstant('{commonappdata}\WolGateway')) then
    Result := 'Existing WOL Gateway data found. Export and move the data directory before installing.';
end;
procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
    if not RunManagement('Install') then
      RaiseException('Service registration failed. Review installation and uninstall the partial installation before retrying.');
end;
function InitializeUninstall(): Boolean;
begin
  Result := RunManagement('Uninstall');
  if not Result then MsgBox('Could not remove the service. Uninstallation stopped.', mbError, MB_OK);
end;
