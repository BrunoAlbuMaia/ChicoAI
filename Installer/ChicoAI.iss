; Instalador do Chico. Para gerar, rode build.ps1, que publica o programa antes.

; O nome define a pasta, o atalho e o registro. Outro nome gera um instalador de teste isolado.
#ifndef AppName
  #define AppName "ChicoAI"
#endif
#ifndef SourceDir
  #define SourceDir "output\app"
#endif

#define Author "BrunoAlbuMaia"
#define ProjectUrl "https://github.com/BrunoAlbuMaia/ChicoAI"

#define ExeName AppName + ".exe"
#define PublishedExe SourceDir + "\ChicoAI.App.exe"

; A versão vem do programa publicado: 0.8.0.0 vira 0.8.0.
#define FullVersion GetVersionNumbersString(PublishedExe)
#define AppVersion Copy(FullVersion, 1, RPos(".", FullVersion) - 1)

[Setup]
AppId={#AppName}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#Author}
AppPublisherURL={#ProjectUrl}
AppCopyright=© 2026 {#Author}
AppComments=Um agente que flutua no topo da tela.
VersionInfoVersion={#FullVersion}
; Só para o usuário atual: não pede senha de administrador.
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\{#AppName}
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.14393
; Telas: boas-vindas, pasta, atalho, instalar e concluir. Ao atualizar, a pasta é a mesma de antes.
DisableWelcomePage=no
DisableDirPage=auto
DisableProgramGroupPage=yes
WizardStyle=modern
SetupIconFile=..\ChicoAI.App\Assets\chico.ico
UninstallDisplayIcon={app}\{#ExeName}
UninstallDisplayName={#AppName}
; O próprio roteiro fecha o Chico, sem mostrar mais uma tela.
CloseApplications=no
Compression=lzma2/max
SolidCompression=yes
OutputDir=output
OutputBaseFilename={#AppName}-Instalador

[Languages]
Name: "ptbr"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Messages]
WelcomeLabel1=Conheça o {#AppName}
WelcomeLabel2=O Chico é um personagem com dois olhos que flutua no topo da sua tela. Ele segue o mouse, pisca e dorme quando você não o usa.%n%nVersão: {#AppVersion}%nAutor: {#Author}%nProjeto: {#ProjectUrl}%n%nA instalação vale só para o seu usuário e não pede senha de administrador.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#PublishedExe}"; DestDir: "{app}"; DestName: "{#ExeName}"; Flags: ignoreversion
Source: "{#SourceDir}\*"; DestDir: "{app}"; Excludes: "ChicoAI.App.exe,*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{userprograms}\{#AppName}"; Filename: "{app}\{#ExeName}"
Name: "{userdesktop}\{#AppName}"; Filename: "{app}\{#ExeName}"; Tasks: desktopicon

[Registry]
; Quem já usava "Iniciar com o Windows" passa a abrir a versão instalada.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "{#AppName}"; ValueData: """{app}\{#ExeName}"""; Check: StartsWithWindows

[Run]
Filename: "{app}\{#ExeName}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[Code]
const
  WindowsKey = 'Software\Microsoft\Windows\CurrentVersion';

function StartsWithWindows: Boolean;
begin
  Result := RegValueExists(HKCU, WindowsKey + '\Run', '{#AppName}');
end;

{ Pede para fechar e, se o Chico não atender, encerra. As configurações já estão salvas. }
procedure CloseChico;
var
  ExitCode: Integer;
begin
  if Exec(ExpandConstant('{sys}\taskkill.exe'), '/IM "{#ExeName}"', '', SW_HIDE, ewWaitUntilTerminated, ExitCode)
    and (ExitCode = 128) then
    Exit; { Não estava aberto. }

  Sleep(1500);
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM "{#ExeName}"', '', SW_HIDE, ewWaitUntilTerminated, ExitCode);
  Sleep(500);
end;

{ Sem senha de administrador, pastas como Arquivos de Programas não aceitam a instalação. }
function CanWriteTo(Folder: String): Boolean;
var
  TestFile: String;
begin
  while not DirExists(Folder) and (ExtractFileDir(Folder) <> Folder) do
    Folder := ExtractFileDir(Folder);

  TestFile := AddBackslash(Folder) + 'chico-teste.tmp';
  Result := not FileExists(TestFile) and SaveStringToFile(TestFile, '', False);
  if Result then
    DeleteFile(TestFile);
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := (CurPageID <> wpSelectDir) or CanWriteTo(WizardDirValue);
  if not Result then
    SuppressibleMsgBox('O Chico não tem permissão para usar esta pasta. Escolha outra, como uma dentro dos seus Documentos.', mbError, MB_OK, IDOK);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  CloseChico;
  Result := '';
end;

{ Só remove o início automático se ele abrir esta instalação. }
procedure RemoveStartup;
var
  Command: String;
begin
  if RegQueryStringValue(HKCU, WindowsKey + '\Run', '{#AppName}', Command)
    and (CompareText(Command, ExpandConstant('"{app}\{#ExeName}"')) = 0) then
  begin
    RegDeleteValue(HKCU, WindowsKey + '\Run', '{#AppName}');
    RegDeleteValue(HKCU, WindowsKey + '\Explorer\StartupApproved\Run', '{#AppName}');
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  SettingsFolder: String;
begin
  if CurUninstallStep = usUninstall then
  begin
    CloseChico;
    RemoveStartup;
  end;

  if CurUninstallStep = usPostUninstall then
  begin
    SettingsFolder := ExpandConstant('{localappdata}\{#AppName}');
    if FileExists(SettingsFolder + '\configuracoes.json')
      and (SuppressibleMsgBox('Apagar também as suas configurações do Chico?', mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES) then
    begin
      DeleteFile(SettingsFolder + '\configuracoes.json');
      RemoveDir(SettingsFolder);
    end;
  end;
end;
