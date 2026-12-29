[Setup]
AppId={{83427010-3D2B-4EE6-89D2-77A069E67EDF}
AppName={code:ProductTitle}
VersionInfoProductName=AppLayout
VersionInfoDescription=AppLayout Setup
AppVersion={#AppLayoutVersion}
AppPublisher=nekomimiyks
AppPublisherURL=https://github.com/nekomimiyks/AppLayout
AppUpdatesURL=https://github.com/nekomimiyks/AppLayout/releases/latest
DefaultDirName={localappdata}\Programs\AppLayout
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
MinVersion=10.0.19041
RestartApplications=no
UninstallDisplayIcon={app}\AppLayout.exe
SetupIconFile=..\src\app.ico
OutputBaseFilename=AppLayout-Setup
WizardStyle=modern
SolidCompression=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"

[Files]
Source: "{#AppLayoutPayload}\AppLayout.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#AppLayoutPayload}\CloseRunning.exe"; Flags: dontcopy
Source: "..\LICENSE"; DestDir: "{app}"


[Icons]
Name: "{autodesktop}\{code:ProductTitle}"; Filename: "{app}\AppLayout.exe"; WorkingDir: "{app}"; Check: ShouldCreateDesktopLink
Name: "{autoprograms}\{code:ProductTitle}"; Filename: "{app}\AppLayout.exe"; WorkingDir: "{app}"

[CustomMessages]
english.ConfirmLaunch=Installation is complete. Start AppLayout now?
japanese.ConfirmLaunch=インストールが完了しました。今すぐ AppLayout を起動しますか？
english.LaunchFailed=AppLayout could not start. You can try opening it from the Start menu.
japanese.LaunchFailed=AppLayout を起動できませんでした。スタートメニューから起動してください。
english.CloseForUpdateFailed=AppLayout could not be closed. Exit AppLayout from its notification area menu, then run the installer again.
japanese.CloseForUpdateFailed=AppLayout を終了できませんでした。通知領域のメニューから AppLayout を終了し、インストーラーをもう一度実行してください。
english.CloseBeforeUninstall=Exit AppLayout from its notification area menu before uninstalling.
japanese.CloseBeforeUninstall=アンインストールの前に、通知領域のメニューから AppLayout を終了してください。

[Code]
var
  CreateDesktopLink: Boolean;
  PreviousTitle: String;

function WindowsUILanguage: Word;
  external 'GetUserDefaultUILanguage@kernel32.dll stdcall';

function ProductTitle(Param: String): String;
var
  Lang: Word;
begin
  Lang := WindowsUILanguage;
  case Lang and $3FF of
    $11: Result := 'AppLayout – ウィンドウ配置の保存と復元';
    $12: Result := 'AppLayout – 창 배치 저장 및 복원';
    $04: if (Lang = $0404) or (Lang = $0C04) or (Lang = $1404) or (Lang = $7C04) then
           Result := 'AppLayout – 儲存與還原視窗配置'
         else Result := 'AppLayout – 保存和恢复窗口布局';
    $07: Result := 'AppLayout – Fensterlayouts sichern und laden';
    $0C: Result := 'AppLayout – Enregistrer et restaurer les fenêtres';
    $0A: Result := 'AppLayout – Guardar y restaurar ventanas';
    $16: Result := 'AppLayout – Salvar e restaurar janelas';
  else Result := 'AppLayout – Save and Restore Window Layouts';
  end;
end;

function ShouldCreateDesktopLink: Boolean;
begin
  Result := CreateDesktopLink;
end;

function OwnLink(Path: String): Boolean;
var
  Shell, Link: Variant;
begin
  Result := False;
  if not FileExists(Path) then Exit;
  try
    Shell := CreateOleObject('WScript.Shell');
    Link := Shell.CreateShortcut(Path);
    Result := (CompareText(Link.TargetPath, ExpandConstant('{app}\AppLayout.exe')) = 0) and
              (Link.Arguments = '');
  except
    Log('Could not verify shortcut ' + Path);
  end;
end;

procedure RegisterPreviousData(PreviousDataKey: Integer);
begin
  SetPreviousData(PreviousDataKey, 'ShortcutTitle', ProductTitle(''));
end;

procedure CheckInstall;
begin
  { Check before [Files] replaces the executable, including on silent upgrades. }
  PreviousTitle := GetPreviousData('ShortcutTitle', 'AppLayout');
  if (ExtractFileName(PreviousTitle) <> PreviousTitle) or
     (Pos('AppLayout – ', PreviousTitle) <> 1) then
    PreviousTitle := 'AppLayout';
  CreateDesktopLink :=
    not RegKeyExists(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{83427010-3D2B-4EE6-89D2-77A069E67EDF}_is1') and
    not FileExists(ExpandConstant('{app}\AppLayout.exe')) and
    not FileExists(ExpandConstant('{autodesktop}\AppLayout.lnk')) and
    not FileExists(ExpandConstant('{autodesktop}\{code:ProductTitle}.lnk'));
end;

procedure MigrateLinks;
var
  OldDesktop, NewDesktop, OldStart: String;
begin
  OldDesktop := ExpandConstant('{autodesktop}\') + PreviousTitle + '.lnk';
  NewDesktop := ExpandConstant('{autodesktop}\{code:ProductTitle}.lnk');
  OldStart := ExpandConstant('{autoprograms}\') + PreviousTitle + '.lnk';
  if (PreviousTitle <> ProductTitle('')) and OwnLink(OldStart) and OwnLink(ExpandConstant('{autoprograms}\{code:ProductTitle}.lnk')) then
    DeleteFile(OldStart);
  if OwnLink(OldDesktop) and not FileExists(NewDesktop) then
    RenameFile(OldDesktop, NewDesktop);
end;

procedure RemoveMigratedLink;
var
  Path: String;
begin
  Path := ExpandConstant('{autodesktop}\{code:ProductTitle}.lnk');
  if OwnLink(Path) then DeleteFile(Path);
end;


function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  ErrorCode: Integer;
  InstalledExe: String;
begin
  Result := '';
  InstalledExe := ExpandConstant('{app}\AppLayout.exe');
  if not FileExists(InstalledExe) then
    Exit;
  ExtractTemporaryFile('CloseRunning.exe');
  if not Exec(ExpandConstant('{tmp}\CloseRunning.exe'), AddQuotes(InstalledExe), '',
    SW_HIDE, ewWaitUntilTerminated, ErrorCode) or (ErrorCode <> 0) then
    Result := CustomMessage('CloseForUpdateFailed');
end;

function InitializeUninstall(): Boolean;
var
  InstalledExe: String;
  Stream: TFileStream;
begin
  InstalledExe := ExpandConstant('{app}\AppLayout.exe');
  Result := True;
  if not FileExists(InstalledExe) then
    Exit;
  { Windows denies write access while this specific executable is mapped. }
  try
    Stream := TFileStream.Create(InstalledExe, fmOpenReadWrite or fmShareDenyNone);
    Stream.Free;
  except
    Result := False;
  end;
  if not Result then
    SuppressibleMsgBox(CustomMessage('CloseBeforeUninstall'), mbError, MB_OK, IDOK);
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  ErrorCode: Integer;
begin
  if CurStep = ssInstall then CheckInstall;
  if CurStep = ssPostInstall then MigrateLinks;
  if (CurStep <> ssDone) or WizardSilent then
    Exit;
  if MsgBox(CustomMessage('ConfirmLaunch'), mbConfirmation, MB_YESNO or MB_DEFBUTTON2) <> IDYES then
    Exit;
  if not ExecAsOriginalUser(ExpandConstant('{app}\AppLayout.exe'), '', ExpandConstant('{app}'),
    SW_SHOWNORMAL, ewNoWait, ErrorCode) then
    MsgBox(CustomMessage('LaunchFailed') + #13#10 + SysErrorMessage(ErrorCode), mbError, MB_OK);
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  RunKey, Command: String;
begin
  if CurUninstallStep = usUninstall then RemoveMigratedLink;
  if CurUninstallStep = usUninstall then begin
    RunKey := 'Software\Microsoft\Windows\CurrentVersion\Run';
    if RegQueryStringValue(HKCU, RunKey, 'AppLayout', Command) and
       (CompareText(Command, '"' + ExpandConstant('{app}\AppLayout.exe') + '" /startup') = 0) then
      RegDeleteValue(HKCU, RunKey, 'AppLayout');
  end;
end;
