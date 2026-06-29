using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using EzzAgencyPOS.Data;
using EzzAgencyPOS.Helpers;
using EzzAgencyPOS.Messages;
using EzzAgencyPOS.Models;
using EzzAgencyPOS.Services;
using Microsoft.EntityFrameworkCore;

namespace EzzAgencyPOS.ViewModels;

public partial class AccountsViewModel : BaseViewModel
{
    [ObservableProperty] private Invoice? _selectedInvoice;
    [ObservableProperty] private string _supplierName = string.Empty;
    [ObservableProperty] private double _supplierCost;
    [ObservableProperty] private double _accountOperatingCost;
    [ObservableProperty] private string _accountOperatingDescription = string.Empty;
    [ObservableProperty] private double _profit;
    [ObservableProperty] private bool _isProfitPositive;
    [ObservableProperty] private bool _isOperatingDialogOpen;
    [ObservableProperty] private string _operatingAmountText = string.Empty;
    [ObservableProperty] private string _operatingDescription = string.Empty;
    [ObservableProperty] private double _totalSales;
    [ObservableProperty] private double _totalCosts;
    [ObservableProperty] private double _totalNetProfit;
    [ObservableProperty] private bool _isLoading;

    public ObservableCollection<Invoice> WithdrawnInvoices { get; } = new();

    public AccountsViewModel()
    {
        PageTitle = "الحسابات - تحليل الأرباح";
        _ = LoadDataAsync();
    }

    partial void OnSelectedInvoiceChanged(Invoice? value)
    {
        if (value != null)
        {
            SupplierName = value.SupplierName ?? string.Empty;
            SupplierCost = value.SupplierCost;
            AccountOperatingCost = value.AccountOperatingCost;
            AccountOperatingDescription = value.AccountOperatingDescription ?? string.Empty;
            RecalculateProfit();
        }
        else
        {
            SupplierName = string.Empty;
            SupplierCost = 0;
            AccountOperatingCost = 0;
            AccountOperatingDescription = string.Empty;
            Profit = 0;
            IsProfitPositive = true;
        }
    }

    partial void OnSupplierCostChanged(double value) => RecalculateProfit();
    partial void OnAccountOperatingCostChanged(double value) => RecalculateProfit();

    private void RecalculateProfit()
    {
        if (SelectedInvoice == null)
        {
            Profit = 0;
            IsProfitPositive = true;
            return;
        }
        var total = SelectedInvoice.Total;
        var costs = SupplierCost + AccountOperatingCost;
        Profit = total - costs;
        IsProfitPositive = Profit >= 0;
    }

    [RelayCommand]
    private async Task LoadDataAsync()
    {
        IsLoading = true;
        try
        {
            using var db = new AppDbContext();
            var list = await db.Invoices
                .Include(i => i.Client)
                .Where(i => i.IsWithdrawn)
                .OrderByDescending(i => i.CreatedAt)
                .ToListAsync();

            Application.Current.Dispatcher.Invoke(() =>
            {
                WithdrawnInvoices.Clear();
                foreach (var inv in list) WithdrawnInvoices.Add(inv);
            });

            UpdateSummary();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في تحميل الفواتير المسحوبة:\n{ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void UpdateSummary()
    {
        TotalSales = WithdrawnInvoices.Sum(i => i.Total);
        TotalCosts = WithdrawnInvoices.Sum(i => i.SupplierCost + i.AccountOperatingCost);
        TotalNetProfit = TotalSales - TotalCosts;
    }

    [RelayCommand]
    private async Task UpdateSupplierCostsAsync()
    {
        if (SelectedInvoice == null)
        {
            System.Windows.MessageBox.Show("الرجاء تحديد فاتورة أولاً.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (SupplierCost < 0)
        {
            System.Windows.MessageBox.Show("سعر التوريد لا يمكن أن يكون سالباً.", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        try
        {
            using var db = new AppDbContext();
            var inv = await db.Invoices.FindAsync(SelectedInvoice.Id);
            if (inv == null) return;

            inv.SupplierName = SupplierName;
            inv.SupplierCost = SupplierCost;
            inv.AccountOperatingCost = AccountOperatingCost;
            inv.AccountOperatingDescription = AccountOperatingDescription;
            await db.SaveChangesAsync();

            // Record treasury outflow for supplier + operating costs
            var totalCost = SupplierCost + AccountOperatingCost;
            if (totalCost > 0)
            {
                try
                {
                    TreasuryService.RecordTransaction("out", "تكاليف محاسبية", totalCost,
                        $"فاتورة #{inv.InvoiceNumber} - مورد: {SupplierName}");
                }
                catch (InvalidOperationException ex)
                {
                    System.Windows.MessageBox.Show(ex.Message, "تحذير الخزينة", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }

            WeakReferenceMessenger.Default.Send(new InvoiceUpdateMessage());

            // Update the local list
            await LoadDataAsync();
            OnSelectedInvoiceChanged(SelectedInvoice);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في حفظ التكاليف:\n{ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void OpenOperatingDialog()
    {
        if (SelectedInvoice == null)
        {
            System.Windows.MessageBox.Show("الرجاء تحديد فاتورة أولاً.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        OperatingAmountText = AccountOperatingCost > 0 ? AccountOperatingCost.ToString("F2") : string.Empty;
        OperatingDescription = AccountOperatingDescription;
        IsOperatingDialogOpen = true;
    }

    [RelayCommand]
    private void SaveOperatingExpense()
    {
        if (string.IsNullOrWhiteSpace(OperatingDescription))
        {
            System.Windows.MessageBox.Show("الرجاء إدخال وصف المصاريف التشغيلية.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!double.TryParse(OperatingAmountText, out var amount) || amount < 0)
        {
            System.Windows.MessageBox.Show("الرجاء إدخال مبلغ صحيح للمصاريف.", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        AccountOperatingCost = amount;
        AccountOperatingDescription = OperatingDescription;
        IsOperatingDialogOpen = false;
        RecalculateProfit();
    }

    [RelayCommand]
    private void CancelOperatingDialog()
    {
        IsOperatingDialogOpen = false;
    }
}
