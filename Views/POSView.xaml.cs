using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace EzzAgencyPOS.Views;

public partial class POSView : UserControl
{
    private static readonly Regex WhatsAppRegex = new(@"^\+?[0-9]*$");
    private static readonly Regex AmountRegex = new(@"^[0-9]*\.?[0-9]*$");
    private static readonly Regex IntRegex = new(@"^[0-9]*$");

    public POSView()
    {
        InitializeComponent();
    }

    private void WhatsAppPreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        var textBox = (TextBox)sender;
        var newText = textBox.Text.Remove(textBox.SelectionStart, textBox.SelectionLength) + e.Text;
        e.Handled = !WhatsAppRegex.IsMatch(newText);
    }

    private void WhatsAppPasting(object sender, DataObjectPastingEventArgs e)
    {
        if (e.DataObject.GetDataPresent(typeof(string)))
        {
            var pasted = (string)e.DataObject.GetData(typeof(string))!;
            var textBox = (TextBox)sender;
            var newText = textBox.Text.Remove(textBox.SelectionStart, textBox.SelectionLength) + pasted;
            if (!WhatsAppRegex.IsMatch(newText))
                e.CancelCommand();
        }
        else
        {
            e.CancelCommand();
        }
    }

    private void ExpenseAmountPreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        var textBox = (TextBox)sender;
        var newText = textBox.Text.Remove(textBox.SelectionStart, textBox.SelectionLength) + e.Text;
        e.Handled = !AmountRegex.IsMatch(newText);
    }

    private void ExpenseAmountPasting(object sender, DataObjectPastingEventArgs e)
    {
        if (e.DataObject.GetDataPresent(typeof(string)))
        {
            var pasted = (string)e.DataObject.GetData(typeof(string))!;
            var textBox = (TextBox)sender;
            var newText = textBox.Text.Remove(textBox.SelectionStart, textBox.SelectionLength) + pasted;
            if (!AmountRegex.IsMatch(newText))
                e.CancelCommand();
        }
        else
        {
            e.CancelCommand();
        }
    }

    private void CurtainNumericPreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        var textBox = (TextBox)sender;
        var newText = textBox.Text.Remove(textBox.SelectionStart, textBox.SelectionLength) + e.Text;
        e.Handled = !AmountRegex.IsMatch(newText);
    }

    private void CurtainNumericPasting(object sender, DataObjectPastingEventArgs e)
    {
        if (e.DataObject.GetDataPresent(typeof(string)))
        {
            var pasted = (string)e.DataObject.GetData(typeof(string))!;
            var textBox = (TextBox)sender;
            var newText = textBox.Text.Remove(textBox.SelectionStart, textBox.SelectionLength) + pasted;
            if (!AmountRegex.IsMatch(newText))
                e.CancelCommand();
        }
        else
        {
            e.CancelCommand();
        }
    }

    private void ProductPricePreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        var textBox = (TextBox)sender;
        var newText = textBox.Text.Remove(textBox.SelectionStart, textBox.SelectionLength) + e.Text;
        e.Handled = !AmountRegex.IsMatch(newText);
    }

    private void ProductPricePasting(object sender, DataObjectPastingEventArgs e)
    {
        if (e.DataObject.GetDataPresent(typeof(string)))
        {
            var pasted = (string)e.DataObject.GetData(typeof(string))!;
            var textBox = (TextBox)sender;
            var newText = textBox.Text.Remove(textBox.SelectionStart, textBox.SelectionLength) + pasted;
            if (!AmountRegex.IsMatch(newText))
                e.CancelCommand();
        }
        else
        {
            e.CancelCommand();
        }
    }

    private void ProductQtyPreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        var textBox = (TextBox)sender;
        var newText = textBox.Text.Remove(textBox.SelectionStart, textBox.SelectionLength) + e.Text;
        e.Handled = !IntRegex.IsMatch(newText);
    }

    private void ProductQtyPasting(object sender, DataObjectPastingEventArgs e)
    {
        if (e.DataObject.GetDataPresent(typeof(string)))
        {
            var pasted = (string)e.DataObject.GetData(typeof(string))!;
            var textBox = (TextBox)sender;
            var newText = textBox.Text.Remove(textBox.SelectionStart, textBox.SelectionLength) + pasted;
            if (!IntRegex.IsMatch(newText))
                e.CancelCommand();
        }
        else
        {
            e.CancelCommand();
        }
    }
}
