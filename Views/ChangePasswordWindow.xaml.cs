using System;
using System.Windows;
using EzzAgencyPOS.Data;

namespace EzzAgencyPOS.Views
{
    public partial class ChangePasswordWindow : Window
    {
        private readonly int _userId;

        public ChangePasswordWindow(int userId)
        {
            InitializeComponent();
            _userId = userId;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var newPassword = NewPasswordBox.Password;
            var confirmPassword = ConfirmPasswordBox.Password;

            if (string.IsNullOrWhiteSpace(newPassword))
            {
                MessageBox.Show("الرجاء إدخال كلمة المرور");
                return;
            }

            if (newPassword != confirmPassword)
            {
                MessageBox.Show("كلمات المرور غير متطابقة");
                return;
            }

            try
            {
                using var context = new AppDbContext();
                var user = context.Users.Find(_userId);

                if (user != null)
                {
                    user.Password = AppDbContext.HashPassword(newPassword);
                    context.SaveChanges();

                    MessageBox.Show("تم تغيير كلمة المرور بنجاح");
                    Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"خطأ: {ex.Message}");
            }
        }
    }
}
