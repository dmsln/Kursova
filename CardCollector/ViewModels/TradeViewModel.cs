using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Text.Json;
using CardCollector.Infrastructure;
using CardCollector.Models;
using CardCollector.Services;

namespace CardCollector.ViewModels;

// ViewModel вікна обміну: файл пропозиції, файл друга, вибір карток і виконання обміну
public class TradeViewModel : ObservableObject, IDataErrorInfo
{
    public const int MaxNicknameLength = 30;
    private const string OfferFilter = "Файл обміну (*.json)|*.json";

    private readonly IReadOnlyList<CardItem> _items;
    private readonly CollectionData _data;
    private readonly string _catalogTitle;
    private readonly IStorage _storage;
    private readonly ITradeService _trade;
    private readonly IDialogService _dialogs;

    private string _nickname;
    private string _friendText = "Файл ще не відкрито";
    private string _infoText = "";
    private bool _nicknameTouched;

    public TradeViewModel(IReadOnlyList<CardItem> items, CollectionData data, string catalogTitle,
        IStorage storage, ITradeService trade, IDialogService dialogs)
    {
        _storage = storage;
        _trade = trade;
        _items = items;
        _data = data;
        _catalogTitle = catalogTitle;
        _dialogs = dialogs;
        _nickname = data.Nickname ?? "";

        ExportOfferCommand = new RelayCommand(ExportOffer);
        CopyTextCommand = new RelayCommand(CopyText);
        OpenFriendCommand = new RelayCommand(OpenFriend);
        OpenExchangesFolderCommand = new RelayCommand(() => _dialogs.OpenFolder(_storage.EnsureExchangesFolder()));
        ApplyCommand = new RelayCommand(Apply, () => SelectedGive + SelectedGet > 0);
    }

    public ObservableCollection<TradeOptionViewModel> Give { get; } = new();
    public ObservableCollection<TradeOptionViewModel> Get { get; } = new();

    public RelayCommand ExportOfferCommand { get; }
    public RelayCommand CopyTextCommand { get; }
    public RelayCommand OpenFriendCommand { get; }
    public RelayCommand OpenExchangesFolderCommand { get; }

    // Шлях до папки обмінів для підказки у вікні
    public string ExchangesFolder => _storage.ExchangesFolder;
    public RelayCommand ApplyCommand { get; }

    public string Nickname
    {
        get => _nickname;
        set
        {
            _nicknameTouched = true;
            SetProperty(ref _nickname, value ?? "");
        }
    }

    public string FriendText
    {
        get => _friendText;
        private set => SetProperty(ref _friendText, value);
    }

    public string InfoText
    {
        get => _infoText;
        private set => SetProperty(ref _infoText, value);
    }

    public string GiveHeader => $"Я можу віддати ({Give.Count})";
    public string GetHeader => $"Мені можуть віддати ({Get.Count})";

    public int SelectedGive => Give.Count(o => o.IsSelected);
    public int SelectedGet => Get.Count(o => o.IsSelected);
    public string SummaryText => $"Віддаю: {SelectedGive}   ·   Отримую: {SelectedGet}";

    // ---------- Валідація псевдоніма ----------

    public string Error => null;

    public string this[string columnName]
        => columnName == nameof(Nickname) && _nicknameTouched ? ValidateNickname(Nickname) : null;

    public static string ValidateNickname(string nickname)
    {
        nickname = nickname?.Trim() ?? "";
        if (nickname.Length == 0) return "Введіть псевдонім, щоб друг знав, від кого файл.";
        if (nickname.Length > MaxNicknameLength) return $"Псевдонім – не більше {MaxNicknameLength} символів.";
        return null;
    }

    private bool CheckNickname()
    {
        _nicknameTouched = true;
        OnPropertyChanged(nameof(Nickname));

        string error = ValidateNickname(Nickname);
        if (error == null) return true;

        InfoText = error;
        return false;
    }

    // ---------- Моя пропозиція ----------

    // Файл обміну зберігається автоматично в папку «Обміни» без діалогу вибору
    private void ExportOffer()
    {
        if (!CheckNickname()) return;

        try
        {
            string path = _storage.OfferPathFor(Nickname.Trim());
            _storage.SaveOffer(path, _trade.CreateOffer(Nickname.Trim(), _catalogTitle, _items));
            InfoText = "Файл збережено в папку обмінів: " + Path.GetFileName(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            InfoText = "Не вдалося зберегти файл: " + ex.Message;
        }
    }

    private void CopyText()
    {
        if (!CheckNickname()) return;

        string text = _trade.BuildChatText(Nickname.Trim(), _catalogTitle, _items);
        InfoText = _dialogs.TrySetClipboard(text)
            ? "Текст скопійовано. Вставте його в чат (Ctrl+V)."
            : "Буфер обміну зайнятий. Спробуйте ще раз.";
    }

    // ---------- Файл друга ----------

    private void OpenFriend()
    {
        string path = _dialogs.ShowOpenFile("Файл обміну друга", OfferFilter, _storage.EnsureExchangesFolder());
        if (path == null) return;

        TradeOffer friend;
        try
        {
            friend = _storage.LoadOffer(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            InfoText = "Не вдалося прочитати файл: " + ex.Message;
            return;
        }

        LoadFriendOffer(friend);
    }

    // Окремий метод, щоб логіку можна було перевірити без діалогу вибору файлу
    public void LoadFriendOffer(TradeOffer friend)
    {
        if (friend.Catalog != _catalogTitle)
        {
            _dialogs.ShowWarning(
                $"Друг збирає інший набір карток («{friend.Catalog}»), а у вас «{_catalogTitle}».\nПорівняти колекції неможливо.",
                "Різні набори");
            return;
        }

        var (give, get) = _trade.FindMatches(friend, _items);

        Fill(Give, give);
        Fill(Get, get);

        FriendText = $"Друг: {friend.Nickname}  ·  файл від {friend.Created:dd.MM.yyyy HH:mm}";
        InfoText = give.Count + get.Count == 0 ? "Збігів не знайдено." : "Позначте картки, які хочете обміняти.";
        RefreshLists();
    }

    private void Fill(ObservableCollection<TradeOptionViewModel> target, IEnumerable<CardItem> source)
    {
        foreach (TradeOptionViewModel option in target) option.PropertyChanged -= Option_PropertyChanged;
        target.Clear();

        foreach (CardItem item in source)
        {
            var option = new TradeOptionViewModel(item);
            option.PropertyChanged += Option_PropertyChanged;
            target.Add(option);
        }
    }

    private void Option_PropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TradeOptionViewModel.IsSelected)) RefreshSelection();
    }

    // ---------- Обмін ----------

    private void Apply()
    {
        var give = Give.Where(o => o.IsSelected).ToList();
        var get = Get.Where(o => o.IsSelected).ToList();

        if (give.Count != get.Count && !_dialogs.Confirm(
                $"Ви віддаєте карток: {give.Count}, а отримуєте: {get.Count}.\nКількість різна. Продовжити?",
                "Підтвердження обміну"))
            return;

        _trade.ApplyTrade(give.Select(o => o.Item), get.Select(o => o.Item));

        foreach (TradeOptionViewModel option in give.Concat(get)) option.PropertyChanged -= Option_PropertyChanged;
        foreach (TradeOptionViewModel option in give) Give.Remove(option);
        foreach (TradeOptionViewModel option in get) Get.Remove(option);

        InfoText = "Обмін виконано, кількості карток оновлено.";
        RefreshLists();
    }

    private void RefreshLists()
    {
        OnPropertyChanged(nameof(GiveHeader));
        OnPropertyChanged(nameof(GetHeader));
        RefreshSelection();
    }

    private void RefreshSelection()
    {
        OnPropertyChanged(nameof(SelectedGive));
        OnPropertyChanged(nameof(SelectedGet));
        OnPropertyChanged(nameof(SummaryText));
        ApplyCommand.RaiseCanExecuteChanged();
    }

    // Викликається вікном під час закриття: псевдонім запам'ятовується
    public void OnClosing()
    {
        if (ValidateNickname(Nickname) == null) _data.Nickname = Nickname.Trim();
    }
}
