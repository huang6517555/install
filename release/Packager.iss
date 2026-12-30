#define AppName "多语言项目打包与服务托管工具"
#define AppVersion "1.0.0"
#define AppPublisher "huang6517555"
#define AppExeName "Packager.UI.exe"
#define PortableDir "..\\dist\\portable"

[Setup]
AppId={{7C9A74B3-5E3C-4E5F-9A61-2B8E2D4B3B91}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={autopf}\Packager
DefaultGroupName={#AppName}
OutputDir=..\dist
OutputBaseFilename=Packager-setup
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
ArchitecturesInstallIn64BitMode=x64
PrivilegesRequired=lowest
Uninstallable=yes

[Files]
Source: "{#PortableDir}\Packager.UI.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PortableDir}\Packager.Agent.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PortableDir}\launcher.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PortableDir}\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PortableDir}\data\parameters.json"; DestDir: "{app}\data"; Flags: ignoreversion

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "创建桌面快捷方式"; GroupDescription: "附加快捷方式："; Flags: unchecked

[Run]
Filename: "{app}\{#AppExeName}"; Description: "启动{#AppName}"; Flags: nowait postinstall skipifsilent
