using System.Windows.Controls;
using System.Windows.Input;
using EzzAgencyPOS.Models;

namespace EzzAgencyPOS.Views;

public partial class InvoicesView : UserControl
{
    public InvoicesView()
    {
        InitializeComponent();
    }

    private void DataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is ViewModels.InvoicesViewModel vm && vm.SelectedInvoice != null)
        {
            _ = vm.ShowDetailsCommand.ExecuteAsync(vm.SelectedInvoice);
        }
    }
}
