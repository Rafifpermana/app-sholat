; Pembuat installer. Buka dengan Inno Setup, lalu tekan Ctrl+F9.
#define Program "..\bin\Release\net48\PengingatSholat.exe"

[Setup]
AppId=PengingatSholat
AppName=Prayer Reminder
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
UninstallDisplayName=Prayer Reminder
OutputDir=Output
OutputBaseFilename=PrayerReminder-Setup
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"

[Messages]
SetupAppRunningError=%1 is running.%n%nRight-click its icon near the clock, choose Exit, then click OK.
UninstallAppRunningError=%1 is running.%n%nRight-click its icon near the clock, choose Exit, then click OK.
SelectTasksLabel2=You can change this later in the app's Settings window. Click Next to install.

[Tasks]
Name: "otomatis"; Description: "Start with Windows"; Flags: checkedonce

; Sisa versi lama: folder suara sebelum namanya menjadi Sounds, dan pintasan sebelum aplikasinya bernama Prayer Reminder
[InstallDelete]
Type: filesandordirs; Name: "{app}\Suara"
Type: files; Name: "{autoprograms}\Pengingat Sholat.lnk"

[Files]
Source: "..\bin\Release\net48\*"; DestDir: "{app}"; Excludes: "*.pdb,*.xml"; Flags: ignoreversion
Source: "..\assets\sounds\*.mp3"; DestDir: "{app}\Sounds"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\Prayer Reminder"; Filename: "{app}\PengingatSholat.exe"

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "PengingatSholat"; ValueData: """{app}\PengingatSholat.exe"""; Tasks: otomatis
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "PengingatSholat"; Flags: uninsdeletevalue

[Run]
Filename: "{app}\PengingatSholat.exe"; Description: "Open Prayer Reminder now"; Flags: nowait postinstall skipifsilent