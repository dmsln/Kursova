using System.ComponentModel;
using CardCollector.Infrastructure;
using CardCollector.Models;
using CardCollector.Services;

namespace CardCollector.ViewModels;

// ViewModel вікна входу та реєстрації.
// IDataErrorInfo дає підказки біля полів (червона рамка і ToolTip) після першої спроби.
public class LoginViewModel : ObservableObject, IDataErrorInfo
{
    private readonly IAuthService _auth;

    private string _login = "";
    private string _password = "";
    private string _confirmPassword = "";
    private string _errorMessage = "";
    private bool _isRegisterMode;
    private bool _showErrors;
    private bool _isPasswordVisible;

    public LoginViewModel(IAuthService auth)
    {
        _auth = auth;

        SubmitCommand = new RelayCommand(Submit);
        SwitchModeCommand = new RelayCommand(() => IsRegisterMode = !IsRegisterMode);
    }

    // Подія для вікна: автентифікація пройшла, вікно можна закрити
    public event Action LoginSucceeded;

    public User AuthenticatedUser { get; private set; }

    public RelayCommand SubmitCommand { get; }
    public RelayCommand SwitchModeCommand { get; }

    public string Login
    {
        get => _login;
        set
        {
            if (SetProperty(ref _login, value)) ErrorMessage = "";
        }
    }

    public string Password
    {
        get => _password;
        set
        {
            if (!SetProperty(ref _password, value)) return;
            ErrorMessage = "";
            OnPropertyChanged(nameof(ConfirmPassword)); // перевірка збігу паролів
        }
    }

    public string ConfirmPassword
    {
        get => _confirmPassword;
        set
        {
            if (SetProperty(ref _confirmPassword, value)) ErrorMessage = "";
        }
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value)) OnPropertyChanged(nameof(HasError));
        }
    }

    public bool HasError => !string.IsNullOrEmpty(_errorMessage);

    public bool IsRegisterMode
    {
        get => _isRegisterMode;
        set
        {
            if (!SetProperty(ref _isRegisterMode, value)) return;

            _showErrors = false;
            ConfirmPassword = "";
            ErrorMessage = "";
            OnPropertyChanged(nameof(Header));
            OnPropertyChanged(nameof(SubmitText));
            OnPropertyChanged(nameof(SwitchText));
            RefreshValidation();
        }
    }

    // Перемикач «показати пароль»: вікно показує або PasswordBox, або звичайний TextBox
    public bool IsPasswordVisible
    {
        get => _isPasswordVisible;
        set => SetProperty(ref _isPasswordVisible, value);
    }

    public string Header => _isRegisterMode ? "Реєстрація" : "Вхід";
    public string SubmitText => _isRegisterMode ? "Зареєструватися" : "Увійти";
    public string SwitchText => _isRegisterMode ? "Уже маю обліковий запис – увійти" : "Немає облікового запису? Зареєструватися";

    // ---------- IDataErrorInfo ----------

    public string Error => null;

    public string this[string columnName]
    {
        get
        {
            // Підказки показуються лише після першої спроби та лише при реєстрації,
            // щоб під час входу не розкривати вимоги до чужих паролів
            if (!_showErrors || !_isRegisterMode) return null;

            return columnName switch
            {
                nameof(Login) => CredentialRules.ValidateLogin(Login),
                nameof(Password) => CredentialRules.ValidatePassword(Password),
                nameof(ConfirmPassword) => Password == ConfirmPassword ? null : "Паролі не збігаються.",
                _ => null
            };
        }
    }

    // ---------- Дії ----------

    private void Submit()
    {
        _showErrors = true;
        RefreshValidation();

        AuthResult result = _isRegisterMode
            ? _auth.Register(Login, Password, ConfirmPassword)
            : _auth.Login(Login, Password);

        if (!result.Success)
        {
            ErrorMessage = result.Error;
            return;
        }

        AuthenticatedUser = result.User;
        LoginSucceeded?.Invoke();
    }

    private void RefreshValidation()
    {
        OnPropertyChanged(nameof(Login));
        OnPropertyChanged(nameof(Password));
        OnPropertyChanged(nameof(ConfirmPassword));
    }
}
