; Installateur par utilisateur : aucun droit d'administrateur requis.
[Setup]
AppId={{6F0C7A52-3B1E-4C0E-9B7D-2A8E5D1F4C93}
AppName=YouTube Music Grabber
AppVersion=1.3
DefaultDirName={autopf}\YouTube Music Grabber
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=dist
OutputBaseFilename=YouTubeMusicGrabber-Windows
Compression=lzma2
SolidCompression=yes
SetupIconFile=app\icon.ico
UninstallDisplayIcon={app}\YouTubeMusicGrabber.exe

[Languages]
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"

[Files]
Source: "publish\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion
Source: "vendor\tools\*"; DestDir: "{app}\tools"; Flags: recursesubdirs ignoreversion
Source: "..\THIRD-PARTY-LICENSES.md"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\YouTube Music Grabber"; Filename: "{app}\YouTubeMusicGrabber.exe"
Name: "{autodesktop}\YouTube Music Grabber"; Filename: "{app}\YouTubeMusicGrabber.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\YouTubeMusicGrabber.exe"; Description: "{cm:LaunchProgram,YouTube Music Grabber}"; Flags: nowait postinstall skipifsilent
