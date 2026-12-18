using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace CardCollector.Converters;

// true → Visible, false → Collapsed. Якщо Invert = true, навпаки.
// Використовується, щоб показувати або PasswordBox, або TextBox з паролем.
public class BoolToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => (value is true) != Invert ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => (value is Visibility.Visible) != Invert;
}
