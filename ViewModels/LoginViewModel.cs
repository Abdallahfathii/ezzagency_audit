using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EzzAgencyPOS.Data;
using EzzAgencyPOS.Helpers;
using EzzAgencyPOS.Models;
using Microsoft.EntityFrameworkCore;

namespace EzzAgencyPOS.ViewModels;

public partial class LoginViewModel : BaseViewModel
{
    [ObservableProperty]
    private string _username = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    public event Action<bool>? LoginCompleted;

    [RelayCommand]
    private async Task Login()
    {
        if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "الرجاء إدخال اسم المستخدم وكلمة المرور";
            return;
        }

        try
        {
            using var db = new AppDbContext();
            var hash = AppDbContext.HashPassword(Password);
            var user = await db.Users.FirstOrDefaultAsync(u => u.Username == Username && u.Password == hash);

            if (user == null)
            {
                ErrorMessage = "اسم المستخدم أو كلمة المرور غير صحيحة";
                return;
            }

            if (!user.IsActive)
            {
                ErrorMessage = "هذا الحساب غير نشط";
                return;
            }

            CurrentUser.User = user;
            LoginCompleted?.Invoke(true);
        }
        catch
        {
            ErrorMessage = "حدث خطأ في الاتصال بقاعدة البيانات";
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        LoginCompleted?.Invoke(false);
    }
}
