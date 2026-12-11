; Instalator Glass Browser Ultimate (Inno Setup 6)
#define MyAppName "Glass Browser Ultimate"
#ifndef MyAppVersion
  #define MyAppVersion "2.7.0"
#endif
#define MyAppExe "GlassBrowserUltimate.exe"

[Setup]
AppId={{B3F1C5E2-6A44-4E0B-9C57-5F1D2A8E7C10}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher=Hubert3231
AppPublisherURL=https://github.com/Hubert3231/Glass-browser-ultimate
AppSupportURL=https://github.com/Hubert3231/Glass-browser-ultimate/issues
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=..\dist
OutputBaseFilename=GlassBrowserUltimate-Setup-{#MyAppVersion}
SetupIconFile=..\src\GlassBrowserUltimate\app.ico
UninstallDisplayIcon={app}\{#MyAppExe}
Compression=lzma2
SolidCompression=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
WizardStyle=modern
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "polish"; MessagesFile: "compiler:Languages\Polish.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "..\dist\{#MyAppExe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExe}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall
