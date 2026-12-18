namespace CardCollector.Models;

// Результат реєстрації або входу
public class AuthResult
{
    private AuthResult(bool success, User user, string error)
    {
        Success = success;
        User = user;
        Error = error;
    }

    public bool Success { get; }
    public User User { get; }
    public string Error { get; }

    public static AuthResult Ok(User user) => new(true, user, null);
    public static AuthResult Fail(string error) => new(false, null, error);
}
