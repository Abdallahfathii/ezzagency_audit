using System;
using System.Windows;

namespace EzzAgencyPOS.Views
{
    public partial class AddSalaryWindow : Window
    {
        public string EmployeeName => EmployeeNameTextBox.Text.Trim();
        public double Amount { get; private set; }

        public AddSalaryWindow()
        {
            InitializeComponent();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(EmployeeNameTextBox.Text))
            {
                MessageBox.Show("الرجاء إدخال اسم الموظف", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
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