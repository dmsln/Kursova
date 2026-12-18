using System.Globalization;
using System.Windows.Data;

namespace CardCollector.Converters;

// Дозволяє прив'язати групу RadioButton до однієї властивості-переліку у ViewModel.
// ConverterParameter – назва значення переліку, яке відповідає кнопці.
public class EnumToBoolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value != null && parameter != null && value.ToString() == parameter.ToString();

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => value is true && parameter != null
            ? Enum.Parse(targetType, parameter.ToString())
            : Binding.DoNothing;
}
