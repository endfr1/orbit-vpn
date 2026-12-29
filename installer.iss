#define Version "0.3.0"
[Setup]
SetupIconFile=Orbit.ico
AppId={{3EAE636C-5B95-47B1-94AC-C656B0625184}
AppName=Orbit VPN
AppVersion={#Version}
AppPublisher=endfr1
AppPublisherURL=https://github.com/endfr1/orbit-vpn
AppSupportURL=https://github.com/endfr1/orbit-vpn/issues
DefaultDirName={localappdata}\Programs\OrbitVPN
DefaultGroupName=Orbit VPN
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
UninstallDisplayIcon={app}\OrbitVPN.exe
OutputDir=dist
OutputBaseFilename=OrbitVPN-{#Version}-Windows-x64-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
VersionInfoVersion={#Version}.0
CloseApplications=no
RestartApplications=no
SetupLogging=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "dist\VPN-en.html"; DestDir: "{app}"; Flags: ignoreversion
Source: "dist\Orbit.ico"; DestDir: "{app}"; Flags: ignoreversion
Source: "dist\OrbitVPN.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "dist\OrbitWireGuard.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "dist\VPN.html"; DestDir: "{app}"; Flags: ignoreversion
Source: "README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "preview.png"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\Orbit VPN"; Filename: "{app}\OrbitVPN.exe"; WorkingDir: "{app}"
Name: "{userdesktop}\Orbit VPN"; Filename: "{app}\OrbitVPN.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\OrbitVPN.exe"; Description: "{cm:LaunchProgram,Orbit VPN}"; Flags: nowait postinstall skipifsilent
