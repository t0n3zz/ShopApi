using System.Windows;
using Marketplace.App.Services;

namespace Marketplace.App.Views;

public partial class LoginWindow : Window
{
    private readonly ApiService _api;
    private bool _registerMode;

    public LoginWindow(ApiService api)
    {
        InitializeComponent();
        _api = api;
    }

    private void Switch_Click(object sender, RoutedEventArgs e)
    {
        _registerMode = !_registerMode;
        Title = _registerMode ? "Регистрация" : "Вход";
        MainButton.Content = _registerMode ? "Зарегистрироваться" : "Войти";
        SwitchButton.Content = _registerMode ? "Уже есть аккаунт? Войти" : "Нет аккаунта? Зарегистрироваться";
        RepeatPanel.Visibility = _registerMode ? Visibility.Visible : Visibility.Collapsed;
        RepeatPasswordBox.Password = "";
        MessageText.Text = "";
    }

    private async void Main_Click(object sender, RoutedEventArgs e)
    {
        var login = LoginBox.Text.Trim();
        var password = PasswordBox.Password;

        if (login == "" || password == "")
        {
            MessageText.Text = "Заполните логин и пароль";
            return;
        }

        if (_registerMode)
        {
            if (password.Length < 4)
            {
                MessageText.Text = "Пароль должен быть не короче 4 символов";
                return;
            }
            if (password != RepeatPasswordBox.Password)
            {
                MessageText.Text = "Пароли не совпадают";
                return;
            }
        }

        MainButton.IsEnabled = false;
        try
        {
            if (_registerMode)
            {
                var registerError = await _api.RegisterAsync(login, password, RepeatPasswordBox.Password);
                if (registerError != null)
                {
                    MessageText.Text = registerError;
                    return;
                }
            }

            var error = await _api.LoginAsync(login, password);
            if (error != null)
            {
                MessageText.Text = error;
                return;
            }

            if (_registerMode) MessageBox.Show("Регистрация прошла успешно", "Готово");
            new CatalogWindow(_api).Show();
            Close();
        }
        finally
        {
            MainButton.IsEnabled = true;
        }
    }

    private void Guest_Click(object sender, RoutedEventArgs e)
    {
        new CatalogWindow(_api).Show();
        Close();
    }
}
