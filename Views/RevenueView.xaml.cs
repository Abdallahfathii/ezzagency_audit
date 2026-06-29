using System.Text.RegularExpressions;
using System.Windows.Controls;
using System.Windows.Input;

namespace EzzAgencyPOS.Views;

public partial class RevenueView : UserControl
{
    private static readonly Regex _amountRegex = new(@"^-?[0-9]*\.?[0-9]*$");

    public RevenueView()
    {
        InitializeComponent();
    }

    private void AmountPreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        if (sender is not TextBox tb) return;
        var text = tb.Text.Insert(tb.SelectionStart, e.Text);
        e.Handled = !_amountRegex.IsMatch(text);
    }
}
