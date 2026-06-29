using System.Windows;
using Microsoft.EntityFrameworkCore;
using EzzAgencyPOS.Data;
using EzzAgencyPOS.Models;

namespace EzzAgencyPOS;

public partial class App : Application
{
    public App()
    {
        DispatcherUnhandledException += (_, e) =>
        {
            System.Windows.MessageBox.Show($"حدث خطأ غير متوقع:\n{e.Exception.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            System.Windows.MessageBox.Show($"حدث خطأ غير متوقع:\n{(e.ExceptionObject as Exception)?.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
        };
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            e.SetObserved();
        };
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
        QuestPDF.Settings.EnableDebugging = true;

        // Handle --migrate-only: initialize DB then exit
        if (e.Args.Contains("--migrate-only"))
        {
            using var db = new AppDbContext();
            InitializeDatabase(db);
            Current.Shutdown();
            return;
        }

        // Migrate old DB from executable directory to new AppData location
        var oldPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "EzzAgencyPOS.db");
        var newPath = Data.AppDbContext.DbPath;
        if (System.IO.File.Exists(oldPath) && !System.IO.File.Exists(newPath))
        {
            var dir = System.IO.Path.GetDirectoryName(newPath);
            if (dir != null) System.IO.Directory.CreateDirectory(dir);
            System.IO.File.Move(oldPath, newPath);
            foreach (var ext in new[] { "-shm", "-wal" })
            {
                var old = oldPath + ext;
                if (System.IO.File.Exists(old))
                    System.IO.File.Move(old, newPath + ext);
            }
        }

        using (var db = new AppDbContext())
        {
            InitializeDatabase(db);
            try { db.Database.Migrate(); } catch { }
            CheckAndGenerateMonthlyExpenses(db);
        }
    }

    private static void CheckAndGenerateMonthlyExpenses(AppDbContext db)
    {
        if (DateTime.Now.Day != 1) return;

        var today = DateTime.Today;
        var monthStart = new DateTime(today.Year, today.Month, 1);

        // Check if expenses for this month already generated
        var alreadyGenerated = db.Expenses.Any(e =>
            e.ExpenseDate >= monthStart &&
            e.ExpenseDate <= monthStart.AddMonths(1).AddDays(-1) &&
            e.IsRecurring);

        if (alreadyGenerated) return;

        // Clone all active templates into Expenses for the new month
        var templates = db.ExpenseTemplates.Where(t => t.IsActive).ToList();
        if (templates.Count == 0) return;

        foreach (var t in templates)
        {
            db.Expenses.Add(new Expense
            {
                Category = t.Category,
                EmployeeName = t.EmployeeName,
                Amount = t.Amount,
                Description = t.Description,
                Channel = t.Channel,
                ExpenseDate = monthStart,
                CreatedAt = DateTime.Now,
                IsConfirmed = false,
                IsRecurring = true,
                CreatedBy = 1, // system
                CreatedByUserId = 1 // system
            });
        }
        db.SaveChanges();
    }

    private static void InitializeDatabase(AppDbContext db)
    {
        db.Database.EnsureCreated();

        // Migrate existing database schema to match current models
        // (EnsureCreated creates the DB but never alters an existing schema)
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Products ADD COLUMN IsCurtain INTEGER NOT NULL DEFAULT 0"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Products ADD COLUMN Description TEXT"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Products ADD COLUMN CostPrice REAL NOT NULL DEFAULT 0"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Products ADD COLUMN SellPrice REAL NOT NULL DEFAULT 0"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Products ADD COLUMN ProductType TEXT NOT NULL DEFAULT 'physical'"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Products ADD COLUMN Barcode TEXT"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Products ADD COLUMN ImagePath TEXT"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Payments ADD COLUMN ClientId INTEGER"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Payments ADD COLUMN SupplierId INTEGER"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Invoices ADD COLUMN OperatingExpenses REAL NOT NULL DEFAULT 0"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Invoices ADD COLUMN DiscountType TEXT NOT NULL DEFAULT 'amount'"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Clients ADD COLUMN Balance REAL NOT NULL DEFAULT 0"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Clients ADD COLUMN TotalPurchases REAL NOT NULL DEFAULT 0"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Invoices ADD COLUMN ServiceName TEXT"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE InvoiceItems ADD COLUMN Height REAL"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE InvoiceItems ADD COLUMN Width REAL"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE InvoiceItems ADD COLUMN TotalSquareMeters REAL"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE InvoiceItems ADD COLUMN IsCurtain INTEGER NOT NULL DEFAULT 0"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE InvoiceItems ADD COLUMN PricePerMeter REAL"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Invoices ADD COLUMN IsCurtainInvoice INTEGER NOT NULL DEFAULT 0"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Invoices ADD COLUMN OperatingExpenseDescription TEXT"); } catch { }
        try { db.Database.ExecuteSqlRaw("CREATE TABLE IF NOT EXISTS TreasuryTransactions (Id INTEGER PRIMARY KEY AUTOINCREMENT, DateTime TEXT NOT NULL, Type TEXT NOT NULL, Category TEXT NOT NULL, Amount REAL NOT NULL, BalanceAfter REAL NOT NULL, Description TEXT)"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Invoices ADD COLUMN IsMedalInvoice INTEGER NOT NULL DEFAULT 0"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Invoices ADD COLUMN ServicePrice REAL NOT NULL DEFAULT 0"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Expenses ADD COLUMN Channel TEXT"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Expenses ADD COLUMN EmployeeName TEXT"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Expenses ADD COLUMN IsConfirmed INTEGER NOT NULL DEFAULT 0"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Expenses ADD COLUMN IsRecurring INTEGER NOT NULL DEFAULT 0"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Invoices ADD COLUMN IsWithdrawn INTEGER NOT NULL DEFAULT 0"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Invoices ADD COLUMN SupplierName TEXT"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Invoices ADD COLUMN SupplierCost REAL NOT NULL DEFAULT 0"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Invoices ADD COLUMN AccountOperatingCost REAL NOT NULL DEFAULT 0"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Invoices ADD COLUMN AccountOperatingDescription TEXT"); } catch { }
        try { db.Database.ExecuteSqlRaw("CREATE TABLE IF NOT EXISTS ScreenContracts (Id INTEGER PRIMARY KEY AUTOINCREMENT, CompanyName TEXT NOT NULL, PhoneNumber TEXT, Email TEXT, StartDate TEXT NOT NULL, EndDate TEXT NOT NULL, ContractTotal REAL NOT NULL, FirstPayment REAL NOT NULL, NextPaymentDate TEXT, CreatedAt TEXT NOT NULL)"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE ScreenContracts ADD COLUMN AdName TEXT"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE ScreenContracts ADD COLUMN CreatedAt TEXT NOT NULL DEFAULT '2024-01-01'"); } catch { }
        try { db.Database.ExecuteSqlRaw("CREATE TABLE IF NOT EXISTS RefundPayments (Id INTEGER PRIMARY KEY AUTOINCREMENT, ScreenContractId INTEGER NOT NULL, Amount REAL NOT NULL, PaymentDate TEXT NOT NULL, Notes TEXT, FOREIGN KEY(ScreenContractId) REFERENCES ScreenContracts(Id))"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE RefundPayments ADD COLUMN CreatedAt TEXT NOT NULL DEFAULT '2024-01-01'"); } catch { }
        try { db.Database.ExecuteSqlRaw("CREATE TABLE IF NOT EXISTS ExpenseTemplates (Id INTEGER PRIMARY KEY AUTOINCREMENT, Category TEXT NOT NULL, EmployeeName TEXT, Amount REAL NOT NULL, Description TEXT, Channel TEXT, IsActive INTEGER NOT NULL DEFAULT 1, CreatedAt TEXT NOT NULL)"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Expenses ADD COLUMN CreatedByUserId INTEGER REFERENCES Users(Id)"); } catch { }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Expenses ADD COLUMN UserId INTEGER REFERENCES Users(Id)"); } catch { }
        try { db.Database.ExecuteSqlRaw("UPDATE Invoices SET IsMedalInvoice = 1 WHERE Id IN (SELECT DISTINCT ii.InvoiceId FROM InvoiceItems ii JOIN Products p ON p.Id = ii.ProductId JOIN Categories c ON c.Id = p.CategoryId WHERE c.Name IN ('الميداليات', 'ميداليات', 'Medals'))"); } catch { }

        // Ensure department capital settings exist (for databases created before this feature)
        try { if (!db.Settings.Any(s => s.Key == "VeloraCapital")) db.Settings.Add(new Setting { Key = "VeloraCapital", Value = "0" }); } catch { }
        try { if (!db.Settings.Any(s => s.Key == "MedalsCapital")) db.Settings.Add(new Setting { Key = "MedalsCapital", Value = "0" }); } catch { }
        try { if (!db.Settings.Any(s => s.Key == "AgencyMainCapital")) db.Settings.Add(new Setting { Key = "AgencyMainCapital", Value = "0" }); } catch { }
        try { if (!db.Settings.Any(s => s.Key == "ScreenAdsCapital")) db.Settings.Add(new Setting { Key = "ScreenAdsCapital", Value = "0" }); } catch { }
        try { db.SaveChanges(); } catch { }

        // Seed categories only if table is empty
        if (!db.Categories.Any())
        {
            db.Categories.AddRange(
                new Category { Name = "الستائر" },
                new Category { Name = "الميداليات" },
                new Category { Name = "الهدايا الدعائية" },
                new Category { Name = "الدعاية والإعلان" }
            );
            db.SaveChanges();
        }

        // Seed products only if table is empty
        if (!db.Products.Any())
        {
            var cats = db.Categories.ToDictionary(c => c.Name, c => c.Id);
            db.Products.AddRange(
                new Product { Name = "ستائر", CategoryId = cats.GetValueOrDefault("الستائر", 1), CostPrice = 0, SellPrice = 0, Quantity = 9999, IsCurtain = true },
                new Product { Name = "ميدالية ذهبية", CategoryId = cats.GetValueOrDefault("الميداليات", 2), CostPrice = 80, SellPrice = 150, Quantity = 50 },
                new Product { Name = "ميدالية فضية", CategoryId = cats.GetValueOrDefault("الميداليات", 2), CostPrice = 50, SellPrice = 100, Quantity = 35 },
                new Product { Name = "قلم دعائي", CategoryId = cats.GetValueOrDefault("الهدايا الدعائية", 3), CostPrice = 25, SellPrice = 60, Quantity = 200 },
                new Product { Name = "كوب دعائي", CategoryId = cats.GetValueOrDefault("الهدايا الدعائية", 3), CostPrice = 40, SellPrice = 80, Quantity = 100 },
                new Product { Name = "تصميم شعار", CategoryId = cats.GetValueOrDefault("الدعاية والإعلان", 4), CostPrice = 100, SellPrice = 250, Quantity = 9999, ProductType = "service" },
                new Product { Name = "تصميم هوية بصرية", CategoryId = cats.GetValueOrDefault("الدعاية والإعلان", 4), CostPrice = 300, SellPrice = 750, Quantity = 9999, ProductType = "service" }
            );
            db.SaveChanges();
        }

        if (!db.Users.Any())
        {
            db.Users.AddRange(
                new User { Username = "admin", Password = AppDbContext.HashPassword("admin123"), FullName = "مدير النظام", Role = "admin", IsActive = true },
                new User { Username = "employee", Password = AppDbContext.HashPassword("emp123"), FullName = "محمد أحمد", Role = "employee", IsActive = true }
            );

            db.Settings.AddRange(
                new Setting { Key = "AgencyName", Value = "Ezz Agency" },
                new Setting { Key = "Address", Value = "شارع الجمهورية، القاهرة" },
                new Setting { Key = "Phone", Value = "01000000000" },
                new Setting { Key = "Theme", Value = "Orange" },
                new Setting { Key = "Currency", Value = "جنيه" }
            );

            db.SaveChanges();
        }
    }
}
