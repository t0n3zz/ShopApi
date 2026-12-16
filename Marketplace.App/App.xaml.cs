using System.Windows;
using Marketplace.App.Services;
using Marketplace.App.Views;

namespace Marketplace.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var api = new ApiService();
        api.SessionExpired += () =>
        {
            MessageBox.Show("Сессия истекла, войдите заново", "Вход", MessageBoxButton.OK, MessageBoxImage.Information);
            var login = new LoginWindow(api);
            login.Show();
            foreach (var window in Windows.Cast<Window>().Where(w => w != login).Reverse().ToList())
                window.Close();
        };
        new LoginWindow(api).Show();
    }
}
