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
        if (!TryReadPrice(MinPriceBox, out var minPrice) || !TryReadPrice(MaxPriceBox, out var maxPrice)) return;
        if (minPrice > maxPrice)
        {
            MessageBox.Show("Минимальная цена не может быть больше максимальной");
            return;
        }

        var category = CategoryCombo.SelectedItem as CategoryModel;
        ProductsList.ItemsSource = await _api.GetProductsAsync(SearchBox.Text.Trim(), category?.Id, minPrice, maxPrice);
    }

    private static bool TryReadPrice(System.Windows.Controls.TextBox box, out decimal? price)
    {
        price = null;
        if (string.IsNullOrWhiteSpace(box.Text)) return true;

        price = Ui.ParseDecimal(box.Text);
        if (price is >= 0 and <= 1_000_000) return true;

        Ui.Error("Цена должна быть числом от 0 до 1 000 000");
        box.Focus();
        return false;
    }

    private void Image_Failed(object sender, ExceptionRoutedEventArgs e) =>
        ((System.Windows.Controls.Image)sender).Source = new System.Windows.Media.Imaging.BitmapImage(new Uri(ProductModel.NoPhotoUrl));

    private static ProductModel Product(object sender) => (ProductModel)((FrameworkElement)sender).DataContext;

    private bool RequireLogin()
    {
        if (!_api.IsAuthenticated) Ui.Error("Эта функция доступна только после входа в аккаунт");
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
        var product = Product(sender);
        if (RequireLogin())
            Ui.Done(await _api.AddToCartAsync(product.Id, 1), $"«{product.Name}» добавлен в корзину");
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
        var product = Product(sender);
        if (RequireLogin())
            Ui.Done(await _api.AddFavoriteAsync(product.Id), $"«{product.Name}» добавлен в избранное");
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
