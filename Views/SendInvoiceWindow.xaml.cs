using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using EzzAgencyPOS.Models;

namespace EzzAgencyPOS.Views;

public partial class SendInvoiceWindow : Window, INotifyPropertyChanged
{
    private readonly Invoice _invoice;
    private readonly string _pdfFilePath;

    public string InvoiceNumber { get; }
    public double Total { get; }
    public double Paid { get; }
    public double Remaining { get; }
    public bool HasRemaining => Remaining > 0;

    private string _phoneNumber = string.Empty;
    public string PhoneNumber
    {
        get => _phoneNumber;
        set { _phoneNumber = value; OnPropertyChanged(); }
    }

    public string MessagePreview { get; }

    public SendInvoiceWindow(Invoice invoice, string phoneNumber, string pdfFilePath)
    {
        InitializeComponent();
        _invoice = invoice;
        _pdfFilePath = pdfFilePath;
        InvoiceNumber = invoice.InvoiceNumber;
        Total = invoice.Total;
        Paid = invoice.PaidAmount;
        Remaining = invoice.RemainingAmount;
        PhoneNumber = phoneNumber ?? "";
        MessagePreview = BuildMessage();
        DataContext = this;
        Topmost = true;
    }

    private string BuildMessage()
    {
        var msg = $"🏢 *فاتورة من Ezz Agency*\n";
        msg += $"━━━━━━━━━━━━━━━━━\n\n";
        msg += $"📄 *رقم الفاتورة:* {InvoiceNumber}\n";
        msg += $"📅 *التاريخ:* {_invoice.CreatedAt:yyyy/MM/dd HH:mm}\n\n";

        msg += $"🛒 *المنتجات:*\n";
        if (_invoice.InvoiceItems != null && _invoice.InvoiceItems.Any())
        {
            foreach (var item in _invoice.InvoiceItems)
            {
                var productName = item.Product?.Name ?? "منتج";
                var isCurtain = item.Product?.IsCurtain == true;
                var qtyUnit = isCurtain ? "م²" : "قطعة";
                msg += $"  • {productName}\n";
                msg += $"    الكمية: {item.Quantity:N2} {qtyUnit}\n";
                msg += $"    السعر: {item.UnitPrice:N2}\n";
                msg += $"    المجموع: {(item.Quantity * item.UnitPrice):N2}\n\n";
            }
        }

        msg += $"━━━━━━━━━━━━━━━━━\n";
        msg += $"💰 *الإجمالي:* {Total:N2}\n";
        if (_invoice.Discount > 0)
            msg += $"🎁 *الخصم:* {_invoice.Discount:N2}\n";
        msg += $"✅ *المدفوع:* {Paid:N2}\n";
        msg += HasRemaining ? $"⚠️ *المتبقي:* {Remaining:N2}\n" : $"✔️ *تم الدفع بالكامل*\n";
        msg += $"━━━━━━━━━━━━━━━━━\n";
        msg += $"\nشكراً لتعاملكم معنا 🙏";

        return msg;
    }

    private void SendWhatsApp_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(PhoneNumber))
        {
            MessageBox.Show("الرجاء إدخال رقم الهاتف", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        try
        {
            var clean = PhoneNumber.Replace(" ", "").Replace("-", "").Replace("+", "");
            var encoded = Uri.EscapeDataString(MessagePreview);
            var url = $"https://wa.me/{clean}?text={encoded}";
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });

            if (!string.IsNullOrEmpty(_pdfFilePath) && System.IO.File.Exists(_pdfFilePath))
                Process.Start(new ProcessStartInfo(_pdfFilePath) { UseShellExecute = true });

            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"خطأ في فتح واتساب:\n{ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OpenPdf_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!string.IsNullOrEmpty(_pdfFilePath) && System.IO.File.Exists(_pdfFilePath))
                Process.Start(new ProcessStartInfo(_pdfFilePath) { UseShellExecute = true });
            else
                MessageBox.Show("ملف PDF غير موجود", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"خطأ في فتح PDF:\n{ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? n = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
}
