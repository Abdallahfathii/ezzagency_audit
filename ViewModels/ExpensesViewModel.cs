using System.Collections.ObjectModel;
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

public partial class ExpensesViewModel : BaseViewModel
{
    public ObservableCollection<Expense> Expenses { get; } = new();

    [ObservableProperty] private double _totalExpenses;
    [ObservableProperty] private double _totalSalaries;
    [ObservableProperty] private double _totalObligations;
    [ObservableProperty] private double _totalMarketing;
    [ObservableProperty] private int _expenseCount;
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private double _totalConfirmedThisMonth;

    public ExpensesViewModel()
    {
        PageTitle = "المصروفات";
        _ = LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        IsLoading = true;
        try
        {
            using var db = new AppDbContext();
            var today = DateTime.Today;
            var thisMonth = new DateTime(today.Year, today.Month, 1);

            var expenses = await db.Expenses
                .OrderByDescending(e => e.ExpenseDate)
                .ThenByDescending(e => e.CreatedAt)
                .ToListAsync();

            Expenses.Clear();
            foreach (var e in expenses) Expenses.Add(e);

            TotalExpenses = await db.Expenses.Where(e => e.ExpenseDate >= thisMonth).SumAsync(e => (double?)e.Amount) ?? 0;
            TotalSalaries = await db.Expenses.Where(e => e.Category == "راتب" && e.ExpenseDate >= thisMonth).SumAsync(e => (double?)e.Amount) ?? 0;
            TotalObligations = await db.Expenses.Where(e => e.Category == "التزام شهري" && e.ExpenseDate >= thisMonth).SumAsync(e => (double?)e.Amount) ?? 0;
            TotalMarketing = await db.Expenses.Where(e => e.Category == "تسويق" && e.ExpenseDate >= thisMonth).SumAsync(e => (double?)e.Amount) ?? 0;
            ExpenseCount = expenses.Count;

            TotalConfirmedThisMonth = await db.Expenses
                .Where(e => e.ExpenseDate >= thisMonth && e.IsConfirmed)
                .SumAsync(e => (double?)e.Amount) ?? 0;
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في تحميل المصروفات:\n{ex.Message}", "خطأ", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally { IsLoading = false; }
    }

    [RelayCommand]
    private void AddSalary()
    {
        var win = new Views.AddSalaryWindow();
        var mainWin = System.Windows.Application.Current.MainWindow;
        if (mainWin != null && mainWin != win)
            win.Owner = mainWin;
        if (win.ShowDialog() == true)
        {
            try
            {
                using var db = new AppDbContext();
                db.Expenses.Add(new Expense
                {
                    Category = "راتب",
                    EmployeeName = win.EmployeeName,
                    Amount = win.Amount,
                    Description = $"راتب الموظف: {win.EmployeeName}",
                    ExpenseDate = DateTime.Now,
                    CreatedBy = CurrentUser.User!.Id,
                    CreatedByUserId = CurrentUser.User!.Id,
                    CreatedAt = DateTime.Now,
                    IsConfirmed = false,
                    IsRecurring = true
                });
                // Save as template for future auto-generation
                db.ExpenseTemplates.Add(new ExpenseTemplate
                {
                    Category = "راتب",
                    EmployeeName = win.EmployeeName,
                    Amount = win.Amount,
                    Description = $"راتب الموظف: {win.EmployeeName}",
                    IsActive = true
                });
                db.SaveChanges();

                WeakReferenceMessenger.Default.Send(new ExpenseUpdateMessage());
                _ = LoadDataAsync();
            }
            catch (Exception ex)
            {
                var fullError = GetFullError(ex);
                System.Windows.MessageBox.Show($"حدث خطأ أثناء حفظ الراتب:\n{fullError}", "خطأ",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }
    }

    [RelayCommand]
    private void AddMonthlyObligation()
    {
        var win = new Views.AddObligationWindow();
        var mainWin = System.Windows.Application.Current.MainWindow;
        if (mainWin != null && mainWin != win)
            win.Owner = mainWin;
        if (win.ShowDialog() == true)
        {
            try
            {
                using var db = new AppDbContext();
                db.Expenses.Add(new Expense
                {
                    Category = "التزام شهري",
                    Description = win.ObligationDescription,
                    Amount = win.Amount,
                    ExpenseDate = DateTime.Now,
                    CreatedBy = CurrentUser.User!.Id,
                    CreatedByUserId = CurrentUser.User!.Id,
                    CreatedAt = DateTime.Now,
                    IsConfirmed = false,
                    IsRecurring = true
                });
                // Save as template for future auto-generation
                db.ExpenseTemplates.Add(new ExpenseTemplate
                {
                    Category = "التزام شهري",
                    Description = win.ObligationDescription,
                    Amount = win.Amount,
                    IsActive = true
                });
                db.SaveChanges();

                WeakReferenceMessenger.Default.Send(new ExpenseUpdateMessage());
                _ = LoadDataAsync();
            }
            catch (Exception ex)
            {
                var fullError = GetFullError(ex);
                System.Windows.MessageBox.Show($"حدث خطأ أثناء حفظ الالتزام:\n{fullError}", "خطأ",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }
    }

    [RelayCommand]
    private void AddMarketingExpense()
    {
        var win = new Views.AddMarketingWindow();
        var mainWin = System.Windows.Application.Current.MainWindow;
        if (mainWin != null && mainWin != win)
            win.Owner = mainWin;
        if (win.ShowDialog() == true)
        {
            try
            {
                using var db = new AppDbContext();
                db.Expenses.Add(new Expense
                {
                    Category = "تسويق",
                    Channel = win.MarketingChannel,
                    Amount = win.Amount,
                    Description = win.Notes,
                    ExpenseDate = DateTime.Now,
                    CreatedBy = CurrentUser.User!.Id,
                    CreatedByUserId = CurrentUser.User!.Id,
                    CreatedAt = DateTime.Now,
                    IsConfirmed = false,
                    IsRecurring = true
                });
                // Save as template for future auto-generation
                db.ExpenseTemplates.Add(new ExpenseTemplate
                {
                    Category = "تسويق",
                    Channel = win.MarketingChannel,
                    Amount = win.Amount,
                    Description = win.Notes,
                    IsActive = true
                });
                db.SaveChanges();

                WeakReferenceMessenger.Default.Send(new ExpenseUpdateMessage());
                _ = LoadDataAsync();
            }
            catch (Exception ex)
            {
                var fullError = GetFullError(ex);
                System.Windows.MessageBox.Show($"خطأ أثناء حفظ المصروف التسويقي:\n{fullError}", "خطأ",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }
    }

    [RelayCommand]
    private async Task ConfirmPaymentAsync(Expense expense)
    {
        if (expense == null || expense.IsConfirmed) return;

        var dialog = new Views.ConfirmCommentDialog();
        var mainWin = System.Windows.Application.Current.MainWindow;
        if (mainWin != null) dialog.Owner = mainWin;
        if (dialog.ShowDialog() != true) return;

        try
        {
            var category = expense.Category switch
            {
                "راتب" => "Salary",
                "التزام شهري" => "Obligation",
                "تسويق" => "Marketing",
                _ => "Expense"
            };

            var desc = $"Confirmed Payment: {expense.Description ?? expense.Category} - {expense.Amount:N2}";
            if (!string.IsNullOrWhiteSpace(dialog.Comment))
                desc += $" | Comment: {dialog.Comment}";

            TreasuryService.RecordTransaction("out", category, expense.Amount, desc);

            using var db = new AppDbContext();
            var entity = await db.Expenses.FindAsync(expense.Id);
            if (entity != null)
            {
                entity.IsConfirmed = true;
                await db.SaveChangesAsync();
                expense.IsConfirmed = true;
            }

            WeakReferenceMessenger.Default.Send(new ExpenseUpdateMessage());
            _ = LoadDataAsync();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ أثناء تأكيد الصرف:\n{ex.Message}", "خطأ",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    private static string GetFullError(Exception ex)
    {
        var sb = new System.Text.StringBuilder();
        var current = ex;
        while (current != null)
        {
            sb.AppendLine(current.Message);
            sb.AppendLine();
            current = current.InnerException;
        }
        return sb.ToString();
    }
}
