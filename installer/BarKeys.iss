; BarKeys のインストーラ
; build.ps1 からの呼び出し専用

#ifndef AppVersion
  #error AppVersion の指定なし
#endif
#ifndef SourceDir
  #error SourceDir の指定なし
#endif
#ifndef OutputDir
  #error OutputDir の指定なし
#endif

#define AppName "BarKeys"
#define AppExe "BarKeys.exe"
#define AppIcon "Assets\BarKeys.ico"
#define AppGuid "{7E0B5C0A-3C1D-4B52-9C5E-6B1C2F7D8A41}"
#define RunKey "Software\Microsoft\Windows\CurrentVersion\Run"

[Setup]
AppId={{#AppGuid}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
VersionInfoVersion={#AppVersion}
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
; 同意が必要なものだけの抜粋。全文はアプリ内と LICENSE.txt に収録
LicenseFile=License.txt
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
SetupIconFile=..\src\BarKeys\Assets\BarKeys.ico
UninstallDisplayIcon={app}\{#AppExe}
OutputDir={#OutputDir}
OutputBaseFilename={#AppName}-Setup-{#AppVersion}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; 上書き後のアイコンの表示の更新
ChangesAssociations=yes

[Languages]
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"

[Tasks]
Name: "autostart"; Description: "Windows の起動時に自動で起動する"; Check: not IsUpgrade
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[InstallDelete]
; 旧版のファイル
Type: files; Name: "{app}\*.dll"; Check: IsUpgrade
Type: files; Name: "{app}\*.json"; Check: IsUpgrade
Type: files; Name: "{app}\createdump.exe"; Check: IsUpgrade
Type: filesandordirs; Name: "{app}\ja"; Check: IsUpgrade

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"; IconFilename: "{app}\{#AppIcon}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; IconFilename: "{app}\{#AppIcon}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "{#RunKey}"; ValueType: string; ValueName: "{#AppName}"; ValueData: """{app}\{#AppExe}"" --tray"; Tasks: autostart

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; 設定、バックアップ、操作記録
Type: filesandordirs; Name: "{userappdata}\{#AppName}"

[Code]
var
  Upgrade: Boolean;

function InitializeSetup: Boolean;
begin
  Upgrade := RegKeyExists(HKA, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#AppGuid}_is1');
  Result := True;
end;

function IsUpgrade: Boolean;
begin
  Result := Upgrade;
end;

{ 起動中のアプリの終了 }
procedure ExitRunningApp;
var
  AppPath: String;
  ResultCode: Integer;
begin
  AppPath := ExpandConstant('{app}\{#AppExe}');
  if FileExists(AppPath) then
    Exec(AppPath, '--exit', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
end;

{ このインストール先を指す自動起動の登録の削除 }
procedure RemoveAutoStart;
var
  Command: String;
begin
  if RegQueryStringValue(HKCU, '{#RunKey}', '{#AppName}', Command) then
    if Pos(Lowercase(ExpandConstant('{app}\{#AppExe}')), Lowercase(Command)) > 0 then
      RegDeleteValue(HKCU, '{#RunKey}', '{#AppName}');
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  ExitRunningApp;
  Result := '';
end;

{ 管理者での自動起動のタスクの削除。残っているときだけ確認画面を表示 }
procedure RemoveLogonTask;
var
  Tool, Name: String;
  ResultCode: Integer;
begin
  Tool := ExpandConstant('{sys}\schtasks.exe');
  Name := '"{#AppName}-' + GetUserNameString + '"';
  if Exec(Tool, '/Query /TN ' + Name, '', SW_HIDE, ewWaitUntilTerminated, ResultCode) and (ResultCode = 0) then
    ShellExec('runas', Tool, '/Delete /F /TN ' + Name, '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
  begin
    ExitRunningApp;
    RemoveAutoStart;
    RemoveLogonTask;
  end;
end;
