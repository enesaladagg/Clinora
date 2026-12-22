; Clinora kurulum paketi (Inno Setup 6).
; Derlemeden önce uygulama "yayin" klasörüne yayımlanmalıdır; scripts\build-installer.ps1 ikisini birlikte yapar.
; Çıkan setup.exe DevExpress değerlendirme sürümünü içerir: yalnızca yerel kullanım içindir, dağıtılmaz.

#define AppName "Clinora"
; Sürüm, projenin sürümünden build-installer.ps1 ile gelir.
#ifndef AppVer
  #define AppVer "0.0"
#endif

[Setup]
AppId={{8E3C2A51-6F0B-4C1D-9B7E-3A2D5C1F0E42}
AppName={#AppName}
AppVersion={#AppVer}
AppVerName={#AppName} {#AppVer}
AppPublisher={#AppName}
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=cikti
OutputBaseFilename=Clinora-Setup-{#AppVer}
SetupIconFile=..\src\Clinora.UI\Assets\Clinora.ico
UninstallDisplayIcon={app}\app\Clinora.UI.exe
UninstallDisplayName={#AppName}
InfoBeforeFile=Bilgi.txt
WizardImageFile=assets\sihirbaz.png
WizardSmallImageFile=assets\logo.png
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
CloseApplications=yes

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Messages]
turkish.FinishedHeadingLabel=Clinora kuruldu
turkish.FinishedLabel=Clinora artık bilgisayarınızda. İlk açılışta veritabanı hazırlanır; bu birkaç dakika sürebilir. Sonraki açılışlarda Başlat menüsündeki Clinora kısayolunu kullanın.
turkish.FinishedLabelNoIcons=Clinora artık bilgisayarınızda.
turkish.ClickFinish=Çıkmak için Bitti düğmesine tıklayın.
turkish.SelectDirBrowseLabel=İlerlemek için Sonraki düğmesine tıklayın. Farklı bir klasör seçmek için Göz at düğmesine tıklayın.
turkish.ReadyLabel1=Clinora kurulmaya hazır.
turkish.ReadyLabel2a=Kurulumu başlatmak için Kur, ayarları değiştirmek için Önceki düğmesine tıklayın.
turkish.ReadyLabel2b=Kurulumu başlatmak için Kur düğmesine tıklayın.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "yayin\*"; DestDir: "{app}\app"; Excludes: "appsettings.Local.json,*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "Clinora-Ac.cmd"; DestDir: "{app}"; Flags: ignoreversion
Source: "Ayarla.ps1"; DestDir: "{app}"; Flags: ignoreversion
Source: "docker-compose.yml"; DestDir: "{app}"; Flags: ignoreversion

[InstallDelete]
; Güncellemede eski sürümün kitaplıkları kalmaz; yerel ayarlar korunur.
Type: files; Name: "{app}\app\*.dll"
Type: files; Name: "{app}\app\*.pdb"

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\Clinora-Ac.cmd"; WorkingDir: "{app}"; IconFilename: "{app}\app\Clinora.UI.exe"; Comment: "Klinik yönetimi ve tedavi takibi"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\Clinora-Ac.cmd"; WorkingDir: "{app}"; IconFilename: "{app}\app\Clinora.UI.exe"; Comment: "Klinik yönetimi ve tedavi takibi"; Tasks: desktopicon

[Run]
Filename: "{app}\Clinora-Ac.cmd"; Description: "Clinora'yı şimdi aç"; Flags: postinstall nowait skipifsilent shellexec

[UninstallDelete]
Type: dirifempty; Name: "{app}\app"
Type: dirifempty; Name: "{app}"

[Code]
var
  PasswordPage: TInputQueryWizardPage;

function IsConfigured: Boolean;
begin
  Result := FileExists(ExpandConstant('{app}\app\appsettings.Local.json'));
end;

function HasLetterAndDigit(const Value: String): Boolean;
var
  I: Integer;
  C: String;
  Letter, Digit: Boolean;
begin
  Letter := False;
  Digit := False;
  for I := 1 to Length(Value) do
  begin
    C := Copy(Value, I, 1);
    if (C >= '0') and (C <= '9') then
      Digit := True
    else if AnsiUppercase(C) <> AnsiLowercase(C) then
      Letter := True;
  end;
  Result := Letter and Digit;
end;

function InitializeSetup: Boolean;
begin
  Result := True;
  if not FileExists(ExpandConstant('{commonpf64}\Docker\Docker\Docker Desktop.exe')) then
    SuppressibleMsgBox('Docker Desktop bu bilgisayarda bulunamadı.' + #13#10#13#10 +
      'Clinora''nın veritabanı Docker içinde çalışır. Kurulum devam edebilir; ' +
      'ancak uygulamayı açmadan önce Docker Desktop''ı kurmanız gerekir.', mbInformation, MB_OK, IDOK);
end;

procedure InitializeWizard;
begin
  PasswordPage := CreateInputQueryPage(wpSelectTasks,
    'Demo hesapları',
    'Örnek hesapların parolasını belirleyin',
    'admin, kabul, kabul2, dr.aydin, dr.sahin ve dr.arslan hesapları bu parolayla açılır. ' +
    'En az 8 karakter olmalı; en az bir harf ve bir rakam içermelidir.');
  PasswordPage.Add('Parola:', True);
  PasswordPage.Add('Parola (tekrar):', True);
end;

function ShouldSkipPage(PageID: Integer): Boolean;
begin
  // Güncellemede var olan ayarlar ve hesaplar korunur.
  Result := (PageID = PasswordPage.ID) and IsConfigured;
end;

function NextButtonClick(CurPageID: Integer): Boolean;
var
  Value: String;
begin
  Result := True;
  if (CurPageID = PasswordPage.ID) and not WizardSilent then
  begin
    Value := PasswordPage.Values[0];
    if (Length(Value) < 8) or (Length(Value) > 100) or not HasLetterAndDigit(Value) then
    begin
      MsgBox('Parola en az 8 karakter olmalı; en az bir harf ve bir rakam içermelidir.', mbError, MB_OK);
      Result := False;
    end
    else if Value <> PasswordPage.Values[1] then
    begin
      MsgBox('İki parola aynı değil.', mbError, MB_OK);
      Result := False;
    end;
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  PasswordFile: String;
  Lines: TArrayOfString;
  ResultCode: Integer;
begin
  // A silent install has no password page; Clinora then asks for it on first launch.
  if (CurStep = ssPostInstall) and not IsConfigured and (PasswordPage.Values[0] <> '') then
  begin
    // The password reaches the script through a temporary file, not the command line.
    PasswordFile := ExpandConstant('{tmp}\demo-parola.txt');
    SetArrayLength(Lines, 1);
    Lines[0] := PasswordPage.Values[0];
    SaveStringsToUTF8File(PasswordFile, Lines, False);
    if not Exec('powershell.exe',
      '-NoProfile -ExecutionPolicy Bypass -File "' + ExpandConstant('{app}\Ayarla.ps1') +
      '" -DemoPasswordFile "' + PasswordFile + '"',
      ExpandConstant('{app}'), SW_HIDE, ewWaitUntilTerminated, ResultCode) or (ResultCode <> 0) then
      MsgBox('Yerel ayarlar oluşturulamadı. Clinora ilk açılışta parolayı yeniden soracak.', mbError, MB_OK);
    DeleteFile(PasswordFile);
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Compose: String;
  ResultCode: Integer;
begin
  if CurUninstallStep = usUninstall then
  begin
    Compose := ExpandConstant('{app}\docker-compose.yml');
    if SuppressibleMsgBox('Clinora''nın veritabanı ve içindeki tüm kayıtlar da silinsin mi?' + #13#10#13#10 +
      'Evet: veritabanı kalıcı olarak silinir.' + #13#10 +
      'Hayır: kayıtlar korunur; Clinora yeniden kurulunca aynı kayıtlarla açılır.',
      mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES then
    begin
      // The passwords go only together with the database: a database whose password is lost can never be opened again.
      if Exec(ExpandConstant('{cmd}'), '/c docker compose -f "' + Compose + '" down -v', '', SW_HIDE, ewWaitUntilTerminated, ResultCode)
        and (ResultCode = 0) then
      begin
        DeleteFile(ExpandConstant('{app}\.env'));
        DeleteFile(ExpandConstant('{app}\app\appsettings.Local.json'));
      end
      else
        SuppressibleMsgBox('Veritabanı silinemedi; Docker Desktop kapalı olabilir.' + #13#10#13#10 +
          'Kayıtlar ve parolalar korundu. Silmek için Docker Desktop''ı açıp Clinora''yı yeniden kurun ve tekrar kaldırın.',
          mbInformation, MB_OK, IDOK);
    end
    else
      // The data volume and the local passwords stay, so a reinstall can open the same records.
      Exec(ExpandConstant('{cmd}'), '/c docker compose -f "' + Compose + '" down', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  end;
end;
