; SPDX-License-Identifier: GPL-3.0-only
; Compile with Inno Setup 6.7.3. Packaging does not change the application binary.
#define AppExe "VivoTWS.exe"
#define AppVersion GetStringFileInfo("..\bin\VivoTWS.exe", "ProductVersion")
#if AppVersion == ""
  #error Build bin\VivoTWS.exe first
#endif

[Setup]
AppId={{79DB39B3-75B5-4953-B799-DA99A4C022B8}
AppName=VivoTWS
AppVersion={#AppVersion}
AppPublisher=VivoTWS contributors
AppPublisherURL=https://github.com/a904704414/VivoTWS
AppSupportURL=https://github.com/a904704414/VivoTWS/issues
AppUpdatesURL=https://github.com/a904704414/VivoTWS/releases
VersionInfoVersion={#AppVersion}.0
VersionInfoDescription=VivoTWS Setup
DefaultDirName={autopf}\VivoTWS
DisableProgramGroupPage=yes
DisableWelcomePage=no
PrivilegesRequired=admin
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0.22000
WizardStyle=modern
SetupIconFile=..\src\App.ico
OutputDir=..\bin
OutputBaseFilename=VivoTWS-Setup
Compression=lzma2/max
SolidCompression=yes
UninstallDisplayName=VivoTWS
UninstallDisplayIcon={app}\{#AppExe}
AppMutex=Local\VivoTWSDesktop128
CloseApplications=yes
CloseApplicationsFilter=VivoTWS.exe
RestartApplications=no
UsePreviousTasks=yes
ShowLanguageDialog=auto

[Languages]
Name: "zhcn"; MessagesFile: "compiler:Default.isl,Chinese.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
zhcn.Desktop=在桌面创建快捷方式
en.Desktop=Create a desktop shortcut
zhcn.Startup=登录 Windows 时自动启动（替换当前用户原有的 VivoTWS 启动项）
en.Startup=Start at sign-in (replace the current user's existing VivoTWS startup entry)
zhcn.StartupError=无法设置登录自启，请在应用的偏好设置中检查启动项。
en.StartupError=Could not set startup. Check the sign-in option in the app preferences.
zhcn.AppLink=VivoTWS 耳机助手
en.AppLink=VivoTWS Earbuds Assistant
zhcn.Launch=启动 VivoTWS 耳机助手
en.Launch=Launch VivoTWS

[Tasks]
Name: "desktopicon"; Description: "{cm:Desktop}"; Flags: unchecked
Name: "startup"; Description: "{cm:Startup}"; Flags: unchecked; Check: FirstInstall

[Files]
Source: "..\bin\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\assets\README.md"; DestDir: "{app}\assets"; Flags: ignoreversion

[Icons]
Name: "{commonprograms}\VivoTWS"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; Comment: "{cm:AppLink}"
Name: "{commondesktop}\VivoTWS"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; Tasks: desktopicon; Comment: "{cm:AppLink}"

[Run]
Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; Description: "{cm:Launch}"; Flags: nowait postinstall skipifsilent runasoriginaluser

[Code]
const
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';

var
  Fresh: Boolean;

function FirstInstall: Boolean;
begin
  Result := Fresh;
end;

procedure InitializeWizard;
begin
  Fresh := not RegKeyExists(HKLM64, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{79DB39B3-75B5-4953-B799-DA99A4C022B8}_is1');
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Code: Integer;
  Args: String;
begin
  if CurStep <> ssPostInstall then Exit;
  if not Fresh or not WizardIsTaskSelected('startup') then Exit;
  { Run as the original desktop user, even when Setup requested elevation. }
  Args := 'add "HKCU\' + RunKey + '" /v VivoTWS /t REG_SZ /d "\"' +
          ExpandConstant('{app}\{#AppExe}') + '\" --login" /f /reg:64';
  if not ExecAsOriginalUser(ExpandConstant('{sys}\reg.exe'), Args, '',
          SW_HIDE, ewWaitUntilTerminated, Code) or (Code <> 0) then
    SuppressibleMsgBox(CustomMessage('StartupError'), mbInformation, MB_OK, IDOK);
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Current, Expected: String;
begin
  if CurUninstallStep <> usUninstall then Exit;
  Expected := '"' + ExpandConstant('{app}\{#AppExe}') + '" --login';
  if RegQueryStringValue(HKCU, RunKey, 'VivoTWS', Current) and
      (CompareText(Current, Expected) = 0) then
    RegDeleteValue(HKCU, RunKey, 'VivoTWS');
end;
