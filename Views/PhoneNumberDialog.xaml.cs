using System.Windows;

namespace EzzAgencyPOS.Views;

public partial class PhoneNumberDialog : Window
{
    public string PhoneNumber { get; private set; } = string.Empty;

    public PhoneNumberDialog(string? existingPhone = null)
    {
        InitializeComponent();
        PhoneBox.Text = existingPhone ?? string.Empty;
        PhoneBox.Focus();
        if (!string.IsNullOrEmpty(existingPhone))
            PhoneBox.SelectAll();
    }

    private void Send_Click(object sender, RoutedEventArgs e)
    {
        var phone = PhoneBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(phone))
        {
            MessageBox.Show("الرجاء إدخال رقم الهاتف", "خطأ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        PhoneNumber = phone;
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
