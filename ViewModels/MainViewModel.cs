using System.Timers;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EzzAgencyPOS.Helpers;
using EzzAgencyPOS.Services;
using Timer = System.Timers.Timer;

namespace EzzAgencyPOS.ViewModels;

public partial class MainViewModel : BaseViewModel
{
    private readonly AgencyService _agencyService = new();
    private Timer? _timer;

    [ObservableProperty]
    private BaseViewModel? _currentPage;

    [ObservableProperty]
    private string _userFullName = string.Empty;

    [ObservableProperty]
    private string _userRole = string.Empty;

    [ObservableProperty]
    private string _currentDateTime = string.Empty;

    [ObservableProperty]
    private bool _isAdmin;

    [ObservableProperty]
    private bool _isSidebarCollapsed;

    [ObservableProperty]
    private string _currentTheme = "Orange";

    [ObservableProperty]
    private string _agencyName = "Ezz Agency";

    [ObservableProperty]
    private string? _agencyLogoPath;

    public event Action? LogoutRequested;

    public MainViewModel()
    {
        if (CurrentUser.User != null)
        {
            UserFullName = CurrentUser.User.FullName;
            UserRole = CurrentUser.User.Role == "admin" ? "مدير النظام" : "موظف";
            IsAdmin = CurrentUser.IsAdmin;
        }
        Initialize();
    }

    private void Initialize()
    {
        CurrentTheme = _agencyService.GetSetting("Theme", "Orange");
        AgencyName = _agencyService.GetSetting("AgencyName", "Ezz Agency");
        ThemeManager.ApplyTheme(CurrentTheme);

        var logoPath = _agencyService.GetSetting("AgencyLogoPath", "");
        if (!string.IsNullOrEmpty(logoPath) && System.IO.File.Exists(logoPath))
        {
            ThemeManager.UpdateLogoPath(logoPath);
            AgencyLogoPath = logoPath;
        }
        else
        {
            AgencyLogoPath = null;
        }
        ThemeManager.LogoChanged += OnLogoChanged;

        _timer = new Timer(1000);
        _timer.Elapsed += (_, _) =>
        {
            CurrentDateTime = DateTime.Now.ToString("dddd, yyyy/MM/dd HH:mm:ss",
                new System.Globalization.CultureInfo("ar-SA"));
        };
        _timer.Start();
        CurrentDateTime = DateTime.Now.ToString("dddd, yyyy/MM/dd HH:mm:ss",
            new System.Globalization.CultureInfo("ar-SA"));

        NavigateToPOS();
    }

    [RelayCommand]
    private void NavigateToPOS()
    {
        CurrentPage = new POSViewModel();
        PageTitle = "نقطة البيع";
    }

    [RelayCommand]
    private void NavigateToProducts()
    {
        if (!CurrentUser.IsAdmin) { RedirectToPOS(); return; }
        var vm = new ProductsViewModel();
        vm.NavigateToRequested += OnChildNavigateRequested;
        CurrentPage = vm;
        PageTitle = "المنتجات";
    }

    private void OnChildNavigateRequested(string page)
    {
        switch (page)
        {
            case "Categories":
                if (!CurrentUser.IsAdmin) { RedirectToPOS(); return; }
                NavigateToCategories();
                PageTitle = "التصنيفات";
                break;
            case "Accounts":
                NavigateToAccounts();
                break;
        }
    }

    [RelayCommand]
    private void NavigateToCategories()
    {
        if (!CurrentUser.IsAdmin) { RedirectToPOS(); return; }
        CurrentPage = new CategoriesViewModel();
        PageTitle = "التصنيفات";
    }

    [RelayCommand]
    private void NavigateToClients()
    {
        if (!CurrentUser.IsAdmin) { RedirectToPOS(); return; }
        CurrentPage = new ClientsViewModel();
        PageTitle = "العملاء";
    }

    [RelayCommand]
    private void NavigateToSuppliers()
    {
        if (!CurrentUser.IsAdmin) { RedirectToPOS(); return; }
        CurrentPage = new SuppliersViewModel();
        PageTitle = "الموردين";
    }

    [RelayCommand]
    private void NavigateToInvoices()
    {
        var vm = new InvoicesViewModel();
        vm.NavigateToRequested += OnChildNavigateRequested;
        CurrentPage = vm;
        PageTitle = "الفواتير";
    }

    [RelayCommand]
    private void NavigateToAccounts()
    {
        if (!CurrentUser.IsAdmin) { RedirectToPOS(); return; }
        CurrentPage = new AccountsViewModel();
        PageTitle = "الحسابات - تحليل الأرباح";
    }

    [RelayCommand]
    private void NavigateToPurchaseOrders()
    {
        if (!CurrentUser.IsAdmin) { RedirectToPOS(); return; }
        CurrentPage = new PurchaseOrdersViewModel();
        PageTitle = "المشتريات";
    }

    [RelayCommand]
    private void NavigateToVelora()
    {
        if (!CurrentUser.IsAdmin) { RedirectToPOS(); return; }
        CurrentPage = new VeloraViewModel();
        PageTitle = "VELORA - قسم الستائر";
    }

    [RelayCommand]
    private void NavigateToMedals()
    {
        if (!CurrentUser.IsAdmin) { RedirectToPOS(); return; }
        CurrentPage = new MedalsViewModel();
        PageTitle = "الميداليات - قسم الميداليات";
    }

    [RelayCommand]
    private void NavigateToScreenAds()
    {
        if (!CurrentUser.IsAdmin) { RedirectToPOS(); return; }
        CurrentPage = new ScreenAdsViewModel();
        PageTitle = "إعلانات الشاشات";
    }

    [RelayCommand]
    private void NavigateToExpenses()
    {
        if (!CurrentUser.IsAdmin) { RedirectToPOS(); return; }
        CurrentPage = new ExpensesViewModel();
        PageTitle = "المصروفات";
    }

    [RelayCommand]
    private void NavigateToRevenue()
    {
        if (!CurrentUser.IsAdmin) { RedirectToPOS(); return; }
        CurrentPage = new RevenueViewModel();
        PageTitle = "واردات الخزينة";
    }

    [RelayCommand]
    private void NavigateToReports()
    {
        if (!CurrentUser.IsAdmin) { RedirectToPOS(); return; }
        CurrentPage = new ReportsViewModel();
        PageTitle = "التقارير";
    }

    [RelayCommand]
    private void NavigateToUsers()
    {
        if (!CurrentUser.IsAdmin) { RedirectToPOS(); return; }
        CurrentPage = new UsersViewModel();
        PageTitle = "المستخدمين";
    }

    [RelayCommand]
    private void NavigateToSettings()
    {
        if (!CurrentUser.IsAdmin) { RedirectToPOS(); return; }
        CurrentPage = new SettingsViewModel();
        PageTitle = "الإعدادات";
    }

    private void RedirectToPOS()
    {
        CurrentPage = new POSViewModel();
        PageTitle = "نقطة البيع";
    }

    [RelayCommand]
    private void ToggleSidebar()
    {
        IsSidebarCollapsed = !IsSidebarCollapsed;
    }

    [RelayCommand]
    private void Logout()
    {
        _timer?.Stop();
        _timer?.Dispose();
        ThemeManager.LogoChanged -= OnLogoChanged;
        CurrentUser.User = null;
        LogoutRequested?.Invoke();
    }

    private void OnLogoChanged()
    {
        AgencyLogoPath = ThemeManager.AgencyLogoPath;
    }
}
