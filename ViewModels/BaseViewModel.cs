using CommunityToolkit.Mvvm.ComponentModel;

namespace EzzAgencyPOS.ViewModels;

public partial class BaseViewModel : ObservableObject
{
    [ObservableProperty]
    private string _pageTitle = string.Empty;

    [ObservableProperty]
    private bool _isLoading;
}
