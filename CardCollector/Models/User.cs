namespace CardCollector.Models;

// Обліковий запис користувача. Пароль у відкритому вигляді не зберігається:
// у файл записується лише сіль і хеш PBKDF2.
public class User
{
    public string Login { get; set; } = "";
    public string Salt { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public DateTime Registered { get; set; } = DateTime.Now;

    // Ім'я файлу колекції будується з логіна без урахування регістру
    public string Key => Login.ToLowerInvariant();
}
