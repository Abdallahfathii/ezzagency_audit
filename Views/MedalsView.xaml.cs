using System.Windows.Controls;
using System.Windows.Input;

namespace EzzAgencyPOS.Views;

public partial class MedalsView : UserControl
{
    public MedalsView()
    {
        InitializeComponent();
    }

    private void DataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is ViewModels.MedalsViewModel vm && vm.SelectedInvoice != null)
        {
            vm.ViewDetailsCommand.Execute(vm.SelectedInvoice);
        }
    }
}
