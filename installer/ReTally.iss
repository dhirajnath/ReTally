; Re Tally installer definition.
; Build with:  .\build-installer.ps1 -Version 0.1.0-alpha
; The published, self-contained application must exist in
; dist\ReTally-<version>-win-x64 before this script is compiled.

#ifndef AppVersion
  #define AppVersion "0.1.0-alpha"
#endif

#define AppName "Re Tally"
#define AppExeName "ReTally.exe"
#define AppPublisher "Re Tally contributors"
#define AppUrl "https://github.com/dhirajnath/ReTally"

[Setup]
AppId={{6F1B9C42-3A57-4E8D-9C21-4B7E5D0A8F13}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppUrl}
AppSupportURL={#AppUrl}/issues
AppUpdatesURL={#AppUrl}/releases
DefaultDirName={localappdata}\Programs\ReTally
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
DisableDirPage=auto
LicenseFile=..\LICENSE
OutputDir=..\dist
OutputBaseFilename=ReTally-{#AppVersion}-win-x64-setup
SetupIconFile=ReTally.ico
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayName={#AppName} {#AppVersion}
UninstallDisplayIcon={app}\{#AppExeName}
VersionInfoDescription={#AppName} {#AppVersion} installer
VersionInfoProductName={#AppName}
CloseApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\dist\ReTally-{#AppVersion}-win-x64\{#AppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(AppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Installed application files are removed by the uninstaller; user data in
; %LOCALAPPDATA%\ReTally is deliberately kept so books survive an uninstall.
Type: dirifempty; Name: "{app}"
