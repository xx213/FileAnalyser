using System.Globalization;
using System.Windows.Data;

namespace FileVault.Desktop.Converters
{
    /// <summary>
    /// Converts integer values to boolean (greater than 0 = true, else false).
    /// </summary>
    public class IntGreaterThanZeroConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is int intValue && intValue > 0;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
