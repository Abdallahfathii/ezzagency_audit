# Ezz Agency POS

A Windows desktop point-of-sale and business management application built for Ezz Agency. The system brings sales, invoicing, inventory, customer and supplier accounts, expenses, treasury operations, and advertising-screen contracts into one Arabic-first desktop workspace.

## Overview

Ezz Agency POS is a WPF application for day-to-day agency operations. It uses a local SQLite database and Entity Framework Core, with a structured MVVM architecture to separate the user interface, application state, and business logic.

## Key Features

### Sales and invoicing
- Point-of-sale workflow and invoice creation.
- Invoice items, quantities, discounts, taxes, payments, and remaining balances.
- Support for product sales and service invoices.
- Specialized invoice handling for curtains (including dimensions and square-meter calculations) and medals.
- Invoice printing and PDF document generation.

### Inventory and purchasing
- Product and category management.
- Product cost and selling prices, quantities, and product types.
- Supplier records and purchase orders.
- Stock and purchase-related data management.

### Customers, suppliers, and payments
- Customer and supplier management.
- Track amounts due, payments, and outstanding balances.
- Record and manage payment transactions.

### Expenses and treasury
- Expense recording and categorization.
- Recurring expense templates with monthly generation.
- Treasury inflow and outflow tracking.
- Current treasury balance and capital/non-capital balance calculations.
- Prevent outgoing treasury transactions when available funds are insufficient.

### Advertising-screen contracts
- Record advertising contracts, companies, contract periods, contract values, and initial payments.
- Track additional payments and outstanding contract balances.

### Administration and reporting
- Login screen and role-aware navigation for administrators and employees.
- Application settings and agency branding.
- Activity logging support.
- Export selected business data to Excel.
- Generate printable PDF invoices and business documents.

## Technology Stack

| Area | Technology |
| --- | --- |
| Desktop UI | WPF, XAML |
| Language / Runtime | C#, .NET 8 |
| Architecture | MVVM |
| MVVM utilities | CommunityToolkit.Mvvm |
| Database | SQLite |
| Data access | Entity Framework Core 8 |
| Excel export | ClosedXML |
| PDF generation | QuestPDF |
| Charts | LiveChartsCore with SkiaSharp |
| Installer | Inno Setup (script in `Installer/setup.iss`) |

## Project Structure

```text
EzzAgencyPOS/
├── Assets/       # Application icon and visual assets
├── Data/         # EF Core database context and persistence
├── Helpers/      # UI converters, theme and current-user helpers
├── Installer/    # Windows installer configuration
├── Messages/     # Application messaging
├── Models/       # Business and database entities
├── Services/     # Agency, activity, Excel, printing and treasury services
├── Styles/       # Shared WPF styles and resources
├── ViewModels/   # MVVM presentation logic
├── Views/        # Application screens
├── App.xaml      # Application resources and startup configuration
├── MainWindow.xaml
├── LoginWindow.xaml
└── EzzAgencyPOS.csproj
```

## Requirements

- Windows 10 or Windows 11.
- .NET 8 SDK (or a compatible .NET 8 Windows Desktop runtime for running a published build).
- Visual Studio 2022 with the **.NET desktop development** workload, or the .NET CLI.

## Run Locally

1. Clone the repository:

   ```bash
   git clone https://github.com/Abdallahfathii/ezzagency_audit.git
   cd ezzagency_audit
   ```

2. Restore NuGet packages:

   ```bash
   dotnet restore
   ```

3. Build the application:

   ```bash
   dotnet build
   ```

4. Run the application:

   ```bash
   dotnet run
   ```

You can also open `EzzAgencyPOS.csproj` in Visual Studio 2022 and run the project using the IDE.

## Database

The application uses SQLite through Entity Framework Core. The database is stored in the current Windows user's local application data directory:

```text
%LOCALAPPDATA%\EzzAgencyPOS\EzzAgencyPOS.db
```

On startup, the application initializes the database and applies its schema setup/migration logic. The startup process also includes a one-time move of an older database file from the application directory to the Local AppData location when applicable.

**Important:** Back up the SQLite database file regularly. It contains operational business data. Before upgrading or replacing the application, close the program and make a backup of the database.

## Build a Release

To create a Release build:

```bash
dotnet publish -c Release -r win-x64 --self-contained false
```

The output will be generated under the project's `bin/Release/net8.0-windows/win-x64/publish` directory (the exact path may vary with SDK and publish settings).

The repository also contains an Inno Setup script at `Installer/setup.iss` for preparing a Windows installer.

## Security and Deployment Notes

- Use individual accounts with appropriate roles for daily operation.
- Change or remove any demo credentials before distributing the application.
- Restrict access to the Windows user profile and SQLite database file because it contains business information.
- Keep database backups in a secure location.
- Validate the installer and published build on a clean Windows machine before distribution.

## العربية

### نبذة عن النظام

**Ezz Agency POS** هو برنامج Windows Desktop لإدارة عمليات وكالة إز، تم تطويره باستخدام C# وWPF و.NET 8. يهدف إلى جمع عمليات البيع والفواتير والمخزون والعملاء والموردين والمصروفات والخزينة وعقود الشاشات الإعلانية في نظام واحد.

### المميزات الرئيسية

- نقطة بيع وإنشاء فواتير ومتابعة المدفوع والمتبقي.
- إدارة المنتجات والتصنيفات والأسعار والكميات.
- دعم فواتير الخدمات وفواتير الستائر وحساب المساحات بالمتر المربع.
- إدارة الميداليات والمنتجات.
- إدارة العملاء والموردين وأوامر الشراء.
- تسجيل المدفوعات ومتابعة المديونيات.
- إدارة المصروفات والمصروفات المتكررة.
- متابعة الخزينة وحركة المقبوضات والمدفوعات ورأس المال.
- إدارة عقود الشاشات الإعلانية ومواعيدها ومدفوعاتها.
- طباعة الفواتير وإنشاء مستندات PDF.
- تصدير بيانات مختارة إلى Excel.
- تسجيل الدخول وصلاحيات المستخدمين وإعدادات النظام.

### التقنيات المستخدمة

- C# و.NET 8
- WPF وXAML
- MVVM وCommunityToolkit.Mvvm
- SQLite وEntity Framework Core
- ClosedXML لتصدير Excel
- QuestPDF لإنشاء ملفات PDF
- LiveChartsCore للرسوم البيانية

### تشغيل المشروع

1. ثبّت .NET 8 SDK أو Visual Studio 2022 مع workload الخاص بتطوير تطبيقات .NET Desktop.
2. حمّل المشروع من GitHub.
3. افتح Terminal داخل مجلد المشروع.
4. نفّذ `dotnet restore` لاستعادة الحزم.
5. نفّذ `dotnet build` لبناء المشروع.
6. نفّذ `dotnet run` لتشغيل التطبيق.

### قاعدة البيانات

يستخدم النظام SQLite، ويتم تخزين قاعدة البيانات داخل مجلد Local AppData الخاص بمستخدم Windows:

```text
%LOCALAPPDATA%\EzzAgencyPOS\EzzAgencyPOS.db
```

يُنصح بعمل نسخة احتياطية دورية من قاعدة البيانات، لأنها تحتوي على بيانات التشغيل والفواتير والحسابات.

---

## License

No separate repository-level license file was found when this README was prepared. Unless a license is added, all rights remain with the copyright holder; do not assume the project is open-source or available for reuse.
