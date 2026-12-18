# Колекціонер карток

Програма для обліку колекції карток з обміном дублікатами (WPF, .NET 8, патерн MVVM).

## Як запустити

1. Встановіть Visual Studio 2022 з компонентом «Розробка класичних програм .NET» (потрібен .NET 8 SDK).
2. Відкрийте файл `CardCollector.sln`.
3. Натисніть F5. Спочатку відкриється вікно входу: натисніть «Зареєструватися», створіть обліковий запис і увійдіть.

Якщо на комп'ютері інша версія .NET, у файлі `CardCollector/CardCollector.csproj` змініть `net8.0-windows` на свою версію (наприклад, `net9.0-windows`).

## Структура (MVVM)

- `Models` – дані: картки, колекція, файл обміну, користувач.
- `ViewModels` – логіка вікон: `LoginViewModel`, `MainViewModel`, `TradeViewModel`.
- `Views` – вікна XAML; у code-behind лише `InitializeComponent()`.
- `Services` – файли (`Storage`), обмін (`TradeService`), автентифікація (`AuthService`), діалоги та вікна (`IDialogService`, `IWindowService`).
- `Infrastructure` – `ObservableObject` (INotifyPropertyChanged), `RelayCommand` (ICommand), `PasswordBoxHelper`.
- `Converters` – `EnumToBoolConverter` для кнопок-фільтрів.

## Де що лежить

- Користувачі: `%AppData%\CardCollector\users.json` (пароль зберігається як сіль + хеш PBKDF2-SHA256).
- Колекція кожного користувача: `%AppData%\CardCollector\collections\<логін>.json`.
- Каталог карток – файл `CardCollector/Data/cards.json` (48 карток набору «Хроніки Ейрона»). Щоб зібрати інший набір, замініть цей файл: номери карток мають бути унікальними.
- Файл обміну створюється у вікні «Обмін…» і надсилається другу, а файл друга відкривається там же.
