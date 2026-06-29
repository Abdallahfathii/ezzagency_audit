using System.Windows;
using EzzAgencyPOS.Models;

namespace EzzAgencyPOS.Views;

public partial class InvoiceDetailsWindow : Window
{
    public InvoiceDetailsWindow(Invoice invoice)
    {
        InitializeComponent();
        DataContext = invoice;
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
