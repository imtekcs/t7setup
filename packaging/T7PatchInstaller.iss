#define AppName "T7 Patch Installer"
#define AppVersion "1.2.0"
#define AppPublisher "T7 Patch Installer"
#define AppExeName "T7PatchInstaller.Gui.exe"

[Setup]
AppId={{B1A2E8B8-5B79-4F48-9F4A-8E0C1C1D3D7A}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={autopf}\T7 Patch Installer
DefaultGroupName={#AppName}
OutputDir=..\artifacts
OutputBaseFilename=T7PatchInstaller-Setup-{#AppVersion}
Compression=lzma
SolidCompression=yes
ArchitecturesInstallIn64BitMode=x64
PrivilegesRequired=lowest
WizardStyle=modern

[Files]
Source: "..\publish\gui-win-x64\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"

[Run]
Filename: "{app}\{#AppExeName}"; Description: "Launch {#AppName}"; Flags: nowait postinstall skipifsilent
