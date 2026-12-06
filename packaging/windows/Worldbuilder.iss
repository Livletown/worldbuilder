; Worldbuilder.iss: recipe for the Windows installer, read by Inno Setup
; (a free, long-lived installer maker: https://jrsoftware.org/isinfo.php).
;
; The version and folders are passed in by make-windows.ps1:
;   /DAppVersion=0.0.1 /DPublishDir=<published app> /DOutputDir=<output>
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
AppPublisher=Alban and contributors
AppPublisherURL=https://github.com/Livletown/worldbuilder
DefaultDirName={autopf}\Worldbuilder
DefaultGroupName=Worldbuilder
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir={#OutputDir}
OutputBaseFilename=Worldbuilder-{#AppVersion}-Windows-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; Relative paths are read from this script's folder.
LicenseFile=..\..\LICENSE
; The app icon (0.18.0) on the installer itself, and in "Installed apps".
SetupIconFile=..\icon\worldbuilder.ico
UninstallDisplayIcon={app}\Worldbuilder.exe

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

; The app was called "Fantasy Map" up to version 0.0.1. An update installs
; into the same folder, so the old program and its shortcuts are removed here
; (otherwise the old shortcut would keep starting the old version).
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
