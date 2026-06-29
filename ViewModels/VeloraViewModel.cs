using System.Collections.ObjectModel;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using EzzAgencyPOS.Data;
using EzzAgencyPOS.Helpers;
using EzzAgencyPOS.Models;
using EzzAgencyPOS.Services;
using Microsoft.EntityFrameworkCore;

namespace EzzAgencyPOS.ViewModels;

public partial class VeloraViewModel : BaseViewModel
{
    public ObservableCollection<Invoice> Invoices { get; } = new();
    public ObservableCollection<Invoice> FilteredInvoices { get; } = new();

    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private Invoice? _selectedInvoice;
    [ObservableProperty] private double _totalAmount;
    [ObservableProperty] private int _invoiceCount;
    [ObservableProperty] private string _backgroundPath = string.Empty;
    [ObservableProperty] private bool _hasBackground;
    [ObservableProperty] private string _logoPath = string.Empty;
    [ObservableProperty] private bool _hasLogo;
    [ObservableProperty] private string _accentColor = "#20432C";
    [ObservableProperty] private string _lightColor = "#D4E8DD";
    [ObservableProperty] private string _darkColor = "#162F1E";

    [ObservableProperty] private DateTime? _fromDate;
    [ObservableProperty] private DateTime? _toDate;
    [ObservableProperty] private bool _hasNoResults;
    [ObservableProperty] private double _filteredTotal;
    [ObservableProperty] private double _filteredPaid;
    [ObservableProperty] private double _filteredRemaining;
    [ObservableProperty] private double _totalSquareMeters;

    // Capital
    [ObservableProperty] private double _capitalDisplay;
    [ObservableProperty] private bool _isCapitalAddOpen;
    [ObservableProperty] private double _capitalAmount;

    public VeloraViewModel()
    {
        PageTitle = "VELORA - قسم الستائر";
        var now = DateTime.Now;
        FromDate = new DateTime(now.Year, now.Month, 1);
        ToDate = new DateTime(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month));

        _ = LoadSettingsAsync();
        _ = LoadDataAsync();
        CapitalDisplay = new AgencyService().GetVeloraCapital();
    }

    private async Task LoadSettingsAsync()
    {
        var agency = new Services.AgencyService();
        var bgPath = await agency.GetSettingAsync("CurtainPageBackground", "");
        BackgroundPath = bgPath;
        HasBackground = !string.IsNullOrEmpty(bgPath) && System.IO.File.Exists(bgPath);

        var veloraLogo = await agency.GetSettingAsync("CurtainDeptLogo", "");
        LogoPath = veloraLogo;
        HasLogo = !string.IsNullOrEmpty(veloraLogo) && System.IO.File.Exists(veloraLogo);
        ThemeManager.UpdateCurtainDeptLogoPath(veloraLogo);
    }

    partial void OnSearchTextChanged(string value) => FilterInvoices();

    [RelayCommand]
    private async Task LoadDataAsync()
    {
        IsLoading = true;
        try
        {
            using var db = new AppDbContext();
            var list = await db.Invoices
                .Where(i => i.IsCurtainInvoice)
                .Include(i => i.Client)
                .Include(i => i.User)
                .Include(i => i.InvoiceItems)
                    .ThenInclude(ii => ii.Product)
                .OrderByDescending(i => i.CreatedAt)
                .ToListAsync();

            Invoices.Clear();
            foreach (var inv in list) Invoices.Add(inv);

            FilterInvoices();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في تحميل بيانات VELORA:\n{ex.Message}", "خطأ", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally { IsLoading = false; }
    }

    private void FilterInvoices()
    {
        var query = Invoices.AsEnumerable();

        var st = SearchText?.Trim() ?? "";
        if (!string.IsNullOrWhiteSpace(st))
            query = query.Where(i =>
                i.InvoiceNumber.Contains(st, StringComparison.OrdinalIgnoreCase) ||
                (i.Client?.Name?.Contains(st, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (i.InvoiceItems != null && i.InvoiceItems.Any(ii =>
                    ii.Product != null && ii.Product.Name.Contains(st, StringComparison.OrdinalIgnoreCase))));

        if (FromDate.HasValue)
            query = query.Where(i => i.CreatedAt.Date >= FromDate.Value.Date);

        if (ToDate.HasValue)
            query = query.Where(i => i.CreatedAt.Date <= ToDate.Value.Date);

        var filtered = query.OrderByDescending(i => i.CreatedAt).ToList();

        FilteredInvoices.Clear();
        foreach (var inv in filtered)
            FilteredInvoices.Add(inv);

        InvoiceCount = filtered.Count;
        TotalAmount = filtered.Sum(i => i.Total);
        FilteredTotal = filtered.Sum(i => i.Total);
        FilteredPaid = filtered.Sum(i => i.PaidAmount);
        FilteredRemaining = filtered.Sum(i => i.RemainingAmount);
        TotalSquareMeters = (double)filtered
            .SelectMany(i => i.InvoiceItems ?? Enumerable.Empty<InvoiceItem>())
            .Where(ii => ii.IsCurtain)
            .Sum(ii => ii.TotalSquareMeters ?? 0);
        HasNoResults = filtered.Count == 0 && !string.IsNullOrWhiteSpace(st);
    }

    [RelayCommand]
    private void SearchByDate()
    {
        if (FromDate.HasValue && ToDate.HasValue && ToDate.Value.Date < FromDate.Value.Date)
        {
            System.Windows.MessageBox.Show("تاريخ 'إلى' لا يمكن أن يكون أقدم من تاريخ 'من'", "خطأ",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }
        FilterInvoices();
    }

    [RelayCommand]
    private void ResetFilter()
    {
        var now = DateTime.Now;
        FromDate = new DateTime(now.Year, now.Month, 1);
        ToDate = new DateTime(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month));
        SearchText = string.Empty;
        FilterInvoices();
    }

    [RelayCommand]
    private void ChangeLogo()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "صور|*.jpg;*.jpeg;*.png;*.webp",
            Title = "اختر شعار VELORA"
        };
        if (dialog.ShowDialog() == true)
        {
            var destDir = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "EzzAgencyPOS", "Assets", "User");
            System.IO.Directory.CreateDirectory(destDir);
            var ext = System.IO.Path.GetExtension(dialog.FileName);
            var destFile = System.IO.Path.Combine(destDir, $"velora_logo{ext}");
            try
            {
                System.IO.File.Copy(dialog.FileName, destFile, true);
                LogoPath = destFile;
                HasLogo = true;
                new Services.AgencyService().SaveSetting("CurtainDeptLogo", destFile);
                ThemeManager.UpdateCurtainDeptLogoPath(destFile);
            }
            catch { }
        }
    }

    [RelayCommand]
    private void ViewDetails(Invoice? invoice)
    {
        if (invoice == null) return;
        using var db = new AppDbContext();
        var full = db.Invoices
            .Include(i => i.Client)
            .Include(i => i.InvoiceItems)
                .ThenInclude(ii => ii.Product)
            .AsNoTracking()
            .FirstOrDefault(i => i.Id == invoice.Id);
        if (full != null)
        {
            var win = new Views.InvoiceDetailsWindow(full);
            win.ShowDialog();
        }
    }

    [RelayCommand]
    private void ExportPdf(Invoice? invoice)
    {
        if (invoice == null)
        {
            System.Windows.MessageBox.Show("الرجاء تحديد فاتورة أولاً", "تنبيه");
            return;
        }
        try
        {
            var svc = new Services.PrintService();
            var path = svc.GenerateInvoicePdf(invoice.Id);
            if (string.IsNullOrEmpty(path))
            {
                System.Windows.MessageBox.Show("فشل إنشاء ملف PDF - لم يتم إنشاء الملف", "خطأ");
                return;
            }
            if (!System.IO.File.Exists(path))
            {
                System.Windows.MessageBox.Show($"الملف لم يتم إنشاؤه في المسار:\n{path}", "خطأ");
                return;
            }
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true
            };
            System.Diagnostics.Process.Start(psi);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في إنشاء ملف PDF:\n{ex.GetType().Name}: {ex.Message}", "خطأ",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    // Capital
    [RelayCommand]
    private void OpenCapitalAdd()
    {
        CapitalAmount = 0;
        IsCapitalAddOpen = true;
    }

    [RelayCommand]
    private void ConfirmCapitalAdd()
    {
        if (CapitalAmount == 0)
        {
            System.Windows.MessageBox.Show("الرجاء إدخال مبلغ صحيح", "تنبيه",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }

        try
        {
            var svc = new AgencyService();
            var current = svc.GetVeloraCapital();
            var newBalance = current + CapitalAmount;

            if (newBalance < 0)
            {
                var confirm = System.Windows.MessageBox.Show(
                    "تحذير: ستكون النتيجة رصيداً سالباً. هل تريد المتابعة؟",
                    "تأكيد",
                    System.Windows.MessageBoxButton.YesNo,
                    System.Windows.MessageBoxImage.Warning);
                if (confirm != System.Windows.MessageBoxResult.Yes) return;
            }

            svc.SetVeloraCapital(newBalance);

            var label = CapitalAmount > 0 ? "Capital Added" : "Capital Withdrawn";
            var type = CapitalAmount > 0 ? "in" : "out";
            TreasuryService.RecordTransaction(type, "VeloraCapital", Math.Abs(CapitalAmount),
                $"{label}: VELORA Dept - {Math.Abs(CapitalAmount):N2}");
            IsCapitalAddOpen = false;
            CapitalDisplay = svc.GetVeloraCapital();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ: {ex.Message}", "خطأ",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void CancelCapitalAdd()
    {
        IsCapitalAddOpen = false;
    }
}
