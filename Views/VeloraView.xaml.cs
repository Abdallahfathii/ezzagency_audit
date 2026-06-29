using System.Windows.Controls;
using System.Windows.Input;

namespace EzzAgencyPOS.Views;

public partial class VeloraView : UserControl
{
    public VeloraView()
    {
        InitializeComponent();
    }

    private void DataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is ViewModels.VeloraViewModel vm && vm.SelectedInvoice != null)
        {
            vm.ViewDetailsCommand.Execute(vm.SelectedInvoice);
        }
    }
}