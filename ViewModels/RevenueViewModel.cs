using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using EzzAgencyPOS.Data;
using EzzAgencyPOS.Messages;
using EzzAgencyPOS.Services;
using EzzAgencyPOS.Models;
using Microsoft.EntityFrameworkCore;

namespace EzzAgencyPOS.ViewModels;

public partial class RevenueViewModel : BaseViewModel
{
    [ObservableProperty] private string _period = "monthly";
    [ObservableProperty] private double _totalRevenue;
    [ObservableProperty] private double _totalProfit;
    [ObservableProperty] private double _totalExpenses;
    [ObservableProperty] private double _netProfit;
    [ObservableProperty] private int _totalInvoices;
    [ObservableProperty] private string _netProfitForeground = "#4CAF50";

    // All-time summary (unfiltered)
    [ObservableProperty] private double _totalRevenueAll;
    [ObservableProperty] private double _totalPaidAll;
    [ObservableProperty] private double _totalRemainingAll;
    [ObservableProperty] private int _totalInvoiceCountAll;

    // Treasury
    [ObservableProperty] private double _currentBalance;
    [ObservableProperty] private bool _isManualAddOpen;
    [ObservableProperty] private double _manualAmount;
    [ObservableProperty] private string _manualDescription = string.Empty;
    [ObservableProperty] private string _balanceForeground = "#4CAF50";

    // Agency Main Capital (independent)
    [ObservableProperty] private double _agencyMainCapital;
    [ObservableProperty] private bool _isAgencyMainCapitalAddOpen;
    [ObservableProperty] private double _agencyMainCapitalAmount;

    // Balance Sheet boxes
    [ObservableProperty] private double _totalCash;
    [ObservableProperty] private double _customerIndebtedness;
    [ObservableProperty] private double _supplierDues;
    [ObservableProperty] private double _monthlyObligations;
    [ObservableProperty] private double _actualBalance;
    [ObservableProperty] private string _actualBalanceForeground = "#4CAF50";

    public ObservableCollection<TreasuryTransaction> TreasuryTransactions { get; } = new();

    public RevenueViewModel()
    {
        PageTitle = "واردات الخزينة";
        WeakReferenceMessenger.Default.Register<ExpenseUpdateMessage>(this, async (r, m) =>
        {
            await LoadDataAsync();
        });
        WeakReferenceMessenger.Default.Register<InvoiceUpdateMessage>(this, async (r, m) =>
        {
            await LoadDataAsync();
        });
        WeakReferenceMessenger.Default.Register<TreasuryUpdateMessage>(this, async (r, m) =>
        {
            await LoadTreasuryAsync();
        });
        _ = LoadDataAsync();
    }

    partial void OnPeriodChanged(string value) => _ = LoadDataAsync();

    private async Task LoadTreasuryAsync()
    {
        await Task.Run(() =>
        {
            CurrentBalance = TreasuryService.GetBalance();
            BalanceForeground = CurrentBalance >= 0 ? "#4CAF50" : "#F44336";

            var list = TreasuryService.GetRecentTransactions(50);
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                TreasuryTransactions.Clear();
                foreach (var t in list)
                    TreasuryTransactions.Add(t);
            });
        });
    }

    private async Task LoadDataAsync()
    {
        IsLoading = true;
        try
        {
            using var db = new AppDbContext();
            DateTime fromDate;
            var now = DateTime.Now;

            switch (Period)
            {
                case "daily":
                    fromDate = now.Date;
                    break;
                case "weekly":
                    fromDate = now.AddDays(-7);
                    break;
                case "monthly":
                    fromDate = new DateTime(now.Year, now.Month, 1);
                    break;
                case "yearly":
                    fromDate = new DateTime(now.Year, 1, 1);
                    break;
                default:
                    fromDate = new DateTime(now.Year, now.Month, 1);
                    break;
            }

            var invoices = await db.Invoices.Where(i => i.CreatedAt >= fromDate && i.Status != "refunded").ToListAsync();
            TotalRevenue = invoices.Sum(i => i.Total);
            TotalProfit = invoices.Sum(i => (i.Total - i.Subtotal * 0.7));
            TotalInvoices = invoices.Count;

            TotalExpenses = await db.Expenses.Where(e => e.ExpenseDate >= fromDate).SumAsync(e => (double?)e.Amount) ?? 0;
            NetProfit = TotalRevenue - TotalExpenses;
            NetProfitForeground = NetProfit >= 0 ? "#4CAF50" : "#F44336";

            // All-time totals (unfiltered by period)
            TotalRevenueAll = await db.Invoices.SumAsync(i => (double?)i.Total) ?? 0;
            TotalPaidAll = await db.Invoices.SumAsync(i => (double?)i.PaidAmount) ?? 0;
            TotalRemainingAll = TotalRevenueAll - TotalPaidAll;
            TotalInvoiceCountAll = await db.Invoices.CountAsync();

            // Agency Main Capital (from Settings, independent)
            var svc = new AgencyService();
            AgencyMainCapital = svc.GetAgencyMainCapital();

            // Cash = invoice payments + manual cash entries
            var cashFromInvoices = await db.Invoices
                .Where(i => i.Status != "refunded")
                .SumAsync(i => (double?)i.PaidAmount) ?? 0;

            var manualCashIn = await db.TreasuryTransactions
                .Where(t => t.Type == "in" && t.Category == "Manual")
                .SumAsync(t => (double?)t.Amount) ?? 0;
            var manualCashOut = await db.TreasuryTransactions
                .Where(t => t.Type == "out" && t.Category == "Manual")
                .SumAsync(t => (double?)t.Amount) ?? 0;
            var manualCash = manualCashIn - manualCashOut;

            TotalCash = cashFromInvoices + manualCash;

            // Customer Indebtedness = total remaining on invoices
            CustomerIndebtedness = await db.Invoices
                .Where(i => i.Status != "refunded")
                .SumAsync(i => (double?)(i.Total - i.PaidAmount)) ?? 0;

            // Supplier Dues = total remaining on purchase orders
            SupplierDues = await db.PurchaseOrders
                .SumAsync(po => (double?)(po.Total - po.PaidAmount)) ?? 0;

            // Monthly Liabilities = ALL expenses for the selected period (confirmed + unconfirmed)
            MonthlyObligations = await db.Expenses
                .Where(e => e.ExpenseDate >= fromDate)
                .SumAsync(e => (double?)e.Amount) ?? 0;

            // Confirmed expenses = only physically disbursed (deducted from Actual Balance)
            var confirmedExpenses = await db.Expenses
                .Where(e => e.IsConfirmed)
                .SumAsync(e => (double?)e.Amount) ?? 0;

            // Master formula: (Cash + Customer Indebtedness) - (Supplier Dues + Confirmed Expenses)
            // Unconfirmed liabilities are visible in MonthlyObligations but NOT deducted
            ActualBalance = (TotalCash + CustomerIndebtedness) - (SupplierDues + confirmedExpenses);
            ActualBalanceForeground = ActualBalance >= 0 ? "#4CAF50" : "#F44336";
        }
        catch
        {
        }
        finally { IsLoading = false; }

        await LoadTreasuryAsync();
    }

    // Manual cash deposit
    [RelayCommand]
    private void OpenManualAdd()
    {
        ManualAmount = 0;
        ManualDescription = string.Empty;
        IsManualAddOpen = true;
    }

    [RelayCommand]
    private void ConfirmManualAdd()
    {
        if (ManualAmount == 0)
        {
            System.Windows.MessageBox.Show("الرجاء إدخال مبلغ صحيح", "تنبيه",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }

        try
        {
            var note = string.IsNullOrWhiteSpace(ManualDescription) ? "بدون ملاحظات" : ManualDescription;
            var label = ManualAmount > 0 ? "Manual Entry" : "Manual Withdrawal";
            var type = ManualAmount > 0 ? "in" : "out";
            TreasuryService.RecordTransaction(type, "Manual", Math.Abs(ManualAmount),
                $"{label}: {Math.Abs(ManualAmount):N2} - {note}");

            IsManualAddOpen = false;
            _ = LoadDataAsync();
            var msg = ManualAmount > 0 ? "تم إضافة النقدية بنجاح" : "تم سحب النقدية بنجاح";
            System.Windows.MessageBox.Show(msg, "نجاح",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ: {ex.Message}", "خطأ",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void CancelManualAdd()
    {
        IsManualAddOpen = false;
    }

    // Agency Main Capital
    [RelayCommand]
    private void OpenAgencyMainCapitalAdd()
    {
        AgencyMainCapitalAmount = 0;
        IsAgencyMainCapitalAddOpen = true;
    }

    [RelayCommand]
    private void ConfirmAgencyMainCapitalAdd()
    {
        if (AgencyMainCapitalAmount == 0)
        {
            System.Windows.MessageBox.Show("الرجاء إدخال مبلغ صحيح", "تنبيه",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }

        try
        {
            var svc = new AgencyService();
            var current = svc.GetAgencyMainCapital();
            var newBalance = current + AgencyMainCapitalAmount;

            if (newBalance < 0)
            {
                var confirm = System.Windows.MessageBox.Show(
                    "تحذير: ستكون النتيجة رصيداً سالباً. هل تريد المتابعة؟",
                    "تأكيد",
                    System.Windows.MessageBoxButton.YesNo,
                    System.Windows.MessageBoxImage.Warning);
                if (confirm != System.Windows.MessageBoxResult.Yes) return;
            }

            svc.SetAgencyMainCapital(newBalance);

            var label = AgencyMainCapitalAmount > 0 ? "Capital Added" : "Capital Withdrawn";
            var type = AgencyMainCapitalAmount > 0 ? "in" : "out";
            TreasuryService.RecordTransaction(type, "AgencyMainCapital", Math.Abs(AgencyMainCapitalAmount),
                $"{label}: Ezz Agency Main - {Math.Abs(AgencyMainCapitalAmount):N2}");
            IsAgencyMainCapitalAddOpen = false;
            _ = LoadDataAsync();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ: {ex.Message}", "خطأ",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void CancelAgencyMainCapitalAdd()
    {
        IsAgencyMainCapitalAddOpen = false;
    }
}
