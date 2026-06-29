using System;
using System.Windows;

namespace EzzAgencyPOS.Views
{
    public partial class AddMarketingWindow : Window
    {
        public string MarketingChannel => ChannelTextBox.Text.Trim();
        public double Amount { get; private set; }
        public string Notes => NotesTextBox.Text.Trim();

        public AddMarketingWindow()
        {
            InitializeComponent();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(ChannelTextBox.Text))
            {
                MessageBox.Show("الرجاء إدخال القناة أو الوسيلة التسويقية", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!double.TryParse(AmountTextBox.Text, out double amount) || amount <= 0)
            {
                MessageBox.Show("الرجاء إدخال مبلغ صحيح", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Amount = amount;
            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
