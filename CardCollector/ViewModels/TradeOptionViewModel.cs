using CardCollector.Infrastructure;
using CardCollector.Models;

namespace CardCollector.ViewModels;

// Рядок списку обміну з галочкою. Стан IsSelected потрібен лише вікну,
// тому це ViewModel, а не модель: у файли він не зберігається.
public class TradeOptionViewModel : ObservableObject
{
    private bool _isSelected;

    public TradeOptionViewModel(CardItem item)
    {
        Item = item;
    }

    public CardItem Item { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}
