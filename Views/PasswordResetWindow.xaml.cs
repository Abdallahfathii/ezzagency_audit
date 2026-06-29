using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using EzzAgencyPOS.Data;

namespace EzzAgencyPOS.Views
{
    public partial class PasswordResetWindow : Window
    {
        private string _generatedCode = string.Empty;
        private int _userId;

        public PasswordResetWindow()
        {
            InitializeComponent();
        }

        private void SendCode_Click(object sender, RoutedEventArgs e)
        {
            var phone = PhoneNumberTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(phone))
            {
                MessageBox.Show("الرجاء إدخال رقم الهاتف");
                return;
            }

            try
            {
                using var context = new AppDbContext();

                var user = context.Users.FirstOrDefault(u => u.Phone == phone);

                if (user == null)
                {
                    MessageBox.Show("لم يتم العثور على مستخدم بهذا الرقم");
                    return;
                }

                _userId = user.Id;

                var random = new Random();
                _generatedCode = random.Next(100000, 999999).ToString();

                var message = $"رمز استعادة كلمة المرور الخاص بك هو: {_generatedCode}\n\nلا تشارك هذا الرمز مع أحد.";
                var encodedMessage = Uri.EscapeDataString(message);
                var url = $"https://wa.me/{phone}?text={encodedMessage}";

                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });

                MessageText.Text = "تم إرسال رمز التحقق إلى واتساب";
                MessageText.Foreground = System.Windows.Media.Brushes.Green;

                CodePanel.Visibility = Visibility.Visible;
                VerifyButton.Visibility = Visibility.Visible;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"خطأ: {ex.Message}");
            }
        }

        private void Verify_Click(object sender, RoutedEventArgs e)
        {
            var enteredCode = CodeTextBox.Text.Trim();

            if (enteredCode == _generatedCode)
            {
                var changePasswordWindow = new ChangePasswordWindow(_userId);
                changePasswordWindow.Owner = this;
                changePasswordWindow.ShowDialog();
                this.Close();
            }
            else
            {
                MessageBox.Show("رمز التحقق غير صحيح");
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
