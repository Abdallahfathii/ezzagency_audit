[Setup]
AppName=Ezz Agency POS
AppVersion=1.0.0
AppPublisher=Ezz Agency
DefaultDirName={autopf}\EzzAgencyPOS
DefaultGroupName=Ezz Agency POS
OutputDir=D:\EzzAgency\Installer\Output
OutputBaseFilename=EzzAgencyPOS_Setup
SetupIconFile=D:\EzzAgency\Assets\ezz.ico
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "إنشاء اختصار على سطح المكتب"; GroupDescription: "اختصارات إضافية"

[Files]
Source: "D:\EzzAgency\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "D:\EzzAgency\Installer\Redist\SqlLocalDB.msi"; DestDir: "{tmp}"; Flags: deleteafterinstall

[Icons]
Name: "{group}\Ezz Agency POS"; Filename: "{app}\EzzAgencyPOS.exe"
Name: "{autodesktop}\Ezz Agency POS"; Filename: "{app}\EzzAgencyPOS.exe"; Tasks: desktopicon

[Run]
Filename: "msiexec.exe"; Parameters: "/i ""{tmp}\SqlLocalDB.msi"" /quiet /norestart"; StatusMsg: "جاري تثبيت قاعدة البيانات..."; Flags: waituntilterminated runhidden
Filename: "{app}\EzzAgencyPOS.exe"; Parameters: "--migrate-only"; StatusMsg: "جاري إعداد قاعدة البيانات..."; Flags: waituntilterminated runhidden
Filename: "{app}\EzzAgencyPOS.exe"; Description: "تشغيل البرنامج الآن"; Flags: postinstall nowait skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{app}"
