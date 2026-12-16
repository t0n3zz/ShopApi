using System.Windows;
using Marketplace.App.Services;

namespace Marketplace.App.Views;

public partial class LoginWindow : Window
{
    private readonly ApiService _api;

    public LoginWindow(ApiService api)
    {
        InitializeComponent();
        _api = api;
    }

    private async void Login_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(LoginBox.Text) || string.IsNullOrEmpty(PasswordBox.Password))
        {
            MessageText.Text = "Заполните логин и пароль";
            return;
        }

        var error = await _api.LoginAsync(LoginBox.Text.Trim(), PasswordBox.Password);
        if (error != null)
        {
            MessageText.Text = error;
            return;
        }

        new CatalogWindow(_api).Show();
        Close();
    }

    private async void Register_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(LoginBox.Text) || string.IsNullOrEmpty(PasswordBox.Password))
        {
            MessageText.Text = "Заполните логин и пароль";
            return;
        }
        if (PasswordBox.Password != RepeatPasswordBox.Password)
        {
            MessageText.Text = "Пароли не совпадают";
            return;
        }

        var error = await _api.RegisterAsync(LoginBox.Text.Trim(), PasswordBox.Password, RepeatPasswordBox.Password);
        MessageText.Text = error ?? "Регистрация прошла успешно, теперь войдите";
    }

    private void Guest_Click(object sender, RoutedEventArgs e)
    {
        new CatalogWindow(_api).Show();
        Close();
    }
}
