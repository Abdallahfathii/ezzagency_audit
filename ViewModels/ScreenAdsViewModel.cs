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

public partial class ScreenAdsViewModel : BaseViewModel
{
    public ObservableCollection<ScreenContract> Contracts { get; } = new();

    [ObservableProperty] private bool _isAddDialogOpen;
    [ObservableProperty] private bool _isRefundDialogOpen;
    [ObservableProperty] private ScreenContract? _selectedContract;

    // Add Contract fields
    [ObservableProperty] private string _newAdName = string.Empty;
    [ObservableProperty] private string _newCompanyName = string.Empty;
    [ObservableProperty] private string _newPhoneNumber = string.Empty;
    [ObservableProperty] private string _newEmail = string.Empty;
    [ObservableProperty] private DateTime _newStartDate = DateTime.Today;
    [ObservableProperty] private DateTime _newEndDate = DateTime.Today.AddMonths(1);
    [ObservableProperty] private double _newContractTotal;
    [ObservableProperty] private double _newFirstPayment;
    [ObservableProperty] private DateTime? _newNextPaymentDate;

    // Refund fields
    [ObservableProperty] private double _refundAmount;
    [ObservableProperty] private DateTime _refundDate = DateTime.Today;
    [ObservableProperty] private string _refundNotes = string.Empty;

    [ObservableProperty] private double _totalContractsValue;
    [ObservableProperty] private double _totalCollected;
    [ObservableProperty] private double _totalOutstanding;

    // Capital
    [ObservableProperty] private double _screenAdsCapital;
    [ObservableProperty] private bool _isScreenAdsCapitalAddOpen;
    [ObservableProperty] private double _screenAdsCapitalAmount;

    public ScreenAdsViewModel()
    {
        PageTitle = "إعلانات الشاشات";
        _ = LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        IsLoading = true;
        try
        {
            using var db = new AppDbContext();
            var contracts = await db.ScreenContracts
                .Include(c => c.RefundPayments)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            Contracts.Clear();
            foreach (var c in contracts) Contracts.Add(c);

            TotalContractsValue = contracts.Sum(c => c.ContractTotal);
            TotalCollected = contracts.Sum(c => c.TotalPaid);
            TotalOutstanding = contracts.Sum(c => c.RemainingBalance);

            ScreenAdsCapital = new AgencyService().GetScreenAdsCapital();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في تحميل العقود:\n{ex.Message}", "خطأ",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally { IsLoading = false; }
    }

    [RelayCommand]
    private void OpenAddDialog()
    {
        NewAdName = string.Empty;
        NewCompanyName = string.Empty;
        NewPhoneNumber = string.Empty;
        NewEmail = string.Empty;
        NewStartDate = DateTime.Today;
        NewEndDate = DateTime.Today.AddMonths(1);
        NewContractTotal = 0;
        NewFirstPayment = 0;
        NewNextPaymentDate = null;
        IsAddDialogOpen = true;
    }

    [RelayCommand]
    private void ConfirmAdd()
    {
        if (string.IsNullOrWhiteSpace(NewCompanyName))
        {
            System.Windows.MessageBox.Show("الرجاء إدخال اسم الشركة", "تنبيه",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }
        if (NewEndDate <= NewStartDate)
        {
            System.Windows.MessageBox.Show("تاريخ النهاية يجب أن يكون بعد تاريخ البداية", "تنبيه",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }
        if (NewContractTotal <= 0)
        {
            System.Windows.MessageBox.Show("الرجاء إدخال قيمة العقد", "تنبيه",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }

        try
        {
            using var db = new AppDbContext();
            var contract = new ScreenContract
            {
                AdName = NewAdName,
                CompanyName = NewCompanyName,
                PhoneNumber = NewPhoneNumber,
                Email = NewEmail,
                StartDate = NewStartDate,
                EndDate = NewEndDate,
                ContractTotal = NewContractTotal,
                FirstPayment = NewFirstPayment,
                NextPaymentDate = NewNextPaymentDate,
                CreatedAt = DateTime.Now
            };
            db.ScreenContracts.Add(contract);
            db.SaveChanges();

            if (NewFirstPayment > 0)
            {
                try
                {
                    TreasuryService.RecordTransaction("in", "ScreenAd", NewFirstPayment,
                        $"إعلان شاشات - الدفعة الأولى: {NewFirstPayment:N2} من {NewCompanyName}");
                }
                catch (Exception tex)
                {
                    System.Windows.MessageBox.Show($"تحذير: {tex.Message}", "الخزينة",
                        System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                }
            }

            IsAddDialogOpen = false;
            _ = LoadDataAsync();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ: {ex.Message}", "خطأ",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void CancelAdd()
    {
        IsAddDialogOpen = false;
    }

    [RelayCommand]
    private void OpenRefundDialog(ScreenContract? contract)
    {
        if (contract == null) return;
        SelectedContract = contract;
        RefundAmount = 0;
        RefundDate = DateTime.Today;
        RefundNotes = string.Empty;
        IsRefundDialogOpen = true;
    }

    [RelayCommand]
    private void ConfirmRefund()
    {
        if (SelectedContract == null) return;
        if (RefundAmount <= 0)
        {
            System.Windows.MessageBox.Show("الرجاء إدخال مبلغ صحيح", "تنبيه",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }

        try
        {
            using var db = new AppDbContext();
            var refund = new RefundPayment
            {
                ScreenContractId = SelectedContract.Id,
                Amount = RefundAmount,
                PaymentDate = RefundDate,
                Notes = RefundNotes
            };
            db.RefundPayments.Add(refund);
            db.SaveChanges();

            try
            {
                TreasuryService.RecordTransaction("in", "ScreenAd", RefundAmount,
                    $"إعلان شاشات - دفعة: {RefundAmount:N2} من {SelectedContract.CompanyName}");
            }
            catch (Exception tex)
            {
                System.Windows.MessageBox.Show($"تحذير: {tex.Message}", "الخزينة",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            }

            IsRefundDialogOpen = false;
            SelectedContract = null;
            _ = LoadDataAsync();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ: {ex.Message}", "خطأ",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void CancelRefund()
    {
        IsRefundDialogOpen = false;
        SelectedContract = null;
    }

    [RelayCommand]
    private void PrintContract(ScreenContract? contract)
    {
        if (contract == null) return;
        try
        {
            new PrintService().PrintScreenContract(contract.Id);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في الطباعة:\n{ex.Message}", "خطأ",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void ViewDetails(ScreenContract? contract)
    {
        if (contract == null) return;
        var msg = $"شركة: {contract.CompanyName}\n" +
                  $"الهاتف: {contract.PhoneNumber ?? "—"}\n" +
                  $"البريد: {contract.Email ?? "—"}\n" +
                  $"المدة: {contract.DurationDisplay}\n" +
                  $"قيمة العقد: {contract.ContractTotal:N2} ج.م\n" +
                  $"الدفعة الأولى: {contract.FirstPayment:N2} ج.م\n" +
                  $"إجمالي المدفوع: {contract.TotalPaid:N2} ج.م\n" +
                  $"المتبقي: {contract.RemainingBalance:N2} ج.م\n" +
                  $"الدفعة القادمة: {(contract.NextPaymentDate.HasValue ? contract.NextPaymentDate.Value.ToString("yyyy/MM/dd") : "—")}\n\n" +
                  "--- الدفعات اللاحقة ---\n";

        if (contract.RefundPayments != null && contract.RefundPayments.Any())
        {
            foreach (var r in contract.RefundPayments.OrderBy(r => r.PaymentDate))
            {
                msg += $"{r.PaymentDate:yyyy/MM/dd}: {r.Amount:N2} ج.م{(string.IsNullOrEmpty(r.Notes) ? "" : $" ({r.Notes})")}\n";
            }
        }
        else
        {
            msg += "لا توجد دفعات لاحقة";
        }

        System.Windows.MessageBox.Show(msg, "تفاصيل العقد",
            System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
    }

    // Capital
    [RelayCommand]
    private void OpenScreenAdsCapitalAdd()
    {
        ScreenAdsCapitalAmount = 0;
        IsScreenAdsCapitalAddOpen = true;
    }

    [RelayCommand]
    private void ConfirmScreenAdsCapitalAdd()
    {
        if (ScreenAdsCapitalAmount == 0)
        {
            System.Windows.MessageBox.Show("الرجاء إدخال مبلغ صحيح", "تنبيه",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }

        try
        {
            var svc = new AgencyService();
            var current = svc.GetScreenAdsCapital();
            var newBalance = current + ScreenAdsCapitalAmount;

            if (newBalance < 0)
            {
                var confirm = System.Windows.MessageBox.Show(
                    "تحذير: ستكون النتيجة رصيداً سالباً. هل تريد المتابعة؟",
                    "تأكيد",
                    System.Windows.MessageBoxButton.YesNo,
                    System.Windows.MessageBoxImage.Warning);
                if (confirm != System.Windows.MessageBoxResult.Yes) return;
            }

            svc.SetScreenAdsCapital(newBalance);

            var label = ScreenAdsCapitalAmount > 0 ? "Capital Added" : "Capital Withdrawn";
            var type = ScreenAdsCapitalAmount > 0 ? "in" : "out";
            TreasuryService.RecordTransaction(type, "ScreenAdsCapital", Math.Abs(ScreenAdsCapitalAmount),
                $"{label}: Screen Advertising Dept - {Math.Abs(ScreenAdsCapitalAmount):N2}");
            IsScreenAdsCapitalAddOpen = false;
            _ = LoadDataAsync();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ: {ex.Message}", "خطأ",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void CancelScreenAdsCapitalAdd()
    {
        IsScreenAdsCapitalAddOpen = false;
    }
}
