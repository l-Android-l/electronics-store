using System;
using System.Globalization;
using System.Windows.Data;

namespace Яковлев.Converters
{
    public class QuantityToBoolConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null) return false;
            if (int.TryParse(value.ToString(), out int currentQuantity))
            {
                int minQuantity = parameter != null ? int.Parse(parameter.ToString()) : 1;
                return currentQuantity > minQuantity;
            }
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}