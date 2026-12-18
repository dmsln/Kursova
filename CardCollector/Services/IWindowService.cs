using CardCollector.Models;
using CardCollector.ViewModels;

namespace CardCollector.Services;

// Відкриття вікон з ViewModel без прямого створення об'єктів Window
public interface IWindowService
{
    User ShowLogin();
    MainResult ShowMain(MainViewModel viewModel);
    void ShowTrade(TradeViewModel viewModel);
}
