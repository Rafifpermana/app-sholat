; Pembuat installer. Buka dengan Inno Setup, lalu tekan Ctrl+F9.
#define Program "..\bin\Release\net48\PengingatSholat.exe"

[Setup]
AppId=PengingatSholat
AppName=Pengingat Sholat
AppVersion={#GetVersionNumbersString(Program)}
AppMutex=PengingatSholat
DefaultDirName={autopf}\PengingatSholat
DisableDirPage=yes
DisableProgramGroupPage=yes
DisableReadyPage=yes
PrivilegesRequired=lowest
MinVersion=10.0.18362
SetupIconFile=..\assets\app.ico
UninstallDisplayIcon={app}\PengingatSholat.exe
UninstallDisplayName=Pengingat Sholat
OutputDir=Output
OutputBaseFilename=PengingatSholat-Setup
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "id"; MessagesFile: "compiler:Default.isl,Indonesian.isl"

[Tasks]
Name: "otomatis"; Description: "Jalan saat Windows menyala"; Flags: checkedonce

; Folder suara dari versi yang dipasang sebelum namanya menjadi Sounds
[InstallDelete]
Type: filesandordirs; Name: "{app}\Suara"

[Files]
Source: "..\bin\Release\net48\*"; DestDir: "{app}"; Excludes: "*.pdb,*.xml"; Flags: ignoreversion
Source: "..\assets\sounds\*.mp3"; DestDir: "{app}\Sounds"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\Pengingat Sholat"; Filename: "{app}\PengingatSholat.exe"

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "PengingatSholat"; ValueData: """{app}\PengingatSholat.exe"""; Tasks: otomatis
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "PengingatSholat"; Flags: uninsdeletevalue

[Run]
Filename: "{app}\PengingatSholat.exe"; Description: "Jalankan Pengingat Sholat sekarang"; Flags: nowait postinstall skipifsilent