using System.Windows;
using Marketplace.App.Models;
using Marketplace.App.Services;

namespace Marketplace.App.Views;

public partial class CatalogWindow : Window
{
    private readonly ApiService _api;

    public CatalogWindow(ApiService api)
    {
        InitializeComponent();
        _api = api;
        UserInfo.Text = _api.IsAuthenticated ? $"Вы вошли как {_api.Login}" : "Гость";
        LogoutButton.Content = _api.IsAuthenticated ? "Выйти" : "Войти";
        AdminButton.Visibility = _api.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
        Loaded += async (_, _) =>
        {
            CategoryCombo.ItemsSource = await _api.GetCategoriesAsync();
            await LoadProductsAsync();
        };
    }

    private async Task LoadProductsAsync()
    {
        var category = CategoryCombo.SelectedItem as CategoryModel;
        ProductsList.ItemsSource = await _api.GetProductsAsync(SearchBox.Text, category?.Id,
            Ui.ParseDecimal(MinPriceBox.Text), Ui.ParseDecimal(MaxPriceBox.Text));
    }

    private static ProductModel Product(object sender) => (ProductModel)((FrameworkElement)sender).DataContext;

    private bool RequireLogin()
    {
        if (!_api.IsAuthenticated) MessageBox.Show("Войдите в аккаунт");
        return _api.IsAuthenticated;
    }

    private async void Search_Click(object sender, RoutedEventArgs e) => await LoadProductsAsync();

    private async void Reset_Click(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = MinPriceBox.Text = MaxPriceBox.Text = "";
        CategoryCombo.SelectedItem = null;
        await LoadProductsAsync();
    }

    private async void Details_Click(object sender, RoutedEventArgs e)
    {
        new ProductWindow(_api, Product(sender).Id) { Owner = this }.ShowDialog();
        await LoadProductsAsync();
    }

    private async void AddToCart_Click(object sender, RoutedEventArgs e)
    {
        if (RequireLogin() && Ui.Ok(await _api.AddToCartAsync(Product(sender).Id, 1)))
            MessageBox.Show("Товар добавлен в корзину");
    }

    private async void BuyNow_Click(object sender, RoutedEventArgs e)
    {
        if (!RequireLogin()) return;
        var product = Product(sender);
        var checkout = new CheckoutWindow(_api, new[] { new OrderLine(product.Id, 1) }, product.Price, false) { Owner = this };
        if (checkout.ShowDialog() == true) await LoadProductsAsync();
    }

    private async void AddFavorite_Click(object sender, RoutedEventArgs e)
    {
        if (RequireLogin() && Ui.Ok(await _api.AddFavoriteAsync(Product(sender).Id)))
            MessageBox.Show("Товар добавлен в избранное");
    }

    private async void Cart_Click(object sender, RoutedEventArgs e)
    {
        if (!RequireLogin()) return;
        new CartWindow(_api) { Owner = this }.ShowDialog();
        await LoadProductsAsync();
    }

    private async void Favorites_Click(object sender, RoutedEventArgs e)
    {
        if (!RequireLogin()) return;
        new FavoritesWindow(_api) { Owner = this }.ShowDialog();
        await LoadProductsAsync();
    }

    private void Orders_Click(object sender, RoutedEventArgs e)
    {
        if (RequireLogin()) new OrdersWindow(_api, false) { Owner = this }.ShowDialog();
    }

    private async void Admin_Click(object sender, RoutedEventArgs e)
    {
        new AdminWindow(_api) { Owner = this }.ShowDialog();
        CategoryCombo.ItemsSource = await _api.GetCategoriesAsync();
        await LoadProductsAsync();
    }

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        _api.Logout();
        new LoginWindow(_api).Show();
        Close();
    }
}
