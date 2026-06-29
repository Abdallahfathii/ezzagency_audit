using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EzzAgencyPOS.Data;
using EzzAgencyPOS.Models;
using EzzAgencyPOS.Services;
using Microsoft.EntityFrameworkCore;

namespace EzzAgencyPOS.ViewModels;

public partial class ReportsViewModel : BaseViewModel
{
    [ObservableProperty] private DateTime _fromDate = DateTime.Today.AddMonths(-1);
    [ObservableProperty] private DateTime _toDate = DateTime.Today;
    [ObservableProperty] private double _totalSales;
    [ObservableProperty] private double _totalProfits;
    [ObservableProperty] private double _totalRemainingBalance;
    [ObservableProperty] private int _invoiceCount;

    public ObservableCollection<Invoice> Invoices { get; } = new();

    public ReportsViewModel()
    {
        PageTitle = "التقارير";
        _ = LoadReportsAsync();
    }

    [RelayCommand]
    private async Task FilterReports() => await LoadReportsAsync();

    private async Task LoadReportsAsync()
    {
        IsLoading = true;
        try
        {
            using var db = new AppDbContext();
            var endDate = ToDate.AddDays(1);

            var invoices = await db.Invoices
                .Include(i => i.Client)
                .Include(i => i.InvoiceItems)
                    .ThenInclude(ii => ii.Product)
                .Where(i => i.CreatedAt >= FromDate && i.CreatedAt < endDate)
                .OrderByDescending(i => i.CreatedAt)
                .ToListAsync();

            Invoices.Clear();
            foreach (var inv in invoices) Invoices.Add(inv);

            InvoiceCount = invoices.Count;
            TotalSales = invoices.Sum(i => i.Total);
            TotalRemainingBalance = invoices.Sum(i => i.RemainingAmount);
            TotalProfits = CalculateTotalProfits(invoices);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في تحميل التقارير:\n{ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private static double CalculateTotalProfits(List<Invoice> invoices)
    {
        double totalProfit = 0;

        foreach (var invoice in invoices)
        {
            if (invoice.InvoiceItems == null) continue;

            foreach (var item in invoice.InvoiceItems)
            {
                if (item.Product == null) continue;

                double profit = (item.UnitPrice - item.Product.CostPrice) * item.Quantity;
                totalProfit += profit;
            }
        }

        return totalProfit;
    }

    [RelayCommand]
    private void ExportReportsToExcel()
    {
        try
        {
            var list = Invoices.ToList();
            ExcelService.ExportReports(list, TotalSales, TotalProfits, InvoiceCount);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في تصدير Excel:\n{ex.Message}", "خطأ");
        }
    }
}
