using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using EzzAgencyPOS.Data;
using EzzAgencyPOS.Helpers;
using Microsoft.EntityFrameworkCore;

namespace EzzAgencyPOS;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
        LoadAgencyLogo();
    }

    private void LoadAgencyLogo()
    {
        try
        {
            var logoPath = new Services.AgencyService().GetSetting("AgencyLogoPath", "");
            if (!string.IsNullOrEmpty(logoPath) && System.IO.File.Exists(logoPath))
                AgencyLogo.Source = new System.Windows.Media.Imaging.BitmapImage(new Uri(logoPath));
        }
        catch { }
    }

    private void Login_Click(object sender, RoutedEventArgs e)
    {
        DoLogin();
    }

    private void UsernamePassword_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            DoLogin();
    }

    private void DoLogin()
    {
        var username = UsernameTextBox.Text.Trim();
        var password = PasswordBox.Password;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            ShowError("الرجاء إدخال اسم المستخدم وكلمة المرور");
            return;
        }

        try
        {
            using var context = new AppDbContext();

            var user = context.Users
                .AsNoTracking()
                .FirstOrDefault(u => u.Username == username);

            if (user == null)
            {
                ShowError("اسم المستخدم أو كلمة المرور غير صحيحة");
                return;
            }

            var hash = AppDbContext.HashPassword(password);
            if (user.Password != hash && user.Password != password)
            {
                ShowError("اسم المستخدم أو كلمة المرور غير صحيحة");
                return;
            }

            CurrentUser.User = user;

            var mainWindow = new MainWindow();
            Application.Current.MainWindow = mainWindow;
            mainWindow.Show();
            this.Close();
        }
        catch (Exception ex)
        {
            ShowError($"خطأ في تسجيل الدخول:\n{ex.Message}");
        }
    }

    private void ForgotPassword_Click(object sender, RoutedEventArgs e)
    {
        var resetWindow = new Views.PasswordResetWindow();
        resetWindow.Owner = this;
        resetWindow.ShowDialog();
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Application.Current.Shutdown();
    }

    private void ShowError(string message)
    {
        ErrorMessage.Text = message;
        ErrorMessage.Visibility = Visibility.Visible;
    }
}
