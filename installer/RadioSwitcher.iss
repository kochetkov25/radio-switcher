#define AppVersion "1.0.0"

[Setup]
AppId={{D1B2DB04-0431-47FA-8014-A53A970B0599}
AppName=RadioSwitcher
AppVersion={#AppVersion}
AppVerName=RadioSwitcher {#AppVersion}
DefaultDirName={localappdata}\Programs\RadioSwitcher
DisableProgramGroupPage=yes
OutputDir=..\dist
OutputBaseFilename=RadioSwitcherSetup
SetupIconFile=..\Assets\RadioSwitcher.ico
UninstallDisplayIcon={app}\RadioSwitcher.exe
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
CloseApplicationsFilter=RadioSwitcher.exe
RestartApplications=no
AppMutex=RadioSwitcher.SingleInstance
UsePreviousAppDir=yes
UsePreviousTasks=yes
VersionInfoVersion=1.0.0.0
VersionInfoDescription=RadioSwitcher Setup
VersionInfoProductName=RadioSwitcher

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[CustomMessages]
english.TasksGroup=Additional options:
russian.TasksGroup=Дополнительные параметры:
english.AutorunTask=Start RadioSwitcher automatically when Windows starts
russian.AutorunTask=Запускать RadioSwitcher при входе в Windows
english.LaunchApplication=Launch RadioSwitcher
russian.LaunchApplication=Запустить RadioSwitcher

[Tasks]
Name: "autorun"; Description: "{cm:AutorunTask}"; GroupDescription: "{cm:TasksGroup}"; Flags: checkedonce

[Files]
Source: "..\publish\RadioSwitcher.exe"; DestDir: "{app}"; Flags: ignoreversion

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "RadioSwitcher"; ValueData: """{app}\RadioSwitcher.exe"""; Tasks: autorun; Flags: uninsdeletevalue
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "RadioSwitcher"; Tasks: not autorun; Flags: deletevalue uninsdeletevalue

[Run]
Filename: "{app}\RadioSwitcher.exe"; Description: "{cm:LaunchApplication}"; Flags: nowait runasoriginaluser
