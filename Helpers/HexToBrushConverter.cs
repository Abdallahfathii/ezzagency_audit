using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace EzzAgencyPOS.Helpers;

public class HexToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string hex && !string.IsNullOrEmpty(hex))
        {
            try
            {
                var result = new BrushConverter().ConvertFromString(hex);
                if (result is SolidColorBrush brush) return brush;
            }
            catch { }
        }
        return new SolidColorBrush(Colors.Gray);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}