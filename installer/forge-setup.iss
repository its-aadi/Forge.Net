; Inno Setup script for Forge.NET WPF app (build artifacts/app first)

[Setup]
AppName=Forge.NET
AppVersion=1.0.0
DefaultDirName={autopf}\Forge.NET
DefaultGroupName=Forge.NET
OutputBaseFilename=Forge.Net.App-Setup
Compression=lzma
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Files]
Source: "..\artifacts\app\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Forge.NET"; Filename: "{app}\Forge.Net.App.exe"
Name: "{commondesktop}\Forge.NET"; Filename: "{app}\Forge.Net.App.exe"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional icons:"

[Run]
Filename: "{app}\Forge.Net.App.exe"; Description: "Launch Forge.NET"; Flags: nowait postinstall skipifsilent
