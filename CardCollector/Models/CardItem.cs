using CardCollector.Infrastructure;

namespace CardCollector.Models;

// Картка з каталогу разом із кількістю копій у колекції користувача
public class CardItem : ObservableObject
{
    public const int MaxCount = 99;

    private int _count;

    public CardItem(Card card, int count)
    {
        Card = card ?? throw new ArgumentNullException(nameof(card));
        _count = Math.Clamp(count, 0, MaxCount);
    }

    public Card Card { get; }

    public int Id => Card.Id;
    public string Name => Card.Name;
    public string Category => Card.Category;
    public string Description => Card.Description;
    public string Number => $"№{Id:00}";
    public string Label => $"{Number} · {Category}";

    public int Count
    {
        get => _count;
        set
        {
            if (!SetProperty(ref _count, Math.Clamp(value, 0, MaxCount))) return;

            // Похідні властивості залежать від Count, тому теж сповіщаємо про них
            OnPropertyChanged(nameof(IsOwned));
            OnPropertyChanged(nameof(HasSpare));
            OnPropertyChanged(nameof(Spare));
        }
    }

    public bool IsOwned => _count > 0;
    public bool HasSpare => _count > 1;
    public int Spare => _count > 1 ? _count - 1 : 0;
}
