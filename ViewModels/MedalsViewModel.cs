using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using EzzAgencyPOS.Data;
using EzzAgencyPOS.Messages;
using EzzAgencyPOS.Models;
using EzzAgencyPOS.Services;
using Microsoft.EntityFrameworkCore;

namespace EzzAgencyPOS.ViewModels;

public partial class MedalsViewModel : BaseViewModel
{
    public ObservableCollection<Invoice> Invoices { get; } = new();
    public ObservableCollection<Invoice> FilteredInvoices { get; } = new();
    public ObservableCollection<InvoiceItem> SelectedInvoiceItems { get; } = new();

    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private Invoice? _selectedInvoice;
    [ObservableProperty] private double _totalRevenue;
    [ObservableProperty] private int _invoiceCount;

    // Detail pane
    [ObservableProperty] private bool _isDetailPaneVisible;
    [ObservableProperty] private double _detailSubtotal;
    [ObservableProperty] private double _detailServicePrice;
    [ObservableProperty] private double _detailOperatingExpenses;
    [ObservableProperty] private string _detailOperatingExpenseDescription = string.Empty;
    [ObservableProperty] private double _detailTotal;
    [ObservableProperty] private double _detailPaid;
    [ObservableProperty] private double _detailRemaining;
    [ObservableProperty] private string _detailClientName = string.Empty;
    [ObservableProperty] private string _detailClientPhone = string.Empty;
    [ObservableProperty] private string _detailDate = string.Empty;

    // Payment update dialog
    [ObservableProperty] private bool _isPaymentDialogOpen;
    [ObservableProperty] private double _paymentAmount;

    [ObservableProperty] private DateTime _startDate = new(DateTime.Now.Year, DateTime.Now.Month, 1);
    [ObservableProperty] private DateTime _endDate = DateTime.Now.Date;
    [ObservableProperty] private double _filteredTotal;
    [ObservableProperty] private double _filteredPaid;
    [ObservableProperty] private double _filteredRemaining;
    [ObservableProperty] private bool _hasNoResults;

    // Capital
    [ObservableProperty] private double _capitalDisplay;
    [ObservableProperty] private bool _isCapitalAddOpen;
    [ObservableProperty] private double _capitalAmount;

    public MedalsViewModel()
    {
        PageTitle = "الميداليات - قسم الميداليات";

        WeakReferenceMessenger.Default.Register<InvoiceUpdateMessage>(this, async (r, m) =>
        {
            await LoadDataAsync();
            CapitalDisplay = new AgencyService().GetMedalsCapital();
        });

        _ = LoadDataAsync();
        CapitalDisplay = new AgencyService().GetMedalsCapital();
    }

    partial void OnSearchTextChanged(string value) => FilterInvoices();

    partial void OnSelectedInvoiceChanged(Invoice? value)
    {
        if (value == null)
        {
            IsDetailPaneVisible = false;
            SelectedInvoiceItems.Clear();
            return;
        }

        SelectedInvoiceItems.Clear();
        if (value.InvoiceItems != null)
            foreach (var item in value.InvoiceItems.OrderBy(ii => ii.Id))
                SelectedInvoiceItems.Add(item);

        DetailSubtotal = value.Subtotal;
        DetailServicePrice = value.ServicePrice;
        DetailOperatingExpenses = value.OperatingExpenses;
        DetailOperatingExpenseDescription = value.OperatingExpenseDescription ?? "";
        DetailTotal = value.Total;
        DetailPaid = value.PaidAmount;
        DetailRemaining = value.RemainingAmount;
        DetailClientName = value.Client?.Name ?? "";
        DetailClientPhone = value.Client?.Phone ?? "";
        DetailDate = value.CreatedAt.ToString("yyyy/MM/dd HH:mm");
        IsDetailPaneVisible = true;
    }

    [RelayCommand]
    private async Task LoadDataAsync()
    {
        IsLoading = true;
        try
        {
            using var db = new AppDbContext();
            var list = await db.Invoices
                .Where(i => i.IsMedalInvoice)
                .Include(i => i.Client)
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
            System.Windows.MessageBox.Show($"خطأ في تحميل بيانات الميداليات:\n{ex.Message}", "خطأ", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally { IsLoading = false; }
    }

    [RelayCommand]
    private void SearchByDate()
    {
        if (EndDate < StartDate)
        {
            System.Windows.MessageBox.Show("تاريخ البداية يجب أن يكون قبل تاريخ النهاية", "تنبيه",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }
        FilterInvoices();
    }

    [RelayCommand]
    private void ResetFilter()
    {
        StartDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
        EndDate = DateTime.Now.Date;
        SearchText = string.Empty;
        FilterInvoices();
    }

    private void FilterInvoices()
    {
        var query = Invoices.AsEnumerable();

        var st = SearchText?.Trim() ?? "";
        if (!string.IsNullOrWhiteSpace(st))
        {
            query = query.Where(i =>
                i.InvoiceNumber.Contains(st, StringComparison.OrdinalIgnoreCase) ||
                (i.Client?.Name?.Contains(st, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (i.InvoiceItems != null && i.InvoiceItems.Any(ii =>
                    ii.Product != null && ii.Product.Name.Contains(st, StringComparison.OrdinalIgnoreCase))));
        }

        query = query.Where(i => i.CreatedAt.Date >= StartDate.Date && i.CreatedAt.Date <= EndDate.Date);

        var filtered = query.OrderByDescending(i => i.CreatedAt).ToList();

        FilteredInvoices.Clear();
        foreach (var inv in filtered)
            FilteredInvoices.Add(inv);

        InvoiceCount = filtered.Count;
        TotalRevenue = filtered.Sum(i => i.Total);
        FilteredTotal = filtered.Sum(i => i.Total);
        FilteredPaid = filtered.Sum(i => i.PaidAmount);
        FilteredRemaining = filtered.Sum(i => i.RemainingAmount);
        HasNoResults = FilteredInvoices.Count == 0 && !string.IsNullOrWhiteSpace(st);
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
        if (invoice == null) return;
        var path = new Services.PrintService().GenerateInvoicePdf(invoice.Id);
        if (!string.IsNullOrEmpty(path))
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true
            });
        }
    }

    [RelayCommand]
    private void SendWhatsApp(Invoice? invoice)
    {
        if (invoice?.Client == null || string.IsNullOrWhiteSpace(invoice.Client.Phone)) return;
        var cleanNumber = new string(invoice.Client.Phone.Where(char.IsDigit).ToArray());
        if (string.IsNullOrWhiteSpace(cleanNumber)) return;
        if (cleanNumber.StartsWith("0"))
            cleanNumber = "20" + cleanNumber.Substring(1);

        var items = invoice.InvoiceItems?
            .Select((ii, idx) => $"{idx + 1}. {ii.Product?.Name ?? ""} | ({ii.Quantity}×) {ii.UnitPrice:N2} ج = {ii.Total:N2} ج")
            .ToList() ?? new List<string>();

        var msg = $"🏅 Ezz Agency - الميداليات\n";
        msg += $"━━━━━━━━━━━━━━━━━━━━\n";
        msg += $"📄 فاتورة رقم: {invoice.InvoiceNumber}\n";
        msg += $"📅 التاريخ: {invoice.CreatedAt:yyyy/MM/dd HH:mm}\n";
        msg += $"👤 العميل: {invoice.Client.Name}\n\n";
        msg += "المنتجات:\n";
        msg += string.Join("\n", items);
        msg += $"\n━━━━━━━━━━━━━━━━━━━━\n";
        msg += $"💰 الإجمالي: {invoice.Total:N2} ج\n";
        msg += $"\nشكراً لتعاملكم مع Ezz 🚀";

        var url = $"https://wa.me/{cleanNumber}?text={Uri.EscapeDataString(msg)}";
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = url,
            UseShellExecute = true
        });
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
            var current = svc.GetMedalsCapital();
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

            svc.SetMedalsCapital(newBalance);

            var label = CapitalAmount > 0 ? "Capital Added" : "Capital Withdrawn";
            var type = CapitalAmount > 0 ? "in" : "out";
            TreasuryService.RecordTransaction(type, "MedalsCapital", Math.Abs(CapitalAmount),
                $"{label}: Medals Dept - {Math.Abs(CapitalAmount):N2}");
            IsCapitalAddOpen = false;
            CapitalDisplay = svc.GetMedalsCapital();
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

    // Payment Update
    [RelayCommand]
    private void OpenPaymentDialog()
    {
        if (SelectedInvoice == null) return;
        PaymentAmount = SelectedInvoice.RemainingAmount;
        IsPaymentDialogOpen = true;
    }

    [RelayCommand]
    private async Task ConfirmPayment()
    {
        if (SelectedInvoice == null || PaymentAmount <= 0) return;

        try
        {
            using var db = new AppDbContext();
            var invoice = await db.Invoices.FindAsync(SelectedInvoice.Id);
            if (invoice == null) return;

            invoice.PaidAmount += PaymentAmount;
            await db.SaveChangesAsync();

            TreasuryService.RecordTransaction("in", "Medal", PaymentAmount,
                $"Medal invoice #{invoice.InvoiceNumber} payment update: +{PaymentAmount:N2}");

            IsPaymentDialogOpen = false;
            await LoadDataAsync();

            System.Windows.MessageBox.Show($"تم تحديث الدفعة بنجاح\nالمدفوع: {invoice.PaidAmount:N2}\nالمتبقي: {invoice.RemainingAmount:N2}",
                "نجاح", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في تحديث الدفعة:\n{ex.Message}", "خطأ",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void CancelPayment()
    {
        IsPaymentDialogOpen = false;
    }
}
