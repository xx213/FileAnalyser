using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace FileVault.Desktop.Converters;

/// <summary>
/// Converts boolean values to colors for display.
/// </summary>
public class BoolToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool isScanning)
        {
            return isScanning ? new SolidColorBrush(Colors.OrangeRed) : new SolidColorBrush(Colors.Green);
        }
        return new SolidColorBrush(Colors.Gray);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
