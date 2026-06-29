using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EzzAgencyPOS.Data;
using EzzAgencyPOS.Helpers;
using EzzAgencyPOS.Models;
using EzzAgencyPOS.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EzzAgencyPOS.ViewModels;

public partial class SettingsViewModel : BaseViewModel
{
    private readonly AgencyService _agencyService = new();

    [ObservableProperty] private int _selectedTab;
    [ObservableProperty] private string _agencyName = string.Empty;
    [ObservableProperty] private string _agencyAddress = string.Empty;
    [ObservableProperty] private string _agencyPhone = string.Empty;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool _isExporting;
    [ObservableProperty] private string? _agencyLogoPath;
    [ObservableProperty] private bool _isResetting;

    public bool IsAdmin => CurrentUser.IsAdmin;

    public SettingsViewModel()
    {
        PageTitle = "الإعدادات";
        LoadSettings();
    }

    private void LoadSettings()
    {
        AgencyName = _agencyService.GetSetting("AgencyName", "Ezz Agency");
        AgencyAddress = _agencyService.GetSetting("Address", "");
        AgencyPhone = _agencyService.GetSetting("Phone", "");
        var savedPath = _agencyService.GetSetting("AgencyLogoPath", "");
        if (!string.IsNullOrEmpty(savedPath) && System.IO.File.Exists(savedPath))
        {
            AgencyLogoPath = savedPath;
            ThemeManager.UpdateLogoPath(savedPath);
        }
        else
        {
            AgencyLogoPath = null;
        }
    }

    [RelayCommand]
    private void SaveAgencyInfo()
    {
        _agencyService.SaveSetting("AgencyName", AgencyName);
        _agencyService.SaveSetting("Address", AgencyAddress);
        _agencyService.SaveSetting("Phone", AgencyPhone);
        StatusMessage = "تم حفظ البيانات بنجاح";
    }

    [RelayCommand]
    private void UploadLogo()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Image files (*.png;*.jpg;*.jpeg;*.webp)|*.png;*.jpg;*.jpeg;*.webp",
            Title = "اختر شعار الوكالة"
        };
        if (dialog.ShowDialog() != true) return;

        try
        {
            var assetsDir = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "EzzAgencyPOS", "Assets");
            System.IO.Directory.CreateDirectory(assetsDir);
            var destFile = System.IO.Path.Combine(assetsDir, "logo.png");
            System.IO.File.Copy(dialog.FileName, destFile, true);

            AgencyLogoPath = destFile;
            _agencyService.SaveSetting("AgencyLogoPath", destFile);
            ThemeManager.UpdateLogoPath(destFile);
            StatusMessage = "تم رفع الشعار بنجاح";
        }
        catch (Exception ex) { StatusMessage = $"حدث خطأ أثناء رفع الشعار: {ex.Message}"; }
    }

    [RelayCommand]
    private async Task CreateBackup()
    {
        IsExporting = true;
        try
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Database files (*.db)|*.db",
                FileName = $"EzzAgency_Backup_{DateTime.Now:yyyy-MM-dd}.db"
            };
            if (dialog.ShowDialog() == true)
            {
                using var db = new AppDbContext();
                var path = dialog.FileName.Replace("'", "''");
                await db.Database.ExecuteSqlRawAsync($"VACUUM INTO '{path}';");
                StatusMessage = "تم إنشاء النسخة الاحتياطية بنجاح";
            }
        }
        catch (Exception ex) { StatusMessage = $"حدث خطأ أثناء إنشاء النسخة الاحتياطية: {ex.Message}"; }
        finally { IsExporting = false; }
    }

    [RelayCommand]
    private async Task RestoreBackup()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Database files (*.db)|*.db"
        };
        if (dialog.ShowDialog() != true) return;

        var result = System.Windows.MessageBox.Show(
            "تحذير: سيتم استبدال البيانات الحالية بالكامل. سيقوم البرنامج بإعادة التشغيل.",
            "تأكيد استعادة البيانات",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning);
        if (result != System.Windows.MessageBoxResult.Yes) return;

        try
        {
            using var db = new AppDbContext();
            await db.Database.CloseConnectionAsync();
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            await Task.Delay(500);

            var currentDbPath = AppDbContext.DbPath;
            System.IO.File.Copy(dialog.FileName, currentDbPath, true);

            System.Diagnostics.Process.Start(Environment.ProcessPath!);
            System.Windows.Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                $"حدث خطأ أثناء استعادة البيانات:\n{ex.Message}",
                "خطأ",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task ResetSystem()
    {
        if (!CurrentUser.IsAdmin) return;

        IsResetting = true;
        try
        {
            var dialog = new Views.ResetConfirmDialog();
            if (dialog.ShowDialog() != true) return;

            using var db = new AppDbContext();
            await db.Database.ExecuteSqlRawAsync("DELETE FROM InvoiceItems");
            await db.Database.ExecuteSqlRawAsync("DELETE FROM Invoices");
            await db.Database.ExecuteSqlRawAsync("DELETE FROM Payments");
            await db.Database.ExecuteSqlRawAsync("DELETE FROM Clients");
            await db.Database.ExecuteSqlRawAsync("DELETE FROM PurchaseOrderItems");
            await db.Database.ExecuteSqlRawAsync("DELETE FROM PurchaseOrders");
            await db.Database.ExecuteSqlRawAsync("DELETE FROM Expenses");
            await db.Database.ExecuteSqlRawAsync("DELETE FROM TreasuryTransactions");
            await db.Database.ExecuteSqlRawAsync("DELETE FROM ActivityLogs");
            await db.Database.ExecuteSqlRawAsync("DELETE FROM Products");
            await db.Database.ExecuteSqlRawAsync("DELETE FROM Suppliers");

            System.Windows.MessageBox.Show("تم إعادة ضبط النظام بنجاح.\nسيتم الآن توجيهك إلى لوحة التحكم.", "تم",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"حدث خطأ أثناء إعادة الضبط:\n{ex.Message}", "خطأ",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally { IsResetting = false; }
    }


}
