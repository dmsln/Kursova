using System.Collections.ObjectModel;
using System.IO;
using CardCollector.Infrastructure;
using CardCollector.Models;
using CardCollector.Services;

namespace CardCollector.ViewModels;

// ViewModel головного вікна: колекція, фільтри, підсумок і команди меню
public class MainViewModel : ObservableObject
{
    public const string AllCategories = "Усі категорії";

    private readonly IStorage _storage;
    private readonly ITradeService _trade;
    private readonly IDialogService _dialogs;
    private readonly IWindowService _windows;
    private readonly CardCatalog _catalog;
    private readonly CollectionData _data;
    private readonly string _collectionPath;
    private readonly List<CardItem> _items;

    private StatusFilter _selectedStatus = StatusFilter.All;
    private string _selectedCategory = AllCategories;
    private string _searchText = "";
    private string _statusMessage = "Готово";

    public MainViewModel(User user, CardCatalog catalog, CollectionData data, string collectionPath,
        IStorage storage, ITradeService trade, IDialogService dialogs, IWindowService windows)
    {
        _storage = storage;
        _trade = trade;
        User = user;
        _catalog = catalog;
        _data = data;
        _collectionPath = collectionPath;
        _dialogs = dialogs;
        _windows = windows;

        if (string.IsNullOrWhiteSpace(_data.Nickname)) _data.Nickname = user.Login;

        _items = catalog.Cards
            .OrderBy(c => c.Id)
            .Select(c => new CardItem(c, data.Counts.TryGetValue(c.Id, out int n) ? n : 0))
            .ToList();

        Categories = catalog.Cards.Select(c => c.Category).Distinct().Prepend(AllCategories).ToList();

        IncrementCommand = new RelayCommand(p => ChangeCount(p as CardItem, +1), p => p is CardItem { Count: < CardItem.MaxCount });
        // «−» доступна лише для картки, якої є хоча б одна копія; «+» – поки не досягнуто максимуму
        DecrementCommand = new RelayCommand(p => ChangeCount(p as CardItem, -1), p => p is CardItem { Count: > 0 });
        TradeCommand = new RelayCommand(OpenTrade);
        ExportReportCommand = new RelayCommand(ExportReport);
        ResetCommand = new RelayCommand(Reset);
        LogoutCommand = new RelayCommand(() => Close(MainResult.Logout));
        ExitCommand = new RelayCommand(() => Close(MainResult.Exit));
        AboutCommand = new RelayCommand(() => _dialogs.ShowInfo(
            "Колекціонер карток\nОблік колекції та обмін дублікатами.\n\nWPF, .NET 8, патерн MVVM",
            "Про програму"));

        ApplyFilter();
    }

    // Подія для вікна: ViewModel просить закрити його
    public event Action CloseRequested;

    public User User { get; }
    public MainResult Result { get; private set; } = MainResult.Exit;

    public string Title => $"Колекціонер карток — {_catalog.Title}";
    public string UserText => $"Користувач: {User.Login}";

    // Картки, що відповідають фільтрам (джерело для ItemsControl)
    public ObservableCollection<CardItem> VisibleCards { get; } = new();
    public IReadOnlyList<CardItem> AllCards => _items;
    public List<string> Categories { get; }

    public RelayCommand IncrementCommand { get; }
    public RelayCommand DecrementCommand { get; }
    public RelayCommand TradeCommand { get; }
    public RelayCommand ExportReportCommand { get; }
    public RelayCommand ResetCommand { get; }
    public RelayCommand LogoutCommand { get; }
    public RelayCommand ExitCommand { get; }
    public RelayCommand AboutCommand { get; }

    // ---------- Фільтри ----------

    public StatusFilter SelectedStatus
    {
        get => _selectedStatus;
        set
        {
            if (SetProperty(ref _selectedStatus, value)) ApplyFilter();
        }
    }

    public string SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (SetProperty(ref _selectedCategory, value ?? AllCategories)) ApplyFilter();
        }
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value ?? "")) ApplyFilter();
        }
    }

    public bool Matches(CardItem item)
    {
        bool statusOk = _selectedStatus switch
        {
            StatusFilter.Need => !item.IsOwned,
            StatusFilter.Have => item.IsOwned,
            StatusFilter.Spare => item.HasSpare,
            _ => true
        };
        if (!statusOk) return false;

        if (_selectedCategory != AllCategories && item.Category != _selectedCategory)
            return false;

        string text = _searchText.Trim();
        return text.Length == 0
               || item.Name.Contains(text, StringComparison.CurrentCultureIgnoreCase)
               || item.Id.ToString() == text.TrimStart('№');
    }

    private void ApplyFilter()
    {
        var filtered = _items.Where(Matches).ToList();

        // Список перебудовується лише тоді, коли склад справді змінився
        if (!filtered.SequenceEqual(VisibleCards))
        {
            VisibleCards.Clear();
            foreach (CardItem item in filtered) VisibleCards.Add(item);
        }

        OnPropertyChanged(nameof(ShownText));
        OnPropertyChanged(nameof(IsEmpty));
        UpdateSummary();
    }

    public string ShownText => $"Показано: {VisibleCards.Count} з {_items.Count}";
    public bool IsEmpty => VisibleCards.Count == 0;

    // ---------- Підсумок ----------

    public int TotalCount => _items.Count;
    public int OwnedCount => _items.Count(i => i.IsOwned);
    public string ProgressText => $"Зібрано {OwnedCount} з {TotalCount}";
    public string PercentText => TotalCount == 0 ? "0%" : $"{OwnedCount * 100 / TotalCount}%";
    public string SpareText => $"Дублікатів: {_items.Sum(i => i.Spare)}";

    public string CategoryText => string.Join("   ·   ", _items
        .GroupBy(i => i.Category)
        .Select(g => $"{g.Key}: {g.Count(i => i.IsOwned)}/{g.Count()}"));

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    private void UpdateSummary()
    {
        OnPropertyChanged(nameof(OwnedCount));
        OnPropertyChanged(nameof(ProgressText));
        OnPropertyChanged(nameof(PercentText));
        OnPropertyChanged(nameof(SpareText));
        OnPropertyChanged(nameof(CategoryText));
    }

    // ---------- Дії ----------

    private void ChangeCount(CardItem item, int delta)
    {
        if (item == null) return;

        item.Count += delta;
        AfterCollectionChanged();
    }

    private void AfterCollectionChanged()
    {
        ApplyFilter();
        // Кількості змінились – кнопки «+» і «−» перевіряють CanExecute заново
        IncrementCommand.RaiseCanExecuteChanged();
        DecrementCommand.RaiseCanExecuteChanged();
        Save();
    }

    private void OpenTrade()
    {
        var trade = new TradeViewModel(_items, _data, _catalog.Title, _storage, _trade, _dialogs);
        _windows.ShowTrade(trade);

        AfterCollectionChanged();
    }

    private void ExportReport()
    {
        string path = _dialogs.ShowSaveFile("Зберегти звіт", "Текстовий файл (*.txt)|*.txt", "Чого бракує.txt");
        if (path == null) return;

        try
        {
            _storage.ExportReport(path, _catalog.Title, _items);
            StatusMessage = "Звіт збережено: " + path;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            StatusMessage = "Не вдалося зберегти звіт: " + ex.Message;
        }
    }

    private void Reset()
    {
        if (!_dialogs.Confirm("Обнулити кількість усіх карток?", "Скинути колекцію")) return;

        foreach (CardItem item in _items) item.Count = 0;

        AfterCollectionChanged();
        StatusMessage = "Колекцію скинуто";
    }

    private void Close(MainResult result)
    {
        Result = result;
        CloseRequested?.Invoke();
    }

    // Викликається вікном під час закриття
    public void OnClosing() => Save();

    public void Save()
    {
        foreach (CardItem item in _items)
        {
            if (item.Count > 0) _data.Counts[item.Id] = item.Count;
            else _data.Counts.Remove(item.Id);
        }

        try
        {
            _storage.SaveCollection(_data, _collectionPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            StatusMessage = "Не вдалося зберегти колекцію: " + ex.Message;
        }
    }
}
