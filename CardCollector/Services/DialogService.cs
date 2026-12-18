using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.Win32;

namespace CardCollector.Services;

// Реалізація IDialogService для WPF
public class DialogService : IDialogService
{
    private static Window Owner =>
        Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive);

    public void ShowInfo(string message, string title) => Show(message, title, MessageBoxImage.Information);

    public void ShowWarning(string message, string title) => Show(message, title, MessageBoxImage.Warning);

    public void ShowError(string message, string title) => Show(message, title, MessageBoxImage.Error);

    public bool Confirm(string message, string title)
    {
        MessageBoxResult result = Owner == null
            ? MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question)
            : MessageBox.Show(Owner, message, title, MessageBoxButton.YesNo, MessageBoxImage.Question);
        return result == MessageBoxResult.Yes;
    }

    public string ShowSaveFile(string title, string filter, string fileName)
    {
        var dialog = new SaveFileDialog { Title = title, Filter = filter, FileName = fileName };
        return dialog.ShowDialog(Owner) == true ? dialog.FileName : null;
    }

    public string ShowOpenFile(string title, string filter, string initialDirectory = null)
    {
        var dialog = new OpenFileDialog { Title = title, Filter = filter, InitialDirectory = initialDirectory ?? "" };
        return dialog.ShowDialog(Owner) == true ? dialog.FileName : null;
    }

    public void OpenFolder(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            ShowError("Не вдалося відкрити папку: " + ex.Message, "Папка обмінів");
        }
    }

    public bool TrySetClipboard(string text)
    {
        try
        {
            Clipboard.SetText(text);
            return true;
        }
        catch (ExternalException)
        {
            return false; // буфер обміну зайнятий іншою програмою
        }
    }

    private static void Show(string message, string title, MessageBoxImage icon)
    {
        if (Owner == null) MessageBox.Show(message, title, MessageBoxButton.OK, icon);
        else MessageBox.Show(Owner, message, title, MessageBoxButton.OK, icon);
    }
}
