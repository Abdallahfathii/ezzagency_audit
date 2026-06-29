using System.Windows;

namespace EzzAgencyPOS.Views;

public partial class ConfirmCommentDialog : Window
{
    public string Comment => CommentTextBox.Text.Trim();

    public ConfirmCommentDialog()
    {
        InitializeComponent();
    }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
