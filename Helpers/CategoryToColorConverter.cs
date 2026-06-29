using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace EzzAgencyPOS.Helpers
{
    public class CategoryToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var category = value as string;
            return category switch
            {
                "راتب" => new SolidColorBrush(Color.FromRgb(0x21, 0x96, 0xF3)),
                "التزام شهري" => new SolidColorBrush(Color.FromRgb(0x9C, 0x27, 0xB0)),
                "تسويق" => new SolidColorBrush(Color.FromRgb(0xFF, 0x7A, 0x1A)),
                _ => new SolidColorBrush(Color.FromRgb(0x6B, 0x72, 0x80))
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}