using System.Windows;
using System.Windows.Input;
using EzzAgencyPOS.Data;

namespace EzzAgencyPOS.Views;

public partial class ResetConfirmDialog : Window
{
    public bool IsConfirmed { get; private set; }

    public ResetConfirmDialog()
    {
        InitializeComponent();
        Owner = Application.Current.MainWindow;
        Loaded += (_, _) => AdminPasswordBox.Focus();
    }

    private void OnPasswordKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            Confirm_Click(sender, e);
    }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        var password = AdminPasswordBox.Password;
        if (string.IsNullOrWhiteSpace(password))
        {
            MessageBox.Show("الرجاء إدخال كلمة مرور المدير", "تنبيه",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        using var db = new AppDbContext();
        var admin = db.Users.FirstOrDefault(u => u.Role == "admin");
        if (admin == null)
        {
            MessageBox.Show("لم يتم العثور على حساب مدير في النظام", "خطأ",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        var hashed = AppDbContext.HashPassword(password);
        if (hashed != admin.Password)
        {
            MessageBox.Show("كلمة المرور غير صحيحة", "خطأ",
                MessageBoxButton.OK, MessageBoxImage.Error);
            AdminPasswordBox.Password = "";
            AdminPasswordBox.Focus();
            return;
        }

        IsConfirmed = true;
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
