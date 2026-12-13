#define MyAppName "APRStudio Email Sender"
#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif

[Setup]
AppId={{8E6B9E6C-51F4-4B8A-8A13-6F7D2D1A9C40}
AppName={#MyAppName}
AppVersion={#AppVersion}
AppPublisher=APRStudio
DefaultDirName={autopf}\APRStudio\Email Sender
DefaultGroupName=APRStudio Email Sender
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
PrivilegesRequired=admin
OutputDir=..\artifacts\installer
OutputBaseFilename=APRStudio-EmailSender-Setup
SetupIconFile=..\app.ico
UninstallDisplayIcon={app}\APRStudio.EmailSender.exe
WizardStyle=modern
Compression=lzma2
SolidCompression=yes
ChangesAssociations=no
CloseApplications= yes
RestartApplications=no

[Tasks]
Name: "desktopicon"; Description: "Crear un acceso directo en el escritorio"; GroupDescription: "Accesos directos:"; Flags: unchecked

[Files]
Source: "..\artifacts\EmailSender-win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\artifacts\prerequisites\MicrosoftEdgeWebView2Setup.exe"; DestDir: "{tmp}"; Flags: deleteafterinstall

[Icons]
Name: "{group}\APRStudio Email Sender"; Filename: "{app}\APRStudio.EmailSender.exe"; IconFilename: "{app}\APRStudio.EmailSender.exe"
Name: "{autodesktop}\APRStudio Email Sender"; Filename: "{app}\APRStudio.EmailSender.exe"; IconFilename: "{app}\APRStudio.EmailSender.exe"; Tasks: desktopicon

[Run]
Filename: "{tmp}\MicrosoftEdgeWebView2Setup.exe"; Parameters: "/silent /install"; StatusMsg: "Comprobando e instalando Microsoft Edge WebView2 Runtime..."; Flags: waituntilterminated; Check: not IsWebView2Installed
Filename: "{app}\APRStudio.EmailSender.exe"; Description: "Iniciar APRStudio Email Sender"; Flags: postinstall nowait skipifsilent

[Code]
function IsWebView2Installed(): Boolean;
var
  Version: string;
begin
  Result := RegQueryStringValue(HKLM32, 'SOFTWARE\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}', 'pv', Version)
    and (Version <> '')
    and (Version <> '0.0.0.0');

  if not Result then
    Result := RegQueryStringValue(HKCU, 'Software\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}', 'pv', Version)
      and (Version <> '')
      and (Version <> '0.0.0.0');
end;
