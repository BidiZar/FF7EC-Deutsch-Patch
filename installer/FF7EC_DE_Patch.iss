; FINAL FANTASY VII EVER CRISIS - Deutsch-Patch
; Inno Setup 6 Skript. Bauen: ISCC.exe FF7EC_DE_Patch.iss  (vorher tools\makedata.ps1 und Patcher kompilieren)

#define AppName    "FINAL FANTASY VII EVER CRISIS - Deutsch-Patch"
#define AppShort   "FF7EC Deutsch-Patch"
#define AppVersion "1.0.0"

[Setup]
AppId={{6B0E3F52-7C1D-4E8A-9A2B-FF7EC0DE0001}
AppName={#AppName}
AppVerName={#AppName} {#AppVersion}
AppVersion={#AppVersion}
AppPublisher=FF7EC Community (Fan-Übersetzung)
VersionInfoDescription={#AppShort} Setup
VersionInfoVersion={#AppVersion}
DefaultDirName={code:GuessGameDir}
AppendDefaultDirName=no
DirExistsWarning=no
UsePreviousAppDir=yes
DisableProgramGroupPage=yes
DisableWelcomePage=no
DisableDirPage=no
CreateAppDir=yes
Uninstallable=yes
UninstallFilesDir={app}\_DE_Patch
UninstallDisplayName={#AppName}
UninstallDisplayIcon={app}\FF7EC.exe
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=commandline
LicenseFile=Hinweise.txt
OutputDir=..\release
OutputBaseFilename=FF7EC_Deutsch_Patch_Setup_{#AppVersion}
Compression=lzma2/ultra
SolidCompression=yes
; --- klassischer Retro-Look ---
WizardStyle=classic
WizardImageFile=wizard.bmp,wizard_2x.bmp
WizardSmallImageFile=wizard_small.bmp,wizard_small_2x.bmp
WizardImageStretch=no
WizardImageBackColor=$000000
WindowVisible=yes
WindowShowCaption=yes
WindowStartMaximized=yes
WindowResizable=no
BackColor=$800000
BackColor2=$000000
BackColorDirection=toptobottom
FlatComponentsList=no
ShowLanguageDialog=no

[Languages]
Name: "de"; MessagesFile: "compiler:Languages\German.isl"

[Messages]
de.WelcomeLabel1=Willkommen beim Setup des [name]
de.WelcomeLabel2=Dieser Assistent übersetzt die Offline-Version von FINAL FANTASY VII EVER CRISIS ins Deutsche.%n%nDie Originaldateien werden vorher gesichert und können jederzeit über die Deinstallation wiederhergestellt werden.%n%nBitte schließe das Spiel und den Offline-Server, bevor du fortfährst.
de.SelectDirLabel3=Wähle den Ordner, in dem FINAL FANTASY VII EVER CRISIS mit dem Offline-Server installiert ist (dort liegen FF7EC.exe und FF7ECServer.exe).
de.SelectDirBrowseLabel=Klicke auf "Weiter", um fortzufahren. Mit "Durchsuchen" kannst du einen anderen Ordner wählen.
de.FinishedHeadingLabel=Der [name] wurde installiert
de.FinishedLabelNoIcons=Das Spiel ist jetzt auf Deutsch. Starte wie gewohnt FF7ECServer.exe.%n%nZum Entfernen des Patches: Windows-Einstellungen > Apps > "{#AppName}" deinstallieren.
de.FinishedLabel=Das Spiel ist jetzt auf Deutsch. Starte wie gewohnt FF7ECServer.exe.

[Files]
Source: "..\build\Patcher.exe";           DestDir: "{app}\_DE_Patch"; Flags: ignoreversion
Source: "..\build\liblzma-5.dll";         DestDir: "{app}\_DE_Patch"; Flags: ignoreversion
Source: "..\build\liblzma-LICENSE.txt";   DestDir: "{app}\_DE_Patch"; Flags: ignoreversion
Source: "Hinweise.txt";                   DestDir: "{app}\_DE_Patch"; Flags: ignoreversion
Source: "..\data\*";                      DestDir: "{app}\_DE_Patch\data"; Flags: ignoreversion recursesubdirs createallsubdirs

[UninstallDelete]
Type: files;          Name: "{app}\_DE_Patch\patch_log.txt"
Type: dirifempty;     Name: "{app}\_DE_Patch"

[Code]
var
  PatchErrors: String;
  PatchFailed: Boolean;

function IsProcessRunning(const ExeName: String): Boolean;
var
  Locator, Service, List: Variant;
begin
  Result := False;
  try
    Locator := CreateOleObject('WbemScripting.SWbemLocator');
    Service := Locator.ConnectServer('.', 'root\CIMV2');
    List := Service.ExecQuery('SELECT ProcessId FROM Win32_Process WHERE Name = ''' + ExeName + '''');
    Result := List.Count > 0;
  except
  end;
end;

function GameIsRunning(): Boolean;
begin
  Result := IsProcessRunning('FF7EC.exe') or IsProcessRunning('FF7ECServer.exe');
end;

function IsGameDir(const Dir: String): Boolean;
begin
  Result := FileExists(AddBackslash(Dir) + 'FF7EC.exe')
        and FileExists(AddBackslash(Dir) + 'save\LocalizeText\En\text_catalog.json')
        and DirExists(AddBackslash(Dir) + 'octo\v1\3001');
end;

function GuessGameDir(Param: String): String;
var
  Steam: String;
begin
  Result := ExpandConstant('{sd}\Games\FINAL FANTASY VII EVER CRISIS');
  if RegQueryStringValue(HKCU, 'Software\Valve\Steam', 'SteamPath', Steam) then
  begin
    StringChangeEx(Steam, '/', '\', True);
    if DirExists(Steam + '\steamapps\common\FINAL FANTASY VII EVER CRISIS') then
      Result := Steam + '\steamapps\common\FINAL FANTASY VII EVER CRISIS';
  end;
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if CurPageID = wpSelectDir then
  begin
    if not IsGameDir(WizardDirValue) then
    begin
      MsgBox('In diesem Ordner wurde die Offline-Version von FINAL FANTASY VII EVER CRISIS nicht gefunden.' + #13#10#13#10 +
             'Erwartet werden FF7EC.exe, der Ordner "save\LocalizeText\En" und der Ordner "octo".' + #13#10 +
             'Bitte wähle den Spielordner aus, in den du den Offline-Server entpackt hast.', mbError, MB_OK);
      Result := False;
    end;
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if GameIsRunning() then
    Result := 'Das Spiel (FF7EC.exe) oder der Offline-Server (FF7ECServer.exe) läuft noch.' + #13#10 +
              'Bitte beide schließen und dann auf "Zurück" und erneut "Weiter" klicken.';
end;

procedure PatchLog(const S: String; const Error, FirstLine: Boolean);
var
  Line: String;
  Done, Total, Sp: Integer;
begin
  Line := Trim(S);
  if Copy(Line, 1, 9) = 'PROGRESS ' then
  begin
    Line := Copy(Line, 10, Length(Line));
    Sp := Pos(' ', Line);
    if Sp > 0 then
    begin
      Done := StrToIntDef(Copy(Line, 1, Sp - 1), 0);
      Total := StrToIntDef(Copy(Line, Sp + 1, Length(Line)), 1);
      if Total > 0 then
      begin
        WizardForm.ProgressGauge.Max := Total;
        WizardForm.ProgressGauge.Position := Done;
      end;
    end;
  end
  else if Copy(Line, 1, 5) = 'STEP ' then
    WizardForm.StatusLabel.Caption := Copy(Line, 6, Length(Line))
  else if Copy(Line, 1, 6) = 'ERROR ' then
    PatchErrors := PatchErrors + Copy(Line, 7, Length(Line)) + #13#10;
end;

procedure RunPatcher();
var
  ResultCode: Integer;
  Exe: String;
begin
  Exe := ExpandConstant('{app}\_DE_Patch\Patcher.exe');
  WizardForm.StatusLabel.Caption := 'Deutsche Texte werden eingespielt ...';
  WizardForm.FilenameLabel.Caption := '';
  WizardForm.ProgressGauge.Position := 0;
  PatchErrors := '';
  PatchFailed := False;
  if not ExecAndLogOutput(Exe, 'install "' + ExpandConstant('{app}') + '"', ExpandConstant('{app}\_DE_Patch'),
                          SW_HIDE, ewWaitUntilTerminated, ResultCode, @PatchLog) then
  begin
    PatchFailed := True;
    PatchErrors := 'Patcher.exe konnte nicht gestartet werden: ' + SysErrorMessage(ResultCode);
  end
  else if ResultCode <> 0 then
    PatchFailed := True;

  if PatchFailed then
  begin
    WizardForm.StatusLabel.Caption := 'Fehler - Originaldateien werden wiederhergestellt ...';
    Exec(Exe, 'uninstall "' + ExpandConstant('{app}') + '"', ExpandConstant('{app}\_DE_Patch'), SW_HIDE, ewWaitUntilTerminated, ResultCode);
    MsgBox('Der Patch konnte nicht eingespielt werden:' + #13#10#13#10 + PatchErrors + #13#10 +
           'Die Originaldateien wurden wiederhergestellt. Bitte deinstalliere den Patch über die Windows-Einstellungen.', mbCriticalError, MB_OK);
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
    RunPatcher();
end;

// ---------- Deinstallation ----------
function InitializeUninstall(): Boolean;
begin
  Result := True;
  while GameIsRunning() do
  begin
    if MsgBox('Das Spiel oder der Offline-Server läuft noch.' + #13#10 + 'Bitte beide schließen und dann auf "Wiederholen" klicken.',
              mbError, MB_RETRYCANCEL) = IDCANCEL then
    begin
      Result := False;
      Exit;
    end;
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  ResultCode: Integer;
begin
  if CurUninstallStep = usUninstall then
  begin
    UninstallProgressForm.StatusLabel.Caption := 'Originaltexte werden wiederhergestellt ...';
    if not Exec(ExpandConstant('{app}\_DE_Patch\Patcher.exe'), 'uninstall "' + ExpandConstant('{app}') + '"',
                ExpandConstant('{app}\_DE_Patch'), SW_HIDE, ewWaitUntilTerminated, ResultCode) or ((ResultCode <> 0) and (ResultCode <> 4)) then
      MsgBox('Beim Wiederherstellen der Originaldateien ist ein Fehler aufgetreten (Code ' + IntToStr(ResultCode) + ').' + #13#10 +
             'Die Sicherung liegt weiterhin im Ordner _DE_Patch\backup des Spielordners.', mbError, MB_OK);
  end;
end;
