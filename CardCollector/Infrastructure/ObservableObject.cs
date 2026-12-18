using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace CardCollector.Infrastructure;

// Базовий клас для моделей і ViewModel: реалізує INotifyPropertyChanged,
// щоб прив'язки (Binding) у XAML оновлювались автоматично.
public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    // Змінює поле і сповіщає інтерфейс, якщо значення справді змінилось
    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;

        field = value;
        OnPropertyChanged(name);
        return true;
    }
}
