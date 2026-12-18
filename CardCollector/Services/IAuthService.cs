using CardCollector.Models;

namespace CardCollector.Services;

// Реєстрація та вхід користувача
public interface IAuthService
{
    AuthResult Register(string login, string password, string confirmPassword);
    AuthResult Login(string login, string password);
}
