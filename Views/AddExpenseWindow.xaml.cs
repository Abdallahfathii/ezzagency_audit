using System;
using System.Windows;

namespace EzzAgencyPOS.Views
{
    public partial class AddExpenseWindow : Window
    {
        public double ExpenseAmount { get; private set; }
        public string ExpenseNote { get; private set; } = string.Empty;

        public AddExpenseWindow()
        {
            InitializeComponent();
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            if (!double.TryParse(AmountTextBox.Text, out double amount) || amount <= 0)
            {
                MessageBox.Show("الرجاء إدخال مبلغ صحيح", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(NotesTextBox.Text))
            {
                MessageBox.Show("الرجاء إدخال وصف المصروف", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ExpenseAmount = amount;
            ExpenseNote = NotesTextBox.Text.Trim();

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
