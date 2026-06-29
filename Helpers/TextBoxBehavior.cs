using System.Windows;
using System.Windows.Controls;

namespace EzzAgencyPOS.Helpers;

public static class TextBoxBehavior
{
    public static readonly DependencyProperty SelectAllOnFocusProperty =
        DependencyProperty.RegisterAttached("SelectAllOnFocus", typeof(bool), typeof(TextBoxBehavior),
            new PropertyMetadata(false, OnSelectAllOnFocusChanged));

    public static bool GetSelectAllOnFocus(TextBox tb) => (bool)tb.GetValue(SelectAllOnFocusProperty);
    public static void SetSelectAllOnFocus(TextBox tb, bool value) => tb.SetValue(SelectAllOnFocusProperty, value);

    private static void OnSelectAllOnFocusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBox tb) return;
        if ((bool)e.NewValue)
        {
            tb.GotFocus += OnGotFocus;
            tb.LostFocus += OnLostFocus;
        }
        else
        {
            tb.GotFocus -= OnGotFocus;
            tb.LostFocus -= OnLostFocus;
        }
    }

    private static void OnGotFocus(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox tb && !tb.IsReadOnly)
        {
            tb.Dispatcher.BeginInvoke(new Action(() => tb.SelectAll()));
        }
    }

    private static void OnLostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox tb && !tb.IsReadOnly && string.IsNullOrWhiteSpace(tb.Text))
        {
            tb.Text = "0";
        }
    }
}
