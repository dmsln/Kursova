using System.Windows;
using System.Windows.Controls;

namespace CardCollector.Infrastructure;

// Властивість PasswordBox.Password не підтримує прив'язку (з міркувань безпеки).
// Приєднана властивість BoundPassword дозволяє передати пароль у ViewModel без коду у вікні.
public static class PasswordBoxHelper
{
    // Значення за замовчуванням null (а не ""), щоб під час першої прив'язки до порожнього
    // рядка гарантовано спрацював OnBoundPasswordChanged і PasswordBox отримав обробник подій
    public static readonly DependencyProperty BoundPasswordProperty =
        DependencyProperty.RegisterAttached("BoundPassword", typeof(string), typeof(PasswordBoxHelper),
            new FrameworkPropertyMetadata(null,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnBoundPasswordChanged));

    private static readonly DependencyProperty IsUpdatingProperty =
        DependencyProperty.RegisterAttached("IsUpdating", typeof(bool), typeof(PasswordBoxHelper));

    public static string GetBoundPassword(DependencyObject d) => (string)d.GetValue(BoundPasswordProperty);

    public static void SetBoundPassword(DependencyObject d, string value) => d.SetValue(BoundPasswordProperty, value);

    private static void OnBoundPasswordChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not PasswordBox box) return;

        // Повторна відписка гарантує, що обробник не буде доданий двічі
        box.PasswordChanged -= Box_PasswordChanged;
        box.PasswordChanged += Box_PasswordChanged;

        // Якщо пароль змінено з ViewModel (наприклад, у полі «показати пароль»), оновлюємо PasswordBox
        string newValue = (string)e.NewValue ?? string.Empty;
        if (!(bool)box.GetValue(IsUpdatingProperty) && box.Password != newValue)
            box.Password = newValue;
    }

    private static void Box_PasswordChanged(object sender, RoutedEventArgs e)
    {
        var box = (PasswordBox)sender;
        box.SetValue(IsUpdatingProperty, true);
        SetBoundPassword(box, box.Password);
        box.SetValue(IsUpdatingProperty, false);
    }
}
