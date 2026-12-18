using System.Text.RegularExpressions;

namespace CardCollector.Models;

// Правила для логіна і пароля. Використовуються і сервісом автентифікації,
// і LoginViewModel для підказок біля полів, тому винесені в окремий клас моделі.
public static class CredentialRules
{
    public const int MinLoginLength = 3;
    public const int MaxLoginLength = 20;
    public const int MinPasswordLength = 6;

    private static readonly Regex LoginPattern = new(@"^[\p{L}\p{Nd}_]+$");

    // Повертає текст помилки або null, якщо логін коректний
    public static string ValidateLogin(string login)
    {
        login = login?.Trim() ?? "";

        if (login.Length == 0) return "Введіть логін.";
        if (login.Length < MinLoginLength || login.Length > MaxLoginLength)
            return $"Логін має містити від {MinLoginLength} до {MaxLoginLength} символів.";
        if (!LoginPattern.IsMatch(login))
            return "Логін може містити лише літери, цифри та символ «_».";
        return null;
    }

    // Повертає текст помилки або null, якщо пароль коректний
    public static string ValidatePassword(string password)
    {
        password ??= "";

        if (password.Length == 0) return "Введіть пароль.";
        if (password.Length < MinPasswordLength)
            return $"Пароль має містити щонайменше {MinPasswordLength} символів.";
        if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
            return "Пароль має містити хоча б одну літеру та одну цифру.";
        return null;
    }
}
