using System.Collections.ObjectModel;
using System.Timers;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using EzzAgencyPOS.Data;
using EzzAgencyPOS.Helpers;
using EzzAgencyPOS.Messages;
using EzzAgencyPOS.Models;
using EzzAgencyPOS.Services;
using EzzAgencyPOS.Views;
using Microsoft.EntityFrameworkCore;
using Timer = System.Timers.Timer;

namespace EzzAgencyPOS.ViewModels;

public partial class CartItem : ObservableObject
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";

    [ObservableProperty] private int _quantity = 1;
    [ObservableProperty] private double _unitPrice;
    [ObservableProperty] private double _discount;
    [ObservableProperty] private double _total;
    public double TotalPrice => Total;
    public double CostPrice { get; set; }

    // Curtain measurement fields
    public double CurtainWidth { get; set; }
    public double CurtainHeight { get; set; }
    public double CurtainArea { get; set; }
    public double CurtainCostPerMeter { get; set; }
    public bool CurtainWidthUnitIsMeter { get; set; } = true;
    public bool CurtainHeightUnitIsMeter { get; set; } = true;
    public bool IsCurtain => CurtainArea > 0;
    public bool ShowQtyPanel => !IsCurtain;
    public string DisplayText => IsCurtain ? FormatCurtainDisplay() : $"{ProductName} | {Quantity} × {UnitPrice:N2} ج.م | {Total:N2} ج.م";

    private string FormatCurtainDisplay()
    {
        var w = CurtainWidthUnitIsMeter ? $"{CurtainWidth:N2}" : $"{CurtainWidth * 100:N0}";
        var h = CurtainHeightUnitIsMeter ? $"{CurtainHeight:N2}" : $"{CurtainHeight * 100:N0}";
        var wUnit = CurtainWidthUnitIsMeter ? "م" : "سم";
        var hUnit = CurtainHeightUnitIsMeter ? "م" : "سم";
        return $"{ProductName} | {w}{wUnit}×{h}{hUnit} | {CurtainCostPerMeter:N2} ج.م/م² | {Total:N2} ج.م";
    }
}

public partial class POSViewModel : BaseViewModel
{
    private Timer? _timer;

    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private Category? _selectedCategory;
    [ObservableProperty] private CartItem? _selectedCartItem;
    [ObservableProperty] private double _subTotal;
    [ObservableProperty] private double _servicePrice;
    [ObservableProperty] private double _grandTotal;
    [ObservableProperty] private double _paidAmount;
    [ObservableProperty] private double _remainingAmount;
    [ObservableProperty] private string _paymentMethod = "cash";
    [ObservableProperty] private Client? _selectedClient;
    [ObservableProperty] private string _notes = string.Empty;

    [ObservableProperty] private string _whatsappNumber = string.Empty;
    [ObservableProperty] private string _whatsAppSender = string.Empty;
    [ObservableProperty] private string _agencyName = string.Empty;
    [ObservableProperty] private string _invoiceNumber = string.Empty;
    [ObservableProperty] private string _currentDateTime = string.Empty;
    [ObservableProperty] private string _cashierName = string.Empty;
    [ObservableProperty] private string _selectedCustomerName = string.Empty;

    [ObservableProperty] private bool _isAddCustomerOpen;
    [ObservableProperty] private string _newCustomerName = string.Empty;
    [ObservableProperty] private string _newCustomerPhone = string.Empty;

    [ObservableProperty] private bool _isCustomerSelectionOpen;
    [ObservableProperty] private string _customerSearchText = string.Empty;

    // Product input popup
    [ObservableProperty] private bool _isProductInputOpen;
    [ObservableProperty] private double _productInputPrice;
    [ObservableProperty] private int _productInputQuantity = 1;
    [ObservableProperty] private double _productInputTotal;
    [ObservableProperty] private string _productInputTitle = "";
    private Product? _currentProduct;

    // Curtain input popup
    [ObservableProperty] private bool _isCurtainInputOpen;
    [ObservableProperty] private double _curtainWidth;
    [ObservableProperty] private double _curtainHeight;
    [ObservableProperty] private double _curtainCostPerMeter;
    [ObservableProperty] private bool _curtainWidthUnitIsMeter = true;
    [ObservableProperty] private bool _curtainHeightUnitIsMeter = true;
    [ObservableProperty] private double _curtainArea;
    [ObservableProperty] private double _curtainTotal;
    private Product? _currentCurtainProduct;

    [ObservableProperty] private string? _logoPath;

    [ObservableProperty] private string _selectedService = string.Empty;

    public string[] ServiceOptions => new[] { "طباعة", "حفر", "حرق" };

    [ObservableProperty] private bool _isExpenseDialogOpen;
    [ObservableProperty] private string _expenseName = string.Empty;
    [ObservableProperty] private string _expenseDescription = string.Empty;
    [ObservableProperty] private double _expenseAmount;
    [ObservableProperty] private double _operatingExpenses;
    [ObservableProperty] private string _operatingExpenseDescription = string.Empty;
    [ObservableProperty] private bool _isMedalInvoice;

    public ObservableCollection<Product> Products { get; } = new();
    public ObservableCollection<Category> Categories { get; } = new();
    public ObservableCollection<CartItem> Cart { get; } = new();
    public ObservableCollection<CartItem> InvoiceItems => Cart;
    public ObservableCollection<Client> Clients { get; } = new();
    public ObservableCollection<Client> FilteredClients { get; } = new();

    public bool IsAdmin => CurrentUser.IsAdmin;

    public double FinalTotal => GrandTotal;
    public bool HasRemaining => RemainingAmount > 0;

    public POSViewModel()
    {
        PageTitle = "نقطة البيع";
        CashierName = CurrentUser.User?.FullName ?? "";
        LogoPath = Helpers.ThemeManager.AgencyLogoPath;
        GenerateInvoiceNumber();
        StartClock();
        _ = LoadSettingsAsync();
        _ = LoadDataAsync();
    }

    private void GenerateInvoiceNumber()
    {
        InvoiceNumber = $"INV-{DateTime.Now:yyyyMMdd-HHmmss}";
    }

    private void StartClock()
    {
        _timer = new Timer(1000);
        _timer.Elapsed += (_, _) =>
        {
            CurrentDateTime = DateTime.Now.ToString("dddd, yyyy/MM/dd HH:mm:ss",
                new System.Globalization.CultureInfo("ar-SA"));
        };
        _timer.Start();
        CurrentDateTime = DateTime.Now.ToString("dddd, yyyy/MM/dd HH:mm:ss",
            new System.Globalization.CultureInfo("ar-SA"));
    }

    private async Task LoadSettingsAsync()
    {
        var agency = new Services.AgencyService();
        WhatsAppSender = await agency.GetSettingAsync("WhatsAppNumber", "");
        AgencyName = await agency.GetSettingAsync("AgencyName", "Ezz Agency");
    }

    [RelayCommand]
    private async Task LoadDataAsync()
    {
        IsLoading = true;
        try
        {
            using var db = new AppDbContext();
            var catCount = await db.Categories.CountAsync();
            var prodCount = await db.Products.CountAsync();
            var activeProdCount = await db.Products.CountAsync(p => p.IsActive && p.Quantity > 0);
            var clientCount = await db.Clients.CountAsync();

            var categories = await db.Categories.ToListAsync();
            var products = await db.Products.Where(p => p.IsActive).Include(p => p.Category).ToListAsync();
            var clients = await db.Clients.ToListAsync();

            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                Categories.Clear();
                foreach (var c in categories) Categories.Add(c);
                Products.Clear();
                foreach (var p in products) Products.Add(p);
                Clients.Clear();
                foreach (var c in clients) Clients.Add(c);
            });
            SelectedCategory = null;
        }
        catch (Exception ex)
        {
            var msg = ex.Message;
            var inner = ex.InnerException;
            while (inner != null) { msg += $"\n← {inner.Message}"; inner = inner.InnerException; }
            System.Windows.MessageBox.Show($"خطأ في تحميل بيانات البيع:\n{msg}", "خطأ", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally { IsLoading = false; }
    }

    partial void OnSearchTextChanged(string value) => _ = FilterProductsAsync();
    partial void OnSelectedCategoryChanged(Category? value) => _ = FilterProductsAsync();
    partial void OnCustomerSearchTextChanged(string value) => FilterClients(value);

    partial void OnSelectedClientChanged(Client? value)
    {
        if (value != null)
        {
            SelectedCustomerName = value.Name;
            if (!string.IsNullOrWhiteSpace(value.Phone))
                WhatsappNumber = value.Phone;
        }
    }

    private void FilterClients(string value)
    {
        FilteredClients.Clear();
        var filtered = string.IsNullOrWhiteSpace(value)
            ? Clients
            : Clients.Where(c => c.Name.Contains(value) || (c.Phone != null && c.Phone.Contains(value)));
        foreach (var c in filtered)
            FilteredClients.Add(c);
    }

    [RelayCommand]
    private void SelectCategory(Category? category)
    {
        SelectedCategory = category;
    }

    [RelayCommand]
    private void ShowAllProducts()
    {
        SelectedCategory = null;
        SearchText = string.Empty;
    }

    private async Task FilterProductsAsync()
    {
        IsLoading = true;
        try
        {
            using var db = new AppDbContext();
            var query = db.Products.Where(p => p.IsActive).Include(p => p.Category).AsQueryable();

            if (!string.IsNullOrWhiteSpace(SearchText))
                query = query.Where(p => p.Name.Contains(SearchText) || (p.Barcode != null && p.Barcode.Contains(SearchText)));

            if (SelectedCategory != null)
                query = query.Where(p => p.CategoryId == SelectedCategory.Id);

            var list = await query.ToListAsync();

            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                Products.Clear();
                foreach (var p in list)
                    Products.Add(p);
            });
        }
        catch
        {
        }
        finally { IsLoading = false; }
    }

    [RelayCommand]
    private void AddToCart(Product? product)
    {
        if (product == null) return;

        // Check if product is in "الستائر" category
        if (product.Category?.Name == "الستائر")
        {
            OpenCurtainInput(product);
            return;
        }

        OpenProductInput(product);
    }

    private void OpenProductInput(Product? product)
    {
        if (product == null) return;
        _currentProduct = product;
        ProductInputTitle = product.Name;
        ProductInputPrice = product.SellPrice;
        ProductInputQuantity = 1;
        ProductInputTotal = product.SellPrice;
        IsProductInputOpen = true;
    }

    private void RecalculateProductInput()
    {
        ProductInputTotal = ProductInputPrice * ProductInputQuantity;
    }

    partial void OnProductInputPriceChanged(double value) => RecalculateProductInput();
    partial void OnProductInputQuantityChanged(int value)
    {
        if (ProductInputQuantity < 1) ProductInputQuantity = 1;
        RecalculateProductInput();
    }

    [RelayCommand]
    private void AddProductToCart()
    {
        if (_currentProduct == null || ProductInputPrice <= 0 || ProductInputQuantity <= 0) return;

        Cart.Add(new CartItem
        {
            ProductId = _currentProduct.Id,
            ProductName = _currentProduct.Name,
            UnitPrice = ProductInputPrice,
            Quantity = ProductInputQuantity,
            CostPrice = _currentProduct.CostPrice,
            Total = ProductInputTotal
        });
        Recalculate();
        IsProductInputOpen = false;
        _currentProduct = null;
    }

    [RelayCommand]
    private void CancelProductInput()
    {
        IsProductInputOpen = false;
        _currentProduct = null;
    }

    private void OpenCurtainInput(Product? product)
    {
        if (product == null) return;
        _currentCurtainProduct = product;
        CurtainWidth = 0;
        CurtainHeight = 0;
        CurtainCostPerMeter = product.SellPrice;
        CurtainWidthUnitIsMeter = true;
        CurtainHeightUnitIsMeter = true;
        CurtainArea = 0;
        CurtainTotal = 0;
        IsCurtainInputOpen = true;
    }

    private void RecalculateCurtain()
    {
        if (CurtainWidth <= 0 || CurtainHeight <= 0 || CurtainCostPerMeter <= 0)
        {
            CurtainArea = 0;
            CurtainTotal = 0;
            return;
        }
        double w = CurtainWidthUnitIsMeter ? CurtainWidth : CurtainWidth / 100.0;
        double h = CurtainHeightUnitIsMeter ? CurtainHeight : CurtainHeight / 100.0;
        CurtainArea = w * h;
        CurtainTotal = CurtainArea * CurtainCostPerMeter;
    }

    partial void OnCurtainWidthChanged(double value) => RecalculateCurtain();
    partial void OnCurtainHeightChanged(double value) => RecalculateCurtain();
    partial void OnCurtainCostPerMeterChanged(double value) => RecalculateCurtain();
    partial void OnCurtainWidthUnitIsMeterChanged(bool value) => RecalculateCurtain();
    partial void OnCurtainHeightUnitIsMeterChanged(bool value) => RecalculateCurtain();

    [RelayCommand]
    private void AddCurtainToCart()
    {
        if (_currentCurtainProduct == null || CurtainArea <= 0 || CurtainTotal <= 0) return;

        Cart.Add(new CartItem
        {
            ProductId = _currentCurtainProduct.Id,
            ProductName = _currentCurtainProduct.Name,
            UnitPrice = CurtainTotal,
            Quantity = 1,
            CostPrice = _currentCurtainProduct.CostPrice,
            CurtainWidth = CurtainWidth,
            CurtainHeight = CurtainHeight,
            CurtainArea = CurtainArea,
            CurtainCostPerMeter = CurtainCostPerMeter,
            CurtainWidthUnitIsMeter = CurtainWidthUnitIsMeter,
            CurtainHeightUnitIsMeter = CurtainHeightUnitIsMeter,
            Total = CurtainTotal
        });
        Recalculate();
        IsCurtainInputOpen = false;
        _currentCurtainProduct = null;
    }

    [RelayCommand]
    private void CancelCurtainInput()
    {
        IsCurtainInputOpen = false;
        _currentCurtainProduct = null;
    }

    [RelayCommand]
    private void RemoveFromCart(CartItem? item)
    {
        if (item == null) return;
        Cart.Remove(item);
        Recalculate();
    }

    [RelayCommand]
    private void IncreaseQty(CartItem? item)
    {
        if (item == null) return;
        item.Quantity++;
        Recalculate();
    }

    [RelayCommand]
    private void DecreaseQty(CartItem? item)
    {
        if (item == null) return;
        if (item.Quantity > 1)
        {
            item.Quantity--;
            Recalculate();
        }
    }

    partial void OnServicePriceChanged(double value)
    {
        if (value < 0) ServicePrice = 0;
        Recalculate();
    }

    partial void OnPaidAmountChanged(double value)
    {
        RecalculateRemaining();
    }

    private void RecalculateRemaining()
    {
        if (PaidAmount < 0) PaidAmount = 0;
        if (PaidAmount > GrandTotal) PaidAmount = GrandTotal;
        RemainingAmount = GrandTotal - PaidAmount;
        if (RemainingAmount < 0) RemainingAmount = 0;
    }

    private void Recalculate()
    {
        SubTotal = Cart.Sum(c => c.UnitPrice * c.Quantity);

        GrandTotal = Math.Max(0, SubTotal + ServicePrice);

        RecalculateRemaining();

        foreach (var item in Cart)
        {
            item.Total = item.UnitPrice * item.Quantity;
        }

        OnPropertyChanged(nameof(FinalTotal));
        OnPropertyChanged(nameof(HasRemaining));
    }

    [RelayCommand]
    private async Task CheckoutAsync()
    {
        if (Cart.Count == 0) return;
        if (GrandTotal <= 0) return;

        try
        {
            await using var db = new AppDbContext();
            await using var tx = await db.Database.BeginTransactionAsync();
            var medalsCatId = db.Categories.Where(c => c.Name == "الميداليات" || c.Name == "ميداليات" || c.Name == "Medals").Select(c => (int?)c.Id).FirstOrDefault() ?? 0;

            var client = SelectedClient;
            if (client == null)
            {
                client = await db.Clients.FirstOrDefaultAsync(c => c.Name == "نقدي");
                if (client == null)
                {
                    client = new Client { Name = "نقدي", Phone = "" };
                    db.Clients.Add(client);
                    await db.SaveChangesAsync();
                }
            }

            var invNumber = InvoiceNumber;

            var invoice = new Invoice
            {
                InvoiceNumber = invNumber,
                ClientId = client.Id,
                UserId = CurrentUser.User!.Id,
                Subtotal = SubTotal,
                Discount = 0,
                DiscountType = "amount",
                Tax = 0,
                Total = FinalTotal,
                ServicePrice = ServicePrice,
                OperatingExpenses = OperatingExpenses,
                OperatingExpenseDescription = OperatingExpenseDescription,
                ServiceName = ServicePrice > 0 ? "خدمة" : null,
                PaidAmount = GrandTotal,
                PaymentMethod = PaymentMethod,
                Status = "paid",
                Notes = Notes,
                IsCurtainInvoice = Cart.Any(c => c.IsCurtain),
                IsMedalInvoice = Cart.Any(c => db.Products.Any(p => p.Id == c.ProductId && p.CategoryId == medalsCatId)),
                CreatedAt = DateTime.Now
            };
            db.Invoices.Add(invoice);

            foreach (var ci in Cart)
            {
                var product = await db.Products.FindAsync(ci.ProductId);
                if (product == null) continue;

                var itemTotal = ci.UnitPrice * ci.Quantity;
                db.InvoiceItems.Add(new InvoiceItem
                {
                    InvoiceId = invoice.Id,
                    ProductId = ci.ProductId,
                    Quantity = ci.Quantity,
                    UnitPrice = ci.UnitPrice,
                    Discount = ci.Discount,
                    Total = itemTotal,
                    Height = ci.IsCurtain ? ci.CurtainHeight : null,
                    Width = ci.IsCurtain ? ci.CurtainWidth : null,
                    TotalSquareMeters = ci.IsCurtain ? ci.CurtainArea : null,
                    IsCurtain = ci.IsCurtain,
                    PricePerMeter = ci.IsCurtain ? ci.CurtainCostPerMeter : null
                });

                if (product.ProductType != "service")
                    product.Quantity -= ci.Quantity;
            }

            client.TotalPurchases += GrandTotal;

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            try { TreasuryService.RecordTransaction("in", "Invoice", GrandTotal, $"فاتورة جديدة #{invNumber} - {client.Name}"); }
            catch { }

            new Services.ActivityService().Log(CurrentUser.User.Id, $"فاتورة جديدة #{invNumber}", $"المبلغ: {GrandTotal:N2}");
            WeakReferenceMessenger.Default.Send(new InvoiceUpdateMessage());

            var pdfPath = new Services.PrintService().GenerateInvoicePdf(invoice.Id);
            var savedClientPhone = client?.Phone ?? WhatsappNumber;

            Cart.Clear();
            ClearFields();
            await LoadDataAsync();

            var savedInvoice = invoice;
            using var db2 = new AppDbContext();
            savedInvoice = db2.Invoices
                .Include(i => i.Client)
                .Include(i => i.InvoiceItems)
                    .ThenInclude(ii => ii.Product)
                .FirstOrDefault(i => i.Id == savedInvoice.Id);
            if (savedInvoice != null)
            {
                var win = new SendInvoiceWindow(savedInvoice, savedClientPhone, pdfPath);
                win.Topmost = true;
                var mainWin = System.Windows.Application.Current.MainWindow;
                if (mainWin != null && mainWin != win)
                    win.Owner = mainWin;
                win.ShowDialog();
            }
        }
        catch (Exception ex) { System.Windows.MessageBox.Show($"حدث خطأ أثناء حفظ الفاتورة:\n{ex.Message}"); }
    }

    [RelayCommand]
    private void CompleteInvoice()
    {
        if (Cart.Count == 0)
        {
            System.Windows.MessageBox.Show("الرجاء إضافة منتجات للفاتورة", "تنبيه", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }

        try
        {
            using var db = new AppDbContext();
            var medalsCatId = db.Categories.Where(c => c.Name == "الميداليات" || c.Name == "ميداليات" || c.Name == "Medals").Select(c => (int?)c.Id).FirstOrDefault() ?? 0;

            var client = SelectedClient;
            if (client == null)
            {
                client = db.Clients.FirstOrDefault(c => c.Name == "نقدي");
                if (client == null)
                {
                    client = new Client { Name = "نقدي", Phone = "" };
                    db.Clients.Add(client);
                    db.SaveChanges();
                }
            }

            var invoice = new Invoice
            {
                InvoiceNumber = InvoiceNumber,
                ClientId = client.Id,
                UserId = CurrentUser.User!.Id,
                Subtotal = SubTotal,
                Discount = 0,
                DiscountType = "amount",
                Tax = 0,
                Total = FinalTotal,
                ServicePrice = ServicePrice,
                OperatingExpenses = OperatingExpenses,
                OperatingExpenseDescription = OperatingExpenseDescription,
                ServiceName = ServicePrice > 0 ? "خدمة" : null,
                PaidAmount = PaidAmount,
                PaymentMethod = PaymentMethod,
                Status = "paid",
                Notes = Notes,
                IsCurtainInvoice = Cart.Any(c => c.IsCurtain),
                IsMedalInvoice = medalsCatId > 0 && Cart.Any(c => db.Products.Any(p => p.Id == c.ProductId && p.CategoryId == medalsCatId)),
                CreatedAt = DateTime.Now
            };
            db.Invoices.Add(invoice);
            db.SaveChanges();

            foreach (var ci in Cart)
            {
                var product = db.Products.Find(ci.ProductId);
                if (product == null) continue;

                var itemTotal = ci.UnitPrice * ci.Quantity;
                db.InvoiceItems.Add(new InvoiceItem
                {
                    InvoiceId = invoice.Id,
                    ProductId = ci.ProductId,
                    Quantity = ci.Quantity,
                    UnitPrice = ci.UnitPrice,
                    Discount = ci.Discount,
                    Total = itemTotal,
                    Height = ci.IsCurtain ? ci.CurtainHeight : null,
                    Width = ci.IsCurtain ? ci.CurtainWidth : null,
                    TotalSquareMeters = ci.IsCurtain ? ci.CurtainArea : null,
                    IsCurtain = ci.IsCurtain,
                    PricePerMeter = ci.IsCurtain ? ci.CurtainCostPerMeter : null
                });

                if (product.ProductType != "service")
                    product.Quantity -= ci.Quantity;
            }

            client.TotalPurchases += GrandTotal;
            db.SaveChanges();

            try { TreasuryService.RecordTransaction("in", "Invoice", PaidAmount, $"فاتورة جديدة #{InvoiceNumber} - {client.Name}"); }
            catch { }

            new Services.ActivityService().Log(CurrentUser.User.Id, $"فاتورة جديدة #{InvoiceNumber}", $"المبلغ: {GrandTotal:N2}");
            WeakReferenceMessenger.Default.Send(new InvoiceUpdateMessage());

            var pdfPath2 = new Services.PrintService().GenerateInvoicePdf(invoice.Id);
            var savedClientPhone2 = client?.Phone ?? WhatsappNumber;

            Cart.Clear();
            ClearFields();
            _ = LoadDataAsync();

            using var db2 = new AppDbContext();
            var savedInvoice = db2.Invoices
                .Include(i => i.Client)
                .Include(i => i.InvoiceItems)
                    .ThenInclude(ii => ii.Product)
                .FirstOrDefault(i => i.Id == invoice.Id);
            if (savedInvoice != null)
            {
                var win = new Views.SendInvoiceWindow(savedInvoice, savedClientPhone2, pdfPath2);
                win.Topmost = true;
                var mainWin = System.Windows.Application.Current.MainWindow;
                if (mainWin != null && mainWin != win)
                    win.Owner = mainWin;
                win.ShowDialog();
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"خطأ في حفظ الفاتورة:\n{ex.Message}\n\n{ex.InnerException?.Message}", "خطأ", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    private void ClearFields()
    {
        SubTotal = 0;
        GrandTotal = 0;
        PaidAmount = 0;
        OperatingExpenses = 0;
        OperatingExpenseDescription = string.Empty;
        IsMedalInvoice = false;
        ServicePrice = 0;
        Notes = string.Empty;
        SelectedClient = null;
        SelectedCustomerName = string.Empty;
        WhatsappNumber = string.Empty;
        GenerateInvoiceNumber();
        OnPropertyChanged(nameof(FinalTotal));
        OnPropertyChanged(nameof(HasRemaining));
    }

    [RelayCommand]
    private void ClearCart()
    {
        Cart.Clear();
        ClearFields();
    }

    [RelayCommand]
    private void NewInvoice()
    {
        ClearCart();
    }

    [RelayCommand]
    private void ClearInvoice()
    {
        if (Cart.Count == 0) return;

        var result = System.Windows.MessageBox.Show(
            "هل أنت متأكد من مسح كافة بيانات الفاتورة الحالية؟",
            "مسح الفاتورة",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes) return;

        ClearCart();
    }

    [RelayCommand]
    private void PrintInvoice(int invoiceId)
    {
        try
        {
            var ps = new Services.PrintService();
            ps.PrintInvoice(invoiceId);
        }
        catch (Exception ex) { System.Windows.MessageBox.Show($"حدث خطأ أثناء الطباعة:\n{ex.Message}"); }
    }

    [RelayCommand]
    private void OpenAddCustomerDialog()
    {
        IsAddCustomerOpen = true;
    }

    [RelayCommand]
    private void AddNewClient()
    {
        IsAddCustomerOpen = true;
    }

    [RelayCommand]
    private async Task AddNewCustomer()
    {
        if (string.IsNullOrWhiteSpace(NewCustomerName)) return;
        try
        {
            await using var db = new AppDbContext();
            var client = new Client
            {
                Name = NewCustomerName,
                Phone = NewCustomerPhone,
                CreatedAt = DateTime.Now
            };
            db.Clients.Add(client);
            await db.SaveChangesAsync();

            Clients.Add(client);
            SelectClient(client);

            NewCustomerName = string.Empty;
            NewCustomerPhone = string.Empty;
            IsAddCustomerOpen = false;
        }
        catch (Exception ex) { System.Windows.MessageBox.Show($"حدث خطأ أثناء إضافة العميل:\n{ex.Message}"); }
    }

    [RelayCommand]
    private void CancelAddCustomer()
    {
        IsAddCustomerOpen = false;
        NewCustomerName = string.Empty;
        NewCustomerPhone = string.Empty;
    }

    [RelayCommand]
    private void OpenCustomerSelection()
    {
        FilteredClients.Clear();
        foreach (var c in Clients)
            FilteredClients.Add(c);
        CustomerSearchText = string.Empty;
        IsCustomerSelectionOpen = true;
    }

    [RelayCommand]
    private void SelectExistingCustomer(Client? client)
    {
        if (client == null) return;
        SelectClient(client);
        IsCustomerSelectionOpen = false;
    }

    private void SelectClient(Client client) => SelectedClient = client;

    [RelayCommand]
    private void ClearCustomerSelection()
    {
        SelectedClient = null;
        SelectedCustomerName = string.Empty;
        WhatsappNumber = string.Empty;
    }

    [RelayCommand]
    private void CloseCustomerSelection()
    {
        IsCustomerSelectionOpen = false;
    }

    [RelayCommand]
    private void AddExpense()
    {
        var win = new Views.AddExpenseWindow();
        var mainWin = System.Windows.Application.Current.MainWindow;
        if (mainWin != null && mainWin != win)
            win.Owner = mainWin;
        if (win.ShowDialog() == true)
        {
            OperatingExpenses += win.ExpenseAmount;
            OperatingExpenseDescription = string.IsNullOrWhiteSpace(OperatingExpenseDescription)
                ? win.ExpenseNote
                : OperatingExpenseDescription + "؛ " + win.ExpenseNote;
            Recalculate();
            System.Windows.MessageBox.Show($"تم إضافة مصروف: {win.ExpenseAmount:N2}\n{win.ExpenseNote}", "مصروفات", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
        }
    }

    [RelayCommand]
    private void OpenExpenseDialog()
    {
        ExpenseName = string.Empty;
        ExpenseDescription = string.Empty;
        ExpenseAmount = 0;
        IsExpenseDialogOpen = true;
    }

    [RelayCommand]
    private async Task SaveExpense()
    {
        if (string.IsNullOrWhiteSpace(ExpenseName) || ExpenseAmount <= 0) return;
        try
        {
            await using var db = new AppDbContext();
            db.Expenses.Add(new Expense
            {
                Category = ExpenseName,
                Description = ExpenseDescription,
                Amount = ExpenseAmount,
                ExpenseDate = DateTime.Now,
                CreatedBy = CurrentUser.User!.Id,
                CreatedByUserId = CurrentUser.User!.Id,
                CreatedAt = DateTime.Now
            });
            await db.SaveChangesAsync();
            IsExpenseDialogOpen = false;
        }
        catch (Exception ex) { System.Windows.MessageBox.Show($"حدث خطأ أثناء حفظ المصروف:\n{ex.Message}"); }
    }

    [RelayCommand]
    private void CancelExpense()
    {
        IsExpenseDialogOpen = false;
    }

    private void OpenWhatsAppChat(string phoneNumber, Invoice invoice, IEnumerable<CartItem> items)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber)) return;
        var cleanNumber = new string(phoneNumber.Where(char.IsDigit).ToArray());
        if (string.IsNullOrWhiteSpace(cleanNumber)) return;
        if (cleanNumber.StartsWith("0"))
            cleanNumber = "20" + cleanNumber.Substring(1);

        var customerName = invoice.Client?.Name ?? "نقدي";
        var itemsList = new System.Text.StringBuilder();
        var curtainDetails = new System.Text.StringBuilder();
        int index = 0;
        foreach (var ci in items)
        {
            index++;
            itemsList.AppendLine($"{index}. {ci.ProductName} | ({ci.Quantity}×) {ci.UnitPrice:N2} ج = {ci.Total:N2} ج");
            if (ci.IsCurtain)
            {
                var wUnit = ci.CurtainWidthUnitIsMeter ? "م" : "سم";
                var hUnit = ci.CurtainHeightUnitIsMeter ? "م" : "سم";
                var w = ci.CurtainWidthUnitIsMeter ? ci.CurtainWidth : ci.CurtainWidth * 100;
                var h = ci.CurtainHeightUnitIsMeter ? ci.CurtainHeight : ci.CurtainHeight * 100;
                curtainDetails.AppendLine($"📏 {ci.ProductName}");
                curtainDetails.AppendLine($"* الطول: {h:N2} {hUnit}");
                curtainDetails.AppendLine($"* العرض: {w:N2} {wUnit}");
                curtainDetails.AppendLine($"* إجمالي الأمتار: {ci.CurtainArea:N2} م²");
                curtainDetails.AppendLine($"* سعر المتر: {ci.CurtainCostPerMeter:N2} ج");
                curtainDetails.AppendLine("━━━━━━━━━━━━━━━━━━━━");
            }
        }

        var msg = new System.Text.StringBuilder();
        msg.AppendLine($"🚀 {AgencyName}");
        msg.AppendLine("━━━━━━━━━━━━━━━━");
        msg.AppendLine($"📄 فاتورة رقم: {invoice.InvoiceNumber}");
        msg.AppendLine($"📅 التاريخ: {invoice.CreatedAt:yyyy/MM/dd HH:mm}");
        msg.AppendLine($"👤 العميل: {customerName}");
        msg.AppendLine();
        msg.AppendLine("المنتجات:");
        msg.Append(itemsList);
        msg.AppendLine("━━━━━━━━━━━━━━━━━━━━");
        if (curtainDetails.Length > 0)
        {
            msg.AppendLine("📏 تفاصيل الستارة");
            msg.Append(curtainDetails);
        }
        if (!string.IsNullOrEmpty(invoice.ServiceName) || invoice.OperatingExpenses > 0)
        {
            var serviceLine = $"🛠️ الخدمة: {invoice.ServiceName ?? "خدمات تشغيلية"}";
            msg.AppendLine(serviceLine);
            if (invoice.OperatingExpenses > 0)
                msg.AppendLine($"* سعر الخدمة: {invoice.OperatingExpenses:N2} ج");
            msg.AppendLine("━━━━━━━━━━━━━━━━━━━━");
        }
        if (invoice.Discount > 0)
        {
            msg.AppendLine($"💰 الخصم: {invoice.Discount:N2} ج");
        }
        msg.AppendLine($"💰 الإجمالي: {invoice.Total:N2} ج");
        msg.AppendLine();
        msg.Append("شكراً لتعاملكم مع Ezz 🚀");

        var url = $"https://wa.me/{cleanNumber}?text={Uri.EscapeDataString(msg.ToString())}";
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = url,
            UseShellExecute = true
        });
    }

    [RelayCommand]
    private void SendWhatsApp()
    {
        if (string.IsNullOrWhiteSpace(WhatsappNumber)) return;
        var dummyInvoice = new Invoice
        {
            InvoiceNumber = InvoiceNumber,
            Client = SelectedClient,
            ClientId = SelectedClient?.Id ?? 0,
            Subtotal = SubTotal,
            Discount = 0,
            Total = FinalTotal,
            PaidAmount = PaidAmount,
            OperatingExpenses = OperatingExpenses,
            OperatingExpenseDescription = OperatingExpenseDescription,
            CreatedAt = DateTime.Now
        };
        OpenWhatsAppChat(WhatsappNumber, dummyInvoice, Cart.ToList());
    }

}
