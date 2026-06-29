using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EzzAgencyPOS.Data;
using EzzAgencyPOS.Helpers;
using EzzAgencyPOS.Models;
using Microsoft.EntityFrameworkCore;

namespace EzzAgencyPOS.ViewModels;

public partial class PurchaseOrderItemVM : ObservableObject
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public bool IsCurtain { get; set; }
    [ObservableProperty] private double _quantity = 1;
    [ObservableProperty] private double _unitCost;
    [ObservableProperty] private double _total;

    public string QuantityDisplay => IsCurtain ? $"{Quantity:N2} م²" : $"{Quantity:N0} قطعة";
}

public partial class PurchaseOrdersViewModel : BaseViewModel
{
    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private string _statusFilter = "الكل";
    [ObservableProperty] private PurchaseOrder? _selectedOrder;
    [ObservableProperty] private bool _isCreateDialogOpen;
    [ObservableProperty] private Supplier? _selectedSupplier;
    [ObservableProperty] private string _orderNotes = string.Empty;
    [ObservableProperty] private double _orderTotal;
    [ObservableProperty] private bool _isEditMode;
    [ObservableProperty] private Product? _selectedProduct;
    [ObservableProperty] private double _itemQuantity;
    [ObservableProperty] private double _itemCostPrice;
    [ObservableProperty] private string _quantityLabel = "الكمية (عدد):";
    [ObservableProperty] private bool _showItemTotal;
    [ObservableProperty] private double _itemTotal;
    [ObservableProperty] private bool _isCurtainProduct;
    [ObservableProperty] private double _amountPaid;
    [ObservableProperty] private double _remainingAmount;

    private int _editingOrderId;

    public bool IsAdmin => CurrentUser.IsAdmin;
    public ObservableCollection<PurchaseOrder> Orders { get; } = new();
    public ObservableCollection<Supplier> Suppliers { get; } = new();
    public ObservableCollection<Product> OrderProducts { get; } = new();
    public ObservableCollection<PurchaseOrderItemVM> OrderItems { get; } = new();
    public string[] StatusFilters => new[] { "الكل", "pending", "received", "cancelled" };

    public PurchaseOrdersViewModel()
    {
        PageTitle = "المشتريات";
        _ = LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        IsLoading = true;
        try
        {
            using var db = new AppDbContext();

            var totalOrders = await db.PurchaseOrders.CountAsync();
            var totalItems = await db.PurchaseOrderItems.CountAsync();

            var query = db.PurchaseOrders
                .Include(o => o.Supplier)
                .Include(o => o.PurchaseOrderItems)
                    .ThenInclude(oi => oi.Product)
                        .ThenInclude(p => p!.Category)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(SearchText))
                query = query.Where(o => o.OrderNumber.Contains(SearchText) || o.Supplier!.Name.Contains(SearchText));
            if (StatusFilter != "الكل")
                query = query.Where(o => o.Status == StatusFilter);

            var orders = await query.OrderByDescending(o => o.CreatedAt).ToListAsync();

            Orders.Clear();
            foreach (var o in orders)
            {
                Orders.Add(o);
            }

            Suppliers.Clear();
            foreach (var s in await db.Suppliers.ToListAsync()) Suppliers.Add(s);

            OrderProducts.Clear();
            foreach (var p in await db.Products.Include(p => p.Category).Where(p => p.IsActive).ToListAsync()) OrderProducts.Add(p);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في تحميل أوامر الشراء:\n{ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally { IsLoading = false; }
    }

    partial void OnSearchTextChanged(string value) => _ = LoadDataAsync();
    partial void OnStatusFilterChanged(string value) => _ = LoadDataAsync();

    [RelayCommand]
    private void OpenCreateDialog()
    {
        _editingOrderId = 0;
        IsEditMode = false;
        SelectedSupplier = null;
        OrderNotes = string.Empty;
        OrderItems.Clear();
        OrderTotal = 0;
        SelectedProduct = null;
        ItemQuantity = 0;
        ItemCostPrice = 0;
        ShowItemTotal = false;
        ItemTotal = 0;
        AmountPaid = 0;
        RemainingAmount = 0;
        IsCreateDialogOpen = true;
    }

    [RelayCommand]
    private async Task EditPurchaseOrder(PurchaseOrder? order)
    {
        if (order == null) return;
        try
        {
            using var db = new AppDbContext();
            var fullOrder = await db.PurchaseOrders
                .Include(o => o.Supplier)
                .Include(o => o.PurchaseOrderItems)
                    .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.Id == order.Id);

            if (fullOrder == null) return;

            _editingOrderId = fullOrder.Id;
            IsEditMode = true;
            SelectedSupplier = fullOrder.Supplier;
            OrderNotes = fullOrder.Notes ?? string.Empty;
            OrderTotal = fullOrder.Total;
            AmountPaid = fullOrder.PaidAmount;
            RemainingAmount = fullOrder.RemainingAmount;

            OrderItems.Clear();
            foreach (var item in fullOrder.PurchaseOrderItems)
            {
                OrderItems.Add(new PurchaseOrderItemVM
                {
                    ProductId = item.ProductId,
                    ProductName = item.Product?.Name ?? "",
                    IsCurtain = item.Product?.IsCurtain ?? false,
                    Quantity = item.Quantity,
                    UnitCost = item.UnitCost,
                    Total = item.Total
                });
            }

            IsCreateDialogOpen = true;
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في تحميل بيانات الأمر:\n{ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    partial void OnSelectedProductChanged(Product? value)
    {
        if (value != null)
        {
            IsCurtainProduct = value.IsCurtain;
            QuantityLabel = value.IsCurtain ? "المساحة (متر مربع):" : "الكمية (عدد):";
            ItemQuantity = 0;
            ItemCostPrice = 0;
        }
        else
        {
            IsCurtainProduct = false;
            QuantityLabel = "الكمية (عدد):";
        }
        CalculateItemTotal();
    }

    partial void OnItemQuantityChanged(double value)
    {
        CalculateItemTotal();
    }

    partial void OnItemCostPriceChanged(double value)
    {
        CalculateItemTotal();
    }

    partial void OnOrderTotalChanged(double value)
    {
        RemainingAmount = value - AmountPaid;
        if (RemainingAmount < 0) RemainingAmount = 0;
    }

    partial void OnAmountPaidChanged(double value)
    {
        RemainingAmount = OrderTotal - value;
        if (RemainingAmount < 0) RemainingAmount = 0;
    }

    private void CalculateItemTotal()
    {
        if (SelectedProduct != null && ItemQuantity > 0 && ItemCostPrice > 0)
        {
            ItemTotal = ItemQuantity * ItemCostPrice;
            ShowItemTotal = true;
        }
        else
        {
            ItemTotal = 0;
            ShowItemTotal = false;
        }
    }

    [RelayCommand]
    private void AddItem()
    {
        if (SelectedProduct == null)
        {
            System.Windows.MessageBox.Show("الرجاء اختيار المنتج", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (ItemQuantity <= 0)
        {
            var msg = IsCurtainProduct ? "الرجاء إدخال المساحة بالمتر المربع" : "الرجاء إدخال الكمية";
            System.Windows.MessageBox.Show(msg, "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (ItemCostPrice <= 0)
        {
            System.Windows.MessageBox.Show("الرجاء إدخال سعر التكلفة", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        OrderItems.Add(new PurchaseOrderItemVM
        {
            ProductId = SelectedProduct.Id,
            ProductName = SelectedProduct.Name,
            IsCurtain = SelectedProduct.IsCurtain,
            Quantity = ItemQuantity,
            UnitCost = ItemCostPrice,
            Total = ItemQuantity * ItemCostPrice
        });

        OrderTotal = OrderItems.Sum(oi => oi.Total);

        SelectedProduct = null;
        ItemQuantity = 0;
        ItemCostPrice = 0;
        ShowItemTotal = false;
    }

    [RelayCommand]
    private void RemoveOrderItem(object? parameter)
    {
        if (parameter is not PurchaseOrderItemVM item) return;
        OrderItems.Remove(item);
        OrderTotal = OrderItems.Sum(oi => oi.Total);
    }

    [RelayCommand]
    private async Task SaveOrder()
    {
        if (SelectedSupplier == null || OrderItems.Count == 0) return;

        var confirm = System.Windows.MessageBox.Show(
            "هل أنت متأكد من حفظ طلب الشراء؟ سيتم تحديث المخزون وحسابات الموردين.",
            "تأكيد الحفظ",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes) return;

        try
        {
            using var db = new AppDbContext();

            var status = AmountPaid >= OrderTotal ? "received" : "pending";

            if (IsEditMode && _editingOrderId > 0)
            {
                var existing = await db.PurchaseOrders
                    .Include(o => o.PurchaseOrderItems)
                        .ThenInclude(oi => oi.Product)
                    .Include(o => o.Supplier)
                    .FirstOrDefaultAsync(o => o.Id == _editingOrderId);
                if (existing == null) return;

                double oldTotal = existing.Total;
                double oldPaid = existing.PaidAmount;
                string oldStatus = existing.Status;

                existing.SupplierId = SelectedSupplier.Id;
                existing.Total = OrderTotal;
                existing.PaidAmount = AmountPaid;
                existing.Status = status;
                existing.Notes = OrderNotes;

                // Revert old stock changes
                if (oldStatus == "received")
                {
                    foreach (var oldItem in existing.PurchaseOrderItems)
                    {
                        if (oldItem.Product != null)
                            oldItem.Product.Quantity -= (int)Math.Round(oldItem.Quantity);
                    }
                }

                // Revert old supplier debt
                if (oldStatus == "pending" && oldTotal > oldPaid)
                {
                    var oldDebt = oldTotal - oldPaid;
                    if (existing.Supplier != null)
                        existing.Supplier.Balance -= oldDebt;
                }

                db.PurchaseOrderItems.RemoveRange(existing.PurchaseOrderItems);

                foreach (var oi in OrderItems)
                {
                    db.PurchaseOrderItems.Add(new PurchaseOrderItem
                    {
                        OrderId = existing.Id,
                        ProductId = oi.ProductId,
                        Quantity = oi.Quantity,
                        UnitCost = oi.UnitCost,
                        Total = oi.Total
                    });
                }

                // Apply new stock changes
                if (status == "received")
                {
                    foreach (var oi in OrderItems)
                    {
                        var product = await db.Products.FindAsync(oi.ProductId);
                        if (product != null)
                            product.Quantity += (int)Math.Round(oi.Quantity);
                    }
                }

                // Apply new supplier debt
                if (status == "pending" && AmountPaid < OrderTotal)
                {
                    var newDebt = OrderTotal - AmountPaid;
                    var supplier = await db.Suppliers.FindAsync(SelectedSupplier.Id);
                    if (supplier != null)
                        supplier.Balance += newDebt;
                }

                await db.SaveChangesAsync();
                var verifyEdit = await db.PurchaseOrderItems.CountAsync(i => i.OrderId == existing.Id);
                new Services.ActivityService().Log(CurrentUser.User!.Id, "تعديل أمر شراء", $"#{existing.OrderNumber}");
            }
            else
            {
                var order = new PurchaseOrder
                {
                    OrderNumber = $"PO-{DateTime.Now:yyyyMMdd-HHmmss}",
                    SupplierId = SelectedSupplier.Id,
                    Total = OrderTotal,
                    PaidAmount = AmountPaid,
                    Status = status,
                    Notes = OrderNotes,
                    CreatedAt = DateTime.Now
                };
                db.PurchaseOrders.Add(order);
                await db.SaveChangesAsync();

                foreach (var oi in OrderItems)
                {
                    db.PurchaseOrderItems.Add(new PurchaseOrderItem
                    {
                        OrderId = order.Id,
                        ProductId = oi.ProductId,
                        Quantity = oi.Quantity,
                        UnitCost = oi.UnitCost,
                        Total = oi.Total
                    });
                }
                var savedCount = await db.SaveChangesAsync();

                // Verify save
                var verifyItems = await db.PurchaseOrderItems.CountAsync(i => i.OrderId == order.Id);

                // Increase stock for received orders
                if (status == "received")
                {
                    foreach (var oi in OrderItems)
                    {
                        var product = await db.Products.FindAsync(oi.ProductId);
                        if (product != null)
                            product.Quantity += (int)Math.Round(oi.Quantity);
                    }
                    await db.SaveChangesAsync();
                }

                // Add supplier debt for incomplete orders
                if (status == "pending" && AmountPaid < OrderTotal)
                {
                    var supplier = await db.Suppliers.FindAsync(SelectedSupplier.Id);
                    if (supplier != null)
                    {
                        supplier.Balance += OrderTotal - AmountPaid;
                        await db.SaveChangesAsync();
                    }
                }

                new Services.ActivityService().Log(CurrentUser.User!.Id, "أمر شراء جديد", $"#{order.OrderNumber}");
            }

            IsCreateDialogOpen = false;
            await LoadDataAsync();

            System.Windows.MessageBox.Show("تم حفظ أمر الشراء بنجاح.", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في حفظ أمر الشراء:\n{ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void CancelCreate() => IsCreateDialogOpen = false;

    [RelayCommand]
    private async Task DeletePurchaseOrder(PurchaseOrder? order)
    {
        if (order == null) return;
        if (!CurrentUser.IsAdmin)
        {
            System.Windows.MessageBox.Show("غير مصرح لك بحذف أوامر الشراء. هذه الميزة متاحة فقط للمدير.", "رفض الوصول", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }
        var result = System.Windows.MessageBox.Show(
            $"هل تريد حذف أمر الشراء '{order.OrderNumber}'؟",
            "تأكيد الحذف",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (result != MessageBoxResult.Yes) return;

        try
        {
            using var db = new AppDbContext();
            var existing = await db.PurchaseOrders
                .Include(o => o.PurchaseOrderItems)
                .FirstOrDefaultAsync(o => o.Id == order.Id);
            if (existing == null) return;

            db.PurchaseOrders.Remove(existing);
            await db.SaveChangesAsync();
            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في حذف أمر الشراء:\n{ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task SettlePayment(PurchaseOrder? order)
    {
        if (order == null || order.Status == "received") return;
        try
        {
            using var db = new AppDbContext();
            var o = await db.PurchaseOrders
                .Include(po => po.PurchaseOrderItems)
                    .ThenInclude(oi => oi.Product)
                .Include(po => po.Supplier)
                .FirstOrDefaultAsync(po => po.Id == order.Id);
            if (o == null || o.Status == "received") return;

            var remaining = o.Total - o.PaidAmount;
            o.PaidAmount = o.Total;
            o.Status = "received";

            // Increase stock
            foreach (var item in o.PurchaseOrderItems)
            {
                if (item.Product != null)
                    item.Product.Quantity += (int)Math.Round(item.Quantity);
            }

            // Remove supplier debt
            if (o.Supplier != null && remaining > 0)
                o.Supplier.Balance -= remaining;

            await db.SaveChangesAsync();
            new Services.ActivityService().Log(CurrentUser.User!.Id, "تسوية أمر شراء", $"#{o.OrderNumber} - {remaining:N2}");
            await LoadDataAsync();
        }
        catch
        {
        }
    }

    [RelayCommand]
    private void SendWhatsAppForOrder(PurchaseOrder? order)
    {
        if (order?.Supplier == null || string.IsNullOrWhiteSpace(order.Supplier.Phone)) return;
        var msg = Uri.EscapeDataString(
            $"أمر شراء #{order.OrderNumber}\n" +
            $"الإجمالي: {order.Total:N2}\n" +
            (order.PaidAmount > 0 ? $"المدفوع: {order.PaidAmount:N2}\n" : "") +
            (order.RemainingAmount > 0 ? $"المتبقي: {order.RemainingAmount:N2}" : ""));
        var url = $"https://wa.me/{order.Supplier.Phone}?text={msg}";
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = url,
            UseShellExecute = true
        });
    }

    [RelayCommand]
    private void ExportOrdersToExcel()
    {
        try { Services.ExcelService.ExportPurchaseOrders(Orders); }
        catch (Exception ex) { System.Windows.MessageBox.Show($"خطأ في تصدير Excel:\n{ex.Message}", "خطأ"); }
    }
}
