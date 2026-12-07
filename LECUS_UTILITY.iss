#define MyAppName "LECUS UTILITY"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "LECUS"
#define MyAppExeName "LecusUtility.exe"

[Setup]
AppId={{A73D56A1-7B8E-4C0C-9A34-6A6B1D9E7F20}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\LECUS UTILITY
DefaultGroupName={#MyAppName}
UninstallDisplayIcon={app}\{#MyAppExeName}
SetupIconFile=..\Assets\lecus_icon.ico
OutputDir=..\dist-installer
OutputBaseFilename=LECUS_UTILITY_Setup
ArchitecturesInstallIn64BitMode=x64
ArchitecturesAllowed=x64
PrivilegesRequired=admin
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
DisableProgramGroupPage=yes

[Tasks]
Name: "desktopicon"; Description: "Создать ярлык на рабочем столе"; GroupDescription: "Дополнительные ярлыки:"; Flags: unchecked

[Files]
Source: "..\dist\LecusUtility.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\LECUS UTILITY"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"
Name: "{autodesktop}\LECUS UTILITY"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Запустить LECUS UTILITY"; Flags: postinstall nowait skipifsilent
