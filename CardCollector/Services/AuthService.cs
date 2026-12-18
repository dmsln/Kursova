using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using CardCollector.Models;

namespace CardCollector.Services;

// Проста автентифікація: реєстрація і вхід за логіном та паролем.
// Облікові записи зберігаються у users.json, паролі – у вигляді солі та хешу PBKDF2.
public class AuthService : IAuthService
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 100_000;

    private readonly IStorage _storage;
    private readonly string _usersPath;

    public AuthService(IStorage storage)
    {
        _storage = storage;
        _usersPath = storage.UsersPath;
    }

    // ---------- Реєстрація та вхід ----------

    public AuthResult Register(string login, string password, string confirmPassword)
    {
        login = login?.Trim() ?? "";

        string error = CredentialRules.ValidateLogin(login) ?? CredentialRules.ValidatePassword(password);
        if (error != null) return AuthResult.Fail(error);
        if (password != confirmPassword) return AuthResult.Fail("Паролі не збігаються.");

        List<User> users;
        try
        {
            users = _storage.LoadUsers(_usersPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return AuthResult.Fail("Не вдалося прочитати список користувачів: " + ex.Message);
        }

        if (users.Any(u => string.Equals(u.Login, login, StringComparison.OrdinalIgnoreCase)))
            return AuthResult.Fail("Користувач з таким логіном уже існує.");

        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        var user = new User
        {
            Login = login,
            Salt = Convert.ToBase64String(salt),
            PasswordHash = Convert.ToBase64String(HashPassword(password, salt)),
            Registered = DateTime.Now
        };
        users.Add(user);

        try
        {
            _storage.SaveUsers(users, _usersPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return AuthResult.Fail("Не вдалося зберегти користувача: " + ex.Message);
        }

        return AuthResult.Ok(user);
    }

    public AuthResult Login(string login, string password)
    {
        login = login?.Trim() ?? "";

        if (login.Length == 0 || string.IsNullOrEmpty(password))
            return AuthResult.Fail("Введіть логін і пароль.");

        List<User> users;
        try
        {
            users = _storage.LoadUsers(_usersPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return AuthResult.Fail("Не вдалося прочитати список користувачів: " + ex.Message);
        }

        User user = users.FirstOrDefault(u =>
            string.Equals(u.Login, login, StringComparison.OrdinalIgnoreCase));

        // Однакове повідомлення для неіснуючого логіна і невірного пароля,
        // щоб не підказувати, які логіни зареєстровані
        if (user == null || !VerifyPassword(password, user))
            return AuthResult.Fail("Невірний логін або пароль.");

        return AuthResult.Ok(user);
    }

    // ---------- Хешування ----------

    private static byte[] HashPassword(string password, byte[] salt)
        => Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);

    private static bool VerifyPassword(string password, User user)
    {
        try
        {
            byte[] salt = Convert.FromBase64String(user.Salt);
            byte[] expected = Convert.FromBase64String(user.PasswordHash);
            byte[] actual = HashPassword(password, salt);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false; // запис користувача пошкоджений
        }
    }
}
