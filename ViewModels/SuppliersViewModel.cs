using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EzzAgencyPOS.Data;
using EzzAgencyPOS.Helpers;
using EzzAgencyPOS.Models;
using Microsoft.EntityFrameworkCore;

namespace EzzAgencyPOS.ViewModels;

public partial class SupplierDisplay
{
    public Supplier Supplier { get; }
    public int Id => Supplier.Id;
    public string Name => Supplier.Name;
    public string? Phone => Supplier.Phone;
    public double TotalDue => Supplier.PurchaseOrders?.Sum(po => po.Total) ?? 0;
    public double TotalPaid =>
        (Supplier.PurchaseOrders?.Sum(po => po.PaidAmount) ?? 0) +
        (Supplier.Payments?.Sum(p => p.Amount) ?? 0);
    public double RemainingBalance => TotalDue - TotalPaid;
    public SupplierDisplay(Supplier supplier) => Supplier = supplier;
}

public partial class SuppliersViewModel : BaseViewModel
{
    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private Supplier? _editSupplier;
    [ObservableProperty] private bool _isEditDialogOpen;

    public bool IsAdmin => CurrentUser.IsAdmin;
    public ObservableCollection<SupplierDisplay> Suppliers { get; } = new();

    public SuppliersViewModel()
    {
        PageTitle = "الموردين";
        _ = LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        IsLoading = true;
        try
        {
            using var db = new AppDbContext();
            Suppliers.Clear();
            IQueryable<Supplier> query = db.Suppliers
                .Include(s => s.PurchaseOrders)
                .Include(s => s.Payments);
            if (!string.IsNullOrWhiteSpace(SearchText))
                query = query.Where(s => s.Name.Contains(SearchText) || (s.CompanyName != null && s.CompanyName.Contains(SearchText)));
            var list = await query.OrderByDescending(s => s.CreatedAt).ToListAsync();
            foreach (var s in list)
            {
                Suppliers.Add(new SupplierDisplay(s));
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في تحميل بيانات الموردين:\n{ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally { IsLoading = false; }
    }

    partial void OnSearchTextChanged(string value) => _ = LoadDataAsync();

    [RelayCommand]
    private void OpenAddDialog()
    {
        EditSupplier = new Supplier();
        IsEditDialogOpen = true;
    }

    [RelayCommand]
    private void OpenEditDialog(SupplierDisplay? display)
    {
        if (display == null) return;
        var supplier = display.Supplier;
        EditSupplier = new Supplier
        {
            Id = supplier.Id,
            Name = supplier.Name,
            CompanyName = supplier.CompanyName,
            Phone = supplier.Phone,
            Address = supplier.Address,
            ProductTypes = supplier.ProductTypes,
            Notes = supplier.Notes
        };
        IsEditDialogOpen = true;
    }

    [RelayCommand]
    private async Task SaveSupplier()
    {
        if (EditSupplier == null || string.IsNullOrWhiteSpace(EditSupplier.Name)) return;
        try
        {
            using var db = new AppDbContext();
            if (EditSupplier.Id == 0)
            {
                EditSupplier.CreatedAt = DateTime.Now;
                db.Suppliers.Add(EditSupplier);
            }
            else
            {
                var existing = await db.Suppliers.FindAsync(EditSupplier.Id);
                if (existing != null)
                {
                    existing.Name = EditSupplier.Name;
                    existing.CompanyName = EditSupplier.CompanyName;
                    existing.Phone = EditSupplier.Phone;
                    existing.Address = EditSupplier.Address;
                    existing.ProductTypes = EditSupplier.ProductTypes;
                    existing.Notes = EditSupplier.Notes;
                }
            }
            await db.SaveChangesAsync();
            IsEditDialogOpen = false;
            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في حفظ المورد:\n{ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void CancelEdit() => IsEditDialogOpen = false;

    [RelayCommand]
    private async Task DeleteSupplier(SupplierDisplay? display)
    {
        if (display == null) return;
        if (!CurrentUser.IsAdmin)
        {
            System.Windows.MessageBox.Show("غير مصرح لك بحذف الموردين. هذه الميزة متاحة فقط للمدير.", "رفض الوصول", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }
        var supplier = display.Supplier;
        var result = System.Windows.MessageBox.Show(
            $"هل أنت متأكد من حذف المورد \"{supplier.Name}\"؟",
            "تأكيد الحذف",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (result != MessageBoxResult.Yes) return;
        try
        {
            using var db = new AppDbContext();
            var hasOrders = await db.PurchaseOrders.AnyAsync(o => o.SupplierId == supplier.Id);
            if (hasOrders)
            {
                System.Windows.MessageBox.Show("لا يمكن حذف مورد لديه أوامر شراء", "خطأ", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var existing = await db.Suppliers.FindAsync(supplier.Id);
            if (existing != null)
            {
                db.Suppliers.Remove(existing);
                await db.SaveChangesAsync();
                await LoadDataAsync();
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في حذف المورد:\n{ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void PayDebt(SupplierDisplay? display)
    {
        if (display == null) return;
        var dialog = new Views.SupplierPaymentDialog(display.Supplier, display.RemainingBalance);
        var mainWin = System.Windows.Application.Current.MainWindow;
        if (mainWin != null && mainWin != dialog)
            dialog.Owner = mainWin;
        if (dialog.ShowDialog() == true)
            _ = LoadDataAsync();
    }

    [RelayCommand]
    private void SendWhatsAppToSupplier(SupplierDisplay? display)
    {
        if (display == null || string.IsNullOrWhiteSpace(display.Phone)) return;
        var msg = Uri.EscapeDataString($"مرحباً {display.Name}،");
        var url = $"https://wa.me/{display.Phone}?text={msg}";
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = url,
            UseShellExecute = true
        });
    }

    [RelayCommand]
    private void ExportSuppliersToExcel()
    {
        try { Services.ExcelService.ExportSuppliers(Suppliers); }
        catch (Exception ex) { System.Windows.MessageBox.Show($"خطأ في تصدير Excel:\n{ex.Message}", "خطأ"); }
    }
}
