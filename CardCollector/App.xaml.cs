using System.IO;
using System.Text.Json;
using System.Windows;
using CardCollector.Models;
using CardCollector.Services;
using CardCollector.ViewModels;

namespace CardCollector;

// Точка входу: тут створюються сервіси і ViewModel (корінь композиції MVVM)
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Усі залежності створюються тут і передаються у ViewModel через конструктори
        IStorage storage = new Storage();
        ITradeService trade = new TradeService();
        IDialogService dialogs = new DialogService();
        IAuthService auth = new AuthService(storage);
        IWindowService windows = new WindowService(auth);

        // Папка для файлів обміну створюється автоматично під час запуску
        try
        {
            storage.EnsureExchangesFolder();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            dialogs.ShowWarning("Не вдалося створити папку обмінів: " + ex.Message, "Папка обмінів");
        }

        CardCatalog catalog;
        try
        {
            catalog = storage.LoadCatalog();
        }
        catch (Exception ex) when (ex is IOException or JsonException or InvalidDataException)
        {
            dialogs.ShowError(ex.Message, "Не вдалося завантажити каталог карток");
            Shutdown();
            return;
        }

        // Цикл «вхід → головне вікно»: після виходу з облікового запису знову показується вхід
        while (true)
        {
            User user = windows.ShowLogin();
            if (user == null) break;

            string path = storage.CollectionPathFor(user);
            CollectionData data = LoadCollection(storage, path, dialogs);
            if (data == null) break;

            var main = new MainViewModel(user, catalog, data, path, storage, trade, dialogs, windows);
            if (windows.ShowMain(main) != MainResult.Logout) break;
        }

        Shutdown();
    }

    private static CollectionData LoadCollection(IStorage storage, string path, IDialogService dialogs)
    {
        try
        {
            return storage.LoadCollection(path);
        }
        catch (JsonException)
        {
            // Пошкоджений файл не видаляємо, а зберігаємо з розширенням .bad
            storage.BackupBrokenFile(path);
            dialogs.ShowWarning(
                "Файл колекції пошкоджений, тому створено нову колекцію.\nСтарий файл збережено з розширенням .bad",
                "Увага");
            return new CollectionData();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            dialogs.ShowError(ex.Message, "Не вдалося відкрити файл колекції");
            return null;
        }
    }
}
