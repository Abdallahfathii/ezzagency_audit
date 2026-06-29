using System.Windows;
using EzzAgencyPOS.Data;
using EzzAgencyPOS.Models;
using EzzAgencyPOS.Services;

namespace EzzAgencyPOS.Views;

public partial class SupplierPaymentDialog : Window
{
    private readonly Supplier _supplier;

    public SupplierPaymentDialog(Supplier supplier, double currentDebt)
    {
        InitializeComponent();
        _supplier = supplier;
        SupplierNameText.Text = supplier.Name;
        DebtText.Text = $"{currentDebt:N2} ج.م";
        PaymentDatePicker.SelectedDate = DateTime.Now;
        AmountBox.Focus();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!double.TryParse(AmountBox.Text, out var amount) || amount <= 0)
        {
            MessageBox.Show("الرجاء إدخال مبلغ صحيح", "خطأ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            using var db = new AppDbContext();
            var payment = new Payment
            {
                SupplierId = _supplier.Id,
                Type = "supplier",
                ReferenceId = _supplier.Id,
                Amount = amount,
                PaymentMethod = "cash",
                Notes = NotesBox.Text,
                CreatedAt = PaymentDatePicker.SelectedDate ?? DateTime.Now
            };
            db.Payments.Add(payment);
            db.SaveChanges();

            try { TreasuryService.RecordTransaction("out", "Supplier", amount, $"تم دفع مورد: {amount:N2} إلى {_supplier.Name} - {NotesBox.Text}"); }
            catch (Exception tex) { System.Windows.MessageBox.Show($"تحذير: {tex.Message}", "الخزينة", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning); }

            DialogResult = true;
            Close();
        }
        catch (System.Exception ex)
        {
            MessageBox.Show($"خطأ في حفظ الدفعة:\n{ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
