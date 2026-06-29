using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using EzzAgencyPOS.Helpers;
using EzzAgencyPOS.ViewModels;

namespace EzzAgencyPOS;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private bool _isLoggingOut;

    public MainWindow()
    {
        InitializeComponent();

        _viewModel = new MainViewModel();
        DataContext = _viewModel;
        _viewModel.LogoutRequested += OnLogoutRequested;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;

        Loaded += (_, _) =>
        {
            ThemeManager.ApplyTheme(_viewModel.CurrentTheme);
            UpdateActiveNav("POS");
        };

        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape && !_isLoggingOut)
            {
                _isLoggingOut = true;
                _viewModel.LogoutCommand.Execute(null);
            }
        };
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.CurrentPage))
        {
            var page = _viewModel.CurrentPage;
            var name = page?.GetType().Name?.Replace("ViewModel", "") ?? "POS";
            UpdateActiveNav(name);
        }
    }

    private void UpdateActiveNav(string pageName)
    {
        var buttons = new[] {
            ("POS", NavPOS),
            ("Products", NavProducts),
            ("Clients", NavClients),
            ("Suppliers", NavSuppliers),
            ("Invoices", NavInvoices),
            ("Accounts", NavAccounts),
            ("PurchaseOrders", NavPurchaseOrders),
            ("Velora", NavVelora),
            ("Medals", NavMedals),
            ("ScreenAds", NavScreenAds),
            ("Expenses", NavExpenses),
            ("Revenue", NavRevenue),
            ("Reports", NavReports),
            ("Users", NavUsers),
            ("Settings", NavSettings)
        };

        var activeStyle = SafeFindStyle("ActiveNavButton");
        var normalStyle = SafeFindStyle("NavButton");

        foreach (var (name, btn) in buttons)
        {
            if (btn == null) continue;
            try
            {
                btn.Style = name == pageName ? activeStyle : normalStyle;
            }
            catch { }
        }
    }

    private Style? SafeFindStyle(string key)
    {
        try
        {
            return (Style)FindResource(key);
        }
        catch
        {
            return null;
        }
    }

    private void OnLogoutRequested()
    {
        Dispatcher.Invoke(() =>
        {
            _isLoggingOut = true;
            var login = new LoginWindow();
            login.Show();
            Close();
        });
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        if (!_isLoggingOut)
            Application.Current.Shutdown();
    }
}
