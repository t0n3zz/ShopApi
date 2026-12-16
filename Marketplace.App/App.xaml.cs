using System.Windows;
using Marketplace.App.Services;
using Marketplace.App.Views;

namespace Marketplace.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        new LoginWindow(new ApiService()).Show();
    }
}
