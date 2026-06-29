using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using EzzAgencyPOS.Data;
using EzzAgencyPOS.Helpers;
using EzzAgencyPOS.Messages;
using EzzAgencyPOS.Models;
using Microsoft.EntityFrameworkCore;

namespace EzzAgencyPOS.ViewModels;

public partial class InvoicesViewModel : BaseViewModel
{
    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private Invoice? _selectedInvoice;
    [ObservableProperty] private double _totalAmount;
    [ObservableProperty] private int _invoiceCount;
    [ObservableProperty] private double _remainingBalance;
    [ObservableProperty] private bool _isDetailsOpen;
    [ObservableProperty] private bool _hasNoResults;

    public bool IsAdmin => CurrentUser.IsAdmin;

    public event Action<string>? NavigateToRequested;

    public ObservableCollection<Invoice> Invoices { get; } = new();
    public ObservableCollection<Invoice> FilteredInvoices { get; } = new();
    public ObservableCollection<InvoiceItem> InvoiceItems { get; } = new();

    public InvoicesViewModel()
    {
        PageTitle = "الفواتير";
        _ = LoadDataAsync();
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
                .Include(i => i.Client)
                .Include(i => i.User)
                .Include(i => i.InvoiceItems)
                    .ThenInclude(ii => ii.Product)
                .OrderByDescending(i => i.CreatedAt)
                .ToListAsync();

            Application.Current.Dispatcher.Invoke(() =>
            {
                Invoices.Clear();
                foreach (var inv in list) Invoices.Add(inv);
            });

            FilterInvoices();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في تحميل الفواتير:\n{ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void FilterInvoices()
    {
        FilteredInvoices.Clear();

        var st = SearchText?.Trim() ?? "";
        IEnumerable<Invoice> filtered;
        if (string.IsNullOrWhiteSpace(st))
        {
            filtered = Invoices;
        }
        else
        {
            filtered = Invoices.Where(i =>
                i.InvoiceNumber.Contains(st, StringComparison.OrdinalIgnoreCase) ||
                (i.Client?.Name?.Contains(st, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (i.InvoiceItems != null && i.InvoiceItems.Any(ii =>
                    ii.Product != null && ii.Product.Name.Contains(st, StringComparison.OrdinalIgnoreCase))));
        }

        foreach (var invoice in filtered)
            FilteredInvoices.Add(invoice);

        HasNoResults = FilteredInvoices.Count == 0 && !string.IsNullOrWhiteSpace(st);
        UpdateSummary();
    }

    private void UpdateSummary()
    {
        InvoiceCount = FilteredInvoices.Count;
        TotalAmount = FilteredInvoices.Sum(i => i.Total);
        RemainingBalance = FilteredInvoices.Sum(i => i.RemainingAmount);
    }

    [RelayCommand]
    private async Task ShowDetailsAsync(Invoice? invoice)
    {
        if (invoice == null) return;
        SelectedInvoice = invoice;
        InvoiceItems.Clear();
        try
        {
            using var db = new AppDbContext();
            var items = await db.InvoiceItems
                .Where(ii => ii.InvoiceId == invoice.Id)
                .Include(ii => ii.Product)
                .ToListAsync();
            foreach (var item in items)
                InvoiceItems.Add(item);
        }
        catch
        {
        }
        IsDetailsOpen = true;
    }

    [RelayCommand]
    private void CloseDetails() => IsDetailsOpen = false;

    [RelayCommand]
    private void PrintInvoice(Invoice? invoice)
    {
        if (invoice == null) return;
        try
        {
            new Services.PrintService().PrintInvoice(invoice.Id);
        }
        catch (Exception ex) { System.Windows.MessageBox.Show($"حدث خطأ أثناء الطباعة:\n{ex.Message}"); }
    }

    [RelayCommand]
    private async Task DeleteInvoiceAsync(Invoice? invoice)
    {
        if (invoice == null) return;
        if (!CurrentUser.IsAdmin)
        {
            System.Windows.MessageBox.Show("غير مصرح لك بحذف الفواتير. هذه الميزة متاحة فقط للمدير.", "رفض الوصول", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }

        var result = System.Windows.MessageBox.Show(
            "هل أنت متأكد من حذف هذه الفاتورة؟ سيتم إعادة المنتجات للمخزون وتعديل كافة الحسابات.",
            "تأكيد الحذف",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes) return;

        try
        {
            using var db = new AppDbContext();
            await using var tx = await db.Database.BeginTransactionAsync();

            var inv = await db.Invoices
                .Include(i => i.InvoiceItems)
                    .ThenInclude(ii => ii.Product)
                .Include(i => i.Client)
                .FirstOrDefaultAsync(i => i.Id == invoice.Id);

            if (inv == null) return;

            // Restore product quantities
            foreach (var item in inv.InvoiceItems)
            {
                if (item.Product != null && item.Product.ProductType != "service")
                    item.Product.Quantity += item.Quantity;
            }

            // Update client accounts
            if (inv.Client != null)
            {
                inv.Client.TotalPurchases -= inv.Total;
            }

            // Delete invoice (cascade deletes InvoiceItems)
            db.Invoices.Remove(inv);

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            new Services.ActivityService().Log(
                CurrentUser.User!.Id,
                "حذف فاتورة",
                $"#{inv.InvoiceNumber} - تم إعادة {inv.InvoiceItems.Count} صنف للمخزون");

            _ = LoadDataAsync();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في حذف الفاتورة:\n{ex.Message}", "خطأ");
        }
    }

    [RelayCommand]
    private async Task WithdrawInvoiceAsync(Invoice? invoice)
    {
        if (invoice == null) return;
        if (!CurrentUser.IsAdmin)
        {
            System.Windows.MessageBox.Show("عذراً، هذه العملية مخصصة للمسؤول فقط", "تنبيه",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        try
        {
            using var db = new AppDbContext();
            var inv = await db.Invoices.FindAsync(invoice.Id);
            if (inv == null) return;
            inv.IsWithdrawn = true;
            await db.SaveChangesAsync();

            WeakReferenceMessenger.Default.Send(new InvoiceUpdateMessage());

            _ = LoadDataAsync();

            NavigateToRequested?.Invoke("Accounts");
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في سحب الفاتورة:\n{ex.Message}", "خطأ");
        }
    }

    [RelayCommand]
    private void ViewDetails(Invoice? invoice)
    {
        if (invoice == null) return;
        try
        {
            using var db = new AppDbContext();
            var fullInvoice = db.Invoices
                .Include(i => i.Client)
                .Include(i => i.InvoiceItems)
                    .ThenInclude(ii => ii.Product)
                .AsNoTracking()
                .FirstOrDefault(i => i.Id == invoice.Id);

            if (fullInvoice == null)
            {
                System.Windows.MessageBox.Show("الفاتورة غير موجودة", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var detailsWindow = new Views.InvoiceDetailsWindow(fullInvoice);
            var mainWin = System.Windows.Application.Current.MainWindow;
            if (mainWin != null && mainWin != detailsWindow)
                detailsWindow.Owner = mainWin;
            detailsWindow.ShowDialog();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في عرض التفاصيل:\n{ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void ExportInvoicesToExcel()
    {
        try { Services.ExcelService.ExportInvoices(FilteredInvoices); }
        catch (Exception ex) { System.Windows.MessageBox.Show($"خطأ في تصدير Excel:\n{ex.Message}", "خطأ"); }
    }
}
