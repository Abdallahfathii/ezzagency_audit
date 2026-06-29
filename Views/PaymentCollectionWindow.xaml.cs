using System.Linq;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using EzzAgencyPOS.Data;
using EzzAgencyPOS.Models;
using EzzAgencyPOS.Services;

namespace EzzAgencyPOS.Views;

public partial class PaymentCollectionWindow : Window
{
    private readonly Client _client;

    public PaymentCollectionWindow(Client client)
    {
        InitializeComponent();
        _client = client;
        ClientNameText.Text = client.Name;
        var totalDue = client.Invoices?.Sum(i => i.Total) ?? 0;
        var totalPaid = client.Payments?.Sum(p => p.Amount) ?? 0;
        DebtText.Text = $"{totalDue - totalPaid:N2} ج.م";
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

            // Load client with invoices that have remaining balance
            var client = db.Clients
                .Include(c => c.Invoices)
                .FirstOrDefault(c => c.Id == _client.Id);
            if (client == null) return;

            // Apply payment against invoices with remaining balance (oldest first)
            var remaining = amount;
            var updatedInvoices = "";
            foreach (var inv in client.Invoices
                .Where(i => i.PaidAmount < i.Total)
                .OrderBy(i => i.CreatedAt))
            {
                if (remaining <= 0) break;
                var owed = inv.Total - inv.PaidAmount;
                var paidHere = owed >= remaining ? remaining : owed;
                inv.PaidAmount += paidHere;
                remaining -= paidHere;
                updatedInvoices += $"#{inv.InvoiceNumber}, ";
            }

            var payment = new Payment
            {
                ClientId = _client.Id,
                Type = "client",
                ReferenceId = _client.Id,
                Amount = amount,
                PaymentMethod = "cash",
                Notes = NotesBox.Text,
                CreatedAt = PaymentDatePicker.SelectedDate ?? DateTime.Now
            };
            db.Payments.Add(payment);
            db.SaveChanges();

            var actualPaid = amount - remaining;
            if (actualPaid > 0)
            {
                try
                {
                    TreasuryService.RecordTransaction("in", "DebtCollection", actualPaid,
                        $"تحصيل مديونية: {actualPaid:N2} من {client.Name} - فواتير: {updatedInvoices.TrimEnd(' ', ',')}");
                }
                catch { }
            }

            MessageBox.Show(
                $"تم إضافة {actualPaid:N2} إلى الخزينة.{System.Environment.NewLine}تم تحديث أرصدة الفواتير: {updatedInvoices.TrimEnd(' ', ',')}",
                "تأكيد التحصيل",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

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