; Worldbuilder.iss: recipe for the Windows installer, read by Inno Setup
; (a free, long-lived installer maker: https://jrsoftware.org/isinfo.php).
;
; The version and folders are passed in by make-windows.ps1:
;   /DAppVersion=0.0.1 /DPublishDir=<published app> /DOutputDir=<output>
;
; TWO INSTALLERS are made from this file. With /DWithoutMusic=1 as well, it
; makes the light one, used by the app to update itself: the same without the
; music, for people who have the music library of that number already.
;
; THE APP STARTS IT with /SILENT /NORESTART /update=yes and /map=<file>
; (AppUpdates.cs, subset 4.4): no questions, and the app is opened again.
;
; WHY "PrivilegesRequired=lowest": installs for the current user only, so
; friends need no administrator password.

#ifndef AppVersion
  #error Pass the version: /DAppVersion=0.0.1
#endif
#ifndef PublishDir
  #error Pass the published app folder: /DPublishDir=...
#endif
#ifndef OutputDir
  #error Pass the output folder: /DOutputDir=...
#endif

[Setup]
; AppId identifies the app across versions, so updates replace the old one.
; NEVER change it.
AppId={{3f82c4d8-b870-41bb-9c4b-7b3139b34b2d}
AppName=Worldbuilder
AppVersion={#AppVersion}
AppPublisher=Livletown and contributors
AppPublisherURL=https://github.com/Livletown/worldbuilder
; WHY a function and not simply {autopf}\Worldbuilder: up to version 0.0.1 the
; app was called "Fantasy Map" and was installed in a "Fantasy Map" folder.
; Inno Setup normally reuses the folder of the installed version, so every
; update went on installing there. GetInstallFolder (in [Code] below) keeps
; the folder a person chose, except that old "Fantasy Map" folder.
DefaultDirName={code:GetInstallFolder}
UsePreviousAppDir=no
DefaultGroupName=Worldbuilder
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir={#OutputDir}
; The app looks for these exact names (ReleaseList.cs, subset 4.4).
#ifdef WithoutMusic
OutputBaseFilename=Worldbuilder-{#AppVersion}-Windows-Update-Music{#WithoutMusic}
#else
OutputBaseFilename=Worldbuilder-{#AppVersion}-Windows-Setup
#endif
; The name the app holds while it runs (RunningMark.cs, subset 4.4): the
; installer and the uninstaller ask to close the app first.
AppMutex=WorldbuilderIsRunning
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; Relative paths are read from this script's folder.
LicenseFile=..\..\LICENSE
; The app icon (0.18.0) on the installer itself, and in "Installed apps".
SetupIconFile=..\icon\worldbuilder.ico
; Tells Windows to refresh the icons of files after [Registry] below.
ChangesAssociations=yes
UninstallDisplayIcon={app}\Worldbuilder.exe

[Files]
#ifdef WithoutMusic
Source: "{#PublishDir}\*"; Excludes: "\music\*.mp3"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
#else
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
#endif

; Double-clicking a .worldmap file opens it in the app (0.67.0).
; HKA = this user's part of the registry, since the app is installed for one
; user. "uninsdeletekey" and "uninsdeletevalue" remove it all with the app.
; OpenWithProgids only adds the app to the list of programs for this ending;
; the first line makes it the usual one, unless the user has chosen another.
[Registry]
Root: HKA; Subkey: "Software\Classes\.worldmap"; ValueType: string; ValueName: ""; ValueData: "Worldbuilder.Map"; Flags: uninsdeletevalue uninsdeletekeyifempty
Root: HKA; Subkey: "Software\Classes\.worldmap\OpenWithProgids"; ValueType: string; ValueName: "Worldbuilder.Map"; ValueData: ""; Flags: uninsdeletevalue uninsdeletekeyifempty
Root: HKA; Subkey: "Software\Classes\Worldbuilder.Map"; ValueType: string; ValueName: ""; ValueData: "Worldbuilder map"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\Worldbuilder.Map\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\Worldbuilder.exe,0"
Root: HKA; Subkey: "Software\Classes\Worldbuilder.Map\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\Worldbuilder.exe"" ""%1"""

; The app was called "Fantasy Map" up to version 0.0.1. Its old program and
; shortcuts are removed here (otherwise an old shortcut would keep starting
; the old version). The old "Fantasy Map" folder itself is removed by
; RemoveOldFantasyMapFolder in [Code] below.
[InstallDelete]
Type: files; Name: "{app}\FantasyMap.exe"
Type: files; Name: "{autoprograms}\Fantasy Map.lnk"
Type: files; Name: "{autodesktop}\Fantasy Map.lnk"

[Icons]
Name: "{autoprograms}\Worldbuilder"; Filename: "{app}\Worldbuilder.exe"
Name: "{autodesktop}\Worldbuilder"; Filename: "{app}\Worldbuilder.exe"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked

[Run]
Filename: "{app}\Worldbuilder.exe"; Description: "Start Worldbuilder"; Flags: nowait postinstall skipifsilent
; After an update asked for in the app: opens it again, with the same map.
Filename: "{app}\Worldbuilder.exe"; Parameters: "{code:GetMapToReopen}"; Flags: nowait; Check: IsUpdateFromApp

[Code]
{ WHAT: Pascal code run by the installer, to leave the old "Fantasy Map"
  install folder (versions up to 0.0.1, and every update installed over
  them) and move the app to a "Worldbuilder" folder.
  WHY: without it, updates kept installing in "Fantasy Map", and a person
  would end up with two copies if only the folder name changed.
  Inno Setup's Pascal reference: https://jrsoftware.org/ishelp/ (Pascal Scripting). }

const
  { Where Inno Setup records an installed version, under the AppId above.
    "Inno Setup: App Path" in that key is the folder of the installed version. }
  UninstallKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{3f82c4d8-b870-41bb-9c4b-7b3139b34b2d}_is1';
  OldFolderName = 'Fantasy Map';

var
  { Folder of the version installed before this one ('' if none). Read once
    at the start, because installing overwrites the registry entry. }
  PreviousFolder: String;

{ Returns the folder of the installed version, or '' when there is none. }
function FindPreviousFolder(): String;
begin
  Result := '';
  if not RegQueryStringValue(HKCU, UninstallKey, 'Inno Setup: App Path', Result) then
    RegQueryStringValue(HKLM, UninstallKey, 'Inno Setup: App Path', Result);
end;

{ True when Folder is the old default folder, named "Fantasy Map". }
function IsOldFantasyMapFolder(Folder: String): Boolean;
begin
  Result := (Folder <> '') and
    (CompareText(ExtractFileName(RemoveBackslashUnlessRoot(Folder)), OldFolderName) = 0);
end;

{ True when the app itself started this installer. }
function IsUpdateFromApp(): Boolean;
begin
  Result := ExpandConstant('{param:update|no}') = 'yes';
end;

{ The map to open after the update, between quotes because of spaces in
  names, or '' when no saved map was open. }
function GetMapToReopen(Param: String): String;
begin
  Result := ExpandConstant('{param:map|}');
  if Result <> '' then
    Result := '"' + Result + '"';
end;

{ The app starts this installer just before closing: gives it 30 seconds to
  end. If it is still open then, Inno Setup asks to close it (AppMutex). }
procedure WaitForAppToClose();
var
  Waited: Integer;
begin
  Waited := 0;
  while CheckForMutexes('WorldbuilderIsRunning') and (Waited < 30000) do
  begin
    Sleep(200);
    Waited := Waited + 200;
  end;
end;

#ifdef WithoutMusic
{ True when the installed app has the music library this installer relies on. }
function HasSameMusic(): Boolean;
var
  Number: AnsiString;
begin
  Result := (PreviousFolder <> '') and
    LoadStringFromFile(AddBackslash(PreviousFolder) + 'music\library-number.txt', Number) and
    (Trim(String(Number)) = '{#WithoutMusic}');
end;
#endif

{ Runs first, before any page is shown. }
function InitializeSetup(): Boolean;
begin
  PreviousFolder := FindPreviousFolder();
  Result := True;
#ifdef WithoutMusic
  if not HasSameMusic() then
  begin
    SuppressibleMsgBox('This file only updates a copy of Worldbuilder that has the same music. ' +
      'Please download the file whose name ends in "Setup.exe" instead.', mbError, MB_OK, IDOK);
    Result := False;
    exit;
  end;
#endif
  if IsUpdateFromApp() then
    WaitForAppToClose();
end;

{ Used by DefaultDirName: the install folder. A first install and an update
  of the old "Fantasy Map" folder go to "Worldbuilder" in the usual programs
  folder; any other folder a person chose before is kept. }
function GetInstallFolder(Param: String): String;
begin
  if (PreviousFolder = '') or IsOldFantasyMapFolder(PreviousFolder) then
    Result := ExpandConstant('{autopf}\Worldbuilder')
  else
    Result := PreviousFolder;
end;

{ True when Folder holds a saved map at its top level, which must never be
  deleted (a person might have saved one there by mistake). }
function HoldsMaps(Folder: String): Boolean;
var
  Found: TFindRec;
begin
  Result := FindFirst(AddBackslash(Folder) + '*.map.json*', Found);
  if not Result then
    Result := FindFirst(AddBackslash(Folder) + '*.worldmap', Found);
  if Result then
    FindClose(Found);
end;

{ Deletes the old "Fantasy Map" folder once the new copy is installed, so
  there are not two copies. It is left alone when it holds saved maps, or
  when it is the folder just installed to. }
procedure RemoveOldFantasyMapFolder();
begin
  if not IsOldFantasyMapFolder(PreviousFolder) then
    exit;
  if CompareText(RemoveBackslashUnlessRoot(PreviousFolder),
                 RemoveBackslashUnlessRoot(ExpandConstant('{app}'))) = 0 then
    exit;
  if not DirExists(PreviousFolder) then
    exit;
  if HoldsMaps(PreviousFolder) then
  begin
    Log('Old folder kept, it holds saved maps: ' + PreviousFolder);
    exit;
  end;
  { DelTree(folder, is a folder, delete files, delete subfolders) }
  if DelTree(PreviousFolder, True, True, True) then
    Log('Old folder removed: ' + PreviousFolder)
  else
    Log('Old folder could not be fully removed: ' + PreviousFolder);
end;

{ Inno Setup calls this at each stage; ssPostInstall = files are installed. }
procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
    RemoveOldFantasyMapFolder();
end;
