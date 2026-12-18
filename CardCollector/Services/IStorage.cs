using CardCollector.Models;

namespace CardCollector.Services;

// Збереження та завантаження даних застосунку
public interface IStorage
{
    string DataFolder { get; }
    string ExchangesFolder { get; }
    string EnsureExchangesFolder();
    string OfferPathFor(string nickname);
    string CatalogPath { get; }
    string UsersPath { get; }
    string CollectionPathFor(User user);

    CardCatalog LoadCatalog(string path = null);
    CollectionData LoadCollection(string path);
    void SaveCollection(CollectionData data, string path);
    void BackupBrokenFile(string path);

    List<User> LoadUsers(string path);
    void SaveUsers(List<User> users, string path);

    void SaveOffer(string path, TradeOffer offer);
    TradeOffer LoadOffer(string path);
    void ExportReport(string path, string title, IEnumerable<CardItem> items);
}
