using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using CardCollector.Models;

namespace CardCollector.Services;

// Робота з файлами JSON і текстовим звітом. ViewModel звертаються до неї через інтерфейс IStorage.
public class Storage : IStorage
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public const string ExchangesFolderName = "Обміни";

    // Папки можна змінити (наприклад, для тестів).
    // За замовчуванням дані користувачів – у %AppData%\CardCollector, файли обміну – у папці проєкту\Обміни.
    public Storage(string dataFolder = null, string exchangesFolder = null)
    {
        DataFolder = dataFolder ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CardCollector");
        ExchangesFolder = exchangesFolder ?? Path.Combine(FindProjectFolder(), ExchangesFolderName);
    }

    public string DataFolder { get; }
    public string ExchangesFolder { get; }

    // Папка проєкту – та, де лежить CardCollector.csproj. Програма запускається з bin\Debug\...,
    // тому шукаємо файл проєкту в батьківських папках. Якщо його немає (програму скопійовано
    // окремо від вихідного коду), використовується папка з програмою.
    private static string FindProjectFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (int i = 0; i < 6 && dir != null; i++, dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "CardCollector.csproj")))
                return dir.FullName;
        }
        return AppContext.BaseDirectory;
    }

    // Створює папку обмінів, якщо її ще немає
    public string EnsureExchangesFolder()
    {
        Directory.CreateDirectory(ExchangesFolder);
        return ExchangesFolder;
    }

    // Файл обміну зберігається в папці обмінів під іменем обмін_<псевдонім>.json
    public string OfferPathFor(string nickname)
    {
        string safeName = string.Concat(nickname.Split(Path.GetInvalidFileNameChars()));
        return Path.Combine(EnsureExchangesFolder(), $"обмін_{safeName}.json");
    }

    public string CatalogPath => Path.Combine(AppContext.BaseDirectory, "Data", "cards.json");
    public string UsersPath => Path.Combine(DataFolder, "users.json");

    // Кожен користувач має власний файл колекції
    public string CollectionPathFor(User user)
        => Path.Combine(DataFolder, "collections", user.Key + ".json");

    public CardCatalog LoadCatalog(string path = null)
    {
        path ??= CatalogPath;

        if (!File.Exists(path))
            throw new FileNotFoundException("Не знайдено файл каталогу карток: " + path);

        CardCatalog catalog;
        using (FileStream stream = new(path, FileMode.Open, FileAccess.Read))
        {
            catalog = JsonSerializer.Deserialize<CardCatalog>(stream, Options);
        }

        if (catalog?.Cards == null || catalog.Cards.Count == 0)
            throw new InvalidDataException("Каталог карток порожній.");

        if (catalog.Cards.Select(c => c.Id).Distinct().Count() != catalog.Cards.Count)
            throw new InvalidDataException("У каталозі є картки з однаковими номерами.");

        return catalog;
    }

    public CollectionData LoadCollection(string path)
    {
        if (!File.Exists(path)) return new CollectionData();

        using FileStream stream = new(path, FileMode.Open, FileAccess.Read);
        CollectionData data = JsonSerializer.Deserialize<CollectionData>(stream, Options) ?? new CollectionData();
        data.Counts ??= new Dictionary<int, int>();
        return data;
    }

    public void SaveCollection(CollectionData data, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));

        using FileStream stream = new(path, FileMode.Create, FileAccess.Write);
        JsonSerializer.Serialize(stream, data, Options);
    }

    // Пошкоджений файл колекції не видаляємо, а перейменовуємо
    public void BackupBrokenFile(string path)
    {
        if (File.Exists(path))
            File.Move(path, path + ".bad", true);
    }

    // ---------- Користувачі ----------

    public List<User> LoadUsers(string path)
    {
        if (!File.Exists(path)) return new List<User>();

        using FileStream stream = new(path, FileMode.Open, FileAccess.Read);
        return JsonSerializer.Deserialize<List<User>>(stream, Options) ?? new List<User>();
    }

    public void SaveUsers(List<User> users, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));

        using FileStream stream = new(path, FileMode.Create, FileAccess.Write);
        JsonSerializer.Serialize(stream, users, Options);
    }

    public void SaveOffer(string path, TradeOffer offer)
    {
        using FileStream stream = new(path, FileMode.Create, FileAccess.Write);
        JsonSerializer.Serialize(stream, offer, Options);
    }

    public TradeOffer LoadOffer(string path)
    {
        using FileStream stream = new(path, FileMode.Open, FileAccess.Read);
        TradeOffer offer = JsonSerializer.Deserialize<TradeOffer>(stream, Options)
                           ?? throw new JsonException("Файл обміну порожній.");
        offer.Need ??= new List<int>();
        offer.Spare ??= new List<int>();
        return offer;
    }

    public void ExportReport(string path, string title, IEnumerable<CardItem> items)
    {
        var list = items.ToList();
        var missing = list.Where(i => !i.IsOwned).ToList();
        var spare = list.Where(i => i.HasSpare).ToList();

        using StreamWriter writer = new(path, false, Encoding.UTF8);

        writer.WriteLine($"Колекція «{title}»");
        writer.WriteLine($"Зібрано: {list.Count(i => i.IsOwned)} з {list.Count}");
        writer.WriteLine($"Дублікатів: {list.Sum(i => i.Spare)}");
        writer.WriteLine(new string('-', 40));

        writer.WriteLine($"Бракує ({missing.Count}):");
        foreach (var group in missing.GroupBy(i => i.Category))
        {
            writer.WriteLine($"  {group.Key}:");
            foreach (CardItem item in group)
                writer.WriteLine($"    {item.Number} {item.Name}");
        }

        writer.WriteLine();
        writer.WriteLine($"Дублікати ({spare.Count}):");
        foreach (CardItem item in spare)
            writer.WriteLine($"  {item.Number} {item.Name} - зайвих: {item.Spare}");
    }
}
