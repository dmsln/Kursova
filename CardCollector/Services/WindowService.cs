using CardCollector.Models;
using CardCollector.ViewModels;
using CardCollector.Views;

namespace CardCollector.Services;

// Створює вікна, призначає їм ViewModel (DataContext) і закриває їх на запит ViewModel.
// Завдяки цьому у code-behind вікон залишається лише InitializeComponent().
public class WindowService : IWindowService
{
    private readonly IAuthService _auth;

    public WindowService(IAuthService auth)
    {
        _auth = auth;
    }

    public User ShowLogin()
    {
        var viewModel = new LoginViewModel(_auth);
        var window = new LoginWindow { DataContext = viewModel };

        viewModel.LoginSucceeded += () => window.DialogResult = true;
        window.ShowDialog();

        return viewModel.AuthenticatedUser;
    }

    public MainResult ShowMain(MainViewModel viewModel)
    {
        var window = new MainWindow { DataContext = viewModel };

        viewModel.CloseRequested += () => window.Close();
        window.Closing += (_, _) => viewModel.OnClosing();
        window.ShowDialog();

        return viewModel.Result;
    }

    public void ShowTrade(TradeViewModel viewModel)
    {
        var window = new TradeWindow
        {
            DataContext = viewModel,
            Owner = System.Windows.Application.Current.Windows
                .OfType<System.Windows.Window>().FirstOrDefault(w => w.IsActive)
        };

        window.Closing += (_, _) => viewModel.OnClosing();
        window.ShowDialog();
    }
}
