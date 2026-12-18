namespace CardCollector.Services;

// Діалоги та буфер обміну через інтерфейс: ViewModel не залежить від MessageBox і вікон WPF,
// тому її можна перевіряти без графічного інтерфейсу
public interface IDialogService
{
    void ShowInfo(string message, string title);
    void ShowWarning(string message, string title);
    void ShowError(string message, string title);
    bool Confirm(string message, string title);

    // Повертають вибраний шлях або null, якщо користувач скасував вибір
    string ShowSaveFile(string title, string filter, string fileName);
    string ShowOpenFile(string title, string filter, string initialDirectory = null);

    // Відкриває папку у Провіднику Windows
    void OpenFolder(string path);

    bool TrySetClipboard(string text);
}
